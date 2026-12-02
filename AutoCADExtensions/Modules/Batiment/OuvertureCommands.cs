using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using AutoCADExtensions.Modules;
using System;
using System.Collections.Generic;

namespace AutoCADExtensions.Modules.Batiment
{
    /// <summary>
    /// `PORTE` et `OUVERTURE` — percer un mur déjà dessiné.
    ///
    /// C'est la fonctionnalité qui sépare un outil de bâtiment d'un outil de dessin : dans
    /// Revit comme dans ArchiCAD, une porte est HÉBERGÉE par son mur et le perce. Ici le
    /// mur percé est RETRACÉ en deux tronçons séparés par le vide de l'ouverture, par le
    /// même code que la commande de tracé — les bouchons de contour des deux bouts sont
    /// exactement les jambages.
    /// </summary>
    public class OuvertureCommands
    {
        [CommandMethod("PORTE")]
        public void PoserPorte()
        {
            Percer(true);
        }

        [CommandMethod("OUVERTURE")]
        public void PoserOuverture()
        {
            Percer(false);
        }

        private static void Percer(bool avecBloc)
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            ed.WriteMessage(avecBloc ? "\n=== Pose d'une porte ===" : "\n=== Ouverture dans un mur ===");

            PromptEntityOptions peo = new PromptEntityOptions("\nSélectionne le mur à percer");
            peo.SetRejectMessage("\nIl faut une polyligne de mur.");
            peo.AddAllowedClass(typeof(Polyline), true);
            PromptEntityResult per = ed.GetEntity(peo);
            if (per.Status != PromptStatus.OK) return;

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Polyline pl = tr.GetObject(per.ObjectId, OpenMode.ForRead) as Polyline;
                    if (pl == null) { tr.Abort(); return; }

                    WallType wallType;
                    double largeur, hauteur;
                    List<double> axe, bulges;
                    if (!WallCommands.LireXData(pl, out wallType, out largeur, out hauteur,
                                                out axe, out bulges))
                    {
                        ed.WriteMessage("\nCette polyligne ne porte pas de données de mur.");
                        tr.Abort();
                        return;
                    }

                    // L'axe est facultatif dans les XData ; ici, il ne l'est pas. Percer
                    // demande de savoir OÙ est la ligne du mur, et un mur fusionné ne la
                    // porte plus : l'union de plusieurs murs n'a pas un axe unique.
                    if (axe == null || axe.Count < 4)
                    {
                        ed.WriteMessage("\nCe mur ne porte pas d'axe : il n'est pas perçable."
                            + "\n(Un mur FUSIONNÉ n'a pas d'axe unique, et un mur tracé avant"
                            + " que l'axe ne soit enregistré n'en a pas non plus. Le retracer"
                            + " avec MURRDC le rendra perçable.)");
                        tr.Abort();
                        return;
                    }

                    double longueurMur = MurArc.LongueurChemin(axe, bulges);
                    ed.WriteMessage($"\n{WallConfig.GetDisplayName(wallType)}"
                        + $" · largeur {largeur * 100:0.#} cm"
                        + $" · longueur développée {longueurMur:0.##} m");

                    // Le bloc d'abord : c'est LUI qui donne la longueur du percement.
                    BlocPorte bloc = null;
                    double longueur;
                    if (avecBloc)
                    {
                        bloc = DemandeBloc(ed, largeur);
                        if (bloc == null) { tr.Abort(); return; }
                        longueur = bloc.Ouverture;
                        ed.WriteMessage($"\n  {bloc.Libelle} : percement de {longueur:0.##} m");
                    }
                    else
                    {
                        if (!DemandeLongueur(ed, out longueur)) { tr.Abort(); return; }
                    }

                    double metrage;
                    if (!DemandeMetrage(ed, axe, bulges, longueurMur, longueur, out metrage))
                    {
                        tr.Abort();
                        return;
                    }

                    OuvertureRules.Percement p = OuvertureRules.Percer(axe, bulges, metrage, longueur);
                    if (p == null)
                    {
                        ed.WriteMessage($"\nPercement impossible à {metrage:0.##} m :"
                            + $" une ouverture de {longueur:0.##} m dépasserait du mur"
                            + $" (longueur {longueurMur:0.##} m, donc métrage entre"
                            + $" {longueur / 2:0.##} et {longueurMur - longueur / 2:0.##} m).");
                        tr.Abort();
                        return;
                    }

                    // Le côté du débattement : il décide de quelle FACE part la porte.
                    int cote = 1;
                    if (avecBloc && !DemandeCote(ed, p, largeur, out cote)) { tr.Abort(); return; }

                    string calque = pl.Layer;

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    pl.UpgradeOpen();
                    pl.Erase();

                    int nbContours = 0, nbReplis = 0;
                    foreach (Chemin bout in new Chemin[] { p.Amont, p.Aval })
                    {
                        if (bout == null) continue;
                        int c, r;
                        MurDessin.Dessiner(tr, db, btr, UnTroncon(bout, largeur),
                                           new List<double[]>(), calque, wallType, hauteur,
                                           out c, out r);
                        nbContours += c;
                        nbReplis += r;
                    }

                    string poseBloc = null;
                    if (avecBloc)
                    {
                        poseBloc = InsererPorte(tr, db, btr, bloc, p, largeur, cote, calque);
                    }

                    tr.Commit();

                    ed.WriteMessage($"\n✓ Ouverture de {longueur:0.##} m au métrage"
                        + $" {metrage:0.##} m · {nbContours} contour(s) de mur restant"
                        + (nbReplis > 0 ? $" (+ {nbReplis} repli(s))" : "")
                        + $" sur « {calque} »");
                    if (p.Amont == null) ed.WriteMessage("\n  (l'ouverture part du début du mur)");
                    if (p.Aval == null) ed.WriteMessage("\n  (l'ouverture va jusqu'au bout du mur)");
                    if (poseBloc != null) ed.WriteMessage("\n  " + poseBloc);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        /// <summary>Un tronçon unique, pour redessiner un bout de mur avec ses arcs.</summary>
        private static List<MurRules.Troncon> UnTroncon(Chemin c, double largeur)
        {
            return new List<MurRules.Troncon>
            {
                new MurRules.Troncon
                {
                    AxePlat = c.Pts,
                    Bulges = c.Bulges,
                    Largeur = largeur,
                    SegDebut = 0,
                    SegFin = Math.Max(1, c.NbPoints - 1),
                    Decalage = 0
                }
            };
        }

        /// <summary>
        /// Le bloc de porte. Les largeurs proposées sont celles MESURÉES dans le gabarit,
        /// et la commande prévient quand le mur n'a pas l'épaisseur pour laquelle les blocs
        /// sont dessinés.
        /// </summary>
        private static BlocPorte DemandeBloc(Editor ed, double largeurMur)
        {
            ed.WriteMessage("\nPortes du gabarit (largeur de PERCEMENT mesurée sur le bloc) :");
            foreach (BlocPorte b in OuvertureRules.Portes)
            {
                ed.WriteMessage($"\n  {b.Code.PadRight(5)}{b.Libelle.PadRight(26)}"
                    + $" percement {b.Ouverture:0.##} m");
            }

            // Dit une fois, et sans redimensionner le bloc : mettre une porte à l'échelle
            // déformerait le vantail et son arc de débattement.
            if (Math.Abs(largeurMur - OuvertureRules.EpaisseurHuisserieBlocs) > 0.005)
            {
                ed.WriteMessage($"\n  ⚠ Ces blocs dessinent leur huisserie pour une cloison de"
                    + $" {OuvertureRules.EpaisseurHuisserieBlocs * 100:0.#} cm"
                    + $" (c'est leur description dans le gabarit). Ce mur en fait"
                    + $" {largeurMur * 100:0.#} : les traits d'huisserie du bloc ne"
                    + " traverseront pas l'épaisseur. Le bloc n'est PAS redimensionné —"
                    + " cela déformerait le vantail.");
            }

            PromptKeywordOptions opts = new PromptKeywordOptions("\nPorte");
            foreach (BlocPorte b in OuvertureRules.Portes) opts.Keywords.Add(b.Code);
            opts.Keywords.Add("Sans");
            // MESURER la baie plutôt que de choisir un code : c'est le geste du relevé,
            // demandé à l'essai. Une porte n'a pas de largeur libre — les blocs ne se
            // redimensionnent pas —, donc la mesure CHOISIT le bloc le plus proche.
            opts.Keywords.Add(SaisieDistance.MotCle);
            opts.Keywords.Default = "P83";
            opts.AllowNone = true;

            PromptResult res = ed.GetKeywords(opts);
            if (res.Status == PromptStatus.None) return OuvertureRules.PorteDe("P83");
            if (res.Status != PromptStatus.OK) return null;

            if (string.Equals(res.StringResult, SaisieDistance.MotCle,
                              StringComparison.OrdinalIgnoreCase))
            {
                double mesure;
                if (!SaisieDistance.Demander(ed, "\nLargeur relevée de la baie [m]", false,
                                             OuvertureRules.PorteDe("P83").Ouverture,
                                             out mesure)) return null;

                double ecart;
                BlocPorte proche = OuvertureRules.PorteLaPlusProche(mesure, out ecart);
                if (proche == null)
                {
                    ed.WriteMessage("\n  Mesure inexploitable.");
                    return null;
                }
                ed.WriteMessage($"\n  {mesure * 100:0.#} cm mesurés → {proche.Libelle}"
                    + $" (percement {proche.Ouverture * 100:0.#} cm, écart"
                    + $" {ecart * 100:0.#} cm).");
                if (ecart > OuvertureRules.EcartPorteAcceptable)
                {
                    ed.WriteMessage("\n  ⚠ Aucun bloc du gabarit n'approche cette largeur à"
                        + $" {OuvertureRules.EcartPorteAcceptable * 100:0.#} cm près. Le bloc"
                        + " n'est PAS redimensionné — cela déformerait le vantail. Pour la"
                        + " largeur exacte, utilise OUVERTURE, qui perce sans bloc.");
                }
                return proche;
            }
            if (string.Equals(res.StringResult, "Sans", StringComparison.OrdinalIgnoreCase))
            {
                ed.WriteMessage("\n  Sans bloc : utilise OUVERTURE pour choisir la longueur.");
                return null;
            }
            return OuvertureRules.PorteDe(res.StringResult);
        }

        private static bool DemandeLongueur(Editor ed, out double longueur)
        {
            // La longueur se MESURE aussi : deux points sur le fond de plan, et c'est
            // la baie existante qui donne sa dimension.
            longueur = OuvertureRules.LongueurOuvertureDefaut;
            if (!SaisieDistance.Demander(ed, "\nLongueur de l'ouverture [m]", false,
                                         OuvertureRules.LongueurOuvertureDefaut,
                                         out longueur)) return false;
            if (longueur < OuvertureRules.LongueurMin)
            {
                ed.WriteMessage($"\n  En dessous de {OuvertureRules.LongueurMin * 100:0.#} cm,"
                    + " ce n'est plus une ouverture.");
                return false;
            }
            return true;
        }

        /// <summary>
        /// Où percer : un métrage depuis le début du mur, ou un point cliqué projeté sur
        /// l'axe. L'intervalle acceptable est ANNONCÉ, pour que l'utilisateur sache d'avance
        /// ce qui passera.
        /// </summary>
        private static bool DemandeMetrage(Editor ed, IList<double> axe, IList<double> bulges,
                                           double longueurMur, double longueur, out double metrage)
        {
            metrage = 0;
            double min = longueur / 2.0, max = longueurMur - longueur / 2.0;
            if (max < min)
            {
                ed.WriteMessage($"\nLe mur ({longueurMur:0.##} m) est trop court pour une"
                    + $" ouverture de {longueur:0.##} m.");
                return false;
            }

            PromptKeywordOptions mode = new PromptKeywordOptions(
                "\nOù percer [Metrage/Point] <Point>: ");
            mode.Keywords.Add("Metrage");
            mode.Keywords.Add("Point");
            mode.Keywords.Default = "Point";
            mode.AllowNone = true;
            PromptResult rm = ed.GetKeywords(mode);
            if (rm.Status != PromptStatus.OK && rm.Status != PromptStatus.None) return false;
            bool parMetrage = rm.Status == PromptStatus.OK && rm.StringResult == "Metrage";

            if (parMetrage)
            {
                PromptDoubleOptions pdo = new PromptDoubleOptions(
                    $"\nMétrage du MILIEU de l'ouverture [m] ({min:0.##} à {max:0.##}): ")
                {
                    AllowNegative = false
                };
                PromptDoubleResult rd = ed.GetDouble(pdo);
                if (rd.Status != PromptStatus.OK) return false;
                metrage = rd.Value;
                return true;
            }

            PromptPointOptions ppo = new PromptPointOptions("\nPoint du milieu de l'ouverture");
            PromptPointResult ppr = ed.GetPoint(ppo);
            if (ppr.Status != PromptStatus.OK) return false;

            if (!MetrageDuPoint(axe, bulges, ppr.Value.X, ppr.Value.Y, out metrage))
            {
                ed.WriteMessage("\n  Impossible de projeter ce point sur l'axe du mur.");
                return false;
            }
            ed.WriteMessage($"\n  Métrage retenu : {metrage:0.##} m");
            return true;
        }

        /// <summary>
        /// Métrage du point de l'axe le plus proche : segment le plus proche, projection
        /// bornée, puis cumul des longueurs développées en amont. La projection se fait sur
        /// les CORDES, donc elle est approchée sur un arc — le mode métrage reste à
        /// préférer sur un mur courbe.
        /// </summary>
        private static bool MetrageDuPoint(IList<double> axe, IList<double> bulges,
                                           double x, double y, out double metrage)
        {
            metrage = 0;
            int np = axe.Count / 2;
            double meilleur = double.MaxValue;
            double amont = 0;
            bool trouve = false;

            for (int i = 0; i + 1 < np; i++)
            {
                double ax = axe[2 * i], ay = axe[2 * i + 1];
                double bx = axe[2 * i + 2], by = axe[2 * i + 3];
                double b = bulges != null && i < bulges.Count ? bulges[i] : 0;
                double dev = MurArc.LongueurSegment(ax, ay, bx, by, b);

                double dx = bx - ax, dy = by - ay;
                double len2 = dx * dx + dy * dy;
                if (len2 > 1e-18)
                {
                    double t = ((x - ax) * dx + (y - ay) * dy) / len2;
                    if (t < 0) t = 0;
                    if (t > 1) t = 1;
                    double qx = ax + t * dx, qy = ay + t * dy;
                    double d = Math.Sqrt((x - qx) * (x - qx) + (y - qy) * (y - qy));
                    if (d < meilleur)
                    {
                        meilleur = d;
                        metrage = amont + dev * t;
                        trouve = true;
                    }
                }
                amont += dev;
            }
            return trouve;
        }

        /// <summary>De quelle face part le débattement : un clic suffit.</summary>
        private static bool DemandeCote(Editor ed, OuvertureRules.Percement p,
                                        double largeur, out int cote)
        {
            cote = 1;
            PromptPointOptions ppo = new PromptPointOptions(
                "\nClique du côté du DÉBATTEMENT (Entrée = côté gauche du tracé)")
            {
                UseBasePoint = true,
                BasePoint = new Point3d(p.JambeX, p.JambeY, 0),
                AllowNone = true
            };
            PromptPointResult ppr = ed.GetPoint(ppo);
            if (ppr.Status == PromptStatus.None) return true;
            if (ppr.Status != PromptStatus.OK) return false;

            // Le signe du produit vectoriel entre la tangente et le vecteur vers le clic.
            double tx = Math.Cos(p.Angle), ty = Math.Sin(p.Angle);
            double vx = ppr.Value.X - p.JambeX, vy = ppr.Value.Y - p.JambeY;
            cote = (tx * vy - ty * vx) >= 0 ? 1 : -1;
            return true;
        }

        /// <summary>
        /// Insère le bloc de porte au JAMBAGE GAUCHE, décalé d'une demi-épaisseur et tourné
        /// selon le mur. Les portes n'ont pas d'attribut, donc rien à remplir.
        /// </summary>
        private static string InsererPorte(Transaction tr, Database db, BlockTableRecord btr,
                                           BlocPorte bloc, OuvertureRules.Percement p,
                                           double largeur, int cote, string calque)
        {
            BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
            if (!bt.Has(bloc.Nom))
            {
                return $"« {bloc.Nom} » absent du dessin : ouverture percée, sans porte"
                     + " (ouvre le gabarit AROD pour avoir le bloc)";
            }

            double x, y;
            OuvertureRules.PointInsertion(p, largeur, cote, out x, out y);

            // Le bloc est dessiné vantail vers le +Y : une insertion du côté opposé se
            // retourne par une échelle Y négative, ce qui est la symétrie que son nom
            // annonce (« avec symétries ») sans toucher à ses proportions.
            BlockReference bref = Modules.Assainissement.AssainissementDraw.InsererBlocAvecAttributs(
                tr, btr, bt[bloc.Nom], new Point3d(x, y, 0), calque,
                new Dictionary<string, string>());
            bref.Rotation = p.Angle;
            if (cote < 0) bref.ScaleFactors = new Scale3d(1, -1, 1);

            return $"{bloc.Libelle} posée au jambage, tournée à"
                 + $" {p.Angle * 180.0 / Math.PI:0.#}° sur « {calque} »";
        }
    }
}
