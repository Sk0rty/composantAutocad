using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using System;
using System.Collections.Generic;
using System.Globalization;

using AutoCADExtensions.Modules;
using AutoCADExtensions.Modules.Batiment;

namespace AutoCADExtensions.Modules.Canalisations
{
    /// <summary>
    /// Commandes pour la création de canalisations
    /// </summary>
    public class PipeCommands
    {
        [CommandMethod("CANALISATION")]
        public void CreatePipe()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            // Demander le type de canalisation
            // « Unitaire » est le mot du metier ; « Reseau » reste accepte, parce
            // que c'est le nom de la valeur d'enumeration et que des habitudes sont
            // prises. Les deux rendent PipeType.Reseau.
            //
            // **Les deux listes doivent avoir EXACTEMENT le meme nombre de mots.**
            // « Reseau » avait ete ajoute a la liste globale sans l'etre entre les
            // crochets : quatre contre cinq, et AutoCAD levait
            // « Mismatched number of global and local keywords » a la premiere
            // invite -- la commande mourait avant le premier point. L'alias est donc
            // AFFICHE, ce qui a l'avantage de se voir.
            PromptKeywordOptions pko = new PromptKeywordOptions(
                "\nType de canalisation [EauxPluviales/EauxUsees/EauPotable/Unitaire/Reseau]: ",
                "EauxPluviales EauxUsees EauPotable Unitaire Reseau");
            pko.AllowNone = true;
            PromptResult pkr = ed.GetKeywords(pko);

            PipeType pipeType = PipeType.EauxUsees; // Par défaut
            if (pkr.Status == PromptStatus.OK)
            {
                switch (pkr.StringResult)
                {
                    case "EauxPluviales":
                        pipeType = PipeType.EauxPluviales;
                        break;
                    case "EauxUsees":
                        pipeType = PipeType.EauxUsees;
                        break;
                    case "EauPotable":
                        pipeType = PipeType.EauPotable;
                        break;
                    case "Unitaire":
                    case "Reseau":
                        pipeType = PipeType.Reseau;
                        break;
                }
            }

            // La SITUATION choisit le calque : enterre, en elevation, ou suppose. Sans
            // elle on dessinait tout au meme endroit, sur un calque inexistant de surcroit.
            Situation situation;
            if (!PromptSituation(ed, out situation)) return;
            // La situation de DEPART : `situation` suit les changements en cours de
            // trace, le decoupage en portions a besoin de celle du premier segment.
            Situation situationDepart = situation;
            // Les trois aides demandees a l'essai. Elles ne changent pas le TRACE sauf
            // le chanfrein, qui coupe les angles droits au moment du dessin.
            bool chanfrein = false;
            bool inverse = false;

            // Le MATERIAU : il prefixe l'etiquette (« FØ125 ») et n'existait pas du tout.
            string materiau;
            if (!PromptMateriau(ed, out materiau)) return;

            // Le DIAMÈTRE, demandé APRÈS le matériau et la situation — et pas avant, comme
            // il l'était. C'est l'ordre qui permet de proposer la SÉRIE sourcée du
            // matériau : la bibliothèque de pièces ne donne pas les mêmes DN au PVC de
            // bâtiment et au PVC enterré.
            double diameter;
            if (!PromptDiametre(ed, pipeType, materiau,
                                situation == Situation.Enterree
                                || situation == Situation.SupposeeEnterree,
                                out diameter)) return;
            CanalisationConfig.DiametreMm = diameter;

            // La PENTE de la portion : elle part dans les XData, et c'est elle que FILEAU
            // relit ensuite tronçon par tronçon.
            double penteInitiale;
            if (!PromptPente(ed, CanalisationConfig.PentePourcent, out penteInitiale)) return;
            CanalisationConfig.PentePourcent = penteInitiale;

            // Le calque suit la SITUATION, qui peut changer en cours de trace : il
            // n'est donc plus fige. Chaque portion prend le sien au moment du dessin.
            string layerName = CanalisationRules.Calque(PipeConfig.EffluentDe(pipeType), situation);

            ed.WriteMessage($"\n=== Création de {PipeConfig.GetDisplayName(pipeType)} ===");
            ed.WriteMessage($"\nÉtiquette de départ : {CanalisationRules.Etiquette(materiau, diameter)}"
                + $" · pente {penteInitiale:0.##} % · calque : {layerName}");

            ed.WriteMessage("\n  en cours de tracé : [D]iamètre [M]atériau [P]ente [A]rc [G]uides"
                + " [U]ndo · Entrée pour terminer");

            // Mêmes arcs et mêmes aides de tracé que les murs : une canalisation suit les
            // mêmes alignements qu'eux, et un collecteur en courbe est un cas courant.
            List<double> bulges = new List<double>();
            bool modeArc = false;
            SaisiePoint.ContexteAides ctx = new SaisiePoint.ContexteAides(SaisiePoint.GuidesActives);
            ctx.Recolter(ed, db);
            ctx.Annoncer(ed);

            List<Point3d> points = new List<Point3d>();
            // Les changements EN COURS DE ROUTE, cumulatifs comme la largeur d'un mur :
            // chacun vaut à partir du prochain segment et jusqu'au suivant.
            List<CanalisationRules.ChangementCana> changements =
                new List<CanalisationRules.ChangementCana>();
            double diamCourant = diameter;
            string matCourant = materiau;
            double penteCourante = penteInitiale;

            while (true)
            {
                List<string> mots = new List<string> { "Diametre", "Materiau", "Pente",
                                                       "Situation", "Arc", "CHanfrein",
                                                       "Inverser", "Offset", "Guides" };
                if (points.Count >= 1) mots.Add("Undo");

                string invite = points.Count == 0 ? "Point de départ"
                                                  : (modeArc ? "Point suivant (arc)" : "Point suivant");

                SaisiePoint.Resultat saisie = SaisiePoint.Demander(
                    ed, invite, mots, points.Count >= 2, points, bulges, ctx, modeArc);

                if (saisie.Quoi == GuidesDessin.Issue.Terminer) break;
                if (saisie.Quoi == GuidesDessin.Issue.Annuler) return;

                if (saisie.Quoi == GuidesDessin.Issue.MotCle)
                {
                    string k = saisie.MotCle;

                    if (k == "CHanfrein")
                    {
                        chanfrein = !chanfrein;
                        ed.WriteMessage(chanfrein
                            ? "\n  CHANFREIN actif : chaque angle DROIT sera coupe a "
                              + (TraceAssisteRules.EcartChanfrein * 100)
                                    .ToString("0.##") + " x "
                              + (TraceAssisteRules.EcartChanfrein * 100)
                                    .ToString("0.##") + " cm."
                            : "\n  Chanfrein inactif : les angles restent vifs.");
                        if (chanfrein)
                            ed.WriteMessage("\n  "
                                + TraceAssisteRules.CeQueLeChanfreinRefuse());
                        continue;
                    }

                    if (k == "Inverser")
                    {
                        inverse = !inverse;
                        ed.WriteMessage(inverse
                            ? "\n  Etiquettes INVERSEES : fleche, diametre et materiau"
                              + " a rebours du trace."
                            : "\n  Etiquettes dans le sens du trace.");
                        if (inverse)
                            ed.WriteMessage("\n  "
                                + TraceAssisteRules.CeQueLInversionChange());
                        continue;
                    }

                    if (k == "Offset")
                    {
                        List<Point3d> suivis;
                        if (!SuivreADistance(ed, db, out suivis)) continue;
                        foreach (Point3d ptSuivi in suivis)
                        {
                            if (points.Count > 0
                                && points[points.Count - 1].DistanceTo(ptSuivi) < 1e-6)
                                continue;
                            if (points.Count >= 1) bulges.Add(0);
                            points.Add(ptSuivi);
                        }
                        ed.WriteMessage("\n  " + suivis.Count + " point(s) repris a "
                            + (OffsetRules.DistanceDefaut * 100).ToString("0.##")
                            + " cm de l'objet designe.");
                        continue;
                    }

                    if (k == "Situation")
                    {
                        // La situation choisit le CALQUE : elle ne peut donc pas changer
                        // au milieu d'une polyligne, elle ouvre une portion neuve --
                        // exactement comme un diametre.
                        Situation nouvelle;
                        if (!PromptSituation(ed, out nouvelle)) continue;
                        if (nouvelle == situation)
                        {
                            ed.WriteMessage("\n  Situation inchangee.");
                            continue;
                        }
                        if (points.Count == 0)
                        {
                            situation = nouvelle;
                            layerName = CanalisationRules.Calque(
                                PipeConfig.EffluentDe(pipeType), situation);
                            CanalisationConfig.Situation = situation;
                            ed.WriteMessage("\n  Situation : " + situation
                                + " · calque " + layerName);
                            continue;
                        }
                        changements.Add(new CanalisationRules.ChangementCana
                        {
                            SegIndex = points.Count - 1,
                            NouvelleSituation = nouvelle
                        });
                        situation = nouvelle;
                        CanalisationConfig.Situation = situation;
                        ed.WriteMessage("\n  Situation " + situation
                            + " a partir du prochain segment · calque "
                            + CanalisationRules.Calque(
                                  PipeConfig.EffluentDe(pipeType), nouvelle));
                        continue;
                    }

                    if (k == "Undo")
                    {
                        if (points.Count > 0)
                        {
                            points.RemoveAt(points.Count - 1);
                            if (bulges.Count > points.Count - 1 && bulges.Count > 0)
                                bulges.RemoveAt(bulges.Count - 1);
                            // Un changement qui portait sur un segment disparu n'a plus
                            // d'objet. Celui qui attend le PROCHAIN segment, lui, reste.
                            changements.RemoveAll(c => c.SegIndex >= points.Count);
                            ed.WriteMessage($"\n  {points.Count} point(s) restant(s).");
                        }
                        continue;
                    }

                    if (k == "Arc")
                    {
                        modeArc = !modeArc;
                        ed.WriteMessage(modeArc
                            ? "\n  Mode ARC : chaque point suivant trace un arc TANGENT au"
                              + " segment précédent (le premier demande un point intermédiaire)."
                            : "\n  Mode DROIT.");
                        continue;
                    }

                    if (k == "Guides")
                    {
                        SaisiePoint.GuidesActives = ctx.Basculer(ed, db);
                        ctx.Annoncer(ed);
                        continue;
                    }

                    double nouveauDiam = diamCourant;
                    string nouveauMat = matCourant;
                    double nouvellePente = penteCourante;

                    if (k == "Pente")
                    {
                        if (!PromptPente(ed, penteCourante, out nouvellePente)) continue;
                    }
                    else if (k == "Diametre")
                    {
                        PromptDoubleOptions pd = new PromptDoubleOptions("\nNouveau diamètre [mm]: ")
                        {
                            DefaultValue = diamCourant,
                            UseDefaultValue = true,
                            AllowNegative = false,
                            AllowZero = false
                        };
                        PromptDoubleResult rd = ed.GetDouble(pd);
                        if (rd.Status != PromptStatus.OK) continue;
                        nouveauDiam = rd.Value;
                    }
                    else if (k == "Materiau")
                    {
                        string m;
                        string avant = CanalisationConfig.Materiau;
                        CanalisationConfig.Materiau = matCourant;      // défaut de l'invite
                        bool ok = PromptMateriau(ed, out m);
                        CanalisationConfig.Materiau = avant;
                        if (!ok) continue;
                        nouveauMat = m;
                    }

                    bool bougeDiam = Math.Abs(nouveauDiam - diamCourant) > 1e-9;
                    bool bougeMat = !string.Equals(nouveauMat, matCourant, StringComparison.Ordinal);
                    bool bougePente = !CanalisationRules.MemePente(nouvellePente, penteCourante);
                    if (!bougeDiam && !bougeMat && !bougePente)
                    {
                        ed.WriteMessage("\n  Valeur inchangée, rien à découper.");
                        continue;
                    }

                    if (points.Count == 0)
                    {
                        // Avant le premier point : ce n'est pas un changement, c'est le
                        // réglage de départ.
                        diameter = nouveauDiam;
                        materiau = nouveauMat;
                        penteInitiale = nouvellePente;
                        diamCourant = nouveauDiam;
                        matCourant = nouveauMat;
                        penteCourante = nouvellePente;
                        CanalisationConfig.PentePourcent = penteInitiale;
                        ed.WriteMessage($"\n  Étiquette de départ : "
                            + CanalisationRules.Etiquette(materiau, diameter)
                            + $" · pente {penteInitiale:0.##} %");
                        continue;
                    }

                    changements.Add(new CanalisationRules.ChangementCana
                    {
                        SegIndex = points.Count - 1,
                        DiametreMm = bougeDiam ? nouveauDiam : 0,
                        Materiau = bougeMat ? nouveauMat : null,
                        Pente = bougePente ? nouvellePente : double.NaN
                    });
                    diamCourant = nouveauDiam;
                    matCourant = nouveauMat;
                    penteCourante = nouvellePente;
                    ed.WriteMessage($"\n  {CanalisationRules.Etiquette(matCourant, diamCourant)}"
                        + $" · pente {penteCourante:0.##} % à partir du prochain segment."
                        + (bougePente && !bougeDiam && !bougeMat
                            ? " (l'étiquette ne change pas : le plan n'affiche pas la pente)"
                            : ""));
                    continue;
                }

                Point3d p = saisie.Point;

                if (points.Count > 0
                    && points[points.Count - 1].DistanceTo(p) < Modules.Batiment.MurRules.TolerancePoint)
                {
                    ed.WriteMessage("\n  Point confondu avec le précédent, ignoré.");
                    continue;
                }

                double bulge = 0;
                if (modeArc)
                {
                    string motifArc;
                    if (!SaisiePoint.BulgeModeArc(ed, points, bulges, p, out bulge, out motifArc)) continue;
                    if (motifArc != null) ed.WriteMessage("\n  " + motifArc);
                }

                string ditAides = GuidesRules.Libelle(saisie.Ajust);
                if (ditAides != null) ed.WriteMessage("\n  ↳ " + ditAides);

                points.Add(p);
                if (points.Count >= 2) bulges.Add(bulge);
            }

            if (points.Count < 2)
            {
                ed.WriteMessage("\nAu moins 2 points sont nécessaires.");
                return;
            }

            // Découpage en portions homogènes : UNE polyligne, UNE flèche et UNE étiquette
            // par portion. C'est ainsi que le changement se lit sur le plan — par deux
            // étiquettes qui diffèrent, comme le fait le gabarit.
            double[] plat = new double[points.Count * 2];
            for (int i = 0; i < points.Count; i++)
            {
                plat[2 * i] = points[i].X;
                plat[2 * i + 1] = points[i].Y;
            }
            List<CanalisationRules.TronconCana> troncons = CanalisationRules.DecouperTroncons(
                plat, bulges, changements, diameter, materiau, penteInitiale,
                situationDepart);
            if (troncons == null || troncons.Count == 0)
            {
                ed.WriteMessage("\nTracé inexploitable.");
                return;
            }

            // Les frontières qui ont quelque chose à dire, et où le dire.
            List<Point3d> ptsFrontiere = new List<Point3d>();
            List<string> textesFrontiere = new List<string>();
            for (int k = 0; k + 1 < troncons.Count; k++)
            {
                List<string> textes = CanalisationRules.Changements(
                    troncons[k].DiametreMm, troncons[k].Materiau,
                    troncons[k + 1].DiametreMm, troncons[k + 1].Materiau);
                if (textes.Count == 0) continue;
                string etiquette = DefautRules.Etiquette(textes);
                if (etiquette == null) continue;
                ptsFrontiere.Add(points[troncons[k + 1].SegDebut]);
                textesFrontiere.Add(etiquette);
            }

            bool annoter = ptsFrontiere.Count > 0 && DemandeAnnotation(ed, ptsFrontiere.Count);

            // Créer la canalisation
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    // Créer les calques si nécessaire. Celui de l'étiquette compte
                    // autant que celui du trait : une étiquette sur un calque absent
                    // fait echouer la commande entiere (eKeyNotFound).
                    EnsureLayerExists(db, tr, layerName, PipeConfig.GetColor(pipeType));
                    EnsureLayerExists(db, tr, CanalisationConfig.CalqueEtiquette,
                                      Autodesk.AutoCAD.Colors.Color.FromColorIndex(
                                          Autodesk.AutoCAD.Colors.ColorMethod.ByAci, 7));

                    if (annoter)
                    {
                        EnsureLayerExists(db, tr, CalquesArod.Observations,
                                          Autodesk.AutoCAD.Colors.Color.FromColorIndex(
                                              Autodesk.AutoCAD.Colors.ColorMethod.ByAci, 7));
                    }

                    // UNE polyligne par portion homogène. Son diamètre et son matériau
                    // partent dans ses propres XData, donc OFFSETAROD et toute relecture
                    // ultérieure voient la bonne valeur portion par portion.
                    List<string> poses = new List<string>();
                    for (int k = 0; k < troncons.Count; k++)
                    {
                        CanalisationRules.TronconCana t = troncons[k];
                        // Le CHANFREIN coupe les angles droits de la portion. Il ne
                        // touche ni le diametre ni les etiquettes : c'est une geometrie.
                        if (chanfrein)
                        {
                            double[] nb;
                            double[] coupe = TraceAssisteRules.Chanfreiner(
                                t.Pts, t.Bulges, TraceAssisteRules.EcartChanfrein,
                                TraceAssisteRules.ToleranceAngleDeg, out nb);
                            if (coupe != null) { t.Pts = coupe; t.Bulges = nb; }
                        }
                        int npt = t.Pts.Length / 2;

                        Polyline pline = new Polyline();
                        pline.SetDatabaseDefaults();
                        for (int i = 0; i < npt; i++)
                        {
                            double b = t.Bulges != null && i < t.Bulges.Length ? t.Bulges[i] : 0;
                            pline.AddVertexAt(i, new Point2d(t.Pts[2 * i], t.Pts[2 * i + 1]), b, 0, 0);
                        }

                        // Le calque de LA PORTION : un changement de situation en cours
                        // de trace a ouvert une portion neuve, sur un autre calque.
                        string calqueT = CanalisationRules.Calque(
                            PipeConfig.EffluentDe(pipeType), t.Situation);
                        EnsureLayerExists(db, tr, calqueT, PipeConfig.GetColor(pipeType));
                        pline.Layer = calqueT;
                        // Largeur de CHARTE, pas une section : 0,03 dans le gabarit, quel que
                        // soit le diamètre. `diameter / 1000` donnait 0,11 pour un DN 110.
                        pline.ConstantWidth = CanalisationRules.LargeurTrait;

                        btr.AppendEntity(pline);
                        tr.AddNewlyCreatedDBObject(pline, true);

                        // XData dans la MEME transaction : l'ancienne version en ouvrait une
                        // seconde, imbriquee, et posait les XData sur une entite pas encore
                        // dans la base.
                        AddPipeXData(tr, db, pline, pipeType, t.DiametreMm, t.Materiau,
                                     situation, t.Pente);

                        // La flèche de sens d'ecoulement, qui PORTE l'etiquette. Une par
                        // portion : c'est elle qui montre le changement.
                        List<Point3d> ptsT = new List<Point3d>();
                        for (int i = 0; i < npt; i++)
                            ptsT.Add(new Point3d(t.Pts[2 * i], t.Pts[2 * i + 1], 0));
                        poses.Add(PoserFleche(tr, db, btr, ptsT, calqueT, t.Materiau,
                                              t.DiametreMm, inverse,
                                              pline.Handle.ToString()));
                    }

                    // Les changements de portion : un SYMBOLE, pas une etiquette.
                    // Un changement de diametre est un ouvrage, pas une observation :
                    // il n'a rien a faire sur A700, le calque des defauts.
                    int nbAnnot = 0;
                    if (ptsFrontiere.Count > 0)
                    {
                        Modules.Assainissement.SpecSymbole specChgmt =
                            SymboleChangementRules.Spec();
                        ObjectId idChgmt = Modules.Assainissement.CotationCommands
                            .AssurerBlocDeConstat(tr, db, specChgmt);
                        if (idChgmt.IsNull)
                        {
                            ed.WriteMessage("\n  Le bloc « "
                                + SymboleChangementRules.NomDuBloc
                                + " » n'a pas pu etre cree : aucun symbole pose.");
                        }
                        else
                        {
                            EnsureLayerExists(db, tr, SymboleChangementRules.Calque(),
                                Autodesk.AutoCAD.Colors.Color.FromColorIndex(
                                    Autodesk.AutoCAD.Colors.ColorMethod.ByAci, 7));
                            for (int k = 0; k < ptsFrontiere.Count; k++)
                            {
                                BlockReference bref = new BlockReference(
                                    ptsFrontiere[k], idChgmt);
                                bref.Layer = SymboleChangementRules.Calque();
                                bref.Rotation = AngleAuPoint(points, ptsFrontiere[k]);
                                btr.AppendEntity(bref);
                                tr.AddNewlyCreatedDBObject(bref, true);
                                nbAnnot++;
                            }
                            ed.WriteMessage("\n  "
                                + SymboleChangementRules.PourquoiUnBlocEtPasUneEtiquette());
                            ed.WriteMessage("\n  "
                                + SymboleChangementRules.LeBlocDuDessinPrimeSurLaCharte());
                        }
                    }

                    tr.Commit();
                    ed.WriteMessage($"\n✓ {troncons.Count} portion(s) sur « {layerName} »");
                    for (int k = 0; k < troncons.Count; k++)
                    {
                        ed.WriteMessage($"\n  {k + 1}. "
                            + CanalisationRules.Etiquette(troncons[k].Materiau, troncons[k].DiametreMm)
                            + (double.IsNaN(troncons[k].Pente) ? ""
                               : $" · pente {troncons[k].Pente:0.##} %")
                            + " · " + poses[k]);
                    }
                    if (nbAnnot > 0)
                    {
                        ed.WriteMessage($"\n  {nbAnnot} annotation(s) de changement sur"
                            + $" « {CalquesArod.Observations} »");
                    }
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// `RACCORDER` — fusionne deux canalisations en une.
        ///
        /// **Commande REFONDÉE.** Elle n'avait jamais été relue depuis l'origine, et
        /// l'audit a trouvé six défauts, dont trois destructeurs : elle ne cherchait pas
        /// les extrémités les plus proches malgré son commentaire, elle perdait tous les
        /// ARCS du second tracé, elle ne vérifiait aucune distance, elle écrasait le Ø et
        /// le matériau du second, elle laissait son étiquette orpheline, et elle ne disait
        /// rien du sens d'écoulement. Le détail est dans <see cref="RaccordRules"/>.
        /// </summary>
        [CommandMethod("RACCORDER")]
        public void ConnectPipes()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            ObjectId id1, id2;
            if (!DemandeCanalisation(ed, "Première canalisation", out id1)) return;
            if (!DemandeCanalisation(ed, "Seconde canalisation", out id2)) return;
            if (id1 == id2)
            {
                ed.WriteMessage("\nC'est la même canalisation deux fois.");
                return;
            }

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Polyline pl1 = tr.GetObject(id1, OpenMode.ForRead) as Polyline;
                    Polyline pl2 = tr.GetObject(id2, OpenMode.ForRead) as Polyline;
                    if (pl1 == null || pl2 == null
                        || pl1.NumberOfVertices < 2 || pl2.NumberOfVertices < 2)
                    {
                        tr.Abort();
                        ed.WriteMessage("\nPolyligne inexploitable.");
                        return;
                    }

                    // Les DONNÉES d'abord : sans elles on ne sait pas ce qu'on fusionne, et
                    // la commande d'avant écrasait celles du second sans un mot.
                    PipeType t1, t2;
                    double d1, d2, p1, p2;
                    string m1, m2;
                    Situation s1, s2;
                    bool ok1 = LireXData(pl1, out t1, out d1, out m1, out s1, out p1);
                    bool ok2 = LireXData(pl2, out t2, out d2, out m2, out s2, out p2);

                    if (!ok1 || !ok2)
                    {
                        tr.Abort();
                        ed.WriteMessage("\nIl manque les données de canalisation sur "
                            + (!ok1 && !ok2 ? "les deux polylignes"
                               : !ok1 ? "la première" : "la seconde") + ".");
                        ed.WriteMessage("\n  Seules les canalisations tracées par"
                            + " CANALISATION portent leur Ø et leur matériau. Sans eux, une"
                            + " fusion affirmerait des valeurs qu'on n'a pas.");
                        return;
                    }

                    if (t1 != t2 || s1 != s2)
                    {
                        tr.Abort();
                        ed.WriteMessage("\nCes deux canalisations ne sont pas de même nature"
                            + $" : « {CanalisationRules.Calque(t1, s1)} » contre"
                            + $" « {CanalisationRules.Calque(t2, s2)} ».");
                        ed.WriteMessage("\n  Un EU et un EP ne se fusionnent pas, et la"
                            + " charte leur donne deux calques distincts.");
                        return;
                    }

                    string refus = RaccordRules.RefusDonnees(d1, m1, p1, d2, m2, p2);
                    if (refus != null)
                    {
                        tr.Abort();
                        ed.WriteMessage("\n" + refus);
                        ed.WriteMessage("\n  Pour changer de section en cours de route :"
                            + " la touche [D] de CANALISATION, ou CANALMODIF sur un tracé"
                            + " existant.");
                        return;
                    }

                    // La géométrie, bulges compris.
                    Chemin c1 = Lire(pl1);
                    Chemin c2 = Lire(pl2);

                    Raccord r = RaccordRules.Choisir(c1.Pts, c2.Pts);
                    if (!r.Possible)
                    {
                        tr.Abort();
                        ed.WriteMessage("\n" + r.Refus);
                        return;
                    }

                    Chemin fusion = RaccordRules.Fusionner(c1, c2, r);
                    if (fusion == null)
                    {
                        tr.Abort();
                        ed.WriteMessage("\nFusion impossible.");
                        return;
                    }

                    // Ce que le raccord a dû faire au SENS d'écoulement : la convention du
                    // dépôt est premier point = amont. Retourner un tracé change donc son
                    // sens déclaré, et ça ne se fait pas en silence.
                    if (r.InverserPremier || r.InverserSecond)
                    {
                        ed.WriteMessage("\n⚠ Sens d'écoulement : "
                            + (r.InverserPremier && r.InverserSecond
                                ? "les DEUX tracés ont été retournés"
                                : r.InverserPremier ? "le PREMIER tracé a été retourné"
                                                    : "le SECOND tracé a été retourné")
                            + " pour que la fusion aille de l'amont vers l'aval.");
                        ed.WriteMessage("\n  Les deux canalisations se faisaient face par"
                            + " des bouts de même rôle : l'une avait été tracée à"
                            + " contre-courant. Vérifie la flèche.");
                    }

                    if (!r.BoutsConfondus)
                    {
                        ed.WriteMessage($"\n  Les bouts étaient distants de"
                            + $" {r.Ecart.ToString("0.###", CultureInfo.InvariantCulture)} m :"
                            + " un segment droit les relie.");
                    }

                    // ── l'écriture
                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    string calque = pl1.Layer;
                    string h1 = pl1.Handle.ToString();
                    string h2 = pl2.Handle.ToString();

                    // Les étiquettes des DEUX anciennes : celle du second serait orpheline,
                    // celle du premier porterait une longueur fausse. Le même nettoyage
                    // que CANALMODIF.
                    int etiquettes = EffaceEtiquettes(tr, db, h1) + EffaceEtiquettes(tr, db, h2);

                    Polyline neuve = new Polyline();
                    neuve.SetDatabaseDefaults();
                    for (int i = 0; i < fusion.NbPoints; i++)
                    {
                        double b = fusion.Bulges != null && i < fusion.Bulges.Length
                                   ? fusion.Bulges[i] : 0;
                        neuve.AddVertexAt(i, new Point2d(fusion.Pts[2 * i], fusion.Pts[2 * i + 1]),
                                          b, 0, 0);
                    }
                    neuve.Layer = calque;
                    neuve.ConstantWidth = CanalisationRules.LargeurTrait;
                    btr.AppendEntity(neuve);
                    tr.AddNewlyCreatedDBObject(neuve, true);
                    AddPipeXData(tr, db, neuve, t1, d1, m1, s1, p1);

                    List<Point3d> pts = new List<Point3d>();
                    for (int i = 0; i < fusion.NbPoints; i++)
                    {
                        pts.Add(new Point3d(fusion.Pts[2 * i], fusion.Pts[2 * i + 1], 0));
                    }
                    string pose = PoserFleche(tr, db, btr, pts, calque, m1, d1,
                                              neuve.Handle.ToString());

                    // Les deux anciennes, effacées seulement maintenant : si quoi que ce
                    // soit avait échoué plus haut, la transaction était abandonnée et le
                    // dessin intact.
                    pl1.UpgradeOpen();
                    pl1.Erase();
                    pl2.UpgradeOpen();
                    pl2.Erase();

                    int arcs = 0;
                    if (fusion.Bulges != null)
                    {
                        foreach (double b in fusion.Bulges)
                            if (Math.Abs(b) >= MurArc.EpsBulge) arcs++;
                    }

                    tr.Commit();

                    ed.WriteMessage($"\n✓ Raccordées : {CanalisationRules.Etiquette(m1, d1)}"
                        + $" · {fusion.NbPoints} sommets ·"
                        + $" {MurArc.LongueurChemin(fusion.Pts, fusion.Bulges).ToString("0.##", CultureInfo.InvariantCulture)} m"
                        + " développés"
                        + (arcs > 0 ? $" dont {arcs} arc(s) CONSERVÉ(S)" : ""));
                    ed.WriteMessage($"\n  {pose}");
                    if (etiquettes > 0)
                    {
                        ed.WriteMessage($"\n  {etiquettes} ancienne(s) étiquette(s) retirée(s).");
                    }
                    if (!double.IsNaN(p1))
                    {
                        ed.WriteMessage($"\n  Pente conservée :"
                            + $" {p1.ToString("0.##", CultureInfo.InvariantCulture)} %");
                    }
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Le diamètre, avec la SÉRIE sourcée du matériau quand la bibliothèque de pièces
        /// en donne une.
        ///
        /// La série est **proposée, pas imposée** : la bibliothèque les dit « courantes »,
        /// pas exhaustives, et un relevé tombe parfois entre deux. Une valeur hors série
        /// est donc acceptée, et la commande dit simplement laquelle en est la plus
        /// proche.
        ///
        /// Quand il n'y a pas de série, elle dit POURQUOI — c'est tout l'intérêt : le
        /// cuivre et l'acier ne sont pas bloqués par une norme payante mais par une
        /// absence dans le référentiel de la maison.
        /// </summary>
        private static bool PromptDiametre(Editor ed, PipeType pipeType, string materiau,
                                           bool enterre, out double diametre)
        {
            diametre = PipeConfig.GetDefaultDiameter(pipeType);

            SerieDiametres serie = DiametresRules.Serie(materiau, enterre);
            if (serie != null)
            {
                ed.WriteMessage($"\nSérie {serie.Norme} · {serie.TypeDN}");
                ed.WriteMessage($"\n  {DiametresRules.Texte(serie)}");
                ed.WriteMessage($"\n  source : {serie.Source}");
            }
            else
            {
                string pourquoi = DiametresRules.Pourquoi(materiau, enterre);
                if (pourquoi != null) ed.WriteMessage("\n" + pourquoi);
            }

            PromptDoubleOptions pdo = new PromptDoubleOptions("\nDiamètre [mm]")
            {
                DefaultValue = diametre,
                UseDefaultValue = true,
                AllowNegative = false,
                AllowZero = false
            };
            PromptDoubleResult r = ed.GetDouble(pdo);
            if (r.Status != PromptStatus.OK) return false;
            diametre = r.Value;

            if (serie != null && !DiametresRules.DansLaSerie(serie, diametre))
            {
                double proche = DiametresRules.PlusProche(serie, diametre);
                ed.WriteMessage($"\n  ⚠ {diametre.ToString("0.##", CultureInfo.InvariantCulture)}"
                    + $" n'est pas dans la série : le plus proche est"
                    + $" {proche.ToString("0.##", CultureInfo.InvariantCulture)}."
                    + " Accepté — la série est courante, pas exhaustive.");
            }
            return true;
        }

        private static bool DemandeCanalisation(Editor ed, string invite, out ObjectId id)
        {
            id = ObjectId.Null;
            PromptEntityOptions peo = new PromptEntityOptions("\n" + invite);
            peo.SetRejectMessage("\nIl faut une polyligne.");
            peo.AddAllowedClass(typeof(Polyline), false);
            PromptEntityResult per = ed.GetEntity(peo);
            if (per.Status != PromptStatus.OK) return false;
            id = per.ObjectId;
            return true;
        }

        /// <summary>Le tracé d'une polyligne, BULGES COMPRIS — ce que l'ancienne perdait.</summary>
        private static Chemin Lire(Polyline pl)
        {
            int n = pl.NumberOfVertices;
            double[] pts = new double[n * 2];
            double[] bulges = new double[n > 0 ? n - 1 : 0];
            for (int i = 0; i < n; i++)
            {
                Point2d p = pl.GetPoint2dAt(i);
                pts[2 * i] = p.X;
                pts[2 * i + 1] = p.Y;
                if (i < n - 1) bulges[i] = pl.GetBulgeAt(i);
            }
            return new Chemin { Pts = pts, Bulges = bulges };
        }

        [CommandMethod("CANALCONFIG")]
        public void ConfigurePipes()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Editor ed = doc.Editor;

            ed.WriteMessage("\n╔════════════════════════════════════════════╗");
            ed.WriteMessage("\n║  CONFIGURATION CANALISATIONS               ║");
            ed.WriteMessage("\n╚════════════════════════════════════════════╝");

            // Ces reglages pilotaient un « raccordement automatique » qui dessinait un
            // cercle a chaque coude, sur un calque inexistant -- la cause du eKeyNotFound.
            // Ce cercle n'existe nulle part dans le gabarit : la fonction a ete retiree,
            // et CANALCONFIG regle desormais ce qui sert vraiment, les defauts de saisie.

            Situation situation;
            if (PromptSituation(ed, out situation)) CanalisationConfig.Situation = situation;

            string materiau;
            if (PromptMateriau(ed, out materiau)) CanalisationConfig.Materiau = materiau;

            PromptDoubleOptions pdo = new PromptDoubleOptions("\nDiamètre par défaut [mm]: ")
            {
                DefaultValue = CanalisationConfig.DiametreMm,
                AllowNegative = false,
                AllowZero = false
            };
            PromptDoubleResult pdr = ed.GetDouble(pdo);
            if (pdr.Status == PromptStatus.OK) CanalisationConfig.DiametreMm = pdr.Value;

            ed.WriteMessage("\n✓ Défauts de saisie enregistrés :");
            ed.WriteMessage($"\n  Situation : {CanalisationConfig.Situation}");
            ed.WriteMessage($"\n  Matériau  : {CanalisationConfig.Materiau}");
            ed.WriteMessage($"\n  Diamètre  : {CanalisationRules.FormatDiametre(CanalisationConfig.DiametreMm)} mm");
            ed.WriteMessage($"\n  Largeur de trait : {CanalisationRules.LargeurTrait} (charte, fixe)\n");
        }

        private void EnsureLayerExists(Database db, Transaction tr, string layerName, Autodesk.AutoCAD.Colors.Color color)
        {
            LayerTable lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
            if (!lt.Has(layerName))
            {
                lt.UpgradeOpen();
                LayerTableRecord ltr = new LayerTableRecord
                {
                    Name = layerName,
                    Color = color
                };
                lt.Add(ltr);
                tr.AddNewlyCreatedDBObject(ltr, true);
            }
        }

        // ═════════════════════════════════════════════════════════════════════
        // Saisie
        // ═════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Situation du tracé — c'est elle qui choisit le calque, donc la question n'est
        /// pas optionnelle. Entrée reconduit la dernière réponse de la session.
        /// </summary>
        private static bool PromptSituation(Editor ed, out Situation situation)
        {
            situation = CanalisationConfig.Situation;

            PromptKeywordOptions opts = new PromptKeywordOptions("\nSituation");
            opts.Keywords.Add("Enterre");
            opts.Keywords.Add("Elevation");
            opts.Keywords.Add("SupposeEnterre");
            opts.Keywords.Add("SupposeElevation");
            opts.Keywords.Default = MotCle(situation);
            opts.AllowNone = true;

            PromptResult res = ed.GetKeywords(opts);
            if (res.Status == PromptStatus.None) return true;
            if (res.Status != PromptStatus.OK) return false;

            switch (res.StringResult)
            {
                case "Enterre":          situation = Situation.Enterree; break;
                case "Elevation":        situation = Situation.Elevation; break;
                case "SupposeEnterre":   situation = Situation.SupposeeEnterree; break;
                case "SupposeElevation": situation = Situation.SupposeeElevation; break;
            }
            CanalisationConfig.Situation = situation;
            return true;
        }

        private static string MotCle(Situation s)
        {
            switch (s)
            {
                case Situation.Elevation:          return "Elevation";
                case Situation.SupposeeEnterree:   return "SupposeEnterre";
                case Situation.SupposeeElevation:  return "SupposeElevation";
                default:                           return "Enterre";
            }
        }

        /// <summary>
        /// Demande s'il faut annoter les changements sur `A700-OBSERVATIONS`.
        ///
        /// La question est POSÉE, et pas tranchée d'office, parce que les deux réponses se
        /// défendent : le gabarit n'annote aucun changement — il le laisse lire par les
        /// deux étiquettes qui diffèrent — tandis que l'app en fait systématiquement une
        /// observation, pour son rapport. Le défaut suit l'app, qui est l'autorité pour
        /// ces trois codes puisque le vocabulaire contrôlé ne les porte pas.
        /// </summary>
        private static bool DemandeAnnotation(Editor ed, int nb)
        {
            ed.WriteMessage($"\n{nb} changement(s) à annoter. Le gabarit n'en annote aucun"
                + " (il les laisse lire par les étiquettes) ; l'app, elle, en fait une"
                + " observation.");
            PromptKeywordOptions opts = new PromptKeywordOptions(
                $"\nAnnoter sur « {CalquesArod.Observations} » [Oui/Non] <Oui>: ");
            opts.Keywords.Add("Oui");
            opts.Keywords.Add("Non");
            opts.Keywords.Default = "Oui";
            opts.AllowNone = true;
            PromptResult res = ed.GetKeywords(opts);
            if (res.Status == PromptStatus.None) return true;
            return res.Status == PromptStatus.OK && res.StringResult == "Oui";
        }

        /// <summary>
        /// Où poser le texte d'une annotation : cliqué, ou à défaut décalé
        /// perpendiculairement au tracé.
        ///
        /// Le décalage par défaut vaut huit hauteurs de texte. **Ce n'est pas une valeur de
        /// charte** — le gabarit n'annote aucun changement, il n'y a donc rien à relever :
        /// c'est une commodité pour éviter le texte sur le trait, et un clic la remplace.
        /// </summary>
        private static Point3d PositionTexte(Editor ed, Point3d ptFrontiere, string etiquette,
                                             IList<Point3d> trace)
        {
            string apercu = etiquette.Replace("\\P", " / ");
            PromptPointOptions opts = new PromptPointOptions(
                $"\nPosition du texte « {apercu} » (Entrée = automatique)")
            {
                UseBasePoint = true,
                BasePoint = ptFrontiere,
                UseDashedLine = true,
                AllowNone = true
            };
            PromptPointResult res = ed.GetPoint(opts);
            if (res.Status == PromptStatus.OK) return res.Value;

            // Perpendiculaire au segment qui arrive sur la frontière.
            double dx = 1, dy = 0;
            for (int i = 0; i + 1 < trace.Count; i++)
            {
                if (trace[i + 1].DistanceTo(ptFrontiere) > 1e-9) continue;
                double vx = trace[i + 1].X - trace[i].X, vy = trace[i + 1].Y - trace[i].Y;
                double L = Math.Sqrt(vx * vx + vy * vy);
                if (L > 1e-9) { dx = vx / L; dy = vy / L; }
                break;
            }
            double ecart = 8 * DefautRules.HauteurTexte;
            return new Point3d(ptFrontiere.X - dy * ecart, ptFrontiere.Y + dx * ecart, 0);
        }

        /// <summary>
        /// Pente de la portion, en % DESCENDANTS. Zéro est accepté — une canalisation posée
        /// à plat existe, et `FILEAU` en tirera un fil d'eau qui ne creuse pas.
        /// </summary>
        internal static bool PromptPente(Editor ed, double actuelle, out double pente)
        {
            pente = actuelle;
            PromptDoubleOptions opts = new PromptDoubleOptions("\nPente [% descendants]: ")
            {
                DefaultValue = actuelle,
                UseDefaultValue = true,
                AllowNegative = false
            };
            PromptDoubleResult res = ed.GetDouble(opts);
            if (res.Status != PromptStatus.OK) return false;
            pente = res.Value;
            return true;
        }

        /// <summary>
        /// Matériau de la canalisation : son code préfixe l'étiquette de plan.
        /// « Autre » laisse saisir un code libre, parce que figer la liste ici reviendrait
        /// à refuser un matériau relevé sur le terrain.
        ///
        /// **Deux corrections.** Ce commentaire était ORPHELIN : il flottait une centaine
        /// de lignes plus haut, juste avant le résumé d'une autre méthode, donc il la
        /// documentait à tort. Et il citait `data/diametres_canalisations.md`, qui
        /// n'existe pas dans le dépôt de l'app : le référentiel réel est
        /// `bibliotheque_produits.json`, cf. <see cref="DiametresRules"/>.
        /// </summary>
        internal static bool PromptMateriau(Editor ed, out string materiau)
        {
            materiau = CanalisationConfig.Materiau;

            ed.WriteMessage("\nMatériaux : ");
            foreach (KeyValuePair<string, string> m in CanalisationRules.Materiaux)
            {
                ed.WriteMessage("\n  " + m.Key.PadRight(5) + m.Value);
            }

            PromptKeywordOptions opts = new PromptKeywordOptions("\nMatériau");
            foreach (KeyValuePair<string, string> m in CanalisationRules.Materiaux)
            {
                opts.Keywords.Add(m.Key);
            }
            opts.Keywords.Add("Autre");
            opts.Keywords.Default = materiau;
            opts.AllowNone = true;

            PromptResult res = ed.GetKeywords(opts);
            if (res.Status == PromptStatus.None) return true;
            if (res.Status != PromptStatus.OK) return false;

            if (string.Equals(res.StringResult, "Autre", StringComparison.OrdinalIgnoreCase))
            {
                PromptStringOptions libre = new PromptStringOptions("\nCode matériau: ") { AllowSpaces = false };
                PromptResult rl = ed.GetString(libre);
                if (rl.Status != PromptStatus.OK) return false;
                if (string.IsNullOrWhiteSpace(rl.StringResult)) return false;
                materiau = rl.StringResult.Trim();
            }
            else
            {
                materiau = res.StringResult;
            }

            CanalisationConfig.Materiau = materiau;
            return true;
        }

        // ═════════════════════════════════════════════════════════════════════
        // Dessin
        // ═════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Pose la flèche de sens d'écoulement et son étiquette, au milieu du plus long
        /// segment et orientée selon lui.
        ///
        /// Le bloc « Flèche canalisation » du gabarit PORTE l'étiquette : un ATTDEF `CANA`
        /// dont la valeur par défaut est `F%%C100`. Sa géométrie est sur le calque 0, donc
        /// l'INSERT doit aller sur le calque de la canalisation pour en prendre la couleur.
        /// Bloc absent du dessin ⇒ MTEXT de même contenu, et on le dit.
        /// </summary>
        internal static string PoserFleche(Transaction tr, Database db, BlockTableRecord btr,
                                          IList<Point3d> points, string calque,
                                          string materiau, double diametreMm)
        {
            return PoserFleche(tr, db, btr, points, calque, materiau, diametreMm, null);
        }

        /// <summary>
        /// **Suivre un objet à 10 cm.** On désigne un mur ou une canalisation, on clique
        /// du côté voulu, et le tracé reprend sa ligne décalée de
        /// <see cref="OffsetRules.DistanceDefaut"/>.
        ///
        /// Le décalage lui-même est celui d'`OFFSETAROD`, repris tel quel : un seul
        /// calcul d'offset dans l'extension, donc un seul comportement. Les arcs sont
        /// suivis par <see cref="MurArc.Offset"/>, les tracés droits par
        /// <see cref="OffsetRules.DecalerPolyligne"/>.
        /// </summary>
        private static bool SuivreADistance(Editor ed, Database db,
                                            out List<Point3d> points)
        {
            points = new List<Point3d>();

            PromptEntityOptions peo = new PromptEntityOptions(
                "\nObjet a suivre (mur ou canalisation): ");
            peo.SetRejectMessage("\n  Designez une polyligne.");
            peo.AddAllowedClass(typeof(Polyline), false);
            PromptEntityResult per = ed.GetEntity(peo);
            if (per.Status != PromptStatus.OK) return false;

            PromptPointResult ppr = ed.GetPoint(
                "\nCote du decalage : cliquez du cote voulu: ");
            if (ppr.Status != PromptStatus.OK) return false;

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                Polyline pl = tr.GetObject(per.ObjectId, OpenMode.ForRead) as Polyline;
                if (pl == null || pl.NumberOfVertices < 2)
                {
                    ed.WriteMessage("\n  Objet inexploitable.");
                    tr.Abort();
                    return false;
                }

                List<double> axe = new List<double>();
                List<double> bulges = new List<double>();
                bool courbe = false;
                for (int i = 0; i < pl.NumberOfVertices; i++)
                {
                    Point2d p = pl.GetPoint2dAt(i);
                    axe.Add(p.X);
                    axe.Add(p.Y);
                    double b = pl.GetBulgeAt(i);
                    bulges.Add(b);
                    if (Math.Abs(b) > 1e-9) courbe = true;
                }

                CoteDuClic cote = OffsetRules.CoteDuPoint(axe, ppr.Value.X, ppr.Value.Y);
                if (cote == null)
                {
                    ed.WriteMessage("\n  Aucun segment exploitable sur cet objet.");
                    tr.Abort();
                    return false;
                }

                double d = OffsetRules.DistanceDefaut;
                double[] decale;
                if (courbe)
                {
                    Chemin c = MurArc.Offset(axe.ToArray(), bulges.ToArray(),
                                             d * cote.Cote);
                    decale = c == null ? null : c.Pts;
                }
                else
                {
                    decale = OffsetRules.DecalerPolyligne(axe, d, cote.Cote);
                }
                tr.Commit();

                if (decale == null)
                {
                    ed.WriteMessage("\n  Le decalage n'a rien rendu sur cet objet.");
                    return false;
                }
                for (int i = 0; i + 1 < decale.Length; i += 2)
                {
                    points.Add(new Point3d(decale[i], decale[i + 1], 0));
                }
                ed.WriteMessage("\n  Suivi a "
                    + (d * 100).ToString("0.##") + " cm, cote "
                    + (cote.Cote > 0 ? "gauche" : "droit") + " du segment "
                    + cote.SegIndex + ".");
                return true;
            }
        }

        /// <summary>
        /// L'angle du tracé au point donné : celui du segment qui y commence, ou du
        /// précédent au dernier point. Sert à orienter le symbole de changement dans le
        /// sens de la canalisation.
        /// </summary>
        private static double AngleAuPoint(IList<Point3d> points, Point3d p)
        {
            if (points == null || points.Count < 2) return 0;
            int idx = -1;
            double meilleur = double.MaxValue;
            for (int i = 0; i < points.Count; i++)
            {
                double d = points[i].DistanceTo(p);
                if (d < meilleur) { meilleur = d; idx = i; }
            }
            if (idx < 0) return 0;
            int a = idx < points.Count - 1 ? idx : idx - 1;
            int b = a + 1;
            return Math.Atan2(points[b].Y - points[a].Y, points[b].X - points[a].X);
        }

        /// <summary>Nom d'application des XData qui rattachent une flèche à sa portion.</summary>
        internal const string XDataAppFleche = "AUTOCADEXT_FLECHE";

        /// <summary>
        /// Même pose, en MARQUANT la flèche du handle de la polyligne qu'elle étiquette.
        ///
        /// C'est ce qui rend une portion MODIFIABLE après coup : sans ce marquage, la seule
        /// façon de retrouver la flèche d'une canalisation serait de chercher un bloc
        /// « près du milieu du plus long segment », ce qui tombe faux dès que deux
        /// canalisations se croisent. Avec lui, `CANALMODIF` la retrouve à coup sûr et peut
        /// la refaire au bon diamètre.
        /// </summary>
        internal static string PoserFleche(Transaction tr, Database db, BlockTableRecord btr,
                                          IList<Point3d> points, string calque,
                                          string materiau, double diametreMm,
                                          string handleProprietaire)
        {
            return PoserFleche(tr, db, btr, points, calque, materiau, diametreMm,
                               false, handleProprietaire);
        }

        /// <summary>
        /// La même pose, en sachant INVERSER l'étiquette : par défaut la flèche, le
        /// diamètre et le matériau suivent le sens du tracé ; inversés, ils le prennent
        /// à rebours. Le sens d'ÉCOULEMENT, lui, ne bouge pas — il vient du tracé.
        /// </summary>
        internal static string PoserFleche(Transaction tr, Database db, BlockTableRecord btr,
                                          IList<Point3d> points, string calque,
                                          string materiau, double diametreMm,
                                          bool inverse, string handleProprietaire)
        {
            List<double> longueurs = new List<double>();
            for (int i = 0; i < points.Count - 1; i++)
            {
                longueurs.Add(points[i].DistanceTo(points[i + 1]));
            }
            // Note : la flèche se place au milieu de la CORDE du plus long segment. Sur un
            // segment en arc elle est donc légèrement en retrait de la courbe — visible
            // seulement sur un arc très ouvert, et préférable à une étiquette qui
            // basculerait de segment selon le mode de mesure.


            int seg = CanalisationRules.SegmentLePlusLong(longueurs);
            if (seg < 0) return "aucune flèche (tracé trop court)";

            Point3d a = points[seg];
            Point3d b = points[seg + 1];
            Point3d milieu = new Point3d((a.X + b.X) / 2.0, (a.Y + b.Y) / 2.0, 0.0);
            double angle = TraceAssisteRules.AngleEtiquette(
                Math.Atan2(b.Y - a.Y, b.X - a.X), inverse);

            BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);

            if (bt.Has(CanalisationConfig.BlockFleche))
            {
                Dictionary<string, string> valeurs = new Dictionary<string, string>
                {
                    { CanalisationConfig.TagEtiquette,
                      CanalisationRules.EtiquetteAttribut(materiau, diametreMm) }
                };

                BlockReference bref = Modules.Assainissement.AssainissementDraw.InsererBlocAvecAttributs(
                    tr, btr, bt[CanalisationConfig.BlockFleche], milieu, calque, valeurs);
                bref.Rotation = angle;
                MarqueProprietaire(tr, db, bref, handleProprietaire);

                return "flèche « " + CanalisationRules.Etiquette(materiau, diametreMm)
                     + " » sur « " + calque + " »";
            }

            MText mtext = new MText();
            mtext.SetDatabaseDefaults();
            mtext.Layer = CanalisationConfig.CalqueEtiquette;
            mtext.TextHeight = CanalisationConfig.HauteurEtiquette;
            mtext.Width = 0.0;
            mtext.Contents = CanalisationRules.Etiquette(materiau, diametreMm);
            mtext.Attachment = AttachmentPoint.BottomLeft;
            mtext.Location = milieu;
            mtext.Rotation = angle;

            TextStyleTable styles = (TextStyleTable)tr.GetObject(db.TextStyleTableId, OpenMode.ForRead);
            if (styles.Has(CanalisationConfig.StyleTexte)) mtext.TextStyleId = styles[CanalisationConfig.StyleTexte];

            btr.AppendEntity(mtext);
            tr.AddNewlyCreatedDBObject(mtext, true);
            MarqueProprietaire(tr, db, mtext, handleProprietaire);

            return "« " + CanalisationConfig.BlockFleche + " » absent du dessin : étiquette "
                 + "en MTEXT, sans flèche (ouvre le gabarit AROD pour l'avoir)";
        }

        /// <summary>Nom d'application des XData de canalisation.</summary>
        internal const string XDataApp = "AUTOCADEXT_PIPE";

        /// <summary>
        /// Relit les XData d'une canalisation. Rend faux si l'entité n'en porte pas.
        /// L'ordre des valeurs est celui qu'écrit <c>AddPipeXData</c> : type, diamètre,
        /// matériau, situation — les deux chaînes se distinguent par leur rang, donc
        /// changer cet ordre casse la relecture. C'est la raison du commentaire.
        /// </summary>
        internal static bool LireXData(Entity ent, out PipeType type, out double diametre,
                                       out string materiau, out Situation situation)
        {
            double pente;
            return LireXData(ent, out type, out diametre, out materiau, out situation, out pente);
        }

        /// <summary>
        /// Même relecture, en rendant aussi la PENTE (% descendants), ou NaN si la
        /// canalisation n'en porte pas — une version antérieure ne l'enregistrait pas.
        /// </summary>
        internal static bool LireXData(Entity ent, out PipeType type, out double diametre,
                                       out string materiau, out Situation situation,
                                       out double pente)
        {
            type = PipeType.EauxUsees;
            diametre = 0;
            materiau = "";
            situation = Situation.Enterree;
            pente = double.NaN;
            if (ent == null) return false;

            using (ResultBuffer rb = ent.GetXDataForApplication(XDataApp))
            {
                if (rb == null) return false;
                int chaines = 0;
                int reels = 0;
                foreach (TypedValue tv in rb)
                {
                    if (tv.TypeCode == (short)DxfCode.ExtendedDataAsciiString)
                    {
                        string v = Convert.ToString(tv.Value);
                        if (chaines == 0)
                        {
                            PipeType t;
                            if (Enum.TryParse(v, out t)) type = t;
                        }
                        else if (chaines == 1) materiau = v;
                        else if (chaines == 2)
                        {
                            Situation si;
                            if (Enum.TryParse(v, out si)) situation = si;
                        }
                        chaines++;
                    }
                    else if (tv.TypeCode == (short)DxfCode.ExtendedDataReal)
                    {
                        // Comptés par RANG, et non « le premier réel non nul » : la pente
                        // est le second, et un diamètre aberrant de 0 ne doit pas la
                        // décaler d'une place.
                        double v = Convert.ToDouble(tv.Value);
                        if (reels == 0) diametre = v;
                        else if (reels == 1) pente = v;
                        reels++;
                    }
                }
            }
            return diametre > 0;
        }

        /// <summary>
        /// Écrit le handle de la polyligne propriétaire dans les XData de l'étiquette.
        /// Sans propriétaire, ne fait rien — une flèche posée par une version antérieure
        /// n'en porte pas, et `CANALMODIF` le dira plutôt que de deviner.
        /// </summary>
        private static void MarqueProprietaire(Transaction tr, Database db, Entity ent,
                                               string handleProprietaire)
        {
            if (ent == null || string.IsNullOrWhiteSpace(handleProprietaire)) return;

            RegAppTable rat = (RegAppTable)tr.GetObject(db.RegAppTableId, OpenMode.ForRead);
            if (!rat.Has(XDataAppFleche))
            {
                rat.UpgradeOpen();
                RegAppTableRecord ratr = new RegAppTableRecord { Name = XDataAppFleche };
                rat.Add(ratr);
                tr.AddNewlyCreatedDBObject(ratr, true);
            }

            using (ResultBuffer rb = new ResultBuffer(
                new TypedValue((int)DxfCode.ExtendedDataRegAppName, XDataAppFleche),
                new TypedValue((int)DxfCode.ExtendedDataAsciiString, handleProprietaire)))
            {
                ent.XData = rb;
            }
        }

        /// <summary>
        /// Les handles de canalisation que les étiquettes du plan désignent, en UN SEUL
        /// parcours.
        ///
        /// Un seul, et c'est le point : chercher « cette canalisation a-t-elle une
        /// étiquette ? » une fois par canalisation referait le tour de l'espace objet à
        /// chaque coup, soit un coût au carré sur un plan fourni. Ici le plan est lu une
        /// fois, et la réponse se lit ensuite dans l'ensemble.
        /// </summary>
        internal static HashSet<string> HandlesEtiquetes(Transaction tr, Database db)
        {
            HashSet<string> sortie = new HashSet<string>(StringComparer.Ordinal);

            BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
            BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);

            foreach (ObjectId id in btr)
            {
                Entity ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                if (ent == null) continue;
                if (!(ent is BlockReference) && !(ent is MText)) continue;

                using (ResultBuffer rb = ent.GetXDataForApplication(XDataAppFleche))
                {
                    if (rb == null) continue;
                    foreach (TypedValue tv in rb)
                    {
                        if (tv.TypeCode != (short)DxfCode.ExtendedDataAsciiString) continue;
                        string h = Convert.ToString(tv.Value);
                        if (!string.IsNullOrWhiteSpace(h)) sortie.Add(h.Trim());
                    }
                }
            }
            return sortie;
        }

        /// <summary>
        /// Supprime les étiquettes rattachées à une polyligne. Rend leur nombre.
        ///
        /// Une étiquette sans marquage n'est PAS touchée : l'effacer au jugé risquerait de
        /// retirer celle d'une canalisation voisine.
        /// </summary>
        internal static int EffaceEtiquettes(Transaction tr, Database db, string handle)
        {
            if (string.IsNullOrWhiteSpace(handle)) return 0;
            int n = 0;

            BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
            BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);

            foreach (ObjectId id in btr)
            {
                Entity ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                if (ent == null) continue;
                if (!(ent is BlockReference) && !(ent is MText)) continue;

                using (ResultBuffer rb = ent.GetXDataForApplication(XDataAppFleche))
                {
                    if (rb == null) continue;
                    bool correspond = false;
                    foreach (TypedValue tv in rb)
                    {
                        if (tv.TypeCode != (short)DxfCode.ExtendedDataAsciiString) continue;
                        if (string.Equals(Convert.ToString(tv.Value), handle, StringComparison.Ordinal))
                        {
                            correspond = true;
                            break;
                        }
                    }
                    if (!correspond) continue;
                }

                ent.UpgradeOpen();
                ent.Erase();
                n++;
            }
            return n;
        }

        /// <summary>
        /// XData de la canalisation, dans la transaction DÉJÀ ouverte. La version
        /// précédente ouvrait une seconde transaction imbriquée et écrivait sur une entité
        /// qui n'était pas encore dans la base. Le matériau et la situation s'y ajoutent :
        /// ils servent à relire le plan.
        /// </summary>
        internal static void AddPipeXData(Transaction tr, Database db, Polyline pline,
                                         PipeType pipeType, double diameter,
                                         string materiau, Situation situation)
        {
            AddPipeXData(tr, db, pline, pipeType, diameter, materiau, situation, double.NaN);
        }

        /// <summary>
        /// Mêmes XData, plus la PENTE de la portion (% descendants).
        ///
        /// Elle part en **second réel**, après le diamètre, et n'est écrite que si elle est
        /// connue. Une canalisation enregistrée par une version antérieure n'a donc qu'un
        /// seul réel, et sa pente se relit comme « non renseignée » — ce qui est la vérité,
        /// et laisse `FILEAU` appliquer son défaut en le DISANT. Rien à migrer.
        /// </summary>
        internal static void AddPipeXData(Transaction tr, Database db, Polyline pline,
                                         PipeType pipeType, double diameter,
                                         string materiau, Situation situation, double pente)
        {
            RegAppTable rat = (RegAppTable)tr.GetObject(db.RegAppTableId, OpenMode.ForRead);
            if (!rat.Has(XDataApp))
            {
                rat.UpgradeOpen();
                RegAppTableRecord ratr = new RegAppTableRecord { Name = XDataApp };
                rat.Add(ratr);
                tr.AddNewlyCreatedDBObject(ratr, true);
            }

            List<TypedValue> vals = new List<TypedValue>
            {
                new TypedValue((int)DxfCode.ExtendedDataRegAppName, XDataApp),
                new TypedValue((int)DxfCode.ExtendedDataAsciiString, pipeType.ToString()),
                new TypedValue((int)DxfCode.ExtendedDataReal, diameter),
                new TypedValue((int)DxfCode.ExtendedDataAsciiString, materiau ?? ""),
                new TypedValue((int)DxfCode.ExtendedDataAsciiString, situation.ToString())
            };
            if (!double.IsNaN(pente) && !double.IsInfinity(pente))
            {
                vals.Add(new TypedValue((int)DxfCode.ExtendedDataReal, pente));
            }

            using (ResultBuffer rb = new ResultBuffer(vals.ToArray()))
            {
                pline.XData = rb;
            }
        }
    }
}
