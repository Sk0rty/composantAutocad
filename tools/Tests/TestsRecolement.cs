using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;
using AutoCADExtensions.Modules.Canalisations;

namespace ArodTests
{
    /// <summary>
    /// Le dossier de recolement (`COTATION REColement`).
    ///
    /// Le CONTENU du dossier n'est pas specifie dans les sources : le referentiel ne le
    /// mentionne qu'une fois, comme la septieme ligne du Poste 0 (« fourniture de dossier
    /// de recolement sur support informatique », forfait, quantite 1). Ce qui EST specifie,
    /// c'est ce qu'un plan AROD doit porter -- logique_metier_plan_arod.md S2.2 a S2.4 --
    /// et comme le recolement est le plan, c'est la que le controle est possible.
    ///
    /// Le temoin central : le TYPE DE LIGNE, seul point que ce controle apporte et qu'aucun
    /// autre passage ne voit, parce qu'il confronte deux sources qui peuvent se
    /// contredire -- la situation en XData et le type de ligne porte par la polyligne.
    /// </summary>
    internal static class TestsRecolement
    {
        internal static void Tout()
        {
            LeConstat();
            LeTypeDeLigne();
            LesPieces();
            LOrdre();
            LesLignes();
            LeBilan();
            CeQuiNestPasControle();
        }

        private static void LeConstat()
        {
            Banc.Groupe("Recolement : le constat, dit d'emblee");

            string c = RecolementRules.ContenuNonSpecifie;
            Banc.Verifie("le constat ouvre le passage",
                         c.StartsWith("LE CONTENU D'UN DOSSIER DE RECOLEMENT N'EST PAS"
                                      + " SPECIFIE DANS LES SOURCES"), true);
            Banc.Verifie("la seule mention est citee",
                         c.Contains("SUR SUPPORT INFORMATIQUE"), true);
            Banc.Verifie("et son statut : forfait, quantite 1",
                         c.Contains("forfait, quantite 1"), true);
            Banc.Verifie("ce qui manque est enumere",
                         c.Contains("Pas de liste de pieces"), true);
            Banc.Verifie("la NF EN 1610 est dite nommee et non developpee",
                         c.Contains("NOMMEE dans le cadre normatif"), true);
            Banc.Verifie("et non reproduite, car payante",
                         c.Contains("norme payante"), true);
            Banc.Verifie("le pivot du raisonnement est dit",
                         c.Contains("le recolement EST le plan"), true);
            Banc.Verifie("avec la source de ce qui EST specifie",
                         c.Contains("logique_metier_plan_arod.md"), true);
        }

        private static void LeTypeDeLigne()
        {
            Banc.Groupe("Recolement : le type de ligne (temoin)");

            // Le gabarit : enterre = pointille CACHE, elevation = trait plein.
            Banc.Verifie("enterre attend CACHE",
                         RecolementRules.TypeDeLigneAttendu(Situation.Enterree), "CACHE");
            Banc.Verifie("elevation attend un trait plein",
                         RecolementRules.TypeDeLigneAttendu(Situation.Elevation),
                         AutoCADExtensions.Modules.TypesDeLigneNoms.Continu);

            // Un trace SUPPOSE : le referentiel ne fixe pas son type de ligne, la legende
            // le range a part. Ne rien attendre vaut mieux qu'attendre a tort.
            Banc.Verifie("suppose enterre : rien d'attendu",
                         RecolementRules.TypeDeLigneAttendu(Situation.SupposeeEnterree),
                         null);
            Banc.Verifie("suppose en elevation : rien d'attendu",
                         RecolementRules.TypeDeLigneAttendu(Situation.SupposeeElevation),
                         null);

            // L'accord.
            Banc.Verifie("enterre en CACHE : accorde",
                         RecolementRules.TypeDeLigneAccorde(Situation.Enterree, "CACHE"),
                         true);
            Banc.Verifie("la casse n'importe pas",
                         RecolementRules.TypeDeLigneAccorde(Situation.Enterree, "cache"),
                         true);
            Banc.Verifie("les espaces non plus",
                         RecolementRules.TypeDeLigneAccorde(Situation.Enterree, " CACHE "),
                         true);

            // LE CAS QUI COMPTE : declare enterre, trace en trait plein. Le plan se
            // contredit, et aucun autre passage ne le voit.
            Banc.Verifie("enterre en trait plein : NON accorde",
                         RecolementRules.TypeDeLigneAccorde(Situation.Enterree,
                                                            "Continuous"), false);
            // Le gabarit porte DEUX noms pour la ligne continue : n'en accepter qu'un
            // signalerait a tort tous les traces de l'autre.
            Banc.Verifie("elevation en « Continuous » : accorde",
                         RecolementRules.TypeDeLigneAccorde(Situation.Elevation,
                                                            "Continuous"), true);
            Banc.Verifie("elevation en « CONTINU » : accorde AUSSI",
                         RecolementRules.TypeDeLigneAccorde(Situation.Elevation,
                                                            "CONTINU"), true);
            Banc.Verifie("et la casse n'y change rien",
                         RecolementRules.TypeDeLigneAccorde(Situation.Elevation,
                                                            "continu"), true);
            Banc.Verifie("elevation en CACHE : NON accorde non plus",
                         RecolementRules.TypeDeLigneAccorde(Situation.Elevation, "CACHE"),
                         false);
            Banc.Verifie("enterre en CACHEX2 : NON accorde, ce n'est pas le motif",
                         RecolementRules.TypeDeLigneAccorde(Situation.Enterree,
                                                            "CACHEX2"), false);

            // Herite du calque : c'est le calque qui porte le motif, et le gabarit le
            // prevoit ainsi. Accorde, donc.
            Banc.Verifie("ByLayer : accorde, le calque porte le motif",
                         RecolementRules.TypeDeLigneAccorde(Situation.Enterree,
                                                            "ByLayer"), true);
            Banc.Verifie("ByBlock : accorde aussi",
                         RecolementRules.TypeDeLigneAccorde(Situation.Enterree,
                                                            "ByBlock"), true);
            Banc.Verifie("nom vide : traite comme herite",
                         RecolementRules.TypeDeLigneAccorde(Situation.Enterree, ""), true);
            Banc.Verifie("nom nul : traite comme herite",
                         RecolementRules.TypeDeLigneAccorde(Situation.Enterree, null),
                         true);

            // Un trace suppose est accorde quel que soit son type de ligne.
            foreach (string lt in new[] { "CACHE", "Continuous", "N'IMPORTE QUOI", "" })
            {
                Banc.Verifie("suppose : accorde avec « " + lt + " »",
                             RecolementRules.TypeDeLigneAccorde(
                                 Situation.SupposeeEnterree, lt), true);
            }

            // Le motif attendu vient de TypesDeLigne, pas d'une chaine recopiee.
            Banc.Verifie("le motif enterre est celui de TypesDeLigne",
                         RecolementRules.TypeDeLigneAttendu(Situation.Enterree),
                         AutoCADExtensions.Modules.TypesDeLigneNoms.Cache);
        }

        private static void LesPieces()
        {
            Banc.Groupe("Recolement : les huit pieces");

            PieceRecolement[] toutes = RecolementRules.Ordre();
            Banc.Verifie("l'ordre couvre les huit pieces", toutes.Length, 8);

            // Chaque piece a un nom, une raison et -- sauf exception -- un remede.
            foreach (PieceRecolement p in toutes)
            {
                Banc.Verifie("la piece " + p + " a un nom",
                             RecolementRules.NomPiece(p) != null, true);
                Banc.Verifie("la piece " + p + " a une raison",
                             RecolementRules.Pourquoi(p) != null, true);
                Banc.Verifie("la piece " + p + " a un remede",
                             RecolementRules.Remede(p) != null, true);
            }

            // Les remedes nomment de vraies commandes de l'extension.
            Banc.Verifie("le diametre renvoie a CANALMODIF",
                         RecolementRules.Remede(PieceRecolement.Diametre)
                             .Contains("CANALMODIF"), true);
            Banc.Verifie("l'etiquette renvoie a COTATION Diametres",
                         RecolementRules.Remede(PieceRecolement.Etiquette)
                             .Contains("COTATION Diametres"), true);
            Banc.Verifie("le fil d'eau renvoie a FILEAU",
                         RecolementRules.Remede(PieceRecolement.FilEau)
                             .Contains("FILEAU"), true);
            Banc.Verifie("et a COTATION Profondeurs pour la cote",
                         RecolementRules.Remede(PieceRecolement.FilEau)
                             .Contains("COTATION Profondeurs"), true);
            Banc.Verifie("le raccordement renvoie a RACCORDER",
                         RecolementRules.Remede(PieceRecolement.Raccordement)
                             .Contains("RACCORDER"), true);
            Banc.Verifie("le type de ligne cite le motif du gabarit",
                         RecolementRules.Remede(PieceRecolement.TypeDeLigne)
                             .Contains("CACHE"), true);

            // La raison du type de ligne dit qu'il est le seul apport du passage.
            Banc.Verifie("le type de ligne est dit le seul point nouveau",
                         RecolementRules.Pourquoi(PieceRecolement.TypeDeLigne)
                             .Contains("aucun autre passage ne voit"), true);
            Banc.Verifie("et qu'un plan peut se CONTREDIRE",
                         RecolementRules.Pourquoi(PieceRecolement.TypeDeLigne)
                             .Contains("CONTREDIT"), true);
            // La distinction donnee / dessin est tenue.
            Banc.Verifie("l'etiquette distingue la donnee du dessin",
                         RecolementRules.Pourquoi(PieceRecolement.Etiquette)
                             .Contains("se lit a l'oeil"), true);
            // Le raccordement n'est pas presente comme une exigence de gabarit.
            Banc.Verifie("le raccordement est dit condition, pas exigence de gabarit",
                         RecolementRules.Pourquoi(PieceRecolement.Raccordement)
                             .Contains("condition de tout le reste"), true);

            // Plafond du gabarit sur tout ce que le passage produit.
            List<string> textes = new List<string>
            {
                RecolementRules.ContenuNonSpecifie, RecolementRules.FlecheNonControlee,
                RecolementRules.HorsControle, RecolementRules.PourquoiAucunDessin
            };
            foreach (PieceRecolement p in toutes)
            {
                textes.Add(RecolementRules.NomPiece(p));
                textes.Add(RecolementRules.Pourquoi(p));
                textes.Add(RecolementRules.Remede(p));
                textes.Add(RecolementRules.Ligne(p, 2, 7,
                                                 new List<string> { "R1", "R2" }));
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

        private static void LOrdre()
        {
            Banc.Groupe("Recolement : l'ordre de lecture");

            PieceRecolement[] o = RecolementRules.Ordre();

            // Le raccordement d'abord : il conditionne les profondeurs, qui conditionnent
            // le reste.
            Banc.Verifie("le raccordement vient en premier", o[0],
                         PieceRecolement.Raccordement);
            // La donnee avant son dessin.
            int iDiametre = Array.IndexOf(o, PieceRecolement.Diametre);
            int iEtiquette = Array.IndexOf(o, PieceRecolement.Etiquette);
            Banc.Verifie("le diametre precede son etiquette", iDiametre < iEtiquette,
                         true);
            // La position avant le type de ligne qui en decoule.
            int iPosition = Array.IndexOf(o, PieceRecolement.Position);
            int iLigne = Array.IndexOf(o, PieceRecolement.TypeDeLigne);
            Banc.Verifie("la position precede le type de ligne", iPosition < iLigne, true);

            // Aucune piece n'est oubliee ni repetee.
            Banc.Verifie("les huit pieces de l'enum sont dans l'ordre",
                         o.Length, Enum.GetValues(typeof(PieceRecolement)).Length);
            HashSet<PieceRecolement> vues = new HashSet<PieceRecolement>();
            int doublons = 0;
            foreach (PieceRecolement p in o) if (!vues.Add(p)) doublons++;
            Banc.Verifie("aucune piece en double", doublons, 0);
        }

        private static void LesLignes()
        {
            Banc.Groupe("Recolement : lignes d'inventaire");

            Banc.Verifie("rien ne manque : pas de ligne",
                         RecolementRules.Ligne(PieceRecolement.Diametre, 0, 7, null), null);

            string l = RecolementRules.Ligne(PieceRecolement.Diametre, 2, 7,
                                             new List<string> { "R1", "R3" });
            Banc.Verifie("la ligne nomme la piece", l.Contains("diametre"), true);
            Banc.Verifie("et donne la proportion", l.Contains("2 sur 7"), true);
            Banc.Verifie("et les reperes", l.Contains("(R1, R3)"), true);

            Banc.Verifie("sans reperes : la proportion seule",
                         RecolementRules.Ligne(PieceRecolement.Diametre, 2, 7, null)
                             .Contains("2 sur 7"), true);
            Banc.Verifie("et pas de parenthese vide",
                         RecolementRules.Ligne(PieceRecolement.Diametre, 2, 7,
                                               new List<string>()).Contains("("), false);

            // Au-dela de huit reperes, le reste est COMPTE et non deroule : une ligne de
            // console qui deborde ne se lit plus.
            List<string> beaucoup = new List<string>();
            for (int i = 1; i <= 12; i++) beaucoup.Add("R" + i);
            string longue = RecolementRules.Ligne(PieceRecolement.FilEau, 12, 20,
                                                   beaucoup);
            Banc.Verifie("les huit premiers reperes sont nommes",
                         longue.Contains("R1, R2, R3, R4, R5, R6, R7, R8"), true);
            Banc.Verifie("le neuvieme ne l'est pas", longue.Contains("R9,"), false);
            Banc.Verifie("et le reste est compte", longue.Contains("et 4 autres"), true);
            // Pile huit : rien a compter.
            List<string> huit = new List<string>();
            for (int i = 1; i <= 8; i++) huit.Add("R" + i);
            Banc.Verifie("pile huit reperes : aucun « et ... autres »",
                         RecolementRules.Ligne(PieceRecolement.FilEau, 8, 20, huit)
                             .Contains("autre"), false);
            // Neuf : un seul reste, au singulier.
            List<string> neuf = new List<string>(huit) { "R9" };
            Banc.Verifie("neuf reperes : « et 1 autre », au singulier",
                         RecolementRules.Ligne(PieceRecolement.FilEau, 9, 20, neuf)
                             .Contains("et 1 autre)"), true);
        }

        private static void LeBilan()
        {
            Banc.Groupe("Recolement : bilan et conclusion");

            Banc.Verifie("bilan nul -> null", RecolementRules.Bilan(null), null);
            Banc.Verifie("et pas complet non plus",
                         RecolementRules.Complet(null), false);

            BilanRecolement vide = new BilanRecolement();
            Banc.Verifie("aucune canalisation : le bilan le dit",
                         RecolementRules.Bilan(vide).Contains("aucune canalisation"), true);
            // Un plan vide n'est PAS un plan complet : il n'y avait rien a controler.
            Banc.Verifie("un plan vide n'est pas « complet »",
                         RecolementRules.Complet(vide), false);
            Banc.Verifie("et n'a pas de conclusion a donner",
                         RecolementRules.Conclusion(vide), null);

            BilanRecolement complet = new BilanRecolement { Canaux = 4, Ouvrages = 5 };
            Banc.Verifie("rien ne manque : complet",
                         RecolementRules.Complet(complet), true);
            Banc.Verifie("le bilan dit les sept points",
                         RecolementRules.Bilan(complet).Contains("SEPT points controles"),
                         true);
            Banc.Verifie("avec les comptes au pluriel",
                         RecolementRules.Bilan(complet)
                             .Contains("4 canalisations et 5 ouvrages"), true);
            Banc.Verifie("et le rappel de la fleche non controlee",
                         RecolementRules.Bilan(complet).Contains("fleche de sens"), true);
            // Complet ne vaut PAS quitus : c'est le point delicat.
            Banc.Verifie("complet ne vaut pas quitus du dossier",
                         RecolementRules.Conclusion(complet).Contains("ne vaut PAS quitus"),
                         true);

            // Un manque enregistre a zero ne compte pas comme un point incomplet.
            BilanRecolement faux = new BilanRecolement { Canaux = 4, Ouvrages = 5 };
            faux.Manques[PieceRecolement.Diametre] = 0;
            Banc.Verifie("un manque a zero ne rend pas incomplet",
                         RecolementRules.Complet(faux), true);
            Banc.Verifie("et ne compte pas dans les points incomplets",
                         RecolementRules.PiecesIncompletes(faux), 0);

            BilanRecolement partiel = new BilanRecolement { Canaux = 7, Ouvrages = 9 };
            partiel.Manque(PieceRecolement.Diametre, "R1");
            partiel.Manque(PieceRecolement.Diametre, "R3");
            partiel.Manque(PieceRecolement.Etiquette, "R1");
            Banc.Verifie("deux pieces incompletes",
                         RecolementRules.PiecesIncompletes(partiel), 2);
            Banc.Verifie("deux manques de diametre",
                         partiel.Manques[PieceRecolement.Diametre], 2);
            Banc.Verifie("et les deux reperes sont retenus",
                         partiel.Reperes[PieceRecolement.Diametre].Count, 2);
            Banc.Verifie("le plan n'est pas complet",
                         RecolementRules.Complet(partiel), false);
            Banc.Verifie("le bilan accorde son pluriel",
                         RecolementRules.Bilan(partiel)
                             .Contains("2 points incomplets sur les sept"), true);
            Banc.Verifie("et la conclusion renvoie aux commandes",
                         RecolementRules.Conclusion(partiel)
                             .Contains("la commande qui le comble"), true);
            Banc.Verifie("en disant pourquoi l'ordre compte",
                         RecolementRules.Conclusion(partiel)
                             .Contains("le raccordement conditionne"), true);

            // Un seul point : singulier.
            BilanRecolement un = new BilanRecolement { Canaux = 3, Ouvrages = 1 };
            un.Manque(PieceRecolement.FilEau, "R1");
            Banc.Verifie("un seul point : singulier",
                         RecolementRules.Bilan(un)
                             .Contains("1 point incomplet sur les sept"), true);

            // Un meme repere signale deux fois sur la meme piece ne compte qu'une fois
            // dans la liste -- mais bien deux fois dans le compte, qui porte sur les
            // occurrences.
            BilanRecolement doublon = new BilanRecolement { Canaux = 2 };
            doublon.Manque(PieceRecolement.Diametre, "R1");
            doublon.Manque(PieceRecolement.Diametre, "R1");
            Banc.Verifie("le compte retient les deux occurrences",
                         doublon.Manques[PieceRecolement.Diametre], 2);
            Banc.Verifie("la liste de reperes n'en retient qu'un",
                         doublon.Reperes[PieceRecolement.Diametre].Count, 1);
            // Un repere vide n'entre pas dans la liste, mais compte.
            BilanRecolement sansRepere = new BilanRecolement { Canaux = 1 };
            sansRepere.Manque(PieceRecolement.Diametre, "");
            Banc.Verifie("un repere vide compte quand meme",
                         sansRepere.Manques[PieceRecolement.Diametre], 1);
            Banc.Verifie("mais n'encombre pas la liste",
                         sansRepere.Reperes[PieceRecolement.Diametre].Count, 0);
            sansRepere.Manque(PieceRecolement.Diametre, null);
            Banc.Verifie("un repere nul non plus, et sans plantage",
                         sansRepere.Reperes[PieceRecolement.Diametre].Count, 0);
        }

        private static void CeQuiNestPasControle()
        {
            Banc.Groupe("Recolement : ce qui n'est pas controle");

            // La fleche : exigee par le gabarit, non controlee, et la raison est dite.
            string f = RecolementRules.FlecheNonControlee;
            Banc.Verifie("un point sur huit est annonce non controle",
                         f.Contains("UN POINT SUR HUIT N'EST PAS CONTROLE"), true);
            Banc.Verifie("l'exigence du gabarit est citee",
                         f.Contains("fleche vers l'aval"), true);
            Banc.Verifie("les noms de blocs documentes sont cites",
                         f.Contains("TxT_Fleche_Fonte"), true);
            Banc.Verifie("mais dits absents de l'extrait verifiable",
                         f.Contains("ABSENTS de"), true);
            Banc.Verifie("et le refus d'inventer un nom de bloc est dit",
                         f.Contains("inventer un nom de bloc"), true);
            Banc.Verifie("le SENS, lui, n'est pas en cause",
                         f.Contains("vient de l'ordre"), true);
            Banc.Verifie("et une sortie est proposee",
                         f.Contains("donnez-moi le nom de bloc exact"), true);

            // Et la limite de fond : present n'est pas juste.
            string h = RecolementRules.HorsControle;
            Banc.Verifie("le format de remise est hors controle",
                         h.Contains("format de remise"), true);
            Banc.Verifie("les essais de reception aussi",
                         h.Contains("NF EN 1610"), true);
            Banc.Verifie("la limite de fond est dite : present n'est pas juste",
                         h.Contains("PRESENTES"), true);
            Banc.Verifie("avec son exemple",
                         h.Contains("un diametre faux passe ce controle"), true);

            Banc.Verifie("le passage dit qu'il ne dessine rien",
                         RecolementRules.PourquoiAucunDessin.Contains("ne DESSINE rien"),
                         true);
            Banc.Verifie("et pourquoi il arrive en dernier",
                         RecolementRules.PourquoiAucunDessin.Contains("en dernier"), true);
        }
    }
}
