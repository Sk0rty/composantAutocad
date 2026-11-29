using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using AutoCADExtensions.Modules.Canalisations;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// Le diamètre dans le sens de l'écoulement, au pied d'une descente EP.
    /// </summary>
    public enum VerdictFil
    {
        /// <summary>Un des deux diamètres manque : rien à comparer.</summary>
        NonControlable,
        /// <summary>L'aval est au moins aussi gros que l'amont.</summary>
        Conforme,
        /// <summary>L'aval est plus petit : réduction, que le DTU interdit.</summary>
        Reduction
    }

    /// <summary>Ce qu'un passage de contrôle du siphon de parcours a trouvé.</summary>
    public sealed class BilanSiphon
    {
        /// <summary>Descentes EP relevées — celles que le §6.1 vise.</summary>
        public List<Descente> DescentesEp = new List<Descente>();
        /// <summary>Descentes dont la nature n'a pas pu être lue.</summary>
        public int DescentesSansNature;
        /// <summary>Siphons de parcours relevés.</summary>
        public List<Piece> Siphons = new List<Piece>();
        /// <summary>Les rapprochements, un par descente EP.</summary>
        public List<Appariement> Appariements = new List<Appariement>();
        /// <summary>Réductions de diamètre relevées au pied, par libellé.</summary>
        public List<string> Reductions = new List<string>();
        /// <summary>Tolérance retenue (m), ou NaN.</summary>
        public double ToleranceM = double.NaN;
    }

    /// <summary>
    /// Le SIPHON DE PARCOURS.
    ///
    /// C'est la **moitié EP** de la dichotomie que `COTATION TE` a posée : au pied d'une
    /// colonne EU/EV, un té de visite ; au pied d'une descente EP, un **siphon de parcours**
    /// (siphon disconnecteur), « avant raccordement » (`regles_conception.md` §6.1). Le
    /// rapprochement géométrique n'est donc **pas réécrit** : il est délégué à
    /// <see cref="TeVisiteRules"/>, qui le porte déjà pour les deux familles.
    ///
    /// ### Le refus, et il est CIRCULAIRE
    ///
    /// C'est plus fort que « absent ». `regles_conception.md` §6.1 écrit que le **type** et
    /// la **garde d'eau** du siphon sont « **à confirmer dans le règlement de l'EPT /
    /// DTU 60.11 P3** ». Et l'extrait du DTU 60.11 P3 du référentiel
    /// (`dimensionnement_ep_dtu60-11.md`) se termine par : « Garde-fou métier AROD
    /// (séparation EU/EP, **siphon de parcours en pied de DEP**) : voir
    /// `regles_conception.md` §6 et §7. Ce fichier ne couvre que le **dimensionnement
    /// hydraulique**. »
    ///
    /// **Les deux fichiers se renvoient l'un à l'autre, et la garde d'eau n'est dans
    /// aucun.** Voir <see cref="LaCircularite"/>. Elle n'est donc pas devinée, et le point 2
    /// de la liste « ne pas combler en inventant » de `regles_conception.md` couvre
    /// explicitement ce cas.
    ///
    /// ### Une correction de ce que `COTATION TE` a dit
    ///
    /// `COTATION TE` a signalé que le bloc `sphParcours` est dans le gabarit sans qu'aucune
    /// commande ne le pose, et en a conclu que « la moitié EP de la prescription n'est
    /// satisfiable qu'avec le `Siphon Té` ». **Le dépouillement de la bibliothèque de pièces
    /// corrige le cadrage** : son entrée `siphon de parcours` ne déclare qu'**un seul**
    /// bloc de plan, et c'est `Siphon Té`. Donc `Siphon Té` n'est pas un pis-aller — c'est
    /// **le** bloc du siphon de parcours selon la maison, et `sphParcours` est un bloc du
    /// gabarit que la bibliothèque **ne référence pas**. Voir
    /// <see cref="UnSeulBlocALaBibliotheque"/>.
    ///
    /// ### Et une divergence trouvée en passant
    ///
    /// La bibliothèque donne le repère `SPH` au **siphon de sol** et **aucun repère** au
    /// siphon de parcours. Or `SiphonConfig` applique `SPH` aux **deux** variantes de la
    /// commande `SIPHON`. Dit, non corrigé : voir <see cref="PasDeRepereALaBibliotheque"/>.
    ///
    /// ### Ce qui se contrôle vraiment
    ///
    /// 1. La **présence** d'un siphon au pied de chaque descente EP — délégué à
    ///    `TeVisiteRules`, avec la même tolérance demandée et le même refus de fixer une
    ///    distance.
    /// 2. La **non-réduction du diamètre** au pied. C'est exactement l'endroit du siphon,
    ///    qui se pose « avant raccordement », et le DTU y est net : « le diamètre des
    ///    descentes **ne diminue jamais** dans le sens de l'écoulement » (§4.2) et « le
    ///    diamètre du collecteur est **au minimum celui de la descente**, sans réduction »
    ///    (§5.7).
    /// 3. Le **débit admissible** d'une descente, Tableau 3 — mais seulement pour les
    ///    matériaux dont le nombre du plan est un diamètre **intérieur** : voir
    ///    <see cref="DnOuDi"/>.
    ///
    /// ### Ce que le référentiel ne chiffre pas
    ///
    /// Le poste de devis qui refait précisément un pied de colonne EP —
    /// « Mise en conformité de la colonne pluviale sur rue », déclencheur « EP de façade non
    /// conforme (rejet pluvial à reprendre **en pied de colonne**) » — **ne porte aucun
    /// siphon**. Voir <see cref="LePosteNeChiffrePasLeSiphon"/>.
    ///
    /// **Ce passage ne dessine rien**, seizième de suite.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class SiphonParcoursRules
    {
        /// <summary>
        /// Le seul bloc de plan que la bibliothèque de pièces déclare pour le siphon de
        /// parcours. Lu chez <see cref="BlocsPiecesNoms"/>.
        /// </summary>
        public const string BlocBibliotheque = BlocsPiecesNoms.SiphonTe;

        /// <summary>
        /// Le coefficient pluvial de métropole : **0,05 l/m²/s** (`regles_conception.md`
        /// §8, DTU 60.11 P3 avant-propos). Les DOM sont à **0,075** et ne sont pas
        /// appliqués ici faute de savoir où l'on est.
        /// </summary>
        public const double IntensiteMetropoleLsM2 = 0.05;

        /// <summary>Le taux de remplissage du Tableau 3 : **0,20**.</summary>
        public const double RemplissageTableau3 = 0.20;

        private const double Eps = 1e-9;

        /// <summary>
        /// **Tableau 3** du DTU 60.11 P3 (§5.4.1, p. 17) : débit admissible `Qrwp` (l/s, au
        /// sens NF EN 12056-3, C = 1) d'une descente EP, par diamètre **intérieur** `di`,
        /// au taux de remplissage 0,20. Vingt-deux lignes, recopiées telles quelles.
        /// </summary>
        public static readonly ReadOnlyCollection<double> DiTableau3Mm =
            new ReadOnlyCollection<double>(new List<double>
            { 60, 65, 70, 75, 80, 85, 90, 95, 100, 110, 120, 130,
              140, 150, 160, 170, 180, 190, 200, 220, 240, 260, 280, 300 });

        private static readonly double[] QrwpLs =
            { 1.2, 1.5, 1.8, 2.2, 2.6, 3.0, 3.5, 4.0, 4.6, 6.0, 7.6, 9.4,
              11.4, 13.7, 16.3, 19.1, 22.3, 25.7, 29.5, 38.1, 48.0, 59.4, 72.4, 87.1 };

        /// <summary>
        /// Les familles de `prix_base.md` qui portent une colonne « siphon ». Le PVC CR8 et
        /// le PP CR10 n'en ont **aucune** ; POLO / KAL XS en a une, **entièrement vide**.
        /// </summary>
        public static readonly ReadOnlyCollection<string> FamillesAvecSiphon =
            new ReadOnlyCollection<string>(new List<string>
            { "SMU (fonte)", "SMU+ (fonte)", "SME (fonte)", "POLO / KAL XS" });

        /// <summary>
        /// Les trois siphons tarifés au bloc **Fourniture** — et aucun n'est un siphon de
        /// parcours : deux portent « panier », un porte « cave ».
        /// </summary>
        public static readonly ReadOnlyCollection<string> SiphonsDuBlocFourniture =
            new ReadOnlyCollection<string>(new List<string>
            {
                "Siphon junior « cave » : 245,45 EUR",
                "Siphon fonte panier haut : 289 EUR",
                "Siphon fonte panier bas : 188 EUR"
            });

        /// <summary>
        /// Le débit admissible d'une descente de diamètre **intérieur** `di`, en l/s.
        /// NaN hors des vingt-quatre lignes du Tableau 3 : **rien n'est interpolé**.
        /// </summary>
        public static double DebitAdmissibleLs(double diMm)
        {
            if (double.IsNaN(diMm) || double.IsInfinity(diMm)) return double.NaN;
            double d = Math.Round(diMm, 2);
            for (int i = 0; i < DiTableau3Mm.Count; i++)
            {
                if (Math.Abs(DiTableau3Mm[i] - d) < 1e-6) return QrwpLs[i];
            }
            return double.NaN;
        }

        /// <summary>
        /// Le plus petit `di` du Tableau 3 dont le débit admissible atteint le débit
        /// demandé. NaN au-delà du tableau — et c'est un refus, pas une extrapolation :
        /// le Tableau 3 s'arrête à 300 mm.
        /// </summary>
        public static double DiRequisMm(double debitLs)
        {
            if (double.IsNaN(debitLs) || double.IsInfinity(debitLs) || debitLs < 0)
                return double.NaN;
            for (int i = 0; i < DiTableau3Mm.Count; i++)
            {
                if (QrwpLs[i] + Eps >= debitLs) return DiTableau3Mm[i];
            }
            return double.NaN;
        }

        /// <summary>
        /// Le débit pluvial d'une surface de toiture, en métropole :
        /// `Q = 0,05 x S`. NaN pour une surface absurde.
        /// </summary>
        public static double DebitPluvialLs(double surfaceToitureM2)
        {
            if (double.IsNaN(surfaceToitureM2) || double.IsInfinity(surfaceToitureM2)
                || surfaceToitureM2 < 0)
                return double.NaN;
            return IntensiteMetropoleLsM2 * surfaceToitureM2;
        }

        /// <summary>
        /// Le nombre écrit sur le plan pour ce matériau est-il un diamètre **intérieur**,
        /// donc comparable au Tableau 3 ? La réponse est **lue chez
        /// <see cref="DiametresRules"/>**, qui porte déjà le `TypeDN` de chaque série.
        ///
        /// `pourquoi` dit ce qui bloque quand la réponse est non.
        /// </summary>
        public static bool DiComparable(string codeMateriau, bool enterre,
                                        out string pourquoi)
        {
            pourquoi = null;
            SerieDiametres serie = DiametresRules.Serie(codeMateriau, enterre);
            if (serie == null)
            {
                pourquoi = "la bibliotheque ne donne aucune serie de diametres pour le"
                         + " code « " + (codeMateriau ?? "?") + " »";
                return false;
            }
            if (string.Equals(serie.TypeDN, DiametresRules.DnInterieur,
                              StringComparison.Ordinal))
                return true;
            pourquoi = "la serie « " + serie.Norme + " » est en " + serie.TypeDN
                     + " : le nombre du plan est un diametre EXTERIEUR, et le Tableau 3"
                     + " demande un diametre INTERIEUR. L'epaisseur de paroi n'est pas"
                     + " dans les sources, donc la conversion n'est pas faite";
            return false;
        }

        /// <summary>
        /// Le diamètre dans le sens de l'écoulement au pied d'une descente : l'aval doit
        /// être **au moins** aussi gros que l'amont (DTU 60.11 P3 §4.2 pour les descentes,
        /// §5.7 pour le collecteur). Un diamètre manquant rend
        /// <see cref="VerdictFil.NonControlable"/> — jamais une réduction.
        /// </summary>
        public static VerdictFil Juger(double amontMm, double avalMm)
        {
            if (double.IsNaN(amontMm) || double.IsNaN(avalMm)
                || double.IsInfinity(amontMm) || double.IsInfinity(avalMm)
                || amontMm <= 0 || avalMm <= 0)
                return VerdictFil.NonControlable;
            return avalMm + Eps < amontMm ? VerdictFil.Reduction : VerdictFil.Conforme;
        }

        /// <summary>Le nom d'un verdict de fil.</summary>
        public static string NomVerdict(VerdictFil v)
        {
            switch (v)
            {
                case VerdictFil.Conforme: return "aucune reduction dans le sens de l'ecoulement";
                case VerdictFil.Reduction: return "REDUCTION de diametre, interdite par le DTU";
                case VerdictFil.NonControlable:
                    return "un diametre manque : rien a comparer";
                default: return null;
            }
        }

        /// <summary>
        /// Le libellé d'une réduction : `R3 : Ø110 -> Ø100, reduction de 10 mm`. Null hors
        /// réduction.
        /// </summary>
        public static string LibelleReduction(string repere, double amontMm, double avalMm)
        {
            if (Juger(amontMm, avalMm) != VerdictFil.Reduction) return null;
            return (string.IsNullOrWhiteSpace(repere) ? "?" : repere.Trim())
                 + " : Ø" + amontMm.ToString("0.##", CultureInfo.InvariantCulture)
                 + " -> Ø" + avalMm.ToString("0.##", CultureInfo.InvariantCulture)
                 + ", reduction de "
                 + (amontMm - avalMm).ToString("0.##", CultureInfo.InvariantCulture)
                 + " mm";
        }

        /// <summary>
        /// Le prix de revient d'un siphon, par famille de `prix_base.md` et par diamètre.
        /// NaN quand la cellule est vide — et la colonne POLO l'est **en entier**.
        /// </summary>
        public static double PrixSiphonEuro(string famille, double diametreMm)
        {
            string f = (famille ?? string.Empty).Trim();
            double d = Math.Round(diametreMm, 2);
            if (string.Equals(f, "SMU (fonte)", StringComparison.OrdinalIgnoreCase))
            {
                if (Pres(d, 100)) return 197.153;
                if (Pres(d, 125)) return 275.055;
                if (Pres(d, 150)) return 434.61;
                if (Pres(d, 200)) return 869.242;
                return double.NaN;   // 250 et 300 : cellules vides
            }
            if (string.Equals(f, "SMU+ (fonte)", StringComparison.OrdinalIgnoreCase))
            {
                if (Pres(d, 100)) return 316.261;
                if (Pres(d, 125)) return 443.025;
                if (Pres(d, 150)) return 651.97;
                if (Pres(d, 200)) return 1303.94;
                return double.NaN;   // 250 et 300 : cellules vides
            }
            if (string.Equals(f, "SME (fonte)", StringComparison.OrdinalIgnoreCase))
            {
                if (Pres(d, 75)) return 202.268;
                if (Pres(d, 100)) return 347.193;
                if (Pres(d, 125)) return 414.293;
                return double.NaN;   // 150 : cellule vide
            }
            // POLO / KAL XS : la colonne existe, toutes ses cellules sont vides.
            return double.NaN;
        }

        /// <summary>
        /// Le prix de devis d'un siphon : **délégué** à
        /// <see cref="TeVisiteRules.PrixDevisEuro"/>, donc à la chaîne de fourniture du
        /// classeur. Un siphon est une pièce, comme un té et comme un regard.
        /// </summary>
        public static double PrixDevisEuro(double revientEuro)
        {
            return TeVisiteRules.PrixDevisEuro(revientEuro);
        }

        /// <summary>Le bilan en une ligne.</summary>
        public static string Bilan(BilanSiphon bilan)
        {
            if (bilan == null) return null;
            string s = bilan.DescentesEp.Count.ToString(CultureInfo.InvariantCulture)
                     + " descente(s) EP, "
                     + bilan.Siphons.Count.ToString(CultureInfo.InvariantCulture)
                     + " siphon(s) de parcours";
            if (bilan.DescentesSansNature > 0)
                s += ", " + bilan.DescentesSansNature.ToString(
                        CultureInfo.InvariantCulture)
                   + " descente(s) sans nature lisible";
            if (bilan.Reductions.Count > 0)
                s += ", " + bilan.Reductions.Count.ToString(CultureInfo.InvariantCulture)
                   + " reduction(s) de diametre";
            return s + ".";
        }

        /// <summary>
        /// Le code matériau et le diamètre lus dans l'étiquette d'une colonne, dont le
        /// gabarit fait `EU\PFØ100` — la réciproque de
        /// <see cref="ColonneRules.Etiquette"/>.
        ///
        /// Le `Ø` est le séparateur : ce qui le précède sur sa ligne est le code, ce qui le
        /// suit le diamètre. Le préfixe d'effluent, s'il y en a un, est sur la ligne
        /// d'avant — c'est <see cref="TeVisiteRules.NatureDeLEtiquette"/> qui le lit.
        ///
        /// Rend false plutôt qu'un diamètre nul quand rien n'est lisible : un zéro
        /// passerait pour une mesure.
        /// </summary>
        public static bool MateriauEtDiametre(string texte, out string codeMateriau,
                                              out double diametreMm)
        {
            codeMateriau = null;
            diametreMm = double.NaN;
            string t = texte ?? string.Empty;
            int i = t.IndexOf(ColonneRules.Diam, StringComparison.Ordinal);
            if (i < 0) return false;

            // Le code : les lettres et tirets qui precedent immediatement le Ø, sur SA
            // ligne. Le saut de paragraphe MTEXT du gabarit est `\P` : sans le couper, la
            // marche arriere avalerait le `P` de l'echappement et rendrait « PF » pour
            // « F ». Le banc l'a attrape.
            int ligne = t.LastIndexOf("\\P", i, StringComparison.Ordinal);
            int borne = ligne < 0 ? 0 : ligne + 2;
            int debut = i;
            while (debut > borne)
            {
                char c = t[debut - 1];
                if (char.IsLetter(c) || c == '-') debut--;
                else break;
            }
            string code = t.Substring(debut, i - debut).Trim();

            // Le diametre : les chiffres, le point et la virgule qui suivent le Ø.
            int fin = i + ColonneRules.Diam.Length;
            int j = fin;
            while (j < t.Length
                   && (char.IsDigit(t[j]) || t[j] == '.' || t[j] == ','))
                j++;
            if (j == fin) return false;

            string nombre = t.Substring(fin, j - fin).Replace(',', '.');
            double d;
            if (!double.TryParse(nombre, NumberStyles.Float,
                                 CultureInfo.InvariantCulture, out d)) return false;
            if (d <= 0) return false;

            codeMateriau = code.Length == 0 ? null : code;
            diametreMm = d;
            return true;
        }

        private static bool Pres(double a, double b)
        {
            return Math.Abs(a - b) < 1e-6;
        }

        // ── Les textes ───────────────────────────────────────────────────────────

        /// <summary>
        /// Le refus central : la garde d'eau est introuvable, et la référence est
        /// circulaire.
        /// </summary>
        public const string LaCircularite =
            "LA GARDE D'EAU N'EST NULLE PART, ET LA REFERENCE EST CIRCULAIRE. C'est plus"
            + " fort qu'une absence. regles_conception.md S6.1 ecrit que le TYPE et la"
            + " GARDE D'EAU du siphon de parcours sont « a confirmer dans le reglement de"
            + " l'EPT / DTU 60.11 P3 ». Et l'extrait du DTU 60.11 P3 du referentiel,"
            + " dimensionnement_ep_dtu60-11.md, se termine par : « Garde-fou metier AROD"
            + " (separation EU/EP, SIPHON DE PARCOURS EN PIED DE DEP) : voir"
            + " regles_conception.md S6 et S7. CE FICHIER NE COUVRE QUE LE DIMENSIONNEMENT"
            + " HYDRAULIQUE. » Les deux fichiers se renvoient l'un a l'autre, et la garde"
            + " d'eau n'est dans aucun des deux. Elle n'est donc pas devinee -- le point 2"
            + " de la liste « ne pas combler en inventant » de regles_conception.md couvre"
            + " explicitement ce cas, pour le te comme pour le siphon.";

        /// <summary>
        /// Ce que le DTU couvre bel et bien, et qui sert ici.
        /// </summary>
        public const string CeQueLeDtuCouvre =
            "CE QUE LE DTU COUVRE, LUI, EST UTILISE. L'extrait porte le TABLEAU 3 (S5.4.1,"
            + " p. 17) : le debit admissible Qrwp d'une descente EP par diametre INTERIEUR,"
            + " de 60 a 300 mm, au taux de remplissage 0,20 et au sens de la NF EN 12056-3."
            + " Il porte aussi la regle de non-reduction, et c'est la regle qui tombe"
            + " exactement a l'endroit du siphon : « le diametre des descentes NE DIMINUE"
            + " JAMAIS dans le sens de l'ecoulement » (S4.2) et « le diametre du collecteur"
            + " est AU MINIMUM celui de la descente, sans reduction » (S5.7). Le siphon de"
            + " parcours se pose « avant raccordement » : il est precisement sur ce joint.";

        /// <summary>
        /// La correction du cadrage annoncé par `COTATION TE`.
        /// </summary>
        public const string UnSeulBlocALaBibliotheque =
            "CORRECTION D'UN CADRAGE DE COTATION TE. Ce passage-la a signale que le bloc"
            + " « sphParcours » est dans le gabarit sans qu'aucune commande ne le pose, et"
            + " en a conclu que la moitie EP de la prescription « n'est satisfaite qu'avec"
            + " le Siphon Te ». Le depouillement de la bibliotheque de pieces corrige le"
            + " cadrage : son entree « siphon de parcours » ne declare QU'UN SEUL bloc de"
            + " plan, et c'est « Siphon Te », avec la note « prescription : siphon"
            + " disconnecteur en pied de descente EP ». Donc Siphon Te n'est pas un"
            + " pis-aller : c'est LE bloc du siphon de parcours selon la maison, et"
            + " « sphParcours » est un bloc du gabarit que la bibliotheque NE REFERENCE"
            + " PAS. Le constat de COTATION TE etait juste ; sa conclusion etait trop"
            + " severe.";

        /// <summary>
        /// Le repère que la bibliothèque ne donne pas.
        /// </summary>
        public const string PasDeRepereALaBibliotheque =
            "UNE DIVERGENCE DE REPERE, TROUVEE EN PASSANT. La bibliotheque de pieces donne"
            + " le repere « SPH » au SIPHON DE SOL -- entree « siphon de sol », repere"
            + " SPH -- et AUCUN REPERE au siphon de parcours : son entree n'a pas de champ"
            + " « repere » du tout. Or SiphonConfig applique le meme prefixe SPH aux DEUX"
            + " variantes de la commande SIPHON. Un siphon de parcours recoit donc sur le"
            + " plan un repere que la bibliotheque ne lui assigne pas. C'est dit plutot que"
            + " corrige : changer SIPHON sort de ce qui etait demande, et le vocabulaire"
            + " controle ne liste de son cote que « Siphon de sol SPH ».";

        /// <summary>
        /// Aucune question canonique, mais un constat-type.
        /// </summary>
        public const string AucuneQuestionCanonique =
            "AUCUNE QUESTION CANONIQUE, MAIS UN CONSTAT-TYPE. Le te de visite a Q035 ; le"
            + " siphon de parcours n'a RIEN dans questions_canoniques.md -- la seule"
            + " question qui nomme un siphon est Q036, « siphon ou appareil sanitaire en"
            + " sous-sol ? », qui porte sur l'anti-reflux et non sur le pied de descente."
            + " En revanche constat_article_index.md tient un constat-type complet,"
            + " « Siphon de parcours / de cour / de sol (pose de siphons) », dont les"
            + " declencheurs sont « siphon de parcours », « siphon de cour », « siphon de"
            + " sol », « pose de siphons », « ABSENCE DE SIPHON » et « siphon de descente"
            + " EP », avec ses articles par territoire : T2 art. 40, T4 art. 46, T10"
            + " art. 46, CPS art. 63, VGP art. 36. L'absence se RAPPORTE donc, meme sans"
            + " question : c'est le constat qui la porte.";

        /// <summary>
        /// Le poste de devis qui ne chiffre pas le siphon.
        /// </summary>
        public const string LePosteNeChiffrePasLeSiphon =
            "LE POSTE QUI REFAIT UN PIED DE COLONNE EP NE CHIFFRE AUCUN SIPHON. Le poste"
            + " « Mise en conformite de la colonne pluviale sur rue » (feuille"
            + " CoutConfPluviale) a pour declencheur exact « une EP DE FACADE NON CONFORME"
            + " (rejet pluvial a reprendre EN PIED DE COLONNE) » -- c'est-a-dire l'endroit"
            + " meme ou le S6.1 prescrit un siphon de parcours. Et ses quatre lignes sont :"
            + " decoupe et depose du pied de colonne sur 70 cm, carottage du mur de"
            + " fondation a l'outil diamante (sous-traite, 732 EUR), fourniture et pose de"
            + " fonte SMU/SME F100 ou F125, raccordement au reseau principal. PAS DE"
            + " SIPHON. Forfait observe 2 890 a 4 120 EUR. Le siphon est donc a ajouter au"
            + " devis si la prescription est appliquee -- et son prix existe par ailleurs,"
            + " au bloc des pieces par matiere.";

        /// <summary>
        /// Le tarif du siphon, et ses vides.
        /// </summary>
        public const string LeTarifEtSesVides =
            "LE TARIF EXISTE, PAR MATIERE ET PAR DIAMETRE, MAIS SEULEMENT EN FONTE. Trois"
            + " familles de prix_base.md portent un siphon chiffre -- SMU, SMU+ et SME --,"
            + " POLO / KAL XS a une colonne « siphon » dont TOUTES LES CELLULES SONT VIDES,"
            + " et le PVC CR8 comme le PP CR10 n'ont AUCUNE colonne de siphon. Les vides ne"
            + " sont pas interpoles : SMU et SMU+ s'arretent a 200 (250 et 300 vides), SME"
            + " a 125 (150 vide). La regle de plausibilite de la maison -- « aucune"
            + " inversion : le prix croit avec le Ø » -- est VERIFIEE sur les trois"
            + " colonnes, et le banc la rejoue. A noter sans conclure : l'ORDRE DES FAMILLES"
            + " change avec le diametre. En Ø100, SMU 197,153 < SMU+ 316,261 < SME 347,193 ;"
            + " en Ø125, SMU 275,055 < SME 414,293 < SMU+ 443,025. SME passe devant SMU+"
            + " entre les deux.";

        /// <summary>
        /// Trois siphons tarifés au bloc fourniture, et aucun n'est celui-là.
        /// </summary>
        public const string TroisSiphonsMaisPasCeluiLa =
            "TROIS SIPHONS SONT TARIFES AU BLOC FOURNITURE, ET AUCUN N'EST UN SIPHON DE"
            + " PARCOURS. Ce sont « Siphon junior « cave » » a 245,45 EUR, « Siphon fonte"
            + " panier haut » a 289 EUR et « Siphon fonte panier bas » a 188 EUR. Deux"
            + " portent « panier » et un porte « cave » : ce sont des siphons de SOL ou de"
            + " COUR, des ouvrages de collecte. Aucune ligne du bloc fourniture ne nomme le"
            + " siphon de parcours. Son prix est ailleurs, au bloc des pieces par matiere,"
            + " et c'est celui-la qui est employe ici.";

        /// <summary>
        /// DN contre di : pourquoi le Tableau 3 ne s'applique pas partout.
        /// </summary>
        public const string DnOuDi =
            "LE TABLEAU 3 EST EN DIAMETRE INTERIEUR, ET LE PLAN N'ECRIT PAS TOUJOURS CELUI-"
            + "LA. C'est la raison pour laquelle le debit admissible n'est pas calcule pour"
            + " tous les materiaux. DiametresRules porte deja, pour chaque serie, le type"
            + " du nombre : la fonte de batiment (NF EN 877), la fonte ductile (NF EN 598),"
            + " le gres (NF EN 295), le beton (NF EN 1916) et le releve du gabarit sont en"
            + " DN INTERIEUR, donc comparables ; le PVC enterre (NF EN 1401-1), le PP"
            + " enterre (NF EN 1852-1) et la serie"
            + " d'evacuation du DTU sont en DN/OD, donc en diametre EXTERIEUR. L'epaisseur"
            + " de paroi n'etant pas dans les sources, la conversion n'est PAS faite et le"
            + " debit n'est PAS annonce pour ces series. Un chiffre faux serait pire que"
            + " pas de chiffre. Et le PP EN ELEVATION n'a aucune serie du tout : la"
            + " bibliotheque ne lui en donne pas, et DiametresRules.Pourquoi le dit.";

        /// <summary>Ce qui reste hors contrôle.</summary>
        public const string HorsControle =
            "HORS CONTROLE, ET DIT PLUTOT QUE COMBLE. (1) La GARDE D'EAU et le TYPE : la"
            + " reference est circulaire, et aucune valeur n'en est tiree. (2) Le CARACTERE"
            + " DISCONNECTEUR ne se lit pas sur un plan : le bloc est le meme quelle que"
            + " soit la piece posee. (3) La SURFACE DE TOITURE n'est pas sur le plan"
            + " d'assainissement : sans elle, le debit pluvial 0,05 x S n'est pas calcule,"
            + " et il est DEMANDE plutot que suppose. (4) Le FACTEUR DOM, 0,075 au lieu de"
            + " 0,05, n'est pas applique faute de savoir ou l'on est. (5) Les descentes de"
            + " SECTION NON CIRCULAIRE, que le DTU ramene a d = 2ab/(a+b), demandent a et b"
            + " -- le plan n'en porte qu'un diametre. (6) Le REGROUPEMENT de descentes, que"
            + " le DTU traite en additionnant les debits, demande de savoir lesquelles sont"
            + " regroupees.";

        /// <summary>Pourquoi ce passage ne dessine rien.</summary>
        public const string PourquoiAucunDessin =
            "CE PASSAGE NE DESSINE RIEN, seizieme de suite. Le siphon est deja pose par la"
            + " commande SIPHON, variante Te, et la descente par COLONNE. Et il ne REECRIT"
            + " rien non plus : le rapprochement geometrique, les natures et la tolerance"
            + " sont ceux de COTATION TE, dont ce passage est la moitie EP. Ce qui s'ajoute,"
            + " c'est le DTU -- la non-reduction au pied, et le debit admissible la ou le"
            + " plan ecrit un diametre interieur.";
    }
}
