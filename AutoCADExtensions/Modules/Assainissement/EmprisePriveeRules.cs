using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// Ce que le plan peut dire des réseaux publics sous emprise privée.
    /// </summary>
    public enum VerdictEmprise
    {
        /// <summary>Pas de fond cadastral : il n'y a pas d'emprise à tester.</summary>
        FondAbsent,
        /// <summary>Le fond est là, mais aucun repère du réseau public au plan.</summary>
        AucunRepereDuPublic,
        /// <summary>Les repères du public sont tous hors de l'emprise cadastrale.</summary>
        PublicHorsEmprise,
        /// <summary>
        /// Au moins un repère du réseau public tombe **dans** l'emprise cadastrale :
        /// la première moitié de la question est établie. La seconde — « non protégés »
        /// — ne l'est pas, et ne peut pas l'être.
        /// </summary>
        PublicSousEmprise
    }

    /// <summary>Ce que le mode a relevé.</summary>
    public sealed class BilanEmprise
    {
        /// <summary>Le calque cadastral est-il présent ?</summary>
        public bool FondPresent;
        /// <summary>Entités lues sur le calque cadastral.</summary>
        public int EntitesDuFond;
        /// <summary>Repères du réseau public lus au plan.</summary>
        public int ReperesDuPublic;
        /// <summary>Ceux qui tombent dans l'emprise cadastrale.</summary>
        public int DansLEmprise;
        public VerdictEmprise Verdict = VerdictEmprise.FondAbsent;
    }

    /// <summary>
    /// **Les réseaux publics sous emprise privée** — `COTATION EMPrise`.
    ///
    /// Le constat `reseaux_publics_emprise_privee` est le **plus rare de tout l'index** :
    /// **un** territoire sur treize. CPS, `ARTICLE 65`, « RÉSEAUX PUBLICS SOUS EMPRISE
    /// PRIVÉE », et la question « Réseaux publics sous emprise privée non protégés ? ».
    ///
    /// **La question a trois termes, et deux n'ont aucune représentation au gabarit.**
    ///
    /// 1. *« sous emprise privée »* — **lisible**. Le calque `A002-CADASTRE` existe, et
    ///    `COTATION MATerialisation` en a établi le contenu : deux entités au gabarit,
    ///    une polyligne de 17,247 m et une hachure `ANSI31`. L'appartenance d'un point à
    ///    l'emprise se calcule, et ce fichier la calcule — voir
    ///    <see cref="DansLEmprise"/>.
    ///
    /// 2. *« réseaux publics »* — **non lisible comme tracé**. Les **27** calques de la
    ///    charte classent par **nature d'effluent** (EU, EP, unitaire), par **situation**
    ///    (enterré, élévation, supposé), par bâti, par annotation — **jamais par
    ///    propriété**. Aucun calque ne dit « public ». Les seules marques du public sont
    ///    le repère `Egout` et le bloc `BPE`, qui sont des **points**, pas des linéaires.
    ///    Voir <see cref="LeGabaritNeDistinguePasLePublicDuPrive"/>.
    ///
    /// 3. *« non protégés »* — **non lisible**. Une protection (fourreau, gaine, dalle de
    ///    répartition) n'a aucun symbole parmi les quatorze blocs réutilisables. Voir
    ///    <see cref="LaProtectionNaPasDeSymbole"/>.
    ///
    /// **Ce que le mode fait donc.** Il établit ce qui est établissable : un repère du
    /// réseau public qui tombe dans l'emprise cadastrale. C'est la **première moitié** de
    /// la question, et il le dit ainsi — il ne conclut jamais « non protégé », parce que
    /// rien au dessin ne le porte.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class EmprisePriveeRules
    {
        /// <summary>Le seul territoire qui pose la question, sur treize.</summary>
        public const string TerritoireUnique = "CPS";

        /// <summary>Son article, verbatim.</summary>
        public const string ArticleUnique = "ARTICLE 65";

        /// <summary>Le titre de l'article, verbatim.</summary>
        public const string TitreUnique = "RESEAUX PUBLICS SOUS EMPRISE PRIVEE";

        /// <summary>Le libellé de la question, verbatim.</summary>
        public const string LibelleUnique =
            "Reseaux publics sous emprise privee non proteges ?";

        /// <summary>Le total de territoires de l'index.</summary>
        public const int NbTerritoiresAuTotal = 13;

        /// <summary>
        /// Les trois termes de la question, et lequel se lit. L'ordre est celui du
        /// libellé.
        /// </summary>
        public static readonly ReadOnlyCollection<string> LesTroisTermes =
            new ReadOnlyCollection<string>(new List<string>
            {
                "reseaux publics", "sous emprise privee", "non proteges"
            });

        /// <summary>Ce territoire pose-t-il la question ?</summary>
        public static bool Pose(string code)
        {
            return string.Equals((code ?? string.Empty).Trim(), TerritoireUnique,
                                 StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Ce terme de la question se lit-il au plan ? **Un sur trois.**</summary>
        public static bool TermeLisible(string terme)
        {
            return string.Equals((terme ?? string.Empty).Trim(), LesTroisTermes[1],
                                 StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Combien des trois termes se lisent : **un**.</summary>
        public static int CombienDeTermesLisibles()
        {
            int n = 0;
            foreach (string t in LesTroisTermes)
            {
                if (TermeLisible(t)) n++;
            }
            return n;
        }

        // ─────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Un point est-il dans l'emprise décrite par une polyligne fermée ?
        ///
        /// Les sommets arrivent **à plat** — `x, y, x, y…` —, comme partout ailleurs dans
        /// ce code : `Reseau.Positions` emploie la même forme, et la raison y est écrite
        /// (un `Point2d` ferait entrer un type Autodesk dans un fichier PUR).
        ///
        /// L'algorithme est le **lancer de rayon** : on compte les côtés que franchit une
        /// demi-droite horizontale partant du point. Un compte impair met le point à
        /// l'intérieur. Trois sommets au moins sont nécessaires ; en dessous, il n'y a pas
        /// de surface, et la réponse est **faux** — jamais « vrai par défaut ».
        /// </summary>
        public static bool DansLEmprise(IList<double> sommetsAPlat, double x, double y)
        {
            if (sommetsAPlat == null) return false;
            int n = sommetsAPlat.Count / 2;
            if (n < 3) return false;
            if (double.IsNaN(x) || double.IsNaN(y)
                || double.IsInfinity(x) || double.IsInfinity(y)) return false;

            bool dedans = false;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                double xi = sommetsAPlat[2 * i], yi = sommetsAPlat[2 * i + 1];
                double xj = sommetsAPlat[2 * j], yj = sommetsAPlat[2 * j + 1];
                if (double.IsNaN(xi) || double.IsNaN(yi)
                    || double.IsNaN(xj) || double.IsNaN(yj)) return false;
                bool traverse = (yi > y) != (yj > y);
                if (!traverse) continue;
                double xIntersection = xj + (y - yj) * (xi - xj) / (yi - yj);
                if (x < xIntersection) dedans = !dedans;
            }
            return dedans;
        }

        /// <summary>
        /// Le verdict. L'ordre des cas importe : sans fond cadastral il n'y a pas
        /// d'emprise, donc rien à tester — et ce n'est **pas** un « hors emprise ».
        /// </summary>
        public static VerdictEmprise Juger(bool fondPresent, int entitesDuFond,
                                           int reperesDuPublic, int dansLEmprise)
        {
            if (!fondPresent || entitesDuFond <= 0) return VerdictEmprise.FondAbsent;
            if (reperesDuPublic <= 0) return VerdictEmprise.AucunRepereDuPublic;
            if (dansLEmprise > 0) return VerdictEmprise.PublicSousEmprise;
            return VerdictEmprise.PublicHorsEmprise;
        }

        /// <summary>Le nom d'un verdict. Null hors des quatre valeurs.</summary>
        public static string NomVerdict(VerdictEmprise v)
        {
            switch (v)
            {
                case VerdictEmprise.FondAbsent:
                    return "aucun fond cadastral -- pas d'emprise a tester";
                case VerdictEmprise.AucunRepereDuPublic:
                    return "aucun repere du reseau public au plan";
                case VerdictEmprise.PublicHorsEmprise:
                    return "le public est hors de l'emprise cadastrale";
                case VerdictEmprise.PublicSousEmprise:
                    return "UN REPERE DU PUBLIC EST DANS L'EMPRISE CADASTRALE";
                default: return null;
            }
        }

        /// <summary>
        /// Ce verdict établit-il la **première moitié** de la question ? Lui seul, et il
        /// n'en établit jamais la seconde.
        /// </summary>
        public static bool EtablitLaPremiereMoitie(VerdictEmprise v)
        {
            return v == VerdictEmprise.PublicSousEmprise;
        }

        // ─────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// La charte ne distingue pas le public du privé. C'est la raison de fond pour
        /// laquelle ce constat reste à moitié hors de portée.
        /// </summary>
        public static string LeGabaritNeDistinguePasLePublicDuPrive()
        {
            return "LA CHARTE NE DISTINGUE PAS LE PUBLIC DU PRIVE, ET C'EST LA LE FOND."
                 + " Ses " + CalquesArod.Tous.Count
                       .ToString(CultureInfo.InvariantCulture) + " calques classent par"
                 + " NATURE D'EFFLUENT -- A510 EU, A530 EP, A550 unitaire --, par"
                 + " SITUATION -- enterre, elevation, suppose --, par bati, par"
                 + " annotation. Aucun ne classe par PROPRIETE : il n'existe pas de"
                 + " calque « public » ni de calque « prive ». Or ce constat porte"
                 + " precisement sur un reseau PUBLIC, et un reseau public dessine sur"
                 + " A510 est, au dessin, indiscernable d'un reseau prive. Les seules"
                 + " marques du public sont le repere « Egout » et le bloc BPE, et ce sont"
                 + " des POINTS, pas des lineaires : on peut dire qu'un point du public"
                 + " tombe dans l'emprise, jamais qu'un TRACE la traverse sur tant de"
                 + " metres. Un calque de propriete serait une decision de charte -- ce"
                 + " passage ne l'invente pas.";
        }

        /// <summary>Le troisième terme de la question n'a pas de symbole.</summary>
        public static string LaProtectionNaPasDeSymbole()
        {
            return "« NON PROTEGES » N'A AUCUN SYMBOLE AU GABARIT. Une protection de"
                 + " reseau sous emprise privee -- fourreau, gaine, dalle de repartition"
                 + " -- ne figure dans aucun des quatorze blocs reutilisables, qui sont"
                 + " des regards, des tes, des siphons, un depart de chute, un dauphin EP,"
                 + " une colonne, un BPE, une fleche, un marqueur de defaut, une echelle"
                 + " et un nord. Et le parallele avec le relevage, que ce passage"
                 + " tirait, ne tient plus : COTATION SYMbole a pose un symbole pour le"
                 + " relevage, pas pour la protection d'un reseau sous emprise privee."
                 + " Celle-ci se constate donc SUR SITE, et il y faudrait un symbole de"
                 + " plus -- une decision de charte, comme les neuf precedentes. Ce"
                 + " passage n'ecrira donc JAMAIS"
                 + " « non protege » : il etablit la premiere moitie de la question et"
                 + " laisse la seconde a la visite.";
        }

        /// <summary>Trois termes, un seul lisible. Texte produit.</summary>
        public static string TroisTermesUnSeulLisible()
        {
            return "LA QUESTION A TROIS TERMES, ET UN SEUL SE LIT AU PLAN. « "
                 + LibelleUnique + " » se decompose en « " + LesTroisTermes[0]
                 + " », « " + LesTroisTermes[1] + " » et « " + LesTroisTermes[2]
                 + " ». Le deuxieme se calcule -- le calque A002-CADASTRE porte l'emprise,"
                 + " et COTATION MATerialisation a etabli qu'il existe et ce qu'il"
                 + " contient. Les deux autres n'ont pas de representation : ni calque de"
                 + " propriete, ni symbole de protection. "
                 + CombienDeTermesLisibles().ToString(CultureInfo.InvariantCulture)
                 + " terme sur " + LesTroisTermes.Count
                       .ToString(CultureInfo.InvariantCulture) + ", et le mode ne"
                 + " pretend pas repondre a la question : il repond a ce tiers-la.";
        }

        /// <summary>Le constat le plus rare de l'index.</summary>
        public static string LePlusRareDeLIndex()
        {
            return "LE CONSTAT LE PLUS RARE DE TOUT L'INDEX : UN territoire sur "
                 + NbTerritoiresAuTotal.ToString(CultureInfo.InvariantCulture) + "."
                 + " " + TerritoireUnique + " seul le porte, sous " + ArticleUnique
                 + " (« " + TitreUnique + " »). Les douze autres ne posent pas la"
                 + " question, et la rarete n'est pas une faiblesse du constat : elle dit"
                 + " qu'un reseau public passant sous une parcelle privee est une"
                 + " situation PARTICULIERE, qui releve ailleurs d'une servitude ou d'une"
                 + " convention plutot que du questionnaire. Raison de plus pour ne rien"
                 + " conclure ici : la reponse est dans un acte, pas dans un trace.";
        }

        /// <summary>Le bilan en une ligne. Jamais null.</summary>
        public static string Bilan(BilanEmprise b)
        {
            if (b == null) return "aucun bilan";
            return (b.FondPresent ? b.EntitesDuFond.ToString(CultureInfo.InvariantCulture)
                                    + " entite(s) au fond cadastral"
                                  : "aucun fond cadastral")
                 + " - " + b.ReperesDuPublic.ToString(CultureInfo.InvariantCulture)
                 + " repere(s) du public, dont "
                 + b.DansLEmprise.ToString(CultureInfo.InvariantCulture)
                 + " dans l'emprise -- " + NomVerdict(b.Verdict);
        }

        /// <summary>Pourquoi ce mode ne dessine rien.</summary>
        public static string PourquoiAucunDessin()
        {
            return "CE PASSAGE NE DESSINE RIEN. Il n'a qu'un tiers de la question a"
                 + " repondre, et ce tiers est une APPARTENANCE -- un point dans une"
                 + " emprise -- qui ne se cote pas. Annoter « sous emprise privee » sur un"
                 + " repere laisserait croire que les deux autres tiers sont etablis.";
        }
    }
}
