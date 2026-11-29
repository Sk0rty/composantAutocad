using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules;
using AutoCADExtensions.Modules.Assainissement;
using AutoCADExtensions.Modules.Canalisations;

namespace ArodTests
{
    /// <summary>
    /// Le banc du SIPHON DE PARCOURS (`COTATION SIPhon`).
    ///
    /// Le refus est CIRCULAIRE : le S6.1 renvoie au DTU 60.11 P3 pour la garde d'eau, et
    /// l'extrait du DTU renvoie au S6. Restent le Tableau 3, la non-reduction au pied, et
    /// un tarif qui n'existe qu'en fonte. Le rapprochement geometrique, lui, est DELEGUE a
    /// TeVisiteRules : le banc verifie qu'il l'est, plutot que de le rejouer.
    /// </summary>
    internal static class TestsSiphonParcours
    {
        internal static void Tout()
        {
            Delegation();
            Tableau3();
            DebitPluvial();
            Etiquettes();
            DnContreDi();
            NonReduction();
            Prix();
            Plausibilite();
            Bilans();
            Textes();
            Plafond();
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Delegation()
        {
            Banc.Groupe("Siphon de parcours : la moitie EP, et ce qui est delegue");

            // La bibliotheque ne declare QU'UN bloc pour le siphon de parcours.
            Banc.Verifie("le bloc de la bibliotheque est le siphon te",
                         SiphonParcoursRules.BlocBibliotheque, BlocsPiecesNoms.SiphonTe);
            Banc.Verifie("et il est bien reconnu comme siphon de parcours",
                         TeVisiteRules.EstSiphonDeParcours(
                             SiphonParcoursRules.BlocBibliotheque), true);
            // Le bloc du gabarit que la bibliotheque ne reference pas est lu quand meme.
            Banc.Verifie("le sphParcours du gabarit est lu aussi",
                         TeVisiteRules.EstSiphonDeParcours(
                             BlocsPiecesNoms.SiphonParcours), true);
            Banc.Verifie("mais ce n'est pas celui de la bibliotheque",
                         SiphonParcoursRules.BlocBibliotheque
                         == BlocsPiecesNoms.SiphonParcours, false);

            // La piece attendue au pied d'une EP est bien le siphon, et le rapprochement
            // n'est pas reecrit : il vient de TeVisiteRules.
            Banc.Verifie("une descente EP appelle le siphon de parcours",
                         TeVisiteRules.Attendue(PipeType.EauxPluviales),
                         PieceDePied.SiphonDeParcours);

            Descente dauphin = new Descente
            {
                NomBloc = "C04DAU", X = 5.0, Y = 5.0,
                Nature = PipeType.EauxPluviales, NatureLue = true, OrigineNature = "bloc"
            };
            Piece siphon = new Piece
            {
                NomBloc = SiphonParcoursRules.BlocBibliotheque, Repere = "SPH4",
                X = 5.02, Y = 5.0, EstTe = true, EstSiphon = true
            };
            Appariement a = TeVisiteRules.Apparier(dauphin,
                new List<Piece> { siphon }, 0.5);
            Banc.Verifie("le siphon au pied du dauphin est trouve",
                         a.Verdict, VerdictPied.Trouvee);
            Banc.Verifie("sans siphon, l'absence est declaree",
                         TeVisiteRules.Apparier(dauphin, new List<Piece>(), 0.5).Verdict,
                         VerdictPied.Absente);
            // Un te NU au pied d'une EP : mauvaise famille, et non absence.
            Banc.Verifie("un te nu au pied d'une EP n'est pas le siphon prescrit",
                         TeVisiteRules.Apparier(dauphin, new List<Piece>
                         {
                             new Piece { NomBloc = BlocsPiecesNoms.TeVisite,
                                         X = 5.0, Y = 5.0, EstTe = true }
                         }, 0.5).Verdict,
                         VerdictPied.MauvaiseFamille);
            // Un siphon de SOL n'est pas un siphon de parcours.
            Banc.Verifie("le siphon de sol ne satisfait pas la descente EP",
                         TeVisiteRules.EstSiphonDeParcours(BlocsPiecesNoms.SiphonSol),
                         false);

            // Le devis est delegue, et le banc le prouve identique.
            Banc.Verifie("le devis du siphon est celui de la chaine de fourniture",
                         SiphonParcoursRules.PrixDevisEuro(197.153),
                         TeVisiteRules.PrixDevisEuro(197.153));
            Banc.Verifie("qui est celle du regard",
                         SiphonParcoursRules.PrixDevisEuro(197.153),
                         RegardBranchementRules.PrixDevisEuro(197.153));
        }

        private static void Tableau3()
        {
            Banc.Groupe("Siphon de parcours : le Tableau 3 du DTU 60.11 P3");

            Banc.Verifie("le tableau a vingt-quatre lignes",
                         SiphonParcoursRules.DiTableau3Mm.Count, 24);
            Banc.Verifie("le taux de remplissage est 0,20",
                         SiphonParcoursRules.RemplissageTableau3, 0.20);

            // Les quatre coins et quelques lignes intermediaires, recopiees telles quelles.
            Banc.Verifie("di 60 -> 1,2 l/s",
                         SiphonParcoursRules.DebitAdmissibleLs(60.0), 1.2);
            Banc.Verifie("di 100 -> 4,6 l/s",
                         SiphonParcoursRules.DebitAdmissibleLs(100.0), 4.6);
            Banc.Verifie("di 110 -> 6,0 l/s",
                         SiphonParcoursRules.DebitAdmissibleLs(110.0), 6.0);
            Banc.Verifie("di 160 -> 16,3 l/s",
                         SiphonParcoursRules.DebitAdmissibleLs(160.0), 16.3);
            Banc.Verifie("di 200 -> 29,5 l/s",
                         SiphonParcoursRules.DebitAdmissibleLs(200.0), 29.5);
            Banc.Verifie("di 300 -> 87,1 l/s",
                         SiphonParcoursRules.DebitAdmissibleLs(300.0), 87.1);

            // Le tableau est monotone croissant : balayage complet.
            double precedent = 0.0;
            bool croissant = true;
            foreach (double di in SiphonParcoursRules.DiTableau3Mm)
            {
                double q = SiphonParcoursRules.DebitAdmissibleLs(di);
                if (double.IsNaN(q)) { croissant = false; break; }
                if (q <= precedent) croissant = false;
                precedent = q;
            }
            Banc.Verifie("les vingt-quatre debits sont strictement croissants",
                         croissant, true);

            // Rien n'est interpole : un di hors tableau rend NaN.
            Banc.Verifie("di 105 n'est pas au tableau -> NaN",
                         double.IsNaN(SiphonParcoursRules.DebitAdmissibleLs(105.0)),
                         true);
            Banc.Verifie("di 210 non plus",
                         double.IsNaN(SiphonParcoursRules.DebitAdmissibleLs(210.0)),
                         true);
            Banc.Verifie("di 350 est au-dela du tableau",
                         double.IsNaN(SiphonParcoursRules.DebitAdmissibleLs(350.0)),
                         true);
            Banc.Verifie("di 50 est en-dessous",
                         double.IsNaN(SiphonParcoursRules.DebitAdmissibleLs(50.0)),
                         true);
            Banc.Verifie("un di NaN ne plante pas",
                         double.IsNaN(SiphonParcoursRules.DebitAdmissibleLs(
                             double.NaN)), true);

            // Le choix du di a partir d'un debit : le plus PETIT qui suffit.
            Banc.Verifie("1,0 l/s tient dans le di 60",
                         SiphonParcoursRules.DiRequisMm(1.0), 60.0);
            Banc.Verifie("1,2 l/s tient PILE dans le di 60",
                         SiphonParcoursRules.DiRequisMm(1.2), 60.0);
            Banc.Verifie("1,3 l/s demande le di 65",
                         SiphonParcoursRules.DiRequisMm(1.3), 65.0);
            Banc.Verifie("5 l/s demande le di 110",
                         SiphonParcoursRules.DiRequisMm(5.0), 110.0);
            Banc.Verifie("87,1 l/s tient pile dans le di 300",
                         SiphonParcoursRules.DiRequisMm(87.1), 300.0);
            // Au-dela du tableau : un refus, pas une extrapolation.
            Banc.Verifie("100 l/s depasse le tableau -> NaN, pas d'extrapolation",
                         double.IsNaN(SiphonParcoursRules.DiRequisMm(100.0)), true);
            Banc.Verifie("un debit nul tient dans le plus petit di",
                         SiphonParcoursRules.DiRequisMm(0.0), 60.0);
            Banc.Verifie("un debit negatif rend NaN",
                         double.IsNaN(SiphonParcoursRules.DiRequisMm(-1.0)), true);
            Banc.Verifie("un debit NaN rend NaN",
                         double.IsNaN(SiphonParcoursRules.DiRequisMm(double.NaN)), true);

            // Aller-retour : chaque di du tableau est le di requis de son propre debit.
            bool allerRetour = true;
            foreach (double di in SiphonParcoursRules.DiTableau3Mm)
            {
                double q = SiphonParcoursRules.DebitAdmissibleLs(di);
                if (SiphonParcoursRules.DiRequisMm(q) != di) allerRetour = false;
            }
            Banc.Verifie("l'aller-retour debit/diametre est exact sur les 24 lignes",
                         allerRetour, true);
        }

        private static void DebitPluvial()
        {
            Banc.Groupe("Siphon de parcours : le debit pluvial de metropole");

            Banc.Verifie("l'intensite de metropole est 0,05 l/m2/s",
                         SiphonParcoursRules.IntensiteMetropoleLsM2, 0.05);
            Banc.Verifie("100 m2 de toiture donnent 5 l/s",
                         SiphonParcoursRules.DebitPluvialLs(100.0), 5.0);
            Banc.Verifie("et 5 l/s demandent le di 110",
                         SiphonParcoursRules.DiRequisMm(
                             SiphonParcoursRules.DebitPluvialLs(100.0)), 110.0);
            Banc.Verifie("une surface nulle donne un debit nul",
                         SiphonParcoursRules.DebitPluvialLs(0.0), 0.0);
            Banc.Verifie("une surface negative rend NaN",
                         double.IsNaN(SiphonParcoursRules.DebitPluvialLs(-10.0)), true);
            Banc.Verifie("une surface NaN rend NaN",
                         double.IsNaN(SiphonParcoursRules.DebitPluvialLs(double.NaN)),
                         true);
            // Une toiture qui depasse le tableau : dit, pas extrapole.
            Banc.Verifie("2000 m2 depassent le Tableau 3",
                         double.IsNaN(SiphonParcoursRules.DiRequisMm(
                             SiphonParcoursRules.DebitPluvialLs(2000.0))), true);
        }

        private static void Etiquettes()
        {
            Banc.Groupe("Siphon de parcours : lire l'etiquette d'une colonne");

            string code; double d;
            // La reciproque de ColonneRules.Etiquette, verifiee sur sa propre sortie.
            string etq = ColonneRules.Etiquette("F", 100.0, "EP");
            Banc.Verifie("l'etiquette que la maison ecrit est relue",
                         SiphonParcoursRules.MateriauEtDiametre(etq, out code, out d),
                         true);
            Banc.Verifie("le code materiau est rendu", code, "F");
            Banc.Verifie("et le diametre", d, 100.0);

            // Aller-retour sur plusieurs codes et diametres.
            bool allerRetour = true;
            foreach (string c in new[] { "F", "PVC", "PP", "Cu", "Zn" })
            {
                foreach (double dd in new double[] { 75, 100, 110, 125, 160, 200 })
                {
                    string e = ColonneRules.Etiquette(c, dd, "EU");
                    string c2; double d2;
                    if (!SiphonParcoursRules.MateriauEtDiametre(e, out c2, out d2)
                        || c2 != c || d2 != dd) allerRetour = false;
                }
            }
            Banc.Verifie("l'aller-retour tient sur 5 codes x 6 diametres",
                         allerRetour, true);

            // Sans prefixe d'effluent, l'etiquette se lit quand meme.
            Banc.Verifie("sans prefixe d'effluent, la lecture tient",
                         SiphonParcoursRules.MateriauEtDiametre(
                             ColonneRules.Etiquette("F", 125.0, ""), out code, out d)
                         && code == "F" && d == 125.0, true);
            // Un diametre decimal, que ColonneRules sait ecrire.
            Banc.Verifie("un diametre au dixieme est relu",
                         SiphonParcoursRules.MateriauEtDiametre(
                             ColonneRules.Etiquette("Cu", 42.4, ""), out code, out d)
                         && Math.Abs(d - 42.4) < 1e-9, true);

            // Les refus : rien n'est devine, et jamais un zero.
            Banc.Verifie("pas de Ø -> rien n'est lu",
                         SiphonParcoursRules.MateriauEtDiametre("EU", out code, out d),
                         false);
            Banc.Verifie("et le diametre reste NaN, pas zero",
                         double.IsNaN(d), true);
            Banc.Verifie("un Ø sans nombre -> rien",
                         SiphonParcoursRules.MateriauEtDiametre(
                             "F" + ColonneRules.Diam, out code, out d), false);
            Banc.Verifie("un Ø0 -> rien : un zero n'est pas une mesure",
                         SiphonParcoursRules.MateriauEtDiametre(
                             "F" + ColonneRules.Diam + "0", out code, out d), false);
            Banc.Verifie("un texte vide -> rien",
                         SiphonParcoursRules.MateriauEtDiametre("", out code, out d),
                         false);
            Banc.Verifie("un texte null -> rien",
                         SiphonParcoursRules.MateriauEtDiametre(null, out code, out d),
                         false);
            // Un Ø sans code materiau : le diametre est lu, le code est null.
            Banc.Verifie("un Ø sans code : le diametre est lu",
                         SiphonParcoursRules.MateriauEtDiametre(
                             ColonneRules.Diam + "110", out code, out d)
                         && d == 110.0, true);
            Banc.Verifie("et le code rendu null plutot que vide", code, null);
        }

        private static void DnContreDi()
        {
            Banc.Groupe("Siphon de parcours : DN interieur ou exterieur");

            string pourquoi;
            // Les series en DN INTERIEUR : comparables au Tableau 3.
            Banc.Verifie("la fonte de batiment est comparable",
                         SiphonParcoursRules.DiComparable("F", false, out pourquoi), true);
            Banc.Verifie("et rien n'est a expliquer", pourquoi, null);
            Banc.Verifie("la fonte ductile aussi",
                         SiphonParcoursRules.DiComparable("FD", true, out pourquoi), true);
            Banc.Verifie("le gres aussi",
                         SiphonParcoursRules.DiComparable("G", true, out pourquoi), true);
            Banc.Verifie("le beton aussi",
                         SiphonParcoursRules.DiComparable("B", true, out pourquoi), true);

            // Les series en DN/OD : NON comparables, et la raison est dite.
            Banc.Verifie("le PVC enterre n'est PAS comparable",
                         SiphonParcoursRules.DiComparable("PVC", true, out pourquoi),
                         false);
            Banc.Verifie("et la raison nomme le diametre exterieur",
                         pourquoi.Contains("EXTERIEUR"), true);
            Banc.Verifie("et dit que l'epaisseur de paroi manque",
                         pourquoi.Contains("epaisseur de paroi"), true);
            Banc.Verifie("le PVC en elevation non plus",
                         SiphonParcoursRules.DiComparable("PVC", false, out pourquoi),
                         false);
            Banc.Verifie("le PP enterre non plus",
                         SiphonParcoursRules.DiComparable("PP", true, out pourquoi),
                         false);

            // Pas de serie du tout : dit autrement.
            Banc.Verifie("le PP en elevation n'a aucune serie",
                         SiphonParcoursRules.DiComparable("PP", false, out pourquoi),
                         false);
            Banc.Verifie("et la raison le dit",
                         pourquoi.Contains("aucune serie"), true);
            Banc.Verifie("le cuivre non plus",
                         SiphonParcoursRules.DiComparable("Cu", false, out pourquoi),
                         false);
            Banc.Verifie("un code vide non plus",
                         SiphonParcoursRules.DiComparable("", false, out pourquoi),
                         false);
            Banc.Verifie("un code null non plus",
                         SiphonParcoursRules.DiComparable(null, false, out pourquoi),
                         false);
            // Le type est bien LU chez DiametresRules, pas redeclare ici.
            Banc.Verifie("le type vient de DiametresRules",
                         DiametresRules.Serie("F", false).TypeDN,
                         DiametresRules.DnInterieur);
        }

        private static void NonReduction()
        {
            Banc.Groupe("Siphon de parcours : la non-reduction au pied");

            Banc.Verifie("meme diametre -> conforme",
                         SiphonParcoursRules.Juger(110.0, 110.0), VerdictFil.Conforme);
            Banc.Verifie("l'aval plus gros -> conforme",
                         SiphonParcoursRules.Juger(110.0, 160.0), VerdictFil.Conforme);
            Banc.Verifie("l'aval plus petit -> REDUCTION",
                         SiphonParcoursRules.Juger(110.0, 100.0), VerdictFil.Reduction);
            // Un diametre manquant n'est jamais une reduction.
            Banc.Verifie("un amont NaN -> non controlable",
                         SiphonParcoursRules.Juger(double.NaN, 100.0),
                         VerdictFil.NonControlable);
            Banc.Verifie("un aval NaN -> non controlable",
                         SiphonParcoursRules.Juger(110.0, double.NaN),
                         VerdictFil.NonControlable);
            Banc.Verifie("un zero -> non controlable",
                         SiphonParcoursRules.Juger(110.0, 0.0),
                         VerdictFil.NonControlable);
            Banc.Verifie("un negatif -> non controlable",
                         SiphonParcoursRules.Juger(-110.0, 100.0),
                         VerdictFil.NonControlable);

            foreach (VerdictFil v in Enum.GetValues(typeof(VerdictFil)))
            {
                Banc.Verifie("le verdict " + v + " a un nom",
                             SiphonParcoursRules.NomVerdict(v) != null, true);
            }

            string l = SiphonParcoursRules.LibelleReduction("R3", 110.0, 100.0);
            Banc.Verifie("le libelle porte le repere", l.Contains("R3"), true);
            Banc.Verifie("l'amont", l.Contains("110"), true);
            Banc.Verifie("l'aval", l.Contains("100"), true);
            Banc.Verifie("et l'ecart calcule", l.Contains("10 mm"), true);
            Banc.Verifie("sans repere, le libelle tient quand meme",
                         SiphonParcoursRules.LibelleReduction(null, 110.0, 100.0)
                             .Contains("?"), true);
            Banc.Verifie("aucun libelle hors reduction",
                         SiphonParcoursRules.LibelleReduction("R3", 110.0, 160.0), null);
        }

        private static void Prix()
        {
            Banc.Groupe("Siphon de parcours : le tarif, et ses vides");

            Banc.Verifie("quatre familles portent une colonne siphon",
                         SiphonParcoursRules.FamillesAvecSiphon.Count, 4);

            Banc.Verifie("un siphon SMU 100 vaut 197,153 EUR",
                         SiphonParcoursRules.PrixSiphonEuro("SMU (fonte)", 100.0),
                         197.153);
            Banc.Verifie("un SMU 200 vaut 869,242 EUR",
                         SiphonParcoursRules.PrixSiphonEuro("SMU (fonte)", 200.0),
                         869.242);
            Banc.Verifie("un SMU+ 200 vaut 1303,94 EUR",
                         SiphonParcoursRules.PrixSiphonEuro("SMU+ (fonte)", 200.0),
                         1303.94);
            Banc.Verifie("un SME 75 vaut 202,268 EUR",
                         SiphonParcoursRules.PrixSiphonEuro("SME (fonte)", 75.0),
                         202.268);
            Banc.Verifie("un SME 125 vaut 414,293 EUR",
                         SiphonParcoursRules.PrixSiphonEuro("SME (fonte)", 125.0),
                         414.293);

            // Les cellules vides : NaN, jamais interpolees.
            Banc.Verifie("le SMU 250 est vide",
                         double.IsNaN(SiphonParcoursRules.PrixSiphonEuro(
                             "SMU (fonte)", 250.0)), true);
            Banc.Verifie("le SMU 300 aussi",
                         double.IsNaN(SiphonParcoursRules.PrixSiphonEuro(
                             "SMU (fonte)", 300.0)), true);
            Banc.Verifie("le SMU+ 250 aussi",
                         double.IsNaN(SiphonParcoursRules.PrixSiphonEuro(
                             "SMU+ (fonte)", 250.0)), true);
            Banc.Verifie("le SME 150 aussi",
                         double.IsNaN(SiphonParcoursRules.PrixSiphonEuro(
                             "SME (fonte)", 150.0)), true);
            // La colonne POLO existe mais toutes ses cellules sont vides.
            bool poloVide = true;
            foreach (double d in new double[] { 110, 125, 160, 200 })
            {
                if (!double.IsNaN(SiphonParcoursRules.PrixSiphonEuro(
                        "POLO / KAL XS", d))) poloVide = false;
            }
            Banc.Verifie("la colonne POLO est vide en entier", poloVide, true);
            // Le PVC CR8 et le PP CR10 n'ont AUCUNE colonne de siphon.
            Banc.Verifie("le PVC CR8 n'a pas de siphon tarife",
                         double.IsNaN(SiphonParcoursRules.PrixSiphonEuro(
                             "PVC CR8", 110.0)), true);
            Banc.Verifie("le PP CR10 non plus",
                         double.IsNaN(SiphonParcoursRules.PrixSiphonEuro(
                             "PP CR10", 110.0)), true);
            Banc.Verifie("et ils ne sont pas dans la liste des familles a siphon",
                         SiphonParcoursRules.FamillesAvecSiphon.Contains("PVC CR8"),
                         false);
            Banc.Verifie("rien n'est interpole entre 100 et 125",
                         double.IsNaN(SiphonParcoursRules.PrixSiphonEuro(
                             "SMU (fonte)", 110.0)), true);
            Banc.Verifie("une famille inconnue rend NaN",
                         double.IsNaN(SiphonParcoursRules.PrixSiphonEuro(
                             "Fonte", 100.0)), true);
            Banc.Verifie("une famille nulle ne plante pas",
                         double.IsNaN(SiphonParcoursRules.PrixSiphonEuro(null, 100.0)),
                         true);
            Banc.Verifie("la casse est ignoree",
                         SiphonParcoursRules.PrixSiphonEuro("smu+ (FONTE)", 100.0),
                         316.261);

            // 197,153 x 1,53125 = 301,89... -> ROUNDUP a la dizaine = 310.
            Banc.Verifie("le devis d'un siphon SMU 100 est 310 EUR",
                         SiphonParcoursRules.PrixDevisEuro(
                             SiphonParcoursRules.PrixSiphonEuro("SMU (fonte)", 100.0)),
                         310.0);
            Banc.Verifie("un prix absent reste absent au devis",
                         double.IsNaN(SiphonParcoursRules.PrixDevisEuro(
                             SiphonParcoursRules.PrixSiphonEuro("PVC CR8", 110.0))),
                         true);

            // Les trois siphons du bloc fourniture : aucun n'est de parcours.
            Banc.Verifie("trois siphons sont tarifes au bloc fourniture",
                         SiphonParcoursRules.SiphonsDuBlocFourniture.Count, 3);
            int parcours = 0;
            foreach (string ligne in SiphonParcoursRules.SiphonsDuBlocFourniture)
            {
                if (ligne.IndexOf("parcours", StringComparison.OrdinalIgnoreCase) >= 0)
                    parcours++;
            }
            Banc.Verifie("et aucun ne nomme le parcours", parcours, 0);
        }

        private static void Plausibilite()
        {
            Banc.Groupe("Siphon de parcours : « aucune inversion » sur les trois colonnes");

            Dictionary<string, double[]> grille = new Dictionary<string, double[]>
            {
                { "SMU (fonte)",  new double[] { 100, 125, 150, 200, 250, 300 } },
                { "SMU+ (fonte)", new double[] { 100, 125, 150, 200, 250, 300 } },
                { "SME (fonte)",  new double[] { 75, 100, 125, 150 } },
            };
            foreach (KeyValuePair<string, double[]> kv in grille)
            {
                double precedent = double.NaN;
                bool croissant = true;
                int tarifes = 0;
                foreach (double d in kv.Value)
                {
                    double prix = SiphonParcoursRules.PrixSiphonEuro(kv.Key, d);
                    if (double.IsNaN(prix)) continue;
                    tarifes++;
                    if (!double.IsNaN(precedent) && prix < precedent) croissant = false;
                    precedent = prix;
                }
                Banc.Verifie("« " + kv.Key + " » : aucune inversion", croissant, true);
                Banc.Verifie("et au moins trois diametres tarifes", tarifes >= 3, true);
            }

            // L'ordre des FAMILLES change avec le diametre : dit, pas conclu.
            double smu100 = SiphonParcoursRules.PrixSiphonEuro("SMU (fonte)", 100.0);
            double smup100 = SiphonParcoursRules.PrixSiphonEuro("SMU+ (fonte)", 100.0);
            double sme100 = SiphonParcoursRules.PrixSiphonEuro("SME (fonte)", 100.0);
            Banc.Verifie("en 100, SMU < SMU+ < SME",
                         smu100 < smup100 && smup100 < sme100, true);
            double smu125 = SiphonParcoursRules.PrixSiphonEuro("SMU (fonte)", 125.0);
            double smup125 = SiphonParcoursRules.PrixSiphonEuro("SMU+ (fonte)", 125.0);
            double sme125 = SiphonParcoursRules.PrixSiphonEuro("SME (fonte)", 125.0);
            Banc.Verifie("mais en 125, SMU < SME < SMU+ : l'ordre a change",
                         smu125 < sme125 && sme125 < smup125, true);
        }

        private static void Bilans()
        {
            Banc.Groupe("Siphon de parcours : le bilan");

            BilanSiphon b = new BilanSiphon();
            b.DescentesEp.Add(new Descente { NomBloc = "C04DAU" });
            b.DescentesEp.Add(new Descente { NomBloc = "C03Colonne" });
            b.Siphons.Add(new Piece
            {
                NomBloc = BlocsPiecesNoms.SiphonTe, EstTe = true, EstSiphon = true
            });
            b.DescentesSansNature = 1;
            b.Reductions.Add(SiphonParcoursRules.LibelleReduction("R3", 110.0, 100.0));

            string s = SiphonParcoursRules.Bilan(b);
            Banc.Verifie("les descentes EP sont comptees",
                         s.Contains("2 descente(s) EP"), true);
            Banc.Verifie("les siphons aussi", s.Contains("1 siphon(s)"), true);
            Banc.Verifie("celles sans nature sont dites",
                         s.Contains("1 descente(s) sans nature"), true);
            Banc.Verifie("et les reductions", s.Contains("1 reduction(s)"), true);

            BilanSiphon vide = new BilanSiphon();
            string sv = SiphonParcoursRules.Bilan(vide);
            Banc.Verifie("un bilan vide se dit quand meme",
                         sv.Contains("0 descente(s) EP"), true);
            Banc.Verifie("sans parler de nature manquante",
                         sv.Contains("sans nature"), false);
            Banc.Verifie("ni de reduction", sv.Contains("reduction"), false);
            Banc.Verifie("la tolerance est NaN par defaut",
                         double.IsNaN(vide.ToleranceM), true);
            Banc.Verifie("un bilan nul ne plante pas",
                         SiphonParcoursRules.Bilan(null), null);
        }

        private static void Textes()
        {
            Banc.Groupe("Siphon de parcours : ce qui est dit, et ses sources");

            string c = SiphonParcoursRules.LaCircularite;
            Banc.Verifie("la circularite est annoncee",
                         c.Contains("REFERENCE EST CIRCULAIRE"), true);
            Banc.Verifie("le renvoi du S6.1 est cite",
                         c.Contains("DTU 60.11 P3"), true);
            Banc.Verifie("le renvoi inverse du DTU aussi",
                         c.Contains("NE COUVRE QUE LE DIMENSIONNEMENT"), true);
            Banc.Verifie("et la conclusion : nulle part",
                         c.Contains("n'est dans aucun des deux"), true);
            Banc.Verifie("la liste « ne pas combler » est nommee",
                         c.Contains("ne pas combler en inventant"), true);

            string d = SiphonParcoursRules.CeQueLeDtuCouvre;
            Banc.Verifie("le Tableau 3 est nomme", d.Contains("TABLEAU 3"), true);
            Banc.Verifie("avec sa plage", d.Contains("60 a 300 mm"), true);
            Banc.Verifie("la non-reduction est citee",
                         d.Contains("NE DIMINUE JAMAIS"), true);
            Banc.Verifie("la regle du collecteur aussi",
                         d.Contains("AU MINIMUM celui de la descente"), true);
            Banc.Verifie("et le siphon est place sur ce joint",
                         d.Contains("avant raccordement"), true);

            string u = SiphonParcoursRules.UnSeulBlocALaBibliotheque;
            Banc.Verifie("la correction s'annonce",
                         u.Contains("CORRECTION D'UN CADRAGE"), true);
            Banc.Verifie("elle nomme le passage corrige",
                         u.Contains("COTATION TE"), true);
            Banc.Verifie("l'entree de la bibliotheque est citee",
                         u.Contains("QU'UN SEUL bloc"), true);
            Banc.Verifie("avec sa note de prescription",
                         u.Contains("siphon disconnecteur en pied de descente EP"), true);
            Banc.Verifie("et le partage est net : constat juste, conclusion trop severe",
                         u.Contains("conclusion etait trop"), true);

            string r = SiphonParcoursRules.PasDeRepereALaBibliotheque;
            Banc.Verifie("la divergence de repere est dite",
                         r.Contains("DIVERGENCE DE REPERE"), true);
            Banc.Verifie("le SPH du siphon de sol est cite",
                         r.Contains("SIPHON DE SOL"), true);
            Banc.Verifie("l'absence de repere du parcours aussi",
                         r.Contains("AUCUN REPERE"), true);
            Banc.Verifie("SiphonConfig est nomme", r.Contains("SiphonConfig"), true);
            Banc.Verifie("et rien n'est corrige en passant",
                         r.Contains("sort de ce qui etait demande"), true);

            string q = SiphonParcoursRules.AucuneQuestionCanonique;
            Banc.Verifie("l'absence de question est dite",
                         q.Contains("AUCUNE QUESTION CANONIQUE"), true);
            Banc.Verifie("Q035 est rappelee pour le contraste",
                         q.Contains("Q035"), true);
            Banc.Verifie("Q036 est ecartee avec sa raison",
                         q.Contains("anti-reflux"), true);
            Banc.Verifie("le constat-type est nomme",
                         q.Contains("ABSENCE DE SIPHON"), true);
            Banc.Verifie("avec ses cinq articles",
                         q.Contains("VGP art. 36"), true);

            string p = SiphonParcoursRules.LePosteNeChiffrePasLeSiphon;
            Banc.Verifie("le poste est nomme",
                         p.Contains("CoutConfPluviale"), true);
            Banc.Verifie("son declencheur est cite mot pour mot",
                         p.Contains("EN PIED DE COLONNE"), true);
            Banc.Verifie("ses quatre lignes sont dites",
                         p.Contains("carottage du mur"), true);
            Banc.Verifie("et le manque est dit en capitales",
                         p.Contains("PAS DE SIPHON"), true);
            Banc.Verifie("le forfait observe est donne",
                         p.Contains("2 890"), true);

            string t = SiphonParcoursRules.LeTarifEtSesVides;
            Banc.Verifie("le tarif est dit n'exister qu'en fonte",
                         t.Contains("SEULEMENT EN FONTE"), true);
            Banc.Verifie("la colonne POLO vide est dite",
                         t.Contains("TOUTES LES CELLULES SONT VIDES"), true);
            Banc.Verifie("l'absence de colonne en PVC et PP aussi",
                         t.Contains("AUCUNE colonne de siphon"), true);
            Banc.Verifie("la regle de la maison est verifiee",
                         t.Contains("VERIFIEE"), true);
            Banc.Verifie("et le changement d'ordre est note sans conclure",
                         t.Contains("ORDRE DES FAMILLES"), true);

            string tr = SiphonParcoursRules.TroisSiphonsMaisPasCeluiLa;
            Banc.Verifie("les trois siphons du bloc fourniture sont dits",
                         tr.Contains("TROIS SIPHONS"), true);
            Banc.Verifie("avec leurs prix", tr.Contains("245,45"), true);
            Banc.Verifie("et la raison de les ecarter",
                         tr.Contains("panier"), true);
            Banc.Verifie("aucune ligne ne nomme le parcours",
                         tr.Contains("ne nomme le"), true);

            string dn = SiphonParcoursRules.DnOuDi;
            Banc.Verifie("le Tableau 3 est dit en diametre interieur",
                         dn.Contains("DIAMETRE INTERIEUR"), true);
            Banc.Verifie("DiametresRules est nomme comme source",
                         dn.Contains("DiametresRules"), true);
            Banc.Verifie("les series interieures sont listees",
                         dn.Contains("NF EN 877"), true);
            Banc.Verifie("les series exterieures aussi",
                         dn.Contains("NF EN 1401-1"), true);
            Banc.Verifie("le PP en elevation sans serie est dit",
                         dn.Contains("PP EN ELEVATION"), true);
            Banc.Verifie("et le principe est pose",
                         dn.Contains("Un chiffre faux serait pire"), true);

            string h = SiphonParcoursRules.HorsControle;
            Banc.Verifie("le hors controle est numerote jusqu'a six",
                         h.Contains("(6)"), true);
            Banc.Verifie("le caractere disconnecteur y est",
                         h.Contains("DISCONNECTEUR"), true);
            Banc.Verifie("le facteur DOM aussi", h.Contains("0,075"), true);
            Banc.Verifie("la section non circulaire aussi",
                         h.Contains("2ab/(a+b)"), true);

            string a = SiphonParcoursRules.PourquoiAucunDessin;
            Banc.Verifie("seizieme passage sans dessin",
                         a.Contains("seizieme"), true);
            Banc.Verifie("et il ne reecrit rien non plus",
                         a.Contains("ne REECRIT"), true);
            Banc.Verifie("le passage dont il est la moitie est nomme",
                         a.Contains("COTATION TE"), true);
        }

        private static void Plafond()
        {
            Banc.Groupe("Siphon de parcours : le plafond U+00FF");

            List<string> textes = new List<string>
            {
                SiphonParcoursRules.LaCircularite,
                SiphonParcoursRules.CeQueLeDtuCouvre,
                SiphonParcoursRules.UnSeulBlocALaBibliotheque,
                SiphonParcoursRules.PasDeRepereALaBibliotheque,
                SiphonParcoursRules.AucuneQuestionCanonique,
                SiphonParcoursRules.LePosteNeChiffrePasLeSiphon,
                SiphonParcoursRules.LeTarifEtSesVides,
                SiphonParcoursRules.TroisSiphonsMaisPasCeluiLa,
                SiphonParcoursRules.DnOuDi,
                SiphonParcoursRules.HorsControle,
                SiphonParcoursRules.PourquoiAucunDessin,
                SiphonParcoursRules.Bilan(new BilanSiphon()),
                SiphonParcoursRules.LibelleReduction("R3", 110.0, 100.0),
            };
            foreach (VerdictFil v in Enum.GetValues(typeof(VerdictFil)))
                textes.Add(SiphonParcoursRules.NomVerdict(v));
            foreach (string f in SiphonParcoursRules.FamillesAvecSiphon) textes.Add(f);
            foreach (string f in SiphonParcoursRules.SiphonsDuBlocFourniture)
                textes.Add(f);
            string pourquoi;
            SiphonParcoursRules.DiComparable("PVC", true, out pourquoi);
            textes.Add(pourquoi);
            SiphonParcoursRules.DiComparable("Cu", true, out pourquoi);
            textes.Add(pourquoi);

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
