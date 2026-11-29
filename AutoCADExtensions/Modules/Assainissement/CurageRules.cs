using System;
using System.Collections.Generic;
using System.Globalization;
using AutoCADExtensions.Modules.Canalisations;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>L'état du curage préalable, tel que le rapport Canalyse le note.</summary>
    public enum EtatCurage
    {
        /// <summary>Non renseigné.</summary>
        Inconnu,
        /// <summary>Correct — la valeur par défaut du rapport.</summary>
        Correct,
        /// <summary>Insuffisant.</summary>
        Insuffisant,
        /// <summary>Inexistant.</summary>
        Inexistant
    }

    /// <summary>Ce que le plan permet de dire de l'auto-curage d'une canalisation.</summary>
    public enum VerdictAutoCurage
    {
        /// <summary>Pas un réseau gravitaire d'assainissement.</summary>
        SansObjet,
        /// <summary>Diamètre ou pente inconnus : rien à calculer.</summary>
        Indeterminee,
        /// <summary>Pente nulle ou négative : Manning-Strickler ne s'applique pas.</summary>
        SansEcoulement,
        /// <summary>Sous le seuil « à l'extrême rigueur » de 0,50 m/s.</summary>
        SousExtremeRigueur,
        /// <summary>Sous le seuil d'auto-curage, mais au-dessus de l'extrême rigueur.</summary>
        SousSeuil,
        /// <summary>Auto-curage atteint.</summary>
        Conforme,
        /// <summary>Au-delà de 4 m/s : abrasion.</summary>
        Abrasion
    }

    /// <summary>Ce qu'un passage de contrôle du curage a trouvé.</summary>
    public sealed class BilanCurage
    {
        /// <summary>Canalisations examinées.</summary>
        public int Examinees;
        /// <summary>Canalisations dont l'auto-curage est jugé.</summary>
        public int Jugees;
        /// <summary>Comptes par verdict d'auto-curage.</summary>
        public Dictionary<VerdictAutoCurage, int> Verdicts =
            new Dictionary<VerdictAutoCurage, int>();
        /// <summary>Tronçons appelant un hydrocurage, par leur repère amont.</summary>
        public List<string> AHydrocurer = new List<string>();
        /// <summary>Longueur développée des tronçons à hydrocurer (m).</summary>
        public double LongueurACurerM;
        /// <summary>Observations non marquées : la liste ci-dessus est alors incomplète.</summary>
        public int ObservationsNonMarquees;
    }

    /// <summary>
    /// Le curage — et le mot en désigne **trois choses** que le référentiel distingue, et
    /// qu'il serait fautif de confondre.
    ///
    /// | Sens | Ce que c'est | Ce que le plan en dit |
    /// |---|---|---|
    /// | **auto-curage** | la vitesse d'écoulement qui empêche le dépôt de se former | **calculable** : Manning-Strickler depuis le diamètre et la pente |
    /// | **curage préalable** à l'ITV | l'état du réseau avant que la caméra passe | **hors dessin** : c'est un champ du rapport Canalyse (Correct / Insuffisant / Inexistant) |
    /// | **hydrocurage** comme travaux | le curage qu'un dépôt constaté impose | **localisable** depuis les observations marquées |
    ///
    /// **L'auto-curage se calcule, et c'est la trouvaille.** Il faut une vitesse, donc
    /// normalement un débit — que le plan ne porte pas. Mais la vitesse **à pleine
    /// section** n'en demande pas : `V = Ks · Rh^(2/3) · i^(1/2)` avec `Rh = D/4` ne tient
    /// qu'au **coefficient de rugosité**, au **diamètre** et à la **pente**, et les trois
    /// sont dans le dessin. Et les seuils normatifs portent précisément sur cette
    /// vitesse-là.
    ///
    /// **Le coefficient ne dépend pas du matériau, et c'est contre-intuitif.** Le
    /// référentiel est net : pour un réseau **en service**, « la rugosité réelle est
    /// dominée par le **biofilm et les dépôts**, pas par le matériau du tuyau », et les
    /// sources convergent vers « une valeur Ks quasi unique tous matériaux confondus »
    /// — **70 à 80**, dont **70** est la valeur de calcul recommandée (borne basse,
    /// prudente). Les Ks de laboratoire montent à 100-110 mais sont jugés « non
    /// représentatifs du réseau en exploitation ». Il n'y a donc **pas** de table par
    /// matériau à écrire, et c'en est une à ne pas inventer.
    ///
    /// **Deux réserves d'autorité, et elles comptent.**
    ///
    /// 1. Ces valeurs sont **hors corpus AROD**. Le fichier qui les porte le dit en
    ///    titre — « complément WEB » — et en exergue : le corpus local, fascicule 70 et
    ///    DTU 60.11, « ne contient ni coefficient de Strickler Ks par matériau, ni seuil de
    ///    vitesse d'auto-curage de conception ». Elles viennent du guide CEREMA 2014
    ///    restituant l'instruction technique de 1977, et de la NF EN 752-4 — référencées,
    ///    jamais reproduites.
    /// 2. Le diamètre du dessin est un diamètre **extérieur**, et l'hydraulique veut
    ///    l'**intérieur**. L'épaisseur de paroi est une donnée de produit, absente du
    ///    référentiel : le calcul **majore** donc la vitesse. Un échec est par conséquent
    ///    une **certitude**, une réussite n'est **pas une preuve** — même discipline que
    ///    la couverture minimale.
    ///
    /// **L'hydrocurage, lui, se localise.** Le référentiel donne la règle de décision en
    /// propres termes (`arod-devis-travaux` : « **Curage / hydrocurage** : tronçon à
    /// dépôts / rétention »), et deux des treize libellés du vocabulaire contrôlé sont
    /// exactement ceux-là. Depuis que `DEFAUT` marque ses annotations, le plan sait donc
    /// dire **lesquels** des tronçons en relèvent.
    ///
    /// **Ce passage ne dessine rien**, onzième de suite.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class CurageRules
    {
        /// <summary>
        /// Le coefficient de Manning-Strickler de calcul : **70 m^(1/3)/s**, borne basse
        /// et prudente de la plage 70–80 recommandée pour un réseau **en service**.
        ///
        /// **Indépendant du matériau** : voir la remarque de la classe. Source : guide
        /// CEREMA 2014, NF EN 752-4 — hors corpus AROD.
        /// </summary>
        public const double KsDefaut = 70.0;

        /// <summary>La borne haute de la plage recommandée : **80**.</summary>
        public const double KsHaut = 80.0;

        /// <summary>
        /// Vitesse d'auto-curage à pleine ou demi-section, eaux usées et unitaire :
        /// **0,70 m/s** (cible).
        /// </summary>
        public const double VitesseMiniEuMs = 0.70;

        /// <summary>
        /// Le seuil « à l'extrême rigueur » : **0,50 m/s**. Le référentiel l'écrit ainsi,
        /// entre guillemets : ce n'est pas une cible, c'est un plancher de tolérance.
        /// </summary>
        public const double VitesseExtremeRigueurMs = 0.50;

        /// <summary>
        /// Vitesse d'auto-curage à pleine section, eaux pluviales : **1,00 m/s**
        /// (circulaire ; 0,90 en ovoïde — le plan ne porte pas de section ovoïde).
        /// </summary>
        public const double VitesseMiniEpMs = 1.00;

        /// <summary>
        /// Au-delà de **4,00 m/s**, abrasion : le référentiel renvoie alors vers fonte ou
        /// PEHD.
        /// </summary>
        public const double VitesseMaxMs = 4.00;

        /// <summary>Prix de revient du curage sous-traité : **2100 EUR / jour**.</summary>
        public const double CurageEuroJour = 2100.0;

        /// <summary>Prix de revient de la robotique : **80 EUR / unité**.</summary>
        public const double RobotiqueEuroUnite = 80.0;

        /// <summary>
        /// La vitesse à pleine section, en m/s : `Ks · (D/4)^(2/3) · √(i)`.
        ///
        /// <paramref name="dextMm"/> est le diamètre du dessin — **extérieur**, donc
        /// majorant, voir la remarque de la classe. <paramref name="pentePourCent"/> est
        /// une pente en **pourcent**, comme partout dans ce module.
        ///
        /// NaN si une donnée manque, et NaN aussi pour une pente **nulle ou négative** :
        /// Manning-Strickler ne décrit pas un écoulement qui ne descend pas, et rendre zéro
        /// laisserait croire à une vitesse mesurée.
        /// </summary>
        public static double VitessePleineSectionMs(double dextMm, double pentePourCent)
        {
            if (double.IsNaN(dextMm) || double.IsInfinity(dextMm) || dextMm <= 0)
                return double.NaN;
            if (double.IsNaN(pentePourCent) || double.IsInfinity(pentePourCent)
                || pentePourCent <= 0)
                return double.NaN;

            double rh = dextMm / 1000.0 / 4.0;
            return KsDefaut * Math.Pow(rh, 2.0 / 3.0) * Math.Sqrt(pentePourCent / 100.0);
        }

        /// <summary>
        /// Le seuil d'auto-curage applicable, en m/s : **1,00** pour les eaux pluviales,
        /// **0,70** pour les eaux usées et l'unitaire.
        ///
        /// NaN pour l'eau potable : ce n'est pas un réseau gravitaire d'assainissement, et
        /// l'auto-curage n'y a pas de sens.
        /// </summary>
        public static double SeuilMs(PipeType type)
        {
            if (type == PipeType.EauPotable) return double.NaN;
            return type == PipeType.EauxPluviales ? VitesseMiniEpMs : VitesseMiniEuMs;
        }

        /// <summary>Le verdict d'auto-curage.</summary>
        public static VerdictAutoCurage Juger(double dextMm, double pentePourCent,
                                              PipeType type)
        {
            double seuil = SeuilMs(type);
            if (double.IsNaN(seuil)) return VerdictAutoCurage.SansObjet;

            if (double.IsNaN(dextMm) || double.IsInfinity(dextMm) || dextMm <= 0)
                return VerdictAutoCurage.Indeterminee;
            if (double.IsNaN(pentePourCent) || double.IsInfinity(pentePourCent))
                return VerdictAutoCurage.Indeterminee;
            if (pentePourCent <= Eps) return VerdictAutoCurage.SansEcoulement;

            double v = VitessePleineSectionMs(dextMm, pentePourCent);
            if (double.IsNaN(v)) return VerdictAutoCurage.Indeterminee;

            if (v > VitesseMaxMs + Eps) return VerdictAutoCurage.Abrasion;
            if (v >= seuil - Eps) return VerdictAutoCurage.Conforme;
            if (v < VitesseExtremeRigueurMs - Eps)
                return VerdictAutoCurage.SousExtremeRigueur;
            return VerdictAutoCurage.SousSeuil;
        }

        /// <summary>Libellé court d'un verdict, pour un relevé en console.</summary>
        public static string NomVerdict(VerdictAutoCurage verdict)
        {
            switch (verdict)
            {
                case VerdictAutoCurage.Conforme: return "auto-curage atteint";
                case VerdictAutoCurage.SousSeuil: return "sous le seuil d'auto-curage";
                case VerdictAutoCurage.SousExtremeRigueur:
                    return "sous le plancher « a l'extreme rigueur »";
                case VerdictAutoCurage.Abrasion: return "au-dela de 4 m/s : abrasion";
                case VerdictAutoCurage.SansEcoulement:
                    return "pente nulle ou contre-pente : pas d'ecoulement";
                case VerdictAutoCurage.Indeterminee: return "vitesse incalculable";
                case VerdictAutoCurage.SansObjet: return "hors reseau gravitaire";
                default: return null;
            }
        }

        /// <summary>Ce que le verdict signifie. Null quand il se suffit.</summary>
        public static string Explication(VerdictAutoCurage verdict)
        {
            switch (verdict)
            {
                case VerdictAutoCurage.SousSeuil:
                    return "Sous le seuil, le depot se forme : c'est la cause des"
                         + " « depots » et « retentions » que l'ITV releve ensuite, et donc"
                         + " du curage a repetition. Le referentiel tolere "
                         + Seuil(VitesseExtremeRigueurMs) + " m/s « a l'extreme rigueur »,"
                         + " et la synthese AROD vise 0,6 a 0,7 m/s.";
                case VerdictAutoCurage.SousExtremeRigueur:
                    return "Sous meme le plancher de tolerance de "
                         + Seuil(VitesseExtremeRigueurMs) + " m/s : le depot est a peu pres"
                         + " assure, et le curage sera recurrent. C'est la pente qu'il faut"
                         + " reprendre, pas le curage qu'il faut repeter.";
                case VerdictAutoCurage.Abrasion:
                    return "Au-dela de " + Seuil(VitesseMaxMs) + " m/s, l'ecoulement abrase"
                         + " la paroi : le referentiel renvoie alors vers la FONTE ou le"
                         + " PEHD. Ce n'est pas un defaut de curage, c'est l'exces inverse.";
                case VerdictAutoCurage.SansEcoulement:
                    return "Pente nulle ou contre-pente : Manning-Strickler ne decrit pas"
                         + " un ecoulement qui ne descend pas. COTATION Pentes nomme ce"
                         + " defaut, qui precede celui-ci.";
                case VerdictAutoCurage.Indeterminee:
                    return "Diametre ou pente inconnus : la vitesse ne se calcule pas."
                         + " CANALMODIF enregistre les diametres, FILEAU cale les fils"
                         + " d'eau dont la pente reelle se deduit.";
                case VerdictAutoCurage.SansObjet:
                    return "Reseau d'eau potable : l'auto-curage d'un reseau gravitaire n'y"
                         + " a pas de sens.";
                default:
                    return null;
            }
        }

        /// <summary>
        /// Une ligne de relevé d'auto-curage. Rend null quand il n'y a rien à relever.
        /// </summary>
        public static string Ligne(string repere, double vitesseMs, double seuilMs,
                                   VerdictAutoCurage verdict)
        {
            if (verdict == VerdictAutoCurage.SansObjet
                || verdict == VerdictAutoCurage.Indeterminee
                || verdict == VerdictAutoCurage.SansEcoulement) return null;

            string r = (repere ?? string.Empty).Trim();
            string t = (r.Length == 0 ? "" : r + " " + Separateur + " ")
                     + Nombre(vitesseMs) + " m/s a pleine section";
            if (!double.IsNaN(seuilMs))
                t += " (seuil " + Seuil(seuilMs) + ")";
            if (verdict != VerdictAutoCurage.Conforme)
                t += " " + Separateur + " " + NomVerdict(verdict);
            return t;
        }

        /// <summary>
        /// Ce libellé d'observation appelle-t-il un hydrocurage ?
        ///
        /// La règle de décision est du référentiel, en propres termes : « Curage /
        /// hydrocurage : **tronçon à dépôts / rétention** ». Les deux libellés sont lus
        /// chez <see cref="DefautRules"/> par leur mot-clé, jamais recopiés — si le
        /// vocabulaire change, cette règle suit.
        /// </summary>
        public static bool AppelleCurage(string ligne)
        {
            string l = ItvRules.SansSeverite(ligne);
            if (string.IsNullOrWhiteSpace(l)) return false;
            l = l.Trim();

            foreach (string motCle in new[] { "DepotDur", "Retention" })
            {
                string libelle = DefautRules.LibelleDe(motCle);
                if (libelle != null
                    && string.Equals(l, libelle, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Le prix de devis du curage, en euros par jour : la chaîne d'assemblage des
        /// sous-traitants, lue chez <see cref="EssaisRules.PrixDevisEuro"/> et non
        /// recopiée.
        /// </summary>
        public static double PrixDevisJourEuro()
        {
            return EssaisRules.PrixDevisEuro(CurageEuroJour);
        }

        /// <summary>Les trois sens du mot, dits une fois par passage.</summary>
        public const string TroisCurages =
            "LE MOT DESIGNE TROIS CHOSES, que le referentiel distingue et qu'il serait"
            + " fautif de confondre. (1) L'AUTO-CURAGE : la vitesse d'ecoulement qui empeche"
            + " le depot de se former -- calculable ici. (2) Le CURAGE PREALABLE a l'ITV :"
            + " l'etat du reseau avant que la camera passe, note au rapport Canalyse"
            + " (Correct / Insuffisant / Inexistant) -- hors dessin. (3) L'HYDROCURAGE comme"
            + " TRAVAUX : celui qu'un depot constate impose -- localisable depuis les"
            + " observations marquees.";

        /// <summary>
        /// Pourquoi la vitesse à pleine section se calcule sans débit — et le coefficient
        /// qui ne dépend pas du matériau.
        /// </summary>
        public const string PourquoiCalculable =
            "L'AUTO-CURAGE SE CALCULE SANS DEBIT. Il faut une vitesse, donc normalement un"
            + " debit, que le plan ne porte pas -- mais la vitesse A PLEINE SECTION n'en"
            + " demande pas : V = Ks x Rh^(2/3) x i^(1/2) avec Rh = D/4 ne tient qu'au"
            + " coefficient de rugosite, au diametre et a la pente, et les trois sont dans"
            + " le dessin. Les seuils normatifs portent precisement sur cette vitesse-la."
            + " ET LE COEFFICIENT NE DEPEND PAS DU MATERIAU, ce qui surprend : pour un"
            + " reseau EN SERVICE, « la rugosite reelle est dominee par le BIOFILM ET LES"
            + " DEPOTS, pas par le materiau du tuyau », et les sources convergent vers « une"
            + " valeur Ks quasi unique tous materiaux confondus » -- 70 a 80, dont 70 est la"
            + " valeur de calcul recommandee. Les Ks de laboratoire montent a 100-110 mais"
            + " sont juges non representatifs du reseau en exploitation. Il n'y a donc PAS"
            + " de table par materiau a ecrire, et c'en est une a ne pas inventer.";

        /// <summary>Les deux réserves d'autorité, dites à chaque passage.</summary>
        public const string DeuxReserves =
            "DEUX RESERVES, et elles comptent. (1) Ces valeurs sont HORS CORPUS AROD : le"
            + " fichier qui les porte le dit en titre, « complement WEB », et en exergue --"
            + " le corpus local, fascicule 70 et DTU 60.11, « ne contient ni coefficient de"
            + " Strickler Ks par materiau, ni seuil de vitesse d'auto-curage de"
            + " conception ». Elles viennent du guide CEREMA 2014 restituant l'instruction"
            + " technique de 1977, et de la NF EN 752-4 : referencees, jamais reproduites."
            + " (2) Le diametre du dessin est EXTERIEUR et l'hydraulique veut l'INTERIEUR ;"
            + " l'epaisseur de paroi est une donnee de produit, absente du referentiel. Le"
            + " calcul MAJORE donc la vitesse d'environ 9 % sur un PP 200 : un ECHEC est par"
            + " consequent une CERTITUDE, une reussite n'est PAS une preuve. Meme discipline"
            + " que la couverture minimale.";

        /// <summary>L'état du curage préalable : un champ du rapport, pas du dessin.</summary>
        public const string EtatPrealable =
            "LE CURAGE PREALABLE A L'ITV est note au rapport, pas au plan : la page de garde"
            + " du projet Canalyse porte un champ « etat du curage » a trois valeurs --"
            + " CORRECT (le defaut), INSUFFISANT, INEXISTANT -- et un champ « nom du"
            + " cureur ». Un curage insuffisant rend l'inspection douteuse : la camera voit"
            + " le depot, pas la paroi. Ce passage ne peut pas lire ces champs, et il n'a"
            + " pas a les deviner : c'est au dossier d'inspection de les porter.";

        /// <summary>
        /// Les trois unités du curage au devis, et la cadence qui manque.
        ///
        /// Tous les chiffres y sont **lus** : les deux prix de revient ici, le prix de
        /// devis chez <see cref="EssaisRules"/>, la cadence de terrassement chez
        /// <see cref="DeblaiRules"/>. Aucun n'est recopié dans le texte.
        /// </summary>
        public static string TroisUnites()
        {
            return "TROIS UNITES POUR LE MEME TRAVAIL, selon l'endroit du devis. Le"
                 + " pipeline AROD agrege des ML de curage (arod-devis-travaux). Le"
                 + " classeur le tarife au JOUR : " + Seuil(CurageEuroJour)
                 + " EUR/jour en sous-traitance, " + Seuil(RobotiqueEuroUnite)
                 + " EUR/unite pour la robotique. Et le poste Chemisage le porte au"
                 + " FORFAIT. La chaine d'assemblage des sous-traitants porte le jour a "
                 + Seuil(PrixDevisJourEuro()) + " EUR au devis. CE QUI MANQUE pour relier"
                 + " les ml aux jours, c'est une CADENCE DE CURAGE : le referentiel donne "
                 + Seuil(DeblaiRules.CadenceTerrassementMJour) + " m/jour pour le"
                 + " TERRASSEMENT, rien pour le curage. Les metres sont donc donnes, les"
                 + " jours non -- meme manque que la duree de location du compacteur.";
        }

        /// <summary>La règle de décision de l'hydrocurage, et sa source.</summary>
        public const string ReglePourHydrocurage =
            "LA REGLE DE DECISION EST DU REFERENTIEL, en propres termes : « Curage /"
            + " hydrocurage : TRONCON A DEPOTS / RETENTION » (arod-devis-travaux). Deux des"
            + " treize libelles du vocabulaire controle sont exactement ceux-la -- « depot"
            + " dur incruste » et « retention d'effluents » --, lus chez DefautRules par"
            + " leur mot-cle et jamais recopies ici. Depuis que DEFAUT marque ses"
            + " annotations, le plan sait donc dire LESQUELS des troncons en relevent.";

        /// <summary>Ce que ce passage ne dit pas.</summary>
        public const string HorsControle =
            "Hors de portee. La vitesse au DEBIT REEL -- le referentiel donne aussi des"
            + " seuils au debit journalier moyen et a h/D = 2/10, qui demandent un debit que"
            + " le plan ne porte pas. Le taux de remplissage, la capacite, la frequence de"
            + " curage d'entretien, la cadence de curage, le materiel, et l'etat du curage"
            + " prealable. Ce passage dit OU le depot va se former et OU il a ete constate ;"
            + " il ne dit pas combien de jours de cureuse cela fait. La FREQUENCE"
            + " d'entretien n'est dans aucune source non plus -- mais COTATION ENTretien en"
            + " tire l'ORDRE : quels troncons entretenir d'abord.";

        /// <summary>Pourquoi ce passage ne dessine rien.</summary>
        public const string PourquoiAucunDessin =
            "Ce passage ne DESSINE rien, onzieme de suite. La non-conformite qu'il pourrait"
            + " poser -- une pente trop faible -- est deja posee par COTATION Pentes, qui"
            + " cote la pente de chaque troncon et la juge contre le referentiel. Celui-ci"
            + " dit ce que cette pente PRODUIT.";

        /// <summary>
        /// Le relevé des tronçons à hydrocurer. Null quand il n'y en a pas.
        /// </summary>
        public static string AHydrocurer(BilanCurage b)
        {
            if (b == null || b.AHydrocurer == null || b.AHydrocurer.Count == 0)
            {
                if (b != null && b.ObservationsNonMarquees > 0)
                {
                    return "Aucun troncon a hydrocurer d'apres les observations MARQUEES,"
                         + " mais " + Compte(b.ObservationsNonMarquees,
                             "observation n'est pas marquee",
                             "observations ne sont pas marquees")
                         + " : la liste est incomplete.";
                }
                return null;
            }

            string t = "A HYDROCURER : "
                     + Compte(b.AHydrocurer.Count, "troncon", "troncons");
            if (!double.IsNaN(b.LongueurACurerM) && b.LongueurACurerM > 0)
                t += " sur " + Nombre(b.LongueurACurerM) + " m developpes";

            int montre = b.AHydrocurer.Count > MaxVus ? MaxVus : b.AHydrocurer.Count;
            List<string> cites = new List<string>();
            for (int i = 0; i < montre; i++) cites.Add(b.AHydrocurer[i]);
            t += " (" + string.Join(", ", cites.ToArray());
            if (b.AHydrocurer.Count > montre)
            {
                t += " et " + (b.AHydrocurer.Count - montre).ToString(
                    CultureInfo.InvariantCulture) + " autre"
                   + (b.AHydrocurer.Count - montre > 1 ? "s" : "");
            }
            t += ").";

            if (b.ObservationsNonMarquees > 0)
            {
                t += " ATTENTION, INCOMPLETE : "
                   + Compte(b.ObservationsNonMarquees,
                            "observation n'est pas marquee",
                            "observations ne sont pas marquees")
                   + ", donc un troncon a curer peut manquer a cette liste.";
            }
            return t;
        }

        /// <summary>Le bilan en clair.</summary>
        public static string Bilan(BilanCurage b)
        {
            if (b == null) return null;
            if (b.Examinees == 0)
                return "Rien a controler : aucune canalisation du reseau.";
            if (b.Jugees == 0)
            {
                return "Aucune vitesse calculable : il manque les diametres, les pentes, ou"
                     + " les deux.";
            }

            int souSeuil = Compte(b.Verdicts, VerdictAutoCurage.SousSeuil)
                         + Compte(b.Verdicts, VerdictAutoCurage.SousExtremeRigueur);
            if (souSeuil == 0)
            {
                return b.Jugees.ToString(CultureInfo.InvariantCulture)
                     + " troncon(s) juge(s) : tous au-dessus du seuil d'auto-curage.";
            }
            return Compte(souSeuil, "troncon sous le seuil d'auto-curage",
                          "troncons sous le seuil d'auto-curage")
                 + " sur " + b.Jugees.ToString(CultureInfo.InvariantCulture) + " juge(s).";
        }

        /// <summary>Le séparateur des cotes du plan : le point médian du gabarit.</summary>
        private const string Separateur = "·";

        private const double Eps = 1e-9;

        /// <summary>Combien de tronçons sont nommés avant de compter le reste.</summary>
        private const int MaxVus = 6;

        private static int Compte(Dictionary<VerdictAutoCurage, int> d,
                                  VerdictAutoCurage v)
        {
            int n;
            return d != null && d.TryGetValue(v, out n) ? n : 0;
        }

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
