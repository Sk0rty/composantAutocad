using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;
using AutoCADExtensions.Modules.Canalisations;

namespace ArodTests
{
    /// <summary>
    /// Le banc du BRANCHEMENT CLANDESTIN.
    ///
    /// Il tient trois choses : que DEUX territoires seulement posent la question et que
    /// les onze autres ne l'ont pas, que le mode ne rend JAMAIS un verdict de
    /// clandestinite -- seulement des candidats --, et que la lecture des huit types de
    /// raccordement est DELEGUEE a COTATION MODification.
    /// </summary>
    internal static class TestsClandestin
    {
        internal static void Tout()
        {
            LeReleve();
            LesVerdicts();
            LaDelegation();
            Textes();
            Plafond();
        }

        private static void LeReleve()
        {
            Banc.Groupe("Clandestin : deux territoires sur treize");

            Banc.Verifie("deux posent la question",
                         BranchementClandestinRules.NbTerritoiresQuiPosent, 2);
            Banc.Verifie("deux releves",
                         BranchementClandestinRules.Territoires.Count, 2);
            Banc.Verifie("CPS le pose", BranchementClandestinRules.Pose("CPS"), true);
            Banc.Verifie("VGP le pose", BranchementClandestinRules.Pose("VGP"), true);
            Banc.Verifie("T1 ne le pose pas",
                         BranchementClandestinRules.Pose("T1"), false);
            Banc.Verifie("T10 non plus",
                         BranchementClandestinRules.Pose("T10"), false);
            Banc.Verifie("onze territoires ne l'ont pas",
                         BranchementClandestinRules.NbTerritoiresAuTotal
                         - BranchementClandestinRules.NbTerritoiresQuiPosent, 11);
            Banc.Verifie("la casse est ignoree",
                         BranchementClandestinRules.Pose("vgp"), true);
            Banc.Verifie("un code vide ne pose rien",
                         BranchementClandestinRules.Pose(""), false);
            Banc.Verifie("null non plus",
                         BranchementClandestinRules.Pose(null), false);

            // Les deux articles portent le mot DANS LEUR TITRE, et pas au meme nombre.
            Banc.Verifie("l'article de CPS",
                         BranchementClandestinRules.Territoire("CPS").Article,
                         "ARTICLE 9");
            Banc.Verifie("son titre est au PLURIEL",
                         BranchementClandestinRules.Territoire("CPS").Titre,
                         "LES BRANCHEMENTS CLANDESTINS");
            Banc.Verifie("l'article de VGP",
                         BranchementClandestinRules.Territoire("VGP").Article,
                         "ARTICLE 26");
            Banc.Verifie("son titre est au SINGULIER",
                         BranchementClandestinRules.Territoire("VGP").Titre,
                         "BRANCHEMENT CLANDESTIN");
            Banc.Verifie("les deux titres different bien",
                         BranchementClandestinRules.LesDeuxTitresDifferent(), true);
            // Le libelle de la question, lui, est le MEME chez les deux.
            Banc.Verifie("un seul libelle de question",
                         BranchementClandestinRules.LibelleUnique,
                         "Branchement clandestin ?");
        }

        private static void LesVerdicts()
        {
            Banc.Groupe("Clandestin : des candidats, jamais un verdict");

            Banc.Verifie("aucun raccordement lu -> rien a qualifier",
                         BranchementClandestinRules.Juger(2, 0, 0),
                         VerdictClandestin.AucunRaccordementLu);
            Banc.Verifie("deux raccordements, deux boites, aucun orphelin",
                         BranchementClandestinRules.Juger(2, 2, 0),
                         VerdictClandestin.AucunCandidat);
            Banc.Verifie("un raccordement sans boite a l'amont -> candidat",
                         BranchementClandestinRules.Juger(2, 2, 1),
                         VerdictClandestin.CandidatSansBoite);
            Banc.Verifie("plus de raccordements que de boites -> candidat aussi",
                         BranchementClandestinRules.Juger(1, 2, 0),
                         VerdictClandestin.PlusDeRaccordementsQueDeBoites);
            // L'orphelin l'emporte sur le compte : il est plus precis.
            Banc.Verifie("l'orphelin precis l'emporte sur le compte global",
                         BranchementClandestinRules.Juger(0, 2, 1),
                         VerdictClandestin.CandidatSansBoite);
            // Un compte absurde ne fait rien planter.
            Banc.Verifie("des comptes negatifs sont traites comme zero",
                         BranchementClandestinRules.Juger(-1, -1, -1),
                         VerdictClandestin.AucunRaccordementLu);
            // Zero boite et zero raccordement : pas un candidat, une absence au dessin.
            Banc.Verifie("un plan vide ne designe aucun candidat",
                         BranchementClandestinRules.DesigneUnCandidat(
                             BranchementClandestinRules.Juger(0, 0, 0)), false);

            Banc.Verifie("le candidat sans boite en est un",
                         BranchementClandestinRules.DesigneUnCandidat(
                             VerdictClandestin.CandidatSansBoite), true);
            Banc.Verifie("le surnombre aussi",
                         BranchementClandestinRules.DesigneUnCandidat(
                             VerdictClandestin.PlusDeRaccordementsQueDeBoites), true);
            Banc.Verifie("l'absence de candidat, non",
                         BranchementClandestinRules.DesigneUnCandidat(
                             VerdictClandestin.AucunCandidat), false);

            // Aucun nom de verdict ne contient le mot « clandestin » : le mode ne
            // qualifie jamais.
            foreach (VerdictClandestin v in Enum.GetValues(typeof(VerdictClandestin)))
            {
                string nom = BranchementClandestinRules.NomVerdict(v);
                Banc.Verifie("le verdict " + v + " a un nom", nom != null, true);
                Banc.Verifie("et il ne dit pas « clandestin »",
                             nom.IndexOf("clandestin",
                                         StringComparison.OrdinalIgnoreCase) >= 0, false);
            }
        }

        private static void LaDelegation()
        {
            Banc.Groupe("Clandestin : la lecture des types est deleguee a MODification");

            // Sur TOUS les types que MODification connait, la voie de ce mode rend
            // exactement la meme chose : aucune seconde lecture n'est ecrite.
            foreach (TypeRaccordement t in ModificationPubliqueRules.TousLesTypes())
            {
                Banc.Verifie("la force de " + t + " suit MODification",
                             BranchementClandestinRules.TraceForte(t),
                             ModificationPubliqueRules.Force(t)
                             == ForceDeLaTrace.Forte);
            }
            string[] textes = { "piquage direct", "carottage avec joint", "culotte double",
                                "selle de raccordement", "n'importe quoi", "", null };
            foreach (string x in textes)
            {
                Banc.Verifie("le type lu de « " + (x ?? "null") + " » est le meme",
                             BranchementClandestinRules.TypeDuRaccordement(x),
                             ModificationPubliqueRules.LireRaccordement(x));
            }
            // Et le compte des types est celui de BranchementRules, cite dans le texte.
            Banc.Verifie("le texte cite les huit types",
                         BranchementClandestinRules.DeuxEchellesDUneMemeAbsence()
                             .Contains(BranchementRules.TypesRaccordement.Count
                                           .ToString()), true);
            Banc.Verifie("et il y en a bien huit",
                         BranchementRules.TypesRaccordement.Count, 8);
        }

        private static void Textes()
        {
            Banc.Groupe("Clandestin : ce que les textes disent");

            string g = BranchementClandestinRules.ClandestinNEstPasUneGeometrie();
            Banc.Verifie("le mot n'est pas une geometrie",
                         g.Contains("N'EST PAS UNE GEOMETRIE"), true);
            Banc.Verifie("c'est l'absence d'une autorisation",
                         g.Contains("ABSENCE D'UNE AUTORISATION"), true);
            Banc.Verifie("le meme dessin peut etre l'un ou l'autre",
                         g.Contains("MEME dessin"), true);
            Banc.Verifie("et le mode n'en rendra jamais le verdict",
                         g.Contains("il n'en rendra jamais"), true);

            string b = BranchementClandestinRules.PourquoiLaBoiteSertDIndice();
            Banc.Verifie("la boite est l'indice, pas la preuve",
                         b.Contains("L'INDICE, PAS LA PREUVE"), true);
            Banc.Verifie("l'indice se retourne de deux facons",
                         b.Contains("se retourne de deux"), true);
            Banc.Verifie("un candidat n'est pas une anomalie",
                         b.Contains("n'est donc pas une anomalie"), true);

            string d = BranchementClandestinRules.DeuxEchellesDUneMemeAbsence();
            Banc.Verifie("les deux echelles sont nommees",
                         d.Contains("COTATION MODification"), true);
            Banc.Verifie("les onze qui ne posent pas ne l'autorisent pas pour autant",
                         d.Contains("ne veut pas dire qu'ils l'autorisent"), true);

            Banc.Verifie("un territoire hors des deux est dit",
                         BranchementClandestinRules.HorsDesDeux("T5")
                             .Contains("ne pose pas"), true);
            Banc.Verifie("et aucun article ne lui sera cite",
                         BranchementClandestinRules.HorsDesDeux("T5")
                             .Contains("AUCUN article"), true);

            Banc.Verifie("un bilan nul se dit",
                         BranchementClandestinRules.Bilan(null), "aucun bilan");
            BilanClandestin bil = new BilanClandestin
            {
                Boites = 1, RaccordementsAuPublic = 2, SansBoiteEnAmont = 1,
                Verdict = VerdictClandestin.CandidatSansBoite,
                Territoire = BranchementClandestinRules.Territoire("CPS")
            };
            Banc.Verifie("un bilan plein nomme l'article",
                         BranchementClandestinRules.Bilan(bil)
                             .Contains("CPS, ARTICLE 9"), true);
            Banc.Verifie("le passage ne dessine rien, et pour une raison de fond",
                         BranchementClandestinRules.PourquoiAucunDessin()
                             .Contains("un plan annote circule"), true);
        }

        private static void Plafond()
        {
            Banc.Groupe("Clandestin : le plafond U+00FF");

            List<string> textes = new List<string>
            {
                BranchementClandestinRules.ClandestinNEstPasUneGeometrie(),
                BranchementClandestinRules.PourquoiLaBoiteSertDIndice(),
                BranchementClandestinRules.DeuxEchellesDUneMemeAbsence(),
                BranchementClandestinRules.PourquoiAucunDessin(),
                BranchementClandestinRules.HorsDesDeux("T5"),
                BranchementClandestinRules.HorsDesDeux(null),
                BranchementClandestinRules.Bilan(null),
                BranchementClandestinRules.Bilan(new BilanClandestin()),
                BranchementClandestinRules.LibelleUnique,
            };
            foreach (TerritoireClandestin t in BranchementClandestinRules.Territoires)
            {
                textes.Add(t.Code); textes.Add(t.Article); textes.Add(t.Titre);
            }
            foreach (VerdictClandestin v in Enum.GetValues(typeof(VerdictClandestin)))
                textes.Add(BranchementClandestinRules.NomVerdict(v));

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
