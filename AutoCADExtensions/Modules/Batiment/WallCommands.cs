using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using System;
using System.Collections.Generic;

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

        [CommandMethod("CLOISON")]
        public void CreatePartition()
        {
            CreateWall(WallType.Partition);
        }

        [CommandMethod("MURCONFIG")]
        public void ConfigureWall()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Editor ed = doc.Editor;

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

            ed.WriteMessage("\n✓ Configuration enregistrée:");
            ed.WriteMessage($"\n  Largeur: {WallConfig.DefaultWidth * 100} cm");
            ed.WriteMessage($"\n  Hauteur: {WallConfig.DefaultHeight} m\n");
        }

        /// <summary>
        /// Trace un mur. Pendant la saisie des points, cinq options restent accessibles
        /// sans quitter la commande — c'est le geste de l'outil Mur de l'app, ramené à la
        /// ligne de commande AutoCAD :
        ///
        ///   [L]argeur   change la largeur POUR LES SEGMENTS SUIVANTS, puis demande
        ///               quelle face reste affleurante (un clic du côté voulu, ou [A]xe,
        ///               ou Entrée pour reconduire la justification courante) ;
        ///   [J]ustif    cycle axe -> face extérieure -> face intérieure ;
        ///   [I]nverser  échange les deux faces ;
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

            ed.WriteMessage($"\n=== Création de {WallConfig.GetDisplayName(wallType)} ===");
            ed.WriteMessage($"\nCalque : {layerName} | hauteur {hauteur} m");
            Resume(ed, largeur, justification, inverse, false);

            List<Point3d> points = new List<Point3d>();
            // Une largeur PAR SEGMENT : c'est ce qui permet de la changer en route.
            List<double> largeurs = new List<double>();
            List<ChangementLargeur> changements = new List<ChangementLargeur>();
            // Un bulge PAR SEGMENT, en parallele de `largeurs` : c'est ce qui porte les
            // murs courbes. 0 = segment droit.
            List<double> bulges = new List<double>();
            bool modeArc = false;
            bool ferme = false;

            while (true)
            {
                PromptPointOptions ppo = new PromptPointOptions(
                    points.Count == 0 ? "\nPoint de départ"
                                      : (modeArc ? "\nPoint suivant (arc)" : "\nPoint suivant"));
                ppo.Keywords.Add("Largeur");
                ppo.Keywords.Add("Justification");
                ppo.Keywords.Add("Inverser");
                ppo.Keywords.Add("Arc");
                if (points.Count >= 3) ppo.Keywords.Add("Fermer");
                if (points.Count >= 1) ppo.Keywords.Add("Undo");
                ppo.AllowNone = points.Count >= 2;

                if (points.Count > 0)
                {
                    ppo.UseBasePoint = true;
                    ppo.BasePoint = points[points.Count - 1];
                    ppo.UseDashedLine = true;
                }

                PromptPointResult ppr = ed.GetPoint(ppo);

                if (ppr.Status == PromptStatus.None) break;          // Entrée = terminer

                if (ppr.Status == PromptStatus.Keyword)
                {
                    string k = ppr.StringResult;

                    if (k == "Justification")
                    {
                        justification = MurRules.Suivante(justification);
                        WallConfig.Justification = justification;
                        Resume(ed, largeur, justification, inverse, modeArc);
                    }
                    else if (k == "Inverser")
                    {
                        inverse = !inverse;
                        WallConfig.Inverse = inverse;
                        Resume(ed, largeur, justification, inverse, modeArc);
                    }
                    else if (k == "Arc")
                    {
                        modeArc = !modeArc;
                        ed.WriteMessage(modeArc
                            ? "\n  Mode ARC : chaque point suivant trace un arc TANGENT au"
                              + " segment précédent (le premier demande un point intermédiaire)."
                            : "\n  Mode DROIT.");
                        Resume(ed, largeur, justification, inverse, modeArc);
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
                            Resume(ed, largeur, justification, inverse, modeArc);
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

                if (ppr.Status != PromptStatus.OK) return;

                Point3d p = ppr.Value;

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
                if (modeArc && points.Count >= 1)
                {
                    Point3d prec = points[points.Count - 1];
                    if (points.Count >= 2)
                    {
                        Point3d avant = points[points.Count - 2];
                        double bulgePrec = bulges.Count >= 1 ? bulges[bulges.Count - 1] : 0;
                        double tangente = MurArc.TangenteFin(avant.X, avant.Y, prec.X, prec.Y, bulgePrec);
                        bulge = MurArc.BulgeTangent(prec.X, prec.Y, tangente, p.X, p.Y);
                        if (Math.Abs(bulge) < MurArc.EpsBulge)
                        {
                            ed.WriteMessage("\n  Point à plus de 165° de la tangente : l'arc se"
                                + " replierait en boucle, le segment est tracé droit.");
                        }
                    }
                    else
                    {
                        PromptPointOptions pmo = new PromptPointOptions("\nPoint intermédiaire sur l'arc")
                        {
                            UseBasePoint = true,
                            BasePoint = prec,
                            UseDashedLine = true
                        };
                        PromptPointResult pmr = ed.GetPoint(pmo);
                        if (pmr.Status != PromptStatus.OK) continue;
                        bulge = MurArc.BulgeTroisPoints(prec.X, prec.Y, pmr.Value.X, pmr.Value.Y, p.X, p.Y);
                        if (Math.Abs(bulge) < MurArc.EpsBulge)
                        {
                            ed.WriteMessage("\n  Les trois points sont alignés : segment tracé droit.");
                        }
                    }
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
                    MurDessin.Dessiner(tr, db, btr, troncons, patchs, layerName,
                                       wallType, hauteur, out nbContours, out nbReplis);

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
                }
                catch (System.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        /// <summary>Rappelle l'état courant après chaque bascule d'option.</summary>
        private static void Resume(Editor ed, double largeur, Justification justification,
                                   bool inverse, bool modeArc)
        {
            ed.WriteMessage($"\n  Largeur {largeur * 100:0.#} cm · justification {MurRules.Libelle(justification)}"
                + (inverse ? " (inversée)" : "")
                + (modeArc ? " · ARC" : "")
                + "  [L]argeur [J]ustification [I]nverser [A]rc [F]ermer [U]ndo");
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
            return largeur > 0 && axePlat.Count >= 4;
        }
    }
}
