using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using AutoCADExtensions.Modules;
using AutoCADExtensions.Modules.Batiment;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// Le SUPPORT d'un segment décalé : la droite ou le cercle qui le porte, sans ses
    /// bornes. Ce sont les bornes qu'on jette exprès — voir
    /// <see cref="PlacementDeuxAxesRules.PourquoiLeSupportEtPasLeSegment"/>.
    /// </summary>
    public sealed class SupportDecale
    {
        /// <summary>Vrai si le support est un CERCLE (le segment était en arc).</summary>
        public bool EstCercle;
        /// <summary>Point du support : un point de la droite, ou le CENTRE du cercle.</summary>
        public double X;
        /// <summary>Ordonnée de ce point.</summary>
        public double Y;
        /// <summary>Direction unitaire, pour une droite.</summary>
        public double Dx;
        /// <summary>Ordonnée de la direction.</summary>
        public double Dy;
        /// <summary>Rayon, pour un cercle.</summary>
        public double R;
        /// <summary>Index du segment d'où vient ce support.</summary>
        public int Segment;
        /// <summary>Côté retenu : +1 à gauche du sens du tracé, −1 à droite.</summary>
        public int Cote;
        /// <summary>Distance de décalage (m).</summary>
        public double Distance;
    }

    /// <summary>
    /// **Placer un ouvrage par DEUX AXES DÉCALÉS.** Demandé à l'essai :
    /// « pour les colonnes je souhaite également une fonction offset qui va me permettre
    /// de placer le point central à une certaine distance de deux points » — et, à la
    /// question de savoir comment ces deux points donnent la position : deux **axes** à
    /// décaler, chacun désigné dans le dessin avec sa distance, le centre tombant à
    /// l'intersection des deux parallèles. Puis, l'essai suivant : « tu peux élargir
    /// effectivement avec une fonction offset pour les regards, les grilles, les T et les
    /// siphons, de la même manière que les colonnes. »
    ///
    /// C'est le geste du relevé : un ouvrage ponctuel est dans un angle, et ce qui se
    /// mesure sur place, c'est sa distance à **deux faces** — « 15 cm du mur du fond, 30 cm
    /// de la cloison ». Le point d'intersection n'a pas besoin d'exister dans le dessin,
    /// et c'est là tout l'intérêt : l'angle réel est souvent hors plan, ou faux.
    ///
    /// Les **cinq familles** le partagent, et par un seul corps : `COLONNE` l'appelle
    /// directement, `REGARD` et `GRILLE` par <see cref="OuvrageCarre"/>, `TE` et `SIPHON`
    /// par <see cref="OuvragePonctuel"/>. Cinq copies du même dialogue auraient fini par
    /// ne plus proposer la même chose.
    ///
    /// ## Un seul calcul d'offset dans l'extension
    ///
    /// Les deux cas, droit et courbe, viennent des fonctions qui décalent déjà les murs et
    /// les canalisations, avec **la même convention de côté** : la normale est
    /// (−dy, dx) pour `cote = +1`, soit la gauche du sens du tracé — c'est celle de
    /// <see cref="OffsetRules.DecalerPolyligne"/> —, et pour un arc le centre est de ce
    /// côté quand le bulge est positif, donc décaler à gauche **rapproche** du centre :
    /// `r − signe(bulge) × d`, formule reprise mot pour mot de
    /// <see cref="MurArc.Offset"/>. Les trois intersections (droite/droite,
    /// droite/cercle, cercle/cercle) sont celles de `MurArc`, devenues `internal` plutôt
    /// que recopiées : deux arithmétiques d'intersection finiraient par différer.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class PlacementDeuxAxesRules
    {
        /// <summary>
        /// Distance proposée par défaut : celle de l'offset du reste de l'extension, 10 cm.
        /// Elle n'est pas une mesure — c'est une proposition, et la valeur se saisit.
        /// </summary>
        public const double DistanceDefaut = OffsetRules.DistanceDefaut;

        /// <summary>En dessous, deux droites sont parallèles et n'ont pas d'intersection.</summary>
        public const double DeterminantMin = 1e-12;

        /// <summary>
        /// Le mot-clé de l'invite, une seule fois pour les cinq commandes : il est écrit
        /// ici, et non dans chacune, pour qu'on ne puisse pas taper `O` dans l'une et
        /// autre chose dans la suivante.
        /// </summary>
        public const string MotCle = "Offset";

        /// <summary>
        /// Les commandes qui offrent ce placement, telles qu'elles s'écrivent à l'invite.
        /// Le banc contrôle que l'aide de l'extension les nomme toutes les cinq : une
        /// fonction qu'on ne sait pas trouver n'existe qu'à moitié.
        /// </summary>
        public static readonly ReadOnlyCollection<string> Familles =
            new ReadOnlyCollection<string>(new[] { "COLONNE", "REGARD", "GRILLE", "TE", "SIPHON" });

        /// <summary>Longueur en dessous de laquelle un segment est dégénéré (m).</summary>
        public const double LongueurMin = OffsetRules.LongueurMin;

        /// <summary>
        /// Support du segment <paramref name="seg"/> d'une polyligne, décalé de
        /// <paramref name="d"/> du côté <paramref name="cote"/>.
        ///
        /// Rend **null** quand il n'y a rien à décaler : index hors bornes, segment
        /// dégénéré, distance absurde (NaN, infinie), ou arc dont le rayon décalé tombe à
        /// zéro ou passe de l'autre côté du centre — dans ce dernier cas le décalage
        /// s'inverserait, et un centre calculé dessus serait faux sans le dire.
        /// </summary>
        public static SupportDecale Support(IList<double> pts, IList<double> bulges,
                                            int seg, double d, int cote)
        {
            if (pts == null) return null;
            int n = pts.Count / 2;
            if (seg < 0 || seg >= n - 1) return null;
            if (double.IsNaN(d) || double.IsInfinity(d)) return null;

            int sgn = cote >= 0 ? 1 : -1;
            double dSigne = d * sgn;

            double ax = pts[2 * seg], ay = pts[2 * seg + 1];
            double bx = pts[2 * seg + 2], by = pts[2 * seg + 3];
            double bu = Bulge(bulges, seg);

            if (Math.Abs(bu) < MurArc.EpsBulge)
            {
                double ex = bx - ax, ey = by - ay;
                double L = Math.Sqrt(ex * ex + ey * ey);
                if (L < LongueurMin) return null;
                double ux = ex / L, uy = ey / L;
                // La normale de la charte : (−dy, dx) pour le côté +1.
                return new SupportDecale
                {
                    EstCercle = false,
                    X = ax - uy * dSigne,
                    Y = ay + ux * dSigne,
                    Dx = ux,
                    Dy = uy,
                    Segment = seg,
                    Cote = sgn,
                    Distance = d
                };
            }

            double cx, cy, r, a0, sweep;
            MurArc.DonneesArc(ax, ay, bx, by, bu, out cx, out cy, out r, out a0, out sweep);
            // Même formule que MurArc.Offset : le centre est du côté (−dy, dx) quand le
            // bulge est positif, donc un décalage positif rapproche du centre.
            double r2 = bu > 0 ? r - dSigne : r + dSigne;
            if (r2 <= 1e-9) return null;

            return new SupportDecale
            {
                EstCercle = true,
                X = cx,
                Y = cy,
                R = r2,
                Segment = seg,
                Cote = sgn,
                Distance = d
            };
        }

        /// <summary>
        /// Le POINT CENTRAL : l'intersection des deux supports la plus proche du repère
        /// donné. <paramref name="nbSolutions"/> rend le nombre d'intersections trouvées,
        /// pour que la commande puisse dire qu'il y en avait deux et laquelle a servi.
        ///
        /// Rend **false** quand il n'y a pas d'intersection : deux droites parallèles,
        /// deux cercles disjoints ou concentriques, une droite qui passe à côté du cercle.
        /// C'est un refus à dire, pas un point à inventer.
        /// </summary>
        public static bool PointCentral(SupportDecale a, SupportDecale b,
                                        double repereX, double repereY,
                                        out double x, out double y, out int nbSolutions)
        {
            x = 0; y = 0; nbSolutions = 0;
            if (a == null || b == null) return false;
            if (double.IsNaN(repereX) || double.IsNaN(repereY)) return false;

            List<double> cands = new List<double>();

            if (!a.EstCercle && !b.EstCercle)
            {
                double xx, yy;
                if (MurArc.IntersectionDroites(a.X, a.Y, a.Dx, a.Dy,
                                               b.X, b.Y, b.Dx, b.Dy, out xx, out yy))
                {
                    cands.Add(xx); cands.Add(yy);
                }
            }
            else if (!a.EstCercle)
            {
                MurArc.IntersectionDroiteCercle(a.X, a.Y, a.Dx, a.Dy, b.X, b.Y, b.R, cands);
            }
            else if (!b.EstCercle)
            {
                MurArc.IntersectionDroiteCercle(b.X, b.Y, b.Dx, b.Dy, a.X, a.Y, a.R, cands);
            }
            else
            {
                MurArc.IntersectionCercles(a.X, a.Y, a.R, b.X, b.Y, b.R, cands);
            }

            // Deux racines confondues (droite tangente, cercles tangents) : c'est UNE
            // solution, et l'annoncer comme deux serait faux.
            cands = Dedoublonner(cands);
            nbSolutions = cands.Count / 2;
            if (nbSolutions == 0) return false;

            double meilleure = double.MaxValue;
            for (int i = 0; i + 1 < cands.Count; i += 2)
            {
                double dx = cands[i] - repereX, dy = cands[i + 1] - repereY;
                double d2 = dx * dx + dy * dy;
                if (d2 < meilleure)
                {
                    meilleure = d2;
                    x = cands[i];
                    y = cands[i + 1];
                }
            }
            return true;
        }

        /// <summary>
        /// Le repère qui sert à choisir entre deux solutions : le MILIEU des deux clics de
        /// côté. Les deux clics encadrent l'angle où l'on travaille, donc leur milieu en
        /// est la meilleure approximation disponible — et elle ne coûte aucune invite de
        /// plus.
        /// </summary>
        public static void RepereDuChoix(double clic1X, double clic1Y,
                                         double clic2X, double clic2Y,
                                         out double x, out double y)
        {
            x = (clic1X + clic2X) / 2.0;
            y = (clic1Y + clic2Y) / 2.0;
        }

        /// <summary>
        /// Distance du point trouvé à un support, pour CONTRÔLER après coup ce qui vient
        /// d'être calculé : elle doit valoir la distance demandée. Un écart signalerait
        /// une erreur d'arithmétique, pas un choix.
        /// </summary>
        public static double DistanceAuSupport(SupportDecale s, double x, double y)
        {
            if (s == null) return double.NaN;
            if (s.EstCercle)
            {
                double dx = x - s.X, dy = y - s.Y;
                return Math.Abs(Math.Sqrt(dx * dx + dy * dy) - s.R);
            }
            // Distance d'un point à une droite portée par (X, Y) et (Dx, Dy) unitaire.
            double vx = x - s.X, vy = y - s.Y;
            return Math.Abs(vx * s.Dy - vy * s.Dx);
        }

        /// <summary>Le compte rendu d'un support, pour que la commande dise ce qu'elle a pris.</summary>
        public static string Libelle(SupportDecale s)
        {
            if (s == null) return "aucun support";
            return (s.Distance * 100).ToString("0.##",
                       System.Globalization.CultureInfo.InvariantCulture)
                + " cm du segment " + s.Segment.ToString(
                       System.Globalization.CultureInfo.InvariantCulture)
                + ", cote " + (s.Cote > 0 ? "gauche" : "droit")
                + (s.EstCercle ? " (arc, rayon decale "
                    + s.R.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)
                    + " m)" : "");
        }

        /// <summary>Ce que la question posée a tranché, et ce qu'elle a écarté.</summary>
        public static string DeuxAxesPasDeuxPoints()
        {
            return "LE CENTRE EST A L'INTERSECTION DE DEUX AXES DECALES, pas a"
                + " l'intersection de deux cercles de mesure. Vous designez deux OBJETS --"
                + " mur, cloison, canalisation --, le cote et la distance de chacun, et le"
                + " centre tombe la ou les deux paralleles se croisent. Le croisement n'a"
                + " pas besoin d'exister dans le dessin : l'angle reel est souvent hors"
                + " plan, ou faux, et c'est tout l'interet.";
        }

        /// <summary>Pourquoi le support, et non le segment borné.</summary>
        public static string PourquoiLeSupportEtPasLeSegment()
        {
            return "LES BORNES DU SEGMENT SONT JETEES EXPRES. Un mur de 2 m et une cloison"
                + " de 3 m qui ne se touchent pas delimitent quand meme un angle, et c'est"
                + " dans cet angle que la colonne descend. Exiger que les deux paralleles"
                + " se croisent ENTRE leurs extremites refuserait le cas le plus courant"
                + " du releve. Le controle qui reste est le bon : la distance du point"
                + " trouve a chaque support doit valoir celle qui a ete demandee.";
        }

        /// <summary>Pourquoi deux solutions peuvent exister, et laquelle est prise.</summary>
        public static string PourquoiDeuxSolutionsParfois()
        {
            return "DEUX DROITES NE SE CROISENT QU'UNE FOIS, MAIS UN ARC CHANGE CELA : une"
                + " droite coupe un cercle en DEUX points, deux cercles aussi. La solution"
                + " retenue est la plus proche du MILIEU DES DEUX CLICS de cote -- les deux"
                + " clics encadrent l'angle ou l'on travaille. La commande dit qu'il y en"
                + " avait deux.";
        }

        private static List<double> Dedoublonner(List<double> plat)
        {
            List<double> res = new List<double>();
            for (int i = 0; i + 1 < plat.Count; i += 2)
            {
                bool deja = false;
                for (int j = 0; j + 1 < res.Count; j += 2)
                {
                    if (Math.Abs(res[j] - plat[i]) < 1e-9
                        && Math.Abs(res[j + 1] - plat[i + 1]) < 1e-9)
                    {
                        deja = true;
                        break;
                    }
                }
                if (!deja) { res.Add(plat[i]); res.Add(plat[i + 1]); }
            }
            return res;
        }

        private static double Bulge(IList<double> bulges, int i)
        {
            return bulges != null && i >= 0 && i < bulges.Count ? bulges[i] : 0.0;
        }
    }
}
