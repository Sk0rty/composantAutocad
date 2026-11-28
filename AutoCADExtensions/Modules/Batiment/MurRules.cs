using System;
using System.Collections.Generic;

namespace AutoCADExtensions.Modules.Batiment
{
    /// <summary>
    /// Depuis quel côté le tracé cliqué définit le mur.
    /// </summary>
    public enum Justification
    {
        /// <summary>Le tracé cliqué est l'AXE du mur : il déborde de part et d'autre.</summary>
        Axe,
        /// <summary>Le tracé cliqué est la face EXTÉRIEURE : le mur part vers l'intérieur.</summary>
        Ext,
        /// <summary>Le tracé cliqué est la face INTÉRIEURE : le mur part vers l'extérieur.</summary>
        Int
    }

    /// <summary>
    /// Comment un changement de largeur se raccorde au segment précédent.
    /// </summary>
    public enum ModeAlignement
    {
        /// <summary>Axes alignés : le mur s'épaissit symétriquement.</summary>
        Axe,
        /// <summary>Face extérieure affleurante.</summary>
        Ext,
        /// <summary>Face intérieure affleurante.</summary>
        Int,
        /// <summary>Côté désigné par un clic — prioritaire sur la justification globale.</summary>
        Cote
    }

    /// <summary>Un changement de largeur en cours de tracé.</summary>
    public sealed class ChangementLargeur
    {
        /// <summary>Index du segment À PARTIR DUQUEL la nouvelle largeur s'applique.</summary>
        public int SegIndex;
        /// <summary>Comment ce changement se raccorde.</summary>
        public ModeAlignement Alignement;
        /// <summary>Côté affleurant quand <see cref="Alignement"/> vaut Cote : +1 ou −1.</summary>
        public int Cote;
    }

    /// <summary>
    /// Règles PURES du tracé de mur — justification et largeur variable.
    ///
    /// Port de `app/ui-v2/modules/arod-wall-contour.js` (`alignmentDelta`,
    /// `computeRunOffsets`) et `arod-wall-offset.js` (`offsetPath`) de
    /// `arod-ecosystem`. Ces modules sont eux-mêmes documentés comme le port de
    /// `WallGeometry.ComputeRunOffsets` / `WallJig` d'une extension AutoCAD : on
    /// ramène donc ici une logique qui venait d'AutoCAD, en passant par l'app qui
    /// l'a conservée et testée.
    ///
    /// **Convention de côté, à ne pas perdre** : le décalage positif `+d` va vers
    /// `(−dy, dx)`, c'est-à-dire à 90° à GAUCHE du sens de tracé. Et le côté cliqué
    /// se lit `cote = signe(produit vectoriel(dir, point − dernier point))`, ce qui
    /// donne `+1` pour ce même côté. Les deux formules sont cohérentes entre elles,
    /// et c'est tout ce qui compte : changer l'une sans l'autre inverse les murs.
    ///
    /// Aucun type AutoCAD : testable hors AutoCAD.
    /// </summary>
    public static class MurRules
    {
        /// <summary>Largeur minimale d'un mur (m) — `MIN_WIDTH` de l'app.</summary>
        public const double LargeurMin = 0.01;

        /// <summary>
        /// Angle minimal admis à un sommet (degrés) — `CORNER_MIN_DEG` de l'app. En
        /// dessous, le raccord se replie sur lui-même et le contour devient faux.
        /// </summary>
        public const double AngleSommetMinDeg = 15.0;

        /// <summary>Tolérance de dédoublonnage des clics (m) — 1 mm, comme AutoCAD.</summary>
        public const double TolerancePoint = 1e-3;

        /// <summary>Cycle de la touche « Justif » : axe → ext → int → axe.</summary>
        public static Justification Suivante(Justification j)
        {
            if (j == Justification.Axe) return Justification.Ext;
            if (j == Justification.Ext) return Justification.Int;
            return Justification.Axe;
        }

        /// <summary>Libellé court pour l'invite et les messages.</summary>
        public static string Libelle(Justification j)
        {
            if (j == Justification.Ext) return "face extérieure";
            if (j == Justification.Int) return "face intérieure";
            return "axe";
        }

        /// <summary>Une largeur saisie est-elle utilisable ?</summary>
        public static bool LargeurValide(double largeur)
        {
            return largeur >= LargeurMin && !double.IsNaN(largeur) && !double.IsInfinity(largeur);
        }

        /// <summary>
        /// Côté désigné par un clic, par rapport au dernier segment : `+1` si le point
        /// est du côté `(−dy, dx)` de la direction, `−1` de l'autre, `0` s'il est sur
        /// l'axe (ou si la direction est nulle).
        ///
        /// C'est le geste d'AutoCAD quand on change la largeur en cours de tracé : la
        /// commande demande quel côté reste affleurant, et un clic suffit à le dire.
        /// </summary>
        public static int CoteClique(double dirX, double dirY, double vX, double vY)
        {
            double n = Math.Sqrt(dirX * dirX + dirY * dirY);
            if (n < 1e-12) return 0;
            double croix = dirX * vY - dirY * vX;
            if (Math.Abs(croix) < 1e-12) return 0;
            return croix > 0 ? 1 : -1;
        }

        /// <summary>
        /// Décalage à ajouter quand la largeur passe de <paramref name="wA"/> à
        /// <paramref name="wB"/>, selon la face qu'on garde affleurante.
        ///
        /// Port exact de `alignmentDelta` : un côté cliqué est PRIORITAIRE sur la
        /// justification globale (c'est ce que dit le commentaire « C# Side ≠ 0 » de
        /// l'app, qui remonte à la version AutoCAD d'origine).
        /// </summary>
        /// <param name="s">+1 normalement, −1 quand le mur est inversé.</param>
        public static double DeltaAlignement(double wA, double wB, ModeAlignement mode, int cote, int s)
        {
            if (cote != 0) return Math.Sign(cote) * (wA - wB) / 2.0;
            int sg = s == 0 ? 1 : s;
            if (mode == ModeAlignement.Ext) return -sg * (wA - wB) / 2.0;
            if (mode == ModeAlignement.Int) return sg * (wA - wB) / 2.0;
            return 0.0;
        }

        /// <summary>
        /// Décalage signé de l'axe de CHAQUE segment par rapport au tracé cliqué, dans
        /// l'unité de l'offset (`+d` = côté `(−dy, dx)`).
        ///
        /// Port exact de `computeRunOffsets` : la justification globale fixe le décalage
        /// de départ (`ext` → `+s·w0/2`, `int` → `−s·w0/2`, `axe` → 0), puis chaque
        /// changement de largeur cumule son `DeltaAlignement`. Un changement n'est pris
        /// en compte que si la largeur varie réellement — sinon un « changement » vers la
        /// même valeur décalerait le mur sans raison.
        /// </summary>
        public static double[] DecalagesParSegment(IList<double> largeurs,
                                                  IList<ChangementLargeur> changements,
                                                  Justification justification,
                                                  bool inverse)
        {
            int n = largeurs == null ? 0 : largeurs.Count;
            double[] sortie = new double[n];
            if (n == 0) return sortie;

            int s = inverse ? -1 : 1;
            double d = 0.0;
            if (justification == Justification.Ext) d = s * largeurs[0] / 2.0;
            else if (justification == Justification.Int) d = -s * largeurs[0] / 2.0;

            for (int seg = 0; seg < n; seg++)
            {
                if (seg > 0 && Math.Abs(largeurs[seg] - largeurs[seg - 1]) > 1e-9)
                {
                    ChangementLargeur ch = null;
                    if (changements != null)
                    {
                        foreach (ChangementLargeur c in changements)
                        {
                            if (c != null && c.SegIndex == seg) ch = c;
                        }
                    }
                    if (ch != null)
                    {
                        d += DeltaAlignement(largeurs[seg - 1], largeurs[seg], ch.Alignement, ch.Cote, s);
                    }
                }
                sortie[seg] = d;
            }
            return sortie;
        }

        /// <summary>
        /// Décale le tracé cliqué pour obtenir l'axe réel du mur, segment par segment,
        /// avec raccord en ONGLET aux sommets.
        ///
        /// Pourquoi l'onglet : décaler chaque segment indépendamment laisse un trou — ou
        /// un chevauchement — dans chaque angle, parce que les deux axes décalés ne se
        /// rencontrent plus au sommet d'origine. On intersecte donc les deux droites
        /// décalées. Quand elles sont parallèles (segments colinéaires, ou décalages
        /// égaux sur un alignement droit), il n'y a rien à intersecter et le point
        /// décalé simple est exactement le bon.
        ///
        /// Entrées / sorties en coordonnées plates : `pts[2i]` = x, `pts[2i+1]` = y.
        /// Rend `null` si moins de deux points, ou si un segment est de longueur nulle.
        /// </summary>
        public static double[] DecalerTrace(IList<double> pts, IList<double> decalages)
        {
            if (pts == null || decalages == null) return null;
            int np = pts.Count / 2;
            int nseg = np - 1;
            if (np < 2 || decalages.Count < nseg) return null;

            // Les deux extrémités décalées de chaque segment.
            double[] ax = new double[nseg], ay = new double[nseg];
            double[] bx = new double[nseg], by = new double[nseg];
            double[] ux = new double[nseg], uy = new double[nseg];

            for (int i = 0; i < nseg; i++)
            {
                double x1 = pts[2 * i], y1 = pts[2 * i + 1];
                double x2 = pts[2 * i + 2], y2 = pts[2 * i + 3];
                double dx = x2 - x1, dy = y2 - y1;
                double len = Math.Sqrt(dx * dx + dy * dy);
                if (len < 1e-12) return null;
                dx /= len; dy /= len;
                ux[i] = dx; uy[i] = dy;
                // normale « +d » = (−dy, dx)
                double nx = -dy * decalages[i], ny = dx * decalages[i];
                ax[i] = x1 + nx; ay[i] = y1 + ny;
                bx[i] = x2 + nx; by[i] = y2 + ny;
            }

            double[] res = new double[np * 2];
            res[0] = ax[0]; res[1] = ay[0];
            res[2 * nseg] = bx[nseg - 1]; res[2 * nseg + 1] = by[nseg - 1];

            for (int i = 1; i < nseg; i++)
            {
                double px, py;
                if (Intersection(ax[i - 1], ay[i - 1], ux[i - 1], uy[i - 1],
                                 ax[i], ay[i], ux[i], uy[i], out px, out py))
                {
                    res[2 * i] = px; res[2 * i + 1] = py;
                }
                else
                {
                    // Parallèles : le sommet décalé simple est déjà le bon point.
                    res[2 * i] = bx[i - 1]; res[2 * i + 1] = by[i - 1];
                }
            }
            return res;
        }

        /// <summary>
        /// Intersection de deux droites données par un point et une direction unitaire.
        /// Faux si elles sont parallèles.
        /// </summary>
        private static bool Intersection(double px, double py, double rx, double ry,
                                         double qx, double qy, double sx, double sy,
                                         out double ix, out double iy)
        {
            ix = 0; iy = 0;
            double den = rx * sy - ry * sx;
            if (Math.Abs(den) < 1e-9) return false;
            double t = ((qx - px) * sy - (qy - py) * sx) / den;
            ix = px + t * rx;
            iy = py + t * ry;
            return true;
        }

        /// <summary>
        /// L'angle au sommet <paramref name="bx"/>,<paramref name="by"/> est-il trop
        /// aigu ? En dessous de <see cref="AngleSommetMinDeg"/>, le raccord se replie sur
        /// lui-même. Port de `isCornerTooSharp`.
        /// </summary>
        public static bool AngleTropAigu(double ax, double ay, double bx, double by, double cx, double cy)
        {
            double u1x = ax - bx, u1y = ay - by;
            double u2x = cx - bx, u2y = cy - by;
            double n1 = Math.Sqrt(u1x * u1x + u1y * u1y);
            double n2 = Math.Sqrt(u2x * u2x + u2y * u2y);
            if (n1 < 1e-12 || n2 < 1e-12) return false;
            double cos = (u1x * u2x + u1y * u2y) / (n1 * n2);
            if (cos > 1.0) cos = 1.0;
            if (cos < -1.0) cos = -1.0;
            double deg = Math.Acos(cos) * 180.0 / Math.PI;
            return deg < AngleSommetMinDeg;
        }
    }
}
