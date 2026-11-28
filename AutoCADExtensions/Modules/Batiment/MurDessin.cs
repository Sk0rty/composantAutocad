using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using System.Collections.Generic;

namespace AutoCADExtensions.Modules.Batiment
{
    /// <summary>
    /// Dessin d'un mur : contours des tronçons + patchs de raccord.
    ///
    /// Extrait de <see cref="WallCommands"/> pour que la commande d'offset pose un mur
    /// exactement comme la commande de tracé. Deux chemins de dessin pour le même objet,
    /// c'est deux rendus qui finissent par différer.
    /// </summary>
    internal static class MurDessin
    {
        /// <summary>
        /// Pose les contours et les patchs, et renseigne le nombre d'entités écrites.
        /// </summary>
        internal static void Dessiner(Transaction tr, Database db, BlockTableRecord btr,
                                      IList<MurRules.Troncon> troncons, IList<double[]> patchs,
                                      string layerName, WallType wallType, double hauteur,
                                      out int nbContours, out int nbReplis)
        {
            // UN contour par tronçon, et non un rectangle par segment : un
            // rectangle ne se raccorde a rien, et laissait une encoche en V du
            // cote saillant de chaque angle. Le contour suit les deux faces en
            // onglet, donc les angles se ferment d'eux-memes.
            nbContours = 0;
            nbReplis = 0;
            for (int k = 0; k < troncons.Count; k++)
            {
                MurRules.Troncon t = troncons[k];
                // Contour qui gere les ARCS : sur un troncon droit il rend exactement
                // l'ancien contour, bulges nuls.
                Chemin anneau = MurRules.ContourTronconArc(t.AxePlat, t.Bulges, t.Largeur);

                if (anneau != null)
                {
                    Polyline pl = PolyligneFermee(anneau);
                    pl.Layer = layerName;
                    WallCommands.AddWallXData(tr, db, pl, wallType, t.Largeur, hauteur, t.AxePlat, t.Bulges);
                    btr.AppendEntity(pl);
                    tr.AddNewlyCreatedDBObject(pl, true);
                    nbContours++;
                    continue;
                }

                // Repli, comme `segmentRectangles` dans l'app : un rectangle par
                // segment. Moins beau, mais un mur dessine vaut mieux que rien.
                int np = t.AxePlat.Length / 2;
                for (int i = 0; i < np - 1; i++)
                {
                    Point3d p1 = new Point3d(t.AxePlat[2 * i], t.AxePlat[2 * i + 1], 0);
                    Point3d p2 = new Point3d(t.AxePlat[2 * i + 2], t.AxePlat[2 * i + 3], 0);
                    if (p1.DistanceTo(p2) < MurRules.TolerancePoint) continue;

                    double bulge = t.Bulges != null && i < t.Bulges.Length ? t.Bulges[i] : 0;
                    Polyline piece = null;

                    if (System.Math.Abs(bulge) >= MurArc.EpsBulge)
                    {
                        // Segment en arc : son rectangle de corde serait FAUX (il
                        // couperait la courbe). On refait le contour sur ce seul
                        // segment, ce qui donne le bon secteur annulaire.
                        Chemin seul = MurRules.ContourTronconArc(
                            new double[] { p1.X, p1.Y, p2.X, p2.Y },
                            new double[] { bulge }, t.Largeur);
                        if (seul != null) piece = PolyligneFermee(seul);
                    }
                    if (piece == null) piece = RectangleDeSegment(p1, p2, t.Largeur);

                    piece.Layer = layerName;
                    WallCommands.AddWallXData(tr, db, piece, wallType, t.Largeur, hauteur, t.AxePlat, t.Bulges);
                    btr.AppendEntity(piece);
                    tr.AddNewlyCreatedDBObject(piece, true);
                    nbReplis++;
                }
            }

            foreach (double[] patch in patchs)
            {
                Polyline pl = PolyligneFermee(patch);
                pl.Layer = layerName;
                btr.AppendEntity(pl);
                tr.AddNewlyCreatedDBObject(pl, true);
            }

        }

        /// <summary>
        /// Polyligne FERMÉE à partir d'un anneau en coordonnées plates. Le dernier point
        /// ne répète pas le premier : c'est `Closed` qui ferme, ce qui évite un sommet en
        /// double et les hachures qui s'y perdent.
        /// </summary>
        internal static Polyline PolyligneFermee(double[] anneauPlat)
        {
            return PolyligneFermee(new Chemin
            {
                Pts = anneauPlat,
                Bulges = new double[anneauPlat.Length / 2]
            });
        }

        /// <summary>
        /// Polyligne FERMÉE avec ses arcs : le bulge d'indice `i` est celui du segment
        /// `i → i+1`, le dernier refermant sur le premier — la convention d'AutoCAD, que
        /// <see cref="MurRules.ContourTronconArc"/> respecte déjà.
        ///
        /// Un bulge perdu ici transformerait chaque arc en corde : le mur se dessinerait
        /// droit alors que son axe est courbe.
        /// </summary>
        internal static Polyline PolyligneFermee(Chemin anneau)
        {
            Polyline pl = new Polyline();
            pl.SetDatabaseDefaults();
            int n = anneau.NbPoints;
            for (int i = 0; i < n; i++)
            {
                double b = anneau.Bulges != null && i < anneau.Bulges.Length ? anneau.Bulges[i] : 0;
                pl.AddVertexAt(i, new Point2d(anneau.Pts[2 * i], anneau.Pts[2 * i + 1]), b, 0, 0);
            }
            pl.Closed = true;
            return pl;
        }

        /// <summary>
        /// Rectangle d'un seul segment — le repli quand le contour en onglet échoue.
        /// </summary>
        internal static Polyline RectangleDeSegment(Point3d p1, Point3d p2, double largeur)
        {
            double dx = p2.X - p1.X, dy = p2.Y - p1.Y;
            double len = System.Math.Sqrt(dx * dx + dy * dy);
            double hw = largeur / 2.0;
            double nx = -dy / len * hw, ny = dx / len * hw;

            Polyline pl = new Polyline();
            pl.SetDatabaseDefaults();
            pl.AddVertexAt(0, new Point2d(p1.X + nx, p1.Y + ny), 0, 0, 0);
            pl.AddVertexAt(1, new Point2d(p2.X + nx, p2.Y + ny), 0, 0, 0);
            pl.AddVertexAt(2, new Point2d(p2.X - nx, p2.Y - ny), 0, 0, 0);
            pl.AddVertexAt(3, new Point2d(p1.X - nx, p1.Y - ny), 0, 0, 0);
            pl.Closed = true;
            return pl;
        }
    }
}
