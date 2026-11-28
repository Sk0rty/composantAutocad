using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using AutoCADExtensions.Modules;
using AutoCADExtensions.Modules.Batiment;
using AutoCADExtensions.Modules.Canalisations;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// `COTATION` — coter, dans les deux sens du mot.
    ///
    /// <code>
    /// COTATION [Points/Canalisation/Branche/Diametres/Profondeurs]
    /// </code>
    ///
    /// - `Points` pose une **vraie cote AutoCAD** (`AlignedDimension`) entre deux points,
    ///   sur `A610-COTES OUVRAGES`. Associative : elle se recalcule quand la géométrie
    ///   bouge. `[V]aleur` force le texte, ce qui couvre le mode « schéma » de l'app ;
    /// - `Canalisation` cote une canalisation désignée : sa longueur **développée**, le
    ///   dénivelé de son fil d'eau et sa pente réelle ;
    /// - `Branche` cote le chemin entre deux ouvrages, par le réseau ;
    /// - `Diametres` étiquette automatiquement tout le plan, par le code de
    ///   `CANALISATION` ;
    /// - `Profondeurs` cote automatiquement la profondeur de chaque ouvrage repéré, par
    ///   le même calcul que `COUPE`.
    ///
    /// Les deux derniers posent le triplet de `arod-cotation.js` —
    /// `L = 12.50 m   dH = -0.45 m   p = 2.0 %` — qu'AutoCAD ne sait pas produire, parce
    /// que c'est une mesure de métier et non une mesure géométrique.
    /// </summary>
    public class CotationCommands
    {
        [CommandMethod("COTATION")]
        public void Coter()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            PromptKeywordOptions pko = new PromptKeywordOptions(
                "\nCoter [Points/Canalisation/Branche/Diametres/Profondeurs] <Points>: ");
            pko.Keywords.Add("Points");
            pko.Keywords.Add("Canalisation");
            pko.Keywords.Add("Branche");
            pko.Keywords.Add("Diametres");
            pko.Keywords.Add("Profondeurs");
            pko.Keywords.Default = "Points";
            pko.AllowNone = true;

            PromptResult pr = ed.GetKeywords(pko);
            if (pr.Status != PromptStatus.OK && pr.Status != PromptStatus.None) return;
            string mode = pr.Status == PromptStatus.None ? "Points" : pr.StringResult;

            if (mode == "Points") CoterPoints(doc, db, ed);
            else if (mode == "Canalisation") CoterCanalisation(doc, db, ed);
            else if (mode == "Diametres") CoterDiametres(doc, db, ed);
            else if (mode == "Profondeurs") CoterProfondeurs(doc, db, ed);
            else CoterBranche(doc, db, ed);
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  Points : une vraie cote AutoCAD
        // ─────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Une `AlignedDimension` — et non un trait plus un texte.
        ///
        /// C'est le point de la décision : l'app dessine ses cotes à la main parce qu'un
        /// canevas SVG n'a rien d'autre. AutoCAD a un objet de cote **associatif**, qui se
        /// recalcule quand les points bougent. Un trait et un texte dessinés à la main
        /// mentiraient dès le premier déplacement, et une cote qui ment est pire qu'une
        /// cote absente.
        ///
        /// Le style de cote est celui **courant dans le dessin** (`db.Dimstyle`) : celui du
        /// gabarit quand on travaille dedans. En inventer un serait imposer une hauteur de
        /// texte et un format de flèche que la charte n'a jamais déclarés.
        /// </summary>
        private static void CoterPoints(Document doc, Database db, Editor ed)
        {
            PromptPointResult p1 = ed.GetPoint("\nPremier point de la cote");
            if (p1.Status != PromptStatus.OK) return;

            PromptPointOptions po2 = new PromptPointOptions("\nSecond point")
            {
                BasePoint = p1.Value,
                UseBasePoint = true,
                UseDashedLine = true
            };
            PromptPointResult p2 = ed.GetPoint(po2);
            if (p2.Status != PromptStatus.OK) return;

            double d = p1.Value.DistanceTo(p2.Value);
            if (d < 1e-9)
            {
                ed.WriteMessage("\nLes deux points sont confondus : il n'y a rien à coter.");
                return;
            }

            PromptPointOptions po3 = new PromptPointOptions(
                "\nPosition de la ligne de cote")
            {
                BasePoint = p2.Value,
                UseBasePoint = true,
                UseDashedLine = true
            };
            PromptPointResult p3 = ed.GetPoint(po3);
            if (p3.Status != PromptStatus.OK) return;

            // Mode « schéma » de l'app : un texte imposé, pour un plan schématique dont la
            // géométrie n'est pas à l'échelle. Entrée laisse AutoCAD mesurer.
            PromptStringOptions pso = new PromptStringOptions(
                $"\nTexte de la cote, Entrée = mesure ({CotationRules.Portee2D(d)}): ")
            { AllowSpaces = true };
            PromptResult rt = ed.GetString(pso);
            if (rt.Status != PromptStatus.OK) return;
            string texte = (rt.StringResult ?? string.Empty).Trim();

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    CreerCalqueCotes(tr, db);

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    AlignedDimension dim = new AlignedDimension(
                        p1.Value, p2.Value, p3.Value, texte, db.Dimstyle);
                    dim.SetDatabaseDefaults();
                    dim.Layer = CalquesArod.CotesOuvrages;
                    dim.DimensionStyle = db.Dimstyle;

                    btr.AppendEntity(dim);
                    tr.AddNewlyCreatedDBObject(dim, true);
                    tr.Commit();

                    ed.WriteMessage($"\n✓ Cote de {CotationRules.Portee2D(d)} sur"
                        + $" « {CalquesArod.CotesOuvrages} »"
                        + (texte.Length > 0 ? $" · texte imposé « {texte} »"
                                            : " · mesure associative"));
                    if (texte.Length > 0)
                    {
                        ed.WriteMessage("\n  Le texte imposé ne suivra PAS la géométrie :"
                            + " c'est le mode « schéma », pour un plan qui n'est pas à"
                            + " l'échelle.");
                    }
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  Canalisation : le triplet sur un tronçon
        // ─────────────────────────────────────────────────────────────────────────

        private static void CoterCanalisation(Document doc, Database db, Editor ed)
        {
            PromptEntityOptions peo = new PromptEntityOptions(
                "\nCanalisation à coter");
            peo.SetRejectMessage("\nCe doit être une canalisation de l'extension.");
            peo.AddAllowedClass(typeof(Polyline), true);
            PromptEntityResult per = ed.GetEntity(peo);
            if (per.Status != PromptStatus.OK) return;

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    int idx = res.CanauxIds.IndexOf(per.ObjectId);
                    if (idx < 0)
                    {
                        tr.Abort();
                        ed.WriteMessage("\nCette polyligne n'est pas une canalisation"
                            + " raccordée à deux ouvrages repérés.");
                        ed.WriteMessage("\n  Sans ses deux bouts, il n'y a pas de fil d'eau"
                            + " à coter — COTATION Points donne sa longueur à vol d'oiseau,"
                            + " et REGARD repère ses extrémités.");
                        return;
                    }

                    CanalFilEau canal = res.Canaux[idx];
                    int verrous;
                    List<OuvrageFilEau> ouvrages = res.Ouvrages(tr, out verrous);
                    double profAmont = Profondeur(ouvrages, canal.AmontId);
                    double profAval = Profondeur(ouvrages, canal.AvalId);

                    MetriquesCotation m = CotationRules.AuDeveloppe(
                        canal.Longueur, profAmont, profAval);
                    if (m == null)
                    {
                        tr.Abort();
                        ed.WriteMessage("\nCanalisation incotable (longueur inexploitable).");
                        return;
                    }

                    string etiquette = $"{canal.AmontId} - {canal.AvalId}\\P"
                                     + CotationRules.Format(m, true);

                    if (!Poser(tr, db, ed, etiquette, out string pose)) { tr.Abort(); return; }
                    tr.Commit();

                    ed.WriteMessage($"\n✓ {canal.AmontId} - {canal.AvalId} · {pose} sur"
                        + $" « {CalquesArod.CotesOuvrages} »");
                    ed.WriteMessage("\n  " + CotationRules.Format(m, true));
                    Commentaire(ed, m, profAmont, profAval, canal.AmontId, canal.AvalId);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  Branche : le triplet le long du réseau
        // ─────────────────────────────────────────────────────────────────────────

        private static void CoterBranche(Document doc, Database db, Editor ed)
        {
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (res.Reperes.Count < 2)
                    {
                        tr.Abort();
                        ed.WriteMessage("\nIl faut au moins deux ouvrages repérés.");
                        FilEauCommands.Avertit(ed, res);
                        return;
                    }

                    string amont, aval;
                    if (!DemandeOuvrage(ed, res, "Ouvrage de DÉPART", out amont)
                        || !DemandeOuvrage(ed, res, "Ouvrage d'ARRIVÉE", out aval))
                    { tr.Abort(); return; }

                    if (string.Equals(amont, aval, StringComparison.OrdinalIgnoreCase))
                    {
                        tr.Abort();
                        ed.WriteMessage("\nLe même ouvrage aux deux bouts : rien à coter.");
                        return;
                    }

                    int verrous;
                    List<OuvrageFilEau> ouvrages = res.Ouvrages(tr, out verrous);

                    // Le MÊME cheminement que COUPE : une cote qui suivrait un autre
                    // chemin que le profil du même réseau serait une contradiction.
                    List<FilEauRules.Etape> chemin = FilEauRules.CheminEntre(
                        ouvrages, res.Canaux, amont, aval);
                    if (chemin == null || chemin.Count == 0)
                    {
                        tr.Abort();
                        ed.WriteMessage($"\nAucun chemin de {amont} à {aval} en suivant le"
                            + " sens des canalisations.");
                        ed.WriteMessage("\n  Sur un réseau bien tracé deux ouvrages d'une"
                            + " même branche sont joignables : c'est un sens de tracé à"
                            + " revoir, ou les deux bouts à inverser.");
                        return;
                    }

                    double longueur = 0;
                    int tronconsSansLongueur = 0;
                    foreach (FilEauRules.Etape e in chemin)
                    {
                        if (e.Vers == null) continue;
                        if (double.IsNaN(e.Vers.Longueur)) { tronconsSansLongueur++; continue; }
                        longueur += e.Vers.Longueur;
                    }

                    double profAmont = Profondeur(ouvrages, amont);
                    double profAval = Profondeur(ouvrages, aval);

                    MetriquesCotation m = CotationRules.AuDeveloppe(longueur, profAmont, profAval);
                    if (m == null)
                    {
                        tr.Abort();
                        ed.WriteMessage("\nBranche incotable.");
                        return;
                    }

                    int nbTroncons = 0;
                    foreach (FilEauRules.Etape e in chemin) if (e.Vers != null) nbTroncons++;

                    string etiquette = $"{amont} - {aval}  ({nbTroncons} troncon"
                                     + (nbTroncons > 1 ? "s)" : ")") + "\\P"
                                     + CotationRules.Format(m, true);

                    if (!Poser(tr, db, ed, etiquette, out string pose)) { tr.Abort(); return; }
                    tr.Commit();

                    ed.WriteMessage($"\n✓ {amont} - {aval} · {nbTroncons} tronçon(s) ·"
                        + $" {pose} sur « {CalquesArod.CotesOuvrages} »");
                    ed.WriteMessage("\n  " + CotationRules.Format(m, true));
                    if (tronconsSansLongueur > 0)
                    {
                        ed.WriteMessage($"\n  ⚠ {tronconsSansLongueur} tronçon(s) sans"
                            + " longueur exploitable : la portée est SOUS-ESTIMÉE, donc la"
                            + " pente SURESTIMÉE.");
                    }
                    Commentaire(ed, m, profAmont, profAval, amont, aval);
                    FilEauCommands.Avertit(ed, res);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  Diametres : l'étiquetage automatique de tout le plan
        // ─────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Parcourt le plan et étiquette toutes les canalisations qui n'en portent pas.
        ///
        /// Un plan réel perd des étiquettes en route : une effacée à la main, une
        /// canalisation copiée par un `COPIER` d'AutoCAD, un Ø modifié sans que
        /// l'étiquette suive. Le plan porte alors des canalisations muettes, et rien ne le
        /// dit.
        ///
        /// Les étiquettes sont posées par le MÊME code que `CANALISATION`
        /// (`PoserFleche`), pour que celles posées après coup soient identiques à celles
        /// posées au tracé — même bloc, même calque, même format.
        /// </summary>
        private static void CoterDiametres(Document doc, Database db, Editor ed)
        {
            bool toutRefaire = DemandeToutRefaire(ed);

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    // Un seul parcours pour savoir qui est déjà étiqueté.
                    HashSet<string> dejaEtiquetees = PipeCommands.HandlesEtiquetes(tr, db);

                    // Un second pour relever les canalisations. On garde les données lues :
                    // y revenir ensuite coûterait un troisième tour.
                    List<string> handles = new List<string>();
                    Dictionary<string, Polyline> parHandle =
                        new Dictionary<string, Polyline>(StringComparer.Ordinal);
                    Dictionary<string, string> materiaux =
                        new Dictionary<string, string>(StringComparer.Ordinal);
                    Dictionary<string, double> diametres =
                        new Dictionary<string, double>(StringComparer.Ordinal);

                    BilanEtiquetage bilan = new BilanEtiquetage();

                    foreach (ObjectId id in btr)
                    {
                        Polyline pl = tr.GetObject(id, OpenMode.ForRead) as Polyline;
                        if (pl == null || pl.NumberOfVertices < 2) continue;

                        PipeType t;
                        double d;
                        string m;
                        Situation sit;
                        double pente;
                        if (!PipeCommands.LireXData(pl, out t, out d, out m, out sit, out pente))
                        {
                            bilan.SansDonnees++;
                            continue;
                        }

                        string h = pl.Handle.ToString();
                        handles.Add(h);
                        parHandle[h] = pl;
                        materiaux[h] = m;
                        diametres[h] = d;
                    }

                    List<string> aFaire = EtiquetageRules.AEtiqueter(
                        handles, dejaEtiquetees, toutRefaire);
                    bilan.DejaEtiquetees = toutRefaire
                        ? 0
                        : EtiquetageRules.DejaEtiquetees(handles, dejaEtiquetees);

                    foreach (string h in aFaire)
                    {
                        Polyline pl = parHandle[h];

                        // En mode « toutes », l'ancienne part d'abord : sinon on
                        // superposerait deux étiquettes au même endroit.
                        if (toutRefaire && dejaEtiquetees.Contains(h))
                        {
                            bilan.Retirees += PipeCommands.EffaceEtiquettes(tr, db, h);
                        }

                        List<Point3d> pts = new List<Point3d>();
                        for (int i = 0; i < pl.NumberOfVertices; i++)
                        {
                            Point2d p = pl.GetPoint2dAt(i);
                            pts.Add(new Point3d(p.X, p.Y, 0));
                        }

                        string pose = PipeCommands.PoserFleche(tr, db, btr, pts, pl.Layer,
                            materiaux[h], diametres[h], h);
                        if (pose != null && pose.StartsWith("aucune", StringComparison.Ordinal))
                        {
                            bilan.TropCourtes++;
                            continue;
                        }
                        bilan.Posees++;
                    }

                    tr.Commit();

                    ed.WriteMessage("\n✓ " + EtiquetageRules.Bilan(bilan));
                    string explication = EtiquetageRules.Explication(bilan);
                    if (explication != null) ed.WriteMessage("\n  " + explication);
                    if (bilan.Posees > 0)
                    {
                        ed.WriteMessage("\n  Même bloc, même calque et même format qu'au"
                            + " tracé : ces étiquettes sont posées par le code de"
                            + " CANALISATION.");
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
        /// Refaire toutes les étiquettes, ou seulement les manquantes.
        ///
        /// « Manquantes » par défaut, parce que c'est le cas sûr. « Toutes » sert quand un
        /// Ø a changé sans que l'étiquette suive — un cas qu'on ne peut PAS détecter :
        /// l'étiquette ne porte que le handle de sa canalisation, pas le diamètre qu'elle
        /// affichait. Faute de pouvoir comparer, on laisse choisir.
        /// </summary>
        private static bool DemandeToutRefaire(Editor ed)
        {
            PromptKeywordOptions pko = new PromptKeywordOptions(
                "\nÉtiqueter [Manquantes/Toutes] <Manquantes>: ");
            pko.Keywords.Add("Manquantes");
            pko.Keywords.Add("Toutes");
            pko.Keywords.Default = "Manquantes";
            pko.AllowNone = true;
            PromptResult r = ed.GetKeywords(pko);
            if (r.Status == PromptStatus.OK && r.StringResult == "Toutes")
            {
                ed.WriteMessage("\n  Les anciennes étiquettes seront retirées et reposées"
                    + " au Ø que porte chaque canalisation.");
                return true;
            }
            return false;
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  Profondeurs : la cotation automatique de tout le plan
        // ─────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Parcourt le plan et cote la profondeur de chaque ouvrage repéré.
        ///
        /// **Ce que le plan ne dit pas déjà.** Le gabarit porte la profondeur dans
        /// l'attribut `FILEAUREGARD` de l'étiquette `txtRegard`, et c'est `FILEAU` qui
        /// l'écrit. Mais un ouvrage **sans étiquette** n'a nulle part où la porter —
        /// `FILEAU` le dit lui-même et s'arrête là — et un `Fe` ne dit pas de quel
        /// PLANCHER il descend, ce qui rend deux `Fe : 0.85` incomparables dès qu'un
        /// ouvrage est au sous-sol.
        ///
        /// **Les profondeurs ne sont pas recalculées ici** : elles viennent de
        /// `FilEauRules.Calculer`, par le même appel que `COUPE` — celles déjà écrites
        /// sont conservées, les manquantes complétées. Une cote du plan ne peut donc pas
        /// contredire le profil en long ni l'étiquette d'à côté.
        /// </summary>
        private static void CoterProfondeurs(Document doc, Database db, Editor ed)
        {
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    // ── l'étage de ces ouvrages, s'il y a un choix à faire
                    Etage etage, reference;
                    if (!DemandeEtage(tr, db, ed, out etage, out reference)) { tr.Abort(); return; }
                    double decalage = etage == null || reference == null
                        ? double.NaN
                        : CoteProfondeurRules.Decalage(etage.AltitudeNGF, reference.AltitudeNGF);

                    bool toutRefaire = DemandeToutRecoter(ed);

                    // ── les profondeurs, par le même calcul que COUPE
                    int verrous;
                    List<OuvrageFilEau> ouvrages = res.Ouvrages(tr, out verrous);
                    ResultatFilEau calcul = FilEauRules.Calculer(ouvrages, res.Canaux);

                    // ── un seul parcours pour savoir qui est déjà coté
                    Dictionary<string, List<ObjectId>> existantes = CotesExistantes(tr, db);
                    List<string> dejaCotees = new List<string>(existantes.Keys);

                    List<string> aFaire = CoteProfondeurRules.ACoter(
                        res.Reperes, dejaCotees, toutRefaire);

                    BilanCoteProfondeur bilan = new BilanCoteProfondeur();
                    bilan.DejaCotees = toutRefaire
                        ? 0
                        : CoteProfondeurRules.DejaCotees(res.Reperes, dejaCotees);

                    CreerCalqueCotes(tr, db);
                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    string pose = null;
                    foreach (string repere in aFaire)
                    {
                        Profondeur p;
                        double prof = calcul.Profondeurs.TryGetValue(repere, out p)
                                      ? p.Valeur : double.NaN;

                        string texte = CoteProfondeurRules.Texte(
                            repere, prof,
                            etage == null ? null : etage.Nom,
                            reference == null ? null : reference.Nom,
                            decalage);
                        // Profondeur inconnue : on ne pose rien, et en mode « toutes » on
                        // n'efface pas non plus l'ancienne cote — effacer un nombre pour
                        // n'en écrire aucun ferait perdre au plan une information qu'il
                        // portait.
                        if (texte == null) { bilan.SansProfondeur++; continue; }

                        double x, y;
                        if (!res.Position(repere, out x, out y)) { bilan.SansPosition++; continue; }

                        // En mode « toutes », l'ancienne part d'abord : sinon on
                        // superposerait deux cotes au même endroit.
                        if (toutRefaire)
                        {
                            List<ObjectId> vieilles;
                            if (existantes.TryGetValue(repere, out vieilles))
                                bilan.Retirees += Effacer(tr, vieilles);
                        }

                        double angle = CoteProfondeurRules.DirectionLibre(
                            DirectionsOccupees(tr, res, repere, x, y));
                        double tx, ty;
                        CoteProfondeurRules.PointTexte(x, y, angle,
                            CoteProfondeurRules.DistanceCote, out tx, out ty);

                        Entity porteuse;
                        pose = DefautCommands.PoserLigneDeRepere(tr, db, btr,
                            new Point3d(x, y, 0), new Point3d(tx, ty, 0), texte,
                            CalquesArod.CotesOuvrages, out porteuse);
                        AssainissementDraw.Marquer(tr, db, porteuse,
                            AssainissementDraw.XDataAppCoteProfondeur, repere);
                        bilan.Posees++;
                    }

                    tr.Commit();

                    ed.WriteMessage("\n✓ " + CoteProfondeurRules.Bilan(bilan));
                    string explication = CoteProfondeurRules.Explication(bilan);
                    if (explication != null) ed.WriteMessage("\n  " + explication);
                    if (bilan.Posees > 0)
                    {
                        ed.WriteMessage($"\n  Sur {CalquesArod.CotesOuvrages}, par « {pose} »"
                            + " — déplaçables à la souris : la cote est posée dans le plus"
                            + " grand vide autour de l'ouvrage, ce qui dégage les"
                            + " canalisations et l'étiquette mais ne connaît pas le reste"
                            + " du plan.");
                    }
                    if (verrous > 0)
                    {
                        ed.WriteMessage($"\n  {verrous} profondeur(s) déjà écrite(s) dans"
                            + " les étiquettes : ce sont celles-là qui sont cotées, pas un"
                            + " nouveau calcul.");
                    }
                    if (etage != null && reference != null && !double.IsNaN(decalage)
                        && Math.Abs(decalage) > 1e-9)
                    {
                        ed.WriteMessage($"\n  Profondeurs rapportées à « {reference.Nom} » :"
                            + " Fe + " + decalage.ToString("0.00", CultureInfo.InvariantCulture)
                            + " m. C'est la règle de profondeurs.py (le Fe d'un ouvrage"
                            + " descend du plancher de SON étage).");
                    }
                    FilEauCommands.Avertit(ed, res);
                    foreach (string a in calcul.Avertissements) ed.WriteMessage("\n  ⚠ " + a);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// L'étage où se trouvent ces ouvrages, et l'étage de référence du dessin.
        ///
        /// **Ne demande rien quand il n'y a rien à demander** : sans étages cotés, ou avec
        /// un seul, la question n'a pas d'objet et les deux sorties valent null — la cote
        /// portera le `Fe` seul, ce qu'elle fait déjà très bien.
        ///
        /// L'étage n'est pas DEVINÉ. `profondeurs.py` fonde sa règle sur « l'emprise des
        /// murs de sous-sol », et un contour de mur n'est pas l'emprise d'un local :
        /// prétendre le déduire serait inventer. L'option `--cote-ssol` du même script
        /// demande d'ailleurs sa cote à l'opérateur.
        ///
        /// Rend faux seulement si l'opérateur abandonne l'invite.
        /// </summary>
        private static bool DemandeEtage(Transaction tr, Database db, Editor ed,
                                         out Etage etage, out Etage reference)
        {
            etage = null;
            reference = null;

            List<Etage> etages = EtageStore.Lire(tr, db);
            if (etages.Count < 2) return true;

            reference = EtageRules.Reference(etages);
            if (reference == null)
            {
                ed.WriteMessage($"\n{etages.Count} étages déclarés, aucun coté en altitude :"
                    + " les profondeurs ne peuvent pas être rapportées entre niveaux."
                    + " ETAGE leur donnera leur altitude NGF.");
                return true;
            }

            List<string> noms = new List<string>();
            foreach (Etage e in EtageRules.Trier(etages))
            {
                noms.Add(EtageRules.Libelle(e));
            }
            ed.WriteMessage("\nÉtages du dessin : " + string.Join(", ", noms.ToArray()));

            PromptStringOptions pso = new PromptStringOptions(
                $"\nÉtage de ces ouvrages, Entrée pour « {reference.Nom} »: ")
            { AllowSpaces = true };
            PromptResult pr = ed.GetString(pso);
            if (pr.Status != PromptStatus.OK && pr.Status != PromptStatus.None) return false;

            string t = (pr.StringResult ?? string.Empty).Trim();
            if (t.Length == 0) { etage = reference; return true; }

            foreach (Etage e in etages)
            {
                if (!string.Equals(e.Nom, t, StringComparison.OrdinalIgnoreCase)) continue;
                etage = e;
                if (double.IsNaN(e.AltitudeNGF))
                {
                    ed.WriteMessage($"\n  « {e.Nom} » n'a pas d'altitude : la cote dira le Fe"
                        + " et l'étage, sans profondeur absolue.");
                }
                return true;
            }

            ed.WriteMessage($"\n« {t} » n'est pas un étage de ce dessin : les profondeurs"
                + " seront cotées telles quelles.");
            return true;
        }

        /// <summary>
        /// Recoter tous les ouvrages, ou seulement ceux qui n'ont pas de cote.
        ///
        /// « Manquantes » par défaut. « Toutes » sert quand une profondeur a changé sans
        /// que la cote suive — un cas qu'on ne peut PAS détecter : la cote ne porte que le
        /// repère de son ouvrage, pas la valeur qu'elle affichait. Même raison que pour
        /// les diamètres, et même choix : faute de pouvoir comparer, on laisse choisir.
        /// </summary>
        private static bool DemandeToutRecoter(Editor ed)
        {
            PromptKeywordOptions pko = new PromptKeywordOptions(
                "\nCoter [Manquantes/Toutes] <Manquantes>: ");
            pko.Keywords.Add("Manquantes");
            pko.Keywords.Add("Toutes");
            pko.Keywords.Default = "Manquantes";
            pko.AllowNone = true;
            PromptResult r = ed.GetKeywords(pko);
            if (r.Status == PromptStatus.OK && r.StringResult == "Toutes")
            {
                ed.WriteMessage("\n  Les anciennes cotes seront retirées et reposées à la"
                    + " profondeur courante.");
                return true;
            }
            return false;
        }

        /// <summary>
        /// Les cotes de profondeur déjà posées, par repère d'ouvrage, en UN SEUL parcours.
        ///
        /// Un seul, et c'est le point : demander « cet ouvrage a-t-il une cote ? » une
        /// fois par ouvrage referait le tour de l'espace objet à chaque coup, soit un coût
        /// au carré sur un plan fourni. Même raison que pour l'étiquetage des diamètres.
        ///
        /// Une liste par repère, et non une seule entité : deux passages d'une version
        /// antérieure peuvent en avoir laissé deux, et « Toutes » doit les retirer toutes.
        /// </summary>
        private static Dictionary<string, List<ObjectId>> CotesExistantes(
            Transaction tr, Database db)
        {
            Dictionary<string, List<ObjectId>> sortie =
                new Dictionary<string, List<ObjectId>>(StringComparer.OrdinalIgnoreCase);

            BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
            BlockTableRecord espace = (BlockTableRecord)tr.GetObject(
                bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);

            foreach (ObjectId id in espace)
            {
                Entity ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                if (ent == null) continue;
                string repere = AssainissementDraw.LireMarque(
                    ent, AssainissementDraw.XDataAppCoteProfondeur);
                if (string.IsNullOrWhiteSpace(repere)) continue;

                string k = repere.Trim();
                List<ObjectId> liste;
                if (!sortie.TryGetValue(k, out liste))
                {
                    liste = new List<ObjectId>();
                    sortie[k] = liste;
                }
                liste.Add(id);
            }
            return sortie;
        }

        /// <summary>Efface des entités, et rend combien l'ont été.</summary>
        private static int Effacer(Transaction tr, List<ObjectId> ids)
        {
            int n = 0;
            if (ids == null) return 0;
            foreach (ObjectId id in ids)
            {
                Entity ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                if (ent == null || ent.IsErased) continue;
                ent.UpgradeOpen();
                ent.Erase();
                n++;
            }
            return n;
        }

        /// <summary>
        /// Les directions déjà prises autour d'un ouvrage : celles des canalisations qui
        /// s'y raccordent, et celle de son étiquette.
        ///
        /// Pour une canalisation, c'est la direction de son PREMIER segment quand
        /// l'ouvrage est son amont, et celle de son dernier segment à l'envers quand il en
        /// est l'aval — autrement dit la direction par laquelle elle QUITTE l'ouvrage, qui
        /// est bien celle à éviter.
        /// </summary>
        private static List<double> DirectionsOccupees(Transaction tr, Reseau res,
                                                        string repere, double x, double y)
        {
            List<double> angles = new List<double>();

            for (int i = 0; i < res.Canaux.Count && i < res.CanauxIds.Count; i++)
            {
                CanalFilEau c = res.Canaux[i];
                bool amont = string.Equals(c.AmontId, repere, StringComparison.OrdinalIgnoreCase);
                bool aval = string.Equals(c.AvalId, repere, StringComparison.OrdinalIgnoreCase);
                if (!amont && !aval) continue;

                Polyline pl = tr.GetObject(res.CanauxIds[i], OpenMode.ForRead) as Polyline;
                if (pl == null || pl.NumberOfVertices < 2) continue;

                Point2d a, b;
                if (amont)
                {
                    a = pl.GetPoint2dAt(0);
                    b = pl.GetPoint2dAt(1);
                }
                else
                {
                    a = pl.GetPoint2dAt(pl.NumberOfVertices - 1);
                    b = pl.GetPoint2dAt(pl.NumberOfVertices - 2);
                }
                double dx = b.X - a.X;
                double dy = b.Y - a.Y;
                if (Math.Abs(dx) < 1e-12 && Math.Abs(dy) < 1e-12) continue;
                angles.Add(Math.Atan2(dy, dx));
            }

            ObjectId etq;
            if (res.Etiquettes.TryGetValue(repere, out etq))
            {
                BlockReference be = tr.GetObject(etq, OpenMode.ForRead) as BlockReference;
                if (be != null)
                {
                    double dx = be.Position.X - x;
                    double dy = be.Position.Y - y;
                    if (Math.Abs(dx) > 1e-12 || Math.Abs(dy) > 1e-12)
                        angles.Add(Math.Atan2(dy, dx));
                }
            }
            return angles;
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  Commun
        // ─────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Dit ce que la mesure signifie, quand elle signifie quelque chose d'anormal. Une
        /// cote qui se contente d'afficher trois nombres laisse passer un fil d'eau qui
        /// remonte ; la commande le nomme.
        /// </summary>
        private static void Commentaire(Editor ed, MetriquesCotation m,
                                        double profAmont, double profAval,
                                        string amont, string aval)
        {
            if (double.IsNaN(profAmont) || double.IsNaN(profAval))
            {
                ed.WriteMessage("\n  ⚠ Profondeur manquante à "
                    + (double.IsNaN(profAmont) ? amont : "")
                    + (double.IsNaN(profAmont) && double.IsNaN(profAval) ? " et " : "")
                    + (double.IsNaN(profAval) ? aval : "")
                    + " : pas de dénivelé ni de pente. Lance FILEAU pour les caler.");
                return;
            }
            if (double.IsNaN(m.PentePct)) return;
            if (m.PentePct < -1e-9)
            {
                ed.WriteMessage("\n  ⚠ Le fil d'eau REMONTE de " + amont + " vers " + aval
                    + " : c'est la pente qui est en cause, pas la cote.");
            }
            else if (Math.Abs(m.PentePct) < 1e-9)
            {
                ed.WriteMessage("\n  ⚠ Pente nulle : l'écoulement ne se fait pas.");
            }
        }

        private static double Profondeur(List<OuvrageFilEau> ouvrages, string repere)
        {
            foreach (OuvrageFilEau o in ouvrages)
            {
                if (string.Equals(o.Id, repere, StringComparison.OrdinalIgnoreCase))
                    return o.Profondeur;
            }
            return double.NaN;
        }

        /// <summary>
        /// Pose l'étiquette en ligne de repère, par le MÊME code que `DEFAUT` et que les
        /// changements de section — trois façons d'écrire une annotation finiraient par
        /// différer.
        /// </summary>
        private static bool Poser(Transaction tr, Database db, Editor ed,
                                  string etiquette, out string pose)
        {
            pose = null;
            PromptPointResult ptCote = ed.GetPoint("\nPoint à coter (sur l'ouvrage)");
            if (ptCote.Status != PromptStatus.OK) return false;

            PromptPointOptions po = new PromptPointOptions("\nPosition du texte")
            {
                BasePoint = ptCote.Value,
                UseBasePoint = true,
                UseDashedLine = true
            };
            PromptPointResult ptTexte = ed.GetPoint(po);
            if (ptTexte.Status != PromptStatus.OK) return false;

            CreerCalqueCotes(tr, db);

            BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
            BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

            pose = DefautCommands.PoserLigneDeRepere(tr, db, btr, ptCote.Value,
                ptTexte.Value, etiquette, CalquesArod.CotesOuvrages);
            return true;
        }

        /// <summary>
        /// Crée `A610-COTES OUVRAGES` s'il manque, avec la couleur que le design system
        /// déclare (ACI 5). C'est le seul calque de l'extension absent du gabarit, et la
        /// raison est documentée sur <see cref="CalquesArod.CotesOuvrages"/>.
        /// </summary>
        private static void CreerCalqueCotes(Transaction tr, Database db)
        {
            LayerTable lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
            if (lt.Has(CalquesArod.CotesOuvrages)) return;

            lt.UpgradeOpen();
            LayerTableRecord ltr = new LayerTableRecord();
            ltr.Name = CalquesArod.CotesOuvrages;
            ltr.Color = Autodesk.AutoCAD.Colors.Color.FromColorIndex(
                Autodesk.AutoCAD.Colors.ColorMethod.ByAci, CalquesArod.CotesOuvragesAci);
            lt.Add(ltr);
            tr.AddNewlyCreatedDBObject(ltr, true);
        }

        /// <summary>
        /// Demande un repère d'ouvrage, en listant ceux du plan. La même invite que
        /// `COUPE` : un repère se tape, il ne se devine pas.
        /// </summary>
        private static bool DemandeOuvrage(Editor ed, Reseau res, string quoi,
                                           out string repere)
        {
            repere = null;
            ed.WriteMessage($"\n{res.Reperes.Count} ouvrage(s) : "
                + string.Join(", ", res.Reperes.ToArray()));
            PromptStringOptions pso = new PromptStringOptions($"\n{quoi}: ")
            { AllowSpaces = false };
            PromptResult pr = ed.GetString(pso);
            if (pr.Status != PromptStatus.OK) return false;

            string t = (pr.StringResult ?? string.Empty).Trim();
            foreach (string r in res.Reperes)
            {
                if (string.Equals(r, t, StringComparison.OrdinalIgnoreCase))
                {
                    repere = r;
                    return true;
                }
            }
            ed.WriteMessage($"\n« {t} » n'est pas un ouvrage de ce plan.");
            return false;
        }
    }
}
