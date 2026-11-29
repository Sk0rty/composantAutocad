using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// Le banc de la VIDANGE DE PISCINE.
    ///
    /// Il tient quatre choses : que CINQ conditions distinctes portent une seule question
    /// et qu'elles ne s'impliquent pas, que T10 CLASSE au lieu de reprocher, que l'article
    /// de T10 porte une coquille d'OCR relevee telle quelle, et que le symbole ouvre la
    /// precondition sans ouvrir la question -- une vidange est un evenement.
    /// </summary>
    internal static class TestsPiscine
    {
        internal static void Tout()
        {
            LeReleve();
            LesConditions();
            LeCasDeT10();
            LaCoquille();
            LeVerdict();
            Textes();
            Plafond();
        }

        private static void LeReleve()
        {
            Banc.Groupe("Piscine : douze territoires sur treize");

            Banc.Verifie("douze annonces", PiscineRules.NbQuiPosent, 12);
            Banc.Verifie("douze releves", PiscineRules.Territoires.Count, 12);
            Banc.Verifie("T5 n'en est pas", PiscineRules.Pose("T5"), false);
            Banc.Verifie("et il est le seul absent",
                         PiscineRules.NbTerritoiresAuTotal
                         - PiscineRules.NbQuiPosent, 1);
            Banc.Verifie("T1 en est", PiscineRules.Pose("T1"), true);
            Banc.Verifie("la casse est ignoree", PiscineRules.Pose("cps"), true);
            Banc.Verifie("un code vide ne pose rien", PiscineRules.Pose(""), false);
            Banc.Verifie("la cle canonique", PiscineRules.CleCanonique, "Q023");

            List<string> codes = new List<string>();
            foreach (TerritoireVidange t in PiscineRules.Territoires)
            {
                Banc.Verifie(t.Code + " a un article",
                             t.Article != null && t.Article.Length > 0, true);
                Banc.Verifie(t.Code + " a un titre",
                             t.Titre != null && t.Titre.Length > 0, true);
                Banc.Verifie(t.Code + " a au moins un libelle",
                             t.Libelles.Count >= 1, true);
                Banc.Verifie(t.Code + " a une condition",
                             t.Condition != ConditionDeVidange.Aucune, true);
                Banc.Verifie(t.Code + " n'est pas en double",
                             codes.Contains(t.Code), false);
                codes.Add(t.Code);
            }
            // T12 range la question sous une ANNEXE, pas un article numerote.
            Banc.Verifie("T12 la range sous une annexe",
                         PiscineRules.Territoire("T12").Article, "ANNEXE PISCINES");
            // CPS et VGP partagent le numero, pas le titre.
            Banc.Verifie("CPS et VGP partagent l'article",
                         PiscineRules.Territoire("CPS").Article,
                         PiscineRules.Territoire("VGP").Article);
            Banc.Verifie("mais pas le titre",
                         PiscineRules.Territoire("CPS").Titre
                         == PiscineRules.Territoire("VGP").Titre, false);
            Banc.Verifie("et CPS restreint aux piscines familiales",
                         PiscineRules.Territoire("CPS").Titre.Contains("FAMILIALES"),
                         true);
        }

        private static void LesConditions()
        {
            Banc.Groupe("Piscine : cinq conditions, et elles ne s'impliquent pas");

            // Six conditions employees en tout, dont la classification de T10 : cinq sont
            // des reproches, la sixieme n'en est pas un.
            ConditionDeVidange[] employees = PiscineRules.ConditionsEmployees();
            Banc.Verifie("six conditions employees", employees.Length, 6);
            Banc.Verifie("dont la classification de T10",
                         Array.IndexOf(employees,
                             ConditionDeVidange.UneClassification) >= 0, true);
            Banc.Verifie("donc cinq reproches distincts", employees.Length - 1, 5);

            Banc.Verifie("deux interdisent sans condition",
                         PiscineRules.QuiPose(
                             ConditionDeVidange.InterditeSansCondition).Length, 2);
            Banc.Verifie("quatre visent le reseau EU",
                         PiscineRules.QuiPose(ConditionDeVidange.AuReseauEu).Length, 4);
            Banc.Verifie("et ce sont T6, T7, T8 et T9",
                         string.Join(",", PiscineRules.QuiPose(
                             ConditionDeVidange.AuReseauEu)), "T6,T7,T8,T9");
            Banc.Verifie("deux visent l'absence d'autorisation",
                         PiscineRules.QuiPose(
                             ConditionDeVidange.SansAutorisation).Length, 2);
            Banc.Verifie("un seul vise la dechloration",
                         PiscineRules.QuiPose(
                             ConditionDeVidange.SansDechloration).Length, 1);
            Banc.Verifie("et c'est T12",
                         string.Join(",", PiscineRules.QuiPose(
                             ConditionDeVidange.SansDechloration)), "T12");
            Banc.Verifie("deux visent la non-conformite",
                         PiscineRules.QuiPose(ConditionDeVidange.NonConforme).Length, 2);
            Banc.Verifie("un seul classe",
                         PiscineRules.QuiPose(
                             ConditionDeVidange.UneClassification).Length, 1);
            // La somme retombe sur les douze.
            int somme = 0;
            foreach (ConditionDeVidange c in employees)
                somme += PiscineRules.QuiPose(c).Length;
            Banc.Verifie("et la somme fait les douze", somme, PiscineRules.NbQuiPosent);

            foreach (ConditionDeVidange c in Enum.GetValues(typeof(ConditionDeVidange)))
                Banc.Verifie("la condition " + c + " a un nom",
                             PiscineRules.NomCondition(c) != null, true);
        }

        private static void LeCasDeT10()
        {
            Banc.Groupe("Piscine : T10 classe au lieu de reprocher");

            TerritoireVidange t10 = PiscineRules.Territoire("T10");
            Banc.Verifie("T10 pose trois questions", t10.Libelles.Count, 3);
            Banc.Verifie("et c'est une classification",
                         t10.Condition, ConditionDeVidange.UneClassification);
            Banc.Verifie("aucune ne contient le mot « vidange »",
                         t10.Libelles[0].IndexOf("vidange",
                             StringComparison.OrdinalIgnoreCase) >= 0, false);
            Banc.Verifie("la premiere trie le circuit",
                         t10.Libelles[0].Contains("circuit ferme"), true);
            Banc.Verifie("la deuxieme l'evacuation",
                         t10.Libelles[1].Contains("evacuation"), true);
            Banc.Verifie("la troisieme le statut public",
                         t10.Libelles[2].Contains("public"), true);
            // Les onze autres posent UN libelle chacun, et il parle de vidange.
            int unSeul = 0, avecVidange = 0;
            foreach (TerritoireVidange t in PiscineRules.Territoires)
            {
                if (t.Code == "T10") continue;
                if (t.Libelles.Count == 1) unSeul++;
                if (t.Libelles[0].IndexOf("Vidange",
                        StringComparison.OrdinalIgnoreCase) >= 0) avecVidange++;
            }
            Banc.Verifie("les onze autres n'ont qu'un libelle", unSeul, 11);
            Banc.Verifie("et tous parlent de vidange", avecVidange, 11);
        }

        private static void LaCoquille()
        {
            Banc.Groupe("Piscine : la coquille d'OCR de T10");

            Banc.Verifie("l'article de T10 est releve tel quel",
                         PiscineRules.Territoire("T10").Article,
                         PiscineRules.ArticleDeT10AvecSaCoquille);
            Banc.Verifie("et il s'ecrit « ARTICLE 2O »",
                         PiscineRules.ArticleDeT10AvecSaCoquille, "ARTICLE 2O");
            // La preuve de la coquille : le dernier caractere est une LETTRE, pas un
            // chiffre. Un numero d'article ne se termine pas par une lettre ailleurs.
            string a = PiscineRules.ArticleDeT10AvecSaCoquille;
            Banc.Verifie("son dernier caractere est une lettre",
                         char.IsLetter(a[a.Length - 1]), true);
            Banc.Verifie("et ce n'est pas un chiffre",
                         char.IsDigit(a[a.Length - 1]), false);
            // Aucun autre article du releve ne finit par une lettre.
            int finissentParUneLettre = 0;
            foreach (TerritoireVidange t in PiscineRules.Territoires)
            {
                string x = t.Article;
                if (x.Length > 0 && char.IsLetter(x[x.Length - 1]))
                    finissentParUneLettre++;
            }
            // T12 finit par « PISCINES », qui est une annexe nommee : deux cas, et les
            // deux sont explicables -- l'un par l'annexe, l'autre par la coquille.
            Banc.Verifie("deux articles finissent par une lettre",
                         finissentParUneLettre, 2);
            Banc.Verifie("et l'un des deux est l'annexe de T12",
                         PiscineRules.Territoire("T12").Article.Contains("ANNEXE"), true);
        }

        private static void LeVerdict()
        {
            Banc.Groupe("Piscine : ce que le plan peut dire");

            Banc.Verifie("aucun bassin : la question n'a pas d'objet",
                         PiscineRules.Juger(0, 0), VerdictVidange.AucunBassinAuPlan);
            Banc.Verifie("un bassin sans canalisation",
                         PiscineRules.Juger(1, 0),
                         VerdictVidange.BassinPresentVidangeInconnue);
            Banc.Verifie("un bassin avec canalisation",
                         PiscineRules.Juger(1, 1),
                         VerdictVidange.BassinAvecEvacuation);
            // Une evacuation sans bassin ne prouve rien.
            Banc.Verifie("une canalisation sans bassin ne prouve rien",
                         PiscineRules.Juger(0, 3), VerdictVidange.AucunBassinAuPlan);
            Banc.Verifie("des comptes negatifs sont traites comme zero",
                         PiscineRules.Juger(-1, -1), VerdictVidange.AucunBassinAuPlan);
            // Aucun nom de verdict n'affirme une vidange.
            foreach (VerdictVidange v in Enum.GetValues(typeof(VerdictVidange)))
            {
                string nom = PiscineRules.NomVerdict(v);
                Banc.Verifie("le verdict " + v + " a un nom", nom != null, true);
                Banc.Verifie("et il n'affirme aucune vidange",
                             nom.IndexOf("vidange constatee",
                                 StringComparison.OrdinalIgnoreCase) >= 0, false);
            }
            // Le symbole du bassin est bien celui de la charte etendue, et il ouvre ce
            // constat.
            Banc.Verifie("le bassin est a la charte etendue",
                         SymbolesConstatsRules.Spec(
                             ObjetDeConstat.BassinNatation).Constat,
                         "vidange_piscine_bassin");
        }

        private static void Textes()
        {
            Banc.Groupe("Piscine : ce que les textes disent");

            string c = PiscineRules.CinqConditionsPourUneQuestion();
            Banc.Verifie("cinq conditions annoncees",
                         c.Contains("CINQ CONDITIONS POUR UNE QUESTION"), true);
            Banc.Verifie("elles ne s'impliquent pas",
                         c.Contains("NE S'IMPLIQUENT PAS"), true);
            Banc.Verifie("le contre-exemple T12 / T4 est donne",
                         c.Contains("en defaut chez T12 et pas chez T4"), true);

            string t = PiscineRules.T10ClasseAuLieuDeReprocher();
            Banc.Verifie("T10 classe", t.Contains("IL CLASSE"), true);
            Banc.Verifie("et l'evacuation se voit", t.Contains("se voit"), true);
            Banc.Verifie("le statut et le mode d'exploitation, non",
                         t.Contains("ne sont pas des traits"), true);

            string q = PiscineRules.LaCoquilleDOcrDeT10();
            Banc.Verifie("la coquille est relevee telle quelle",
                         q.Contains("TELLE QUELLE"), true);
            Banc.Verifie("le O majuscule est nomme", q.Contains("O MAJUSCULE"), true);
            Banc.Verifie("et T10 est donne pour l'etalon",
                         q.Contains("etalon (Besquel)"), true);
            Banc.Verifie("alors que T3 est le brouillon OCR",
                         q.Contains("brouillon (40q/38art, OCR)"), true);
            Banc.Verifie("et elle n'est pas corrigee",
                         q.Contains("ne la corrige PAS"), true);

            string e = PiscineRules.UneVidangeEstUnEvenement();
            Banc.Verifie("une vidange est un evenement",
                         e.Contains("EST UN EVENEMENT"), true);
            Banc.Verifie("le parallele avec NOMbre est fait",
                         e.Contains("COTATION NOMbre"), true);
            Banc.Verifie("le symbole ouvre la precondition",
                         e.Contains("ouvre la PRECONDITION"), true);

            string s = PiscineRules.DeuxFoisLArticleSoixante();
            Banc.Verifie("le meme numero, deux titres",
                         s.Contains("PARTAGENT LE NUMERO D'ARTICLE ET PAS LE TITRE"),
                         true);
            Banc.Verifie("et « familiales » n'est pas un ornement",
                         s.Contains("n'est pas un ornement"), true);

            Banc.Verifie("un bilan nul se dit", PiscineRules.Bilan(null), "aucun bilan");
            BilanVidange b = new BilanVidange
            {
                Bassins = 1, BassinsAvecCanalisation = 1,
                Territoire = PiscineRules.Territoire("T10"),
                Verdict = VerdictVidange.BassinAvecEvacuation
            };
            Banc.Verifie("un bilan plein porte l'article tel quel",
                         PiscineRules.Bilan(b).Contains("ARTICLE 2O"), true);
            Banc.Verifie("le passage ne dessine rien",
                         PiscineRules.PourquoiAucunDessin()
                             .Contains("on n'annote pas un evenement"), true);
        }

        private static void Plafond()
        {
            Banc.Groupe("Piscine : le plafond U+00FF");

            List<string> textes = new List<string>
            {
                PiscineRules.CinqConditionsPourUneQuestion(),
                PiscineRules.T10ClasseAuLieuDeReprocher(),
                PiscineRules.LaCoquilleDOcrDeT10(),
                PiscineRules.UneVidangeEstUnEvenement(),
                PiscineRules.DeuxFoisLArticleSoixante(),
                PiscineRules.PourquoiAucunDessin(),
                PiscineRules.Bilan(null),
                PiscineRules.Bilan(new BilanVidange()),
                PiscineRules.ArticleDeT10AvecSaCoquille,
            };
            foreach (TerritoireVidange t in PiscineRules.Territoires)
            {
                textes.Add(t.Code); textes.Add(t.Article); textes.Add(t.Titre);
                foreach (string l in t.Libelles) textes.Add(l);
            }
            foreach (ConditionDeVidange c in Enum.GetValues(typeof(ConditionDeVidange)))
                textes.Add(PiscineRules.NomCondition(c));
            foreach (VerdictVidange v in Enum.GetValues(typeof(VerdictVidange)))
                textes.Add(PiscineRules.NomVerdict(v));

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
