using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text.RegularExpressions;

namespace AutoCADExtensions.Modules.Canalisations
{
    /// <summary>Un groupe de qualificatifs, tel que l'app les présente.</summary>
    public sealed class GroupeQualificatifs
    {
        public string Libelle;
        public ReadOnlyCollection<string> Items;
    }

    /// <summary>
    /// Les BRANCHEMENTS — et donc la culotte.
    ///
    /// **Ce que le relevé a montré, et qui change tout.** La commande `CULOTTE` d'avant
    /// dessinait un bloc inventé de deux traits de 50 et 100 UNITÉS (soit 50 et 100 m dans
    /// un plan au mètre), avec un texte de 2,5 m de haut. Elle était inutilisable. En
    /// cherchant le bon bloc, j'ai trouvé qu'il n'y en a pas — et surtout qu'une culotte
    /// n'est pas un symbole dans AROD :
    ///
    /// - le gabarit n'a **aucun** bloc de culotte. Ses raccords sont `Té de visite`,
    ///   `Té pied de chute`, `Siphon Té`, `Départ de chute`, `C01Raccord` (quatre cercles
    ///   concentriques et une tige) et `racord sur chute` (un cercle, une tige, une
    ///   cuvette) — des symboles de raccordement, pas des culottes ;
    /// - la bibliothèque de pièces de la maison
    ///   (`skills/arod-pieces/references/bibliotheque_produits.json`) déclare bien une
    ///   famille `culotte / embranchement`, « raccordement de branchement ; simple ou
    ///   double, à 45°/87° » — mais **sans `blocs_plan` et sans repère**, exactement comme
    ///   `coude` et `manchon / raccord`. Toutes les familles qui ont un symbole en
    ///   listent un ; celle-ci non ;
    /// - le vocabulaire d'observation, lui, la nomme deux fois :
    ///   `BRCHT_RAC` « Branchement avec raccordement par culotte » et `BRCHT_RAC_DBL`
    ///   « ... par culotte double ».
    ///
    /// **Conclusion : une culotte est une pièce au bordereau et une OBSERVATION au plan,
    /// pas un symbole.** Ce qui se dessine, c'est le branchement qu'elle raccorde : un
    /// code `BRCHT` à un métrage, avec une orientation horaire. C'est le modèle de
    /// `DEFAUT`, et c'est celui que la commande refondée suit.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class BranchementRules
    {
        /// <summary>Code d'observation du branchement.</summary>
        public const string Code = "BRCHT";

        /// <summary>Code AROD du raccordement par culotte (catalogue, g:3 f:2).</summary>
        public const string CodeCulotte = "BRCHT_RAC";

        /// <summary>Code AROD du raccordement par culotte double.</summary>
        public const string CodeCulotteDouble = "BRCHT_RAC_DBL";

        /// <summary>
        /// Les huit types de raccordement, dans l'ordre de `BRANCH_TYPES` de l'app.
        /// </summary>
        public static readonly ReadOnlyCollection<string> TypesRaccordement =
            new ReadOnlyCollection<string>(new List<string>
            {
                "raccordement par piquage direct",
                "raccordement par culotte",
                "raccordement par culotte double",
                "raccordement par clips",
                "raccordement par carottage avec joint",
                "raccordement par carottage avec tulipe scellée",
                "raccordement par selle (plaquette)",
                "raccordement par regard non visitable",
            });

        /// <summary>Le type par défaut de l'app (`BRANCH_TYPES[0]`).</summary>
        public const string TypePiquage = "raccordement par piquage direct";
        /// <summary>Raccordement par culotte simple.</summary>
        public const string TypeCulotte = "raccordement par culotte";
        /// <summary>Raccordement par culotte double : DEUX branchements.</summary>
        public const string TypeCulotteDouble = "raccordement par culotte double";

        /// <summary>
        /// Angles d'une culotte, d'après la bibliothèque de pièces : « simple ou double, à
        /// 45°/87° ». L'angle ne se DESSINE pas (le branchement n'a pas de géométrie
        /// relevée), mais il appartient au vocabulaire et peut figurer au libellé.
        /// </summary>
        public static readonly ReadOnlyCollection<double> AnglesCulotte =
            new ReadOnlyCollection<double>(new List<double> { 45.0, 87.0 });

        /// <summary>Orientations horaires, de `1h` à `12h` (app : `ORIENTATIONS`).</summary>
        public static readonly ReadOnlyCollection<string> Orientations =
            new ReadOnlyCollection<string>(Construire12());

        private static List<string> Construire12()
        {
            List<string> l = new List<string>();
            for (int h = 1; h <= 12; h++) l.Add(h.ToString(CultureInfo.InvariantCulture) + "h");
            return l;
        }

        /// <summary>
        /// Les 19 qualificatifs, en 5 groupes — `BRANCH_QUAL_GROUPS` de l'app, transcrits
        /// depuis la source. Aucun ne dépasse U+00FF : vérifié, et le banc le rejoue.
        /// </summary>
        public static readonly ReadOnlyCollection<GroupeQualificatifs> GroupesQualificatifs =
            new ReadOnlyCollection<GroupeQualificatifs>(new List<GroupeQualificatifs>
            {
                Groupe("Position", "légèrement pénétrant", "pénétrant", "en retrait"),
                Groupe("Orientation", "avec coude", "avec chute"),
                Groupe("Étanchéité", "avec joint mal placé", "avec joint sorti",
                       "avec percement mal découpé", "insuffisamment emboîté", "déboîté"),
                Groupe("Fonctionnement", "obturé", "hors service", "en contre-pente",
                       "à contre sens", "mal renformi"),
                Groupe("Structure", "avec fissure circulaire", "avec fissure longitudinale",
                       "avec fissure multiple", "effondré"),
            });

        private static GroupeQualificatifs Groupe(string libelle, params string[] items)
        {
            return new GroupeQualificatifs
            {
                Libelle = libelle,
                Items = new ReadOnlyCollection<string>(new List<string>(items))
            };
        }

        /// <summary>Tous les qualificatifs à plat, dans l'ordre des groupes.</summary>
        public static List<string> TousQualificatifs()
        {
            List<string> l = new List<string>();
            foreach (GroupeQualificatifs g in GroupesQualificatifs) l.AddRange(g.Items);
            return l;
        }

        /// <summary>
        /// Le séparateur des parties du libellé.
        ///
        /// **Écart imposé** : l'app emploie le tiret demi-cadratin `–` (U+2013). Le gabarit
        /// AROD ne porte aucun caractère au-delà de U+00FF, donc on écrit le tiret ASCII.
        /// Quatrième fois que ce plafond impose un écart, après les cotes de profondeur,
        /// les changements de section et le `dH` de la cotation.
        /// </summary>
        public const string Separateur = "-";

        /// <summary>Un type qui ouvre DEUX branchements.</summary>
        public static bool EstDouble(string type)
        {
            return string.Equals((type ?? string.Empty).Trim(), TypeCulotteDouble,
                                 StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Un type qui est une culotte, simple ou double.</summary>
        public static bool EstCulotte(string type)
        {
            string t = (type ?? string.Empty).Trim();
            return string.Equals(t, TypeCulotte, StringComparison.OrdinalIgnoreCase)
                || string.Equals(t, TypeCulotteDouble, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Code AROD du type, ou null hors culotte : le catalogue n'a de code que pour
        /// celles-là. Ne pas en inventer pour les six autres.
        /// </summary>
        public static string CodeAROD(string type)
        {
            if (EstDouble(type)) return CodeCulotteDouble;
            if (EstCulotte(type)) return CodeCulotte;
            return null;
        }

        /// <summary>
        /// Numéro d'un branchement : un nombre et une lettre, `1a`, `1b`… (app : `nextBn`
        /// et `_tcNextLetter`). Le rang 0 donne `a`, le rang 1 `b`.
        ///
        /// Rend null au-delà de `z`, là où l'app incrémenterait le code de caractère et
        /// produirait `1{`. Un numéro illisible vaut moins qu'un refus.
        /// </summary>
        public static string Numero(int numero, int rang)
        {
            if (numero < 1 || rang < 0 || rang > 25) return null;
            return numero.ToString(CultureInfo.InvariantCulture)
                 + ((char)('a' + rang)).ToString();
        }

        /// <summary>
        /// Numéro à proposer, d'après les libellés déjà posés dans le dessin (port de
        /// `nextBn`) : le plus grand numéro lu, plus un. Rien de lu donne 1.
        ///
        /// Le numéro est cherché derrière `Branchement n°`, où que ce soit dans le texte :
        /// une ligne de repère peut porter plusieurs lignes, et le gabarit écrit `\P`
        /// entre elles. La lettre n'entre pas dans le compte — `1a` et `1b` sont les deux
        /// branchements d'une même culotte double, donc un SEUL numéro.
        /// </summary>
        public static int NumeroSuivant(IEnumerable<string> libellesExistants)
        {
            int max = 0;
            if (libellesExistants != null)
            {
                Regex re = new Regex(@"Branchement\s+n\u00b0\s*(\d+)", RegexOptions.IgnoreCase);
                foreach (string t in libellesExistants)
                {
                    if (string.IsNullOrEmpty(t)) continue;
                    foreach (Match m in re.Matches(t))
                    {
                        int v;
                        if (int.TryParse(m.Groups[1].Value, NumberStyles.Integer,
                                         CultureInfo.InvariantCulture, out v) && v > max) max = v;
                    }
                }
            }
            return max + 1;
        }

        /// <summary>
        /// Le libellé d'un branchement, port de `buildBranchTxt`.
        ///
        /// Simple : `Branchement n°1a à 3h - raccordement par culotte - pénétrant`
        /// Double : `Branchement n°1a à 3h - pénétrant - raccordement par culotte double`
        ///
        /// **L'ordre diffère**, et ce n'est pas une inattention de l'app : pour un double
        /// le type est commun aux deux branchements, donc il est mis en QUEUE des deux
        /// libellés (`tail`), après les qualificatifs qui, eux, sont propres à chacun.
        /// </summary>
        public static string Libelle(string numero, string orientation, string type,
                                     IList<string> qualificatifs)
        {
            if (string.IsNullOrWhiteSpace(numero)) return null;

            List<string> parts = new List<string> { "Branchement n°" + numero.Trim() };
            if (!string.IsNullOrWhiteSpace(orientation)) parts.Add("à " + orientation.Trim());

            string quals = Joindre(qualificatifs);
            bool dbl = EstDouble(type);
            bool aType = !string.IsNullOrWhiteSpace(type);

            if (dbl)
            {
                if (quals != null) parts.Add(Separateur + " " + quals);
                parts.Add(Separateur + " " + type.Trim());
            }
            else
            {
                if (aType) parts.Add(Separateur + " " + type.Trim());
                if (quals != null) parts.Add(Separateur + " " + quals);
            }
            return string.Join(" ", parts.ToArray());
        }

        /// <summary>
        /// Les libellés d'un branchement : un seul, ou DEUX pour une culotte double — à
        /// lettres consécutives et au MÊME métrage, comme l'app.
        ///
        /// Rend null si le numéro est inutilisable.
        /// </summary>
        public static List<string> Libelles(int numero, string type,
                                            string orientation, IList<string> qualificatifs,
                                            string orientation2, IList<string> qualificatifs2)
        {
            string n1 = Numero(numero, 0);
            if (n1 == null) return null;

            List<string> sortie = new List<string>();
            if (!EstDouble(type))
            {
                string l = Libelle(n1, orientation, type, qualificatifs);
                if (l == null) return null;
                sortie.Add(l);
                return sortie;
            }

            string n2 = Numero(numero, 1);
            if (n2 == null) return null;
            sortie.Add(Libelle(n1, orientation, type, qualificatifs));
            sortie.Add(Libelle(n2, orientation2, type, qualificatifs2));
            return sortie;
        }

        private static string Joindre(IList<string> items)
        {
            if (items == null || items.Count == 0) return null;
            List<string> gardes = new List<string>();
            foreach (string s in items)
            {
                if (!string.IsNullOrWhiteSpace(s)) gardes.Add(s.Trim());
            }
            if (gardes.Count == 0) return null;
            return string.Join(", ", gardes.ToArray());
        }

        /// <summary>
        /// Orientation depuis une heure entière, ou null hors 1..12.
        /// </summary>
        public static string OrientationDepuisHeure(int heure)
        {
            if (heure < 1 || heure > 12) return null;
            return heure.ToString(CultureInfo.InvariantCulture) + "h";
        }

        /// <summary>L'heure d'une orientation, ou 0 si elle n'en est pas une.</summary>
        public static int HeureDeOrientation(string orientation)
        {
            string t = (orientation ?? string.Empty).Trim().TrimEnd('h', 'H');
            int h;
            if (!int.TryParse(t, NumberStyles.Integer, CultureInfo.InvariantCulture, out h))
                return 0;
            return (h >= 1 && h <= 12) ? h : 0;
        }

        /// <summary>
        /// De quel côté de l'écoulement le branchement arrive, VU EN PLAN :
        /// +1 à droite, -1 à gauche, 0 sans direction en plan.
        ///
        /// L'horaire d'une inspection télévisée se lit **en regardant vers l'aval**, 12h à
        /// la voûte. Donc 1h à 5h arrivent à droite, 7h à 11h à gauche.
        ///
        /// **12h et 6h rendent 0, et c'est une information, pas un échec** : une arrivée en
        /// voûte ou en radier est verticale, elle n'a aucune direction en plan. Inventer un
        /// côté pour elles serait placer un trait là où le relevé ne dit rien.
        /// </summary>
        public static int CoteEnPlan(string orientation)
        {
            int h = HeureDeOrientation(orientation);
            if (h == 0 || h == 12 || h == 6) return 0;
            return h < 6 ? 1 : -1;
        }
    }
}
