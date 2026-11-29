using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// Le degré auquel la limite privé/public est matérialisée, du plus fort au plus
    /// faible. Les trois premiers sont les trois barreaux de l'échelle du constat.
    /// </summary>
    public enum DegreMaterialisation
    {
        /// <summary>Rien n'est renseigné.</summary>
        NonControlable,
        /// <summary>Rien ne matérialise la limite.</summary>
        Rien,
        /// <summary>La limite est matérialisée, sans ouvrage ni dispositif.</summary>
        Materialisation,
        /// <summary>Un dispositif tient lieu d'ouvrage.</summary>
        Dispositif,
        /// <summary>L'ouvrage lui-même : regard, boîte ou regard de façade.</summary>
        Ouvrage
    }

    /// <summary>Cohérence entre les barreaux déclarés.</summary>
    public enum VerdictEchelle
    {
        /// <summary>Le barreau du bas n'est pas demandé par ce territoire.</summary>
        NonControlable,
        /// <summary>Les barreaux déclarés s'emboîtent.</summary>
        Coherent,
        /// <summary>
        /// Un barreau du haut est présent alors que la matérialisation est déclarée
        /// absente. Le formulaire ne l'INTERDIT pas — voir
        /// <see cref="LaContradictionNestPasInterdite"/>.
        /// </summary>
        ContradictionNonInterdite
    }

    /// <summary>Un territoire, et les deux questions qu'il pose sur le dispositif.</summary>
    public sealed class TerritoireDispositif
    {
        /// <summary>Code AROD.</summary>
        public string Code;
        /// <summary>
        /// Le libellé EXACT de la question d'absence, relevé dans l'index. Les treize
        /// territoires la posent tous.
        /// </summary>
        public string NomPourLAbsence;
        /// <summary>
        /// Le libellé EXACT de la question de non-étanchéité, ou **null** si ce
        /// territoire ne la pose pas. Seul T10 est dans ce cas.
        /// </summary>
        public string NomPourLaFuite;
        /// <summary>Ce territoire pose-t-il la question de la matérialisation ?</summary>
        public bool DemandeLaMaterialisation;
    }

    /// <summary>Ce que le plan et l'opérateur donnent sur le dispositif.</summary>
    public sealed class BilanDispositif
    {
        /// <summary>Ouvrages ponctuels du plan.</summary>
        public int Ouvrages;
        /// <summary>Boîtes de branchement reconnues, par le recogniseur partagé.</summary>
        public int Boites;
        /// <summary>Code du territoire, tel que donné.</summary>
        public string Territoire;
        /// <summary>Le degré atteint, une fois les réponses prises.</summary>
        public DegreMaterialisation Degre = DegreMaterialisation.NonControlable;
    }

    /// <summary>
    /// **COTATION DISpositif** — le contrôle du dispositif de raccordement au réseau
    /// public.
    ///
    /// ## Le résultat du dépouillement est contre-intuitif
    ///
    /// L'**absence du dispositif** est la seule question du constat-type
    /// `regard_limite_propriete` que les **treize** territoires de l'index posent **tous**.
    /// Pas la non-étanchéité de l'ouvrage (douze), pas celle du dispositif (douze), pas la
    /// matérialisation (**un seul**, T1). L'ouvrage que rien ne définit est celui dont tout
    /// le monde demande l'absence.
    ///
    /// | Question | Territoires |
    /// |---|---|
    /// | « Absence de dispositif de limite de propriété ? » | T1, T2, T10 |
    /// | « Absence de dispositif de raccordement au réseau public ? » | T4, T5, T6, T7, T8, T9, T11, T12, CPS, VGP |
    /// | « Dispositif de limite de propriété non étanche ? » | T1, T2 |
    /// | « Dispositif de raccordement non étanche ? » | T4, T5, T6, T7, T8, T9, T11, T12, CPS, VGP |
    /// | « Absence de matérialisation de la limite public privée ? » | T1 |
    ///
    /// **T10 est le seul territoire qui ne pose AUCUNE question d'étanchéité** dans ce
    /// constat — ni sur l'ouvrage ni sur le dispositif. Il les remplace par quatre
    /// questions de fonctionnement : séparation EU/EP dans le RLP, RLP couplé au té de
    /// dégorgement accessible, RLP entretenu, raccordement hors partie basse.
    ///
    /// ## Et rien ne dit ce que c'est
    ///
    /// Le mot « dispositif » n'apparaît **pas une seule fois** dans tout
    /// `skills/arod-prescriptions` — ni dans `regles_conception.md`, ni dans
    /// `regles_de_l_art.md`, ni dans les deux dimensionnements DTU, ni dans le
    /// dimensionnement des collecteurs. Aucun bloc au gabarit, aucun repère métier, aucune
    /// entrée dans `bibliotheque_produits.json`, aucun symbole au palettier.
    ///
    /// Ce qui existe, c'est **un mot dans une liste déroulante** :
    /// `vocabulaire_controle_arod.json` tient les 34 listes des menus Word des trames de
    /// référence, et « dispositif » y figure **exactement une fois**, comme l'une des
    /// **deux** valeurs d'une liste propre à T10 : `["regard", "dispositif"]`. C'est donc
    /// un **terme que l'analyste choisit** quand ce qui matérialise la limite n'est pas un
    /// regard — pas un ouvrage avec une définition, une géométrie et un prix.
    ///
    /// ## Les trois barreaux, dont un seul territoire a le troisième
    ///
    /// Le constat échelonne la matérialisation de la limite privé/public :
    ///
    /// 1. l'**ouvrage** — regard de limite de propriété, regard de branchement, regard de
    ///    façade, boîte de branchement, selon le territoire (voir
    ///    <see cref="BoiteBranchementRules"/>) ;
    /// 2. le **dispositif** — ce qui en tient lieu, sans définition ;
    /// 3. la **matérialisation** seule — Q019, « absence de matérialisation de la limite
    ///    public/privé », que **T1 seul** demande.
    ///
    /// L'ouvrage et le dispositif sont des **alternatives**, pas un emboîtement : la liste
    /// déroulante de T10 les oppose, et Q017/Q018 sont déclarables indépendamment. La
    /// matérialisation, elle, est **impliquée** par les deux : un regard matérialise la
    /// limite. D'où le seul recoupement possible, et le seul que ce mode fait.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class DispositifRaccordementRules
    {
        /// <summary>
        /// Les treize territoires, avec le libellé EXACT de leurs deux questions. Relevés
        /// un par un dans `constat_article_index.json`, constat `regard_limite_propriete`.
        /// </summary>
        public static readonly ReadOnlyCollection<TerritoireDispositif> Territoires =
            new ReadOnlyCollection<TerritoireDispositif>(new List<TerritoireDispositif>
            {
                new TerritoireDispositif { Code = "T1",
                    NomPourLAbsence = "dispositif de limite de propriete",
                    NomPourLaFuite = "dispositif de limite de propriete",
                    DemandeLaMaterialisation = true },
                new TerritoireDispositif { Code = "T2",
                    NomPourLAbsence = "dispositif de limite de propriete",
                    NomPourLaFuite = "dispositif de limite de propriete",
                    DemandeLaMaterialisation = false },
                new TerritoireDispositif { Code = "T4",
                    NomPourLAbsence = "dispositif de raccordement au reseau public",
                    NomPourLaFuite = "dispositif de raccordement",
                    DemandeLaMaterialisation = false },
                new TerritoireDispositif { Code = "T5",
                    NomPourLAbsence = "dispositif de raccordement au reseau public",
                    NomPourLaFuite = "dispositif de raccordement",
                    DemandeLaMaterialisation = false },
                new TerritoireDispositif { Code = "T6",
                    NomPourLAbsence = "dispositif de raccordement au reseau public",
                    NomPourLaFuite = "dispositif de raccordement",
                    DemandeLaMaterialisation = false },
                new TerritoireDispositif { Code = "T7",
                    NomPourLAbsence = "dispositif de raccordement au reseau public",
                    NomPourLaFuite = "dispositif de raccordement",
                    DemandeLaMaterialisation = false },
                new TerritoireDispositif { Code = "T8",
                    NomPourLAbsence = "dispositif de raccordement au reseau public",
                    NomPourLaFuite = "dispositif de raccordement",
                    DemandeLaMaterialisation = false },
                new TerritoireDispositif { Code = "T9",
                    NomPourLAbsence = "dispositif de raccordement au reseau public",
                    NomPourLaFuite = "dispositif de raccordement",
                    DemandeLaMaterialisation = false },
                // T10 ne pose AUCUNE question d'etancheite dans ce constat : la fuite est
                // a null, et ce n'est pas un oubli de releve.
                new TerritoireDispositif { Code = "T10",
                    NomPourLAbsence = "dispositif de limite de propriete",
                    NomPourLaFuite = null,
                    DemandeLaMaterialisation = false },
                new TerritoireDispositif { Code = "T11",
                    NomPourLAbsence = "dispositif de raccordement au reseau public",
                    NomPourLaFuite = "dispositif de raccordement",
                    DemandeLaMaterialisation = false },
                new TerritoireDispositif { Code = "T12",
                    NomPourLAbsence = "dispositif de raccordement au reseau public",
                    NomPourLaFuite = "dispositif de raccordement",
                    DemandeLaMaterialisation = false },
                new TerritoireDispositif { Code = "CPS",
                    NomPourLAbsence = "dispositif de raccordement au reseau public",
                    NomPourLaFuite = "dispositif de raccordement",
                    DemandeLaMaterialisation = false },
                new TerritoireDispositif { Code = "VGP",
                    NomPourLAbsence = "dispositif de raccordement au reseau public",
                    NomPourLaFuite = "dispositif de raccordement",
                    DemandeLaMaterialisation = false }
            });

        /// <summary>
        /// Les deux valeurs de la liste déroulante propre à T10, dans leur ordre. C'est la
        /// SEULE occurrence du mot « dispositif » dans les 34 listes du vocabulaire
        /// contrôlé.
        /// </summary>
        public static readonly ReadOnlyCollection<string> ListeDerouanteT10 =
            new ReadOnlyCollection<string>(new List<string> { "regard", "dispositif" });

        /// <summary>
        /// Les cinq fichiers de `arod-prescriptions` où le mot « dispositif » n'apparaît
        /// pas une seule fois. La liste sert à dire CE QUI A ETE CHERCHE.
        /// </summary>
        public static readonly ReadOnlyCollection<string> PrescriptionsSansLeMot =
            new ReadOnlyCollection<string>(new List<string>
            {
                "regles_conception.md",
                "regles_de_l_art.md",
                "dimensionnement_eu_dtu60-11.md",
                "dimensionnement_ep_dtu60-11.md",
                "dimensionnement_collecteurs.md"
            });

        /// <summary>
        /// Les quatre questions que T10 pose A LA PLACE des deux d'étanchéité.
        /// </summary>
        public static readonly ReadOnlyCollection<string> LesQuatreDeT10 =
            new ReadOnlyCollection<string>(new List<string>
            {
                "Absence de separation EU/EP, dans le RLP ?",
                "absence de regard de limite de propriete et absence de te de"
                    + " degorgement accessible ?",
                "RLP entretenu ?",
                "Raccordement sur les boites de branchement hors partie basse ?"
            });

        private const string Separateur = "·";

        /// <summary>
        /// Copie une liste figée en tableau, pour `string.Join`. `ReadOnlyCollection`
        /// n'offre pas `ToArray` sans LINQ, et ces fichiers n'en importent pas.
        /// </summary>
        private static string[] Tableau(ReadOnlyCollection<string> l)
        {
            string[] t = new string[l.Count];
            for (int i = 0; i < l.Count; i++) t[i] = l[i];
            return t;
        }

        /// <summary>Le territoire de ce code, ou null s'il est hors index.</summary>
        public static TerritoireDispositif Trouver(string code)
        {
            string c = (code ?? string.Empty).Trim();
            if (c.Length == 0) return null;
            foreach (TerritoireDispositif t in Territoires)
            {
                if (string.Equals(t.Code, c, StringComparison.OrdinalIgnoreCase)) return t;
            }
            return null;
        }

        /// <summary>
        /// Le nom sous lequel ce territoire demande l'ABSENCE du dispositif, ou null hors
        /// index. Les treize le demandent, donc ce nom existe pour les treize.
        /// </summary>
        public static string NomPourLAbsence(string code)
        {
            TerritoireDispositif t = Trouver(code);
            return t == null ? null : t.NomPourLAbsence;
        }

        /// <summary>
        /// Le nom sous lequel ce territoire demande la NON-ETANCHEITE, ou null s'il ne la
        /// demande pas — seul cas : T10.
        /// </summary>
        public static string NomPourLaFuite(string code)
        {
            TerritoireDispositif t = Trouver(code);
            return t == null ? null : t.NomPourLaFuite;
        }

        /// <summary>Ce territoire demande-t-il la non-étanchéité du dispositif ?</summary>
        public static bool DemandeLaFuite(string code)
        {
            TerritoireDispositif t = Trouver(code);
            return t != null && !string.IsNullOrEmpty(t.NomPourLaFuite);
        }

        /// <summary>
        /// Ce territoire demande-t-il une question d'étanchéité **quelconque** dans ce
        /// constat ?
        ///
        /// C'est le même prédicat que <see cref="DemandeLaFuite"/>, et ce n'est pas un
        /// raccourci : les **douze** territoires qui demandent la non-étanchéité du
        /// DISPOSITIF sont **exactement** les douze qui demandent celle de l'OUVRAGE —
        /// T1, T2, T4, T5, T6, T7, T8, T9, T11, T12, CPS, VGP. T10 ne demande ni l'une ni
        /// l'autre. Les deux listes relevées dans l'index sont identiques membre pour
        /// membre, et le banc le vérifie.
        /// </summary>
        public static bool DemandeUneEtancheite(string code)
        {
            return DemandeLaFuite(code);
        }

        /// <summary>Ce territoire demande-t-il la matérialisation seule ?</summary>
        public static bool DemandeLaMaterialisation(string code)
        {
            TerritoireDispositif t = Trouver(code);
            return t != null && t.DemandeLaMaterialisation;
        }

        /// <summary>Combien de territoires demandent l'absence. Compté, jamais écrit.</summary>
        public static int CombienDemandentLAbsence()
        {
            int n = 0;
            foreach (TerritoireDispositif t in Territoires)
            {
                if (!string.IsNullOrEmpty(t.NomPourLAbsence)) n++;
            }
            return n;
        }

        /// <summary>Combien demandent la non-étanchéité.</summary>
        public static int CombienDemandentLaFuite()
        {
            int n = 0;
            foreach (TerritoireDispositif t in Territoires)
            {
                if (!string.IsNullOrEmpty(t.NomPourLaFuite)) n++;
            }
            return n;
        }

        /// <summary>Combien demandent la matérialisation seule.</summary>
        public static int CombienDemandentLaMaterialisation()
        {
            int n = 0;
            foreach (TerritoireDispositif t in Territoires)
            {
                if (t.DemandeLaMaterialisation) n++;
            }
            return n;
        }

        /// <summary>
        /// Les codes des territoires qui emploient ce libellé d'absence.
        /// </summary>
        public static List<string> QuiDisent(string nomPourLAbsence)
        {
            List<string> l = new List<string>();
            string n = (nomPourLAbsence ?? string.Empty).Trim();
            foreach (TerritoireDispositif t in Territoires)
            {
                if (string.Equals(t.NomPourLAbsence, n,
                                  StringComparison.OrdinalIgnoreCase)) l.Add(t.Code);
            }
            return l;
        }

        /// <summary>
        /// Le barreau le plus haut effectivement atteint. L'ouvrage primant le dispositif,
        /// qui prime la matérialisation seule.
        /// </summary>
        public static DegreMaterialisation DegreAtteint(bool ouvragePresent,
                                                        bool dispositifPresent,
                                                        bool materialisationPresente)
        {
            if (ouvragePresent) return DegreMaterialisation.Ouvrage;
            if (dispositifPresent) return DegreMaterialisation.Dispositif;
            if (materialisationPresente) return DegreMaterialisation.Materialisation;
            return DegreMaterialisation.Rien;
        }

        /// <summary>Le barreau, en clair.</summary>
        public static string NomDegre(DegreMaterialisation d)
        {
            switch (d)
            {
                case DegreMaterialisation.Ouvrage:
                    return "l'ouvrage lui-meme (regard, boite ou regard de facade)";
                case DegreMaterialisation.Dispositif:
                    return "un dispositif en tient lieu";
                case DegreMaterialisation.Materialisation:
                    return "la limite est materialisee, sans ouvrage ni dispositif";
                case DegreMaterialisation.Rien:
                    return "RIEN ne materialise la limite privee/publique";
                default: return "degre non controlable";
            }
        }

        /// <summary>
        /// Le seul recoupement que l'échelle permet : un barreau du haut présent alors que
        /// la matérialisation est déclarée absente. L'ouvrage et le dispositif étant des
        /// ALTERNATIVES, leur coexistence ou leur absence conjointe ne prouve rien.
        ///
        /// Sans la question de matérialisation — douze territoires sur treize — il n'y a
        /// rien à recouper, et le verdict le dit au lieu de l'inventer.
        /// </summary>
        public static VerdictEchelle JugerEchelle(bool ouvragePresent,
                                                  bool dispositifPresent,
                                                  bool materialisationDemandee,
                                                  bool materialisationPresente)
        {
            if (!materialisationDemandee) return VerdictEchelle.NonControlable;
            if (materialisationPresente) return VerdictEchelle.Coherent;
            return (ouvragePresent || dispositifPresent)
                ? VerdictEchelle.ContradictionNonInterdite
                : VerdictEchelle.Coherent;
        }

        /// <summary>Le nom du verdict d'échelle.</summary>
        public static string NomVerdictEchelle(VerdictEchelle v)
        {
            switch (v)
            {
                case VerdictEchelle.Coherent: return "les barreaux s'emboitent";
                case VerdictEchelle.ContradictionNonInterdite:
                    return "CONTRADICTION, que le formulaire n'interdit pas";
                default:
                    return "matterialisation non demandee par ce territoire : rien a"
                         + " recouper";
            }
        }

        /// <summary>Pourquoi, et avec quelle source.</summary>
        public static string Explication(VerdictEchelle v)
        {
            switch (v)
            {
                case VerdictEchelle.ContradictionNonInterdite:
                    return "Un ouvrage ou un dispositif est declare PRESENT alors que la"
                         + " materialisation de la limite est declaree ABSENTE. Un regard"
                         + " materialise la limite : les deux ne peuvent pas etre vrais"
                         + " ensemble. Mais le formulaire ne l'interdit PAS -- Q019 ne"
                         + " porte que Q008 en exclusivite --, donc ce mode le SIGNALE"
                         + " sans le refuser. A relire avant d'ecrire le rapport.";
                case VerdictEchelle.Coherent:
                    return "Rien a signaler sur l'echelonnement. Attention a ce que ce"
                         + " verdict ne dit PAS : l'ouvrage et le dispositif sont des"
                         + " ALTERNATIVES, pas un emboitement. Les voir tous les deux"
                         + " presents, ou tous les deux absents, ne prouve rien -- la"
                         + " liste deroulante de T10 les OPPOSE, et Q017/Q018 sont"
                         + " declarables independamment.";
                default:
                    return "Ce territoire ne pose pas la question de la materialisation"
                         + " seule : "
                         + CombienDemandentLaMaterialisation()
                               .ToString(CultureInfo.InvariantCulture)
                         + " sur "
                         + CombienDemandentLAbsence()
                               .ToString(CultureInfo.InvariantCulture)
                         + " la posent. Sans elle, l'echelle n'a que deux barreaux et il"
                         + " n'y a aucun recoupement a faire. Rien n'est devine.";
            }
        }

        /// <summary>
        /// Le prix, délégué -- et la délégation EST le constat : il n'existe aucun poste
        /// de dispositif, voir <see cref="LeDevisEscaladeAuRegard"/>.
        /// </summary>
        public static double PrixDevisEuro(double revientEuro)
        {
            return RegardBranchementRules.PrixDevisEuro(revientEuro);
        }

        /// <summary>
        /// Le résultat du dépouillement, recompté à l'exécution.
        /// </summary>
        public static string LeSeulControleUniversel()
        {
            return "LE RESULTAT DU DEPOUILLEMENT EST CONTRE-INTUITIF. L'ABSENCE DU"
                 + " DISPOSITIF est la seule question du constat-type"
                 + " regard_limite_propriete que les "
                 + CombienDemandentLAbsence().ToString(CultureInfo.InvariantCulture)
                 + " territoires de l'index posent TOUS. Pas la non-etancheite de"
                 + " l'ouvrage ("
                 + CombienDemandentLaFuite().ToString(CultureInfo.InvariantCulture)
                 + "), pas celle du dispositif ("
                 + CombienDemandentLaFuite().ToString(CultureInfo.InvariantCulture)
                 + "), pas la materialisation ("
                 + CombienDemandentLaMaterialisation()
                       .ToString(CultureInfo.InvariantCulture)
                 + ", T1 seul). L'ouvrage que RIEN ne definit est celui dont tout le monde"
                 + " demande l'absence. Trois territoires l'appellent « dispositif de"
                 + " limite de propriete » -- "
                 + string.Join(", ",
                     QuiDisent("dispositif de limite de propriete").ToArray())
                 + " -- et les dix autres « dispositif de raccordement au reseau"
                 + " public ».";
        }

        /// <summary>
        /// Ce qui a été cherché, et ce qui n'a pas été trouvé.
        /// </summary>
        public static string RienNeDefinitCeQueCEst()
        {
            return "ET RIEN NE DIT CE QUE C'EST. Le mot « dispositif » n'apparait PAS UNE"
                 + " SEULE FOIS dans les "
                 + PrescriptionsSansLeMot.Count.ToString(CultureInfo.InvariantCulture)
                 + " fichiers de arod-prescriptions -- "
                 + string.Join(", ", Tableau(PrescriptionsSansLeMot))
                 + ". Aucun bloc au gabarit, aucun repere metier, aucune entree dans"
                 + " bibliotheque_produits.json, aucun symbole au palettier. Le seul"
                 + " « dispositif » qui ait un arbre de codes de defauts dans tout le"
                 + " referentiel est le DISPOSITIF DE DESCENTE d'un regard -- echelons,"
                 + " crosse, crinoline, seize codes -- qui n'a rien a voir. C'est un"
                 + " homonyme, et il faut s'en garder.";
        }

        /// <summary>
        /// Ce que le dispositif EST, faute d'etre un ouvrage : un mot de menu deroulant.
        /// </summary>
        public static string UnMotDansUneListeDeroulante()
        {
            return "CE QUI EXISTE, C'EST UN MOT DANS UNE LISTE DEROULANTE."
                 + " vocabulaire_controle_arod.json tient les 34 listes des menus Word des"
                 + " trames de reference T1/T2/T10 -- « les valeurs standardisees que"
                 + " l'analyste choisit », dont tous les skills doivent piocher plutot que"
                 + " generer du texte libre. « dispositif » y figure EXACTEMENT UNE FOIS,"
                 + " comme l'une des "
                 + ListeDerouanteT10.Count.ToString(CultureInfo.InvariantCulture)
                 + " valeurs d'une liste propre a T10 : « "
                 + string.Join(" » / « ", Tableau(ListeDerouanteT10))
                 + " ». Le dispositif est donc un TERME QUE L'ANALYSTE CHOISIT quand ce"
                 + " qui materialise la limite n'est pas un regard -- pas un ouvrage avec"
                 + " une definition, une geometrie et un prix. C'est pour cette raison que"
                 + " COTATION BOIte l'a tenu HORS du recogniseur : on ne reconnait pas sur"
                 + " un plan ce qui n'a pas de forme.";
        }

        /// <summary>
        /// Le defaut universel n'a pas de nom dans le vocabulaire des defauts.
        /// </summary>
        public const string LeDefautNaPasDeNom =
            "LE DEFAUT LE PLUS UNIVERSEL DU CONSTAT N'A PAS DE NOM. Le vocabulaire"
            + " controle tient une liste de TREIZE defauts standardises, commune aux trois"
            + " trames de reference, et c'est elle qui alimente le tableau III et les"
            + " conclusions. Un seul de ses treize membres appartient a cette famille :"
            + " « absence de regard de limite de propriete ». Il n'y a RIEN pour le"
            + " dispositif. Donc un « Oui » a la question que les treize territoires posent"
            + " tous n'a AUCUN libelle standardise pour devenir une ligne de rapport, et"
            + " l'analyste n'a que deux issues : ecrire du texte libre -- ce que le"
            + " vocabulaire controle interdit -- ou le dire sous le nom du REGARD, qui"
            + " n'est pas ce qu'il a constate.";

        /// <summary>
        /// Le devis n'a pas de poste de dispositif : il escalade au regard.
        /// </summary>
        public const string LeDevisEscaladeAuRegard =
            "ET LE DEVIS ESCALADE AU REGARD. Le seul poste de cette famille est CoutRLP,"
            + " dont bordereau_type.md donne la designation exacte : « Creation de regard"
            + " de visite normalise de LIMITE DE PROPRIETE », unite u, avec sa composition"
            + " -- mini-tranchee, 1 regard, ml PP, raccordements, et un test d'etancheite"
            + " au forfait. Reparer un dispositif absent se chiffre donc comme la creation"
            + " d'un REGARD : le devis saute le barreau du milieu, parce qu'il n'existe"
            + " pas. Et ce poste porte deja un defaut signale ailleurs : bordereau_type.md"
            + " renvoie son prix a « l'entree regard ... limite de propriete de la feuille"
            + " Prix base », et cette entree N'EXISTE PAS -- prix_base.md ne tarife que"
            + " cinq regards, 30x30, 40x40, 60x60, 70x70 et F1000. Le prix du seul poste"
            + " de la famille est donc une reference morte, et c'est la seconde fois qu'il"
            + " faut le dire.";

        /// <summary>
        /// Deux longueurs pour un nom, et la correction que ca impose a BOIte.
        /// </summary>
        public const string DeuxLongueursPourUnNom =
            "DEUX LONGUEURS POUR LE MEME NOM, DANS LE MEME TERRITOIRE. La question"
            + " d'absence dit « dispositif de raccordement AU RESEAU PUBLIC ? » et celle de"
            + " non-etancheite dit « dispositif de raccordement non etanche ? », sans la"
            + " queue. Les dix territoires concernes font les deux. CORRIGE DANS COTATION"
            + " BOIte, qui posait ses quatre questions avec le nom long des deux cotes :"
            + " il lit maintenant le libelle exact de chaque question ici, parce que la"
            + " fidelite du vocabulaire est tout l'objet de ces deux modes.";

        /// <summary>T10 ne demande aucune etancheite, et demande autre chose.</summary>
        public static string T10NeDemandePasLEtancheite()
        {
            return "T10 EST LE SEUL TERRITOIRE SANS AUCUNE QUESTION D'ETANCHEITE dans ce"
                 + " constat -- ni sur l'ouvrage, ni sur le dispositif. Ce n'est pas un"
                 + " trou de releve : il les remplace par "
                 + LesQuatreDeT10.Count.ToString(CultureInfo.InvariantCulture)
                 + " questions de FONCTIONNEMENT -- "
                 + string.Join(" ", Tableau(LesQuatreDeT10))
                 + " Deux d'entre elles sont deja tranchees ailleurs : la separation EU/EP"
                 + " par COTATION BPE, et le te de degorgement par COTATION PIed, qui avait"
                 + " etabli qu'aucun bloc ne le distingue d'un te de visite. La derniere"
                 + " exige la cote de fil d'eau qu'aucun attribut ne porte.";
        }

        /// <summary>Le troisieme barreau est propre a T1.</summary>
        public static string LaMaterialisationEstPropreAT1()
        {
            return "LE TROISIEME BARREAU N'EXISTE QUE CHEZ T1. « Absence de"
                 + " materialisation de la limite public privee ? » -- Q019 au modele"
                 + " canonique -- est posee par "
                 + CombienDemandentLaMaterialisation()
                       .ToString(CultureInfo.InvariantCulture)
                 + " territoire sur "
                 + CombienDemandentLAbsence().ToString(CultureInfo.InvariantCulture)
                 + ". C'est le barreau le plus faible de l'echelle : plus rien du tout ne"
                 + " marque la frontiere privee/publique. Ailleurs l'echelle n'a que deux"
                 + " barreaux, l'ouvrage et le dispositif, et comme ces deux-la sont des"
                 + " ALTERNATIVES, il n'y a chez les douze autres AUCUN recoupement"
                 + " possible entre les reponses. C'est pourquoi ce mode ne juge"
                 + " l'echelonnement que chez T1, et le dit partout ailleurs.";
        }

        /// <summary>Ce que le formulaire permet sans que ce soit coherent.</summary>
        public const string LaContradictionNestPasInterdite =
            "LE FORMULAIRE PERMET UNE COMBINAISON QUI NE PEUT PAS ETRE VRAIE. Q019 ne"
            + " porte que Q008 en exclusivite -- questions_canoniques.md, colonne M --,"
            + " donc « absence de materialisation de la limite » est declarable EN MEME"
            + " TEMPS qu'un regard present et qu'un dispositif present. Or un regard"
            + " materialise la limite : c'est ce qu'il EST. Ce mode le signale au lieu de"
            + " le refuser, parce que refuser serait ajouter une regle que le referentiel"
            + " n'ecrit pas. La difference entre les deux est tout l'ecart entre controler"
            + " et inventer.";

        /// <summary>
        /// La taxonomie le classe, mais ne le laisse pas taper.
        /// </summary>
        public const string LaTaxonomieLeRangeSansLeNommer =
            "LA TAXONOMIE LE CLASSE, MAIS NE LE LAISSE PAS TAPER. taxonomie_constats.py"
            + " est le moteur de classement partage par le generateur d'index et par le"
            + " resolveur d'article. Son constat regard_limite_propriete porte HUIT motifs"
            + " de question, dont « dispositif raccordement » et « dispositif limite"
            + " propriete » : les deux questions du dispositif tombent donc bien dans le"
            + " MEME constat que celles de l'ouvrage, ce qui confirme qu'il n'y a qu'un"
            + " constat et pas deux. Mais sa liste synonymes -- « les termes que"
            + " l'utilisateur peut taper en --constat » -- en compte SEPT, et « dispositif"
            + " de raccordement au reseau public » n'y est pas, quand « dispositif de"
            + " limite » y est. Consequence : l'index se construit juste, et une recherche"
            + " par le nom que DIX territoires sur treize emploient ne resout pas. A"
            + " signaler du cote du referentiel ; rien ici ne peut le corriger.";

        /// <summary>Ce qui est controle ailleurs.</summary>
        public const string HorsControle =
            "HORS CONTROLE ICI. Le compte des boites, la separativite, le diametre mini et"
            + " le prix sont dans COTATION BPE ; la presence et la position en aval dans"
            + " COTATION LIMite ; le mot du territoire et la grille des quatre questions"
            + " dans COTATION BOIte. Ce mode ne les refait pas. Ce qu'il apporte est d'une"
            + " autre nature : il etablit que le dispositif N'EST PAS UN OUVRAGE"
            + " CONTROLABLE, nomme les cinq consequences de ce vide -- pas de definition,"
            + " pas de bloc, pas de libelle de defaut, pas de poste de devis, pas de"
            + " synonyme tapable -- et juge le seul recoupement que l'echelle autorise.";

        /// <summary>Pourquoi ce mode ne dessine rien.</summary>
        public const string PourquoiAucunDessin =
            "AUCUN DESSIN, ET POUR UNE RAISON PLUS FORTE QUE D'HABITUDE : on ne dessine pas"
            + " ce qui n'a pas de forme. Les vingt-deux modes precedents ne dessinaient rien"
            + " parce que leur objet etait un controle et non une cote ; celui-ci ne"
            + " dessine rien parce que son objet n'a ni bloc, ni calque, ni geometrie, ni"
            + " definition. Le seul resultat qu'il produit est un CONSTAT SUR LE"
            + " REFERENTIEL, et c'est deja ce qu'on lui demande.";

        /// <summary>Le bilan.</summary>
        public static string Bilan(BilanDispositif bilan)
        {
            if (bilan == null) return "Aucun bilan.";
            string s = bilan.Boites.ToString(CultureInfo.InvariantCulture)
                     + " boite(s) de branchement sur "
                     + bilan.Ouvrages.ToString(CultureInfo.InvariantCulture)
                     + " ouvrage(s)";
            TerritoireDispositif t = Trouver(bilan.Territoire);
            if (t != null)
            {
                s += " " + Separateur + " " + t.Code + " demande l'absence sous « "
                   + t.NomPourLAbsence + " »";
                s += " " + Separateur + " non-etancheite "
                   + (string.IsNullOrEmpty(t.NomPourLaFuite)
                        ? "NON demandee" : "sous « " + t.NomPourLaFuite + " »");
            }
            if (bilan.Degre != DegreMaterialisation.NonControlable)
            {
                s += " " + Separateur + " degre atteint : " + NomDegre(bilan.Degre);
            }
            return s;
        }
    }
}
