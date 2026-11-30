using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using AutoCADExtensions.Modules.Canalisations;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Les trois constats de l'effluent qui n'est pas domestique ordinaire.</summary>
    public enum ConstatNonDomestique
    {
        /// <summary>Hors des trois.</summary>
        Aucun,
        /// <summary>`eaux_claires` — exhaure, drainage, nappe. Neuf territoires.</summary>
        EauxClaires,
        /// <summary>`euind` — eaux usées non domestiques. Douze territoires.</summary>
        EauxNonDomestiques,
        /// <summary>`euap_assimilees_domestiques` — assimilées domestiques. Six.</summary>
        AssimileesDomestiques
    }

    /// <summary>Ce qui répondrait à la question, quand ce n'est pas le plan.</summary>
    public enum OuEstLaReponse
    {
        /// <summary>Un document : autorisation, accord, convention de déversement.</summary>
        UnDocument,
        /// <summary>Une analyse de laboratoire : pH, MES, DCO, DBO5, azote, phosphore.</summary>
        UneAnalyse,
        /// <summary>L'activité exercée dans les locaux.</summary>
        UneActivite
    }

    /// <summary>
    /// **L'effluent qui n'est pas domestique ordinaire** — `COTATION EUNd`.
    ///
    /// Trois constats en un mode, et **c'est le référentiel qui les rapproche** : T2
    /// range `eaux_claires` sous un article intitulé « CONDITIONS DE RACCORDEMENT
    /// **EUND** » — il met littéralement les eaux claires chez le non domestique. Les
    /// trois ensemble couvrent les **treize** territoires.
    ///
    /// | Constat | Territoires |
    /// |---|---|
    /// | `euind` | **12** — tous sauf T1 |
    /// | `eaux_claires` | **9** |
    /// | `euap_assimilees_domestiques` | **6** |
    ///
    /// **Et aucun des trois ne se lit au plan, pour trois raisons différentes.** Leur
    /// dénominateur commun est une **autorisation** — « sans autorisation », « sans
    /// accord du service » —, c'est-à-dire un **document**. T2 va plus loin et demande la
    /// conformité à sept paramètres analytiques : pH, température, MES, DCO, DBO5, azote,
    /// phosphore — une réponse de **laboratoire**. Et les assimilées domestiques se
    /// définissent par l'**activité** : commerce de détail, laverie, coiffure, hôtellerie,
    /// centre pénitentiaire. Voir <see cref="TroisRaisonsDeNePasSeLire"/>.
    ///
    /// **Le remède des eaux claires serait une valeur de `PipeType`, et je ne la prends
    /// pas.** Ajouter `EauxClaires` au type d'un canal n'est pas comme ajouter un bloc :
    /// un symbole s'ajoute sans rien déclasser, une valeur d'énumération change la façon
    /// dont **chaque** canalisation déjà dessinée doit être relue, et le corpus ne définit
    /// pas où l'exhaure s'arrête et où l'eau usée commence. Voir
    /// <see cref="PourquoiJeNeTouchePasAPipeType"/>.
    ///
    /// **Un détail du relevé :** CPS range `euind` sous « **LES SANCTIONS** » — le seul
    /// territoire de l'index à classer une question d'admissibilité sous un article de
    /// sanction.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class EffluentsNonDomestiquesRules
    {
        /// <summary>
        /// La clé canonique de la présence d'EUND : **Q025**, « Presence d'EUND ? »,
        /// `Art. 14 -- definition EUND`.
        ///
        /// L'index la rangeait dans `_non_classes`, avec « EUND ? » de T10 : deux
        /// questions du classeur sans famille. **Ce n'est plus vrai** — la cause était
        /// dans le classificateur, pas dans le classeur. Voir
        /// <see cref="LesDeuxQuestionsSansFamille"/>.
        /// </summary>
        public const string CleDeLaPresence = "Q025";

        /// <summary>
        /// La clé canonique du rejet non autorisé : **Q026**, « Rejet nappe/riviere
        /// sans autorisation dans EP ? », dont le parent est `Q025=Oui`. Elle
        /// correspond au constat `eaux_claires`, que ce mode traite.
        /// </summary>
        public const string CleDuRejetNonAutorise = "Q026";

        /// <summary>Le total de territoires de l'index.</summary>
        public const int NbTerritoiresAuTotal = 13;

        /// <summary>L'article sous lequel T2 range les eaux claires.</summary>
        public const string ArticleOuT2RangeLesEauxClaires =
            "ARTICLE 9 -- CONDITIONS DE RACCORDEMENT EUND";

        /// <summary>Le titre, singulier, sous lequel CPS range l'admissibilité.</summary>
        public const string TitreDeCpsPourEuind = "LES SANCTIONS";

        /// <summary>
        /// Les sept paramètres que T2 exige, relevés tels quels. Aucun ne se lit sur un
        /// plan ; tous se lisent sur un bordereau d'analyse.
        /// </summary>
        public static readonly ReadOnlyCollection<string> LesSeptParametresDeT2 =
            new ReadOnlyCollection<string>(new List<string>
            {
                "pH", "temperature", "MES", "DCO", "DBO5", "azote", "phosphore"
            });

        /// <summary>
        /// Les familles d'activité que T10 énumère pour les assimilées domestiques,
        /// résumées — la liste complète est au règlement, et la citer ici la figerait.
        /// </summary>
        public static readonly ReadOnlyCollection<string> ActivitesDeT10 =
            new ReadOnlyCollection<string>(new List<string>
            {
                "commerce de detail", "services d'hygiene des personnes",
                "hotellerie et hebergement"
            });

        /// <summary>Les territoires de chaque constat.</summary>
        public static string[] QuiPose(ConstatNonDomestique c)
        {
            switch (c)
            {
                case ConstatNonDomestique.EauxClaires:
                    return new[] { "T1", "T2", "T5", "T6", "T7", "T8", "T9", "T10",
                                   "T12" };
                case ConstatNonDomestique.EauxNonDomestiques:
                    return new[] { "T2", "T4", "T5", "T6", "T7", "T8", "T9", "T10",
                                   "T11", "T12", "CPS", "VGP" };
                case ConstatNonDomestique.AssimileesDomestiques:
                    return new[] { "T6", "T7", "T8", "T9", "T10", "T11" };
                default: return new string[0];
            }
        }

        /// <summary>Les trois constats.</summary>
        public static ConstatNonDomestique[] LesTrois()
        {
            return new[] { ConstatNonDomestique.EauxClaires,
                           ConstatNonDomestique.EauxNonDomestiques,
                           ConstatNonDomestique.AssimileesDomestiques };
        }

        /// <summary>Le nom d'un constat. Null hors des quatre valeurs.</summary>
        public static string NomConstat(ConstatNonDomestique c)
        {
            switch (c)
            {
                case ConstatNonDomestique.EauxClaires: return "eaux_claires";
                case ConstatNonDomestique.EauxNonDomestiques: return "euind";
                case ConstatNonDomestique.AssimileesDomestiques:
                    return "euap_assimilees_domestiques";
                case ConstatNonDomestique.Aucun: return "aucun des trois";
                default: return null;
            }
        }

        /// <summary>Où se trouve la réponse, constat par constat.</summary>
        public static OuEstLaReponse Reponse(ConstatNonDomestique c)
        {
            switch (c)
            {
                case ConstatNonDomestique.EauxNonDomestiques:
                    return OuEstLaReponse.UneAnalyse;
                case ConstatNonDomestique.AssimileesDomestiques:
                    return OuEstLaReponse.UneActivite;
                default: return OuEstLaReponse.UnDocument;
            }
        }

        /// <summary>Le nom d'un lieu de réponse. Null hors des trois valeurs.</summary>
        public static string NomReponse(OuEstLaReponse r)
        {
            switch (r)
            {
                case OuEstLaReponse.UnDocument:
                    return "un DOCUMENT : autorisation, accord, convention";
                case OuEstLaReponse.UneAnalyse:
                    return "une ANALYSE de laboratoire";
                case OuEstLaReponse.UneActivite:
                    return "l'ACTIVITE exercee dans les locaux";
                default: return null;
            }
        }

        /// <summary>Les territoires que l'un au moins des trois concerne : **les treize**.</summary>
        public static string[] UnionDesTerritoires()
        {
            List<string> l = new List<string>();
            foreach (ConstatNonDomestique c in LesTrois())
            {
                foreach (string t in QuiPose(c))
                {
                    if (!l.Contains(t)) l.Add(t);
                }
            }
            return l.ToArray();
        }

        /// <summary>Ce territoire est-il concerné par l'un des trois ?</summary>
        public static bool Concerne(string code)
        {
            string k = (code ?? string.Empty).Trim();
            if (k.Length == 0) return false;
            foreach (string t in UnionDesTerritoires())
            {
                if (string.Equals(t, k, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        /// <summary>Les constats qu'un territoire pose, parmi les trois.</summary>
        public static ConstatNonDomestique[] ConstatsDe(string code)
        {
            string k = (code ?? string.Empty).Trim();
            List<ConstatNonDomestique> l = new List<ConstatNonDomestique>();
            foreach (ConstatNonDomestique c in LesTrois())
            {
                foreach (string t in QuiPose(c))
                {
                    if (string.Equals(t, k, StringComparison.OrdinalIgnoreCase))
                    { l.Add(c); break; }
                }
            }
            return l.ToArray();
        }

        /// <summary>
        /// Les valeurs que `PipeType` porte aujourd'hui, et dont aucune n'est l'eau
        /// claire. Témoin de ce que le remède demanderait.
        /// </summary>
        public static int ValeursDePipeType()
        {
            return Enum.GetValues(typeof(PipeType)).Length;
        }

        // ─────────────────────────────────────────────────────────────────────────────

        /// <summary>Le référentiel rapproche lui-même les trois. Texte produit.</summary>
        public static string LeReferentielLesRapproche()
        {
            return "TROIS CONSTATS EN UN MODE, ET C'EST LE REFERENTIEL QUI LES RAPPROCHE."
                 + " T2 range les eaux claires sous « " + ArticleOuT2RangeLesEauxClaires
                 + " » : il met litteralement les eaux claires chez le NON DOMESTIQUE. Les"
                 + " trois ensemble couvrent les " + UnionDesTerritoires().Length
                       .ToString(CultureInfo.InvariantCulture) + " territoires de l'index"
                 + " -- douze posent euind, neuf les eaux claires, six les assimilees"
                 + " domestiques, et T1 n'est concerne que par les eaux claires. Detail du"
                 + " releve : CPS range euind sous « " + TitreDeCpsPourEuind + " », seul"
                 + " territoire de l'index a classer une question d'ADMISSIBILITE sous un"
                 + " article de SANCTION.";
        }

        /// <summary>Trois raisons de ne pas se lire. Texte produit.</summary>
        public static string TroisRaisonsDeNePasSeLire()
        {
            return "AUCUN DES TROIS NE SE LIT AU PLAN, ET POUR TROIS RAISONS"
                 + " DIFFERENTES. Leur denominateur commun est une AUTORISATION -- « sans"
                 + " autorisation », « sans accord du service » --, c'est-a-dire un"
                 + " document : un plan ne porte pas d'accord administratif, et il n'en"
                 + " portera jamais. T2 va plus loin et demande la conformite a "
                 + LesSeptParametresDeT2.Count.ToString(CultureInfo.InvariantCulture)
                 + " parametres analytiques -- " + string.Join(", ", Tableau(LesSeptParametresDeT2))
                 + " -- qui sont une reponse de LABORATOIRE, la plus eloignee d'un dessin"
                 + " qu'on puisse imaginer. Et les assimilees domestiques se definissent"
                 + " par l'ACTIVITE : commerce de detail, laverie, coiffure, hotellerie,"
                 + " centre penitencier. C'est la meme limite que COTATION PREtraitement"
                 + " avait nommee pour le restaurant, au premier de ses deux temps.";
        }

        /// <summary>
        /// Les deux questions que l'index laisse sans famille.
        /// </summary>
        public static string LesDeuxQuestionsSansFamille()
        {
            return "DEUX QUESTIONS DU CLASSEUR N'AVAIENT AUCUN CONSTAT, ET LA CAUSE"
                + " N'ETAIT PAS LE CLASSEUR. « Presence d'EUND » pour T1 -- la "
                + CleDeLaPresence + " du questionnaire canonique -- et « EUND ? » pour"
                + " T10 tombaient dans _non_classes parce que le classificateur de"
                + " taxonomie_constats.py n'avait aucun motif pour l'ACRONYME SEUL :"
                + " ses motifs exigeaient « eund » PLUS un autre mot. Le motif a ete"
                + " ajoute cote referentiel, et les deux se classent desormais en"
                + " euind -- verifie sur les 535 questions de l'index, ou un seul autre"
                + " classement bouge, et vers le meme constat. Ce qui reste a trancher"
                + " au classeur est leur n° d'article, et l'index le dit dans son"
                + " compartiment _sans_article.";
        }

        /// <summary>
        /// Pourquoi je ne touche pas à `PipeType`. C'est le pendant de la décision des
        /// symboles, et la réponse est inverse.
        /// </summary>
        public static string PourquoiJeNeTouchePasAPipeType()
        {
            return "LE REMEDE DES EAUX CLAIRES SERAIT UNE VALEUR DE PipeType, ET JE NE LA"
                 + " PRENDS PAS. Pour les sept constats que COTATION SYMbole a ouverts, la"
                 + " decision etait sans risque : un symbole s'AJOUTE, et un plan"
                 + " anterieur reste juste parce qu'il ne portait simplement pas l'objet."
                 + " Une valeur d'enumeration, non. PipeType en porte "
                 + ValeursDePipeType().ToString(CultureInfo.InvariantCulture)
                 + " -- EP, EU, eau potable, reseau --, et chacune est ecrite dans les"
                 + " XData de chaque canalisation deja dessinee. Ajouter « eaux claires »"
                 + " obligerait a RELIRE toutes les natures existantes pour savoir"
                 + " lesquelles l'etaient sans pouvoir le dire, et le corpus ne definit"
                 + " nulle part ou l'exhaure s'arrete et ou l'eau usee commence --"
                 + " T6, T7, T8 et T9 ecrivent « exhaure, drainage, nappe » sans plus."
                 + " Nommer le remede sans le prendre est ici la seule conduite juste :"
                 + " c'est une decision de CHARTE DE DONNEES, et elle vous revient.";
        }

        /// <summary>Pourquoi ce mode ne dessine rien et n'en relève rien.</summary>
        public static string PourquoiAucunReleve()
        {
            return "CE PASSAGE NE RELEVE RIEN DU DESSIN, ET C'EST LE SEUL DE LA SERIE"
                 + " DANS CE CAS. Les trente-sept autres comptent quelque chose -- un"
                 + " ouvrage, une annotation, un niveau, un trait. Celui-ci ne compte"
                 + " rien, parce qu'il n'y a rien a compter : il dit quelles questions le"
                 + " territoire pose, ou se trouve leur reponse, et ce qu'il faudrait"
                 + " decider pour que l'une des trois devienne lisible. Un mode qui"
                 + " n'affirme que cela est plus utile qu'un mode qui compterait n'importe"
                 + " quoi pour avoir l'air de repondre.";
        }

        private static string[] Tableau(ReadOnlyCollection<string> l)
        {
            string[] a = new string[l.Count];
            for (int i = 0; i < l.Count; i++) a[i] = l[i];
            return a;
        }
    }
}
