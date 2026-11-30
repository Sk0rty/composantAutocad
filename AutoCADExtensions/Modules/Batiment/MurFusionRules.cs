using System;
using System.Collections.Generic;

namespace AutoCADExtensions.Modules.Batiment
{
    /// <summary>
    /// **Qui fusionne avec qui, et pourquoi la fusion ferme le mur.**
    ///
    /// Un mur était posé en **un contour par tronçon** : chaque changement de largeur,
    /// chaque arc, chaque commande ouvrait sa propre polyligne fermée. Deux murs qui se
    /// touchent restaient donc deux objets, et leurs faces se croisaient dans l'angle —
    /// d'où le liseré en coin et l'échancrure qu'on voit à l'écran dès qu'un refend
    /// arrive sur un pan existant.
    ///
    /// La fusion réunit ces contours en **un seul**, et c'est elle qui ferme le mur :
    /// l'union de deux contours qui se chevauchent n'a plus de face intérieure dans le
    /// recouvrement, donc plus de trait en travers.
    ///
    /// ## La règle, et elle est stricte
    ///
    /// **Un mur ne fusionne qu'avec un mur du MÊME type.** Les murs de sous-sol entre
    /// eux, ceux de RDC entre eux, les cloisons entre elles. Jamais l'un avec l'autre :
    /// ils n'ont ni le même calque (`A220` / `A210` / `A230`), ni la même hachure
    /// (`AH2` / `AH1` / `AH3`), ni la même hauteur, et une entité ne peut porter qu'un
    /// calque. Fusionner une cloison dans un mur de RDC ferait disparaître la cloison du
    /// relevé, pas seulement de l'écran.
    ///
    /// Le **muret** d'aménagement extérieur suit la même règle pour la même raison : il
    /// vit sur `A800`, et il ne fusionne qu'avec un muret.
    ///
    /// ## Ce que la fusion détruit
    ///
    /// Elle **remplace** les contours d'origine par leur union : les objets fusionnés
    /// sont effacés. C'est pour cela qu'elle ne touche que ce qu'elle reconnaît —
    /// une polyligne **fermée**, portant les **XData de mur** de cette extension, du
    /// **même type**, et dont la boîte englobante **chevauche** celle du mur qu'on pose.
    /// Une polyligne quelconque posée sur le même calque par quelqu'un d'autre n'entre
    /// jamais dans l'union.
    ///
    /// **Ce passage ne dessine rien.** Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class MurFusionRules
    {
        /// <summary>
        /// Marge de recouvrement, en unités dessin (**1 mm**). Deux contours qui se
        /// touchent exactement, bord à bord, doivent fusionner : sans cette marge,
        /// l'arithmétique flottante les déclarerait disjoints une fois sur deux.
        /// </summary>
        public const double MargeContact = 0.001;

        /// <summary>Ces deux types de mur peuvent-ils fusionner ?</summary>
        public static bool PeutFusionner(WallType a, WallType b)
        {
            return a == b;
        }

        /// <summary>
        /// Les boîtes englobantes de deux contours se touchent-elles ? Pré-filtre pur et
        /// bon marché : ce qui ne se touche même pas de loin ne peut pas s'unir, et on
        /// évite d'ouvrir l'entité pour rien. Les coordonnées sont à plat,
        /// `x, y, x, y…`, comme partout dans ce module.
        /// </summary>
        public static bool BoitesSeTouchent(IList<double> a, IList<double> b,
                                            double marge)
        {
            double ax0, ay0, ax1, ay1, bx0, by0, bx1, by1;
            if (!Boite(a, out ax0, out ay0, out ax1, out ay1)) return false;
            if (!Boite(b, out bx0, out by0, out bx1, out by1)) return false;
            if (double.IsNaN(marge) || marge < 0) marge = 0;
            return ax0 - marge <= bx1 && bx0 - marge <= ax1
                && ay0 - marge <= by1 && by0 - marge <= ay1;
        }

        /// <summary>
        /// La boîte englobante d'un contour à plat. Faux si le contour n'a pas au moins
        /// un point, ou s'il porte une coordonnée illisible — NaN n'est pas une position.
        /// </summary>
        public static bool Boite(IList<double> pts, out double x0, out double y0,
                                 out double x1, out double y1)
        {
            x0 = y0 = x1 = y1 = double.NaN;
            if (pts == null || pts.Count < 2) return false;
            double minX = double.MaxValue, minY = double.MaxValue;
            double maxX = double.MinValue, maxY = double.MinValue;
            for (int i = 0; i + 1 < pts.Count; i += 2)
            {
                double x = pts[i], y = pts[i + 1];
                if (double.IsNaN(x) || double.IsNaN(y)
                    || double.IsInfinity(x) || double.IsInfinity(y)) return false;
                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
            }
            x0 = minX; y0 = minY; x1 = maxX; y1 = maxY;
            return true;
        }

        /// <summary>
        /// Les contours candidats à l'union, parmi ceux déjà au dessin : même type, et
        /// boîte qui touche celle du mur posé. Rend les INDICES de
        /// <paramref name="boites"/> retenus, pour que la couche dessin n'ait plus qu'à
        /// ouvrir ceux-là.
        /// </summary>
        public static List<int> Candidats(WallType typePose, IList<double> boitePosee,
                                          IList<WallType> types,
                                          IList<double[]> boites)
        {
            List<int> retenus = new List<int>();
            if (types == null || boites == null) return retenus;
            int n = Math.Min(types.Count, boites.Count);
            for (int i = 0; i < n; i++)
            {
                if (!PeutFusionner(typePose, types[i])) continue;
                if (!BoitesSeTouchent(boitePosee, boites[i], MargeContact)) continue;
                retenus.Add(i);
            }
            return retenus;
        }


        // ─── Recoller les morceaux que l'union rend ──────────────────────────────

        /// <summary>
        /// **Rechaîne des arêtes en boucles fermées.**
        ///
        /// L'union booléenne est faite par AutoCAD, qui rend un contour éclaté en
        /// segments et en arcs, dans un ordre quelconque et avec des sens quelconques.
        /// Pour reposer une polyligne il faut les remettre bout à bout : c'est ce que
        /// fait ce passage, et c'est une décision de géométrie pure, donc elle est ici
        /// et le banc la rejoue.
        ///
        /// Chaque arête est `x1, y1, x2, y2, bulge`. Une boucle est rendue comme une
        /// liste d'indices SIGNÉS : `i + 1` quand l'arête se parcourt dans son sens,
        /// `-(i + 1)` quand elle se parcourt à l'envers — auquel cas le bulge change de
        /// signe, un arc retourné tournant dans l'autre sens.
        ///
        /// Une union peut rendre PLUSIEURS boucles : le contour extérieur, et un trou
        /// par vide intérieur. Elles sont toutes rendues, dans l'ordre où elles se
        /// ferment. Une arête qui ne se referme sur rien est abandonnée plutôt que
        /// forcée : un contour ouvert n'est pas un mur.
        /// </summary>
        public static List<List<int>> ChainerBoucles(IList<double[]> aretes, double tol)
        {
            List<List<int>> boucles = new List<List<int>>();
            if (aretes == null || aretes.Count == 0) return boucles;
            if (double.IsNaN(tol) || tol < 0) tol = MargeContact;

            bool[] pris = new bool[aretes.Count];
            for (int depart = 0; depart < aretes.Count; depart++)
            {
                if (pris[depart] || !AreteValide(aretes[depart])) continue;

                List<int> boucle = new List<int> { depart + 1 };
                pris[depart] = true;
                double x0 = aretes[depart][0], y0 = aretes[depart][1];
                double x = aretes[depart][2], y = aretes[depart][3];

                while (!Proche(x, y, x0, y0, tol))
                {
                    int suivant = -1;
                    bool retournee = false;
                    for (int j = 0; j < aretes.Count; j++)
                    {
                        if (pris[j] || !AreteValide(aretes[j])) continue;
                        if (Proche(aretes[j][0], aretes[j][1], x, y, tol))
                        { suivant = j; retournee = false; break; }
                        if (Proche(aretes[j][2], aretes[j][3], x, y, tol))
                        { suivant = j; retournee = true; break; }
                    }
                    if (suivant < 0) { boucle = null; break; }

                    pris[suivant] = true;
                    boucle.Add(retournee ? -(suivant + 1) : suivant + 1);
                    x = retournee ? aretes[suivant][0] : aretes[suivant][2];
                    y = retournee ? aretes[suivant][1] : aretes[suivant][3];
                }

                if (boucle != null && boucle.Count >= 2) boucles.Add(boucle);
            }
            return boucles;
        }

        /// <summary>Le bulge d'une arête telle qu'on la parcourt, signe compris.</summary>
        public static double BulgeOriente(IList<double[]> aretes, int indiceSigne)
        {
            if (aretes == null || indiceSigne == 0) return 0;
            int i = Math.Abs(indiceSigne) - 1;
            if (i >= aretes.Count || aretes[i] == null || aretes[i].Length < 5) return 0;
            double b = aretes[i][4];
            if (double.IsNaN(b) || double.IsInfinity(b)) return 0;
            return indiceSigne > 0 ? b : -b;
        }

        /// <summary>Le point de DÉPART d'une arête telle qu'on la parcourt.</summary>
        public static void DepartOriente(IList<double[]> aretes, int indiceSigne,
                                         out double x, out double y)
        {
            x = double.NaN; y = double.NaN;
            if (aretes == null || indiceSigne == 0) return;
            int i = Math.Abs(indiceSigne) - 1;
            if (i >= aretes.Count || !AreteValide(aretes[i])) return;
            x = indiceSigne > 0 ? aretes[i][0] : aretes[i][2];
            y = indiceSigne > 0 ? aretes[i][1] : aretes[i][3];
        }

        private static bool AreteValide(double[] a)
        {
            if (a == null || a.Length < 4) return false;
            for (int i = 0; i < 4; i++)
            {
                if (double.IsNaN(a[i]) || double.IsInfinity(a[i])) return false;
            }
            return true;
        }

        private static bool Proche(double ax, double ay, double bx, double by, double tol)
        {
            double dx = ax - bx, dy = ay - by;
            return Math.Sqrt(dx * dx + dy * dy) <= tol;
        }

        // ─── Ce que la règle oblige à dire ───────────────────────────────────────

        /// <summary>Pourquoi deux types de mur ne se fondent jamais l'un dans l'autre.</summary>
        public static string PourquoiPasEntreTypes()
        {
            return "UN MUR NE FUSIONNE QU'AVEC UN MUR DU MEME TYPE. Les murs de sous-sol"
                + " entre eux, ceux de RDC entre eux, les cloisons entre elles -- jamais"
                + " l'un avec l'autre. Ils n'ont ni le meme calque (A220 / A210 / A230),"
                + " ni la meme hachure (AH2 / AH1 / AH3), ni la meme hauteur, et une"
                + " entite ne porte qu'un calque : fusionner une cloison dans un mur de"
                + " RDC la ferait disparaitre du RELEVE, pas seulement de l'ecran. Le"
                + " muret suit la meme regle, sur A800.";
        }

        /// <summary>Ce que la fusion change au dessin, et pourquoi elle ferme le mur.</summary>
        public static string LaFusionFermeLeMur()
        {
            return "LA FUSION FERME LE MUR. Un mur etait pose en UN CONTOUR PAR TRONCON :"
                + " chaque changement de largeur, chaque arc, chaque commande ouvrait sa"
                + " propre polyligne fermee, et deux pans qui se touchent restaient deux"
                + " objets dont les faces se croisaient dans l'angle. L'union de deux"
                + " contours qui se chevauchent n'a plus de face interieure dans le"
                + " recouvrement : le liasere d'angle et l'echancrure disparaissent"
                + " parce qu'il n'y a plus deux bords, mais un seul.";
        }

        /// <summary>Ce que la fusion efface, et ce qu'elle ne touchera jamais.</summary>
        public static string CeQueLaFusionEfface()
        {
            return "LA FUSION REMPLACE, DONC ELLE EFFACE -- et elle ne touche que ce"
                + " qu'elle reconnait. Un contour n'entre dans l'union que s'il est une"
                + " polyligne FERMEE, portant les XData de mur de cette extension, du"
                + " MEME type, et dont la boite englobante chevauche celle du mur qu'on"
                + " pose, a " + (MargeContact * 1000).ToString("0.##") + " mm pres. Une"
                + " polyligne posee sur le meme calque par quelqu'un d'autre n'y entre"
                + " jamais : elle n'a pas ces XData.";
        }
    }
}
