using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;
using AutoCADExtensions.Modules.Canalisations;

namespace ArodTests
{
    /// <summary>
    /// Le banc du DIAMETRE PAR TERRITOIRE.
    ///
    /// Il tient d'abord la correction : le meme diametre, juge sous deux territoires,
    /// donne deux verdicts opposes, et l'ancien jugement -- celui de T1 applique a tous
    /// -- se trompait sur T11. Il tient ensuite que rien n'est transpose : un territoire
    /// sans seuil pour un objet ne recoit pas celui du voisin, et T12 pose le constat
    /// sans aucun diametre.
    /// </summary>
    internal static class TestsDiametreTerritoire
    {
        internal static void Tout()
        {
            LeReleve();
            LaCorrection();
            LObjet();
            LesJugements();
            LaPente();
            CeQuiNEstPasDIci();
            Plafond();
        }

        // ── Le releve lui-meme ────────────────────────────────────────────────────
        private static void LeReleve()
        {
            Banc.Groupe("Diametre par territoire : le releve");

            Banc.Verifie("neuf posent le constat",
                         DiametreTerritoireRules.NbQuiPosent, 9);
            Banc.Verifie("et la liste en compte neuf",
                         DiametreTerritoireRules.QuiPosent.Count, 9);

            // HUIT, pas neuf : T12 pose la question et n'ecrit que la pente.
            Banc.Verifie("huit ecrivent un diametre",
                         DiametreTerritoireRules.QuiEcriventUnDiametre().Length, 8);
            Banc.Verifie("T12 pose", DiametreTerritoireRules.Pose("T12"), true);
            Banc.Verifie("T12 n'ecrit aucun seuil",
                         DiametreTerritoireRules.SeuilsDe("T12").Length, 0);

            // CINQ valeurs distinctes : 125, 150, 160, 200, 300.
            double[] v = DiametreTerritoireRules.ValeursDistinctes();
            Banc.Verifie("cinq valeurs distinctes", v.Length, 5);
            Banc.Verifie("la plus basse est 125", v[0], 125.0);
            Banc.Verifie("la plus haute est 300", v[v.Length - 1], 300.0);

            Banc.Verifie("la casse est ignoree",
                         DiametreTerritoireRules.Pose("t11"), true);
            Banc.Verifie("un territoire inconnu ne pose pas",
                         DiametreTerritoireRules.Pose("T3"), false);
            Banc.Verifie("null ne pose pas",
                         DiametreTerritoireRules.Pose(null), false);

            // Chaque seuil porte sa source, sans exception.
            int sansSource = 0;
            foreach (SeuilDiametre s in DiametreTerritoireRules.Seuils)
            {
                if (string.IsNullOrEmpty(s.Article) || string.IsNullOrEmpty(s.Titre)
                    || string.IsNullOrEmpty(s.Libelle)) sansSource++;
                if (s.MiniMm <= 0 || double.IsNaN(s.MiniMm)) sansSource++;
            }
            Banc.Verifie("aucun seuil sans article, titre, libelle et valeur",
                         sansSource, 0);
        }

        // ── La correction : le meme Ø, deux territoires, deux verdicts ────────────
        private static void LaCorrection()
        {
            Banc.Groupe("Diametre par territoire : ce que l'ancien jugement ratait");

            // Le cas qui a rendu le defaut visible : Ø 200 en EP.
            Banc.Verifie("T1 : Ø200 EP est conforme",
                         DiametreTerritoireRules.Juger("T1",
                             ObjetDuDiametre.BranchementEp, 200.0),
                         VerdictDiametreTerritoire.Conforme);
            Banc.Verifie("T11 : le MEME Ø200 EP est sous le mini",
                         DiametreTerritoireRules.Juger("T11",
                             ObjetDuDiametre.BranchementEp, 200.0),
                         VerdictDiametreTerritoire.SousLeMini);

            // Et l'ancien jugement, lui, disait conforme dans les deux cas : c'est
            // exactement l'ecart que ce fichier corrige.
            Banc.Verifie("l'ancien jugement disait conforme",
                         RegardBranchementRules.JugerDiametre(
                             PipeType.EauxPluviales, 200.0),
                         VerdictDiametre.Conforme);
            Banc.Verifie("ses seuils sont ceux de T1, et ils sont justes",
                         DiametreTerritoireRules.MiniMm("T1",
                             ObjetDuDiametre.BranchementEu),
                         RegardBranchementRules.DiametreMiniEuMm);
            Banc.Verifie("en EP aussi",
                         DiametreTerritoireRules.MiniMm("T1",
                             ObjetDuDiametre.BranchementEp),
                         RegardBranchementRules.DiametreMiniEpMm);

            // L'autre sens : un Ø que T1 refuse et que T2 accepte.
            Banc.Verifie("T1 : Ø150 EU est sous le mini",
                         DiametreTerritoireRules.Juger("T1",
                             ObjetDuDiametre.BranchementEu, 150.0),
                         VerdictDiametreTerritoire.SousLeMini);
            Banc.Verifie("T2 : le MEME Ø150 EU est conforme",
                         DiametreTerritoireRules.Juger("T2",
                             ObjetDuDiametre.BranchementEu, 150.0),
                         VerdictDiametreTerritoire.Conforme);

            string l = DiametreTerritoireRules.LibelleEcart("R3", "T11",
                ObjetDuDiametre.BranchementEp, 200.0);
            Banc.Verifie("le libelle cite le territoire et l'article",
                         l, "R3 branchement EP Ø200 < 300 mm (T11, ARTICLE 20)");
            Banc.Verifie("pas de libelle sans ecart",
                         DiametreTerritoireRules.LibelleEcart("R3", "T1",
                             ObjetDuDiametre.BranchementEp, 200.0), null);
        }

        // ── L'objet, que la Situation decide ──────────────────────────────────────
        private static void LObjet()
        {
            Banc.Groupe("Diametre par territoire : l'endroit du tuyau");

            Banc.Verifie("dans le branchement, les EU",
                         DiametreTerritoireRules.ObjetDuPlan(PipeType.EauxUsees,
                             Situation.Enterree, true),
                         ObjetDuDiametre.BranchementEu);
            Banc.Verifie("dans le branchement, le reseau general est unitaire",
                         DiametreTerritoireRules.ObjetDuPlan(PipeType.Reseau,
                             Situation.Enterree, true),
                         ObjetDuDiametre.BranchementUnitaire);
            Banc.Verifie("hors branchement et enterree",
                         DiametreTerritoireRules.ObjetDuPlan(PipeType.EauxUsees,
                             Situation.Enterree, false),
                         ObjetDuDiametre.ConduiteEnterree);
            Banc.Verifie("un trace SUPPOSE enterre compte aussi",
                         DiametreTerritoireRules.ObjetDuPlan(PipeType.EauxUsees,
                             Situation.SupposeeEnterree, false),
                         ObjetDuDiametre.ConduiteEnterree);
            Banc.Verifie("hors branchement et en elevation : rien n'est etabli",
                         DiametreTerritoireRules.ObjetDuPlan(PipeType.EauxUsees,
                             Situation.Elevation, false),
                         ObjetDuDiametre.Indetermine);
            Banc.Verifie("l'eau potable n'est pas un effluent a juger ici",
                         DiametreTerritoireRules.ObjetDuPlan(PipeType.EauPotable,
                             Situation.Enterree, true),
                         ObjetDuDiametre.Indetermine);

            // T7 : le meme plan, deux nombres selon l'endroit.
            Banc.Verifie("T7 dans le branchement : 160",
                         DiametreTerritoireRules.MiniMm("T7",
                             ObjetDuDiametre.BranchementEu), 160.0);
            Banc.Verifie("T7 en conduite enterree : 125",
                         DiametreTerritoireRules.MiniMm("T7",
                             ObjetDuDiametre.ConduiteEnterree), 125.0);
            Banc.Verifie("un Ø140 y est conforme enterre",
                         DiametreTerritoireRules.Juger("T7",
                             ObjetDuDiametre.ConduiteEnterree, 140.0),
                         VerdictDiametreTerritoire.Conforme);
            Banc.Verifie("et en defaut dans le branchement",
                         DiametreTerritoireRules.Juger("T7",
                             ObjetDuDiametre.BranchementEu, 140.0),
                         VerdictDiametreTerritoire.SousLeMini);

            // T7 joint EP et unitaire dans UNE question : les deux rangs portent donc
            // le meme libelle, mot pour mot.
            Banc.Verifie("T7 : EP et unitaire au meme seuil",
                         DiametreTerritoireRules.MiniMm("T7",
                             ObjetDuDiametre.BranchementEp),
                         DiametreTerritoireRules.MiniMm("T7",
                             ObjetDuDiametre.BranchementUnitaire));
            Banc.Verifie("et sous le meme libelle",
                         DiametreTerritoireRules.Seuil("T7",
                             ObjetDuDiametre.BranchementEp).Libelle,
                         DiametreTerritoireRules.Seuil("T7",
                             ObjetDuDiametre.BranchementUnitaire).Libelle);
        }

        // ── Les jugements de bord ─────────────────────────────────────────────────
        private static void LesJugements()
        {
            Banc.Groupe("Diametre par territoire : ce qui n'est pas un defaut");

            Banc.Verifie("NaN n'est pas un defaut",
                         DiametreTerritoireRules.Juger("T1",
                             ObjetDuDiametre.BranchementEu, double.NaN),
                         VerdictDiametreTerritoire.NonControlable);
            Banc.Verifie("l'infini non plus",
                         DiametreTerritoireRules.Juger("T1",
                             ObjetDuDiametre.BranchementEu,
                             double.PositiveInfinity),
                         VerdictDiametreTerritoire.NonControlable);
            Banc.Verifie("zero non plus",
                         DiametreTerritoireRules.Juger("T1",
                             ObjetDuDiametre.BranchementEu, 0.0),
                         VerdictDiametreTerritoire.NonControlable);
            Banc.Verifie("un diametre negatif non plus",
                         DiametreTerritoireRules.Juger("T1",
                             ObjetDuDiametre.BranchementEu, -160.0),
                         VerdictDiametreTerritoire.NonControlable);
            Banc.Verifie("exactement le mini est conforme",
                         DiametreTerritoireRules.Juger("T1",
                             ObjetDuDiametre.BranchementEu, 160.0),
                         VerdictDiametreTerritoire.Conforme);

            // RIEN n'est transpose : un territoire qui n'ecrit pas ce seuil ne recoit
            // pas celui d'un autre, et surtout pas celui de T1.
            Banc.Verifie("T4 n'ecrit pas de seuil de branchement",
                         DiametreTerritoireRules.Juger("T4",
                             ObjetDuDiametre.BranchementEu, 110.0),
                         VerdictDiametreTerritoire.SeuilNonEcrit);
            Banc.Verifie("et son mini y est NaN, pas zero",
                         double.IsNaN(DiametreTerritoireRules.MiniMm("T4",
                             ObjetDuDiametre.BranchementEu)), true);
            Banc.Verifie("T12 ne juge aucun diametre",
                         DiametreTerritoireRules.Juger("T12",
                             ObjetDuDiametre.ConduiteEnterree, 50.0),
                         VerdictDiametreTerritoire.SeuilNonEcrit);
            Banc.Verifie("un territoire qui ne pose pas la question non plus",
                         DiametreTerritoireRules.Juger("T6",
                             ObjetDuDiametre.BranchementEu, 50.0),
                         VerdictDiametreTerritoire.SeuilNonEcrit);

            // Le comparateur manquant de T10 est DIT, pas corrige en silence.
            SeuilDiametre t10 = DiametreTerritoireRules.Seuil("T10",
                ObjetDuDiametre.BranchementEp);
            Banc.Verifie("T10 EP est releve a 200", t10.MiniMm, 200.0);
            Banc.Verifie("son libelle n'ecrit aucun comparateur",
                         t10.Libelle.Contains("inf a") || t10.Libelle.Contains("<"),
                         false);
            Banc.Verifie("et la reserve le dit",
                         t10.Reserve != null && t10.Reserve.Contains("DEDUIT"), true);
        }

        // ── La pente, qui voyage dans la meme question ────────────────────────────
        private static void LaPente()
        {
            Banc.Groupe("Diametre par territoire : la pente des memes questions");

            Banc.Verifie("six ecrivent le plancher",
                         DiametreTerritoireRules.QuiEcriventLaPente.Count, 6);
            Banc.Verifie("le plancher est 3 %",
                         DiametreTerritoireRules.PenteMiniPourcent, 3.0);
            Banc.Verifie("T1 ne l'ecrit pas",
                         DiametreTerritoireRules.EcritLaPente("T1"), false);
            Banc.Verifie("T12 ne l'ecrit QUE lui",
                         DiametreTerritoireRules.EcritLaPente("T12"), true);

            // 2 % : dans la cible AROD, bien au-dessus du plancher hydraulique, et en
            // defaut reglementaire chez les six. Les trois autorites divergent.
            Banc.Verifie("2 % est sous le plancher reglementaire de T4",
                         DiametreTerritoireRules.SousLaPenteMini("T4", 2.0), true);
            Banc.Verifie("mais dans la cible de conception AROD",
                         2.0 >= PenteRules.CibleMin && 2.0 <= PenteRules.CibleMax,
                         true);
            Banc.Verifie("3 % pile n'est pas en defaut",
                         DiametreTerritoireRules.SousLaPenteMini("T4", 3.0), false);
            Banc.Verifie("le signe ne compte pas : une contre-pente de -4 % passe le"
                         + " plancher en valeur absolue",
                         DiametreTerritoireRules.SousLaPenteMini("T4", -4.0), false);
            Banc.Verifie("un territoire qui ne l'ecrit pas ne juge pas",
                         DiametreTerritoireRules.SousLaPenteMini("T1", 0.5), false);
            Banc.Verifie("NaN n'est pas un defaut de pente",
                         DiametreTerritoireRules.SousLaPenteMini("T4", double.NaN),
                         false);
        }

        // ── Ce qui appartient a un autre constat ──────────────────────────────────
        private static void CeQuiNEstPasDIci()
        {
            Banc.Groupe("Diametre par territoire : ce qui n'est pas d'ici");

            Banc.Verifie("la colonne de chute est a 100 mm",
                         DiametreTerritoireRules.ColonneDeChuteMmAilleurs, 100.0);

            // et ce 100 n'entre dans AUCUN seuil de ce constat.
            bool present = false;
            foreach (double v in DiametreTerritoireRules.ValeursDistinctes())
            {
                if (v == DiametreTerritoireRules.ColonneDeChuteMmAilleurs)
                    present = true;
            }
            Banc.Verifie("et il n'est aucun des cinq seuils d'ici", present, false);

            double[] ep = DiametreTerritoireRules.ValeursPourLObjet(
                ObjetDuDiametre.BranchementEp);
            Banc.Verifie("trois seuils distincts en EP", ep.Length, 3);
            double[] eu = DiametreTerritoireRules.ValeursPourLObjet(
                ObjetDuDiametre.BranchementEu);
            Banc.Verifie("deux seulement en EU", eu.Length, 2);
            double[] ent = DiametreTerritoireRules.ValeursPourLObjet(
                ObjetDuDiametre.ConduiteEnterree);
            Banc.Verifie("deux en conduite enterree", ent.Length, 2);
        }

        // ── Le plafond du gabarit ─────────────────────────────────────────────────
        private static void Plafond()
        {
            Banc.Groupe("Diametre par territoire : le plafond U+00FF");

            List<string> textes = new List<string>
            {
                DiametreTerritoireRules.LaPorteeEtaitLeDefaut(),
                DiametreTerritoireRules.LEndroitDuTuyauDecide(),
                DiametreTerritoireRules.LaLimiteDecideEtElleManqueSouvent(),
                DiametreTerritoireRules.LesTroisAutoritesDeLaPente(),
                DiametreTerritoireRules.LaColonneDeChuteEstUnAutreConstat(),
                DiametreTerritoireRules.T12NEcritQueLaPente(),
                DiametreTerritoireRules.LibelleEcart("R3", "T11",
                    ObjetDuDiametre.BranchementEp, 200.0)
            };
            foreach (SeuilDiametre s in DiametreTerritoireRules.Seuils)
            {
                textes.Add(s.Territoire); textes.Add(s.Article);
                textes.Add(s.Titre); textes.Add(s.Libelle); textes.Add(s.Reserve);
            }
            foreach (ObjetDuDiametre o in Enum.GetValues(typeof(ObjetDuDiametre)))
                textes.Add(DiametreTerritoireRules.NomObjet(o));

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
