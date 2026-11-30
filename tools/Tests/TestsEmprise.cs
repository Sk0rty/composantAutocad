using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// Le banc des RESEAUX PUBLICS SOUS EMPRISE PRIVEE.
    ///
    /// Il tient trois choses : que le constat est le plus rare de l'index -- UN territoire
    /// --, que la question a TROIS termes dont un seul se lit au plan parce que la charte
    /// ne classe jamais par propriete, et que le test d'appartenance a l'emprise est juste,
    /// y compris sur les cas ou un lancer de rayon se trompe facilement.
    /// </summary>
    internal static class TestsEmprise
    {
        internal static void Tout()
        {
            LeReleve();
            LesTroisTermes();
            LAppartenance();
            LesVerdicts();
            Textes();
            Plafond();
        }

        private static void LeReleve()
        {
            Banc.Groupe("Emprise : un territoire sur treize");

            Banc.Verifie("CPS le pose", EmprisePriveeRules.Pose("CPS"), true);
            Banc.Verifie("la casse est ignoree", EmprisePriveeRules.Pose("cps"), true);
            Banc.Verifie("VGP ne le pose pas", EmprisePriveeRules.Pose("VGP"), false);
            Banc.Verifie("T1 non plus", EmprisePriveeRules.Pose("T1"), false);
            Banc.Verifie("un code vide non plus", EmprisePriveeRules.Pose(""), false);
            Banc.Verifie("null non plus", EmprisePriveeRules.Pose(null), false);
            Banc.Verifie("l'article", EmprisePriveeRules.ArticleUnique, "ARTICLE 65");
            Banc.Verifie("le titre", EmprisePriveeRules.TitreUnique,
                         "RESEAUX PUBLICS SOUS EMPRISE PRIVEE");
            Banc.Verifie("douze territoires ne le posent pas",
                         EmprisePriveeRules.NbTerritoiresAuTotal - 1, 12);
        }

        private static void LesTroisTermes()
        {
            Banc.Groupe("Emprise : trois termes, un seul lisible");

            Banc.Verifie("trois termes", EmprisePriveeRules.LesTroisTermes.Count, 3);
            // LES TROIS se lisent desormais. Ce temoin a exige UN SEUL, puis DEUX, et il
            // avait raison chaque fois : les trois remedes sont venus de ce mode-ci, qui
            // butait dessus -- le fond cadastral etait deja la, puis le fourreau, puis le
            // calque de propriete.
            Banc.Verifie("les trois se lisent",
                         EmprisePriveeRules.CombienDeTermesLisibles(), 3);
            Banc.Verifie("« sous emprise privee » se lit",
                         EmprisePriveeRules.TermeLisible("sous emprise privee"), true);
            Banc.Verifie("« non proteges » se lit",
                         EmprisePriveeRules.TermeLisible("non proteges"), true);
            Banc.Verifie("« reseaux publics » se lit desormais",
                         EmprisePriveeRules.TermeLisible("reseaux publics"), true);
            Banc.Verifie("et un terme inconnu ne se lit pas pour autant",
                         EmprisePriveeRules.TermeLisible("autre chose"), false);
            // Et c'est bien le fourreau qui l'ouvre.
            Banc.Verifie("le fourreau ouvre ce constat",
                         SymbolesConstatsRules.Spec(ObjetDeConstat.Fourreau).Constat,
                         "reseaux_publics_emprise_privee");

            // La raison de fond, mesuree sur la charte elle-meme : aucun des 27 calques
            // ne porte le mot « public » ni « prive ».
            int proprietaires = 0;
            foreach (string c in CalquesArod.Tous)
            {
                if (c.IndexOf("PUBLIC", StringComparison.OrdinalIgnoreCase) >= 0
                    || c.IndexOf("PRIVE", StringComparison.OrdinalIgnoreCase) >= 0)
                    proprietaires++;
            }
            // Toujours zero SUR LE RELEVE : le gabarit n'a pas gagne de calque, c'est
            // l'extension qui en cree un. La distinction est le sujet de TestsCalquePublic.
            Banc.Verifie("aucun calque de propriete au releve du gabarit",
                         proprietaires, 0);
            Banc.Verifie("le releve en compte toujours 27", CalquesArod.Tous.Count, 27);
            Banc.Verifie("mais l'extension en ajoute un qui classe par propriete",
                         CalquesArod.AjoutsDeLExtension.Contains(
                             CalquePublicRules.Calque()), true);
            // Le calque cadastral, lui, existe bien -- et c'est MATerialisation qui l'a
            // etabli. La delegation passe par lui.
            Banc.Verifie("le calque du fond est celui de MATerialisation",
                         MaterialisationRules.CalqueDuFond(), CalquesArod.Cadastre);
            Banc.Verifie("et il est dans la charte",
                         MaterialisationRules.LeCalqueEstDansLaCharte(), true);
        }

        private static void LAppartenance()
        {
            Banc.Groupe("Emprise : le test d'appartenance");

            // Un carre de 10 x 10, sommets a plat comme Reseau.Positions.
            double[] carre = { 0, 0, 10, 0, 10, 10, 0, 10 };
            Banc.Verifie("le centre est dedans",
                         EmprisePriveeRules.DansLEmprise(carre, 5, 5), true);
            Banc.Verifie("un point a gauche est dehors",
                         EmprisePriveeRules.DansLEmprise(carre, -1, 5), false);
            Banc.Verifie("un point a droite aussi",
                         EmprisePriveeRules.DansLEmprise(carre, 11, 5), false);
            Banc.Verifie("un point au-dessus aussi",
                         EmprisePriveeRules.DansLEmprise(carre, 5, 11), false);
            Banc.Verifie("un point en dessous aussi",
                         EmprisePriveeRules.DansLEmprise(carre, 5, -1), false);
            // Le cas ou un lancer de rayon se trompe facilement : la hauteur d'un sommet.
            Banc.Verifie("a la hauteur d'un sommet, a l'interieur",
                         EmprisePriveeRules.DansLEmprise(carre, 5, 0.0001), true);
            Banc.Verifie("a la hauteur d'un sommet, a l'exterieur",
                         EmprisePriveeRules.DansLEmprise(carre, 15, 0.0001), false);

            // Une emprise concave : le point du creux doit sortir. C'est le cas qu'un
            // test par simple cadre englobant raterait.
            double[] L = { 0, 0, 10, 0, 10, 4, 4, 4, 4, 10, 0, 10 };
            Banc.Verifie("dans la branche basse du L",
                         EmprisePriveeRules.DansLEmprise(L, 8, 2), true);
            Banc.Verifie("dans la branche haute du L",
                         EmprisePriveeRules.DansLEmprise(L, 2, 8), true);
            Banc.Verifie("dans le CREUX du L : dehors",
                         EmprisePriveeRules.DansLEmprise(L, 8, 8), false);

            // Les cas degeneres ne rendent JAMAIS vrai par defaut.
            Banc.Verifie("deux sommets ne font pas une surface",
                         EmprisePriveeRules.DansLEmprise(
                             new double[] { 0, 0, 10, 10 }, 5, 5), false);
            Banc.Verifie("une liste vide non plus",
                         EmprisePriveeRules.DansLEmprise(new double[0], 0, 0), false);
            Banc.Verifie("null non plus",
                         EmprisePriveeRules.DansLEmprise(null, 5, 5), false);
            Banc.Verifie("un point NaN est dehors, pas dedans",
                         EmprisePriveeRules.DansLEmprise(carre, double.NaN, 5), false);
            Banc.Verifie("un sommet NaN rend faux, il n'est pas ignore",
                         EmprisePriveeRules.DansLEmprise(
                             new double[] { 0, 0, 10, 0, double.NaN, 10, 0, 10 }, 5, 5),
                         false);
            Banc.Verifie("un infini est dehors aussi",
                         EmprisePriveeRules.DansLEmprise(
                             carre, double.PositiveInfinity, 5), false);
        }

        private static void LesVerdicts()
        {
            Banc.Groupe("Emprise : les verdicts, et la moitie de question");

            Banc.Verifie("sans fond, rien a tester",
                         EmprisePriveeRules.Juger(false, 0, 2, 1),
                         VerdictEmprise.FondAbsent);
            // Un calque present mais VIDE est un fond absent : le calque seul ne fait pas
            // une emprise, et MATerialisation disait deja la difference.
            Banc.Verifie("un calque present mais vide aussi",
                         EmprisePriveeRules.Juger(true, 0, 2, 1),
                         VerdictEmprise.FondAbsent);
            Banc.Verifie("un fond sans repere du public",
                         EmprisePriveeRules.Juger(true, 2, 0, 0),
                         VerdictEmprise.AucunRepereDuPublic);
            Banc.Verifie("le public hors de l'emprise",
                         EmprisePriveeRules.Juger(true, 2, 2, 0),
                         VerdictEmprise.PublicHorsEmprise);
            Banc.Verifie("le public dans l'emprise",
                         EmprisePriveeRules.Juger(true, 2, 2, 1),
                         VerdictEmprise.PublicSousEmprise);

            Banc.Verifie("seul ce dernier etablit la premiere moitie",
                         EmprisePriveeRules.EtablitLaPremiereMoitie(
                             VerdictEmprise.PublicSousEmprise), true);
            foreach (VerdictEmprise v in Enum.GetValues(typeof(VerdictEmprise)))
            {
                string nom = EmprisePriveeRules.NomVerdict(v);
                Banc.Verifie("le verdict " + v + " a un nom", nom != null, true);
                // Aucun verdict ne conclut « non protege » : le mode ne l'ecrira jamais.
                Banc.Verifie("et il ne dit pas « protege »",
                             nom.IndexOf("proteg",
                                         StringComparison.OrdinalIgnoreCase) >= 0, false);
                if (v != VerdictEmprise.PublicSousEmprise)
                    Banc.Verifie(v + " n'etablit pas la premiere moitie",
                                 EmprisePriveeRules.EtablitLaPremiereMoitie(v), false);
            }
        }

        private static void Textes()
        {
            Banc.Groupe("Emprise : ce que les textes disent");

            // Ce temoin attestait que la charte NE DISTINGUE PAS le public du prive.
            // C'etait exact, et c'est ce mode qui l'a etabli -- le calque A590-CANA
            // PUBLIC existe depuis, et le texte dit desormais le contraire de ce qu'il
            // disait. Le RELEVE du gabarit, lui, n'a pas bouge.
            string g = EmprisePriveeRules.LeTroisiemeTermeAUnCalqueDesormais();
            Banc.Verifie("la charte classe desormais par propriete",
                         g.Contains("CLASSE DESORMAIS PAR PROPRIETE"), true);
            Banc.Verifie("et le passage avait dit le contraire",
                         g.Contains("AVAIT DIT"), true);
            Banc.Verifie("les 27 calques y sont toujours comptes",
                         g.Contains("27"), true);
            Banc.Verifie("le nom du calque est cite",
                         g.Contains("A590-CANA PUBLIC"), true);
            Banc.Verifie("un TRACE peut desormais etre declare public",
                         g.Contains("Un TRACE peut desormais"), true);
            Banc.Verifie("et le releve du gabarit reste a 27",
                         g.Contains("reste a 27"), true);

            string p = EmprisePriveeRules.LaProtectionAUnSymboleDesormais();
            Banc.Verifie("la protection se lit desormais",
                         p.Contains("SE LIT DESORMAIS"), true);
            Banc.Verifie("et le passage avait dit le contraire",
                         p.Contains("AVAIT DIT LE"), true);
            Banc.Verifie("c'etait exact alors", p.Contains("C'etait exact"), true);
            Banc.Verifie("le nom vient du classeur de prix",
                         p.Contains("designation du classeur"), true);
            Banc.Verifie("et ce n'est pas « gaine », qui est un materiau",
                         p.Contains("GAINE est un MATERIAU"), true);
            // Ce temoin a eu trois etats, et chacun etait exact a son heure : le
            // parallele avec le relevage etait FAIT, puis RETIRE quand le relevage seul a
            // recu un symbole, et il n'a plus lieu d'etre -- les deux en ont un.
            Banc.Verifie("il dit qu'un symbole de plus avait ete demande",
                         p.Contains("un symbole de plus"), true);
            Banc.Verifie("et qu'il existe",
                         p.Contains("Ce symbole existe"), true);
            Banc.Verifie("il reste UN terme illisible",
                         p.Contains("il en reste UN"), true);
            // Ce temoin exigeait le mot JAMAIS -- « ce passage n'ecrira jamais non
            // protege ». Il ne l'ecrit plus, parce que le fourreau le lui permet.
            Banc.Verifie("le mode ne dit plus « jamais » de la protection",
                         p.IndexOf("JAMAIS", StringComparison.Ordinal) >= 0, false);

            string t = EmprisePriveeRules.LesTroisTermesSeLisent();
            Banc.Verifie("les trois termes sur trois", t.Contains("3 termes sur 3"), true);
            Banc.Verifie("MATerialisation est cite", t.Contains("MATerialisation"), true);
            Banc.Verifie("et le mode couvre la question entiere",
                         t.Contains("il la couvre entiere"), true);
            Banc.Verifie("les trois remedes sont venus de lui",
                         t.Contains("sont tous venus de ce qu'il butait dessus"), true);
            Banc.Verifie("et la reserve est renvoyee au bon endroit",
                         t.Contains("CeQueLeCalqueNeDitPas"), true);

            // La moitie etablie, selon le compte de fourreaux.
            Banc.Verifie("sans public sous l'emprise, la question ne se pose pas",
                         EmprisePriveeRules.QuelleMoitieEstEtablie(
                             VerdictEmprise.PublicHorsEmprise, 2)
                             .Contains("ne se pose pas"), true);
            Banc.Verifie("public sous l'emprise et un fourreau : les TROIS etablis",
                         EmprisePriveeRules.QuelleMoitieEstEtablie(
                             VerdictEmprise.PublicSousEmprise, 1)
                             .Contains("LES TROIS TERMES SONT ETABLIS"), true);
            Banc.Verifie("et ce qui reste est une RESERVE, pas un terme",
                         EmprisePriveeRules.QuelleMoitieEstEtablie(
                             VerdictEmprise.PublicSousEmprise, 1)
                             .Contains("une RESERVE"), true);
            Banc.Verifie("public sous l'emprise sans fourreau : le defaut est lisible",
                         EmprisePriveeRules.QuelleMoitieEstEtablie(
                             VerdictEmprise.PublicSousEmprise, 0)
                             .Contains("LISIBLE pour la premiere fois"), true);
            Banc.Verifie("et l'absence au dessin n'est pas une absence sur le terrain",
                         EmprisePriveeRules.QuelleMoitieEstEtablie(
                             VerdictEmprise.PublicSousEmprise, 0)
                             .Contains("pas une absence sur le terrain"), true);
            Banc.Verifie("un compte negatif ne fait rien planter",
                         EmprisePriveeRules.QuelleMoitieEstEtablie(
                             VerdictEmprise.PublicSousEmprise, -3) != null, true);
            // Il n'y a plus de terme illisible : la reserve porte sur la DECLARATION.
            Banc.Verifie("la reserve porte sur la declaration",
                         EmprisePriveeRules.QuelleMoitieEstEtablie(
                             VerdictEmprise.PublicSousEmprise, 1)
                             .Contains("l'operateur a declare"), true);

            string r = EmprisePriveeRules.LePlusRareDeLIndex();
            Banc.Verifie("le plus rare de l'index",
                         r.Contains("LE PLUS RARE DE TOUT L'INDEX"), true);
            Banc.Verifie("la rarete n'est pas une faiblesse",
                         r.Contains("n'est pas une faiblesse"), true);
            Banc.Verifie("la reponse est dans un acte",
                         r.Contains("dans un acte, pas dans un trace"), true);

            Banc.Verifie("un bilan nul se dit",
                         EmprisePriveeRules.Bilan(null), "aucun bilan");
            Banc.Verifie("un bilan sans fond le dit",
                         EmprisePriveeRules.Bilan(new BilanEmprise())
                             .Contains("aucun fond cadastral"), true);
            BilanEmprise b = new BilanEmprise
            {
                FondPresent = true, EntitesDuFond = 2, ReperesDuPublic = 1,
                DansLEmprise = 1, Verdict = VerdictEmprise.PublicSousEmprise
            };
            Banc.Verifie("un bilan plein porte le compte",
                         EmprisePriveeRules.Bilan(b).Contains("2 entite(s)"), true);
            Banc.Verifie("le passage ne dessine rien",
                         EmprisePriveeRules.PourquoiAucunDessin()
                             .Contains("un tiers de la question"), true);
        }

        private static void Plafond()
        {
            Banc.Groupe("Emprise : le plafond U+00FF");

            List<string> textes = new List<string>
            {
                EmprisePriveeRules.LeTroisiemeTermeAUnCalqueDesormais(),
                EmprisePriveeRules.LaProtectionAUnSymboleDesormais(),
                EmprisePriveeRules.LesTroisTermesSeLisent(),
                EmprisePriveeRules.QuelleMoitieEstEtablie(
                    VerdictEmprise.PublicSousEmprise, 0),
                EmprisePriveeRules.QuelleMoitieEstEtablie(
                    VerdictEmprise.PublicSousEmprise, 2),
                EmprisePriveeRules.QuelleMoitieEstEtablie(
                    VerdictEmprise.FondAbsent, 0),
                EmprisePriveeRules.LePlusRareDeLIndex(),
                EmprisePriveeRules.PourquoiAucunDessin(),
                EmprisePriveeRules.Bilan(null),
                EmprisePriveeRules.Bilan(new BilanEmprise()),
                EmprisePriveeRules.LibelleUnique,
                EmprisePriveeRules.TitreUnique,
                EmprisePriveeRules.ArticleUnique,
                EmprisePriveeRules.TerritoireUnique,
            };
            foreach (string s in EmprisePriveeRules.LesTroisTermes) textes.Add(s);
            foreach (VerdictEmprise v in Enum.GetValues(typeof(VerdictEmprise)))
                textes.Add(EmprisePriveeRules.NomVerdict(v));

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
