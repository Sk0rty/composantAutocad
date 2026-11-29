using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>La condition sous laquelle la vidange est reprochée.</summary>
    public enum ConditionDeVidange
    {
        /// <summary>Hors des cinq.</summary>
        Aucune,
        /// <summary>Interdite sans condition — T1 et T2.</summary>
        InterditeSansCondition,
        /// <summary>« au réseau d'eaux usées » — T6, T7, T8, T9.</summary>
        AuReseauEu,
        /// <summary>« sans autorisation » — T4 et T11.</summary>
        SansAutorisation,
        /// <summary>« sans prétraitement (déchloration) » — T12 seul.</summary>
        SansDechloration,
        /// <summary>« non conforme » — CPS et VGP.</summary>
        NonConforme,
        /// <summary>
        /// **T10 seul** : trois questions qui CLASSENT la piscine (circuit fermé, à
        /// évacuation, publique) au lieu de reprocher une vidange.
        /// </summary>
        UneClassification
    }

    /// <summary>Ce que le plan peut dire de la vidange.</summary>
    public enum VerdictVidange
    {
        /// <summary>Aucun bassin au plan : la question n'a pas d'objet.</summary>
        AucunBassinAuPlan,
        /// <summary>
        /// Un bassin est là, et la vidange reste un **événement** que le plan ne porte
        /// pas.
        /// </summary>
        BassinPresentVidangeInconnue,
        /// <summary>
        /// Un bassin est là, et une canalisation en part : le plan porte alors une
        /// **évacuation**, ce qui est la seule chose qu'il puisse dire.
        /// </summary>
        BassinAvecEvacuation
    }

    /// <summary>Un territoire qui pose la question de la vidange.</summary>
    public sealed class TerritoireVidange
    {
        public string Code;
        /// <summary>L'article, **verbatim** — coquille d'OCR comprise.</summary>
        public string Article;
        public string Titre;
        public ReadOnlyCollection<string> Libelles;
        public ConditionDeVidange Condition;
    }

    /// <summary>Ce que le mode a relevé.</summary>
    public sealed class BilanVidange
    {
        public int Bassins;
        public int BassinsAvecCanalisation;
        public TerritoireVidange Territoire;
        public VerdictVidange Verdict = VerdictVidange.AucunBassinAuPlan;
    }

    /// <summary>
    /// **La vidange de piscine ou de bassin** — `COTATION PIScine`.
    ///
    /// Le constat `vidange_piscine_bassin` : **douze** territoires sur treize, T5
    /// excepté. Quatre résultats.
    ///
    /// **1. La condition change du tout au tout.** T1 et T2 interdisent sans condition ;
    /// T6, T7, T8 et T9 visent la vidange « au réseau d'**eaux usées** » ; T4 et T11
    /// « sans **autorisation** » ; T12 « sans **prétraitement (déchloration)** » ; CPS et
    /// VGP « **non conforme** ». Cinq conditions pour une question, et elles ne
    /// s'impliquent pas : une vidange autorisée mais non déchlorée est en défaut chez
    /// T12 et pas chez T4.
    ///
    /// **2. T10 ne reproche rien : il CLASSE.** Ses trois questions — « Piscine circuit
    /// fermé ? », « Piscine à évacuation ? », « Piscine public ? » — trient l'ouvrage au
    /// lieu de constater un déversement. C'est le seul des douze dans ce cas, et c'est
    /// aussi le seul dont le plan puisse répondre à **une** des trois : l'évacuation se
    /// voit, si une canalisation part du bassin.
    ///
    /// **3. L'article de T10 porte une coquille d'OCR**, relevée telle quelle :
    /// « ARTICLE 2O », avec la **lettre O** au lieu du zéro. Voir
    /// <see cref="LaCoquilleDOcrDeT10"/>.
    ///
    /// **4. Le symbole ouvre la précondition, pas la question.** Une vidange est un
    /// **événement** ; un plan montre un état. Le bassin a désormais un symbole, donc le
    /// plan peut dire qu'il y a un bassin — et s'il en part une canalisation. Il ne dira
    /// jamais qu'on l'a vidangé. Voir <see cref="UneVidangeEstUnEvenement"/>.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class PiscineRules
    {
        /// <summary>Douze territoires posent la question, sur treize.</summary>
        public const int NbQuiPosent = 12;

        /// <summary>Le total de territoires de l'index.</summary>
        public const int NbTerritoiresAuTotal = 13;

        /// <summary>La clé canonique.</summary>
        public const string CleCanonique = "Q023";

        /// <summary>
        /// L'article de T10, **verbatim**. ATTENTION : la seconde lettre est un **O**
        /// majuscule, pas un zéro — coquille d'OCR de l'index, relevée telle quelle et
        /// **non corrigée**. La corriger serait réécrire la source.
        /// </summary>
        public const string ArticleDeT10AvecSaCoquille = "ARTICLE 2O";

        /// <summary>Les douze territoires, relevés verbatim.</summary>
        public static readonly ReadOnlyCollection<TerritoireVidange> Territoires =
            new ReadOnlyCollection<TerritoireVidange>(new List<TerritoireVidange>
            {
                T("T1", "ARTICLE 3", "DEVERSEMENT INTERDIT",
                  ConditionDeVidange.InterditeSansCondition,
                  "Vidange de bassins de natation ?"),
                T("T2", "ARTICLE 11", "CONDITIONS PARTICULIERES - BASSINS",
                  ConditionDeVidange.InterditeSansCondition,
                  "Vidange de bassins de natation ?"),
                T("T4", "ARTICLE 22.03", "DEVERSEMENT EAUX DE VIDANGE PISCINE",
                  ConditionDeVidange.SansAutorisation,
                  "Vidange de piscine sans autorisation (Art 22.03) ?"),
                T("T6", "ARTICLE 5", "DEVERSEMENTS INTERDITS",
                  ConditionDeVidange.AuReseauEu,
                  "Vidange de bassins de natation au reseau d'eaux usees ?"),
                T("T7", "ARTICLE 5", "DEVERSEMENTS INTERDITS",
                  ConditionDeVidange.AuReseauEu,
                  "Vidange de bassins de natation au reseau d'eaux usees ?"),
                T("T8", "ARTICLE 5", "DEVERSEMENTS INTERDITS",
                  ConditionDeVidange.AuReseauEu,
                  "Vidange de bassins de natation au reseau d'eaux usees ?"),
                T("T9", "ARTICLE 5", "DEVERSEMENTS INTERDITS",
                  ConditionDeVidange.AuReseauEu,
                  "Vidange de bassins de natation au reseau d'eaux usees ?"),
                T("T10", ArticleDeT10AvecSaCoquille,
                  "CAS PARTICULIERS DES EAUX DE PISCINES PRIVEES (RESERVEES A L'USAGE"
                  + " FAMILIAL)",
                  ConditionDeVidange.UneClassification,
                  "Piscine circuit ferme ?", "Piscine a evacuation ?",
                  "Piscine public ?"),
                T("T11", "ARTICLE 8.1", "EAUX ADMISES DANS LE RESEAU EU",
                  ConditionDeVidange.SansAutorisation,
                  "Vidange de bassin de natation sans autorisation ?"),
                T("T12", "ANNEXE PISCINES",
                  "ACTIVITES ASSIMILEES DOMESTIQUES - PISCINES",
                  ConditionDeVidange.SansDechloration,
                  "Vidange de piscine sans pretraitement (dechloration) ?"),
                T("CPS", "ARTICLE 60", "PISCINES FAMILIALES",
                  ConditionDeVidange.NonConforme,
                  "Vidange de piscine familiale non conforme ?"),
                T("VGP", "ARTICLE 60", "CAS DES EAUX DE PISCINE",
                  ConditionDeVidange.NonConforme,
                  "Vidange de piscine non conforme ?")
            });

        private static TerritoireVidange T(string code, string article, string titre,
                                           ConditionDeVidange cond,
                                           params string[] libelles)
        {
            return new TerritoireVidange
            {
                Code = code, Article = article, Titre = titre, Condition = cond,
                Libelles = new ReadOnlyCollection<string>(new List<string>(libelles))
            };
        }

        /// <summary>Le territoire d'un code, ou null. La casse est ignorée.</summary>
        public static TerritoireVidange Territoire(string code)
        {
            string c = (code ?? string.Empty).Trim();
            foreach (TerritoireVidange t in Territoires)
            {
                if (string.Equals(t.Code, c, StringComparison.OrdinalIgnoreCase)) return t;
            }
            return null;
        }

        /// <summary>Ce territoire pose-t-il la question ?</summary>
        public static bool Pose(string code) { return Territoire(code) != null; }

        /// <summary>Les territoires qui posent cette condition.</summary>
        public static string[] QuiPose(ConditionDeVidange c)
        {
            List<string> l = new List<string>();
            foreach (TerritoireVidange t in Territoires)
            {
                if (t.Condition == c) l.Add(t.Code);
            }
            return l.ToArray();
        }

        /// <summary>Les conditions employées, sans doublon.</summary>
        public static ConditionDeVidange[] ConditionsEmployees()
        {
            List<ConditionDeVidange> l = new List<ConditionDeVidange>();
            foreach (TerritoireVidange t in Territoires)
            {
                if (!l.Contains(t.Condition)) l.Add(t.Condition);
            }
            return l.ToArray();
        }

        /// <summary>Le nom d'une condition. Null hors des sept valeurs.</summary>
        public static string NomCondition(ConditionDeVidange c)
        {
            switch (c)
            {
                case ConditionDeVidange.InterditeSansCondition:
                    return "interdite sans condition";
                case ConditionDeVidange.AuReseauEu: return "au reseau d'eaux usees";
                case ConditionDeVidange.SansAutorisation: return "sans autorisation";
                case ConditionDeVidange.SansDechloration:
                    return "sans pretraitement (dechloration)";
                case ConditionDeVidange.NonConforme: return "non conforme";
                case ConditionDeVidange.UneClassification:
                    return "UNE CLASSIFICATION, pas un reproche";
                case ConditionDeVidange.Aucune: return "aucune des conditions";
                default: return null;
            }
        }

        /// <summary>Le nom d'un verdict. Null hors des trois valeurs.</summary>
        public static string NomVerdict(VerdictVidange v)
        {
            switch (v)
            {
                case VerdictVidange.AucunBassinAuPlan: return "aucun bassin au plan";
                case VerdictVidange.BassinPresentVidangeInconnue:
                    return "BASSIN PRESENT, vidange inconnue du plan";
                case VerdictVidange.BassinAvecEvacuation:
                    return "BASSIN AVEC EVACUATION au plan";
                default: return null;
            }
        }

        /// <summary>
        /// Le verdict. Des comptes négatifs sont traités comme zéro, et une évacuation
        /// sans bassin est ignorée : elle ne prouve rien sur un bassin absent.
        /// </summary>
        public static VerdictVidange Juger(int bassins, int avecCanalisation)
        {
            if (bassins < 0) bassins = 0;
            if (avecCanalisation < 0) avecCanalisation = 0;
            if (bassins == 0) return VerdictVidange.AucunBassinAuPlan;
            return avecCanalisation > 0
                ? VerdictVidange.BassinAvecEvacuation
                : VerdictVidange.BassinPresentVidangeInconnue;
        }

        // ─────────────────────────────────────────────────────────────────────────────

        /// <summary>Cinq conditions pour une question. Texte produit.</summary>
        public static string CinqConditionsPourUneQuestion()
        {
            return "CINQ CONDITIONS POUR UNE QUESTION, ET ELLES NE S'IMPLIQUENT PAS. T1 et"
                 + " T2 interdisent la vidange SANS CONDITION. T6, T7, T8 et T9 ne visent"
                 + " que la vidange « au reseau d'EAUX USEES » -- au reseau pluvial, leur"
                 + " question ne se pose pas. T4 et T11 visent la vidange « SANS"
                 + " AUTORISATION », T12 la vidange « sans pretraitement (DECHLORATION) »,"
                 + " CPS et VGP la vidange « NON CONFORME ». Une vidange autorisee mais"
                 + " non dechloree est donc en defaut chez T12 et pas chez T4, et une"
                 + " vidange au reseau pluvial est en defaut chez T1 et pas chez T6. La"
                 + " condition se lit au territoire, jamais au plan.";
        }

        /// <summary>T10 classe au lieu de reprocher. Texte produit.</summary>
        public static string T10ClasseAuLieuDeReprocher()
        {
            TerritoireVidange t10 = Territoire("T10");
            return "T10 NE REPROCHE RIEN : IL CLASSE. Ses "
                 + t10.Libelles.Count.ToString(CultureInfo.InvariantCulture)
                 + " questions -- « " + string.Join(" », « ", Tableau(t10.Libelles))
                 + " » -- TRIENT l'ouvrage au lieu de constater un deversement. C'est le"
                 + " seul des " + NbQuiPosent.ToString(CultureInfo.InvariantCulture)
                 + " dans ce cas, et c'est aussi le seul dont le plan puisse repondre a"
                 + " UNE des trois : l'EVACUATION se voit, si une canalisation part du"
                 + " bassin. Les deux autres -- circuit ferme, piscine publique -- sont un"
                 + " mode d'exploitation et un statut, qui ne sont pas des traits.";
        }

        /// <summary>La coquille d'OCR de T10, relevée et non corrigée.</summary>
        public static string LaCoquilleDOcrDeT10()
        {
            return "L'ARTICLE DE T10 PORTE UNE COQUILLE, ET ELLE EST RELEVEE TELLE QUELLE."
                 + " L'index ecrit « " + ArticleDeT10AvecSaCoquille + " » : la seconde"
                 + " lettre est un O MAJUSCULE, pas un zero : une confusion de"
                 + " caractere, celle que fait un OCR. Et elle surprend d'autant plus que"
                 + " le journal des territoires donne T10 pour l'ETALON du corpus -- 62"
                 + " questions, « etalon (Besquel) » --, la ou c'est l'onglet de T3 qu'il"
                 + " marque « brouillon (40q/38art, OCR) ». Une coquille se trouve donc"
                 + " aussi dans la reference. Ce fichier ne la corrige PAS : corriger"
                 + " « 2O » en « 20 » serait reecrire la source, et un numero d'article"
                 + " faux se signale mieux qu'il ne se devine. A reprendre cote"
                 + " referentiel.";
        }

        /// <summary>Une vidange est un événement. Texte produit.</summary>
        public static string UneVidangeEstUnEvenement()
        {
            return "UNE VIDANGE EST UN EVENEMENT, ET UN PLAN MONTRE UN ETAT. Le bassin a"
                 + " desormais un symbole, donc le plan peut dire qu'il y a un bassin, et"
                 + " si une canalisation en part. Il ne dira JAMAIS qu'on l'a vidange, ni"
                 + " quand, ni vers quel reseau, ni si c'etait autorise -- pas plus que"
                 + " COTATION NOMbre ne pouvait voir une division de propriete, qui est un"
                 + " evenement du meme ordre. Le symbole ouvre la PRECONDITION de la"
                 + " question, pas la question : sans bassin, elle ne se pose pas ; avec"
                 + " bassin, elle se pose et se repond au dossier.";
        }

        /// <summary>CPS et VGP partagent le numéro d'article, pas le titre.</summary>
        public static string DeuxFoisLArticleSoixante()
        {
            return "CPS ET VGP PARTAGENT LE NUMERO D'ARTICLE ET PAS LE TITRE : tous deux"
                 + " a l'ARTICLE 60, « PISCINES FAMILIALES » chez l'un, « CAS DES EAUX DE"
                 + " PISCINE » chez l'autre. Et le mot « familiales » n'est pas un"
                 + " ornement : CPS restreint sa question aux piscines familiales, VGP non."
                 + " T10 fait de meme dans son titre -- « RESERVEES A L'USAGE FAMILIAL »."
                 + " Un bassin collectif releve donc ailleurs chez ces trois territoires,"
                 + " et le plan ne dit pas si un bassin est familial.";
        }

        /// <summary>Le bilan en une ligne. Jamais null.</summary>
        public static string Bilan(BilanVidange b)
        {
            if (b == null) return "aucun bilan";
            return b.Bassins.ToString(CultureInfo.InvariantCulture)
                 + " bassin(s) au plan, dont "
                 + b.BassinsAvecCanalisation.ToString(CultureInfo.InvariantCulture)
                 + " avec une canalisation -- " + NomVerdict(b.Verdict)
                 + (b.Territoire == null ? string.Empty
                    : " (" + b.Territoire.Code + ", " + b.Territoire.Article + ", "
                      + NomCondition(b.Territoire.Condition) + ")");
        }

        /// <summary>Pourquoi ce mode ne dessine rien.</summary>
        public static string PourquoiAucunDessin()
        {
            return "CE PASSAGE NE DESSINE RIEN : COTATION SYMbole pose le bassin, celui-ci"
                 + " le compte. Et il n'annote pas la vidange, pour la raison qui precede"
                 + " -- on n'annote pas un evenement sur un plan d'etat.";
        }

        private static string[] Tableau(ReadOnlyCollection<string> l)
        {
            string[] a = new string[l.Count];
            for (int i = 0; i < l.Count; i++) a[i] = l[i];
            return a;
        }
    }
}
