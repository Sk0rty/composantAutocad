using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// Les essais de reception (`COTATION ESSais`).
    ///
    /// Ce fichier verifie d'abord un REFUS : le protocole releve de la NF EN 1610, que le
    /// referentiel nomme deux fois et ne developpe jamais -- norme payante, non reproduite.
    /// Consequence : le plan ne peut meme pas COMPTER les essais, car c'est le protocole
    /// qui fixe l'unite d'epreuve.
    ///
    /// Le temoin central est la CHAINE D'ASSEMBLAGE du classeur, appliquee aux deux essais
    /// que le referentiel tarife : penetrometre 1300 EUR de revient -> 1820 EUR au devis,
    /// carottage 732 -> 1030. Facteur 1,40 exactement, puis arrondi au-dessus a la dizaine.
    /// </summary>
    internal static class TestsEssais
    {
        internal static void Tout()
        {
            LeRefus();
            LesDeuxEssais();
            LaChaine();
            LesLignes();
            LePerimetre();
            LaCorrectionDesCouts();
            Bilans();
        }

        private static void LeRefus()
        {
            Banc.Groupe("Essais : le refus, dit d'emblee");

            string r = EssaisRules.ProtocoleNonSpecifie;
            Banc.Verifie("le refus ouvre le passage",
                         r.StartsWith("LE PROTOCOLE DES ESSAIS DE RECEPTION N'EST PAS DANS"
                                      + " LES SOURCES"), true);
            Banc.Verifie("la norme en cause est nommee", r.Contains("NF EN 1610"), true);
            Banc.Verifie("ses deux mentions au referentiel sont citees",
                         r.Contains("regles_conception.md S12")
                         && r.Contains("regles_de_l_art.md SF"), true);
            Banc.Verifie("elle est dite payante et non reproduite",
                         r.Contains("norme PAYANTE"), true);
            Banc.Verifie("et rien n'en est devine",
                         r.Contains("aucune valeur n'en est devinee"), true);

            // LA consequence qu'il serait tentant de taire : sans protocole, meme le
            // NOMBRE d'essais est hors d'atteinte.
            Banc.Verifie("le plan ne peut pas compter les essais",
                         r.Contains("ne peut meme pas COMPTER les essais"), true);
            Banc.Verifie("et la raison est donnee : l'unite d'epreuve",
                         r.Contains("unite d'epreuve"), true);
            Banc.Verifie("ce qui reste est nomme : le perimetre",
                         r.Contains("PERIMETRE"), true);
        }

        private static void LesDeuxEssais()
        {
            Banc.Groupe("Essais : les deux essais tarifes");

            Banc.Verifie("carottage 732 EUR", EssaisRules.CarottageEuro, 732.0);
            Banc.Verifie("penetrometre 1300 EUR", EssaisRules.PenetrometreEuro, 1300.0);
            Banc.Verifie("le revient du carottage",
                         EssaisRules.RevientEuro(EssaiSousTraite.Carottage), 732.0);
            Banc.Verifie("le revient du penetrometre",
                         EssaisRules.RevientEuro(EssaiSousTraite.Penetrometre), 1300.0);

            // Le penetrometre EST le controle de compactage que COMpactage ne pouvait que
            // nommer : le nom le dit, pour que le lien ne se perde pas.
            Banc.Verifie("le penetrometre est nomme comme controle de compactage",
                         EssaisRules.NomEssai(EssaiSousTraite.Penetrometre)
                             .Contains("controle de compactage"), true);
            Banc.Verifie("et le texte fait le lien avec COTATION COMpactage",
                         EssaisRules.DeuxEssaisTarifes.Contains("COTATION COMpactage"),
                         true);

            // L'unite est ABSENTE, et c'est la raison pour laquelle ces prix ne se
            // multiplient pas -- meme discipline que l'asphalte et le grillage.
            Banc.Verifie("l'absence d'unite est dite",
                         EssaisRules.DeuxEssaisTarifes.Contains("ne portent PAS leur"
                                                                + " unite"), true);
            Banc.Verifie("le contraste avec « Pavage m2 » est fait",
                         EssaisRules.DeuxEssaisTarifes.Contains("Pavage m2"), true);
            Banc.Verifie("et la conclusion : un prix par intervention",
                         EssaisRules.DeuxEssaisTarifes.Contains("PAR INTERVENTION"), true);
        }

        private static void LaChaine()
        {
            Banc.Groupe("Essais : la chaine d'assemblage (temoin)");

            Banc.Verifie("FG sous-traitant 1,20", EssaisRules.FgSousTraitant, 1.20);
            Banc.Verifie("aleas 1,05", EssaisRules.Aleas, 1.05);
            Banc.Verifie("marge 10 %", EssaisRules.Marge, 0.10);

            // Le facteur tombe juste : 1,20 x 1,05 / 0,90 = 1,40 EXACTEMENT.
            Banc.Verifie("le facteur de chaine vaut 1,40 exactement",
                         Math.Round(EssaisRules.FacteurChaine(), 10), 1.4);

            // TEMOIN : les deux prix de devis, calcules par la chaine du classeur.
            Banc.Verifie("penetrometre : 1300 de revient -> 1820 au devis",
                         EssaisRules.PrixDevisEuro(EssaisRules.PenetrometreEuro), 1820.0);
            Banc.Verifie("carottage : 732 de revient -> 1030 au devis",
                         EssaisRules.PrixDevisEuro(EssaisRules.CarottageEuro), 1030.0);

            // La marge est une marge SUR PRIX DE VENTE : la confondre avec un x1,10
            // sous-estimerait. Le banc chiffre l'ecart.
            double parDivision = 1300 * 1.20 * 1.05 / 0.90;
            double parMultiplication = 1300 * 1.20 * 1.05 * 1.10;
            Banc.Verifie("la marge en division donne plus qu'un x1,10",
                         parDivision > parMultiplication, true);
            Banc.Verifie("diviser par 0,90 majore de 11,1 %, non de 10 %",
                         Math.Round((1.0 / 0.90 - 1.0) * 100, 1), 11.1);
            Banc.Verifie("et un x1,10 sous-estimerait le prix de 1 %",
                         Math.Round((parDivision / parMultiplication - 1.0) * 100, 1),
                         1.0);

            // L'arrondi est AU-DESSUS, a la dizaine -- et un multiple exact de 10 ne doit
            // pas gagner une dizaine. 1820 tombe pile.
            Banc.Verifie("1820 tombe pile : pas de dizaine de trop",
                         Math.Round(1300 * 1.20 * 1.05 / 0.90, 6), 1820.0);
            Banc.Verifie("et l'arrondi le laisse a 1820",
                         EssaisRules.PrixDevisEuro(1300.0), 1820.0);
            // Un revient qui donne pile un multiple de 10 apres chaine.
            Banc.Verifie("un revient de 1000 -> 1400 pile",
                         EssaisRules.PrixDevisEuro(1000.0), 1400.0);
            // Et un qui ne tombe pas juste monte a la dizaine suivante.
            Banc.Verifie("un revient de 1001 -> 1410, arrondi AU-DESSUS",
                         EssaisRules.PrixDevisEuro(1001.0), 1410.0);
            Banc.Verifie("revient nul -> devis nul", EssaisRules.PrixDevisEuro(0.0), 0.0);
            Banc.Verifie("revient inconnu -> NaN",
                         double.IsNaN(EssaisRules.PrixDevisEuro(double.NaN)), true);
            Banc.Verifie("revient negatif -> NaN",
                         double.IsNaN(EssaisRules.PrixDevisEuro(-10.0)), true);

            // La chaine est dite en entier, avec ses huit etapes et le desaccord d'arrondi.
            string c = EssaisRules.ChaineAssemblage;
            Banc.Verifie("les 5 % de petites fournitures sont dits",
                         c.Contains("5 % de petites fournitures"), true);
            Banc.Verifie("le FG materiel de 1,25 aussi",
                         c.Contains("FM x 1,25"), true);
            Banc.Verifie("le FG personnel distingue enterre et elevation",
                         c.Contains("1,30 en enterre (1,25 en elevation)"), true);
            Banc.Verifie("le FG sous-traitant est en capitales",
                         c.Contains("SOUS-TRAITANTS x 1,20"), true);
            Banc.Verifie("le chiffre de la majoration reelle est donne",
                         c.Contains("majore de 11,1 %"), true);
            Banc.Verifie("et le cout de la confusion",
                         c.Contains("sous-estimerait le prix de 1 %"), true);
            Banc.Verifie("la marge est dite EN DIVISION",
                         c.Contains("EN DIVISION"), true);
            Banc.Verifie("et sur prix de VENTE", c.Contains("PRIX DE VENTE"), true);
            // LE POINT DELICAT : le referentiel se contredit sur l'arrondi, et c'est dit.
            Banc.Verifie("le desaccord d'arrondi est signale",
                         c.Contains("DESACCORD SIGNALE"), true);
            Banc.Verifie("les deux formes en desaccord sont citees",
                         c.Contains("ROUNDUP(..., -10)"), true);
            Banc.Verifie("Excel et son -1 sont nommes",
                         c.Contains("avec -1"), true);
            Banc.Verifie("et l'arbitrage est motive, non silencieux",
                         c.Contains("plutot que tranche en silence"), true);
        }

        private static void LesLignes()
        {
            Banc.Groupe("Essais : lignes de tarif");

            string p = EssaisRules.Ligne(EssaiSousTraite.Penetrometre);
            Banc.Verifie("la ligne nomme l'essai", p.StartsWith("penetrometre"), true);
            Banc.Verifie("elle donne le revient", p.Contains("1300.00 EUR de revient"),
                         true);
            Banc.Verifie("et le prix de devis", p.Contains("1820.00 EUR au devis"), true);
            Banc.Verifie("et rappelle l'absence d'unite",
                         p.Contains("unite absente du fichier"), true);

            string c = EssaisRules.Ligne(EssaiSousTraite.Carottage);
            Banc.Verifie("le carottage aussi", c.Contains("1030.00 EUR au devis"), true);

            List<string> textes = new List<string>
            {
                p, c,
                EssaisRules.NomEssai(EssaiSousTraite.Carottage),
                EssaisRules.NomEssai(EssaiSousTraite.Penetrometre),
                EssaisRules.ProtocoleNonSpecifie, EssaisRules.DeuxEssaisTarifes,
                EssaisRules.ChaineAssemblage, EssaisRules.LectureDesCouts,
                EssaisRules.SequenceITVChemisage, EssaisRules.MeteoTronquee,
                EssaisRules.HorsControle, EssaisRules.PourquoiAucunDessin,
                EssaisRules.Perimetre(new BilanEssais
                {
                    Troncons = 7, LongueurM = 62.0, Regards = 9, AccesHumain = 2,
                    Examinees = 8
                })
            };
            foreach (string x in textes)
            {
                if (x == null) continue;
                int maxi = 0;
                foreach (char ch in x) if (ch > maxi) maxi = ch;
                Banc.Verifie("aucun caractere au-dela de U+00FF ("
                             + x.Substring(0, Math.Min(22, x.Length)) + ")",
                             maxi <= 0xFF, true);
            }
        }

        private static void LePerimetre()
        {
            Banc.Groupe("Essais : le perimetre");

            BilanEssais b = new BilanEssais
            {
                Troncons = 7, LongueurM = 62.0, Regards = 9, AccesHumain = 2,
                Examinees = 8
            };
            string t = EssaisRules.Perimetre(b);
            Banc.Verifie("les troncons sont comptes",
                         t.Contains("7 troncons enterres"), true);
            Banc.Verifie("la longueur developpee aussi",
                         t.Contains("62.00 m developpes"), true);
            Banc.Verifie("les ouvrages aussi", t.Contains("9 ouvrages"), true);
            Banc.Verifie("les descentes humaines renvoient a CHantier",
                         t.Contains("CATEC, voir COTATION CHantier"), true);
            // ET LA RESERVE, qui est le coeur du passage.
            Banc.Verifie("le nombre d'essais est dit non deductible",
                         t.Contains("n'est pas deductible du plan"), true);

            BilanEssais sansDescente = new BilanEssais
            {
                Troncons = 3, LongueurM = 20.0, Regards = 4, Examinees = 3
            };
            Banc.Verifie("sans descente : rien n'est annonce",
                         EssaisRules.Perimetre(sansDescente).Contains("CATEC"), false);

            BilanEssais sansLongueur = new BilanEssais
            {
                Troncons = 3, LongueurM = double.NaN, Regards = 4, Examinees = 3
            };
            Banc.Verifie("longueur inconnue : pas de metres inventes",
                         EssaisRules.Perimetre(sansLongueur).Contains("developpes"), false);
            Banc.Verifie("mais les troncons restent comptes",
                         EssaisRules.Perimetre(sansLongueur).Contains("3 troncons"), true);

            Banc.Verifie("aucun troncon -> null",
                         EssaisRules.Perimetre(new BilanEssais { Examinees = 4 }), null);
            Banc.Verifie("bilan nul -> null", EssaisRules.Perimetre(null), null);

            // Le singulier.
            BilanEssais un = new BilanEssais
            {
                Troncons = 1, LongueurM = 8.0, Regards = 1, Examinees = 1
            };
            Banc.Verifie("un seul troncon : singulier",
                         EssaisRules.Perimetre(un).Contains("1 troncon enterre"), true);
            Banc.Verifie("un seul ouvrage : singulier",
                         EssaisRules.Perimetre(un).Contains("1 ouvrage"), true);
        }

        private static void LaCorrectionDesCouts()
        {
            Banc.Groupe("Essais : la correction de lecture des couts");

            string l = EssaisRules.LectureDesCouts;
            Banc.Verifie("les deux passages concernes sont nommes",
                         l.Contains("COTATION DEblai") && l.Contains("COTATION REFection"),
                         true);
            Banc.Verifie("les deux chiffres sont rappeles",
                         l.Contains("110 EUR/m3") && l.Contains("155 EUR/m2"), true);
            Banc.Verifie("leur statut est dit : couts de revient",
                         l.Contains("COUTS DE REVIENT"), true);
            Banc.Verifie("ce qui manquait est dit : l'etiquette, pas le chiffre",
                         l.Contains("c'est leur etiquette qui manquait"), true);
            Banc.Verifie("le facteur de chaine est chiffre",
                         l.Contains("1,20 x 1,05 / 0,90"), true);
            Banc.Verifie("et l'ecart sur le pave aussi",
                         l.Contains("44 % d'ecart"), true);

            // Et le temoin arithmetique de cet ecart : le pave, dont la matiere passe par
            // le FG fourniture (1,25) et la pose par le FG sous-traitant (1,20).
            double revient = RefectionRules.PrixEuroM2(Finition.Paves);
            Banc.Verifie("le revient du pave pose vaut 155", revient, 155.0);
            double devis = (RefectionRules.PaveFournitureEuroM2 * 1.25
                            + RefectionRules.PavagePoseEuroM2 * EssaisRules.FgSousTraitant)
                           * EssaisRules.Aleas / (1.0 - EssaisRules.Marge);
            Banc.Verifie("le pave au devis approche 223 EUR/m2",
                         Math.Round(devis, 2), 222.83);
            Banc.Verifie("soit 44 % au-dessus du revient",
                         Math.Round((devis / revient - 1.0) * 100, 0), 44.0);

            // Les chiffres des passages precedents n'ont PAS bouge : c'est la lecture qui
            // est completee, pas le calcul qui est corrige.
            Banc.Verifie("DEblai garde son prix de revient",
                         DeblaiRules.PrixGravatEuroM3, 110.0);
            Banc.Verifie("REFection garde le sien",
                         RefectionRules.PrixEuroM2(Finition.Paves), 155.0);

            // La sequence d'ITV, nommee sans etre comptee.
            string s = EssaisRules.SequenceITVChemisage;
            Banc.Verifie("les trois ITV du chemisage sont nommees",
                         s.Contains("TROIS"), true);
            Banc.Verifie("dont l'ITV de controle, qui est une reception",
                         s.Contains("ITV DE CONTROLE"), true);
            Banc.Verifie("mais le chemisage est dit hors donnees du plan",
                         s.Contains("pas une donnee du plan"), true);
            Banc.Verifie("et son metre est dit par tir", s.Contains("par TIR"), true);

            // La source tronquee : signalee, non devinee.
            string m = EssaisRules.MeteoTronquee;
            Banc.Verifie("la troncature de la source est signalee",
                         m.Contains("LA SOURCE EST TRONQUEE"), true);
            Banc.Verifie("la borne basse connue est citee", m.Contains("5 degres"), true);
            Banc.Verifie("la borne haute est dite manquante",
                         m.Contains("A LA PLACE DE LA BORNE HAUTE"), true);
            Banc.Verifie("et rien n'est devine",
                         m.Contains("rien a deviner"), true);
            Banc.Verifie("avec l'endroit ou la trouver",
                         m.Contains("fiche du produit"), true);

            Banc.Verifie("le passage dit ce qu'il ne dit pas",
                         EssaisRules.HorsControle.Contains("ni combien ni comment"), true);
            Banc.Verifie("et qu'il ne dessine rien",
                         EssaisRules.PourquoiAucunDessin.Contains("ne DESSINE rien"), true);
        }

        private static void Bilans()
        {
            Banc.Groupe("Essais : bilans");

            Banc.Verifie("bilan nul -> null", EssaisRules.Bilan(null), null);
            Banc.Verifie("rien d'examine : le bilan le dit",
                         EssaisRules.Bilan(new BilanEssais())
                             .Contains("aucune canalisation"), true);
            Banc.Verifie("aucun troncon enterre : les essais sont sans objet",
                         EssaisRules.Bilan(new BilanEssais { Examinees = 4 })
                             .Contains("n'ont pas d'objet"), true);

            BilanEssais b = new BilanEssais
            {
                Troncons = 7, Regards = 9, Examinees = 8
            };
            string s = EssaisRules.Bilan(b);
            Banc.Verifie("les troncons a eprouver", s.Contains("7 troncons a eprouver"),
                         true);
            Banc.Verifie("et les ouvrages", s.Contains("9 ouvrages"), true);

            BilanEssais un = new BilanEssais { Troncons = 1, Regards = 1, Examinees = 1 };
            Banc.Verifie("un seul : singulier",
                         EssaisRules.Bilan(un), "1 troncon a eprouver · 1 ouvrage");
        }
    }
}
