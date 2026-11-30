using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Ce que le plan établit face à l'`ARTICLE 42` de CPS.</summary>
    public enum VerdictEtudeSol
    {
        /// <summary>Aucun dispositif de gestion EP au plan : la question n'a pas d'objet.</summary>
        AucunDispositifAuPlan,
        /// <summary>Un ouvrage d'infiltration est dessiné : l'étude devient exigible.</summary>
        InfiltrationLueEtudeExigible,
        /// <summary>Un bassin seul : il retient, et rien ne dit qu'il infiltre.</summary>
        RetentionSeuleRienNeDitQuElleInfiltre
    }

    /// <summary>
    /// **`etude_sol_infiltration`** — le constat que **CPS seul** pose, et la seule
    /// moitié de la question que le dessin puisse porter.
    ///
    /// ## La question, verbatim
    ///
    /// `ARTICLE 42`, « ETUDE DE SOL ET TESTS D'INFILTRATION » : « Absence d'etude de
    /// sol / test d'infiltration ? ». Un territoire sur treize, une seule question.
    ///
    /// ## Ce qui ne sera jamais au plan, et ce qui vient d'y entrer
    ///
    /// **L'étude est un document.** Une perméabilité mesurée, un rapport de sondage, un
    /// essai Porchet : rien de cela n'est un trait, et aucun symbole n'y changerait quoi
    /// que ce soit — c'est la même limite que pour `euind` ou `eaux_claires`.
    ///
    /// Mais la question a **deux termes**, et le second se dessine depuis aujourd'hui :
    /// l'étude n'est exigible que **parce qu'on infiltre**. Or l'ouvrage qui infiltre
    /// n'avait aucun symbole — `GrilleAvaloirRules` l'écrivait noir sur blanc dans son
    /// hors-contrôle : « le DISPOSITIF DE GESTION EP — bassin, noue, puits
    /// d'infiltration — qu'onze reglements demandent : aucun bloc, aucun calque ». La
    /// charte en porte trois désormais, et ce mode lit le **déclencheur** de
    /// l'obligation à défaut de sa réponse.
    ///
    /// ## Le bassin n'infiltre pas forcément
    ///
    /// Des trois nouveaux symboles, **deux seulement** rendent l'étude exigible. Un
    /// puits d'infiltration et une noue infiltrent par définition ; un **bassin de
    /// rétention** retient, et peut très bien se vider par un ajutage vers le réseau
    /// sans qu'une goutte entre dans le sol. Le compter déclencherait l'`ARTICLE 42`
    /// sur des plans qu'il ne vise pas, et ce fichier s'y refuse. Voir
    /// <see cref="LeBassinNInfiltrePasForcement"/>.
    ///
    /// ## Deux articles qui se suivent
    ///
    /// CPS pose `gestion_ep_parcelle` à l'`ARTICLE 40` (« PRINCIPE DE GESTION A LA
    /// SOURCE ») et celui-ci à l'`ARTICLE 42`. L'un impose le zéro rejet, l'autre
    /// demande de prouver que le sol l'accepte : **l'étude est la justification de
    /// l'ouvrage que l'article précédent exige**. C'est la seule paire de constats de
    /// l'index dont les deux articles se suivent chez le même territoire.
    ///
    /// **Ce passage ne dessine rien** — `COTATION SYMbole` pose les ouvrages.
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class EtudeSolRules
    {
        /// <summary>Le seul territoire qui pose la question.</summary>
        public const string LeSeulTerritoire = "CPS";

        /// <summary>L'article, verbatim.</summary>
        public const string Article = "ARTICLE 42";

        /// <summary>Le titre de l'article, verbatim.</summary>
        public const string Titre = "ETUDE DE SOL ET TESTS D'INFILTRATION";

        /// <summary>La question, verbatim.</summary>
        public const string Libelle = "Absence d'etude de sol / test d'infiltration ?";

        /// <summary>L'article voisin, qui exige l'ouvrage que celui-ci fait justifier.</summary>
        public const string ArticleVoisin = "ARTICLE 40";

        /// <summary>Le titre de l'article voisin, verbatim.</summary>
        public const string TitreVoisin = "PRINCIPE DE GESTION A LA SOURCE";

        /// <summary>Le constat de l'article voisin.</summary>
        public const string ConstatVoisin = "gestion_ep_parcelle";

        /// <summary>Les territoires qui posent le constat voisin : **onze**.</summary>
        public const int TerritoiresDuVoisin = 11;

        /// <summary>Les territoires de l'index.</summary>
        public const int NbTerritoiresAuTotal = 13;

        /// <summary>
        /// Les objets que la charte porte pour la gestion des eaux pluviales : les
        /// trois mots de la phrase des règlements, dans leur ordre.
        /// </summary>
        public static readonly ReadOnlyCollection<ObjetDeConstat> DispositifsDeGestionEp =
            new ReadOnlyCollection<ObjetDeConstat>(new List<ObjetDeConstat>
            {
                ObjetDeConstat.BassinRetention,
                ObjetDeConstat.Noue,
                ObjetDeConstat.PuitsInfiltration
            });

        /// <summary>
        /// Cet objet rend-il l'étude exigible ? Vrai pour ce qui **infiltre**, et pour
        /// cela seulement.
        /// </summary>
        public static bool DeclencheLEtude(ObjetDeConstat o)
        {
            return o == ObjetDeConstat.PuitsInfiltration || o == ObjetDeConstat.Noue;
        }

        /// <summary>
        /// Le verdict, depuis ce que le plan porte. Les comptes négatifs sont traités
        /// comme nuls : un compte absurde n'est pas un ouvrage.
        /// </summary>
        public static VerdictEtudeSol Juger(int puits, int noues, int bassins)
        {
            int infiltrants = Math.Max(0, puits) + Math.Max(0, noues);
            if (infiltrants > 0) return VerdictEtudeSol.InfiltrationLueEtudeExigible;
            if (Math.Max(0, bassins) > 0)
                return VerdictEtudeSol.RetentionSeuleRienNeDitQuElleInfiltre;
            return VerdictEtudeSol.AucunDispositifAuPlan;
        }

        /// <summary>Le nom d'un verdict.</summary>
        public static string NomVerdict(VerdictEtudeSol v)
        {
            switch (v)
            {
                case VerdictEtudeSol.InfiltrationLueEtudeExigible:
                    return "infiltration lue, etude exigible";
                case VerdictEtudeSol.RetentionSeuleRienNeDitQuElleInfiltre:
                    return "retention seule";
                default: return "aucun dispositif au plan";
            }
        }

        /// <summary>Ce que le verdict autorise à écrire, et rien de plus.</summary>
        public static string Explication(VerdictEtudeSol v)
        {
            switch (v)
            {
                case VerdictEtudeSol.InfiltrationLueEtudeExigible:
                    return "Le plan porte un ouvrage qui INFILTRE. L'ARTICLE 42 de CPS"
                        + " est donc engage, et la question « absence d'etude de sol /"
                        + " test d'infiltration ? » a desormais un objet au plan. La"
                        + " REPONSE, elle, est au dossier : une permeabilite mesuree,"
                        + " un sondage, un essai. Le plan dit qu'il FAUT l'etude, jamais"
                        + " qu'elle existe.";
                case VerdictEtudeSol.RetentionSeuleRienNeDitQuElleInfiltre:
                    return "Le plan porte un bassin de RETENTION et aucun ouvrage"
                        + " d'infiltration. Un bassin retient ; il peut se vider par un"
                        + " ajutage vers le reseau sans qu'une goutte entre dans le sol."
                        + " L'etude n'est donc pas engagee par ce seul dessin, et elle"
                        + " n'est pas ecartee non plus : le mode de vidange n'est pas"
                        + " une donnee du plan.";
                default:
                    return "Aucun dispositif de gestion EP au plan. La question reste"
                        + " posee par CPS, mais rien du dessin ne la declenche -- ce qui"
                        + " n'est pas une conformite : un plan sans dispositif peut etre"
                        + " un plan en defaut de l'ARTICLE 40, et c'est COTATION AValoir"
                        + " qui en traite.";
            }
        }

        // ─── Ce que le relevé oblige à dire ─────────────────────────────────────────

        /// <summary>Pourquoi la réponse ne sera jamais au plan.</summary>
        public static string LEtudeEstUnDocument()
        {
            return "L'ETUDE DE SOL EST UN DOCUMENT, ET AUCUN SYMBOLE N'Y CHANGERA RIEN."
                + " Une permeabilite mesuree, un rapport de sondage, un essai"
                + " d'infiltration : rien de cela n'est un trait. C'est la meme limite"
                + " que pour euind, eaux_claires et euap_assimilees_domestiques, et elle"
                + " est franche : la question se REND EXIGIBLE au plan, elle ne s'y"
                + " repond pas.";
        }

        /// <summary>Ce qui a changé, et d'où cela vient.</summary>
        public static string LeDeclencheurSeDessineDesormais()
        {
            return "CE QUI A CHANGE : LE DECLENCHEUR SE DESSINE. GrilleAvaloirRules"
                + " ecrivait que le dispositif de gestion EP -- bassin, noue, puits"
                + " d'infiltration -- qu'onze reglements demandent n'avait AUCUN BLOC ET"
                + " AUCUN CALQUE. La charte en porte les trois desormais, poses par"
                + " COTATION SYMbole sur A600-ELEMENT ASSAINISSEMENT comme les onze"
                + " autres. C'est la quatrieme fois de ce travail qu'une impossibilite"
                + " declaree tombe par un releve : apres le calque cadastral, l'etage et"
                + " l'eau potable.";
        }

        /// <summary>Pourquoi le bassin ne compte pas pour l'infiltration.</summary>
        public static string LeBassinNInfiltrePasForcement()
        {
            return "LE BASSIN NE DECLENCHE PAS L'ETUDE, ET C'EST VOULU. Des trois"
                + " dispositifs, deux infiltrent par definition -- le puits et la noue."
                + " Un bassin de RETENTION retient : il peut se vider par un ajutage"
                + " vers le reseau sans infiltrer. Le compter engagerait l'ARTICLE 42"
                + " sur des plans qu'il ne vise pas. Le mode de vidange d'un bassin"
                + " n'est pas une donnee du dessin, et il n'est pas suppose ici.";
        }

        /// <summary>La paire d'articles consécutifs, et ce qu'elle dit.</summary>
        public static string DeuxArticlesQuiSeSuivent()
        {
            return "DEUX ARTICLES QUI SE SUIVENT, ET QUI SE REPONDENT. CPS pose"
                + " " + ConstatVoisin + " a l'" + ArticleVoisin + " (« " + TitreVoisin
                + " ») et celui-ci a l'" + Article + ". Le premier impose le zero rejet,"
                + " le second demande de prouver que le sol l'accepte : l'etude est la"
                + " JUSTIFICATION de l'ouvrage que l'article precedent exige. C'est la"
                + " seule paire de constats de l'index dont les deux articles se suivent"
                + " chez le meme territoire.";
        }

        /// <summary>Un territoire sur treize, et ce que cela interdit de transposer.</summary>
        public static string UnSeulTerritoireLaPose()
        {
            return "UN SEUL TERRITOIRE SUR " + NbTerritoiresAuTotal + " POSE CETTE"
                + " QUESTION : " + LeSeulTerritoire + ". Les douze autres ne demandent"
                + " pas d'etude de sol -- ce qui ne veut pas dire qu'ils l'interdisent,"
                + " seulement que leur classeur ne la pose pas. Rien n'est transpose :"
                + " sur un plan qui n'est pas CPS, ce mode releve les dispositifs et"
                + " ne cite aucun article.";
        }
    }
}
