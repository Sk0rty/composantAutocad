using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// Le banc du BRANCHEMENT NON RECTILIGNE (`COTATION RECTiligne`).
    ///
    /// Premier passage de cette serie dont l'objet se MESURE : la geometrie est deleguee a
    /// `ChangementDirectionRules`, et le banc la rejoue sur des traces construits a la
    /// main. Il atteste aussi le fait de structure central -- les deux preconditions,
    /// ouvert pour le RLP et ferme pour la rectilinearite, ne peuvent jamais etre actives
    /// ensemble.
    /// </summary>
    internal static class TestsRectiligne
    {
        internal static void Tout()
        {
            Preconditions();
            Egout();
            Geometrie();
            Verdicts();
            SeuilsDuDtu();
            Depouillement();
            Bilans();
            Textes();
            Plafond();
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Preconditions()
        {
            Banc.Groupe("Rectiligne : la precondition est l'inverse de celle du RLP");

            Banc.Verifie("le FERME active la question",
                         BranchementRectiligneRules.QuestionActive(
                             TypeBranchement.Ferme), true);
            foreach (TypeBranchement t in new[] { TypeBranchement.Inconnu,
                                                  TypeBranchement.Ouvert,
                                                  TypeBranchement.Canalise })
            {
                Banc.Verifie("« " + t + " » ne l'active pas",
                             BranchementRectiligneRules.QuestionActive(t), false);
            }

            // LE FAIT DE STRUCTURE : les deux familles s'excluent, sur les QUATRE valeurs.
            Banc.Verifie("les deux preconditions s'excluent",
                         BranchementRectiligneRules.LesDeuxPreconditionsSExcluent(), true);
            foreach (TypeBranchement t in new[] { TypeBranchement.Inconnu,
                                                  TypeBranchement.Ouvert,
                                                  TypeBranchement.Ferme,
                                                  TypeBranchement.Canalise })
            {
                bool rlp = RegardBranchementRules.FamilleRlpActive(t);
                bool rect = BranchementRectiligneRules.QuestionActive(t);
                Banc.Verifie("« " + t + " » n'active pas les deux",
                             rlp && rect, false);
            }
            // Et le miroir est exact : l'ouvert active le RLP, le ferme la rectilinearite.
            Banc.Verifie("l'ouvert active le RLP",
                         RegardBranchementRules.FamilleRlpActive(
                             TypeBranchement.Ouvert), true);
            Banc.Verifie("et pas la rectilinearite",
                         BranchementRectiligneRules.QuestionActive(
                             TypeBranchement.Ouvert), false);
            Banc.Verifie("le ferme n'active pas le RLP",
                         RegardBranchementRules.FamilleRlpActive(
                             TypeBranchement.Ferme), false);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Egout()
        {
            Banc.Groupe("Rectiligne : le repere d'egout, ecarte par BOIte, utilise ici");

            Banc.Verifie("« Egout » est reconnu",
                         BranchementRectiligneRules.EstEgout("Egout", null), true);
            Banc.Verifie("« Égout » accentue aussi",
                         BranchementRectiligneRules.EstEgout("Égout", null), true);
            Banc.Verifie("en minuscules aussi",
                         BranchementRectiligneRules.EstEgout("egout", null), true);
            Banc.Verifie("« Egout 1 » aussi",
                         BranchementRectiligneRules.EstEgout("Egout 1", null), true);
            Banc.Verifie("« Egout-2 » aussi",
                         BranchementRectiligneRules.EstEgout(null, "Egout-2"), true);

            // Etroit : le mot doit COMMENCER le nom.
            foreach (string x in new[] { "R3 pres de l'egout", "sous-egout", "Regard",
                                         "Egoutier", "egouts", "", null, "Brchmt",
                                         "Amont", "Aval" })
            {
                Banc.Verifie("« " + (x ?? "null") + " » n'est pas l'egout",
                             BranchementRectiligneRules.EstEgout(x, x), false);
            }

            // L'egout n'est PAS une boite, et la boite n'est PAS l'egout : les deux
            // recogniseurs restent disjoints, c'est tout l'objet du refus de BOIte.
            Banc.Verifie("l'egout n'est pas reconnu comme une boite",
                         LimiteProprieteRules.EstLimite("Egout", "Egout"), false);
            Banc.Verifie("et « Brchmt » n'est pas reconnu comme l'egout",
                         BranchementRectiligneRules.EstEgout("Brchmt", "Brchmt"), false);
            Banc.Verifie("alors qu'il EST reconnu comme une boite",
                         LimiteProprieteRules.EstLimite("Brchmt", null), true);

            // Les listes de reperes.
            Banc.Verifie("neuf reperes au plan",
                         BranchementRectiligneRules.ReperesDuPlan.Count, 9);
            Banc.Verifie("trois reperes de fin de parcours",
                         BranchementRectiligneRules.ReperesDeFinDeParcours.Count, 3);
            foreach (string r in BranchementRectiligneRules.ReperesDeFinDeParcours)
            {
                Banc.Verifie("« " + r + " » est aussi dans les neuf",
                             BranchementRectiligneRules.ReperesDuPlan.Contains(r), true);
            }
        }

        // ─────────────────────────────────────────────────────────────────────────

        // Un trace plat : x, y, x, y...
        private static List<double> Trace(params double[] xy)
        {
            return new List<double>(xy);
        }

        private static List<double> SansBulge(int sommets)
        {
            List<double> b = new List<double>();
            for (int i = 0; i < sommets - 1; i++) b.Add(0.0);
            return b;
        }

        private static void Geometrie()
        {
            Banc.Groupe("Rectiligne : la mesure, deleguee et rejouee");

            // Trois points parfaitement alignes : deviation nulle.
            List<double> droit = Trace(0, 0, 10, 0, 20, 0);
            int ind;
            Banc.Verifie("trois points alignes : deviation maxi nulle",
                         BranchementRectiligneRules.DeviationMaxiDeg(
                             droit, SansBulge(3), out ind), 0.0);
            Banc.Verifie("et aucun sommet indetermine", ind, 0);
            Banc.Verifie("aucune deviation retenue",
                         BranchementRectiligneRules.CompteDesDeviations(
                             droit, SansBulge(3), 1.0), 0);

            // Un coude a 90 deg.
            List<double> coude90 = Trace(0, 0, 10, 0, 10, 10);
            Banc.Verifie("un coude a 90 deg est mesure a 90",
                         Math.Round(BranchementRectiligneRules.DeviationMaxiDeg(
                             coude90, SansBulge(3), out ind), 6), 90.0);
            Banc.Verifie("il est retenu comme deviation",
                         BranchementRectiligneRules.CompteDesDeviations(
                             coude90, SansBulge(3), 1.0), 1);
            Banc.Verifie("et compte comme coude a 90 deg",
                         BranchementRectiligneRules.CompteDesCoudesA90(
                             coude90, SansBulge(3)), 1);

            // Un coude a 45 deg : retenu comme deviation, PAS comme coude a 90.
            List<double> coude45 = Trace(0, 0, 10, 0, 20, 10);
            Banc.Verifie("un coude a 45 deg est mesure a 45",
                         Math.Round(BranchementRectiligneRules.DeviationMaxiDeg(
                             coude45, SansBulge(3), out ind), 6), 45.0);
            Banc.Verifie("il est retenu comme deviation",
                         BranchementRectiligneRules.CompteDesDeviations(
                             coude45, SansBulge(3), 1.0), 1);
            Banc.Verifie("mais PAS comme coude a 90 deg -- c'est le trou du DTU",
                         BranchementRectiligneRules.CompteDesCoudesA90(
                             coude45, SansBulge(3)), 0);

            // La somme : deux coudes a 90 font 180.
            List<double> deux = Trace(0, 0, 10, 0, 10, 10, 0, 10);
            Banc.Verifie("deux coudes a 90 : somme 180",
                         Math.Round(BranchementRectiligneRules.DeviationTotaleDeg(
                             deux, SansBulge(4), out ind), 6), 180.0);
            Banc.Verifie("le maxi reste 90",
                         Math.Round(BranchementRectiligneRules.DeviationMaxiDeg(
                             deux, SansBulge(4), out ind), 6), 90.0);
            Banc.Verifie("et les deux sont comptes a 90",
                         BranchementRectiligneRules.CompteDesCoudesA90(
                             deux, SansBulge(4)), 2);

            // SIX coudes a 45 : 270 deg en tout, AUCUN compte au sens du DTU.
            List<double> six = Trace(0,0, 10,0, 17,7, 17,17, 10,24, 0,24, -7,17, -7,7);
            double somme = BranchementRectiligneRules.DeviationTotaleDeg(
                six, SansBulge(8), out ind);
            Banc.Verifie("six coudes a 45 : aucun au sens du DTU",
                         BranchementRectiligneRules.CompteDesCoudesA90(
                             six, SansBulge(8)), 0);
            Banc.Verifie("alors que la somme depasse 180 deg", somme > 180.0, true);
            Banc.Verifie("et que six deviations sont retenues",
                         BranchementRectiligneRules.CompteDesDeviations(
                             six, SansBulge(8), 1.0), 6);

            // Un trace de deux points n'a aucun sommet interieur.
            List<double> deuxPoints = Trace(0, 0, 10, 0);
            Banc.Verifie("deux points : aucune deviation mesurable",
                         double.IsNaN(BranchementRectiligneRules.DeviationMaxiDeg(
                             deuxPoints, SansBulge(2), out ind)), true);
            Banc.Verifie("et aucun indetermine non plus", ind, 0);
            Banc.Verifie("la somme est NaN aussi",
                         double.IsNaN(BranchementRectiligneRules.DeviationTotaleDeg(
                             deuxPoints, SansBulge(2), out ind)), true);

            // Un sommet confondu rend le sommet INDETERMINE, pas nul.
            List<double> confondu = Trace(0, 0, 10, 0, 10, 0, 20, 0);
            BranchementRectiligneRules.DeviationMaxiDeg(confondu, SansBulge(4), out ind);
            Banc.Verifie("un point double laisse des sommets indetermines",
                         ind > 0, true);

            // Un trace nul ne fait rien exploser.
            Banc.Verifie("trace nul : NaN",
                         double.IsNaN(BranchementRectiligneRules.DeviationMaxiDeg(
                             null, null, out ind)), true);
            Banc.Verifie("et aucun compte",
                         BranchementRectiligneRules.CompteDesDeviations(null, null, 1.0), 0);
            Banc.Verifie("ni aucun coude a 90",
                         BranchementRectiligneRules.CompteDesCoudesA90(null, null), 0);

            // La tolerance de lecture vient de ChangementDirectionRules, pas d'ici.
            Banc.Verifie("la tolerance est celle du seuil mini existant",
                         BranchementRectiligneRules.ToleranceDeLectureDeg(),
                         ChangementDirectionRules.SeuilMinDeg);
            // Une tolerance absurde retombe sur celle-la.
            List<double> leger = Trace(0, 0, 10, 0, 20, 0.05);
            Banc.Verifie("une tolerance nulle retombe sur la tolerance de lecture",
                         BranchementRectiligneRules.CompteDesDeviations(
                             leger, SansBulge(3), 0.0),
                         BranchementRectiligneRules.CompteDesDeviations(
                             leger, SansBulge(3),
                             BranchementRectiligneRules.ToleranceDeLectureDeg()));
            Banc.Verifie("une tolerance NaN aussi",
                         BranchementRectiligneRules.CompteDesDeviations(
                             leger, SansBulge(3), double.NaN),
                         BranchementRectiligneRules.CompteDesDeviations(
                             leger, SansBulge(3),
                             BranchementRectiligneRules.ToleranceDeLectureDeg()));
            // Une deviation SOUS la tolerance n'est pas retenue : 0,29 deg environ.
            Banc.Verifie("une deviation infime n'est pas retenue",
                         BranchementRectiligneRules.CompteDesDeviations(
                             leger, SansBulge(3), 1.0), 0);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Verdicts()
        {
            Banc.Groupe("Rectiligne : le verdict n'admet aucune deviation");

            Banc.Verifie("aucune deviation, des sommets mesures : rectiligne",
                         BranchementRectiligneRules.JugerRectiligne(0, 3),
                         VerdictRectiligne.Rectiligne);
            Banc.Verifie("une seule deviation suffit",
                         BranchementRectiligneRules.JugerRectiligne(1, 3),
                         VerdictRectiligne.NonRectiligne);
            Banc.Verifie("aucun sommet mesure : rien a juger",
                         BranchementRectiligneRules.JugerRectiligne(0, 0),
                         VerdictRectiligne.NonControlable);
            Banc.Verifie("et un compte negatif de sommets non plus",
                         BranchementRectiligneRules.JugerRectiligne(0, -1),
                         VerdictRectiligne.NonControlable);

            foreach (VerdictRectiligne v in new[] { VerdictRectiligne.NonControlable,
                                                    VerdictRectiligne.Rectiligne,
                                                    VerdictRectiligne.NonRectiligne })
            {
                Banc.Verifie("« " + v + " » a un nom",
                             !string.IsNullOrEmpty(
                                 BranchementRectiligneRules.NomVerdict(v)), true);
                Banc.Verifie("« " + v + " » a une explication",
                             BranchementRectiligneRules.Explication(v).Length > 150, true);
            }

            // Les trois explications disent chacune leur reserve.
            Banc.Verifie("le NON RECTILIGNE met en garde contre les 3 coudes du DTU",
                         BranchementRectiligneRules.Explication(
                             VerdictRectiligne.NonRectiligne)
                         .Contains("CONDUITE DE RACCORDEMENT"), true);
            Banc.Verifie("le RECTILIGNE dit que c'est une lecture de DESSIN",
                         BranchementRectiligneRules.Explication(
                             VerdictRectiligne.Rectiligne)
                         .Contains("lecture de dessin"), true);
            Banc.Verifie("et le NON CONTROLABLE refuse la conformite par pauvrete",
                         BranchementRectiligneRules.Explication(
                             VerdictRectiligne.NonControlable)
                         .Contains("par CONSTRUCTION"), true);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void SeuilsDuDtu()
        {
            Banc.Groupe("Rectiligne : les trois seuils du DTU, pour l'AUTRE objet");

            Banc.Verifie("longueur maxi 10 m",
                         BranchementRectiligneRules.LongueurMaxiConduiteM, 10.0);
            Banc.Verifie("trois coudes admis",
                         BranchementRectiligneRules.CoudesMaxiConduite, 3);
            Banc.Verifie("et ils sont comptes a 90 deg",
                         BranchementRectiligneRules.AngleCompteParLeDtuDeg, 90.0);
            Banc.Verifie("denivelee maxi 1,0 m",
                         BranchementRectiligneRules.DeniveleeMaxiConduiteM, 1.0);
            Banc.Verifie("pour une chute d'au moins 45 deg",
                         BranchementRectiligneRules.ChuteMiniPourLaDeniveleeDeg, 45.0);

            // La longueur, aux bornes.
            Banc.Verifie("9 m : conforme",
                         BranchementRectiligneRules.JugerLongueurConduite(9.0),
                         VerdictSeuil.Conforme);
            Banc.Verifie("pile 10 m : conforme",
                         BranchementRectiligneRules.JugerLongueurConduite(10.0),
                         VerdictSeuil.Conforme);
            Banc.Verifie("10,01 m : depasse",
                         BranchementRectiligneRules.JugerLongueurConduite(10.01),
                         VerdictSeuil.Depasse);
            Banc.Verifie("NaN : rien n'est juge",
                         BranchementRectiligneRules.JugerLongueurConduite(double.NaN),
                         VerdictSeuil.NonControlable);
            Banc.Verifie("zero : rien n'est juge non plus",
                         BranchementRectiligneRules.JugerLongueurConduite(0.0),
                         VerdictSeuil.NonControlable);

            // Les coudes, aux bornes.
            Banc.Verifie("deux coudes : conforme",
                         BranchementRectiligneRules.JugerCoudesConduite(2),
                         VerdictSeuil.Conforme);
            Banc.Verifie("pile trois : conforme",
                         BranchementRectiligneRules.JugerCoudesConduite(3),
                         VerdictSeuil.Conforme);
            Banc.Verifie("quatre : depasse",
                         BranchementRectiligneRules.JugerCoudesConduite(4),
                         VerdictSeuil.Depasse);
            Banc.Verifie("zero coude : conforme",
                         BranchementRectiligneRules.JugerCoudesConduite(0),
                         VerdictSeuil.Conforme);
            Banc.Verifie("un compte negatif : rien n'est juge",
                         BranchementRectiligneRules.JugerCoudesConduite(-1),
                         VerdictSeuil.NonControlable);

            // La denivelee, aux bornes, et le signe ne compte pas.
            Banc.Verifie("0,80 m : conforme",
                         BranchementRectiligneRules.JugerDeniveleeConduite(0.80),
                         VerdictSeuil.Conforme);
            Banc.Verifie("pile 1,0 m : conforme",
                         BranchementRectiligneRules.JugerDeniveleeConduite(1.0),
                         VerdictSeuil.Conforme);
            Banc.Verifie("1,01 m : depasse",
                         BranchementRectiligneRules.JugerDeniveleeConduite(1.01),
                         VerdictSeuil.Depasse);
            Banc.Verifie("une chute descendante compte pareil",
                         BranchementRectiligneRules.JugerDeniveleeConduite(-1.5),
                         VerdictSeuil.Depasse);
            Banc.Verifie("NaN : rien n'est juge",
                         BranchementRectiligneRules.JugerDeniveleeConduite(double.NaN),
                         VerdictSeuil.NonControlable);

            foreach (VerdictSeuil v in new[] { VerdictSeuil.NonControlable,
                                               VerdictSeuil.Conforme,
                                               VerdictSeuil.Depasse })
            {
                Banc.Verifie("« " + v + " » a un nom avec son objet",
                             BranchementRectiligneRules.NomVerdictSeuil(v, "la longueur")
                             .StartsWith("la longueur"), true);
                Banc.Verifie("et un nom par defaut sans objet",
                             BranchementRectiligneRules.NomVerdictSeuil(v, null)
                             .StartsWith("la valeur"), true);
            }
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Depouillement()
        {
            Banc.Groupe("Rectiligne : T1 seule, onze identiques, T10 a part");

            Banc.Verifie("T1 est le territoire de Q014",
                         BranchementRectiligneRules.TerritoireDeQ014, "T1");
            // Et c'est le MEME que celui de Q019 : deux questions propres a T1.
            Banc.Verifie("c'est aussi le territoire de Q019",
                         MaterialisationRules.EstLeTerritoireDeQ019(
                             BranchementRectiligneRules.TerritoireDeQ014), true);

            Banc.Verifie("deux questions communes a onze territoires",
                         BranchementRectiligneRules.LesDeuxQuestionsCommunes.Count, 2);
            Banc.Verifie("l'une porte sur la partie publique",
                         BranchementRectiligneRules.LesDeuxQuestionsCommunes[0].Contains(
                             "partie publique"), true);
            Banc.Verifie("l'autre sur les defauts",
                         BranchementRectiligneRules.LesDeuxQuestionsCommunes[1].Contains(
                             "Defauts"), true);

            Banc.Verifie("six questions propres a T10",
                         BranchementRectiligneRules.LesSixDeT10.Count, 6);
            // AUCUNE des six de T10 n'est l'une des deux communes : le banc le prouve.
            foreach (string q10 in BranchementRectiligneRules.LesSixDeT10)
            {
                foreach (string qc in BranchementRectiligneRules.LesDeuxQuestionsCommunes)
                {
                    Banc.Verifie("T10 ne partage pas « " + qc.Substring(0, 12) + "... »",
                                 string.Equals(q10, qc,
                                     StringComparison.OrdinalIgnoreCase), false);
                }
            }
            Banc.Verifie("T10 interroge la surveillance des deux domaines",
                         BranchementRectiligneRules.LesSixDeT10[3].Contains("public")
                         && BranchementRectiligneRules.LesSixDeT10[4].Contains("privatif"),
                         true);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Bilans()
        {
            Banc.Groupe("Rectiligne : les bilans");

            Banc.Verifie("bilan nul",
                         BranchementRectiligneRules.Bilan(null), "Aucun bilan.");
            Banc.Verifie("trace nul",
                         BranchementRectiligneRules.LigneTrace(null, 1.0), "Aucun trace.");

            BilanRectiligne b = new BilanRectiligne { Ouvrages = 9 };
            Banc.Verifie("aucun egout repere",
                         BranchementRectiligneRules.Bilan(b).StartsWith(
                             "0 repere(s) d'egout sur 9 ouvrage(s)"), true);
            Banc.Verifie("et aucun trace",
                         BranchementRectiligneRules.Bilan(b).Contains(
                             "0 trace(s) aboutissant a l'egout"), true);

            b.Egouts.Add("Egout");
            Banc.Verifie("l'egout est nomme",
                         BranchementRectiligneRules.Bilan(b).Contains(": Egout"), true);

            // Au-dela de six, la liste tronque.
            BilanRectiligne gros = new BilanRectiligne { Ouvrages = 30 };
            for (int i = 1; i <= 9; i++) gros.Egouts.Add("Egout" + i);
            Banc.Verifie("neuf egouts : six vus, trois annonces",
                         BranchementRectiligneRules.Bilan(gros).Contains("et 3 autre(s)"),
                         true);

            // La ligne d'un trace.
            TraceMesure t = new TraceMesure { Amont = "Brchmt", Aval = "Egout",
                                              Deviations = 2, DeviationMaxiDeg = 90.0,
                                              DeviationTotaleDeg = 135.0,
                                              CoudesA90 = 1, Indeterminees = 1 };
            string l = BranchementRectiligneRules.LigneTrace(t, 1.0);
            Banc.Verifie("le trace nomme ses deux bouts",
                         l.StartsWith("Brchmt -> Egout"), true);
            Banc.Verifie("il donne le compte des deviations",
                         l.Contains("2 deviation(s)"), true);
            Banc.Verifie("le maxi", l.Contains("maxi 90.0 deg"), true);
            Banc.Verifie("le total", l.Contains("total 135.0 deg"), true);
            Banc.Verifie("les coudes a 90", l.Contains("1 coude(s) a 90 deg"), true);
            Banc.Verifie("et les indetermines, qui ne se taisent pas",
                         l.Contains("1 sommet(s) indetermine(s)"), true);

            // Un trace sans bouts connus ne fait pas croire a des repères vides.
            TraceMesure anonyme = new TraceMesure { Deviations = 0 };
            Banc.Verifie("des bouts inconnus s'ecrivent « ? »",
                         BranchementRectiligneRules.LigneTrace(anonyme, 1.0)
                         .StartsWith("? -> ?"), true);
            Banc.Verifie("et rien n'est annonce des mesures absentes",
                         BranchementRectiligneRules.LigneTrace(anonyme, 1.0)
                         .Contains("maxi"), false);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Textes()
        {
            Banc.Groupe("Rectiligne : les textes et les renvois");

            Banc.Verifie("les deux autorites sont nommees",
                         BranchementRectiligneRules.DeuxAutoritesDeuxObjets.Contains(
                             "DTU 60.11 P2 S6.1 p.16")
                         && BranchementRectiligneRules.DeuxAutoritesDeuxObjets.Contains(
                             "T1 article 4.2"), true);
            Banc.Verifie("et les deux fichiers qui la reprennent",
                         BranchementRectiligneRules.DeuxAutoritesDeuxObjets.Contains(
                             "regles_conception.md")
                         && BranchementRectiligneRules.DeuxAutoritesDeuxObjets.Contains(
                             "regles_de_l_art.md"), true);
            Banc.Verifie("ce n'est PAS presente comme une contradiction",
                         BranchementRectiligneRules.DeuxAutoritesDeuxObjets.Contains(
                             "n'est PAS une contradiction"), true);

            string pre = BranchementRectiligneRules.LaPreconditionEstLInverse();
            Banc.Verifie("l'exclusion est CALCULEE dans le texte",
                         pre.Contains("aucune ne rend les deux familles actives"), true);
            Banc.Verifie("et le defaut « Oui » de Q005 est dit",
                         pre.Contains("OUI") && pre.Contains("DEFAUT"), true);

            string dep = BranchementRectiligneRules.UnSeulTerritoireLaPose();
            Banc.Verifie("le depouillement dit treize", dep.Contains("TREIZE"), true);
            Banc.Verifie("et recompte les six de T10", dep.Contains(" 6 "), true);
            Banc.Verifie("il renvoie a Q019", dep.Contains("Q019"), true);

            string eg = BranchementRectiligneRules.LEgoutTrouveSonEmploi();
            Banc.Verifie("l'egout recompte 3 sur 9",
                         eg.Contains(" 3 ") && eg.Contains(" 9 "), true);
            Banc.Verifie("et renvoie au refus de BOIte",
                         eg.Contains("COTATION BOIte"), true);

            foreach (string s in new[] {
                         BranchementRectiligneRules.LeDtuCompteDesCoudesA90,
                         BranchementRectiligneRules.AucunPosteDeDevis,
                         BranchementRectiligneRules.LeHomonymeDuBranchement,
                         BranchementRectiligneRules.UnMotifMortDansLeClassifieur,
                         BranchementRectiligneRules.HorsControle,
                         BranchementRectiligneRules.PourquoiAucunDessin })
            {
                Banc.Verifie("un texte de fond fait au moins 250 signes",
                             s.Length >= 250, true);
            }

            Banc.Verifie("le trou du DTU est chiffre : six coudes a 45",
                         BranchementRectiligneRules.LeDtuCompteDesCoudesA90.Contains(
                             "SIX coudes a 45"), true);
            Banc.Verifie("l'absence de poste est justifiee par la partie publique",
                         BranchementRectiligneRules.AucunPosteDeDevis.Contains(
                             "PARTIE PUBLIQUE"), true);
            Banc.Verifie("et dit pourquoi aucun prix n'est delegue",
                         BranchementRectiligneRules.AucunPosteDeDevis.Contains(
                             "ne delegue aucun prix"), true);
            Banc.Verifie("le homonyme nomme les deux sens",
                         BranchementRectiligneRules.LeHomonymeDuBranchement.Contains(
                             "BranchementRules")
                         && BranchementRectiligneRules.LeHomonymeDuBranchement.Contains(
                             "heure d'horloge"), true);
            Banc.Verifie("le motif mort est cite tel quel",
                         BranchementRectiligneRules.UnMotifMortDansLeClassifieur.Contains(
                             "spectifique"), true);
            Banc.Verifie("le hors-controle renvoie a Direction et dit la reutilisation",
                         BranchementRectiligneRules.HorsControle.Contains(
                             "COTATION Direction")
                         && BranchementRectiligneRules.HorsControle.Contains("REUTILISE"),
                         true);
            Banc.Verifie("et le non-dessin donne SA raison propre",
                         BranchementRectiligneRules.PourquoiAucunDessin.Contains(
                             "ANNOTE DEJA"), true);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Plafond()
        {
            Banc.Groupe("Rectiligne : le plafond U+00FF du gabarit");

            List<string> textes = new List<string>
            {
                BranchementRectiligneRules.DeuxAutoritesDeuxObjets,
                BranchementRectiligneRules.LaPreconditionEstLInverse(),
                BranchementRectiligneRules.UnSeulTerritoireLaPose(),
                BranchementRectiligneRules.LEgoutTrouveSonEmploi(),
                BranchementRectiligneRules.LeDtuCompteDesCoudesA90,
                BranchementRectiligneRules.AucunPosteDeDevis,
                BranchementRectiligneRules.LeHomonymeDuBranchement,
                BranchementRectiligneRules.UnMotifMortDansLeClassifieur,
                BranchementRectiligneRules.HorsControle,
                BranchementRectiligneRules.PourquoiAucunDessin,
                BranchementRectiligneRules.TerritoireDeQ014
            };
            foreach (VerdictRectiligne v in new[] { VerdictRectiligne.NonControlable,
                                                    VerdictRectiligne.Rectiligne,
                                                    VerdictRectiligne.NonRectiligne })
            {
                textes.Add(BranchementRectiligneRules.NomVerdict(v));
                textes.Add(BranchementRectiligneRules.Explication(v));
            }
            foreach (VerdictSeuil v in new[] { VerdictSeuil.NonControlable,
                                               VerdictSeuil.Conforme,
                                               VerdictSeuil.Depasse })
            {
                textes.Add(BranchementRectiligneRules.NomVerdictSeuil(v, "la longueur"));
            }
            foreach (string x in BranchementRectiligneRules.ReperesDuPlan) textes.Add(x);
            foreach (string x in BranchementRectiligneRules.ReperesDeFinDeParcours)
                textes.Add(x);
            foreach (string x in BranchementRectiligneRules.LesDeuxQuestionsCommunes)
                textes.Add(x);
            foreach (string x in BranchementRectiligneRules.LesSixDeT10) textes.Add(x);

            BilanRectiligne b = new BilanRectiligne { Ouvrages = 9 };
            b.Egouts.Add("Egout");
            textes.Add(BranchementRectiligneRules.Bilan(b));
            textes.Add(BranchementRectiligneRules.LigneTrace(
                new TraceMesure { Amont = "Brchmt", Aval = "Egout", Deviations = 1,
                                  DeviationMaxiDeg = 90.0, DeviationTotaleDeg = 90.0,
                                  CoudesA90 = 1, Indeterminees = 1 }, 1.0));

            int maxi = 0;
            foreach (string s in textes)
            {
                if (s == null) continue;
                foreach (char ch in s) { if (ch > maxi) maxi = ch; }
            }
            Banc.Verifie("aucun caractere au-dessus de U+00FF", maxi <= 0xFF, true);
        }
    }
}
