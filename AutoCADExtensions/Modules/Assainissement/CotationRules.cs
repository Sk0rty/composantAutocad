using System;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Les trois mesures d'une cote : portée, dénivelé, pente.</summary>
    public sealed class MetriquesCotation
    {
        /// <summary>
        /// Portée (m) : la distance HORIZONTALE entre les deux points, ou la longueur
        /// DÉVELOPPÉE du chemin quand elle est donnée. C'est le terme au dénominateur de
        /// la pente.
        /// </summary>
        public double Portee;

        /// <summary>
        /// Variation de PROFONDEUR (m), positive quand on s'enfonce — le sens dans lequel
        /// l'extension stocke les fils d'eau.
        /// </summary>
        public double DProf;

        /// <summary>Distance vraie, portée et dénivelé combinés (m).</summary>
        public double Dist;

        /// <summary>
        /// Pente descendante (%), ou NaN quand la portée est nulle : une pente sans
        /// portée n'est pas une pente infinie, elle n'existe pas.
        /// </summary>
        public double PentePct = double.NaN;
    }

    /// <summary>
    /// La cotation — port de `arod-cotation.js`, dont l'en-tête annonce
    /// « distance horizontale / dénivelé vertical / pente apparente / label formaté style
    /// AROD ».
    ///
    /// **Ce qui est porté, et ce qui ne l'est pas.** L'app a trois modules de cotes :
    ///
    /// - `arod-cotation.js` — le triplet `L / dH / p`. Porté ici : AutoCAD n'a **aucun**
    ///   équivalent natif, parce que c'est une mesure de métier et non une mesure
    ///   géométrique ;
    /// - `arod-cotes-plan.js` — des cotes de plan persistées, en mode « topo » (distance
    ///   réelle) ou « schéma » (valeur saisie). **Non porté** : c'est exactement ce que
    ///   fait une cote AutoCAD, en mieux — une `AlignedDimension` est ASSOCIATIVE, elle se
    ///   recalcule quand la géométrie bouge, là où un trait et un texte dessinés à la main
    ///   mentiraient dès le premier déplacement. `COTATION Points` pose donc une vraie
    ///   cote AutoCAD, et sa touche `[V]aleur` couvre le mode « schéma » ;
    /// - `arod-cotes-anticollision.js` — trois passes pour décaler traits et libellés qui
    ///   se chevauchent. **Non porté** : son objet est un canevas qui redessine tout à
    ///   chaque image, sans utilisateur pour déplacer un libellé. Dans AutoCAD une cote se
    ///   saisit et se déplace à la poignée, et son style gère déjà le décalage du texte.
    ///
    /// **Le `Δ` est impossible.** L'app écrit `ΔH = −0.45 m`. Le gabarit AROD ne porte
    /// aucun caractère au-delà de U+00FF : `Δ` (U+0394) et le signe moins `−` (U+2212) en
    /// sont. Rien ne prouve que ses styles de texte sauraient les rendre, donc on écrit
    /// `dH = -0.45 m` — le `d` du calcul différentiel, et le tiret ASCII. Troisième fois
    /// que ce plafond impose un écart, après les cotes de profondeur et les changements de
    /// section.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class CotationRules
    {
        /// <summary>
        /// En dessous de cette portée (m), la pente n'est pas calculée.
        /// Seuil de l'app (`Math.abs(dxM) > 1e-3`).
        /// </summary>
        public const double PorteeMin = 1e-3;

        /// <summary>
        /// Métriques entre deux points, le long d'une portée HORIZONTALE : le port direct
        /// de `metresCotation`.
        ///
        /// Rend null si une coordonnée manque — là où l'app lève une exception. Un refus
        /// par valeur se teste et se rattrape à l'invite ; une exception traverserait la
        /// transaction.
        /// </summary>
        public static MetriquesCotation Metriques(double ax, double aprof,
                                                  double bx, double bprof)
        {
            if (double.IsNaN(ax) || double.IsNaN(bx)) return null;
            if (double.IsNaN(aprof) || double.IsNaN(bprof)) return null;
            if (double.IsInfinity(ax) || double.IsInfinity(bx)) return null;
            if (double.IsInfinity(aprof) || double.IsInfinity(bprof)) return null;

            double portee = bx - ax;
            double dprof = bprof - aprof;
            return new MetriquesCotation
            {
                Portee = portee,
                DProf = dprof,
                Dist = Math.Sqrt(portee * portee + dprof * dprof),
                // L'app divise par la VALEUR ABSOLUE de la portée, et c'est juste : le
                // signe de la pente ne doit dépendre que du DÉNIVELÉ — si le second point
                // est plus profond, ça descend — et non du sens gauche/droite dans lequel
                // on a coté. Coter vers la gauche en s'enfonçant descend quand même.
                PentePct = Math.Abs(portee) > PorteeMin
                    ? dprof / Math.Abs(portee) * 100.0
                    : double.NaN,
            };
        }

        /// <summary>
        /// Métriques le long d'un chemin dont la longueur DÉVELOPPÉE est connue — le cas
        /// du réseau, où deux regards distants de 40 m à vol d'oiseau peuvent être reliés
        /// par 46 m de canalisation courbe.
        ///
        /// La pente est déléguée à <see cref="CoupeRules.PenteReelle"/> : c'est elle que
        /// `COUPE` dessine et que `FILEAU` calcule, et il ne doit y avoir qu'une seule
        /// définition de la pente dans le dépôt. Une cote qui contredirait le profil du
        /// même réseau serait pire que pas de cote.
        /// </summary>
        public static MetriquesCotation AuDeveloppe(double longueur, double profAmont,
                                                    double profAval)
        {
            if (double.IsNaN(longueur) || double.IsInfinity(longueur) || longueur < 0)
                return null;
            if (double.IsNaN(profAmont) || double.IsNaN(profAval)) return null;
            if (double.IsInfinity(profAmont) || double.IsInfinity(profAval)) return null;

            double dprof = profAval - profAmont;
            return new MetriquesCotation
            {
                Portee = longueur,
                DProf = dprof,
                Dist = Math.Sqrt(longueur * longueur + dprof * dprof),
                PentePct = CoupeRules.PenteReelle(profAmont, profAval, longueur),
            };
        }

        /// <summary>
        /// Le libellé, au format de l'app : `L = 12.50 m   dH = -0.45 m   p = 2.0 %`.
        ///
        /// `dH` est la variation d'ALTITUDE, donc l'opposé de la variation de profondeur :
        /// s'enfoncer de 45 cm s'écrit `dH = -0.45 m`. C'est la convention de
        /// `formatCotation`, et c'est la bonne : on cote un terrain, pas un trou.
        ///
        /// Comme l'app, un dénivelé nul s'écrit sans signe (`dH = 0.00 m`), et la pente
        /// disparaît du libellé quand elle n'existe pas.
        /// </summary>
        public static string Format(MetriquesCotation m, bool avecPente)
        {
            if (m == null) return string.Empty;

            string l = "L = " + Nombre(m.Dist, 2) + " m";

            // Le signe se lit sur la valeur ARRONDIE : sans cela un dénivelé de -0,001 m
            // s'écrirait « dH = -0.00 m », un moins devant un zéro.
            double dh = Math.Round(-m.DProf, 2);
            string signe = dh < 0 ? "-" : (dh > 0 ? "+" : "");
            string h = "dH = " + signe + Nombre(Math.Abs(dh), 2) + " m";

            if (!avecPente || double.IsNaN(m.PentePct)) return l + "   " + h;
            return l + "   " + h + "   p = " + Nombre(m.PentePct, 1) + " %";
        }

        /// <summary>
        /// Libellé d'une portée seule — `12.50 m`, le format de `coteLabelText` de
        /// `arod-cotes-plan.js`, pour une cote de plan sans profondeur.
        /// </summary>
        public static string Portee2D(double distance)
        {
            if (double.IsNaN(distance) || double.IsInfinity(distance)) return "? m";
            return Nombre(distance, 2) + " m";
        }

        /// <summary>
        /// Un nombre à n décimales, point décimal, sans séparateur de milliers. La culture
        /// invariante, pas celle du poste : un dessin partagé ne doit pas changer de
        /// libellé selon les réglages régionaux de qui l'ouvre.
        /// </summary>
        private static string Nombre(double v, int decimales)
        {
            if (double.IsNaN(v)) return "?";
            // -0,001 arrondi à deux décimales donnerait « -0.00 » : on efface le signe
            // d'un zéro, qui n'en a pas.
            double arrondi = Math.Round(v, decimales);
            // -0,04 arrondi au dixième donne le zéro NÉGATIF, qui s'écrirait « -0.0 ».
            // L'affectation d'un zéro littéral en efface le signe.
            if (arrondi == 0.0) arrondi = 0.0;
            return arrondi.ToString("F" + decimales.ToString(CultureInfo.InvariantCulture),
                                    CultureInfo.InvariantCulture);
        }
    }
}
