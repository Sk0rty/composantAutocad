using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Le tracé du branchement est-il rectiligne jusqu'à l'égout ?</summary>
    public enum VerdictRectiligne
    {
        /// <summary>Le tracé n'est pas exploitable, ou la question n'est pas active.</summary>
        NonControlable,
        /// <summary>Aucune déviation au-delà de la tolérance de lecture.</summary>
        Rectiligne,
        /// <summary>Au moins une déviation : le tracé n'est pas rectiligne.</summary>
        NonRectiligne
    }

    /// <summary>Un seuil chiffré, confronté.</summary>
    public enum VerdictSeuil
    {
        /// <summary>La valeur n'est pas connue : rien n'est jugé.</summary>
        NonControlable,
        /// <summary>Sous le seuil, ou égal.</summary>
        Conforme,
        /// <summary>Au-delà du seuil.</summary>
        Depasse
    }

    /// <summary>Un tracé mesuré, avec ce qui n'a pas pu l'être.</summary>
    public sealed class TraceMesure
    {
        /// <summary>Repère amont, tel que le réseau le donne.</summary>
        public string Amont;
        /// <summary>Repère aval.</summary>
        public string Aval;
        /// <summary>Déviation la plus forte rencontrée, en degrés. NaN si aucune.</summary>
        public double DeviationMaxiDeg = double.NaN;
        /// <summary>Somme des déviations, en degrés. NaN si aucune.</summary>
        public double DeviationTotaleDeg = double.NaN;
        /// <summary>Sommets dont la déviation n'a pas pu être calculée.</summary>
        public int Indeterminees;
        /// <summary>Déviations retenues au-delà de la tolérance.</summary>
        public int Deviations;
        /// <summary>Coudes proches de 90°, au sens du DTU.</summary>
        public int CoudesA90;
        /// <summary>Longueur développée (m), NaN si inconnue.</summary>
        public double LongueurM = double.NaN;
    }

    /// <summary>Ce que le plan donne sur le tracé du branchement.</summary>
    public sealed class BilanRectiligne
    {
        /// <summary>Ouvrages ponctuels du plan.</summary>
        public int Ouvrages;
        /// <summary>Repères reconnus comme égout.</summary>
        public List<string> Egouts = new List<string>();
        /// <summary>Tracés qui aboutissent à un égout.</summary>
        public List<TraceMesure> Traces = new List<TraceMesure>();
        /// <summary>Type de branchement, tel que l'opérateur l'a donné.</summary>
        public TypeBranchement Type = TypeBranchement.Inconnu;
    }

    /// <summary>
    /// **COTATION RECTiligne** — le contrôle du branchement non rectiligne.
    ///
    /// ## Le premier contrôle MESURABLE de cette série
    ///
    /// Les cinq modes précédents butaient sur des ouvrages sans définition, sans bloc et
    /// sans prix. Celui-ci est d'une autre nature : la rectilinéarité d'un tracé **se
    /// calcule**, et le dépôt a déjà la machine pour ça —
    /// <see cref="ChangementDirectionRules.DeviationDeg"/>, qui mesure la déviation au
    /// sommet entre la tangente de sortie et celle d'entrée, arcs compris.
    ///
    /// ## Deux autorités chiffrent le tracé, pour DEUX objets différents
    ///
    /// | Objet | Exigence | Source |
    /// |---|---|---|
    /// | **branchement particulier à l'égout** | **rectiligne** — aucune tolérance chiffrée | T1 Art. 4.2, « tracé du branchement » (Q014) |
    /// | **conduite de raccordement (bâtiment)** | **≤ 10 m**, **max 3 coudes à 90°** hors coude de raccordement, dénivelée **≤ 1,0 m** pour une chute ≥ 45° | DTU 60.11 P2 §6.1 p.16, via `regles_conception.md` §1 et `regles_de_l_art.md` §B |
    ///
    /// Ce n'est **pas** une contradiction, et il faut le dire plutôt que de choisir : les
    /// deux objets ne sont pas le même. La conduite de raccordement est la liaison du
    /// bâtiment, régie par le DTU plomberie ; le branchement particulier court de la
    /// limite de propriété à l'égout public. Mais un plan dessine les deux comme des
    /// polylignes, et appliquer au branchement la tolérance de trois coudes du DTU serait
    /// une faute — comme exiger du bâtiment la rectilinéarité du branchement.
    ///
    /// ## Et la précondition est l'inverse de celle du RLP
    ///
    /// Q014 a pour parent **Q005=Oui** — branchement **fermé**. Or toute la famille du
    /// regard de limite de propriété a pour parent **Q004=Oui** — branchement **ouvert**
    /// (voir <see cref="RegardBranchementRules.FamilleRlpActive"/>). Et Q004 et Q005 se
    /// portent mutuellement en exclusivité. **Les deux contrôles ne peuvent donc JAMAIS
    /// être actifs ensemble** : c'est un fait de structure, et le banc le prouve.
    ///
    /// Autre asymétrie : Q005 a **« Oui » pour défaut**, alors que Q004 a « Non ». La
    /// question de rectilinéarité est donc **active dans la configuration par défaut**, là
    /// où la famille du RLP dort jusqu'à ce qu'un branchement ouvert soit déclaré.
    ///
    /// ## Le dépouillement : T1 seule, et T10 encore à part
    ///
    /// Le constat-type `branchement_defaut_modification` couvre **treize** territoires.
    /// **T1 seule** pose « Branchement non rectiligne jusqu'à l'égout ? » — la deuxième
    /// question propre à T1 de cette série, après Q019. **Onze** territoires posent
    /// exactement les **deux mêmes** questions, et **T10** en pose **six** qui n'ont
    /// aucune en commun avec elles. T10 est ainsi, pour le second constat de suite, le
    /// territoire qui remplace le questionnaire standard par le sien.
    ///
    /// ## L'égout entre enfin dans un recogniseur
    ///
    /// `COTATION BOIte` avait écarté le repère `Égout` de la reconnaissance de la boîte,
    /// et motivé ce refus : c'est le marqueur de **fin de parcours**, et le confondre avec
    /// la boîte aurait faussé un compte. Il trouve ici son emploi : « jusqu'à l'égout »
    /// désigne la **fin** du tracé, donc c'est une fonction de parcours qui en a besoin,
    /// pas une fonction d'ouvrage. <see cref="EstEgout"/> est à sa place.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class BranchementRectiligneRules
    {
        /// <summary>
        /// Tolérance de lecture, en degrés, en dessous de laquelle une déviation n'est pas
        /// retenue. **Ce n'est PAS un seuil réglementaire** : « rectiligne » n'en admet
        /// aucun. C'est une tolérance de DESSIN, et elle est reprise de
        /// <see cref="ChangementDirectionRules.SeuilMinDeg"/>, dont la justification est
        /// déjà écrite là-bas : « en dessous, tout tracé serait un coude ». Une polyligne
        /// saisie à la main n'est jamais exactement droite.
        /// </summary>
        public static double ToleranceDeLectureDeg()
        {
            return ChangementDirectionRules.SeuilMinDeg;
        }

        /// <summary>Longueur maximale d'une conduite de raccordement (m). DTU 60.11 P2 §6.1.</summary>
        public const double LongueurMaxiConduiteM = 10.0;

        /// <summary>Coudes à 90° admis sur une conduite de raccordement. Même source.</summary>
        public const int CoudesMaxiConduite = 3;

        /// <summary>L'angle que le DTU compte. Ni 45°, ni 30° : **90°**.</summary>
        public const double AngleCompteParLeDtuDeg = 90.0;

        /// <summary>Tolérance pour reconnaître un coude « à 90° » sur un dessin.</summary>
        public const double ToleranceCoudeA90Deg = 10.0;

        /// <summary>Dénivellation maximale d'une conduite de raccordement (m).</summary>
        public const double DeniveleeMaxiConduiteM = 1.0;

        /// <summary>La chute à partir de laquelle la dénivellation est plafonnée.</summary>
        public const double ChuteMiniPourLaDeniveleeDeg = 45.0;

        /// <summary>Le seul territoire qui pose Q014.</summary>
        public const string TerritoireDeQ014 = "T1";

        private const double Eps = 1e-9;
        private const string Separateur = "·";
        private const int MaxVus = 6;

        /// <summary>
        /// Les neuf repères du plan, dans l'ordre où le référentiel les donne. ✅ VÉRIFIÉ
        /// par `logique_metier_plan_arod.md`, et confirmé par
        /// `vocabulaire_controle_arod.md` §2 — deux autorités, la même liste.
        /// </summary>
        public static readonly ReadOnlyCollection<string> ReperesDuPlan =
            new ReadOnlyCollection<string>(new List<string>
            {
                "R", "T", "SPH", "G", "C", "Amont", "Aval", "Egout", "Brchmt"
            });

        /// <summary>
        /// Les trois repères de FIN DE PARCOURS, ceux qui ne désignent pas une famille
        /// d'ouvrage mais une extrémité. C'est la raison pour laquelle `Égout` ne pouvait
        /// pas entrer dans la reconnaissance de la boîte.
        /// </summary>
        public static readonly ReadOnlyCollection<string> ReperesDeFinDeParcours =
            new ReadOnlyCollection<string>(new List<string> { "Amont", "Aval", "Egout" });

        /// <summary>
        /// Les deux questions que **onze** territoires posent, identiques mot pour mot.
        /// </summary>
        public static readonly ReadOnlyCollection<string> LesDeuxQuestionsCommunes =
            new ReadOnlyCollection<string>(new List<string>
            {
                "Modification sur la partie publique du branchement sans autorisation ?",
                "Defauts sur le branchement ?"
            });

        /// <summary>
        /// Les six questions propres à T10, qui n'en partage aucune avec les onze.
        /// </summary>
        public static readonly ReadOnlyCollection<string> LesSixDeT10 =
            new ReadOnlyCollection<string>(new List<string>
            {
                "Ouvrage specifique sur le domaine public du BPE ?",
                "Modification a effecteur sur le branchement ?",
                "Immeuble edifie posterieurement a la mise en place du reseau ?",
                "Surveillance du branchement domaine public ?",
                "Surveillance du branchement domaine privatif ?",
                "Suppression d'un branchement ?"
            });

        /// <summary>
        /// Ce repère ou ce nom de bloc désigne-t-il l'ÉGOUT — la fin du parcours ?
        ///
        /// Reconnaissance volontairement étroite : le repère métier `Égout` de la liste des
        /// neuf, accentué ou non, seul ou suivi d'un numéro. Rien d'autre. Un nom qui
        /// CONTIENT le mot sans commencer par lui — « regard pres de l'egout » — n'en est
        /// pas un, pour la même raison qui vaut chez `CoupeRules.EstLimiteProp`.
        /// </summary>
        public static bool EstEgout(string repere, string nomBloc)
        {
            return CommenceParEgout(repere) || CommenceParEgout(nomBloc);
        }

        private static bool CommenceParEgout(string s)
        {
            string t = (s ?? string.Empty).Trim();
            if (t.Length == 0) return false;
            // MINUSCULES D'ABORD, accents ensuite : la table de SansAccent ne couvre que
            // les minuscules, donc « Egout » avec un E accentue MAJUSCULE lui echappait.
            // L'ordre est celui de BoiteBranchementRules.MotLu. Le banc l'a attrape.
            t = BoiteBranchementRules.SansAccent(t.ToLowerInvariant());
            if (!t.StartsWith("egout", StringComparison.Ordinal)) return false;
            if (t.Length == 5) return true;
            char c = t[5];
            return !char.IsLetter(c);
        }

        /// <summary>
        /// La question de rectilinéarité est-elle active pour ce type de branchement ?
        /// **Seul le FERMÉ** — Q014 a pour parent Q005=Oui.
        /// </summary>
        public static bool QuestionActive(TypeBranchement type)
        {
            return type == TypeBranchement.Ferme;
        }

        /// <summary>
        /// Les deux préconditions s'excluent-elles ? Vrai, toujours : aucun type de
        /// branchement n'active à la fois la famille du RLP (Q004=Oui, ouvert) et la
        /// rectilinéarité (Q005=Oui, fermé). Calculé sur les quatre valeurs du type, pas
        /// affirmé.
        /// </summary>
        public static bool LesDeuxPreconditionsSExcluent()
        {
            foreach (TypeBranchement t in new[] { TypeBranchement.Inconnu,
                                                  TypeBranchement.Ouvert,
                                                  TypeBranchement.Ferme,
                                                  TypeBranchement.Canalise })
            {
                if (RegardBranchementRules.FamilleRlpActive(t) && QuestionActive(t))
                    return false;
            }
            return true;
        }

        /// <summary>
        /// La déviation la plus forte d'un tracé, en degrés. NaN quand aucun sommet
        /// intérieur n'est mesurable — un tracé de deux points est droit par construction,
        /// et c'est <see cref="JugerRectiligne"/> qui en tire le verdict.
        /// </summary>
        public static double DeviationMaxiDeg(IList<double> tracePlat, IList<double> bulges,
                                              out int indeterminees)
        {
            indeterminees = 0;
            if (tracePlat == null) return double.NaN;
            int n = tracePlat.Count / 2;
            double maxi = double.NaN;
            for (int i = 1; i <= n - 2; i++)
            {
                double d = ChangementDirectionRules.DeviationDeg(tracePlat, bulges, i);
                if (double.IsNaN(d)) { indeterminees++; continue; }
                if (double.IsNaN(maxi) || d > maxi) maxi = d;
            }
            return maxi;
        }

        /// <summary>
        /// La somme des déviations d'un tracé, en degrés — ce qui dit de combien le tracé
        /// « tourne » en tout. NaN quand rien n'est mesurable.
        /// </summary>
        public static double DeviationTotaleDeg(IList<double> tracePlat,
                                                IList<double> bulges,
                                                out int indeterminees)
        {
            indeterminees = 0;
            if (tracePlat == null) return double.NaN;
            int n = tracePlat.Count / 2;
            double somme = double.NaN;
            for (int i = 1; i <= n - 2; i++)
            {
                double d = ChangementDirectionRules.DeviationDeg(tracePlat, bulges, i);
                if (double.IsNaN(d)) { indeterminees++; continue; }
                somme = double.IsNaN(somme) ? d : somme + d;
            }
            return somme;
        }

        /// <summary>
        /// Les déviations qui dépassent la tolérance de lecture. C'est le compte qui fait
        /// le verdict : « rectiligne » n'en admet aucune.
        /// </summary>
        public static int CompteDesDeviations(IList<double> tracePlat,
                                              IList<double> bulges,
                                              double toleranceDeg)
        {
            if (tracePlat == null) return 0;
            double tol = double.IsNaN(toleranceDeg) || toleranceDeg <= 0
                ? ToleranceDeLectureDeg() : toleranceDeg;
            int n = tracePlat.Count / 2, k = 0;
            for (int i = 1; i <= n - 2; i++)
            {
                double d = ChangementDirectionRules.DeviationDeg(tracePlat, bulges, i);
                if (double.IsNaN(d)) continue;
                if (d >= tol - Eps) k++;
            }
            return k;
        }

        /// <summary>
        /// Les coudes « à 90° » au sens du DTU : ceux dont la déviation approche 90° à
        /// <see cref="ToleranceCoudeA90Deg"/> près. Volontairement étroit — voir
        /// <see cref="LeDtuCompteDesCoudesA90"/>.
        /// </summary>
        public static int CompteDesCoudesA90(IList<double> tracePlat, IList<double> bulges)
        {
            if (tracePlat == null) return 0;
            int n = tracePlat.Count / 2, k = 0;
            for (int i = 1; i <= n - 2; i++)
            {
                double d = ChangementDirectionRules.DeviationDeg(tracePlat, bulges, i);
                if (double.IsNaN(d)) continue;
                if (Math.Abs(d - AngleCompteParLeDtuDeg)
                    <= ToleranceCoudeA90Deg + Eps) k++;
            }
            return k;
        }

        /// <summary>
        /// Le verdict de rectilinéarité. Une seule déviation suffit : l'exigence de T1 ne
        /// porte aucune tolérance, et ce mode n'en invente pas.
        /// </summary>
        public static VerdictRectiligne JugerRectiligne(int deviations, int sommetsMesures)
        {
            if (sommetsMesures <= 0) return VerdictRectiligne.NonControlable;
            return deviations > 0 ? VerdictRectiligne.NonRectiligne
                                  : VerdictRectiligne.Rectiligne;
        }

        /// <summary>Le nom du verdict.</summary>
        public static string NomVerdict(VerdictRectiligne v)
        {
            switch (v)
            {
                case VerdictRectiligne.Rectiligne:
                    return "rectiligne, dans la tolerance de lecture";
                case VerdictRectiligne.NonRectiligne:
                    return "NON RECTILIGNE";
                default:
                    return "aucun sommet interieur mesurable : rien a juger";
            }
        }

        /// <summary>Pourquoi, et jusqu'où ça va.</summary>
        public static string Explication(VerdictRectiligne v)
        {
            switch (v)
            {
                case VerdictRectiligne.NonRectiligne:
                    return "Au moins une deviation depasse la tolerance de LECTURE de "
                         + ToleranceDeLectureDeg().ToString("0.#",
                               CultureInfo.InvariantCulture)
                         + " deg. L'exigence de T1 -- « rectiligne jusqu'a l'egout » --"
                         + " n'admet AUCUNE tolerance chiffree, donc une seule deviation"
                         + " suffit a y repondre « Oui ». A ne pas confondre avec les TROIS"
                         + " coudes a 90 deg que le DTU 60.11 admet : ils valent pour la"
                         + " CONDUITE DE RACCORDEMENT du batiment, pas pour le"
                         + " branchement.";
                case VerdictRectiligne.Rectiligne:
                    return "Aucune deviation au-dela de la tolerance de lecture. Attention"
                         + " a ce que ca ne prouve PAS : le trace est droit TEL QU'IL EST"
                         + " DESSINE. Un plan de recolement approximatif, un trace saisi"
                         + " en deux points entre deux ouvrages distants, ou une portion"
                         + " non relevee rendront « rectiligne » un branchement qui ne"
                         + " l'est pas sur le terrain. C'est une lecture de dessin.";
                default:
                    return "Un trace de moins de trois points n'a aucun sommet interieur :"
                         + " il est droit par CONSTRUCTION, pas par releve. Dire"
                         + " « rectiligne » dans ce cas serait prendre la pauvrete du"
                         + " dessin pour une conformite.";
            }
        }

        /// <summary>La longueur d'une conduite de raccordement, contre les 10 m du DTU.</summary>
        public static VerdictSeuil JugerLongueurConduite(double longueurM)
        {
            if (double.IsNaN(longueurM) || double.IsInfinity(longueurM) || longueurM <= 0)
                return VerdictSeuil.NonControlable;
            return longueurM <= LongueurMaxiConduiteM + Eps
                ? VerdictSeuil.Conforme : VerdictSeuil.Depasse;
        }

        /// <summary>Le compte des coudes à 90°, contre les 3 du DTU.</summary>
        public static VerdictSeuil JugerCoudesConduite(int coudesA90)
        {
            if (coudesA90 < 0) return VerdictSeuil.NonControlable;
            return coudesA90 <= CoudesMaxiConduite
                ? VerdictSeuil.Conforme : VerdictSeuil.Depasse;
        }

        /// <summary>La dénivellation, contre le 1,0 m du DTU.</summary>
        public static VerdictSeuil JugerDeniveleeConduite(double deniveleeM)
        {
            if (double.IsNaN(deniveleeM) || double.IsInfinity(deniveleeM))
                return VerdictSeuil.NonControlable;
            return Math.Abs(deniveleeM) <= DeniveleeMaxiConduiteM + Eps
                ? VerdictSeuil.Conforme : VerdictSeuil.Depasse;
        }

        /// <summary>Le nom d'un verdict de seuil, avec ce qui est confronté.</summary>
        public static string NomVerdictSeuil(VerdictSeuil v, string quoi)
        {
            string q = string.IsNullOrEmpty(quoi) ? "la valeur" : quoi;
            switch (v)
            {
                case VerdictSeuil.Conforme: return q + " : dans le seuil du DTU";
                case VerdictSeuil.Depasse: return q + " : AU-DELA du seuil du DTU";
                default: return q + " : non renseignee, rien n'est juge";
            }
        }

        /// <summary>Les deux autorités, les deux objets, et pourquoi ce n'est pas un conflit.</summary>
        public const string DeuxAutoritesDeuxObjets =
            "DEUX AUTORITES CHIFFRENT LE TRACE, POUR DEUX OBJETS DIFFERENTS. T1 article"
            + " 4.2 exige du BRANCHEMENT PARTICULIER qu'il soit « rectiligne jusqu'a"
            + " l'egout » -- une exigence absolue, sans aucune tolerance chiffree. Le DTU"
            + " 60.11 P2 S6.1 p.16, que regles_conception.md S1 et regles_de_l_art.md SB"
            + " reprennent tous deux, admet pour la CONDUITE DE RACCORDEMENT du batiment"
            + " une longueur <= 10 m, un MAXIMUM DE TROIS COUDES A 90 deg hors coude de"
            + " raccordement, et une denivellation <= 1,0 m pour une chute >= 45 deg. Ce"
            + " n'est PAS une contradiction : les deux objets ne sont pas le meme. La"
            + " conduite de raccordement est la liaison du batiment, regie par le DTU"
            + " plomberie ; le branchement particulier court de la limite de propriete a"
            + " l'egout public. Mais un plan dessine les deux comme des polylignes, et"
            + " appliquer au branchement la tolerance de trois coudes serait une faute --"
            + " comme exiger du batiment la rectilinearite du branchement.";

        /// <summary>La précondition inverse de celle du RLP, et son effet.</summary>
        public static string LaPreconditionEstLInverse()
        {
            return "LA PRECONDITION EST L'INVERSE DE CELLE DU RLP, ET LES DEUX CONTROLES NE"
                 + " PEUVENT JAMAIS ETRE ACTIFS ENSEMBLE. Q014 a pour parent Q005=Oui --"
                 + " branchement FERME. Toute la famille du regard de limite de propriete,"
                 + " Q015 a Q019, a pour parent Q004=Oui -- branchement OUVERT. Et Q004 et"
                 + " Q005 se portent mutuellement en exclusivite"
                 + " (questions_canoniques.md, colonne M). Verifie sur les quatre valeurs"
                 + " du type : "
                 + (LesDeuxPreconditionsSExcluent() ? "aucune" : "AU MOINS UNE")
                 + " ne rend les deux familles actives a la fois. Autre asymetrie : Q005 a"
                 + " « OUI » POUR DEFAUT quand Q004 a « Non », donc la question de"
                 + " rectilinearite est ACTIVE dans la configuration par defaut, la ou la"
                 + " famille du RLP dort jusqu'a ce qu'un branchement ouvert soit declare.";
        }

        /// <summary>Le dépouillement du constat, recompté.</summary>
        public static string UnSeulTerritoireLaPose()
        {
            return "UN SEUL TERRITOIRE POSE LA QUESTION. Le constat-type"
                 + " branchement_defaut_modification couvre TREIZE territoires, et "
                 + TerritoireDeQ014 + " seule pose « Branchement non rectiligne jusqu'a"
                 + " l'egout ? » -- la deuxieme question propre a T1 de cette serie, apres"
                 + " Q019 sur la materialisation. ONZE territoires posent exactement les"
                 + " DEUX MEMES questions -- "
                 + string.Join(" et ", Tableau(LesDeuxQuestionsCommunes))
                 + " -- et T10 en pose "
                 + LesSixDeT10.Count.ToString(CultureInfo.InvariantCulture)
                 + " qui n'ont AUCUNE en commun avec elles. T10 est ainsi, pour le second"
                 + " constat de suite apres celui du regard de limite, le territoire qui"
                 + " remplace le questionnaire standard par le sien.";
        }

        /// <summary>L'égout trouve enfin son emploi.</summary>
        public static string LEgoutTrouveSonEmploi()
        {
            return "L'EGOUT ENTRE ENFIN DANS UN RECOGNISEUR. COTATION BOIte avait ECARTE le"
                 + " repere « Egout » de la reconnaissance de la boite, et motive ce refus :"
                 + " c'est l'un des "
                 + ReperesDeFinDeParcours.Count.ToString(CultureInfo.InvariantCulture)
                 + " reperes de FIN DE PARCOURS -- "
                 + string.Join(", ", Tableau(ReperesDeFinDeParcours))
                 + " -- sur les "
                 + ReperesDuPlan.Count.ToString(CultureInfo.InvariantCulture)
                 + " du plan, et le confondre avec la boite aurait fausse le compte que"
                 + " LIMite et BPE jugent. Il trouve ici son emploi : « jusqu'a l'egout »"
                 + " designe la FIN du trace, donc c'est une fonction de PARCOURS qui en a"
                 + " besoin, pas une fonction d'OUVRAGE. Le refus d'hier et l'usage"
                 + " d'aujourd'hui sont la meme decision.";
        }

        /// <summary>Ce que le DTU compte, et ce qu'il ne compte pas.</summary>
        public const string LeDtuCompteDesCoudesA90 =
            "LE DTU COMPTE DES COUDES A 90 DEG, ET CA LAISSE UN TROU. Son texte dit « max 3"
            + " coudes a 90 deg », pas « max 3 changements de direction ». Un trace fait de"
            + " SIX coudes a 45 deg n'est donc pas vise par la lettre, alors qu'il tourne"
            + " de 270 deg en tout -- plus que trois coudes a 90. Ce mode compte les deux"
            + " separement et ne tranche pas : les coudes proches de 90 deg a 10 deg pres,"
            + " pour confronter le seuil tel qu'il est ecrit, ET la somme des deviations,"
            + " pour que le trou soit visible. Aucun seuil n'est invente sur la somme : le"
            + " DTU n'en donne pas.";

        /// <summary>Pourquoi le devis n'a pas de poste pour ça.</summary>
        public const string AucunPosteDeDevis =
            "AUCUN POSTE DE DEVIS, ET C'EST COHERENT. Le constat s'appelle « Defaut /"
            + " modification de branchement -- PARTIE PUBLIQUE, entretien », et les treize"
            + " articles de territoire sont tous intitules « SURVEILLANCE, ENTRETIEN,"
            + " REPARATIONS » ou « CONTROLE DES INSTALLATIONS ». La question que onze"
            + " territoires posent est « modification sur la PARTIE PUBLIQUE du branchement"
            + " sans autorisation ? ». Tout ce constat porte donc sur la partie PUBLIQUE,"
            + " dont l'entretien et la reparation incombent a l'EPT -- et le bordereau de"
            + " devis chiffre les travaux du PROPRIETAIRE. Un branchement non rectiligne en"
            + " partie publique se SIGNALE au service, il ne se chiffre pas ici. C'est la"
            + " raison pour laquelle ce mode ne delegue aucun prix, contrairement a BOIte"
            + " et DISpositif.";

        /// <summary>Le homonyme a ne pas confondre.</summary>
        public const string LeHomonymeDuBranchement =
            "« BRANCHEMENT » DESIGNE DEUX CHOSES DANS LE REFERENTIEL, ET LE DEPOT LES"
            + " TRAITE AUX DEUX ENDROITS. Ici, le BRANCHEMENT PARTICULIER A L'EGOUT : le"
            + " raccordement du reseau prive au collecteur public, bloc BPE, repere"
            + " Brchmt. Ailleurs, dans BranchementRules et la commande BRANCHEMENT, le"
            + " branchement au sens ITV : une arrivee laterale VUE dans la canalisation"
            + " pendant l'inspection, reperee par son heure d'horloge, raccordee par"
            + " piquage ou par culotte, et chiffree « +1 raccordement de branchement (u) »"
            + " au devis. Les deux sont legitimes et n'ont rien a voir. Le seul risque est"
            + " de lire un compte de l'un pour l'autre.";

        /// <summary>Un motif mort dans le classifieur du referentiel.</summary>
        public const string UnMotifMortDansLeClassifieur =
            "UN MOTIF MORT DANS LE CLASSIFIEUR, A SIGNALER COTE REFERENTIEL."
            + " taxonomie_constats.py porte pour ce constat le motif"
            + " [« ouvrage », « spectifique »] -- avec un T de trop. Le mot normalise de la"
            + " question de T10 est « ouvrage specifique sur le domaine public du bpe »,"
            + " donc ce motif ne peut JAMAIS correspondre. Il est sans consequence, parce"
            + " que le motif correct [« ouvrage », « specifique », « domaine », « public »]"
            + " existe juste au-dessus et attrape la question ; mais c'est du code mort"
            + " dans un classifieur, et ca se corrige en une frappe.";

        /// <summary>Ce qui est contrôlé ailleurs.</summary>
        public const string HorsControle =
            "HORS CONTROLE ICI. Les coudes et leur regard sont dans COTATION Direction, qui"
            + " les annote un par un au seuil du plus petit coude du catalogue -- 15 deg --"
            + " et dont ce mode REUTILISE la mesure de deviation sans la reecrire. La pente"
            + " du branchement est dans COTATION Pentes ; sa longueur dans COTATION"
            + " Canalisation ; le compte des boites dans LIMite et BPE. Ce mode ne juge que"
            + " le TRACE, et il ne le juge que sur ce qui est dessine.";

        /// <summary>Pourquoi ce mode ne dessine rien, pour une raison qui lui est propre.</summary>
        public const string PourquoiAucunDessin =
            "AUCUN DESSIN, ET LA RAISON EST PROPRE A CE MODE. Les precedents ne dessinaient"
            + " rien parce que leur objet etait un controle et non une cote, ou parce qu'il"
            + " n'avait pas de forme. Ici il y aurait de quoi dessiner -- les sommets qui"
            + " devient --, mais COTATION Direction les ANNOTE DEJA, un par un, et les"
            + " annoter une seconde fois ferait deux mentions pour un meme sommet. Et"
            + " surtout le verdict de rectilinearite porte sur un PARCOURS, pas sur un"
            + " sommet : il n'a pas d'endroit ou se poser. Il va donc en console, et le"
            + " rapport le reprend.";

        /// <summary>Le bilan d'un tracé mesuré.</summary>
        public static string LigneTrace(TraceMesure t, double toleranceDeg)
        {
            if (t == null) return "Aucun trace.";
            string s = (string.IsNullOrEmpty(t.Amont) ? "?" : t.Amont) + " -> "
                     + (string.IsNullOrEmpty(t.Aval) ? "?" : t.Aval);
            s += " " + Separateur + " "
               + t.Deviations.ToString(CultureInfo.InvariantCulture) + " deviation(s)";
            if (!double.IsNaN(t.DeviationMaxiDeg))
            {
                s += " " + Separateur + " maxi "
                   + t.DeviationMaxiDeg.ToString("0.0", CultureInfo.InvariantCulture)
                   + " deg";
            }
            if (!double.IsNaN(t.DeviationTotaleDeg))
            {
                s += " " + Separateur + " total "
                   + t.DeviationTotaleDeg.ToString("0.0", CultureInfo.InvariantCulture)
                   + " deg";
            }
            if (t.CoudesA90 > 0)
            {
                s += " " + Separateur + " "
                   + t.CoudesA90.ToString(CultureInfo.InvariantCulture)
                   + " coude(s) a 90 deg";
            }
            if (t.Indeterminees > 0)
            {
                s += " " + Separateur + " "
                   + t.Indeterminees.ToString(CultureInfo.InvariantCulture)
                   + " sommet(s) indetermine(s)";
            }
            return s;
        }

        /// <summary>Le bilan d'ensemble.</summary>
        public static string Bilan(BilanRectiligne bilan)
        {
            if (bilan == null) return "Aucun bilan.";
            string s = bilan.Egouts.Count.ToString(CultureInfo.InvariantCulture)
                     + " repere(s) d'egout sur "
                     + bilan.Ouvrages.ToString(CultureInfo.InvariantCulture)
                     + " ouvrage(s)";
            if (bilan.Egouts.Count > 0) s += " : " + Liste(bilan.Egouts);
            s += " " + Separateur + " "
               + bilan.Traces.Count.ToString(CultureInfo.InvariantCulture)
               + " trace(s) aboutissant a l'egout";
            return s;
        }

        private static string Liste(List<string> l)
        {
            if (l == null || l.Count == 0) return string.Empty;
            if (l.Count <= MaxVus) return string.Join(", ", l.ToArray());
            string[] vus = new string[MaxVus];
            l.CopyTo(0, vus, 0, MaxVus);
            return string.Join(", ", vus) + ", et "
                 + (l.Count - MaxVus).ToString(CultureInfo.InvariantCulture) + " autre(s)";
        }

        private static string[] Tableau(ReadOnlyCollection<string> l)
        {
            string[] t = new string[l.Count];
            for (int i = 0; i < l.Count; i++) t[i] = l[i];
            return t;
        }
    }
}
