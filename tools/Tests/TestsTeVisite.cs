using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules;
using AutoCADExtensions.Modules.Assainissement;
using AutoCADExtensions.Modules.Canalisations;

namespace ArodTests
{
    /// <summary>
    /// Le banc du TE DE VISITE (`COTATION TE`).
    ///
    /// Le refus vient de la source : regles_conception.md range la forme et la garde d'eau
    /// du te dans « ne pas combler en inventant ». Restent la dichotomie EU/EP des deux
    /// pieces prescrites, la presence au pied de chaque descente, les deux registres
    /// d'etancheite, et un tarif a six familles dont trois fontes pour un seul code de
    /// plan.
    /// </summary>
    internal static class TestsTeVisite
    {
        internal static void Tout()
        {
            Reconnaissance();
            Dichotomie();
            Natures();
            Distances();
            Appariements();
            Verdicts();
            Prix();
            Plausibilite();
            Bilans();
            Textes();
            Plafond();
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Reconnaissance()
        {
            Banc.Groupe("Te de visite : reconnaissance des blocs");

            // Les noms viennent des Config : aucune chaine n'est retapee dans les regles,
            // et le banc le verifie en passant par les constantes.
            Banc.Verifie("le te de visite est reconnu",
                         TeVisiteRules.EstTe(BlocsPiecesNoms.TeVisite), true);
            Banc.Verifie("le te pied de chute l'est",
                         TeVisiteRules.EstTe(BlocsPiecesNoms.TePiedDeChute), true);
            // Le siphon te compte comme les DEUX : la legende le nomme « siphon de
            // parcours avec te de visite ».
            Banc.Verifie("le siphon te est un te",
                         TeVisiteRules.EstTe(BlocsPiecesNoms.SiphonTe), true);
            Banc.Verifie("et aussi un siphon de parcours",
                         TeVisiteRules.EstSiphonDeParcours(BlocsPiecesNoms.SiphonTe), true);
            Banc.Verifie("le sphParcours nu est un siphon de parcours",
                         TeVisiteRules.EstSiphonDeParcours(
                             TeVisiteRules.BlocSiphonParcours), true);
            Banc.Verifie("mais pas un te",
                         TeVisiteRules.EstTe(TeVisiteRules.BlocSiphonParcours), false);
            // Le siphon de SOL est un ouvrage de collecte, pas une piece de pied.
            Banc.Verifie("le siphon de sol n'est pas un siphon de parcours",
                         TeVisiteRules.EstSiphonDeParcours(BlocsPiecesNoms.SiphonSol), false);
            Banc.Verifie("ni un te",
                         TeVisiteRules.EstTe(BlocsPiecesNoms.SiphonSol), false);
            Banc.Verifie("un regard n'est ni l'un ni l'autre",
                         TeVisiteRules.EstTe("Regard 40x40")
                         || TeVisiteRules.EstSiphonDeParcours("Regard 40x40"), false);
            Banc.Verifie("un nom vide ne plante pas", TeVisiteRules.EstTe(""), false);
            Banc.Verifie("un nom null non plus", TeVisiteRules.EstTe(null), false);
            Banc.Verifie("la casse et les espaces sont ignores",
                         TeVisiteRules.EstTe("  " + BlocsPiecesNoms.TeVisite.ToUpperInvariant()
                             + " "), true);

            // Les colonnes : resolution par PREFIXE, le suffixe variant d'un gabarit a
            // l'autre.
            Banc.Verifie("C03Colonne est une colonne",
                         TeVisiteRules.EstColonne("C03Colonne"), true);
            Banc.Verifie("un autre suffixe passe aussi",
                         TeVisiteRules.EstColonne("C03_colonne_v2"), true);
            Banc.Verifie("C02Depart n'est pas une colonne",
                         TeVisiteRules.EstColonne("C02Depart"), false);
            Banc.Verifie("C04DAU est un dauphin",
                         TeVisiteRules.EstDauphin("C04DAU"), true);
            Banc.Verifie("« EP Dauphin » aussi",
                         TeVisiteRules.EstDauphin("EP Dauphin"), true);
            Banc.Verifie("C03 n'est pas un dauphin",
                         TeVisiteRules.EstDauphin("C03Colonne"), false);
            Banc.Verifie("les deux sont des descentes",
                         TeVisiteRules.EstDescente("C03Colonne")
                         && TeVisiteRules.EstDescente("C04DAU"), true);
            Banc.Verifie("un te n'est pas une descente",
                         TeVisiteRules.EstDescente(BlocsPiecesNoms.TeVisite), false);
        }

        private static void Dichotomie()
        {
            Banc.Groupe("Te de visite : deux pieces, deux natures (S6.1)");

            Banc.Verifie("une colonne EU appelle un te",
                         TeVisiteRules.Attendue(PipeType.EauxUsees),
                         PieceDePied.TeDeVisite);
            Banc.Verifie("une descente EP appelle un siphon de parcours",
                         TeVisiteRules.Attendue(PipeType.EauxPluviales),
                         PieceDePied.SiphonDeParcours);
            // Le S6.1 nomme EU/EV et EP, pas l'unitaire : rien n'est invente pour elle.
            Banc.Verifie("une colonne unitaire n'appelle RIEN aux sources",
                         TeVisiteRules.Attendue(PipeType.Reseau),
                         PieceDePied.Indeterminee);
            Banc.Verifie("l'eau potable non plus",
                         TeVisiteRules.Attendue(PipeType.EauPotable),
                         PieceDePied.Indeterminee);

            foreach (PieceDePied p in Enum.GetValues(typeof(PieceDePied)))
            {
                Banc.Verifie("la piece " + p + " a un nom",
                             TeVisiteRules.NomPiece(p) != null, true);
            }

            // L'appartenance de famille, y compris le double statut du siphon te.
            Piece siphonTe = new Piece
            {
                NomBloc = BlocsPiecesNoms.SiphonTe, EstTe = true, EstSiphon = true
            };
            Banc.Verifie("le siphon te satisfait l'attendu EU",
                         TeVisiteRules.EstDeLaFamille(siphonTe, PieceDePied.TeDeVisite),
                         true);
            Banc.Verifie("et l'attendu EP",
                         TeVisiteRules.EstDeLaFamille(siphonTe,
                             PieceDePied.SiphonDeParcours), true);
            Piece teNu = new Piece { NomBloc = BlocsPiecesNoms.TeVisite, EstTe = true };
            Banc.Verifie("un te nu ne satisfait PAS l'attendu EP",
                         TeVisiteRules.EstDeLaFamille(teNu,
                             PieceDePied.SiphonDeParcours), false);
            Banc.Verifie("rien ne satisfait un attendu indetermine",
                         TeVisiteRules.EstDeLaFamille(siphonTe,
                             PieceDePied.Indeterminee), false);
            Banc.Verifie("une piece nulle ne plante pas",
                         TeVisiteRules.EstDeLaFamille(null, PieceDePied.TeDeVisite),
                         false);
        }

        private static void Natures()
        {
            Banc.Groupe("Te de visite : trois facons de lire une nature");

            PipeType n;
            Banc.Verifie("le calque EU enterre donne EU",
                         TeVisiteRules.NatureDuCalque(CalquesArod.CanaEuEnt, out n)
                         && n == PipeType.EauxUsees, true);
            Banc.Verifie("le calque EU elevation aussi",
                         TeVisiteRules.NatureDuCalque(CalquesArod.CanaEuElev, out n)
                         && n == PipeType.EauxUsees, true);
            Banc.Verifie("le calque EP enterre donne EP",
                         TeVisiteRules.NatureDuCalque(CalquesArod.CanaEpEnt, out n)
                         && n == PipeType.EauxPluviales, true);
            Banc.Verifie("le calque EP elevation aussi",
                         TeVisiteRules.NatureDuCalque(CalquesArod.CanaEpElev, out n)
                         && n == PipeType.EauxPluviales, true);
            Banc.Verifie("le calque unitaire donne « Reseau »",
                         TeVisiteRules.NatureDuCalque(CalquesArod.CanaUnitaireEnt, out n)
                         && n == PipeType.Reseau, true);
            // Un calque « suppose » dit que le TRACE est suppose, pas la nature.
            Banc.Verifie("le calque « suppose enterre » ne donne PAS de nature",
                         TeVisiteRules.NatureDuCalque(CalquesArod.CanaEntSuppose, out n),
                         false);
            Banc.Verifie("le calque « suppose elevation » non plus",
                         TeVisiteRules.NatureDuCalque(CalquesArod.CanaElevSuppose, out n),
                         false);
            Banc.Verifie("le calque des ouvrages non plus -- d'ou l'asymetrie du siphon",
                         TeVisiteRules.NatureDuCalque(
                             CalquesArod.ElementAssainissement, out n), false);
            Banc.Verifie("un calque vide non plus",
                         TeVisiteRules.NatureDuCalque("", out n), false);
            Banc.Verifie("un calque null non plus",
                         TeVisiteRules.NatureDuCalque(null, out n), false);

            // L'etiquette de colonne : « EU\PFØ100 ».
            Banc.Verifie("l'etiquette EU donne EU",
                         TeVisiteRules.NatureDeLEtiquette("EU\\PFØ100", out n)
                         && n == PipeType.EauxUsees, true);
            Banc.Verifie("l'etiquette EP donne EP",
                         TeVisiteRules.NatureDeLEtiquette("EP\\PFØ100", out n)
                         && n == PipeType.EauxPluviales, true);
            // EPM compte comme EP : le pont arod-unified le pose explicitement.
            Banc.Verifie("EPM compte comme EP",
                         TeVisiteRules.NatureDeLEtiquette("EPM\\PFØ100", out n)
                         && n == PipeType.EauxPluviales, true);
            Banc.Verifie("une etiquette sans prefixe ne donne pas de nature",
                         TeVisiteRules.NatureDeLEtiquette("FØ100", out n), false);
            Banc.Verifie("une etiquette vide non plus",
                         TeVisiteRules.NatureDeLEtiquette("", out n), false);
            Banc.Verifie("une etiquette null non plus",
                         TeVisiteRules.NatureDeLEtiquette(null, out n), false);
            Banc.Verifie("les espaces de tete sont ignores",
                         TeVisiteRules.NatureDeLEtiquette("   EU\\PFØ100", out n)
                         && n == PipeType.EauxUsees, true);
            Banc.Verifie("la casse est ignoree",
                         TeVisiteRules.NatureDeLEtiquette("eu\\PfØ100", out n)
                         && n == PipeType.EauxUsees, true);
        }

        private static void Distances()
        {
            Banc.Groupe("Te de visite : la distance en plan");

            Banc.Verifie("deux points confondus sont a zero",
                         TeVisiteRules.Distance(1.0, 2.0, 1.0, 2.0), 0.0);
            Banc.Verifie("un 3-4-5 donne 5",
                         TeVisiteRules.Distance(0.0, 0.0, 3.0, 4.0), 5.0);
            Banc.Verifie("l'ordre ne change rien",
                         TeVisiteRules.Distance(3.0, 4.0, 0.0, 0.0), 5.0);
            Banc.Verifie("un NaN propage",
                         double.IsNaN(TeVisiteRules.Distance(0.0, 0.0, double.NaN, 0.0)),
                         true);
        }

        private static void Appariements()
        {
            Banc.Groupe("Te de visite : le rapprochement, et sa tolerance");

            Descente colonneEu = new Descente
            {
                NomBloc = "C03Colonne", X = 10.0, Y = 10.0,
                Nature = PipeType.EauxUsees, NatureLue = true, OrigineNature = "etiquette"
            };
            Piece te = new Piece
            {
                NomBloc = BlocsPiecesNoms.TePiedDeChute, Repere = "T3",
                X = 10.04, Y = 10.0, EstTe = true
            };
            Piece siphon = new Piece
            {
                NomBloc = TeVisiteRules.BlocSiphonParcours, Repere = "SPH1",
                X = 12.0, Y = 10.0, EstSiphon = true
            };
            List<Piece> deux = new List<Piece> { te, siphon };

            Appariement a = TeVisiteRules.Apparier(colonneEu, deux, double.NaN);
            Banc.Verifie("sans tolerance, le te proche est trouve",
                         a.Verdict, VerdictPied.Trouvee);
            Banc.Verifie("la distance est rapportee",
                         Math.Abs(a.DistanceM - 0.04) < 1e-9, true);
            Banc.Verifie("et la piece nommee", a.Proche.Repere, "T3");
            Banc.Verifie("l'attendu est le te",
                         a.Attendue, PieceDePied.TeDeVisite);

            // Avec une tolerance serree, le meme te reste dedans.
            Banc.Verifie("une tolerance de 0,10 m le garde",
                         TeVisiteRules.Apparier(colonneEu, deux, 0.10).Verdict,
                         VerdictPied.Trouvee);
            // Pile a la tolerance : dedans.
            Banc.Verifie("pile a la tolerance, c'est dedans",
                         TeVisiteRules.Apparier(colonneEu, deux, 0.04).Verdict,
                         VerdictPied.Trouvee);
            // Trop serree : le te est trop loin, mais il reste la piece la plus proche.
            Appariement serre = TeVisiteRules.Apparier(colonneEu, deux, 0.01);
            Banc.Verifie("une tolerance de 0,01 m declare l'absence",
                         serre.Verdict, VerdictPied.Absente);
            Banc.Verifie("et la distance reste dite", 
                         Math.Abs(serre.DistanceM - 0.04) < 1e-9, true);

            // Une descente EP avec un te au pied : mauvaise famille, pas absence.
            Descente dauphin = new Descente
            {
                NomBloc = "C04DAU", X = 10.0, Y = 10.0,
                Nature = PipeType.EauxPluviales, NatureLue = true, OrigineNature = "bloc"
            };
            Appariement mf = TeVisiteRules.Apparier(dauphin,
                new List<Piece> { te }, double.NaN);
            Banc.Verifie("un te au pied d'une EP : mauvaise famille",
                         mf.Verdict, VerdictPied.MauvaiseFamille);
            Banc.Verifie("l'attendu etait le siphon",
                         mf.Attendue, PieceDePied.SiphonDeParcours);

            // Le siphon te satisfait les deux cotes.
            Piece siphonTe = new Piece
            {
                NomBloc = BlocsPiecesNoms.SiphonTe, Repere = "SPH2",
                X = 10.0, Y = 10.0, EstTe = true, EstSiphon = true
            };
            Banc.Verifie("le siphon te satisfait la descente EP",
                         TeVisiteRules.Apparier(dauphin,
                             new List<Piece> { siphonTe }, 0.5).Verdict,
                         VerdictPied.Trouvee);
            Banc.Verifie("et la colonne EU",
                         TeVisiteRules.Apparier(colonneEu,
                             new List<Piece> { siphonTe }, 0.5).Verdict,
                         VerdictPied.Trouvee);

            // Aucune piece dans le dessin.
            Appariement vide = TeVisiteRules.Apparier(colonneEu, new List<Piece>(),
                                                      double.NaN);
            Banc.Verifie("aucune piece du tout -> absente",
                         vide.Verdict, VerdictPied.Absente);
            Banc.Verifie("et aucune distance a dire",
                         double.IsNaN(vide.DistanceM), true);
            Banc.Verifie("une liste nulle ne plante pas",
                         TeVisiteRules.Apparier(colonneEu, null, double.NaN).Verdict,
                         VerdictPied.Absente);

            // Nature non lue : pas d'attendu, donc pas de verdict.
            Descente muette = new Descente
            {
                NomBloc = "C03Colonne", X = 10.0, Y = 10.0, NatureLue = false
            };
            Appariement nc = TeVisiteRules.Apparier(muette, deux, double.NaN);
            Banc.Verifie("sans nature lue, rien n'est juge",
                         nc.Verdict, VerdictPied.NonControlable);
            Banc.Verifie("mais la piece la plus proche est quand meme dite",
                         nc.Proche != null, true);
            Banc.Verifie("une descente nulle ne plante pas",
                         TeVisiteRules.Apparier(null, deux, double.NaN).Verdict,
                         VerdictPied.NonControlable);
            // Une tolerance absurde ne borne rien.
            Banc.Verifie("une tolerance negative est ignoree",
                         TeVisiteRules.Apparier(colonneEu, deux, -1.0).Verdict,
                         VerdictPied.Trouvee);

            // Le choix de la plus proche DE LA BONNE FAMILLE, et non de la plus proche
            // tout court : un siphon colle a la colonne EU ne remplace pas le te.
            Piece siphonColle = new Piece
            {
                NomBloc = TeVisiteRules.BlocSiphonParcours, X = 10.0, Y = 10.0,
                EstSiphon = true
            };
            Appariement choix = TeVisiteRules.Apparier(colonneEu,
                new List<Piece> { siphonColle, te }, 1.0);
            Banc.Verifie("c'est le te qui est retenu, pas le siphon plus proche",
                         choix.Verdict, VerdictPied.Trouvee);
            Banc.Verifie("et c'est bien sa distance qui est dite",
                         Math.Abs(choix.DistanceM - 0.04) < 1e-9, true);
        }

        private static void Verdicts()
        {
            Banc.Groupe("Te de visite : les verdicts et leurs libelles");

            foreach (VerdictPied v in Enum.GetValues(typeof(VerdictPied)))
            {
                Banc.Verifie("le verdict " + v + " a un nom",
                             TeVisiteRules.NomVerdict(v) != null, true);
            }

            Descente d = new Descente
            {
                NomBloc = "C03Colonne", X = 0, Y = 0,
                Nature = PipeType.EauxUsees, NatureLue = true
            };
            Piece p = new Piece
            {
                NomBloc = BlocsPiecesNoms.TeVisite, Repere = "T7",
                X = 0.05, Y = 0, EstTe = true
            };
            string l = TeVisiteRules.Libelle(
                TeVisiteRules.Apparier(d, new List<Piece> { p }, 1.0));
            Banc.Verifie("le libelle porte le bloc", l.Contains("C03Colonne"), true);
            Banc.Verifie("la nature", l.Contains("EU"), true);
            Banc.Verifie("le verdict", l.Contains("trouvee"), true);
            Banc.Verifie("la distance", l.Contains("0.05"), true);
            Banc.Verifie("et le repere de la piece", l.Contains("T7"), true);

            // Sans repere, c'est le nom de bloc qui sert.
            Piece sansRepere = new Piece
            {
                NomBloc = BlocsPiecesNoms.TePiedDeChute, X = 0.05, Y = 0, EstTe = true
            };
            string l2 = TeVisiteRules.Libelle(
                TeVisiteRules.Apparier(d, new List<Piece> { sansRepere }, 1.0));
            Banc.Verifie("a defaut de repere, le nom de bloc est dit",
                         l2.Contains(BlocsPiecesNoms.TePiedDeChute), true);

            Banc.Verifie("un appariement nul ne plante pas",
                         TeVisiteRules.Libelle(null), null);
            Banc.Verifie("un appariement sans descente non plus",
                         TeVisiteRules.Libelle(new Appariement()), null);
        }

        private static void Prix()
        {
            Banc.Groupe("Te de visite : le tarif, par famille et par diametre");

            Banc.Verifie("six familles sont tarifees",
                         TeVisiteRules.FamillesTarifees.Count, 6);

            Banc.Verifie("un te SMU 100 vaut 81,356 EUR",
                         TeVisiteRules.PrixTeEuro("SMU (fonte)", 100.0), 81.356);
            Banc.Verifie("un te SMU 300 vaut 445,467 EUR",
                         TeVisiteRules.PrixTeEuro("SMU (fonte)", 300.0), 445.467);
            Banc.Verifie("un te SMU+ 100 vaut 118,47 EUR",
                         TeVisiteRules.PrixTeEuro("SMU+ (fonte)", 100.0), 118.47);
            Banc.Verifie("un te SME 75 vaut 66,616 EUR",
                         TeVisiteRules.PrixTeEuro("SME (fonte)", 75.0), 66.616);
            Banc.Verifie("un te SME 150 vaut 172,172 EUR",
                         TeVisiteRules.PrixTeEuro("SME (fonte)", 150.0), 172.172);
            Banc.Verifie("un te PVC CR8 110 vaut 20,816 EUR",
                         TeVisiteRules.PrixTeEuro("PVC CR8", 110.0), 20.816);
            Banc.Verifie("un te POLO 160 vaut 83,687 EUR",
                         TeVisiteRules.PrixTeEuro("POLO / KAL XS", 160.0), 83.687);
            Banc.Verifie("un te PP CR10 160 vaut 81,4 EUR",
                         TeVisiteRules.PrixTeEuro("PP CR10", 160.0), 81.4);

            // Les cellules VIDES du classeur : NaN, jamais une interpolation.
            Banc.Verifie("le PVC CR8 en 160 n'a PAS de prix",
                         double.IsNaN(TeVisiteRules.PrixTeEuro("PVC CR8", 160.0)), true);
            Banc.Verifie("ni en 200",
                         double.IsNaN(TeVisiteRules.PrixTeEuro("PVC CR8", 200.0)), true);
            Banc.Verifie("ni en 315",
                         double.IsNaN(TeVisiteRules.PrixTeEuro("PVC CR8", 315.0)), true);
            Banc.Verifie("la ligne POLO 200 est vide en entier",
                         double.IsNaN(TeVisiteRules.PrixTeEuro("POLO / KAL XS", 200.0)),
                         true);
            Banc.Verifie("le SME s'arrete a 150",
                         double.IsNaN(TeVisiteRules.PrixTeEuro("SME (fonte)", 200.0)),
                         true);
            Banc.Verifie("rien n'est interpole entre 100 et 125 en SMU",
                         double.IsNaN(TeVisiteRules.PrixTeEuro("SMU (fonte)", 110.0)),
                         true);
            Banc.Verifie("une famille inconnue n'a pas de prix",
                         double.IsNaN(TeVisiteRules.PrixTeEuro("Grès", 100.0)), true);
            Banc.Verifie("une famille nulle ne plante pas",
                         double.IsNaN(TeVisiteRules.PrixTeEuro(null, 100.0)), true);
            Banc.Verifie("un diametre NaN non plus",
                         double.IsNaN(TeVisiteRules.PrixTeEuro("SMU (fonte)",
                             double.NaN)), true);
            Banc.Verifie("la casse de la famille est ignoree",
                         TeVisiteRules.PrixTeEuro("smu (FONTE)", 100.0), 81.356);

            // Trois fontes pour un seul code de plan.
            List<string> fontes = TeVisiteRules.FamillesDuCode("F");
            Banc.Verifie("le code F donne TROIS familles", fontes.Count, 3);
            foreach (string f in fontes)
            {
                Banc.Verifie("la famille « " + f + " » est au tarif",
                             TeVisiteRules.FamillesTarifees.Contains(f), true);
            }
            Banc.Verifie("et leurs trois prix en 100 diffferent",
                         TeVisiteRules.PrixTeEuro(fontes[0], 100.0)
                         != TeVisiteRules.PrixTeEuro(fontes[2], 100.0), true);
            Banc.Verifie("le code PVC n'en donne qu'une",
                         TeVisiteRules.FamillesDuCode("PVC").Count, 1);
            Banc.Verifie("le code PP n'en donne qu'une",
                         TeVisiteRules.FamillesDuCode("PP").Count, 1);
            // Le gres, le cuivre, le plomb, le zinc, l'acier : aucune ligne au tarif.
            Banc.Verifie("le code G n'en donne aucune",
                         TeVisiteRules.FamillesDuCode("G").Count, 0);
            Banc.Verifie("ni Cu", TeVisiteRules.FamillesDuCode("Cu").Count, 0);
            Banc.Verifie("un code vide non plus",
                         TeVisiteRules.FamillesDuCode("").Count, 0);
            Banc.Verifie("un code null non plus",
                         TeVisiteRules.FamillesDuCode(null).Count, 0);
            // POLO n'est atteignable par aucun code : aucune famille du code ne le rend.
            bool poloAtteint = false;
            foreach (string code in new[] { "F", "FD", "PVC", "G", "Cu", "Pb", "Zn",
                                            "A", "PP" })
            {
                if (TeVisiteRules.FamillesDuCode(code).Contains("POLO / KAL XS"))
                    poloAtteint = true;
            }
            Banc.Verifie("POLO / KAL XS n'est atteignable par aucun code de plan",
                         poloAtteint, false);

            // Le prix de devis delegue a la chaine de fourniture du regard : meme pièce,
            // meme chaine. 81,356 x 1,53125 = 124,58... -> 130.
            Banc.Verifie("le devis d'un te SMU 100 est 130 EUR",
                         TeVisiteRules.PrixDevisEuro(
                             TeVisiteRules.PrixTeEuro("SMU (fonte)", 100.0)), 130.0);
            Banc.Verifie("et il est bien celui de la chaine de fourniture",
                         TeVisiteRules.PrixDevisEuro(81.356),
                         RegardBranchementRules.PrixDevisEuro(81.356));
            Banc.Verifie("un prix absent reste absent au devis",
                         double.IsNaN(TeVisiteRules.PrixDevisEuro(
                             TeVisiteRules.PrixTeEuro("PVC CR8", 160.0))), true);
        }

        private static void Plausibilite()
        {
            Banc.Groupe("Te de visite : la regle « aucune inversion » de la maison");

            // guide_etude_base.md pose, pour ces colonnes de prix : « AUCUNE INVERSION
            // (le prix croit avec le Ø) ». On la rejoue sur les six colonnes de te.
            Dictionary<string, double[]> grille = new Dictionary<string, double[]>
            {
                { "SMU (fonte)",   new double[] { 100, 125, 150, 200, 250, 300 } },
                { "SMU+ (fonte)",  new double[] { 100, 125, 150, 200, 250, 300 } },
                { "SME (fonte)",   new double[] { 75, 100, 125, 150 } },
                { "PVC CR8",       new double[] { 110, 125 } },
                { "POLO / KAL XS", new double[] { 110, 125, 160 } },
                { "PP CR10",       new double[] { 110, 125, 160, 200, 250, 315 } },
            };
            foreach (KeyValuePair<string, double[]> kv in grille)
            {
                double precedent = double.NaN;
                bool croissant = true;
                int tarifes = 0;
                foreach (double d in kv.Value)
                {
                    double prix = TeVisiteRules.PrixTeEuro(kv.Key, d);
                    if (double.IsNaN(prix)) continue;
                    tarifes++;
                    if (!double.IsNaN(precedent) && prix < precedent) croissant = false;
                    precedent = prix;
                }
                Banc.Verifie("« " + kv.Key + " » : aucune inversion", croissant, true);
                Banc.Verifie("et au moins deux diametres tarifes", tarifes >= 2, true);
            }

            // Le pas qui detonne sans etre une inversion : PP CR10, 160 -> 200.
            double p160 = TeVisiteRules.PrixTeEuro("PP CR10", 160.0);
            double p200 = TeVisiteRules.PrixTeEuro("PP CR10", 200.0);
            Banc.Verifie("le pas PP CR10 160->200 depasse x6",
                         p200 / p160 > 6.0, true);
            Banc.Verifie("alors que le pas 125->160 reste sous x2",
                         TeVisiteRules.PrixTeEuro("PP CR10", 160.0)
                         / TeVisiteRules.PrixTeEuro("PP CR10", 125.0) < 2.0, true);
        }

        private static void Bilans()
        {
            Banc.Groupe("Te de visite : le bilan");

            BilanTe b = new BilanTe();
            b.Descentes.Add(new Descente { NomBloc = "C03Colonne" });
            b.Descentes.Add(new Descente { NomBloc = "C04DAU" });
            b.Pieces.Add(new Piece { NomBloc = BlocsPiecesNoms.TeVisite, EstTe = true });
            b.Pieces.Add(new Piece
            {
                NomBloc = BlocsPiecesNoms.SiphonTe, EstTe = true, EstSiphon = true
            });
            b.FuyardsReleves = 2;

            string s = TeVisiteRules.Bilan(b);
            Banc.Verifie("les descentes sont comptees",
                         s.Contains("2 descente(s)"), true);
            Banc.Verifie("les pieces aussi", s.Contains("2 piece(s)"), true);
            // Le siphon te compte dans les DEUX familles : 2 tes, 1 siphon.
            Banc.Verifie("deux tes, le siphon te compris", s.Contains("2 te(s)"), true);
            Banc.Verifie("et un seul siphon de parcours",
                         s.Contains("1 siphon(s)"), true);
            Banc.Verifie("les fuyards relevés sont dits",
                         s.Contains("2 « te de visite fuyard »"), true);

            BilanTe vide = new BilanTe();
            string sv = TeVisiteRules.Bilan(vide);
            Banc.Verifie("un bilan vide se dit quand meme",
                         sv.Contains("0 descente(s)"), true);
            Banc.Verifie("sans parler de fuyard", sv.Contains("fuyard"), false);
            Banc.Verifie("la tolerance est NaN par defaut",
                         double.IsNaN(vide.ToleranceM), true);
            Banc.Verifie("un bilan nul ne plante pas", TeVisiteRules.Bilan(null), null);

            // Les comptes par verdict.
            b.Appariements.Add(new Appariement { Verdict = VerdictPied.Trouvee });
            b.Appariements.Add(new Appariement { Verdict = VerdictPied.Absente });
            b.Appariements.Add(new Appariement { Verdict = VerdictPied.Absente });
            Dictionary<VerdictPied, int> c = TeVisiteRules.Comptes(b);
            Banc.Verifie("une trouvee", c[VerdictPied.Trouvee], 1);
            Banc.Verifie("deux absentes", c[VerdictPied.Absente], 2);
            Banc.Verifie("zero mauvaise famille", c[VerdictPied.MauvaiseFamille], 0);
            Banc.Verifie("tous les verdicts ont une entree",
                         TeVisiteRules.Comptes(null).Count,
                         Enum.GetValues(typeof(VerdictPied)).Length);
        }

        private static void Textes()
        {
            Banc.Groupe("Te de visite : ce qui est dit, et ses sources");

            string r = TeVisiteRules.LaSourceInterditDeDeviner;
            Banc.Verifie("la source est citee mot pour mot",
                         r.Contains("NE PAS COMBLER EN INVENTANT"), true);
            Banc.Verifie("les trois choses refusees sont nommees",
                         r.Contains("FORME, GARDE D'EAU, OBLIGATION EXACTE"), true);
            Banc.Verifie("et le renvoi au reglement",
                         r.Contains("reglement EPT"), true);
            Banc.Verifie("la plage de catalogue est citee",
                         r.Contains("DN 40-300"), true);
            Banc.Verifie("mais refusee comme prescription",
                         r.Contains("n'est pas une"), true);

            string d = TeVisiteRules.DeuxPiecesDeuxNatures;
            Banc.Verifie("la dichotomie cite le S6.1", d.Contains("S6.1"), true);
            Banc.Verifie("le te pour l'EU/EV", d.Contains("EU/EV"), true);
            Banc.Verifie("le siphon pour l'EP",
                         d.Contains("SIPHON DE PARCOURS"), true);
            Banc.Verifie("le bloc qui satisfait les deux",
                         d.Contains("AVEC te de visite"), true);
            Banc.Verifie("et l'unitaire laisse sans attendu",
                         d.Contains("rien ne lui est invente"), true);

            string o = TeVisiteRules.LeDefautEstOui;
            Banc.Verifie("le defaut « Oui » est dit",
                         o.Contains("PRESUME LE TE ABSENT"), true);
            Banc.Verifie("Q035 est nommee", o.Contains("Q035"), true);
            Banc.Verifie("l'article du classeur T3/T5 aussi",
                         o.Contains("ART. 49"), true);
            Banc.Verifie("Q037 partage ce defaut", o.Contains("Q037"), true);
            Banc.Verifie("et un defaut n'est pas un constat",
                         o.Contains("ne sont pas des constats"), true);

            string q = TeVisiteRules.Q035SansParent;
            Banc.Verifie("l'absence de parent est dite",
                         q.Contains("NI PARENT NI EXCLUSIVITE"), true);
            Banc.Verifie("par contraste avec le RLP",
                         q.Contains("COTATION BPE"), true);
            // CORRIGE par COTATION PIed : le « decalage » signale ici n'existait pas.
            // Le banc tient desormais la correction.
            Banc.Verifie("le pretendu decalage de section est corrige",
                         q.Contains("IL N'Y A PAS DE DECALAGE"), true);
            Banc.Verifie("le passage qui corrige est nomme",
                         q.Contains("COTATION PIed"), true);
            Banc.Verifie("et les onze territoires sont la raison",
                         q.Contains("ONZE territoires"), true);

            string e = TeVisiteRules.DeuxRegistresDEtancheite;
            Banc.Verifie("les deux registres sont dits",
                         e.Contains("DEUX REGISTRES"), true);
            Banc.Verifie("le libelle de troncon", e.Contains("te de visite fuyard"), true);
            Banc.Verifie("qu'il est le seul des treize a nommer une piece",
                         e.Contains("SEUL des treize"), true);
            Banc.Verifie("le code de regard", e.Contains("OB05"), true);
            Banc.Verifie("et pourquoi il est inatteignable",
                         e.Contains("INATTEIGNABLE"), true);
            Banc.Verifie("le bloc du LISP est nomme",
                         e.Contains("AROD_REGARD"), true);

            string p = TeVisiteRules.EnPiedDeNestPasUneDistance;
            Banc.Verifie("« en pied de » n'est pas une distance",
                         p.Contains("N'EST PAS UNE DISTANCE"), true);
            Banc.Verifie("le 80 m est desamorce une fois de plus",
                         p.Contains("80 m"), true);
            Banc.Verifie("et le passage qui l'avait deja fait est nomme",
                         p.Contains("COTATION ENTretien"), true);
            Banc.Verifie("la tolerance est demandee sans defaut",
                         p.Contains("DEMANDEE, sans"), true);
            Banc.Verifie("et sans elle aucune absence n'est declaree",
                         p.Contains("AUCUNE absence"), true);

            string m = TeVisiteRules.MauvaiseFamilleNestPasFaute;
            Banc.Verifie("la mauvaise famille est signalee sans etre condamnee",
                         m.Contains("PAS CONDAMNEE"), true);
            Banc.Verifie("le constat-type du siphon est cite",
                         m.Contains("absence de siphon"), true);
            Banc.Verifie("avec ses articles par territoire",
                         m.Contains("CPS art. 63"), true);
            Banc.Verifie("le « te OU TAMPON » du S6.1 est rappele",
                         m.Contains("te OU TAMPON"), true);
            Banc.Verifie("et l'asymetrie question/constat est dite",
                         m.Contains("AUCUNE question"), true);

            string a = TeVisiteRules.AsymetrieDeLecture;
            Banc.Verifie("le te se lit sur son calque",
                         a.Contains("son CALQUE"), true);
            Banc.Verifie("le siphon ne se lit pas",
                         a.Contains("NE SE LIT PAS"), true);
            Banc.Verifie("la colonne n'a pas de XData",
                         a.Contains("AUCUNE XData"), true);
            Banc.Verifie("le dauphin est l'exception",
                         a.Contains("DAUPHIN"), true);
            Banc.Verifie("et les trois facons sont comptees",
                         a.Contains("Trois ouvrages, trois"), true);

            string sc = TeVisiteRules.SiphonSansCommande;
            Banc.Verifie("la moitie EP sans commande est dite",
                         sc.Contains("AUCUNE COMMANDE"), true);
            Banc.Verifie("le bloc est nomme", sc.Contains("sphParcours"), true);
            Banc.Verifie("la source de ce constat aussi",
                         sc.Contains("README"), true);
            Banc.Verifie("et rien n'est corrige en passant",
                         sc.Contains("sort de ce qui etait demande"), true);

            string f = TeVisiteRules.TroisFontesUnSeulCode;
            Banc.Verifie("les trois fontes sont dites",
                         f.Contains("TROIS FONTES"), true);
            Banc.Verifie("avec leurs trois prix", f.Contains("118,47"), true);
            Banc.Verifie("et l'ecart chiffre", f.Contains("63 %"), true);
            Banc.Verifie("aucune n'est choisie", f.Contains("n'en choisit"), true);
            Banc.Verifie("POLO est dit inatteignable", f.Contains("POLO"), true);

            string v = TeVisiteRules.CellulesVidesEtPlausibilite;
            Banc.Verifie("les cellules vides sont dites",
                         v.Contains("VIDES au"), true);
            Banc.Verifie("le 160 du PVC est signale comme le diametre de branchement",
                         v.Contains("diametre de branchement"), true);
            Banc.Verifie("rien n'est interpole", v.Contains("jamais une moyenne"), true);
            Banc.Verifie("la regle de la maison est nommee",
                         v.Contains("AUCUNE INVERSION"), true);
            Banc.Verifie("et verifiee", v.Contains("VERIFIEE"), true);
            Banc.Verifie("le pas qui detonne est note sans conclusion",
                         v.Contains("note, pas conclu"), true);

            string h = TeVisiteRules.HorsControle;
            Banc.Verifie("le hors controle est numerote jusqu'a six",
                         h.Contains("(6)"), true);
            Banc.Verifie("la ventilation y est", h.Contains("VENTILATION"), true);
            Banc.Verifie("les tableaux en images du DTU aussi",
                         h.Contains("IMAGES"), true);
            Banc.Verifie("et les essais sont rappeles",
                         h.Contains("NF EN 1610"), true);

            string n = TeVisiteRules.PourquoiAucunDessin;
            Banc.Verifie("quinzieme passage sans dessin",
                         n.Contains("quinzieme"), true);
            Banc.Verifie("la commande qui pose le te est nommee",
                         n.Contains("commande TE"), true);
            Banc.Verifie("et la non-conformite reste a DEFAUT",
                         n.Contains("travail de DEFAUT"), true);

            // Le libelle du catalogue existe bien sous le mot-cle employe ici.
            Banc.Verifie("le mot-cle du fuyard est au catalogue de DEFAUT",
                         DefautRules.LibelleDe(TeVisiteRules.MotCleFuyard),
                         "té de visite fuyard");
        }

        private static void Plafond()
        {
            Banc.Groupe("Te de visite : le plafond U+00FF");

            List<string> textes = new List<string>
            {
                TeVisiteRules.LaSourceInterditDeDeviner,
                TeVisiteRules.DeuxPiecesDeuxNatures,
                TeVisiteRules.LeDefautEstOui,
                TeVisiteRules.Q035SansParent,
                TeVisiteRules.DeuxRegistresDEtancheite,
                TeVisiteRules.EnPiedDeNestPasUneDistance,
                TeVisiteRules.MauvaiseFamilleNestPasFaute,
                TeVisiteRules.AsymetrieDeLecture,
                TeVisiteRules.SiphonSansCommande,
                TeVisiteRules.TroisFontesUnSeulCode,
                TeVisiteRules.CellulesVidesEtPlausibilite,
                TeVisiteRules.HorsControle,
                TeVisiteRules.PourquoiAucunDessin,
                TeVisiteRules.Bilan(new BilanTe()),
                TeVisiteRules.BlocSiphonParcours,
                TeVisiteRules.CodeObservationRegard,
            };
            foreach (PieceDePied p in Enum.GetValues(typeof(PieceDePied)))
                textes.Add(TeVisiteRules.NomPiece(p));
            foreach (VerdictPied v in Enum.GetValues(typeof(VerdictPied)))
                textes.Add(TeVisiteRules.NomVerdict(v));
            foreach (string f in TeVisiteRules.FamillesTarifees) textes.Add(f);
            textes.Add(TeVisiteRules.Libelle(TeVisiteRules.Apparier(
                new Descente
                {
                    NomBloc = "C03Colonne", Nature = PipeType.EauxUsees, NatureLue = true
                },
                new List<Piece>
                {
                    new Piece { NomBloc = BlocsPiecesNoms.TeVisite, Repere = "T1",
                                EstTe = true }
                }, 1.0)));

            int maxi = 0;
            foreach (string s in textes)
            {
                if (s == null) continue;
                foreach (char c in s) { if (c > maxi) maxi = c; }
            }
            Banc.Verifie("aucun caractere au-dessus de U+00FF", maxi <= 0xFF, true);
        }
    }
}
