using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// Règles PURES de la commande REGARD — aucune dépendance à l'API AutoCAD, donc
    /// relisibles et vérifiables sans ouvrir le logiciel. Même partage des rôles que
    /// <see cref="ColonneRules"/> : ici on décide, <see cref="RegardCommands"/> dialogue
    /// et dessine.
    /// </summary>
    public static class RegardRules
    {
        /// <summary>
        /// Nom d'un bloc carré du gabarit : « Regard 60x60 », « Grille 40x40 », cote en cm.
        /// L'espace après le préfixe et le « x » minuscule sont ceux du gabarit ; la
        /// lecture (<see cref="TailleDepuisNomBloc"/>) est, elle, tolérante.
        /// </summary>
        public static string NomBloc(int tailleCm, string prefixeBloc = "Regard")
        {
            string n = tailleCm.ToString(CultureInfo.InvariantCulture);
            return prefixeBloc + " " + n + "x" + n;
        }

        /// <summary>
        /// Cote (cm) lue dans un nom de bloc CARRÉ (« Regard 60x60 », « Grille 40x40 »), ou
        /// null si le nom n'en est pas un. Tolère les variantes d'écriture (« Regard60X60 »,
        /// espaces multiples) — on ne sait pas d'ici comment le gabarit est exactement
        /// orthographié. Un rectangle (« Regard 60x40 ») est ignoré : les blocs du gabarit
        /// sont carrés.
        /// </summary>
        public static int? TailleDepuisNomBloc(string nomBloc, string prefixeBloc = "Regard")
        {
            if (string.IsNullOrWhiteSpace(nomBloc)) return null;
            Match m = Regex.Match(nomBloc.Trim(),
                "^" + Regex.Escape(prefixeBloc) + @"\s*(\d+)\s*[xX]\s*(\d+)$",
                RegexOptions.IgnoreCase);
            if (!m.Success) return null;

            int a = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            int b = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
            return a == b ? (int?)a : null;
        }

        /// <summary>
        /// Taille de bloc à poser pour une cote demandée : la plus petite taille
        /// DISPONIBLE supérieure ou égale à la cote (un regard ne rétrécit pas). Au-delà
        /// de la plus grande taille du gabarit, on plafonne — <see cref="EstPlafonne"/>
        /// permet de le dire à l'utilisateur, comme COLONNE le fait au-delà de Ø 150.
        /// Retourne null si aucune taille n'est disponible.
        /// </summary>
        public static int? TailleRegard(double coteCm, IEnumerable<int> taillesDisponibles)
        {
            if (taillesDisponibles == null) return null;

            int? plusPetiteSuffisante = null;
            int? plusGrande = null;
            foreach (int t in taillesDisponibles)
            {
                if (t <= 0) continue;
                if (plusGrande == null || t > plusGrande.Value) plusGrande = t;
                if (t >= coteCm && (plusPetiteSuffisante == null || t < plusPetiteSuffisante.Value))
                {
                    plusPetiteSuffisante = t;
                }
            }
            return plusPetiteSuffisante ?? plusGrande;
        }

        /// <summary>
        /// Vrai si la cote demandée dépasse la plus grande taille disponible : le symbole
        /// est alors plafonné, et la commande doit le signaler plutôt que de le taire.
        /// </summary>
        public static bool EstPlafonne(double coteCm, IEnumerable<int> taillesDisponibles)
        {
            int? choisie = TailleRegard(coteCm, taillesDisponibles);
            return choisie.HasValue && coteCm > choisie.Value;
        }

        /// <summary>
        /// Repère suivant à proposer, d'après ceux déjà posés dans le dessin.
        /// « R01, R02 » → « R03 » · « R1, R9 » → « R10 » · rien → « R01 ».
        /// La largeur de padding retenue est la plus fréquente parmi les repères lus, et
        /// jamais inférieure au nombre de chiffres nécessaires : une numérotation en R01
        /// reste en R01, une numérotation en R1 reste en R1, et R9 passe bien à R10.
        /// </summary>
        public static string RepereSuivant(IEnumerable<string> reperesExistants, string prefixe = "R")
        {
            string p = string.IsNullOrEmpty(prefixe) ? "R" : prefixe;
            // Le repère est cherché EN DÉBUT de ligne, pas sur la ligne entière : le gabarit
            // écrit aussi bien « R1 » seul (étiquette 3 lignes) que « R13 - 30x30 Fe : 0.65 »
            // (étiquette 1 ligne, cf. format_plan_arod.md). Les deux formes doivent compter.
            Regex re = new Regex("^" + Regex.Escape(p) + @"\s*(\d+)(?!\d)", RegexOptions.IgnoreCase);

            int max = 0;
            bool trouve = false;
            Dictionary<int, int> largeurs = new Dictionary<int, int>();

            if (reperesExistants != null)
            {
                foreach (string brut in reperesExistants)
                {
                    if (string.IsNullOrWhiteSpace(brut)) continue;
                    // Une étiquette réelle est multi-ligne et truffée de codes MTEXT
                    // (« \pxql;R1\P\pq*;120x120\P\pql;Fe : 0.85 ») : comparer la chaîne
                    // entière à « R\d+ » ne trouverait JAMAIS rien, et la numérotation
                    // resterait bloquée sur R01 sur tout plan existant.
                    Match m = re.Match(PremiereLigneNue(brut));
                    if (!m.Success) continue;

                    string chiffres = m.Groups[1].Value;
                    int n;
                    if (!int.TryParse(chiffres, NumberStyles.None, CultureInfo.InvariantCulture, out n)) continue;

                    trouve = true;
                    if (n > max) max = n;

                    int largeur = chiffres.Length;
                    largeurs[largeur] = largeurs.ContainsKey(largeur) ? largeurs[largeur] + 1 : 1;
                }
            }

            int suivant = max + 1;
            int padding = trouve ? LargeurDominante(largeurs) : 2;
            string num = suivant.ToString(CultureInfo.InvariantCulture);
            if (num.Length < padding) num = num.PadLeft(padding, '0');
            return p + num;
        }

        /// <summary>
        /// Première ligne d'un contenu MTEXT, débarrassée du formatage : les sauts « \P »
        /// et les retours réels coupent, les codes inline (« \pxql; », « \H0.7x; »,
        /// « \C3; »…) et les accolades de groupe sont retirés.
        /// « \pxql;R1\P\pq*;120x120\P\pql;Fe : 0.85 » → « R1 ».
        /// </summary>
        public static string PremiereLigneNue(string contenuMText)
        {
            if (string.IsNullOrEmpty(contenuMText)) return string.Empty;

            string t = contenuMText.Replace("\\P", "\n").Replace("\r", "\n");
            int coupe = t.IndexOf('\n');
            if (coupe >= 0) t = t.Substring(0, coupe);

            t = Regex.Replace(t, @"\\[A-Za-z][^;\\]*;", string.Empty);  // \pxql;  \H0.7x;  \C3;
            t = t.Replace("{", string.Empty).Replace("}", string.Empty);
            return t.Trim();
        }

        /// <summary>Largeur de padding la plus fréquente ; à égalité, la plus grande.</summary>
        private static int LargeurDominante(Dictionary<int, int> largeurs)
        {
            int meilleure = 2, compte = -1;
            foreach (KeyValuePair<int, int> kv in largeurs)
            {
                if (kv.Value > compte || (kv.Value == compte && kv.Key > meilleure))
                {
                    meilleure = kv.Key;
                    compte = kv.Value;
                }
            }
            return meilleure;
        }

        /// <summary>
        /// Orthographes plausibles de l'état de visibilité pour une taille donnée, dans
        /// l'ordre à essayer. Le gabarit relevé nomme ses états par le seul côté en cm
        /// (« 50 ») ; les deux autres formes sont là au cas où un gabarit plus ancien
        /// nommerait autrement — on essaie, on ne suppose pas.
        /// </summary>
        public static string[] EtatsVisibiliteCandidats(int tailleCm)
        {
            string n = tailleCm.ToString(CultureInfo.InvariantCulture);
            return new[] { n, n + "x" + n, "Regard " + n + "x" + n };
        }

        /// <summary>
        /// Valeurs des trois attributs du bloc d'étiquette `txtRegard` :
        /// `NOM` = repère · `DIMENSIONREGARD` = « 60x60 » · `FILEAUREGARD` = « Fe : 0.85 »,
        /// ou « - » quand le fil d'eau n'est pas connu — c'est ce que porte le gabarit.
        /// </summary>
        public static Dictionary<string, string> ValeursEtiquette(
            string repere, double coteCm, string filEau,
            string tagNom, string tagDimension, string tagFilEau, string filEauInconnu)
        {
            return ValeursEtiquette(repere, FormatCote(coteCm), filEau,
                                    tagNom, tagDimension, tagFilEau, filEauInconnu);
        }

        /// <summary>
        /// Même chose avec une dimension DÉJÀ formatée — un caniveau n'a pas de cote NxN,
        /// et le gabarit laisse alors `DIMENSIONREGARD` vide (c'est sa valeur par défaut,
        /// et celle de l'instance relevée dans le DXF).
        /// </summary>
        public static Dictionary<string, string> ValeursEtiquette(
            string repere, string dimension, string filEau,
            string tagNom, string tagDimension, string tagFilEau, string filEauInconnu)
        {
            string fe = FormatFilEau(filEau);
            return new Dictionary<string, string>
            {
                { tagNom, (repere ?? string.Empty).Trim() },
                { tagDimension, dimension ?? string.Empty },
                { tagFilEau, fe ?? filEauInconnu }
            };
        }

        /// <summary>
        /// Étiquette MTEXT d'un ouvrage sans cote (caniveau) : repère, puis fil d'eau s'il
        /// est connu. Repli quand le bloc d'étiquette du gabarit n'est pas dans le dessin.
        /// </summary>
        public static string EtiquetteSansCote(string repere, string filEau)
        {
            string r = (repere ?? string.Empty).Trim();
            string fe = FormatFilEau(filEau);
            return fe == null ? r : r + SautLigne + fe;
        }

        /// <summary>Saut de paragraphe MTEXT.</summary>
        private const string SautLigne = "\\P";

        /// <summary>
        /// Cote formatée pour l'étiquette : « 60x60 ». Entier quand elle l'est, sinon au
        /// dixième. C'est la cote MESURÉE qui est écrite, pas la taille du bloc : le
        /// symbole est un symbole, l'étiquette est la donnée (même principe que COLONNE,
        /// où un Ø 200 prend le bloc 150 mais s'écrit « FØ200 »).
        /// </summary>
        public static string FormatCote(double coteCm)
        {
            double a = Math.Round(coteCm, 1, MidpointRounding.AwayFromZero);
            string n = Math.Abs(a - Math.Round(a)) < 1e-9
                ? ((long)Math.Round(a)).ToString(CultureInfo.InvariantCulture)
                : a.ToString("0.#", CultureInfo.InvariantCulture);
            return n + "x" + n;
        }

        /// <summary>
        /// Fil d'eau formaté « Fe : 0.85 » (2 décimales, point décimal), ou null si rien
        /// n'a été saisi. La virgule saisie au clavier est acceptée et convertie : le
        /// parseur de relecture `profondeurs.py` lit les deux, le gabarit écrit un point.
        /// </summary>
        public static string FormatFilEau(string saisie)
        {
            string t = (saisie ?? string.Empty).Trim().Replace(',', '.');
            if (t.Length == 0) return null;
            double v;
            if (!double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out v)) return null;
            return "Fe : " + v.ToString("0.00", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Contenu MTEXT de l'étiquette d'un regard, sur le modèle du gabarit réel
        /// (`_trame-arod-extrait.dxf`) : « R1\P120x120\PFe : 0.85 » — repère, dimensions,
        /// fil d'eau, une ligne chacun. Sans fil d'eau, deux lignes seulement.
        /// C'est la forme que relit `skills/arod-plan-lecture/scripts/profondeurs.py`
        /// (`R&lt;n&gt; &lt;NxN&gt; Fe : &lt;prof&gt;`) : écrire le repère seul rendrait le plan muet
        /// pour la chaîne de relecture.
        /// </summary>
        public static string Etiquette(string repere, double coteCm, string filEau)
        {
            return Etiquette(repere, FormatCote(coteCm), filEau);
        }

        /// <summary>
        /// Même étiquette avec une dimension DÉJÀ formatée — « 60x40 » pour un regard
        /// rectangulaire, que <see cref="FormatCote(double)"/> ne sait pas écrire puisqu'il
        /// n'a qu'une cote. L'assemblage des trois lignes reste ici, en un seul endroit :
        /// deux façons d'écrire une étiquette de regard finiraient par différer d'un
        /// saut de ligne, et la chaîne de relecture lit ce format.
        /// </summary>
        public static string Etiquette(string repere, string dimension, string filEau)
        {
            string r = (repere ?? string.Empty).Trim();
            string texte = r + SautLigne + (dimension ?? string.Empty);
            string fe = FormatFilEau(filEau);
            return fe == null ? texte : texte + SautLigne + fe;
        }
    }
}
