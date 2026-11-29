using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// Le banc du NOMBRE DE BRANCHEMENTS.
    ///
    /// Il tient trois choses : que les treize territoires comptent par HUIT unites dont
    /// deux seulement se lisent au plan, que la question a TROIS formes et que T2 est seul
    /// a en poser deux, et que la tension signalee par COTATION BPE se dissout des que
    /// l'unite est lue -- ce qui est un resultat, pas une opinion.
    /// </summary>
    internal static class TestsNombreBranchements
    {
        internal static void Tout()
        {
            LeReleve();
            LesHuitUnites();
            LesTroisFormes();
            LaTension();
            LeCompte();
            Textes();
            Plafond();
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void LeReleve()
        {
            Banc.Groupe("Nombre : les treize territoires");

            Banc.Verifie("treize annonces",
                         NombreBranchementsRules.NbTerritoiresAuTotal, 13);
            Banc.Verifie("treize releves",
                         NombreBranchementsRules.Territoires.Count, 13);
            Banc.Verifie("la cle canonique",
                         NombreBranchementsRules.CleCanonique, "Q038");

            List<string> codes = new List<string>();
            foreach (TerritoireNombre t in NombreBranchementsRules.Territoires)
            {
                Banc.Verifie(t.Code + " a un article",
                             t.Article != null && t.Article.Length > 0, true);
                Banc.Verifie(t.Code + " a au moins un libelle",
                             t.Libelles != null && t.Libelles.Count > 0, true);
                Banc.Verifie(t.Code + " a au moins une unite", t.Unites.Count >= 1, true);
                Banc.Verifie(t.Code + " a au moins une forme", t.Formes.Count >= 1, true);
                Banc.Verifie(t.Code + " n'est pas en double", codes.Contains(t.Code), false);
                codes.Add(t.Code);
            }

            Banc.Verifie("T3 n'y est pas (brouillon)",
                         NombreBranchementsRules.Territoire("T3") == null, true);
            Banc.Verifie("la casse du code est ignoree",
                         NombreBranchementsRules.Territoire("vgp") != null, true);
            // DIX, et non neuf : T9 porte DEUX questions. Ce temoin a corrige le
            // modele, qui les fusionnait en une chaine inexistante.
            Banc.Verifie("dix libelles distincts",
                         NombreBranchementsRules.CombienDeLibellesDistincts(), 10);
            Banc.Verifie("T9 porte deux libelles a lui seul",
                         NombreBranchementsRules.Territoire("T9").Libelles.Count, 2);
            Banc.Verifie("et les douze autres un seul chacun",
                         CombienEnPortentDeux(), 1);
            // La seconde question de T9 n'est PAS celle de T10 : presque, pas tout a fait.
            Banc.Verifie("T9 et T10 ne posent pas la division dans les memes mots",
                         NombreBranchementsRules.Territoire("T9").Libelles[1]
                         == NombreBranchementsRules.Territoire("T10").Libelles[0],
                         false);

            // La coquille de VGP est relevee telle quelle : BRANCHEMENT au singulier dans
            // un titre qui compte un nombre.
            Banc.Verifie("le titre de VGP est releve avec sa coquille",
                         NombreBranchementsRules.Territoire("VGP").Titre,
                         NombreBranchementsRules.CoquilleDeVgp);
            Banc.Verifie("et le singulier y est bien",
                         NombreBranchementsRules.CoquilleDeVgp
                             .Contains("BRANCHEMENT PAR"), true);
            Banc.Verifie("alors que T4 et T11 ecrivent le pluriel",
                         NombreBranchementsRules.Territoire("T4").Titre,
                         "NOMBRE DE BRANCHEMENTS");
        }

        private static int CombienEnPortentDeux()
        {
            int n = 0;
            foreach (TerritoireNombre t in NombreBranchementsRules.Territoires)
            {
                if (t.Libelles.Count >= 2) n++;
            }
            return n;
        }

        private static void LesHuitUnites()
        {
            Banc.Groupe("Nombre : huit unites, deux lisibles au plan");

            UniteDuCompte[] toutes = {
                UniteDuCompte.Copropriete, UniteDuCompte.Immeuble, UniteDuCompte.Pavillon,
                UniteDuCompte.UniteFonciere, UniteDuCompte.Batiment,
                UniteDuCompte.Propriete, UniteDuCompte.TypeEffluent,
                UniteDuCompte.TypeReseau };
            Banc.Verifie("huit unites employees", toutes.Length, 8);

            int lisibles = 0;
            foreach (UniteDuCompte u in toutes)
            {
                if (NombreBranchementsRules.EstLisibleAuPlan(u)) lisibles++;
                // Chaque unite est employee par au moins un territoire : la table ne
                // porte pas d'unite morte.
                Banc.Verifie("l'unite " + u + " est employee",
                             NombreBranchementsRules.QuiCompteParc(u).Length >= 1, true);
                // Lisible XOR une raison de ne pas l'etre : jamais les deux, jamais ni.
                bool l = NombreBranchementsRules.EstLisibleAuPlan(u);
                bool r = NombreBranchementsRules.PourquoiHorsDuPlan(u) != null;
                Banc.Verifie("l'unite " + u + " est lisible ou expliquee", l != r, true);
            }
            Banc.Verifie("deux unites sur huit se lisent", lisibles, 2);

            Banc.Verifie("le type d'effluent se lit",
                         NombreBranchementsRules.EstLisibleAuPlan(
                             UniteDuCompte.TypeEffluent), true);
            Banc.Verifie("le type de reseau aussi",
                         NombreBranchementsRules.EstLisibleAuPlan(
                             UniteDuCompte.TypeReseau), true);
            Banc.Verifie("la copropriete, non",
                         NombreBranchementsRules.EstLisibleAuPlan(
                             UniteDuCompte.Copropriete), false);
            Banc.Verifie("l'unite fonciere non plus",
                         NombreBranchementsRules.EstLisibleAuPlan(
                             UniteDuCompte.UniteFonciere), false);

            // L'unite fonciere n'est pas la parcelle : la raison le dit et cite
            // MATerialisation, qui a etabli l'existence du calque cadastral.
            string uf = NombreBranchementsRules.PourquoiHorsDuPlan(
                UniteDuCompte.UniteFonciere);
            Banc.Verifie("l'unite fonciere n'est pas la parcelle dessinee",
                         uf.Contains("N'EST PAS LA PARCELLE DESSINEE"), true);
            Banc.Verifie("et le calque cadastral est nomme",
                         uf.Contains("A002-CADASTRE"), true);
            Banc.Verifie("avec le mode qui l'a etabli",
                         uf.Contains("MATerialisation"), true);

            // Six territoires comptent par type d'effluent, deux par type de reseau.
            Banc.Verifie("six comptent par type d'effluent",
                         NombreBranchementsRules.QuiCompteParc(
                             UniteDuCompte.TypeEffluent).Length, 6);
            Banc.Verifie("deux par type de reseau",
                         NombreBranchementsRules.QuiCompteParc(
                             UniteDuCompte.TypeReseau).Length, 2);
            Banc.Verifie("huit territoires que le plan peut servir",
                         NombreBranchementsRules.CeuxQueLePlanPeutServir().Length, 8);
            // T1, T2, T5, T7, T10 n'ont aucune unite lisible : cinq territoires pour qui
            // ce mode ne peut PAS repondre, et il le dit.
            Banc.Verifie("cinq territoires qu'il ne peut pas servir",
                         NombreBranchementsRules.NbTerritoiresAuTotal
                         - NombreBranchementsRules.CeuxQueLePlanPeutServir().Length, 5);
            Banc.Verifie("T1 n'en est pas",
                         NombreBranchementsRules.UnitesLisibles(
                             NombreBranchementsRules.Territoire("T1")).Length, 0);
            Banc.Verifie("T6, qui cumule les deux, en est",
                         NombreBranchementsRules.UnitesLisibles(
                             NombreBranchementsRules.Territoire("T6")).Length, 1);

            foreach (UniteDuCompte u in Enum.GetValues(typeof(UniteDuCompte)))
            {
                Banc.Verifie("l'unite " + u + " a un nom",
                             NombreBranchementsRules.NomUnite(u) != null, true);
            }
        }

        private static void LesTroisFormes()
        {
            Banc.Groupe("Nombre : trois formes, et T2 seul en pose deux");

            // DOUZE, et non onze : T10 est le SEUL a ne pas chercher l'exces. Corrige
            // par le banc.
            Banc.Verifie("douze cherchent l'exces",
                         NombreBranchementsRules.QuiPose(
                             FormeDeLaQuestion.Exces).Length, 12);
            Banc.Verifie("un seul cherche le defaut",
                         NombreBranchementsRules.QuiPose(
                             FormeDeLaQuestion.Deficit).Length, 1);
            Banc.Verifie("et c'est T2",
                         string.Join(",", NombreBranchementsRules.QuiPose(
                             FormeDeLaQuestion.Deficit)), "T2");
            Banc.Verifie("deux posent la division",
                         NombreBranchementsRules.QuiPose(
                             FormeDeLaQuestion.Division).Length, 2);
            Banc.Verifie("et ce sont T9 et T10",
                         string.Join(",", NombreBranchementsRules.QuiPose(
                             FormeDeLaQuestion.Division)), "T9,T10");

            // T2 pose l'exces ET le defaut ; T9 l'exces ET la division. Les deux seuls a
            // poser deux formes.
            int deuxFormes = 0;
            foreach (TerritoireNombre t in NombreBranchementsRules.Territoires)
            {
                if (t.Formes.Count >= 2) deuxFormes++;
            }
            Banc.Verifie("deux territoires posent deux formes", deuxFormes, 2);
            Banc.Verifie("T2 pose l'exces",
                         NombreBranchementsRules.Territoire("T2").Formes
                             .Contains(FormeDeLaQuestion.Exces), true);
            Banc.Verifie("et le defaut",
                         NombreBranchementsRules.Territoire("T2").Formes
                             .Contains(FormeDeLaQuestion.Deficit), true);
            // T10 est le SEUL a ne poser QUE la division : il ne cherche pas l'exces.
            Banc.Verifie("T10 ne cherche pas l'exces",
                         NombreBranchementsRules.Territoire("T10").Formes
                             .Contains(FormeDeLaQuestion.Exces), false);
            Banc.Verifie("douze plus T10 font les treize : aucun n'est sans forme",
                         NombreBranchementsRules.QuiPose(
                             FormeDeLaQuestion.Exces).Length + 1,
                         NombreBranchementsRules.NbTerritoiresAuTotal);

            foreach (FormeDeLaQuestion f in Enum.GetValues(typeof(FormeDeLaQuestion)))
            {
                Banc.Verifie("la forme " + f + " a un nom",
                             NombreBranchementsRules.NomForme(f) != null, true);
            }
        }

        private static void LaTension()
        {
            Banc.Groupe("Nombre : la tension de BPE se dissout");

            string d = NombreBranchementsRules.LaTensionQ038SeDissout();
            Banc.Verifie("le texte nomme BPE", d.Contains("COTATION BPE"), true);
            Banc.Verifie("il cite la cle", d.Contains("Q038"), true);
            Banc.Verifie("il cite l'autorite de l'autre bord",
                         d.Contains("regles_conception.md S7"), true);
            Banc.Verifie("il dit que l'unite canonique est celle de T1",
                         d.Contains("c'est celui de T1"), true);
            Banc.Verifie("et que les deux ne comptaient pas la meme chose",
                         d.Contains("ne comptaient pas la meme"), true);
            Banc.Verifie("l'unite est au reglement, pas au plan",
                         d.Contains("au reglement du territoire"), true);

            // Le temoin de fond : sous l'unite de T1, deux branchements sont une anomalie ;
            // sous celle de T8, deux branchements (un EU, un EP) sont conformes. C'est la
            // dissolution, mesuree sur les deux territoires.
            Banc.Verifie("T1 : l'unite n'est pas au plan, donc pas de verdict",
                         NombreBranchementsRules.Juger(
                             NombreBranchementsRules.Territoire("T1"), 1, 1),
                         VerdictNombre.UniteHorsDuPlan);
            Banc.Verifie("T8 : un EU et un EP sont conformes",
                         NombreBranchementsRules.Juger(
                             NombreBranchementsRules.Territoire("T8"), 1, 1),
                         VerdictNombre.Conforme);
            Banc.Verifie("T8 : DEUX EU ne le sont pas",
                         NombreBranchementsRules.Juger(
                             NombreBranchementsRules.Territoire("T8"), 2, 1),
                         VerdictNombre.PlusDUnParNature);
            // Et l'attendu de BPE en separatif est bien DEUX : les deux regles s'accordent.
            Banc.Verifie("l'attendu de BPE en separatif est deux",
                         RegardBranchementRules.QuantiteAttendue(
                             ReseauPublic.Separatif), 2);
            Banc.Verifie("soit un par nature, ce que ce mode juge conforme",
                         NombreBranchementsRules.Juger(
                             NombreBranchementsRules.Territoire("T11"), 1, 1),
                         VerdictNombre.Conforme);
        }

        private static void LeCompte()
        {
            Banc.Groupe("Nombre : le compte et ses bornes");

            TerritoireNombre t8 = NombreBranchementsRules.Territoire("T8");
            Banc.Verifie("aucun branchement lu",
                         NombreBranchementsRules.Juger(t8, 0, 0),
                         VerdictNombre.AucunBranchement);
            Banc.Verifie("un seul EU, pas d'EP : conforme au compte",
                         NombreBranchementsRules.Juger(t8, 1, 0),
                         VerdictNombre.Conforme);
            Banc.Verifie("deux EP : plus d'un par nature",
                         NombreBranchementsRules.Juger(t8, 0, 2),
                         VerdictNombre.PlusDUnParNature);
            // Un compte absurde ne fait pas planter le bilan.
            Banc.Verifie("un compte negatif est traite comme zero",
                         NombreBranchementsRules.Juger(t8, -3, 0),
                         VerdictNombre.AucunBranchement);
            Banc.Verifie("sans territoire, le compte se juge tout de meme",
                         NombreBranchementsRules.Juger(null, 1, 1),
                         VerdictNombre.Conforme);

            foreach (VerdictNombre v in Enum.GetValues(typeof(VerdictNombre)))
            {
                Banc.Verifie("le verdict " + v + " a un nom",
                             NombreBranchementsRules.NomVerdict(v) != null, true);
            }
        }

        private static void Textes()
        {
            Banc.Groupe("Nombre : ce que les textes disent");

            string h = NombreBranchementsRules.HuitUnitesDeuxLisibles();
            Banc.Verifie("huit unites annoncees",
                         h.Contains("HUIT UNITES POUR UNE QUESTION"), true);
            Banc.Verifie("les dix libelles y sont comptes", h.Contains("10 libelles"), true);
            Banc.Verifie("et T9 y est signale comme en portant deux",
                         h.Contains("T9 en portant deux"), true);
            Banc.Verifie("les trois calques de nature sont nommes",
                         h.Contains("A510") && h.Contains("A530") && h.Contains("A550"),
                         true);
            Banc.Verifie("et le mode qui compte deja les boites",
                         h.Contains("COTATION BPE"), true);

            string f = NombreBranchementsRules.TroisFormesEtUnSeulDoubleSens();
            Banc.Verifie("trois formes annoncees",
                         f.Contains("TROIS FORMES DE QUESTION"), true);
            Banc.Verifie("la division est un evenement, pas un etat",
                         f.Contains("EVENEMENT dans le temps"), true);
            Banc.Verifie("et elle se repond au dossier",
                         f.Contains("au dossier"), true);

            Banc.Verifie("un bilan nul se dit",
                         NombreBranchementsRules.Bilan(null), "aucun bilan");
            BilanNombre b = new BilanNombre
            {
                BranchementsEu = 1, BranchementsEp = 1, NatureNonLue = 0,
                Territoire = NombreBranchementsRules.Territoire("T8"),
                Verdict = VerdictNombre.Conforme
            };
            Banc.Verifie("un bilan plein nomme l'unite",
                         NombreBranchementsRules.Bilan(b)
                             .Contains("par le type d'effluent"), true);
            Banc.Verifie("et l'article",
                         NombreBranchementsRules.Bilan(b).Contains("ARTICLE 41"), true);
            Banc.Verifie("le passage ne dessine rien",
                         NombreBranchementsRules.PourquoiAucunDessin()
                             .Contains("NE DESSINE RIEN"), true);
        }

        private static void Plafond()
        {
            Banc.Groupe("Nombre : le plafond U+00FF");

            List<string> textes = new List<string>
            {
                NombreBranchementsRules.HuitUnitesDeuxLisibles(),
                NombreBranchementsRules.TroisFormesEtUnSeulDoubleSens(),
                NombreBranchementsRules.LaTensionQ038SeDissout(),
                NombreBranchementsRules.PourquoiAucunDessin(),
                NombreBranchementsRules.Bilan(null),
                NombreBranchementsRules.Bilan(new BilanNombre()),
                NombreBranchementsRules.CoquilleDeVgp,
            };
            foreach (TerritoireNombre t in NombreBranchementsRules.Territoires)
            {
                textes.Add(t.Code); textes.Add(t.Article); textes.Add(t.Titre);
                foreach (string l in t.Libelles) textes.Add(l);
            }
            foreach (UniteDuCompte u in Enum.GetValues(typeof(UniteDuCompte)))
            {
                textes.Add(NombreBranchementsRules.NomUnite(u));
                textes.Add(NombreBranchementsRules.PourquoiHorsDuPlan(u));
            }
            foreach (FormeDeLaQuestion f in Enum.GetValues(typeof(FormeDeLaQuestion)))
                textes.Add(NombreBranchementsRules.NomForme(f));
            foreach (VerdictNombre v in Enum.GetValues(typeof(VerdictNombre)))
                textes.Add(NombreBranchementsRules.NomVerdict(v));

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
