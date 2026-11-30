using System;
using System.Collections.Generic;

namespace AutoCADExtensions.Modules.Batiment
{
    /// <summary>
    /// Un chemin : des sommets et un bulge par segment. Le bulge est la convention
    /// AutoCAD de polyligne — `tan(balayage / 4)`, nul pour un segment droit, positif
    /// quand l'arc tourne vers le côté `(−dy, dx)`.
    /// </summary>
    public sealed class Chemin
    {
        /// <summary>Sommets en coordonnées plates : `Pts[2i]` = x, `Pts[2i+1]` = y.</summary>
        public double[] Pts;
        /// <summary>Un bulge par segment — donc `Pts.Length / 2 - 1` pour un chemin ouvert.</summary>
        public double[] Bulges;

        /// <summary>Nombre de sommets.</summary>
        public int NbPoints { get { return Pts == null ? 0 : Pts.Length / 2; } }
    }

    /// <summary>
    /// Arcs de mur : les primitives et l'offset d'un chemin qui en contient.
    ///
    /// Port de `arod-wall-primitives.js` (`arcData`, `segmentEndTangent`,
    /// `segmentStartTangent`, `tangentArcBulge`, `segmentLength`) et de
    /// `arod-wall-offset.js` (`offsetPath` et ses quatre cas de jonction,
    /// `_bulgeFromCenter`, `_lineLine`, `_lineCircle`, `_circleCircle`) —
    /// documentés comme le port d'une version AutoCAD.
    ///
    /// **Le point qui rend un mur courbe possible** : décaler un arc concentriquement
    /// conserve son BALAYAGE, donc son bulge ; seules les extrémités glissent le long du
    /// rayon. L'épaisseur d'un mur courbe est donc exacte, pas approchée par des cordes.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class MurArc
    {
        /// <summary>En dessous, un bulge est considéré nul : le segment est droit.</summary>
        public const double EpsBulge = 1e-9;

        /// <summary>Angle ramené dans ]−π ; π].</summary>
        public static double NormAngle(double a)
        {
            while (a > Math.PI) a -= 2 * Math.PI;
            while (a <= -Math.PI) a += 2 * Math.PI;
            return a;
        }

        /// <summary>Centre, rayon, angle de départ et balayage signé d'un arc.</summary>
        public static void DonneesArc(double ax, double ay, double bx, double by, double bulge,
                                      out double cx, out double cy, out double r,
                                      out double a0, out double sweep)
        {
            sweep = 4 * Math.Atan(bulge);
            double ex = bx - ax, ey = by - ay;
            double corde = Math.Sqrt(ex * ex + ey * ey);
            double ab = Math.Abs(bulge);
            r = corde * (1 + bulge * bulge) / (4 * ab);
            double fleche = corde * ab / 2;
            double off = (r - fleche) * Math.Sign(bulge);
            cx = (ax + bx) / 2 - ey / corde * off;
            cy = (ay + by) / 2 + ex / corde * off;
            a0 = Math.Atan2(ay - cy, ax - cx);
        }

        /// <summary>Angle de la tangente à l'ARRIVÉE d'un segment (droit ou en arc).</summary>
        public static double TangenteFin(double ax, double ay, double bx, double by, double bulge)
        {
            return Math.Atan2(by - ay, bx - ax) + 2 * Math.Atan(bulge);
        }

        /// <summary>Angle de la tangente au DÉPART d'un segment (droit ou en arc).</summary>
        public static double TangenteDebut(double ax, double ay, double bx, double by, double bulge)
        {
            return Math.Atan2(by - ay, bx - ax) - 2 * Math.Atan(bulge);
        }

        /// <summary>
        /// Bulge de l'arc qui part de (sx, sy) TANGENT à la direction donnée et passe par
        /// (ex, ey) — le mode Arc de la commande POLYLIGNE d'AutoCAD.
        ///
        /// Rend 0, c'est-à-dire un segment droit, dans deux cas : l'écart à la tangente
        /// dépasse **165°**, où l'arc se replierait en une boucle presque fermée, et le
        /// point d'arrivée aligné sur la tangente, où il n'y a pas d'arc à faire.
        /// </summary>
        public static double BulgeTangent(double sx, double sy, double angleTangente, double ex, double ey)
        {
            double phi = Math.Atan2(ey - sy, ex - sx);
            double d = NormAngle(phi - angleTangente);
            if (Math.Abs(d) > 165 * Math.PI / 180) return 0;
            double b = Math.Tan(d / 2);
            return Math.Abs(b) < 1e-12 ? 0 : b;
        }

        /// <summary>
        /// Longueur DÉVELOPPÉE d'un chemin : chaque arc compte pour son arc, pas pour sa
        /// corde. C'est la longueur qu'on mesure sur le terrain, et celle le long de
        /// laquelle se répartissent des poteaux ou se lit un métrage.
        /// </summary>
        public static double LongueurChemin(IList<double> pts, IList<double> bulges)
        {
            if (pts == null) return 0;
            int np = pts.Count / 2;
            double total = 0;
            for (int i = 0; i + 1 < np; i++)
            {
                double b = bulges != null && i < bulges.Count ? bulges[i] : 0;
                total += LongueurSegment(pts[2 * i], pts[2 * i + 1],
                                         pts[2 * i + 2], pts[2 * i + 3], b);
            }
            return total;
        }

        /// <summary>
        /// Point situé à <paramref name="distance"/> le long de la longueur développée.
        /// Hors bornes, le point est ramené à l'extrémité et <paramref name="plafonne"/>
        /// le dit — un appelant qui répartit des poteaux doit savoir qu'il a dépassé.
        /// Rend false si le chemin n'a pas de longueur exploitable.
        /// </summary>
        public static bool PointSurChemin(IList<double> pts, IList<double> bulges, double distance,
                                          out double x, out double y, out bool plafonne)
        {
            x = 0; y = 0; plafonne = false;
            if (pts == null) return false;
            int np = pts.Count / 2;
            if (np < 2) return false;

            double total = LongueurChemin(pts, bulges);
            if (!(total > 0)) return false;

            double d = distance;
            if (d <= 0) { d = 0; plafonne = distance < 0; }
            if (d >= total) { d = total; plafonne = distance > total; }

            double reste = d;
            for (int i = 0; i + 1 < np; i++)
            {
                double ax = pts[2 * i], ay = pts[2 * i + 1];
                double bx = pts[2 * i + 2], by = pts[2 * i + 3];
                double b = bulges != null && i < bulges.Count ? bulges[i] : 0;
                double L = LongueurSegment(ax, ay, bx, by, b);
                if (L <= 1e-12) continue;

                if (reste > L + 1e-9) { reste -= L; continue; }

                double f = L > 0 ? reste / L : 0;
                if (f > 1) f = 1;

                if (Math.Abs(b) < EpsBulge)
                {
                    x = ax + (bx - ax) * f;
                    y = ay + (by - ay) * f;
                }
                else
                {
                    double cx, cy, r, a0, sweep;
                    DonneesArc(ax, ay, bx, by, b, out cx, out cy, out r, out a0, out sweep);
                    double ang = a0 + sweep * f;
                    x = cx + r * Math.Cos(ang);
                    y = cy + r * Math.Sin(ang);
                }
                return true;
            }

            // Tout consommé sans retomber dans un segment : c'est le dernier sommet.
            x = pts[2 * (np - 1)];
            y = pts[2 * (np - 1) + 1];
            return true;
        }

        /// <summary>
        /// Portion d'un chemin comprise entre deux métrages, le long de la longueur
        /// DÉVELOPPÉE. Les arcs sont coupés en arcs du MÊME cercle — le bulge valant
        /// `tan(balayage / 4)`, une portion de balayage `s` vaut `tan(s / 4)`.
        ///
        /// C'est la primitive qui permet d'OUVRIR un mur : une porte, c'est le mur jusqu'au
        /// premier jambage, puis le mur depuis le second.
        ///
        /// Les bornes sont ramenées dans `[0 ; longueur]`. Rend **null** si l'intervalle est
        /// vide ou le chemin inexploitable.
        /// </summary>
        public static Chemin SousChemin(IList<double> pts, IList<double> bulges,
                                        double d1, double d2)
        {
            if (pts == null) return null;
            int np = pts.Count / 2;
            if (np < 2) return null;

            double total = LongueurChemin(pts, bulges);
            if (!(total > 0)) return null;

            if (d1 < 0) d1 = 0;
            if (d2 > total) d2 = total;
            if (d2 - d1 <= 1e-9) return null;

            List<double> sortiePts = new List<double>();
            List<double> sortieBulges = new List<double>();
            double parcouru = 0;
            bool commence = false;

            for (int i = 0; i + 1 < np; i++)
            {
                double ax = pts[2 * i], ay = pts[2 * i + 1];
                double bx = pts[2 * i + 2], by = pts[2 * i + 3];
                double bu = bulges != null && i < bulges.Count ? bulges[i] : 0;
                double L = LongueurSegment(ax, ay, bx, by, bu);
                if (L <= 1e-12) continue;

                double s0 = parcouru, s1 = parcouru + L;
                parcouru = s1;

                // Ce que ce segment garde de l'intervalle demandé.
                double e0 = Math.Max(s0, d1), e1 = Math.Min(s1, d2);
                if (e1 - e0 <= 1e-12) continue;

                double f0 = (e0 - s0) / L, f1 = (e1 - s0) / L;
                double p0x, p0y, p1x, p1y, sousBulge;

                if (Math.Abs(bu) < EpsBulge)
                {
                    p0x = ax + (bx - ax) * f0; p0y = ay + (by - ay) * f0;
                    p1x = ax + (bx - ax) * f1; p1y = ay + (by - ay) * f1;
                    sousBulge = 0;
                }
                else
                {
                    double cx, cy, r, a0, sweep;
                    DonneesArc(ax, ay, bx, by, bu, out cx, out cy, out r, out a0, out sweep);
                    double g0 = a0 + sweep * f0, g1 = a0 + sweep * f1;
                    p0x = cx + r * Math.Cos(g0); p0y = cy + r * Math.Sin(g0);
                    p1x = cx + r * Math.Cos(g1); p1y = cy + r * Math.Sin(g1);
                    sousBulge = Math.Tan(sweep * (f1 - f0) / 4.0);
                }

                if (!commence)
                {
                    sortiePts.Add(p0x); sortiePts.Add(p0y);
                    commence = true;
                }
                sortieBulges.Add(sousBulge);
                sortiePts.Add(p1x); sortiePts.Add(p1y);
            }

            if (sortiePts.Count < 4) return null;
            return new Chemin { Pts = sortiePts.ToArray(), Bulges = sortieBulges.ToArray() };
        }

        /// <summary>
        /// Angle de la TANGENTE au métrage donné, le long de la longueur développée. Sert à
        /// orienter un bloc posé sur le chemin — une porte suit le mur qu'elle perce.
        /// Rend false si le chemin est inexploitable.
        /// </summary>
        public static bool TangenteAuMetrage(IList<double> pts, IList<double> bulges,
                                             double distance, out double angle)
        {
            angle = 0;
            if (pts == null) return false;
            int np = pts.Count / 2;
            if (np < 2) return false;

            double total = LongueurChemin(pts, bulges);
            if (!(total > 0)) return false;

            double d = distance;
            if (d < 0) d = 0;
            if (d > total) d = total;

            double reste = d;
            for (int i = 0; i + 1 < np; i++)
            {
                double ax = pts[2 * i], ay = pts[2 * i + 1];
                double bx = pts[2 * i + 2], by = pts[2 * i + 3];
                double bu = bulges != null && i < bulges.Count ? bulges[i] : 0;
                double L = LongueurSegment(ax, ay, bx, by, bu);
                if (L <= 1e-12) continue;
                if (reste > L + 1e-9) { reste -= L; continue; }

                double f = L > 0 ? reste / L : 0;
                if (f > 1) f = 1;
                // Sur un arc, la tangente tourne du balayage parcouru.
                double depart = TangenteDebut(ax, ay, bx, by, bu);
                double sweep = 4 * Math.Atan(bu);
                angle = depart + sweep * f;
                return true;
            }

            angle = TangenteFin(pts[2 * (np - 2)], pts[2 * (np - 2) + 1],
                                pts[2 * (np - 1)], pts[2 * (np - 1) + 1],
                                bulges != null && np - 2 < bulges.Count ? bulges[np - 2] : 0);
            return true;
        }

        /// <summary>
        /// Rayon d'un segment en arc, ou 0 s'il est droit. Sert à refuser un virage plus
        /// serré que la demi-largeur du mur, qui se recouperait lui-même.
        /// </summary>
        public static double RayonArc(double ax, double ay, double bx, double by, double bulge)
        {
            if (Math.Abs(bulge) < EpsBulge) return 0;
            double cx, cy, r, a0, sweep;
            DonneesArc(ax, ay, bx, by, bulge, out cx, out cy, out r, out a0, out sweep);
            return r;
        }

        /// <summary>
        /// Centre du cercle passant par trois points. Rend false s'ils sont alignés.
        /// </summary>
        public static bool CentreCirconscrit(double ax, double ay, double bx, double by,
                                             double mx, double my,
                                             out double ox, out double oy)
        {
            ox = 0; oy = 0;
            double d = 2 * (ax * (by - my) + bx * (my - ay) + mx * (ay - by));
            if (Math.Abs(d) < 1e-12) return false;
            double a2 = ax * ax + ay * ay, b2 = bx * bx + by * by, m2 = mx * mx + my * my;
            ox = (a2 * (by - my) + b2 * (my - ay) + m2 * (ay - by)) / d;
            oy = (a2 * (mx - bx) + b2 * (ax - mx) + m2 * (bx - ax)) / d;
            return true;
        }

        /// <summary>
        /// Bulge de l'arc qui va de (ax, ay) à (bx, by) **en passant par** (mx, my) — le
        /// mode « 3 points » : il sert au PREMIER segment d'un mur courbe, quand il n'y a
        /// pas encore de segment précédent dont hériter la tangente.
        ///
        /// Rend 0 si les trois points sont alignés : il n'y a pas d'arc, c'est un droit.
        /// </summary>
        public static double BulgeTroisPoints(double ax, double ay, double mx, double my,
                                              double bx, double by)
        {
            double ox, oy;
            if (!CentreCirconscrit(ax, ay, bx, by, mx, my, out ox, out oy)) return 0;

            // L'arc bombe du côté OPPOSÉ à son centre. Le point intermédiaire est donc
            // du côté opposé au centre : à droite de la corde (produit vectoriel
            // négatif) ⇒ centre à gauche ⇒ bulge positif.
            double croix = (bx - ax) * (my - ay) - (by - ay) * (mx - ax);
            if (Math.Abs(croix) < 1e-15) return 0;
            int signe = croix < 0 ? 1 : -1;
            return BulgeDepuisCentre(ox, oy, ax, ay, bx, by, signe);
        }

        /// <summary>Longueur développée d'un segment : la corde, ou l'arc.</summary>
        public static double LongueurSegment(double ax, double ay, double bx, double by, double bulge)
        {
            double corde = Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
            if (Math.Abs(bulge) < EpsBulge) return corde;
            double cx, cy, r, a0, sweep;
            DonneesArc(ax, ay, bx, by, bulge, out cx, out cy, out r, out a0, out sweep);
            return Math.Abs(sweep) * r;
        }

        /// <summary>Bulge d'un arc de centre (cx, cy) allant de a à b dans le sens donné.</summary>
        public static double BulgeDepuisCentre(double cx, double cy, double ax, double ay,
                                               double bx, double by, int signeSweep)
        {
            double ang = Math.Atan2(by - cy, bx - cx) - Math.Atan2(ay - cy, ax - cx);
            ang = NormAngle(ang);
            if (signeSweep > 0 && ang < 0) ang += 2 * Math.PI;
            if (signeSweep < 0 && ang > 0) ang -= 2 * Math.PI;
            return Math.Tan(ang / 4);
        }

        /// <summary>
        /// Chemin inversé : les sommets à l'envers et **chaque bulge changé de signe** —
        /// parcourir un arc dans l'autre sens inverse le sens de son balayage. L'oublier
        /// retourne les faces d'un mur courbe.
        /// </summary>
        public static Chemin Inverser(Chemin c)
        {
            if (c == null || c.Pts == null) return null;
            int n = c.NbPoints;
            double[] pts = new double[n * 2];
            for (int i = 0; i < n; i++)
            {
                pts[2 * i] = c.Pts[2 * (n - 1 - i)];
                pts[2 * i + 1] = c.Pts[2 * (n - 1 - i) + 1];
            }
            int nb = c.Bulges == null ? 0 : c.Bulges.Length;
            double[] bulges = new double[nb];
            for (int i = 0; i < nb; i++) bulges[i] = -c.Bulges[nb - 1 - i];
            return new Chemin { Pts = pts, Bulges = bulges };
        }

        // ═════════════════════════════════════════════════════════════════════════
        // L'offset, avec arcs
        // ═════════════════════════════════════════════════════════════════════════

        private sealed class Piece
        {
            internal bool Arc;
            internal double Ax, Ay, Bx, By;
            internal double Dx, Dy;               // direction unitaire, si droit
            internal double Cx, Cy, R;            // centre et rayon, si arc
            internal int SigneSweep;
        }

        /// <summary>
        /// Décale un chemin de <paramref name="d"/> : `+d` va vers `(−dy, dx)`.
        ///
        /// Chaque segment est décalé indépendamment — une droite parallèle, un arc
        /// **concentrique** (même balayage, donc même bulge, extrémités glissées le long
        /// du rayon) — puis les jonctions sont raccordées, et c'est là que tout se joue.
        /// Quatre cas, dans cet ordre :
        ///
        ///   1. les deux extrémités décalées **coïncident** : les segments étaient
        ///      tangents, il n'y a rien à raccorder. C'est le cas normal après un arc
        ///      tracé en mode Arc, qui est tangent par construction ;
        ///   2. droite / droite : intersection des deux droites (et, si elles sont
        ///      parallèles et de même sens, le milieu — sinon l'onglet partirait à
        ///      l'infini) ;
        ///   3. droite / arc ou arc / droite : intersections droite-cercle ;
        ///   4. arc / arc : intersections cercle-cercle.
        ///
        /// Dans les cas 3 et 4 on retient la solution la plus proche des deux extrémités
        /// à raccorder. Aucune solution ⇒ **chanfrein** : un petit segment droit comble
        /// la jonction, et le chemin gagne un sommet.
        ///
        /// Rend **null** quand l'offset « se scinde » — un segment droit qui s'inverse, un
        /// arc dont le rayon tombe sous le décalage, ou un arc dont le balayage change de
        /// signe. L'appelant retombe alors sur son repli, comme dans l'app.
        /// </summary>
        public static Chemin Offset(IList<double> pts, IList<double> bulges, double d)
        {
            if (pts == null) return null;
            int n = pts.Count / 2;
            int nseg = n - 1;
            if (n < 2) return null;

            if (Math.Abs(d) < 1e-12)
            {
                double[] copie = new double[n * 2];
                for (int i = 0; i < n * 2; i++) copie[i] = pts[i];
                double[] bcopie = new double[nseg];
                for (int i = 0; i < nseg; i++) bcopie[i] = Bulge(bulges, i);
                return new Chemin { Pts = copie, Bulges = bcopie };
            }

            Piece[] p = new Piece[nseg];
            for (int i = 0; i < nseg; i++)
            {
                double ax = pts[2 * i], ay = pts[2 * i + 1];
                double bx = pts[2 * i + 2], by = pts[2 * i + 3];
                double bu = Bulge(bulges, i);

                if (Math.Abs(bu) < EpsBulge)
                {
                    double ex = bx - ax, ey = by - ay;
                    double L = Math.Sqrt(ex * ex + ey * ey);
                    if (L < 1e-12) return null;
                    double dx = ex / L, dy = ey / L;
                    double nx = -dy * d, ny = dx * d;
                    p[i] = new Piece
                    {
                        Arc = false,
                        Ax = ax + nx, Ay = ay + ny,
                        Bx = bx + nx, By = by + ny,
                        Dx = dx, Dy = dy
                    };
                }
                else
                {
                    double cx, cy, r, a0, sweep;
                    DonneesArc(ax, ay, bx, by, bu, out cx, out cy, out r, out a0, out sweep);
                    // Le centre est du côté (−dy, dx) quand le bulge est positif : +d
                    // RAPPROCHE donc du centre dans ce cas.
                    double r2 = bu > 0 ? r - d : r + d;
                    if (r2 <= 1e-9) return null;
                    double k = r2 / r;
                    p[i] = new Piece
                    {
                        Arc = true,
                        Ax = cx + (ax - cx) * k, Ay = cy + (ay - cy) * k,
                        Bx = cx + (bx - cx) * k, By = cy + (by - cy) * k,
                        Cx = cx, Cy = cy, R = r2,
                        SigneSweep = sweep >= 0 ? 1 : -1
                    };
                }
            }

            // Raccord des jonctions.
            bool[] chanfrein = new bool[nseg];
            for (int i = 0; i + 1 < nseg; i++)
            {
                Piece s1 = p[i], s2 = p[i + 1];
                double px = s1.Bx, py = s1.By, qx = s2.Ax, qy = s2.Ay;

                bool trouve = false;
                double xx = 0, xy = 0;

                if (Dist(px, py, qx, qy) <= 1e-9)
                {
                    xx = px; xy = py; trouve = true;                       // (1) tangents
                }
                else if (!s1.Arc && !s2.Arc)
                {
                    if (IntersectionDroites(s1.Ax, s1.Ay, s1.Dx, s1.Dy,
                                            s2.Ax, s2.Ay, s2.Dx, s2.Dy, out xx, out xy))
                    {
                        trouve = true;                                     // (2) droite/droite
                    }
                    else if (s1.Dx * s2.Dx + s1.Dy * s2.Dy > 0)
                    {
                        xx = (px + qx) / 2; xy = (py + qy) / 2; trouve = true;
                    }
                }
                else
                {
                    List<double> cands = new List<double>();
                    if (!s1.Arc) IntersectionDroiteCercle(s1.Ax, s1.Ay, s1.Dx, s1.Dy, s2.Cx, s2.Cy, s2.R, cands);
                    else if (!s2.Arc) IntersectionDroiteCercle(s2.Ax, s2.Ay, s2.Dx, s2.Dy, s1.Cx, s1.Cy, s1.R, cands);
                    else IntersectionCercles(s1.Cx, s1.Cy, s1.R, s2.Cx, s2.Cy, s2.R, cands);

                    double meilleur = double.MaxValue;
                    for (int k = 0; k + 1 < cands.Count; k += 2)
                    {
                        double score = Dist(cands[k], cands[k + 1], px, py)
                                     + Dist(cands[k], cands[k + 1], qx, qy);
                        if (score < meilleur)
                        {
                            meilleur = score; xx = cands[k]; xy = cands[k + 1]; trouve = true;
                        }
                    }
                }

                if (trouve)
                {
                    s1.Bx = xx; s1.By = xy;
                    s2.Ax = xx; s2.Ay = xy;
                }
                else
                {
                    chanfrein[i] = true;
                }
            }

            // Contrôle de dégénérescence, puis assemblage.
            List<double> sortiePts = new List<double>();
            List<double> sortieBulges = new List<double>();
            double dernierBx = 0, dernierBy = 0;

            for (int i = 0; i < nseg; i++)
            {
                Piece s = p[i];
                double bulgeSortie;

                if (!s.Arc)
                {
                    // Segment inversé par le raccord : l'offset s'est scindé.
                    if ((s.Bx - s.Ax) * s.Dx + (s.By - s.Ay) * s.Dy < -1e-9) return null;
                    bulgeSortie = 0;
                }
                else
                {
                    double bg = BulgeDepuisCentre(s.Cx, s.Cy, s.Ax, s.Ay, s.Bx, s.By, s.SigneSweep);
                    if (Math.Sign(bg) != s.SigneSweep && Math.Abs(bg) > 1e-9) return null;
                    bulgeSortie = bg;
                }

                sortiePts.Add(s.Ax);
                sortiePts.Add(s.Ay);
                sortieBulges.Add(bulgeSortie);
                dernierBx = s.Bx; dernierBy = s.By;

                if (chanfrein[i])
                {
                    // Le chanfrein est un segment droit de plus : il ajoute un sommet.
                    sortiePts.Add(s.Bx);
                    sortiePts.Add(s.By);
                    sortieBulges.Add(0);
                    dernierBx = p[i + 1].Ax; dernierBy = p[i + 1].Ay;
                }
            }
            sortiePts.Add(dernierBx);
            sortiePts.Add(dernierBy);

            return new Chemin { Pts = sortiePts.ToArray(), Bulges = sortieBulges.ToArray() };
        }

        private static double Bulge(IList<double> bulges, int i)
        {
            if (bulges == null || i < 0 || i >= bulges.Count) return 0;
            return bulges[i];
        }

        private static double Dist(double ax, double ay, double bx, double by)
        {
            double dx = bx - ax, dy = by - ay;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>
        /// Intersection de deux droites, chacune par un point et une direction. Faux si
        /// elles sont parallèles.
        ///
        /// **internal** depuis que COLONNE place un centre à l'intersection de deux axes
        /// décalés : deux arithmétiques d'intersection dans le même dépôt finiraient par
        /// différer, et celle-ci est déjà au banc.
        /// </summary>
        internal static bool IntersectionDroites(double p1x, double p1y, double d1x, double d1y,
                                                double p2x, double p2y, double d2x, double d2y,
                                                out double x, out double y)
        {
            x = 0; y = 0;
            double den = d1x * d2y - d1y * d2x;
            if (Math.Abs(den) < 1e-12) return false;
            double t = ((p2x - p1x) * d2y - (p2y - p1y) * d2x) / den;
            x = p1x + d1x * t;
            y = p1y + d1y * t;
            return true;
        }

        /// <summary>Intersections droite / cercle, empilées à plat dans <paramref name="res"/>.</summary>
        internal static void IntersectionDroiteCercle(double px, double py, double dx, double dy,
                                                     double cx, double cy, double r, List<double> res)
        {
            double fx = px - cx, fy = py - cy;
            double a = dx * dx + dy * dy;
            double b = 2 * (fx * dx + fy * dy);
            double c = fx * fx + fy * fy - r * r;
            double disc = b * b - 4 * a * c;
            if (disc < 0) return;
            double sq = Math.Sqrt(disc);
            double t1 = (-b - sq) / (2 * a), t2 = (-b + sq) / (2 * a);
            res.Add(px + dx * t1); res.Add(py + dy * t1);
            res.Add(px + dx * t2); res.Add(py + dy * t2);
        }

        /// <summary>Intersections cercle / cercle.</summary>
        internal static void IntersectionCercles(double c1x, double c1y, double r1,
                                                double c2x, double c2y, double r2, List<double> res)
        {
            double d = Dist(c1x, c1y, c2x, c2y);
            if (d < 1e-12 || d > r1 + r2 + 1e-12 || d < Math.Abs(r1 - r2) - 1e-12) return;
            double a = (r1 * r1 - r2 * r2 + d * d) / (2 * d);
            double h2 = r1 * r1 - a * a;
            double h = h2 > 0 ? Math.Sqrt(h2) : 0;
            double ux = (c2x - c1x) / d, uy = (c2y - c1y) / d;
            double mx = c1x + ux * a, my = c1y + uy * a;
            res.Add(mx - uy * h); res.Add(my + ux * h);
            res.Add(mx + uy * h); res.Add(my - ux * h);
        }
    }
}
