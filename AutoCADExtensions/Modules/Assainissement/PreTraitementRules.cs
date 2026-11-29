using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Les trois constats de la famille du prétraitement.</summary>
    public enum ConstatDePretraitement
    {
        /// <summary>Hors des trois.</summary>
        Aucun,
        /// <summary>`restaurant_graisses` — 12 territoires, T10 excepté.</summary>
        Graisses,
        /// <summary>`parking_hydrocarbures` — les 13.</summary>
        Hydrocarbures,
        /// <summary>`entretien_pretraitement` — 3 seulement : T10, CPS, VGP.</summary>
        Entretien
    }

    /// <summary>
    /// Les deux temps de la question, partout les mêmes : l'activité, puis le dispositif
    /// qu'elle exige.
    /// </summary>
    public enum TempsDeLaQuestion
    {
        /// <summary>Ni l'un ni l'autre.</summary>
        Aucun,
        /// <summary>« Restaurant, métiers de bouche ? » — l'activité exercée.</summary>
        LActivite,
        /// <summary>« **Associé à** restaurant, métiers de bouche ? » — le dispositif.</summary>
        LeDispositifAssocie
    }

    /// <summary>Ce que le plan peut dire de l'un des deux temps.</summary>
    public enum PorteeDuPlan
    {
        /// <summary>Le plan ne porte rien de cette question.</summary>
        HorsDuPlan,
        /// <summary>Le plan répond, depuis les symboles désormais posables.</summary>
        LisibleDepuisLeSymbole
    }

    /// <summary>Un territoire, pour l'un des trois constats.</summary>
    public sealed class TerritoirePretraitement
    {
        public string Code;
        public string Article;
        public string Titre;
        public ConstatDePretraitement Constat;
        /// <summary>
        /// Le seuil chiffré que ce territoire écrit, ou null quand il n'en écrit aucun.
        /// </summary>
        public string Seuil;
    }

    /// <summary>Ce que le mode a compté sur un dessin.</summary>
    public sealed class BilanPretraitement
    {
        public int SeparateursGraisses;
        public int SeparateursFecules;
        public int SeparateursHydrocarbures;
        public TerritoirePretraitement Territoire;
    }

    /// <summary>
    /// **Le prétraitement** — `COTATION PREtraitement`.
    ///
    /// Trois constats en un mode, et c'est le **référentiel** qui les groupe, non le
    /// confort : **CPS les range tous sous un seul article**, `ARTICLE 32`, avec quatre
    /// titres différents — et il y range même le stockage de produits liquides. VGP
    /// groupe de son côté les hydrocarbures et l'entretien sous `ARTICLE 68`. Voir
    /// <see cref="CpsRangeQuatreConstatsSousUnArticle"/>.
    ///
    /// **La question a deux temps, partout.** D'abord l'activité — « Restaurant, métiers
    /// de bouche ? », « Garage, station-service ? » —, ensuite le dispositif qu'elle
    /// exige, posé dans dix territoires sous la forme laconique « **Associé à** …? », que
    /// CPS et VGP sont les seuls à écrire en clair : « Séparateur à graisses associé
    /// présent et conforme ? », « Séparateur à graisses absent ou non conforme ? ».
    ///
    /// **Le premier temps reste hors du plan ; le second ne l'est plus.** Une activité ne
    /// se dessine pas. Un séparateur, depuis `COTATION SYMbole`, oui — et c'est tout ce
    /// que ce mode a gagné. Voir <see cref="DeuxTempsUnSeulAuPlan"/>.
    ///
    /// **Et les seuils se contredisent d'un facteur cinq.** T1 déclenche à « +100
    /// places », T2 à « +20 places VL ou +10 places PL ». Le jeu canonique écrit « > 100
    /// places », donc celui de T1. Neuf territoires n'écrivent **aucun** chiffre. Voir
    /// <see cref="DeuxSeuilsUnFacteurCinq"/>.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class PreTraitementRules
    {
        /// <summary>Le total de territoires de l'index.</summary>
        public const int NbTerritoiresAuTotal = 13;

        /// <summary>La clé canonique de l'activité de restauration.</summary>
        public const string CleRestaurant = "Q027";

        /// <summary>La clé canonique du séparateur à graisses.</summary>
        public const string CleSeparateurGraisses = "Q028";

        /// <summary>La clé canonique de l'activité de parking.</summary>
        public const string CleParking = "Q029";

        /// <summary>La clé canonique du séparateur à hydrocarbures.</summary>
        public const string CleSeparateurHydrocarbures = "Q030";

        /// <summary>Le seuil que T1 écrit, et que le jeu canonique reprend.</summary>
        public const string SeuilDeT1 = "+100 places";

        /// <summary>Le seuil que T2 écrit, cinq fois plus bas.</summary>
        public const string SeuilDeT2 = "+20 places VL ou +10 places PL";

        /// <summary>L'article sous lequel CPS range quatre constats.</summary>
        public const string ArticleFourreToutDeCps = "ARTICLE 32";

        /// <summary>Les quatre constats que CPS range sous cet article.</summary>
        public static readonly ReadOnlyCollection<string> QuatreConstatsDeCps =
            new ReadOnlyCollection<string>(new List<string>
            {
                "restaurant_graisses", "parking_hydrocarbures",
                "entretien_pretraitement", "stockage_produits_liquides"
            });

        /// <summary>
        /// La forme laconique du second temps, que dix territoires emploient. Relevée
        /// telle quelle.
        /// </summary>
        public const string FormeLaconique = "Associe a";

        /// <summary>Les territoires, par constat. Articles et titres verbatim.</summary>
        public static readonly ReadOnlyCollection<TerritoirePretraitement> Territoires =
            new ReadOnlyCollection<TerritoirePretraitement>(
                new List<TerritoirePretraitement>
            {
                // ── restaurant_graisses : douze, T10 excepte ─────────────────────────
                G("T1", "ARTICLE 21.1",
                  "RESTAURANTS, RESTAURATION COLLECTIVE, METIERS DE BOUCHE"),
                G("T2", "ARTICLE 17", "OBLIGATIONS D'ENTRETIEN PRETRAITEMENT"),
                G("T4", "ARTICLE 30", "OBLIGATION D'ENTRETIEN"),
                G("T5", "ART 3.13.1", "DEBOURBEUR / SEPARATEUR A GRAISSES"),
                G("T6", "ARTICLE 26 / ANNEXE 2",
                  "OBLIGATION D'ENTRETIEN DES OUVRAGES TECHNIQUES"),
                G("T7", "ARTICLE 33 / ANNEXE 1",
                  "OBLIGATION D'ENTRETIEN DES OUVRAGES TECHNIQUES"),
                G("T8", "ARTICLE 14 / ANNEXE 5", "PRESCRIPTIONS TECHNIQUES SPECIFIQUES"),
                G("T9", "ARTICLE 16 / ANNEXE 1", "PRESCRIPTIONS TECHNIQUES SPECIFIQUES"),
                G("T11", "ARTICLE 11.5", "OBLIGATION D'ENTRETIEN"),
                G("T12", "ANNEXE RESTAURATION",
                  "ACTIVITES ASSIMILEES DOMESTIQUES - RESTAURATION"),
                G("CPS", "ARTICLE 32", "DISPOSITIFS DE PRETRAITEMENT ET DE DEPOLLUTION"),
                G("VGP", "ARTICLE 62", "PRETRAITEMENTS (EUAD)"),

                // ── parking_hydrocarbures : les treize ───────────────────────────────
                H("T1", "ARTICLE 21.2",
                  "GARAGES, STATIONS-SERVICES, PARCS DE STATIONNEMENT, STATIONS DE LAVAGE",
                  SeuilDeT1),
                H("T2", "ARTICLE 20", "DISPOSITIFS DE PRETRAITEMENT ET DEPOLLUTION",
                  SeuilDeT2),
                H("T4", "ARTICLE 29", "DISPOSITIFS DE PRETRAITEMENT", null),
                H("T5", "ART 3.13.3", "DEBOURBEUR - SEPARATEUR A HYDROCARBURES", null),
                H("T6", "ARTICLE 19 / ANNEXE 2", "OBLIGATION DE PRETRAITEMENT", null),
                H("T7", "ARTICLE 25 / ANNEXE 1", "OBLIGATION DE PRETRAITEMENT", null),
                H("T8", "ARTICLE 22 / ANNEXE 5", "OBLIGATION DE PRETRAITEMENT", null),
                H("T9", "ARTICLE 32", "OBLIGATION D'ENTRETIEN DES OUVRAGES TECHNIQUES",
                  null),
                H("T10", "ARTICLE 28",
                  "CARACTERISTIQUES TECHNIQUES D'EVACUATION DES EAUX NON DOMESTIQUES",
                  null),
                H("T11", "ARTICLE 11.5", "OBLIGATION D'ENTRETIEN", null),
                H("T12", "ARTICLE 39", "DISPOSITIFS DE PRETRAITEMENT ET DE DEPOLLUTION",
                  null),
                H("CPS", "ARTICLE 32", "SEPARATEUR A HYDROCARBURES", null),
                H("VGP", "ARTICLE 68", "PRETRAITEMENTS - SEPARATEUR A HYDROCARBURES",
                  null),

                // ── entretien_pretraitement : trois seulement ────────────────────────
                E("T10", "ARTICLE 30",
                  "CARACTERISTIQUES TECHNIQUES D'EVACUATION DES EAUX NON DOMESTIQUES"),
                E("CPS", "ARTICLE 32", "OBLIGATION D'ENTRETIEN PRETRAITEMENTS"),
                E("VGP", "ARTICLE 68", "OBLIGATION D'ENTRETIEN DES PRETRAITEMENTS")
            });

        private static TerritoirePretraitement G(string c, string a, string t)
        {
            return new TerritoirePretraitement { Code = c, Article = a, Titre = t,
                Constat = ConstatDePretraitement.Graisses };
        }

        private static TerritoirePretraitement H(string c, string a, string t, string s)
        {
            return new TerritoirePretraitement { Code = c, Article = a, Titre = t,
                Constat = ConstatDePretraitement.Hydrocarbures, Seuil = s };
        }

        private static TerritoirePretraitement E(string c, string a, string t)
        {
            return new TerritoirePretraitement { Code = c, Article = a, Titre = t,
                Constat = ConstatDePretraitement.Entretien };
        }

        // ─────────────────────────────────────────────────────────────────────────────

        /// <summary>Le nom d'un constat. Null hors des quatre valeurs.</summary>
        public static string NomConstat(ConstatDePretraitement c)
        {
            switch (c)
            {
                case ConstatDePretraitement.Graisses: return "restaurant_graisses";
                case ConstatDePretraitement.Hydrocarbures:
                    return "parking_hydrocarbures";
                case ConstatDePretraitement.Entretien:
                    return "entretien_pretraitement";
                case ConstatDePretraitement.Aucun: return "aucun des trois";
                default: return null;
            }
        }

        /// <summary>Les territoires qui posent ce constat.</summary>
        public static string[] QuiPose(ConstatDePretraitement c)
        {
            List<string> l = new List<string>();
            foreach (TerritoirePretraitement t in Territoires)
            {
                if (t.Constat == c && !l.Contains(t.Code)) l.Add(t.Code);
            }
            return l.ToArray();
        }

        /// <summary>L'entrée d'un territoire pour un constat, ou null.</summary>
        public static TerritoirePretraitement Entree(string code,
                                                     ConstatDePretraitement c)
        {
            string k = (code ?? string.Empty).Trim();
            foreach (TerritoirePretraitement t in Territoires)
            {
                if (t.Constat == c
                    && string.Equals(t.Code, k, StringComparison.OrdinalIgnoreCase))
                    return t;
            }
            return null;
        }

        /// <summary>Les constats qu'un territoire pose, dans l'ordre de l'énumération.</summary>
        public static ConstatDePretraitement[] ConstatsDe(string code)
        {
            List<ConstatDePretraitement> l = new List<ConstatDePretraitement>();
            foreach (ConstatDePretraitement c in new[] {
                ConstatDePretraitement.Graisses, ConstatDePretraitement.Hydrocarbures,
                ConstatDePretraitement.Entretien })
            {
                if (Entree(code, c) != null) l.Add(c);
            }
            return l.ToArray();
        }

        /// <summary>Les territoires qui écrivent un seuil chiffré : **deux**.</summary>
        public static string[] QuiChiffreUnSeuil()
        {
            List<string> l = new List<string>();
            foreach (TerritoirePretraitement t in Territoires)
            {
                if (t.Seuil != null && !l.Contains(t.Code)) l.Add(t.Code);
            }
            return l.ToArray();
        }

        // ─────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Ce que le plan porte de l'un des deux temps. L'activité est hors du plan ;
        /// le dispositif se lit depuis les symboles ajoutés à la charte.
        /// </summary>
        public static PorteeDuPlan Portee(TempsDeLaQuestion t)
        {
            return t == TempsDeLaQuestion.LeDispositifAssocie
                ? PorteeDuPlan.LisibleDepuisLeSymbole : PorteeDuPlan.HorsDuPlan;
        }

        /// <summary>Le nom d'un temps. Null hors des trois valeurs.</summary>
        public static string NomTemps(TempsDeLaQuestion t)
        {
            switch (t)
            {
                case TempsDeLaQuestion.LActivite: return "l'activite exercee";
                case TempsDeLaQuestion.LeDispositifAssocie:
                    return "le dispositif associe";
                case TempsDeLaQuestion.Aucun: return "aucun des deux temps";
                default: return null;
            }
        }

        /// <summary>Le nom d'une portée. Null hors des deux valeurs.</summary>
        public static string NomPortee(PorteeDuPlan p)
        {
            switch (p)
            {
                case PorteeDuPlan.HorsDuPlan: return "HORS DU PLAN";
                case PorteeDuPlan.LisibleDepuisLeSymbole:
                    return "lisible depuis le symbole";
                default: return null;
            }
        }

        /// <summary>Le symbole qu'un constat fait lire. <c>Aucun</c> pour l'entretien.</summary>
        public static ObjetDeConstat SymboleDe(ConstatDePretraitement c)
        {
            switch (c)
            {
                case ConstatDePretraitement.Graisses:
                    return ObjetDeConstat.SeparateurGraisses;
                case ConstatDePretraitement.Hydrocarbures:
                    return ObjetDeConstat.SeparateurHydrocarbures;
                default: return ObjetDeConstat.Aucun;
            }
        }

        // ─────────────────────────────────────────────────────────────────────────────

        /// <summary>CPS range quatre constats sous un seul article. Texte produit.</summary>
        public static string CpsRangeQuatreConstatsSousUnArticle()
        {
            return "CPS RANGE QUATRE CONSTATS SOUS UN SEUL ARTICLE, ET C'EST POURQUOI CE"
                 + " MODE EN TRAITE TROIS. Son " + ArticleFourreToutDeCps + " porte "
                 + QuatreConstatsDeCps.Count.ToString(CultureInfo.InvariantCulture)
                 + " constats de l'index -- " + string.Join(", ", Tableau(QuatreConstatsDeCps))
                 + " -- sous quatre titres differents : « DISPOSITIFS DE PRETRAITEMENT ET"
                 + " DE DEPOLLUTION », « SEPARATEUR A HYDROCARBURES », « OBLIGATION"
                 + " D'ENTRETIEN PRETRAITEMENTS » et « PRESCRIPTIONS STOCKAGES PRODUITS"
                 + " LIQUIDES ». VGP groupe de son cote les hydrocarbures et l'entretien"
                 + " sous ARTICLE 68. Le groupement n'est donc pas un confort de ce"
                 + " passage : c'est celui du referentiel. Le stockage, lui, reste a part"
                 + " ici, parce que VGP l'isole sous ARTICLE 69 et que la retention n'est"
                 + " pas un pretraitement.";
        }

        /// <summary>Deux temps, un seul au plan. Texte produit.</summary>
        public static string DeuxTempsUnSeulAuPlan()
        {
            return "LA QUESTION A DEUX TEMPS, ET LE PREMIER NE SE DESSINE PAS. D'abord"
                 + " l'ACTIVITE -- « Restaurant, metiers de bouche ? », « Garage,"
                 + " station-service ? » --, ensuite le DISPOSITIF qu'elle exige, pose"
                 + " dans dix territoires sous la forme laconique « " + FormeLaconique
                 + " ...? » que CPS et VGP sont les seuls a ecrire en clair. Une activite"
                 + " n'est pas une entite de dessin : aucun trait ne dit qu'un local est"
                 + " un restaurant, et le plan ne le dira jamais. Le SECOND temps, lui,"
                 + " n'est plus hors de portee : le separateur a desormais un symbole,"
                 + " pose par COTATION SYMbole, et ce mode le compte. C'est tout ce qu'il"
                 + " a gagne -- et c'est la moitie de la question, pas la question.";
        }

        /// <summary>Deux seuils, un facteur cinq. Texte produit.</summary>
        public static string DeuxSeuilsUnFacteurCinq()
        {
            string[] chiffres = QuiChiffreUnSeuil();
            return "DEUX SEUILS CHIFFRES AU CORPUS, ET ILS DIFFERENT D'UN FACTEUR CINQ."
                 + " T1 declenche le separateur a hydrocarbures a « " + SeuilDeT1
                 + " », T2 a « " + SeuilDeT2 + " » : vingt vehicules legers contre cent"
                 + " places. Le jeu canonique reprend celui de T1 -- " + CleParking
                 + " ecrit « Parking > 100 places / station-service » --, donc transposer"
                 + " depuis T1 appliquerait a T2 un seuil cinq fois trop haut, et un"
                 + " parking de trente places y serait declare hors sujet alors que son"
                 + " reglement l'exige. Seuls " + chiffres.Length
                       .ToString(CultureInfo.InvariantCulture) + " territoires sur "
                 + NbTerritoiresAuTotal.ToString(CultureInfo.InvariantCulture)
                 + " ecrivent un chiffre -- " + string.Join(" et ", chiffres) + " ; les"
                 + " onze autres disent « parking couvert », « activite a hydrocarbures »"
                 + " ou « lieu de stockage », sans nombre. Et le COMPTE DE PLACES n'est de"
                 + " toute facon pas au plan : ce mode ne juge donc aucun seuil, il les"
                 + " nomme.";
        }

        /// <summary>Ce que le symbole ne rend pas lisible pour autant.</summary>
        public static string CeQueLeSymboleNeDitPas()
        {
            return "LE SYMBOLE DIT QUE L'OUVRAGE EST LA, PAS QU'IL CONVIENT. Trois"
                 + " questions restent entieres. La CONFORMITE : CPS demande « separateur"
                 + " a graisses associe present ET CONFORME ? », VGP « absent OU NON"
                 + " CONFORME ? » -- une conformite se juge sur un dimensionnement et une"
                 + " norme produit, pas sur un bloc. L'ENTRETIEN : trois territoires en"
                 + " font un constat a part, et un plan ne porte pas de date de vidange."
                 + " Et l'ACTIVITE qui exige l'ouvrage, qui n'est pas au dessin. Poser le"
                 + " symbole a leve UN obstacle sur quatre, et c'etait celui qui empechait"
                 + " de commencer.";
        }

        /// <summary>Le bilan en une ligne. Jamais null.</summary>
        public static string Bilan(BilanPretraitement b)
        {
            if (b == null) return "aucun bilan";
            return b.SeparateursGraisses.ToString(CultureInfo.InvariantCulture)
                 + " separateur(s) a graisses - "
                 + b.SeparateursFecules.ToString(CultureInfo.InvariantCulture)
                 + " a fecules - "
                 + b.SeparateursHydrocarbures.ToString(CultureInfo.InvariantCulture)
                 + " a hydrocarbures"
                 + (b.Territoire == null ? string.Empty
                    : " (" + b.Territoire.Code + ", " + b.Territoire.Article + ")");
        }

        /// <summary>Pourquoi ce mode ne dessine rien — c'est `SYMbole` qui dessine.</summary>
        public static string PourquoiAucunDessin()
        {
            return "CE PASSAGE NE DESSINE RIEN : c'est COTATION SYMbole qui pose les"
                 + " separateurs, et celui-ci les COMPTE. La separation est volontaire --"
                 + " poser un ouvrage est un releve de terrain, le confronter au reglement"
                 + " est un controle, et melanger les deux ferait qu'un controle creerait"
                 + " ce qu'il est cense constater.";
        }

        private static string[] Tableau(ReadOnlyCollection<string> l)
        {
            string[] a = new string[l.Count];
            for (int i = 0; i < l.Count; i++) a[i] = l[i];
            return a;
        }
    }
}
