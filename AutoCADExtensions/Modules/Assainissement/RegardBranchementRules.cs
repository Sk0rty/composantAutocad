using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using AutoCADExtensions.Modules.Canalisations;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// Le type du branchement — `questions_canoniques.md` Q004 / Q005 / Q007, que le
    /// questionnaire déclare **exclusifs deux à deux** (colonne M).
    /// </summary>
    public enum TypeBranchement
    {
        /// <summary>Non renseigné : c'est une donnée du dossier, pas du plan.</summary>
        Inconnu,
        /// <summary>Q004 — branchement ouvert (Art. 4.2.1).</summary>
        Ouvert,
        /// <summary>Q005 — branchement fermé, galerie visitable (Art. 4.2.2).</summary>
        Ferme,
        /// <summary>Q007 — branchement canalisé (Art. 4.2.3).</summary>
        Canalise
    }

    /// <summary>
    /// Le type du réseau **public** — Q001 / Q002, exclusifs. Il ne se lit pas sur le
    /// plan : `regles_conception.md` §7 dit qu'il « dépend du territoire ».
    ///
    /// **Troisième valeur ajoutée après le relevé des 33 constats.** Le questionnaire de
    /// **T2** pose une **troisième** question dans le même groupe d'exclusivité, sous le
    /// même ARTICLE 5.1 : « Réseau pseudo-séparatif ? ». Elle était **inatteignable** —
    /// <see cref="MotCle"/> rendait `null` hors des deux valeurs connues, donc l'invite
    /// n'offrait pas le mot et <see cref="ReseauDepuisMotCle"/> ne pouvait jamais la
    /// produire. Sur un plan T2 en pseudo-séparatif, l'opérateur n'avait que deux
    /// issues : **mal déclarer** le réseau, ou le laisser non renseigné — et le passage
    /// expliquait alors son silence par « le reseau public n'est pas renseigne », alors
    /// qu'il l'était.
    /// </summary>
    public enum ReseauPublic
    {
        /// <summary>Non renseigné.</summary>
        Inconnu,
        /// <summary>Q002 — réseau unitaire.</summary>
        Unitaire,
        /// <summary>Q001 — réseau séparatif.</summary>
        Separatif,
        /// <summary>
        /// Réseau **pseudo-séparatif** — la troisième question de T2, sous ARTICLE 5.1.
        /// Elle n'est **pas** Q001 : le jeu canonique T1 ne la contient pas, et aucune
        /// clé `Qxxx` ne lui est attribuée. Voir
        /// <see cref="DefinitionPseudoSeparatif"/>.
        /// </summary>
        PseudoSeparatif
    }

    /// <summary>Le compte de regards de branchement, confronté à l'attendu.</summary>
    public enum VerdictQuantite
    {
        /// <summary>Le réseau public n'est pas renseigné : aucun attendu.</summary>
        NonDeterminee,
        /// <summary>Aucun regard de branchement trouvé.</summary>
        Absent,
        /// <summary>Le compte est celui qu'on attend.</summary>
        Conforme,
        /// <summary>Moins que l'attendu — en séparatif, une seule antenne.</summary>
        Insuffisant,
        /// <summary>Plus que l'attendu.</summary>
        Excedentaire
    }

    /// <summary>La séparativité constatée à un regard de branchement.</summary>
    public enum VerdictSeparativite
    {
        /// <summary>Aucune nature lisible, ou un seul canal : rien à comparer.</summary>
        NonControlable,
        /// <summary>Une seule nature d'effluent arrive.</summary>
        Separe,
        /// <summary>EU et EP arrivent au MÊME regard.</summary>
        Melange
    }

    /// <summary>Le diamètre d'un canal du branchement, face au mini du questionnaire.</summary>
    public enum VerdictDiametre
    {
        /// <summary>Nature hors EU/EP, ou diamètre illisible.</summary>
        NonControlable,
        /// <summary>Au moins le mini.</summary>
        Conforme,
        /// <summary>Sous le mini.</summary>
        SousLeMini
    }

    /// <summary>Ce qu'un canal arrivant au regard de branchement a montré.</summary>
    public sealed class CanalDuBranchement
    {
        /// <summary>Repère de l'ouvrage, côté branchement.</summary>
        public string Repere;
        /// <summary>Nature de l'effluent.</summary>
        public PipeType Nature;
        /// <summary>Diamètre lu (mm), NaN si illisible.</summary>
        public double DiametreMm = double.NaN;
        /// <summary>La nature a-t-elle pu être lue ?</summary>
        public bool NatureLue;
    }

    /// <summary>Ce qu'un passage de contrôle du regard de branchement a trouvé.</summary>
    public sealed class BilanRegardBranchement
    {
        /// <summary>Ouvrages examinés.</summary>
        public int Ouvrages;
        /// <summary>Les repères reconnus comme regard de branchement.</summary>
        public List<string> Bpe = new List<string>();
        /// <summary>Les repères où EU et EP arrivent ensemble.</summary>
        public List<string> Melanges = new List<string>();
        /// <summary>Les canaux arrivant à un regard de branchement.</summary>
        public List<CanalDuBranchement> Canaux = new List<CanalDuBranchement>();
        /// <summary>Canaux dont la nature n'a pas pu être lue.</summary>
        public int CanauxSansNature;
        /// <summary>Côté du regard, en cm, quand il a pu être lu. NaN sinon.</summary>
        public double CoteCm = double.NaN;
    }

    /// <summary>
    /// Le REGARD DE BRANCHEMENT.
    ///
    /// **C'est le même ouvrage que le regard de limite de propriété, et le référentiel le
    /// dit trois fois.** `constat_article_index.md` range « regard de branchement » parmi
    /// les **synonymes déclencheurs** du constat « Regard de limite de propriété », avec
    /// « boîte de branchement », « regard de façade » et « rlp ». `bordereau_type.md` §
    /// `CoutRLP` définit le poste comme la « création/reprise du **regard de branchement**
    /// réglementaire en limite domaine privé/public ». Et `regles_conception.md` §6.1
    /// appelle le RLP « regard de façade ». Quatre noms, un ouvrage.
    ///
    /// Le plan, lui, le porte sous un cinquième : le bloc **`BPE`** — « branchement
    /// particulier à l'égout », calque `A600-ELEMENT ASSAINISSEMENT`, repère métier
    /// `Brchmt` / `Égout` (`logique_metier_plan_arod.md` §2.4, ✅ VÉRIFIÉ). Et
    /// `CoupeRules.EstLimiteProp` traite déjà `BPE` et `RLP` comme un seul type. D'où le
    /// mot-clé de ce passage : **`BPE`**, le nom que le gabarit emploie.
    ///
    /// **Ce passage n'est donc pas un doublon de `COTATION LIMite` : il contrôle ce que
    /// LIMite avait laissé de côté, et il en corrige une affirmation.**
    ///
    /// ### 1. La précondition que LIMite ne posait pas
    ///
    /// Les cinq questions du RLP — Q015 à Q019, « non étanche », « absence », « absence de
    /// matérialisation » — ont toutes pour **parent `Q004=Oui`** : elles ne sont actives
    /// que si le branchement est **OUVERT**. Un branchement **fermé** (Q005, galerie
    /// visitable) relève de Q014, la rectilinéarité jusqu'à l'égout ; un branchement
    /// **canalisé** (Q007) de l'Art. 4.2.3. LIMite énonçait la prescription de présence
    /// sans cette condition. Elle y est maintenant, et le type est **demandé**, jamais
    /// supposé.
    ///
    /// ### 2. L'unicité était trop forte — correction
    ///
    /// LIMite disait : « le bordereau porte ce regard à l'unité, quantité 0 ou 1 : il n'y
    /// a qu'une limite », et comptait plusieurs RLP comme une anomalie. **C'est faux en
    /// séparatif.** Le « 1 regard » du bordereau est la quantité du **poste de devis**
    /// (créer un regard), pas un plafond par site. Et `regles_conception.md` §7 prescrit
    /// l'inverse : « en séparatif, prévoir **deux antennes (EU, EP) jusqu'aux regards de
    /// branchement distincts** ».
    ///
    /// Le corpus donne lui-même l'arbitrage, dans `conclusions_style.md` : « la
    /// séparativité des eaux est obligatoire **jusqu'au regard de limite de propriété**
    /// (réseau public unitaire) **ou jusqu'à l'égout** (réseau public séparatif) ». Donc
    /// l'attendu dépend du réseau PUBLIC : **1** en unitaire, **2 distincts** en
    /// séparatif. Le réseau public n'est pas sur le plan — il est demandé.
    ///
    /// Reste la tension avec **Q038**, « plus d'un branchement par copropriété ? »
    /// (Art. 5), dont le défaut est « Non ». En séparatif, deux branchements sont
    /// **prescrits** par §7 et **interrogés** par Q038. La tension est dite, pas tranchée
    /// en silence : voir <see cref="TensionQ038"/>.
    ///
    /// ### 3. La séparativité au regard — le contrôle vraiment nouveau
    ///
    /// Celui-là se calcule entièrement depuis le plan : chaque canal porte sa **nature**
    /// dans ses XData. Un regard de branchement qui reçoit **à la fois EU et EP** rompt la
    /// séparativité en amont de la limite — interdit dans les deux cas de figure, puisque
    /// la séparativité est due *au moins* jusqu'au RLP.
    ///
    /// ### 4. Les diamètres, et un désaccord
    ///
    /// Q009 et Q010 (parent `Q001=Oui`, donc séparatif) font du **Ø EU < 160 mm** et du
    /// **Ø EP < 200 mm** dans le branchement des anomalies. Ces deux seuils ne sont **pas**
    /// dans `regles_conception.md` : ils viennent du questionnaire T1, dont la règle de
    /// transposition conserve les libellés. Et ils entrent en désaccord avec la maison
    /// elle-même — voir <see cref="DesaccordDiametreEp"/>.
    ///
    /// ### 5. Le prix, et une référence cassée
    ///
    /// `bordereau_type.md` renvoie à « l'entrée `regard … limite de propriété` de la
    /// feuille `Prix base` ». **Cette entrée n'existe pas.** Ce qui existe, ce sont quatre
    /// regards carrés tarifés sur les **neuf** du gabarit, et un « Tampon a sceller ».
    /// Voir <see cref="ReferenceDePrixCassee"/> et <see cref="TamponHermetiqueNonTarife"/>.
    ///
    /// **Ce passage ne dessine rien**, quatorzième de suite.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class RegardBranchementRules
    {
        /// <summary>
        /// Diamètre mini des eaux usées dans le branchement : **160 mm** (Q009, Art. 4.1).
        /// </summary>
        public const double DiametreMiniEuMm = 160.0;

        /// <summary>
        /// Diamètre mini des eaux pluviales dans le branchement : **200 mm** (Q010,
        /// Art. 4.1). En désaccord avec `conclusions_style.md` — voir
        /// <see cref="DesaccordDiametreEp"/>.
        /// </summary>
        public const double DiametreMiniEpMm = 200.0;

        /// <summary>Attendu en réseau public unitaire : **un** regard de branchement.</summary>
        public const int QuantiteUnitaire = 1;

        /// <summary>
        /// Attendu en réseau public séparatif : **deux** regards distincts, un par nature
        /// (`regles_conception.md` §7).
        /// </summary>
        public const int QuantiteSeparatif = 2;

        /// <summary>
        /// La **seule** définition du pseudo-séparatif au corpus, relevée telle quelle
        /// dans `vocabulaire_controle_arod.json` (entrée n° 3, territoires `["T2"]`) :
        /// « eaux usées et eaux pluviales **issues de la voirie** mélangées ».
        ///
        /// La source écrit « de la voiries » — faute de frappe du référentiel, non
        /// reproduite ici ; c'est la seule retouche, le sens est intact.
        ///
        /// Le mélange y est donc le fait de la **voirie**, du côté **public**. Le corpus
        /// n'en tire **aucune** conséquence pour le branchement privatif : ni nombre de
        /// regards attendu, ni diamètre, ni portée de séparativité. Ce fichier n'en
        /// invente pas — voir <see cref="QuantiteDeterminable"/>.
        /// </summary>
        public const string DefinitionPseudoSeparatif =
            "eaux usees et eaux pluviales issues de la voirie melangees";

        /// <summary>
        /// Le **seul** territoire qui pose la question, sur treize : **T2** (Vallée Sud
        /// Grand Paris), ARTICLE 5.1, titré « SYSTÈME SÉPARATIF », chapitre
        /// « DISPOSITIONS GENERALES » (`constat_article_index.json`, constat
        /// `systeme_reseau`). Les douze autres n'offrent que les deux valeurs.
        /// </summary>
        public const string TerritoirePseudoSeparatif = "T2";

        /// <summary>Prix de revient du tampon à sceller : **73,17 EUR** (`prix_base.md`).</summary>
        public const double TamponAScellerEuro = 73.17;

        /// <summary>
        /// Prix de revient du regard rond **F1000** : **700 EUR**. Déclaré à part, et
        /// **jamais atteint depuis un côté en cm** : le gabarit n'a aucun regard rond, donc
        /// un `100x100` n'est pas un `F1000`.
        /// </summary>
        public const double RegardRondF1000Euro = 700.0;

        /// <summary>
        /// Coefficient des petites fournitures diverses : **+5 %**
        /// (`comprehension_devis_travaux.md`, étape 1).
        /// </summary>
        public const double PetitesFournitures = 1.05;

        /// <summary>
        /// Frais généraux sur Fourniture + Matériel : **×1,25** (étape 3). C'est le 1,25
        /// que `EssaisRules.LectureDesCouts` opposait au 1,20 des sous-traitants.
        /// </summary>
        public const double FgFournitureMateriel = 1.25;

        private const double Eps = 1e-9;

        /// <summary>
        /// Les quatre regards carrés tarifés, côté en cm → prix de revient (EUR), tels que
        /// `prix_base.md` les écrit (« Regard 30x30 Plq trot », etc.).
        /// </summary>
        public static readonly ReadOnlyCollection<double> CotesTarifeesCm =
            new ReadOnlyCollection<double>(new List<double> { 30.0, 40.0, 60.0, 70.0 });

        /// <summary>
        /// Les neuf côtés carrés relevés dans le gabarit (cf. `RegardCoteRules`) : cinq
        /// n'ont **aucun prix**.
        /// </summary>
        public static readonly ReadOnlyCollection<double> CotesDuGabaritCm =
            new ReadOnlyCollection<double>(new List<double>
            { 20.0, 30.0, 40.0, 50.0, 60.0, 70.0, 80.0, 100.0, 120.0 });

        /// <summary>Le mot-clé d'invite d'un type de branchement.</summary>
        public static string MotCle(TypeBranchement type)
        {
            switch (type)
            {
                case TypeBranchement.Ouvert: return "Ouvert";
                case TypeBranchement.Ferme: return "Ferme";
                case TypeBranchement.Canalise: return "Canalise";
                case TypeBranchement.Inconnu: return "Inconnu";
                default: return null;
            }
        }

        /// <summary>Le nom d'un type de branchement.</summary>
        public static string NomType(TypeBranchement type)
        {
            switch (type)
            {
                case TypeBranchement.Ouvert: return "branchement ouvert";
                case TypeBranchement.Ferme:
                    return "branchement ferme (galerie visitable)";
                case TypeBranchement.Canalise: return "branchement canalise";
                case TypeBranchement.Inconnu: return "type de branchement non renseigne";
                default: return null;
            }
        }

        /// <summary>L'article T1 du type, ou null hors des trois.</summary>
        public static string ArticleDuType(TypeBranchement type)
        {
            switch (type)
            {
                case TypeBranchement.Ouvert: return "Art. 4.2.1";
                case TypeBranchement.Ferme: return "Art. 4.2.2";
                case TypeBranchement.Canalise: return "Art. 4.2.3";
                default: return null;
            }
        }

        /// <summary>Le mot-clé d'invite d'un type de réseau public.</summary>
        public static string MotCle(ReseauPublic reseau)
        {
            switch (reseau)
            {
                case ReseauPublic.Unitaire: return "Unitaire";
                case ReseauPublic.Separatif: return "Separatif";
                // « PSeudo » et non « Pseudo » : l'abreviation AutoCAD est PS, distincte
                // du S de Separatif et du U d'Unitaire. Aucune collision dans l'invite.
                case ReseauPublic.PseudoSeparatif: return "PSeudo";
                case ReseauPublic.Inconnu: return "Inconnu";
                default: return null;
            }
        }

        /// <summary>Le nom d'un type de réseau public.</summary>
        public static string NomReseau(ReseauPublic reseau)
        {
            switch (reseau)
            {
                case ReseauPublic.Unitaire: return "reseau public unitaire";
                case ReseauPublic.Separatif: return "reseau public separatif";
                case ReseauPublic.PseudoSeparatif:
                    return "reseau public pseudo-separatif";
                case ReseauPublic.Inconnu: return "reseau public non renseigne";
                default: return null;
            }
        }

        /// <summary>
        /// Le type nommé par un mot-clé d'invite. Un mot-clé inconnu rend
        /// <see cref="TypeBranchement.Inconnu"/> : rien n'est supposé.
        /// </summary>
        public static TypeBranchement TypeDepuisMotCle(string motCle)
        {
            string m = (motCle ?? string.Empty).Trim();
            foreach (TypeBranchement t in new[] { TypeBranchement.Ouvert,
                                                  TypeBranchement.Ferme,
                                                  TypeBranchement.Canalise })
            {
                if (string.Equals(MotCle(t), m, StringComparison.OrdinalIgnoreCase))
                    return t;
            }
            return TypeBranchement.Inconnu;
        }

        /// <summary>
        /// Le réseau public nommé par un mot-clé d'invite. Inconnu par défaut.
        /// </summary>
        public static ReseauPublic ReseauDepuisMotCle(string motCle)
        {
            string m = (motCle ?? string.Empty).Trim();
            foreach (ReseauPublic r in new[] { ReseauPublic.Unitaire,
                                               ReseauPublic.Separatif,
                                               ReseauPublic.PseudoSeparatif })
            {
                if (string.Equals(MotCle(r), m, StringComparison.OrdinalIgnoreCase))
                    return r;
            }
            return ReseauPublic.Inconnu;
        }

        /// <summary>
        /// Les trois types sont exclusifs deux à deux (colonne M du questionnaire) :
        /// **exactement un** peut être coché. Témoin de cette exclusivité.
        /// </summary>
        public static bool ExclusiviteRespectee(bool ouvert, bool ferme, bool canalise)
        {
            int n = 0;
            if (ouvert) n++;
            if (ferme) n++;
            if (canalise) n++;
            return n == 1;
        }

        /// <summary>
        /// La famille de questions du regard de limite / de branchement (Q015 à Q019) est-
        /// elle **active** ? Son parent est `Q004=Oui` : **le branchement ouvert, et lui
        /// seul**. C'est la précondition que `COTATION LIMite` ne posait pas.
        /// </summary>
        public static bool FamilleRlpActive(TypeBranchement type)
        {
            return type == TypeBranchement.Ouvert;
        }

        /// <summary>
        /// Ce qui est contrôlé à la place, quand la famille du RLP n'est pas active. Null
        /// pour le branchement ouvert, où elle l'est.
        /// </summary>
        public static string ALaPlace(TypeBranchement type)
        {
            switch (type)
            {
                case TypeBranchement.Ferme:
                    return "Branchement FERME : la famille du regard de limite (Q015 a"
                         + " Q019) est INACTIVE, son parent etant Q004=Oui. Ce qui est"
                         + " interroge a la place, c'est Q014 -- « branchement non"
                         + " rectiligne jusqu'a l'egout ? », Art. 4.2 --, dont le parent"
                         + " est justement Q005=Oui. La rectilinearite se mesurerait sur"
                         + " le plan ; le trace du branchement en domaine PUBLIC n'y est"
                         + " generalement pas, mais ce passage disait qu'AUCUN CALQUE ne"
                         + " le portait, et ce n'est plus vrai : COTATION PUBlic bascule"
                         + " un trace sur " + CalquesArod.CanaPublic + ". Ce qui manque"
                         + " desormais, c'est le RELEVE, pas le calque.";
                case TypeBranchement.Canalise:
                    return "Branchement CANALISE : la famille du regard de limite (Q015 a"
                         + " Q019) est INACTIVE, son parent etant Q004=Oui. L'Art. 4.2.3"
                         + " le regit, et Q007 exclut Q004, Q005 et Q006 a la fois. Le"
                         + " referentiel ne developpe pas ce qu'il prescrit : le texte de"
                         + " l'article est a lire dans le reglement du territoire.";
                case TypeBranchement.Inconnu:
                    return "TYPE DE BRANCHEMENT NON RENSEIGNE. La famille du regard de"
                         + " limite (Q015 a Q019) a pour parent Q004=Oui : sans le type,"
                         + " on ne sait pas si elle est active. Le compte et la"
                         + " separativite restent dits ; la CONFORMITE de la presence,"
                         + " non. Ouvert / Ferme / Canalise est une donnee du DOSSIER.";
                default: return null;
            }
        }

        /// <summary>
        /// Le nombre de regards de branchement attendus : **1** en unitaire, **2** en
        /// séparatif, **0** quand le réseau public n'est pas renseigné — et 0 veut alors
        /// dire « pas d'attendu », non « aucun ».
        ///
        /// **Le pseudo-séparatif rend 0 lui aussi, et par une raison tout autre.** Le cas
        /// est écrit en clair plutôt que laissé au `default` : `regles_conception.md` §7
        /// ne chiffre l'attendu que pour deux types de réseau, et
        /// `vocabulaire_controle_arod.json` ne fait que **définir** le troisième. Aucune
        /// source ne dit si un pseudo-séparatif attend une antenne comme l'unitaire ou
        /// deux comme le séparatif, et ce passage **ne choisit pas** : il le dit.
        /// </summary>
        public static int QuantiteAttendue(ReseauPublic reseau)
        {
            switch (reseau)
            {
                case ReseauPublic.Unitaire: return QuantiteUnitaire;
                case ReseauPublic.Separatif: return QuantiteSeparatif;
                case ReseauPublic.PseudoSeparatif: return 0;
                default: return 0;
            }
        }

        /// <summary>
        /// Le corpus fixe-t-il un attendu sous ce réseau ? Faux pour `Inconnu` **et** pour
        /// `PseudoSeparatif` — deux zéros qui ne disent pas la même chose, ce que
        /// <see cref="PourquoiPasDAttendu"/> sépare.
        /// </summary>
        public static bool QuantiteDeterminable(ReseauPublic reseau)
        {
            return QuantiteAttendue(reseau) > 0;
        }

        /// <summary>
        /// Pourquoi il n'y a pas d'attendu sous ce réseau. Null quand il y en a un.
        ///
        /// Les deux cas étaient confondus : <see cref="ExplicationQuantite"/> expliquait
        /// tout zéro par « le type du reseau PUBLIC n'est pas sur le plan », ce qui est
        /// **faux** d'un pseudo-séparatif — il est renseigné, c'est le corpus qui se tait.
        /// </summary>
        public static string PourquoiPasDAttendu(ReseauPublic reseau)
        {
            if (QuantiteDeterminable(reseau)) return null;
            if (reseau == ReseauPublic.PseudoSeparatif)
            {
                return "AUCUN ATTENDU CHIFFRE EN PSEUDO-SEPARATIF, ET LE RESEAU EST"
                     + " POURTANT RENSEIGNE. C'est la troisieme question de T2 (ARTICLE"
                     + " 5.1), et le corpus ne la definit qu'en un endroit :"
                     + " vocabulaire_controle_arod.json, entree n. 3, « "
                     + DefinitionPseudoSeparatif + " ». Le melange y est le fait de la"
                     + " VOIRIE, du cote PUBLIC. regles_conception.md S7 ne chiffre"
                     + " l'attendu que pour l'unitaire (" + QuantiteUnitaire + ") et le"
                     + " separatif (" + QuantiteSeparatif + ") : rien ne dit lequel des"
                     + " deux vaut ici, et ce passage n'en choisit pas un. Le compte est"
                     + " DIT, pas juge -- et la question « combien de regards attendus en"
                     + " pseudo-separatif ? » est a trancher au reglement de T2.";
            }
            return "Le type du reseau PUBLIC n'est pas renseigne :"
                 + " regles_conception.md S7 dit qu'il « depend du territoire » et renvoie"
                 + " au reglement de l'EPT. Sans lui, le compte est dit mais pas juge.";
        }

        /// <summary>
        /// Le compte trouvé, face à l'attendu. Un compte négatif est traité comme zéro :
        /// un bilan ne plante pas sur une donnée absurde.
        /// </summary>
        public static VerdictQuantite JugerQuantite(int trouve, ReseauPublic reseau)
        {
            if (trouve < 0) trouve = 0;
            int attendu = QuantiteAttendue(reseau);
            if (attendu == 0)
                return trouve == 0 ? VerdictQuantite.Absent : VerdictQuantite.NonDeterminee;
            if (trouve == 0) return VerdictQuantite.Absent;
            if (trouve == attendu) return VerdictQuantite.Conforme;
            return trouve < attendu
                ? VerdictQuantite.Insuffisant : VerdictQuantite.Excedentaire;
        }

        /// <summary>Le nom d'un verdict de quantité.</summary>
        public static string NomVerdictQuantite(VerdictQuantite v)
        {
            switch (v)
            {
                case VerdictQuantite.Absent:
                    return "aucun regard de branchement";
                case VerdictQuantite.Conforme: return "compte conforme a l'attendu";
                case VerdictQuantite.Insuffisant: return "moins que l'attendu";
                case VerdictQuantite.Excedentaire: return "plus que l'attendu";
                case VerdictQuantite.NonDeterminee:
                    return "compte non confronte, faute de reseau public renseigne";
                default: return null;
            }
        }

        /// <summary>Ce que le verdict de quantité signifie. Null quand il se suffit.</summary>
        public static string ExplicationQuantite(VerdictQuantite v, ReseauPublic reseau)
        {
            switch (v)
            {
                case VerdictQuantite.Insuffisant:
                    return "En " + NomReseau(reseau) + ", regles_conception.md S7 prescrit"
                         + " DEUX antennes (EU, EP) jusqu'a des regards de branchement"
                         + " DISTINCTS. Une seule antenne releve soit d'un regard non"
                         + " dessine, soit d'une separativite non tenue jusqu'a l'egout.";
                case VerdictQuantite.Excedentaire:
                    return "Plus de regards que d'antennes attendues. A lever : un repere"
                         + " mal nomme, un doublon, ou deux parcelles sur un meme plan."
                         + " Ce n'est PAS en soi une anomalie reglementaire -- c'est"
                         + " l'affirmation que COTATION LIMite portait a tort, et que ce"
                         + " passage corrige.";
                case VerdictQuantite.NonDeterminee:
                    // CORRIGE AVEC L'AJOUT DU PSEUDO-SEPARATIF : ce cas expliquait TOUT
                    // compte non juge par un type « pas sur le plan ». C'etait faux du
                    // pseudo-separatif, ou le type est su et c'est le corpus qui se tait.
                    return PourquoiPasDAttendu(reseau);
                default: return null;
            }
        }

        /// <summary>
        /// Jusqu'où la séparativité est due, selon le réseau public
        /// (`conclusions_style.md`). Null si le réseau n'est pas renseigné.
        ///
        /// **Null aussi en pseudo-séparatif**, et volontairement : `conclusions_style.md`
        /// n'écrit la portée que pour les deux types qu'il connaît. Le null fait alors
        /// retomber <see cref="ExplicationMelange"/> sur son plancher — « au moins
        /// jusqu'au regard de limite de propriete » —, qui vaut dans **tous** les cas de
        /// figure. C'est la réponse prudente, pas une portée inventée.
        /// </summary>
        public static string SeparativiteJusquA(ReseauPublic reseau)
        {
            switch (reseau)
            {
                case ReseauPublic.Unitaire:
                    return "jusqu'au regard de limite de propriete";
                case ReseauPublic.Separatif: return "jusqu'a l'egout";
                case ReseauPublic.PseudoSeparatif: return null;
                default: return null;
            }
        }

        /// <summary>
        /// La séparativité à un regard, d'après les natures qui y arrivent. EU **et** EP
        /// au même regard rompent la séparativité, qui est due *au moins* jusqu'au RLP
        /// dans les deux cas de figure.
        ///
        /// `EauPotable` et `Reseau` ne comptent dans aucune des deux natures : un réseau
        /// général est traité en unitaire, et l'eau potable n'est pas un effluent.
        /// </summary>
        public static VerdictSeparativite Separativite(IEnumerable<PipeType> natures)
        {
            if (natures == null) return VerdictSeparativite.NonControlable;
            bool eu = false, ep = false;
            int n = 0;
            foreach (PipeType t in natures)
            {
                n++;
                if (t == PipeType.EauxUsees) eu = true;
                else if (t == PipeType.EauxPluviales) ep = true;
            }
            if (n == 0) return VerdictSeparativite.NonControlable;
            if (eu && ep) return VerdictSeparativite.Melange;
            if (eu || ep) return VerdictSeparativite.Separe;
            return VerdictSeparativite.NonControlable;
        }

        /// <summary>Ce que le mélange signifie. Null hors mélange.</summary>
        public static string ExplicationMelange(VerdictSeparativite v, ReseauPublic reseau)
        {
            if (v != VerdictSeparativite.Melange) return null;
            string jusqua = SeparativiteJusquA(reseau);
            string ou = jusqua == null
                ? "au moins jusqu'au regard de limite de propriete"
                : jusqua + " (" + NomReseau(reseau) + ")";
            return "EU ET EP ARRIVENT AU MEME REGARD DE BRANCHEMENT. La separativite est"
                 + " due " + ou + " : conclusions_style.md l'ecrit en clair, et"
                 + " regles_conception.md S7 interdit les ouvrages mixtes en separatif."
                 + " Le melange est donc constate EN AMONT de la limite, ce qui est"
                 + " interdit dans les deux cas de figure. C'est une ERREUR DE"
                 + " RACCORDEMENT, et la mise en conformite se preconise.";
        }

        /// <summary>
        /// Les deux questions de diamètre, Q009 et Q010, sont-elles **actives** ?
        ///
        /// **Ajouté par `COTATION EQUipement`, qui a trouvé la précondition manquante.**
        /// `questions_canoniques.md` donne à Q009 (« Diamètre EU &lt; 160 mm dans le
        /// branchement ? ») et à Q010 (« Diamètre EP &lt; 200 mm ») le parent
        /// **`Q001=Oui`** — réseau **séparatif**. Elles ne sont donc **pas posées** en
        /// unitaire, et c'est cohérent : en unitaire une seule conduite porte les deux
        /// natures, et un « diamètre EU » distinct d'un « diamètre EP » n'y a pas de sens.
        ///
        /// Ce passage citait pourtant Q009 et Q010 comme autorité des deux minima tout en
        /// les appliquant quel que soit le réseau — alors que le type est **déjà demandé**
        /// par <see cref="ReseauPublic"/>. En unitaire, le corpus ne fixe **aucun**
        /// minimum, et annoncer « Ø110 &lt; 160 mm » y serait appliquer un seuil qu'il
        /// n'établit pas.
        /// </summary>
        /// <remarks>
        /// Reste `== Separatif` apres l'ajout du **pseudo-separatif** : celui-ci n'est pas
        /// Q001, donc le parent de Q009 et Q010 n'y est pas satisfait non plus. Le verdict
        /// ne change pas ; c'est la RAISON qui le disait mal, voir
        /// <see cref="PourquoiPasDeDiametre"/>.
        /// </remarks>
        public static bool DiametresActifs(ReseauPublic reseau)
        {
            return reseau == ReseauPublic.Separatif;
        }

        /// <summary>
        /// Pourquoi le diamètre n'est pas jugé sous ce réseau. Null quand il l'est.
        /// </summary>
        public static string PourquoiPasDeDiametre(ReseauPublic reseau)
        {
            if (DiametresActifs(reseau)) return null;
            if (reseau == ReseauPublic.PseudoSeparatif)
            {
                return "DIAMETRES NON JUGES EN PSEUDO-SEPARATIF, ET CE N'EST PAS UN"
                     + " MANQUE NON PLUS. Q009 et Q010 ont pour parent Q001=Oui --"
                     + " reseau SEPARATIF (questions_canoniques.md, colonnes J/K/L). Or le"
                     + " pseudo-separatif N'EST PAS Q001 : c'est une TROISIEME question,"
                     + " exclusive des deux autres, que T2 pose seul sous son ARTICLE 5.1"
                     + " et que le jeu canonique T1 ne contient pas -- aucune cle Qxxx ne"
                     + " lui est attribuee. Le parent de Q009 et Q010 n'est donc pas"
                     + " satisfait, les deux questions ne sont pas posees, et le corpus ne"
                     + " fixe aucun minimum de remplacement.";
            }
            if (reseau == ReseauPublic.Unitaire)
            {
                return "DIAMETRES NON JUGES EN UNITAIRE, ET CE N'EST PAS UN MANQUE."
                     + " Q009 et Q010 ont pour parent Q001=Oui -- reseau SEPARATIF"
                     + " (questions_canoniques.md, colonnes J/K/L) : elles ne sont pas"
                     + " posees en unitaire. Et c'est coherent, puisqu'une seule conduite"
                     + " y porte les deux natures : un « diametre EU » distinct d'un"
                     + " « diametre EP » n'y a pas de sens. Le corpus ne fixe donc AUCUN"
                     + " minimum de diametre de branchement en unitaire, et ce passage"
                     + " n'en invente pas. CORRIGE PAR COTATION EQUipement : il citait"
                     + " Q009 et Q010 comme autorite tout en les appliquant quel que soit"
                     + " le reseau.";
            }
            return "DIAMETRES NON JUGES : le reseau public n'est pas renseigne, et Q009 et"
                 + " Q010 ont pour parent Q001=Oui -- reseau separatif. Sans le type, on ne"
                 + " sait pas si ces deux questions sont posees. Le type est une donnee du"
                 + " dossier, et l'invite le demande.";
        }

        /// <summary>
        /// Le diamètre mini d'une nature dans le branchement, ou NaN hors EU/EP.
        /// </summary>
        public static double DiametreMiniMm(PipeType nature)
        {
            switch (nature)
            {
                case PipeType.EauxUsees: return DiametreMiniEuMm;
                case PipeType.EauxPluviales: return DiametreMiniEpMm;
                default: return double.NaN;
            }
        }

        /// <summary>
        /// Le diamètre d'un canal du branchement, face au mini. NaN et diamètres nuls ou
        /// négatifs rendent <see cref="VerdictDiametre.NonControlable"/> : un diamètre
        /// illisible n'est pas un diamètre insuffisant.
        /// </summary>
        public static VerdictDiametre JugerDiametre(PipeType nature, double diametreMm)
        {
            double mini = DiametreMiniMm(nature);
            if (double.IsNaN(mini)) return VerdictDiametre.NonControlable;
            if (double.IsNaN(diametreMm) || double.IsInfinity(diametreMm)
                || diametreMm <= 0)
                return VerdictDiametre.NonControlable;
            return diametreMm + Eps < mini
                ? VerdictDiametre.SousLeMini : VerdictDiametre.Conforme;
        }

        /// <summary>
        /// Le libellé d'un canal sous le mini : `R3 EU Ø110 &lt; 160 mm`.
        /// Null quand le canal n'est pas sous le mini.
        /// </summary>
        public static string LibelleSousLeMini(CanalDuBranchement canal)
        {
            if (canal == null) return null;
            if (JugerDiametre(canal.Nature, canal.DiametreMm)
                != VerdictDiametre.SousLeMini) return null;
            string nature = canal.Nature == PipeType.EauxUsees ? "EU" : "EP";
            return (canal.Repere ?? "?") + " " + nature + " Ø"
                 + canal.DiametreMm.ToString("0.##", CultureInfo.InvariantCulture)
                 + " < " + DiametreMiniMm(canal.Nature)
                       .ToString("0.##", CultureInfo.InvariantCulture) + " mm";
        }

        /// <summary>
        /// Le prix de revient de fourniture du regard carré, pour un côté en cm. NaN quand
        /// ce côté n'est pas tarifé — **cinq des neuf** du gabarit ne le sont pas, et
        /// aucun prix n'est interpolé entre deux tailles.
        /// </summary>
        public static double PrixRegardEuro(double coteCm)
        {
            if (double.IsNaN(coteCm) || double.IsInfinity(coteCm)) return double.NaN;
            double c = Math.Round(coteCm, 2);
            if (Math.Abs(c - 30.0) < 1e-6) return 99.0;
            if (Math.Abs(c - 40.0) < 1e-6) return 100.0;
            if (Math.Abs(c - 60.0) < 1e-6) return 220.0;
            if (Math.Abs(c - 70.0) < 1e-6) return 480.0;
            return double.NaN;
        }

        /// <summary>Ce côté est-il tarifé ?</summary>
        public static bool CoteTarifee(double coteCm)
        {
            return !double.IsNaN(PrixRegardEuro(coteCm));
        }

        /// <summary>
        /// La fourniture du regard et de son tampon à sceller, en prix de REVIENT. NaN
        /// quand le côté n'est pas tarifé.
        /// </summary>
        public static double FournitureEuro(double coteCm)
        {
            double regard = PrixRegardEuro(coteCm);
            if (double.IsNaN(regard)) return double.NaN;
            return regard + TamponAScellerEuro;
        }

        /// <summary>
        /// Le facteur de la chaîne du classeur pour une **fourniture**, avant arrondi :
        /// petites fournitures ×1,05, FG sur FM ×1,25, aléas global ×1,05, marge en
        /// division /0,90 — soit **1,53125** exactement.
        ///
        /// Les deux derniers facteurs sont lus chez <see cref="EssaisRules"/>, qui les
        /// porte déjà : la chaîne est la même, seul le coefficient de frais généraux
        /// change (1,25 au lieu de 1,20).
        /// </summary>
        public static double FacteurFourniture()
        {
            return PetitesFournitures * FgFournitureMateriel * EssaisRules.Aleas
                 / (1.0 - EssaisRules.Marge);
        }

        /// <summary>
        /// Le prix de devis d'une fourniture : la chaîne, puis `ROUNDUP` à la dizaine.
        /// NaN si le revient est inconnu ou négatif.
        /// </summary>
        public static double PrixDevisEuro(double revientEuro)
        {
            if (double.IsNaN(revientEuro) || double.IsInfinity(revientEuro)
                || revientEuro < 0)
                return double.NaN;
            double brut = revientEuro * FacteurFourniture();
            return Math.Ceiling(brut / 10.0 - Eps) * 10.0;
        }

        /// <summary>
        /// Le bilan en une ligne. Le compte d'abord, puis ce qui a été lu.
        /// </summary>
        public static string Bilan(BilanRegardBranchement bilan)
        {
            if (bilan == null) return null;
            string s = bilan.Bpe.Count.ToString(CultureInfo.InvariantCulture)
                     + " regard(s) de branchement sur "
                     + bilan.Ouvrages.ToString(CultureInfo.InvariantCulture)
                     + " ouvrage(s)";
            if (bilan.Bpe.Count > 0) s += " : " + string.Join(", ", bilan.Bpe.ToArray());
            s += ", " + bilan.Canaux.Count.ToString(CultureInfo.InvariantCulture)
               + " canal(aux) y arrivant";
            if (bilan.CanauxSansNature > 0)
                s += ", " + bilan.CanauxSansNature.ToString(CultureInfo.InvariantCulture)
                   + " sans nature lisible";
            return s + ".";
        }

        /// <summary>
        /// Les quatre noms du même ouvrage, dits d'emblée : c'est ce qui justifie de
        /// déléguer la reconnaissance plutôt que d'en écrire une seconde.
        /// </summary>
        public const string QuatreNomsUnOuvrage =
            "QUATRE NOMS, UN OUVRAGE. constat_article_index.md range « regard de"
            + " branchement » parmi les SYNONYMES DECLENCHEURS du constat « regard de"
            + " limite de propriete », avec « boite de branchement » et « regard de"
            + " facade ». bordereau_type.md definit le poste CoutRLP comme la"
            + " « creation/reprise du REGARD DE BRANCHEMENT reglementaire en limite"
            + " domaine prive/public ». Et regles_conception.md S6.1 appelle le RLP"
            + " « regard de facade ». Le plan, lui, le porte sous le bloc BPE."
            + " La reconnaissance est donc DELEGUEE a celle de COTATION LIMite, qui"
            + " elle-meme delegue a CoupeRules.EstLimiteProp : une seule definition."
            + " COMPLETE PAR COTATION BOIte : ce passage NOMMAIT les quatre noms, mais le"
            + " delegue n'en reconnaissait qu'UN. « boite de branchement », « regard de"
            + " branchement » et « regard de facade » -- les trois que cette phrase cite --"
            + " laissaient la boite non comptee, donc le compte juge ici etait faux. Le"
            + " recogniseur en connait maintenant sept, et BoiteBranchementRules.LeRecogniseur"
            + "EnIgnoraitSix dit lesquels.";

        /// <summary>
        /// La précondition Q004=Oui, que `COTATION LIMite` ne posait pas.
        /// </summary>
        public const string LaPreconditionOubliee =
            "UNE PRECONDITION QUE COTATION LIMite NE POSAIT PAS. Les cinq questions du"
            + " regard de limite -- Q015 a Q019, « non etanche », « absence », « absence de"
            + " materialisation » -- ont toutes pour PARENT Q004=Oui"
            + " (questions_canoniques.md, colonnes J/K/L) : elles ne sont ACTIVES que si"
            + " le branchement est OUVERT. LIMite enoncait la prescription de presence"
            + " sans cette condition. Elle y est ici, et le type est DEMANDE, jamais"
            + " suppose -- c'est une donnee du dossier.";

        /// <summary>
        /// La correction de l'unicité annoncée par `COTATION LIMite`.
        /// </summary>
        public const string UniciteCorrigee =
            "CORRECTION D'UNE AFFIRMATION DE COTATION LIMite. Ce passage-la disait : « le"
            + " bordereau porte ce regard a l'unite, quantite 0 ou 1 : il n'y a qu'une"
            + " limite », et comptait plusieurs RLP comme une anomalie. C'EST FAUX EN"
            + " SEPARATIF. Le « 1 regard » du bordereau est la quantite du POSTE DE DEVIS"
            + " (creer un regard), pas un plafond par site -- et regles_conception.md S7"
            + " prescrit l'inverse : « en separatif, prevoir DEUX antennes (EU, EP)"
            + " jusqu'aux REGARDS DE BRANCHEMENT DISTINCTS ». L'attendu est donc 1 en"
            + " unitaire et 2 en separatif, et c'est le reseau PUBLIC qui tranche.";

        /// <summary>
        /// L'arbitrage que le corpus donne lui-même, et qui résout l'apparente
        /// contradiction.
        /// </summary>
        public const string OuSArreteLaSeparativite =
            "LE CORPUS DONNE LUI-MEME L'ARBITRAGE. conclusions_style.md l'ecrit dans une"
            + " conclusion de rapport reelle : « la separativite des eaux est obligatoire"
            + " JUSQU'AU REGARD DE LIMITE DE PROPRIETE (reseau public unitaire) OU"
            + " JUSQU'A L'EGOUT (reseau public separatif) ». En unitaire, les deux natures"
            + " peuvent donc se rejoindre AU regard ou apres lui -- d'ou un seul regard."
            + " En separatif, elles doivent rester separees jusqu'au bout -- d'ou deux"
            + " regards distincts. Les deux prescriptions ne se contredisaient pas : il"
            + " leur manquait le type du reseau public.";

        /// <summary>
        /// La tension entre Q038 et le §7, dite et non tranchée.
        /// </summary>
        public const string TensionQ038 =
            "TENSION SIGNALEE. Q038 demande « plus d'un branchement par copropriete ? »"
            + " (Art. 5), avec « Non » pour defaut : plus d'un branchement est donc une"
            + " anomalie a verifier. Mais en separatif, regles_conception.md S7 PRESCRIT"
            + " deux antennes jusqu'a des regards distincts. Les deux sont dans le"
            + " referentiel, et ce passage ne tranche pas : il compte, il confronte a"
            + " l'attendu du reseau public, et il nomme la question Q038 pour qu'elle soit"
            + " posee au reglement du territoire. Un branchement et deux regards de"
            + " branchement ne sont peut-etre pas la meme unite de compte -- le corpus ne"
            + " le dit pas.";

        /// <summary>
        /// Le désaccord sur le diamètre EP, dit et non tranché.
        /// </summary>
        public const string DesaccordDiametreEp =
            "DESACCORD SIGNALE SUR LE DIAMETRE EP. Q010 fait du Ø EP < 200 mm dans le"
            + " branchement une anomalie. Mais conclusions_style.md decrit QUATRE FOIS les"
            + " branchements -- EU comme EP -- en Ø160 comme le cas NORMAL : « les"
            + " branchements sont en Ø160 et les collecteurs en Ø200 », y compris sous le"
            + " titre « canalisations d'eaux pluviales ». Et le poste CoutRLP du devis"
            + " tarife du PP F110/F160, non du F200. Les deux seuils (160 EU, 200 EP) ne"
            + " sont pas dans regles_conception.md : ils viennent du questionnaire T1,"
            + " dont la regle de transposition conserve les libelles. Le verdict est donc"
            + " DIT avec sa source, et le desaccord avec la pratique de la maison est dit"
            + " avec lui. Trancher demande le reglement du territoire."
            + " COMPLETE PAR COTATION EQUipement : ces deux questions ont en outre un"
            + " PARENT que ce passage ignorait -- Q001=Oui, reseau SEPARATIF --, donc elles"
            + " ne sont meme pas posees en unitaire. Voir DiametresActifs.";

        /// <summary>
        /// La référence de prix cassée dans le bordereau.
        /// </summary>
        public const string ReferenceDePrixCassee =
            "REFERENCE DE PRIX CASSEE. bordereau_type.md renvoie, pour le poste du regard"
            + " de limite de propriete, a « l'entree « regard ... limite de propriete » de"
            + " la feuille Prix base ». CETTE ENTREE N'EXISTE PAS dans prix_base.md. Ce"
            + " qui existe, ce sont cinq lignes de regard -- 30x30 a 99 EUR, 40x40 a 100,"
            + " 60x60 a 220, 70x70 a 480, et un F1000 ROND a 700 -- plus « Tampon a"
            + " sceller » a 73,17 EUR. Le prix est donc reconstitue a partir des"
            + " composants, et l'ecart avec la reference est dit plutot que comble.";

        /// <summary>
        /// Cinq des neuf tailles du gabarit n'ont pas de prix.
        /// </summary>
        public const string CinqTaillesSansPrix =
            "CINQ DES NEUF TAILLES N'ONT PAS DE PRIX. Le gabarit porte neuf regards"
            + " CARRES -- 20, 30, 40, 50, 60, 70, 80, 100 et 120 cm de cote (releve DXF de"
            + " RegardCoteRules) -- et prix_base.md n'en tarife que QUATRE : 30, 40, 60,"
            + " 70. Rien n'est interpole entre deux tailles : un 50x50 rend « pas de"
            + " prix », pas une moyenne. Et le F1000 a 700 EUR est un regard ROND : le"
            + " gabarit n'en a aucun, donc un 100x100 n'est pas un F1000 et ne prend pas"
            + " son prix. A noter sans en conclure : le pas de 30x30 a 40x40 est de 1 EUR,"
            + " celui de 40x40 a 60x60 de 120.";

        /// <summary>
        /// Le tampon hermétique prescrit n'est pas au tarif.
        /// </summary>
        public const string TamponHermetiqueNonTarife =
            "LE TAMPON PRESCRIT N'EST PAS CELUI QUI EST TARIFE. regles_conception.md S6.1"
            + " exige un regard « de visite ET DE CURAGE ferme par TAMPON HERMETIQUE,"
            + " modele agree par le service », et bordereau_type.md decrit le poste comme"
            + " « terrassement local + regard normalise + raccordement + TAMPON FONTE »."
            + " Or prix_base.md ne tarife qu'un « Tampon a sceller » a 73,17 EUR, sans"
            + " dire ni fonte ni hermetique, et les lignes de regard portent « Plq trot »"
            + " -- une plaque de trottoir. AUCUN tampon hermetique agree n'est au tarif."
            + " Le prix calcule ici est donc celui d'un regard tampone, PAS celui d'un"
            + " regard conforme a S6.1. L'ecart est a chiffrer au devis, pas devine ici.";

        /// <summary>
        /// Ce que la chaîne de fourniture donne, et en quoi elle diffère de celle des
        /// sous-traitants.
        /// </summary>
        public static string ChaineDeFourniture()
        {
            return "LA CHAINE EST CELLE D'UNE FOURNITURE, PAS D'UNE SOUS-TRAITANCE :"
                 + " petites fournitures x" + Fmt(PetitesFournitures)
                 + ", frais generaux sur Fourniture+Materiel x" + Fmt(FgFournitureMateriel)
                 + ", aleas global x" + Fmt(EssaisRules.Aleas)
                 + ", marge en division / " + Fmt(1.0 - EssaisRules.Marge)
                 + " -- soit " + Fmt(FacteurFourniture()) + " exactement, contre "
                 + Fmt(EssaisRules.FacteurChaine()) + " pour un sous-traitant."
                 + " C'est le 1,25 contre 1,20 que EssaisRules.LectureDesCouts annoncait."
                 + " Un regard est une PIECE au sens de l'etape 1"
                 + " (comprehension_devis_travaux.md) : il ne subit donc pas le x1,1"
                 + " d'achat reserve aux canalisations vendues en barres.";
        }

        private static string Fmt(double v)
        {
            return v.ToString("0.#####", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Ce que le plan ne porte pas, et qui reste donc hors contrôle.
        /// </summary>
        public const string HorsControle =
            "HORS CONTROLE, ET DIT PLUTOT QUE COMBLE. (1) Le TYPE du branchement -- ouvert,"
            + " ferme, canalise -- est une donnee du dossier : il est demande. (2) Le TYPE"
            + " DU RESEAU PUBLIC l'est aussi, regles_conception.md S7 renvoyant au"
            + " reglement de l'EPT. (3) L'ETANCHEITE du regard (Q015, Q016) ne se lit pas"
            + " sur un plan : elle se constate a l'essai, et COTATION ESSais a deja dit que"
            + " le protocole NF EN 1610 n'est pas dans les sources. (4) La MATERIALISATION"
            + " de la limite public/prive (Q019) suppose la limite, qui n'est pas dessinee"
            + " -- c'est le refus de COTATION LIMite, et il tient. (5) La RECTILINEARITE"
            + " (Q014) demanderait le trace en domaine public, absent du gabarit. (6) La"
            + " SERVITUDE, quand un branchement vient d'une parcelle voisine"
            + " (conclusions_style.md), demande le cadastre.";

        /// <summary>Pourquoi ce passage ne dessine rien.</summary>
        public const string PourquoiAucunDessin =
            "CE PASSAGE NE DESSINE RIEN, quatorzieme de suite. Le regard de branchement est"
            + " DEJA dessine -- c'est le bloc BPE du gabarit -- et son etiquette est deja"
            + " posee par COTATION Regards. Ce qui manquait n'etait pas un trait, c'etait"
            + " la confrontation : le compte face a l'attendu du reseau public, et les"
            + " natures qui arrivent face a la separativite due. La seule non-conformite"
            + " que ce passage pourrait poser, l'absence du regard, est un LIBELLE du"
            + " vocabulaire controle : c'est le travail de DEFAUT.";
    }
}
