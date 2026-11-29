using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using AutoCADExtensions.Modules.Canalisations;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// Le type de raccordement lu dans un libellé de branchement ITV. C'est la seule
    /// trace de modification qu'un plan porte.
    /// </summary>
    public enum TypeRaccordement
    {
        /// <summary>Aucun type lisible dans le libellé.</summary>
        Illisible,
        /// <summary>
        /// Raccordement par piquage direct — et c'est le **défaut de l'app**,
        /// `BRANCH_TYPES[0]`, ce qui en affaiblit la valeur de preuve.
        /// </summary>
        PiquageDirect,
        /// <summary>Raccordement par culotte : la pièce moulée, posée avec la conduite.</summary>
        Culotte,
        /// <summary>Raccordement par culotte double.</summary>
        CulotteDouble,
        /// <summary>Raccordement par clips.</summary>
        Clips,
        /// <summary>Raccordement par carottage avec joint.</summary>
        CarottageJoint,
        /// <summary>Raccordement par carottage avec tulipe scellée.</summary>
        CarottageTulipe,
        /// <summary>Raccordement par selle (plaquette).</summary>
        Selle,
        /// <summary>Raccordement par regard non visitable.</summary>
        RegardNonVisitable
    }

    /// <summary>La force de la trace qu'un type de raccordement constitue.</summary>
    public enum ForceDeLaTrace
    {
        /// <summary>La pièce prévue, ou un type illisible : aucune trace.</summary>
        Aucune,
        /// <summary>
        /// Le **piquage direct** seul : un raccordement fait après coup, mais c'est le
        /// **défaut de l'app**, donc l'étiquette peut n'avoir jamais été relue.
        /// </summary>
        Faible,
        /// <summary>
        /// Les quatre autres techniques de reprise — clips, les deux carottages, selle.
        /// Personne ne les choisit par inadvertance.
        /// </summary>
        Forte
    }

    /// <summary>Ce que le plan peut dire de Q012.</summary>
    public enum VerdictModification
    {
        /// <summary>Aucun branchement lu : rien à classer.</summary>
        AucunBranchementLu,
        /// <summary>Tous les raccordements lus sont par culotte.</summary>
        AucuneTrace,
        /// <summary>
        /// Au moins un **piquage direct**, et rien de plus fort : trace **faible**, parce
        /// que c'est le défaut de l'app.
        /// </summary>
        TraceFaible,
        /// <summary>
        /// Au moins une reprise **délibérée** — clips, carottage, selle : trace
        /// **forte**, à soumettre. Jamais une non-conformité : l'événement et
        /// l'autorisation sont hors du dessin.
        /// </summary>
        TraceForte
    }

    /// <summary>Un branchement ITV lu sur le plan.</summary>
    public sealed class BranchementLu
    {
        /// <summary>Le libellé entier, tel qu'il est sur le calque des observations.</summary>
        public string Libelle;
        /// <summary>Le numéro lu, ou null.</summary>
        public string Numero;
        /// <summary>Le type de raccordement reconnu.</summary>
        public TypeRaccordement Type = TypeRaccordement.Illisible;
    }

    /// <summary>Ce que le plan donne sur les raccordements.</summary>
    public sealed class BilanModification
    {
        /// <summary>Annotations lues sur le calque des observations.</summary>
        public int Annotations;
        /// <summary>Les branchements reconnus.</summary>
        public List<BranchementLu> Branchements = new List<BranchementLu>();
    }

    /// <summary>
    /// **COTATION MODification** — le contrôle de la modification de la partie publique
    /// sans autorisation.
    ///
    /// ## Un événement, et le plan est un instantané
    ///
    /// Q012 — « Modification de la partie publique du branchement sans accord ? », défaut
    /// **Non**, **sans parent**, exclusivité **Q008**, **Art. 4.1 / Art. 10** — porte sur
    /// un **événement passé**, et sur une **autorisation** administrative. Un plan est un
    /// instantané : il ne voit ni l'un ni l'autre. Ce mode ne prétend donc pas répondre à
    /// Q012, et c'est la première chose qu'il dit.
    ///
    /// Ce qu'il fait, c'est lire la seule **trace** qu'un plan porte : le **type de
    /// raccordement** des branchements ITV. `conclusions_style.md` décrit le
    /// **raccordement par piquage direct** comme une anomalie, en toutes lettres —
    /// « raccordement par piquage direct **(non étanche)** » — là où la culotte est la
    /// pièce prévue, tarifée par diamètre au bordereau. Un piquage direct est donc le
    /// candidat lisible : une arrivée percée dans la conduite plutôt que raccordée par la
    /// pièce. Les trois types sont ceux de <see cref="BranchementRules.TypesRaccordement"/>,
    /// et le libellé que la commande `BRANCHEMENT` pose sur `A700-OBSERVATIONS` les porte.
    ///
    /// ## Q012 est la charnière entre deux articles
    ///
    /// Les trois questions **sans parent** de la section I se partagent deux articles, et
    /// Q012 est la seule à porter les deux :
    ///
    /// | Question | Article(s) |
    /// |---|---|
    /// | Q011 — équipement privatif | **Art. 4.1** |
    /// | **Q012 — modification de la partie publique** | **Art. 4.1 ET Art. 10** |
    /// | Q013 — défauts sur le branchement | **Art. 10** |
    ///
    /// Art. 4.1 est « interdiction d'équipement privé en partie publique » ; Art. 10 est
    /// « entretien partie publique ». Modifier sans accord relève des deux : ce qu'on y
    /// ajoute, et qui en répond ensuite.
    ///
    /// ## Et pour une fois, la majorité la pose
    ///
    /// Après trois questions propres à T1 — Q019, Q014, Q011 —, celle-ci est posée par
    /// **onze** des treize territoires de l'index, **mot pour mot**. C'est l'une des deux
    /// que les onze gardent quand ils laissent tomber celle de l'équipement.
    ///
    /// ## Deux sources, deux libellés
    ///
    /// Le modèle canonique écrit « Modification **de** la partie publique du branchement
    /// sans **accord** ? » ; l'index des constats écrit, pour les onze, « Modification
    /// **sur** la partie publique du branchement sans **autorisation** ? ». Deux
    /// différences dans un seul libellé — la préposition et le mot de l'acte. Les deux
    /// sont relevés, aucun n'est préféré en silence.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class ModificationPubliqueRules
    {
        /// <summary>Le libellé du modèle canonique, `questions_canoniques.md`.</summary>
        public const string LibelleCanonique =
            "Modification de la partie publique du branchement sans accord ?";

        /// <summary>Le libellé de l'index des constats, celui des onze territoires.</summary>
        public const string LibelleDeLIndex =
            "Modification sur la partie publique du branchement sans autorisation ?";

        /// <summary>Le libellé propre à T10, avec sa coquille telle quelle.</summary>
        public const string LibelleDeT10 =
            "Modification a effecteur sur le branchement ?";

        /// <summary>L'article du brouillon T3 pour Q012.</summary>
        public const string ArticleDuBrouillonT3 =
            "ARTICLE 18 -- Conditions de suppression ou de modification";

        /// <summary>
        /// Cellules « G » laissées à compléter dans le brouillon T3, dont celle de Q012.
        /// </summary>
        public const int CellulesACompleterT3 = 3;

        private const string Separateur = "·";
        private const int MaxVus = 6;

        /// <summary>
        /// Les deux articles que Q012 porte, et eux seuls. `questions_canoniques.md`
        /// l'écrit « Art. 4.1 / Art. 10 ».
        /// </summary>
        public static readonly ReadOnlyCollection<string> LesDeuxArticles =
            new ReadOnlyCollection<string>(new List<string>
            {
                "Art. 4.1 -- interdiction d'equipement prive en partie publique",
                "Art. 10 -- entretien partie publique"
            });

        /// <summary>
        /// Les onze territoires qui posent **la question** mot pour mot. Relevés dans
        /// `constat_article_index.json`, constat `branchement_defaut_modification`.
        ///
        /// **Corrigé par `COTATION DEFauts` : ce sont LE TEXTE et non la clé qu'ils
        /// partagent.** « Q012 » est le numéro du modèle canonique T1 ; il ne vaut hors de
        /// T1 que pour T3, dont l'onglet reprend les clés de T1 verbatim. T5 et T12, qui
        /// sont tous deux dans cette liste, ont leurs propres numérotations — voir
        /// <see cref="DefautsBranchementRules.LesClesNeSontPasPortables"/>.
        /// </summary>
        public static readonly ReadOnlyCollection<string> LesOnzeQuiLaPosent =
            new ReadOnlyCollection<string>(new List<string>
            {
                "T2", "T4", "T5", "T6", "T7", "T8", "T9", "T11", "T12", "CPS", "VGP"
            });

        /// <summary>
        /// Les trois questions de la section I qui n'ont aucun parent, avec leur article.
        /// Q012 est la seule a en porter deux.
        /// </summary>
        public static readonly ReadOnlyCollection<string> LaChaineDesTroisArticles =
            new ReadOnlyCollection<string>(new List<string>
            {
                "Q011 equipement privatif : Art. 4.1",
                "Q012 modification de la partie publique : Art. 4.1 ET Art. 10",
                "Q013 defauts sur le branchement : Art. 10"
            });

        /// <summary>Combien de territoires posent Q012. Compté, jamais écrit en dur.</summary>
        public static int CombienLaPosent() { return LesOnzeQuiLaPosent.Count; }

        /// <summary>
        /// Combien d'articles Q012 porte : **deux**, seule des trois sans parent.
        /// </summary>
        public static int CombienDArticles() { return LesDeuxArticles.Count; }

        /// <summary>
        /// Le type de raccordement lu dans un libellé de branchement. La reconnaissance
        /// s'appuie sur <see cref="BranchementRules"/>, qui porte les trois libellés, et
        /// la **double est testée avant la simple** : « raccordement par culotte double »
        /// contient « raccordement par culotte ».
        /// </summary>
        public static TypeRaccordement LireRaccordement(string texte)
        {
            string t = (texte ?? string.Empty);
            if (t.Length == 0) return TypeRaccordement.Illisible;
            string n = BoiteBranchementRules.SansAccent(t.ToLowerInvariant());

            // La DOUBLE avant la simple, et les deux CAROTTAGES avant rien : chaque
            // libelle long contient un libelle court. Le banc l'a atteste sur les huit.
            if (n.Contains(Normalise(BranchementRules.TypeCulotteDouble)))
                return TypeRaccordement.CulotteDouble;
            if (n.Contains(Normalise(BranchementRules.TypeCulotte)))
                return TypeRaccordement.Culotte;
            if (n.Contains(Normalise(BranchementRules.TypePiquage)))
                return TypeRaccordement.PiquageDirect;
            if (n.Contains("carottage avec tulipe"))
                return TypeRaccordement.CarottageTulipe;
            if (n.Contains("carottage avec joint"))
                return TypeRaccordement.CarottageJoint;
            if (n.Contains("par clips")) return TypeRaccordement.Clips;
            if (n.Contains("par selle")) return TypeRaccordement.Selle;
            if (n.Contains("regard non visitable"))
                return TypeRaccordement.RegardNonVisitable;
            return TypeRaccordement.Illisible;
        }

        /// <summary>
        /// Le type de l'un des huit libellés du référentiel, dans l'ordre de
        /// <see cref="BranchementRules.TypesRaccordement"/>. Sert au banc à prouver que
        /// les huit sont relus, et à personne d'autre.
        /// </summary>
        public static TypeRaccordement TypeDuRang(int rang)
        {
            if (rang < 0 || rang >= BranchementRules.TypesRaccordement.Count)
                return TypeRaccordement.Illisible;
            return LireRaccordement(BranchementRules.TypesRaccordement[rang]);
        }

        /// <summary>
        /// La **pièce moulée**, posée avec la conduite : les deux culottes. Elles sont
        /// tarifées par diamètre au bordereau, colonne « Branchement (simple) / double ».
        /// </summary>
        public static bool EstPieceMoulee(TypeRaccordement t)
        {
            return t == TypeRaccordement.Culotte
                || t == TypeRaccordement.CulotteDouble;
        }

        /// <summary>
        /// Une **reprise** : un raccordement fait dans une conduite déjà posée, en la
        /// perçant ou en s'y bridant — piquage, clips, les deux carottages, selle.
        ///
        /// **Le groupement est une LECTURE, pas une donnée du référentiel.** Les huit noms
        /// sont les siens ; il n'en donne aucun classement. Ce qui l'autorise est le sens
        /// des mots : on carotte, on pique, on bride une conduite **existante**, là où une
        /// culotte se pose **avec** la conduite. Et c'est précisément ce que « modifier »
        /// veut dire.
        /// </summary>
        public static bool EstReprise(TypeRaccordement t)
        {
            return t == TypeRaccordement.PiquageDirect
                || t == TypeRaccordement.Clips
                || t == TypeRaccordement.CarottageJoint
                || t == TypeRaccordement.CarottageTulipe
                || t == TypeRaccordement.Selle;
        }

        /// <summary>
        /// La force de la trace. Le piquage est à part : c'est une reprise, mais c'est
        /// **le défaut de l'app**, donc l'étiquette peut n'avoir jamais été relue.
        /// </summary>
        public static ForceDeLaTrace Force(TypeRaccordement t)
        {
            if (t == TypeRaccordement.PiquageDirect) return ForceDeLaTrace.Faible;
            return EstReprise(t) ? ForceDeLaTrace.Forte : ForceDeLaTrace.Aucune;
        }

        /// <summary>Combien des huit types sont des reprises. Compté.</summary>
        public static int CombienDeReprises()
        {
            int n = 0;
            for (int i = 0; i < BranchementRules.TypesRaccordement.Count; i++)
            {
                if (EstReprise(TypeDuRang(i))) n++;
            }
            return n;
        }

        private static string Normalise(string s)
        {
            return BoiteBranchementRules.SansAccent(
                (s ?? string.Empty).ToLowerInvariant());
        }

        /// <summary>
        /// Ce texte est-il un libellé de branchement ITV ? Le préfixe que
        /// <see cref="BranchementRules.Libelle"/> pose, accent compris ou non.
        /// </summary>
        public static bool EstLibelleDeBranchement(string texte)
        {
            string n = Normalise(texte).TrimStart();
            return n.StartsWith("branchement n", StringComparison.Ordinal);
        }

        /// <summary>
        /// Le numéro lu dans un libellé — `1a` dans « Branchement n°1a à 3h … ». Null si
        /// le libellé n'en porte pas.
        /// </summary>
        public static string LireNumero(string texte)
        {
            string t = (texte ?? string.Empty);
            int i = t.IndexOf("n°", StringComparison.Ordinal);
            if (i < 0)
            {
                i = Normalise(t).IndexOf("branchement n", StringComparison.Ordinal);
                if (i < 0) return null;
                i += "branchement n".Length;
            }
            else i += 2;

            int j = i;
            while (j < t.Length && (char.IsLetterOrDigit(t[j]))) j++;
            string num = t.Substring(i, j - i).Trim();
            return num.Length == 0 ? null : num;
        }

        /// <summary>Le type, en clair.</summary>
        public static string NomType(TypeRaccordement t)
        {
            switch (t)
            {
                case TypeRaccordement.PiquageDirect:
                    return "raccordement par piquage direct";
                case TypeRaccordement.Culotte: return "raccordement par culotte";
                case TypeRaccordement.CulotteDouble:
                    return "raccordement par culotte double";
                case TypeRaccordement.Clips: return "raccordement par clips";
                case TypeRaccordement.CarottageJoint:
                    return "raccordement par carottage avec joint";
                case TypeRaccordement.CarottageTulipe:
                    return "raccordement par carottage avec tulipe scellee";
                case TypeRaccordement.Selle:
                    return "raccordement par selle (plaquette)";
                case TypeRaccordement.RegardNonVisitable:
                    return "raccordement par regard non visitable";
                default: return "type de raccordement illisible";
            }
        }

        /// <summary>
        /// Ce type est-il une **trace candidate** de modification ? Toute reprise l'est —
        /// voir <see cref="EstReprise"/> —, et <see cref="Force"/> dit avec quelle force.
        /// `conclusions_style.md` appuie la lecture en décrivant le piquage direct « non
        /// étanche », là où la culotte est la pièce prévue et tarifée.
        /// </summary>
        public static bool EstTraceCandidate(TypeRaccordement t)
        {
            return EstReprise(t);
        }

        /// <summary>Combien de ces branchements sont d'un type donné.</summary>
        public static int Combien(IEnumerable<BranchementLu> lus, TypeRaccordement t)
        {
            if (lus == null) return 0;
            int n = 0;
            foreach (BranchementLu b in lus)
            {
                if (b != null && b.Type == t) n++;
            }
            return n;
        }

        /// <summary>Les numéros des branchements d'un type, pour les nommer.</summary>
        public static List<string> NumerosDe(IEnumerable<BranchementLu> lus,
                                             TypeRaccordement t)
        {
            List<string> l = new List<string>();
            if (lus == null) return l;
            foreach (BranchementLu b in lus)
            {
                if (b == null || b.Type != t) continue;
                string num = (b.Numero ?? string.Empty).Trim();
                if (num.Length > 0 && !l.Contains(num)) l.Add(num);
            }
            return l;
        }

        /// <summary>
        /// Le verdict. Il n'y en a **aucun** de non-conformité : le plus grave est
        /// « trace à soumettre ».
        /// </summary>
        public static VerdictModification Juger(IEnumerable<BranchementLu> lus)
        {
            if (lus == null) return VerdictModification.AucunBranchementLu;
            int total = 0, faibles = 0, fortes = 0;
            foreach (BranchementLu b in lus)
            {
                if (b == null) continue;
                total++;
                ForceDeLaTrace f = Force(b.Type);
                if (f == ForceDeLaTrace.Forte) fortes++;
                else if (f == ForceDeLaTrace.Faible) faibles++;
            }
            if (total == 0) return VerdictModification.AucunBranchementLu;
            if (fortes > 0) return VerdictModification.TraceForte;
            return faibles > 0 ? VerdictModification.TraceFaible
                               : VerdictModification.AucuneTrace;
        }

        /// <summary>Le nom du verdict.</summary>
        public static string NomVerdict(VerdictModification v)
        {
            switch (v)
            {
                case VerdictModification.AucuneTrace:
                    return "aucune reprise parmi les raccordements lus";
                case VerdictModification.TraceFaible:
                    return "des PIQUAGES DIRECTS -- trace FAIBLE, c'est le defaut de l'app";
                case VerdictModification.TraceForte:
                    return "des reprises DELIBEREES -- trace FORTE, a soumettre";
                default: return "aucun branchement lu sur le plan";
            }
        }

        /// <summary>Ce que le verdict veut dire, et surtout ce qu'il ne dit pas.</summary>
        public static string Explication(VerdictModification v)
        {
            switch (v)
            {
                case VerdictModification.TraceForte:
                    return "Au moins un raccordement est une REPRISE DELIBEREE -- clips,"
                         + " carottage avec joint ou avec tulipe scellee, selle. Ces"
                         + " techniques percent ou brident une conduite DEJA POSEE, et"
                         + " personne ne les choisit par inadvertance : contrairement au"
                         + " piquage, aucune n'est le defaut de l'app. C'est la trace la"
                         + " plus forte qu'un plan porte. Mais ce n'est PAS une reponse a"
                         + " Q012 : une reprise peut avoir ete autorisee, et elle peut"
                         + " etre en partie PRIVEE, ou l'article 4.1 ne s'applique pas."
                         + " L'evenement et l'autorisation sont tous deux hors du dessin.";
                case VerdictModification.TraceFaible:
                    return "Des raccordements par PIQUAGE DIRECT, et aucune reprise plus"
                         + " deliberee. conclusions_style.md decrit le piquage « non"
                         + " etanche » en toutes lettres, la ou la culotte est la piece"
                         + " prevue et tarifee par diametre au bordereau. Mais la trace est"
                         + " FAIBLE pour une raison precise : « raccordement par piquage"
                         + " direct » est le DEFAUT de l'app -- BRANCH_TYPES[0] --, donc"
                         + " l'etiquette peut n'avoir jamais ete relue par l'operateur. A"
                         + " verifier au rapport d'ITV avant d'en tirer quoi que ce soit.";
                case VerdictModification.AucuneTrace:
                    return "Aucune reprise : les raccordements lus sont par culotte, ou par"
                         + " regard non visitable. Attention a ce que ca ne prouve PAS : un"
                         + " branchement supprime ou devoye ne laisse AUCUNE annotation, et"
                         + " une modification propre, faite dans les regles de l'art, est"
                         + " par definition indiscernable d'un ouvrage d'origine. L'absence"
                         + " de trace n'est pas une absence de modification.";
                default:
                    return "Aucune annotation de branchement sur le calque des"
                         + " observations. Le plan ne porte donc aucun raccordement a"
                         + " classer -- ce qui peut vouloir dire qu'il n'y en a pas, ou que"
                         + " l'ITV n'a pas ete reportee. COTATION ITV juge cette"
                         + " couverture ; ce mode en depend.";
            }
        }

        /// <summary>Ce que ce mode ne pretend pas faire, et pourquoi.</summary>
        public const string UnEvenementEtUnInstantane =
            "Q012 PORTE SUR UN EVENEMENT ET SUR UNE AUTORISATION, ET UN PLAN EST UN"
            + " INSTANTANE. « Modification de la partie publique du branchement sans"
            + " accord ? » demande deux choses qu'un dessin ne porte pas : ce qui a ETE"
            + " FAIT, et s'il a ete AUTORISE. La premiere est historique, la seconde est"
            + " administrative. Ce mode ne pretend donc pas repondre a Q012, et c'est la"
            + " premiere chose qu'il dit. Ce qu'il fait est plus etroit et verifiable :"
            + " lire la seule TRACE qu'un plan porte, le type de raccordement des"
            + " branchements ITV, et nommer les piquages directs comme candidats. Un"
            + " candidat n'est pas un constat.";

        /// <summary>
        /// Le constat que le banc a fait surgir : huit types, et le plus suspect est le
        /// défaut.
        /// </summary>
        public static string HuitTypesEtLePlusSuspectEstLeDefaut()
        {
            return "HUIT TYPES DE RACCORDEMENT, ET LE PLUS SUSPECT EST LE DEFAUT DE L'APP."
                 + " BranchementRules.TypesRaccordement en porte "
                 + BranchementRules.TypesRaccordement.Count.ToString(
                       CultureInfo.InvariantCulture)
                 + ", dans l'ordre de BRANCH_TYPES, et trois seulement avaient une"
                 + " constante nommee. Les voici regroupes -- et LE GROUPEMENT EST UNE"
                 + " LECTURE, pas une donnee du referentiel, qui donne les huit noms sans"
                 + " aucun classement. PIECE MOULEE, posee avec la conduite et tarifee par"
                 + " diametre au bordereau : les deux culottes. REPRISE, faite dans une"
                 + " conduite DEJA POSEE en la percant ou en s'y bridant : "
                 + CombienDeReprises().ToString(CultureInfo.InvariantCulture)
                 + " types -- piquage direct, clips, carottage avec joint, carottage avec"
                 + " tulipe scellee, selle. PAR OUVRAGE : le regard non visitable. Ce qui"
                 + " autorise la lecture est le sens des mots : on carotte, on pique, on"
                 + " bride de l'EXISTANT -- et c'est precisement ce que « modifier » veut"
                 + " dire. MAIS le piquage direct est BRANCH_TYPES[0], le DEFAUT de"
                 + " l'app : une etiquette qui le porte peut n'avoir jamais ete relue."
                 + " Sa trace est donc FAIBLE, et les quatre autres reprises sont FORTES,"
                 + " parce que personne ne les choisit par inadvertance. Cette distinction"
                 + " est l'apport de ce mode, et c'est le banc qui l'a fait surgir : il"
                 + " avait pris les trois constantes nommees pour la liste entiere.";
        }

        /// <summary>La charnière entre les deux articles.</summary>
        public static string LaCharniereEntreDeuxArticles()
        {
            return "Q012 EST LA CHARNIERE ENTRE DEUX ARTICLES, SEULE DES TROIS SANS PARENT"
                 + " A EN PORTER "
                 + CombienDArticles().ToString(CultureInfo.InvariantCulture) + " : "
                 + string.Join(" ; ", Tableau(LaChaineDesTroisArticles))
                 + ". Art. 4.1 interdit l'equipement prive en partie publique ; Art. 10"
                 + " regit l'entretien de cette meme partie publique. Modifier sans accord"
                 + " releve des deux a la fois : ce qu'on y ajoute, et qui en repond"
                 + " ensuite. Q011 ne tient que le premier, Q013 que le second.";
        }

        /// <summary>Pour une fois, la majorite la pose.</summary>
        public static string PourUneFoisLaMajorite()
        {
            return "ET POUR UNE FOIS, LA MAJORITE LA POSE. Apres TROIS questions propres a"
                 + " T1 -- Q019 sur la materialisation, Q014 sur le rectiligne, Q011 sur"
                 + " l'equipement --, celle-ci est posee par "
                 + CombienLaPosent().ToString(CultureInfo.InvariantCulture)
                 + " des treize territoires de l'index, MOT POUR MOT : "
                 + string.Join(", ", Tableau(LesOnzeQuiLaPosent))
                 + ". C'est l'une des deux que les onze GARDENT quand ils laissent tomber"
                 + " celle de l'equipement. T10 fait exception avec son propre libelle, et"
                 + " T1 l'inclut dans ses sept questions. PRECISION APPORTEE PAR COTATION"
                 + " DEFauts : ce que ces onze partagent est LE TEXTE, pas la cle. « Q012 »"
                 + " est le numero du modele canonique T1, et il ne vaut hors de T1 que"
                 + " pour T3, seul onglet a reprendre les cles de T1 verbatim.";
        }

        /// <summary>Deux sources, deux libelles.</summary>
        public const string DeuxSourcesDeuxLibelles =
            "DEUX SOURCES, DEUX LIBELLES, ET DEUX DIFFERENCES DANS UN SEUL. Le modele"
            + " canonique de questions_canoniques.md ecrit « Modification DE la partie"
            + " publique du branchement sans ACCORD ? » ; l'index des constats ecrit, pour"
            + " les onze territoires, « Modification SUR la partie publique du branchement"
            + " sans AUTORISATION ? ». La preposition change, et le mot de l'acte aussi."
            + " Les deux sont releves ici, et aucun n'est prefere en silence -- c'est la"
            + " meme discipline que pour les quatre mots de la boite de branchement. Et"
            + " T10 ecrit encore autrement : « Modification a effecteur sur le"
            + " branchement ? », avec une coquille -- « a effecteur » pour « a effectuer »"
            + " -- reproduite telle quelle, parce qu'un releve ne corrige pas sa source.";

        /// <summary>Le brouillon T3, troisieme consequence, et la plus precise.</summary>
        public static string LeBrouillonT3TroisiemeFois()
        {
            return "LE BROUILLON T3, TROISIEME CONSEQUENCE, ET LA PLUS PRECISE."
                 + " maj_classeur_T3_T5.md dit de Q012 qu'elle « a R/S renseignes"
                 + " (ARTICLE 18) mais G laisse a completer (corps de l'article non recopie"
                 + " verbatim) ». Son article est donc IDENTIFIE -- "
                 + ArticleDuBrouillonT3 + " -- et son TEXTE ne l'est pas. Elle est l'une"
                 + " des " + CellulesACompleterT3.ToString(CultureInfo.InvariantCulture)
                 + " cellules G a completer de l'onglet, et la SEULE des trois a avoir deja"
                 + " son numero d'article : les deux autres, Q007 et Q023, n'ont aucun"
                 + " equivalent GPSO. Mieux : la liste des choses a faire par un humain la"
                 + " nomme explicitement -- « trancher Q007/Q023/Q012 ». C'est la troisieme"
                 + " fois que ce brouillon pese sur un controle, apres COTATION BOIte et"
                 + " COTATION EQUipement, et la premiere ou il nomme la question en"
                 + " attente.";
        }

        /// <summary>Le lien avec la suppression, que l'article de T3 revele.</summary>
        public const string ModifierEtSupprimerSontUnSeulArticle =
            "MODIFIER ET SUPPRIMER SONT UN SEUL ARTICLE, ET C'EST LE BROUILLON T3 QUI LE"
            + " MONTRE. Son article pour Q012 s'intitule « Conditions de SUPPRESSION OU DE"
            + " MODIFICATION » : les deux actes y sont traites ensemble. Et T10, qui pose"
            + " son propre libelle de modification, pose aussi dans la meme liste"
            + " « Suppression d'un branchement ? ». Consequence pour la lecture d'un plan :"
            + " un branchement SUPPRIME ne laisse rien -- ni bloc, ni annotation, ni"
            + " repere --, donc le dessin est aveugle a la moitie de l'article. Ce mode ne"
            + " lit que les raccordements PRESENTS.";

        /// <summary>Ce qui est controle ailleurs.</summary>
        public const string HorsControle =
            "HORS CONTROLE ICI. L'autorisation elle-meme, qui est une piece du dossier et"
            + " non du plan. L'evenement, qui est historique. La suppression d'un"
            + " branchement, qui ne laisse aucune trace. Ce qui se TROUVE en partie"
            + " publique est dans COTATION EQUipement, qui le classe par famille ; la"
            + " couverture des annotations d'ITV est dans COTATION ITV, dont ce mode depend"
            + " puisqu'il lit ses libelles ; et le compte des branchements au devis est"
            + " dans le poste « +1 raccordement de branchement (u) », que COTATION"
            + " RECTiligne a distingue de l'autre sens du mot « branchement ».";

        /// <summary>Pourquoi ce mode ne dessine rien.</summary>
        public const string PourquoiAucunDessin =
            "AUCUN DESSIN. Les annotations de branchement existent DEJA sur le calque des"
            + " observations : c'est la commande BRANCHEMENT qui les pose, et ce mode ne"
            + " fait que les RELIRE pour les classer. Y ajouter une mention serait doubler"
            + " ce qui est deja ecrit, et surtout ce serait poser sur le plan un constat de"
            + " modification non autorisee -- la chose meme que ce passage refuse de"
            + " conclure.";

        /// <summary>Le bilan.</summary>
        public static string Bilan(BilanModification bilan)
        {
            if (bilan == null) return "Aucun bilan.";
            string s = bilan.Branchements.Count.ToString(CultureInfo.InvariantCulture)
                     + " branchement(s) lu(s) sur "
                     + bilan.Annotations.ToString(CultureInfo.InvariantCulture)
                     + " annotation(s)";
            int fortes = 0;
            List<string> numsForts = new List<string>();
            foreach (BranchementLu b in bilan.Branchements)
            {
                if (b == null || Force(b.Type) != ForceDeLaTrace.Forte) continue;
                fortes++;
                string num = (b.Numero ?? string.Empty).Trim();
                if (num.Length > 0 && !numsForts.Contains(num)) numsForts.Add(num);
            }
            if (fortes > 0)
            {
                s += " " + Separateur + " "
                   + fortes.ToString(CultureInfo.InvariantCulture)
                   + " REPRISE(S) DELIBEREE(S)";
                if (numsForts.Count > 0) s += " : " + Liste(numsForts);
            }
            int piquages = Combien(bilan.Branchements, TypeRaccordement.PiquageDirect);
            if (piquages > 0)
            {
                s += " " + Separateur + " "
                   + piquages.ToString(CultureInfo.InvariantCulture)
                   + " piquage(s) direct(s)";
                List<string> nums = NumerosDe(bilan.Branchements,
                                              TypeRaccordement.PiquageDirect);
                if (nums.Count > 0) s += " : " + Liste(nums);
            }
            return s;
        }

        /// <summary>Une ligne par type présent, le piquage signalé comme candidat.</summary>
        public static List<string> LignesParType(BilanModification bilan)
        {
            List<string> lignes = new List<string>();
            if (bilan == null) return lignes;
            foreach (TypeRaccordement t in TousLesTypes())
            {
                int n = Combien(bilan.Branchements, t);
                if (n == 0) continue;
                List<string> nums = NumerosDe(bilan.Branchements, t);
                ForceDeLaTrace f = Force(t);
                lignes.Add(n.ToString(CultureInfo.InvariantCulture) + " " + NomType(t)
                         + (nums.Count > 0 ? " : " + Liste(nums) : "")
                         + (f == ForceDeLaTrace.Forte ? " (CANDIDAT FORT)"
                            : f == ForceDeLaTrace.Faible ? " (candidat faible)" : ""));
            }
            return lignes;
        }

        /// <summary>
        /// Les types dans l'ordre d'affichage : les reprises fortes d'abord, le piquage
        /// ensuite, puis ce qui n'est pas une trace. Sert au bilan et aux balayages.
        /// </summary>
        public static TypeRaccordement[] TousLesTypes()
        {
            return new[] { TypeRaccordement.Clips,
                           TypeRaccordement.CarottageJoint,
                           TypeRaccordement.CarottageTulipe,
                           TypeRaccordement.Selle,
                           TypeRaccordement.PiquageDirect,
                           TypeRaccordement.Culotte,
                           TypeRaccordement.CulotteDouble,
                           TypeRaccordement.RegardNonVisitable,
                           TypeRaccordement.Illisible };
        }

        private static string Liste(List<string> l)
        {
            if (l == null || l.Count == 0) return string.Empty;
            if (l.Count <= MaxVus) return string.Join(", ", l.ToArray());
            string[] vus = new string[MaxVus];
            l.CopyTo(0, vus, 0, MaxVus);
            return string.Join(", ", vus) + ", et "
                 + (l.Count - MaxVus).ToString(CultureInfo.InvariantCulture) + " autre(s)";
        }

        private static string[] Tableau(ReadOnlyCollection<string> l)
        {
            string[] t = new string[l.Count];
            for (int i = 0; i < l.Count; i++) t[i] = l[i];
            return t;
        }
    }
}
