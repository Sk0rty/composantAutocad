using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using AutoCADExtensions.Modules.Batiment;
using System;
using System.Collections.Generic;

namespace AutoCADExtensions.Modules
{
    /// <summary>
    /// `CLOTURE` et `BORDURE` — les deux natures d'aménagement extérieur qui ne se
    /// dessinent **pas** comme un mur.
    ///
    /// L'app les rend en AXE SIMPLE, pas en contour à deux faces
    /// (`_clotureOf` / `_bordureOf` de `arod-elemlin-render.js`) :
    ///
    ///   • une **clôture** est un axe et des poteaux. Son épaisseur de 5 cm sert au
    ///     repérage, pas à dessiner deux faces — un grillage n'a pas d'épaisseur sur un
    ///     plan ;
    ///   • une **bordure** est un axe, un **côté de chute** décalé de son épaisseur, et
    ///     son type écrit au milieu.
    ///
    /// Le **muret**, lui, se dessine bien comme un mur : il est donc dans `WallCommands`
    /// (commande `MURET`), ce qui lui donne gratuitement contour en onglet, arcs,
    /// justification, largeur en cours de tracé et guides.
    ///
    /// Les trois vont sur `A800-AMENAGEMENT EXTERIEUR`, le calque vers lequel l'app
    /// exporte déjà ces natures.
    /// </summary>
    public class AmenagementCommands
    {
        [CommandMethod("CLOTURE")]
        public void TracerCloture()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            double espacement = DemandeEspacement(ed);
            if (espacement <= 0) return;

            ed.WriteMessage($"\n=== Clôture · h {AmenagementRules.Hauteur(NatureAmenagement.Cloture)} m"
                + $" · {AmenagementRules.Materiau(NatureAmenagement.Cloture)}"
                + $" · poteaux tous les {espacement:0.##} m ===");
            ed.WriteMessage($"\nCalque : {AmenagementRules.Calque}");

            List<double> pts; List<double> bulges; bool ferme;
            if (!SaisirTrace(ed, db, "Clôture", out pts, out bulges, out ferme)) return;

            double[] poteaux = AmenagementRules.PositionsPoteaux(pts, bulges, espacement, ferme);

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);
                    CreerCalque(tr, db, AmenagementRules.Calque);

                    Polyline axe = Polyligne(pts, bulges, ferme);
                    axe.Layer = AmenagementRules.Calque;
                    btr.AppendEntity(axe);
                    tr.AddNewlyCreatedDBObject(axe, true);
                    EcrireXData(tr, db, axe, NatureAmenagement.Cloture,
                                AmenagementRules.Epaisseur(NatureAmenagement.Cloture),
                                AmenagementRules.Hauteur(NatureAmenagement.Cloture), null);

                    // Un cercle par poteau, du rayon de l'app (4 cm).
                    for (int i = 0; i + 1 < poteaux.Length; i += 2)
                    {
                        Circle c = new Circle();
                        c.SetDatabaseDefaults();
                        c.Center = new Point3d(poteaux[i], poteaux[i + 1], 0);
                        c.Radius = AmenagementRules.RayonPoteau;
                        c.Normal = Vector3d.ZAxis;
                        c.Layer = AmenagementRules.Calque;
                        btr.AppendEntity(c);
                        tr.AddNewlyCreatedDBObject(c, true);
                    }

                    tr.Commit();
                    ed.WriteMessage($"\n✓ Clôture de {MurArc.LongueurChemin(pts, bulges):0.##} m"
                        + $" · {poteaux.Length / 2} poteau(x) de r {AmenagementRules.RayonPoteau} m"
                        + $" · « {AmenagementRules.Calque} »");
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        [CommandMethod("BORDURE")]
        public void TracerBordure()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            TypeBordure type = DemandeTypeBordure(ed);
            if (type == null) return;

            ed.WriteMessage($"\n=== {type.Libelle} · ép. {type.Epaisseur} m"
                + $" · h {type.Hauteur} m ===");
            ed.WriteMessage($"\nCalque : {AmenagementRules.Calque}");

            List<double> pts; List<double> bulges; bool ferme;
            if (!SaisirTrace(ed, db, "Bordure", out pts, out bulges, out ferme)) return;

            // Le côté de chute : celui vers lequel la bordure descend. Un clic suffit, et
            // c'est le segment le plus proche qui décide — comme pour OFFSETAROD.
            int cote = 0;
            PromptPointOptions ppo = new PromptPointOptions(
                "\nClique du côté de la CHUTE (Entrée = aucun côté)") { AllowNone = true };
            PromptPointResult ppr = ed.GetPoint(ppo);
            if (ppr.Status == PromptStatus.OK)
            {
                CoteDuClic c = OffsetRules.CoteDuPoint(pts, ppr.Value.X, ppr.Value.Y);
                if (c != null) cote = c.Cote;
            }

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);
                    CreerCalque(tr, db, AmenagementRules.Calque);

                    Polyline axe = Polyligne(pts, bulges, ferme);
                    axe.Layer = AmenagementRules.Calque;
                    btr.AppendEntity(axe);
                    tr.AddNewlyCreatedDBObject(axe, true);
                    EcrireXData(tr, db, axe, NatureAmenagement.Bordure,
                                type.Epaisseur, type.Hauteur, type.Code);

                    // Le côté de chute, décalé de l'épaisseur du type — par le même offset
                    // que les murs courbes, donc les arcs restent concentriques.
                    int nbChute = 0;
                    if (cote != 0)
                    {
                        Chemin dec = MurArc.Offset(pts, bulges, type.Epaisseur * cote);
                        if (dec != null)
                        {
                            Polyline chute = Polyligne(dec.Pts, dec.Bulges, ferme);
                            chute.Layer = AmenagementRules.Calque;
                            btr.AppendEntity(chute);
                            tr.AddNewlyCreatedDBObject(chute, true);
                            nbChute = 1;
                        }
                        else
                        {
                            ed.WriteMessage("\n  Côté de chute impossible : un virage est plus"
                                + " serré que l'épaisseur de la bordure.");
                        }
                    }

                    // Le type, écrit au MILIEU du tracé développé, comme dans l'app.
                    double mx, my;
                    bool plafonne;
                    string poseTexte = "aucune étiquette";
                    if (MurArc.PointSurChemin(pts, bulges, MurArc.LongueurChemin(pts, bulges) / 2.0,
                                              out mx, out my, out plafonne))
                    {
                        DBText txt = new DBText();
                        txt.SetDatabaseDefaults();
                        txt.Layer = AmenagementRules.Calque;
                        // Hauteur des observations : c'est la seule hauteur de texte du
                        // gabarit qui convienne à une annotation courte d'élément.
                        txt.Height = DefautRules.HauteurTexte;
                        txt.TextString = type.Code;
                        txt.Position = new Point3d(mx, my, 0);
                        txt.HorizontalMode = TextHorizontalMode.TextCenter;
                        txt.VerticalMode = TextVerticalMode.TextVerticalMid;
                        txt.AlignmentPoint = new Point3d(mx, my, 0);
                        btr.AppendEntity(txt);
                        tr.AddNewlyCreatedDBObject(txt, true);
                        poseTexte = "type « " + type.Code + " » au milieu";
                    }

                    tr.Commit();
                    ed.WriteMessage($"\n✓ {type.Libelle} de"
                        + $" {MurArc.LongueurChemin(pts, bulges):0.##} m · {poseTexte}"
                        + (nbChute > 0 ? " · côté de chute tracé" : " · sans côté de chute")
                        + $" · « {AmenagementRules.Calque} »");
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        // ═════════════════════════════════════════════════════════════════════════
        // Saisie
        // ═════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Saisie d'un tracé avec arcs et guides.
        ///
        /// C'est une boucle PROPRE à ces deux commandes, et non celle de `WallCommands` :
        /// un mur y porte sa largeur, sa justification et ses changements de largeur en
        /// cours de route, dont une clôture et une bordure n'ont aucun usage. Mettre les
        /// deux en commun demanderait de paramétrer tout cela pour rien.
        ///
        /// Ce qui EST partagé, c'est tout ce qui décide : <see cref="GuidesRules"/>,
        /// <see cref="MurArc"/> et le jig de <see cref="GuidesDessin"/>.
        /// </summary>
        private static bool SaisirTrace(Editor ed, Database db, string quoi,
                                        out List<double> pts, out List<double> bulges,
                                        out bool ferme)
        {
            pts = new List<double>();
            bulges = new List<double>();
            ferme = false;

            List<Point3d> points = new List<Point3d>();
            bool modeArc = false;
            bool guides = WallConfig.Guides;

            Aides aides = null;
            double tol = 0;
            if (guides)
            {
                using (Transaction trA = db.TransactionManager.StartTransaction())
                {
                    try { aides = GuidesDessin.Recolter(trA, db); }
                    catch (Autodesk.AutoCAD.Runtime.Exception) { aides = null; }
                    trA.Abort();
                }
                tol = GuidesRules.Tolerance(GuidesDessin.HauteurVue(ed));
            }

            ed.WriteMessage("\n  en cours de tracé : [A]rc [G]uides [F]ermer [U]ndo"
                + " · Entrée pour terminer");

            while (true)
            {
                List<string> mots = new List<string> { "Arc", "Guides" };
                if (points.Count >= 3) mots.Add("Fermer");
                if (points.Count >= 1) mots.Add("Undo");

                string invite = points.Count == 0 ? quoi + " — point de départ"
                                                  : (modeArc ? "Point suivant (arc)" : "Point suivant");

                GuidesDessin.Issue issue;
                string motCle;
                Point3d p;
                Ajustement ajust;
                if (!Demande(ed, invite, mots, points.Count >= 2, points, bulges,
                             guides ? aides : null, guides ? tol : 0, modeArc, guides,
                             out issue, out motCle, out p, out ajust))
                {
                    return false;
                }

                if (issue == GuidesDessin.Issue.Terminer) break;
                if (issue == GuidesDessin.Issue.Annuler) return false;

                if (issue == GuidesDessin.Issue.MotCle)
                {
                    if (motCle == "Arc")
                    {
                        modeArc = !modeArc;
                        ed.WriteMessage(modeArc
                            ? "\n  Mode ARC : chaque point trace un arc tangent au précédent."
                            : "\n  Mode DROIT.");
                    }
                    else if (motCle == "Guides")
                    {
                        guides = !guides;
                        WallConfig.Guides = guides;
                        if (guides)
                        {
                            using (Transaction trA = db.TransactionManager.StartTransaction())
                            {
                                try { aides = GuidesDessin.Recolter(trA, db); }
                                catch (Autodesk.AutoCAD.Runtime.Exception) { aides = null; }
                                trA.Abort();
                            }
                            tol = GuidesRules.Tolerance(GuidesDessin.HauteurVue(ed));
                        }
                        ed.WriteMessage(guides ? "\n  Aides de tracé ACTIVES."
                                               : "\n  Aides de tracé DÉSACTIVÉES.");
                    }
                    else if (motCle == "Fermer")
                    {
                        ferme = true;
                        break;
                    }
                    else if (motCle == "Undo")
                    {
                        if (points.Count > 0)
                        {
                            points.RemoveAt(points.Count - 1);
                            if (bulges.Count > points.Count - 1 && bulges.Count > 0)
                                bulges.RemoveAt(bulges.Count - 1);
                            ed.WriteMessage($"\n  {points.Count} point(s) restant(s).");
                        }
                    }
                    continue;
                }

                if (points.Count > 0 && points[points.Count - 1].DistanceTo(p) < MurRules.TolerancePoint)
                {
                    ed.WriteMessage("\n  Point confondu avec le précédent, ignoré.");
                    continue;
                }

                double bulge = 0;
                if (modeArc && points.Count >= 1)
                {
                    Point3d prec = points[points.Count - 1];
                    if (points.Count >= 2)
                    {
                        Point3d avant = points[points.Count - 2];
                        double bPrec = bulges.Count >= 1 ? bulges[bulges.Count - 1] : 0;
                        double tangente = MurArc.TangenteFin(avant.X, avant.Y, prec.X, prec.Y, bPrec);
                        bulge = MurArc.BulgeTangent(prec.X, prec.Y, tangente, p.X, p.Y);
                        if (Math.Abs(bulge) < MurArc.EpsBulge)
                            ed.WriteMessage("\n  Point à plus de 165° de la tangente :"
                                + " segment tracé droit.");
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
                            ed.WriteMessage("\n  Les trois points sont alignés : segment droit.");
                    }
                }

                if (ajust != null)
                {
                    string dit = GuidesRules.Libelle(ajust);
                    if (dit != null) ed.WriteMessage("\n  ↳ " + dit);
                }

                points.Add(p);
                if (points.Count >= 2) bulges.Add(bulge);
            }

            if (ferme && points.Count >= 3)
            {
                bulges.Add(0);          // le segment de fermeture est droit
            }
            else
            {
                ferme = false;
            }

            if (points.Count < 2)
            {
                ed.WriteMessage("\nAu moins 2 points sont nécessaires.");
                return false;
            }

            for (int i = 0; i < points.Count; i++)
            {
                pts.Add(points[i].X);
                pts.Add(points[i].Y);
            }
            return true;
        }

        /// <summary>Un point, par le jig quand les guides sont actifs, sinon par une invite.</summary>
        private static bool Demande(Editor ed, string invite, List<string> mots, bool permetEntree,
                                    List<Point3d> points, List<double> bulges, Aides aides,
                                    double tol, bool modeArc, bool guides,
                                    out GuidesDessin.Issue issue, out string motCle,
                                    out Point3d point, out Ajustement ajust)
        {
            issue = GuidesDessin.Issue.Annuler;
            motCle = null;
            point = Point3d.Origin;
            ajust = null;

            bool aAncre = points.Count > 0;
            Point3d ancre = aAncre ? points[points.Count - 1] : Point3d.Origin;

            if (!guides || aides == null)
            {
                PromptPointOptions ppo = new PromptPointOptions("\n" + invite);
                for (int i = 0; i < mots.Count; i++) ppo.Keywords.Add(mots[i]);
                ppo.AllowNone = permetEntree;
                if (aAncre)
                {
                    ppo.UseBasePoint = true;
                    ppo.BasePoint = ancre;
                    ppo.UseDashedLine = true;
                }
                PromptPointResult ppr = ed.GetPoint(ppo);
                if (ppr.Status == PromptStatus.None) issue = GuidesDessin.Issue.Terminer;
                else if (ppr.Status == PromptStatus.Keyword)
                {
                    issue = GuidesDessin.Issue.MotCle;
                    motCle = ppr.StringResult;
                }
                else if (ppr.Status == PromptStatus.OK)
                {
                    issue = GuidesDessin.Issue.Point;
                    point = ppr.Value;
                }
                else issue = GuidesDessin.Issue.Annuler;
                return true;
            }

            double[] plat = new double[points.Count * 2];
            for (int i = 0; i < points.Count; i++)
            {
                plat[2 * i] = points[i].X;
                plat[2 * i + 1] = points[i].Y;
            }

            bool aTangente = false;
            double tangente = 0;
            if (points.Count >= 2)
            {
                Point3d av = points[points.Count - 2];
                double bPrec = bulges.Count >= 1 ? bulges[bulges.Count - 1] : 0;
                tangente = MurArc.TangenteFin(av.X, av.Y, ancre.X, ancre.Y, bPrec);
                aTangente = true;
            }

            // Les aides, plus les faces du tracé en cours : c'est ce qui permet de
            // refermer une clôture sur l'alignement de son premier piquet.
            Aides vives = GuidesRules.Augmenter(aides, plat, bulges);

            string messageEtMots = "\n" + invite + " [" + string.Join("/", mots.ToArray()) + "]: ";
            string motsGlobaux = string.Join(" ", mots.ToArray());

            GuidesDessin.JigPoint jig = new GuidesDessin.JigPoint(
                aAncre, ancre, vives, tol, modeArc, messageEtMots, motsGlobaux, permetEntree,
                plat, bulges.ToArray(), aTangente, tangente);

            try { ed.Drag(jig); }
            catch (Autodesk.AutoCAD.Runtime.Exception)
            {
                ed.WriteMessage("\n  Aperçu dynamique indisponible, saisie simple.");
                return Demande(ed, invite, mots, permetEntree, points, bulges, null, 0,
                               modeArc, false, out issue, out motCle, out point, out ajust);
            }

            issue = jig.Resultat;
            motCle = jig.MotCle;
            if (issue == GuidesDessin.Issue.Point)
            {
                point = jig.Point;
                ajust = jig.Ajust;
            }
            return true;
        }

        // ═════════════════════════════════════════════════════════════════════════
        // Invites et dessin
        // ═════════════════════════════════════════════════════════════════════════

        private static double DemandeEspacement(Editor ed)
        {
            PromptDoubleOptions pdo = new PromptDoubleOptions("\nEspacement des poteaux [m]: ")
            {
                DefaultValue = AmenagementRules.EspacementPoteaux,
                UseDefaultValue = true,
                AllowNegative = false,
                AllowZero = false
            };
            PromptDoubleResult res = ed.GetDouble(pdo);
            return res.Status == PromptStatus.OK ? res.Value : -1;
        }

        private static TypeBordure DemandeTypeBordure(Editor ed)
        {
            ed.WriteMessage("\nTypes de bordure (valeurs indicatives de l'écosystème,"
                + " la norme NF P 98-302 tranche pour un ouvrage à coter) :");
            foreach (TypeBordure b in AmenagementRules.Bordures)
            {
                ed.WriteMessage($"\n  {b.Code.PadRight(7)}{b.Libelle.PadRight(30)}"
                    + $" ép. {b.Epaisseur:0.##} m · h {b.Hauteur:0.##} m");
            }

            PromptKeywordOptions opts = new PromptKeywordOptions("\nType de bordure");
            foreach (TypeBordure b in AmenagementRules.Bordures) opts.Keywords.Add(b.Code);
            opts.Keywords.Default = "T2";
            opts.AllowNone = true;

            PromptResult res = ed.GetKeywords(opts);
            if (res.Status == PromptStatus.None) return AmenagementRules.BordureDe("T2");
            if (res.Status != PromptStatus.OK) return null;
            return AmenagementRules.BordureDe(res.StringResult);
        }

        private static Polyline Polyligne(IList<double> pts, IList<double> bulges, bool ferme)
        {
            Polyline pl = new Polyline();
            pl.SetDatabaseDefaults();
            int np = pts.Count / 2;
            for (int i = 0; i < np; i++)
            {
                double b = bulges != null && i < bulges.Count ? bulges[i] : 0;
                pl.AddVertexAt(i, new Point2d(pts[2 * i], pts[2 * i + 1]), b, 0, 0);
            }
            pl.Closed = ferme;
            return pl;
        }

        /// <summary>Nom d'application des XData d'aménagement extérieur.</summary>
        internal const string XDataApp = "AUTOCADEXT_AMENAGEMENT";

        /// <summary>
        /// Nature, épaisseur, hauteur et, pour une bordure, son type. Les trois natures
        /// partageant un seul calque, ce sont ces XData qui permettent de les distinguer
        /// ensuite — c'est le prix du choix de tout mettre sur `A800`.
        /// </summary>
        private static void EcrireXData(Transaction tr, Database db, Entity ent,
                                        NatureAmenagement nature, double epaisseur,
                                        double hauteur, string sousType)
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
                new TypedValue((int)DxfCode.ExtendedDataAsciiString, nature.ToString()),
                new TypedValue((int)DxfCode.ExtendedDataReal, epaisseur),
                new TypedValue((int)DxfCode.ExtendedDataReal, hauteur)
            };
            if (!string.IsNullOrWhiteSpace(sousType))
            {
                vals.Add(new TypedValue((int)DxfCode.ExtendedDataAsciiString, sousType.Trim()));
            }

            using (ResultBuffer rb = new ResultBuffer(vals.ToArray()))
            {
                ent.XData = rb;
            }
        }

        private static void CreerCalque(Transaction tr, Database db, string nom)
        {
            LayerTable lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
            if (lt.Has(nom)) return;
            lt.UpgradeOpen();
            LayerTableRecord ltr = new LayerTableRecord { Name = nom };
            lt.Add(ltr);
            tr.AddNewlyCreatedDBObject(ltr, true);
        }
    }
}
