using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// Le banc du DISPOSITIF DE BROYAGE.
    ///
    /// Il tient trois choses : qu'un seul constat couvre DEUX objets -- le broyeur d'evier
    /// et le broyeur sanitaire que VGP range sous TOILETTES --, que l'interdiction est
    /// conditionnee a l'age du batiment et que ce mode ne conclut donc jamais a
    /// l'interdiction, et que le titre d'un article ne predit pas son libelle.
    /// </summary>
    internal static class TestsBroyeur
    {
        internal static void Tout()
        {
            LeReleve();
            LesDeuxObjets();
            LAgeDuBatiment();
            LesTitres();
            Textes();
            Plafond();
        }

        private static void LeReleve()
        {
            Banc.Groupe("Broyage : six territoires sur treize");

            Banc.Verifie("six annonces", BroyeurRules.NbQuiPosent, 6);
            Banc.Verifie("six releves", BroyeurRules.Territoires.Count, 6);
            Banc.Verifie("sept ne posent pas la question",
                         BroyeurRules.NbTerritoiresAuTotal - BroyeurRules.NbQuiPosent, 7);
            Banc.Verifie("T1 n'en est pas", BroyeurRules.Pose("T1"), false);
            Banc.Verifie("T2 en est", BroyeurRules.Pose("T2"), true);
            Banc.Verifie("la casse est ignoree", BroyeurRules.Pose("vgp"), true);
            Banc.Verifie("un code vide ne pose rien", BroyeurRules.Pose(""), false);
            Banc.Verifie("null non plus", BroyeurRules.Pose(null), false);

            List<string> codes = new List<string>();
            foreach (TerritoireBroyage t in BroyeurRules.Territoires)
            {
                Banc.Verifie(t.Code + " a un article",
                             t.Article != null && t.Article.Length > 0, true);
                Banc.Verifie(t.Code + " a un titre",
                             t.Titre != null && t.Titre.Length > 0, true);
                Banc.Verifie(t.Code + " a un libelle",
                             t.Libelle != null && t.Libelle.Length > 0, true);
                Banc.Verifie(t.Code + " a une forme",
                             t.Forme != FormeDuBroyage.Aucune, true);
                Banc.Verifie(t.Code + " n'est pas en double", codes.Contains(t.Code),
                             false);
                codes.Add(t.Code);
            }
            foreach (FormeDuBroyage f in Enum.GetValues(typeof(FormeDuBroyage)))
                Banc.Verifie("la forme " + f + " a un nom",
                             BroyeurRules.NomForme(f) != null, true);
            foreach (VerdictBroyage v in Enum.GetValues(typeof(VerdictBroyage)))
                Banc.Verifie("le verdict " + v + " a un nom",
                             BroyeurRules.NomVerdict(v) != null, true);
        }

        private static void LesDeuxObjets()
        {
            Banc.Groupe("Broyage : un constat, deux objets");

            ObjetDeConstat[] objets = BroyeurRules.ObjetsNommes();
            Banc.Verifie("deux objets nommes", objets.Length, 2);
            Banc.Verifie("le broyeur d'evier en est",
                         Array.IndexOf(objets, ObjetDeConstat.BroyeurEvier) >= 0, true);
            Banc.Verifie("le sanibroyeur WC aussi",
                         Array.IndexOf(objets, ObjetDeConstat.SanibroyeurWc) >= 0, true);
            // VGP est le SEUL a nommer les toilettes.
            Banc.Verifie("VGP designe le sanibroyeur",
                         BroyeurRules.Territoire("VGP").Objet,
                         ObjetDeConstat.SanibroyeurWc);
            Banc.Verifie("et son titre nomme les toilettes",
                         BroyeurRules.Territoire("VGP").Titre.Contains("TOILETTES"),
                         true);
            Banc.Verifie("il est seul dans ce cas", CombienNommentLesToilettes(), 1);
            // T10 et CPS emploient le generique : aucun objet precis.
            Banc.Verifie("T10 reste generique",
                         BroyeurRules.Territoire("T10").Objet, ObjetDeConstat.Aucun);
            Banc.Verifie("CPS aussi",
                         BroyeurRules.Territoire("CPS").Objet, ObjetDeConstat.Aucun);

            // Les deux objets sont bien ceux que la charte etendue porte, et ils ouvrent
            // bien ce constat.
            foreach (ObjetDeConstat o in objets)
            {
                Banc.Verifie("le symbole de " + o + " ouvre le constat des broyeurs",
                             SymbolesConstatsRules.Spec(o).Constat, "broyeurs");
                Banc.Verifie("et il est a la charte etendue",
                             SymbolesConstatsRules.EstSymboleDeConstat(
                                 SymbolesConstatsRules.NomDuBloc(o)), true);
            }
            Banc.Verifie("le constat recoit bien deux objets a la charte",
                         SymbolesConstatsRules.PourLeConstat("broyeurs").Length, 2);
        }

        private static int CombienNommentLesToilettes()
        {
            int n = 0;
            foreach (TerritoireBroyage t in BroyeurRules.Territoires)
            {
                if (t.Titre.Contains("TOILETTES")) n++;
            }
            return n;
        }

        private static void LAgeDuBatiment()
        {
            Banc.Groupe("Broyage : l'age du batiment n'est pas au plan");

            Banc.Verifie("quatre conditionnent au neuf",
                         BroyeurRules.QuiPose(FormeDuBroyage.InterditEnNeuf).Length, 4);
            Banc.Verifie("deux interrogent la simple presence",
                         BroyeurRules.QuiPose(FormeDuBroyage.SimplePresence).Length, 2);
            Banc.Verifie("quatre plus deux font les six",
                         BroyeurRules.QuiPose(FormeDuBroyage.InterditEnNeuf).Length
                         + BroyeurRules.QuiPose(FormeDuBroyage.SimplePresence).Length,
                         BroyeurRules.NbQuiPosent);
            Banc.Verifie("et ce sont T2 et T12 pour la presence",
                         string.Join(",", BroyeurRules.QuiPose(
                             FormeDuBroyage.SimplePresence)), "T2,T12");

            // Le verdict : sous une question conditionnee au neuf, la presence NE SUFFIT
            // PAS -- c'est le temoin central de ce mode.
            TerritoireBroyage t4 = BroyeurRules.Territoire("T4");
            TerritoireBroyage t2 = BroyeurRules.Territoire("T2");
            Banc.Verifie("sous T4, un broyeur ne conclut pas a l'interdiction",
                         BroyeurRules.Juger(t4, 1, 0),
                         VerdictBroyage.PresenceMaisAgeInconnu);
            Banc.Verifie("sous T2, la presence suffit",
                         BroyeurRules.Juger(t2, 1, 0),
                         VerdictBroyage.PresenceConstatee);
            Banc.Verifie("un sanibroyeur compte aussi sous T2",
                         BroyeurRules.Juger(t2, 0, 1),
                         VerdictBroyage.PresenceConstatee);
            Banc.Verifie("aucun des deux : rien au plan",
                         BroyeurRules.Juger(t2, 0, 0), VerdictBroyage.AucunAuPlan);
            Banc.Verifie("des comptes negatifs sont traites comme zero",
                         BroyeurRules.Juger(t4, -2, -1), VerdictBroyage.AucunAuPlan);
            Banc.Verifie("sans territoire, la presence se constate",
                         BroyeurRules.Juger(null, 1, 0),
                         VerdictBroyage.PresenceConstatee);
            // Aucun nom de verdict ne dit « interdit » : le mode ne conclut jamais.
            foreach (VerdictBroyage v in Enum.GetValues(typeof(VerdictBroyage)))
            {
                Banc.Verifie("le verdict " + v + " ne dit pas « interdit »",
                             BroyeurRules.NomVerdict(v).IndexOf(
                                 "interdit", StringComparison.OrdinalIgnoreCase) >= 0,
                             false);
            }
        }

        private static void LesTitres()
        {
            Banc.Groupe("Broyage : cinq titres pour six territoires");

            Banc.Verifie("cinq titres distincts",
                         BroyeurRules.CombienDeTitresDistincts(), 5);
            // T10 et T12 partagent le titre et NE posent pas la meme question : le titre
            // ne predit pas le libelle.
            Banc.Verifie("T10 et T12 partagent le titre",
                         BroyeurRules.Territoire("T10").Titre,
                         BroyeurRules.Territoire("T12").Titre);
            Banc.Verifie("et pourtant pas la forme",
                         BroyeurRules.Territoire("T10").Forme
                         == BroyeurRules.Territoire("T12").Forme, false);
            // Le singulier de T4 contre le pluriel de T2.
            Banc.Verifie("T2 ecrit EVIERS au pluriel",
                         BroyeurRules.Territoire("T2").Titre, "BROYEURS D'EVIERS");
            Banc.Verifie("T4 ecrit EVIER au singulier",
                         BroyeurRules.Territoire("T4").Titre, "BROYEURS D'EVIER");
            Banc.Verifie("CPS ecrit DISPOSITIFS au pluriel",
                         BroyeurRules.Territoire("CPS").Titre, "DISPOSITIFS DE BROYAGE");
        }

        private static void Textes()
        {
            Banc.Groupe("Broyage : ce que les textes disent");

            string d = BroyeurRules.UnConstatDeuxObjets();
            Banc.Verifie("un constat, deux objets",
                         d.Contains("UN CONSTAT, DEUX OBJETS"), true);
            Banc.Verifie("les toilettes de VGP sont citees",
                         d.Contains("TOILETTES - DISPOSITIF DE BROYAGE"), true);
            Banc.Verifie("et deux symboles ont ete poses",
                         d.Contains("Deux symboles ont donc ete poses"), true);

            string a = BroyeurRules.LAgeDuBatimentNEstPasAuPlan();
            Banc.Verifie("l'age n'est pas au plan",
                         a.Contains("N'EST PAS AU PLAN"), true);
            Banc.Verifie("ni date, ni permis, ni millesime",
                         a.Contains("ni numero de permis"), true);
            Banc.Verifie("TAMpon est cite en precedent",
                         a.Contains("COTATION TAMpon"), true);
            Banc.Verifie("et le mode ne conclut pas a l'interdiction",
                         a.Contains("il ne conclut pas a l'interdiction"), true);

            string c = BroyeurRules.CinqTitresPourSix();
            Banc.Verifie("cinq titres annonces",
                         c.Contains("CINQ TITRES POUR SIX"), true);
            Banc.Verifie("et le titre ne predit pas le libelle",
                         c.Contains("ne predit donc pas le libelle"), true);

            string s = BroyeurRules.SeptNePosentPas();
            Banc.Verifie("sept ne posent pas", s.Contains("SEPT TERRITOIRES"), true);
            Banc.Verifie("cela ne veut pas dire qu'ils autorisent",
                         s.Contains("ne veut pas dire qu'ils"), true);
            Banc.Verifie("troisieme fois que T1 manque a l'appel",
                         s.Contains("troisieme fois"), true);

            Banc.Verifie("un bilan nul se dit", BroyeurRules.Bilan(null), "aucun bilan");
            BilanBroyage b = new BilanBroyage
            {
                BroyeursEvier = 1, SanibroyeursWc = 0,
                Territoire = BroyeurRules.Territoire("T4"),
                Verdict = VerdictBroyage.PresenceMaisAgeInconnu
            };
            Banc.Verifie("un bilan plein nomme la forme",
                         BroyeurRules.Bilan(b).Contains("IMMEUBLE NEUF"), true);
            Banc.Verifie("et l'article",
                         BroyeurRules.Bilan(b).Contains("T4, ARTICLE 51"), true);
            Banc.Verifie("le passage ne dessine rien",
                         BroyeurRules.PourquoiAucunDessin()
                             .Contains("NE DESSINE RIEN"), true);
        }

        private static void Plafond()
        {
            Banc.Groupe("Broyage : le plafond U+00FF");

            List<string> textes = new List<string>
            {
                BroyeurRules.UnConstatDeuxObjets(),
                BroyeurRules.LAgeDuBatimentNEstPasAuPlan(),
                BroyeurRules.CinqTitresPourSix(),
                BroyeurRules.SeptNePosentPas(),
                BroyeurRules.PourquoiAucunDessin(),
                BroyeurRules.Bilan(null),
                BroyeurRules.Bilan(new BilanBroyage()),
            };
            foreach (TerritoireBroyage t in BroyeurRules.Territoires)
            {
                textes.Add(t.Code); textes.Add(t.Article); textes.Add(t.Titre);
                textes.Add(t.Libelle);
            }
            foreach (FormeDuBroyage f in Enum.GetValues(typeof(FormeDuBroyage)))
                textes.Add(BroyeurRules.NomForme(f));
            foreach (VerdictBroyage v in Enum.GetValues(typeof(VerdictBroyage)))
                textes.Add(BroyeurRules.NomVerdict(v));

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
