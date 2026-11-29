using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using AutoCADExtensions.Modules.Canalisations;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// Ce que le plan peut dire d'un raccordement au réseau public, face à une question
    /// qui porte sur une **autorisation**.
    /// </summary>
    public enum VerdictClandestin
    {
        /// <summary>Aucun raccordement au réseau public n'est lu : rien à qualifier.</summary>
        AucunRaccordementLu,
        /// <summary>Chaque raccordement passe par une boîte : aucun candidat.</summary>
        AucunCandidat,
        /// <summary>
        /// Un raccordement atteint le réseau public **sans boîte** en amont : candidat à
        /// vérifier au dossier. Ce n'est **pas** un verdict de clandestinité.
        /// </summary>
        CandidatSansBoite,
        /// <summary>
        /// Plus de raccordements que de boîtes : au moins un n'est pas couvert, même si
        /// l'appariement exact n'est pas lisible.
        /// </summary>
        PlusDeRaccordementsQueDeBoites
    }

    /// <summary>Un territoire et l'article qu'il consacre au branchement clandestin.</summary>
    public sealed class TerritoireClandestin
    {
        public string Code;
        public string Article;
        /// <summary>Le titre, verbatim — CPS au pluriel, VGP au singulier.</summary>
        public string Titre;
    }

    /// <summary>Ce que le mode a relevé.</summary>
    public sealed class BilanClandestin
    {
        /// <summary>Boîtes de branchement lues au plan.</summary>
        public int Boites;
        /// <summary>Canalisations aboutissant à un repère de réseau public.</summary>
        public int RaccordementsAuPublic;
        /// <summary>Raccordements dont aucune boîte n'est à l'amont.</summary>
        public int SansBoiteEnAmont;
        public VerdictClandestin Verdict = VerdictClandestin.AucunRaccordementLu;
        public TerritoireClandestin Territoire;
    }

    /// <summary>
    /// **Le branchement clandestin** — `COTATION CLAndestin`.
    ///
    /// Le constat `branchement_clandestin` : **deux** territoires sur treize, et c'est
    /// l'un des plus rares de tout l'index. Les deux lui consacrent un article **dont le
    /// titre porte le mot** — CPS `ARTICLE 9`, « LES BRANCHEMENTS CLANDESTINS » au
    /// pluriel, et VGP `ARTICLE 26`, « BRANCHEMENT CLANDESTIN » au singulier. Les onze
    /// autres ne posent pas la question du tout.
    ///
    /// **Et le plan ne peut pas y répondre.** « Clandestin » ne décrit pas une géométrie
    /// mais l'**absence d'une autorisation** : un branchement clandestin et un
    /// branchement régulier peuvent être, au trait près, le même dessin. La différence
    /// est dans un dossier, jamais dans un plan. Voir
    /// <see cref="ClandestinNEstPasUneGeometrie"/>.
    ///
    /// **Ce que le plan peut faire, c'est désigner des candidats.** Un raccordement qui
    /// atteint le réseau public **sans boîte de branchement à son amont** est un candidat
    /// à vérifier au dossier — parce que la boîte est précisément l'ouvrage par lequel un
    /// branchement régulier passe, et que `COTATION BPE` et `COTATION LIMite` en ont déjà
    /// écrit la reconnaissance. Un compte de raccordements supérieur au compte de boîtes
    /// l'est aussi.
    ///
    /// **Le lien avec `COTATION MODification`.** Les deux constats portent sur la même
    /// chose — l'absence d'autorisation — à deux échelles : la **partie publique** du
    /// branchement chez `MODification` (onze territoires), le **branchement entier** ici
    /// (deux). Les huit types de raccordement que `MODification` sait lire servent donc
    /// ici aussi, et ce fichier les réemploie sans les réécrire.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class BranchementClandestinRules
    {
        /// <summary>Les deux territoires qui posent la question, sur treize.</summary>
        public const int NbTerritoiresQuiPosent = 2;

        /// <summary>Le total de territoires de l'index.</summary>
        public const int NbTerritoiresAuTotal = 13;

        /// <summary>Les deux territoires, relevés dans `constat_article_index.json`.</summary>
        public static readonly ReadOnlyCollection<TerritoireClandestin> Territoires =
            new ReadOnlyCollection<TerritoireClandestin>(new List<TerritoireClandestin>
            {
                new TerritoireClandestin { Code = "CPS", Article = "ARTICLE 9",
                    Titre = "LES BRANCHEMENTS CLANDESTINS" },
                new TerritoireClandestin { Code = "VGP", Article = "ARTICLE 26",
                    Titre = "BRANCHEMENT CLANDESTIN" }
            });

        /// <summary>Le libellé unique de la question, identique chez les deux.</summary>
        public const string LibelleUnique = "Branchement clandestin ?";

        /// <summary>Le territoire d'un code, ou null. La casse est ignorée.</summary>
        public static TerritoireClandestin Territoire(string code)
        {
            string c = (code ?? string.Empty).Trim();
            foreach (TerritoireClandestin t in Territoires)
            {
                if (string.Equals(t.Code, c, StringComparison.OrdinalIgnoreCase)) return t;
            }
            return null;
        }

        /// <summary>Ce territoire pose-t-il la question ?</summary>
        public static bool Pose(string code)
        {
            return Territoire(code) != null;
        }

        /// <summary>
        /// Les deux titres diffèrent par le **nombre** : CPS écrit « LES BRANCHEMENTS
        /// CLANDESTINS », VGP « BRANCHEMENT CLANDESTIN ». Témoin de la transcription.
        /// </summary>
        public static bool LesDeuxTitresDifferent()
        {
            return Territoires[0].Titre != Territoires[1].Titre;
        }

        // ─────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Le verdict, depuis trois comptes. Un compte négatif est traité comme zéro.
        ///
        /// L'ordre importe : **sans raccordement lu**, il n'y a rien à qualifier, et ce
        /// n'est pas une absence de branchement sur le terrain — c'est une absence au
        /// dessin, dont `COTATION ETUde` dit déjà jusqu'où le trait va.
        /// </summary>
        public static VerdictClandestin Juger(int boites, int raccordements,
                                              int sansBoiteEnAmont)
        {
            if (boites < 0) boites = 0;
            if (raccordements < 0) raccordements = 0;
            if (sansBoiteEnAmont < 0) sansBoiteEnAmont = 0;
            if (raccordements == 0) return VerdictClandestin.AucunRaccordementLu;
            if (sansBoiteEnAmont > 0) return VerdictClandestin.CandidatSansBoite;
            if (raccordements > boites)
                return VerdictClandestin.PlusDeRaccordementsQueDeBoites;
            return VerdictClandestin.AucunCandidat;
        }

        /// <summary>Le nom d'un verdict. Null hors des quatre valeurs.</summary>
        public static string NomVerdict(VerdictClandestin v)
        {
            switch (v)
            {
                case VerdictClandestin.AucunRaccordementLu:
                    return "aucun raccordement au reseau public n'est lu";
                case VerdictClandestin.AucunCandidat:
                    return "aucun candidat -- chaque raccordement passe par une boite";
                case VerdictClandestin.CandidatSansBoite:
                    return "CANDIDAT A VERIFIER AU DOSSIER -- raccordement sans boite";
                case VerdictClandestin.PlusDeRaccordementsQueDeBoites:
                    return "PLUS DE RACCORDEMENTS QUE DE BOITES";
                default: return null;
            }
        }

        /// <summary>
        /// Un verdict désigne-t-il un candidat à vérifier ? Ni l'absence de raccordement
        /// ni l'absence de candidat n'en sont un.
        /// </summary>
        public static bool DesigneUnCandidat(VerdictClandestin v)
        {
            return v == VerdictClandestin.CandidatSansBoite
                || v == VerdictClandestin.PlusDeRaccordementsQueDeBoites;
        }

        // ─────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// La réserve centrale, produite à chaque passage : « clandestin » n'est pas une
        /// géométrie.
        /// </summary>
        public static string ClandestinNEstPasUneGeometrie()
        {
            return "« CLANDESTIN » N'EST PAS UNE GEOMETRIE, ET AUCUN PLAN NE LE DIRA."
                 + " Le mot ne decrit pas un trace mais l'ABSENCE D'UNE AUTORISATION : un"
                 + " branchement clandestin et un branchement regulier peuvent etre, au"
                 + " trait pres, le MEME dessin. La difference est dans un dossier -- une"
                 + " demande, un accord, une convention --, jamais dans un plan. Ce"
                 + " passage ne rend donc aucun verdict de clandestinite, et il n'en"
                 + " rendra jamais : il DESIGNE DES CANDIDATS a verifier au dossier, et"
                 + " c'est tout ce qu'un dessin autorise.";
        }

        /// <summary>Pourquoi la boîte sert d'indice, et ce que l'indice vaut.</summary>
        public static string PourquoiLaBoiteSertDIndice()
        {
            return "LA BOITE EST L'INDICE, PAS LA PREUVE. Un branchement regulier passe"
                 + " par la boite de branchement -- c'est l'ouvrage de la limite, et"
                 + " COTATION LIMite, BPE, BOIte, DISpositif et MATerialisation en ont"
                 + " ecrit la reconnaissance a cinq reprises. Un raccordement qui atteint"
                 + " le reseau public SANS boite a son amont est donc un candidat :"
                 + " l'ouvrage obligatoire manque. Mais l'indice se retourne de deux"
                 + " facons. Une boite peut exister sur le terrain sans etre au dessin --"
                 + " COTATION LIMite l'a dit des le depart --, et un branchement regulier"
                 + " peut avoir ete autorise sans que le plan le montre. Un candidat n'est"
                 + " donc pas une anomalie : c'est une ligne de verification.";
        }

        /// <summary>
        /// Le lien avec `MODification` : deux échelles d'une même absence d'autorisation.
        /// </summary>
        public static string DeuxEchellesDUneMemeAbsence()
        {
            return "DEUX CONSTATS POUR UNE MEME ABSENCE, A DEUX ECHELLES. COTATION"
                 + " MODification traite « modification de la partie publique du"
                 + " branchement sans autorisation ? », posee par ONZE territoires ; ce"
                 + " passage traite le branchement ENTIER sans autorisation, pose par "
                 + NbTerritoiresQuiPosent.ToString(CultureInfo.InvariantCulture)
                 + " seulement -- CPS et VGP, qui lui consacrent chacun un article dont le"
                 + " TITRE porte le mot. Les onze autres ne posent pas la question du"
                 + " tout, ce qui ne veut pas dire qu'ils l'autorisent : leur reglement la"
                 + " traite ailleurs, hors du questionnaire. Les "
                 + BranchementRules.TypesRaccordement.Count
                       .ToString(CultureInfo.InvariantCulture) + " types de raccordement"
                 + " que MODification sait lire servent donc ici aussi, et ce fichier les"
                 + " reemploie sans les reecrire.";
        }

        /// <summary>
        /// La trace d'un raccordement, **déléguée** à
        /// <see cref="ModificationPubliqueRules.LireRaccordement"/> : aucune seconde
        /// lecture des huit types n'est écrite ici.
        /// </summary>
        public static TypeRaccordement TypeDuRaccordement(string texte)
        {
            return ModificationPubliqueRules.LireRaccordement(texte);
        }

        /// <summary>
        /// Ce raccordement laisse-t-il une trace forte ? Délégué à
        /// <see cref="ModificationPubliqueRules.Force"/>.
        /// </summary>
        public static bool TraceForte(TypeRaccordement t)
        {
            return ModificationPubliqueRules.Force(t) == ForceDeLaTrace.Forte;
        }

        /// <summary>Le bilan en une ligne. Jamais null.</summary>
        public static string Bilan(BilanClandestin b)
        {
            if (b == null) return "aucun bilan";
            return b.RaccordementsAuPublic.ToString(CultureInfo.InvariantCulture)
                 + " raccordement(s) au reseau public - "
                 + b.Boites.ToString(CultureInfo.InvariantCulture) + " boite(s) - "
                 + b.SansBoiteEnAmont.ToString(CultureInfo.InvariantCulture)
                 + " sans boite a l'amont -- " + NomVerdict(b.Verdict)
                 + (b.Territoire == null ? string.Empty
                    : " (" + b.Territoire.Code + ", " + b.Territoire.Article + ")");
        }

        /// <summary>Ce que le mode répond à un territoire qui ne pose pas la question.</summary>
        public static string HorsDesDeux(string code)
        {
            return "« " + (string.IsNullOrEmpty(code) ? "aucun" : code) + " » ne pose pas"
                 + " cette question : seuls " + NbTerritoiresQuiPosent
                       .ToString(CultureInfo.InvariantCulture) + " des "
                 + NbTerritoiresAuTotal.ToString(CultureInfo.InvariantCulture)
                 + " territoires de l'index la posent -- "
                 + Territoires[0].Code + " et " + Territoires[1].Code + ". Le releve des"
                 + " candidats suit quand meme, parce qu'un raccordement sans boite est un"
                 + " defaut d'ouvrage partout, et que COTATION LIMite le dit deja ; mais"
                 + " AUCUN article ne sera cite, parce qu'aucun n'existe pour ce"
                 + " territoire a ce constat.";
        }

        /// <summary>Pourquoi ce mode ne dessine rien.</summary>
        public static string PourquoiAucunDessin()
        {
            return "CE PASSAGE NE DESSINE RIEN, ET ICI LA RAISON EST DE FOND. Annoter un"
                 + " raccordement « clandestin » sur un plan serait inscrire au dessin une"
                 + " qualification que le dessin ne peut pas etablir -- et un plan annote"
                 + " circule. Les candidats se disent en console, a verifier au dossier.";
        }
    }
}
