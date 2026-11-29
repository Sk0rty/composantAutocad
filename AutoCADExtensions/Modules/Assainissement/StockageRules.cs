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
        /// Une annotation d'observation signale l'absence de rétention : c'est la seule
        /// voie par laquelle le dessin peut porter le défaut.
        /// </summary>
        AbsenceAnnotee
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
    /// **Et ce mode constate une limite de la charte que je viens de poser.** Le symbole
    /// `Cuve avec retention` porte **deux** enveloppes, la cuve et sa rétention : le
    /// dessiner **affirme** que la rétention est là. Or la question porte exactement sur
    /// son **absence** — et l'absence d'une enveloppe dans un symbole qui l'inclut n'est
    /// pas représentable. Les neuf symboles ne suffisent donc pas à ce constat-là, et
    /// c'est la **décision de charte** qu'il faudrait reprendre, pas le code. Voir
    /// <see cref="LeSymboleAffirmeCeQueLaQuestionNie"/>.
    ///
    /// La seule voie par laquelle le dessin peut porter le défaut est l'**annotation** sur
    /// `A700-OBSERVATIONS`, celle que `DEFAUT` pose et que `COTATION DEFauts` lit. Ce
    /// mode la cherche, et dit laquelle des deux voies a répondu.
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
            if (cuves < 0) cuves = 0;
            if (annotations < 0) annotations = 0;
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
                default: return null;
            }
        }

        // ─────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// La limite de la charte, dite en clair : le symbole affirme ce que la question
        /// nie.
        /// </summary>
        public static string LeSymboleAffirmeCeQueLaQuestionNie()
        {
            return "LE SYMBOLE AFFIRME EXACTEMENT CE QUE LA QUESTION NIE, ET C'EST UNE"
                 + " LIMITE DE LA CHARTE QUE JE VIENS DE POSER. Le bloc « "
                 + SymbolesConstatsRules.NomDuBloc(ObjetDeConstat.CuveAvecRetention)
                 + " » porte DEUX enveloppes -- la cuve et sa retention -- parce que la"
                 + " question porte sur la seconde. Mais le dessiner AFFIRME que la"
                 + " retention est la : l'absence d'une enveloppe dans un symbole qui"
                 + " l'inclut n'est pas representable. Les neuf symboles ne suffisent donc"
                 + " PAS a ce constat, et c'est la decision de charte qu'il faudrait"
                 + " reprendre, non le code : il y manque un dixieme symbole, « cuve SANS"
                 + " retention », ou une propriete dynamique sur celui-ci. En attendant,"
                 + " le defaut passe par l'ANNOTATION, seule voie dont le dessin dispose.";
        }

        /// <summary>L'annotation, seule voie du défaut.</summary>
        public static string LAnnotationEstLaSeuleVoie()
        {
            return "L'ANNOTATION EST LA SEULE VOIE, ET ELLE EXISTAIT DEJA. Le calque "
                 + CalquesArod.Observations + " porte les observations, la commande"
                 + " DEFAUT les pose, et COTATION DEFauts les lit -- ce mode y cherche"
                 + " les mots du libelle lui-meme : "
                 + string.Join(", ", Tableau(MotsDeLAnnotation)) + ". Une annotation"
                 + " d'absence l'emporte donc sur une cuve dessinee : l'operateur a"
                 + " constate sur site ce que le symbole ne sait pas dire, et c'est son"
                 + " constat qui vaut, pas le dessin.";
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
            return "CE PASSAGE NE DESSINE RIEN : COTATION SYMbole pose la cuve, DEFAUT"
                 + " pose l'annotation, et celui-ci confronte les deux au libelle du"
                 + " territoire. Dessiner ici reviendrait a creer la preuve du constat.";
        }

        private static string[] Tableau(ReadOnlyCollection<string> l)
        {
            string[] a = new string[l.Count];
            for (int i = 0; i < l.Count; i++) a[i] = l[i];
            return a;
        }
    }
}
