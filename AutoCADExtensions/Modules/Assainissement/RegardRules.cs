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
        /// Nom d'un bloc de regard carré du gabarit : « Regard 60x60 », cote en cm.
        /// L'espace après « Regard » et le « x » minuscule sont ceux du gabarit ; la
        /// lecture (<see cref="TailleDepuisNomBloc"/>) est, elle, tolérante.
        /// </summary>
        public static string NomBloc(int tailleCm)
        {
            string n = tailleCm.ToString(CultureInfo.InvariantCulture);
            return "Regard " + n + "x" + n;
        }

        /// <summary>
        /// Cote (cm) lue dans un nom de bloc de regard CARRÉ, ou null si le nom n'en est
        /// pas un. Tolère les variantes d'écriture (« Regard60X60 », espaces multiples) —
        /// on ne sait pas d'ici comment le gabarit est exactement orthographié.
        /// Un rectangle (« Regard 60x40 ») est ignoré : les blocs du gabarit sont carrés.
        /// </summary>
        public static int? TailleDepuisNomBloc(string nomBloc)
        {
            if (string.IsNullOrWhiteSpace(nomBloc)) return null;
            Match m = Regex.Match(nomBloc.Trim(),
                @"^Regard\s*(\d+)\s*[xX]\s*(\d+)$", RegexOptions.IgnoreCase);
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
            Regex re = new Regex("^" + Regex.Escape(p) + @"\s*(\d+)$", RegexOptions.IgnoreCase);

            int max = 0;
            bool trouve = false;
            Dictionary<int, int> largeurs = new Dictionary<int, int>();

            if (reperesExistants != null)
            {
                foreach (string brut in reperesExistants)
                {
                    if (string.IsNullOrWhiteSpace(brut)) continue;
                    Match m = re.Match(brut.Trim());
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

        /// <summary>Contenu MTEXT de l'étiquette d'un regard : le repère seul.</summary>
        public static string Etiquette(string repere)
        {
            return (repere ?? string.Empty).Trim();
        }
    }
}
