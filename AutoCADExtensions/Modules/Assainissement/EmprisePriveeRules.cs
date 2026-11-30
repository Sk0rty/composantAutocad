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
    /// 3. *« non protégés »* — **lisible depuis peu**. Une protection n'avait aucun
    ///    symbole parmi les quatorze blocs réutilisables, et ce passage l'écrivait.
    ///    `COTATION SYMbole` a depuis posé le **fourreau**, dont le nom vient du classeur
    ///    de prix. Voir <see cref="LaProtectionAUnSymboleDesormais"/>.
    ///
    /// **Ce que le mode fait donc.** Il établit ce qui est établissable : un repère du
    /// réseau public qui tombe dans l'emprise cadastrale, et la présence ou l'absence d'un
    /// fourreau. Il reste **un** terme qu'il ne lira jamais — « réseaux publics » —, faute
    /// d'un classement par propriété à la charte.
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
        /// Ce terme de la question se lit-il au plan ? **Deux sur trois** desormais : a
        /// « sous emprise privee », que le fond cadastral portait deja, s'ajoute « non
        /// proteges », depuis que `COTATION SYMbole` a pose le **fourreau**. Ce passage
        /// disait « un sur trois », et il avait raison de le dire — voir
        /// <see cref="LaProtectionAUnSymboleDesormais"/>.
        /// </summary>
        public static bool TermeLisible(string terme)
        {
            string t = (terme ?? string.Empty).Trim();
            return string.Equals(t, LesTroisTermes[1], StringComparison.OrdinalIgnoreCase)
                || string.Equals(t, LesTroisTermes[2],
                                 StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Combien des trois termes se lisent : **deux**.</summary>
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
                ? "LES DEUX TERMES MESURABLES SONT ETABLIS : le public est sous l'emprise,"
                  + " et " + fourreaux.ToString(CultureInfo.InvariantCulture)
                  + " fourreau(x) sont dessines -- donc une protection EXISTE. Reste le"
                  + " terme qui ne se lit pas : savoir si ce reseau-la est PUBLIC, ce"
                  + " qu'aucun calque ne dit."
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
        public static string TroisTermesDeuxLisibles()
        {
            return "LA QUESTION A TROIS TERMES, ET DEUX SE LISENT AU PLAN. « "
                 + LibelleUnique + " » se decompose en « " + LesTroisTermes[0]
                 + " », « " + LesTroisTermes[1] + " » et « " + LesTroisTermes[2]
                 + " ». Le deuxieme se calcule -- le calque A002-CADASTRE porte l'emprise,"
                 + " et COTATION MATerialisation a etabli qu'il existe et ce qu'il"
                 + " contient. Le troisieme se lit depuis que COTATION SYMbole a pose le"
                 + " fourreau. Le PREMIER, lui, n'a toujours pas de representation : aucun"
                 + " calque ne classe par propriete. "
                 + CombienDeTermesLisibles().ToString(CultureInfo.InvariantCulture)
                 + " termes sur " + LesTroisTermes.Count
                       .ToString(CultureInfo.InvariantCulture) + ", et le mode ne pretend"
                 + " toujours pas repondre a la question entiere : il repond a ces deux"
                 + " tiers-la.";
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
