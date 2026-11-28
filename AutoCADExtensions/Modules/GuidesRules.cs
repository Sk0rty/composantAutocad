using System;
using System.Collections.Generic;

namespace AutoCADExtensions.Modules
{
    /// <summary>Nature d'une ligne de guidage, et donc ce qu'elle a fait au point.</summary>
    public enum TypeGuide
    {
        /// <summary>Direction accrochée depuis le dernier point posé.</summary>
        Direction,
        /// <summary>Même X qu'un point clé existant — une verticale.</summary>
        AlignementX,
        /// <summary>Même Y qu'un point clé existant — une horizontale.</summary>
        AlignementY,
        /// <summary>Prolongement d'une face existante, au-delà de son extrémité.</summary>
        Prolongement
    }

    /// <summary>Une ligne de guidage à afficher : du point de référence au point ajusté.</summary>
    public sealed class Guide
    {
        public double Ax, Ay, Bx, By;
        public TypeGuide Type;
    }

    /// <summary>
    /// Ce que la récolte a trouvé dans le dessin : directions candidates, points clés
    /// et segments dont on peut suivre le prolongement.
    /// </summary>
    public sealed class Aides
    {
        /// <summary>Directions candidates en radians, modulo π, triées.</summary>
        public double[] Directions;
        /// <summary>Points clés en coordonnées plates (x, y, x, y…).</summary>
        public double[] PointsCles;
        /// <summary>Segments en coordonnées plates (ax, ay, bx, by, …).</summary>
        public double[] Segments;
        /// <summary>Vrai si le plafond de segments a été atteint et la récolte écourtée.</summary>
        public bool Tronque;

        public int NbPoints { get { return PointsCles == null ? 0 : PointsCles.Length / 2; } }
        public int NbSegments { get { return Segments == null ? 0 : Segments.Length / 4; } }
    }

    /// <summary>Le point ajusté, et de quoi expliquer à l'écran pourquoi il a bougé.</summary>
    public sealed class Ajustement
    {
        public double X, Y;
        /// <summary>Les lignes à dessiner.</summary>
        public List<Guide> Guides = new List<Guide>();
        /// <summary>Vrai si une direction a été accrochée.</summary>
        public bool DirectionAccrochee;
        /// <summary>Angle ORIENTÉ du rayon accroché (radians) — valide si ci-dessus.</summary>
        public double AngleDirection;
        /// <summary>Les alignements retenus, dans l'ordre d'application.</summary>
        public List<TypeGuide> Alignements = new List<TypeGuide>();
        /// <summary>Vrai si le point brut a effectivement été déplacé.</summary>
        public bool Change;
    }

    /// <summary>
    /// Lignes de guidage du tracé : port de `arod-wall-aids.js` de l'app, lui-même port
    /// de `WallDrawingAids.cs`.
    ///
    /// Le principe est celui du repérage polaire et objet d'AutoCAD, mais nourri par la
    /// GÉOMÉTRIE DÉJÀ DESSINÉE plutôt que par des angles fixes : on récolte une fois les
    /// directions des faces existantes, leurs points clés et leurs segments, puis à chaque
    /// mouvement de souris on ajuste le point du curseur.
    ///
    /// Trois étapes, dans cet ordre, et l'ordre compte :
    ///
    ///   1. **direction** — la direction candidate la plus proche à ≤ 2° ; le point est
    ///      reprojeté à la MÊME distance de l'ancre, dans le sens visé. Demande une ancre,
    ///      et désactivée en mode arc, où la tangente décide déjà de la direction ;
    ///   2. **alignement** — un point clé partageant le X ou le Y à ≤ tolérance, ou le
    ///      PROLONGEMENT d'un segment (projeté à ≤ tolérance de sa droite support, mais
    ///      au-delà de son extrémité) ;
    ///   3. **combinaison** — direction accrochée : le point devient l'intersection du
    ///      rayon de direction et de la meilleure ligne d'alignement, et n'est retenue que
    ///      si elle reste à ≤ 3·tolérance du point reprojeté. Sans direction, X et Y
    ///      s'appliquent indépendamment (donc un coin si les deux jouent), et le
    ///      prolongement seulement à défaut des deux.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class GuidesRules
    {
        /// <summary>Tolérance angulaire d'accrochage d'une direction (degrés).</summary>
        public const double AngleDeg = 2.0;

        /// <summary>
        /// Tolérance positionnelle, en FRACTION de la hauteur de la vue : une aide doit
        /// rester à distance constante À L'ÉCRAN, sinon elle devient inutilisable en zoom
        /// arrière et insaisissable en zoom avant.
        /// </summary>
        public const double TolVue = 0.01;

        /// <summary>Deux directions plus proches que cela sont la même (degrés).</summary>
        public const double DedupeDeg = 0.5;

        /// <summary>Plafond de segments récoltés, comme `WallDrawingAids`.</summary>
        public const int MaxSegments = 20000;

        /// <summary>
        /// Facteur de tolérance pour accepter l'intersection direction × alignement :
        /// au-delà, l'intersection est trop loin du point visé et la direction gagne seule.
        /// </summary>
        public const double FacteurAlignSurDirection = 3.0;

        /// <summary>
        /// Directions toujours proposées, même dans un dessin vide (degrés) : l'horizontale,
        /// la verticale et les deux diagonales.
        /// </summary>
        public static readonly double[] DirectionsSemeesDeg = { 0, 45, 90, 135 };

        private const double Deg = Math.PI / 180.0;
        private const double Eps = 1e-9;

        /// <summary>
        /// Angle ramené dans [0 ; π[ — une direction n'est pas orientée : une face
        /// horizontale parcourue dans un sens ou dans l'autre donne la même candidate.
        /// </summary>
        public static double NormDir(double a)
        {
            double r = a % Math.PI;
            if (r < 0) r += Math.PI;
            if (Math.PI - r < 1e-12) r = 0;
            return r;
        }

        /// <summary>Écart entre deux directions, dans [0 ; π/2].</summary>
        public static double EcartDir(double a, double b)
        {
            double d = Math.Abs(NormDir(a) - NormDir(b));
            if (d > Math.PI / 2) d = Math.PI - d;
            return d;
        }

        /// <summary>
        /// Tolérance positionnelle en unités du dessin, depuis la hauteur de la vue.
        /// Rend 0 si la vue est inexploitable — et 0 désactive proprement les alignements.
        /// </summary>
        public static double Tolerance(double hauteurVue)
        {
            return hauteurVue > 0 && !double.IsInfinity(hauteurVue) ? TolVue * hauteurVue : 0;
        }

        /// <summary>
        /// Directions candidates : les semées d'abord, exactes, puis les récoltées triées,
        /// chacune retenue seulement si elle ne double pas une précédente à
        /// <see cref="DedupeDeg"/> près. Sans ce dédoublonnage, un plan un peu fourni
        /// propose des dizaines de directions à 0,1° l'une de l'autre et l'accrochage
        /// devient un tirage au sort.
        /// </summary>
        public static double[] DedupeDirections(IList<double> brutes)
        {
            List<double> sortie = new List<double>();
            for (int i = 0; i < DirectionsSemeesDeg.Length; i++)
                sortie.Add(NormDir(DirectionsSemeesDeg[i] * Deg));

            double tol = DedupeDeg * Deg;
            if (brutes != null)
            {
                List<double> triees = new List<double>();
                for (int i = 0; i < brutes.Count; i++) triees.Add(NormDir(brutes[i]));
                triees.Sort();
                for (int i = 0; i < triees.Count; i++)
                {
                    bool double_ = false;
                    for (int k = 0; k < sortie.Count; k++)
                        if (EcartDir(triees[i], sortie[k]) <= tol) { double_ = true; break; }
                    if (!double_) sortie.Add(triees[i]);
                }
            }
            sortie.Sort();
            return sortie.ToArray();
        }

        /// <summary>
        /// Accroche la direction ancre → cible sur la candidate la plus proche, si l'écart
        /// ne dépasse pas <paramref name="tolDeg"/>. Le point est reprojeté à la MÊME
        /// distance de l'ancre : on corrige l'angle, jamais la longueur, parce que
        /// l'utilisateur vise d'abord une longueur à l'écran.
        /// </summary>
        public static bool AccrocheDirection(double ancreX, double ancreY,
                                             double cibleX, double cibleY,
                                             IList<double> directions, double tolDeg,
                                             out double px, out double py,
                                             out double angle, out double direction)
        {
            px = cibleX; py = cibleY; angle = 0; direction = 0;
            if (directions == null || directions.Count == 0) return false;

            double dx = cibleX - ancreX, dy = cibleY - ancreY;
            double dist = Math.Sqrt(dx * dx + dy * dy);
            if (dist < Eps) return false;

            double theta = Math.Atan2(dy, dx);
            double meilleure = 0, meilleurEcart = double.MaxValue;
            for (int i = 0; i < directions.Count; i++)
            {
                double e = EcartDir(theta, directions[i]);
                if (e < meilleurEcart) { meilleurEcart = e; meilleure = directions[i]; }
            }
            if (meilleurEcart > tolDeg * Deg + 1e-12) return false;

            double ux = Math.Cos(meilleure), uy = Math.Sin(meilleure);
            // La candidate n'est pas orientée : on la retourne vers la cible.
            if (ux * dx + uy * dy < 0) { ux = -ux; uy = -uy; }

            px = ancreX + ux * dist;
            py = ancreY + uy * dist;
            angle = Math.Atan2(uy, ux);
            direction = meilleure;
            return true;
        }

        // ═════════════════════════════════════════════════════════════════════════
        // Lignes d'alignement
        // ═════════════════════════════════════════════════════════════════════════

        private sealed class Ligne
        {
            internal TypeGuide Type;
            internal double Dist;
            internal double X, Y;                 // AlignementX / AlignementY
            internal double Ax, Ay, Ux, Uy;       // Prolongement : droite support
            internal double ProjX, ProjY;         // Prolongement : projection du point
            internal double RefX, RefY;           // d'où partira la ligne à l'écran
        }

        private static void MeilleuresLignes(double bx, double by, Aides aides, double tol,
                                             out Ligne lx, out Ligne ly, out Ligne lext)
        {
            lx = null; ly = null; lext = null;
            if (aides == null) return;

            if (aides.PointsCles != null)
            {
                for (int i = 0; i + 1 < aides.PointsCles.Length; i += 2)
                {
                    double px = aides.PointsCles[i], py = aides.PointsCles[i + 1];
                    double dx = Math.Abs(px - bx);
                    if (dx <= tol && (lx == null || dx < lx.Dist))
                        lx = new Ligne { Type = TypeGuide.AlignementX, Dist = dx, X = px, RefX = px, RefY = py };
                    double dy = Math.Abs(py - by);
                    if (dy <= tol && (ly == null || dy < ly.Dist))
                        ly = new Ligne { Type = TypeGuide.AlignementY, Dist = dy, Y = py, RefX = px, RefY = py };
                }
            }

            if (aides.Segments != null)
            {
                for (int i = 0; i + 3 < aides.Segments.Length; i += 4)
                {
                    double ax = aides.Segments[i], ay = aides.Segments[i + 1];
                    double sbx = aides.Segments[i + 2], sby = aides.Segments[i + 3];
                    double vx = sbx - ax, vy = sby - ay;
                    double L = Math.Sqrt(vx * vx + vy * vy);
                    if (L < Eps) continue;
                    double ux = vx / L, uy = vy / L;
                    double rx = bx - ax, ry = by - ay;
                    double t = rx * ux + ry * uy;

                    // En face du segment : ce n'est pas un prolongement, c'est un
                    // alignement latéral — et il n'a pas de sens ici.
                    if (t >= 0 && t <= L) continue;

                    double d = Math.Abs(rx * uy - ry * ux);
                    if (d <= tol && (lext == null || d < lext.Dist))
                    {
                        lext = new Ligne
                        {
                            Type = TypeGuide.Prolongement,
                            Dist = d,
                            Ax = ax, Ay = ay, Ux = ux, Uy = uy,
                            ProjX = ax + ux * t, ProjY = ay + uy * t,
                            // La ligne part de l'extrémité dont on prolonge.
                            RefX = t < 0 ? ax : sbx,
                            RefY = t < 0 ? ay : sby
                        };
                    }
                }
            }
        }

        /// <summary>Intersection du rayon (origine, angle) avec une ligne d'alignement.</summary>
        private static bool IntersectionRayon(double ox, double oy, double angle, Ligne L,
                                              out double x, out double y)
        {
            x = 0; y = 0;
            double dx = Math.Cos(angle), dy = Math.Sin(angle);
            double px, py, ux, uy;
            if (L.Type == TypeGuide.AlignementX) { px = L.X; py = 0; ux = 0; uy = 1; }
            else if (L.Type == TypeGuide.AlignementY) { px = 0; py = L.Y; ux = 1; uy = 0; }
            else { px = L.Ax; py = L.Ay; ux = L.Ux; uy = L.Uy; }

            double den = dx * uy - dy * ux;
            if (Math.Abs(den) < 1e-12) return false;
            double t = ((px - ox) * uy - (py - oy) * ux) / den;
            if (t <= 0) return false;                  // derrière l'ancre : sans objet
            x = ox + dx * t;
            y = oy + dy * t;
            return true;
        }

        /// <summary>
        /// Ajuste le point du curseur selon les aides. Voir l'en-tête de la classe pour
        /// les trois étapes et leurs priorités.
        /// </summary>
        /// <param name="aAncre">Faux pour le premier point du tracé : pas de direction.</param>
        /// <param name="modeArc">Vrai en mode arc : la direction est déjà imposée par la
        /// tangente, l'accrocher se battrait avec elle.</param>
        public static Ajustement Appliquer(bool aAncre, double ancreX, double ancreY,
                                           double cibleX, double cibleY,
                                           Aides aides, double tolMonde, bool modeArc,
                                           double tolDeg)
        {
            Ajustement res = new Ajustement { X = cibleX, Y = cibleY };

            // (1) direction
            bool dirOk = false;
            double bx = cibleX, by = cibleY, angle = 0, dirRetenue = 0;
            if (aAncre && !modeArc && aides != null)
            {
                dirOk = AccrocheDirection(ancreX, ancreY, cibleX, cibleY, aides.Directions,
                                          tolDeg, out bx, out by, out angle, out dirRetenue);
                if (!dirOk) { bx = cibleX; by = cibleY; }
            }

            double px = bx, py = by;
            List<Ligne> retenues = new List<Ligne>();

            // (2) lignes d'alignement autour du point reprojeté — ou du point brut.
            Ligne lx, ly, lext;
            if (tolMonde > 0) MeilleuresLignes(bx, by, aides, tolMonde, out lx, out ly, out lext);
            else { lx = null; ly = null; lext = null; }

            if (!dirOk)
            {
                if (lx != null || ly != null)
                {
                    // X et Y sont indépendants : les deux ensemble donnent un coin.
                    if (lx != null) { px = lx.X; retenues.Add(lx); }
                    if (ly != null) { py = ly.Y; retenues.Add(ly); }
                }
                else if (lext != null)
                {
                    px = lext.ProjX; py = lext.ProjY;
                    retenues.Add(lext);
                }
            }
            else
            {
                // (3) la meilleure ligne qui coupe le rayon ASSEZ PRÈS du point visé.
                List<Ligne> cands = new List<Ligne>();
                if (lx != null) cands.Add(lx);
                if (ly != null) cands.Add(ly);
                if (lext != null) cands.Add(lext);
                cands.Sort(delegate (Ligne a, Ligne b) { return a.Dist.CompareTo(b.Dist); });

                for (int i = 0; i < cands.Count; i++)
                {
                    double ix, iy;
                    if (!IntersectionRayon(ancreX, ancreY, angle, cands[i], out ix, out iy)) continue;
                    double ecart = Math.Sqrt((ix - bx) * (ix - bx) + (iy - by) * (iy - by));
                    if (ecart <= FacteurAlignSurDirection * tolMonde + 1e-12)
                    {
                        px = ix; py = iy;
                        retenues.Add(cands[i]);
                        break;
                    }
                }
            }

            res.X = px; res.Y = py;
            if (dirOk)
            {
                res.DirectionAccrochee = true;
                res.AngleDirection = angle;
                res.Guides.Add(new Guide
                {
                    Ax = ancreX, Ay = ancreY, Bx = px, By = py, Type = TypeGuide.Direction
                });
            }
            for (int i = 0; i < retenues.Count; i++)
            {
                res.Alignements.Add(retenues[i].Type);
                res.Guides.Add(new Guide
                {
                    Ax = retenues[i].RefX, Ay = retenues[i].RefY,
                    Bx = px, By = py, Type = retenues[i].Type
                });
            }
            res.Change = dirOk || retenues.Count > 0;
            return res;
        }

        /// <summary>
        /// Libellé court de ce qui s'est accroché, pour la ligne de commande.
        /// Rend null si rien n'a bougé.
        /// </summary>
        public static string Libelle(Ajustement a)
        {
            if (a == null || !a.Change) return null;
            List<string> bouts = new List<string>();
            if (a.DirectionAccrochee)
            {
                double deg = a.AngleDirection / Deg;
                while (deg < 0) deg += 360;
                bouts.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                                        "direction {0:0.#}°", deg));
            }
            for (int i = 0; i < a.Alignements.Count; i++)
            {
                if (a.Alignements[i] == TypeGuide.AlignementX) bouts.Add("aligné en X");
                else if (a.Alignements[i] == TypeGuide.AlignementY) bouts.Add("aligné en Y");
                else if (a.Alignements[i] == TypeGuide.Prolongement) bouts.Add("prolongement");
            }
            return bouts.Count == 0 ? null : string.Join(" · ", bouts.ToArray());
        }

        /// <summary>
        /// Ajoute aux aides les faces du tracé EN COURS — celui qu'on est en train de
        /// cliquer, qui n'est pas encore dans le dessin et que la récolte ne peut donc pas
        /// avoir vu.
        ///
        /// **C'est un ajout par rapport à l'app**, qui ne récolte que l'existant. La raison
        /// est d'usage : refermer un rectangle en retombant sur l'alignement de son premier
        /// point est le geste le plus courant du tracé de murs, et sans cela il faut viser
        /// au pixel.
        ///
        /// La convention des points clés — début et MILIEU de chaque face, jamais la fin —
        /// a ici un effet heureux : le dernier point posé n'est le début d'aucune face
        /// terminée, donc il n'est pas un point clé, donc il ne retient pas le curseur
        /// collé à lui. Le premier point, lui, en est un : on peut refermer dessus.
        ///
        /// Les segments en arc sont sautés, comme partout ailleurs.
        /// </summary>
        public static Aides Augmenter(Aides baseAides, IList<double> tracePlat, IList<double> bulges)
        {
            List<double> dirs = new List<double>();
            List<double> pts = new List<double>();
            List<double> segs = new List<double>();

            if (baseAides != null)
            {
                if (baseAides.Directions != null) dirs.AddRange(baseAides.Directions);
                if (baseAides.PointsCles != null) pts.AddRange(baseAides.PointsCles);
                if (baseAides.Segments != null) segs.AddRange(baseAides.Segments);
            }

            int np = tracePlat == null ? 0 : tracePlat.Count / 2;
            for (int i = 0; i + 1 < np; i++)
            {
                double b = bulges != null && i < bulges.Count ? bulges[i] : 0;
                if (Math.Abs(b) > Eps) continue;                    // arc : sauté

                double ax = tracePlat[2 * i], ay = tracePlat[2 * i + 1];
                double bx = tracePlat[2 * i + 2], by = tracePlat[2 * i + 3];
                double dx = bx - ax, dy = by - ay;
                if (Math.Sqrt(dx * dx + dy * dy) < Eps) continue;

                dirs.Add(NormDir(Math.Atan2(dy, dx)));
                pts.Add(ax); pts.Add(ay);
                pts.Add((ax + bx) / 2); pts.Add((ay + by) / 2);
                segs.Add(ax); segs.Add(ay); segs.Add(bx); segs.Add(by);
            }

            return new Aides
            {
                Directions = DedupeDirections(dirs),
                PointsCles = pts.ToArray(),
                Segments = segs.ToArray(),
                Tronque = baseAides != null && baseAides.Tronque
            };
        }

        // ═════════════════════════════════════════════════════════════════════════
        // Récolte
        // ═════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Accumule les faces récoltées puis rend les aides. Le plafond
        /// <see cref="MaxSegments"/> protège un dessin très fourni : au-delà, chaque
        /// mouvement de souris coûterait plus que le confort qu'il apporte.
        /// </summary>
        public sealed class Recolte
        {
            private readonly List<double> _dirs = new List<double>();
            private readonly List<double> _pts = new List<double>();
            private readonly List<double> _segs = new List<double>();
            private bool _tronque;
            private readonly int _max;

            public Recolte() : this(MaxSegments) { }
            public Recolte(int max) { _max = max > 0 ? max : MaxSegments; }

            /// <summary>Vrai si le plafond est atteint : l'appelant peut arrêter de parcourir.</summary>
            public bool Plein { get { return _segs.Count / 4 >= _max; } }

            /// <summary>
            /// Ajoute une face DROITE. Un segment de longueur nulle est ignoré : il n'a ni
            /// direction ni prolongement.
            ///
            /// Les points clés d'une face sont son DÉBUT et son MILIEU — pas sa fin, qui est
            /// le début de la suivante : sur un contour fermé, tous les sommets sont donc
            /// couverts sans doublon.
            /// </summary>
            public bool Ajoute(double ax, double ay, double bx, double by)
            {
                double dx = bx - ax, dy = by - ay;
                if (double.IsNaN(dx) || double.IsNaN(dy)) return false;
                if (Math.Sqrt(dx * dx + dy * dy) < Eps) return false;
                if (Plein) { _tronque = true; return false; }

                _dirs.Add(NormDir(Math.Atan2(dy, dx)));
                _pts.Add(ax); _pts.Add(ay);
                _pts.Add((ax + bx) / 2); _pts.Add((ay + by) / 2);
                _segs.Add(ax); _segs.Add(ay); _segs.Add(bx); _segs.Add(by);
                return true;
            }

            public Aides Terminer()
            {
                return new Aides
                {
                    Directions = DedupeDirections(_dirs),
                    PointsCles = _pts.ToArray(),
                    Segments = _segs.ToArray(),
                    Tronque = _tronque
                };
            }
        }
    }
}
