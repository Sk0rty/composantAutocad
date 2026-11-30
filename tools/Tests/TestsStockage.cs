using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// Le banc du STOCKAGE DE PRODUITS LIQUIDES.
    ///
    /// Il tient trois choses : que deux territoires posent le MEME libelle et le rangent
    /// differemment, que le symbole de la cuve AFFIRME la retention que la question nie --
    /// une limite de la charte posee dans cette session, dite en clair --, et que
    /// l'annotation l'emporte alors sur le dessin.
    /// </summary>
    internal static class TestsStockage
    {
        internal static void Tout()
        {
            LeReleve();
            LaLimiteDuSymbole();
            LAnnotation();
            Textes();
            Plafond();
        }

        private static void LeReleve()
        {
            Banc.Groupe("Stockage : deux territoires sur treize");

            Banc.Verifie("deux annonces", StockageRules.NbQuiPosent, 2);
            Banc.Verifie("deux releves", StockageRules.Territoires.Count, 2);
            Banc.Verifie("CPS le pose", StockageRules.Pose("CPS"), true);
            Banc.Verifie("VGP le pose", StockageRules.Pose("VGP"), true);
            Banc.Verifie("T1 ne le pose pas", StockageRules.Pose("T1"), false);
            Banc.Verifie("onze ne le posent pas",
                         StockageRules.NbTerritoiresAuTotal
                         - StockageRules.NbQuiPosent, 11);
            Banc.Verifie("la casse est ignoree", StockageRules.Pose("vgp"), true);
            Banc.Verifie("null ne pose rien", StockageRules.Pose(null), false);

            // Le meme libelle, deux rangements.
            Banc.Verifie("CPS le range dans son ARTICLE 32",
                         StockageRules.Territoire("CPS").Article, "ARTICLE 32");
            Banc.Verifie("qui est le fourre-tout de PREtraitement",
                         PreTraitementRules.ArticleFourreToutDeCps,
                         StockageRules.Territoire("CPS").Article);
            Banc.Verifie("et ce constat y figure bien",
                         PreTraitementRules.QuatreConstatsDeCps
                             .Contains("stockage_produits_liquides"), true);
            Banc.Verifie("VGP l'isole a l'ARTICLE 69",
                         StockageRules.Territoire("VGP").Article, "ARTICLE 69");
            Banc.Verifie("et son titre nomme la retention",
                         StockageRules.Territoire("VGP").Titre.Contains("RETENTION"),
                         true);
            Banc.Verifie("les deux titres different",
                         StockageRules.Territoire("CPS").Titre
                         == StockageRules.Territoire("VGP").Titre, false);
        }

        private static void LaLimiteDuSymbole()
        {
            Banc.Groupe("Stockage : le symbole affirme ce que la question nie");

            // Le bloc porte DEUX enveloppes : c'est verifie chez SymbolesConstatsRules,
            // et c'est precisement ce qui le rend incapable de dire l'absence.
            Banc.Verifie("la cuve porte deux enveloppes",
                         SymbolesConstatsRules.Spec(
                             ObjetDeConstat.CuveAvecRetention).Traits.Count, 2);
            Banc.Verifie("et elle ouvre bien ce constat",
                         SymbolesConstatsRules.Spec(
                             ObjetDeConstat.CuveAvecRetention).Constat,
                         "stockage_produits_liquides");
            // DEUX symboles pour ce constat desormais. Ce temoin exigeait qu'il n'y en
            // ait qu'un, et c'etait le constat de la limite : le dixieme symbole l'a
            // levee.
            Banc.Verifie("deux symboles pour ce constat",
                         SymbolesConstatsRules.PourLeConstat(
                             "stockage_produits_liquides").Length, 2);
            Banc.Verifie("la cuve SANS retention existe",
                         SymbolesConstatsRules.Spec(
                             ObjetDeConstat.CuveSansRetention) != null, true);
            Banc.Verifie("et elle ne porte qu'une enveloppe plus sa croix",
                         SymbolesConstatsRules.Spec(
                             ObjetDeConstat.CuveSansRetention).Traits.Count, 3);

            // Le verdict le dit : une cuve au plan AFFIRME la retention.
            Banc.Verifie("une cuve, sans annotation : retention affirmee",
                         StockageRules.Juger(1, 0),
                         VerdictStockage.CuveAvecRetentionAffirmee);
            Banc.Verifie("et le nom du verdict le dit",
                         StockageRules.NomVerdict(
                             VerdictStockage.CuveAvecRetentionAffirmee)
                             .Contains("AFFIRMEE"), true);
            // Aucun verdict ne constate une absence depuis le DESSIN seul.
            Banc.Verifie("aucune cuve : rien a dire",
                         StockageRules.Juger(0, 0), VerdictStockage.AucuneCuveAuPlan);
            Banc.Verifie("des comptes negatifs sont traites comme zero",
                         StockageRules.Juger(-2, -1), VerdictStockage.AucuneCuveAuPlan);

            foreach (VerdictStockage v in Enum.GetValues(typeof(VerdictStockage)))
                Banc.Verifie("le verdict " + v + " a un nom",
                             StockageRules.NomVerdict(v) != null, true);
        }

        private static void LAnnotation()
        {
            Banc.Groupe("Stockage : l'annotation l'emporte sur le dessin");

            Banc.Verifie("une annotation seule suffit",
                         StockageRules.Juger(0, 1), VerdictStockage.AbsenceAnnotee);
            // Elle l'emporte sur une cuve AVEC retention : l'operateur a vu ce que ce
            // symbole-la ne sait pas dire.
            Banc.Verifie("elle l'emporte sur une cuve avec retention",
                         StockageRules.Juger(3, 1), VerdictStockage.AbsenceAnnotee);
            // Mais la cuve SANS retention l'emporte sur l'annotation : les deux disent la
            // meme chose, et le symbole la dit au bon endroit.
            Banc.Verifie("l'absence DESSINEE l'emporte",
                         StockageRules.Juger(0, 1, 1), VerdictStockage.AbsenceDessinee);
            Banc.Verifie("meme avec une cuve avec retention a cote",
                         StockageRules.Juger(2, 1, 1), VerdictStockage.AbsenceDessinee);
            Banc.Verifie("une cuve sans retention seule suffit",
                         StockageRules.Juger(0, 1, 0), VerdictStockage.AbsenceDessinee);
            Banc.Verifie("un compte negatif y est traite comme zero",
                         StockageRules.Juger(0, -1, 0),
                         VerdictStockage.AucuneCuveAuPlan);
            // L'ancienne signature a deux arguments rend le meme resultat qu'avant.
            Banc.Verifie("l'appel a deux arguments reste compatible",
                         StockageRules.Juger(1, 0),
                         VerdictStockage.CuveAvecRetentionAffirmee);

            Banc.Verifie("trois mots d'annotation",
                         StockageRules.MotsDeLAnnotation.Count, 3);
            Banc.Verifie("« retention » est lu",
                         StockageRules.ParleDeRetention("absence de retention"), true);
            // Les deux accents qui suivent sont VOULUS : ce sont des DONNEES D'ENTREE,
            // qui prouvent que le depouillement fonctionne, jamais un texte produit --
            // ne pas les « corriger ».
            Banc.Verifie("l'accent n'y change rien",
                         StockageRules.ParleDeRetention("absence de rétention"), true);
            Banc.Verifie("la casse non plus",
                         StockageRules.ParleDeRetention("RETENTION ABSENTE"), true);
            Banc.Verifie("« cuve » est lu aussi",
                         StockageRules.ParleDeRetention("cuve fuyarde"), true);
            Banc.Verifie("« stockage » aussi",
                         StockageRules.ParleDeRetention("stockage non conforme"), true);
            Banc.Verifie("un texte sans rapport ne compte pas",
                         StockageRules.ParleDeRetention("regard fissure"), false);
            Banc.Verifie("un texte vide non plus",
                         StockageRules.ParleDeRetention(""), false);
            Banc.Verifie("null non plus",
                         StockageRules.ParleDeRetention(null), false);
            // La delegation : le depouillement d'accent est celui de BoiteBranchementRules.
            Banc.Verifie("le depouillement est celui de BOIte",
                         BoiteBranchementRules.SansAccent("rétention"), "retention");
            // Le calque des observations est celui de la charte.
            Banc.Verifie("le calque des observations est a la charte",
                         CalquesArod.Tous.Contains(CalquesArod.Observations), true);
        }

        private static void Textes()
        {
            Banc.Groupe("Stockage : ce que les textes disent");

            string l = StockageRules.LaLimiteEstLevee();
            Banc.Verifie("la limite est dite levee",
                         l.Contains("EST LEVEE"), true);
            Banc.Verifie("et le passage avait raison de la trouver",
                         l.Contains("IL AVAIT RAISON"), true);
            Banc.Verifie("les deux noms de bloc sont cites",
                         l.Contains("Cuve avec retention")
                         && l.Contains("Cuve sans retention"), true);
            Banc.Verifie("les trois voies sont nommees",
                         l.Contains("Trois voies coexistent"), true);
            Banc.Verifie("et c'est un controle qui a reclame le symbole",
                         l.Contains("un controle qui a reclame"), true);

            string a = StockageRules.LAnnotationResteUneVoie();
            Banc.Verifie("l'annotation existait avant le symbole",
                         a.Contains("ELLE EXISTAIT AVANT LE SYMBOLE"), true);
            Banc.Verifie("le calque est nomme",
                         a.Contains(CalquesArod.Observations), true);
            Banc.Verifie("DEFauts est cite", a.Contains("COTATION DEFauts"), true);
            Banc.Verifie("elle ne l'emporte plus sur la cuve sans retention",
                         a.Contains("Elle ne l'emporte plus"), true);

            string d = StockageRules.DeuxTerritoiresDeuxRangements();
            Banc.Verifie("un seul libelle, deux rangements",
                         d.Contains("UN SEUL LIBELLE, DEUX RANGEMENTS"), true);
            Banc.Verifie("le fourre-tout de CPS est nomme",
                         d.Contains("quatre constats"), true);
            Banc.Verifie("et les deux autres constats rares sont cites",
                         d.Contains("branchement clandestin")
                         && d.Contains("emprise privee"), true);

            Banc.Verifie("un bilan nul se dit", StockageRules.Bilan(null), "aucun bilan");
            BilanStockage b = new BilanStockage
            {
                Cuves = 1, AnnotationsDAbsence = 1,
                Territoire = StockageRules.Territoire("VGP"),
                Verdict = VerdictStockage.AbsenceAnnotee
            };
            Banc.Verifie("un bilan plein nomme l'article",
                         StockageRules.Bilan(b).Contains("VGP, ARTICLE 69"), true);
            Banc.Verifie("le passage ne dessine rien",
                         StockageRules.PourquoiAucunDessin()
                             .Contains("creer la preuve du constat"), true);
        }

        private static void Plafond()
        {
            Banc.Groupe("Stockage : le plafond U+00FF");

            List<string> textes = new List<string>
            {
                StockageRules.LaLimiteEstLevee(),
                StockageRules.LAnnotationResteUneVoie(),
                StockageRules.DeuxTerritoiresDeuxRangements(),
                StockageRules.PourquoiAucunDessin(),
                StockageRules.Bilan(null),
                StockageRules.Bilan(new BilanStockage()),
                StockageRules.LibelleUnique,
            };
            foreach (TerritoireStockage t in StockageRules.Territoires)
            {
                textes.Add(t.Code); textes.Add(t.Article); textes.Add(t.Titre);
            }
            foreach (string m in StockageRules.MotsDeLAnnotation) textes.Add(m);
            foreach (VerdictStockage v in Enum.GetValues(typeof(VerdictStockage)))
                textes.Add(StockageRules.NomVerdict(v));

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
