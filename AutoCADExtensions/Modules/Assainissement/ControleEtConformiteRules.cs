using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Ce que la mise en conformité conclut.</summary>
    public enum VerdictConformite
    {
        /// <summary>Aucun défaut lu : rien n'appelle de mise en conformité.</summary>
        RienNeLAppelle,
        /// <summary>
        /// Au moins un défaut lu au plan : la mise en conformité est **appelée** par ce
        /// que le plan montre.
        /// </summary>
        AppeleeParLePlan,
        /// <summary>Le territoire ne pose pas la question.</summary>
        NonPosee
    }

    /// <summary>Ce que l'obligation d'alerte demande, et ce qui en est lisible.</summary>
    public enum QuestionDAlerte
    {
        /// <summary>Hors des deux.</summary>
        Aucune,
        /// <summary>
        /// « Réseaux d'assainissement privé **accessible** en cas d'accident ? » —
        /// l'accessibilité, que trois modes jugent déjà.
        /// </summary>
        Accessibilite,
        /// <summary>
        /// « Modification déversement qualité ou quantité du réseau privé ? » — un
        /// changement dans le temps, qu'un plan d'état ne porte pas.
        /// </summary>
        ModificationDuDeversement
    }

    /// <summary>Ce que le mode a relevé.</summary>
    public sealed class BilanConformite
    {
        /// <summary>Annotations de défaut lues sur `A700`.</summary>
        public int DefautsAnnotes;
        /// <summary>Regards de visite lus au plan — l'accessibilité du réseau.</summary>
        public int RegardsDeVisite;
        public string Territoire;
        public VerdictConformite Verdict = VerdictConformite.NonPosee;
    }

    /// <summary>
    /// **Le contrôle et la mise en conformité** — `COTATION MISe`.
    ///
    /// Deux constats, et le plus uniforme de tout l'index face au plus singulier.
    ///
    /// **`mise_en_conformite` : huit territoires, UN seul libellé.** « Mise en conformité
    /// des installations intérieures nécessaire ? », mot pour mot chez les huit. Après
    /// `rejets_interdits` et ses **vingt** libellés pour treize territoires, c'est
    /// l'autre extrême du corpus. Voir <see cref="LeConstatLePlusUniforme"/>.
    ///
    /// **Et c'est le seul constat de l'index qui soit une CONCLUSION.** Les trente-deux
    /// autres demandent une observation — un ouvrage est-il là, un diamètre suffit-il, un
    /// fil d'eau est-il en contrebas. Celui-ci demande une **conséquence** : une mise en
    /// conformité est nécessaire *si* quelque chose d'autre est en défaut. Il ne se
    /// mesure donc pas, il se **déduit** — et c'est la seule question de tout ce travail
    /// que l'extension puisse calculer depuis ses propres résultats. Voir
    /// <see cref="UneConclusionPasUneObservation"/>.
    ///
    /// **`obligation_alerte` : T10 seul, et une de ses deux questions est lisible.**
    /// « Réseaux d'assainissement privé **accessible** en cas d'accident ? » porte sur
    /// l'accessibilité, que `COTATION VISite`, `COTATION Espacement` et `COTATION Regards`
    /// jugent déjà — le premier par le rôle des regards, le second par la distance entre
    /// eux, le troisième par la dimension qui autorise l'accès (NF EN 476 : 800 harnais,
    /// 1000 visitable). La seconde — « Modification déversement qualité ou quantité » —
    /// est un changement **dans le temps**, qu'un plan d'état ne porte pas. Voir
    /// <see cref="UneQuestionSurDeuxEstLisible"/>.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class ControleEtConformiteRules
    {
        /// <summary>Huit territoires posent la mise en conformité.</summary>
        public const int NbPourLaConformite = 8;

        /// <summary>Un seul pose l'obligation d'alerte : T10.</summary>
        public const string TerritoireDeLAlerte = "T10";

        /// <summary>Son article.</summary>
        public const string ArticleDeLAlerte = "ARTICLE 8.1";

        /// <summary>Le total de territoires de l'index.</summary>
        public const int NbTerritoiresAuTotal = 13;

        /// <summary>
        /// Le libellé unique de la mise en conformité, identique chez les huit. Relevé tel
        /// quel.
        /// </summary>
        public const string LibelleUniqueDeLaConformite =
            "Mise en conformite des installations interieures necessaire ?";

        /// <summary>
        /// Le nombre de libellés du constat le plus bavard, pour la comparaison :
        /// `rejets_interdits` en porte vingt.
        /// </summary>
        public const int LibellesDuPlusBavard = 20;

        /// <summary>Les huit territoires de la mise en conformité, avec leur article.</summary>
        public static readonly ReadOnlyCollection<string> TerritoiresDeLaConformite =
            new ReadOnlyCollection<string>(new List<string>
            {
                "T4 : ARTICLE 55 -- CONTROLE ET MISE EN CONFORMITE",
                "T5 : ART 5.8 -- CONTROLE DE DEVERSEMENT DES INSTALLATIONS",
                "T6 : ARTICLE 48 -- MISE EN CONFORMITE DES INSTALLATIONS INTERIEURES",
                "T7 : ARTICLE 57 -- MISE EN CONFORMITE DES INSTALLATIONS INTERIEURES",
                "T8 : ARTICLE 50 -- MISE EN CONFORMITE DES INSTALLATIONS INTERIEURES",
                "T9 : ARTICLE 54 -- MISE EN CONFORMITE DES INSTALLATIONS INTERIEURES",
                "T11 : ARTICLE 41 -- CONTROLE DES INSTALLATIONS EXISTANTES",
                "T12 : ARTICLE 53 -- CONFORMITE DES INSTALLATIONS INTERIEURES"
            });

        /// <summary>Les trois modes qui jugent déjà l'accessibilité.</summary>
        public static readonly ReadOnlyCollection<string> ModesQuiJugentLAcces =
            new ReadOnlyCollection<string>(new List<string>
            {
                "COTATION VISite -- le role de chaque regard",
                "COTATION Espacement -- la distance entre regards de visite",
                "COTATION Regards -- la dimension qui autorise l'acces"
            });

        /// <summary>Ce territoire pose-t-il la mise en conformité ?</summary>
        public static bool PoseLaConformite(string code)
        {
            string k = (code ?? string.Empty).Trim();
            if (k.Length == 0) return false;
            foreach (string t in TerritoiresDeLaConformite)
            {
                int i = t.IndexOf(" :", StringComparison.Ordinal);
                string c = i > 0 ? t.Substring(0, i) : t;
                if (string.Equals(c, k, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        /// <summary>Ce territoire pose-t-il l'obligation d'alerte ?</summary>
        public static bool PoseLAlerte(string code)
        {
            return string.Equals((code ?? string.Empty).Trim(), TerritoireDeLAlerte,
                                 StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Les deux questions de l'obligation d'alerte.</summary>
        public static QuestionDAlerte[] LesDeuxQuestionsDAlerte()
        {
            return new[] { QuestionDAlerte.Accessibilite,
                           QuestionDAlerte.ModificationDuDeversement };
        }

        /// <summary>Cette question de l'alerte est-elle lisible au plan ? **Une sur deux.**</summary>
        public static bool EstLisible(QuestionDAlerte q)
        {
            return q == QuestionDAlerte.Accessibilite;
        }

        /// <summary>Le nom d'une question d'alerte. Null hors des trois valeurs.</summary>
        public static string NomQuestionDAlerte(QuestionDAlerte q)
        {
            switch (q)
            {
                case QuestionDAlerte.Accessibilite:
                    return "l'accessibilite du reseau prive en cas d'accident";
                case QuestionDAlerte.ModificationDuDeversement:
                    return "la modification du deversement, en qualite ou en quantite";
                case QuestionDAlerte.Aucune: return "aucune des deux";
                default: return null;
            }
        }

        /// <summary>Le nom d'un verdict. Null hors des trois valeurs.</summary>
        public static string NomVerdict(VerdictConformite v)
        {
            switch (v)
            {
                case VerdictConformite.RienNeLAppelle:
                    return "rien au plan n'appelle de mise en conformite";
                case VerdictConformite.AppeleeParLePlan:
                    return "MISE EN CONFORMITE APPELEE par ce que le plan montre";
                case VerdictConformite.NonPosee:
                    return "non posee par ce territoire";
                default: return null;
            }
        }

        /// <summary>
        /// Le verdict. Il se **déduit** : un défaut annoté au plan appelle la mise en
        /// conformité, aucun ne l'appelle. Un territoire qui ne pose pas la question rend
        /// <see cref="VerdictConformite.NonPosee"/>, et le compte de défauts n'y change
        /// rien.
        /// </summary>
        public static VerdictConformite Juger(string territoire, int defautsAnnotes)
        {
            if (defautsAnnotes < 0) defautsAnnotes = 0;
            if (!PoseLaConformite(territoire)) return VerdictConformite.NonPosee;
            return defautsAnnotes > 0
                ? VerdictConformite.AppeleeParLePlan
                : VerdictConformite.RienNeLAppelle;
        }

        // ─────────────────────────────────────────────────────────────────────────────

        /// <summary>Le constat le plus uniforme de l'index. Texte produit.</summary>
        public static string LeConstatLePlusUniforme()
        {
            return "LE CONSTAT LE PLUS UNIFORME DE TOUT L'INDEX : "
                 + NbPourLaConformite.ToString(CultureInfo.InvariantCulture)
                 + " TERRITOIRES, UN SEUL LIBELLE. « " + LibelleUniqueDeLaConformite
                 + " », mot pour mot chez les huit. Apres rejets_interdits et ses "
                 + LibellesDuPlusBavard.ToString(CultureInfo.InvariantCulture)
                 + " libelles pour treize territoires, c'est l'autre extreme du corpus --"
                 + " et les deux sont dans ce meme lot de sept. Les titres d'article, eux,"
                 + " varient un peu : « MISE EN CONFORMITE DES INSTALLATIONS"
                 + " INTERIEURES » chez quatre, « CONTROLE ET MISE EN CONFORMITE » chez"
                 + " T4, « CONTROLE DE DEVERSEMENT » chez T5, « CONTROLE DES"
                 + " INSTALLATIONS EXISTANTES » chez T11, « CONFORMITE DES INSTALLATIONS"
                 + " INTERIEURES » chez T12.";
        }

        /// <summary>Une conclusion, pas une observation. Texte produit.</summary>
        public static string UneConclusionPasUneObservation()
        {
            return "C'EST LE SEUL CONSTAT DE L'INDEX QUI SOIT UNE CONCLUSION. Les"
                 + " trente-deux autres demandent une OBSERVATION -- un ouvrage est-il la,"
                 + " un diametre suffit-il, un fil d'eau est-il en contrebas. Celui-ci"
                 + " demande une CONSEQUENCE : une mise en conformite est necessaire SI"
                 + " quelque chose d'autre est en defaut. Il ne se mesure donc pas, il se"
                 + " DEDUIT -- et c'est la seule question de tout ce travail que"
                 + " l'extension puisse calculer depuis ses propres resultats. Ce mode la"
                 + " deduit de la facon la plus prudente qui soit : un defaut ANNOTE au"
                 + " plan l'appelle, et rien d'autre. Il ne rejoue pas les trente-deux"
                 + " autres controles pour en faire la somme -- ce serait leur faire dire"
                 + " plus qu'ils ne disent, et chacun d'eux a ses propres reserves.";
        }

        /// <summary>Une question d'alerte sur deux est lisible. Texte produit.</summary>
        public static string UneQuestionSurDeuxEstLisible()
        {
            return "T10 EST SEUL A POSER L'OBLIGATION D'ALERTE, ET UNE DE SES DEUX"
                 + " QUESTIONS EST LISIBLE. « Reseaux d'assainissement prive accessible en"
                 + " cas d'accident ? » porte sur l'ACCESSIBILITE, que trois modes jugent"
                 + " deja : " + string.Join(" ; ", Tableau(ModesQuiJugentLAcces))
                 + ". Ce mode n'en ecrit donc aucune regle nouvelle -- il renvoie, et"
                 + " compte les regards de visite. La seconde, « Modification deversement"
                 + " qualite ou quantite du reseau prive ? », est un changement DANS LE"
                 + " TEMPS : un plan d'etat ne le porte pas, pas plus que la division de"
                 + " propriete de COTATION NOMbre ou la vidange de COTATION PIScine. Trois"
                 + " questions de ce travail butent sur le meme obstacle, et c'est le seul"
                 + " qu'aucun symbole, aucun calque et aucune valeur d'enumeration ne"
                 + " leveront : un dessin montre un etat, jamais un evenement.";
        }

        /// <summary>Le bilan en une ligne. Jamais null.</summary>
        public static string Bilan(BilanConformite b)
        {
            if (b == null) return "aucun bilan";
            return b.DefautsAnnotes.ToString(CultureInfo.InvariantCulture)
                 + " defaut(s) annote(s) - "
                 + b.RegardsDeVisite.ToString(CultureInfo.InvariantCulture)
                 + " regard(s) de visite -- " + NomVerdict(b.Verdict)
                 + (string.IsNullOrEmpty(b.Territoire) ? string.Empty
                    : " (" + b.Territoire + ")");
        }

        /// <summary>Pourquoi ce mode ne dessine rien.</summary>
        public static string PourquoiAucunDessin()
        {
            return "CE PASSAGE NE DESSINE RIEN, ET IL N'EN A PAS LES MOYENS : une mise en"
                 + " conformite n'est pas un objet, c'est une consequence. Les defauts"
                 + " dont il la deduit sont deja dessines par DEFAUT, et les regards qu'il"
                 + " compte par REGARD.";
        }

        private static string[] Tableau(ReadOnlyCollection<string> l)
        {
            string[] a = new string[l.Count];
            for (int i = 0; i < l.Count; i++) a[i] = l[i];
            return a;
        }
    }
}
