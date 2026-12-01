using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using System.Collections.Generic;

namespace AutoCADExtensions.Modules.Batiment
{
    /// <summary>
    /// Côté AutoCAD de l'accrochage de jonction : lire les murs du dessin, et amener les
    /// bouts du tracé sur leur axe. Toute la DÉCISION est dans
    /// <see cref="MurJonctionRules"/>, qui est pur et tenu par le banc.
    /// </summary>
    internal static class MurJonction
    {
        /// <summary>Ce qu'un accrochage a fait, pour le dire en ligne de commande.</summary>
        internal sealed class Bilan
        {
            /// <summary>Nombre de bouts accrochés (0, 1 ou 2).</summary>
            internal int Accroches;
            /// <summary>Le détail, bout par bout.</summary>
            internal List<string> Details = new List<string>();
        }

        /// <summary>
        /// Amène le premier et le dernier point du tracé sur l'axe du mur de MÊME TYPE
        /// dans le corps duquel ils tombent, s'il y en a un. Modifie
        /// <paramref name="points"/> sur place.
        ///
        /// Le mur retenu est celui dont l'axe est **le plus proche** du bout : deux murs
        /// qui se croisent peuvent tous deux contenir le point, et c'est celui dont on
        /// est le plus près qu'on visait.
        ///
        /// Ne touche à rien si le tracé est fermé, ou s'il n'y a pas de mur du même type
        /// à portée — et ne dit alors rien non plus : un message par tracé sans jonction
        /// serait du bruit.
        /// </summary>
        internal static Bilan AccrocherLesBouts(Database db, IList<Point3d> points,
                                                WallType type)
        {
            Bilan bilan = new Bilan();
            if (db == null || points == null || points.Count < 2) return bilan;

            double[] plat = new double[points.Count * 2];
            for (int i = 0; i < points.Count; i++)
            {
                plat[2 * i] = points[i].X;
                plat[2 * i + 1] = points[i].Y;
            }
            if (!MurJonctionRules.CherchelaJonction(plat)) return bilan;

            MursDuDessin murs = Lire(db, type);
            if (murs.Compte == 0) return bilan;

            foreach (int iBout in MurJonctionRules.IndicesDesBouts(plat))
            {
                Point3d q;
                double largeurTrouvee, deplacement;
                if (!Chercher(murs, points[iBout], out q, out largeurTrouvee, out deplacement))
                    continue;

                points[iBout] = q;
                bilan.Accroches++;
                bilan.Details.Add(
                    (iBout == 0 ? "départ" : "arrivée") + " amené(e) sur l'axe d'un mur de "
                    + Texte(largeurTrouvee) + " m (" + TexteCm(deplacement) + " cm)");
            }
            return bilan;
        }

        /// <summary>
        /// Accroche UN point, tout de suite : c'est ce qui permet au premier point d'un
        /// tracé d'être amené sur l'axe **avant** que l'aperçu ne s'en serve.
        ///
        /// L'aperçu montrait sinon un mur qui part de là où le clic est tombé, alors que
        /// le point sera déplacé à la fin : on dessinait une chose et on en obtenait une
        /// autre. Un aperçu qui ment est pire qu'un aperçu absent.
        ///
        /// Rend faux quand il n'y a rien à accrocher — le point ne bouge pas alors.
        /// </summary>
        internal static bool AccrocherPoint(Database db, WallType type, Point3d p,
                                            out Point3d q, out string detail)
        {
            q = p;
            detail = null;
            if (db == null) return false;

            MursDuDessin murs = Lire(db, type);
            if (murs.Compte == 0) return false;

            double largeur, deplacement;
            if (!Chercher(murs, p, out q, out largeur, out deplacement)) return false;

            detail = "départ amené sur l'axe d'un mur de " + Texte(largeur)
                   + " m (" + TexteCm(deplacement) + " cm)";
            return true;
        }

        /// <summary>Les murs du même type déjà au dessin, avec leur axe et leur largeur.</summary>
        private sealed class MursDuDessin
        {
            internal List<double[]> Axes = new List<double[]>();
            internal List<double[]> Bulges = new List<double[]>();
            internal List<double> Largeurs = new List<double>();

            /// <summary>
            /// Les murs FUSIONNÉS : ils n'ont plus d'axe — l'union de plusieurs murs
            /// n'en a pas un seul —, et on ne garde donc que leur contour. C'est ce qui
            /// permet au mur SUIVANT de s'accrocher à eux : sans cela, le deuxième mur
            /// posé contre une fusion ne trouvait plus rien, restait où le clic était
            /// tombé, et il n'y avait plus rien à unir.
            /// </summary>
            internal List<double[]> Contours = new List<double[]>();
            internal List<double[]> ContoursBulges = new List<double[]>();
            internal List<double> ContoursLargeurs = new List<double>();

            internal int Compte { get { return Axes.Count + Contours.Count; } }
        }

        private static MursDuDessin Lire(Database db, WallType type)
        {
            MursDuDessin murs = new MursDuDessin();
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                    bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);

                foreach (ObjectId id in btr)
                {
                    Polyline pl = tr.GetObject(id, OpenMode.ForRead) as Polyline;
                    if (pl == null || pl.IsErased) continue;

                    WallType t; double lg, ht;
                    List<double> axe, bul;
                    if (!WallCommands.LireXData(pl, out t, out lg, out ht, out axe, out bul))
                        continue;
                    if (!MurFusionRules.PeutFusionner(type, t)) continue;
                    if (!(lg > 0)) continue;

                    if (axe != null && axe.Count >= 4)
                    {
                        murs.Axes.Add(axe.ToArray());
                        murs.Bulges.Add(bul == null ? null : bul.ToArray());
                        murs.Largeurs.Add(lg);
                        continue;
                    }

                    // Pas d'axe : c'est un mur fusionné. On garde son CONTOUR, et
                    // l'axe se retrouvera à une demi-largeur de sa face.
                    if (!pl.Closed || pl.NumberOfVertices < 3) continue;
                    double[] pts = new double[pl.NumberOfVertices * 2];
                    double[] bulgesC = new double[pl.NumberOfVertices];
                    for (int i = 0; i < pl.NumberOfVertices; i++)
                    {
                        Point2d pt = pl.GetPoint2dAt(i);
                        pts[2 * i] = pt.X;
                        pts[2 * i + 1] = pt.Y;
                        bulgesC[i] = pl.GetBulgeAt(i);
                    }
                    murs.Contours.Add(pts);
                    murs.ContoursBulges.Add(bulgesC);
                    murs.ContoursLargeurs.Add(lg);
                }
                tr.Commit();
            }
            return murs;
        }

        /// <summary>
        /// Le mur dont l'axe attend ce point, s'il y en a un : le PLUS PROCHE, parce que
        /// deux murs qui se croisent peuvent tous deux contenir le point, et c'est celui
        /// dont on est le plus près qu'on visait.
        ///
        /// Faux aussi quand le point est déjà sur l'axe : la jonction est alors bonne, et
        /// il n'y a rien à déplacer ni à annoncer.
        /// </summary>
        private static bool Chercher(MursDuDessin murs, Point3d p, out Point3d q,
                                     out double largeurTrouvee, out double deplacement)
        {
            q = p;
            largeurTrouvee = 0;
            deplacement = 0;

            double meilleurD = double.MaxValue;
            double bx = 0, by = 0;
            for (int k = 0; k < murs.Axes.Count; k++)
            {
                double qx, qy;
                if (!MurJonctionRules.Accroche(p.X, p.Y, murs.Axes[k], murs.Bulges[k],
                                               murs.Largeurs[k], out qx, out qy)) continue;
                double d = MurJonctionRules.Deplacement(p.X, p.Y, qx, qy);
                if (d < meilleurD)
                {
                    meilleurD = d; bx = qx; by = qy; largeurTrouvee = murs.Largeurs[k];
                }
            }

            // Puis les murs FUSIONNÉS, dont on n'a que le contour : l'axe y est à une
            // demi-largeur de la face.
            for (int k = 0; k < murs.Contours.Count; k++)
            {
                double qx, qy;
                if (!MurJonctionRules.AccrocheSurContour(p.X, p.Y, murs.Contours[k],
                                                         murs.ContoursBulges[k],
                                                         murs.ContoursLargeurs[k],
                                                         out qx, out qy)) continue;
                double d = MurJonctionRules.Deplacement(p.X, p.Y, qx, qy);
                if (d < meilleurD)
                {
                    meilleurD = d; bx = qx; by = qy;
                    largeurTrouvee = murs.ContoursLargeurs[k];
                }
            }

            if (meilleurD == double.MaxValue) return false;
            if (meilleurD <= MurJonctionRules.MargeContact) return false;

            q = new Point3d(bx, by, 0);
            deplacement = meilleurD;
            return true;
        }

        private static string Texte(double v)
        {
            return v.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);
        }

        private static string TexteCm(double m)
        {
            return (m * 100).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
