using System;
using System.Collections.Generic;

namespace AutoCADExtensions.Modules
{
    /// <summary>
    /// Résultat de la recherche du côté d'un clic par rapport à une polyligne.
    /// </summary>
    public sealed class CoteDuClic
    {
        /// <summary>+1 ou −1 : le côté, au sens du produit vectoriel.</summary>
        public int Cote;
        /// <summary>Index du segment le plus proche du clic.</summary>
        public int SegIndex;
        /// <summary>Distance du clic à ce segment (m).</summary>
        public double Distance;
    }

    /// <summary>
    /// Géométrie de l'offset parallèle — PURE, aucun type AutoCAD.
    ///
    /// Port de `app/ui-v2/modules/arod-offset-geometry.js` (`offsetPolyline`,
    /// `sideOfClick`), lui-même port de `_offsetPolyline` et du calcul de côté de
    /// `_netDrawFreeOffsetClone` de la v1.31.
    ///
    /// **Pourquoi une seconde fonction d'offset, alors que
    /// <see cref="Batiment.MurRules.DecalerTrace"/> en fait déjà un ?** Parce que les deux
    /// ne traitent pas le même cas, et qu'uniformiser serait une régression :
    ///
    ///   • `DecalerTrace` décale un tracé que la commande vient de SAISIR, avec un
    ///     décalage par segment, et REFUSE un segment de longueur nulle — à juste
    ///     titre : c'est une saisie fautive ;
    ///   • `DecalerPolyligne` décale une polyligne DÉJÀ DESSINÉE, avec une distance et
    ///     un côté uniques, et RECOPIE un point dégénéré au lieu de refuser — à juste
    ///     titre aussi : un dessin existant peut contenir des sommets doublés, et
    ///     refuser l'offset de tout un mur pour ça serait inutilement rigide.
    ///
    /// Un test épingle leur accord sur un tracé propre, pour qu'une divergence de
    /// l'arithmétique se voie.
    ///
    /// **Un écart assumé avec l'app** : elle arrondit au millimètre, par parité avec la
    /// v1.31 qui travaillait en millimètres entiers. On ne le fait pas ici. AutoCAD est
    /// l'autorité sur la précision du dessin, et arrondir ferait dériver les offsets
    /// successifs sans rien apporter à un plan.
    /// </summary>
    public static class OffsetRules
    {
        /// <summary>Longueur en dessous de laquelle un segment est dégénéré (m).</summary>
        public const double LongueurMin = 1e-6;

        /// <summary>Déterminant en dessous duquel deux segments sont parallèles.</summary>
        public const double DeterminantMin = 1e-9;

        /// <summary>Distance d'offset proposée par défaut (m) — 10 cm.</summary>
        public const double DistanceDefaut = 0.10;

        /// <summary>
        /// Polyligne décalée de <paramref name="d"/> du côté <paramref name="cote"/>.
        ///
        /// Chaque extrémité se décale le long de la normale de SON segment ; chaque
        /// sommet interne est l'INTERSECTION des deux droites décalées voisines, ce qui
        /// garde la continuité dans les coudes au lieu d'y laisser un trou.
        ///
        /// Trois cas particuliers, tous repris de la v1.31 :
        ///   • segments voisins PARALLÈLES : pas d'intersection, on garde le décalage
        ///     simple du segment amont ;
        ///   • segment DÉGÉNÉRÉ (longueur ~0) : normale indéfinie, le point est recopié ;
        ///   • onglet NON BORNÉ : sur un angle très fermé la pointe part loin. La v1.31
        ///     ne la borne pas, l'app non plus, et on ne le fait pas davantage — borner
        ///     ici changerait la forme d'un offset existant.
        ///
        /// Entrées / sorties plates : `pts[2i]` = x, `pts[2i+1]` = y. Null si moins de
        /// deux points.
        /// </summary>
        public static double[] DecalerPolyligne(IList<double> pts, double d, int cote)
        {
            if (pts == null) return null;
            int n = pts.Count / 2;
            if (n < 2) return null;
            if (double.IsNaN(d) || double.IsInfinity(d)) return null;

            int sgn = cote >= 0 ? 1 : -1;

            // Normale unitaire orientée de chaque segment ; null si dégénéré.
            double[] nx = new double[n - 1];
            double[] ny = new double[n - 1];
            bool[] ok = new bool[n - 1];
            for (int i = 0; i < n - 1; i++)
            {
                double dx = pts[2 * i + 2] - pts[2 * i];
                double dy = pts[2 * i + 3] - pts[2 * i + 1];
                double L = Math.Sqrt(dx * dx + dy * dy);
                if (L < LongueurMin) { ok[i] = false; continue; }
                nx[i] = -dy / L * sgn;
                ny[i] = dx / L * sgn;
                ok[i] = true;
            }

            double[] res = new double[n * 2];
            for (int k = 0; k < n; k++)
            {
                if (k == 0 || k == n - 1)
                {
                    int seg = k == 0 ? 0 : n - 2;
                    if (ok[seg])
                    {
                        res[2 * k] = pts[2 * k] + nx[seg] * d;
                        res[2 * k + 1] = pts[2 * k + 1] + ny[seg] * d;
                    }
                    else
                    {
                        res[2 * k] = pts[2 * k];
                        res[2 * k + 1] = pts[2 * k + 1];
                    }
                    continue;
                }

                if (!ok[k - 1] || !ok[k])
                {
                    res[2 * k] = pts[2 * k];
                    res[2 * k + 1] = pts[2 * k + 1];
                    continue;
                }

                double aPx = pts[2 * k] + nx[k - 1] * d, aPy = pts[2 * k + 1] + ny[k - 1] * d;
                double bPx = pts[2 * k] + nx[k] * d, bPy = pts[2 * k + 1] + ny[k] * d;

                double aL = Distance(pts[2 * k - 2], pts[2 * k - 1], pts[2 * k], pts[2 * k + 1]);
                double bL = Distance(pts[2 * k], pts[2 * k + 1], pts[2 * k + 2], pts[2 * k + 3]);
                double aDx = (pts[2 * k] - pts[2 * k - 2]) / aL, aDy = (pts[2 * k + 1] - pts[2 * k - 1]) / aL;
                double bDx = (pts[2 * k + 2] - pts[2 * k]) / bL, bDy = (pts[2 * k + 3] - pts[2 * k + 1]) / bL;

                double det = aDx * (-bDy) - aDy * (-bDx);
                if (Math.Abs(det) < DeterminantMin)
                {
                    res[2 * k] = aPx;
                    res[2 * k + 1] = aPy;
                }
                else
                {
                    double t = ((bPx - aPx) * (-bDy) - (bPy - aPy) * (-bDx)) / det;
                    res[2 * k] = aPx + t * aDx;
                    res[2 * k + 1] = aPy + t * aDy;
                }
            }
            return res;
        }

        /// <summary>
        /// De quel côté de la polyligne se trouve un point : on cherche le segment le
        /// PLUS PROCHE (projection bornée aux extrémités), puis on lit le signe du
        /// produit vectoriel. `+1` quand il est positif ou nul.
        ///
        /// Chercher le segment le plus proche, et non le premier, est ce qui rend le
        /// geste naturel sur un tracé en L : on clique à côté du segment qu'on regarde.
        ///
        /// Null si la polyligne n'a aucun segment exploitable.
        /// </summary>
        public static CoteDuClic CoteDuPoint(IList<double> pts, double px, double py)
        {
            if (pts == null) return null;
            int n = pts.Count / 2;
            if (n < 2) return null;

            CoteDuClic meilleur = null;
            for (int i = 0; i < n - 1; i++)
            {
                double ax = pts[2 * i], ay = pts[2 * i + 1];
                double dx = pts[2 * i + 2] - ax, dy = pts[2 * i + 3] - ay;
                double len2 = dx * dx + dy * dy;
                if (len2 < LongueurMin * LongueurMin) continue;

                double t = ((px - ax) * dx + (py - ay) * dy) / len2;
                if (t < 0) t = 0;
                if (t > 1) t = 1;
                double qx = ax + t * dx, qy = ay + t * dy;
                double dist = Distance(px, py, qx, qy);

                if (meilleur == null || dist < meilleur.Distance)
                {
                    double croix = dx * (py - ay) - dy * (px - ax);
                    meilleur = new CoteDuClic
                    {
                        Cote = croix >= 0 ? 1 : -1,
                        SegIndex = i,
                        Distance = dist
                    };
                }
            }
            return meilleur;
        }

        private static double Distance(double ax, double ay, double bx, double by)
        {
            double dx = bx - ax, dy = by - ay;
            return Math.Sqrt(dx * dx + dy * dy);
        }
    }
}
