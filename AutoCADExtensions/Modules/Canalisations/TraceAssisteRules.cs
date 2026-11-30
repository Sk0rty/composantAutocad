using System;
using System.Collections.Generic;

namespace AutoCADExtensions.Modules.Canalisations
{
    /// <summary>
    /// **Les trois aides de tracé demandées à l'essai** : le chanfrein, le sens des
    /// étiquettes, et le suivi à distance constante.
    ///
    /// Les trois sont des décisions de géométrie, donc elles sont ici, pures et tenues
    /// par le banc. Le dessin ne fait que poser ce qu'elles calculent.
    /// </summary>
    public static class TraceAssisteRules
    {
        /// <summary>
        /// L'écart d'un chanfrein, **0,10 m sur chaque côté** — c'est la valeur
        /// demandée, et elle est symétrique : un chanfrein 0,1 × 0,1 sur un angle droit
        /// donne une coupe à 45°.
        /// </summary>
        public const double EcartChanfrein = 0.10;

        /// <summary>
        /// Tolérance d'angle pour reconnaître un angle DROIT, en degrés. Un angle tracé
        /// à la souris ne fait jamais 90,000° : sans tolérance, le chanfrein ne
        /// s'appliquerait qu'aux angles saisis au clavier.
        /// </summary>
        public const double ToleranceAngleDeg = 2.0;

        // ─── Le sens des étiquettes ──────────────────────────────────────────────

        /// <summary>
        /// L'angle d'une étiquette — flèche, diamètre, matériau. Par défaut elle suit le
        /// SENS DU TRACÉ ; inversée, elle le prend à rebours. C'est un demi-tour exact,
        /// pas un miroir : une étiquette retournée reste lisible.
        ///
        /// L'angle rendu est ramené dans [0, 2π[.
        /// </summary>
        public static double AngleEtiquette(double angleTrace, bool inverse)
        {
            if (double.IsNaN(angleTrace) || double.IsInfinity(angleTrace)) return 0;
            double a = inverse ? angleTrace + Math.PI : angleTrace;
            double deuxPi = 2 * Math.PI;
            a %= deuxPi;
            if (a < 0) a += deuxPi;
            return a;
        }

        // ─── Le chanfrein ────────────────────────────────────────────────────────

        /// <summary>
        /// Cet angle, au sommet B entre A et C, est-il DROIT à la tolérance près ?
        /// </summary>
        public static bool AngleDroit(double ax, double ay, double bx, double by,
                                      double cx, double cy, double toleranceDeg)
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
            if (double.IsNaN(toleranceDeg) || toleranceDeg < 0)
                toleranceDeg = ToleranceAngleDeg;
            return Math.Abs(deg - 90.0) <= toleranceDeg;
        }

        /// <summary>
        /// **Chanfreine les angles droits d'un tracé.** Chaque sommet intérieur dont
        /// l'angle est droit est remplacé par DEUX points, à <paramref name="ecart"/> de
        /// lui sur chacune des deux branches — la coupe que le métier appelle un
        /// chanfrein.
        ///
        /// Ce qui n'est pas chanfreiné, et pourquoi :
        ///
        /// - les **extrémités** : elles n'ont pas deux branches ;
        /// - un angle qui **n'est pas droit** : le chanfrein demandé est 0,1 × 0,1, et
        ///   il ne veut rien dire sur un angle quelconque ;
        /// - un sommet dont **une branche est plus courte que l'écart** : le chanfrein
        ///   mangerait le segment voisin et retournerait le tracé. Le sommet reste vif,
        ///   et c'est préférable à une géométrie fausse ;
        /// - un sommet en **arc** : la courbe est déjà un raccord.
        ///
        /// Les coordonnées sont à plat, `x, y, x, y…`. Rend un tracé neuf ; l'original
        /// n'est pas touché. Null si l'entrée est inexploitable.
        /// </summary>
        public static double[] Chanfreiner(IList<double> plat, IList<double> bulges,
                                           double ecart, double toleranceDeg)
        {
            if (plat == null || plat.Count < 6) return null;   // moins de 3 points
            if (plat.Count % 2 != 0) return null;
            if (double.IsNaN(ecart) || ecart <= 0) ecart = EcartChanfrein;

            int n = plat.Count / 2;
            List<double> sortie = new List<double> { plat[0], plat[1] };

            for (int i = 1; i < n - 1; i++)
            {
                double ax = plat[2 * (i - 1)], ay = plat[2 * (i - 1) + 1];
                double bx = plat[2 * i], by = plat[2 * i + 1];
                double cx = plat[2 * (i + 1)], cy = plat[2 * (i + 1) + 1];

                bool arcAvant = bulges != null && i - 1 < bulges.Count
                                && Math.Abs(bulges[i - 1]) > 1e-9;
                bool arcApres = bulges != null && i < bulges.Count
                                && Math.Abs(bulges[i]) > 1e-9;

                double l1 = Distance(ax, ay, bx, by);
                double l2 = Distance(bx, by, cx, cy);

                if (arcAvant || arcApres
                    || !AngleDroit(ax, ay, bx, by, cx, cy, toleranceDeg)
                    || l1 <= ecart || l2 <= ecart)
                {
                    sortie.Add(bx); sortie.Add(by);
                    continue;
                }

                // Deux points, à `ecart` du sommet sur chaque branche.
                sortie.Add(bx + (ax - bx) / l1 * ecart);
                sortie.Add(by + (ay - by) / l1 * ecart);
                sortie.Add(bx + (cx - bx) / l2 * ecart);
                sortie.Add(by + (cy - by) / l2 * ecart);
            }

            sortie.Add(plat[2 * (n - 1)]);
            sortie.Add(plat[2 * (n - 1) + 1]);
            return sortie.ToArray();
        }

        /// <summary>
        /// Le même chanfrein, en rendant aussi les BULGES du tracé neuf. Un chanfrein
        /// n'est posé que sur un sommet dont les deux branches sont droites, donc le
        /// segment de coupe est droit lui aussi : il s'insère avec un bulge nul, et les
        /// autres segments gardent le leur.
        /// </summary>
        public static double[] Chanfreiner(IList<double> plat, IList<double> bulges,
                                           double ecart, double toleranceDeg,
                                           out double[] nouveauxBulges)
        {
            nouveauxBulges = null;
            double[] pts = Chanfreiner(plat, bulges, ecart, toleranceDeg);
            if (pts == null) return null;

            int n = plat.Count / 2;
            if (double.IsNaN(ecart) || ecart <= 0) ecart = EcartChanfrein;
            List<double> sortie = new List<double>();
            for (int seg = 0; seg < n - 1; seg++)
            {
                double b = bulges != null && seg < bulges.Count ? bulges[seg] : 0;
                sortie.Add(b);
                // Ce segment se termine-t-il sur un sommet chanfreiné ? Si oui, le
                // segment de COUPE s'insère juste après, droit.
                int i = seg + 1;
                if (i >= n - 1) continue;
                double ax = plat[2 * (i - 1)], ay = plat[2 * (i - 1) + 1];
                double bx = plat[2 * i], by = plat[2 * i + 1];
                double cx = plat[2 * (i + 1)], cy = plat[2 * (i + 1) + 1];
                bool arcAvant = bulges != null && i - 1 < bulges.Count
                                && Math.Abs(bulges[i - 1]) > 1e-9;
                bool arcApres = bulges != null && i < bulges.Count
                                && Math.Abs(bulges[i]) > 1e-9;
                double l1 = Distance(ax, ay, bx, by);
                double l2 = Distance(bx, by, cx, cy);
                if (arcAvant || arcApres
                    || !AngleDroit(ax, ay, bx, by, cx, cy, toleranceDeg)
                    || l1 <= ecart || l2 <= ecart) continue;
                sortie.Add(0.0);
            }
            nouveauxBulges = sortie.ToArray();
            return pts;
        }

        /// <summary>
        /// Combien de sommets ce tracé verrait chanfreinés. Sert à le DIRE avant de le
        /// faire : un chanfrein qui ne s'applique à rien doit s'annoncer.
        /// </summary>
        public static int CombienDeChanfreins(IList<double> plat, IList<double> bulges,
                                              double ecart, double toleranceDeg)
        {
            double[] apres = Chanfreiner(plat, bulges, ecart, toleranceDeg);
            if (apres == null || plat == null) return 0;
            return (apres.Length - plat.Count) / 2;
        }

        private static double Distance(double ax, double ay, double bx, double by)
        {
            double dx = bx - ax, dy = by - ay;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        // ─── Ce que ces aides obligent à dire ────────────────────────────────────

        /// <summary>Ce que le chanfrein ne fait pas, et pourquoi.</summary>
        public static string CeQueLeChanfreinRefuse()
        {
            return "LE CHANFREIN NE TOUCHE QUE LES ANGLES DROITS, a "
                + ToleranceAngleDeg.ToString("0.##") + " degres pres, et seulement quand"
                + " les DEUX branches sont plus longues que l'ecart de "
                + (EcartChanfrein * 100).ToString("0.##") + " cm. Un angle quelconque"
                + " n'est pas chanfreine : la valeur demandee est 0,1 x 0,1, et elle ne"
                + " veut rien dire ailleurs. Une branche trop courte n'est pas"
                + " chanfreinee non plus : la coupe mangerait le segment voisin et"
                + " retournerait le trace. Un sommet en ARC est laisse tel quel -- une"
                + " courbe est deja un raccord.";
        }

        /// <summary>Ce que l'inversion change, et ce qu'elle ne change pas.</summary>
        public static string CeQueLInversionChange()
        {
            return "INVERSER NE CHANGE QUE LES ETIQUETTES, PAS LE TRACE. La fleche, le"
                + " diametre et le materiau se posent par defaut DANS LE SENS DU TRACE ;"
                + " inversees, elles le prennent a rebours. C'est un demi-tour exact, pas"
                + " un miroir : une etiquette retournee reste lisible. Le sens"
                + " d'ECOULEMENT, lui, vient du trace et de lui seul -- l'inversion ne le"
                + " touche pas, et FILEAU continue de calculer dans le sens ou la"
                + " canalisation a ete dessinee.";
        }
    }
}
