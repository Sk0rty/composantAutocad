using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// L'installation de chantier (`COTATION CHantier`).
    ///
    /// Ce fichier verifie d'abord un REFUS : la signalisation de chantier proprement dite
    /// n'est dans aucune source depouillee, et le texte du passage le dit d'emblee.
    ///
    /// Ce que les sources portent est verifie ensuite : le Poste 0 au forfait avec sa
    /// fourchette observee 300-1500 EUR, le stationnement a 80 EUR/jour, et surtout les
    /// TROIS HABILITATIONS du nota du bordereau -- AIPR, CATEC, SS4 -- que le plan sait
    /// rattacher a sa propre geometrie, en EMPRUNTANT les seuils de RegardCoteRules et le
    /// code materiau FC, sans en redefinir aucun.
    /// </summary>
    internal static class TestsChantier
    {
        internal static void Tout()
        {
            LeRefus();
            LAmiante();
            LAccesHumain();
            LesHabilitations();
            LeForfait();
            LeStationnement();
            LesTotaux();
            CeQuiEstDit();
            Bilans();
        }

        private static void LeRefus()
        {
            Banc.Groupe("Chantier : le refus, dit d'emblee");

            string r = ChantierRules.SignalisationAbsente;
            Banc.Verifie("le refus est annonce en tete",
                         r.StartsWith("LA SIGNALISATION DE CHANTIER PROPREMENT DITE N'EST"
                                      + " PAS DANS LES SOURCES"), true);
            Banc.Verifie("les elements manquants sont enumeres",
                         r.Contains("Panneaux, balisage, alternat"), true);
            Banc.Verifie("ni quantite ni prix unitaire",
                         r.Contains("ni une quantite, ni un prix unitaire"), true);
            Banc.Verifie("le faux ami des « cones » est desamorce",
                         r.Contains("CONES DE REDUCTION DE CANALISATION"), true);
            Banc.Verifie("l'autorite reelle est nommee",
                         r.Contains("instruction interministerielle"), true);
            Banc.Verifie("et le refus d'inventer est motive",
                         r.Contains("valeur fabriquee"), true);
            Banc.Verifie("en disant ce que le passage releve a la place",
                         r.Contains("l'INSTALLATION de chantier et les HABILITATIONS"),
                         true);
        }

        private static void LAmiante()
        {
            Banc.Groupe("Chantier : le fibrociment");

            Banc.Verifie("le code materiau est FC", ChantierRules.MateriauAmiante, "FC");
            Banc.Verifie("FC est reconnu", ChantierRules.EstAmiante("FC"), true);
            Banc.Verifie("la casse n'importe pas", ChantierRules.EstAmiante("fc"), true);
            Banc.Verifie("les espaces non plus",
                         ChantierRules.EstAmiante("  FC "), true);

            // Un materiau inconnu n'est PAS une presomption d'amiante : il faudra le
            // renseigner, pas le supposer dangereux.
            Banc.Verifie("materiau absent -> pas d'amiante",
                         ChantierRules.EstAmiante(null), false);
            Banc.Verifie("materiau vide -> pas d'amiante",
                         ChantierRules.EstAmiante(""), false);
            foreach (string m in new[] { "PP", "PVC", "F", "G", "B", "PEHD", "Cu" })
            {
                Banc.Verifie("materiau " + m + " -> pas d'amiante",
                             ChantierRules.EstAmiante(m), false);
            }
            // Et surtout pas un code qui CONTIENT FC sans l'etre.
            Banc.Verifie("un code qui contient FC n'est pas FC",
                         ChantierRules.EstAmiante("FCX"), false);
        }

        private static void LAccesHumain()
        {
            Banc.Groupe("Chantier : la descente dans un ouvrage");

            // Le harnais est PLUS confine, pas moins : CATEC couvre les deux.
            Banc.Verifie("visitable : descente humaine",
                         ChantierRules.AccesHumain(AccesRegard.Visitable), true);
            Banc.Verifie("harnais : descente humaine AUSSI",
                         ChantierRules.AccesHumain(AccesRegard.Harnais), true);
            Banc.Verifie("non qualifie : pas de descente",
                         ChantierRules.AccesHumain(AccesRegard.NonQualifie), false);
            Banc.Verifie("inconnu : pas de descente supposee",
                         ChantierRules.AccesHumain(AccesRegard.Inconnu), false);
            Banc.Verifie("pas un regard : sans objet",
                         ChantierRules.AccesHumain(AccesRegard.SansObjet), false);

            // TEMOIN : les seuils sont EMPRUNTES a RegardCoteRules, pas redefinis. On
            // passe par Acces, donc par les 1000 et 800 mm de la NF EN 476.
            Banc.Verifie("un 1000 x 1000 declenche la descente",
                         ChantierRules.AccesHumain(
                             RegardCoteRules.Acces(100.0, 100.0, true)), true);
            Banc.Verifie("un 800 x 800 aussi, par le harnais",
                         ChantierRules.AccesHumain(
                             RegardCoteRules.Acces(80.0, 80.0, true)), true);
            Banc.Verifie("un 600 x 600 non",
                         ChantierRules.AccesHumain(
                             RegardCoteRules.Acces(60.0, 60.0, true)), false);
            Banc.Verifie("pile a 800 mm : harnais, donc descente",
                         ChantierRules.AccesHumain(
                             RegardCoteRules.Acces(RegardCoteRules.HarnaisMm / 10.0,
                                                   RegardCoteRules.HarnaisMm / 10.0,
                                                   true)), true);
            Banc.Verifie("juste sous 800 mm : non",
                         ChantierRules.AccesHumain(
                             RegardCoteRules.Acces(79.9, 79.9, true)), false);
            // Et c'est la cote GOUVERNANTE, donc la plus petite, qui decide.
            Banc.Verifie("un 1200 x 600 ne se descend pas : la petite cote gouverne",
                         ChantierRules.AccesHumain(
                             RegardCoteRules.Acces(120.0, 60.0, true)), false);
        }

        private static void LesHabilitations()
        {
            Banc.Groupe("Chantier : les trois habilitations");

            Banc.Verifie("AIPR", ChantierRules.NomHabilitation(Habilitation.AIPR), "AIPR");
            Banc.Verifie("CATEC", ChantierRules.NomHabilitation(Habilitation.CATEC),
                         "CATEC");
            Banc.Verifie("SS4", ChantierRules.NomHabilitation(Habilitation.SS4), "SS4");

            // Rien ne declenche rien.
            Banc.Verifie("aucun declencheur -> liste vide",
                         ChantierRules.Habilitations(0, 0, 0).Count, 0);

            // Chacune seule.
            List<Habilitation> aipr = ChantierRules.Habilitations(3, 0, 0);
            Banc.Verifie("une enterree declenche AIPR seule", aipr.Count, 1);
            Banc.Verifie("et c'est bien AIPR", aipr[0], Habilitation.AIPR);

            List<Habilitation> catec = ChantierRules.Habilitations(0, 1, 0);
            Banc.Verifie("une descente declenche CATEC seule", catec.Count, 1);
            Banc.Verifie("et c'est bien CATEC", catec[0], Habilitation.CATEC);

            List<Habilitation> ss4 = ChantierRules.Habilitations(0, 0, 2);
            Banc.Verifie("du fibrociment declenche SS4 seule", ss4.Count, 1);
            Banc.Verifie("et c'est bien SS4", ss4[0], Habilitation.SS4);

            // Les trois, dans l'ordre du nota du bordereau.
            List<Habilitation> trois = ChantierRules.Habilitations(5, 2, 1);
            Banc.Verifie("les trois sont declenchees", trois.Count, 3);
            Banc.Verifie("dans l'ordre du nota : AIPR", trois[0], Habilitation.AIPR);
            Banc.Verifie("puis CATEC", trois[1], Habilitation.CATEC);
            Banc.Verifie("puis SS4", trois[2], Habilitation.SS4);

            // CATEC et SS4 ne dependent PAS de la situation des canalisations : un reseau
            // tout en elevation peut quand meme exiger les deux.
            List<Habilitation> elevation = ChantierRules.Habilitations(0, 1, 1);
            Banc.Verifie("sans aucune enterree, CATEC et SS4 tiennent",
                         elevation.Count, 2);
            Banc.Verifie("et AIPR n'y est pas",
                         elevation.Contains(Habilitation.AIPR), false);

            // Les explications nomment le declencheur et son compte.
            string a = ChantierRules.PourquoiHabilitation(Habilitation.AIPR, 3);
            Banc.Verifie("AIPR dit le regime de la DICT", a.Contains("DICT"), true);
            Banc.Verifie("et accorde son pluriel",
                         a.Contains("3 canalisations ENTERREES"), true);
            Banc.Verifie("le singulier aussi",
                         ChantierRules.PourquoiHabilitation(Habilitation.AIPR, 1)
                             .Contains("1 canalisation ENTERREE"), true);
            Banc.Verifie("et ce qu'il ne dit pas est borne",
                         a.Contains("pas le delai de"), true);

            string c = ChantierRules.PourquoiHabilitation(Habilitation.CATEC, 2);
            Banc.Verifie("CATEC cite les deux seuils",
                         c.Contains("1000 mm") && c.Contains("800 mm"), true);
            Banc.Verifie("et nomme la norme empruntee", c.Contains("NF EN 476"), true);
            Banc.Verifie("le harnais est dit PLUS confine",
                         c.Contains("PLUS confine, pas moins"), true);

            string s4 = ChantierRules.PourquoiHabilitation(Habilitation.SS4, 1);
            Banc.Verifie("SS4 cite le code materiau", s4.Contains("code FC"), true);
            Banc.Verifie("et la mention de la bibliotheque",
                         s4.Contains("diagnostic OBLIGATOIRE"), true);
            Banc.Verifie("avec sa source reglementaire",
                         s4.Contains("decret 96-1133"), true);
            Banc.Verifie("et le resultat du diagnostic est dit hors plan",
                         s4.Contains("n'est pas une donnee du plan"), true);
        }

        private static void LeForfait()
        {
            Banc.Groupe("Chantier : le forfait de Poste 0");

            Banc.Verifie("fourchette basse 300 EUR", ChantierRules.ForfaitMiniEuro, 300.0);
            Banc.Verifie("fourchette haute 1500 EUR",
                         ChantierRules.ForfaitMaxiEuro, 1500.0);

            Banc.Verifie("800 EUR : dans la fourchette",
                         ChantierRules.JugerForfait(800.0),
                         VerdictForfait.DansLaFourchette);
            Banc.Verifie("250 EUR : en dessous",
                         ChantierRules.JugerForfait(250.0),
                         VerdictForfait.SousLaFourchette);
            Banc.Verifie("2000 EUR : au-dessus",
                         ChantierRules.JugerForfait(2000.0),
                         VerdictForfait.AuDessusDeLaFourchette);

            // Les bornes sont INCLUSES : la fourchette est observee, pas exclusive.
            Banc.Verifie("pile 300 EUR : dedans",
                         ChantierRules.JugerForfait(ChantierRules.ForfaitMiniEuro),
                         VerdictForfait.DansLaFourchette);
            Banc.Verifie("pile 1500 EUR : dedans",
                         ChantierRules.JugerForfait(ChantierRules.ForfaitMaxiEuro),
                         VerdictForfait.DansLaFourchette);

            Banc.Verifie("non renseigne -> NonRenseigne",
                         ChantierRules.JugerForfait(0.0), VerdictForfait.NonRenseigne);
            Banc.Verifie("inconnu -> NonRenseigne",
                         ChantierRules.JugerForfait(double.NaN),
                         VerdictForfait.NonRenseigne);
            Banc.Verifie("negatif -> NonRenseigne",
                         ChantierRules.JugerForfait(-100.0),
                         VerdictForfait.NonRenseigne);

            // Et ce n'est PAS un jugement de conformite : il n'y a pas de bareme.
            Banc.Verifie("sous la fourchette n'est pas une non-conformite",
                         ChantierRules.Explication(VerdictForfait.SousLaFourchette)
                             .Contains("pas une non-conformite"), true);
            Banc.Verifie("et le passage le motive",
                         ChantierRules.Explication(VerdictForfait.SousLaFourchette)
                             .Contains("pas de bareme"), true);
            Banc.Verifie("au-dessus demande une justification par la taille",
                         ChantierRules.Explication(
                             VerdictForfait.AuDessusDeLaFourchette)
                             .Contains("taille du chantier"), true);
            Banc.Verifie("non renseigne : rien a expliquer",
                         ChantierRules.Explication(VerdictForfait.NonRenseigne), null);
        }

        private static void LeStationnement()
        {
            Banc.Groupe("Chantier : le stationnement");

            Banc.Verifie("80 EUR/jour", ChantierRules.StationnementEuroJour, 80.0);
            Banc.Verifie("10 jours -> 800 EUR",
                         Math.Round(ChantierRules.CoutStationnementEuro(10.0), 6), 800.0);
            Banc.Verifie("zero jour -> zero",
                         ChantierRules.CoutStationnementEuro(0.0), 0.0);
            Banc.Verifie("jours inconnus -> NaN",
                         double.IsNaN(ChantierRules.CoutStationnementEuro(double.NaN)),
                         true);
            Banc.Verifie("jours negatifs -> NaN",
                         double.IsNaN(ChantierRules.CoutStationnementEuro(-1.0)), true);

            // TEMOIN : les jours viennent de DeblaiRules, donc de la cadence du
            // referentiel -- la seule duree que la geometrie donne.
            double jours = DeblaiRules.JoursTerrassement(30.0);
            Banc.Verifie("30 m de reseau -> 10 jours", Math.Round(jours, 6), 10.0);
            Banc.Verifie("et donc 800 EUR de stationnement",
                         Math.Round(ChantierRules.CoutStationnementEuro(jours), 6), 800.0);
        }

        private static void LesTotaux()
        {
            Banc.Groupe("Chantier : les totaux");

            string t = ChantierRules.Total(30.0, 800.0);
            Banc.Verifie("le total donne la longueur enterree",
                         t.Contains("30.00 m de reseau enterre"), true);
            Banc.Verifie("les jours avec leur cadence",
                         t.Contains("10.00 jours de terrassement a 3 m/jour"), true);
            Banc.Verifie("le stationnement indicatif",
                         t.Contains("800.00 EUR indicatifs a 80 EUR/jour"), true);
            Banc.Verifie("et le forfait situe",
                         t.Contains("Forfait de Poste 0 annonce : 800.00 EUR"), true);
            Banc.Verifie("avec son verdict",
                         t.Contains("Dans la fourchette observee"), true);

            string sansForfait = ChantierRules.Total(30.0, 0.0);
            Banc.Verifie("forfait non renseigne : rien n'est annonce",
                         sansForfait.Contains("Forfait de Poste 0"), false);
            Banc.Verifie("mais le reste tient",
                         sansForfait.Contains("800.00 EUR indicatifs"), true);

            Banc.Verifie("longueur nulle -> null", ChantierRules.Total(0.0, 800.0), null);
            Banc.Verifie("longueur inconnue -> null",
                         ChantierRules.Total(double.NaN, 800.0), null);
        }

        private static void CeQuiEstDit()
        {
            Banc.Groupe("Chantier : ce qui est dit et ce qui ne l'est pas");

            // Le Poste 0 : ses sept lignes et son metre nul.
            string p = ChantierRules.PosteZero;
            Banc.Verifie("les sept lignes sont au forfait",
                         p.Contains("sept lignes toutes au FORFAIT"), true);
            Banc.Verifie("la DICT y figure", p.Contains("DICT"), true);
            Banc.Verifie("le stationnement aussi",
                         p.Contains("frais de stationnement"), true);
            Banc.Verifie("la protection et le nettoyage aussi",
                         p.Contains("protection et nettoyage"), true);
            Banc.Verifie("le metre est dit nul par construction",
                         p.Contains("METRE : AUCUN, par construction"), true);
            Banc.Verifie("la fourchette observee est citee",
                         p.Contains("300 a 1500 EUR"), true);
            Banc.Verifie("et la distinction calculer / situer est tenue",
                         p.Contains("il peut le SITUER"), true);

            // Le cantonnement et sa condition.
            Banc.Verifie("le cantonnement est conditionnel",
                         ChantierRules.Cantonnement.Contains("NON FACTURE"), true);
            Banc.Verifie("et la condition est dite hors plan",
                         ChantierRules.Cantonnement.Contains("negociation"), true);

            // L'anomalie de rangement, signalee et non masquee.
            string an = ChantierRules.AnomalieStationnement;
            Banc.Verifie("l'anomalie est annoncee",
                         an.Contains("ANOMALIE SIGNALEE"), true);
            Banc.Verifie("le bloc en cause est nomme", an.Contains("PERSONNEL"), true);
            Banc.Verifie("mais le classeur confirme le rangement",
                         an.Contains("le classeur le confirme"), true);
            Banc.Verifie("donc le prix est employe tel quel",
                         an.Contains("employe tel quel"), true);
            Banc.Verifie("et l'estimation est dite controle de vraisemblance",
                         an.Contains("VRAISEMBLANCE"), true);
            Banc.Verifie("pas remplacement du forfait",
                         an.Contains("pas son remplacement"), true);

            Banc.Verifie("le delai de la DICT est dit hors portee",
                         ChantierRules.HorsControle.Contains("DELAI de la DICT"), true);
            Banc.Verifie("le diagnostic amiante : ou, pas le resultat",
                         ChantierRules.HorsControle.Contains("pas son resultat"), true);
            Banc.Verifie("le reglement de l'EPT est dit primer",
                         ChantierRules.HorsControle.Contains("prime"), true);
            Banc.Verifie("et le passage dit ce qu'il ne fait pas",
                         ChantierRules.HorsControle.Contains("pas comment baliser"), true);

            Banc.Verifie("le passage dit qu'il ne dessine rien",
                         ChantierRules.PourquoiAucunDessin.Contains("ne DESSINE rien"),
                         true);
            Banc.Verifie("et le constate avec ironie mesuree",
                         ChantierRules.PourquoiAucunDessin.Contains(
                             "est precisement ce que les sources ne donnent pas"), true);

            // Plafond du gabarit sur tout ce que le passage produit.
            List<string> textes = new List<string>
            {
                ChantierRules.SignalisationAbsente, ChantierRules.PosteZero,
                ChantierRules.Cantonnement, ChantierRules.AnomalieStationnement,
                ChantierRules.HorsControle, ChantierRules.PourquoiAucunDessin,
                ChantierRules.Total(30.0, 800.0),
                ChantierRules.Explication(VerdictForfait.SousLaFourchette),
                ChantierRules.Explication(VerdictForfait.DansLaFourchette),
                ChantierRules.Explication(VerdictForfait.AuDessusDeLaFourchette),
                ChantierRules.Explication(0, 0), ChantierRules.Explication(0, 5)
            };
            foreach (Habilitation h in new[] { Habilitation.AIPR, Habilitation.CATEC,
                                               Habilitation.SS4 })
            {
                textes.Add(ChantierRules.NomHabilitation(h));
                textes.Add(ChantierRules.PourquoiHabilitation(h, 1));
                textes.Add(ChantierRules.PourquoiHabilitation(h, 4));
            }
            foreach (string x in textes)
            {
                if (x == null) continue;
                int maxi = 0;
                foreach (char c in x) if (c > maxi) maxi = c;
                Banc.Verifie("aucun caractere au-dela de U+00FF ("
                             + x.Substring(0, Math.Min(22, x.Length)) + ")",
                             maxi <= 0xFF, true);
            }
        }

        private static void Bilans()
        {
            Banc.Groupe("Chantier : bilans");

            Banc.Verifie("bilan nul -> null", ChantierRules.Bilan(null), null);

            BilanChantier vide = new BilanChantier();
            Banc.Verifie("rien d'examine : le bilan le dit",
                         ChantierRules.Bilan(vide).Contains("aucune canalisation"), true);
            vide.Examinees = 4;
            Banc.Verifie("examine mais rien de declenche : le bilan le dit aussi",
                         ChantierRules.Bilan(vide),
                         "Aucune habilitation declenchee par ce plan.");

            BilanChantier b = new BilanChantier
            {
                Enterrees = 5, AccesHumain = 2, Amiante = 1, Examinees = 7
            };
            string s = ChantierRules.Bilan(b);
            Banc.Verifie("les enterrees au pluriel",
                         s.Contains("5 canalisations enterrees"), true);
            Banc.Verifie("les descentes au pluriel",
                         s.Contains("2 ouvrages a descente humaine"), true);
            Banc.Verifie("et le fibrociment au singulier",
                         s.Contains("1 canalisation en fibrociment"), true);

            BilanChantier un = new BilanChantier { Enterrees = 1, Examinees = 1 };
            Banc.Verifie("une seule : singulier",
                         ChantierRules.Bilan(un), "1 canalisation enterree");

            Banc.Verifie("des enterrees : pas d'explication a donner",
                         ChantierRules.Explication(3, 7), null);
            Banc.Verifie("rien d'examine : le reseau est en cause",
                         ChantierRules.Explication(0, 0).Contains("raccordement"), true);
            // Et le point important : CATEC et SS4 ne dependent pas de la situation.
            Banc.Verifie("tout en elevation : AIPR tombe",
                         ChantierRules.Explication(0, 5).Contains("pas d'AIPR"), true);
            Banc.Verifie("mais CATEC et SS4 restent possibles",
                         ChantierRules.Explication(0, 5)
                             .Contains("CATEC et SS4 restent possibles"), true);
        }
    }
}
