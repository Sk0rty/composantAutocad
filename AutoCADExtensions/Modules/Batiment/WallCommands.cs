using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using System;
using System.Collections.Generic;

using AutoCADExtensions.Modules;

namespace AutoCADExtensions.Modules.Batiment
{
    /// <summary>
    /// Commandes pour la création de murs
    /// </summary>
    public class WallCommands
    {
        [CommandMethod("MURSOUSOL")]
        public void CreateBasementWall()
        {
            CreateWall(WallType.Basement);
        }

        [CommandMethod("MURRDC")]
        public void CreateGroundFloorWall()
        {
            CreateWall(WallType.GroundFloor);
        }

        /// <summary>
        /// Muret d'aménagement extérieur : le MÊME outil que les murs — contour en onglet,
        /// arcs, justification, largeur en cours de tracé, guides — avec les valeurs de
        /// l'app (ép. 0,20 / h 0,80) et le calque `A800-AMENAGEMENT EXTERIEUR`.
        /// </summary>
        [CommandMethod("MURET")]
        public void CreateMuret()
        {
            CreateWall(WallType.Muret);
        }

        [CommandMethod("CLOISON")]
        public void CreatePartition()
        {
            CreateWall(WallType.Partition);
        }

        [CommandMethod("MURCONFIG")]
        public void ConfigureWall()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            if (doc == null) return;
            Editor ed = doc.Editor;
            Database db = doc.Database;

            ed.WriteMessage("\n╔════════════════════════════════════════════╗");
            ed.WriteMessage("\n║  CONFIGURATION DES MURS                    ║");
            ed.WriteMessage("\n╚════════════════════════════════════════════╝");

            // Configuration de la largeur
            PromptDoubleOptions widthOpt = new PromptDoubleOptions("\nLargeur par défaut du mur [cm]: ")
            {
                DefaultValue = WallConfig.DefaultWidth * 100,
                AllowNegative = false,
                AllowZero = false
            };
            PromptDoubleResult widthRes = ed.GetDouble(widthOpt);
            if (widthRes.Status == PromptStatus.OK)
            {
                WallConfig.DefaultWidth = widthRes.Value / 100.0;
            }

            // Configuration de la hauteur
            PromptDoubleOptions heightOpt = new PromptDoubleOptions("\nHauteur par défaut du mur [m]: ")
            {
                DefaultValue = WallConfig.DefaultHeight,
                AllowNegative = false,
                AllowZero = false
            };
            PromptDoubleResult heightRes = ed.GetDouble(heightOpt);
            if (heightRes.Status == PromptStatus.OK)
            {
                WallConfig.DefaultHeight = heightRes.Value;
            }

            // Les aides de tracé : réglables ici aussi, pour qui préfère les couper une
            // fois pour toutes plutôt qu'à chaque commande.
            PromptKeywordOptions aidOpt = new PromptKeywordOptions(
                $"\nAides de tracé (guides) [Oui/Non] <{(WallConfig.Guides ? "Oui" : "Non")}>: ");
            aidOpt.Keywords.Add("Oui");
            aidOpt.Keywords.Add("Non");
            aidOpt.Keywords.Default = WallConfig.Guides ? "Oui" : "Non";
            aidOpt.AllowNone = true;
            PromptResult aidRes = ed.GetKeywords(aidOpt);
            if (aidRes.Status == PromptStatus.OK) WallConfig.Guides = aidRes.StringResult == "Oui";

            // Le remplissage de l'épaisseur, posé sur les calques `AH*`. Solide par
            // défaut, parce que c'est ce que le gabarit porte sur ces trois calques ; les
            // hachures laissent VOIR ce qui passe sous le mur, ce qui compte sur un plan
            // d'assainissement.
            PromptKeywordOptions remOpt = new PromptKeywordOptions(
                "\nRemplissage des murs [Solide/Hachures/Aucun] <"
                + HachureMurRules.MotCle(WallConfig.Remplissage) + ">: ");
            remOpt.Keywords.Add("Solide");
            remOpt.Keywords.Add("Hachures");
            remOpt.Keywords.Add("Aucun");
            remOpt.Keywords.Default = HachureMurRules.MotCle(WallConfig.Remplissage);
            remOpt.AllowNone = true;
            PromptResult remRes = ed.GetKeywords(remOpt);
            if (remRes.Status == PromptStatus.OK)
            {
                RemplissageMur r;
                if (HachureMurRules.DepuisMotCle(remRes.StringResult, out r))
                    WallConfig.Remplissage = r;
            }

            // Reprendre le remplissage d'un plan DÉJÀ dessiné. Un plan tracé avec une
            // version antérieure porte les hachures qu'elle posait, justes ou non, et
            // elles survivent à la correction du code : redessiner les murs pour les
            // corriger serait absurde. C'est aussi ce qui permet de passer tout un plan
            // de « Solide » à « Hachures », puis de revenir.
            PromptKeywordOptions rehOpt = new PromptKeywordOptions(
                "\nReprendre le remplissage de TOUS les murs du dessin [Oui/Non] <Non>: ");
            rehOpt.Keywords.Add("Oui");
            rehOpt.Keywords.Add("Non");
            rehOpt.Keywords.Default = "Non";
            rehOpt.AllowNone = true;
            PromptResult rehRes = ed.GetKeywords(rehOpt);
            if (rehRes.Status == PromptStatus.OK && rehRes.StringResult == "Oui")
            {
                using (Transaction tr = db.TransactionManager.StartTransaction())
                {
                    try
                    {
                        BlockTableRecord espace = (BlockTableRecord)tr.GetObject(
                            db.CurrentSpaceId, OpenMode.ForWrite);
                        MurRehachure.Bilan bilan = MurRehachure.Refaire(
                            tr, db, espace, WallConfig.Remplissage);
                        tr.Commit();

                        ed.WriteMessage("\n  " + bilan.Effacees
                            + " ancienne(s) hachure(s) effacée(s), " + bilan.MursVus
                            + " contour(s) de mur relu(s), " + bilan.Posees
                            + " remplissage(s) posé(s).");
                        if (bilan.SansRemplissage > 0)
                        {
                            ed.WriteMessage("\n  " + bilan.SansRemplissage
                                + " contour(s) n'ont pas pu être remplis : AutoCAD a refusé"
                                + " leur frontière. Ils gardent leur trait, sans remplissage.");
                        }
                    }
                    catch (Autodesk.AutoCAD.Runtime.Exception ex)
                    {
                        tr.Abort();
                        ed.WriteMessage("\n  Reprise abandonnée : " + ex.Message
                            + ". Rien n'a été changé.");
                    }
                }
            }

            ed.WriteMessage("\n✓ Configuration enregistrée:");
            ed.WriteMessage($"\n  Largeur: {WallConfig.DefaultWidth * 100} cm");
            ed.WriteMessage($"\n  Hauteur: {WallConfig.DefaultHeight} m");
            ed.WriteMessage($"\n  Aides de tracé: {(WallConfig.Guides ? "actives" : "coupées")}");
            ed.WriteMessage($"\n  Remplissage: {HachureMurRules.Libelle(WallConfig.Remplissage)}");
            ed.WriteMessage($"\n    sur {CalquesArod.HachMursRdc} / {CalquesArod.HachMursSs}"
                + $" / {CalquesArod.HachMursCloisons} selon le type de mur\n");
        }

        /// <summary>
        /// Trace un mur. Pendant la saisie des points, **neuf** options restent
        /// accessibles sans quitter la commande — c'est le geste de l'outil Mur de
        /// l'app, ramené à la ligne de commande AutoCAD :
        ///
        ///   [T]ype      cycle sous-sol -> RDC -> cloison : calque, hauteur et hachure
        ///               de TOUT le mur, et la largeur que ce type avait en mémoire.
        ///               Pas offert au muret, qui est un `kind` et non un `type` ;
        ///   [L]argeur   change la largeur POUR LES SEGMENTS SUIVANTS, puis demande
        ///               quelle face reste affleurante (un clic du côté voulu, ou [A]xe,
        ///               ou Entrée pour reconduire la justification courante) ;
        ///   [D]euxFaces le `[F]2Faces` de l'app : l'épaisseur et le départ relevés sur
        ///               un mur existant. Avant le premier point seulement ;
        ///   [J]ustif    cycle axe -> face extérieure -> face intérieure ;
        ///   [I]nverser  échange les deux faces ;
        ///   [A]rc       bascule en mode courbe ;
        ///   [G]uides    aperçu dynamique et accrochages ;
        ///   [F]ermer    referme le contour sur le premier point ;
        ///   [U] annuler retire le dernier point.
        ///
        /// Les décisions sont dans <see cref="MurRules"/>, sans dépendance AutoCAD.
        /// </summary>
        private void CreateWall(WallType wallType)
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            double largeur = WallConfig.GetWidth(wallType);
            double hauteur = WallConfig.GetHeight(wallType);
            string layerName = WallConfig.GetLayerName(wallType);

            Justification justification = WallConfig.Justification;
            bool inverse = WallConfig.Inverse;
            bool guides = WallConfig.Guides;

            ed.WriteMessage($"\n=== Création de {WallConfig.GetDisplayName(wallType)} ===");
            ed.WriteMessage($"\nCalque : {layerName} | hauteur {hauteur} m");
            Resume(ed, largeur, justification, inverse, false, guides,
                   MotsDOptions(wallType, 0));

            List<Point3d> points = new List<Point3d>();
            // Une largeur PAR SEGMENT : c'est ce qui permet de la changer en route.
            List<double> largeurs = new List<double>();
            List<ChangementLargeur> changements = new List<ChangementLargeur>();
            // Un bulge PAR SEGMENT, en parallele de `largeurs` : c'est ce qui porte les
            // murs courbes. 0 = segment droit.
            List<double> bulges = new List<double>();
            bool modeArc = false;
            bool ferme = false;
            // La phrase qui explique la portee du type ne se dit qu'UNE fois : un
            // cycle de trois types la repeterait trois fois pour rien.
            bool porteeDuTypeDite = false;

            // Les aides de tracé : récoltées UNE FOIS, parce qu'un mouvement de souris
            // doit coûter un parcours de la récolte, pas un parcours du dessin.
            SaisiePoint.ContexteAides ctx = new SaisiePoint.ContexteAides(guides);
            ctx.Recolter(ed, db);
            ctx.Annoncer(ed);

            while (true)
            {
                List<string> mots = MotsDOptions(wallType, points.Count);

                string invite = points.Count == 0 ? "Point de départ"
                                                  : (modeArc ? "Point suivant (arc)" : "Point suivant");

                // L'aperçu montre le mur AVEC SA LARGEUR, justification comprise : c'est
                // ce qui a été demandé à l'essai, et il passe par les mêmes règles que le
                // dessin final, donc ce qu'on voit est ce qu'on obtient.
                GuidesDessin.ApercuEpaisseur epaisseur = new GuidesDessin.ApercuEpaisseur
                {
                    Largeurs = largeurs.ToArray(),
                    LargeurCourante = largeur,
                    Just = justification,
                    Inverse = inverse
                };

                SaisiePoint.Resultat saisie = SaisiePoint.Demander(
                    ed, invite, mots, points.Count >= 2, points, bulges, ctx, modeArc,
                    epaisseur);

                if (saisie.Quoi == GuidesDessin.Issue.Terminer) break;   // Entrée = terminer
                if (saisie.Quoi == GuidesDessin.Issue.Annuler) return;

                if (saisie.Quoi == GuidesDessin.Issue.MotCle)
                {
                    string k = saisie.MotCle;

                    if (k == "Guides")
                    {
                        guides = ctx.Basculer(ed, db);
                        WallConfig.Guides = guides;
                        ctx.Annoncer(ed);
                        Resume(ed, largeur, justification, inverse, modeArc, guides,
                            MotsDOptions(wallType, points.Count));
                        continue;
                    }

                    if (k == "Type")
                    {
                        WallType suivant = MurRules.TypeSuivant(wallType);
                        if (suivant == wallType)
                        {
                            ed.WriteMessage("\n  "
                                + WallConfig.GetDisplayName(wallType)
                                + " n'entre pas dans le cycle des types.");
                            continue;
                        }

                        // La largeur du type suivant est celle qu'on y avait REGLEE :
                        // WallConfig tient cette memoire par type depuis l'origine.
                        double largeurDuType = WallConfig.GetWidth(suivant);
                        bool largeurChange = points.Count > 0
                            && Math.Abs(largeurDuType - largeur) > MurRules.TolerancePoint;
                        if (largeurChange)
                        {
                            ModeAlignement mode;
                            int cote;
                            if (!DemandeAlignement(ed, points, justification,
                                                   out mode, out cote)) continue;
                            changements.Add(new ChangementLargeur
                            {
                                SegIndex = points.Count - 1,
                                Alignement = mode,
                                Cote = cote
                            });
                        }

                        // Le type porte TOUT le mur : une entite, un calque. Le parametre
                        // est donc reaffecte, et le dessin final suivra.
                        wallType = suivant;
                        layerName = WallConfig.GetLayerName(wallType);
                        hauteur = WallConfig.GetHeight(wallType);
                        largeur = largeurDuType;

                        ed.WriteMessage("\n  " + WallConfig.GetDisplayName(wallType)
                            + " · calque " + layerName + " · hauteur " + hauteur + " m"
                            + (largeurChange
                               ? " · largeur " + (largeur * 100).ToString("0.#")
                                 + " cm a partir du prochain segment"
                               : ""));
                        if (!porteeDuTypeDite)
                        {
                            ed.WriteMessage("\n  " + MurRules.LeTypeChangeToutLeMur());
                            ed.WriteMessage("\n  "
                                + MurRules.LaMemoireDeLargeurEstParType());
                            porteeDuTypeDite = true;
                        }
                        Resume(ed, largeur, justification, inverse, modeArc, guides,
                            MotsDOptions(wallType, points.Count));
                        continue;
                    }

                    if (k == "DeuxFaces")
                    {
                        double w, mx, my;
                        string ditLaMesure;
                        if (!DemandeDeuxFaces(ed, out w, out mx, out my,
                                              out ditLaMesure)) continue;

                        largeur = w;
                        WallConfig.SetWidth(wallType, w);
                        // L'app force l'axe : le depart EST le milieu des deux faces,
                        // donc le trace cliqué est l'axe du mur, par construction.
                        justification = Justification.Axe;
                        WallConfig.Justification = justification;
                        points.Add(new Point3d(mx, my, 0));

                        ed.WriteMessage("\n  " + ditLaMesure);
                        ed.WriteMessage("\n  Depart pose au milieu des deux faces,"
                            + " justification forcee sur l'AXE.");
                        ed.WriteMessage("\n  "
                            + MurRules.PourquoiDeuxFacesAvantLePremierPoint());
                        Resume(ed, largeur, justification, inverse, modeArc, guides,
                            MotsDOptions(wallType, points.Count));
                        continue;
                    }

                    if (k == "Justification")
                    {
                        justification = MurRules.Suivante(justification);
                        WallConfig.Justification = justification;
                        Resume(ed, largeur, justification, inverse, modeArc, guides,
                            MotsDOptions(wallType, points.Count));
                    }
                    else if (k == "Inverser")
                    {
                        inverse = !inverse;
                        WallConfig.Inverse = inverse;
                        Resume(ed, largeur, justification, inverse, modeArc, guides,
                            MotsDOptions(wallType, points.Count));
                    }
                    else if (k == "Arc")
                    {
                        modeArc = !modeArc;
                        ed.WriteMessage(modeArc
                            ? "\n  Mode ARC : chaque point suivant trace un arc TANGENT au"
                              + " segment précédent (le premier demande un point intermédiaire)."
                            : "\n  Mode DROIT.");
                        Resume(ed, largeur, justification, inverse, modeArc, guides,
                            MotsDOptions(wallType, points.Count));
                    }
                    else if (k == "Fermer")
                    {
                        ferme = true;
                        break;
                    }
                    else if (k == "Undo")
                    {
                        if (points.Count > 0)
                        {
                            points.RemoveAt(points.Count - 1);
                            if (largeurs.Count > points.Count - 1 && largeurs.Count > 0)
                            {
                                largeurs.RemoveAt(largeurs.Count - 1);
                            }
                            if (bulges.Count > points.Count - 1 && bulges.Count > 0)
                            {
                                bulges.RemoveAt(bulges.Count - 1);
                            }
                            // Un changement qui portait sur le segment retiré n'a plus
                            // d'objet : le laisser décalerait le mur sans segment à décaler.
                            changements.RemoveAll(c => c.SegIndex >= Math.Max(0, points.Count - 1) + 1);
                            ed.WriteMessage($"\n  {points.Count} point(s) restant(s).");
                        }
                    }
                    else if (k == "Largeur")
                    {
                        double nouvelle;
                        if (!DemandeLargeur(ed, largeur, out nouvelle)) continue;

                        if (points.Count == 0)
                        {
                            // Avant le premier point : rien à raccorder.
                            largeur = nouvelle;
                            Resume(ed, largeur, justification, inverse, modeArc, guides,
                            MotsDOptions(wallType, points.Count));
                        }
                        else
                        {
                            ModeAlignement mode;
                            int cote;
                            if (!DemandeAlignement(ed, points, justification, out mode, out cote)) continue;

                            largeur = nouvelle;
                            changements.Add(new ChangementLargeur
                            {
                                SegIndex = points.Count - 1,
                                Alignement = mode,
                                Cote = cote
                            });
                            ed.WriteMessage($"\n  Largeur {largeur * 100:0.#} cm à partir du prochain segment"
                                + $" · {LibelleAlignement(mode, cote)}.");
                        }
                    }
                    continue;
                }

                Point3d p = saisie.Point;

                // Ce que les aides ont fait, dit en clair : un point qui saute sans
                // explication est pire qu'un point qui ne saute pas.
                string ditAides = GuidesRules.Libelle(saisie.Ajust);
                if (ditAides != null) ed.WriteMessage("\n  ↳ " + ditAides);

                if (points.Count > 0 && points[points.Count - 1].DistanceTo(p) < MurRules.TolerancePoint)
                {
                    ed.WriteMessage("\n  Point confondu avec le précédent, ignoré.");
                    continue;
                }

                // Bulge du segment qui s'ouvre. En mode ARC il est TANGENT au segment
                // précédent — c'est ce qui enchaîne les courbes sans cassure. Le PREMIER
                // segment n'a pas de tangente à hériter : on demande alors un point
                // intermédiaire, et l'arc passe par les trois points.
                double bulge = 0;
                if (modeArc)
                {
                    string motifArc;
                    if (!SaisiePoint.BulgeModeArc(ed, points, bulges, p, out bulge, out motifArc)) continue;
                    if (motifArc != null) ed.WriteMessage("\n  " + motifArc);
                }

                // Un virage plus serré que la demi-largeur : la face intérieure du mur
                // se recouperait, il n'existe pas de contour. Autant le refuser à la
                // saisie, où l'utilisateur peut encore viser plus large.
                if (Math.Abs(bulge) >= MurArc.EpsBulge)
                {
                    Point3d prec = points[points.Count - 1];
                    double rayon = MurArc.RayonArc(prec.X, prec.Y, p.X, p.Y, bulge);
                    if (rayon <= largeur / 2.0)
                    {
                        ed.WriteMessage($"\n  Rayon {rayon:0.###} m ≤ demi-largeur"
                            + $" {largeur / 2.0:0.###} m : la face intérieure se recouperait."
                            + " Point refusé.");
                        continue;
                    }
                }

                // Contrôle de l'angle au sommet : un repli sur soi-même rend le contour
                // faux, autant le refuser à la saisie. Il ne vaut qu'entre deux segments
                // DROITS — un arc tangent est lisse par construction, et l'angle de sa
                // corde ne dit rien de la géométrie réelle.
                bool precDroit = bulges.Count == 0 || Math.Abs(bulges[bulges.Count - 1]) < MurArc.EpsBulge;
                if (points.Count >= 2 && Math.Abs(bulge) < MurArc.EpsBulge && precDroit)
                {
                    Point3d a = points[points.Count - 2];
                    Point3d b = points[points.Count - 1];
                    if (MurRules.AngleTropAigu(a.X, a.Y, b.X, b.Y, p.X, p.Y))
                    {
                        ed.WriteMessage($"\n  Angle inférieur à {MurRules.AngleSommetMinDeg}° :"
                            + " le raccord se replierait sur lui-même. Point refusé.");
                        continue;
                    }
                }

                // LE PREMIER POINT S'ACCROCHE TOUT DE SUITE. Amené à la fin, il
                // faisait mentir l'aperçu : on dessinait un mur partant du clic, et on
                // en obtenait un partant de l'axe du mur rencontré. Accroché ici, tout
                // ce qui suit — l'aperçu, les guides, la longueur affichée — porte sur
                // le point réel.
                if (points.Count == 0)
                {
                    Point3d accroche;
                    string ditJonctionDebut;
                    if (MurJonction.AccrocherPoint(db, wallType, p, out accroche,
                                                   out ditJonctionDebut))
                    {
                        p = accroche;
                        ed.WriteMessage("\n  Jonction : " + ditJonctionDebut);
                    }
                }

                points.Add(p);
                if (points.Count >= 2)
                {
                    largeurs.Add(largeur);
                    bulges.Add(bulge);
                }
            }

            if (ferme && points.Count >= 3)
            {
                // Le segment de fermeture est toujours droit : on n'a pas demandé d'arc
                // pour lui.
                points.Add(points[0]);
                largeurs.Add(largeur);
                bulges.Add(0);
            }

            if (points.Count < 2 || largeurs.Count == 0)
            {
                ed.WriteMessage("\nAu moins 2 points sont nécessaires.");
                return;
            }

            // ── JONCTION : les bouts rejoignent l'axe du mur qu'ils touchent ────
            // C'est ce que font les logiciels de bâtiment, et c'est ce qui manquait :
            // un mur se raccorde par son AXE, pas par ses faces. Sans cela, un clic à
            // deux centimètres près laissait un interstice ou un dépassement, et la
            // fusion n'avait rien à unir puisque les deux corps ne se touchaient pas.
            MurJonction.Bilan jonction = MurJonction.AccrocherLesBouts(db, points, wallType);
            if (jonction.Accroches > 0)
            {
                foreach (string d in jonction.Details) ed.WriteMessage("\n  Jonction : " + d);
            }

            // Découpage en tronçons de largeur constante, chacun avec son axe décalé
            // selon la justification et le cumul des changements de largeur.
            double[] plat = new double[points.Count * 2];
            for (int i = 0; i < points.Count; i++)
            {
                plat[2 * i] = points[i].X;
                plat[2 * i + 1] = points[i].Y;
            }
            List<MurRules.Troncon> troncons = MurRules.DecouperTroncons(
                plat, bulges, largeurs, changements, justification, inverse);
            if (troncons == null || troncons.Count == 0)
            {
                ed.WriteMessage("\nTracé inexploitable (segment de longueur nulle).");
                return;
            }

            // Les patchs qui comblent l'encoche en V à chaque changement de largeur dans
            // un angle. Aucun sur un alignement droit : il n'y a rien à combler.
            List<double[]> patchs = MurRules.PatchsDeRaccord(troncons);

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    LayerTable lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
                    if (!lt.Has(layerName))
                    {
                        lt.UpgradeOpen();
                        LayerTableRecord ltr = new LayerTableRecord
                        {
                            Name = layerName,
                            Color = WallConfig.GetColor(wallType)
                        };
                        lt.Add(ltr);
                        tr.AddNewlyCreatedDBObject(ltr, true);
                    }

                    int nbContours, nbReplis;
                    int nbRemplissages;
                    List<ObjectId> poses = new List<ObjectId>();
                    MurDessin.Dessiner(tr, db, btr, troncons, patchs, layerName,
                                       wallType, hauteur, out nbContours, out nbReplis,
                                       out nbRemplissages, poses);

                    // LA FUSION. Elle unit les contours de ce mur entre eux ET avec les
                    // murs du MEME type deja au dessin qu'ils touchent : c'est elle qui
                    // ferme l'angle, parce qu'il n'y a plus deux bords mais un seul.
                    // Si elle echoue, rien n'est efface et le mur reste tel que pose.
                    int unis, bouclesFusion;
                    string ditFusion;
                    if (MurFusion.Fusionner(tr, db, btr, poses, wallType, layerName,
                                            largeur, hauteur,
                                            WallConfig.GetHatchLayerName(wallType),
                                            WallConfig.Remplissage,
                                            out unis, out bouclesFusion, out ditFusion))
                    {
                        ed.WriteMessage("\n  Fusion : " + ditFusion);
                    }
                    else if (ditFusion != null)
                    {
                        ed.WriteMessage("\n  Fusion : " + ditFusion);
                    }

                    tr.Commit();

                    WallConfig.SetWidth(wallType, largeur);

                    bool largeurVariable = false;
                    foreach (double w in largeurs)
                    {
                        if (Math.Abs(w - largeurs[0]) > 1e-9) { largeurVariable = true; break; }
                    }

                    ed.WriteMessage($"\n✓ {nbContours} contour(s) de mur sur « {layerName} »"
                        + (nbReplis > 0 ? $" (+ {nbReplis} rectangle(s) de repli)" : "")
                        + (patchs.Count > 0 ? $" + {patchs.Count} patch(s) de raccord" : "")
                        + $" · justification : {MurRules.Libelle(justification)}"
                        + (inverse ? " (inversée)" : "")
                        + (largeurVariable ? $" · {troncons.Count} tronçons" : $" · {largeurs[0] * 100:0.#} cm"));

                    string calqueHachure = WallConfig.GetHatchLayerName(wallType);
                    if (nbRemplissages > 0)
                    {
                        ed.WriteMessage($"\n  {nbRemplissages} remplissage(s)"
                            + $" {HachureMurRules.Libelle(WallConfig.Remplissage)} sur"
                            + $" « {calqueHachure} » — gèle ce calque pour voir ce qui passe"
                            + " sous le mur.");
                    }
                    else if (HachureMurRules.Remplit(WallConfig.Remplissage))
                    {
                        ed.WriteMessage("\n  ⚠ Aucun remplissage posé : le dessin a refusé la"
                            + " hachure (contour qui se recoupe). Le mur est dessiné, son"
                            + " épaisseur n'est pas remplie.");
                    }
                }
                catch (System.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }


        /// <summary>
        /// `[F]2Faces` de l'app, ici `[D]euxFaces` : deux désignations qui donnent
        /// l'épaisseur d'un mur existant, et le milieu comme point de départ.
        ///
        /// La PREMIÈRE face se désigne de préférence par son **arête** : AutoCAD rend
        /// alors la courbe, dont la tangente au point le plus proche donne la direction
        /// de la face — et la largeur devient la distance **perpendiculaire**, comme
        /// `widthBetweenFaces(p1, p2, faceDir)` de l'app. Sans arête désignée, c'est la
        /// distance des deux points, et le mode le dit.
        /// </summary>
        private static bool DemandeDeuxFaces(Editor ed, out double largeur,
                                             out double mx, out double my,
                                             out string ditLaMesure)
        {
            largeur = 0; mx = 0; my = 0; ditLaMesure = null;

            Point3d p1;
            double dirX = 0, dirY = 0;
            bool perpendiculaire = false;

            PromptEntityOptions peo = new PromptEntityOptions(
                "\nPremière face : désignez son ARÊTE (ou Entrée pour cliquer un point): ");
            peo.SetRejectMessage("\n  Désignez une ligne, une polyligne ou un arc.");
            peo.AddAllowedClass(typeof(Curve), false);
            peo.AllowNone = true;
            PromptEntityResult per = ed.GetEntity(peo);

            if (per.Status == PromptStatus.OK)
            {
                Document docA = Application.DocumentManager.MdiActiveDocument;
                using (Transaction tr = docA.Database.TransactionManager.StartTransaction())
                {
                    Curve c = tr.GetObject(per.ObjectId, OpenMode.ForRead) as Curve;
                    if (c == null) { tr.Abort(); return false; }
                    Point3d surLaFace = c.GetClosestPointTo(per.PickedPoint, false);
                    Vector3d t = c.GetFirstDerivative(surLaFace);
                    p1 = surLaFace;
                    dirX = t.X; dirY = t.Y;
                    perpendiculaire = t.Length > 1e-9;
                    tr.Commit();
                }
            }
            else if (per.Status == PromptStatus.None)
            {
                PromptPointResult r1 = ed.GetPoint("\nPoint sur la première face: ");
                if (r1.Status != PromptStatus.OK) return false;
                p1 = r1.Value;
            }
            else return false;

            PromptPointOptions po = new PromptPointOptions(
                "\nPoint sur la face OPPOSÉE: ");
            po.UseBasePoint = true;
            po.BasePoint = p1;
            po.UseDashedLine = true;
            PromptPointResult r2 = ed.GetPoint(po);
            if (r2.Status != PromptStatus.OK) return false;

            double w = MurRules.LargeurEntreFaces(p1.X, p1.Y, r2.Value.X, r2.Value.Y,
                                                  dirX, dirY);
            if (!MurRules.LargeurValide(w))
            {
                ed.WriteMessage("\n  " + (w * 100).ToString("0.##")
                    + " cm : en dessous du minimum de "
                    + (MurRules.LargeurMin * 100).ToString("0.##")
                    + " cm. Rien n'est pose.");
                return false;
            }

            MurRules.MilieuDesFaces(p1.X, p1.Y, r2.Value.X, r2.Value.Y, out mx, out my);
            largeur = w;
            ditLaMesure = "Largeur " + (w * 100).ToString("0.#") + " cm, mesuree "
                + (perpendiculaire
                   ? "PERPENDICULAIREMENT a l'arete designee"
                   : "entre les deux points (aucune arete designee : la mesure vaut ce"
                     + " que vaut la visee)")
                + ".";
            return true;
        }

        /// <summary>
        /// Les options offertes à cet instant — **déléguées à la couche pure**, qui en
        /// décide et que le banc rejoue. L'invite et le rappel d'état partagent cette
        /// seule source : l'audit avait trouvé un rappel qui promettait `[T]ype` sur un
        /// muret et `[D]euxFaces` après le premier point.
        /// </summary>
        private static List<string> MotsDOptions(WallType wallType, int nbPoints)
        {
            return MurRules.OptionsDuTrace(wallType, nbPoints);
        }

        /// <summary>Rappelle l'état courant après chaque bascule d'option.</summary>
        private static void Resume(Editor ed, double largeur, Justification justification,
                                   bool inverse, bool modeArc, bool guides,
                                   List<string> mots)
        {
            ed.WriteMessage($"\n  Largeur {largeur * 100:0.#} cm · justification {MurRules.Libelle(justification)}"
                + (inverse ? " (inversée)" : "")
                + (modeArc ? " · ARC" : "")
                + (guides ? " · guides" : "")
                + "  " + MurRules.Raccourcis(mots));
        }

        /// <summary>Saisie d'une largeur, refusée en dessous de <see cref="MurRules.LargeurMin"/>.</summary>
        private static bool DemandeLargeur(Editor ed, double actuelle, out double largeur)
        {
            largeur = actuelle;
            PromptDoubleOptions opts = new PromptDoubleOptions("\nNouvelle largeur [m]: ")
            {
                DefaultValue = actuelle,
                UseDefaultValue = true,
                AllowNegative = false,
                AllowZero = false
            };
            PromptDoubleResult res = ed.GetDouble(opts);
            if (res.Status != PromptStatus.OK) return false;
            if (!MurRules.LargeurValide(res.Value))
            {
                ed.WriteMessage($"\n  Largeur minimale {MurRules.LargeurMin * 100:0.#} cm. Inchangée.");
                return false;
            }
            largeur = res.Value;
            return true;
        }

        /// <summary>
        /// Quelle face reste affleurante au changement de largeur. Trois réponses, comme
        /// dans l'app : un CLIC du côté voulu (le plus direct — on montre la face qui ne
        /// doit pas bouger), [A]xe pour épaissir symétriquement, ou Entrée pour reconduire
        /// la justification courante.
        /// </summary>
        private static bool DemandeAlignement(Editor ed, List<Point3d> points,
                                              Justification justification,
                                              out ModeAlignement mode, out int cote)
        {
            mode = ModeAlignement.Axe;
            cote = 0;

            Point3d dernier = points[points.Count - 1];
            PromptPointOptions opts = new PromptPointOptions(
                "\nCôté affleurant : clic du côté voulu, [A]xe, ou Entrée pour reconduire");
            opts.Keywords.Add("Axe");
            opts.AllowNone = true;
            opts.UseBasePoint = true;
            opts.BasePoint = dernier;
            opts.UseDashedLine = true;

            PromptPointResult res = ed.GetPoint(opts);

            if (res.Status == PromptStatus.None)
            {
                // Reconduire : la justification globale décide.
                if (justification == Justification.Ext) mode = ModeAlignement.Ext;
                else if (justification == Justification.Int) mode = ModeAlignement.Int;
                else mode = ModeAlignement.Axe;
                return true;
            }
            if (res.Status == PromptStatus.Keyword)
            {
                mode = ModeAlignement.Axe;
                return true;
            }
            if (res.Status != PromptStatus.OK) return false;

            // Direction du dernier segment posé : c'est par rapport à elle que « le côté »
            // a un sens.
            Point3d avant = points.Count >= 2 ? points[points.Count - 2] : dernier;
            double dirX = dernier.X - avant.X, dirY = dernier.Y - avant.Y;
            cote = MurRules.CoteClique(dirX, dirY, res.Value.X - dernier.X, res.Value.Y - dernier.Y);

            if (cote == 0)
            {
                ed.WriteMessage("\n  Clic sur l'axe : les axes seront alignés.");
                mode = ModeAlignement.Axe;
                return true;
            }
            mode = ModeAlignement.Cote;
            return true;
        }

        private static string LibelleAlignement(ModeAlignement mode, int cote)
        {
            if (mode == ModeAlignement.Cote) return cote > 0 ? "côté gauche affleurant" : "côté droit affleurant";
            if (mode == ModeAlignement.Ext) return "face extérieure affleurante";
            if (mode == ModeAlignement.Int) return "face intérieure affleurante";
            return "axes alignés";
        }

        // PolyligneFermee et le rectangle par segment ont demenage dans MurDessin :
        // la commande d'offset doit poser un mur exactement comme la commande de trace,
        // et deux chemins de dessin pour le meme objet finissent par diverger.

        internal static void AddWallXData(Transaction tr, Database db, Polyline pline,
                                          WallType wallType, double width, double height,
                                          IList<double> axePlat)
        {
            AddWallXData(tr, db, pline, wallType, width, height, axePlat, null);
        }

        /// <summary>
        /// Même chose, pour un mur qui peut être COURBE.
        ///
        /// Les bulges voyagent dans le **Z des sommets de l'axe** : le Z du sommet `i`
        /// porte le bulge du segment `i → i+1`, et celui du dernier sommet est inutilisé.
        /// C'est la convention d'un sommet de polyligne AutoCAD, et elle a deux vertus
        /// ici : l'axe reste une simple liste de points 1010, et un mur enregistré par
        /// une version antérieure a des Z nuls, donc des bulges nuls — c'est-à-dire la
        /// bonne valeur pour un mur droit. Rien à migrer.
        /// </summary>
        internal static void AddWallXData(Transaction tr, Database db, Polyline pline,
                                          WallType wallType, double width, double height,
                                          IList<double> axePlat, IList<double> bulges)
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
                new TypedValue((int)DxfCode.ExtendedDataAsciiString, wallType.ToString()),
                new TypedValue((int)DxfCode.ExtendedDataReal, width),
                new TypedValue((int)DxfCode.ExtendedDataReal, height)
            };
            if (axePlat != null)
            {
                for (int i = 0; i + 1 < axePlat.Count; i += 2)
                {
                    int seg = i / 2;
                    double b = bulges != null && seg < bulges.Count ? bulges[seg] : 0;
                    vals.Add(new TypedValue((int)DxfCode.ExtendedDataXCoordinate,
                                            new Point3d(axePlat[i], axePlat[i + 1], b)));
                }
            }

            using (ResultBuffer rb = new ResultBuffer(vals.ToArray()))
            {
                pline.XData = rb;
            }
        }

        /// <summary>Nom d'application des XData de mur.</summary>
        internal const string XDataApp = "AUTOCADEXT_WALL";

        /// <summary>
        /// Relit les XData d'un mur. Rend faux si l'entité n'en porte pas — un mur
        /// dessiné avant cette version, ou une polyligne quelconque.
        /// </summary>
        internal static bool LireXData(Entity ent, out WallType type, out double largeur,
                                       out double hauteur, out List<double> axePlat)
        {
            List<double> bulges;
            return LireXData(ent, out type, out largeur, out hauteur, out axePlat, out bulges);
        }

        /// <summary>
        /// Même relecture, en rendant aussi les BULGES de l'axe — un bulge par segment,
        /// lus dans le Z des sommets (voir <see cref="AddWallXData"/>). Un mur droit, ou
        /// enregistré par une version antérieure, rend des bulges tous nuls.
        /// </summary>
        internal static bool LireXData(Entity ent, out WallType type, out double largeur,
                                       out double hauteur, out List<double> axePlat,
                                       out List<double> bulges)
        {
            type = WallType.GroundFloor;
            largeur = 0;
            hauteur = 0;
            axePlat = new List<double>();
            bulges = new List<double>();
            if (ent == null) return false;

            using (ResultBuffer rb = ent.GetXDataForApplication(XDataApp))
            {
                if (rb == null) return false;
                int reels = 0;
                bool typeLu = false;
                foreach (TypedValue tv in rb)
                {
                    if (tv.TypeCode == (short)DxfCode.ExtendedDataAsciiString && !typeLu)
                    {
                        WallType t;
                        if (Enum.TryParse(Convert.ToString(tv.Value), out t)) { type = t; typeLu = true; }
                    }
                    else if (tv.TypeCode == (short)DxfCode.ExtendedDataReal)
                    {
                        double v = Convert.ToDouble(tv.Value);
                        if (reels == 0) largeur = v;
                        else if (reels == 1) hauteur = v;
                        reels++;
                    }
                    else if (tv.TypeCode == (short)DxfCode.ExtendedDataXCoordinate)
                    {
                        Point3d p = (Point3d)tv.Value;
                        axePlat.Add(p.X);
                        axePlat.Add(p.Y);
                        bulges.Add(p.Z);
                    }
                }
            }
            // Le Z du DERNIER sommet n'ouvre aucun segment : il n'y a qu'un bulge de
            // moins que de sommets.
            if (bulges.Count > 0) bulges.RemoveAt(bulges.Count - 1);

            // **L'AXE EST FACULTATIF**, et cette ligne a coûté la fusion de tous les
            // murs à partir du deuxième. Un mur FUSIONNÉ n'a pas d'axe — l'union de
            // plusieurs murs n'en a pas un seul —, et exiger l'axe ici le rendait
            // invisible à tout le reste : ni la fusion ni la jonction ne le voyaient
            // plus, donc le troisième mur n'avait plus rien à quoi s'unir.
            //
            // Ce que cette relecture répond, c'est « est-ce un mur à moi ? ». La
            // présence de l'axe est une AUTRE question, et chaque appelant se la pose :
            // `OUVERTURE` refuse de percer sans axe, `OFFSETAROD` retombe sur le
            // contour, la fusion et la jonction n'en ont pas besoin.
            return largeur > 0;
        }
    }
}
