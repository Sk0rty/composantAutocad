using System;
using System.Collections.Generic;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Ce que le plan permet de dire de la zone d'enrobage d'une canalisation.</summary>
    public enum VerdictEnrobage
    {
        /// <summary>Canalisation en élévation : pas de zone d'enrobage.</summary>
        SansObjet,
        /// <summary>Diamètre ou profondeur inconnus : rien à calculer.</summary>
        Indeterminee,
        /// <summary>La couverture ne laisse pas ses 0,15 m au remblai initial.</summary>
        RemblaiInsuffisant,
        /// <summary>La zone d'enrobage est calculée.</summary>
        Calcule
    }

    /// <summary>Ce qu'un passage de relevé d'enrobage a trouvé et fait.</summary>
    public sealed class BilanEnrobage
    {
        /// <summary>Canalisations dont la zone d'enrobage est relevée.</summary>
        public int Relevees;
        /// <summary>Canalisations dont le remblai initial ne tient pas.</summary>
        public int RemblaiInsuffisant;
        /// <summary>Canalisations en élévation.</summary>
        public int SansObjet;
        /// <summary>Zones non calculables.</summary>
        public int Indeterminees;
        /// <summary>Canalisations examinées.</summary>
        public int Examinees;
        /// <summary>Volume total d'enrobage (m³).</summary>
        public double VolumeM3;
    }

    /// <summary>
    /// La zone d'enrobage : sa hauteur, et le volume de matériau qu'elle demande.
    ///
    /// **Ce que la zone contient.** `regles_conception.md` §5, qui cite F70-I §5.1.2.2.2 et
    /// le fascicule 70 simplifié p. 56 : « lit de pose → **assise** → **remblai latéral** →
    /// remblai initial = **zone d'enrobage** ; puis remblai proprement dit ».
    ///
    /// Quatre sous-zones, dont le référentiel ne **quantifie que deux** :
    ///
    /// | Sous-zone | Épaisseur au référentiel |
    /// |---|---|
    /// | lit de pose | **0,10 m** / **0,15 m** sur sol dur (F70-I §5.1.2.2.2 p. 72) |
    /// | assise | **non chiffrée** |
    /// | remblai latéral | **non chiffré** |
    /// | remblai initial | **≥ 0,10 m au-dessus du collet** ET **≥ 0,15 m au-dessus de la génératrice supérieure** (F70-I p. 72) |
    ///
    /// **Et c'est pourtant calculable.** L'assise et le remblai latéral sont les matériaux
    /// qui entourent le tuyau *entre* le lit et le remblai initial : leur épaisseur
    /// verticale n'est pas libre, elle **vaut le diamètre**. La hauteur totale de la zone
    /// est donc connue même si sa décomposition ne l'est pas :
    ///
    ///     hauteur d'enrobage = lit de pose + diametre exterieur + remblai initial
    ///
    /// C'est le genre de cas où il faut distinguer ce qu'on ignore de ce qu'on peut
    /// déduire : la **répartition** interne est hors sources, le **total** ne l'est pas.
    ///
    /// **Le volume suit**, avec la largeur de tranchée du Tableau 11
    /// (<see cref="TrancheeRules"/>) : la section de la tranchée sur la hauteur
    /// d'enrobage, **moins celle du tuyau**, multipliée par la longueur **développée**. Le
    /// tuyau occupe cette place : l'oublier surestimerait le matériau d'un 500 sur 100 m
    /// de près de 20 m³.
    ///
    /// **Deux choses que le référentiel ne permet pas.** Le `≥ 0,10 m au-dessus du
    /// COLLET` n'est pas vérifiable : le diamètre du collet est une donnée de produit, pas
    /// du référentiel — seule la condition sur la génératrice supérieure l'est, et c'est
    /// celle que `COTATION Couverture` contrôle déjà. Et **aucun matériau d'enrobage n'est
    /// spécifié** dans les sources dépouillées : le volume est donc donné sans prix, alors
    /// même que `prix_base.json` porte le sable à 110 €/m³ **avec** son unité. Là le
    /// grillage manquait d'unité, ici c'est la nature du matériau qui manque — dans les
    /// deux cas, multiplier serait fabriquer un chiffre.
    ///
    /// **Ce passage ne dessine rien**, pour la même raison que `COTATION Grillage` : la
    /// seule non-conformité qu'il pourrait poser — le remblai initial de 0,15 m ne tient
    /// pas — est **déjà posée** par `COTATION Couverture`, dont le verdict
    /// `sous 0,15 m (pas de remblai initial)` dit exactement cela en lisant la même
    /// constante.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class EnrobageRules
    {
        /// <summary>
        /// Seconde condition du remblai initial : **≥ 0,10 m au-dessus du collet**
        /// (F70-I p. 72).
        ///
        /// Déclarée pour mémoire, et **non utilisée dans un calcul** : le diamètre du
        /// collet est une donnée de produit, absente du référentiel. La déclarer sans
        /// l'employer est le seul moyen de ne pas laisser croire qu'on l'a vérifiée.
        /// </summary>
        public const double RemblaiInitialColletM = 0.10;

        /// <summary>
        /// La hauteur de la zone d'enrobage, en mètres : le lit de pose, plus le diamètre
        /// extérieur, plus le remblai initial au-dessus de la génératrice supérieure.
        ///
        /// NaN si le diamètre manque. Le remblai initial est
        /// <see cref="CouvertureRules.RemblaiInitialM"/>, déjà posé pour le contrôle de
        /// couverture — une seule définition.
        /// </summary>
        public static double HauteurM(NatureSol sol, double dextMm)
        {
            if (double.IsNaN(dextMm) || double.IsInfinity(dextMm) || dextMm <= 0)
                return double.NaN;
            return LitDePoseRules.Epaisseur(sol) + dextMm / 1000.0
                 + CouvertureRules.RemblaiInitialM;
        }

        /// <summary>
        /// La section de matériau d'enrobage, en m² : la section de la tranchée sur la
        /// hauteur d'enrobage, **moins celle du tuyau**.
        ///
        /// Le tuyau occupe cette place. Rend NaN si une donnée manque, et **zéro** plutôt
        /// qu'un négatif si le tuyau débordait de la section calculée — ce qui ne devrait
        /// pas arriver, la largeur du Tableau 11 étant toujours supérieure au diamètre,
        /// mais une section négative serait un non-sens à propager.
        /// </summary>
        public static double SectionM2(double largeurM, double hauteurM, double dextMm)
        {
            if (double.IsNaN(largeurM) || double.IsInfinity(largeurM) || largeurM <= 0)
                return double.NaN;
            if (double.IsNaN(hauteurM) || double.IsInfinity(hauteurM) || hauteurM <= 0)
                return double.NaN;
            if (double.IsNaN(dextMm) || double.IsInfinity(dextMm) || dextMm <= 0)
                return double.NaN;

            double r = dextMm / 2000.0;
            double section = largeurM * hauteurM - Math.PI * r * r;
            return section < 0 ? 0.0 : section;
        }

        /// <summary>
        /// Le volume d'enrobage d'une canalisation, en m³ : sa section multipliée par sa
        /// longueur **développée**. NaN si une donnée manque.
        /// </summary>
        public static double VolumeM3(double largeurM, double hauteurM, double dextMm,
                                       double longueurM)
        {
            double s = SectionM2(largeurM, hauteurM, dextMm);
            if (double.IsNaN(s)) return double.NaN;
            if (double.IsNaN(longueurM) || double.IsInfinity(longueurM) || longueurM < 0)
                return double.NaN;
            return s * longueurM;
        }

        /// <summary>
        /// Le verdict. <paramref name="couverture"/> sert à la seule condition vérifiable
        /// du remblai initial : ses 0,15 m au-dessus de la génératrice supérieure.
        /// </summary>
        public static VerdictEnrobage Juger(double hauteurM, double couverture, bool enterree)
        {
            if (!enterree) return VerdictEnrobage.SansObjet;
            if (double.IsNaN(hauteurM) || double.IsInfinity(hauteurM))
                return VerdictEnrobage.Indeterminee;
            if (double.IsNaN(couverture) || double.IsInfinity(couverture))
                return VerdictEnrobage.Indeterminee;

            return couverture < CouvertureRules.RemblaiInitialM - Eps
                ? VerdictEnrobage.RemblaiInsuffisant
                : VerdictEnrobage.Calcule;
        }

        /// <summary>
        /// Une ligne de relevé, pour la console. Rend null quand il n'y a rien à relever.
        /// </summary>
        public static string Ligne(string repere, double hauteurM, double volumeM3,
                                   VerdictEnrobage verdict, bool majorant)
        {
            if (verdict == VerdictEnrobage.SansObjet
                || verdict == VerdictEnrobage.Indeterminee) return null;

            string r = (repere ?? string.Empty).Trim();
            string t = (r.Length == 0 ? "" : r + " " + Separateur + " ")
                     + "enrobage " + Nombre(hauteurM) + " m de haut";

            if (!double.IsNaN(volumeM3))
                t += ", " + Nombre(volumeM3) + " m3";
            if (majorant) t += " (majorant)";
            if (verdict == VerdictEnrobage.RemblaiInsuffisant)
                t += " " + Separateur + " remblai initial insuffisant";

            return t;
        }

        /// <summary>Ce que le verdict signifie, en clair. Null quand il se suffit.</summary>
        public static string Explication(VerdictEnrobage verdict)
        {
            switch (verdict)
            {
                case VerdictEnrobage.RemblaiInsuffisant:
                    return "Le remblai initial demande " + Seuil(CouvertureRules.RemblaiInitialM)
                         + " m au-dessus de la generatrice superieure (F70-I p.72) : sous"
                         + " cette couverture, il n'y a plus de zone d'enrobage complete."
                         + " C'est le meme constat que COTATION Couverture, qui le nomme"
                         + " « sous 0,15 m (pas de remblai initial) » -- les deux lisent la"
                         + " meme constante.";
                case VerdictEnrobage.Indeterminee:
                    return "Diametre ou couverture inconnus : la zone d'enrobage ne se"
                         + " calcule pas. FILEAU cale les profondeurs, CANALMODIF"
                         + " enregistre les diametres.";
                case VerdictEnrobage.SansObjet:
                    return "Canalisation en elevation : il n'y a pas de zone d'enrobage.";
                default:
                    return null;
            }
        }

        /// <summary>
        /// Le total, dit en clair. Rend null quand il n'y a rien à fournir.
        /// </summary>
        public static string Total(double volumeM3)
        {
            if (double.IsNaN(volumeM3) || double.IsInfinity(volumeM3) || volumeM3 <= 0)
                return null;
            return Nombre(volumeM3) + " m3 de materiau d'enrobage, section de tranchee"
                 + " MOINS celle du tuyau, sur la longueur DEVELOPPEE.";
        }

        /// <summary>
        /// Ce que le référentiel nomme sans le chiffrer — et pourquoi le total tient
        /// quand même.
        /// </summary>
        public const string Repartition =
            "La zone d'enrobage compte QUATRE sous-zones (F70-I S5.1.2.2.2 ; F70 simpl."
            + " p.56) : lit de pose, assise, remblai lateral, remblai initial. Le"
            + " referentiel n'en chiffre que DEUX -- le lit (0,10 m, 0,15 m sur sol dur) et"
            + " le remblai initial (0,15 m au-dessus de la generatrice superieure)."
            + " L'assise et le remblai lateral ne sont pas chiffres. Mais leur epaisseur"
            + " verticale n'est pas libre : ce sont les materiaux qui entourent le tuyau"
            + " ENTRE le lit et le remblai initial, donc elle vaut le diametre. La hauteur"
            + " TOTALE est ainsi connue meme si sa REPARTITION ne l'est pas -- ce qu'on"
            + " ignore et ce qu'on peut deduire ne sont pas la meme chose.";

        /// <summary>
        /// Les deux choses que le référentiel ne permet pas, dites une fois par passage.
        /// </summary>
        public const string HorsControle =
            "Deux choses hors de portee. Le remblai initial demande aussi "
            + "« >= 0,10 m AU-DESSUS DU COLLET » (F70-I p.72), et cela n'est pas"
            + " verifiable : le diametre du collet est une donnee de produit, absente du"
            + " referentiel. Seule la condition sur la generatrice superieure l'est, et"
            + " c'est celle que COTATION Couverture controle deja. Et AUCUN MATERIAU"
            + " d'enrobage n'est specifie dans les sources depouillees : le volume est donc"
            + " donne sans prix, alors meme que prix_base.json porte le sable a 110 EUR/m3"
            + " AVEC son unite. Pour le grillage c'est l'unite qui manquait, ici c'est la"
            + " nature du materiau -- dans les deux cas, multiplier serait fabriquer un"
            + " chiffre.";

        /// <summary>
        /// Pourquoi ce passage ne dessine rien — même raison que pour le grillage.
        /// </summary>
        public const string PourquoiAucunDessin =
            "Ce passage ne DESSINE rien, comme COTATION Grillage et pour la meme raison :"
            + " la seule non-conformite qu'il pourrait poser -- le remblai initial de"
            + " 0,15 m ne tient pas -- est DEJA posee par COTATION Couverture, dont le"
            + " verdict « sous 0,15 m (pas de remblai initial) » dit exactement cela en"
            + " lisant la meme constante. Hauteur et volume sont des quantites de metre :"
            + " elles vont en console.";

        /// <summary>Libellé court d'un verdict, pour un relevé en console.</summary>
        public static string NomVerdict(VerdictEnrobage verdict)
        {
            switch (verdict)
            {
                case VerdictEnrobage.Calcule: return "zone d'enrobage relevee";
                case VerdictEnrobage.RemblaiInsuffisant: return "remblai initial insuffisant";
                case VerdictEnrobage.Indeterminee: return "zone incalculable";
                case VerdictEnrobage.SansObjet: return "en elevation (sans objet)";
                default: return null;
            }
        }

        /// <summary>Le bilan en clair. Ne mentionne que ce qui est arrivé.</summary>
        public static string Bilan(BilanEnrobage b)
        {
            if (b == null) return null;

            List<string> parts = new List<string>();
            if (b.Relevees > 0)
                parts.Add(Compte(b.Relevees, "zone relevee", "zones relevees"));
            if (b.RemblaiInsuffisant > 0)
                parts.Add(Compte(b.RemblaiInsuffisant, "remblai initial insuffisant",
                                 "remblais initiaux insuffisants"));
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

        /// <summary>Pourquoi rien n'a été relevé, quand c'est le cas. Null sinon.</summary>
        public static string Explication(int relevees, int examinees, int enterrees)
        {
            if (relevees > 0) return null;
            if (examinees == 0)
            {
                return "Aucune canalisation raccordee a deux ouvrages : la zone d'enrobage"
                     + " se calcule depuis la largeur de tranchee, donc depuis la"
                     + " profondeur, donc depuis le reseau. Verifier le raccordement des"
                     + " traces.";
            }
            if (enterrees == 0)
            {
                return "Toutes les canalisations de ce plan sont en elevation : il n'y a"
                     + " pas de zone d'enrobage.";
            }
            return "Aucune zone calculable : il manque les diametres, les profondeurs, ou"
                 + " les deux. FILEAU cale les profondeurs, CANALMODIF enregistre les"
                 + " diametres.";
        }

        /// <summary>Le séparateur des cotes du plan : le point médian du gabarit.</summary>
        private const string Separateur = "·";

        private const double Eps = 1e-9;

        private static string Nombre(double v)
        {
            double a = Math.Round(v, 2);
            if (a == 0.0) a = 0.0;
            return a.ToString("0.00", CultureInfo.InvariantCulture);
        }

        private static string Seuil(double v)
        {
            return v.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private static string Compte(int n, string singulier, string pluriel)
        {
            return n.ToString(CultureInfo.InvariantCulture) + " " + (n > 1 ? pluriel : singulier);
        }
    }
}
