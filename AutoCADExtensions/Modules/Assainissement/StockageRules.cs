using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Ce que le plan peut dire du stockage de produits liquides.</summary>
    public enum VerdictStockage
    {
        /// <summary>Aucune cuve au plan.</summary>
        AucuneCuveAuPlan,
        /// <summary>
        /// Une cuve est au plan, et le symbole porte sa rétention : le dessin **affirme**
        /// la rétention, il ne peut pas en constater l'absence.
        /// </summary>
        CuveAvecRetentionAffirmee,
        /// <summary>
        /// Une annotation d'observation signale l'absence de rétention. Ce fut longtemps
        /// la **seule** voie par laquelle le dessin pouvait porter le défaut.
        /// </summary>
        AbsenceAnnotee,
        /// <summary>
        /// Une cuve **sans rétention** est dessinée : le dixième symbole dit l'absence
        /// que la cuve avec rétention ne savait que nier. C'est la voie la plus directe,
        /// et elle n'existait pas quand ce fichier a été écrit.
        /// </summary>
        AbsenceDessinee
    }

    /// <summary>Un territoire qui pose la question du stockage.</summary>
    public sealed class TerritoireStockage
    {
        public string Code;
        public string Article;
        public string Titre;
    }

    /// <summary>Ce que le mode a relevé.</summary>
    public sealed class BilanStockage
    {
        public int Cuves;
        /// <summary>
        /// Cuves dessinées **sans** rétention. Ce compte n'existait pas : il n'y avait
        /// pas de bloc à compter.
        /// </summary>
        public int CuvesSansRetention;
        public int AnnotationsDAbsence;
        public TerritoireStockage Territoire;
        public VerdictStockage Verdict = VerdictStockage.AucuneCuveAuPlan;
    }

    /// <summary>
    /// **Le stockage de produits liquides** — `COTATION STOckage`.
    ///
    /// Le constat `stockage_produits_liquides` : **deux** territoires sur treize, et un
    /// **libellé identique** chez les deux — « Défaut de stockage produits liquides
    /// (absence rétention) ? ». CPS le range dans son `ARTICLE 32` fourre-tout, celui qui
    /// porte quatre constats ; VGP l'isole à l'`ARTICLE 69`, titré « STOCKAGE AVEC
    /// RÉTENTION ».
    ///
    /// **Ce mode a trouvé une limite de la charte, et elle est levée.** Il constatait que
    /// le symbole `Cuve avec retention` porte **deux** enveloppes — la cuve et sa
    /// rétention — et que le dessiner **affirme** donc la rétention, alors que la question
    /// porte sur son absence ; il concluait qu'il manquait un **dixième** symbole. Ce
    /// dixième symbole existe : `Cuve sans retention`. Voir
    /// <see cref="LaLimiteEstLevee"/>.
    ///
    /// **Trois voies coexistent donc**, de la plus directe à la plus faible : la cuve
    /// **sans** rétention, que le symbole dit lui-même ; l'**annotation** sur
    /// `A700-OBSERVATIONS`, que `DEFAUT` pose et que `COTATION DEFauts` lit, et qui dit
    /// sur site ce que le dessin ne portait pas ; et la cuve **avec** rétention, qui ne
    /// fait qu'affirmer. Ce mode dit laquelle a répondu.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class StockageRules
    {
        /// <summary>Deux territoires posent la question, sur treize.</summary>
        public const int NbQuiPosent = 2;

        /// <summary>Le total de territoires de l'index.</summary>
        public const int NbTerritoiresAuTotal = 13;

        /// <summary>Le libellé, identique chez les deux. Relevé tel quel.</summary>
        public const string LibelleUnique =
            "Defaut de stockage produits liquides (absence retention) ?";

        /// <summary>
        /// Les mots qu'une annotation doit porter pour valoir constat d'absence. Ce ne
        /// sont **pas** des mots inventés : ils viennent du libellé lui-même.
        /// </summary>
        public static readonly ReadOnlyCollection<string> MotsDeLAnnotation =
            new ReadOnlyCollection<string>(new List<string>
            {
                "retention", "cuve", "stockage"
            });

        /// <summary>Les deux territoires, relevés verbatim.</summary>
        public static readonly ReadOnlyCollection<TerritoireStockage> Territoires =
            new ReadOnlyCollection<TerritoireStockage>(new List<TerritoireStockage>
            {
                new TerritoireStockage { Code = "CPS", Article = "ARTICLE 32",
                    Titre = "PRESCRIPTIONS STOCKAGES PRODUITS LIQUIDES" },
                new TerritoireStockage { Code = "VGP", Article = "ARTICLE 69",
                    Titre = "STOCKAGE AVEC RETENTION" }
            });

        /// <summary>Le territoire d'un code, ou null. La casse est ignorée.</summary>
        public static TerritoireStockage Territoire(string code)
        {
            string c = (code ?? string.Empty).Trim();
            foreach (TerritoireStockage t in Territoires)
            {
                if (string.Equals(t.Code, c, StringComparison.OrdinalIgnoreCase)) return t;
            }
            return null;
        }

        /// <summary>Ce territoire pose-t-il la question ?</summary>
        public static bool Pose(string code) { return Territoire(code) != null; }

        /// <summary>
        /// Cette annotation parle-t-elle de rétention ? La casse et les accents sont
        /// dépouillés par la table de <see cref="BoiteBranchementRules.SansAccent"/>, et
        /// aucun second dépouillement n'est écrit ici.
        /// </summary>
        public static bool ParleDeRetention(string texte)
        {
            string t = BoiteBranchementRules.SansAccent(
                (texte ?? string.Empty).ToLowerInvariant());
            if (t.Length == 0) return false;
            foreach (string m in MotsDeLAnnotation)
            {
                if (t.Contains(m)) return true;
            }
            return false;
        }

        /// <summary>
        /// Le verdict. Une annotation d'absence **l'emporte** sur une cuve dessinée :
        /// l'opérateur a constaté quelque chose que le symbole ne peut pas dire.
        /// </summary>
        public static VerdictStockage Juger(int cuves, int annotations)
        {
            return Juger(cuves, 0, annotations);
        }

        /// <summary>
        /// Le verdict, depuis les trois comptes. L'ordre dit la **force** de chaque
        /// voie : une cuve dessinée sans rétention est le constat le plus direct — le
        /// symbole le dit lui-même —, puis vient l'annotation, qui dit sur site ce que le
        /// dessin ne portait pas, et enfin la cuve avec rétention, qui ne fait
        /// qu'affirmer.
        /// </summary>
        public static VerdictStockage Juger(int cuves, int cuvesSansRetention,
                                            int annotations)
        {
            if (cuves < 0) cuves = 0;
            if (cuvesSansRetention < 0) cuvesSansRetention = 0;
            if (annotations < 0) annotations = 0;
            if (cuvesSansRetention > 0) return VerdictStockage.AbsenceDessinee;
            if (annotations > 0) return VerdictStockage.AbsenceAnnotee;
            if (cuves > 0) return VerdictStockage.CuveAvecRetentionAffirmee;
            return VerdictStockage.AucuneCuveAuPlan;
        }

        /// <summary>Le nom d'un verdict. Null hors des trois valeurs.</summary>
        public static string NomVerdict(VerdictStockage v)
        {
            switch (v)
            {
                case VerdictStockage.AucuneCuveAuPlan: return "aucune cuve au plan";
                case VerdictStockage.CuveAvecRetentionAffirmee:
                    return "CUVE AU PLAN, retention AFFIRMEE par le symbole";
                case VerdictStockage.AbsenceAnnotee:
                    return "ABSENCE DE RETENTION ANNOTEE sur A700";
                case VerdictStockage.AbsenceDessinee:
                    return "ABSENCE DE RETENTION DESSINEE -- cuve sans retention";
                default: return null;
            }
        }

        // ─────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// La limite de la charte, dite en clair : le symbole affirme ce que la question
        /// nie.
        /// </summary>
        public static string LaLimiteEstLevee()
        {
            return "LA LIMITE QUE CE PASSAGE AVAIT TROUVEE EST LEVEE, ET IL AVAIT RAISON"
                 + " DE LA TROUVER. Il ecrivait que le bloc « "
                 + SymbolesConstatsRules.NomDuBloc(ObjetDeConstat.CuveAvecRetention)
                 + " » porte DEUX enveloppes -- la cuve et sa retention --, que le"
                 + " dessiner AFFIRME donc la retention, et que l'absence d'une enveloppe"
                 + " dans un symbole qui l'inclut n'etait pas representable : il concluait"
                 + " qu'il manquait un DIXIEME symbole, « cuve sans retention ». Ce"
                 + " dixieme symbole existe -- « "
                 + SymbolesConstatsRules.NomDuBloc(ObjetDeConstat.CuveSansRetention)
                 + " » --, et l'absence se dessine desormais. Trois voies coexistent donc,"
                 + " de la plus directe a la plus faible : la cuve SANS retention, que le"
                 + " symbole dit lui-meme ; l'ANNOTATION, qui dit sur site ce que le"
                 + " dessin ne portait pas ; et la cuve AVEC retention, qui ne fait"
                 + " qu'affirmer. C'est un controle qui a reclame le symbole, pas une"
                 + " relecture.";
        }

        /// <summary>L'annotation, seule voie du défaut.</summary>
        public static string LAnnotationResteUneVoie()
        {
            return "L'ANNOTATION RESTE UNE VOIE, ET ELLE EXISTAIT AVANT LE SYMBOLE. Le calque "
                 + CalquesArod.Observations + " porte les observations, la commande"
                 + " DEFAUT les pose, et COTATION DEFauts les lit -- ce mode y cherche"
                 + " les mots du libelle lui-meme : "
                 + string.Join(", ", Tableau(MotsDeLAnnotation)) + ". Une annotation"
                 + " d'absence l'emporte donc sur une cuve AVEC retention : l'operateur a"
                 + " constate sur site ce que ce symbole-la ne sait pas dire. Elle ne"
                 + " l'emporte plus, en revanche, sur une cuve SANS retention dessinee --"
                 + " les deux disent la meme chose, et le symbole la dit au bon endroit.";
        }

        /// <summary>Deux territoires, deux rangements. Texte produit.</summary>
        public static string DeuxTerritoiresDeuxRangements()
        {
            return "DEUX TERRITOIRES, UN SEUL LIBELLE, DEUX RANGEMENTS. CPS et VGP posent"
                 + " le MEME libelle mot pour mot -- « " + LibelleUnique + " » -- et le"
                 + " rangent differemment : CPS dans son ARTICLE 32, ce fourre-tout qui"
                 + " porte quatre constats de l'index, et VGP a l'ARTICLE 69, titre"
                 + " « STOCKAGE AVEC RETENTION », qui ne porte que celui-la. Les onze"
                 + " autres territoires ne posent pas la question, et c'est l'un des"
                 + " constats les plus rares de l'index avec le branchement clandestin et"
                 + " les reseaux publics sous emprise privee.";
        }

        /// <summary>Le bilan en une ligne. Jamais null.</summary>
        public static string Bilan(BilanStockage b)
        {
            if (b == null) return "aucun bilan";
            return b.Cuves.ToString(CultureInfo.InvariantCulture) + " cuve(s) au plan - "
                 + b.AnnotationsDAbsence.ToString(CultureInfo.InvariantCulture)
                 + " annotation(s) de retention -- " + NomVerdict(b.Verdict)
                 + (b.Territoire == null ? string.Empty
                    : " (" + b.Territoire.Code + ", " + b.Territoire.Article + ")");
        }

        /// <summary>Pourquoi ce mode ne dessine rien.</summary>
        public static string PourquoiAucunDessin()
        {
            return "CE PASSAGE NE DESSINE RIEN : COTATION SYMbole pose les DEUX cuves --"
                 + " avec et sans retention --, DEFAUT pose l'annotation, et celui-ci"
                 + " confronte les trois voies au libelle du territoire. Dessiner ici"
                 + " reviendrait a creer la preuve du constat.";
        }

        private static string[] Tableau(ReadOnlyCollection<string> l)
        {
            string[] a = new string[l.Count];
            for (int i = 0; i < l.Count; i++) a[i] = l[i];
            return a;
        }
    }
}
