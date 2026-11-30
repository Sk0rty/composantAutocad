using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;
using AutoCADExtensions.Modules.Batiment;

namespace ArodTests
{
    /// <summary>
    /// Le banc de la PROTECTION CONTRE LE REFLUX.
    ///
    /// Il tient quatre choses : que les treize territoires posent CINQ questions dont
    /// aucun ne pose toutes sauf VGP, que T1 ne pose pas la question de son propre titre,
    /// que la cinquieme question est celle d'un constat VIDE dans l'index, et que les
    /// trois lectures employees sont DELEGUEES a des regles deja ecrites.
    /// </summary>
    internal static class TestsAntiRefoulement
    {
        internal static void Tout()
        {
            LeReleve();
            LesCinqFamilles();
            T1EtSonTitre();
            LeConstatVide();
            LaConvergence();
            CeQueLePlanRepond();
            LesDelegations();
            Textes();
            Plafond();
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void LeReleve()
        {
            Banc.Groupe("Reflux : les treize territoires");

            Banc.Verifie("treize annonces", AntiRefoulementRules.NbTerritoiresAuTotal, 13);
            Banc.Verifie("treize releves", AntiRefoulementRules.Territoires.Count, 13);

            List<string> codes = new List<string>();
            foreach (TerritoireReflux t in AntiRefoulementRules.Territoires)
            {
                Banc.Verifie(t.Code + " a un article",
                             t.Article != null && t.Article.Length > 0, true);
                Banc.Verifie(t.Code + " a un titre",
                             t.Titre != null && t.Titre.Length > 0, true);
                Banc.Verifie(t.Code + " pose au moins trois questions",
                             t.Questions.Count >= 3, true);
                Banc.Verifie(t.Code + " n'est pas en double", codes.Contains(t.Code), false);
                codes.Add(t.Code);
                // Aucun territoire ne pose deux fois la meme famille.
                List<QuestionDuReflux> vues = new List<QuestionDuReflux>();
                foreach (QuestionDuReflux q in t.Questions)
                {
                    Banc.Verifie(t.Code + " ne repete pas " + q, vues.Contains(q), false);
                    vues.Add(q);
                }
            }

            Banc.Verifie("T3 n'y est pas (brouillon)",
                         AntiRefoulementRules.Territoire("T3") == null, true);
            Banc.Verifie("la casse du code est ignoree",
                         AntiRefoulementRules.Territoire("cps") != null, true);
            Banc.Verifie("un code inconnu rend null",
                         AntiRefoulementRules.Territoire("T99") == null, true);
        }

        private static void LesCinqFamilles()
        {
            Banc.Groupe("Reflux : cinq familles, et un seul territoire les pose toutes");

            Banc.Verifie("cinq familles", AntiRefoulementRules.LesCinq().Length, 5);

            // Le compte par famille, CALCULE depuis la table.
            Banc.Verifie("douze posent le dispositif",
                         AntiRefoulementRules.CombienPosent(
                             QuestionDuReflux.Dispositif), 12);
            Banc.Verifie("douze posent le relevage",
                         AntiRefoulementRules.CombienPosent(
                             QuestionDuReflux.Relevage), 12);
            Banc.Verifie("douze posent le siphon en sous-sol",
                         AntiRefoulementRules.CombienPosent(
                             QuestionDuReflux.SiphonEnSousSol), 12);
            Banc.Verifie("douze posent le joint non etanche",
                         AntiRefoulementRules.CombienPosent(
                             QuestionDuReflux.JointNonEtanche), 12);
            Banc.Verifie("deux posent l'etancheite interieure",
                         AntiRefoulementRules.CombienPosent(
                             QuestionDuReflux.EtancheiteInterieure), 2);
            Banc.Verifie("et aucune famille n'est posee par les treize",
                         AntiRefoulementRules.CombienPosent(
                             QuestionDuReflux.Dispositif)
                         == AntiRefoulementRules.NbTerritoiresAuTotal, false);

            // VGP est le SEUL a poser les cinq.
            Banc.Verifie("un seul territoire pose les cinq",
                         AntiRefoulementRules.QuiPoseLesCinq().Length, 1);
            Banc.Verifie("et c'est VGP",
                         string.Join(",", AntiRefoulementRules.QuiPoseLesCinq()), "VGP");

            // CPS est le seul sans le siphon NI le joint : il les remplace par la
            // question generale de l'etancheite interieure.
            TerritoireReflux cps = AntiRefoulementRules.Territoire("CPS");
            Banc.Verifie("CPS ne pose pas le siphon en sous-sol",
                         cps.Questions.Contains(QuestionDuReflux.SiphonEnSousSol), false);
            Banc.Verifie("ni le joint non etanche",
                         cps.Questions.Contains(QuestionDuReflux.JointNonEtanche), false);
            Banc.Verifie("mais il pose l'etancheite interieure",
                         cps.Questions.Contains(
                             QuestionDuReflux.EtancheiteInterieure), true);

            // T10 est le seul sans le relevage.
            Banc.Verifie("T10 ne pose pas le relevage",
                         AntiRefoulementRules.Territoire("T10").Questions
                             .Contains(QuestionDuReflux.Relevage), false);
            Banc.Verifie("et il est seul dans ce cas",
                         AntiRefoulementRules.NbTerritoiresAuTotal
                         - AntiRefoulementRules.CombienPosent(
                             QuestionDuReflux.Relevage), 1);

            foreach (QuestionDuReflux q in Enum.GetValues(typeof(QuestionDuReflux)))
            {
                Banc.Verifie("la famille " + q + " a un nom",
                             AntiRefoulementRules.NomQuestion(q) != null, true);
            }
        }

        private static void T1EtSonTitre()
        {
            Banc.Groupe("Reflux : T1 ne pose pas la question de son titre");

            TerritoireReflux t1 = AntiRefoulementRules.Territoire("T1");
            Banc.Verifie("l'article de T1", t1.Article, "ARTICLE 33");
            Banc.Verifie("son titre nomme le niveau inferieur au reseau",
                         t1.Titre.Contains("NIVEAU INFERIEUR A CELUI DU RESEAU"), true);
            Banc.Verifie("et il ne pose PAS la question du dispositif",
                         t1.Questions.Contains(QuestionDuReflux.Dispositif), false);
            // Et il est le seul.
            int sans = 0;
            foreach (TerritoireReflux t in AntiRefoulementRules.Territoires)
            {
                if (!t.Questions.Contains(QuestionDuReflux.Dispositif)) sans++;
            }
            Banc.Verifie("seul des treize dans ce cas", sans, 1);
            Banc.Verifie("les douze autres la posent",
                         AntiRefoulementRules.QuiPose(
                             QuestionDuReflux.Dispositif).Length, 12);
            Banc.Verifie("et T1 n'est pas de ceux-la",
                         Array.IndexOf(AntiRefoulementRules.QuiPose(
                             QuestionDuReflux.Dispositif), "T1"), -1);

            // T1 pose bien les trois autres : ce n'est pas un territoire vide.
            Banc.Verifie("T1 pose le relevage",
                         t1.Questions.Contains(QuestionDuReflux.Relevage), true);
            Banc.Verifie("T1 pose le siphon en sous-sol",
                         t1.Questions.Contains(QuestionDuReflux.SiphonEnSousSol), true);
            Banc.Verifie("T1 pose le joint non etanche",
                         t1.Questions.Contains(QuestionDuReflux.JointNonEtanche), true);
            Banc.Verifie("soit trois des cinq", t1.Questions.Count, 3);
        }

        private static void LeConstatVide()
        {
            Banc.Groupe("Reflux : la cinquieme question est celle d'un constat vide");

            string[] qui = AntiRefoulementRules.QuiPose(
                QuestionDuReflux.EtancheiteInterieure);
            Banc.Verifie("deux territoires la posent", qui.Length, 2);
            Banc.Verifie("et ce sont CPS et VGP", string.Join(",", qui), "CPS,VGP");
            string v = AntiRefoulementRules.LeConstatVingtSeptEstVide();
            Banc.Verifie("le texte dit que le constat est vide",
                         v.Contains("ZERO territoire"), true);
            Banc.Verifie("il nomme le constat en cause",
                         v.Contains("etancheite_canalisations_interieures"), true);
            Banc.Verifie("et celui ou la question est rangee",
                         v.Contains("anti_refoulement_contrebas"), true);
            Banc.Verifie("il dit mal classe, pas absent",
                         v.Contains("mal classe"), true);
        }

        private static void LaConvergence()
        {
            Banc.Groupe("Reflux : onze titres convergent, l'inverse du contrebas");

            Banc.Verifie("onze titres portent le mot REFLUX",
                         AntiRefoulementRules.CombienDeTitresConvergent(), 11);
            Banc.Verifie("le mot de la convergence",
                         AntiRefoulementRules.MotDesOnzeTitres, "REFLUX");
            // Les deux exceptions, nommees.
            Banc.Verifie("T1 ne porte pas le mot",
                         AntiRefoulementRules.Territoire("T1").Titre
                             .Contains("REFLUX"), false);
            Banc.Verifie("T5 non plus",
                         AntiRefoulementRules.Territoire("T5").Titre
                             .Contains("REFLUX"), false);
            Banc.Verifie("et T5 est un generique",
                         AntiRefoulementRules.Territoire("T5").Titre,
                         "CARACTERISTIQUES TECHNIQUES");
            Banc.Verifie("onze plus deux font les treize",
                         AntiRefoulementRules.CombienDeTitresConvergent() + 2,
                         AntiRefoulementRules.NbTerritoiresAuTotal);

            // Le contraste avec CONtrebas, mesure sur les deux tables.
            Banc.Verifie("le contrebas avait six intitules",
                         ContrebasEgoutRules.SixIntitulesPourUneQuestion().Length, 6);
            Banc.Verifie("celui-ci en a moins",
                         CombienDIntitulesDistincts()
                         < ContrebasEgoutRules.SixIntitulesPourUneQuestion().Length,
                         true);
        }

        private static int CombienDIntitulesDistincts()
        {
            List<string> vus = new List<string>();
            foreach (TerritoireReflux t in AntiRefoulementRules.Territoires)
            {
                if (!vus.Contains(t.Titre)) vus.Add(t.Titre);
            }
            return vus.Count;
        }

        private static void CeQueLePlanRepond()
        {
            Banc.Groupe("Reflux : ce que le plan peut repondre, famille par famille");

            TerritoireReflux vgp = AntiRefoulementRules.Territoire("VGP");
            BilanReflux riche = new BilanReflux
            {
                NiveauxDeclares = 3, NiveauxSousLaVoirie = 1,
                OuvragesDeSol = 2, AnnotationsDeFuite = 1,
                DispositifsDeRefoulement = 1, Territoire = vgp
            };

            // CORRIGE AVEC L'ENTREE DES SYMBOLES A LA CHARTE. Ces deux familles
            // rendaient toutes deux AucunSymboleAuGabarit, et c'etait exact : ni le
            // relevage ni l'etancheite n'avaient d'objet dessinable. COTATION SYMbole a
            // pose le poste de relevage et le clapet -- il n'en reste qu'UNE.
            Banc.Verifie("l'etancheite n'a toujours aucun symbole, bilan riche",
                         AntiRefoulementRules.Repondre(
                             vgp, QuestionDuReflux.EtancheiteInterieure, riche),
                         ReponseDuPlan.AucunSymboleAuGabarit);
            Banc.Verifie("ni avec un bilan nul",
                         AntiRefoulementRules.Repondre(
                             vgp, QuestionDuReflux.EtancheiteInterieure, null),
                         ReponseDuPlan.AucunSymboleAuGabarit);

            // Le DISPOSITIF suit le relevage : un clapet pose repond, meme sans etage
            // declare. Le commentaire du code disait encore « aucun symbole de clapet
            // au gabarit » -- l'audit l'a attrape.
            BilanReflux clapetSeul = new BilanReflux
            {
                NiveauxDeclares = 0, DispositifsDeRefoulement = 1, Territoire = vgp
            };
            Banc.Verifie("un clapet pose repond au dispositif, sans etage declare",
                         AntiRefoulementRules.Repondre(
                             vgp, QuestionDuReflux.Dispositif, clapetSeul),
                         ReponseDuPlan.LePlanRepond);
            BilanReflux rien = new BilanReflux
            {
                NiveauxDeclares = 0, DispositifsDeRefoulement = 0, Territoire = vgp
            };
            Banc.Verifie("sans clapet ni etage, la donnee manque",
                         AntiRefoulementRules.Repondre(
                             vgp, QuestionDuReflux.Dispositif, rien),
                         ReponseDuPlan.DonneeAbsenteDuDessin);
            Banc.Verifie("l'etage seul suffit encore : c'est le declencheur",
                         AntiRefoulementRules.Repondre(
                             vgp, QuestionDuReflux.Dispositif,
                             new BilanReflux { NiveauxDeclares = 2,
                                               Territoire = vgp }),
                         ReponseDuPlan.LePlanRepond);
            Banc.Verifie("et elle est la SEULE dans ce cas",
                         CombienSansSymbole(vgp, riche), 1);
            // Le relevage, lui, se lit maintenant -- des qu'un dispositif est dessine.
            Banc.Verifie("le relevage se lit si un dispositif est au plan",
                         AntiRefoulementRules.Repondre(
                             vgp, QuestionDuReflux.Relevage, riche),
                         ReponseDuPlan.LePlanRepond);
            Banc.Verifie("et la donnee manque s'il n'y en a aucun",
                         AntiRefoulementRules.Repondre(
                             vgp, QuestionDuReflux.Relevage, new BilanReflux()),
                         ReponseDuPlan.DonneeAbsenteDuDessin);
            Banc.Verifie("sans bilan du tout, la donnee manque aussi",
                         AntiRefoulementRules.Repondre(
                             vgp, QuestionDuReflux.Relevage, null),
                         ReponseDuPlan.DonneeAbsenteDuDessin);
            // Les deux dispositifs sont bien ceux de la charte etendue.
            Banc.Verifie("le poste de relevage ouvre ce constat",
                         SymbolesConstatsRules.Spec(
                             ObjetDeConstat.PosteDeRelevage).Constat,
                         "anti_refoulement_contrebas");
            Banc.Verifie("le clapet aussi",
                         SymbolesConstatsRules.Spec(
                             ObjetDeConstat.ClapetAntiRefoulement).Constat,
                         "anti_refoulement_contrebas");

            // Les trois qui se lisent, quand la donnee est la.
            Banc.Verifie("le dispositif : le plan repond si des niveaux sont declares",
                         AntiRefoulementRules.Repondre(
                             vgp, QuestionDuReflux.Dispositif, riche),
                         ReponseDuPlan.LePlanRepond);
            Banc.Verifie("sans niveau declare, la donnee manque",
                         AntiRefoulementRules.Repondre(
                             vgp, QuestionDuReflux.Dispositif, new BilanReflux()),
                         ReponseDuPlan.DonneeAbsenteDuDessin);
            Banc.Verifie("le siphon : le plan repond s'il y a des ouvrages de sol",
                         AntiRefoulementRules.Repondre(
                             vgp, QuestionDuReflux.SiphonEnSousSol, riche),
                         ReponseDuPlan.LePlanRepond);
            Banc.Verifie("sans ouvrage de sol, la donnee manque",
                         AntiRefoulementRules.Repondre(
                             vgp, QuestionDuReflux.SiphonEnSousSol, new BilanReflux()),
                         ReponseDuPlan.DonneeAbsenteDuDessin);
            Banc.Verifie("le joint : le plan repond, meme a zero annotation",
                         AntiRefoulementRules.Repondre(
                             vgp, QuestionDuReflux.JointNonEtanche, new BilanReflux()),
                         ReponseDuPlan.LePlanRepond);

            // Une question non posee par le territoire ne recoit aucune reponse, meme
            // quand le plan POURRAIT repondre : la question du territoire prime.
            Banc.Verifie("CPS ne pose pas le siphon : non posee",
                         AntiRefoulementRules.Repondre(
                             AntiRefoulementRules.Territoire("CPS"),
                             QuestionDuReflux.SiphonEnSousSol, riche),
                         ReponseDuPlan.NonPosee);
            Banc.Verifie("T1 ne pose pas le dispositif : non posee",
                         AntiRefoulementRules.Repondre(
                             AntiRefoulementRules.Territoire("T1"),
                             QuestionDuReflux.Dispositif, riche),
                         ReponseDuPlan.NonPosee);
            // Sans territoire declare, le releve se fait quand meme.
            Banc.Verifie("sans territoire, le dispositif se lit tout de meme",
                         AntiRefoulementRules.Repondre(
                             null, QuestionDuReflux.Dispositif, riche),
                         ReponseDuPlan.LePlanRepond);

            foreach (ReponseDuPlan r in Enum.GetValues(typeof(ReponseDuPlan)))
            {
                Banc.Verifie("la reponse " + r + " a un nom",
                             AntiRefoulementRules.NomReponse(r) != null, true);
            }
        }

        private static int CombienSansSymbole(TerritoireReflux t, BilanReflux b)
        {
            int n = 0;
            foreach (QuestionDuReflux q in AntiRefoulementRules.LesCinq())
            {
                if (AntiRefoulementRules.Repondre(t, q, b)
                    == ReponseDuPlan.AucunSymboleAuGabarit) n++;
            }
            return n;
        }

        private static void LesDelegations()
        {
            Banc.Groupe("Reflux : les trois lectures sont deleguees");

            // 1. L'etage : la voie de ce mode est celle de CONtrebas, qui est celle
            // d'EtageRules. Le banc passe par les TROIS.
            string[] noms = { "SS", "SSOL", "sous-sol", "R-1", "RDC", "R+2", "Combles",
                              "", null };
            foreach (string n in noms)
            {
                bool reconnu;
                int niveau = EtageRules.NiveauDepuisNom(n, out reconnu);
                VerdictVoirie attendu = !reconnu
                    ? VerdictVoirie.NonControlable
                    : (niveau < 0 ? VerdictVoirie.SousLaVoirie
                                  : VerdictVoirie.AuDessusDeLaVoirie);
                Banc.Verifie("l'etage « " + (n ?? "null") + " » suit la meme voie",
                             ContrebasEgoutRules.JugerParLEtage(n), attendu);
            }

            // 2. Les ouvrages de sol : la reconnaissance est celle de SOL.
            Banc.Verifie("le siphon de sol est reconnu par SOL",
                         SiphonSolRules.EstOuvrageDeSol(BlocsPiecesNoms.SiphonSol), true);
            Banc.Verifie("et la liste des douze territoires est celle de SOL",
                         SiphonSolRules.TerritoiresSousSol.Count,
                         AntiRefoulementRules.CombienPosent(
                             QuestionDuReflux.SiphonEnSousSol));
            // Les memes codes, dans le meme ordre : la table de ce mode ne contredit pas
            // celle de SOL.
            List<string> deSol = new List<string>();
            foreach (string s in SiphonSolRules.TerritoiresSousSol)
            {
                int i = s.IndexOf(" :", StringComparison.Ordinal);
                deSol.Add(i > 0 ? s.Substring(0, i) : s);
            }
            Banc.Verifie("et ce sont les memes codes",
                         string.Join(",", deSol.ToArray()),
                         string.Join(",", AntiRefoulementRules.QuiPose(
                             QuestionDuReflux.SiphonEnSousSol)));

            // 3. Les fuites : le mot-cle est celui de TeVisiteRules, employe par DEFauts.
            Banc.Verifie("le mot-cle de fuite est celui de TeVisiteRules",
                         TeVisiteRules.MotCleFuyard, "TeFuyard");
            Banc.Verifie("et DEFauts emploie le meme",
                         DefautsBranchementRules.MotCleLieAUnOuvrage(),
                         TeVisiteRules.MotCleFuyard);
            Banc.Verifie("le texte des delegations nomme le mot-cle des fuites",
                         AntiRefoulementRules.TroisReconnaissancesDeleguees()
                             .Contains("TeFuyard"), true);
            Banc.Verifie("et la charte etendue des dispositifs",
                         AntiRefoulementRules.TroisReconnaissancesDeleguees()
                             .Contains("SymbolesConstatsRules.Objet"), true);
        }

        private static void Textes()
        {
            Banc.Groupe("Reflux : ce que les textes disent");

            string t1 = AntiRefoulementRules.T1NePosePasLaQuestionDeSonTitre();
            Banc.Verifie("T1 : le titre EST le sujet",
                         t1.Contains("LA QUESTION DE SON PROPRE TITRE"), true);
            Banc.Verifie("et la deuxieme fois apres ETUde",
                         t1.Contains("COTATION ETUde"), true);
            Banc.Verifie("il dit que transposer depuis T1 ferait manquer la question",
                         t1.Contains("ferait manquer"), true);

            string c = AntiRefoulementRules.OnzeTitresConvergent();
            Banc.Verifie("la convergence est annoncee",
                         c.Contains("ONZE TITRES SUR 13"), true);
            Banc.Verifie("et le contraste avec CONtrebas",
                         c.Contains("COTATION CONtrebas"), true);

            string h = AntiRefoulementRules.UneFamilleHorsDuPlan();
            Banc.Verifie("une seule famille hors du plan",
                         h.Contains("UNE DES CINQ NE SE LIT TOUJOURS PAS"), true);
            Banc.Verifie("l'etancheite est un resultat, pas un objet",
                         h.Contains("RESULTAT"), true);
            Banc.Verifie("et un plan ne montre jamais l'etancheite",
                         h.Contains("jamais"), true);
            Banc.Verifie("elle se distingue du relevage, qui MANQUAIT",
                         h.Contains("le relevage MANQUAIT au gabarit"), true);

            string r = AntiRefoulementRules.LeRelevageEstEntreALaCharte();
            Banc.Verifie("la correction est dite en clair",
                         r.Contains("CE PASSAGE AVAIT DIT LE CONTRAIRE"), true);
            Banc.Verifie("et que c'etait exact a l'epoque",
                         r.Contains("c'etait exact"), true);
            Banc.Verifie("les deux blocs sont nommes",
                         r.Contains("Poste de relevage")
                         && r.Contains("Clapet anti-refoulement"), true);
            Banc.Verifie("ce n'est pas le reglement qui a change",
                         r.Contains("c'est la charte"), true);

            Banc.Verifie("un bilan nul se dit",
                         AntiRefoulementRules.Bilan(null), "aucun bilan");
            BilanReflux b = new BilanReflux
            {
                NiveauxDeclares = 3, NiveauxSousLaVoirie = 1, OuvragesDeSol = 2,
                AnnotationsDeFuite = 1,
                Territoire = AntiRefoulementRules.Territoire("T2")
            };
            Banc.Verifie("un bilan plein porte le territoire",
                         AntiRefoulementRules.Bilan(b).Contains("T2, ARTICLE 38"), true);
            Banc.Verifie("le passage ne dessine rien",
                         AntiRefoulementRules.PourquoiAucunDessin()
                             .Contains("NE DESSINE RIEN"), true);
        }

        private static void Plafond()
        {
            Banc.Groupe("Reflux : le plafond U+00FF");

            List<string> textes = new List<string>
            {
                AntiRefoulementRules.T1NePosePasLaQuestionDeSonTitre(),
                AntiRefoulementRules.LeConstatVingtSeptEstVide(),
                AntiRefoulementRules.OnzeTitresConvergent(),
                AntiRefoulementRules.UneFamilleHorsDuPlan(),
                AntiRefoulementRules.LeRelevageEstEntreALaCharte(),
                AntiRefoulementRules.TroisReconnaissancesDeleguees(),
                AntiRefoulementRules.PourquoiAucunDessin(),
                AntiRefoulementRules.Bilan(null),
                AntiRefoulementRules.Bilan(new BilanReflux()),
                AntiRefoulementRules.LibelleCommunDuDispositif,
                AntiRefoulementRules.MotDesOnzeTitres,
            };
            foreach (TerritoireReflux t in AntiRefoulementRules.Territoires)
            {
                textes.Add(t.Code); textes.Add(t.Article); textes.Add(t.Titre);
            }
            foreach (QuestionDuReflux q in Enum.GetValues(typeof(QuestionDuReflux)))
                textes.Add(AntiRefoulementRules.NomQuestion(q));
            foreach (ReponseDuPlan r in Enum.GetValues(typeof(ReponseDuPlan)))
                textes.Add(AntiRefoulementRules.NomReponse(r));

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
