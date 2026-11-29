using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;
using AutoCADExtensions.Modules.Canalisations;

namespace ArodTests
{
    /// <summary>
    /// Le banc de l'EQUIPEMENT PRIVATIF SUR LE BRANCHEMENT (`COTATION EQUipement`).
    ///
    /// Ce passage atteste que Q011 porte sur la POSITION, les QUATRE preconditions de la
    /// section I, et la precondition manquante que ce releve a trouvee chez
    /// `RegardBranchementRules` -- les diametres, dont le parent est Q001=Oui.
    /// </summary>
    internal static class TestsEquipement
    {
        internal static void Tout()
        {
            Preconditions();
            DiametresCorriges();
            Familles();
            Verdicts();
            Depouillement();
            Bilans();
            Textes();
            Plafond();
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Preconditions()
        {
            Banc.Groupe("Equipement : Q011 n'a pas de parent, et c'est la plus large");

            // Les QUATRE types la laissent active : c'est compte, pas affirme.
            Banc.Verifie("les quatre types laissent Q011 active",
                         EquipementPrivatifRules.CombienDeTypesLaissentActive(), 4);
            foreach (TypeBranchement t in new[] { TypeBranchement.Inconnu,
                                                  TypeBranchement.Ouvert,
                                                  TypeBranchement.Ferme,
                                                  TypeBranchement.Canalise })
            {
                Banc.Verifie("« " + t + " » laisse Q011 active",
                             EquipementPrivatifRules.QuestionActive(t, false), true);
                Banc.Verifie("« " + t + " » + autonome la desactive",
                             EquipementPrivatifRules.QuestionActive(t, true), false);
            }

            // LE CONTRASTE avec les deux autres preconditions, sur les memes types.
            Banc.Verifie("l'ouvert : RLP actif, rectiligne non, Q011 oui",
                         RegardBranchementRules.FamilleRlpActive(TypeBranchement.Ouvert)
                         && !BranchementRectiligneRules.QuestionActive(
                                TypeBranchement.Ouvert)
                         && EquipementPrivatifRules.QuestionActive(
                                TypeBranchement.Ouvert, false), true);
            Banc.Verifie("le ferme : rectiligne actif, RLP non, Q011 oui",
                         BranchementRectiligneRules.QuestionActive(TypeBranchement.Ferme)
                         && !RegardBranchementRules.FamilleRlpActive(
                                TypeBranchement.Ferme)
                         && EquipementPrivatifRules.QuestionActive(
                                TypeBranchement.Ferme, false), true);
            Banc.Verifie("le canalise : ni RLP ni rectiligne, mais Q011 oui",
                         !RegardBranchementRules.FamilleRlpActive(
                                TypeBranchement.Canalise)
                         && !BranchementRectiligneRules.QuestionActive(
                                TypeBranchement.Canalise)
                         && EquipementPrivatifRules.QuestionActive(
                                TypeBranchement.Canalise, false), true);

            // Les listes du releve.
            Banc.Verifie("trois questions sans parent",
                         EquipementPrivatifRules.LesTroisSansParent.Count, 3);
            Banc.Verifie("deux gardees par les onze",
                         EquipementPrivatifRules.LesDeuxGardees.Count, 2);
            Banc.Verifie("Q011 est la premiere des trois",
                         EquipementPrivatifRules.LesTroisSansParent[0].StartsWith("Q011"),
                         true);
            Banc.Verifie("et elle n'est PAS dans les deux gardees",
                         EquipementPrivatifRules.LesDeuxGardees.Contains("Q011"), false);
            Banc.Verifie("quatre preconditions relevees",
                         EquipementPrivatifRules.QuatrePreconditions.Count, 4);
            Banc.Verifie("quatre equipements nommes ailleurs",
                         EquipementPrivatifRules.EquipementsNommesAilleurs.Count, 4);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void DiametresCorriges()
        {
            Banc.Groupe("Equipement : la precondition manquante des diametres, corrigee");

            // Q009/Q010 ont pour parent Q001=Oui : actives en SEPARATIF seulement.
            Banc.Verifie("en separatif, les diametres sont juges",
                         RegardBranchementRules.DiametresActifs(ReseauPublic.Separatif),
                         true);
            Banc.Verifie("en unitaire, NON",
                         RegardBranchementRules.DiametresActifs(ReseauPublic.Unitaire),
                         false);
            Banc.Verifie("sans reseau renseigne, non plus",
                         RegardBranchementRules.DiametresActifs(ReseauPublic.Inconnu),
                         false);

            // Et le passage DIT pourquoi, au lieu de se taire.
            Banc.Verifie("en separatif, aucune explication n'est due",
                         RegardBranchementRules.PourquoiPasDeDiametre(
                             ReseauPublic.Separatif) == null, true);
            string u = RegardBranchementRules.PourquoiPasDeDiametre(
                ReseauPublic.Unitaire);
            Banc.Verifie("en unitaire, l'explication cite le parent",
                         u.Contains("Q001=Oui"), true);
            Banc.Verifie("elle dit que ce n'est pas un manque",
                         u.Contains("CE N'EST PAS UN MANQUE"), true);
            Banc.Verifie("elle donne la raison hydraulique",
                         u.Contains("une seule conduite"), true);
            Banc.Verifie("et elle s'annonce comme une correction",
                         u.Contains("CORRIGE PAR COTATION EQUipement"), true);
            string i = RegardBranchementRules.PourquoiPasDeDiametre(ReseauPublic.Inconnu);
            Banc.Verifie("sans reseau, l'explication le dit",
                         i.Contains("n'est pas renseigne"), true);

            // Le texte du desaccord porte desormais le complement.
            Banc.Verifie("le desaccord renvoie a la precondition",
                         RegardBranchementRules.DesaccordDiametreEp.Contains(
                             "DiametresActifs"), true);
            Banc.Verifie("et dit qu'elles ne sont pas posees en unitaire",
                         RegardBranchementRules.DesaccordDiametreEp.Contains(
                             "pas meme posees en unitaire")
                         || RegardBranchementRules.DesaccordDiametreEp.Contains(
                             "ne sont meme pas posees en unitaire"), true);

            // Les minima eux-memes n'ont PAS bouge : la correction porte sur la
            // precondition, pas sur les valeurs.
            Banc.Verifie("le mini EU reste 160",
                         RegardBranchementRules.DiametreMiniEuMm, 160.0);
            Banc.Verifie("le mini EP reste 200",
                         RegardBranchementRules.DiametreMiniEpMm, 200.0);
            Banc.Verifie("et le verdict de diametre juge toujours pareil",
                         RegardBranchementRules.JugerDiametre(
                             PipeType.EauxUsees, 110.0), VerdictDiametre.SousLeMini);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Familles()
        {
            Banc.Groupe("Equipement : la famille de ce qui est en aval, deleguee");

            // L'EGOUT avant la boite : un repere de fin de parcours n'est pas un ouvrage.
            Banc.Verifie("« Egout » est l'egout",
                         EquipementPrivatifRules.Famille("Egout", null),
                         FamilleEnAval.Egout);
            Banc.Verifie("« Égout » accentue aussi",
                         EquipementPrivatifRules.Famille("Égout", null),
                         FamilleEnAval.Egout);
            // La BOITE avant le regard de visite : une boite est aussi un regard.
            Banc.Verifie("« Brchmt » est une autre boite",
                         EquipementPrivatifRules.Famille("Brchmt", null),
                         FamilleEnAval.AutreBoite);
            Banc.Verifie("« BPE 2 » aussi",
                         EquipementPrivatifRules.Famille(null, "BPE 2"),
                         FamilleEnAval.AutreBoite);
            Banc.Verifie("« boite de branchement » aussi",
                         EquipementPrivatifRules.Famille(null, "boite de branchement"),
                         FamilleEnAval.AutreBoite);

            // Les familles privees.
            Banc.Verifie("« R3 » est un regard de visite",
                         EquipementPrivatifRules.Famille("R3", null),
                         FamilleEnAval.RegardDeVisite);
            Banc.Verifie("« R12 » aussi",
                         EquipementPrivatifRules.Famille("R12", null),
                         FamilleEnAval.RegardDeVisite);
            Banc.Verifie("un bloc « Regard 40x40 » aussi",
                         EquipementPrivatifRules.Famille("X1", "Regard 40x40"),
                         FamilleEnAval.RegardDeVisite);
            Banc.Verifie("le te de visite est reconnu",
                         EquipementPrivatifRules.Famille("T4", BlocsPiecesNoms.TeVisite),
                         FamilleEnAval.TeDeVisite);
            Banc.Verifie("le siphon de parcours est un siphon",
                         EquipementPrivatifRules.Famille(
                             "S1", BlocsPiecesNoms.SiphonParcours),
                         FamilleEnAval.Siphon);
            Banc.Verifie("le siphon de sol aussi",
                         EquipementPrivatifRules.Famille(
                             "SPH1", BlocsPiecesNoms.SiphonSol),
                         FamilleEnAval.Siphon);
            Banc.Verifie("le caniveau est une grille",
                         EquipementPrivatifRules.Famille(
                             "C1", BlocsPiecesNoms.Caniveau),
                         FamilleEnAval.Grille);

            // Ce qui n'est rien de tout ca.
            foreach (string x in new[] { "X9", "Amont", "Aval", "", null, "truc" })
            {
                Banc.Verifie("« " + (x ?? "null") + " » : famille inconnue",
                             EquipementPrivatifRules.Famille(x, x),
                             FamilleEnAval.Inconnue);
            }

            // L'ATTENDU : deux familles seulement.
            Banc.Verifie("l'egout est attendu",
                         EquipementPrivatifRules.FamilleAttendue(FamilleEnAval.Egout),
                         true);
            Banc.Verifie("une autre boite aussi",
                         EquipementPrivatifRules.FamilleAttendue(FamilleEnAval.AutreBoite),
                         true);
            foreach (FamilleEnAval f in new[] { FamilleEnAval.RegardDeVisite,
                                                FamilleEnAval.TeDeVisite,
                                                FamilleEnAval.Siphon,
                                                FamilleEnAval.Grille,
                                                FamilleEnAval.Inconnue })
            {
                Banc.Verifie("« " + f + " » n'est pas attendue",
                             EquipementPrivatifRules.FamilleAttendue(f), false);
                Banc.Verifie("« " + f + " » a un nom en clair",
                             !string.IsNullOrEmpty(
                                 EquipementPrivatifRules.NomFamille(f)), true);
            }

            // Le regard de visite n'avale PAS la boite : l'ordre des tests le garantit.
            Banc.Verifie("« R3 » n'est pas vu comme une boite",
                         LimiteProprieteRules.EstLimite("R3", null), false);
            Banc.Verifie("et « RLP » n'est pas vu comme un regard de visite",
                         EquipementPrivatifRules.EstRegardDeVisite("RLP", null), false);
            Banc.Verifie("« R » seul, sans numero, n'en est pas un",
                         EquipementPrivatifRules.EstRegardDeVisite("R", null), false);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static OuvrageEnAval O(string repere, FamilleEnAval f)
        {
            return new OuvrageEnAval { Repere = repere, Famille = f };
        }

        private static void Verdicts()
        {
            Banc.Groupe("Equipement : le verdict le plus grave est « a soumettre »");

            Banc.Verifie("sans regard de limite : rien a lire",
                         EquipementPrivatifRules.Juger(0, new List<OuvrageEnAval>()),
                         VerdictEquipement.SansLimite);
            Banc.Verifie("une limite, aval nul : rien en aval",
                         EquipementPrivatifRules.Juger(1, null),
                         VerdictEquipement.RienEnAval);
            Banc.Verifie("une limite, aval vide : rien en aval",
                         EquipementPrivatifRules.Juger(1, new List<OuvrageEnAval>()),
                         VerdictEquipement.RienEnAval);

            Banc.Verifie("l'egout seul en aval : l'attendu",
                         EquipementPrivatifRules.Juger(1, new List<OuvrageEnAval>
                             { O("Egout", FamilleEnAval.Egout) }),
                         VerdictEquipement.AttenduSeul);
            Banc.Verifie("egout + autre boite : l'attendu aussi",
                         EquipementPrivatifRules.Juger(1, new List<OuvrageEnAval>
                             { O("Egout", FamilleEnAval.Egout),
                               O("Brchmt2", FamilleEnAval.AutreBoite) }),
                         VerdictEquipement.AttenduSeul);

            Banc.Verifie("un regard de visite en aval : a soumettre",
                         EquipementPrivatifRules.Juger(1, new List<OuvrageEnAval>
                             { O("R9", FamilleEnAval.RegardDeVisite) }),
                         VerdictEquipement.ASoumettre);
            Banc.Verifie("l'egout ET un siphon : a soumettre quand meme",
                         EquipementPrivatifRules.Juger(1, new List<OuvrageEnAval>
                             { O("Egout", FamilleEnAval.Egout),
                               O("SPH1", FamilleEnAval.Siphon) }),
                         VerdictEquipement.ASoumettre);
            Banc.Verifie("une famille inconnue suffit a soumettre",
                         EquipementPrivatifRules.Juger(1, new List<OuvrageEnAval>
                             { O("X9", FamilleEnAval.Inconnue) }),
                         VerdictEquipement.ASoumettre);
            // Les entrees nulles de la liste ne comptent pas.
            Banc.Verifie("des entrees nulles ne font pas un aval",
                         EquipementPrivatifRules.Juger(1,
                             new List<OuvrageEnAval> { null, null }),
                         VerdictEquipement.RienEnAval);

            foreach (VerdictEquipement v in new[] { VerdictEquipement.SansLimite,
                                                    VerdictEquipement.RienEnAval,
                                                    VerdictEquipement.AttenduSeul,
                                                    VerdictEquipement.ASoumettre })
            {
                Banc.Verifie("« " + v + " » a un nom",
                             !string.IsNullOrEmpty(
                                 EquipementPrivatifRules.NomVerdict(v)), true);
                Banc.Verifie("« " + v + " » a une explication",
                             EquipementPrivatifRules.Explication(v).Length > 150, true);
            }

            // AUCUN verdict ne declare la non-conformite : le plus grave est « a
            // soumettre », et son explication le dit.
            Banc.Verifie("le plus grave ne declare PAS la non-conformite",
                         EquipementPrivatifRules.Explication(
                             VerdictEquipement.ASoumettre)
                         .Contains("ne declare PAS"), true);
            Banc.Verifie("et renvoie l'affaire a l'article du territoire",
                         EquipementPrivatifRules.Explication(
                             VerdictEquipement.ASoumettre)
                         .Contains("constat_article_index.md"), true);
            Banc.Verifie("« rien en aval » met en garde contre la lecture facile",
                         EquipementPrivatifRules.Explication(
                             VerdictEquipement.RienEnAval)
                         .Contains("pas dessine"), true);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Depouillement()
        {
            Banc.Groupe("Equipement : T1 seule, pour la troisieme fois");

            Banc.Verifie("T1 est le territoire de Q011",
                         EquipementPrivatifRules.TerritoireDeQ011, "T1");
            // Et c'est le MEME que celui de Q019 et de Q014 : trois questions propres.
            Banc.Verifie("c'est aussi celui de Q019",
                         MaterialisationRules.EstLeTerritoireDeQ019(
                             EquipementPrivatifRules.TerritoireDeQ011), true);
            Banc.Verifie("et celui de Q014",
                         BranchementRectiligneRules.TerritoireDeQ014,
                         EquipementPrivatifRules.TerritoireDeQ011);

            // Le brouillon T3 : il est hors index, et il mapperait Q011.
            Banc.Verifie("T3 est le territoire en brouillon",
                         EquipementPrivatifRules.TerritoireEnBrouillon, "T3");
            Banc.Verifie("et il est bien hors de l'index des constats",
                         BoiteBranchementRules.Trouver(
                             EquipementPrivatifRules.TerritoireEnBrouillon) == null, true);
            Banc.Verifie("son article de brouillon est nomme",
                         EquipementPrivatifRules.ArticleDuBrouillonT3.Contains(
                             "ART. 17 GPSO"), true);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Bilans()
        {
            Banc.Groupe("Equipement : le bilan, et les lignes par famille");

            Banc.Verifie("bilan nul",
                         EquipementPrivatifRules.Bilan(null), "Aucun bilan.");
            Banc.Verifie("lignes d'un bilan nul",
                         EquipementPrivatifRules.LignesParFamille(null).Count, 0);

            BilanEquipement b = new BilanEquipement { Ouvrages = 9 };
            Banc.Verifie("aucune limite reconnue",
                         EquipementPrivatifRules.Bilan(b).StartsWith(
                             "0 regard(s) de limite sur 9 ouvrage(s)"), true);
            Banc.Verifie("et aucun aval",
                         EquipementPrivatifRules.Bilan(b).Contains(
                             "0 ouvrage(s) en aval"), true);

            b.Limites.Add("Brchmt");
            b.Aval.Add(O("Egout", FamilleEnAval.Egout));
            b.Aval.Add(O("R9", FamilleEnAval.RegardDeVisite));
            b.Aval.Add(O("R10", FamilleEnAval.RegardDeVisite));
            Banc.Verifie("la limite est nommee",
                         EquipementPrivatifRules.Bilan(b).Contains(": Brchmt"), true);
            Banc.Verifie("et l'aval compte trois",
                         EquipementPrivatifRules.Bilan(b).Contains(
                             "3 ouvrage(s) en aval"), true);

            List<string> lignes = EquipementPrivatifRules.LignesParFamille(b);
            Banc.Verifie("deux familles presentes", lignes.Count, 2);
            Banc.Verifie("l'egout vient d'abord, et il est attendu",
                         lignes[0].Contains("(attendu)"), true);
            Banc.Verifie("les regards viennent ensuite, a soumettre",
                         lignes[1].Contains("(A SOUMETTRE)"), true);
            Banc.Verifie("et ils sont NOMMES, pas seulement comptes",
                         lignes[1].Contains("R9, R10"), true);
            Banc.Verifie("avec leur compte",
                         lignes[1].StartsWith("2 "), true);

            // Les comptes et les reperes par famille.
            Banc.Verifie("deux regards de visite",
                         EquipementPrivatifRules.Combien(
                             b.Aval, FamilleEnAval.RegardDeVisite), 2);
            Banc.Verifie("un egout",
                         EquipementPrivatifRules.Combien(b.Aval, FamilleEnAval.Egout), 1);
            Banc.Verifie("aucun siphon",
                         EquipementPrivatifRules.Combien(b.Aval, FamilleEnAval.Siphon), 0);
            Banc.Verifie("une liste nulle ne compte rien",
                         EquipementPrivatifRules.Combien(null, FamilleEnAval.Egout), 0);
            Banc.Verifie("des reperes nuls ne sont pas listes",
                         EquipementPrivatifRules.ReperesDe(null,
                             FamilleEnAval.Egout).Count, 0);

            // Un meme repere deux fois est liste une seule.
            b.Aval.Add(O("R9", FamilleEnAval.RegardDeVisite));
            Banc.Verifie("un doublon compte deux mais ne se liste qu'une",
                         EquipementPrivatifRules.ReperesDe(
                             b.Aval, FamilleEnAval.RegardDeVisite).Count, 2);
            Banc.Verifie("alors que le compte en voit trois",
                         EquipementPrivatifRules.Combien(
                             b.Aval, FamilleEnAval.RegardDeVisite), 3);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Textes()
        {
            Banc.Groupe("Equipement : les textes et les renvois");

            string pos = EquipementPrivatifRules.UneQuestionDePosition();
            Banc.Verifie("la question est dite de POSITION",
                         pos.Contains("QUESTION DE POSITION"), true);
            Banc.Verifie("les equipements nommes ailleurs sont cites",
                         pos.Contains("Q022") && pos.Contains("Q028"), true);
            Banc.Verifie("et l'article 4.1 avec son titre",
                         pos.Contains("4.1"), true);

            Banc.Verifie("le mot de la fin de LIMite le cite textuellement",
                         EquipementPrivatifRules.LeMotDeLaFinDeLIMite.Contains(
                             "LOCALISE, le reglement QUALIFIE"), true);
            Banc.Verifie("et nomme les cinq delegations",
                         EquipementPrivatifRules.LeMotDeLaFinDeLIMite.Contains(
                             "BranchementRectiligneRules")
                         && EquipementPrivatifRules.LeMotDeLaFinDeLIMite.Contains(
                             "CaniveauRules"), true);

            string pre = EquipementPrivatifRules.QuatrePreconditionsDansUneSection();
            Banc.Verifie("les quatre preconditions sont recomptees",
                         pre.Contains(" 4 "), true);
            Banc.Verifie("et les quatre types aussi",
                         pre.Contains("Verifie : les 4 types"), true);
            Banc.Verifie("Q008 est nommee comme seule exclusivite",
                         pre.Contains("Q008"), true);

            Banc.Verifie("la precondition trouvee dans le code est annoncee",
                         EquipementPrivatifRules.LaPreconditionTrouveeDansLeCode.Contains(
                             "PRECONDITION MANQUANTE DANS LE CODE"), true);
            Banc.Verifie("elle nomme le correctif",
                         EquipementPrivatifRules.LaPreconditionTrouveeDansLeCode.Contains(
                             "DiametresActifs"), true);

            string t1 = EquipementPrivatifRules.T1SeuleTroisiemeFois();
            Banc.Verifie("la troisieme fois est dite",
                         t1.Contains("TROISIEME FOIS"), true);
            Banc.Verifie("les deux autres questions propres sont citees",
                         t1.Contains("Q019") && t1.Contains("Q014"), true);
            Banc.Verifie("et le brouillon T3 est nomme avec son article",
                         t1.Contains("ART. 17 GPSO"), true);
            Banc.Verifie("il recompte 3 sans parent et 2 gardees",
                         t1.Contains("Des 3 ") && t1.Contains("en gardent 2"), true);

            foreach (string s in new[] { EquipementPrivatifRules.HorsControle,
                                         EquipementPrivatifRules.PourquoiAucunDessin })
            {
                Banc.Verifie("un texte de fond fait au moins 250 signes",
                             s.Length >= 250, true);
            }
            Banc.Verifie("le hors-controle nomme Q012, la question voisine",
                         EquipementPrivatifRules.HorsControle.Contains("Q012"), true);
            Banc.Verifie("et le non-dessin renvoie a MATerialisation",
                         EquipementPrivatifRules.PourquoiAucunDessin.Contains(
                             "COTATION MATerialisation"), true);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Plafond()
        {
            Banc.Groupe("Equipement : le plafond U+00FF du gabarit");

            List<string> textes = new List<string>
            {
                EquipementPrivatifRules.UneQuestionDePosition(),
                EquipementPrivatifRules.LeMotDeLaFinDeLIMite,
                EquipementPrivatifRules.QuatrePreconditionsDansUneSection(),
                EquipementPrivatifRules.LaPreconditionTrouveeDansLeCode,
                EquipementPrivatifRules.T1SeuleTroisiemeFois(),
                EquipementPrivatifRules.HorsControle,
                EquipementPrivatifRules.PourquoiAucunDessin,
                EquipementPrivatifRules.ArticleDuBrouillonT3,
                RegardBranchementRules.PourquoiPasDeDiametre(ReseauPublic.Unitaire),
                RegardBranchementRules.PourquoiPasDeDiametre(ReseauPublic.Inconnu),
                RegardBranchementRules.DesaccordDiametreEp
            };
            foreach (FamilleEnAval f in new[] { FamilleEnAval.Inconnue,
                                                FamilleEnAval.Egout,
                                                FamilleEnAval.AutreBoite,
                                                FamilleEnAval.RegardDeVisite,
                                                FamilleEnAval.TeDeVisite,
                                                FamilleEnAval.Siphon,
                                                FamilleEnAval.Grille })
            {
                textes.Add(EquipementPrivatifRules.NomFamille(f));
            }
            foreach (VerdictEquipement v in new[] { VerdictEquipement.SansLimite,
                                                    VerdictEquipement.RienEnAval,
                                                    VerdictEquipement.AttenduSeul,
                                                    VerdictEquipement.ASoumettre })
            {
                textes.Add(EquipementPrivatifRules.NomVerdict(v));
                textes.Add(EquipementPrivatifRules.Explication(v));
            }
            foreach (string x in EquipementPrivatifRules.LesTroisSansParent) textes.Add(x);
            foreach (string x in EquipementPrivatifRules.LesDeuxGardees) textes.Add(x);
            foreach (string x in EquipementPrivatifRules.QuatrePreconditions) textes.Add(x);
            foreach (string x in EquipementPrivatifRules.EquipementsNommesAilleurs)
                textes.Add(x);

            BilanEquipement b = new BilanEquipement { Ouvrages = 9 };
            b.Limites.Add("Brchmt");
            b.Aval.Add(O("Egout", FamilleEnAval.Egout));
            b.Aval.Add(O("R9", FamilleEnAval.RegardDeVisite));
            textes.Add(EquipementPrivatifRules.Bilan(b));
            foreach (string l in EquipementPrivatifRules.LignesParFamille(b))
                textes.Add(l);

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
