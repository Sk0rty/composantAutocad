using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;
using AutoCADExtensions.Modules.Batiment;

namespace ArodTests
{
    /// <summary>
    /// Le banc de l'EU EN CONTREBAS DE L'EGOUT.
    ///
    /// Il tient quatre choses que le passage affirme : que les treize territoires posent
    /// la question sous SIX intitules d'article differents, que deux d'entre eux ne posent
    /// PAS la meme mesure, que la comparaison est une difference de PROFONDEURS avec la
    /// reserve que cela impose, et que les deux reconnaissances employees -- l'egout et
    /// l'etage -- sont DELEGUEES a des regles deja ecrites.
    /// </summary>
    internal static class TestsContrebas
    {
        internal static void Tout()
        {
            LeReleve();
            LesQuatreLibelles();
            SixIntitules();
            LaMesure();
            LaVoirie();
            LesDelegations();
            Textes();
            Plafond();
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void LeReleve()
        {
            Banc.Groupe("Contrebas : les treize territoires");

            Banc.Verifie("treize territoires annonces",
                         ContrebasEgoutRules.NbTerritoiresAuTotal, 13);
            Banc.Verifie("treize territoires releves",
                         ContrebasEgoutRules.Territoires.Count, 13);

            List<string> codes = new List<string>();
            foreach (TerritoireContrebas t in ContrebasEgoutRules.Territoires)
            {
                Banc.Verifie("le code de " + t.Code + " n'est pas vide",
                             t.Code != null && t.Code.Length > 0, true);
                Banc.Verifie(t.Code + " a un article",
                             t.Article != null && t.Article.Length > 0, true);
                Banc.Verifie(t.Code + " a un titre",
                             t.Titre != null && t.Titre.Length > 0, true);
                Banc.Verifie(t.Code + " a un chapitre",
                             t.Chapitre != null && t.Chapitre.Length > 0, true);
                Banc.Verifie(t.Code + " n'est pas en double", codes.Contains(t.Code), false);
                codes.Add(t.Code);
                // La reference declaree est bien celle que le libelle NOMME : la table ne
                // peut pas se contredire elle-meme.
                Banc.Verifie("la reference de " + t.Code + " est celle de son libelle",
                             ContrebasEgoutRules.Reference(t.Libelle), t.Reference);
            }

            // T3 n'est pas du lot : son onglet est un brouillon, et l'index ne le porte
            // pas pour ce constat. Quatrieme fois que ce brouillon se signale.
            Banc.Verifie("T3 n'est pas au releve",
                         ContrebasEgoutRules.Territoire("T3") == null, true);
            Banc.Verifie("T1 y est",
                         ContrebasEgoutRules.Territoire("T1") != null, true);
            Banc.Verifie("la casse du code est ignoree",
                         ContrebasEgoutRules.Territoire("vgp") != null, true);
            Banc.Verifie("un code inconnu rend null",
                         ContrebasEgoutRules.Territoire("T99") == null, true);

            Banc.Verifie("la cle canonique", ContrebasEgoutRules.CleCanonique, "Q039");
            Banc.Verifie("la cle du relevage appariee",
                         ContrebasEgoutRules.CleDuRelevage, "Q022");
        }

        private static void LesQuatreLibelles()
        {
            Banc.Groupe("Contrebas : quatre libelles, trois references");

            Banc.Verifie("quatre libelles distincts",
                         ContrebasEgoutRules.LesQuatreLibelles.Count, 4);

            Banc.Verifie("« de l'egout » -> l'egout",
                         ContrebasEgoutRules.Reference("EU en contrebas de l'egout ?"),
                         ReferenceDuContrebas.Egout);
            Banc.Verifie("« en contre bas », en deux mots, aussi",
                         ContrebasEgoutRules.Reference("EU en contre bas de l'egout ?"),
                         ReferenceDuContrebas.Egout);
            Banc.Verifie("« de la voirie » -> la voirie",
                         ContrebasEgoutRules.Reference("EU en contrebas de la voirie ?"),
                         ReferenceDuContrebas.Voirie);
            Banc.Verifie("« du collecteur » -> le collecteur",
                         ContrebasEgoutRules.Reference("EU en contrebas du collecteur ?"),
                         ReferenceDuContrebas.Collecteur);
            // L'accent et la casse sont dépouillés par la table de BoiteBranchementRules.
            Banc.Verifie("l'accent et la casse n'y changent rien",
                         ContrebasEgoutRules.Reference("EU EN CONTREBAS DE L'EGOUT ?"),
                         ReferenceDuContrebas.Egout);
            Banc.Verifie("un libelle vide ne nomme rien",
                         ContrebasEgoutRules.Reference(""),
                         ReferenceDuContrebas.Indeterminee);
            Banc.Verifie("null non plus",
                         ContrebasEgoutRules.Reference(null),
                         ReferenceDuContrebas.Indeterminee);
            Banc.Verifie("une phrase sans aucun des trois mots",
                         ContrebasEgoutRules.Reference("EU non raccordees ?"),
                         ReferenceDuContrebas.Indeterminee);

            // La repartition : neuf, deux, deux -- et leur somme fait les treize.
            Banc.Verifie("neuf territoires disent « egout »",
                         ContrebasEgoutRules.TerritoiresDe(
                             ReferenceDuContrebas.Egout).Length, 9);
            Banc.Verifie("deux disent « voirie »",
                         ContrebasEgoutRules.TerritoiresDe(
                             ReferenceDuContrebas.Voirie).Length, 2);
            Banc.Verifie("deux disent « collecteur »",
                         ContrebasEgoutRules.TerritoiresDe(
                             ReferenceDuContrebas.Collecteur).Length, 2);
            Banc.Verifie("et la somme fait les treize",
                         ContrebasEgoutRules.TerritoiresDe(
                             ReferenceDuContrebas.Egout).Length
                         + ContrebasEgoutRules.TerritoiresDe(
                             ReferenceDuContrebas.Voirie).Length
                         + ContrebasEgoutRules.TerritoiresDe(
                             ReferenceDuContrebas.Collecteur).Length,
                         ContrebasEgoutRules.NbTerritoiresAuTotal);
            Banc.Verifie("aucun territoire n'est indetermine",
                         ContrebasEgoutRules.TerritoiresDe(
                             ReferenceDuContrebas.Indeterminee).Length, 0);
            Banc.Verifie("les deux de la voirie sont T8 et T9",
                         string.Join(",", ContrebasEgoutRules.TerritoiresDe(
                             ReferenceDuContrebas.Voirie)), "T8,T9");
            Banc.Verifie("les deux du collecteur sont CPS et VGP",
                         string.Join(",", ContrebasEgoutRules.TerritoiresDe(
                             ReferenceDuContrebas.Collecteur)), "CPS,VGP");

            // L'equivalence egout / collecteur est une LECTURE, assumee comme telle.
            Banc.Verifie("l'egout et le collecteur sont la meme mesure",
                         ContrebasEgoutRules.MemeMesure(ReferenceDuContrebas.Egout,
                                                        ReferenceDuContrebas.Collecteur),
                         true);
            Banc.Verifie("la voirie, non",
                         ContrebasEgoutRules.MemeMesure(ReferenceDuContrebas.Egout,
                                                        ReferenceDuContrebas.Voirie),
                         false);
            Banc.Verifie("l'indetermine n'est la mesure de personne",
                         ContrebasEgoutRules.MemeMesure(
                             ReferenceDuContrebas.Indeterminee,
                             ReferenceDuContrebas.Indeterminee),
                         false);
            Banc.Verifie("l'egout est une conduite publique",
                         ContrebasEgoutRules.EstConduitePublique(
                             ReferenceDuContrebas.Egout), true);
            Banc.Verifie("le collecteur aussi",
                         ContrebasEgoutRules.EstConduitePublique(
                             ReferenceDuContrebas.Collecteur), true);
            Banc.Verifie("la voirie n'en est pas une",
                         ContrebasEgoutRules.EstConduitePublique(
                             ReferenceDuContrebas.Voirie), false);
        }

        private static void SixIntitules()
        {
            Banc.Groupe("Contrebas : six intitules pour une question");

            string[] six = ContrebasEgoutRules.SixIntitulesPourUneQuestion();
            // Le compte est CALCULE depuis la table, pas ecrit en dur : si un titre
            // changeait au releve, c'est ce temoin qui tomberait.
            Banc.Verifie("six intitules distincts", six.Length, 6);
            Banc.Verifie("l'obligation de raccordement en est",
                         Array.IndexOf(six, "OBLIGATION DE RACCORDEMENT") >= 0, true);
            Banc.Verifie("le raccordement non gravitaire aussi",
                         Array.IndexOf(six, "RACCORDEMENT NON GRAVITAIRE") >= 0, true);
            Banc.Verifie("et la station de refoulement de VGP",
                         Array.IndexOf(six, "STATION DE REFOULEMENT") >= 0, true);

            // Cinq territoires sous « OBLIGATION DE RACCORDEMENT » : c'est le groupe le
            // plus nombreux, et il ne fait pourtant pas la majorite des treize.
            int obl = 0;
            foreach (TerritoireContrebas t in ContrebasEgoutRules.Territoires)
            {
                if (t.Titre == "OBLIGATION DE RACCORDEMENT") obl++;
            }
            Banc.Verifie("cinq sous l'obligation de raccordement", obl, 5);
            Banc.Verifie("ce qui ne fait pas la majorite des treize",
                         obl * 2 > ContrebasEgoutRules.NbTerritoiresAuTotal, false);

            // T2 est le seul de tout l'index a citer deux articles pour une question.
            TerritoireContrebas t2 = ContrebasEgoutRules.Territoire("T2");
            Banc.Verifie("T2 cite deux articles",
                         t2.Article, ContrebasEgoutRules.T2CiteDeuxArticles);
            Banc.Verifie("et il est seul a le faire", CombienCitentDeuxArticles(), 1);
            Banc.Verifie("T2 est aussi le seul dont l'article porte le nom de la question",
                         t2.Titre, "EU EN CONTREBAS DE L'EGOUT");
        }

        private static int CombienCitentDeuxArticles()
        {
            int n = 0;
            foreach (TerritoireContrebas t in ContrebasEgoutRules.Territoires)
            {
                if (t.Article.Contains("/")) n++;
            }
            return n;
        }

        private static void LaMesure()
        {
            Banc.Groupe("Contrebas : la mesure, et le sens de la soustraction");

            // Une PROFONDEUR plus grande est un fil d'eau plus BAS : la denivelee est
            // positive quand l'EU est en contrebas.
            Banc.Verifie("EU a 2.50 contre egout a 1.80 -> +0.70",
                         ContrebasEgoutRules.Denivelee(2.50, 1.80), 0.70);
            Banc.Verifie("et le verdict est le contrebas",
                         ContrebasEgoutRules.Juger(2.50, 1.80),
                         VerdictContrebas.EnContrebas);
            Banc.Verifie("EU a 1.20 contre egout a 2.00 -> au-dessus",
                         ContrebasEgoutRules.Juger(1.20, 2.00),
                         VerdictContrebas.AuDessus);
            Banc.Verifie("deux profondeurs egales -> au meme niveau",
                         ContrebasEgoutRules.Juger(1.90, 1.90),
                         VerdictContrebas.AuMemeNiveau);

            // La resolution de lecture : deux decimales au plan.
            Banc.Verifie("la resolution de lecture",
                         ContrebasEgoutRules.ResolutionLectureM, 0.01);
            Banc.Verifie("un demi-centimetre ne se distingue pas",
                         ContrebasEgoutRules.Juger(1.905, 1.900),
                         VerdictContrebas.AuMemeNiveau);
            Banc.Verifie("deux centimetres, si",
                         ContrebasEgoutRules.Juger(1.92, 1.90),
                         VerdictContrebas.EnContrebas);
            Banc.Verifie("et dans l'autre sens aussi",
                         ContrebasEgoutRules.Juger(1.90, 1.92),
                         VerdictContrebas.AuDessus);

            // NaN se propage et se dit : une profondeur absente n'est pas un contrebas.
            Banc.Verifie("profondeur EU absente -> non controlable",
                         ContrebasEgoutRules.Juger(double.NaN, 1.80),
                         VerdictContrebas.NonControlable);
            Banc.Verifie("profondeur de reference absente -> non controlable",
                         ContrebasEgoutRules.Juger(2.50, double.NaN),
                         VerdictContrebas.NonControlable);
            Banc.Verifie("les deux absentes -> non controlable",
                         ContrebasEgoutRules.Juger(double.NaN, double.NaN),
                         VerdictContrebas.NonControlable);
            Banc.Verifie("une denivelee absente reste NaN",
                         double.IsNaN(ContrebasEgoutRules.Denivelee(
                             double.NaN, 1.0)), true);
            Banc.Verifie("l'infini est traite comme absent",
                         ContrebasEgoutRules.Juger(
                             double.PositiveInfinity, 1.80),
                         VerdictContrebas.NonControlable);

            foreach (VerdictContrebas v in Enum.GetValues(typeof(VerdictContrebas)))
            {
                Banc.Verifie("le verdict " + v + " a un nom",
                             ContrebasEgoutRules.NomVerdict(v) != null, true);
            }
        }

        private static void LaVoirie()
        {
            Banc.Groupe("Contrebas : la question de T8 et T9 se lit a l'etage");

            Banc.Verifie("un sous-sol est sous la voirie",
                         ContrebasEgoutRules.JugerParLEtage("SS"),
                         VerdictVoirie.SousLaVoirie);
            Banc.Verifie("SSOL aussi",
                         ContrebasEgoutRules.JugerParLEtage("SSOL"),
                         VerdictVoirie.SousLaVoirie);
            Banc.Verifie("« sous-sol » ecrit en clair aussi",
                         ContrebasEgoutRules.JugerParLEtage("sous-sol"),
                         VerdictVoirie.SousLaVoirie);
            Banc.Verifie("R-2 aussi",
                         ContrebasEgoutRules.JugerParLEtage("R-2"),
                         VerdictVoirie.SousLaVoirie);
            Banc.Verifie("le RDC ne l'est pas",
                         ContrebasEgoutRules.JugerParLEtage("RDC"),
                         VerdictVoirie.AuDessusDeLaVoirie);
            Banc.Verifie("R+1 non plus",
                         ContrebasEgoutRules.JugerParLEtage("R+1"),
                         VerdictVoirie.AuDessusDeLaVoirie);
            Banc.Verifie("un nom non reconnu ne dit rien",
                         ContrebasEgoutRules.JugerParLEtage("Combles"),
                         VerdictVoirie.NonControlable);
            Banc.Verifie("un nom vide non plus",
                         ContrebasEgoutRules.JugerParLEtage(""),
                         VerdictVoirie.NonControlable);
            Banc.Verifie("null non plus",
                         ContrebasEgoutRules.JugerParLEtage(null),
                         VerdictVoirie.NonControlable);

            foreach (VerdictVoirie v in Enum.GetValues(typeof(VerdictVoirie)))
            {
                Banc.Verifie("le verdict de voirie " + v + " a un nom",
                             ContrebasEgoutRules.NomVerdictVoirie(v) != null, true);
            }
        }

        private static void LesDelegations()
        {
            Banc.Groupe("Contrebas : les deux reconnaissances sont deleguees");

            // L'egout : la voie deleguee doit rendre exactement ce que rend celle de
            // RECTiligne, sur tous ses cas -- y compris le « Egout » accentue MAJUSCULE
            // que RECTiligne avait du corriger.
            // Le E ACCENTUE MAJUSCULE du troisieme cas est VOULU : c'est l'entree qui
            // avait fait tomber EstEgout, et c'est une DONNEE D'ENTREE, jamais un texte
            // produit -- ne pas la « corriger ».
            string[] cas = { "Egout", "EGOUT", "Égout", "egout aval", "Amont",
                             "R1", "", null };
            foreach (string c in cas)
            {
                Banc.Verifie("l'egout de « " + (c ?? "null") + " » est le meme",
                             ContrebasEgoutRules.EstLaConduitePublique(c, null),
                             BranchementRectiligneRules.EstEgout(c, null));
            }
            Banc.Verifie("et « Egout » en est bien un",
                         ContrebasEgoutRules.EstLaConduitePublique("Egout", null), true);
            Banc.Verifie("« R1 » n'en est pas un",
                         ContrebasEgoutRules.EstLaConduitePublique("R1", null), false);
            Banc.Verifie("le nom de bloc est lu aussi",
                         ContrebasEgoutRules.EstLaConduitePublique("X1", "Egout"), true);

            // L'etage : tout nom qu'EtageRules reconnait a un niveau negatif est sous la
            // voirie, et aucun autre. Le banc le prouve en passant par les DEUX voies.
            string[] noms = { "SS", "SSOL", "sous-sol", "SS-2", "R-1", "R-3", "RDC",
                              "R+1", "R+5", "Combles", "", "Garage" };
            foreach (string n in noms)
            {
                bool reconnu;
                int niveau = EtageRules.NiveauDepuisNom(n, out reconnu);
                VerdictVoirie attendu = !reconnu
                    ? VerdictVoirie.NonControlable
                    : (niveau < 0 ? VerdictVoirie.SousLaVoirie
                                  : VerdictVoirie.AuDessusDeLaVoirie);
                Banc.Verifie("l'etage « " + n + " » suit EtageRules",
                             ContrebasEgoutRules.JugerParLEtage(n), attendu);
            }
        }

        private static void Textes()
        {
            Banc.Groupe("Contrebas : ce que les textes disent");

            string m = ContrebasEgoutRules.LaMesureEstUneDifferenceDeProfondeur();
            Banc.Verifie("la reserve dit profondeurs, pas altitudes",
                         m.Contains("DIFFERENCE DE PROFONDEURS, PAS D'ALTITUDES"), true);
            Banc.Verifie("elle dit qu'il n'y a aucun modele de terrain",
                         m.Contains("AUCUN modele de terrain"), true);
            Banc.Verifie("elle nomme la seule altitude absolue du dessin",
                         m.Contains("AltitudeNGF"), true);
            Banc.Verifie("et elle nomme l'ecart sans le combler",
                         m.Contains("nomme, pas comble"), true);

            string v = ContrebasEgoutRules.PourquoiLaVoirieEstAutreChose();
            Banc.Verifie("la voirie : le controle serait vide",
                         v.Contains("controle vide"), true);
            Banc.Verifie("elle cite les deux articles de T8 et T9",
                         v.Contains("ARTICLE 40.4") && v.Contains("ARTICLE 44.4"), true);
            Banc.Verifie("et le constat voisin qui l'ecrit en clair",
                         v.Contains("anti_refoulement_contrebas"), true);

            string b = ContrebasEgoutRules.AucunPrixAuBordereau();
            Banc.Verifie("le bordereau n'a pas le poste du relevage",
                         b.Contains("N'EN A PAS LE POSTE"), true);
            Banc.Verifie("un clapet n'est pas un relevage",
                         b.Contains("n'est PAS un relevage"), true);
            Banc.Verifie("et les deux cles appariees sont citees",
                         b.Contains("Q022") && b.Contains("Q039"), true);

            string c = ContrebasEgoutRules.LeCorpusNeChiffreRien();
            Banc.Verifie("aucun seuil au corpus",
                         c.Contains("AUCUN SEUIL"), true);
            Banc.Verifie("et la resolution n'en est pas un",
                         c.Contains("n'est pas un seuil reglementaire"), true);

            string q = ContrebasEgoutRules.UneQuestionSixIntitules();
            Banc.Verifie("le texte annonce bien six intitules",
                         q.Contains("6 INTITULES"), true);
            Banc.Verifie("et les deux articles de T2",
                         q.Contains("ARTICLE 8 / ARTICLE 38"), true);

            foreach (TerritoireContrebas t in ContrebasEgoutRules.Territoires)
            {
                string d = ContrebasEgoutRules.Description(t);
                Banc.Verifie("la description de " + t.Code + " nomme son article",
                             d.Contains(t.Article), true);
            }
            Banc.Verifie("la description de T8 signale l'autre mesure",
                         ContrebasEgoutRules.Description(
                             ContrebasEgoutRules.Territoire("T8"))
                         .Contains("n'est pas la meme mesure"), true);
            Banc.Verifie("celle de T1, non",
                         ContrebasEgoutRules.Description(
                             ContrebasEgoutRules.Territoire("T1"))
                         .Contains("n'est pas la meme mesure"), false);
            Banc.Verifie("une description sans territoire rend null",
                         ContrebasEgoutRules.Description(null) == null, true);

            // Le bilan ne plante sur rien.
            Banc.Verifie("un bilan nul se dit",
                         ContrebasEgoutRules.Bilan(null), "aucun bilan");
            Banc.Verifie("un bilan vide se dit aussi",
                         ContrebasEgoutRules.Bilan(new BilanContrebas()) != null, true);
            BilanContrebas plein = new BilanContrebas
            {
                RepereEu = "R1", RepereReference = "Egout",
                ProfondeurEu = 2.50, ProfondeurReference = 1.80,
                Verdict = VerdictContrebas.EnContrebas,
                Territoire = ContrebasEgoutRules.Territoire("T2")
            };
            Banc.Verifie("un bilan plein porte la denivelee",
                         ContrebasEgoutRules.Bilan(plein).Contains("0.70 m"), true);
            Banc.Verifie("et le territoire",
                         ContrebasEgoutRules.Bilan(plein).Contains("T2"), true);
            Banc.Verifie("le passage ne dessine rien",
                         ContrebasEgoutRules.PourquoiAucunDessin()
                             .Contains("NE DESSINE RIEN"), true);
        }

        private static void Plafond()
        {
            Banc.Groupe("Contrebas : le plafond U+00FF");

            List<string> textes = new List<string>
            {
                ContrebasEgoutRules.LaMesureEstUneDifferenceDeProfondeur(),
                ContrebasEgoutRules.PourquoiLaVoirieEstAutreChose(),
                ContrebasEgoutRules.AucunPrixAuBordereau(),
                ContrebasEgoutRules.LeCorpusNeChiffreRien(),
                ContrebasEgoutRules.UneQuestionSixIntitules(),
                ContrebasEgoutRules.PourquoiAucunDessin(),
                ContrebasEgoutRules.Bilan(null),
                ContrebasEgoutRules.Bilan(new BilanContrebas()),
            };
            foreach (TerritoireContrebas t in ContrebasEgoutRules.Territoires)
            {
                textes.Add(ContrebasEgoutRules.Description(t));
                textes.Add(t.Libelle);
                textes.Add(t.Article);
                textes.Add(t.Titre);
                textes.Add(t.Chapitre);
            }
            foreach (ReferenceDuContrebas r in Enum.GetValues(typeof(ReferenceDuContrebas)))
                textes.Add(ContrebasEgoutRules.NomReference(r));
            foreach (VerdictContrebas v in Enum.GetValues(typeof(VerdictContrebas)))
                textes.Add(ContrebasEgoutRules.NomVerdict(v));
            foreach (VerdictVoirie v in Enum.GetValues(typeof(VerdictVoirie)))
                textes.Add(ContrebasEgoutRules.NomVerdictVoirie(v));
            foreach (string s in ContrebasEgoutRules.LesQuatreLibelles) textes.Add(s);
            foreach (string s in ContrebasEgoutRules.LesPostesVoisins) textes.Add(s);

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
