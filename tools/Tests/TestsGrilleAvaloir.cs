using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;
using AutoCADExtensions.Modules.Canalisations;

namespace ArodTests
{
    /// <summary>
    /// Le banc de la GRILLE AVALOIR (`COTATION AValoir`).
    ///
    /// Presque tout y est delegue : la reconnaissance a SiphonSolRules, le verdict de
    /// raccordement aussi, la fouille a TrancheeRules, le bareme d'acces a RegardCoteRules.
    /// Le banc PROUVE ces delegations plutot que de les rejouer. Ce qui lui reste en
    /// propre : les quatre tailles du gabarit, l'absence TOTALE de prix, et les deux
    /// comptes de territoires du depouillement.
    /// </summary>
    internal static class TestsGrilleAvaloir
    {
        internal static void Tout()
        {
            Delegations();
            Tailles();
            Prix();
            Fonction();
            Descentes();
            Territoires();
            Libelles();
            Bilans();
            Textes();
            Plafond();
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Delegations()
        {
            Banc.Groupe("Grille avaloir : ce qui est delegue, et prouve tel");

            // La reconnaissance est celle du passage precedent, pas une seconde.
            foreach (string nom in new[] { "Grille 30x30", "Grille 60x60", "G01grille" })
            {
                Banc.Verifie("« " + nom + " » : meme verdict que SiphonSolRules",
                             GrilleAvaloirRules.EstAvaloir(nom),
                             SiphonSolRules.EstGrille(nom));
                Banc.Verifie("et c'est bien une grille",
                             GrilleAvaloirRules.EstAvaloir(nom), true);
            }
            Banc.Verifie("un siphon de sol n'en est pas une",
                         GrilleAvaloirRules.EstAvaloir(BlocsPiecesNoms.SiphonSol), false);
            Banc.Verifie("un regard carre non plus",
                         GrilleAvaloirRules.EstAvaloir("Regard 40x40"), false);
            Banc.Verifie("un nom null ne plante pas",
                         GrilleAvaloirRules.EstAvaloir(null), false);

            // La fouille vient de TrancheeRules, et le banc le prouve.
            foreach (double c in GrilleAvaloirRules.TaillesDuGabaritCm)
            {
                Banc.Verifie("la fouille d'un " + c + " cm est celle de TrancheeRules",
                             GrilleAvaloirRules.FouilleM(c),
                             TrancheeRules.FouilleOuvrageM(c));
            }
            Banc.Verifie("une grille 40x40 fouille sur 1,40 m",
                         GrilleAvaloirRules.FouilleM(40.0), 1.40);
            Banc.Verifie("une cote NaN ne donne pas de fouille",
                         double.IsNaN(GrilleAvaloirRules.FouilleM(double.NaN)), true);
            Banc.Verifie("une cote nulle non plus",
                         double.IsNaN(GrilleAvaloirRules.FouilleM(0.0)), true);

            // Le bareme d'acces ne vise pas les grilles -- sur les QUATRE tailles.
            foreach (double c in GrilleAvaloirRules.TaillesDuGabaritCm)
            {
                Banc.Verifie("le bareme est sans objet pour un " + c + " cm",
                             GrilleAvaloirRules.Acces(c), AccesRegard.SansObjet);
            }
            // Meme une grille plus grande que le premier regard visitable.
            Banc.Verifie("meme un 120 cm reste sans objet",
                         GrilleAvaloirRules.Acces(120.0), AccesRegard.SansObjet);
            // Alors qu'un REGARD de 120 serait visitable : la difference est bien le
            // drapeau, pas la taille.
            Banc.Verifie("un regard de 120 cm, lui, est visitable",
                         RegardCoteRules.Acces(120.0, 120.0, true),
                         AccesRegard.Visitable);
        }

        private static void Tailles()
        {
            Banc.Groupe("Grille avaloir : les quatre tailles du gabarit");

            Banc.Verifie("quatre tailles au gabarit",
                         GrilleAvaloirRules.TaillesDuGabaritCm.Count, 4);
            foreach (double c in new double[] { 30, 40, 50, 60 })
            {
                Banc.Verifie("le " + c + " cm est au gabarit",
                             GrilleAvaloirRules.TailleDuGabarit(c), true);
            }
            // Le 20x20 de l'etiquette interne du bloc dynamique n'existe PAS comme bloc.
            Banc.Verifie("le 20x20 de l'etiquette interne n'est PAS au gabarit",
                         GrilleAvaloirRules.TailleDuGabarit(20.0), false);
            Banc.Verifie("ni un 70, qui est une taille de REGARD",
                         GrilleAvaloirRules.TailleDuGabarit(70.0), false);
            Banc.Verifie("ni un 45 inventé",
                         GrilleAvaloirRules.TailleDuGabarit(45.0), false);
            Banc.Verifie("une cote NaN n'est pas au gabarit",
                         GrilleAvaloirRules.TailleDuGabarit(double.NaN), false);
        }

        private static void Prix()
        {
            Banc.Groupe("Grille avaloir : aucun prix, et c'est le constat");

            // La liste des tailles tarifees est VIDE, et c'est le resultat du
            // depouillement, pas un oubli.
            Banc.Verifie("aucune taille n'est tarifee",
                         GrilleAvaloirRules.TaillesTarifeesCm.Count, 0);
            foreach (double c in GrilleAvaloirRules.TaillesDuGabaritCm)
            {
                Banc.Verifie("le " + c + " cm du gabarit n'a PAS de prix",
                             GrilleAvaloirRules.Tarifee(c), false);
            }
            Banc.Verifie("une cote NaN non plus",
                         GrilleAvaloirRules.Tarifee(double.NaN), false);

            // Et surtout : aucun prix de REGARD n'est repris par ressemblance de taille.
            // Un regard de 40x40 vaut 100 EUR ; une grille de 40x40 ne vaut rien au
            // classeur.
            Banc.Verifie("un regard de 40x40 a bien un prix, lui",
                         RegardBranchementRules.PrixRegardEuro(40.0), 100.0);
            Banc.Verifie("mais la grille de meme cote n'en prend pas",
                         GrilleAvaloirRules.Tarifee(40.0), false);
            Banc.Verifie("de meme pour le 30x30",
                         RegardBranchementRules.CoteTarifee(30.0)
                         && !GrilleAvaloirRules.Tarifee(30.0), true);
            // Les deux tailles que le regard ne tarife pas non plus : 50 et 60.
            Banc.Verifie("le 50 n'est tarife ni en regard ni en grille",
                         RegardBranchementRules.CoteTarifee(50.0)
                         || GrilleAvaloirRules.Tarifee(50.0), false);
            Banc.Verifie("le 60 est tarife en regard mais pas en grille",
                         RegardBranchementRules.CoteTarifee(60.0)
                         && !GrilleAvaloirRules.Tarifee(60.0), true);

            // La seule grille tarifee est celle du caniveau, au METRE.
            Banc.Verifie("le caniveau grille fonte vaut 85 EUR le ml",
                         GrilleAvaloirRules.CaniveauGrilleFonteEuroMl, 85.0);
        }

        private static void Fonction()
        {
            Banc.Groupe("Grille avaloir : la fonction est « collecte EP »");

            // Le verdict est DELEGUE : meme fonction que pour le siphon de sol.
            Banc.Verifie("l'EP est lue comme EP",
                         SiphonSolRules.Raccordement(
                             new List<PipeType> { PipeType.EauxPluviales }),
                         VerdictRaccordement.EauxPluviales);

            string ep = GrilleAvaloirRules.LectureFonction(
                VerdictRaccordement.EauxPluviales);
            Banc.Verifie("l'EP est la fonction de l'ouvrage",
                         ep.Contains("collecte EP"), true);
            Banc.Verifie("et rien n'est a signaler",
                         ep.Contains("Rien a signaler"), true);

            // L'attente est OPPOSEE a celle du siphon de sol : le banc tient le contraste.
            string euGrille = GrilleAvaloirRules.LectureFonction(
                VerdictRaccordement.EauxUsees);
            Banc.Verifie("l'EU rompt la separativite pour une grille",
                         euGrille.Contains("ROMPT LA"), true);
            Banc.Verifie("le S7 est cite", euGrille.Contains("S7"), true);
            Banc.Verifie("le constat aussi",
                         euGrille.Contains("separation_eu_ep"), true);
            Banc.Verifie("et la reserve de l'unitaire est posee",
                         euGrille.Contains("UNITAIRE"), true);
            Banc.Verifie("avec le passage qui l'a etablie",
                         euGrille.Contains("COTATION BPE"), true);

            string euSiphon = SiphonSolRules.LectureRaccordement(
                VerdictRaccordement.EauxUsees);
            Banc.Verifie("alors que pour le siphon de sol l'EU est ce qu'on veut",
                         euSiphon.Contains("Rien a signaler"), true);
            Banc.Verifie("les deux lectures de l'EU sont donc differentes",
                         euGrille == euSiphon, false);

            Banc.Verifie("le mixte renvoie au territoire",
                         GrilleAvaloirRules.LectureFonction(VerdictRaccordement.Autre)
                             .Contains("territoire"), true);
            Banc.Verifie("sans canalisation, rien a lire",
                         GrilleAvaloirRules.LectureFonction(
                             VerdictRaccordement.NonControlable), null);
        }

        private static void Descentes()
        {
            Banc.Groupe("Grille avaloir : une descente au pied (T2 44, VGP 93)");

            Banc.Verifie("aucune descente -> rien a lire",
                         GrilleAvaloirRules.LectureDescente(0, false), null);
            Banc.Verifie("un compte negatif non plus",
                         GrilleAvaloirRules.LectureDescente(-1, true), null);

            string prive = GrilleAvaloirRules.LectureDescente(1, false);
            Banc.Verifie("la descente est comptee",
                         prive.Contains("1 descente(s)"), true);
            Banc.Verifie("T2 est cite", prive.Contains("T2 art. 44"), true);
            Banc.Verifie("VGP aussi avec son titre",
                         prive.Contains("PRATIQUES INTERDITES"), true);
            Banc.Verifie("hors du RLP, la lecture VGP ne s'applique pas",
                         prive.Contains("ne s'y applique donc pas"), true);
            Banc.Verifie("mais celle de T2 si", prive.Contains("celle de T2 si"), true);

            string publique = GrilleAvaloirRules.LectureDescente(2, true);
            Banc.Verifie("deux descentes sont comptees",
                         publique.Contains("2 descente(s)"), true);
            Banc.Verifie("en aval du RLP, le cote public est dit",
                         publique.Contains("cote PUBLIC"), true);
            Banc.Verifie("et les deux lectures s'appliquent",
                         publique.Contains("les deux lectures s'appliquent"), true);
        }

        private static void Territoires()
        {
            Banc.Groupe("Grille avaloir : les deux comptes du depouillement");

            Banc.Verifie("DEUX territoires interdisent ou interrogent le raccordement",
                         GrilleAvaloirRules.TerritoiresRaccordementInterdit.Count, 2);
            Banc.Verifie("ONZE demandent une gestion EP a la parcelle",
                         GrilleAvaloirRules.TerritoiresGestionEp.Count, 11);

            // Chaque entree porte son article : sans lui, la liste ne sert a rien.
            foreach (string e in GrilleAvaloirRules.TerritoiresRaccordementInterdit)
            {
                Banc.Verifie("« " + e.Substring(0, 12) + "... » porte un article",
                             e.Contains("ARTICLE"), true);
            }
            foreach (string e in GrilleAvaloirRules.TerritoiresGestionEp)
            {
                Banc.Verifie("« " + e.Substring(0, 10) + "... » porte un article",
                             e.Contains("ARTICLE") || e.Contains("ART "), true);
            }

            // Les deux nuances de la premiere liste : la restriction de VGP et son titre.
            Banc.Verifie("T2 est dit SANS restriction",
                         GrilleAvaloirRules.TerritoiresRaccordementInterdit[0]
                             .Contains("sans restriction"), true);
            Banc.Verifie("VGP est dit restreint au public",
                         GrilleAvaloirRules.TerritoiresRaccordementInterdit[1]
                             .Contains("DOMAINE PUBLIC"), true);
            Banc.Verifie("et son article s'intitule « pratiques interdites »",
                         GrilleAvaloirRules.TerritoiresRaccordementInterdit[1]
                             .Contains("PRATIQUES INTERDITES"), true);
            // Et la reserve de T2 sur la gestion EP : « nouveau projet ».
            Banc.Verifie("T2 limite sa gestion EP aux nouveaux projets",
                         GrilleAvaloirRules.TerritoiresGestionEp[0]
                             .Contains("NOUVEAU PROJET"), true);
            // Les deux territoires de la premiere liste sont aussi dans la seconde.
            int communs = 0;
            foreach (string a in GrilleAvaloirRules.TerritoiresRaccordementInterdit)
            {
                string code = a.Substring(0, a.IndexOf(" :", StringComparison.Ordinal));
                foreach (string b in GrilleAvaloirRules.TerritoiresGestionEp)
                {
                    if (b.StartsWith(code + " :", StringComparison.Ordinal)) communs++;
                }
            }
            Banc.Verifie("T2 et VGP sont dans les DEUX listes", communs, 2);
        }

        private static void Libelles()
        {
            Banc.Groupe("Grille avaloir : les libelles");

            Avaloir a = new Avaloir
            {
                NomBloc = "Grille 40x40", Repere = "G1", CoteCm = 40.0
            };
            a.Natures.Add(PipeType.EauxPluviales);
            string l = GrilleAvaloirRules.Libelle(a);
            Banc.Verifie("le libelle porte le repere", l.Contains("G1"), true);
            Banc.Verifie("le nom de bloc", l.Contains("Grille 40x40"), true);
            Banc.Verifie("la cote", l.Contains("40 cm"), true);
            Banc.Verifie("et la nature", l.Contains("EP"), true);
            Banc.Verifie("sans descente, rien n'est dit d'une descente",
                         l.Contains("descente"), false);
            Banc.Verifie("ni du RLP", l.Contains("RLP"), false);

            Avaloir b = new Avaloir { NomBloc = "Grille 60x60", EnAvalDuRlp = true };
            b.Natures.Add(PipeType.EauxUsees);
            b.Descentes.Add("C04DAU");
            string l2 = GrilleAvaloirRules.Libelle(b);
            Banc.Verifie("sans repere, le nom de bloc suffit",
                         l2.Contains("Grille 60x60"), true);
            Banc.Verifie("sans cote, rien n'est invente", l2.Contains("cm"), false);
            Banc.Verifie("la descente est dite", l2.Contains("1 descente(s)"), true);
            Banc.Verifie("et l'aval du RLP aussi", l2.Contains("en aval du RLP"), true);

            Banc.Verifie("un avaloir nul ne plante pas",
                         GrilleAvaloirRules.Libelle(null), null);
        }

        private static void Bilans()
        {
            Banc.Groupe("Grille avaloir : le bilan");

            BilanAvaloir bi = new BilanAvaloir();
            Avaloir a1 = new Avaloir { NomBloc = "Grille 40x40", CoteCm = 40.0 };
            a1.Natures.Add(PipeType.EauxPluviales);
            Avaloir a2 = new Avaloir { NomBloc = "Grille 30x30", CoteCm = 30.0,
                                       EnAvalDuRlp = true };
            a2.Natures.Add(PipeType.EauxUsees);
            a2.Descentes.Add("C04DAU");
            Avaloir a3 = new Avaloir { NomBloc = "G01grille", CoteCm = 70.0 };
            Avaloir a4 = new Avaloir { NomBloc = "G01grille" };
            bi.Avaloirs.Add(a1); bi.Avaloirs.Add(a2);
            bi.Avaloirs.Add(a3); bi.Avaloirs.Add(a4);

            string s = GrilleAvaloirRules.Bilan(bi);
            Banc.Verifie("les grilles sont comptees", s.Contains("4 grille(s)"), true);
            Banc.Verifie("celle sur de l'EU est dite", s.Contains("1 sur de l'EU"), true);
            Banc.Verifie("celle avec une descente aussi",
                         s.Contains("1 avec une descente"), true);
            Banc.Verifie("celle en aval du RLP aussi",
                         s.Contains("1 en aval du RLP"), true);
            Banc.Verifie("celle sans cote aussi", s.Contains("1 sans cote"), true);
            Banc.Verifie("et celle hors des quatre tailles",
                         s.Contains("1 hors des quatre tailles"), true);

            BilanAvaloir vide = new BilanAvaloir();
            string sv = GrilleAvaloirRules.Bilan(vide);
            Banc.Verifie("un bilan vide se dit quand meme",
                         sv.Contains("0 grille(s)"), true);
            Banc.Verifie("sans parler d'EU", sv.Contains("EU"), false);
            Banc.Verifie("ni de cote manquante", sv.Contains("cote"), false);
            Banc.Verifie("le rayon est NaN par defaut",
                         double.IsNaN(vide.RayonM), true);
            Banc.Verifie("et aucun RLP n'est suppose trouve", vide.RlpTrouve, false);
            Banc.Verifie("un bilan nul ne plante pas",
                         GrilleAvaloirRules.Bilan(null), null);
        }

        private static void Textes()
        {
            Banc.Groupe("Grille avaloir : ce qui est dit, et ses sources");

            string p = GrilleAvaloirRules.AucunPrixAucunPoste;
            Banc.Verifie("l'absence totale de prix est dite",
                         p.Contains("AUCUN PRIX ET AUCUN POSTE"), true);
            Banc.Verifie("les quatre tailles du gabarit sont rappelees",
                         p.Contains("QUATRE TAILLES"), true);
            Banc.Verifie("ce qui EST tarife est cite pour contraste",
                         p.Contains("quatre REGARDS carres"), true);
            Banc.Verifie("le caniveau est distingue par son repere",
                         p.Contains("repere C"), true);
            Banc.Verifie("et son unite", p.Contains("METRE LINEAIRE"), true);
            Banc.Verifie("le refus de reprendre un prix de regard est explicite",
                         p.Contains("n'est pas une grille de 40x40"), true);

            string f = GrilleAvaloirRules.LaFonctionEstEcrite;
            Banc.Verifie("la note de la bibliotheque est citee",
                         f.Contains("COLLECTE EP"), true);
            Banc.Verifie("le contraste avec le siphon de sol est dit",
                         f.Contains("INVERSE DU SIPHON DE SOL"), true);
            Banc.Verifie("l'attente opposee est nommee",
                         f.Contains("attente OPPOSEE"), true);
            Banc.Verifie("et la delegation justifiee",
                         f.Contains("pas un second"), true);

            string d = GrilleAvaloirRules.DeuxReglementsDeuxNuances;
            Banc.Verifie("les deux articles sont cites",
                         d.Contains("T2 art. 44") && d.Contains("VGP art. 93"), true);
            Banc.Verifie("les deux nuances sont dites",
                         d.Contains("plus severe sur la qualification"), true);
            Banc.Verifie("et le passage ne choisit pas",
                         d.Contains("ne choisit pas"), true);

            string r = GrilleAvaloirRules.LeDomainePublicSeDeduitDuRlp;
            Banc.Verifie("la deduction vient de LIMite",
                         r.Contains("COTATION LIMite"), true);
            Banc.Verifie("la fonction deja ecrite est nommee",
                         r.Contains("LimiteProprieteRules.EnAval"), true);
            Banc.Verifie("c'est dit deduction et non mesure",
                         r.Contains("pas une mesure"), true);
            Banc.Verifie("et le cas sans RLP est traite",
                         r.Contains("aucun RLP"), true);

            string t = GrilleAvaloirRules.LaTensionAvecLaGestionALaParcelle;
            Banc.Verifie("les onze territoires sont dits",
                         t.Contains("ONZE territoires"), true);
            Banc.Verifie("le zero rejet est cite", t.Contains("zero rejet"), true);
            Banc.Verifie("l'avaloir est dit collecter pour envoyer au reseau",
                         t.Contains("ENVOYER AU"), true);
            Banc.Verifie("les deux raisons de ne pas conclure sont donnees",
                         t.Contains("nouveaux projets")
                         && t.Contains("n'interdit l'avaloir"), true);
            Banc.Verifie("et l'absence de bloc de stockage est dite",
                         t.Contains("ni bassin ni noue"), true);

            string b = GrilleAvaloirRules.LeBaremeDAccesNeLaVisePas;
            Banc.Verifie("le bareme est dit sans objet",
                         b.Contains("SansObjet"), true);
            Banc.Verifie("sa source est citee", b.Contains("NF EN 476"), true);
            Banc.Verifie("la formule du depot est reprise",
                         b.Contains("c'est une grille"), true);
            Banc.Verifie("et la reutilisation est annoncee",
                         b.Contains("TEMOIN"), true);

            string h = GrilleAvaloirRules.HorsControle;
            Banc.Verifie("le hors controle va jusqu'a six",
                         h.Contains("(6)"), true);
            Banc.Verifie("le 0,05 est ecarte avec sa raison",
                         h.Contains("c'est la TOITURE"), true);
            Banc.Verifie("le 80 m est desamorce une fois de plus",
                         h.Contains("80 m"), true);
            Banc.Verifie("et l'absence de libelle d'ITV pour une grille est dite",
                         h.Contains("treize libelles"), true);
            // L'item (4) disait « aucun bloc, aucun calque » : la charte l'a leve.
            Banc.Verifie("le dispositif de gestion EP a ses symboles desormais",
                         h.Contains("il a desormais ses"), true);
            Banc.Verifie("et ce qui reste hors controle est le dimensionnement",
                         h.Contains("DIMENSIONNEMENT"), true);

            string n = GrilleAvaloirRules.PourquoiAucunDessin;
            Banc.Verifie("dix-huitieme passage sans dessin",
                         n.Contains("dix-huitieme"), true);
            Banc.Verifie("les cinq delegations sont nommees",
                         n.Contains("SiphonSolRules") && n.Contains("TrancheeRules")
                         && n.Contains("RegardCoteRules")
                         && n.Contains("LimiteProprieteRules"), true);
            Banc.Verifie("et ce qui s'ajoute est le depouillement",
                         n.Contains("zero prix"), true);
        }

        private static void Plafond()
        {
            Banc.Groupe("Grille avaloir : le plafond U+00FF");

            List<string> textes = new List<string>
            {
                GrilleAvaloirRules.AucunPrixAucunPoste,
                GrilleAvaloirRules.LaFonctionEstEcrite,
                GrilleAvaloirRules.DeuxReglementsDeuxNuances,
                GrilleAvaloirRules.LeDomainePublicSeDeduitDuRlp,
                GrilleAvaloirRules.LaTensionAvecLaGestionALaParcelle,
                GrilleAvaloirRules.LeBaremeDAccesNeLaVisePas,
                GrilleAvaloirRules.HorsControle,
                GrilleAvaloirRules.PourquoiAucunDessin,
                GrilleAvaloirRules.Bilan(new BilanAvaloir()),
                GrilleAvaloirRules.LectureDescente(1, false),
                GrilleAvaloirRules.LectureDescente(2, true),
            };
            foreach (VerdictRaccordement v in
                     Enum.GetValues(typeof(VerdictRaccordement)))
                textes.Add(GrilleAvaloirRules.LectureFonction(v));
            foreach (string e in GrilleAvaloirRules.TerritoiresRaccordementInterdit)
                textes.Add(e);
            foreach (string e in GrilleAvaloirRules.TerritoiresGestionEp) textes.Add(e);
            Avaloir a = new Avaloir
            {
                NomBloc = "Grille 40x40", Repere = "G1", CoteCm = 40.0,
                EnAvalDuRlp = true
            };
            a.Natures.Add(PipeType.EauxPluviales);
            a.Descentes.Add("C04DAU");
            textes.Add(GrilleAvaloirRules.Libelle(a));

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
