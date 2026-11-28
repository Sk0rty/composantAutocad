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
                double[] anneau = MurRules.ContourTroncon(t.AxePlat, t.Largeur);

                if (anneau != null)
                {
                    Polyline pl = PolyligneFermee(anneau);
                    pl.Layer = layerName;
                    WallCommands.AddWallXData(tr, db, pl, wallType, t.Largeur, hauteur, t.AxePlat);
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
                    Polyline rect = RectangleDeSegment(p1, p2, t.Largeur);
                    rect.Layer = layerName;
                    WallCommands.AddWallXData(tr, db, rect, wallType, t.Largeur, hauteur, t.AxePlat);
                    btr.AppendEntity(rect);
                    tr.AddNewlyCreatedDBObject(rect, true);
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
            Polyline pl = new Polyline();
            pl.SetDatabaseDefaults();
            int n = anneauPlat.Length / 2;
            for (int i = 0; i < n; i++)
            {
                pl.AddVertexAt(i, new Point2d(anneauPlat[2 * i], anneauPlat[2 * i + 1]), 0, 0, 0);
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
