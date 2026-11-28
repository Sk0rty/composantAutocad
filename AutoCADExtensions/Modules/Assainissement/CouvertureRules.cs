using AutoCADExtensions.Modules.Canalisations;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Ce que vaut la hauteur de couverture d'une canalisation enterrée.</summary>
    public enum VerdictCouverture
    {
        /// <summary>Canalisation en élévation : il n'y a pas de couverture.</summary>
        SansObjet,
        /// <summary>Profondeur ou diamètre inconnus : rien à juger.</summary>
        Indeterminee,
        /// <summary>La génératrice supérieure est au niveau du sol ou au-dessus.</summary>
        Decouverte,
        /// <summary>Sous le remblai initial minimal de 0,15 m.</summary>
        SousRemblaiInitial,
        /// <summary>Trop faible pour porter le grillage avertisseur à 0,30 m.</summary>
        SansGrillage,
        /// <summary>Sous 0,60 m : conditions spéciales à préciser au marché.</summary>
        ConditionsSpeciales,
        /// <summary>Entre 0,60 et 0,80 m : tient sous trottoir, pas sous chaussée.</summary>
        SousChaussee,
        /// <summary>0,80 m ou plus : dans le domaine du calcul mécanique.</summary>
        Conforme
    }

    /// <summary>Ce qu'un contrôle de couverture a trouvé et fait.</summary>
    public sealed class BilanCouverture
    {
        /// <summary>Cotes posées.</summary>
        public int Posees;
        /// <summary>Canalisations qui en portaient déjà une, et qu'on a laissées.</summary>
        public int DejaCotees;
        /// <summary>Anciennes cotes retirées avant d'en reposer une.</summary>
        public int Retirees;
        /// <summary>Canalisations en élévation : pas de couverture à contrôler.</summary>
        public int SansObjet;
        /// <summary>Couvertures non calculables.</summary>
        public int Indeterminees;
        /// <summary>Couvertures qui ne sont qu'un MAJORANT, faute de diamètre extérieur.</summary>
        public int Majorants;
        /// <summary>Canalisations examinées.</summary>
        public int Examinees;
    }

    /// <summary>
    /// Le contrôle de la hauteur de couverture.
    ///
    /// **Couverture n'est pas profondeur.** La profondeur que porte le plan — le `Fe` des
    /// étiquettes — est la distance du sol au **radier**, le bas intérieur du tuyau. La
    /// couverture est la hauteur de terre au-dessus de la **génératrice supérieure**. Entre
    /// les deux, il y a tout le diamètre EXTÉRIEUR :
    ///
    ///     couverture = profondeur du fil d'eau − diamètre extérieur
    ///
    /// Confondre les deux ferait passer pour conforme un collecteur de 500 posé à 0,90 m de
    /// fil d'eau, dont la couverture réelle est de 0,40 m.
    ///
    /// **Les seuils, et leurs sources.** Tous relevés dans
    /// `arod-ecosystem/skills/arod-prescriptions/references/` :
    ///
    /// | Seuil | Valeur | Source |
    /// |---|---|---|
    /// | Sous chaussée | **0,80 m** | `regles_conception.md` §5, F70-I p. 70 — domaine d'application du calcul mécanique |
    /// | Sous trottoir ou cour | **0,60 m** | Fascicule 70, déjà cité sur <see cref="FilEauRules.ProfondeurSourceDefaut"/> |
    /// | Grillage avertisseur | **0,30 m** au-dessus de la génératrice supérieure | F70-I §6.8.3.3 p. 133, NF P 98-332 |
    /// | Remblai initial | **0,15 m** au-dessus de la génératrice supérieure | F70-I p. 72 |
    ///
    /// Le 0,80 m **n'est pas une interdiction** : c'est le domaine du calcul mécanique, et
    /// le référentiel dit ce qui se passe en deçà — « conditions spéciales / méthode de
    /// compactage adaptée à préciser au marché ». Le verdict le dit ainsi, et non
    /// « non conforme », qui serait plus fort que la source.
    ///
    /// **La couverture calculée est un MAJORANT.** Deux approximations tirent dans le même
    /// sens, et il faut le dire plutôt que de laisser croire à une mesure :
    ///
    /// 1. **le diamètre extérieur n'est pas toujours connu.** `DiametresRules` type ses
    ///    séries : le PVC et le PP enterrés sont en `DN/OD`, donc le nombre EST le
    ///    diamètre extérieur et la soustraction est exacte. La fonte, le grès et le béton
    ///    sont en `DN intérieur` : l'extérieur vaut l'intérieur plus deux épaisseurs de
    ///    paroi, que le référentiel ne donne pas. Pour ceux-là, le calcul retient le DN
    ///    intérieur, ce qui **surestime** la couverture ;
    /// 2. **la profondeur d'un ouvrage est celle du fil d'eau le plus BAS** qui s'y
    ///    raccorde (<see cref="FilEauRules"/>). Une canalisation dont le radier est plus
    ///    haut se voit donc créditer une profondeur trop grande, donc une couverture trop
    ///    grande.
    ///
    /// D'où la seule lecture correcte, que la commande énonce : **un passage sous le seuil
    /// est une certitude, un dépassement n'est pas une preuve de conformité.**
    ///
    /// **Le point critique est l'AMONT.** Le fil d'eau remonte vers l'amont, donc la
    /// couverture y est la plus faible : c'est là qu'on la contrôle, et non à l'aval ni en
    /// moyenne.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class CouvertureRules
    {
        /// <summary>
        /// Couverture minimale sous chaussée : **0,80 m**. `regles_conception.md` §5,
        /// F70-I p. 70 — c'est le domaine d'application du calcul mécanique, pas une
        /// interdiction.
        /// </summary>
        public const double MiniChausseeM = 0.80;

        /// <summary>
        /// Couverture minimale sous trottoir ou cour : **0,60 m**. Fascicule 70, la valeur
        /// déjà citée sur <see cref="FilEauRules.ProfondeurSourceDefaut"/>.
        /// </summary>
        public const double MiniTrottoirM = 0.60;

        /// <summary>
        /// Hauteur du grillage avertisseur au-dessus de la génératrice supérieure :
        /// **0,30 m**. F70-I §6.8.3.3 p. 133, conforme NF P 98-332. Sous cette couverture,
        /// le grillage n'a plus sa place.
        /// </summary>
        public const double GrillageM = 0.30;

        /// <summary>
        /// Remblai initial minimal au-dessus de la génératrice supérieure : **0,15 m**.
        /// F70-I p. 72. En dessous, il n'y a plus de remblai initial du tout.
        /// </summary>
        public const double RemblaiInitialM = 0.15;

        /// <summary>
        /// La couverture, en mètres : la profondeur du fil d'eau moins le diamètre
        /// extérieur. NaN dès qu'un des deux manque.
        ///
        /// Le diamètre est en millimètres, comme partout dans l'extension ; la couverture
        /// en mètres, comme les profondeurs.
        /// </summary>
        public static double Couverture(double profondeurFilEau, double diametreExterieurMm)
        {
            if (double.IsNaN(profondeurFilEau) || double.IsInfinity(profondeurFilEau))
                return double.NaN;
            if (double.IsNaN(diametreExterieurMm) || double.IsInfinity(diametreExterieurMm)
                || diametreExterieurMm <= 0) return double.NaN;
            return profondeurFilEau - diametreExterieurMm / 1000.0;
        }

        /// <summary>
        /// Vrai quand le diamètre enregistré est un DN **intérieur**, donc que la
        /// couverture calculée surestime la vraie.
        ///
        /// Lit le type de la série de `DiametresRules`, qui le porte explicitement. Une
        /// série inconnue est traitée comme un majorant : c'est le sens prudent, celui qui
        /// ne laisse pas croire à une exactitude qu'on n'a pas.
        /// </summary>
        public static bool EstMajorant(SerieDiametres serie)
        {
            if (serie == null) return true;
            return !string.Equals(serie.TypeDN, DiametresRules.DnExterieur,
                                  StringComparison.Ordinal);
        }

        /// <summary>
        /// Le verdict d'une couverture. <paramref name="enterree"/> dit si la canalisation
        /// est enterrée : au-dessus du sol, la question n'a pas d'objet.
        ///
        /// L'ordre des cas va du plus grave au plus bénin, parce qu'une conduite à nu n'est
        /// pas une couverture insuffisante — c'est autre chose.
        /// </summary>
        public static VerdictCouverture Juger(double couverture, bool enterree)
        {
            if (!enterree) return VerdictCouverture.SansObjet;
            if (double.IsNaN(couverture) || double.IsInfinity(couverture))
                return VerdictCouverture.Indeterminee;

            if (couverture <= Eps) return VerdictCouverture.Decouverte;
            if (couverture < RemblaiInitialM - Eps) return VerdictCouverture.SousRemblaiInitial;
            if (couverture < GrillageM - Eps) return VerdictCouverture.SansGrillage;
            if (couverture < MiniTrottoirM - Eps) return VerdictCouverture.ConditionsSpeciales;
            if (couverture < MiniChausseeM - Eps) return VerdictCouverture.SousChaussee;
            return VerdictCouverture.Conforme;
        }

        /// <summary>
        /// Le texte de la cote, ou **null** quand il n'y a rien à coter — une canalisation
        /// en élévation, ou une couverture incalculable.
        ///
        /// À la différence des contrôles de coude et de rupture, la cote est posée **aussi
        /// quand elle est conforme** : une couverture est un nombre que le plan n'a nulle
        /// part et qu'un terrassier lit, pas seulement un verdict. Le `(majorant)` dit
        /// quand ce nombre surestime la réalité.
        /// </summary>
        public static string Texte(string repere, double couverture,
                                   VerdictCouverture verdict, bool majorant)
        {
            if (verdict == VerdictCouverture.SansObjet
                || verdict == VerdictCouverture.Indeterminee) return null;

            string r = (repere ?? string.Empty).Trim();
            string t = (r.Length == 0 ? "" : r + " " + Separateur + " ")
                     + "couv. " + Nombre(couverture) + " m";
            if (majorant) t += " (majorant)";

            switch (verdict)
            {
                case VerdictCouverture.Decouverte:
                    return t + " " + Separateur + " CONDUITE A NU";
                case VerdictCouverture.SousRemblaiInitial:
                    return t + " " + Separateur + " sous le remblai initial de "
                         + Seuil(RemblaiInitialM) + " m (F70-I)";
                case VerdictCouverture.SansGrillage:
                    return t + " " + Separateur + " pas de place pour le grillage"
                         + " avertisseur a " + Seuil(GrillageM) + " m (F70-I)";
                case VerdictCouverture.ConditionsSpeciales:
                    return t + " " + Separateur + " sous " + Seuil(MiniTrottoirM)
                         + " m : conditions speciales (F70-I)";
                case VerdictCouverture.SousChaussee:
                    return t + " " + Separateur + " sous " + Seuil(MiniChausseeM)
                         + " m : pas sous chaussee (F70-I)";
                default:
                    return t;
            }
        }

        /// <summary>
        /// Ce que le verdict signifie, en clair, pour la console. Null quand le verdict se
        /// suffit.
        /// </summary>
        public static string Explication(VerdictCouverture verdict)
        {
            switch (verdict)
            {
                case VerdictCouverture.Decouverte:
                    return "La generatrice superieure est au niveau du sol ou au-dessus :"
                         + " ce n'est pas une couverture insuffisante, c'est une conduite a"
                         + " nu. Verifier la profondeur de fil d'eau et le diametre.";
                case VerdictCouverture.SousRemblaiInitial:
                    return "Sous le remblai initial minimal de "
                         + Seuil(RemblaiInitialM) + " m au-dessus de la generatrice"
                         + " superieure (F70-I p.72). Il n'y a plus de zone d'enrobage.";
                case VerdictCouverture.SansGrillage:
                    return "Le grillage avertisseur se pose a " + Seuil(GrillageM)
                         + " m au-dessus de la generatrice superieure (F70-I S6.8.3.3"
                         + " p.133, NF P 98-332) : sous cette couverture, il n'a plus sa"
                         + " place.";
                case VerdictCouverture.ConditionsSpeciales:
                    return "Sous " + Seuil(MiniTrottoirM) + " m, la valeur du fascicule 70"
                         + " pour un trottoir ou une cour. Le referentiel ne l'INTERDIT"
                         + " pas : en deca du domaine du calcul mecanique, il demande des"
                         + " conditions speciales et une methode de compactage adaptee, a"
                         + " preciser au marche.";
                case VerdictCouverture.SousChaussee:
                    return "Tient sous trottoir ou cour (" + Seuil(MiniTrottoirM)
                         + " m, fascicule 70) mais pas sous chaussee, ou F70-I p.70 place"
                         + " le domaine du calcul mecanique a " + Seuil(MiniChausseeM)
                         + " m. Le dessin ne dit pas sous quoi passe la canalisation :"
                         + " c'est a l'operateur de trancher.";
                case VerdictCouverture.Indeterminee:
                    return "Profondeur ou diametre inconnus : la couverture ne se calcule"
                         + " pas. FILEAU cale les profondeurs, CANALMODIF enregistre les"
                         + " diametres.";
                case VerdictCouverture.SansObjet:
                    return "Canalisation en elevation : il n'y a pas de terre au-dessus.";
                default:
                    return null;
            }
        }

        /// <summary>
        /// La réserve du majorant, dite une fois par passage. C'est la limite du contrôle,
        /// et elle se formule exactement.
        /// </summary>
        public const string Reserve =
            "La couverture calculee est un MAJORANT : un passage sous le seuil est une"
            + " certitude, un depassement n'est PAS une preuve de conformite. Deux"
            + " approximations tirent dans ce sens -- le diametre exterieur d'une serie en"
            + " DN interieur (fonte, gres, beton) n'est pas au referentiel, et la"
            + " profondeur d'un ouvrage est celle du fil d'eau le plus BAS qui s'y"
            + " raccorde. Les series en DN/OD (PVC et PP enterres) sont exactes sur le"
            + " premier point, et le PP est le materiau impose AROD pour l'enterre.";

        /// <summary>Ce que le passage ne contrôle pas, dit plutôt que laissé croire.</summary>
        public const string HorsControle =
            "Le point controle est l'AMONT de chaque canalisation, ou le fil d'eau est le"
            + " plus haut donc la couverture la plus faible. Un terrain qui remonte en"
            + " cours de troncon pourrait creer un point plus defavorable ailleurs : le"
            + " dessin ne porte pas le profil du terrain, seulement les cotes aux ouvrages.";

        /// <summary>Libellé court d'un verdict, pour un relevé en console.</summary>
        public static string NomVerdict(VerdictCouverture verdict)
        {
            switch (verdict)
            {
                case VerdictCouverture.Conforme: return "dans le domaine du calcul mecanique";
                case VerdictCouverture.SousChaussee: return "sous 0,80 m (pas sous chaussee)";
                case VerdictCouverture.ConditionsSpeciales: return "sous 0,60 m (conditions speciales)";
                case VerdictCouverture.SansGrillage: return "sous 0,30 m (pas de grillage)";
                case VerdictCouverture.SousRemblaiInitial: return "sous 0,15 m (pas de remblai initial)";
                case VerdictCouverture.Decouverte: return "conduite A NU";
                case VerdictCouverture.Indeterminee: return "couverture incalculable";
                case VerdictCouverture.SansObjet: return "en elevation (sans objet)";
                default: return null;
            }
        }

        /// <summary>
        /// Le bilan en clair. Ne mentionne que ce qui est arrivé.
        /// </summary>
        public static string Bilan(BilanCouverture b)
        {
            if (b == null) return null;

            List<string> parts = new List<string>();
            if (b.Posees > 0) parts.Add(Compte(b.Posees, "cote posee", "cotes posees"));
            if (b.Retirees > 0)
                parts.Add(Compte(b.Retirees, "ancienne retiree", "anciennes retirees"));
            if (b.DejaCotees > 0) parts.Add(Compte(b.DejaCotees, "deja cotee", "deja cotees"));
            if (b.Majorants > 0)
                parts.Add(Compte(b.Majorants, "majorant", "majorants"));
            if (b.Indeterminees > 0)
                parts.Add(Compte(b.Indeterminees, "incalculable", "incalculables"));
            if (b.SansObjet > 0)
                parts.Add(Compte(b.SansObjet, "en elevation", "en elevation"));

            if (parts.Count == 0)
            {
                return b.Examinees == 0
                    ? "Rien a controler : aucune canalisation du reseau."
                    : "Rien a signaler.";
            }
            return string.Join(" " + Separateur + " ", parts.ToArray());
        }

        /// <summary>
        /// Pourquoi rien n'a pu être contrôlé, quand c'est le cas. Null sinon.
        ///
        /// Trois situations distinctes : aucune canalisation dans le réseau, toutes en
        /// élévation, ou aucune profondeur calée. Les confondre ferait chercher.
        /// </summary>
        public static string Explication(int cotees, int examinees, int enterrees,
                                          int indeterminees)
        {
            if (cotees > 0) return null;
            if (examinees == 0)
            {
                return "Aucune canalisation raccordee a deux ouvrages : la couverture se"
                     + " calcule depuis la profondeur d'un ouvrage, donc depuis le reseau."
                     + " Verifier le raccordement des traces.";
            }
            if (enterrees == 0)
            {
                return "Toutes les canalisations de ce plan sont en elevation : il n'y a"
                     + " pas de couverture a controler.";
            }
            if (indeterminees > 0)
            {
                return "Aucune couverture calculable : il manque les profondeurs, les"
                     + " diametres, ou les deux. FILEAU cale les profondeurs depuis les"
                     + " pentes et la couverture du regard de tete.";
            }
            return null;
        }

        /// <summary>Le séparateur des cotes du plan : le point médian du gabarit.</summary>
        private const string Separateur = "·";

        private const double Eps = 1e-9;

        /// <summary>Une couverture au centimètre : c'est un relevé, pas un seuil.</summary>
        private static string Nombre(double metres)
        {
            double arrondie = Math.Round(metres, 2);
            if (arrondie == 0.0) arrondie = 0.0;
            return arrondie.ToString("0.00", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Un SEUIL, sans décimales inutiles : `0.8` et non `0.80`. Même distinction que
        /// pour les 80 m de l'espacement — un seuil de règlement est un nombre rond, une
        /// mesure se donne au centimètre.
        /// </summary>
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
