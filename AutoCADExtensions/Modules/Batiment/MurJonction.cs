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

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                    bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);

                // Les murs du même type déjà au dessin, avec leur axe et leur largeur.
                List<double[]> axes = new List<double[]>();
                List<double[]> bulgesDesAxes = new List<double[]>();
                List<double> largeurs = new List<double>();

                foreach (ObjectId id in btr)
                {
                    Polyline pl = tr.GetObject(id, OpenMode.ForRead) as Polyline;
                    if (pl == null || pl.IsErased) continue;

                    WallType t; double lg, ht;
                    List<double> axe, bul;
                    if (!WallCommands.LireXData(pl, out t, out lg, out ht, out axe, out bul))
                        continue;
                    if (!MurFusionRules.PeutFusionner(type, t)) continue;
                    if (axe == null || axe.Count < 4 || !(lg > 0)) continue;

                    axes.Add(axe.ToArray());
                    bulgesDesAxes.Add(bul == null ? null : bul.ToArray());
                    largeurs.Add(lg);
                }
                tr.Commit();

                if (axes.Count == 0) return bilan;

                foreach (int iBout in MurJonctionRules.IndicesDesBouts(plat))
                {
                    Point3d p = points[iBout];
                    double meilleurD = double.MaxValue;
                    double bx = 0, by = 0;
                    double largeurTrouvee = 0;

                    for (int k = 0; k < axes.Count; k++)
                    {
                        double qx, qy;
                        if (!MurJonctionRules.Accroche(p.X, p.Y, axes[k], bulgesDesAxes[k],
                                                       largeurs[k], out qx, out qy)) continue;
                        double d = MurJonctionRules.Deplacement(p.X, p.Y, qx, qy);
                        if (d < meilleurD)
                        {
                            meilleurD = d; bx = qx; by = qy; largeurTrouvee = largeurs[k];
                        }
                    }

                    if (meilleurD == double.MaxValue) continue;

                    // Un déplacement nul veut dire que le bout était déjà sur l'axe :
                    // la jonction est bonne, et il n'y a rien à annoncer.
                    if (meilleurD <= MurJonctionRules.MargeContact) continue;

                    points[iBout] = new Point3d(bx, by, 0);
                    bilan.Accroches++;
                    bilan.Details.Add(
                        (iBout == 0 ? "départ" : "arrivée") + " amené(e) sur l'axe d'un mur de "
                        + largeurTrouvee.ToString("0.##",
                              System.Globalization.CultureInfo.InvariantCulture)
                        + " m (" + (meilleurD * 100).ToString("0.#",
                              System.Globalization.CultureInfo.InvariantCulture) + " cm)");
                }
            }
            return bilan;
        }
    }
}
