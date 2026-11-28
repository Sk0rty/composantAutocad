using System;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// La largeur de tranchee (`COTATION Tranchee`) -- Tableau 11 du fascicule 70-I p.127,
    /// reproduit depuis regles_conception.md §4.
    ///
    /// Largeur minimale ENTRE BLINDAGES, en fonction du diametre EXTERIEUR du fut et de la
    /// PROFONDEUR de tranchee. Plus le decret du 8/1/1965 art. 66 (F70 simpl. p.35) :
    /// blindage obligatoire si profondeur > 1,30 m ET largeur < 2/3 de la profondeur.
    /// </summary>
    internal static class TestsTranchee
    {
        internal static void Tout()
        {
            LeTableau();
            LesCasesVides();
            LeDecret();
            Verdicts();
            Textes();
            LesOuvrages();
            CeQuiNestPasFait();
            Bilans();
        }

        private static void LeTableau()
        {
            Banc.Groupe("TrancheeRules : le Tableau 11, ligne par ligne");

            // Les cinq tranches de Dext et les quatre colonnes de profondeur, telles que
            // la source les ecrit. Chaque valeur est une SURLARGEUR en mm.
            double[][] attendu =
            {
                //        < 1,30   1,3-2,5   2,5-4    >= 4
                new double[] { 500, 700, 1000, 1000 },  // Dext <= 225
                new double[] { 600, 700, 1000, 1200 },  // 225 < Dext <= 350
                new double[] { 800, 800, 1100, 1300 },  // 350 < Dext <= 600
                new double[] {  -1, 900, 1100, 1300 },  // 600 < Dext <= 1200 : case vide
                new double[] {  -1, 1000, 1100, 1400 }  // Dext > 1200       : case vide
            };
            double[] dext = { 200, 300, 500, 800, 1500 };
            double[] prof = { 1.00, 2.00, 3.00, 5.00 };

            for (int i = 0; i < dext.Length; i++)
            {
                for (int j = 0; j < prof.Length; j++)
                {
                    double s = TrancheeRules.SurlargeurMm(dext[i], prof[j], true);
                    if (attendu[i][j] < 0)
                    {
                        Banc.Verifie("case vide (" + dext[i] + " mm, " + prof[j] + " m)",
                                     double.IsNaN(s), true);
                    }
                    else
                    {
                        Banc.Verifie("Dext " + dext[i] + " a " + prof[j] + " m",
                                     s, attendu[i][j]);
                    }
                }
            }

            // La colonne « fond non blinde », qui ne depend PAS de la profondeur.
            double[] nonBlinde = { 500, 600, 800, 900, 1000 };
            for (int i = 0; i < dext.Length; i++)
            {
                Banc.Verifie("fond non blinde, Dext " + dext[i],
                             TrancheeRules.SurlargeurMm(dext[i], 1.0, false), nonBlinde[i]);
                Banc.Verifie("  et la profondeur n'y change rien",
                             TrancheeRules.SurlargeurMm(dext[i], 9.0, false), nonBlinde[i]);
            }

            Banc.Groupe("TrancheeRules : les bornes du tableau");

            // Les bornes de Dext sont celles de la source : <= 225, > 225 a 350,
            // > 350 a 600, > 600 a 1200, > 1200. Les bornes HAUTES sont incluses.
            Banc.Verifie("225 pile est dans la premiere ligne",
                         TrancheeRules.SurlargeurMm(225, 1.0, true), 500.0);
            Banc.Verifie("226 passe a la seconde",
                         TrancheeRules.SurlargeurMm(226, 1.0, true), 600.0);
            Banc.Verifie("350 pile est dans la seconde",
                         TrancheeRules.SurlargeurMm(350, 1.0, true), 600.0);
            Banc.Verifie("351 passe a la troisieme",
                         TrancheeRules.SurlargeurMm(351, 1.0, true), 800.0);
            Banc.Verifie("600 pile est dans la troisieme",
                         TrancheeRules.SurlargeurMm(600, 1.0, true), 800.0);
            Banc.Verifie("1200 pile est dans la quatrieme",
                         TrancheeRules.SurlargeurMm(1200, 2.0, true), 900.0);
            Banc.Verifie("1201 passe a la cinquieme",
                         TrancheeRules.SurlargeurMm(1201, 2.0, true), 1000.0);

            // Les bornes de profondeur : < 1,30 / 1,3 a < 2,5 / 2,5 a < 4 / >= 4. Les
            // bornes BASSES sont incluses.
            Banc.Verifie("1,29 m est dans la premiere colonne",
                         TrancheeRules.SurlargeurMm(200, 1.29, true), 500.0);
            Banc.Verifie("1,30 m pile passe a la seconde",
                         TrancheeRules.SurlargeurMm(200, 1.30, true), 700.0);
            Banc.Verifie("2,49 m est encore dans la seconde",
                         TrancheeRules.SurlargeurMm(200, 2.49, true), 700.0);
            Banc.Verifie("2,50 m pile passe a la troisieme",
                         TrancheeRules.SurlargeurMm(200, 2.50, true), 1000.0);
            Banc.Verifie("3,99 m est encore dans la troisieme",
                         TrancheeRules.SurlargeurMm(300, 3.99, true), 1000.0);
            Banc.Verifie("4,00 m pile passe a la quatrieme",
                         TrancheeRules.SurlargeurMm(300, 4.00, true), 1200.0);

            Banc.Groupe("TrancheeRules.LargeurM");

            // La largeur est le Dext PLUS la surlargeur, en metres.
            Banc.Verifie("200 mm en fond non blinde",
                         TrancheeRules.LargeurM(200, 1.0, false), 0.70);
            Banc.Verifie("200 mm blinde a 2 m", TrancheeRules.LargeurM(200, 2.0, true), 0.90);
            Banc.Verifie("500 mm blinde a 3 m", TrancheeRules.LargeurM(500, 3.0, true), 1.60);

            Banc.Verifie("Dext inconnu",
                         double.IsNaN(TrancheeRules.LargeurM(double.NaN, 2.0, true)), true);
            Banc.Verifie("Dext nul",
                         double.IsNaN(TrancheeRules.LargeurM(0, 2.0, true)), true);
            Banc.Verifie("profondeur inconnue en blinde",
                         double.IsNaN(TrancheeRules.LargeurM(200, double.NaN, true)), true);
            Banc.Verifie("mais la profondeur ne sert pas au fond non blinde",
                         TrancheeRules.LargeurM(200, double.NaN, false), 0.70);
        }

        private static void LesCasesVides()
        {
            Banc.Groupe("TrancheeRules : les deux cases vides ne sont pas remplies");

            // Un Dext de plus de 600 dans une tranchee de moins de 1,30 m n'est pas
            // couvert. Extrapoler la ligne du dessus serait inventer.
            Banc.Verifie("800 mm a 1,00 m : case vide",
                         double.IsNaN(TrancheeRules.SurlargeurMm(800, 1.00, true)), true);
            Banc.Verifie("1500 mm a 1,00 m : case vide",
                         double.IsNaN(TrancheeRules.SurlargeurMm(1500, 1.00, true)), true);

            // Et le fond non blinde, lui, a bien une valeur pour ces diametres : la case
            // vide ne vaut que pour la colonne de la premiere tranche de profondeur.
            Banc.Verifie("800 mm en fond non blinde : une valeur existe",
                         TrancheeRules.SurlargeurMm(800, 1.00, false), 900.0);

            // ET VOICI CE QUE LE BANC A REVELE. Les deux cases vides sont EXACTEMENT la
            // ou le decret n'exige pas de blindage : elles sont dans la colonne des
            // profondeurs < 1,30 m, et le decret ne mord qu'au-dela de 1,30 m. Une
            // tranchee peu profonde prend donc la colonne « fond non blinde », qui a bien
            // une valeur pour ces diametres -- et la case vide n'est jamais consultee.
            //
            // Autrement dit : le Tableau 11 est COMPLET pour tous les cas qui peuvent se
            // presenter, et son verdict HorsTableau est inatteignable par construction.
            // Il reste comme garde-fou : si la source changeait, il parlerait.
            double largeur;
            Banc.Verifie("une tranchee peu profonde prend le fond non blinde",
                         TrancheeRules.Juger(800, 1.00, true, out largeur),
                         VerdictTranchee.NonBlinde);
            Banc.Verifie("  et sa largeur est fondee", largeur, 1.70);

            // La preuve, par balayage : aucun couple (Dext, profondeur) ne tombe sur une
            // case vide a travers Juger.
            double[] dexts = { 100, 200, 225, 226, 300, 350, 351, 500, 600, 601, 800,
                               1200, 1201, 1500, 2000 };
            for (int i = 0; i < dexts.Length; i++)
            {
                for (double pr = 0.2; pr <= 6.0; pr += 0.1)
                {
                    double l;
                    VerdictTranchee v = TrancheeRules.Juger(dexts[i], pr, true, out l);
                    if (v == VerdictTranchee.HorsTableau)
                    {
                        Banc.Verifie("case vide atteinte a Dext " + dexts[i] + " et "
                                     + pr.ToString("0.0") + " m", false, true);
                    }
                }
            }
            Banc.Verifie("aucun couple n'atteint une case vide : le tableau est complet",
                         true, true);
        }

        private static void LeDecret()
        {
            Banc.Groupe("TrancheeRules.BlindageObligatoire");

            // LES DEUX CONDITIONS du decret du 8/1/1965 art. 66, pas l'une ou l'autre.
            Banc.Verifie("profond et etroit : obligatoire",
                         TrancheeRules.BlindageObligatoire(0.70, 2.00), true);

            // Profond mais LARGE : les deux tiers de 3 m font 2 m, et 2,20 les depasse.
            Banc.Verifie("profond mais large : pas obligatoire",
                         TrancheeRules.BlindageObligatoire(2.20, 3.00), false);

            // Etroit mais PEU PROFOND : sous 1,30 m, le decret ne s'applique pas.
            Banc.Verifie("etroit mais peu profond : pas obligatoire",
                         TrancheeRules.BlindageObligatoire(0.70, 1.20), false);
            Banc.Verifie("1,30 m pile : pas encore",
                         TrancheeRules.BlindageObligatoire(0.70, 1.30), false);
            Banc.Verifie("1,31 m : le seuil est franchi",
                         TrancheeRules.BlindageObligatoire(0.70, 1.31), true);

            // La borne des deux tiers, exactement.
            Banc.Verifie("largeur egale aux deux tiers : pas obligatoire",
                         TrancheeRules.BlindageObligatoire(2.0, 3.0), false);
            Banc.Verifie("juste en dessous : obligatoire",
                         TrancheeRules.BlindageObligatoire(1.99, 3.0), true);
            Banc.Verifie("la fraction est bien 2/3",
                         TrancheeRules.FractionBlindage, 2.0 / 3.0);
            Banc.Verifie("et le seuil de profondeur 1,30 m",
                         TrancheeRules.ProfondeurBlindageM, 1.30);

            Banc.Verifie("largeur inconnue",
                         TrancheeRules.BlindageObligatoire(double.NaN, 3.0), false);
            Banc.Verifie("profondeur inconnue",
                         TrancheeRules.BlindageObligatoire(0.70, double.NaN), false);
        }

        private static void Verdicts()
        {
            Banc.Groupe("TrancheeRules.Juger");

            double largeur;

            Banc.Verifie("en elevation",
                         TrancheeRules.Juger(200, 2.0, false, out largeur),
                         VerdictTranchee.SansObjet);
            Banc.Verifie("  et la largeur reste NaN", double.IsNaN(largeur), true);

            Banc.Verifie("Dext inconnu",
                         TrancheeRules.Juger(double.NaN, 2.0, true, out largeur),
                         VerdictTranchee.Indeterminee);
            Banc.Verifie("profondeur inconnue",
                         TrancheeRules.Juger(200, double.NaN, true, out largeur),
                         VerdictTranchee.Indeterminee);

            // Une tranchee peu profonde : le decret ne mord pas, c'est la largeur du fond
            // non blinde qui vaut.
            Banc.Verifie("200 mm a 1,00 m",
                         TrancheeRules.Juger(200, 1.00, true, out largeur),
                         VerdictTranchee.NonBlinde);
            Banc.Verifie("  largeur du fond non blinde", largeur, 0.70);

            // Une tranchee de 2 m avec un 200 : non blinde donnerait 0,70 m, soit moins
            // que les deux tiers de 2 m (1,33 m) -> BLINDAGE OBLIGATOIRE, et la largeur
            // retenue est alors celle de la tranche de profondeur : 200 + 700 = 0,90 m.
            Banc.Verifie("200 mm a 2,00 m : blindage obligatoire",
                         TrancheeRules.Juger(200, 2.00, true, out largeur),
                         VerdictTranchee.BlindageObligatoire);
            Banc.Verifie("  et la largeur passe a celle d'entre blindages", largeur, 0.90);

            // LE TEMOIN de l'absence de circularite : le test est fait sur la largeur NON
            // blindee, la plus faible, donc celle qui declenche la regle. Si on l'avait
            // fait sur la largeur blindee (0,90 m, toujours < 1,33 m ici), le resultat
            // serait le meme -- mais sur un cas large, l'ordre compte.
            Banc.Verifie("temoin : non blinde 0,70 m est sous les 2/3 de 2 m",
                         TrancheeRules.BlindageObligatoire(0.70, 2.00), true);

            // Une tranchee profonde avec un GROS diametre : 1200 a 4 m donne
            // 1200 + 1300 = 2,50 m, et les deux tiers de 4 m font 2,67 m -> encore
            // obligatoire. Le fond non blinde donnerait 2,10 m, lui aussi sous le seuil.
            Banc.Verifie("1200 mm a 4,00 m : blindage obligatoire",
                         TrancheeRules.Juger(1200, 4.00, true, out largeur),
                         VerdictTranchee.BlindageObligatoire);
            Banc.Verifie("  largeur entre blindages", largeur, 2.50);

            foreach (VerdictTranchee v in
                     (VerdictTranchee[])Enum.GetValues(typeof(VerdictTranchee)))
            {
                Banc.Verifie("le verdict " + v + " a un nom",
                             !string.IsNullOrEmpty(TrancheeRules.NomVerdict(v)), true);
            }
            Banc.Verifie("le cas non blinde n'a rien a expliquer",
                         TrancheeRules.Explication(VerdictTranchee.NonBlinde), null);

            // Le decret est cite, avec ses DEUX conditions.
            string d = TrancheeRules.Explication(VerdictTranchee.BlindageObligatoire);
            Banc.Verifie("le decret est cite", d.Contains("8/1/1965"), true);
            Banc.Verifie("et ses deux conditions sont dites",
                         d.Contains("DEUX TIERS") && d.Contains("Les deux"), true);

            // Le hors-tableau dit que la case est vide DANS LA SOURCE.
            string h = TrancheeRules.Explication(VerdictTranchee.HorsTableau);
            Banc.Verifie("la case vide est attribuee a la source",
                         h.Contains("vide dans la source"), true);
            Banc.Verifie("et l'extrapolation est ecartee", h.Contains("inventer"), true);
        }

        private static void Textes()
        {
            Banc.Groupe("TrancheeRules.Texte");

            // SEULES deux situations sont dessinees. Une largeur ordinaire est une
            // quantite de metre : elle va en console.
            Banc.Verifie("non blinde -> rien a dessiner",
                         TrancheeRules.Texte("R5", 0.70, 1.0, VerdictTranchee.NonBlinde,
                                              false), null);
            Banc.Verifie("en elevation -> rien",
                         TrancheeRules.Texte("R5", 0.70, 1.0, VerdictTranchee.SansObjet,
                                              false), null);
            Banc.Verifie("incalculable -> rien",
                         TrancheeRules.Texte("R5", double.NaN, 1.0,
                                              VerdictTranchee.Indeterminee, false), null);

            Banc.Verifie("blindage obligatoire",
                         TrancheeRules.Texte("R5", 0.90, 2.00,
                                              VerdictTranchee.BlindageObligatoire, false),
                         "R5 · BLINDAGE OBLIGATOIRE · tranchee 2.00 m x 0.90 m"
                         + " · decret du 8/1/1965 art. 66");
            Banc.Verifie("majorant",
                         TrancheeRules.Texte("R5", 0.90, 2.00,
                                              VerdictTranchee.BlindageObligatoire, true)
                             .Contains("0.90 m (majorant)"), true);
            Banc.Verifie("hors tableau",
                         TrancheeRules.Texte("R5", double.NaN, 1.00,
                                              VerdictTranchee.HorsTableau, false),
                         "R5 · largeur de tranchee hors Tableau 11 (F70-I p.127)");

            Banc.Groupe("TrancheeRules.Ligne");

            Banc.Verifie("le cas courant",
                         TrancheeRules.Ligne("R5", 0.70, 1.00, VerdictTranchee.NonBlinde,
                                              false),
                         "R5 · largeur 0.70 m pour 1.00 m de profondeur");
            Banc.Verifie("blindage obligatoire",
                         TrancheeRules.Ligne("R5", 0.90, 2.00,
                                              VerdictTranchee.BlindageObligatoire, false),
                         "R5 · largeur 0.90 m pour 2.00 m de profondeur"
                         + " · blindage obligatoire");
            Banc.Verifie("hors tableau",
                         TrancheeRules.Ligne("R5", double.NaN, 1.00,
                                              VerdictTranchee.HorsTableau, false),
                         "R5 · hors Tableau 11");
            Banc.Verifie("en elevation -> null",
                         TrancheeRules.Ligne("R5", 0.70, 1.0, VerdictTranchee.SansObjet,
                                              false), null);
            Banc.Verifie("sans repere",
                         TrancheeRules.Ligne("", 0.70, 1.00, VerdictTranchee.NonBlinde,
                                              false),
                         "largeur 0.70 m pour 1.00 m de profondeur");

            // Le plafond U+00FF du gabarit, sur les deux libelles dessines.
            foreach (VerdictTranchee v in
                     (VerdictTranchee[])Enum.GetValues(typeof(VerdictTranchee)))
            {
                foreach (bool maj in new bool[] { true, false })
                {
                    string x = TrancheeRules.Texte("R1", 0.90, 2.00, v, maj);
                    if (x == null) continue;
                    int maxi = 0;
                    foreach (char c in x) if (c > maxi) maxi = c;
                    Banc.Verifie("aucun caractere au-dela de U+00FF (" + v + ")",
                                 maxi <= 0xFF, true);
                }
            }
        }

        private static void LesOuvrages()
        {
            Banc.Groupe("TrancheeRules : la fouille d'un ouvrage");

            // F70 simplifie p.38 : dimension exterieure + 0,50 m de part et d'autre.
            Banc.Verifie("la surlargeur", TrancheeRules.SurlargeurOuvrageM, 0.50);
            Banc.Verifie("un regard 80x80", TrancheeRules.FouilleOuvrageM(80), 1.80);
            Banc.Verifie("un regard 120x120", TrancheeRules.FouilleOuvrageM(120), 2.20);
            Banc.Verifie("une grille 40x40", TrancheeRules.FouilleOuvrageM(40), 1.40);

            Banc.Verifie("dimension inconnue",
                         double.IsNaN(TrancheeRules.FouilleOuvrageM(double.NaN)), true);
            Banc.Verifie("dimension nulle",
                         double.IsNaN(TrancheeRules.FouilleOuvrageM(0)), true);

            // La dimension lue est INTERIEURE : la fouille calculee ignore donc l'epaisseur
            // des parois de l'ouvrage, que le referentiel ne donne pas. Un minorant, comme
            // la fouille du lit de pose -- et le libelle du releve porte « mini ».
            Banc.Verifie("temoin : c'est bien la cote gouvernante de RegardCoteRules",
                         TrancheeRules.FouilleOuvrageM(
                             RegardCoteRules.CoteGouvernanteCm(80, 120)), 1.80);

            Banc.Groupe("TrancheeRules : l'espace de travail en pose multiple");

            // F70-I p.128 : 0,40 m jusqu'a Dext 600, 0,50 m au-dela.
            Banc.Verifie("Dext 200", TrancheeRules.EspaceTravailM(200), 0.40);
            Banc.Verifie("Dext 600 pile", TrancheeRules.EspaceTravailM(600), 0.40);
            Banc.Verifie("Dext 601", TrancheeRules.EspaceTravailM(601), 0.50);
            Banc.Verifie("Dext 1200", TrancheeRules.EspaceTravailM(1200), 0.50);
        }

        private static void CeQuiNestPasFait()
        {
            Banc.Groupe("TrancheeRules : ce qui n'est PAS fait");

            // LE REPERE DE PRE-METRE n'est pas utilise, et c'est le referentiel lui-meme
            // qui s'en mefie : « a recaler imperativement sur le Tableau 11 ».
            string r = TrancheeRules.PourquoiPasLeRepere;
            Banc.Verifie("le repere est cite", r.Contains("0,30 a 0,60 m"), true);
            Banc.Verifie("et la mise en garde de la source avec lui",
                         r.Contains("A RECALER IMPERATIVEMENT"), true);
            Banc.Verifie("la conclusion est nette",
                         r.Contains("seul le Tableau 11 est utilise"), true);

            // LA POSE MULTIPLE n'est pas detectee, et la raison est precise : il faudrait
            // decider a partir de quelle distance deux canalisations partagent une
            // tranchee, et aucune source ne le dit.
            string h = TrancheeRules.HorsControle;
            Banc.Verifie("la pose multiple est nommee", h.Contains("POSE MULTIPLE"), true);
            Banc.Verifie("sa regle est citee quand meme",
                         h.Contains("L1/2 + Dext1 + D + Dext2 + L2/2"), true);
            Banc.Verifie("la raison est le seuil manquant",
                         h.Contains("aucune source ne le dit"), true);
            Banc.Verifie("et la portee du releve est dite",
                         h.Contains("UN tuyau"), true);
        }

        private static void Bilans()
        {
            Banc.Groupe("TrancheeRules.Bilan");

            Banc.Verifie("null", TrancheeRules.Bilan(null), null);
            Banc.Verifie("aucune canalisation", TrancheeRules.Bilan(new BilanTranchee()),
                         "Rien a relever : aucune canalisation du reseau.");
            Banc.Verifie("des canalisations, mais rien a dire",
                         TrancheeRules.Bilan(new BilanTranchee { Examinees = 2 }),
                         "Rien a signaler.");

            BilanTranchee b = new BilanTranchee { Relevees = 1, Examinees = 1 };
            Banc.Verifie("une seule largeur", TrancheeRules.Bilan(b), "1 largeur relevee");
            b.Relevees = 6;
            Banc.Verifie("le pluriel s'accorde", TrancheeRules.Bilan(b),
                         "6 largeurs relevees");

            b = new BilanTranchee
            { Posees = 2, Relevees = 6, Blindages = 2, HorsTableau = 1, Examinees = 8 };
            Banc.Verifie("plusieurs comptes", TrancheeRules.Bilan(b),
                         "2 signalees · 6 largeurs relevees · 2 blindages obligatoires"
                         + " · 1 hors tableau");

            Banc.Groupe("TrancheeRules : pourquoi rien de releve");

            Banc.Verifie("des releves -> rien a expliquer",
                         TrancheeRules.Explication(3, 5, 5), null);

            string a = TrancheeRules.Explication(0, 0, 0);
            string e = TrancheeRules.Explication(0, 4, 0);
            string f = TrancheeRules.Explication(0, 4, 4);
            Banc.Verifie("aucune canalisation du reseau",
                         a.Contains("raccordee a deux ouvrages"), true);
            Banc.Verifie("toutes en elevation", e.Contains("en elevation"), true);
            Banc.Verifie("aucune profondeur calculable", f.Contains("FILEAU"), true);
            Banc.Verifie("les trois diagnostics sont distincts",
                         a != e && e != f && a != f, true);
        }
    }
}
