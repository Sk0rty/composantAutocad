using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using AutoCADExtensions.Modules.Canalisations;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Le réseau avec lequel l'eau potable ne doit pas communiquer.</summary>
    public enum ReseauInterdit
    {
        /// <summary>Hors des deux.</summary>
        Aucun,
        /// <summary>Les eaux usées — onze territoires.</summary>
        EauxUsees,
        /// <summary>Les eaux pluviales — **T5 seul**, sous un autre titre.</summary>
        EauxPluviales
    }

    /// <summary>Ce que le plan dit de l'indépendance des réseaux.</summary>
    public enum VerdictAep
    {
        /// <summary>Aucune canalisation d'eau potable au plan : rien à confronter.</summary>
        AucuneAepAuPlan,
        /// <summary>De l'eau potable est au plan, et elle n'arrive à aucun ouvrage
        /// d'assainissement : l'indépendance est tenue sur ce que le plan montre.</summary>
        IndependanceTenue,
        /// <summary>
        /// Une canalisation d'eau potable arrive au **même ouvrage** qu'une canalisation
        /// d'assainissement : c'est l'interconnexion que les douze interdisent.
        /// </summary>
        InterconnexionLue
    }

    /// <summary>Un territoire qui pose la question de l'indépendance.</summary>
    public sealed class TerritoireAep
    {
        public string Code;
        public string Article;
        public string Titre;
        public string Libelle;
        public ReseauInterdit Reseau;
    }

    /// <summary>Ce que le mode a relevé.</summary>
    public sealed class BilanAep
    {
        public int CanauxAep;
        public int OuvragesMixtes;
        public TerritoireAep Territoire;
        public VerdictAep Verdict = VerdictAep.AucuneAepAuPlan;
    }

    /// <summary>
    /// **L'indépendance des réseaux intérieurs** — `COTATION AEP`.
    ///
    /// Le constat `aep_eu` : **douze** territoires sur treize, CPS excepté. Et c'est un
    /// constat que j'avais rangé à tort parmi ceux qui sont « hors du plan ».
    ///
    /// **Il est mesurable, et la machinerie existait déjà.** `PipeType` porte une valeur
    /// `EauPotable` depuis l'origine, et `RegardBranchementRules.Separativite` l'écarte
    /// explicitement de ses deux natures — « `EauPotable` et `Reseau` ne comptent dans
    /// aucune des deux : un réseau général est traité en unitaire, et l'eau potable n'est
    /// pas un effluent ». L'eau potable était donc **vue** et **mise de côté**, et
    /// personne n'avait posé la question qu'elle rend possible : une canalisation d'eau
    /// potable qui arrive au **même ouvrage** qu'une canalisation d'assainissement est
    /// exactement l'interconnexion que ces douze règlements interdisent. Voir
    /// <see cref="CeQueSeparativiteAvaitMisDeCote"/>.
    ///
    /// **T5 ne pose pas la même question.** Onze territoires écrivent « Raccordement AEP
    /// EU ? » ; T5 écrit « Raccordement AEP **EP** interdit ? », et le range sous
    /// « SÉPARATION DES EAUX PLUVIALES » là où huit autres disent « INDÉPENDANCE DES
    /// RÉSEAUX INTÉRIEURS » — sept d'entre eux mot pour mot, le titre le plus partagé
    /// du constat. Voir <see cref="T5ViseLePluvial"/>.
    ///
    /// **La réserve.** L'eau potable n'a **aucun calque** dans la série assainissement —
    /// le commentaire de `PipeType` le dit depuis l'origine. Elle ne se déclare donc que
    /// par la **nature** en XData, jamais par le calque : un plan où personne n'a
    /// renseigné la nature ne porte aucune AEP, et ce n'est pas une absence d'AEP.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class AepRules
    {
        /// <summary>Douze territoires posent la question, sur treize.</summary>
        public const int NbQuiPosent = 12;

        /// <summary>Le total de territoires de l'index.</summary>
        public const int NbTerritoiresAuTotal = 13;

        /// <summary>La clé canonique.</summary>
        public const string CleCanonique = "Q024";

        /// <summary>Le titre que huit territoires partagent, mot pour mot.</summary>
        public const string TitreLePlusPartage = "INDEPENDANCE DES RESEAUX INTERIEURS";

        /// <summary>Les douze territoires, relevés verbatim.</summary>
        public static readonly ReadOnlyCollection<TerritoireAep> Territoires =
            new ReadOnlyCollection<TerritoireAep>(new List<TerritoireAep>
            {
                T("T1", "ARTICLE 32",
                  "PROTECTION DU RESEAU D'ALIMENTATION EN EAU POTABLE",
                  "Raccordement AEP EU ?", ReseauInterdit.EauxUsees),
                T("T2", "ARTICLE 37", "INDEPENDANCE DU RESEAU INTERIEUR DES EAUX",
                  "Raccordement AEP EU ?", ReseauInterdit.EauxUsees),
                T("T4", "ARTICLE 44", TitreLePlusPartage,
                  "Raccordement AEP EU ?", ReseauInterdit.EauxUsees),
                T("T5", "ART 4.2", "SEPARATION DES EAUX PLUVIALES",
                  "Raccordement AEP EP interdit ?", ReseauInterdit.EauxPluviales),
                T("T6", "ARTICLE 46", TitreLePlusPartage,
                  "Raccordement AEP EU ?", ReseauInterdit.EauxUsees),
                T("T7", "ARTICLE 55", TitreLePlusPartage,
                  "Raccordement AEP EU ?", ReseauInterdit.EauxUsees),
                T("T8", "ARTICLE 48", TitreLePlusPartage,
                  "Raccordement AEP EU ?", ReseauInterdit.EauxUsees),
                T("T9", "ARTICLE 49", TitreLePlusPartage,
                  "Raccordement AEP EU ?", ReseauInterdit.EauxUsees),
                T("T10", "ARTICLE 44", "INDEPENDANCE DES RESEAUX INTERIEURS",
                  "Raccordement AEP EU ?", ReseauInterdit.EauxUsees),
                T("T11", "ARTICLE 11.2", "SEPARATIVITE DES RESEAUX PRIVATIFS",
                  "Raccordement AEP EU ?", ReseauInterdit.EauxUsees),
                T("T12", "ARTICLE 44", TitreLePlusPartage,
                  "Raccordement AEP EU ?", ReseauInterdit.EauxUsees),
                T("VGP", "ARTICLE 28", "INDEPENDANCE DES RESEAUX DE COLLECTE DES EAUX",
                  "Raccordement AEP - EU ?", ReseauInterdit.EauxUsees)
            });

        private static TerritoireAep T(string c, string a, string t, string l,
                                       ReseauInterdit r)
        {
            return new TerritoireAep { Code = c, Article = a, Titre = t, Libelle = l,
                Reseau = r };
        }

        /// <summary>Le territoire d'un code, ou null. La casse est ignorée.</summary>
        public static TerritoireAep Territoire(string code)
        {
            string k = (code ?? string.Empty).Trim();
            foreach (TerritoireAep t in Territoires)
            {
                if (string.Equals(t.Code, k, StringComparison.OrdinalIgnoreCase)) return t;
            }
            return null;
        }

        /// <summary>Ce territoire pose-t-il la question ?</summary>
        public static bool Pose(string code) { return Territoire(code) != null; }

        /// <summary>Les territoires qui visent ce réseau.</summary>
        public static string[] QuiVise(ReseauInterdit r)
        {
            List<string> l = new List<string>();
            foreach (TerritoireAep t in Territoires)
            {
                if (t.Reseau == r) l.Add(t.Code);
            }
            return l.ToArray();
        }

        /// <summary>Combien de territoires partagent <see cref="TitreLePlusPartage"/>.</summary>
        public static int CombienPartagentLeTitre()
        {
            int n = 0;
            foreach (TerritoireAep t in Territoires)
            {
                if (t.Titre == TitreLePlusPartage) n++;
            }
            return n;
        }

        /// <summary>La nature de canalisation que ce mode cherche.</summary>
        public static PipeType NatureCherchee() { return PipeType.EauPotable; }

        /// <summary>
        /// La nature d'assainissement avec laquelle le territoire interdit la
        /// communication. `Reseau` (général) pour <c>Aucun</c> — c'est la valeur neutre.
        /// </summary>
        public static PipeType NatureInterdite(ReseauInterdit r)
        {
            switch (r)
            {
                case ReseauInterdit.EauxUsees: return PipeType.EauxUsees;
                case ReseauInterdit.EauxPluviales: return PipeType.EauxPluviales;
                default: return PipeType.Reseau;
            }
        }

        /// <summary>
        /// Cette nature est-elle de l'eau potable ? La question est posée ainsi, et non
        /// par comparaison directe, pour que l'intention se lise à l'appel.
        /// </summary>
        public static bool EstEauPotable(PipeType t)
        {
            return t == PipeType.EauPotable;
        }

        /// <summary>
        /// Un ouvrage est-il **mixte** au sens de ce constat : l'eau potable y arrive
        /// **et** la nature interdite par le territoire aussi. Un ouvrage où l'eau potable
        /// arrive seule n'est pas une interconnexion.
        /// </summary>
        public static bool OuvrageMixte(IEnumerable<PipeType> natures,
                                        ReseauInterdit reseau)
        {
            if (natures == null) return false;
            PipeType interdite = NatureInterdite(reseau);
            bool aep = false, autre = false;
            foreach (PipeType t in natures)
            {
                if (EstEauPotable(t)) aep = true;
                else if (t == interdite) autre = true;
                // Sans territoire declare, TOUTE nature d'assainissement compte : le
                // releve se fait quand meme, et c'est l'article qui manquera.
                else if (reseau == ReseauInterdit.Aucun
                         && (t == PipeType.EauxUsees || t == PipeType.EauxPluviales))
                    autre = true;
            }
            return aep && autre;
        }

        /// <summary>Le verdict. Des comptes négatifs sont traités comme zéro.</summary>
        public static VerdictAep Juger(int canauxAep, int ouvragesMixtes)
        {
            if (canauxAep < 0) canauxAep = 0;
            if (ouvragesMixtes < 0) ouvragesMixtes = 0;
            if (ouvragesMixtes > 0) return VerdictAep.InterconnexionLue;
            if (canauxAep > 0) return VerdictAep.IndependanceTenue;
            return VerdictAep.AucuneAepAuPlan;
        }

        /// <summary>Le nom d'un verdict. Null hors des trois valeurs.</summary>
        public static string NomVerdict(VerdictAep v)
        {
            switch (v)
            {
                case VerdictAep.AucuneAepAuPlan:
                    return "aucune canalisation d'eau potable au plan";
                case VerdictAep.IndependanceTenue:
                    return "independance tenue sur ce que le plan montre";
                case VerdictAep.InterconnexionLue:
                    return "INTERCONNEXION LUE AU PLAN";
                default: return null;
            }
        }

        /// <summary>Le nom d'un réseau interdit. Null hors des trois valeurs.</summary>
        public static string NomReseau(ReseauInterdit r)
        {
            switch (r)
            {
                case ReseauInterdit.EauxUsees: return "les eaux usees";
                case ReseauInterdit.EauxPluviales: return "les eaux PLUVIALES";
                case ReseauInterdit.Aucun: return "aucun reseau nomme";
                default: return null;
            }
        }

        // ─────────────────────────────────────────────────────────────────────────────

        /// <summary>Ce que `Separativite` avait mis de côté. Texte produit.</summary>
        public static string CeQueSeparativiteAvaitMisDeCote()
        {
            return "CE CONSTAT EST MESURABLE, ET J'AVAIS DIT LE CONTRAIRE. Je l'avais"
                 + " range parmi les sept constats « hors du plan », avec la nature du"
                 + " rejet et l'activite exercee. C'etait faux, et la machinerie"
                 + " existait deja : PipeType porte une valeur EauPotable depuis"
                 + " l'origine, et RegardBranchementRules.Separativite l'ecarte"
                 + " EXPLICITEMENT de ses deux natures -- « EauPotable et Reseau ne"
                 + " comptent dans aucune des deux : un reseau general est traite en"
                 + " unitaire, et l'eau potable n'est pas un effluent ». L'eau potable"
                 + " etait donc VUE et MISE DE COTE, et personne n'avait pose la question"
                 + " qu'elle rend possible : une canalisation d'eau potable qui arrive au"
                 + " MEME OUVRAGE qu'une canalisation d'assainissement est exactement"
                 + " l'interconnexion que ces " + NbQuiPosent
                       .ToString(CultureInfo.InvariantCulture) + " reglements"
                 + " interdisent. Troisieme fois de cette serie qu'un releve retourne un"
                 + " « impossible » que j'avais prononce trop vite.";
        }

        /// <summary>T5 vise le pluvial. Texte produit.</summary>
        public static string T5ViseLePluvial()
        {
            string[] ep = QuiVise(ReseauInterdit.EauxPluviales);
            string[] eu = QuiVise(ReseauInterdit.EauxUsees);
            return "T5 NE POSE PAS LA MEME QUESTION QUE LES ONZE AUTRES."
                 + " " + eu.Length.ToString(CultureInfo.InvariantCulture)
                 + " territoires ecrivent « Raccordement AEP EU ? » ; "
                 + string.Join(", ", ep) + " ecrit « Raccordement AEP EP interdit ? », et"
                 + " le range sous « SEPARATION DES EAUX PLUVIALES » la ou "
                 + CombienPartagentLeTitre().ToString(CultureInfo.InvariantCulture)
                 + " autres disent « " + TitreLePlusPartage + " » mot pour mot. La nature"
                 + " confrontee a l'eau potable n'est donc pas la meme, et ce mode la"
                 + " prend du territoire : confronter l'AEP aux EU chez T5 repondrait a"
                 + " une question qu'il ne pose pas.";
        }

        /// <summary>L'eau potable n'a aucun calque. La réserve, produite à chaque passage.</summary>
        public static string LAepNaAucunCalque()
        {
            return "L'EAU POTABLE N'A AUCUN CALQUE DANS LA SERIE ASSAINISSEMENT, ET LE"
                 + " COMMENTAIRE DE PipeType LE DIT DEPUIS L'ORIGINE. Les "
                 + CalquePublicRules.CalquesDeCanalisation.Count
                       .ToString(CultureInfo.InvariantCulture) + " calques de"
                 + " canalisation du gabarit sont EU, EP, unitaire et suppose -- aucun"
                 + " n'est AEP. Une canalisation d'eau potable ne se declare donc que par"
                 + " sa NATURE en XData, jamais par son calque, et c'est COTATION"
                 + " CANALISATION ou RESEAU qui la pose. Consequence : un plan ou"
                 + " personne n'a renseigne les natures ne porte AUCUNE AEP au sens de ce"
                 + " mode, et ce n'est pas une absence d'eau potable -- c'est une absence"
                 + " de donnee. Le verdict le dit, il ne l'interprete pas.";
        }

        /// <summary>Le bilan en une ligne. Jamais null.</summary>
        public static string Bilan(BilanAep b)
        {
            if (b == null) return "aucun bilan";
            return b.CanauxAep.ToString(CultureInfo.InvariantCulture)
                 + " canalisation(s) d'eau potable - "
                 + b.OuvragesMixtes.ToString(CultureInfo.InvariantCulture)
                 + " ouvrage(s) mixte(s) -- " + NomVerdict(b.Verdict)
                 + (b.Territoire == null ? string.Empty
                    : " (" + b.Territoire.Code + ", " + b.Territoire.Article + ", contre "
                      + NomReseau(b.Territoire.Reseau) + ")");
        }

        /// <summary>Pourquoi ce mode ne dessine rien.</summary>
        public static string PourquoiAucunDessin()
        {
            return "CE PASSAGE NE DESSINE RIEN : les canalisations qu'il confronte sont"
                 + " deja posees, et leur nature est deja renseignee -- ou elle ne l'est"
                 + " pas, et aucun trait ne la devinera. Son seul resultat propre est une"
                 + " CONFRONTATION de natures a un meme ouvrage.";
        }
    }
}
