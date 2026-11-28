using System;
using System.Collections.Generic;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Ce que le Tableau 11 et le décret permettent de dire d'une tranchée.</summary>
    public enum VerdictTranchee
    {
        /// <summary>Canalisation en élévation : pas de tranchée.</summary>
        SansObjet,
        /// <summary>Diamètre ou profondeur inconnus : rien à calculer.</summary>
        Indeterminee,
        /// <summary>
        /// Le Tableau 11 ne couvre pas ce couple diamètre / profondeur.
        ///
        /// **Inatteignable par construction** : les cases vides du tableau sont exactement
        /// là où le décret n'exige pas de blindage, donc la colonne « fond non blindé »
        /// s'applique et elle est pleine. Gardé comme garde-fou si la source changeait ;
        /// voir la documentation de <see cref="TrancheeRules"/>.
        /// </summary>
        HorsTableau,
        /// <summary>Tranchée sans blindage obligatoire.</summary>
        NonBlinde,
        /// <summary>Blindage obligatoire : décret du 8/1/1965 art. 66.</summary>
        BlindageObligatoire
    }

    /// <summary>Ce qu'un passage de contrôle de tranchée a trouvé et fait.</summary>
    public sealed class BilanTranchee
    {
        /// <summary>Annotations posées sur le plan.</summary>
        public int Posees;
        /// <summary>Canalisations qui en portaient déjà une, et qu'on a laissées.</summary>
        public int DejaSignalees;
        /// <summary>Anciennes annotations retirées avant d'en reposer une.</summary>
        public int Retirees;
        /// <summary>Tranchées dont la largeur est relevée.</summary>
        public int Relevees;
        /// <summary>Tranchées où le blindage est obligatoire.</summary>
        public int Blindages;
        /// <summary>Couples diamètre / profondeur hors du Tableau 11.</summary>
        public int HorsTableau;
        /// <summary>Canalisations en élévation.</summary>
        public int SansObjet;
        /// <summary>Largeurs non calculables.</summary>
        public int Indeterminees;
        /// <summary>Canalisations examinées.</summary>
        public int Examinees;
    }

    /// <summary>
    /// La largeur de tranchée — **Tableau 11 du fascicule 70-I, p. 127**, reproduit depuis
    /// `regles_conception.md` §4.
    ///
    /// Largeur minimale **entre blindages**, en fonction du diamètre EXTÉRIEUR du fût et de
    /// la **profondeur de tranchée**. Les valeurs sont des **surlargeurs en millimètres** à
    /// ajouter au Dext :
    ///
    /// | Dext (mm) | &lt; 1,30 m | 1,3 à &lt; 2,5 m | 2,5 à &lt; 4 m | ≥ 4 m | Fond non blindé |
    /// |---|---|---|---|---|---|
    /// | ≤ 225 | +500 | +700 | +1000 | +1000 | +500 |
    /// | &gt; 225 à 350 | +600 | +700 | +1000 | +1200 | +600 |
    /// | &gt; 350 à 600 | +800 | +800 | +1100 | +1300 | +800 |
    /// | &gt; 600 à 1200 | **—** | +900 | +1100 | +1300 | +900 |
    /// | &gt; 1200 | **—** | +1000 | +1100 | +1400 | +1000 |
    ///
    /// Ces largeurs vont **au-delà** des minima de NF EN 1610 : elles permettent l'accès du
    /// personnel et le compactage (F70-I §6.7.4 p. 126).
    ///
    /// **Les deux cases vides ne sont pas remplies.** Un Dext de plus de 600 dans une
    /// tranchée de moins de 1,30 m n'est pas couvert par le Tableau 11. Le passage le
    /// **dit** au lieu d'extrapoler la ligne du dessus.
    ///
    /// **Et le banc a révélé mieux que cela.** Les deux cases vides sont **exactement là
    /// où le décret n'exige pas de blindage** : elles tiennent dans la colonne des
    /// profondeurs inférieures à 1,30 m, et le décret ne mord qu'au-delà de 1,30 m. Une
    /// tranchée peu profonde prend donc la colonne « fond non blindé », qui a bien une
    /// valeur pour ces diamètres — et la case vide n'est **jamais consultée**.
    ///
    /// Autrement dit : **le Tableau 11 est complet pour tous les cas qui peuvent se
    /// présenter**, et <see cref="VerdictTranchee.HorsTableau"/> est inatteignable par
    /// construction. Un balayage du banc le prouve sur quinze diamètres et soixante
    /// profondeurs. Le verdict reste comme garde-fou : si la source changeait, il
    /// parlerait. Une branche morte qu'on sait morte et qu'on dit morte vaut mieux qu'une
    /// branche absente dont on découvrirait le besoin.
    ///
    /// **Et le repère de pré-métré n'est PAS utilisé.** Le même §4 en donne un —
    /// « largeur ≈ Dext + 0,30 à 0,60 m pour les petits diamètres en tranchée peu
    /// profonde » — en le faisant suivre de « **à recaler impérativement sur le Tableau 11
    /// ci-dessus** ». Le référentiel se méfie lui-même de son ordre de grandeur : il n'a
    /// pas sa place dans un calcul.
    ///
    /// **Le blindage, et le décret.** F70 simplifié p. 35 et le **décret du 8 janvier 1965
    /// art. 66** : blindage obligatoire si la tranchée à parois verticales dépasse
    /// **1,30 m** de profondeur **et** que sa largeur est inférieure aux **deux tiers** de
    /// cette profondeur. Les deux conditions, pas l'une ou l'autre.
    ///
    /// C'est ce test qui choisit la colonne, et sans circularité : on l'évalue sur la
    /// largeur **non blindée**, la plus faible, donc celle qui déclenche la règle. S'il
    /// déclenche, la colonne de la tranche de profondeur s'applique ; sinon, celle du fond
    /// non blindé.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class TrancheeRules
    {
        /// <summary>
        /// Profondeur au-delà de laquelle le décret peut imposer le blindage : **1,30 m**.
        /// F70 simplifié p. 35 ; décret du 8/1/1965 art. 66.
        /// </summary>
        public const double ProfondeurBlindageM = 1.30;

        /// <summary>
        /// La seconde condition du décret : largeur inférieure aux **deux tiers** de la
        /// profondeur. Même source.
        /// </summary>
        public const double FractionBlindage = 2.0 / 3.0;

        /// <summary>
        /// Espace de travail minimal entre deux tuyaux d'une même tranchée :
        /// **0,40 m** jusqu'à Dext 600, **0,50 m** au-delà. F70-I p. 128, NF P 98-332.
        /// </summary>
        public static double EspaceTravailM(double dextMm)
        {
            return dextMm > 600 ? 0.50 : 0.40;
        }

        /// <summary>
        /// Surlargeur de fouille d'un ouvrage : **0,50 m de part et d'autre** de sa
        /// dimension extérieure. F70 simplifié p. 38.
        /// </summary>
        public const double SurlargeurOuvrageM = 0.50;

        /// <summary>
        /// Largeur de fouille d'un ouvrage, depuis sa dimension en CENTIMÈTRES : la
        /// dimension plus 0,50 m de chaque côté. NaN si la dimension est inconnue.
        ///
        /// La dimension passée est celle que `RegardCoteRules` lit sur l'étiquette ou le
        /// symbole, donc une dimension INTÉRIEURE : la largeur de fouille en découle sans
        /// l'épaisseur des parois de l'ouvrage, que le référentiel ne donne pas. C'est donc
        /// un minorant, comme la fouille du lit de pose.
        /// </summary>
        public static double FouilleOuvrageM(double coteCm)
        {
            if (double.IsNaN(coteCm) || double.IsInfinity(coteCm) || coteCm <= 0)
                return double.NaN;
            return coteCm / 100.0 + 2.0 * SurlargeurOuvrageM;
        }

        /// <summary>
        /// La surlargeur du Tableau 11, en millimètres, ou NaN quand la case est vide.
        ///
        /// <paramref name="blinde"/> faux retient la colonne « fond non blindé », qui ne
        /// dépend pas de la profondeur.
        /// </summary>
        public static double SurlargeurMm(double dextMm, double profondeurM, bool blinde)
        {
            if (double.IsNaN(dextMm) || double.IsInfinity(dextMm) || dextMm <= 0)
                return double.NaN;

            int ligne = LigneTableau(dextMm);
            if (ligne < 0) return double.NaN;

            if (!blinde) return NonBlinde[ligne];

            if (double.IsNaN(profondeurM) || double.IsInfinity(profondeurM)
                || profondeurM <= 0) return double.NaN;

            int colonne = Colonne(profondeurM);
            double v = Blindees[ligne][colonne];
            return v <= 0 ? double.NaN : v;
        }

        /// <summary>
        /// La largeur de tranchée, en MÈTRES : le diamètre extérieur plus la surlargeur du
        /// Tableau 11. NaN quand la case est vide ou les données manquent.
        /// </summary>
        public static double LargeurM(double dextMm, double profondeurM, bool blinde)
        {
            double sur = SurlargeurMm(dextMm, profondeurM, blinde);
            if (double.IsNaN(sur)) return double.NaN;
            return (dextMm + sur) / 1000.0;
        }

        /// <summary>
        /// Le décret du 8/1/1965 art. 66 : blindage obligatoire si la profondeur dépasse
        /// 1,30 m **et** que la largeur est inférieure aux deux tiers de la profondeur.
        ///
        /// Les **deux** conditions. Une tranchée de 3 m de profondeur et 2,20 m de large
        /// n'est pas visée, parce que 2,20 dépasse les deux tiers de 3.
        /// </summary>
        public static bool BlindageObligatoire(double largeurM, double profondeurM)
        {
            if (double.IsNaN(largeurM) || double.IsInfinity(largeurM)) return false;
            if (double.IsNaN(profondeurM) || double.IsInfinity(profondeurM)) return false;
            if (profondeurM <= ProfondeurBlindageM + Eps) return false;
            return largeurM < FractionBlindage * profondeurM - Eps;
        }

        /// <summary>
        /// Le verdict, et la largeur retenue.
        ///
        /// Le test du décret est évalué sur la largeur **non blindée** — la plus faible,
        /// donc celle qui déclenche la règle. S'il déclenche, la largeur retenue est celle
        /// de la tranche de profondeur ; sinon, celle du fond non blindé.
        /// </summary>
        public static VerdictTranchee Juger(double dextMm, double profondeurM, bool enterree,
                                             out double largeurM)
        {
            largeurM = double.NaN;
            if (!enterree) return VerdictTranchee.SansObjet;

            if (double.IsNaN(dextMm) || dextMm <= 0
                || double.IsNaN(profondeurM) || profondeurM <= 0)
                return VerdictTranchee.Indeterminee;

            double nonBlinde = LargeurM(dextMm, profondeurM, false);
            if (double.IsNaN(nonBlinde)) return VerdictTranchee.HorsTableau;

            if (!BlindageObligatoire(nonBlinde, profondeurM))
            {
                largeurM = nonBlinde;
                return VerdictTranchee.NonBlinde;
            }

            double blinde = LargeurM(dextMm, profondeurM, true);
            if (double.IsNaN(blinde)) return VerdictTranchee.HorsTableau;
            largeurM = blinde;
            return VerdictTranchee.BlindageObligatoire;
        }

        /// <summary>
        /// Le texte à poser sur le plan, ou **null** quand il n'y a rien à y poser.
        ///
        /// Seules deux situations sont dessinées : le **blindage obligatoire**, qui change
        /// la méthode de chantier et le prix, et le **hors tableau**, qui dit qu'aucune
        /// largeur n'est fondée. Une largeur ordinaire est une quantité de métré : elle va
        /// en console, comme la longueur de grillage.
        /// </summary>
        public static string Texte(string repere, double largeurM, double profondeurM,
                                   VerdictTranchee verdict, bool majorant)
        {
            string r = (repere ?? string.Empty).Trim();
            string tete = r.Length == 0 ? "" : r + " " + Separateur + " ";

            if (verdict == VerdictTranchee.BlindageObligatoire)
            {
                return tete + "BLINDAGE OBLIGATOIRE · tranchee "
                     + Nombre(profondeurM) + " m x " + Nombre(largeurM) + " m"
                     + (majorant ? " (majorant)" : "")
                     + " · decret du 8/1/1965 art. 66";
            }
            if (verdict == VerdictTranchee.HorsTableau)
            {
                return tete + "largeur de tranchee hors Tableau 11 (F70-I p.127)";
            }
            return null;
        }

        /// <summary>
        /// Une ligne de relevé, pour la console. Rend null quand il n'y a rien à relever.
        /// </summary>
        public static string Ligne(string repere, double largeurM, double profondeurM,
                                   VerdictTranchee verdict, bool majorant)
        {
            if (verdict == VerdictTranchee.SansObjet
                || verdict == VerdictTranchee.Indeterminee) return null;

            string r = (repere ?? string.Empty).Trim();
            string tete = r.Length == 0 ? "" : r + " " + Separateur + " ";

            if (verdict == VerdictTranchee.HorsTableau)
                return tete + "hors Tableau 11";

            return tete + "largeur " + Nombre(largeurM) + " m pour "
                 + Nombre(profondeurM) + " m de profondeur"
                 + (majorant ? " (majorant)" : "")
                 + (verdict == VerdictTranchee.BlindageObligatoire
                    ? " · blindage obligatoire" : "");
        }

        /// <summary>Ce que le verdict signifie, en clair. Null quand il se suffit.</summary>
        public static string Explication(VerdictTranchee verdict)
        {
            switch (verdict)
            {
                case VerdictTranchee.BlindageObligatoire:
                    return "Decret du 8/1/1965 art. 66 (F70 simpl. p.35) : blindage"
                         + " obligatoire quand la tranchee a parois verticales depasse "
                         + Seuil(ProfondeurBlindageM) + " m de profondeur ET que sa largeur"
                         + " est inferieure aux DEUX TIERS de cette profondeur. Les deux"
                         + " conditions, pas l'une ou l'autre. La largeur retenue est alors"
                         + " celle de la tranche de profondeur du Tableau 11, qui est"
                         + " la largeur minimale ENTRE BLINDAGES.";
                case VerdictTranchee.HorsTableau:
                    return "Le Tableau 11 ne couvre pas ce couple diametre / profondeur :"
                         + " un Dext de plus de 600 dans une tranchee de moins de "
                         + Seuil(ProfondeurBlindageM) + " m n'y figure pas. La case est"
                         + " vide dans la source, et elle n'est pas remplie ici --"
                         + " extrapoler la ligne du dessus serait inventer. C'est d'ailleurs"
                         + " une configuration que la couverture minimale rend presque"
                         + " impossible : verifier la profondeur et le diametre.";
                case VerdictTranchee.Indeterminee:
                    return "Diametre ou profondeur inconnus : la largeur ne se calcule pas."
                         + " FILEAU cale les profondeurs, CANALMODIF enregistre les"
                         + " diametres.";
                case VerdictTranchee.SansObjet:
                    return "Canalisation en elevation : il n'y a pas de tranchee.";
                default:
                    return null;
            }
        }

        /// <summary>
        /// Ce que ce passage ne fait pas, dit plutôt que laissé croire.
        /// </summary>
        public const string HorsControle =
            "La POSE MULTIPLE n'est pas detectee : F70-I p.128 donne pourtant sa regle"
            + " (espace de travail mini 0,40 m jusqu'a Dext 600, 0,50 m au-dela ; largeur"
            + " au fond = L1/2 + Dext1 + D + Dext2 + L2/2), mais reconnaitre que deux"
            + " canalisations partagent une tranchee demande de decider a partir de quelle"
            + " distance elles la partagent -- et cela, aucune source ne le dit. Les"
            + " largeurs relevees ici sont donc celles d'une tranchee a UN tuyau.";

        /// <summary>
        /// Pourquoi le repère de pré-métré du référentiel n'est pas utilisé — le
        /// référentiel s'en méfie lui-même.
        /// </summary>
        public const string PourquoiPasLeRepere =
            "Le meme S4 donne un repere de pre-metre -- largeur ~ Dext + 0,30 a 0,60 m pour"
            + " les petits diametres en tranchee peu profonde -- en le faisant suivre de"
            + " « A RECALER IMPERATIVEMENT SUR LE TABLEAU 11 ». Le referentiel se mefie de"
            + " son propre ordre de grandeur : il n'a pas sa place dans un calcul, et seul"
            + " le Tableau 11 est utilise ici.";

        /// <summary>Libellé court d'un verdict, pour un relevé en console.</summary>
        public static string NomVerdict(VerdictTranchee verdict)
        {
            switch (verdict)
            {
                case VerdictTranchee.NonBlinde: return "tranchee sans blindage obligatoire";
                case VerdictTranchee.BlindageObligatoire: return "BLINDAGE OBLIGATOIRE";
                case VerdictTranchee.HorsTableau: return "hors Tableau 11";
                case VerdictTranchee.Indeterminee: return "largeur incalculable";
                case VerdictTranchee.SansObjet: return "en elevation (sans objet)";
                default: return null;
            }
        }

        /// <summary>Le bilan en clair. Ne mentionne que ce qui est arrivé.</summary>
        public static string Bilan(BilanTranchee b)
        {
            if (b == null) return null;

            List<string> parts = new List<string>();
            if (b.Posees > 0) parts.Add(Compte(b.Posees, "signalee", "signalees"));
            if (b.Retirees > 0)
                parts.Add(Compte(b.Retirees, "ancienne retiree", "anciennes retirees"));
            if (b.DejaSignalees > 0)
                parts.Add(Compte(b.DejaSignalees, "deja signalee", "deja signalees"));
            if (b.Relevees > 0)
                parts.Add(Compte(b.Relevees, "largeur relevee", "largeurs relevees"));
            if (b.Blindages > 0)
                parts.Add(Compte(b.Blindages, "blindage obligatoire", "blindages obligatoires"));
            if (b.HorsTableau > 0)
                parts.Add(Compte(b.HorsTableau, "hors tableau", "hors tableau"));
            if (b.Indeterminees > 0)
                parts.Add(Compte(b.Indeterminees, "incalculable", "incalculables"));
            if (b.SansObjet > 0)
                parts.Add(Compte(b.SansObjet, "en elevation", "en elevation"));

            if (parts.Count == 0)
            {
                return b.Examinees == 0
                    ? "Rien a relever : aucune canalisation du reseau."
                    : "Rien a signaler.";
            }
            return string.Join(" " + Separateur + " ", parts.ToArray());
        }

        /// <summary>
        /// Pourquoi rien n'a été relevé, quand c'est le cas. Null sinon.
        /// </summary>
        public static string Explication(int relevees, int examinees, int enterrees)
        {
            if (relevees > 0) return null;
            if (examinees == 0)
            {
                return "Aucune canalisation raccordee a deux ouvrages : la largeur se"
                     + " calcule depuis la profondeur de tranchee, donc depuis le reseau."
                     + " Verifier le raccordement des traces.";
            }
            if (enterrees == 0)
            {
                return "Toutes les canalisations de ce plan sont en elevation : il n'y a"
                     + " pas de tranchee.";
            }
            return "Aucune profondeur de tranchee calculable : FILEAU cale les profondeurs"
                 + " depuis les pentes et la couverture du regard de tete.";
        }

        // ═════════════════════════════════════════════════════════════════════════
        //  Le Tableau 11, tel qu'il est
        // ═════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Les surlargeurs entre blindages, en mm : une ligne par tranche de Dext, quatre
        /// colonnes de profondeur. **Zéro marque une case vide** de la source — et
        /// <see cref="SurlargeurMm"/> la rend en NaN, jamais en 0.
        /// </summary>
        private static readonly double[][] Blindees =
        {
            new double[] { 500, 700, 1000, 1000 },   // Dext <= 225
            new double[] { 600, 700, 1000, 1200 },   // 225 < Dext <= 350
            new double[] { 800, 800, 1100, 1300 },   // 350 < Dext <= 600
            new double[] {   0, 900, 1100, 1300 },   // 600 < Dext <= 1200
            new double[] {   0, 1000, 1100, 1400 }   // Dext > 1200
        };

        /// <summary>La colonne « fond non blindé », qui ne dépend pas de la profondeur.</summary>
        private static readonly double[] NonBlinde = { 500, 600, 800, 900, 1000 };

        /// <summary>
        /// La ligne du tableau pour un Dext, ou −1. Les bornes sont celles de la source :
        /// `≤ 225`, `> 225 à 350`, `> 350 à 600`, `> 600 à 1200`, `> 1200`.
        /// </summary>
        private static int LigneTableau(double dextMm)
        {
            if (dextMm <= 0) return -1;
            if (dextMm <= 225 + Eps) return 0;
            if (dextMm <= 350 + Eps) return 1;
            if (dextMm <= 600 + Eps) return 2;
            if (dextMm <= 1200 + Eps) return 3;
            return 4;
        }

        /// <summary>
        /// La colonne de profondeur : `&lt; 1,30`, `1,3 à &lt; 2,5`, `2,5 à &lt; 4`, `≥ 4`.
        /// Les bornes basses sont incluses, comme la source les écrit.
        /// </summary>
        private static int Colonne(double profondeurM)
        {
            if (profondeurM < 1.30 - Eps) return 0;
            if (profondeurM < 2.50 - Eps) return 1;
            if (profondeurM < 4.00 - Eps) return 2;
            return 3;
        }

        /// <summary>Le séparateur des cotes du plan : le point médian du gabarit.</summary>
        private const string Separateur = "·";

        private const double Eps = 1e-9;

        private static string Nombre(double metres)
        {
            double a = Math.Round(metres, 2);
            if (a == 0.0) a = 0.0;
            return a.ToString("0.00", CultureInfo.InvariantCulture);
        }

        private static string Seuil(double metres)
        {
            return metres.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private static string Compte(int n, string singulier, string pluriel)
        {
            return n.ToString(CultureInfo.InvariantCulture) + " " + (n > 1 ? pluriel : singulier);
        }
    }
}
