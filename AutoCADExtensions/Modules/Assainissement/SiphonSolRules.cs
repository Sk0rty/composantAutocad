using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using AutoCADExtensions.Modules.Canalisations;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Le réseau sur lequel un ouvrage de sol est raccordé.</summary>
    public enum VerdictRaccordement
    {
        /// <summary>Aucune canalisation lue : rien à juger.</summary>
        NonControlable,
        /// <summary>Raccordé sur de l'EU — ce que CPS 55 et VGP 40 demandent.</summary>
        EauxUsees,
        /// <summary>Raccordé sur de l'EP.</summary>
        EauxPluviales,
        /// <summary>Mélange, unitaire, ou eau potable : ni l'un ni l'autre.</summary>
        Autre
    }

    /// <summary>Le nombre de canalisations arrivant sur un même siphon.</summary>
    public enum VerdictMultiple
    {
        /// <summary>Aucune canalisation lue.</summary>
        NonControlable,
        /// <summary>Une seule : le cas attendu.</summary>
        Unique,
        /// <summary>Plusieurs appareils sur un même siphon — interrogé par trois règlements.</summary>
        Multiple
    }

    /// <summary>Un ouvrage de sol relevé : siphon de sol, ou grille avaloir.</summary>
    public sealed class OuvrageDeSol
    {
        /// <summary>Nom du bloc, tel que lu.</summary>
        public string NomBloc;
        /// <summary>Repère, quand il a été lu.</summary>
        public string Repere;
        /// <summary>Position en plan.</summary>
        public double X;
        /// <summary>Position en plan.</summary>
        public double Y;
        /// <summary>Un siphon de sol (bloc `Siphon de sol`).</summary>
        public bool EstSiphonDeSol;
        /// <summary>Une grille avaloir — que VGP met sous le même article.</summary>
        public bool EstGrille;
        /// <summary>Natures des canalisations qui y arrivent.</summary>
        public List<PipeType> Natures = new List<PipeType>();
    }

    /// <summary>Ce qu'un passage de contrôle du siphon de sol a trouvé.</summary>
    public sealed class BilanSiphonSol
    {
        /// <summary>Les ouvrages de sol relevés.</summary>
        public List<OuvrageDeSol> Ouvrages = new List<OuvrageDeSol>();
        /// <summary>Rayon de rattachement retenu (m), ou NaN.</summary>
        public double RayonM = double.NaN;
    }

    /// <summary>
    /// Le SIPHON DE SOL.
    ///
    /// ### Il n'a AUCUNE prescription de la maison, et c'est le point de départ
    ///
    /// `regles_conception.md` §6.1 — « Prescriptions réglementaires imposées » — en nomme
    /// **trois** : le regard de limite de propriété, le té de visite en pied de chute, et
    /// le siphon de parcours. **Le siphon de sol n'y est pas.** Il n'est pas non plus dans
    /// la liste des « points à compléter / confirmer » : il n'est simplement pas traité.
    ///
    /// C'est une forme de silence différente des deux passages précédents. Pour le té, la
    /// source disait « ne pas combler en inventant » ; pour le siphon de parcours, les
    /// références étaient circulaires. Ici, **la maison ne prescrit rien du tout** — et
    /// tout ce qui s'applique vient des **règlements de territoire**, via
    /// `constat_article_index`. Voir <see cref="AucunePrescriptionDeLaMaison"/>.
    ///
    /// ### Trois constats-types le visent, avec cinq questions distinctes
    ///
    /// | Constat | Question | Territoires |
    /// |---|---|---|
    /// | `raccordement_obligatoire` | « Siphon de sol **intérieur non raccordé au réseau EU** ? » | **2** — CPS art. 55, VGP art. 40 |
    /// | `anti_refoulement_contrebas` | « Siphon ou appareil sanitaire **sous sol** ? » | **12** — T1, T2, T4 à T12, VGP |
    /// | `siphon_parcours_cour_sol` | « **Raccordement multiple** d'appareils sur un même siphon ? » | **3** — T2 art. 40, T4 art. 46, VGP art. 36 |
    /// | `siphon_parcours_cour_sol` | « Siphon de **cour** défectueux ou **sans dispositif de retenue** ? » | **2** — CPS art. 63, VGP art. 36 |
    /// | `siphon_parcours_cour_sol` | « Absence de siphon ou de protection contre les **odeurs** ? » | **1** — T10 art. 46 |
    ///
    /// ### Deux de ces cinq se calculent depuis le plan
    ///
    /// 1. **La nature du raccordement.** Chaque canalisation porte sa nature dans ses
    ///    XData : on sait donc si un siphon de sol arrive sur de l'EU ou sur de l'EP. La
    ///    règle ne vise que les siphons **intérieurs**, et le plan **ne distingue pas**
    ///    l'intérieur de l'extérieur — c'est dit, pas deviné. Voir
    ///    <see cref="InterieurNonDistingue"/>.
    /// 2. **Le raccordement multiple.** Compter les canalisations qui arrivent sur un même
    ///    siphon est immédiat, et trois règlements en font une question.
    ///
    /// ### Et la grille entre dans le contrôle, parce qu'un règlement l'y met
    ///
    /// L'article VGP s'intitule « **SIPHONS DE SOL OU GRILLES INTÉRIEURS** » : le
    /// règlement traite les deux ensemble. Le plan, lui, les sépare — `Siphon de sol`
    /// (0,3 × 0,3, repère `SPH`) d'un côté, `Grille 30x30` à `60x60` (repère `G`) de
    /// l'autre. Un contrôle qui ne regarderait que les `SPH` manquerait donc ce que VGP
    /// met sous le même article. Les grilles sont relevées, et **distinguées** dans le
    /// rendu. Voir <see cref="UnArticleDeuxBlocs"/>.
    ///
    /// ### Ce qui ne se calcule pas, et pourquoi
    ///
    /// Le **sous-sol** est la question la plus répandue — douze territoires — et c'est
    /// justement celle que l'extension ne peut pas trancher : elle travaille en
    /// **profondeur**, pas en altitude, et le critère que T2 écrit en clair est « le fil
    /// d'eau est **inférieur au niveau de la chaussée** », soit une comparaison de deux
    /// **altitudes**. Voir <see cref="ProfondeurNestPasAltitude"/>. Le **remède**, lui, est
    /// chiffré : le bordereau porte « Siphon de sol **équipé de clapet anti-refoulement** »
    /// et `prix_base.md` tarife le « Clapet anti retour PVC » à **220 EUR**.
    ///
    /// Le **dispositif de retenue** — le *panier* — ne se dessine pas davantage : le bloc
    /// est le même avec ou sans. Mais il est tarifé, et c'est ce qui le relie à la question
    /// de CPS 63 et VGP 36.
    ///
    /// **Ce passage ne dessine rien**, dix-septième de suite.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class SiphonSolRules
    {
        /// <summary>Prix de revient du « Siphon junior « cave » » : **245,45 EUR**.</summary>
        public const double SiphonJuniorCaveEuro = 245.45;

        /// <summary>Prix de revient du « Siphon fonte panier haut » : **289 EUR**.</summary>
        public const double PanierHautEuro = 289.0;

        /// <summary>Prix de revient du « Siphon fonte panier bas » : **188 EUR**.</summary>
        public const double PanierBasEuro = 188.0;

        /// <summary>
        /// Prix de revient du « Clapet anti retour PVC » : **220 EUR**. C'est le remède que
        /// le bordereau associe au siphon de sol en contrebas.
        /// </summary>
        public const double ClapetAntiRetourEuro = 220.0;

        /// <summary>
        /// Les deux territoires qui demandent le raccordement du siphon de sol
        /// **intérieur** au réseau EU, avec leur article tel qu'il est écrit.
        /// </summary>
        public static readonly ReadOnlyCollection<string> TerritoiresRaccordementEu =
            new ReadOnlyCollection<string>(new List<string>
            {
                "CPS : ARTICLE 55 -- POSE DE SIPHONS (alt. ARTICLE 15)",
                "VGP : ARTICLE 40 -- SIPHONS DE SOL OU GRILLES INTERIEURS (alt. ARTICLE 5)"
            });

        /// <summary>
        /// Les douze territoires qui interrogent le siphon ou l'appareil sanitaire en
        /// sous-sol, au constat `anti_refoulement_contrebas`.
        /// </summary>
        public static readonly ReadOnlyCollection<string> TerritoiresSousSol =
            new ReadOnlyCollection<string>(new List<string>
            {
                "T1 : ARTICLE 33", "T2 : ARTICLE 38", "T4 : ARTICLE 45", "T5 : ART 2.5",
                "T6 : ARTICLE 47", "T7 : ARTICLE 56", "T8 : ARTICLE 49",
                "T9 : ARTICLE 53", "T10 : ARTICLE 45", "T11 : ARTICLE 11.3",
                "T12 : ARTICLE 45", "VGP : ARTICLE 29"
            });

        /// <summary>
        /// Les trois territoires qui interrogent le raccordement multiple d'appareils sur
        /// un même siphon.
        /// </summary>
        public static readonly ReadOnlyCollection<string> TerritoiresRaccordementMultiple =
            new ReadOnlyCollection<string>(new List<string>
            {
                "T2 : ARTICLE 40 -- POSE DE SIPHONS",
                "T4 : ARTICLE 46 -- POSE DE SIPHONS",
                "VGP : ARTICLE 36 -- SIPHONS DE COUR"
            });

        /// <summary>
        /// Les deux territoires qui interrogent le dispositif de retenue du siphon de cour.
        /// </summary>
        public static readonly ReadOnlyCollection<string> TerritoiresDispositifDeRetenue =
            new ReadOnlyCollection<string>(new List<string>
            {
                "CPS : ARTICLE 63 -- SIPHONS DE COUR",
                "VGP : ARTICLE 36 -- SIPHONS DE COUR"
            });

        /// <summary>
        /// Vrai si ce nom de bloc est le siphon de sol. Le nom est lu chez
        /// <see cref="BlocsPiecesNoms"/>.
        /// </summary>
        public static bool EstSiphonDeSol(string nomBloc)
        {
            return string.Equals((nomBloc ?? string.Empty).Trim(),
                                 BlocsPiecesNoms.SiphonSol,
                                 StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Vrai si ce nom de bloc est une **grille avaloir** : les blocs cotés
        /// `Grille NxN`, ou le bloc dynamique `G01grille`.
        ///
        /// Elle est reconnue ici parce que **VGP met les deux sous le même article** —
        /// « siphons de sol OU GRILLES intérieurs » —, pas parce qu'un siphon et une
        /// grille seraient la même chose.
        /// </summary>
        public static bool EstGrille(string nomBloc)
        {
            string n = (nomBloc ?? string.Empty).Trim();
            if (n.Length == 0) return false;
            if (string.Equals(n, BlocsPiecesNoms.GrilleGeometrie,
                              StringComparison.OrdinalIgnoreCase)) return true;
            return n.StartsWith(BlocsPiecesNoms.GrillePrefixe,
                                StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Un ouvrage de sol : siphon de sol ou grille avaloir.</summary>
        public static bool EstOuvrageDeSol(string nomBloc)
        {
            return EstSiphonDeSol(nomBloc) || EstGrille(nomBloc);
        }

        /// <summary>
        /// Le réseau sur lequel un ouvrage de sol est raccordé, d'après les natures lues.
        ///
        /// Un **mélange** rend <see cref="VerdictRaccordement.Autre"/> et non l'une des
        /// deux natures : dire « EU » d'un siphon qui reçoit aussi de l'EP serait choisir
        /// pour l'opérateur.
        /// </summary>
        public static VerdictRaccordement Raccordement(IEnumerable<PipeType> natures)
        {
            if (natures == null) return VerdictRaccordement.NonControlable;
            int n = 0;
            bool eu = false, ep = false, autre = false;
            foreach (PipeType t in natures)
            {
                n++;
                if (t == PipeType.EauxUsees) eu = true;
                else if (t == PipeType.EauxPluviales) ep = true;
                else autre = true;
            }
            if (n == 0) return VerdictRaccordement.NonControlable;
            if (eu && !ep && !autre) return VerdictRaccordement.EauxUsees;
            if (ep && !eu && !autre) return VerdictRaccordement.EauxPluviales;
            return VerdictRaccordement.Autre;
        }

        /// <summary>Le nom d'un verdict de raccordement.</summary>
        public static string NomRaccordement(VerdictRaccordement v)
        {
            switch (v)
            {
                case VerdictRaccordement.EauxUsees: return "raccorde sur de l'EU";
                case VerdictRaccordement.EauxPluviales: return "raccorde sur de l'EP";
                case VerdictRaccordement.Autre:
                    return "raccordement mixte, unitaire ou non qualifiable";
                case VerdictRaccordement.NonControlable:
                    return "aucune canalisation lue a cet ouvrage";
                default: return null;
            }
        }

        /// <summary>
        /// Ce que CPS 55 et VGP 40 en disent — **sous réserve que l'ouvrage soit
        /// intérieur**, ce que le plan ne dit pas. Null quand il n'y a rien à dire.
        /// </summary>
        public static string LectureRaccordement(VerdictRaccordement v)
        {
            switch (v)
            {
                case VerdictRaccordement.EauxUsees:
                    return "C'est ce que CPS art. 55 et VGP art. 40 demandent d'un siphon"
                         + " de sol INTERIEUR. Rien a signaler de ce chef.";
                case VerdictRaccordement.EauxPluviales:
                    return "SI cet ouvrage est INTERIEUR, la question « siphon de sol"
                         + " interieur non raccorde au reseau EU ? » se repond OUI, et"
                         + " c'est le constat « raccordement obligatoire » qui la porte"
                         + " (CPS art. 55, VGP art. 40). Mais un siphon de COUR est"
                         + " exterieur et collecte legitimement de l'EP : le plan ne"
                         + " distingue pas les deux, donc rien n'est declare non conforme"
                         + " ici.";
                case VerdictRaccordement.Autre:
                    return "Un raccordement mixte ou unitaire ne se lit ni comme EU ni"
                         + " comme EP : la question du raccordement obligatoire n'est pas"
                         + " tranchee, et le type de reseau du territoire entre en jeu.";
                default: return null;
            }
        }

        /// <summary>
        /// Le nombre de canalisations sur un même siphon. Deux ou plus, c'est la question
        /// de T2 art. 40, T4 art. 46 et VGP art. 36.
        /// </summary>
        public static VerdictMultiple JugerMultiple(int nombre)
        {
            if (nombre <= 0) return VerdictMultiple.NonControlable;
            return nombre == 1 ? VerdictMultiple.Unique : VerdictMultiple.Multiple;
        }

        /// <summary>Le nom d'un verdict de multiplicité.</summary>
        public static string NomMultiple(VerdictMultiple v)
        {
            switch (v)
            {
                case VerdictMultiple.Unique: return "une seule canalisation";
                case VerdictMultiple.Multiple:
                    return "PLUSIEURS canalisations sur un meme siphon";
                case VerdictMultiple.NonControlable: return "aucune canalisation lue";
                default: return null;
            }
        }

        /// <summary>Ce que le raccordement multiple appelle. Null hors multiple.</summary>
        public static string LectureMultiple(VerdictMultiple v, int nombre)
        {
            if (v != VerdictMultiple.Multiple) return null;
            return nombre.ToString(CultureInfo.InvariantCulture)
                 + " canalisations arrivent sur ce siphon. « Raccordement multiple"
                 + " d'appareils sur un meme siphon ? » est une question de TROIS"
                 + " reglements -- T2 art. 40, T4 art. 46, VGP art. 36. A verifier au"
                 + " reglement du territoire : ce passage COMPTE, il ne tranche pas.";
        }

        /// <summary>
        /// Le libellé d'un ouvrage de sol : `SPH2 (Siphon de sol) : raccorde sur de l'EP,
        /// une seule canalisation.` Null si l'ouvrage est vide.
        /// </summary>
        public static string Libelle(OuvrageDeSol o)
        {
            if (o == null) return null;
            string s = string.IsNullOrWhiteSpace(o.Repere)
                ? (o.NomBloc ?? "?") : o.Repere.Trim() + " (" + (o.NomBloc ?? "?") + ")";
            s += " : " + NomRaccordement(Raccordement(o.Natures));
            s += ", " + NomMultiple(JugerMultiple(o.Natures.Count));
            return s + ".";
        }

        /// <summary>
        /// La fourniture d'un siphon de sol **avec** son clapet anti-refoulement, en prix
        /// de revient : le poste que le bordereau nomme. NaN si le siphon est inconnu.
        /// </summary>
        public static double AvecClapetEuro(double siphonEuro)
        {
            if (double.IsNaN(siphonEuro) || double.IsInfinity(siphonEuro)
                || siphonEuro < 0)
                return double.NaN;
            return siphonEuro + ClapetAntiRetourEuro;
        }

        /// <summary>
        /// Le prix de devis : **délégué** à <see cref="TeVisiteRules.PrixDevisEuro"/>, donc
        /// à la chaîne de fourniture du classeur. Un siphon de sol est une pièce, comme un
        /// té, un siphon de parcours et un regard.
        /// </summary>
        public static double PrixDevisEuro(double revientEuro)
        {
            return TeVisiteRules.PrixDevisEuro(revientEuro);
        }

        /// <summary>Le bilan en une ligne.</summary>
        public static string Bilan(BilanSiphonSol bilan)
        {
            if (bilan == null) return null;
            int siphons = 0, grilles = 0, multiples = 0, sansCanal = 0, surEp = 0;
            foreach (OuvrageDeSol o in bilan.Ouvrages)
            {
                if (o == null) continue;
                if (o.EstSiphonDeSol) siphons++;
                if (o.EstGrille) grilles++;
                if (JugerMultiple(o.Natures.Count) == VerdictMultiple.Multiple)
                    multiples++;
                if (o.Natures.Count == 0) sansCanal++;
                if (Raccordement(o.Natures) == VerdictRaccordement.EauxPluviales) surEp++;
            }
            string s = siphons.ToString(CultureInfo.InvariantCulture)
                     + " siphon(s) de sol et "
                     + grilles.ToString(CultureInfo.InvariantCulture)
                     + " grille(s) avaloir";
            s += ", " + surEp.ToString(CultureInfo.InvariantCulture) + " sur de l'EP";
            if (multiples > 0)
                s += ", " + multiples.ToString(CultureInfo.InvariantCulture)
                   + " a raccordement multiple";
            if (sansCanal > 0)
                s += ", " + sansCanal.ToString(CultureInfo.InvariantCulture)
                   + " sans canalisation lue";
            return s + ".";
        }

        // ── Les textes ───────────────────────────────────────────────────────────

        /// <summary>
        /// Le point de départ : la maison ne prescrit rien sur cet ouvrage.
        /// </summary>
        public const string AucunePrescriptionDeLaMaison =
            "LE SIPHON DE SOL N'A AUCUNE PRESCRIPTION DE LA MAISON, ET C'EST LE POINT DE"
            + " DEPART. regles_conception.md S6.1, « Prescriptions reglementaires"
            + " imposees », en nomme TROIS : le regard de limite de propriete, le te de"
            + " visite en pied de chute, et le siphon de parcours. LE SIPHON DE SOL N'Y EST"
            + " PAS -- et il n'est pas non plus dans la liste des « points a completer /"
            + " confirmer ». Il n'est simplement pas traite. C'est une forme de silence"
            + " differente des deux passages precedents : pour le te, la source disait"
            + " « ne pas combler en inventant » ; pour le siphon de parcours, les"
            + " references etaient circulaires. Ici la maison ne prescrit RIEN, et tout ce"
            + " qui s'applique vient des REGLEMENTS DE TERRITOIRE, via"
            + " constat_article_index.";

        /// <summary>
        /// Les cinq questions trouvées, et leur répartition.
        /// </summary>
        public const string CinqQuestionsTroisConstats =
            "TROIS CONSTATS-TYPES LE VISENT, AVEC CINQ QUESTIONS DISTINCTES."
            + " raccordement_obligatoire : « siphon de sol INTERIEUR non raccorde au reseau"
            + " EU ? », DEUX territoires (CPS art. 55 « pose de siphons », VGP art. 40"
            + " « siphons de sol ou grilles interieurs »). anti_refoulement_contrebas :"
            + " « siphon ou appareil sanitaire SOUS SOL ? », DOUZE territoires -- la"
            + " question la plus repandue du corpus sur cet ouvrage. Et"
            + " siphon_parcours_cour_sol en porte TROIS : « raccordement multiple"
            + " d'appareils sur un meme siphon ? » (T2 art. 40, T4 art. 46, VGP art. 36),"
            + " « siphon de COUR defectueux ou SANS DISPOSITIF DE RETENUE ? » (CPS art. 63,"
            + " VGP art. 36), et « absence de siphon ou de protection contre les ODEURS ? »"
            + " (T10 art. 46). Deux de ces cinq se calculent depuis le plan.";

        /// <summary>
        /// Le plan ne distingue pas l'intérieur de l'extérieur.
        /// </summary>
        public const string InterieurNonDistingue =
            "LE PLAN NE DISTINGUE PAS L'INTERIEUR DE L'EXTERIEUR, ET LA REGLE NE VISE QUE"
            + " L'INTERIEUR. La question est « siphon de sol INTERIEUR non raccorde au"
            + " reseau EU ? ». Or un siphon de sol est toujours sur le meme calque,"
            + " A600-ELEMENT ASSAINISSEMENT, qu'il soit dans un local ou dans une cour."
            + " Trancher demanderait de tester chaque point contre les murs des calques"
            + " A210 et A220, ce qui n'est ni demande ni fiable. Donc : la NATURE du"
            + " raccordement est dite -- elle, se lit --, la regle et ses deux articles"
            + " sont dits, et RIEN n'est declare non conforme. Un siphon de COUR est"
            + " exterieur et collecte legitimement de l'EP ; c'est precisement pourquoi un"
            + " verdict automatique serait faux une fois sur deux.";

        /// <summary>
        /// Un article, deux blocs : pourquoi la grille entre dans le relevé.
        /// </summary>
        public const string UnArticleDeuxBlocs =
            "UN ARTICLE, DEUX BLOCS. L'article VGP s'intitule « SIPHONS DE SOL OU GRILLES"
            + " INTERIEURS » : le reglement traite les deux ENSEMBLE. Le plan, lui, les"
            + " separe -- « Siphon de sol » (0,3 x 0,3 au format du gabarit, repere SPH)"
            + " d'un cote, « Grille 30x30 » a « 60x60 » (repere G) de l'autre. Un controle"
            + " qui ne regarderait que les SPH manquerait donc ce que VGP met sous le meme"
            + " article. Les grilles sont relevees ici, et DISTINGUEES dans le rendu : ce"
            + " n'est pas qu'une grille et un siphon soient la meme chose, c'est qu'un"
            + " reglement les juge ensemble.";

        /// <summary>
        /// Pourquoi le sous-sol n'est pas tranché.
        /// </summary>
        public const string ProfondeurNestPasAltitude =
            "LA QUESTION LA PLUS REPANDUE EST CELLE QUE L'EXTENSION NE PEUT PAS TRANCHER."
            + " Douze territoires demandent « siphon ou appareil sanitaire SOUS SOL ? », et"
            + " T2 ecrit le critere en clair : « absence de dispositif anti-reflux alors"
            + " que LE FIL D'EAU EST INFERIEUR AU NIVEAU DE LA CHAUSSEE ». C'est une"
            + " comparaison de deux ALTITUDES. Or l'extension travaille en PROFONDEUR :"
            + " OuvrageFilEau ne porte qu'une profondeur, positive vers le bas depuis le"
            + " terrain AU POINT CONSIDERE, et la coupe dessine « sol (+0.00 m) » comme"
            + " origine. Il n'y a donc aucune altitude absolue a comparer au niveau de la"
            + " chaussee, qui est un autre point. Rien n'est devine : le critere est CITE"
            + " avec sa source, et il reste a trancher au dossier. Ce qui rendrait la"
            + " mesure possible, c'est une cote de terrain absolue par ouvrage -- du cote"
            + " du GABARIT et du releve, pas du code.";

        /// <summary>
        /// Le remède est chiffré, même si le déclencheur ne se calcule pas.
        /// </summary>
        public const string LeRemedeEstChiffre =
            "LE REMEDE, LUI, EST CHIFFRE. bordereau_type.md porte un poste « SIPHON DE SOL"
            + " EQUIPE DE CLAPET ANTI-REFOULEMENT ; clapet anti-refoulement PVC », a"
            + " l'unite, et prix_base.md tarife le « Clapet anti retour PVC » a 220 EUR."
            + " Le declencheur n'est pas calculable depuis le plan, mais la reponse l'est :"
            + " des que le dossier etablit qu'un siphon est en contrebas, le poste et son"
            + " prix sont la. Et comprehension_devis_travaux.md porte la ligne de metre"
            + " correspondante : « fourniture et pose de siphon de sol (de cour) », a"
            + " l'unite, « nb de siphons (en dur) » -- donc comptes sur le plan, ce que ce"
            + " passage fait.";

        /// <summary>
        /// Les trois siphons tarifés, et le panier qui est le dispositif de retenue.
        /// </summary>
        public const string TroisSiphonsEtLePanier =
            "TROIS SIPHONS DE SOL SONT TARIFES, ET DEUX NOMMENT LEUR DISPOSITIF DE RETENUE."
            + " Au bloc Fourniture de prix_base.md : « Siphon junior « cave » » a"
            + " 245,45 EUR, « Siphon fonte PANIER HAUT » a 289 EUR et « Siphon fonte PANIER"
            + " BAS » a 188 EUR. Le PANIER est precisement le « dispositif de retenue » que"
            + " CPS art. 63 et VGP art. 36 interrogent -- « siphon de cour defectueux ou"
            + " SANS DISPOSITIF DE RETENUE ? ». Le panier ne se DESSINE pas : le bloc est le"
            + " meme avec ou sans, et sa position haute ou basse encore moins. Mais le"
            + " nommer et le tarifer relie la question du reglement a un produit du"
            + " classeur, ce qui est tout ce que le plan permet.";

        /// <summary>Ce qui reste hors contrôle.</summary>
        public const string HorsControle =
            "HORS CONTROLE, ET DIT PLUTOT QUE COMBLE. (1) L'INTERIEUR ou l'exterieur : meme"
            + " calque, meme bloc. (2) Le SOUS-SOL et le niveau de la chaussee : l'extension"
            + " est en profondeur, pas en altitude. (3) Le DISPOSITIF DE RETENUE, le panier,"
            + " et sa position haute ou basse : rien dans le bloc ne le dit. (4) Le CLAPET"
            + " anti-refoulement, qui est un poste de devis et non un symbole de plan."
            + " (5) La PROTECTION CONTRE LES ODEURS de T10 art. 46, qui suppose une garde"
            + " d'eau -- et COTATION SIPhon a montre que cette garde d'eau est introuvable"
            + " dans le referentiel. (6) Les APPAREILS SANITAIRES eux-memes : le gabarit a"
            + " bien leurs blocs (WC, Evier, Douche...), mais savoir lesquels se raccordent"
            + " sur quel siphon demanderait un trace que le plan ne porte pas toujours.";

        /// <summary>Pourquoi ce passage ne dessine rien.</summary>
        public const string PourquoiAucunDessin =
            "CE PASSAGE NE DESSINE RIEN, dix-septieme de suite. Le siphon de sol est deja"
            + " pose par la commande SIPHON, variante Sol, avec son repere SPH -- le seul"
            + " des deux variantes auquel la bibliotheque donne ce repere, comme COTATION"
            + " SIPhon l'a signale. Ce qui manquait n'etait pas un trait : c'etait de"
            + " rapprocher cinq questions de reglement de ce que le plan sait dire, et de"
            + " dire lesquelles il ne sait pas dire.";
    }
}
