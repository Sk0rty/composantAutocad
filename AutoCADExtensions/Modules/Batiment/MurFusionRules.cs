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


        // ─── Le contact RÉEL, et pourquoi la boîte ne suffit pas ─────────────────

        /// <summary>
        /// **Deux contours se touchent-ils vraiment ?**
        ///
        /// La boîte englobante ne répond pas à cette question, elle répond à une autre :
        /// « est-ce impossible ? ». Décider avec elle, c'est unir un mur de façade à un
        /// refend situé à dix mètres, parce que la boîte du premier couvre tout l'étage.
        /// Signalé à l'essai — « tes fusions de mur ne sont pas bonnes » —, et c'est bien
        /// ce que le code faisait : <see cref="BoitesSeTouchent"/> était le SEUL critère.
        ///
        /// Elle reste le pré-filtre, parce qu'elle est bon marché et qu'elle élimine la
        /// grande majorité des couples. Ce qui tranche ensuite, c'est la géométrie :
        ///
        ///   • une arête de l'un à moins de <paramref name="marge"/> d'une arête de
        ///     l'autre — deux murs bord à bord, le cas le plus courant ;
        ///   • ou un sommet de l'un DANS l'autre — un recouvrement franc, sans que les
        ///     bords soient proches.
        ///
        /// Les arcs sont tessellés, avec une flèche inférieure au quart de la marge :
        /// l'erreur de corde reste donc largement sous le seuil de décision.
        /// </summary>
        public static bool ContoursSeTouchent(IList<double> ptsA, IList<double> bulgesA,
                                              IList<double> ptsB, IList<double> bulgesB,
                                              double marge)
        {
            if (double.IsNaN(marge) || marge < 0) marge = 0;

            // La tessellation AVANT le pré-filtre, et le banc a montré pourquoi : la
            // boîte des sommets BRUTS ignore le ventre d'un arc. Le contour d'un mur
            // courbe sort largement de la boîte de ses sommets, et un refend posé sur
            // sa courbe était écarté sans même être examiné. Un contour droit est
            // simplement recopié, donc cela ne coûte rien au cas courant.
            double[] a = Tesseller(ptsA, bulgesA, marge / 4.0);
            double[] b = Tesseller(ptsB, bulgesB, marge / 4.0);
            if (a == null || b == null) return false;
            if (!BoitesSeTouchent(a, b, marge)) return false;

            int na = a.Length / 2, nb = b.Length / 2;
            if (na < 2 || nb < 2) return false;

            for (int i = 0; i < na; i++)
            {
                int i2 = (i + 1) % na;
                for (int j = 0; j < nb; j++)
                {
                    int j2 = (j + 1) % nb;
                    double d = DistanceSegments(a[2 * i], a[2 * i + 1], a[2 * i2], a[2 * i2 + 1],
                                                b[2 * j], b[2 * j + 1], b[2 * j2], b[2 * j2 + 1]);
                    if (d <= marge) return true;
                }
            }

            // Pas de bord commun : reste le recouvrement franc, l'un dans l'autre.
            if (PointDansPolygone(b, a[0], a[1])) return true;
            if (PointDansPolygone(a, b[0], b[1])) return true;
            return false;
        }

        /// <summary>
        /// Un contour tessellé : les arcs deviennent des cordes, assez courtes pour que
        /// leur FLÈCHE reste sous <paramref name="flecheMax"/>. Un contour sans bulge est
        /// recopié tel quel — c'est le cas courant, et il ne coûte rien.
        /// </summary>
        public static double[] Tesseller(IList<double> pts, IList<double> bulges, double flecheMax)
        {
            if (pts == null || pts.Count < 4) return null;
            int n = pts.Count / 2;

            bool courbe = false;
            if (bulges != null)
                for (int i = 0; i < bulges.Count; i++)
                    if (Math.Abs(bulges[i]) >= 1e-9) { courbe = true; break; }

            if (!courbe)
            {
                double[] copie = new double[pts.Count];
                for (int i = 0; i < pts.Count; i++) copie[i] = pts[i];
                return copie;
            }
            if (!(flecheMax > 0)) flecheMax = 1e-4;

            List<double> res = new List<double>();
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                double ax = pts[2 * i], ay = pts[2 * i + 1];
                double bx = pts[2 * j], by = pts[2 * j + 1];
                res.Add(ax); res.Add(ay);

                double bu = bulges != null && i < bulges.Count ? bulges[i] : 0;
                if (Math.Abs(bu) < 1e-9) continue;

                double cx, cy, r, a0, sweep;
                MurArc.DonneesArc(ax, ay, bx, by, bu, out cx, out cy, out r, out a0, out sweep);
                if (!(r > 0)) continue;

                // Flèche d'une corde d'angle t : r(1 − cos(t/2)). On prend le plus petit
                // nombre de cordes qui tienne sous la flèche demandée.
                double rapport = 1.0 - flecheMax / r;
                int morceaux;
                if (rapport <= -1.0) morceaux = 2;
                else
                {
                    double tMax = 2.0 * Math.Acos(rapport > 1.0 ? 1.0 : rapport);
                    morceaux = tMax > 1e-9
                        ? (int)Math.Ceiling(Math.Abs(sweep) / tMax)
                        : 64;
                }
                if (morceaux < 2) morceaux = 2;
                if (morceaux > 256) morceaux = 256;

                for (int k = 1; k < morceaux; k++)
                {
                    double ang = a0 + sweep * k / morceaux;
                    res.Add(cx + r * Math.Cos(ang));
                    res.Add(cy + r * Math.Sin(ang));
                }
            }
            return res.ToArray();
        }

        /// <summary>
        /// Ce point est-il à l'intérieur de ce polygone fermé ? Lancer de rayon, règle
        /// pair/impair. Un point posé exactement sur le bord peut tomber d'un côté ou de
        /// l'autre, et cela n'a pas d'importance ici : ce cas-là est déjà attrapé par la
        /// distance entre arêtes, qui est testée avant.
        /// </summary>
        public static bool PointDansPolygone(IList<double> poly, double x, double y)
        {
            if (poly == null) return false;
            int n = poly.Count / 2;
            if (n < 3) return false;
            bool dedans = false;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                double xi = poly[2 * i], yi = poly[2 * i + 1];
                double xj = poly[2 * j], yj = poly[2 * j + 1];
                if (((yi > y) != (yj > y))
                    && (x < (xj - xi) * (y - yi) / (yj - yi) + xi))
                {
                    dedans = !dedans;
                }
            }
            return dedans;
        }

        /// <summary>Distance entre deux segments du plan, zéro s'ils se croisent.</summary>
        public static double DistanceSegments(double ax, double ay, double bx, double by,
                                              double cx, double cy, double dx, double dy)
        {
            if (SegmentsSeCroisent(ax, ay, bx, by, cx, cy, dx, dy)) return 0.0;
            double m = DistancePointSegment(ax, ay, cx, cy, dx, dy);
            m = Math.Min(m, DistancePointSegment(bx, by, cx, cy, dx, dy));
            m = Math.Min(m, DistancePointSegment(cx, cy, ax, ay, bx, by));
            m = Math.Min(m, DistancePointSegment(dx, dy, ax, ay, bx, by));
            return m;
        }

        /// <summary>Distance d'un point à un segment.</summary>
        public static double DistancePointSegment(double px, double py,
                                                  double ax, double ay, double bx, double by)
        {
            double vx = bx - ax, vy = by - ay;
            double l2 = vx * vx + vy * vy;
            if (l2 < 1e-24) return Math.Sqrt((px - ax) * (px - ax) + (py - ay) * (py - ay));
            double t = ((px - ax) * vx + (py - ay) * vy) / l2;
            if (t < 0) t = 0;
            else if (t > 1) t = 1;
            double qx = ax + t * vx, qy = ay + t * vy;
            return Math.Sqrt((px - qx) * (px - qx) + (py - qy) * (py - qy));
        }

        private static bool SegmentsSeCroisent(double ax, double ay, double bx, double by,
                                               double cx, double cy, double dx, double dy)
        {
            double d1 = Cote(cx, cy, dx, dy, ax, ay);
            double d2 = Cote(cx, cy, dx, dy, bx, by);
            double d3 = Cote(ax, ay, bx, by, cx, cy);
            double d4 = Cote(ax, ay, bx, by, dx, dy);
            return ((d1 > 0 && d2 < 0) || (d1 < 0 && d2 > 0))
                && ((d3 > 0 && d4 < 0) || (d3 < 0 && d4 > 0));
        }

        private static double Cote(double ax, double ay, double bx, double by,
                                   double px, double py)
        {
            return (bx - ax) * (py - ay) - (by - ay) * (px - ax);
        }


        // ─── L'emboîtement : qui est plein, qui est un trou ──────────────────────

        /// <summary>
        /// **Qui contient qui**, parmi des contours fermés.
        ///
        /// Un mur fermé est posé en DEUX contours : son nu extérieur et son nu
        /// intérieur. Le second n'est pas un mur, c'est le **vide** que le premier
        /// entoure. Les donner tels quels à une union booléenne comblerait la pièce —
        /// c'est pourquoi les murs fermés étaient, le temps d'une version, écartés de
        /// la fusion. Ils n'ont plus à l'être : il suffit de reconnaître le trou et de
        /// le **soustraire** avant d'unir.
        ///
        /// Rend, pour chaque contour, l'indice de celui qui le contient DIRECTEMENT —
        /// le plus petit de ceux qui l'entourent — ou −1 s'il n'est contenu par aucun.
        /// La reconnaissance est géométrique, pas déclarative : elle marche donc aussi
        /// sur un mur déjà fusionné, dont les XData ne portent plus d'axe, et sur une
        /// pièce dessinée à l'intérieur d'une autre.
        /// </summary>
        public static int[] Parents(IList<double[]> contours, IList<double[]> bulges,
                                    double marge)
        {
            if (contours == null) return new int[0];
            int n = contours.Count;
            int[] parents = new int[n];
            for (int i = 0; i < n; i++) parents[i] = -1;
            if (n < 2) return parents;

            double[][] plats = new double[n][];
            double[] aires = new double[n];
            for (int i = 0; i < n; i++)
            {
                plats[i] = Tesseller(contours[i],
                                     bulges != null && i < bulges.Count ? bulges[i] : null,
                                     (marge > 0 ? marge : MargeContact) / 4.0);
                aires[i] = plats[i] == null ? 0 : Math.Abs(Aire(plats[i]));
            }

            double tol = marge > 0 ? marge : MargeContact;
            for (int i = 0; i < n; i++)
            {
                if (plats[i] == null || plats[i].Length < 6) continue;
                double meilleure = double.MaxValue;
                for (int j = 0; j < n; j++)
                {
                    if (j == i || plats[j] == null || plats[j].Length < 6) continue;
                    // Un contour ne peut être contenu que par PLUS GRAND que lui :
                    // le test écarte d'emblée les égalités et les inversions.
                    if (aires[j] <= aires[i]) continue;
                    if (!EstEmboite(plats[i], plats[j], tol)) continue;
                    // Le parent direct est le plus PETIT des contenants.
                    if (aires[j] < meilleure) { meilleure = aires[j]; parents[i] = j; }
                }
            }
            return parents;
        }

        /// <summary>
        /// **Le contour `dedans` est-il NICHÉ dans `dehors` — et non simplement en
        /// chevauchement avec lui ?**
        ///
        /// La distinction a coûté un mur. Un refend amené sur un pan existant a, depuis
        /// l'accrochage de jonction, son premier sommet **dans la matière** du mur
        /// rencontré : un test d'appartenance qui ne regarde qu'un sommet répond donc
        /// « oui, il est dedans ». Le refend était alors pris pour un TROU et
        /// **soustrait** de l'union — il disparaissait du plan en ne laissant qu'une
        /// encoche à l'endroit où il arrivait.
        ///
        /// Un contour niché ne traverse pas celui qui le contient. Deux conditions, donc,
        /// et les deux sont nécessaires :
        ///
        ///   • **aucune arête ne se croise** — un chevauchement se reconnaît là ;
        ///   • **un sommet est STRICTEMENT dedans**, c'est-à-dire à plus de
        ///     <paramref name="marge"/> de toutes les arêtes de l'autre. Prendre le
        ///     premier sommet venu ne suffit pas : il peut être posé pile sur le bord,
        ///     où l'appartenance se joue à l'arrondi près.
        ///
        /// Un contour **posé contre** le bord par l'intérieur reste niché : il est
        /// entièrement dedans, il ne fait que toucher.
        ///
        /// **La limite du modèle, dite plutôt que tue.** Un contour entièrement contenu
        /// dans l'ÉPAISSEUR d'un mur, sans en croiser les faces, est compté comme un
        /// trou par la règle de parité. C'est un mur plus court que l'épaisseur d'un
        /// autre et posé dedans : une faute de dessin plutôt qu'un ouvrage. Le banc
        /// l'inscrit, pour que ce soit un choix ; le jour où ce cas se présente, il
        /// faudra apparier les anneaux autrement qu'à la géométrie.
        /// </summary>
        public static bool EstEmboite(IList<double> dedans, IList<double> dehors, double marge)
        {
            if (dedans == null || dehors == null) return false;
            int nd = dedans.Count / 2, nh = dehors.Count / 2;
            if (nd < 3 || nh < 3) return false;

            // (1) un croisement d'arêtes : les deux contours se chevauchent.
            for (int i = 0; i < nd; i++)
            {
                int i2 = (i + 1) % nd;
                for (int j = 0; j < nh; j++)
                {
                    int j2 = (j + 1) % nh;
                    if (SegmentsSeCroisent(dedans[2 * i], dedans[2 * i + 1],
                                           dedans[2 * i2], dedans[2 * i2 + 1],
                                           dehors[2 * j], dehors[2 * j + 1],
                                           dehors[2 * j2], dehors[2 * j2 + 1]))
                        return false;
                }
            }

            // (2) un sommet franchement à l'intérieur, et pas sur le bord.
            for (int i = 0; i < nd; i++)
            {
                double x = dedans[2 * i], y = dedans[2 * i + 1];
                double d = double.MaxValue;
                for (int j = 0; j < nh && d > marge; j++)
                {
                    int j2 = (j + 1) % nh;
                    d = Math.Min(d, DistancePointSegment(x, y,
                                      dehors[2 * j], dehors[2 * j + 1],
                                      dehors[2 * j2], dehors[2 * j2 + 1]));
                }
                if (d <= marge) continue;               // sur le bord : il ne tranche pas
                return PointDansPolygone(dehors, x, y);
            }
            return false;                               // tout le contour est sur le bord
        }

        /// <summary>
        /// **Rien n'a-t-il été uni ?** Vrai quand chaque boucle rendue par l'union est,
        /// au sommet près, l'un des contours qu'on lui a donnés : l'union les a recopiés.
        ///
        /// Le compte des boucles ne suffisait pas, et c'était un refus de fusionner :
        /// unir un mur en U à une pièce fermée rend trois boucles — le pourtour et les
        /// deux pièces — pour trois contours donnés. Compter, c'était conclure que rien
        /// n'avait bougé alors que tout avait changé.
        /// </summary>
        public static bool RienNAEteUni(IList<double[]> entres, IList<double[]> sorties,
                                        double marge)
        {
            if (entres == null || sorties == null) return false;
            if (sorties.Count == 0) return true;
            if (sorties.Count != entres.Count) return false;

            bool[] pris = new bool[entres.Count];
            foreach (double[] s in sorties)
            {
                bool trouve = false;
                for (int i = 0; i < entres.Count && !trouve; i++)
                {
                    if (pris[i]) continue;
                    if (!MemesSommets(s, entres[i], marge)) continue;
                    pris[i] = true;
                    trouve = true;
                }
                if (!trouve) return false;
            }
            return true;
        }

        /// <summary>
        /// Deux contours ont-ils les mêmes sommets ? Indépendant du point de départ et
        /// du sens de parcours — l'union ne garantit ni l'un ni l'autre.
        /// </summary>
        public static bool MemesSommets(IList<double> a, IList<double> b, double marge)
        {
            if (a == null || b == null) return false;
            int n = a.Count / 2;
            if (n < 1 || b.Count / 2 != n) return false;
            double tol = marge > 0 ? marge : MargeContact;

            bool[] pris = new bool[n];
            for (int i = 0; i < n; i++)
            {
                bool trouve = false;
                for (int j = 0; j < n && !trouve; j++)
                {
                    if (pris[j]) continue;
                    if (Math.Abs(a[2 * i] - b[2 * j]) > tol) continue;
                    if (Math.Abs(a[2 * i + 1] - b[2 * j + 1]) > tol) continue;
                    pris[j] = true;
                    trouve = true;
                }
                if (!trouve) return false;
            }
            return true;
        }

        /// <summary>
        /// Profondeur d'emboîtement de chaque contour : 0 pour ce qui n'est contenu par
        /// rien, 1 pour un trou, 2 pour une île dans ce trou, et ainsi de suite.
        /// **Profondeur impaire ⇒ c'est un trou.**
        /// </summary>
        /// <summary>
        /// **La parité ne vaut que sur la pile ENTIÈRE.**
        ///
        /// Un mur fermé est posé en deux contours : le nu extérieur, et le nu intérieur
        /// qui est le vide qu'il entoure. L'emboîtement les distingue par la parité de
        /// la profondeur — profondeur impaire, c'est un trou, et il se soustrait.
        ///
        /// Cette règle est juste, **à condition que toute la pile soit là**. Or l'union
        /// ne rassemblait que les contours qui se TOUCHENT. Une cloison dessinée dans
        /// une pièce touche le nu INTÉRIEUR de la pièce, et pas son nu extérieur : la
        /// pile vue par le calcul était « cloison dans le nu intérieur », profondeur
        /// un, parité impaire — **la cloison était prise pour un trou et soustraite**.
        /// Elle disparaissait du dessin en creusant au passage le mur qu'elle touchait.
        /// C'est le « des éléments de mur qui ne se dessinent pas mais font disparaître
        /// une partie des murs existants ».
        ///
        /// Avec le nu extérieur dans le calcul, la même cloison est à la profondeur
        /// deux : parité paire, c'est un plein. Et comme l'anneau complet entre alors
        /// dans l'union, la cloison peut enfin fusionner avec la pièce — ce qu'elle ne
        /// pouvait pas faire contre un simple nu intérieur.
        ///
        /// Cette fonction rend donc les indices des contours du VIVIER qu'il faut
        /// joindre à l'ensemble : ceux qui en contiennent un, ceux qu'un de ses membres
        /// contient, et ainsi de suite jusqu'à ce que plus rien ne s'ajoute.
        /// </summary>
        public static List<int> FermerParEmboitement(
            IList<double[]> ptsEnsemble, IList<double[]> bulEnsemble,
            IList<double[]> ptsVivier, IList<double[]> bulVivier, double marge)
        {
            List<int> ajouts = new List<int>();
            if (ptsEnsemble == null || ptsVivier == null || ptsVivier.Count == 0)
                return ajouts;

            double tol = marge > 0 ? marge : MargeContact;
            double fleche = tol / 4.0;

            List<double[]> dedans = new List<double[]>();
            for (int i = 0; i < ptsEnsemble.Count; i++)
                dedans.Add(Tesseller(ptsEnsemble[i],
                                     bulEnsemble != null && i < bulEnsemble.Count
                                         ? bulEnsemble[i] : null, fleche));

            double[][] vivier = new double[ptsVivier.Count][];
            for (int k = 0; k < ptsVivier.Count; k++)
                vivier[k] = Tesseller(ptsVivier[k],
                                      bulVivier != null && k < bulVivier.Count
                                          ? bulVivier[k] : null, fleche);

            bool[] pris = new bool[ptsVivier.Count];
            bool encore = true;
            while (encore)
            {
                encore = false;
                for (int k = 0; k < vivier.Length; k++)
                {
                    if (pris[k] || vivier[k] == null || vivier[k].Length < 6) continue;
                    for (int i = 0; i < dedans.Count; i++)
                    {
                        if (dedans[i] == null || dedans[i].Length < 6) continue;
                        if (!EstEmboite(dedans[i], vivier[k], tol)
                            && !EstEmboite(vivier[k], dedans[i], tol)) continue;
                        pris[k] = true;
                        ajouts.Add(k);
                        dedans.Add(vivier[k]);
                        encore = true;
                        break;
                    }
                }
            }
            return ajouts;
        }

        /// <summary>Ce que la pile tronquée coûtait.</summary>
        public static string LEmboitementSeCalculeSurLaPileEntiere()
        {
            return "LA PARITE NE VAUT QUE SUR LA PILE ENTIERE. Une cloison posee dans"
                + " une piece touche le nu INTERIEUR de la piece, pas son nu exterieur."
                + " Sans ce dernier dans le calcul, la cloison etait a la profondeur un"
                + " -- impaire, donc un trou -- et elle etait SOUSTRAITE : elle"
                + " disparaissait en creusant le mur qu'elle touchait.";
        }

        public static int[] Profondeurs(IList<int> parents)
        {
            if (parents == null) return new int[0];
            int n = parents.Count;
            int[] prof = new int[n];
            for (int i = 0; i < n; i++)
            {
                int d = 0, k = parents[i], garde = 0;
                while (k >= 0 && k < n && garde++ <= n)
                {
                    d++;
                    k = parents[k];
                }
                prof[i] = d;
            }
            return prof;
        }

        /// <summary>Ce contour est-il un trou ? Profondeur impaire.</summary>
        public static bool EstUnTrou(int profondeur)
        {
            return profondeur > 0 && (profondeur % 2) == 1;
        }

        /// <summary>Aire algébrique d'un contour fermé à plat — le signe ne sert pas ici.</summary>
        private static double Aire(IList<double> plat)
        {
            int n = plat.Count / 2;
            if (n < 3) return 0;
            double a = 0;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                a += plat[2 * i] * plat[2 * j + 1] - plat[2 * j] * plat[2 * i + 1];
            }
            return a / 2.0;
        }

        /// <summary>Pourquoi un mur ferme entre de nouveau dans la fusion.</summary>
        public static string LeTrouSeSOUSTRAIT()
        {
            return "UN MUR FERME SE FUSIONNE EN SOUSTRAYANT SON TROU. Il est pose en deux"
                + " contours -- le nu exterieur et le nu interieur --, et le second est le"
                + " VIDE que le premier entoure. Les unir tels quels comblerait la piece."
                + " L'emboitement est reconnu a la geometrie, par Parents : profondeur"
                + " impaire, c'est un trou, et il est retire de la region avant l'union."
                + " Reconnaitre a la geometrie plutot qu'aux XData, c'est marcher aussi"
                + " sur un mur deja fusionne, qui ne porte plus d'axe.";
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
        /// <summary>
        /// **Le recollage a-t-il consommé TOUTES les arêtes ?**
        ///
        /// <see cref="ChainerBoucles"/> marque une arête comme prise dès qu'elle l'essaie.
        /// Quand une chaîne n'arrive pas à se refermer, elle est abandonnée — mais les
        /// arêtes qu'elle avait consommées restent marquées, et elles ne reparaissent
        /// dans aucune boucle. Le recollage est alors **incomplet**, et personne ne le
        /// disait.
        ///
        /// Ce silence coûtait des murs : la fusion posait les boucles qu'elle avait,
        /// puis effaçait TOUS les contours d'origine. Un pan absent des boucles était
        /// donc effacé sans remplaçant — c'est le « quand je dessine des murs qui
        /// traversent d'autres murs, tu les effaces » de l'essai.
        ///
        /// La règle est maintenant simple et sans exception : **on n'efface que si le
        /// remplacement est prouvé complet.**
        /// </summary>
        public static bool RecollageComplet(IList<double[]> aretes, IList<List<int>> boucles)
        {
            if (aretes == null) return false;
            int valides = 0;
            for (int i = 0; i < aretes.Count; i++) if (AreteValide(aretes[i])) valides++;
            if (valides == 0) return false;
            return AretesUtilisees(boucles) >= valides;
        }

        /// <summary>
        /// Nombre d'arêtes DISTINCTES employées par ces boucles. Les indices sont signés
        /// — le signe dit le sens de parcours —, donc c'est leur valeur absolue qui
        /// identifie l'arête.
        /// </summary>
        public static int AretesUtilisees(IList<List<int>> boucles)
        {
            if (boucles == null) return 0;
            Dictionary<int, bool> vues = new Dictionary<int, bool>();
            foreach (List<int> b in boucles)
            {
                if (b == null) continue;
                foreach (int signe in b)
                {
                    int i = Math.Abs(signe);
                    if (i == 0) continue;
                    vues[i] = true;
                }
            }
            return vues.Count;
        }

        /// <summary>Ce qu'un recollage incomplet coûtait.</summary>
        public static string OnNEffaceQueSiLeRemplacementEstComplet()
        {
            return "ON N'EFFACE QUE SI LE REMPLACEMENT EST PROUVE COMPLET. Le recollage"
                + " des aretes rendues par l'union abandonne une chaine qui ne se referme"
                + " pas, mais les aretes qu'elle a consommees restent prises : elles ne"
                + " reparaissent dans aucune boucle. La fusion posait alors ce qu'elle"
                + " avait et effacait TOUS les contours d'origine -- un pan absent des"
                + " boucles disparaissait sans remplacant. C'est ce qui effacait les murs"
                + " traverses par un nouveau mur.";
        }

        /// <summary>
        /// **Pourquoi le rechaînage suit les angles, et sait revenir en arrière.**
        ///
        /// Le rechaînage était glouton : à chaque sommet il prenait la **première**
        /// arête libre rencontrée dans l'ordre du tableau. Tant que tous les sommets
        /// sont de degré deux — une arête qui arrive, une qui repart — ce choix est le
        /// seul possible et tout va bien. Mais l'union de deux murs produit des sommets
        /// de **degré quatre** : le point où deux contours se touchent sans se
        /// recouvrir, c'est-à-dire exactement un angle de pièce où arrive une cloison.
        /// Là, deux continuations existent, et prendre « la première du tableau »
        /// revient à tirer à pile ou face.
        ///
        /// Le mauvais choix traverse d'un contour à l'autre et rend un **huit** : une
        /// polyligne qui se recoupe elle-même. AutoCAD ne sait pas la hachurer, et
        /// l'emboîtement ne sait plus dire ce qui est plein et ce qui est creux — c'est
        /// le « plus de hachure » du rapport.
        ///
        /// La règle juste est celle du **parcours de face**, celle qu'emploient les
        /// moteurs de géométrie planaire : au sommet, on repart par l'arête dont la
        /// tangente fait le **virage le plus serré** par rapport à celle d'où l'on
        /// vient. On longe ainsi la frontière au lieu de la traverser, et les contours
        /// qui se touchent restent deux boucles distinctes.
        ///
        /// Et si une chaîne ne se referme tout de même pas, elle **rend** les arêtes
        /// qu'elle avait prises au lieu de les garder : le reste du dessin peut encore
        /// s'en servir. C'est ce qui faisait perdre des pans entiers de mur.
        /// </summary>
        public static string PourquoiLeParcoursDeFace()
        {
            return "ON REPART PAR LE VIRAGE LE PLUS SERRE. Un sommet ou deux contours"
                + " se touchent est de degre quatre : deux continuations existent, et"
                + " prendre la premiere venue traverse d'un contour a l'autre et rend"
                + " un huit, que la hachure ne sait pas remplir. Le parcours de face"
                + " longe la frontiere. Et une chaine abandonnee REND ses aretes.";
        }

        /// <summary>Angle ramené dans [0, 2*PI[.</summary>
        private static double AngleNormalise(double a)
        {
            double deux = 2.0 * Math.PI;
            a = a % deux;
            return a < 0 ? a + deux : a;
        }

        /// <summary>
        /// Direction de DÉPART d'une arête telle qu'on la parcourt. Pour un arc, ce
        /// n'est pas la corde : c'est la tangente, corde tournée d'un demi-angle au
        /// centre (l'angle au centre vaut 4*atan(bulge)).
        /// </summary>
        public static double DirectionDepart(double[] a, bool retournee)
        {
            if (!AreteValide(a)) return double.NaN;
            double x0 = a[0], y0 = a[1], x1 = a[2], y1 = a[3], b = a[4];
            if (retournee) { double t;
                t = x0; x0 = x1; x1 = t;
                t = y0; y0 = y1; y1 = t;
                b = -b; }
            if (double.IsNaN(b) || double.IsInfinity(b)) b = 0;
            return Math.Atan2(y1 - y0, x1 - x0) - 2.0 * Math.Atan(b);
        }

        /// <summary>Direction d'ARRIVÉE d'une arête telle qu'on la parcourt.</summary>
        public static double DirectionArrivee(double[] a, bool retournee)
        {
            if (!AreteValide(a)) return double.NaN;
            double x0 = a[0], y0 = a[1], x1 = a[2], y1 = a[3], b = a[4];
            if (retournee) { double t;
                t = x0; x0 = x1; x1 = t;
                t = y0; y0 = y1; y1 = t;
                b = -b; }
            if (double.IsNaN(b) || double.IsInfinity(b)) b = 0;
            return Math.Atan2(y1 - y0, x1 - x0) + 2.0 * Math.Atan(b);
        }

        /// <summary>
        /// Le rechaînage des arêtes rendues par l'union : parcours de face, avec
        /// retour arrière. Chaque entrée de la liste rendue est une boucle, et chaque
        /// entier y est un indice d'arête **décalé de un** et **signé** — le signe dit
        /// qu'on la parcourt à l'envers.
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

                // **D'abord une boucle SIMPLE.** Un chemin qui repasse par un sommet
                // déjà vu est un huit : il se recoupe, la hachure n'en veut pas et
                // l'emboîtement ne sait plus le lire. On ne s'y résout qu'en dernier
                // recours, pour les géométries qui se pincent vraiment.
                List<int> boucle = null;
                for (int essai = 0; essai < 2 && boucle == null; essai++)
                {
                    List<int> tentative = new List<int>();
                    tentative.Add(depart + 1);
                    pris[depart] = true;
                    List<double> vus = new List<double>();
                    vus.Add(aretes[depart][2]); vus.Add(aretes[depart][3]);
                    int budget = BudgetRechainage;
                    if (Avancer(aretes, pris, tentative, vus, tol,
                                aretes[depart][0], aretes[depart][1],
                                aretes[depart][2], aretes[depart][3],
                                DirectionArrivee(aretes[depart], false),
                                essai == 0, ref budget)
                        && tentative.Count >= 2)
                    {
                        boucle = tentative;
                    }
                    else
                    {
                        // **La chaîne abandonnée REND ses arêtes.** Les garder prises
                        // les faisait disparaître de toutes les boucles -- et donc du
                        // dessin.
                        foreach (int signe in tentative) pris[Math.Abs(signe) - 1] = false;
                    }
                }
                if (boucle != null) boucles.Add(boucle);
            }
            return boucles;
        }

        /// <summary>
        /// Le nombre d'essais qu'une seule boucle a le droit de faire. Le retour
        /// arrière est exhaustif ; sur un plan chargé, mieux vaut abandonner une
        /// boucle (ses arêtes sont rendues, et la fusion s'arrête sans rien effacer)
        /// que faire attendre l'utilisateur.
        /// </summary>
        public const int BudgetRechainage = 20000;

        private static bool Avancer(IList<double[]> aretes, bool[] pris, List<int> boucle,
                                    List<double> vus, double tol,
                                    double x0, double y0, double x, double y,
                                    double dArrivee, bool exigerSimple, ref int budget)
        {
            if (boucle.Count >= 2 && Proche(x, y, x0, y0, tol)) return true;
            if (budget-- <= 0) return false;

            // Les continuations possibles, de la plus serrée à la plus ouverte.
            List<double> virages = new List<double>();
            List<int> indices = new List<int>();
            List<bool> sens = new List<bool>();
            double dos = dArrivee + Math.PI;
            for (int j = 0; j < aretes.Count; j++)
            {
                if (pris[j] || !AreteValide(aretes[j])) continue;
                for (int k = 0; k < 2; k++)
                {
                    bool retournee = k == 1;
                    double px = retournee ? aretes[j][2] : aretes[j][0];
                    double py = retournee ? aretes[j][3] : aretes[j][1];
                    if (!Proche(px, py, x, y, tol)) continue;
                    double v = AngleNormalise(dos - DirectionDepart(aretes[j], retournee));
                    // Repartir exactement d'où l'on vient : en dernier recours.
                    if (v < 1e-9) v += 2.0 * Math.PI;
                    virages.Add(v); indices.Add(j); sens.Add(retournee);
                }
            }

            while (virages.Count > 0)
            {
                int meilleur = 0;
                for (int i = 1; i < virages.Count; i++)
                    if (virages[i] < virages[meilleur]) meilleur = i;

                int j = indices[meilleur];
                bool retournee = sens[meilleur];
                virages.RemoveAt(meilleur); indices.RemoveAt(meilleur); sens.RemoveAt(meilleur);
                if (pris[j]) continue;

                double nx = retournee ? aretes[j][0] : aretes[j][2];
                double ny = retournee ? aretes[j][1] : aretes[j][3];
                if (exigerSimple && !Proche(nx, ny, x0, y0, tol) && DejaVu(vus, nx, ny, tol))
                    continue;

                pris[j] = true;
                boucle.Add(retournee ? -(j + 1) : j + 1);
                vus.Add(nx); vus.Add(ny);
                if (Avancer(aretes, pris, boucle, vus, tol, x0, y0, nx, ny,
                            DirectionArrivee(aretes[j], retournee), exigerSimple, ref budget))
                    return true;
                vus.RemoveAt(vus.Count - 1); vus.RemoveAt(vus.Count - 1);
                boucle.RemoveAt(boucle.Count - 1);
                pris[j] = false;
            }
            return false;
        }

        /// <summary>Ce point est-il déjà sur le chemin parcouru ?</summary>
        private static bool DejaVu(IList<double> vus, double x, double y, double tol)
        {
            if (vus == null) return false;
            for (int i = 0; i + 1 < vus.Count; i += 2)
                if (Proche(vus[i], vus[i + 1], x, y, tol)) return true;
            return false;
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
