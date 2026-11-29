using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// Le banc de la GRILLE CANIVEAU (`COTATION CANiveau`).
    ///
    /// C'est l'ouvrage le moins couvert du referentiel -- absent des trois inventaires de
    /// blocs -- et pourtant le seul metre AU METRE, donc le seul vraiment chiffrable. Le
    /// banc tient la longueur du bloc, les echelles, le prix, le refoulement decrit par
    /// conclusions_style.md, et l'ambiguite du repere C.
    /// </summary>
    internal static class TestsCaniveau
    {
        internal static void Tout()
        {
            Reconnaissance();
            Longueurs();
            Echelles();
            Prix();
            Refoulements();
            Reperes();
            Libelles();
            Bilans();
            Textes();
            Plafond();
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Reconnaissance()
        {
            Banc.Groupe("Caniveau : reconnaissance du bloc");

            Banc.Verifie("le bloc du gabarit est reconnu",
                         CaniveauRules.EstCaniveau(BlocsPiecesNoms.Caniveau), true);
            Banc.Verifie("la casse et les espaces sont ignores",
                         CaniveauRules.EstCaniveau(
                             "  " + BlocsPiecesNoms.Caniveau.ToUpperInvariant() + " "),
                         true);
            // Les trois autres familles de ce bloc de passages n'en sont pas.
            Banc.Verifie("une grille avaloir n'est pas un caniveau",
                         CaniveauRules.EstCaniveau("Grille 40x40"), false);
            Banc.Verifie("le bloc dynamique de grille non plus",
                         CaniveauRules.EstCaniveau(BlocsPiecesNoms.GrilleGeometrie),
                         false);
            Banc.Verifie("un siphon de sol non plus",
                         CaniveauRules.EstCaniveau(BlocsPiecesNoms.SiphonSol), false);
            Banc.Verifie("un nom vide ne plante pas",
                         CaniveauRules.EstCaniveau(""), false);
            Banc.Verifie("un nom null non plus",
                         CaniveauRules.EstCaniveau(null), false);
            // Et reciproquement : le caniveau n'est pas une grille avaloir, donc
            // COTATION AValoir ne le compte pas.
            Banc.Verifie("l'avaloir ne compte pas le caniveau",
                         GrilleAvaloirRules.EstAvaloir(BlocsPiecesNoms.Caniveau), false);
            Banc.Verifie("ni le siphon de sol",
                         SiphonSolRules.EstOuvrageDeSol(BlocsPiecesNoms.Caniveau), false);
        }

        private static void Longueurs()
        {
            Banc.Groupe("Caniveau : la longueur du bloc, relevee au DXF");

            Banc.Verifie("le bloc mesure 2,4544 m",
                         CaniveauRules.LongueurBlocM, 2.4544);
            Banc.Verifie("et 0,25 m de large",
                         CaniveauRules.LargeurBlocM, 0.25);

            Banc.Verifie("a l'echelle 1, la longueur est celle du bloc",
                         CaniveauRules.LongueurM(1.0), 2.4544);
            Banc.Verifie("a l'echelle 2, elle double",
                         CaniveauRules.LongueurM(2.0), 4.9088);
            Banc.Verifie("a l'echelle 0,5, elle est de moitie",
                         CaniveauRules.LongueurM(0.5), 1.2272);
            // Une echelle NEGATIVE est un miroir : la longueur reste positive.
            Banc.Verifie("une echelle negative donne une longueur positive",
                         CaniveauRules.LongueurM(-1.0), 2.4544);
            // Les refus : jamais un zero, qui passerait pour une mesure.
            Banc.Verifie("une echelle nulle ne donne pas zero mais NaN",
                         double.IsNaN(CaniveauRules.LongueurM(0.0)), true);
            Banc.Verifie("une echelle NaN rend NaN",
                         double.IsNaN(CaniveauRules.LongueurM(double.NaN)), true);

            // Le total, et les illisibles exclues plutot que comptees a 1.
            int ignorees;
            double t = CaniveauRules.LongueurTotaleM(
                new List<double> { 1.0, 1.0, 1.0 }, out ignorees);
            Banc.Verifie("trois blocs font 7,3632 m",
                         Math.Abs(t - 7.3632) < 1e-9, true);
            Banc.Verifie("et aucune n'est ignoree", ignorees, 0);

            double t2 = CaniveauRules.LongueurTotaleM(
                new List<double> { 1.0, 0.0, 2.0, double.NaN }, out ignorees);
            Banc.Verifie("les illisibles sont EXCLUES du total",
                         Math.Abs(t2 - (2.4544 + 4.9088)) < 1e-9, true);
            Banc.Verifie("et comptees a part", ignorees, 2);

            Banc.Verifie("une liste vide fait zero",
                         CaniveauRules.LongueurTotaleM(new List<double>(), out ignorees),
                         0.0);
            Banc.Verifie("une liste nulle ne plante pas",
                         CaniveauRules.LongueurTotaleM(null, out ignorees), 0.0);
        }

        private static void Echelles()
        {
            Banc.Groupe("Caniveau : l'echelle, signalee car le bloc n'etire pas");

            Banc.Verifie("l'echelle 1 n'est pas suspecte",
                         CaniveauRules.EchelleSuspecte(1.0), false);
            Banc.Verifie("l'echelle -1 non plus : c'est un miroir",
                         CaniveauRules.EchelleSuspecte(-1.0), false);
            Banc.Verifie("l'echelle 2 l'est",
                         CaniveauRules.EchelleSuspecte(2.0), true);
            Banc.Verifie("l'echelle 1,001 l'est aussi",
                         CaniveauRules.EchelleSuspecte(1.001), true);
            Banc.Verifie("une echelle illisible est suspecte par defaut",
                         CaniveauRules.EchelleSuspecte(double.NaN), true);
            // Un arrondi flottant ne doit pas declencher l'alerte.
            Banc.Verifie("un 1 flottant reste non suspect",
                         CaniveauRules.EchelleSuspecte(1.0 + 1e-12), false);
        }

        private static void Prix()
        {
            Banc.Groupe("Caniveau : le seul prix de grille du classeur");

            Banc.Verifie("le prix est de 85 EUR/ml", CaniveauRules.PrixEuroMl, 85.0);
            // Et c'est bien celui que COTATION AValoir avait releve sans l'employer.
            Banc.Verifie("c'est le meme que celui releve par AValoir",
                         CaniveauRules.PrixEuroMl,
                         GrilleAvaloirRules.CaniveauGrilleFonteEuroMl);
            // Alors qu'aucune taille de grille avaloir n'a de prix.
            Banc.Verifie("aucune taille d'avaloir n'est tarifee, elle",
                         GrilleAvaloirRules.TaillesTarifeesCm.Count, 0);

            Banc.Verifie("un bloc coute 208,62 EUR de revient",
                         Math.Abs(CaniveauRules.RevientEuro(
                             CaniveauRules.LongueurM(1.0)) - 208.624) < 1e-6, true);
            Banc.Verifie("dix metres coutent 850 EUR",
                         CaniveauRules.RevientEuro(10.0), 850.0);
            Banc.Verifie("une longueur nulle coute zero",
                         CaniveauRules.RevientEuro(0.0), 0.0);
            Banc.Verifie("une longueur NaN rend NaN",
                         double.IsNaN(CaniveauRules.RevientEuro(double.NaN)), true);
            Banc.Verifie("une longueur negative rend NaN",
                         double.IsNaN(CaniveauRules.RevientEuro(-1.0)), true);

            // Le devis est DELEGUE a la chaine de fourniture, comme partout.
            Banc.Verifie("le devis delegue a TeVisiteRules",
                         CaniveauRules.PrixDevisEuro(850.0),
                         TeVisiteRules.PrixDevisEuro(850.0));
            Banc.Verifie("qui est la chaine du regard",
                         CaniveauRules.PrixDevisEuro(850.0),
                         RegardBranchementRules.PrixDevisEuro(850.0));
            // 850 x 1,53125 = 1301,5625 -> ROUNDUP a la dizaine = 1310.
            Banc.Verifie("dix metres font 1310 EUR au devis",
                         CaniveauRules.PrixDevisEuro(
                             CaniveauRules.RevientEuro(10.0)), 1310.0);
            Banc.Verifie("un revient NaN reste NaN au devis",
                         double.IsNaN(CaniveauRules.PrixDevisEuro(double.NaN)), true);
        }

        private static void Refoulements()
        {
            Banc.Groupe("Caniveau : le refoulement decrit par conclusions_style.md");

            // Le calcul est DELEGUE a CoupeRules.PenteReelle : le banc le prouve.
            Banc.Verifie("une pente descendante est lue comme telle",
                         CaniveauRules.JugerRefoulement(1.00, 1.20, 10.0),
                         VerdictRefoulement.Descend);
            Banc.Verifie("et c'est bien le signe de PenteReelle",
                         CoupeRules.PenteReelle(1.00, 1.20, 10.0) > 0, true);

            // L'altitude d'arrivee trop basse : le fil d'eau ne descend pas.
            Banc.Verifie("un fil d'eau qui remonte -> REFOULEMENT",
                         CaniveauRules.JugerRefoulement(1.20, 1.00, 10.0),
                         VerdictRefoulement.Refoulement);
            // Une pente NULLE compte comme refoulement : l'ecoulement ne se fait pas.
            Banc.Verifie("une pente nulle compte comme refoulement",
                         CaniveauRules.JugerRefoulement(1.00, 1.00, 10.0),
                         VerdictRefoulement.Refoulement);

            // Les refus : jamais un verdict sur une donnee manquante.
            Banc.Verifie("une profondeur amont manquante -> non controlable",
                         CaniveauRules.JugerRefoulement(double.NaN, 1.00, 10.0),
                         VerdictRefoulement.NonControlable);
            Banc.Verifie("une profondeur aval manquante aussi",
                         CaniveauRules.JugerRefoulement(1.00, double.NaN, 10.0),
                         VerdictRefoulement.NonControlable);
            Banc.Verifie("une longueur nulle aussi",
                         CaniveauRules.JugerRefoulement(1.00, 1.20, 0.0),
                         VerdictRefoulement.NonControlable);
            Banc.Verifie("une longueur negative aussi",
                         CaniveauRules.JugerRefoulement(1.00, 1.20, -10.0),
                         VerdictRefoulement.NonControlable);

            foreach (VerdictRefoulement v in Enum.GetValues(typeof(VerdictRefoulement)))
            {
                Banc.Verifie("le verdict " + v + " a un nom",
                             CaniveauRules.NomVerdict(v) != null, true);
            }

            string l = CaniveauRules.LibelleRefoulement("R3", "R2", 1.20, 1.00, 10.0);
            Banc.Verifie("le libelle porte l'amont", l.Contains("R3"), true);
            Banc.Verifie("l'aval", l.Contains("R2"), true);
            Banc.Verifie("et la pente calculee", l.Contains("-2"), true);
            Banc.Verifie("sans repere, il tient quand meme",
                         CaniveauRules.LibelleRefoulement(null, null, 1.20, 1.00, 10.0)
                             .Contains("?"), true);
            Banc.Verifie("aucun libelle quand ca descend",
                         CaniveauRules.LibelleRefoulement("R2", "R3", 1.00, 1.20, 10.0),
                         null);
        }

        private static void Reperes()
        {
            Banc.Groupe("Caniveau : le repere C, ambigu");

            Banc.Verifie("C1 est ambigu", CaniveauRules.RepereAmbigu("C1"), true);
            Banc.Verifie("C12 aussi", CaniveauRules.RepereAmbigu("C12"), true);
            Banc.Verifie("la casse est ignoree", CaniveauRules.RepereAmbigu("c3"), true);
            Banc.Verifie("les espaces aussi",
                         CaniveauRules.RepereAmbigu("  C3 "), true);
            // Les autres familles de reperes ne sont pas ambigues.
            Banc.Verifie("R1 ne l'est pas", CaniveauRules.RepereAmbigu("R1"), false);
            Banc.Verifie("G1 non plus", CaniveauRules.RepereAmbigu("G1"), false);
            Banc.Verifie("SPH1 non plus", CaniveauRules.RepereAmbigu("SPH1"), false);
            // Un C seul, sans numero, n'est pas un repere.
            Banc.Verifie("un C seul n'est pas un repere",
                         CaniveauRules.RepereAmbigu("C"), false);
            // Un C suivi d'autre chose que des chiffres non plus.
            Banc.Verifie("« Cave » n'est pas un repere de caniveau",
                         CaniveauRules.RepereAmbigu("Cave"), false);
            Banc.Verifie("« C1b » non plus",
                         CaniveauRules.RepereAmbigu("C1b"), false);
            Banc.Verifie("un repere vide non plus",
                         CaniveauRules.RepereAmbigu(""), false);
            Banc.Verifie("un repere null non plus",
                         CaniveauRules.RepereAmbigu(null), false);
            // Et le prefixe employe est bien celui du vocabulaire.
            Banc.Verifie("le prefixe est C",
                         BlocsPiecesNoms.CaniveauPrefixeRepere, "C");
        }

        private static void Libelles()
        {
            Banc.Groupe("Caniveau : les libelles");

            Caniveau c = new Caniveau { Repere = "C1", EchelleX = 1.0 };
            string l = CaniveauRules.Libelle(c);
            Banc.Verifie("le libelle porte le repere", l.Contains("C1"), true);
            Banc.Verifie("et la longueur", l.Contains("2.454"), true);
            Banc.Verifie("sans alerte d'echelle", l.Contains("echelle"), false);
            Banc.Verifie("et sans alerte de repere : il n'a pas ete marque ambigu",
                         l.Contains("AMBIGU"), false);

            Caniveau etire = new Caniveau
            {
                Repere = "C2", EchelleX = 2.0, RepereAmbigu = true
            };
            string l2 = CaniveauRules.Libelle(etire);
            Banc.Verifie("la longueur suit l'echelle", l2.Contains("4.909"), true);
            Banc.Verifie("l'echelle est signalee", l2.Contains("echelle 2"), true);
            Banc.Verifie("avec sa raison",
                         l2.Contains("aucun parametre d'etirement"), true);
            Banc.Verifie("et l'ambiguite du repere aussi",
                         l2.Contains("caniveau ou colonne"), true);

            Caniveau sansRepere = new Caniveau { EchelleX = 1.0 };
            Banc.Verifie("sans repere, le nom de bloc sert",
                         CaniveauRules.Libelle(sansRepere)
                             .Contains(BlocsPiecesNoms.Caniveau), true);

            Caniveau illisible = new Caniveau { Repere = "C9", EchelleX = 0.0 };
            Banc.Verifie("une longueur illisible est dite telle",
                         CaniveauRules.Libelle(illisible)
                             .Contains("longueur illisible"), true);
            Banc.Verifie("un caniveau nul ne plante pas",
                         CaniveauRules.Libelle(null), null);
        }

        private static void Bilans()
        {
            Banc.Groupe("Caniveau : le bilan");

            BilanCaniveau b = new BilanCaniveau();
            b.Caniveaux.Add(new Caniveau { Repere = "C1", EchelleX = 1.0 });
            b.Caniveaux.Add(new Caniveau { Repere = "C2", EchelleX = 1.0,
                                           RepereAmbigu = true });
            b.Caniveaux.Add(new Caniveau { Repere = "C3", EchelleX = 2.0 });
            b.Caniveaux.Add(new Caniveau { EchelleX = 0.0 });
            b.Refoulements.Add(CaniveauRules.LibelleRefoulement(
                "R3", "R2", 1.20, 1.00, 10.0));

            string s = CaniveauRules.Bilan(b);
            Banc.Verifie("les caniveaux sont comptes", s.Contains("4 caniveau(x)"), true);
            // 2,4544 + 2,4544 + 4,9088 = 9,8176, l'illisible exclue.
            Banc.Verifie("le total exclut l'illisible", s.Contains("9.82 m"), true);
            Banc.Verifie("l'echelle modifiee est dite",
                         s.Contains("1 a l'echelle modifiee"), true);
            Banc.Verifie("l'illisible est comptee a part",
                         s.Contains("1 de longueur illisible"), true);
            // Et elle n'est PAS comptee deux fois : une insertion illisible ne figure
            // pas aussi dans les echelles modifiees.
            Banc.Verifie("l'illisible n'est pas comptee deux fois",
                         s.Contains("2 a l'echelle modifiee"), false);
            Banc.Verifie("le repere ambigu aussi",
                         s.Contains("1 a repere ambigu"), true);
            Banc.Verifie("et le refoulement aussi",
                         s.Contains("1 refoulement(s)"), true);

            BilanCaniveau vide = new BilanCaniveau();
            string sv = CaniveauRules.Bilan(vide);
            Banc.Verifie("un bilan vide se dit quand meme",
                         sv.Contains("0 caniveau(x)"), true);
            Banc.Verifie("avec un total nul", sv.Contains("0 m"), true);
            Banc.Verifie("sans parler d'echelle", sv.Contains("echelle"), false);
            Banc.Verifie("ni de refoulement", sv.Contains("refoulement"), false);
            Banc.Verifie("le rayon est NaN par defaut",
                         double.IsNaN(vide.RayonM), true);
            Banc.Verifie("un bilan nul ne plante pas",
                         CaniveauRules.Bilan(null), null);
        }

        private static void Textes()
        {
            Banc.Groupe("Caniveau : ce qui est dit, et ses sources");

            string a = CaniveauRules.AbsentDesTroisInventaires;
            Banc.Verifie("l'absence des inventaires est annoncee",
                         a.Contains("DANS AUCUN INVENTAIRE"), true);
            Banc.Verifie("le releve DXF est cite",
                         a.Contains("2,4544 x 0,25"), true);
            Banc.Verifie("les trois inventaires sont nommes",
                         a.Contains("logique_metier_plan_arod.md")
                         && a.Contains("format_plan_arod.md")
                         && a.Contains("bibliotheque_produits.json"), true);
            Banc.Verifie("avec ce qu'ils contiennent pour contraste",
                         a.Contains("0,4 x 0,3"), true);
            Banc.Verifie("et ce qu'il a malgre tout",
                         a.Contains("un PRIX"), true);

            string m = CaniveauRules.LeSeulMetreAuMetre();
            Banc.Verifie("le seul metre au metre est dit",
                         m.Contains("SEUL METRE AU METRE"), true);
            Banc.Verifie("le contraste avec l'avaloir est fait",
                         m.Contains("COTATION AValoir"), true);
            Banc.Verifie("le prix est recalcule depuis la constante",
                         m.Contains("85"), true);
            Banc.Verifie("la longueur du bloc aussi",
                         m.Contains("2,4544") || m.Contains("2.4544"), true);
            Banc.Verifie("et l'ironie est dite sans emphase",
                         m.Contains("le moins documente"), true);

            string e = CaniveauRules.EchelleSignaleePasCorrigee;
            Banc.Verifie("l'echelle est signalee et non corrigee",
                         e.Contains("SIGNALEE, PAS CORRIGEE"), true);
            Banc.Verifie("la raison est l'absence d'etirement",
                         e.Contains("AUCUN parametre d'etirement"), true);
            Banc.Verifie("la longueur est tout de meme calculee",
                         e.Contains("calculee a l'echelle"), true);
            Banc.Verifie("et l'illisible exclue plutot que comptee a 1",
                         e.Contains("EXCLUE du total"), true);

            string p = CaniveauRules.LaPanneDecriteParLaMaison;
            Banc.Verifie("la phrase du corpus est citee",
                         p.Contains("REFOULER DE R3 VERS R2"), true);
            Banc.Verifie("le relevage y est", p.Contains("RELEVEES"), true);
            Banc.Verifie("les deux consequences aussi",
                         p.Contains("POMPE DE RELEVAGE")
                         && p.Contains("SEPARATIVITE"), true);
            Banc.Verifie("sa source est nommee",
                         p.Contains("conclusions_style.md"), true);
            Banc.Verifie("et la delegation du calcul aussi",
                         p.Contains("CoupeRules.PenteReelle"), true);

            string pr = CaniveauRules.ProfondeurEtNonAltitude;
            Banc.Verifie("la reserve du modele est dite",
                         pr.Contains("PROFONDEUR"), true);
            Banc.Verifie("le passage qui l'a posee est nomme",
                         pr.Contains("COTATION SOL"), true);
            Banc.Verifie("le verdict est dit SIGNAL et non mesure",
                         pr.Contains("SIGNAL"), true);
            Banc.Verifie("et ce qui le rendrait exact est dit",
                         pr.Contains("cote de terrain absolue"), true);

            string c = CaniveauRules.LeCAmbigu;
            Banc.Verifie("l'ambiguite est annoncee",
                         c.Contains("AMBIGU"), true);
            Banc.Verifie("les deux lectures sont nommees",
                         c.Contains("CANIVEAU et la COLONNE"), true);
            Banc.Verifie("la posture de la maison est citee",
                         c.Contains("type_a_valider"), true);
            Banc.Verifie("et reprise", c.Contains("MEME POSTURE"), true);
            Banc.Verifie("avec sa justification en une ligne",
                         c.Contains("coute un metre"), true);

            string d = CaniveauRules.DeuxTramesDeuxLegendes;
            Banc.Verifie("le premier reflexe est nomme puis ecarte",
                         d.Contains("PAR TRAME"), true);
            Banc.Verifie("les deux trames sont dites",
                         d.Contains("T10 et T2"), true);
            Banc.Verifie("l'absence de repere en T10/T2 aussi",
                         d.Contains("SANS REPERE"), true);
            Banc.Verifie("le Markdown est dit ne donner qu'une variante",
                         d.Contains("QUE la variante T1"), true);
            Banc.Verifie("et le typo partage est signale",
                         d.Contains("facace"), true);

            string q = CaniveauRules.LesMemesQuestionsQueLAvaloir;
            Banc.Verifie("la lecture textuelle est posee",
                         q.Contains("AVALOIRS OU GRILLES"), true);
            Banc.Verifie("le nom de la maison est l'argument",
                         q.Contains("GRILLE caniveau"), true);
            Banc.Verifie("les onze territoires sont rappeles",
                         q.Contains("ONZE"), true);
            Banc.Verifie("l'interception sur une LIGNE est dite",
                         q.Contains("LIGNE"), true);
            Banc.Verifie("et c'est dit lecture, pas citation",
                         q.Contains("pas une citation"), true);
            Banc.Verifie("les listes ne sont pas recopiees",
                         q.Contains("non recopiees"), true);

            string h = CaniveauRules.HorsControle;
            Banc.Verifie("le hors controle va jusqu'a six",
                         h.Contains("(6)"), true);
            Banc.Verifie("la contiguite y est avec sa consequence exacte",
                         h.Contains("nombre de FILES"), true);
            Banc.Verifie("la pompe y est", h.Contains("pompe"), true);
            Banc.Verifie("la classe de grille aussi", h.Contains("D400"), true);

            string n = CaniveauRules.PourquoiAucunDessin;
            Banc.Verifie("dix-neuvieme passage sans dessin",
                         n.Contains("dix-neuvieme"), true);
            Banc.Verifie("la commande qui le pose est nommee",
                         n.Contains("commande CANIVEAU"), true);
            Banc.Verifie("le passage qui cote deja le refoulement aussi",
                         n.Contains("COTATION Pentes"), true);
            Banc.Verifie("et ce qui manquait est dit",
                         n.Contains("personne ne comptait"), true);
        }

        private static void Plafond()
        {
            Banc.Groupe("Caniveau : le plafond U+00FF");

            List<string> textes = new List<string>
            {
                CaniveauRules.AbsentDesTroisInventaires,
                CaniveauRules.LeSeulMetreAuMetre(),
                CaniveauRules.EchelleSignaleePasCorrigee,
                CaniveauRules.LaPanneDecriteParLaMaison,
                CaniveauRules.ProfondeurEtNonAltitude,
                CaniveauRules.LeCAmbigu,
                CaniveauRules.DeuxTramesDeuxLegendes,
                CaniveauRules.LesMemesQuestionsQueLAvaloir,
                CaniveauRules.HorsControle,
                CaniveauRules.PourquoiAucunDessin,
                CaniveauRules.Bilan(new BilanCaniveau()),
                CaniveauRules.LibelleRefoulement("R3", "R2", 1.20, 1.00, 10.0),
                CaniveauRules.Libelle(new Caniveau
                {
                    Repere = "C2", EchelleX = 2.0, RepereAmbigu = true
                }),
                BlocsPiecesNoms.Caniveau,
                BlocsPiecesNoms.CaniveauPrefixeRepere,
            };
            foreach (VerdictRefoulement v in Enum.GetValues(typeof(VerdictRefoulement)))
                textes.Add(CaniveauRules.NomVerdict(v));
            foreach (string e in CaniveauRules.LegendesParTrame) textes.Add(e);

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
