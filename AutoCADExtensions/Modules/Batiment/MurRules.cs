using System;
using System.Collections.Generic;

namespace AutoCADExtensions.Modules.Batiment
{
    /// <summary>
    /// Types de murs disponibles.
    ///
    /// **Cette énumération vivait dans `WallConfig`, qui n'est pas pur** — il ouvre
    /// `Autodesk.AutoCAD.Colors`. Elle est descendue ici le jour où la touche
    /// `[T]ype` a eu besoin d'un cycle de types TESTABLE hors AutoCAD : une décision
    /// qui se mesure doit être dans la couche pure, et le banc ne peut pas compiler
    /// `WallConfig`. Rien d'autre n'a bougé — même espace de noms, mêmes valeurs,
    /// mêmes ordinaux.
    /// </summary>
    public enum WallType
    {
        /// <summary>Mur de sous-sol — `ssol` de l'app.</summary>
        Basement,
        /// <summary>Mur de RDC — `rdc` de l'app.</summary>
        GroundFloor,
        /// <summary>Cloison — `cloison` de l'app.</summary>
        Partition,
        /// <summary>
        /// Muret d'aménagement extérieur. Dessiné comme un mur — contour à deux faces,
        /// arcs, justification, guides — mais plus bas et sur `A800`. Les valeurs viennent
        /// de `KIND_DEFAULTS` de l'app, via <see cref="Modules.AmenagementRules"/>.
        ///
        /// Ce n'est **pas** un type au sens de la touche `[T]ype` : dans l'app c'est un
        /// `kind`, et `cycleType` y est ignoré hors de `'mur'`. Voir
        /// <see cref="MurRules.TypeCyclable"/>.
        /// </summary>
        Muret
    }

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


        // ═════════════════════════════════════════════════════════════════════════
        // Contours et patchs de raccord
        //
        // Port de `buildVariableRuns`, `buildContour` et `buildBoundaryPatches`
        // (`arod-wall-contour.js`), documentes comme le port de
        // WallGeometry.BuildVariableRuns / BuildContours / BuildBoundaryPatches.
        //
        // Pourquoi ca remplace les rectangles par segment : un rectangle par segment
        // ne se raccorde a rien. A chaque angle, les deux rectangles laissent une
        // encoche en V du cote saillant et se chevauchent de l'autre. Un contour
        // UNIQUE par troncon de largeur constante, lui, suit les deux faces en
        // onglet : les angles se ferment d'eux-memes.
        // ═════════════════════════════════════════════════════════════════════════

        /// <summary>Tolérance de confusion de deux points de contour.</summary>
        private const double EpsPoint = 1e-9;

        /// <summary>
        /// Un tronçon de largeur CONSTANTE, avec son axe déjà décalé.
        /// </summary>
        public sealed class Troncon
        {
            /// <summary>Axe du tronçon, en coordonnées plates (x, y, x, y…).</summary>
            public double[] AxePlat;
            /// <summary>Largeur du tronçon (m).</summary>
            public double Largeur;
            /// <summary>Premier segment du tracé couvert.</summary>
            public int SegDebut;
            /// <summary>Premier segment NON couvert (borne exclue).</summary>
            public int SegFin;
            /// <summary>Décalage appliqué à l'axe.</summary>
            public double Decalage;
            /// <summary>
            /// Un bulge par segment de l'axe, ou null si le tronçon est entièrement
            /// droit. Voir <see cref="MurArc"/> : c'est ce qui rend un mur courbe.
            /// </summary>
            public double[] Bulges;
        }

        /// <summary>
        /// Découpe le tracé cliqué en tronçons de largeur constante, chacun portant son
        /// axe décalé. Une largeur uniforme donne un seul tronçon ; chaque changement de
        /// largeur ouvre une frontière.
        ///
        /// Port de `buildVariableRuns`. Rend null si le tracé est inexploitable.
        /// </summary>
        public static List<Troncon> DecouperTroncons(IList<double> tracePlat,
                                                    IList<double> largeurs,
                                                    IList<ChangementLargeur> changements,
                                                    Justification justification,
                                                    bool inverse)
        {
            return DecouperTroncons(tracePlat, null, largeurs, changements, justification, inverse);
        }

        /// <summary>
        /// Même découpage, pour un tracé qui peut contenir des ARCS :
        /// <paramref name="bulges"/> porte un bulge par segment (null ⇒ tout droit).
        ///
        /// Un tronçon ayant par construction un décalage CONSTANT — les décalages ne
        /// changent qu'aux frontières de largeur, qui sont justement les coupures —, le
        /// décalage de son axe se fait à distance scalaire, et <see cref="MurArc.Offset"/>
        /// suffit. C'est pourquoi les arcs n'ont pas demandé de réécrire
        /// <see cref="DecalerTrace"/>, qui gère des décalages par segment.
        /// </summary>
        public static List<Troncon> DecouperTroncons(IList<double> tracePlat,
                                                    IList<double> bulges,
                                                    IList<double> largeurs,
                                                    IList<ChangementLargeur> changements,
                                                    Justification justification,
                                                    bool inverse)
        {
            if (tracePlat == null || largeurs == null) return null;
            int np = tracePlat.Count / 2;
            int nseg = np - 1;
            if (np < 2 || largeurs.Count < nseg || nseg < 1) return null;

            double[] decalages = DecalagesParSegment(largeurs, changements, justification, inverse);

            List<Troncon> troncons = new List<Troncon>();
            int debut = 0;
            for (int seg = 1; seg <= nseg; seg++)
            {
                bool frontiere = seg == nseg || Math.Abs(largeurs[seg] - largeurs[seg - 1]) > 1e-9;
                if (!frontiere) continue;

                // Sous-tracé [debut ; seg] et son décalage, constant sur le tronçon.
                int nptsT = seg - debut + 1;
                double[] sous = new double[nptsT * 2];
                for (int i = 0; i < nptsT; i++)
                {
                    sous[2 * i] = tracePlat[2 * (debut + i)];
                    sous[2 * i + 1] = tracePlat[2 * (debut + i) + 1];
                }
                double[] sousBulges = null;
                if (bulges != null)
                {
                    for (int i = 0; i < nptsT - 1; i++)
                    {
                        int idx = debut + i;
                        double b = idx < bulges.Count ? bulges[idx] : 0;
                        if (System.Math.Abs(b) < MurArc.EpsBulge) continue;
                        if (sousBulges == null) sousBulges = new double[nptsT - 1];
                        sousBulges[i] = b;
                    }
                }

                double[] axe;
                double[] axeBulges = null;
                if (sousBulges != null)
                {
                    // Tronçon courbe : l'axe est décalé en gardant ses arcs.
                    Chemin dec2 = MurArc.Offset(sous, sousBulges, decalages[debut]);
                    if (dec2 == null) return null;
                    axe = dec2.Pts;
                    axeBulges = dec2.Bulges;
                }
                else if (Math.Abs(decalages[debut]) > 1e-12 && TraceFerme(sous))
                {
                    // Tronçon FERMÉ décalé par la justification : l'axe doit être mitré
                    // à sa couture lui aussi, sinon le décalage y laisse un ressaut que
                    // les deux faces recopient ensuite fidèlement.
                    double[] anneau = DecalerTraceFermee(sous, decalages[debut]);
                    if (anneau == null) return null;
                    axe = new double[anneau.Length + 2];
                    Array.Copy(anneau, axe, anneau.Length);
                    // On rétablit la convention : le dernier point répète le premier.
                    axe[anneau.Length] = anneau[0];
                    axe[anneau.Length + 1] = anneau[1];
                }
                else
                {
                    double[] dec = new double[nptsT - 1];
                    for (int i = 0; i < dec.Length; i++) dec[i] = decalages[debut];
                    axe = DecalerTrace(sous, dec);
                    if (axe == null) return null;
                }

                troncons.Add(new Troncon
                {
                    AxePlat = axe,
                    Largeur = largeurs[debut],
                    SegDebut = debut,
                    SegFin = seg,
                    Decalage = decalages[debut],
                    Bulges = axeBulges
                });
                debut = seg;
            }
            return troncons;
        }

        /// <summary>
        /// Contour fermé d'un tronçon de largeur constante : la face `+w/2` suivie de la
        /// face `−w/2` parcourue à l'envers, avec des bouchons droits aux deux bouts.
        ///
        /// Port de `buildContour`. Les deux faces sont décalées EN ONGLET
        /// (<see cref="DecalerTrace"/>), ce qui ferme les angles — c'est tout l'intérêt
        /// par rapport à un rectangle par segment.
        ///
        /// Rend null si un décalage échoue (segment de longueur nulle) : l'appelant
        /// retombe alors sur les rectangles par segment, comme l'app.
        /// </summary>
        public static double[] ContourTroncon(IList<double> axePlat, double largeur)
        {
            return ContourTronconDroit(axePlat, largeur);
        }

        /// <summary>
        /// Contour fermé d'un tronçon qui peut contenir des ARCS.
        ///
        /// Même principe que <see cref="ContourTroncon"/> — face `+w/2`, bouchon, face
        /// `−w/2` à l'envers, bouchon — mais les deux faces sont décalées par
        /// <see cref="MurArc.Offset"/>, qui décale un arc CONCENTRIQUEMENT. L'épaisseur
        /// du mur reste donc exacte dans un virage, au lieu d'être approchée par des
        /// cordes.
        ///
        /// L'anneau rendu porte **un bulge par sommet** (convention d'une polyligne
        /// fermée AutoCAD : le bulge d'indice `i` est celui du segment `i → i+1`, le
        /// dernier refermant sur le premier). Les deux bouchons sont droits, donc de
        /// bulge nul. Les bulges de la face retournée sont inversés ET changés de signe
        /// — <see cref="MurArc.Inverser"/> ; l'oublier retourne la face.
        ///
        /// Rend null si l'un des deux offsets n'existe pas (rayon inférieur à la
        /// demi-largeur dans un virage trop serré, segment qui s'inverse) : l'appelant
        /// retombe sur son repli.
        /// </summary>
        public static Chemin ContourTronconArc(IList<double> axePlat, IList<double> bulges,
                                               double largeur)
        {
            if (axePlat == null || !(largeur > 0)) return null;
            if (axePlat.Count / 2 < 2) return null;

            bool courbe = false;
            if (bulges != null)
                for (int i = 0; i < bulges.Count; i++)
                    if (Math.Abs(bulges[i]) >= MurArc.EpsBulge) { courbe = true; break; }

            if (!courbe)
            {
                // Tronçon droit : on garde le chemin éprouvé, bulges tous nuls.
                double[] droit = ContourTronconDroit(axePlat, largeur);
                if (droit == null) return null;
                return new Chemin { Pts = droit, Bulges = new double[droit.Length / 2] };
            }

            double hw = largeur / 2.0;
            Chemin plus = MurArc.Offset(axePlat, bulges, hw);
            Chemin moins = MurArc.Offset(axePlat, bulges, -hw);
            if (plus == null || moins == null) return null;

            Chemin retour = MurArc.Inverser(moins);
            int np = plus.NbPoints, nr = retour.NbPoints;
            if (np < 2 || nr < 2) return null;

            List<double> pts = new List<double>();
            List<double> bul = new List<double>();

            for (int i = 0; i < np; i++)
            {
                pts.Add(plus.Pts[2 * i]); pts.Add(plus.Pts[2 * i + 1]);
                // Le dernier sommet de la face amorce le BOUCHON, qui est droit.
                bul.Add(i < np - 1 ? plus.Bulges[i] : 0.0);
            }
            for (int i = 0; i < nr; i++)
            {
                pts.Add(retour.Pts[2 * i]); pts.Add(retour.Pts[2 * i + 1]);
                // Idem : le dernier amorce le bouchon de fermeture.
                bul.Add(i < nr - 1 ? retour.Bulges[i] : 0.0);
            }

            if (pts.Count < 6) return null;
            return new Chemin { Pts = pts.ToArray(), Bulges = bul.ToArray() };
        }

        /// <summary>
        /// Les deux anneaux d'un mur FERMÉ : son contour extérieur et son contour
        /// intérieur. Un mur fermé n'a pas de bouchon — il n'a pas de bout.
        /// </summary>
        public sealed class AnneauxFermes
        {
            /// <summary>Le contour extérieur, fermé.</summary>
            public Chemin Exterieur;
            /// <summary>Le contour intérieur — le vide que le mur entoure.</summary>
            public Chemin Interieur;
        }

        /// <summary>
        /// Le tracé revient-il à son point de départ ? Le dernier point répète alors le
        /// premier, à <see cref="TolerancePoint"/> près : c'est ce que `[F]ermer` écrit.
        /// </summary>
        public static bool TraceFerme(IList<double> axePlat)
        {
            if (axePlat == null) return false;
            int np = axePlat.Count / 2;
            // Trois segments au moins : deux points qui se répètent ne font pas un tour.
            if (np < 4) return false;
            double dx = axePlat[0] - axePlat[2 * (np - 1)];
            double dy = axePlat[1] - axePlat[2 * (np - 1) + 1];
            return Math.Sqrt(dx * dx + dy * dy) <= TolerancePoint;
        }

        /// <summary>
        /// Décale un tracé FERMÉ de `d`, en onglet **à tous les sommets, y compris celui
        /// de la couture**.
        ///
        /// C'est ce qui manquait, et cela se voyait : `[F]ermer` ajoutait le premier
        /// point à la fin, puis le contour était construit comme un tracé OUVERT. Le
        /// sommet de départ recevait donc deux BOUCHONS droits — un pour le premier
        /// segment, un pour le dernier — au lieu d'un onglet, et le mur se terminait sur
        /// une pointe émoussée avec une encoche, au point même où il aurait dû se
        /// refermer proprement.
        ///
        /// Entrée : `np` points dont le dernier répète le premier. Sortie : l'anneau de
        /// `np − 1` sommets, sans répétition — c'est `Closed` qui ferme une polyligne.
        /// Null si un segment est dégénéré.
        ///
        /// Aucune limite d'onglet n'est posée ici, et ce n'est pas un oubli : la saisie
        /// refuse déjà tout sommet sous <see cref="AngleSommetMinDeg"/> (15°), ce qui
        /// borne l'onglet à 1/sin(7,5°) ≈ 7,7 demi-largeurs. Une limite de plus ne
        /// couperait que des angles que personne ne peut tracer.
        /// </summary>
        public static double[] DecalerTraceFermee(IList<double> ptsFermes, double d)
        {
            if (ptsFermes == null) return null;
            int np = ptsFermes.Count / 2;
            int nseg = np - 1;                 // le dernier point répète le premier
            if (nseg < 3) return null;

            double[] ax = new double[nseg], ay = new double[nseg];
            double[] ux = new double[nseg], uy = new double[nseg];
            for (int i = 0; i < nseg; i++)
            {
                double x1 = ptsFermes[2 * i], y1 = ptsFermes[2 * i + 1];
                double x2 = ptsFermes[2 * i + 2], y2 = ptsFermes[2 * i + 3];
                double dx = x2 - x1, dy = y2 - y1;
                double len = Math.Sqrt(dx * dx + dy * dy);
                if (len < 1e-12) return null;
                dx /= len; dy /= len;
                ux[i] = dx; uy[i] = dy;
                // Même normale que partout ailleurs : « +d » = (−dy, dx).
                ax[i] = x1 - dy * d; ay[i] = y1 + dx * d;
            }

            double[] res = new double[nseg * 2];
            for (int i = 0; i < nseg; i++)
            {
                // Le sommet i est l'onglet entre le segment PRÉCÉDENT et le segment i.
                // Pour i = 0, le précédent est le DERNIER : c'est tout le propos.
                int prec = (i + nseg - 1) % nseg;
                double px, py;
                if (Intersection(ax[prec], ay[prec], ux[prec], uy[prec],
                                 ax[i], ay[i], ux[i], uy[i], out px, out py))
                {
                    res[2 * i] = px; res[2 * i + 1] = py;
                }
                else
                {
                    // Deux segments alignés : le décalage simple est déjà le bon point.
                    res[2 * i] = ax[i]; res[2 * i + 1] = ay[i];
                }
            }
            return res;
        }

        /// <summary>
        /// Les deux contours d'un mur FERMÉ de largeur constante : l'extérieur et
        /// l'intérieur, tous deux fermés et mitrés partout.
        ///
        /// **Pourquoi deux anneaux et non un contour unique.** Un mur fermé entoure un
        /// vide. Le dessiner d'un seul trait obligerait à relier l'extérieur à
        /// l'intérieur par une couture qui n'existe pas dans l'ouvrage — c'est
        /// exactement ce que faisait le contour ouvert, et la couture se voyait. Deux
        /// anneaux, c'est ce que porte un plan d'architecte : le nu extérieur, le nu
        /// intérieur, et la matière entre les deux.
        ///
        /// L'anneau rendu comme `Exterieur` est celui qui ENTOURE l'autre, quel que soit
        /// le sens de parcours du tracé : il est reconnu à l'aire algébrique
        /// (<see cref="AirePolygone"/>), parce que le côté « +w/2 » est la gauche du
        /// tracé, donc l'intérieur quand on tourne dans le sens direct et l'extérieur
        /// quand on tourne dans l'autre. Le remplissage en dépend : l'intérieur est son
        /// TROU.
        ///
        /// Rend null si le tracé n'est pas fermé, s'il porte un ARC — le décalage
        /// concentrique d'un anneau courbe n'est pas traité ici, et l'appelant le dit
        /// plutôt que de dessiner faux — ou si un décalage échoue.
        /// </summary>
        public static AnneauxFermes ContourFerme(IList<double> axePlat, IList<double> bulges,
                                                 double largeur)
        {
            if (!TraceFerme(axePlat) || !(largeur > 0)) return null;
            if (bulges != null)
            {
                for (int i = 0; i < bulges.Count; i++)
                    if (Math.Abs(bulges[i]) >= MurArc.EpsBulge) return null;
            }

            double hw = largeur / 2.0;
            double[] gauche = DecalerTraceFermee(axePlat, hw);
            double[] droite = DecalerTraceFermee(axePlat, -hw);
            if (gauche == null || droite == null) return null;
            if (gauche.Length < 6 || droite.Length < 6) return null;

            // Le plus grand des deux en valeur absolue d'aire entoure l'autre.
            bool gaucheDehors = Math.Abs(AirePolygone(gauche)) >= Math.Abs(AirePolygone(droite));
            double[] dehors = gaucheDehors ? gauche : droite;
            double[] dedans = gaucheDehors ? droite : gauche;

            return new AnneauxFermes
            {
                Exterieur = new Chemin { Pts = dehors, Bulges = new double[dehors.Length / 2] },
                Interieur = new Chemin { Pts = dedans, Bulges = new double[dedans.Length / 2] }
            };
        }

        /// <summary>
        /// **La bande d'un mur troué, en UNE SEULE boucle fermée.**
        ///
        /// Un remplissage de mur fermé demande normalement deux boucles — le nu
        /// extérieur et le trou — et c'est à AutoCAD de reconnaître l'îlot. Quand sa
        /// détection ne prend pas, on obtient soit une pièce noyée de solide, soit des
        /// coins blancs en triangle ; dans les deux cas le plan est faux et l'essai l'a
        /// signalé deux fois.
        ///
        /// Les logiciels de bâtiment n'ont pas ce problème parce que, chez eux, le
        /// remplissage d'un mur n'est pas une hachure indépendante : il fait partie de
        /// l'objet. On s'en approche par le procédé classique du **trou de serrure** :
        /// une seule frontière qui fait le tour du nu extérieur, saute au nu intérieur
        /// par un pont, en fait le tour **en sens inverse**, et revient par le même
        /// pont. Les deux bords du pont sont confondus, donc le pont ne couvre aucune
        /// surface — et il ne reste plus **aucune détection d'îlot** à faire.
        ///
        /// C'est déterministe : la même entrée donne toujours la même frontière, et
        /// aucun réglage de hachure ne peut la changer.
        ///
        /// Rend null si le contour extérieur n'a pas trois sommets. Les trous sans
        /// trois sommets sont sautés, et un mur sans trou rend simplement son contour.
        /// </summary>
        public static Chemin BandeEnUneBoucle(Chemin exterieur, IList<Chemin> trous)
        {
            if (exterieur == null || exterieur.NbPoints < 3) return null;

            List<double> pts = new List<double>();
            List<double> bul = new List<double>();

            int n = exterieur.NbPoints;
            for (int i = 0; i < n; i++)
            {
                pts.Add(exterieur.Pts[2 * i]);
                pts.Add(exterieur.Pts[2 * i + 1]);
                bul.Add(Bulge(exterieur.Bulges, i));
            }
            if (trous == null || trous.Count == 0)
            {
                return new Chemin { Pts = pts.ToArray(), Bulges = bul.ToArray() };
            }

            double v0x = exterieur.Pts[0], v0y = exterieur.Pts[1];

            // **LE SENS DE PARCOURS DU TROU EST CALCULÉ, PAS SUPPOSÉ.** Je retournais
            // le trou systématiquement, en pensant que c'était cela qui le retranchait.
            // C'est le sens RELATIF qui compte, et les boucles que rend une union
            // arrivent dans un ordre quelconque : quand AutoCAD rendait déjà le trou à
            // l'envers, le retourner le remettait dans le sens du nu extérieur — il
            // s'AJOUTAIT au lieu de se retrancher. La pièce se remplissait, et le pont,
            // n'étant plus la frontière de rien, se voyait comme un trait en travers du
            // plan. C'est le « trait parasite » signalé à l'essai.
            double aireExterieur = AirePolygone(exterieur.Pts);

            foreach (Chemin trou in trous)
            {
                if (trou == null || trou.NbPoints < 3) continue;
                int m = trou.NbPoints;

                // Le trou doit tourner À L'ENVERS du nu extérieur. S'il y tourne déjà,
                // on le laisse tel quel.
                bool memeSens = (AirePolygone(trou.Pts) >= 0) == (aireExterieur >= 0);

                // Retour au départ du nu extérieur : c'est de là que part chaque pont,
                // et c'est là que chaque pont revient.
                pts.Add(v0x); pts.Add(v0y);
                bul.Add(0.0);

                // Le sommet du trou le plus proche : le pont est ainsi le plus court,
                // donc le moins susceptible de traverser la matière de travers.
                int k = PlusProche(trou, v0x, v0y);

                // Le trou dans le sens OPPOSÉ à celui du nu extérieur : c'est ce qui
                // le retranche au lieu de l'ajouter.
                for (int s = 0; s <= m; s++)
                {
                    int i = memeSens ? ((k - s) % m + m) % m : (k + s) % m;
                    pts.Add(trou.Pts[2 * i]);
                    pts.Add(trou.Pts[2 * i + 1]);
                    if (s == m) { bul.Add(0.0); continue; }
                    if (memeSens)
                    {
                        // Parcouru à l'envers : le bulge est celui de l'arête qui
                        // PRÉCÈDE le sommet dans le sens direct, et il change de signe.
                        int arete = ((i - 1) % m + m) % m;
                        bul.Add(-Bulge(trou.Bulges, arete));
                    }
                    else
                    {
                        bul.Add(Bulge(trou.Bulges, i));
                    }
                }
            }

            // Le dernier pont se referme tout seul : une polyligne fermée relie son
            // dernier sommet au premier, et le premier est v0.
            return new Chemin { Pts = pts.ToArray(), Bulges = bul.ToArray() };
        }

        /// <summary>Index du sommet le plus proche d'un point.</summary>
        private static int PlusProche(Chemin c, double x, double y)
        {
            int meilleur = 0;
            double d2 = double.MaxValue;
            for (int i = 0; i < c.NbPoints; i++)
            {
                double dx = c.Pts[2 * i] - x, dy = c.Pts[2 * i + 1] - y;
                double d = dx * dx + dy * dy;
                if (d < d2) { d2 = d; meilleur = i; }
            }
            return meilleur;
        }

        private static double Bulge(double[] bulges, int i)
        {
            return bulges != null && i >= 0 && i < bulges.Length ? bulges[i] : 0.0;
        }

        /// <summary>Pourquoi le remplissage a un repli déterministe.</summary>
        public static string PourquoiLeTrouDeSerrure()
        {
            return "LE REMPLISSAGE D'UN MUR TROUE A UN REPLI DETERMINISTE. La voie"
                + " normale donne DEUX boucles -- le nu exterieur et le trou -- et"
                + " laisse AutoCAD reconnaitre l'ilot. Quand sa detection ne prend pas,"
                + " on obtient une piece noyee de solide ou des coins blancs en"
                + " triangle. Le repli trace la bande en UNE SEULE frontiere, par le"
                + " procede du trou de serrure : le tour du nu exterieur, un pont vers"
                + " le nu interieur, son tour EN SENS INVERSE, et le retour par le meme"
                + " pont. Les deux bords du pont sont confondus, donc il ne couvre"
                + " aucune surface, et il ne reste aucune detection a faire."
                + " LE SENS DU TROU EST CALCULE, PAS SUPPOSE : il doit tourner a"
                + " l'envers du nu exterieur, et les boucles que rend une union"
                + " arrivent dans un ordre quelconque. Le retourner alors qu'il y"
                + " tournait deja le faisait s'AJOUTER : la piece se remplissait et le"
                + " pont, frontiere de plus rien, se voyait en travers du plan.";
        }

        private static double[] ContourTronconDroit(IList<double> axePlat, double largeur)
        {
            if (axePlat == null || !(largeur > 0)) return null;
            int np = axePlat.Count / 2;
            int nseg = np - 1;
            if (np < 2) return null;

            double hw = largeur / 2.0;
            double[] dPlus = new double[nseg];
            double[] dMoins = new double[nseg];
            for (int i = 0; i < nseg; i++) { dPlus[i] = hw; dMoins[i] = -hw; }

            double[] plus = DecalerTrace(axePlat, dPlus);
            double[] moins = DecalerTrace(axePlat, dMoins);
            if (plus == null || moins == null) return null;

            List<double> anneau = new List<double>();
            for (int i = 0; i < np; i++) Ajoute(anneau, plus[2 * i], plus[2 * i + 1]);
            for (int i = np - 1; i >= 0; i--) Ajoute(anneau, moins[2 * i], moins[2 * i + 1]);

            // Anneau fermé : on ne répète pas le premier point à la fin.
            if (anneau.Count >= 4)
            {
                double dx = anneau[0] - anneau[anneau.Count - 2];
                double dy = anneau[1] - anneau[anneau.Count - 1];
                if (dx * dx + dy * dy <= EpsPoint * EpsPoint)
                {
                    anneau.RemoveAt(anneau.Count - 1);
                    anneau.RemoveAt(anneau.Count - 1);
                }
            }
            if (anneau.Count < 6) return null;   // moins de 3 points : pas un contour
            return anneau.ToArray();
        }

        /// <summary>
        /// Patchs de raccord aux frontières de largeur : un polygone convexe couvrant les
        /// quatre coins des deux bouchons qui se font face, plus le point d'onglet du côté
        /// saillant quand les tronçons forment un angle.
        ///
        /// Port de `buildBoundaryPatches`. Deux comportements à ne pas « corriger » :
        ///
        ///   • **tronçons en ligne droite ⇒ aucun patch.** Les quatre coins sont alors
        ///     alignés, le polygone est d'aire nulle, et il n'y a effectivement rien à
        ///     combler : le mur fait juste un ressaut dans son contour, ce qui est la
        ///     bonne géométrie ;
        ///   • **onglet trop long ⇒ pas de point d'onglet.** Au-delà de
        ///     `4·(hwA + hwB)`, l'onglet part à l'infini dans les angles très fermés ;
        ///     on garde alors les quatre coins, ce qui donne un chanfrein.
        /// </summary>
        public static List<double[]> PatchsDeRaccord(IList<Troncon> troncons)
        {
            List<double[]> patchs = new List<double[]>();
            if (troncons == null || troncons.Count < 2) return patchs;

            for (int k = 0; k + 1 < troncons.Count; k++)
            {
                Troncon A = troncons[k], B = troncons[k + 1];
                if (A == null || B == null || A.AxePlat == null || B.AxePlat == null) continue;

                int na = A.AxePlat.Length / 2;
                int nb = B.AxePlat.Length / 2;
                if (na < 2 || nb < 2) continue;

                double finAx = A.AxePlat[2 * (na - 1)], finAy = A.AxePlat[2 * (na - 1) + 1];
                double avAx = A.AxePlat[2 * (na - 2)], avAy = A.AxePlat[2 * (na - 2) + 1];
                double debBx = B.AxePlat[0], debBy = B.AxePlat[1];
                double apBx = B.AxePlat[2], apBy = B.AxePlat[3];

                // Direction au BOUT de A et au DÉPART de B. Avec un arc, ce n'est pas
                // la direction de la corde mais celle de la TANGENTE : sans cela le
                // patch d'un raccord de largeur en pleine courbe serait de travers.
                double dAx, dAy, dBx, dBy;
                double bulA = DernierBulge(A.Bulges);
                double bulB = PremierBulge(B.Bulges);
                if (Math.Abs(bulA) >= MurArc.EpsBulge)
                {
                    double ang = MurArc.TangenteFin(avAx, avAy, finAx, finAy, bulA);
                    dAx = Math.Cos(ang); dAy = Math.Sin(ang);
                }
                else if (!Unitaire(finAx - avAx, finAy - avAy, out dAx, out dAy)) continue;

                if (Math.Abs(bulB) >= MurArc.EpsBulge)
                {
                    double ang = MurArc.TangenteDebut(debBx, debBy, apBx, apBy, bulB);
                    dBx = Math.Cos(ang); dBy = Math.Sin(ang);
                }
                else if (!Unitaire(apBx - debBx, apBy - debBy, out dBx, out dBy)) continue;

                // Normales « +d » = (−dy, dx), comme partout ailleurs.
                double gAx = -dAy, gAy = dAx;
                double gBx = -dBy, gBy = dBx;
                double hwA = A.Largeur / 2.0, hwB = B.Largeur / 2.0;

                List<double> coins = new List<double>();
                Ajoute(coins, finAx + gAx * hwA, finAy + gAy * hwA);
                Ajoute(coins, finAx - gAx * hwA, finAy - gAy * hwA);
                Ajoute(coins, debBx + gBx * hwB, debBy + gBy * hwB);
                Ajoute(coins, debBx - gBx * hwB, debBy - gBy * hwB);

                double tourne = dAx * dBy - dAy * dBx;
                if (Math.Abs(tourne) > 1e-9)
                {
                    double exterieur = tourne > 0 ? -1.0 : 1.0;
                    double pAx = finAx + gAx * exterieur * hwA, pAy = finAy + gAy * exterieur * hwA;
                    double pBx = debBx + gBx * exterieur * hwB, pBy = debBy + gBy * exterieur * hwB;
                    double t = ((pBx - pAx) * dBy - (pBy - pAy) * dBx) / tourne;
                    double ongletX = pAx + dAx * t, ongletY = pAy + dAy * t;

                    double portee = Math.Max(Distance(finAx, finAy, ongletX, ongletY),
                                             Distance(debBx, debBy, ongletX, ongletY));
                    if (portee <= 4.0 * (hwA + hwB)) Ajoute(coins, ongletX, ongletY);
                }

                double[] patch = EnveloppeConvexe(coins);
                if (patch != null) patchs.Add(patch);
            }
            return patchs;
        }

        /// <summary>Bulge du dernier segment d'un tronçon, 0 si droit.</summary>
        private static double DernierBulge(double[] bulges)
        {
            if (bulges == null || bulges.Length == 0) return 0;
            return bulges[bulges.Length - 1];
        }

        /// <summary>Bulge du premier segment d'un tronçon, 0 si droit.</summary>
        private static double PremierBulge(double[] bulges)
        {
            if (bulges == null || bulges.Length == 0) return 0;
            return bulges[0];
        }

        /// <summary>
        /// Polygone convexe passant par les points donnés, trié autour de leur centre.
        /// Rend null s'il reste moins de trois points distincts, ou si l'aire est
        /// négligeable — c'est-à-dire si les points sont alignés et qu'il n'y a donc
        /// rien à combler.
        ///
        /// Port de `_convexPatch`.
        /// </summary>
        public static double[] EnveloppeConvexe(IList<double> ptsPlat)
        {
            if (ptsPlat == null) return null;
            int n = ptsPlat.Count / 2;
            if (n < 3) return null;

            double cx = 0, cy = 0;
            for (int i = 0; i < n; i++) { cx += ptsPlat[2 * i]; cy += ptsPlat[2 * i + 1]; }
            cx /= n; cy /= n;

            List<int> ordre = new List<int>();
            for (int i = 0; i < n; i++) ordre.Add(i);
            ordre.Sort((i, j) =>
            {
                double ai = Math.Atan2(ptsPlat[2 * i + 1] - cy, ptsPlat[2 * i] - cx);
                double aj = Math.Atan2(ptsPlat[2 * j + 1] - cy, ptsPlat[2 * j] - cx);
                return ai.CompareTo(aj);
            });

            double[] res = new double[n * 2];
            for (int k = 0; k < n; k++)
            {
                res[2 * k] = ptsPlat[2 * ordre[k]];
                res[2 * k + 1] = ptsPlat[2 * ordre[k] + 1];
            }
            if (Math.Abs(AirePolygone(res)) < 1e-9) return null;
            return res;
        }

        /// <summary>Aire signée d'un polygone fermé implicite (formule du lacet).</summary>
        public static double AirePolygone(IList<double> ptsPlat)
        {
            if (ptsPlat == null) return 0;
            int n = ptsPlat.Count / 2;
            if (n < 3) return 0;
            double a = 0;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                a += ptsPlat[2 * i] * ptsPlat[2 * j + 1] - ptsPlat[2 * j] * ptsPlat[2 * i + 1];
            }
            return a / 2.0;
        }

        /// <summary>Ajoute un point s'il n'est pas confondu avec un déjà présent.</summary>
        private static void Ajoute(List<double> plat, double x, double y)
        {
            for (int i = 0; i < plat.Count; i += 2)
            {
                double dx = plat[i] - x, dy = plat[i + 1] - y;
                if (dx * dx + dy * dy <= EpsPoint * EpsPoint) return;
            }
            plat.Add(x);
            plat.Add(y);
        }

        private static bool Unitaire(double dx, double dy, out double ux, out double uy)
        {
            double n = Math.Sqrt(dx * dx + dy * dy);
            if (n < 1e-12) { ux = 0; uy = 0; return false; }
            ux = dx / n; uy = dy / n;
            return true;
        }

        private static double Distance(double ax, double ay, double bx, double by)
        {
            double dx = bx - ax, dy = by - ay;
            return Math.Sqrt(dx * dx + dy * dy);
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

        // ─────────────────────────────────────────────────────────────────────────
        //  [T]ype et [F]2Faces — les deux dernières touches du HUD de l'app
        // ─────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// L'ordre de cycle de la touche `[T]ype`, repris de `WALL_TYPE_ORDER` de l'app :
        /// **sous-sol → RDC → cloison**, puis retour. Le muret n'y est pas — dans l'app
        /// c'est un `kind`, pas un `type`, et `cycleType` y est ignoré.
        /// </summary>
        public static readonly System.Collections.ObjectModel.ReadOnlyCollection<WallType>
            OrdreDesTypes =
            new System.Collections.ObjectModel.ReadOnlyCollection<WallType>(
                new List<WallType>
                {
                    WallType.Basement, WallType.GroundFloor, WallType.Partition
                });

        /// <summary>Ce type entre-t-il dans le cycle de `[T]ype` ?</summary>
        public static bool TypeCyclable(WallType t)
        {
            return OrdreDesTypes.Contains(t);
        }

        /// <summary>
        /// Le type suivant dans le cycle. Un type hors cycle — le muret — se rend
        /// **lui-même** : la touche n'a alors rien à faire, exactement comme
        /// `cycleType` de l'app qui sort sans rien changer hors de `'mur'`.
        /// </summary>
        public static WallType TypeSuivant(WallType t)
        {
            int i = OrdreDesTypes.IndexOf(t);
            if (i < 0) return t;
            return OrdreDesTypes[(i + 1) % OrdreDesTypes.Count];
        }

        /// <summary>
        /// La largeur entre deux faces — port de `widthBetweenFaces`.
        ///
        /// Quand la direction de la PREMIÈRE face est connue, la largeur est la distance
        /// **perpendiculaire** à cette face : deux clics qui ne se font pas exactement
        /// face à face donnent alors la même épaisseur. Sans direction utilisable, c'est
        /// la distance des deux points, et le mode le dit plutôt que de le supposer.
        ///
        /// Une direction nulle, NaN ou infinie est traitée comme absente.
        /// </summary>
        public static double LargeurEntreFaces(double x1, double y1, double x2, double y2,
                                               double dirX, double dirY)
        {
            double vx = x2 - x1, vy = y2 - y1;
            double n = Math.Sqrt(dirX * dirX + dirY * dirY);
            if (!double.IsNaN(n) && !double.IsInfinity(n) && n > 1e-12)
                return Math.Abs((dirX / n) * vy - (dirY / n) * vx);
            return Math.Sqrt(vx * vx + vy * vy);
        }

        /// <summary>Le milieu des deux faces : le départ du mur, en `[F]2Faces`.</summary>
        public static void MilieuDesFaces(double x1, double y1, double x2, double y2,
                                          out double mx, out double my)
        {
            mx = (x1 + x2) / 2.0;
            my = (y1 + y2) / 2.0;
        }

        /// <summary>
        /// `[F]2Faces` n'est offert qu'**avant le premier point**, comme dans l'app
        /// (`if (pts.length) return { ok:false, reason:'notEmpty' }`). La raison n'est
        /// pas une limite technique : le mode FIXE le point de départ au milieu des deux
        /// faces, et un tracé commencé a déjà le sien.
        /// </summary>
        public static bool DeuxFacesPossible(int nbPoints)
        {
            return nbPoints == 0;
        }

        /// <summary>
        /// Pourquoi la touche `[F]` disparaît dès le premier point posé.
        /// </summary>
        public static string PourquoiDeuxFacesAvantLePremierPoint()
        {
            return "2FACES NE S'OFFRE QU'AVANT LE PREMIER POINT. Le mode ne mesure pas"
                + " seulement une epaisseur : il POSE le depart du mur au milieu des deux"
                + " faces et force la justification sur l'AXE. Un trace deja commence a"
                + " son depart, et le deplacer en cours de route ne voudrait rien dire."
                + " C'est la regle de l'app, mot pour mot.";
        }

        /// <summary>
        /// Ce que `[T]ype` change, et ce qu'il ne change pas.
        /// </summary>
        public static string LeTypeChangeToutLeMur()
        {
            return "LE TYPE PORTE TOUT LE MUR, PAS UN SEGMENT. Changer de type change le"
                + " CALQUE, la HAUTEUR et la hachure -- et un mur est une seule entite,"
                + " sur un seul calque : le changement vaut donc pour l'ouvrage entier,"
                + " celui deja saisi compris. C'est ce que fait l'app, qui n'a qu'une"
                + " variable de type par trace. La LARGEUR, elle, se comporte comme une"
                + " largeur : celle que le nouveau type a en memoire s'applique aux"
                + " segments SUIVANTS, et la face qui reste affleurante est demandee,"
                + " comme pour la touche [L]argeur.";
        }

        /// <summary>
        /// La mémoire de largeur est par type — et c'est l'app qui le veut ainsi.
        /// </summary>
        public static string LaMemoireDeLargeurEstParType()
        {
            return "CHAQUE TYPE GARDE SA DERNIERE LARGEUR. setType de l'app ecrit"
                + " « width = getLastWidth(t) » : revenir a un type retrouve la largeur"
                + " qu'on y avait reglee, pas la valeur d'usine. WallConfig.GetWidth et"
                + " SetWidth tenaient deja cette memoire par type ; la touche [T]ype s'y"
                + " branche sans rien ajouter.";
        }

        /// <summary>
        /// Les options offertes pendant le tracé, dans l'ordre de l'invite. C'est une
        /// DÉCISION — quelle touche existe à quel moment —, donc elle est ici et le banc
        /// la rejoue. `Type` manque au muret, `DeuxFaces` disparaît au premier point,
        /// `Fermer` n'apparaît qu'à trois points, `Undo` qu'à un.
        /// </summary>
        public static List<string> OptionsDuTrace(WallType type, int nbPoints)
        {
            List<string> mots = new List<string>();
            if (TypeCyclable(type)) mots.Add("Type");
            mots.Add("Largeur");
            if (DeuxFacesPossible(nbPoints)) mots.Add("DeuxFaces");
            mots.Add("Justification");
            mots.Add("Inverser");
            mots.Add("Arc");
            mots.Add("Guides");
            if (nbPoints >= 3) mots.Add("Fermer");
            if (nbPoints >= 1) mots.Add("Undo");
            return mots;
        }

        /// <summary>
        /// `Largeur` → `[L]argeur`, `DeuxFaces` → `[D]euxFaces` : l'abréviation d'un
        /// mot-clé AutoCAD est sa suite de MAJUSCULES de tête, et c'est elle qu'on
        /// encadre. Un mot sans majuscule de tête garde au moins sa première lettre.
        /// </summary>
        public static string Raccourci(string mot)
        {
            if (string.IsNullOrEmpty(mot)) return string.Empty;
            int i = 0;
            while (i < mot.Length && char.IsUpper(mot[i])) i++;
            if (i == 0) i = 1;
            return "[" + mot.Substring(0, i) + "]" + mot.Substring(i);
        }

        /// <summary>La ligne de rappel : les mêmes mots, encadrés.</summary>
        public static string Raccourcis(IList<string> mots)
        {
            if (mots == null) return string.Empty;
            List<string> sortie = new List<string>();
            foreach (string m in mots)
            {
                if (!string.IsNullOrEmpty(m)) sortie.Add(Raccourci(m));
            }
            return string.Join(" ", sortie.ToArray());
        }
    }
}
