using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Les familles de rejet que les règlements interdisent.</summary>
    public enum FamilleDeRejet
    {
        /// <summary>Hors des quatre.</summary>
        Aucune,
        /// <summary>Matières solides, déchets, contenu de fosses, ordures, lingettes.</summary>
        MatieresSolides,
        /// <summary>Substances dangereuses : hydrocarbures, corrosifs, inflammables.</summary>
        SubstancesDangereuses,
        /// <summary>Produits encrassants, corps gras, graisses.</summary>
        ProduitsEncrassants,
        /// <summary>Température supérieure au seuil — le **seul chiffre** du constat.</summary>
        Temperature
    }

    /// <summary>Ce que le plan peut dire d'une famille.</summary>
    public enum LisibiliteDuRejet
    {
        /// <summary>Rien au plan ne porte cette famille.</summary>
        Rien,
        /// <summary>
        /// Une **trace** peut en être annotée : des matières solides laissent un dépôt,
        /// une obstruction, que l'ITV nomme et que `A700` porte.
        /// </summary>
        UneTracePeutEtreAnnotee
    }

    /// <summary>Ce que le mode a relevé.</summary>
    public sealed class BilanRejets
    {
        /// <summary>Annotations d'observation évoquant un dépôt ou une obstruction.</summary>
        public int TracesDeMatieresSolides;
        /// <summary>Annotations au vocabulaire contrôlé, toutes familles.</summary>
        public int Annotations;
        public string Territoire;
    }

    /// <summary>
    /// **Les déversements interdits** — `COTATION REJets`.
    ///
    /// Le constat `rejets_interdits` : **les treize** territoires, **vingt** libellés —
    /// le plus bavard de tout l'index. Et c'est, pour l'essentiel, le constat qu'un plan
    /// ne peut pas trancher : la **nature chimique** d'un effluent ne se dessine pas.
    ///
    /// **Mais une chose y est remarquable, et c'est un chiffre.** Le seuil de
    /// **30 °C** est écrit par **douze** territoires sur treize, mot pour mot. Dans un
    /// corpus où `COTATION PREtraitement` a trouvé deux seuils de parking qui diffèrent
    /// d'un facteur cinq, et où `COTATION PIScine` a trouvé cinq conditions pour une
    /// question, c'est le nombre le plus **stable** qu'on y ait rencontré. Voir
    /// <see cref="LeSeuilLePlusStableDuCorpus"/>.
    ///
    /// **Et une famille sur quatre laisse une trace.** Les matières solides — déchets,
    /// contenu de fosses, ordures ménagères, lingettes, « produits issus d'un curage »
    /// chez T10 — produisent un **dépôt** ou une **obstruction**, que le vocabulaire
    /// contrôlé nomme et que `A700-OBSERVATIONS` porte déjà. Ce mode ne lit donc pas le
    /// rejet : il lit sa **trace**, quand quelqu'un l'a annotée. Voir
    /// <see cref="UneFamilleSurQuatreLaisseUneTrace"/>.
    ///
    /// Les trois autres familles ne laissent rien qu'un plan puisse porter, et aucun
    /// symbole n'y changerait quelque chose : un hydrocarbure n'est pas un ouvrage.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class RejetsInterditsRules
    {
        /// <summary>Les treize territoires posent le constat.</summary>
        public const int NbQuiPosent = 13;

        /// <summary>Le nombre de libellés distincts : **vingt**, le plus bavard de l'index.</summary>
        public const int NbLibellesDistincts = 20;

        /// <summary>Les clés canoniques : le rejet interdit, et la température.</summary>
        public const string CleRejet = "Q020";

        /// <summary>La clé canonique de la température.</summary>
        public const string CleTemperature = "Q021";

        /// <summary>
        /// Le seuil de température, en degrés Celsius : **30**. Écrit par douze
        /// territoires sur treize, mot pour mot, et repris par `Q021`.
        /// </summary>
        public const double SeuilTemperatureC = 30.0;

        /// <summary>Combien de territoires écrivent ce seuil : **douze**.</summary>
        public const int CombienEcriventLeSeuil = 12;

        /// <summary>
        /// Les mots que le vocabulaire contrôlé donne à la trace d'une matière solide.
        /// Relevés dans `vocabulaire_controle_arod.md` et `logique_metier_plan_arod.md` —
        /// ce ne sont pas des mots choisis ici.
        /// </summary>
        public static readonly ReadOnlyCollection<string> MotsDeLaTrace =
            new ReadOnlyCollection<string>(new List<string>
            {
                "depot", "obstruction", "encrassement", "stagnation"
            });

        /// <summary>Les quatre familles, dans l'ordre des libellés.</summary>
        public static FamilleDeRejet[] LesQuatre()
        {
            return new[] { FamilleDeRejet.MatieresSolides,
                           FamilleDeRejet.SubstancesDangereuses,
                           FamilleDeRejet.ProduitsEncrassants,
                           FamilleDeRejet.Temperature };
        }

        /// <summary>Le nom d'une famille. Null hors des cinq valeurs.</summary>
        public static string NomFamille(FamilleDeRejet f)
        {
            switch (f)
            {
                case FamilleDeRejet.MatieresSolides:
                    return "matieres solides, dechets, contenu de fosses";
                case FamilleDeRejet.SubstancesDangereuses:
                    return "substances dangereuses (hydrocarbures, corrosifs)";
                case FamilleDeRejet.ProduitsEncrassants:
                    return "produits encrassants, corps gras";
                case FamilleDeRejet.Temperature:
                    return "temperature superieure a "
                         + SeuilTemperatureC.ToString("0", CultureInfo.InvariantCulture)
                         + " degres";
                case FamilleDeRejet.Aucune: return "aucune des quatre";
                default: return null;
            }
        }

        /// <summary>
        /// Ce que le plan porte de cette famille. **Une sur quatre** laisse une trace
        /// annotable ; les trois autres, rien.
        /// </summary>
        public static LisibiliteDuRejet Lisibilite(FamilleDeRejet f)
        {
            return f == FamilleDeRejet.MatieresSolides
                ? LisibiliteDuRejet.UneTracePeutEtreAnnotee : LisibiliteDuRejet.Rien;
        }

        /// <summary>Le nom d'une lisibilité. Null hors des deux valeurs.</summary>
        public static string NomLisibilite(LisibiliteDuRejet l)
        {
            switch (l)
            {
                case LisibiliteDuRejet.Rien: return "RIEN AU PLAN";
                case LisibiliteDuRejet.UneTracePeutEtreAnnotee:
                    return "une trace peut en etre annotee";
                default: return null;
            }
        }

        /// <summary>Combien des quatre familles laissent une trace : **une**.</summary>
        public static int CombienLaissentUneTrace()
        {
            int n = 0;
            foreach (FamilleDeRejet f in LesQuatre())
            {
                if (Lisibilite(f) == LisibiliteDuRejet.UneTracePeutEtreAnnotee) n++;
            }
            return n;
        }

        /// <summary>
        /// Cette annotation évoque-t-elle la trace d'une matière solide ? La lecture
        /// délègue le dépouillement d'accent à
        /// <see cref="BoiteBranchementRules.SansAccent"/>, et les mots viennent du
        /// vocabulaire contrôlé.
        /// </summary>
        public static bool EvoqueUneTrace(string texte)
        {
            string t = BoiteBranchementRules.SansAccent(
                (texte ?? string.Empty).ToLowerInvariant());
            if (t.Length == 0) return false;
            foreach (string m in MotsDeLaTrace)
            {
                if (t.Contains(m)) return true;
            }
            return false;
        }

        /// <summary>
        /// Une température dépasse-t-elle le seuil ? NaN rend faux — une température
        /// absente n'est pas une température excessive.
        /// </summary>
        public static bool DepasseLeSeuil(double degresC)
        {
            if (double.IsNaN(degresC) || double.IsInfinity(degresC)) return false;
            return degresC > SeuilTemperatureC;
        }

        // ─────────────────────────────────────────────────────────────────────────────

        /// <summary>Le seuil le plus stable du corpus. Texte produit.</summary>
        public static string LeSeuilLePlusStableDuCorpus()
        {
            return "LE SEUL CHIFFRE DE CE CONSTAT EST AUSSI LE PLUS STABLE DU CORPUS."
                 + " Le seuil de "
                 + SeuilTemperatureC.ToString("0", CultureInfo.InvariantCulture)
                 + " degres est ecrit par " + CombienEcriventLeSeuil
                       .ToString(CultureInfo.InvariantCulture) + " territoires sur "
                 + NbQuiPosent.ToString(CultureInfo.InvariantCulture)
                 + ", mot pour mot, et " + CleTemperature + " le reprend. Il faut mesurer"
                 + " ce que cela vaut : COTATION PREtraitement a trouve deux seuils de"
                 + " parking qui different d'un FACTEUR CINQ, COTATION PIScine cinq"
                 + " conditions pour une seule question, COTATION NOMbre huit unites de"
                 + " compte. Ici, douze territoires sur treize ecrivent le meme nombre."
                 + " C'est le seul endroit du corpus ou la transposition depuis T1 ne"
                 + " risque rien -- et ce mode ne mesure pourtant aucune temperature,"
                 + " parce qu'un plan n'en porte pas : il la NOMME, pour qu'elle soit"
                 + " relevee sur site avec la bonne valeur.";
        }

        /// <summary>Une famille sur quatre laisse une trace. Texte produit.</summary>
        public static string UneFamilleSurQuatreLaisseUneTrace()
        {
            return "UNE FAMILLE SUR QUATRE LAISSE UNE TRACE, LES TROIS AUTRES RIEN."
                 + " Les MATIERES SOLIDES -- dechets, contenu de fosses, ordures"
                 + " menageres, lingettes, « produits issus d'un curage » chez T10 --"
                 + " produisent un depot ou une obstruction, et le vocabulaire controle"
                 + " les nomme : " + string.Join(", ", Tableau(MotsDeLaTrace))
                 + ". A700-OBSERVATIONS les porte deja, DEFAUT les pose, et COTATION ITV"
                 + " verifie qu'elles sont au lexique. Ce mode ne lit donc pas le REJET,"
                 + " il lit sa TRACE -- et seulement quand quelqu'un l'a annotee. Les"
                 + " trois autres familles ne laissent rien qu'un plan puisse porter, et"
                 + " aucun symbole n'y changerait quelque chose : un hydrocarbure n'est"
                 + " pas un ouvrage, une temperature n'est pas une geometrie. C'est la"
                 + " difference avec les sept constats que les symboles ont ouverts.";
        }

        /// <summary>Le constat le plus bavard de l'index. Texte produit.</summary>
        public static string LePlusBavardDeLIndex()
        {
            return "LE CONSTAT LE PLUS BAVARD DE L'INDEX : "
                 + NbLibellesDistincts.ToString(CultureInfo.InvariantCulture)
                 + " LIBELLES POUR " + NbQuiPosent
                       .ToString(CultureInfo.InvariantCulture) + " TERRITOIRES. La plupart"
                 + " groupent les interdits par trois questions -- solides, substances"
                 + " dangereuses, encrassants plus temperature --, T2 en pose quatre et"
                 + " T10 cinq, en nommant separement le WC chimique, les produits de"
                 + " curage, les ordures menageres et les lingettes. T1, lui, n'en pose"
                 + " que DEUX. La liste des substances varie d'un reglement a l'autre"
                 + " -- radioactives chez T6 et T7, composes cycliques hydroxyles et"
                 + " solvants chlores chez T2 -- et ce mode ne la reproduit pas : ces"
                 + " listes sont au reglement, et les citer ici les figerait.";
        }

        /// <summary>Le bilan en une ligne. Jamais null.</summary>
        public static string Bilan(BilanRejets b)
        {
            if (b == null) return "aucun bilan";
            return b.Annotations.ToString(CultureInfo.InvariantCulture)
                 + " annotation(s) lue(s), dont "
                 + b.TracesDeMatieresSolides.ToString(CultureInfo.InvariantCulture)
                 + " evoquant un depot ou une obstruction"
                 + (string.IsNullOrEmpty(b.Territoire) ? string.Empty
                    : " (" + b.Territoire + ")");
        }

        /// <summary>Pourquoi ce mode ne dessine rien.</summary>
        public static string PourquoiAucunDessin()
        {
            return "CE PASSAGE NE DESSINE RIEN, ET ICI AUCUN SYMBOLE NE LE RENDRAIT"
                 + " POSSIBLE. Les sept constats que COTATION SYMbole a ouverts avaient"
                 + " tous un OBJET -- un separateur, un broyeur, une cuve. Un rejet"
                 + " interdit n'en a pas : c'est une substance et une temperature. Sa"
                 + " trace, elle, est deja dessinee par DEFAUT quand elle existe.";
        }

        private static string[] Tableau(ReadOnlyCollection<string> l)
        {
            string[] a = new string[l.Count];
            for (int i = 0; i < l.Count; i++) a[i] = l[i];
            return a;
        }
    }
}
