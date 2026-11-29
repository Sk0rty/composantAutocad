using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Le risque de refoulement au regard qui reçoit un caniveau.</summary>
    public enum VerdictRefoulement
    {
        /// <summary>Une profondeur ou une longueur manque : rien à juger.</summary>
        NonControlable,
        /// <summary>Le fil d'eau descend : l'écoulement se fait.</summary>
        Descend,
        /// <summary>Le fil d'eau ne descend pas : refoulement possible.</summary>
        Refoulement
    }

    /// <summary>Une grille caniveau relevée sur le plan.</summary>
    public sealed class Caniveau
    {
        /// <summary>Repère, quand il a été lu.</summary>
        public string Repere;
        /// <summary>Position en plan du point d'insertion.</summary>
        public double X;
        /// <summary>Position en plan du point d'insertion.</summary>
        public double Y;
        /// <summary>Échelle en X de l'insertion. 1 pour un bloc posé tel quel.</summary>
        public double EchelleX = 1.0;
        /// <summary>Rotation de l'insertion, en radians.</summary>
        public double Rotation;
        /// <summary>Le repère est ambigu : `C` vaut caniveau OU colonne.</summary>
        public bool RepereAmbigu;
    }

    /// <summary>Ce qu'un passage de contrôle de la grille caniveau a trouvé.</summary>
    public sealed class BilanCaniveau
    {
        /// <summary>Les caniveaux relevés.</summary>
        public List<Caniveau> Caniveaux = new List<Caniveau>();
        /// <summary>Les refoulements possibles, par libellé.</summary>
        public List<string> Refoulements = new List<string>();
        /// <summary>Rayon de rattachement retenu (m), ou NaN.</summary>
        public double RayonM = double.NaN;
    }

    /// <summary>
    /// La GRILLE CANIVEAU.
    ///
    /// ### C'est l'ouvrage le moins couvert par le référentiel de tous ceux contrôlés
    ///
    /// Le siphon de sol n'avait pas de prescription mais cinq questions de règlement et
    /// trois prix. La grille avaloir n'avait pas de prix mais une famille à la
    /// bibliothèque, une taille au format de plan et une ligne au tableau des blocs. La
    /// grille caniveau, elle, n'a **rien de tout cela** :
    ///
    /// | Source | La grille caniveau y est ? |
    /// |---|---|
    /// | `regles_conception.md` §6.1 (les trois prescriptions) | **non** |
    /// | `bibliotheque_produits.json` (les familles de pièces) | **non** |
    /// | `logique_metier_plan_arod.md` (le tableau des blocs du gabarit) | **non** |
    /// | `format_plan_arod.md` (les tailles de blocs) | **non** |
    /// | `prix_base.md` | **oui** — « Caniveau grille fonte ml », **85 EUR/ml** |
    /// | `vocabulaire_controle_arod` (légendes de photo) | **oui**, en deux variantes |
    /// | `conclusions_style.md` | **oui** — une phrase, et elle décrit une panne |
    ///
    /// Le bloc `G00caniveau` existe bel et bien dans le gabarit — `CaniveauConfig` le
    /// relève dans le DXF, 2,4544 × 0,25 m — mais **aucun des trois inventaires de blocs
    /// du référentiel ne le mentionne**. Voir <see cref="AbsentDesTroisInventaires"/>.
    ///
    /// ### Et pourtant c'est le seul à avoir un prix au mètre, donc le seul vraiment métré
    ///
    /// L'avaloir n'a aucun prix ; le caniveau en a un, et **au mètre linéaire**. Or le bloc
    /// est de **longueur fixe** — non dynamique, sans paramètre d'étirement — donc la
    /// longueur posée se **compte** : nombre de blocs × 2,4544 m, à l'échelle de chaque
    /// insertion près. C'est le contrôle le plus directement chiffrable de toute la série.
    /// Voir <see cref="LeSeulMetreAuMetre"/>.
    ///
    /// **Une échelle différente de 1 est signalée**, et pas corrigée : le bloc n'ayant
    /// aucun paramètre d'étirement, une insertion mise à l'échelle est un étirement fait à
    /// la main, et la longueur qu'elle représente n'est plus celle du produit tarifé.
    ///
    /// ### La panne que la maison a elle-même décrite
    ///
    /// `conclusions_style.md` (exemple 4, 30 rue René Appère) porte la seule phrase du
    /// corpus qui décrive un caniveau en service :
    ///
    /// > « les eaux pluviales réceptionnées par la **grille caniveau** sont **relevées**
    /// > vers le regard R3. L'altitude d'arrivée de la canalisation n'étant pas assez
    /// > élevée, les effluents sont susceptibles de **refouler de R3 vers R2** — ce
    /// > dysfonctionnement peut entraîner une **usure accélérée de la pompe de relevage**
    /// > et **perturber la séparativité**. »
    ///
    /// Tout y est : le relevage, l'altitude d'arrivée trop basse, le refoulement vers
    /// l'amont, et ses deux conséquences. **Et cela se contrôle** : sur les canalisations
    /// qui arrivent au regard recevant le caniveau, un fil d'eau qui **ne descend pas** est
    /// exactement la signature décrite. Le calcul est **délégué** à
    /// <see cref="CoupeRules.PenteReelle"/>, qui le tient déjà.
    ///
    /// ### Le repère `C` est ambigu, et la maison a déjà choisi quoi en faire
    ///
    /// `C` désigne **le caniveau ou la colonne**. L'import Canalyse de la maison tranche
    /// ainsi : caniveau **par défaut**, plus un drapeau `type_a_valider` et un badge orange
    /// « Type à valider — caniveau ou colonne ? » à relire. Ce passage adopte **la même
    /// posture** : il signale, il ne décide pas. Voir <see cref="LeCAmbigu"/>.
    ///
    /// ### Deux vocabulaires de légende, et ce n'est pas une contradiction
    ///
    /// `vocabulaire_controle_arod.json` porte **deux** listes de légendes de photo, et
    /// elles diffèrent — mais elles sont **par trame** : celle de **T1** écrit « Grille
    /// avaloir G » et « Grille caniveau C », celle de **T10 et T2** écrit « Grille G » et
    /// « Caniveau », **sans repère**. Le Markdown de la même référence ne donne que la
    /// variante T1. Voir <see cref="DeuxTramesDeuxLegendes"/> — et le typo qu'elles
    /// partagent.
    ///
    /// **Ce passage ne dessine rien**, dix-neuvième de suite.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class CaniveauRules
    {
        /// <summary>
        /// Longueur du bloc `G00caniveau`, **relevée dans le DXF** : **2,4544 m**. Le bloc
        /// n'est pas dynamique et n'a aucun paramètre d'étirement : cette longueur est donc
        /// celle de toute insertion posée à l'échelle 1.
        /// </summary>
        public const double LongueurBlocM = 2.4544;

        /// <summary>Largeur du bloc, relevée au DXF : **0,25 m**.</summary>
        public const double LargeurBlocM = 0.25;

        /// <summary>
        /// Prix de revient : **85 EUR/ml** (`prix_base.md`, « Caniveau grille fonte ml »).
        /// C'est **la seule grille tarifée du classeur**, et la seule au mètre.
        /// </summary>
        public const double PrixEuroMl = 85.0;

        private const double Eps = 1e-9;

        /// <summary>
        /// Les deux variantes de légende de photo, par trame, telles que
        /// `vocabulaire_controle_arod.json` les porte.
        /// </summary>
        public static readonly ReadOnlyCollection<string> LegendesParTrame =
            new ReadOnlyCollection<string>(new List<string>
            {
                "T1 (9 entrees) : « Grille avaloir G » et « Grille caniveau C »",
                "T10 et T2 (10 entrees) : « Grille G » et « Caniveau », SANS repere"
            });

        /// <summary>
        /// Vrai si ce nom de bloc est une grille caniveau. Le nom est lu chez
        /// <see cref="BlocsPiecesNoms"/>.
        /// </summary>
        public static bool EstCaniveau(string nomBloc)
        {
            return string.Equals((nomBloc ?? string.Empty).Trim(),
                                 BlocsPiecesNoms.Caniveau,
                                 StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Ce repère est-il ambigu ? Un `C` suivi de chiffres peut désigner un **caniveau
        /// ou une colonne**. Un repère vide ou d'une autre famille rend false.
        /// </summary>
        public static bool RepereAmbigu(string repere)
        {
            string r = (repere ?? string.Empty).Trim();
            if (r.Length < 2) return false;
            if (!r.StartsWith(BlocsPiecesNoms.CaniveauPrefixeRepere,
                              StringComparison.OrdinalIgnoreCase)) return false;
            for (int i = 1; i < r.Length; i++)
            {
                if (!char.IsDigit(r[i])) return false;
            }
            return true;
        }

        /// <summary>
        /// La longueur d'une insertion, en mètres : la longueur du bloc à l'échelle près.
        /// NaN pour une échelle absurde — jamais zéro, qui passerait pour une mesure.
        /// </summary>
        public static double LongueurM(double echelleX)
        {
            if (double.IsNaN(echelleX) || double.IsInfinity(echelleX)) return double.NaN;
            double e = Math.Abs(echelleX);
            if (e <= 0) return double.NaN;
            return LongueurBlocM * e;
        }

        /// <summary>
        /// La longueur totale posée, en mètres. Les insertions dont l'échelle est
        /// illisible sont **ignorées du total** plutôt que comptées à 1 : le compte des
        /// ignorées est rendu séparément.
        /// </summary>
        public static double LongueurTotaleM(IEnumerable<double> echelles,
                                             out int ignorees)
        {
            ignorees = 0;
            if (echelles == null) return 0.0;
            double total = 0.0;
            foreach (double e in echelles)
            {
                double l = LongueurM(e);
                if (double.IsNaN(l)) { ignorees++; continue; }
                total += l;
            }
            return total;
        }

        /// <summary>
        /// Cette échelle est-elle suspecte ? Le bloc n'ayant **aucun paramètre
        /// d'étirement**, toute échelle différente de 1 est un étirement fait à la main.
        /// </summary>
        public static bool EchelleSuspecte(double echelleX)
        {
            if (double.IsNaN(echelleX) || double.IsInfinity(echelleX)) return true;
            return Math.Abs(Math.Abs(echelleX) - 1.0) > 1e-6;
        }

        /// <summary>Le prix de revient d'une longueur de caniveau. NaN si inconnue.</summary>
        public static double RevientEuro(double longueurM)
        {
            if (double.IsNaN(longueurM) || double.IsInfinity(longueurM)
                || longueurM < 0)
                return double.NaN;
            return longueurM * PrixEuroMl;
        }

        /// <summary>
        /// Le prix de devis : **délégué** à <see cref="TeVisiteRules.PrixDevisEuro"/>, donc
        /// à la chaîne de fourniture du classeur, comme le té, le siphon et le regard.
        /// </summary>
        public static double PrixDevisEuro(double revientEuro)
        {
            return TeVisiteRules.PrixDevisEuro(revientEuro);
        }

        /// <summary>
        /// Le risque de refoulement sur une canalisation arrivant au regard qui reçoit le
        /// caniveau. **Le calcul est délégué** à <see cref="CoupeRules.PenteReelle"/> : un
        /// fil d'eau qui ne descend pas est la signature décrite par
        /// `conclusions_style.md`.
        ///
        /// Une pente nulle compte comme refoulement : l'écoulement ne se fait pas, et c'est
        /// bien ce que la phrase décrit — « l'altitude d'arrivée n'étant pas assez
        /// élevée ».
        /// </summary>
        public static VerdictRefoulement JugerRefoulement(double profAmontM,
                                                          double profAvalM,
                                                          double longueurM)
        {
            double pente = CoupeRules.PenteReelle(profAmontM, profAvalM, longueurM);
            if (double.IsNaN(pente)) return VerdictRefoulement.NonControlable;
            return pente > Eps
                ? VerdictRefoulement.Descend : VerdictRefoulement.Refoulement;
        }

        /// <summary>Le nom d'un verdict de refoulement.</summary>
        public static string NomVerdict(VerdictRefoulement v)
        {
            switch (v)
            {
                case VerdictRefoulement.Descend:
                    return "le fil d'eau descend : l'ecoulement se fait";
                case VerdictRefoulement.Refoulement:
                    return "REFOULEMENT POSSIBLE : le fil d'eau ne descend pas";
                case VerdictRefoulement.NonControlable:
                    return "une profondeur ou une longueur manque : rien a juger";
                default: return null;
            }
        }

        /// <summary>
        /// Le libellé d'un refoulement possible : `R3 -> R2 : fil d'eau a -0.5 %`.
        /// Null hors refoulement.
        /// </summary>
        public static string LibelleRefoulement(string amont, string aval,
                                                double profAmontM, double profAvalM,
                                                double longueurM)
        {
            if (JugerRefoulement(profAmontM, profAvalM, longueurM)
                != VerdictRefoulement.Refoulement) return null;
            double pente = CoupeRules.PenteReelle(profAmontM, profAvalM, longueurM);
            return (string.IsNullOrWhiteSpace(amont) ? "?" : amont.Trim())
                 + " -> " + (string.IsNullOrWhiteSpace(aval) ? "?" : aval.Trim())
                 + " : fil d'eau a "
                 + pente.ToString("0.##", CultureInfo.InvariantCulture) + " %";
        }

        /// <summary>
        /// Le libellé d'un caniveau : `C1 : 2.45 m` — ou son échelle quand elle détonne.
        /// Null si le caniveau est vide.
        /// </summary>
        public static string Libelle(Caniveau c)
        {
            if (c == null) return null;
            string s = string.IsNullOrWhiteSpace(c.Repere)
                ? BlocsPiecesNoms.Caniveau : c.Repere.Trim();
            double l = LongueurM(c.EchelleX);
            s += double.IsNaN(l)
                ? " : longueur illisible"
                : " : " + l.ToString("0.###", CultureInfo.InvariantCulture) + " m";
            if (EchelleSuspecte(c.EchelleX))
                s += ", echelle " + c.EchelleX.ToString("0.###",
                         CultureInfo.InvariantCulture) + " -- le bloc n'a aucun"
                   + " parametre d'etirement";
            if (c.RepereAmbigu) s += ", repere AMBIGU (caniveau ou colonne)";
            return s + ".";
        }

        /// <summary>Le bilan en une ligne.</summary>
        public static string Bilan(BilanCaniveau bilan)
        {
            if (bilan == null) return null;
            List<double> echelles = new List<double>();
            int suspectes = 0, ambigus = 0;
            foreach (Caniveau c in bilan.Caniveaux)
            {
                if (c == null) continue;
                echelles.Add(c.EchelleX);
                // Une insertion dont la longueur est ILLISIBLE est comptee une seule
                // fois, dans les illisibles : la dire aussi « a l'echelle modifiee »
                // compterait le meme bloc deux fois. Le banc l'a attrape.
                if (!double.IsNaN(LongueurM(c.EchelleX))
                    && EchelleSuspecte(c.EchelleX)) suspectes++;
                if (c.RepereAmbigu) ambigus++;
            }
            int ignorees;
            double total = LongueurTotaleM(echelles, out ignorees);

            string s = bilan.Caniveaux.Count.ToString(CultureInfo.InvariantCulture)
                     + " caniveau(x), "
                     + total.ToString("0.##", CultureInfo.InvariantCulture)
                     + " m au total";
            if (suspectes > 0)
                s += ", " + suspectes.ToString(CultureInfo.InvariantCulture)
                   + " a l'echelle modifiee";
            if (ignorees > 0)
                s += ", " + ignorees.ToString(CultureInfo.InvariantCulture)
                   + " de longueur illisible";
            if (ambigus > 0)
                s += ", " + ambigus.ToString(CultureInfo.InvariantCulture)
                   + " a repere ambigu";
            if (bilan.Refoulements.Count > 0)
                s += ", " + bilan.Refoulements.Count.ToString(CultureInfo.InvariantCulture)
                   + " refoulement(s) possible(s)";
            return s + ".";
        }

        // ── Les textes ───────────────────────────────────────────────────────────

        /// <summary>
        /// Le bloc est au gabarit, mais dans aucun inventaire du référentiel.
        /// </summary>
        public const string AbsentDesTroisInventaires =
            "LE BLOC EST AU GABARIT, ET DANS AUCUN INVENTAIRE DU REFERENTIEL. CaniveauConfig"
            + " le releve dans le DXF -- « G00caniveau », 2,4544 x 0,25 m, une LWPOLYLINE et"
            + " un MTEXT statique « caniveau-grille », aucune propriete dynamique. Mais il"
            + " n'est NI dans le tableau des blocs de logique_metier_plan_arod.md, NI dans"
            + " les tailles de blocs de format_plan_arod.md -- qui donnent pourtant le"
            + " siphon de sol a 0,3 x 0,3 et le siphon te a 0,4 x 0,3 --, NI dans les"
            + " familles de pieces de bibliotheque_produits.json, qui en declare pourtant"
            + " une pour la grille / avaloir. C'est l'ouvrage le MOINS couvert de toute la"
            + " serie : pas de prescription, pas de famille, pas de ligne de bloc, pas de"
            + " taille. Ce qu'il a, c'est un PRIX, une legende de photo et une phrase de"
            + " rapport.";

        /// <summary>
        /// Le seul métré au mètre, et le seul prix de grille.
        /// </summary>
        public static string LeSeulMetreAuMetre()
        {
            return "ET POURTANT C'EST LE SEUL METRE AU METRE. La grille avaloir n'a aucun"
                 + " prix -- COTATION AValoir l'a etabli ; le caniveau en a un, « Caniveau"
                 + " grille fonte ml » a "
                 + PrixEuroMl.ToString("0.##", CultureInfo.InvariantCulture)
                 + " EUR/ml, et c'est LA SEULE GRILLE TARIFEE du classeur. Or le bloc est de"
                 + " LONGUEUR FIXE -- non dynamique, sans parametre d'etirement -- donc la"
                 + " longueur posee se COMPTE : nombre de blocs x "
                 + LongueurBlocM.ToString("0.0000", CultureInfo.InvariantCulture)
                 + " m, a l'echelle de chaque insertion pres. C'est le controle le plus"
                 + " directement chiffrable de toute la serie, et il tombe sur l'ouvrage le"
                 + " moins documente.";
        }

        /// <summary>
        /// Une échelle différente de 1 est signalée, pas corrigée.
        /// </summary>
        public const string EchelleSignaleePasCorrigee =
            "UNE ECHELLE DIFFERENTE DE 1 EST SIGNALEE, PAS CORRIGEE. Le bloc n'a AUCUN"
            + " parametre d'etirement : une insertion mise a l'echelle est donc un"
            + " etirement fait a la main, et la longueur qu'elle represente n'est plus celle"
            + " du produit tarife au classeur. La longueur est tout de meme calculee a"
            + " l'echelle -- c'est ce que le dessin dit -- mais l'ecart est dit avec elle,"
            + " pour que le metre ne passe pas pour une evidence. Une echelle illisible,"
            + " elle, est EXCLUE du total plutot que comptee a 1, et son nombre est rendu"
            + " a part.";

        /// <summary>
        /// La panne décrite par le corpus, et ce qui s'en contrôle.
        /// </summary>
        public const string LaPanneDecriteParLaMaison =
            "LA SEULE PHRASE DU CORPUS QUI DECRIVE UN CANIVEAU EN SERVICE DECRIT UNE PANNE."
            + " conclusions_style.md, exemple 4 : « les eaux pluviales receptionnees par la"
            + " GRILLE CANIVEAU sont RELEVEES vers le regard R3. L'altitude d'arrivee de la"
            + " canalisation n'etant pas assez elevee, les effluents sont susceptibles de"
            + " REFOULER DE R3 VERS R2 -- ce dysfonctionnement peut entrainer une USURE"
            + " ACCELEREE DE LA POMPE DE RELEVAGE et PERTURBER LA SEPARATIVITE. » Tout y"
            + " est : le relevage, l'altitude d'arrivee trop basse, le refoulement vers"
            + " l'amont, et ses deux consequences. Et cela SE CONTROLE : sur les"
            + " canalisations qui arrivent au regard recevant le caniveau, un fil d'eau qui"
            + " NE DESCEND PAS est exactement cette signature. Le calcul est delegue a"
            + " CoupeRules.PenteReelle, qui le tient deja.";

        /// <summary>
        /// La limite du modèle de profondeur, déjà rencontrée au passage précédent.
        /// </summary>
        public const string ProfondeurEtNonAltitude =
            "AVEC LA MEME RESERVE QU'AU PASSAGE PRECEDENT. La phrase du corpus parle"
            + " d'ALTITUDE d'arrivee ; l'extension, elle, travaille en PROFONDEUR depuis le"
            + " terrain au point considere -- COTATION SOL l'a dit pour le niveau de la"
            + " chaussee. Le signe de la pente reelle reste juste quand le terrain est plan"
            + " entre les deux ouvrages, et c'est le modele que COTATION Pentes emploie"
            + " deja ; il se degrade sur un terrain en pente. Le verdict est donc un"
            + " SIGNAL, pas une mesure de refoulement, et une cote de terrain absolue par"
            + " ouvrage le rendrait exact -- du cote du gabarit, pas du code.";

        /// <summary>
        /// Le `C` ambigu, et la posture de la maison.
        /// </summary>
        public const string LeCAmbigu =
            "LE REPERE « C » EST AMBIGU, ET LA MAISON A DEJA CHOISI QUOI EN FAIRE. Le meme"
            + " C designe le CANIVEAU et la COLONNE. L'import Canalyse tranche ainsi :"
            + " caniveau PAR DEFAUT, plus un drapeau « type_a_valider » et un badge orange"
            + " « Type a valider -- caniveau ou colonne ? » a relire. CaniveauConfig le note"
            + " deja. Ce passage adopte LA MEME POSTURE : il signale les reperes ambigus, il"
            + " ne decide pas lequel est une colonne. Signaler coute une ligne ; se tromper"
            + " coute un metre.";

        /// <summary>
        /// Les deux trames de légende, et le typo qu'elles partagent.
        /// </summary>
        public const string DeuxTramesDeuxLegendes =
            "DEUX VOCABULAIRES DE LEGENDE, ET CE N'EST PAS UNE CONTRADICTION."
            + " vocabulaire_controle_arod.json porte DEUX listes de legendes de photo qui"
            + " different, et le premier reflexe est de crier a l'incoherence. Elles sont en"
            + " fait PAR TRAME : celle de T1, neuf entrees, ecrit « Grille avaloir G » et"
            + " « Grille caniveau C » ; celle de T10 et T2, dix entrees, ecrit « Grille G »"
            + " et « Caniveau », SANS REPERE. Le repere C est donc une convention de T1, et"
            + " le Markdown de la meme reference ne donne QUE la variante T1 -- en la"
            + " presentant comme generale. A SIGNALER TOUT DE MEME : les deux listes JSON"
            + " ecrivent « EP de facace » la ou le Markdown ecrit « EP de facade ». Deux"
            + " occurrences, un typo, dans les deux trames.";

        /// <summary>
        /// Les mêmes questions de règlement que l'avaloir, par lecture du texte.
        /// </summary>
        public const string LesMemesQuestionsQueLAvaloir =
            "LES MEMES QUESTIONS DE REGLEMENT QUE L'AVALOIR, PAR LECTURE DU TEXTE. La"
            + " question de T2 art. 44 et de VGP art. 93 porte sur le « raccordement sur"
            + " AVALOIRS OU GRILLES », et le vocabulaire de la maison nomme cet ouvrage"
            + " « GRILLE caniveau » : la question s'y applique donc textuellement. De meme,"
            + " les ONZE territoires du constat gestion_ep_parcelle visent la collecte du"
            + " ruissellement, et un caniveau en est l'ouvrage par excellence -- plus encore"
            + " qu'un avaloir, puisqu'il intercepte sur une LIGNE. Mais ni T2 ni VGP ne"
            + " NOMMENT le caniveau : c'est une lecture, pas une citation, et elle est dite"
            + " comme telle. Les listes d'articles sont celles de COTATION AValoir, non"
            + " recopiees.";

        /// <summary>Ce qui reste hors contrôle.</summary>
        public const string HorsControle =
            "HORS CONTROLE, ET DIT PLUTOT QUE COMBLE. (1) La CONTIGUITE de deux caniveaux :"
            + " le plan donne un point d'insertion et une rotation, pas un chainage, donc"
            + " une file de blocs bout a bout et deux caniveaux distincts se comptent de la"
            + " meme facon -- le total en metres est juste, le nombre de FILES ne l'est pas."
            + " (2) Le RELEVAGE lui-meme : la pompe n'a ni bloc ni calque, et c'est pourtant"
            + " elle que la phrase du corpus met en cause. (3) La SECTION du caniveau et sa"
            + " capacite : le bloc donne 0,25 m de largeur dessinee, le classeur un prix au"
            + " metre, et aucune source ne donne de debit. (4) La CLASSE de la grille --"
            + " B125, C250, D400 : aucune source depouillee ne la mentionne, alors que c'est"
            + " elle qui conditionne le passage d'un vehicule. (5) L'ETAT de la grille,"
            + " comme pour l'avaloir : le vocabulaire des treize libelles n'en a aucun."
            + " (6) Le SENS d'ecoulement dans le caniveau, qui suit sa pente de surface --"
            + " absente du plan.";

        /// <summary>Pourquoi ce passage ne dessine rien.</summary>
        public const string PourquoiAucunDessin =
            "CE PASSAGE NE DESSINE RIEN, dix-neuvieme de suite. Le caniveau est deja pose"
            + " par la commande CANIVEAU -- point d'insertion et direction, sans cote,"
            + " puisque le bloc n'est pas dynamique. Et le refoulement est deja cotable par"
            + " COTATION Pentes, qui dit « le fil d'eau REMONTE ». Ce qui manquait, c'etait"
            + " de RELIER les deux : le caniveau, le regard qui le recoit, et la phrase du"
            + " corpus qui dit ce qui s'y passe quand l'altitude d'arrivee est trop basse."
            + " Plus un metre, celui que le classeur tarife et que personne ne comptait.";
    }
}
