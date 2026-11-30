using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// Les cinq questions du constat `anti_refoulement_contrebas`. Aucun territoire ne
    /// les pose toutes, sauf un.
    /// </summary>
    public enum QuestionDuReflux
    {
        /// <summary>Hors des cinq familles.</summary>
        Aucune,
        /// <summary>**A** — absence de dispositif anti-refoulement sous le niveau de la
        /// chaussée. Douze territoires, et T1 n'en est pas.</summary>
        Dispositif,
        /// <summary>**B** — présence d'un relevage pour les EU (`Q022`). Douze.</summary>
        Relevage,
        /// <summary>**C** — siphon ou appareil sanitaire en sous-sol (`Q036`). Douze,
        /// et la liste est celle que `COTATION SOL` a déjà écrite.</summary>
        SiphonEnSousSol,
        /// <summary>**D** — joint, té ou regard non étanche (`Q037`). Douze.</summary>
        JointNonEtanche,
        /// <summary>**E** — défaut d'étanchéité des canalisations intérieures. Deux,
        /// et c'est la question du constat n° 27, qui est VIDE dans l'index.</summary>
        EtancheiteInterieure
    }

    /// <summary>Ce que le plan peut répondre à l'une des cinq.</summary>
    public enum ReponseDuPlan
    {
        /// <summary>Le territoire ne pose pas cette question.</summary>
        NonPosee,
        /// <summary>Le plan porte ce qu'il faut, et le mode répond.</summary>
        LePlanRepond,
        /// <summary>Le plan pourrait répondre, mais la donnée manque sur CE dessin.</summary>
        DonneeAbsenteDuDessin,
        /// <summary>Aucun symbole au gabarit pour l'objet : le constat se fait sur site.</summary>
        AucunSymboleAuGabarit
    }

    /// <summary>Un territoire, son article, et les cinq questions qu'il pose ou non.</summary>
    public sealed class TerritoireReflux
    {
        public string Code;
        public string Article;
        public string Titre;
        /// <summary>Les familles posées, dans l'ordre A..E.</summary>
        public ReadOnlyCollection<QuestionDuReflux> Questions;
    }

    /// <summary>Ce que le mode a relevé sur un dessin.</summary>
    public sealed class BilanReflux
    {
        /// <summary>Niveaux déclarés par `ETAGE`.</summary>
        public int NiveauxDeclares;
        /// <summary>Niveaux sous la voirie — niveau négatif.</summary>
        public int NiveauxSousLaVoirie;
        /// <summary>Siphons de sol et grilles lus au plan.</summary>
        public int OuvragesDeSol;
        /// <summary>Annotations de fuite lues sur `A700`.</summary>
        public int AnnotationsDeFuite;
        /// <summary>
        /// Clapets anti-refoulement et postes de relevage lus au plan. **Ajouté quand
        /// les symboles sont entrés à la charte** : avant, ce compte n'existait pas,
        /// faute de bloc à compter.
        /// </summary>
        public int DispositifsDeRefoulement;
        public TerritoireReflux Territoire;
    }

    /// <summary>
    /// **Protection contre le reflux** — `COTATION ANTirefoulement`.
    ///
    /// Le constat `anti_refoulement_contrebas` : **treize** territoires, et **cinq**
    /// questions distinctes qu'aucun d'eux ne pose toutes — sauf **VGP**, le seul.
    ///
    /// **Ce que le relevé a donné, et c'est l'inverse de `CONtrebas`.** Là où le
    /// contrebas était rangé sous six intitulés d'article différents, celui-ci
    /// **converge** : **onze** des treize titres sont une variante de « ÉTANCHÉITÉ …
    /// PROTECTION CONTRE LE REFLUX ». Les deux exceptions sont T1, dont l'article 33 est
    /// titré « INSTALLATIONS SITUEES A UN NIVEAU INFERIEUR A CELUI DU RESEAU », et T5,
    /// dont l'article 2.5 est un générique « CARACTÉRISTIQUES TECHNIQUES ».
    ///
    /// **Et T1, dont le titre EST le sujet, ne pose pas la question du dispositif.** Son
    /// article nomme les installations situées sous le niveau du réseau, et c'est le
    /// **seul** des treize à ne pas demander s'il y a un dispositif anti-refoulement.
    /// Deuxième fois, après `ETUde`, que le modèle canonique est en défaut sur une
    /// question que douze territoires posent — voir
    /// <see cref="T1NePosePasLaQuestionDeSonTitre"/>.
    ///
    /// **La cinquième question est celle d'un constat vide.** « Défaut d'étanchéité des
    /// canalisations intérieures ? » est posée par CPS et VGP, et l'index porte un
    /// constat `etancheite_canalisations_interieures` avec **zéro** territoire et
    /// **zéro** question. La question existe, elle est rangée ailleurs — voir
    /// <see cref="LeConstatVingtSeptEstVide"/>.
    ///
    /// **Ce que le plan peut répondre.** Deux des cinq se lisent : le déclencheur du
    /// dispositif, par l'ÉTAGE (délégué à
    /// <see cref="ContrebasEgoutRules.JugerParLEtage"/>), et le joint non étanche, par
    /// les annotations de fuite (délégué à <see cref="TeVisiteRules.MotCleFuyard"/>).
    /// Une troisième est **déjà** répondue par `COTATION SOL`, dont la liste de douze
    /// territoires est réemployée telle quelle. Une quatrième — le **relevage** — ne se
    /// lisait pas quand ce fichier a été écrit, et se lit depuis que `COTATION SYMbole` a
    /// posé le poste de relevage et le clapet ; **ce fichier l'a donc dit, puis corrigé**,
    /// voir <see cref="LeRelevageEstEntreALaCharte"/>. La dernière ne se lira jamais :
    /// l'étanchéité est un résultat d'essai, pas un trait.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class AntiRefoulementRules
    {
        /// <summary>Les treize territoires posent le constat.</summary>
        public const int NbTerritoiresAuTotal = 13;

        /// <summary>La clé canonique du relevage.</summary>
        public const string CleDuRelevage = "Q022";

        /// <summary>La clé canonique du siphon en sous-sol.</summary>
        public const string CleDuSiphon = "Q036";

        /// <summary>La clé canonique du joint non étanche.</summary>
        public const string CleDuJoint = "Q037";

        /// <summary>
        /// Le libellé que dix territoires emploient mot pour mot, relevé tel quel.
        /// </summary>
        public const string LibelleCommunDuDispositif =
            "Absence de dispositif anti-refoulement (installations sous le niveau de la"
            + " chaussee) ?";

        /// <summary>
        /// Le mot que porte l'intitulé de onze articles sur treize : la convergence.
        /// </summary>
        public const string MotDesOnzeTitres = "REFLUX";

        /// <summary>
        /// Les treize territoires, relevés dans `constat_article_index.json`. Les
        /// familles sont celles que chaque territoire pose RÉELLEMENT, et non celles que
        /// le modèle canonique prévoit.
        /// </summary>
        public static readonly ReadOnlyCollection<TerritoireReflux> Territoires =
            new ReadOnlyCollection<TerritoireReflux>(new List<TerritoireReflux>
            {
                Terr("T1", "ARTICLE 33",
                     "INSTALLATIONS SITUEES A UN NIVEAU INFERIEUR A CELUI DU RESEAU",
                     QuestionDuReflux.Relevage, QuestionDuReflux.SiphonEnSousSol,
                     QuestionDuReflux.JointNonEtanche),
                Terr("T2", "ARTICLE 38", "ETANCHEITE ET PROTECTION CONTRE LE REFLUX",
                     QuestionDuReflux.Dispositif, QuestionDuReflux.Relevage,
                     QuestionDuReflux.SiphonEnSousSol, QuestionDuReflux.JointNonEtanche),
                Terr("T4", "ARTICLE 45", "ETANCHEITE ET PROTECTION CONTRE LE REFLUX",
                     QuestionDuReflux.Dispositif, QuestionDuReflux.Relevage,
                     QuestionDuReflux.SiphonEnSousSol, QuestionDuReflux.JointNonEtanche),
                Terr("T5", "ART 2.5", "CARACTERISTIQUES TECHNIQUES",
                     QuestionDuReflux.Dispositif, QuestionDuReflux.Relevage,
                     QuestionDuReflux.SiphonEnSousSol, QuestionDuReflux.JointNonEtanche),
                Terr("T6", "ARTICLE 47",
                     "ETANCHEITE DES INSTALLATIONS ET PROTECTION CONTRE LE REFLUX DES EAUX",
                     QuestionDuReflux.Dispositif, QuestionDuReflux.Relevage,
                     QuestionDuReflux.SiphonEnSousSol, QuestionDuReflux.JointNonEtanche),
                Terr("T7", "ARTICLE 56",
                     "ETANCHEITE DES INSTALLATIONS ET PROTECTION CONTRE LE REFLUX DES EAUX",
                     QuestionDuReflux.Dispositif, QuestionDuReflux.Relevage,
                     QuestionDuReflux.SiphonEnSousSol, QuestionDuReflux.JointNonEtanche),
                Terr("T8", "ARTICLE 49", "ETANCHEITE ET PROTECTION CONTRE LE REFLUX",
                     QuestionDuReflux.Dispositif, QuestionDuReflux.Relevage,
                     QuestionDuReflux.SiphonEnSousSol, QuestionDuReflux.JointNonEtanche),
                Terr("T9", "ARTICLE 53", "ETANCHEITE ET PROTECTION CONTRE LE REFLUX",
                     QuestionDuReflux.Dispositif, QuestionDuReflux.Relevage,
                     QuestionDuReflux.SiphonEnSousSol, QuestionDuReflux.JointNonEtanche),
                Terr("T10", "ARTICLE 45",
                     "ETANCHEITE DES INSTALLATIONS ET PROTECTION CONTRE LE REFLUX DES EAUX",
                     QuestionDuReflux.Dispositif, QuestionDuReflux.SiphonEnSousSol,
                     QuestionDuReflux.JointNonEtanche),
                Terr("T11", "ARTICLE 11.3", "ETANCHEITE ET PROTECTION CONTRE LE REFLUX",
                     QuestionDuReflux.Dispositif, QuestionDuReflux.Relevage,
                     QuestionDuReflux.SiphonEnSousSol, QuestionDuReflux.JointNonEtanche),
                Terr("T12", "ARTICLE 45",
                     "ETANCHEITE DES INSTALLATIONS ET PROTECTION CONTRE LE REFLUX DES EAUX",
                     QuestionDuReflux.Dispositif, QuestionDuReflux.Relevage,
                     QuestionDuReflux.SiphonEnSousSol, QuestionDuReflux.JointNonEtanche),
                Terr("CPS", "ARTICLE 51", "ETANCHEITE ET PROTECTION CONTRE LE REFLUX",
                     QuestionDuReflux.Dispositif, QuestionDuReflux.Relevage,
                     QuestionDuReflux.EtancheiteInterieure),
                Terr("VGP", "ARTICLE 29", "ETANCHEITE ET PROTECTION CONTRE LE REFLUX",
                     QuestionDuReflux.Dispositif, QuestionDuReflux.Relevage,
                     QuestionDuReflux.SiphonEnSousSol, QuestionDuReflux.JointNonEtanche,
                     QuestionDuReflux.EtancheiteInterieure)
            });

        private static TerritoireReflux Terr(string code, string article, string titre,
                                             params QuestionDuReflux[] questions)
        {
            return new TerritoireReflux
            {
                Code = code, Article = article, Titre = titre,
                Questions = new ReadOnlyCollection<QuestionDuReflux>(
                    new List<QuestionDuReflux>(questions))
            };
        }

        // ─────────────────────────────────────────────────────────────────────────────

        /// <summary>Le libellé d'une famille de questions. Null hors des six valeurs.</summary>
        public static string NomQuestion(QuestionDuReflux q)
        {
            switch (q)
            {
                case QuestionDuReflux.Dispositif:
                    return "absence de dispositif anti-refoulement sous la chaussee";
                case QuestionDuReflux.Relevage:
                    return "presence d'un relevage pour les EU (" + CleDuRelevage + ")";
                case QuestionDuReflux.SiphonEnSousSol:
                    return "siphon ou appareil sanitaire en sous-sol (" + CleDuSiphon + ")";
                case QuestionDuReflux.JointNonEtanche:
                    return "joint, te ou regard non etanche (" + CleDuJoint + ")";
                case QuestionDuReflux.EtancheiteInterieure:
                    return "defaut d'etancheite des canalisations interieures";
                case QuestionDuReflux.Aucune: return "aucune des cinq";
                default: return null;
            }
        }

        /// <summary>Les cinq familles, dans l'ordre A..E.</summary>
        public static QuestionDuReflux[] LesCinq()
        {
            return new[] { QuestionDuReflux.Dispositif, QuestionDuReflux.Relevage,
                           QuestionDuReflux.SiphonEnSousSol,
                           QuestionDuReflux.JointNonEtanche,
                           QuestionDuReflux.EtancheiteInterieure };
        }

        /// <summary>Combien de territoires posent cette famille.</summary>
        public static int CombienPosent(QuestionDuReflux q)
        {
            int n = 0;
            foreach (TerritoireReflux t in Territoires)
            {
                if (t.Questions.Contains(q)) n++;
            }
            return n;
        }

        /// <summary>Les codes des territoires qui posent cette famille.</summary>
        public static string[] QuiPose(QuestionDuReflux q)
        {
            List<string> l = new List<string>();
            foreach (TerritoireReflux t in Territoires)
            {
                if (t.Questions.Contains(q)) l.Add(t.Code);
            }
            return l.ToArray();
        }

        /// <summary>Le territoire d'un code, ou null. La casse est ignorée.</summary>
        public static TerritoireReflux Territoire(string code)
        {
            string c = (code ?? string.Empty).Trim();
            foreach (TerritoireReflux t in Territoires)
            {
                if (string.Equals(t.Code, c, StringComparison.OrdinalIgnoreCase)) return t;
            }
            return null;
        }

        /// <summary>Les codes des territoires qui posent les **cinq** familles.</summary>
        public static string[] QuiPoseLesCinq()
        {
            List<string> l = new List<string>();
            foreach (TerritoireReflux t in Territoires)
            {
                if (t.Questions.Count == LesCinq().Length) l.Add(t.Code);
            }
            return l.ToArray();
        }

        /// <summary>
        /// Combien d'intitulés d'article portent <see cref="MotDesOnzeTitres"/> : la
        /// convergence, comptée depuis la table et non écrite en dur.
        /// </summary>
        public static int CombienDeTitresConvergent()
        {
            int n = 0;
            foreach (TerritoireReflux t in Territoires)
            {
                if (t.Titre.Contains(MotDesOnzeTitres)) n++;
            }
            return n;
        }

        // ─────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Ce que le plan peut répondre, famille par famille, pour un territoire donné.
        /// Null pour <see cref="QuestionDuReflux.Aucune"/>.
        /// </summary>
        public static ReponseDuPlan Repondre(TerritoireReflux t, QuestionDuReflux q,
                                             BilanReflux bilan)
        {
            if (t != null && !t.Questions.Contains(q)) return ReponseDuPlan.NonPosee;
            switch (q)
            {
                case QuestionDuReflux.Dispositif:
                    // CORRIGE, pour la meme raison que le relevage juste dessous : ce
                    // commentaire disait « le DISPOSITIF, non -- aucun symbole de clapet
                    // au gabarit », et COTATION SYMbole pose le clapet depuis. Les DEUX
                    // moities se lisent maintenant : le declencheur a l'etage, le
                    // dispositif au symbole. Un clapet pose repond donc meme sans etage
                    // declare -- un dispositif vu est un dispositif vu.
                    if (bilan == null) return ReponseDuPlan.DonneeAbsenteDuDessin;
                    if (bilan.DispositifsDeRefoulement > 0)
                        return ReponseDuPlan.LePlanRepond;
                    if (bilan.NiveauxDeclares == 0)
                        return ReponseDuPlan.DonneeAbsenteDuDessin;
                    return ReponseDuPlan.LePlanRepond;
                case QuestionDuReflux.Relevage:
                    // CORRIGE : cette famille rendait AucunSymboleAuGabarit, et c'etait
                    // vrai quand ce fichier a ete ecrit. COTATION SYMbole a depuis pose
                    // le « Poste de relevage » et le « Clapet anti-refoulement » : la
                    // question se lit, et c'est le dessin qui a change, pas le reglement.
                    if (bilan == null) return ReponseDuPlan.DonneeAbsenteDuDessin;
                    return bilan.DispositifsDeRefoulement > 0
                        ? ReponseDuPlan.LePlanRepond
                        : ReponseDuPlan.DonneeAbsenteDuDessin;
                case QuestionDuReflux.SiphonEnSousSol:
                    if (bilan == null || bilan.OuvragesDeSol == 0)
                        return ReponseDuPlan.DonneeAbsenteDuDessin;
                    return ReponseDuPlan.LePlanRepond;
                case QuestionDuReflux.JointNonEtanche:
                    if (bilan == null) return ReponseDuPlan.DonneeAbsenteDuDessin;
                    return ReponseDuPlan.LePlanRepond;
                case QuestionDuReflux.EtancheiteInterieure:
                    return ReponseDuPlan.AucunSymboleAuGabarit;
                default: return ReponseDuPlan.NonPosee;
            }
        }

        /// <summary>Le nom d'une réponse du plan. Null hors des quatre valeurs.</summary>
        public static string NomReponse(ReponseDuPlan r)
        {
            switch (r)
            {
                case ReponseDuPlan.NonPosee: return "non posee par ce territoire";
                case ReponseDuPlan.LePlanRepond: return "le plan repond";
                case ReponseDuPlan.DonneeAbsenteDuDessin:
                    return "donnee absente de CE dessin";
                case ReponseDuPlan.AucunSymboleAuGabarit:
                    return "AUCUN SYMBOLE AU GABARIT -- constat sur site";
                default: return null;
            }
        }

        // ─────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// T1 ne pose pas la question de son propre titre. Le texte est produit tel quel.
        /// </summary>
        public static string T1NePosePasLaQuestionDeSonTitre()
        {
            return "T1 NE POSE PAS LA QUESTION DE SON PROPRE TITRE. Son ARTICLE 33 est"
                 + " titre « INSTALLATIONS SITUEES A UN NIVEAU INFERIEUR A CELUI DU"
                 + " RESEAU » -- le sujet meme du dispositif anti-refoulement -- et T1 est"
                 + " le SEUL des " + NbTerritoiresAuTotal.ToString(CultureInfo.InvariantCulture)
                 + " a ne pas demander si ce dispositif est la. Les "
                 + CombienPosent(QuestionDuReflux.Dispositif)
                       .ToString(CultureInfo.InvariantCulture) + " autres le demandent,"
                 + " dix mot pour mot. C'est la deuxieme fois, apres COTATION ETUde, que"
                 + " le modele canonique T1 n'est pas le sur-ensemble des territoires :"
                 + " transposer depuis T1 seul ferait manquer cette question a douze"
                 + " territoires sur treize.";
        }

        /// <summary>
        /// Le constat n° 27 de l'index est vide, et sa question est posée ailleurs.
        /// </summary>
        public static string LeConstatVingtSeptEstVide()
        {
            string[] qui = QuiPose(QuestionDuReflux.EtancheiteInterieure);
            return "LA CINQUIEME QUESTION EST CELLE D'UN CONSTAT VIDE. L'index porte un"
                 + " constat etancheite_canalisations_interieures avec ZERO territoire et"
                 + " ZERO question. Or « Defaut d'etancheite des canalisations"
                 + " interieures ? » est bel et bien posee, par " + qui.Length
                       .ToString(CultureInfo.InvariantCulture) + " territoires -- "
                 + string.Join(" et ", qui) + " --, et rangee ici, sous"
                 + " anti_refoulement_contrebas. Le constat n'est donc pas absent du"
                 + " corpus : il est mal classe. A corriger cote referentiel, ce passage"
                 + " ne peut que le signaler.";
        }

        /// <summary>
        /// La convergence des titres, à l'inverse du contrebas. Texte produit.
        /// </summary>
        public static string OnzeTitresConvergent()
        {
            return "ONZE TITRES SUR " + NbTerritoiresAuTotal.ToString(CultureInfo.InvariantCulture)
                 + " DISENT LA MEME CHOSE, ET C'EST L'INVERSE DU CONTREBAS."
                 + " " + CombienDeTitresConvergent().ToString(CultureInfo.InvariantCulture)
                 + " des treize intitules portent le mot « " + MotDesOnzeTitres + " » --"
                 + " « ETANCHEITE ET PROTECTION CONTRE LE REFLUX », avec ou sans « DES"
                 + " INSTALLATIONS » et « DES EAUX ». La ou COTATION CONtrebas trouvait"
                 + " SIX intitules pour une question, celui-ci en trouve DEUX exceptions"
                 + " seulement : T1, titre « INSTALLATIONS SITUEES A UN NIVEAU INFERIEUR"
                 + " A CELUI DU RESEAU », et T5, dont ART 2.5 est un generique"
                 + " « CARACTERISTIQUES TECHNIQUES ». Quand les titres convergent, le"
                 + " numero d'article reste le seul inconnu -- et il varie de ART 2.5 a"
                 + " ARTICLE 56.";
        }

        /// <summary>
        /// La famille que le plan ne peut **toujours pas** lire, et pourquoi.
        ///
        /// **Ce passage disait « DEUX DES CINQ », et il avait raison de le dire.** Le
        /// relevage n'avait alors aucun symbole au gabarit, et l'étanchéité n'en est pas
        /// un objet. `COTATION SYMbole` a depuis posé le « Poste de relevage » et le
        /// « Clapet anti-refoulement » : il n'en reste qu'**une**. Voir
        /// <see cref="LeRelevageEstEntreALaCharte"/>.
        /// </summary>
        public static string UneFamilleHorsDuPlan()
        {
            return "UNE DES CINQ NE SE LIT TOUJOURS PAS, ET ELLE NE SE LIRA JAMAIS."
                 + " L'ETANCHEITE n'est pas un objet mais un RESULTAT : elle se prouve"
                 + " par un essai -- NF EN 1610, dont COTATION ESSais dit deja que le"
                 + " protocole n'est pas aux sources -- et aucun trait ne la porte. Un"
                 + " plan peut montrer qu'un ouvrage FUIT, quand l'annotation est posee ;"
                 + " il ne peut jamais montrer qu'il est etanche. Aucun symbole n'y"
                 + " changerait rien, et c'est ce qui la distingue du relevage : le"
                 + " relevage MANQUAIT au gabarit, l'etancheite n'y a pas sa place.";
        }

        /// <summary>
        /// Le relevage est entré à la charte, et ce fichier avait dit le contraire.
        /// </summary>
        public static string LeRelevageEstEntreALaCharte()
        {
            return "LE RELEVAGE SE LIT DESORMAIS, ET CE PASSAGE AVAIT DIT LE CONTRAIRE."
                 + " Il ecrivait que « deux des cinq ne se lisent pas au plan » et que le"
                 + " relevage n'avait aucun symbole au gabarit : c'etait exact. COTATION"
                 + " SYMbole a depuis pose « "
                 + SymbolesConstatsRules.NomDuBloc(ObjetDeConstat.PosteDeRelevage)
                 + " » et « "
                 + SymbolesConstatsRules.NomDuBloc(
                       ObjetDeConstat.ClapetAntiRefoulement)
                 + " », et la famille " + CleDuRelevage + " passe donc de « aucun symbole"
                 + " au gabarit » a « le plan repond » -- des que l'un des deux est"
                 + " dessine. Ce n'est pas le reglement qui a change, c'est la charte :"
                 + " une question peut devenir controlable sans qu'un seul article bouge.";
        }

        /// <summary>
        /// Ce que le mode réemploie sans le réécrire. Le banc le prouve.
        /// </summary>
        public static string TroisReconnaissancesDeleguees()
        {
            return "TROIS LECTURES, AUCUNE REECRITE. Le declencheur du dispositif se lit"
                 + " a l'ETAGE, par ContrebasEgoutRules.JugerParLEtage, qui delegue"
                 + " lui-meme a EtageRules.NiveauDepuisNom -- un niveau negatif est sous"
                 + " la voirie. Les ouvrages de sol se reconnaissent par"
                 + " SiphonSolRules.EstOuvrageDeSol, et la liste des douze territoires"
                 + " qui interrogent le sous-sol est celle que COTATION SOL avait deja"
                 + " ecrite : SiphonSolRules.TerritoiresSousSol, reemployee telle quelle."
                 + " Les fuites se lisent par le mot-cle de TeVisiteRules, « "
                 + TeVisiteRules.MotCleFuyard + " », celui-la meme que COTATION DEFauts"
                 + " emploie. Et les DISPOSITIFS -- clapet, poste de relevage -- se"
                 + " reconnaissent par SymbolesConstatsRules.Objet, la charte etendue que"
                 + " COTATION SYMbole pose. Le banc verifie les quatre en passant par les"
                 + " deux voies.";
        }

        /// <summary>Le bilan en une ligne. Jamais null.</summary>
        public static string Bilan(BilanReflux b)
        {
            if (b == null) return "aucun bilan";
            return b.NiveauxDeclares.ToString(CultureInfo.InvariantCulture)
                 + " niveau(x) declare(s), dont "
                 + b.NiveauxSousLaVoirie.ToString(CultureInfo.InvariantCulture)
                 + " sous la voirie - "
                 + b.OuvragesDeSol.ToString(CultureInfo.InvariantCulture)
                 + " ouvrage(s) de sol - "
                 + b.AnnotationsDeFuite.ToString(CultureInfo.InvariantCulture)
                 + " annotation(s) de fuite"
                 + (b.Territoire == null ? string.Empty
                    : " (" + b.Territoire.Code + ", " + b.Territoire.Article + ")");
        }

        /// <summary>Pourquoi ce mode ne dessine rien.</summary>
        public static string PourquoiAucunDessin()
        {
            return "CE PASSAGE NE DESSINE RIEN. Des cinq questions, une n'a pas d'objet"
                 + " dessinable -- l'etancheite est un resultat d'essai --, une est deja"
                 + " repondue par COTATION SOL, et les trois autres se lisent sur ce qui"
                 + " est DEJA pose : les niveaux par ETAGE, les fuites par DEFAUT, les"
                 + " dispositifs par COTATION SYMbole. Le seul resultat propre a ce mode"
                 + " est un TABLEAU de ce que le territoire demande et de ce que le plan"
                 + " peut en dire, et un tableau se lit en console.";
        }
    }
}
