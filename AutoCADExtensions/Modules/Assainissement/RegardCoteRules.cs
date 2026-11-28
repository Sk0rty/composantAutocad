using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Ce que la dimension d'un regard dit de son accès, selon NF EN 476.</summary>
    public enum AccesRegard
    {
        /// <summary>Dimension inconnue : rien à qualifier.</summary>
        Inconnu,
        /// <summary>Sous 800 mm : les sources dépouillées ne qualifient pas l'accès.</summary>
        NonQualifie,
        /// <summary>800 ≤ DN/ID &lt; 1000 : accès exceptionnel avec harnais.</summary>
        Harnais,
        /// <summary>DN/ID ≥ 1000 : regard visitable, accès personnel.</summary>
        Visitable,
        /// <summary>L'ouvrage n'est pas un regard de visite : le barème ne s'applique pas.</summary>
        SansObjet
    }

    /// <summary>Ce qu'un passage de cotation des dimensions d'ouvrage a trouvé et fait.</summary>
    public sealed class BilanCoteRegard
    {
        /// <summary>Cotes posées.</summary>
        public int Posees;
        /// <summary>Ouvrages qui en portaient déjà une, et qu'on a laissés.</summary>
        public int DejaCotees;
        /// <summary>Anciennes cotes retirées avant d'en reposer une.</summary>
        public int Retirees;
        /// <summary>Ouvrages dont la dimension n'est lisible nulle part.</summary>
        public int SansDimension;
        /// <summary>Ouvrages dont la dimension vient du SYMBOLE, faute d'étiquette.</summary>
        public int DepuisLeSymbole;
        /// <summary>Ouvrages dont la position n'a pas pu être retrouvée.</summary>
        public int SansPosition;
    }

    /// <summary>
    /// La cotation automatique des dimensions de regard, et ce qu'elles disent de l'accès.
    ///
    /// **Le gabarit n'a que des regards CARRÉS.** Relevé dans
    /// `app/ui-v2/data/_trame-arod-extrait.dxf` : `Regard 20x20`, `30x30`, `40x40`,
    /// `50x50`, `60x60`, `70x70`, `80x80`, `100x100`, `120x120` — pas de `90x90`, et
    /// **aucun regard rond**. Il n'y a donc pas de « diamètre » à lire sur un symbole du
    /// gabarit : la dimension est un côté, en CENTIMÈTRES. Le barème normatif, lui, parle
    /// de `DN/ID` en millimètres, d'où la conversion.
    ///
    /// **Le barème, et sa source.** `regles_conception.md` §6.2, qui cite NF EN 476 via
    /// F70-I §2.7.3 p. 35 :
    ///
    /// | DN/ID | Accès |
    /// |---|---|
    /// | ≥ 1000 mm | regards **visitables** (accès personnel) |
    /// | 800 à 1000 mm | accès **exceptionnel avec harnais** |
    ///
    /// Les deux seuils tombent exactement entre deux tailles du gabarit : `80x80` est le
    /// cas du harnais, `100x100` le premier visitable. **Sous 800 mm, les sources
    /// dépouillées ne disent rien** — et l'extension ne qualifie donc pas l'accès plutôt
    /// que d'écrire un « non visitable » qu'aucune source ne porte.
    ///
    /// **Pour un ouvrage rectangulaire**, c'est le **plus petit** côté qui est retenu comme
    /// gouvernant. Choix raisonné et non norme : NF EN 476 n'est pas reproduite au
    /// référentiel, et c'est la plus petite dimension qui décide si un homme passe. Le
    /// gabarit porte d'ailleurs un bloc `R02Rectangle` que l'extension n'exploite pas
    /// encore — `RegardRules.FormatCote` n'écrit qu'un carré.
    ///
    /// **Le barème ne s'applique qu'aux REGARDS.** F70-I §6.2 traite les regards de visite
    /// du réseau enterré ; une grille, un caniveau, un té de visite ou un siphon ne sont
    /// pas des regards de visite, et le référentiel ne leur donne pas de barème de
    /// dimension. Leur dimension est cotée, sans verdict.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class RegardCoteRules
    {
        /// <summary>
        /// Seuil des regards visitables : **DN/ID ≥ 1000 mm**. NF EN 476 via F70-I §2.7.3
        /// p. 35, cité par `regles_conception.md` §6.2.
        /// </summary>
        public const double VisitableMm = 1000.0;

        /// <summary>
        /// Seuil de l'accès exceptionnel avec harnais : **800 mm**. Même source.
        /// </summary>
        public const double HarnaisMm = 800.0;

        /// <summary>
        /// Lit une dimension `A x B` dans un texte : l'étiquette `80x80` du gabarit, le nom
        /// de bloc `Regard 80x80`, ou une saisie à la main `80 x 120`.
        ///
        /// La virgule décimale est acceptée et convertie — `RegardRules.FormatCote` écrit un
        /// point, mais un opérateur tape ce que son clavier donne.
        ///
        /// Rend faux sur tout le reste, et notamment sur un `Ø 1000` : le gabarit n'a
        /// aucun regard rond, donc rien ne permet de savoir si ce nombre est en millimètres
        /// ou en centimètres. Le deviner serait pire que de ne rien coter.
        /// </summary>
        public static bool Dimensions(string texte, out double aCm, out double bCm)
        {
            aCm = double.NaN;
            bCm = double.NaN;
            if (string.IsNullOrWhiteSpace(texte)) return false;

            Match m = Regex.Match(texte, @"(\d+(?:[.,]\d+)?)\s*[x×*]\s*(\d+(?:[.,]\d+)?)",
                                  RegexOptions.IgnoreCase);
            if (!m.Success) return false;

            double a, b;
            if (!double.TryParse(m.Groups[1].Value.Replace(',', '.'), NumberStyles.Float,
                                 CultureInfo.InvariantCulture, out a)) return false;
            if (!double.TryParse(m.Groups[2].Value.Replace(',', '.'), NumberStyles.Float,
                                 CultureInfo.InvariantCulture, out b)) return false;
            if (!(a > 0) || !(b > 0)) return false;

            aCm = a;
            bCm = b;
            return true;
        }

        /// <summary>
        /// Le côté GOUVERNANT, en cm : le plus petit des deux.
        ///
        /// Choix raisonné, pas une norme : c'est la plus petite dimension qui décide si un
        /// homme passe. NaN si aucune des deux n'est exploitable.
        /// </summary>
        public static double CoteGouvernanteCm(double aCm, double bCm)
        {
            bool oa = aCm > 0 && !double.IsInfinity(aCm);
            bool ob = bCm > 0 && !double.IsInfinity(bCm);
            if (oa && ob) return Math.Min(aCm, bCm);
            if (oa) return aCm;
            if (ob) return bCm;
            return double.NaN;
        }

        /// <summary>
        /// L'accès qu'autorise cette dimension. <paramref name="estRegard"/> dit si
        /// l'ouvrage est un regard de visite : le barème ne s'applique qu'à eux.
        /// </summary>
        public static AccesRegard Acces(double aCm, double bCm, bool estRegard)
        {
            if (!estRegard) return AccesRegard.SansObjet;

            double cote = CoteGouvernanteCm(aCm, bCm);
            if (double.IsNaN(cote)) return AccesRegard.Inconnu;

            double mm = cote * 10.0;
            if (mm >= VisitableMm - Eps) return AccesRegard.Visitable;
            if (mm >= HarnaisMm - Eps) return AccesRegard.Harnais;
            return AccesRegard.NonQualifie;
        }

        /// <summary>
        /// La dimension formatée : `80x80`, ou `80x120` pour un ouvrage rectangulaire.
        /// Entier quand elle l'est, sinon au dixième — le format de
        /// `RegardRules.FormatCote`, qui ne sait écrire qu'un carré.
        /// </summary>
        public static string FormatCote(double aCm, double bCm)
        {
            double cote = CoteGouvernanteCm(aCm, bCm);
            if (double.IsNaN(cote)) return null;
            if (!(aCm > 0) || !(bCm > 0)) return Nombre(cote) + "x" + Nombre(cote);
            return Nombre(aCm) + "x" + Nombre(bCm);
        }

        /// <summary>
        /// Le texte de la cote : `R1 · 100x100 cm · visitable (NF EN 476)`.
        ///
        /// Ce qu'elle porte, et pourquoi :
        /// - **la dimension, toujours**, en centimètres explicites. C'est la donnée utile,
        ///   et sans unité un `80x80` se lit en millimètres aussi bien qu'en centimètres ;
        /// - **le verdict quand le référentiel en donne un** : visitable, ou harnais. Sous
        ///   800 mm les sources sont muettes, et la cote l'est aussi — l'opérateur lit la
        ///   réserve en console, pas une affirmation sans autorité sur le plan ;
        /// - **`(symbole)` quand la dimension vient du bloc** et non de l'étiquette.
        ///   `RegardRules.FormatCote` le dit : « c'est la cote MESURÉE qui est écrite, pas
        ///   la taille du bloc ; le symbole est un symbole, l'étiquette est la donnée ».
        ///   Une cote tirée du symbole est donc une cote de second rang, et le dire évite
        ///   de la prendre pour un relevé.
        ///
        /// Null quand la dimension est inconnue : il n'y a alors rien à coter.
        /// </summary>
        public static string Texte(string repere, double aCm, double bCm, bool estRegard,
                                   bool duSymbole)
        {
            string cote = FormatCote(aCm, bCm);
            if (cote == null) return null;

            string r = (repere ?? string.Empty).Trim();
            string t = (r.Length == 0 ? "" : r + " " + Separateur + " ") + cote + " cm";

            if (duSymbole) t += " (symbole)";

            AccesRegard acces = Acces(aCm, bCm, estRegard);
            if (acces == AccesRegard.Visitable)
                t += " " + Separateur + " visitable (NF EN 476)";
            else if (acces == AccesRegard.Harnais)
                t += " " + Separateur + " harnais (NF EN 476)";

            return t;
        }

        /// <summary>
        /// Ce que l'accès signifie, en clair, pour la console — et non pour le plan, qui
        /// n'a pas la place. Null quand le verdict se suffit.
        /// </summary>
        public static string Explication(AccesRegard acces)
        {
            switch (acces)
            {
                case AccesRegard.Visitable:
                    return "DN/ID >= 1000 mm : regards visitables, acces personnel"
                         + " (NF EN 476, cite par F70-I S2.7.3 p.35).";
                case AccesRegard.Harnais:
                    return "800 <= DN/ID < 1000 mm : acces EXCEPTIONNEL avec harnais"
                         + " (NF EN 476, cite par F70-I S2.7.3 p.35). Ce n'est pas un"
                         + " regard visitable.";
                case AccesRegard.NonQualifie:
                    return "Sous 800 mm, les sources depouillees ne qualifient pas l'acces :"
                         + " le referentiel donne le seuil du harnais (800) et celui du"
                         + " visitable (1000), pas ce qui est en dessous. La dimension est"
                         + " cotee, l'acces n'est pas qualifie.";
                case AccesRegard.SansObjet:
                    return "Grille, caniveau, te de visite ou siphon : F70-I S6.2 traite les"
                         + " REGARDS de visite du reseau enterre, et le referentiel ne donne"
                         + " pas de bareme de dimension aux autres ouvrages. Dimension cotee"
                         + " sans verdict.";
                default:
                    return null;
            }
        }

        /// <summary>L'hypothèse du passage, dite une fois plutôt que supposée en silence.</summary>
        public const string HypotheseEnterre =
            "Qualification NF EN 476 appliquee aux ouvrages de repere R : F70-I S6.2 traite"
            + " les regards de visite du RESEAU ENTERRE, et les ouvrages de batiment de"
            + " l'extension ont leurs propres reperes (T pour un te de visite, SPH pour un"
            + " siphon). Un regard de batiment n'a pas de bareme de dimension dans les"
            + " sources.";

        /// <summary>Libellé court d'un accès, pour un relevé en console.</summary>
        public static string NomAcces(AccesRegard acces)
        {
            switch (acces)
            {
                case AccesRegard.Visitable: return "visitable";
                case AccesRegard.Harnais: return "acces avec harnais";
                case AccesRegard.NonQualifie: return "acces non qualifie par les sources";
                case AccesRegard.SansObjet: return "hors bareme (pas un regard de visite)";
                case AccesRegard.Inconnu: return "dimension inconnue";
                default: return null;
            }
        }

        // ═════════════════════════════════════════════════════════════════════════
        //  Qui coter
        // ═════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Les ouvrages à coter, dans l'ordre de lecture. La casse du repère est ignorée,
        /// comme dans tout le réseau — voir <see cref="CoteProfondeurRules.ACoter"/>, dont
        /// c'est exactement la même sélection.
        /// </summary>
        public static List<string> ACoter(IList<string> reperes,
                                          ICollection<string> dejaCotees,
                                          bool toutRefaire)
        {
            return CoteProfondeurRules.ACoter(reperes, dejaCotees, toutRefaire);
        }

        /// <summary>Combien d'ouvrages portaient déjà une cote, parmi ceux lus.</summary>
        public static int DejaCotees(IList<string> reperes, ICollection<string> dejaCotees)
        {
            return CoteProfondeurRules.DejaCotees(reperes, dejaCotees);
        }

        /// <summary>
        /// Le bilan en clair. Ne mentionne que ce qui est arrivé : un plan déjà coté ne
        /// doit pas produire une liste de zéros.
        /// </summary>
        public static string Bilan(BilanCoteRegard b)
        {
            if (b == null) return null;

            List<string> parts = new List<string>();
            if (b.Posees > 0) parts.Add(Compte(b.Posees, "cote posee", "cotes posees"));
            if (b.Retirees > 0)
                parts.Add(Compte(b.Retirees, "ancienne retiree", "anciennes retirees"));
            if (b.DejaCotees > 0) parts.Add(Compte(b.DejaCotees, "deja cotee", "deja cotees"));
            if (b.DepuisLeSymbole > 0)
                parts.Add(Compte(b.DepuisLeSymbole, "cotee d'apres le symbole",
                                 "cotees d'apres le symbole"));
            if (b.SansDimension > 0)
                parts.Add(Compte(b.SansDimension, "sans dimension lisible",
                                 "sans dimension lisible"));
            if (b.SansPosition > 0)
                parts.Add(Compte(b.SansPosition, "sans position", "sans position"));

            if (parts.Count == 0) return "Rien a coter : aucun ouvrage repere.";
            return string.Join(" " + Separateur + " ", parts.ToArray());
        }

        /// <summary>
        /// Ce que les ouvrages sans dimension veulent dire, quand il y en a. Null sinon.
        ///
        /// Un ouvrage sans étiquette ET dont le symbole ne porte pas sa taille — un
        /// `R01Carre` sans état de visibilité lisible, par exemple — n'a de dimension
        /// nulle part. C'est `REGARD` qui l'écrit, pas la cotation.
        /// </summary>
        public static string Explication(BilanCoteRegard b)
        {
            if (b == null || b.SansDimension == 0) return null;

            if (b.Posees == 0 && b.DejaCotees == 0)
            {
                return "Aucune dimension n'est lisible sur ce plan : ni dans les etiquettes"
                     + " txtRegard, ni sur les symboles. Les reposer avec REGARD / GRILLE"
                     + " leur donnera leur cote.";
            }
            return "Les ouvrages sans dimension sont laisses sans cote : une dimension ne"
                 + " s'invente pas.";
        }

        /// <summary>
        /// Ce que veut dire une cote tirée du symbole, quand il y en a. Null sinon.
        ///
        /// Ce n'est pas une anomalie : c'est une cote de second rang. L'étiquette porte la
        /// cote MESURÉE, le symbole une taille de catalogue — et le gabarit n'a que neuf
        /// tailles, dont ni 90x90 ni rien d'intermédiaire.
        /// </summary>
        public static string ReserveSymbole(BilanCoteRegard b)
        {
            if (b == null || b.DepuisLeSymbole == 0) return null;
            return "Cote lue sur le SYMBOLE faute d'etiquette : c'est une taille de"
                 + " catalogue, pas un releve. RegardRules.FormatCote le dit -- le symbole"
                 + " est un symbole, l'etiquette est la donnee. Le gabarit n'offre que neuf"
                 + " tailles (20 a 120 cm, sans 90).";
        }

        /// <summary>Le séparateur des cotes du plan : le point médian du gabarit.</summary>
        private const string Separateur = "·";

        private const double Eps = 1e-9;

        private static string Nombre(double coteCm)
        {
            double a = Math.Abs(coteCm);
            return Math.Abs(a - Math.Round(a)) < 0.05
                ? ((long)Math.Round(a)).ToString(CultureInfo.InvariantCulture)
                : a.ToString("0.#", CultureInfo.InvariantCulture);
        }

        private static string Compte(int n, string singulier, string pluriel)
        {
            return n.ToString(CultureInfo.InvariantCulture) + " " + (n > 1 ? pluriel : singulier);
        }
    }
}
