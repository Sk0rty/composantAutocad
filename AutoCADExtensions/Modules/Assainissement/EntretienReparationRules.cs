using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Un territoire et son article d'entretien, relevés verbatim.</summary>
    public sealed class TerritoireEntretien
    {
        /// <summary>Le code du territoire.</summary>
        public string Code;
        /// <summary>L'article, ou les articles : six territoires en citent plusieurs.</summary>
        public string Article;
        /// <summary>Le titre, verbatim et sans accents.</summary>
        public string Titre;
        /// <summary>La question, verbatim — l'espace avant le « ! » compris.</summary>
        public string Libelle;
    }

    /// <summary>Ce que le plan apporte à une obligation permanente.</summary>
    public enum VerdictEntretien
    {
        /// <summary>Le territoire ne pose pas la question.</summary>
        NonPosee,
        /// <summary>Posée, et rien au plan n'appelle d'entretien particulier.</summary>
        RienNeLAppelle,
        /// <summary>Posée, et le plan désigne des ouvrages ou des tronçons à entretenir.</summary>
        LePlanDesigneDesOuvrages
    }

    /// <summary>
    /// **`entretien_reparation`** — douze territoires, une seule question, et la
    /// quatrième fois que ce travail bute sur le **temps**.
    ///
    /// ## Ce que la question demande
    ///
    /// « Entretien et reparation ! » — c'est tout, et c'est un **point
    /// d'exclamation**, pas un point d'interrogation. Les douze territoires énoncent une
    /// **obligation permanente** du propriétaire ; aucun n'énonce un état à constater.
    ///
    /// Avec `mise_en_conformite`, c'est le second constat de l'index qui ne demande rien
    /// au dessin — mais pas de la même façon. `mise_en_conformite` est une
    /// **conclusion** : elle se déduit des défauts relevés. Celui-ci est une
    /// **obligation** : aucun état du plan ne la satisfait ni ne la viole. Un dessin
    /// montre un **état** ; l'entretien est un **acte**. C'est le même obstacle que la
    /// division de propriété de `NOMbre`, la vidange de `PIScine` et la modification du
    /// déversement de `MISe` — le quatrième, et le plus franc des quatre.
    ///
    /// ## Ce que ce fichier apporte quand même : l'article
    ///
    /// `EntretienRules.ObligationParTerritoire` disait, et c'était juste : « l'article
    /// dépend de la COMMUNE, donc du territoire, qui est une donnée du DOSSIER et non du
    /// dessin. Ce passage nomme l'obligation et dit où trouver l'article ; **il ne le
    /// choisit pas**. » Le mode `COTATION ENTretien` ne demande en effet pas le
    /// territoire. `COTATION REParation`, lui, le demande — et **choisit l'article**.
    /// C'est la seule chose vraiment nouvelle ici, et elle était annoncée.
    ///
    /// ## Deux détails du relevé
    ///
    /// - **Deux orthographes.** Dix territoires écrivent « Entretien et reparation **!**»
    ///   avec une espace avant le point d'exclamation ; **T1 et T10** l'écrivent sans.
    ///   Le relevé porte les deux, et ne les harmonise pas.
    /// - **T6 et T7 citent trois articles** chacun — `ARTICLE 26 / 40 / 47` et
    ///   `ARTICLE 33 / 48 / 56` —, les seuls du corpus à en citer trois pour une seule
    ///   question. Et **T12 les écrit à l'envers** : `ARTICLE 51 / 33`.
    ///
    /// ## Ce que le plan sait dire, et à qui il le délègue
    ///
    /// Rien n'est réécrit ici : le classement par besoin d'entretien vient de
    /// `EntretienRules`, l'auto-curage de `CurageRules`, les observations de `ItvRules`,
    /// les désordres chiffrables de `DefautsBranchementRules`. Ce mode les nomme et
    /// cite l'article ; il ne refait aucun de leurs calculs.
    ///
    /// **Ce passage ne dessine rien.** Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class EntretienReparationRules
    {
        /// <summary>
        /// La clé canonique de T1 : **Q034**, « Entretien et reparation ! (rappel,
        /// defaut « Toujours ») », `Art. 35 -- entretien des canalisations`.
        /// </summary>
        public const string CleCanonique = "Q034";

        /// <summary>
        /// La réponse par défaut de Q034 au questionnaire canonique :
        /// **« Toujours »** — et c'est la **seule** des quarante à la porter. Trente et
        /// une répondent « Non » par défaut, six « Oui », deux « inconnu ». Le
        /// référentiel dit donc de lui-même ce que ce fichier a conclu du libellé : la
        /// question n'attend pas une observation, elle énonce une obligation qui vaut
        /// en tout temps. Voir <see cref="LeSeulDefautToujours"/>.
        /// </summary>
        public const string DefautCanonique = "Toujours";

        /// <summary>Les territoires qui posent la question : **douze**.</summary>
        public const int NbQuiPosent = 12;

        /// <summary>Les territoires de l'index.</summary>
        public const int NbTerritoiresAuTotal = 13;

        /// <summary>La question, dans son orthographe la plus répandue : **dix**.</summary>
        public const string LibelleAvecEspace = "Entretien et reparation !";

        /// <summary>La question sans l'espace — **T1 et T10**, eux seuls.</summary>
        public const string LibelleSansEspace = "Entretien et reparation!";

        /// <summary>Le titre le plus partagé : **cinq** territoires.</summary>
        public const string TitreLePlusPartage = "ENTRETIEN ET REPARATION";

        /// <summary>Le relevé, verbatim.</summary>
        public static readonly ReadOnlyCollection<TerritoireEntretien> Territoires =
            new ReadOnlyCollection<TerritoireEntretien>(new List<TerritoireEntretien>
            {
                T("T1", "ARTICLE 35",
                  "ENTRETIEN ET RENOUVELLEMENT DES INSTALLATIONS INTERIEURES",
                  LibelleSansEspace),
                T("T2", "ARTICLE 47",
                  "REPARATIONS ET RENOUVELLEMENT DES INSTALLATIONS",
                  LibelleAvecEspace),
                T("T4", "ARTICLE 54", "ENTRETIEN ET RENOUVELLEMENT",
                  LibelleAvecEspace),
                T("T5", "ART 1.5 / 5.8", TitreLePlusPartage, LibelleAvecEspace),
                T("T6", "ARTICLE 26 / 40 / 47", TitreLePlusPartage, LibelleAvecEspace),
                T("T7", "ARTICLE 33 / 48 / 56", TitreLePlusPartage, LibelleAvecEspace),
                T("T8", "ARTICLE 28 / 42", TitreLePlusPartage, LibelleAvecEspace),
                T("T9", "ARTICLE 32 / 45", TitreLePlusPartage, LibelleAvecEspace),
                T("T10", "ARTICLE 53",
                  "ENTRETIEN, REPARATION  ET RENOUVELLEMENT DES INSTALLATIONS"
                  + " INTERIEURES",
                  LibelleSansEspace),
                T("T11", "ARTICLE 11.5", "OBLIGATION D'ENTRETIEN", LibelleAvecEspace),
                T("T12", "ARTICLE 51 / 33", "REPARATIONS ET RENOUVELLEMENT",
                  LibelleAvecEspace),
                T("VGP", "ARTICLE 42",
                  "ENTRETIEN, REPARATION ET MODIFICATION DES INSTALLATIONS PRIVEES",
                  LibelleAvecEspace)
            });

        /// <summary>Les modes auxquels ce constat délègue, sans rien recalculer.</summary>
        public static readonly ReadOnlyCollection<string> ModesQuiLePreparent =
            new ReadOnlyCollection<string>(new List<string>
            { "ENTretien", "CUrage", "ITV", "DEFauts" });

        private static TerritoireEntretien T(string c, string a, string t, string l)
        {
            return new TerritoireEntretien { Code = c, Article = a, Titre = t,
                Libelle = l };
        }

        /// <summary>Le territoire d'un code, ou null. La casse est ignorée.</summary>
        public static TerritoireEntretien Territoire(string code)
        {
            string k = (code ?? string.Empty).Trim();
            foreach (TerritoireEntretien t in Territoires)
            {
                if (string.Equals(t.Code, k, StringComparison.OrdinalIgnoreCase))
                    return t;
            }
            return null;
        }

        /// <summary>Ce territoire pose-t-il la question ?</summary>
        public static bool Pose(string code) { return Territoire(code) != null; }

        /// <summary>Combien de territoires partagent <see cref="TitreLePlusPartage"/>.</summary>
        public static int CombienPartagentLeTitre()
        {
            int n = 0;
            foreach (TerritoireEntretien t in Territoires)
            {
                if (t.Titre == TitreLePlusPartage) n++;
            }
            return n;
        }

        /// <summary>Les territoires qui écrivent la question sans l'espace.</summary>
        public static string[] SansLEspace()
        {
            List<string> l = new List<string>();
            foreach (TerritoireEntretien t in Territoires)
            {
                if (t.Libelle == LibelleSansEspace) l.Add(t.Code);
            }
            return l.ToArray();
        }

        /// <summary>Combien d'articles ce territoire cite pour cette seule question.</summary>
        public static int NbArticles(string code)
        {
            TerritoireEntretien t = Territoire(code);
            if (t == null) return 0;
            return t.Article.Split('/').Length;
        }

        /// <summary>Les territoires qui citent trois articles : **T6 et T7**.</summary>
        public static string[] QuiCitentTroisArticles()
        {
            List<string> l = new List<string>();
            foreach (TerritoireEntretien t in Territoires)
            {
                if (NbArticles(t.Code) >= 3) l.Add(t.Code);
            }
            return l.ToArray();
        }

        /// <summary>
        /// Le verdict. Il ne dit **pas** si l'entretien a été fait — rien au plan ne le
        /// dit — mais si le plan désigne quelque chose à entretenir. Les comptes
        /// négatifs sont traités comme nuls.
        /// </summary>
        public static VerdictEntretien Juger(string code, int ouvragesDesignes,
                                             int tronconsClasses)
        {
            if (!Pose(code)) return VerdictEntretien.NonPosee;
            int n = Math.Max(0, ouvragesDesignes) + Math.Max(0, tronconsClasses);
            return n > 0 ? VerdictEntretien.LePlanDesigneDesOuvrages
                         : VerdictEntretien.RienNeLAppelle;
        }

        /// <summary>Le nom d'un verdict.</summary>
        public static string NomVerdict(VerdictEntretien v)
        {
            switch (v)
            {
                case VerdictEntretien.LePlanDesigneDesOuvrages:
                    return "le plan designe des ouvrages a entretenir";
                case VerdictEntretien.RienNeLAppelle:
                    return "rien au plan n'appelle d'entretien particulier";
                default: return "question non posee par ce territoire";
            }
        }

        /// <summary>La ligne d'un territoire : son article et son titre.</summary>
        public static string Ligne(string code)
        {
            TerritoireEntretien t = Territoire(code);
            if (t == null) return null;
            return t.Code + " : " + t.Article + " (« " + t.Titre + " ») -- « "
                 + t.Libelle + " »";
        }

        // ─── Ce que le relevé oblige à dire ─────────────────────────────────────────

        /// <summary>L'obstacle, pour la quatrième fois, et le plus franc.</summary>
        public static string UnEtatPasUnActe()
        {
            return "UN DESSIN MONTRE UN ETAT ; L'ENTRETIEN EST UN ACTE. « Entretien et"
                + " reparation ! » se termine par un POINT D'EXCLAMATION, pas par un"
                + " point d'interrogation : les douze territoires enoncent une"
                + " OBLIGATION PERMANENTE du proprietaire, et aucun etat du plan ne la"
                + " satisfait ni ne la viole. C'est le quatrieme constat de ce travail"
                + " a buter sur le temps, apres la division de propriete de NOMbre, la"
                + " vidange de PIScine et la modification du deversement de MISe -- et"
                + " le plus franc des quatre, parce qu'il ne pretend pas se constater.";
        }

        /// <summary>Ce que ce mode ajoute, et qui avait été annoncé.</summary>
        public static string LArticleEtaitLeManque()
        {
            return "CE QUI MANQUAIT, C'ETAIT L'ARTICLE, ET C'ETAIT ECRIT."
                + " EntretienRules.ObligationParTerritoire disait que l'article depend"
                + " de la commune, donc du territoire, « une donnee du DOSSIER et non du"
                + " dessin », et que ce passage « nomme l'obligation et dit ou trouver"
                + " l'article ; il ne le choisit pas ». COTATION ENTretien ne demande en"
                + " effet pas le territoire. Celui-ci le demande, et choisit l'article"
                + " parmi les " + NbQuiPosent + " releves. C'est la seule chose"
                + " vraiment neuve ici.";
        }

        /// <summary>La différence avec l'autre constat qui ne se mesure pas.</summary>
        public static string ConclusionContreObligation()
        {
            return "DEUX CONSTATS NE DEMANDENT RIEN AU DESSIN, ET PAS DE LA MEME FACON."
                + " mise_en_conformite est une CONCLUSION : elle se deduit des defauts"
                + " releves, et COTATION MISe la deduit. entretien_reparation est une"
                + " OBLIGATION : elle ne se deduit de rien, parce qu'elle vaut en tout"
                + " temps et pour tout ouvrage. Le plan peut dire LESQUELS entretenir ;"
                + " il ne dira jamais si on les a entretenus.";
        }

        /// <summary>Les deux orthographes, relevées et non harmonisées.</summary>
        public static string DeuxOrthographes()
        {
            string[] sans = SansLEspace();
            return "DEUX ORTHOGRAPHES POUR UNE MEME QUESTION. "
                + (NbQuiPosent - sans.Length) + " territoires ecrivent « "
                + LibelleAvecEspace + " » avec une espace avant le point"
                + " d'exclamation, et " + sans.Length + " sans -- "
                + string.Join(", ", sans) + ". Le releve porte les deux telles quelles :"
                + " une question se cite, elle ne se corrige pas.";
        }

        /// <summary>Les territoires à trois articles, et celui qui les écrit à l'envers.</summary>
        public static string TroisArticlesPourUneQuestion()
        {
            return "T6 ET T7 CITENT TROIS ARTICLES CHACUN pour cette seule question --"
                + " ARTICLE 26 / 40 / 47 et ARTICLE 33 / 48 / 56 --, les seuls du corpus"
                + " a en citer trois. Et T12 les ecrit A L'ENVERS : ARTICLE 51 / 33. Ces"
                + " trois releves sont portes tels quels ; l'ordre d'un renvoi n'est pas"
                + " une donnee a normaliser.";
        }

        /// <summary>
        /// Le questionnaire canonique le dit avant nous, et autrement.
        /// </summary>
        public static string LeSeulDefautToujours()
        {
            return "LE QUESTIONNAIRE CANONIQUE LE DIT DEJA, ET AUTREMENT. Des quarante"
                + " questions de questions_canoniques.md, " + CleCanonique + " est la"
                + " SEULE dont la reponse par defaut soit « " + DefautCanonique
                + " » -- trente et une repondent « Non », six « Oui », deux"
                + " « inconnu ». Une question dont la reponse est toujours la meme"
                + " n'est pas une observation : c'est un rappel d'obligation, et le"
                + " referentiel l'avait ecrit dans une colonne avant que le libelle ne"
                + " le montre par son point d'exclamation.";
        }

        /// <summary>Ce qui est délégué, et à qui.</summary>
        public static string RienNEstRecalcule()
        {
            return "RIEN N'EST RECALCULE ICI. Le classement par besoin d'entretien vient"
                + " de COTATION ENTretien, l'auto-curage de COTATION CUrage, les"
                + " observations de COTATION ITV, les desordres chiffrables de COTATION"
                + " DEFauts, et les installations de pretraitement sont lues par les"
                + " symboles que COTATION SYMbole pose. Ce mode cite l'article et"
                + " rassemble ; il ne refait aucun de ces calculs, et n'invente aucune"
                + " frequence -- le referentiel n'en porte aucune.";
        }
    }
}
