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
    /// 2. *« réseaux publics »* — **lisible depuis peu**, par le calque
    ///    `A590-CANA PUBLIC` que ce mode a réclamé. Les **27** calques de la
    ///    charte classent par **nature d'effluent** (EU, EP, unitaire), par **situation**
    ///    (enterré, élévation, supposé), par bâti, par annotation — **jamais par
    ///    propriété**. Aucun calque ne dit « public ». Les seules marques du public sont
    ///    le repère `Egout` et le bloc `BPE`, qui sont des **points**, pas des linéaires.
    ///    Voir <see cref="LeGabaritNeDistinguePasLePublicDuPrive"/>.
    ///
    /// 3. *« non protégés »* — **lisible depuis peu** aussi. Une protection n'avait aucun
    ///    symbole parmi les quatorze blocs réutilisables, et ce passage l'écrivait.
    ///    `COTATION SYMbole` a depuis posé le **fourreau**, dont le nom vient du classeur
    ///    de prix. Voir <see cref="LaProtectionAUnSymboleDesormais"/>.
    ///
    /// **Ce que le mode fait donc.** Les trois termes de sa question ont maintenant leur
    /// objet, et les **trois remèdes sont venus de lui** : le fond cadastral était déjà
    /// là, le fourreau et le calque de propriété ont été posés parce qu'il butait dessus.
    /// Ce qui reste n'est plus un terme sans objet mais une **réserve** : le calque dit ce
    /// que l'opérateur a déclaré, pas ce que le cadastre établit.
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

        /// <summary>
        /// Ce terme de la question se lit-il au plan ? **Les trois**, désormais. Ce
        /// passage a dit « un sur trois », puis « deux sur trois », et il avait raison
        /// chaque fois : le fond cadastral portait « sous emprise privée », `COTATION
        /// SYMbole` a posé le **fourreau** pour « non protégés », et le calque
        /// `A590-CANA PUBLIC` classe enfin « réseaux publics ». Les trois remèdes sont
        /// venus de ce mode-ci, qui butait dessus. Voir
        /// <see cref="LeTroisiemeTermeAUnCalqueDesormais"/>.
        /// </summary>
        public static bool TermeLisible(string terme)
        {
            string t = (terme ?? string.Empty).Trim();
            foreach (string connu in LesTroisTermes)
            {
                if (string.Equals(t, connu, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        /// <summary>Combien des trois termes se lisent : **les trois**.</summary>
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

        /// <summary>
        /// Ce que le plan etablit, maintenant que **deux** des trois termes ont leur
        /// objet. Le compte de fourreaux ne change pas le verdict d'appartenance — il
        /// repond a l'autre terme —, il dit quelle moitie est etablie. Jamais null.
        /// </summary>
        public static string QuelleMoitieEstEtablie(VerdictEmprise v, int fourreaux)
        {
            if (fourreaux < 0) fourreaux = 0;
            if (!EtablitLaPremiereMoitie(v))
                return "Le public n'est pas etabli sous l'emprise : la question ne se pose"
                     + " pas, et le compte de fourreaux ("
                     + fourreaux.ToString(CultureInfo.InvariantCulture)
                     + ") ne la poserait pas davantage.";
            return fourreaux > 0
                ? "LES TROIS TERMES SONT ETABLIS : le reseau est declare public par son"
                  + " calque, il est sous l'emprise, et "
                  + fourreaux.ToString(CultureInfo.InvariantCulture)
                  + " fourreau(x) sont dessines -- donc une protection EXISTE. La question"
                  + " est couverte, et ce qui reste n'est plus un terme mais une RESERVE :"
                  + " le calque dit ce que l'operateur a declare, pas ce que le cadastre"
                  + " etablit."
                : "LE PUBLIC EST SOUS L'EMPRISE ET AUCUN FOURREAU N'EST DESSINE. Le defaut"
                  + " que la question vise est donc LISIBLE pour la premiere fois -- mais"
                  + " une absence au dessin n'est pas une absence sur le terrain, et le"
                  + " fourreau vient d'entrer a la charte : un plan anterieur n'en porte"
                  + " pas, faute de bloc.";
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
        public static string LeTroisiemeTermeAUnCalqueDesormais()
        {
            return "LA CHARTE CLASSE DESORMAIS PAR PROPRIETE, ET CE PASSAGE AVAIT DIT"
                 + " QU'ELLE NE LE FAISAIT PAS. Il ecrivait que ses "
                 + CalquesArod.Tous.Count.ToString(CultureInfo.InvariantCulture)
                 + " calques classent par NATURE D'EFFLUENT, par SITUATION, par bati et"
                 + " par annotation, qu'aucun ne classait par PROPRIETE, et qu'un reseau"
                 + " public dessine sur A510 etait au dessin indiscernable d'un reseau"
                 + " prive. C'etait exact, et le banc le comptait : zero occurrence des"
                 + " mots « public » et « prive » sur les "
                 + CalquesArod.Tous.Count.ToString(CultureInfo.InvariantCulture)
                 + ". Il concluait qu'un calque de propriete serait une DECISION DE"
                 + " CHARTE, et qu'il ne l'inventerait pas. Cette decision est prise : « "
                 + CalquePublicRules.Calque() + " », ACI "
                 + CalquePublicRules.Aci().ToString(CultureInfo.InvariantCulture)
                 + ". Un TRACE peut desormais etre declare public, et non seulement un"
                 + " point -- donc on peut dire qu'il traverse l'emprise, ce qu'aucun plan"
                 + " ne pouvait dire avant. Le releve du gabarit, lui, reste a "
                 + CalquePublicRules.CalquesDuGabarit
                       .ToString(CultureInfo.InvariantCulture)
                 + " calques : c'est l'extension qui cree celui-la, pas le gabarit qui le"
                 + " porte.";
        }

        /// <summary>Le troisième terme de la question n'a pas de symbole.</summary>
        public static string LaProtectionAUnSymboleDesormais()
        {
            return "« NON PROTEGES » SE LIT DESORMAIS, ET CE PASSAGE AVAIT DIT LE"
                 + " CONTRAIRE. Il ecrivait qu'une protection de"
                 + " reseau sous emprise privee ne figurait dans aucun des quatorze blocs"
                 + " reutilisables du gabarit, qu'elle se constatait SUR SITE, et qu'il y"
                 + " faudrait un symbole de plus. C'etait exact. Ce symbole existe : « "
                 + SymbolesConstatsRules.NomDuBloc(ObjetDeConstat.Fourreau)
                 + " », et son nom n'est pas choisi -- c'est la designation du classeur de"
                 + " prix, qui le tarife a "
                 + SymbolesConstatsRules.FourreauEuro.ToString("0.00",
                       CultureInfo.InvariantCulture) + " EUR. Ce n'est pas « gaine » non"
                 + " plus : dans ce corpus, GAINE est un MATERIAU de canalisation du"
                 + " vocabulaire controle, c'est-a-dire un chemisage, et l'employer ici"
                 + " aurait cree un homonyme. Le troisieme terme de la question est donc"
                 + " lisible, et il en reste UN qui ne l'est pas : « reseaux publics »,"
                 + " faute d'un classement par propriete a la charte.";
        }

        /// <summary>Trois termes, un seul lisible. Texte produit.</summary>
        public static string LesTroisTermesSeLisent()
        {
            return "LA QUESTION A TROIS TERMES, ET LES TROIS SE LISENT AU PLAN. « "
                 + LibelleUnique + " » se decompose en « " + LesTroisTermes[0]
                 + " », « " + LesTroisTermes[1] + " » et « " + LesTroisTermes[2]
                 + " ». Le deuxieme se calcule -- le calque A002-CADASTRE porte l'emprise,"
                 + " et COTATION MATerialisation a etabli qu'il existe et ce qu'il"
                 + " contient. Le troisieme se lit depuis que COTATION SYMbole a pose le"
                 + " fourreau. Et le PREMIER se lit depuis que le calque « "
                 + CalquePublicRules.Calque() + " » existe. "
                 + CombienDeTermesLisibles().ToString(CultureInfo.InvariantCulture)
                 + " termes sur " + LesTroisTermes.Count
                       .ToString(CultureInfo.InvariantCulture) + " : ce mode a commence"
                 + " par repondre a un tiers de sa question, et il la couvre entiere. Les"
                 + " trois remedes -- le fond cadastral deja la, le fourreau, le calque de"
                 + " propriete -- sont tous venus de ce qu'il butait dessus. Ce qu'il ne"
                 + " dira jamais, en revanche, c'est si la DECLARATION est juste : voir"
                 + " CalquePublicRules.CeQueLeCalqueNeDitPas.";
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
