using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// Le banc des DEUX DERNIERS CONSTATS de l'index.
    ///
    /// Il tient deux choses. Que `etude_sol_infiltration` a une moitie lisible depuis
    /// que la charte porte les trois dispositifs de gestion EP -- et que le BASSIN n'en
    /// fait pas partie, parce qu'il retient sans forcement infiltrer. Et que
    /// `entretien_reparation` n'a aucune moitie lisible, ce qui n'empeche pas ce mode
    /// d'apporter ce que EntretienRules avait annonce comme manquant : l'ARTICLE du
    /// territoire.
    /// </summary>
    internal static class TestsDeuxDerniers
    {
        internal static void Tout()
        {
            LEtudeDeSol();
            LesTroisSymboles();
            LEntretien();
            LesDeuxQuiNeMesurentRien();
            Plafond();
        }

        // ── etude_sol_infiltration ────────────────────────────────────────────────
        private static void LEtudeDeSol()
        {
            Banc.Groupe("Deux derniers : l'etude de sol, un seul territoire");

            Banc.Verifie("CPS seul la pose", EtudeSolRules.LeSeulTerritoire, "CPS");
            Banc.Verifie("l'article", EtudeSolRules.Article, "ARTICLE 42");
            Banc.Verifie("le voisin le precede",
                         string.CompareOrdinal(EtudeSolRules.ArticleVoisin,
                                               EtudeSolRules.Article) < 0, true);
            Banc.Verifie("et il porte le constat de gestion EP",
                         EtudeSolRules.ConstatVoisin, "gestion_ep_parcelle");
            Banc.Verifie("que onze territoires posent",
                         EtudeSolRules.TerritoiresDuVoisin, 11);

            // Le verdict : ce qui declenche, et ce qui ne declenche pas.
            Banc.Verifie("un puits rend l'etude exigible",
                         EtudeSolRules.Juger(1, 0, 0),
                         VerdictEtudeSol.InfiltrationLueEtudeExigible);
            Banc.Verifie("une noue aussi",
                         EtudeSolRules.Juger(0, 1, 0),
                         VerdictEtudeSol.InfiltrationLueEtudeExigible);
            // LE BASSIN NON : il retient, et rien ne dit qu'il infiltre.
            Banc.Verifie("un bassin seul ne la declenche pas",
                         EtudeSolRules.Juger(0, 0, 3),
                         VerdictEtudeSol.RetentionSeuleRienNeDitQuElleInfiltre);
            Banc.Verifie("rien au plan : aucun dispositif",
                         EtudeSolRules.Juger(0, 0, 0),
                         VerdictEtudeSol.AucunDispositifAuPlan);
            Banc.Verifie("un bassin avec un puits : l'infiltration l'emporte",
                         EtudeSolRules.Juger(1, 0, 2),
                         VerdictEtudeSol.InfiltrationLueEtudeExigible);
            Banc.Verifie("un compte negatif vaut zero",
                         EtudeSolRules.Juger(-4, 0, 0),
                         VerdictEtudeSol.AucunDispositifAuPlan);

            Banc.Verifie("le puits declenche",
                         EtudeSolRules.DeclencheLEtude(
                             ObjetDeConstat.PuitsInfiltration), true);
            Banc.Verifie("la noue declenche",
                         EtudeSolRules.DeclencheLEtude(ObjetDeConstat.Noue), true);
            Banc.Verifie("le bassin de retention ne declenche pas",
                         EtudeSolRules.DeclencheLEtude(
                             ObjetDeConstat.BassinRetention), false);
            Banc.Verifie("et le bassin de NATATION encore moins : autre ouvrage",
                         EtudeSolRules.DeclencheLEtude(
                             ObjetDeConstat.BassinNatation), false);

            // L'absence de dispositif n'est pas une conformite.
            Banc.Verifie("l'absence n'est pas une conformite",
                         EtudeSolRules.Explication(
                             VerdictEtudeSol.AucunDispositifAuPlan)
                         .Contains("n'est pas une conformite"), true);
            Banc.Verifie("et la reponse reste au dossier",
                         EtudeSolRules.Explication(
                             VerdictEtudeSol.InfiltrationLueEtudeExigible)
                         .Contains("au dossier"), true);
        }

        // ── Les trois symboles que ce constat a fait naitre ───────────────────────
        private static void LesTroisSymboles()
        {
            Banc.Groupe("Deux derniers : les trois dispositifs de gestion EP");

            Banc.Verifie("la charte en porte quatorze",
                         SymbolesConstatsRules.NbSymboles, 14);
            Banc.Verifie("trois dispositifs de gestion EP",
                         EtudeSolRules.DispositifsDeGestionEp.Count, 3);

            int declencheurs = 0;
            foreach (ObjetDeConstat o in EtudeSolRules.DispositifsDeGestionEp)
            {
                Banc.Verifie(o + " : la charte a sa specification",
                             SymbolesConstatsRules.Spec(o) != null, true);
                Banc.Verifie(o + " : pose sur le calque des elements ponctuels",
                             SymbolesConstatsRules.Calque(),
                             "A600-ELEMENT ASSAINISSEMENT");
                Banc.Verifie(o + " : aucun prix au classeur",
                             double.IsNaN(SymbolesConstatsRules.Spec(o).PrixEuro),
                             true);
                if (EtudeSolRules.DeclencheLEtude(o)) declencheurs++;
            }
            // DEUX sur trois, et c'est tout le propos du fichier.
            Banc.Verifie("deux des trois declenchent l'etude", declencheurs, 2);

            Banc.Verifie("le puits ouvre bien ce constat",
                         SymbolesConstatsRules.Spec(
                             ObjetDeConstat.PuitsInfiltration).Constat,
                         "etude_sol_infiltration");
            Banc.Verifie("la noue ouvre le constat voisin",
                         SymbolesConstatsRules.Spec(ObjetDeConstat.Noue).Constat,
                         EtudeSolRules.ConstatVoisin);
            Banc.Verifie("le bassin de retention aussi",
                         SymbolesConstatsRules.Spec(
                             ObjetDeConstat.BassinRetention).Constat,
                         EtudeSolRules.ConstatVoisin);

            // Le bassin de retention n'est PAS le bassin de natation : deux objets,
            // deux constats, deux encombrements.
            Banc.Verifie("les deux bassins sont deux objets",
                         SymbolesConstatsRules.Spec(
                             ObjetDeConstat.BassinRetention).Constat
                         != SymbolesConstatsRules.Spec(
                             ObjetDeConstat.BassinNatation).Constat, true);
            Banc.Verifie("et deux noms de bloc distincts",
                         SymbolesConstatsRules.NomDuBloc(ObjetDeConstat.BassinRetention)
                         != SymbolesConstatsRules.NomDuBloc(
                             ObjetDeConstat.BassinNatation), true);

            // La noue est le plus plat des quatorze : une noue est un fosse peu profond.
            double rapport = SymbolesConstatsRules.Spec(ObjetDeConstat.Noue).LargeurU
                           / SymbolesConstatsRules.Spec(ObjetDeConstat.Noue).HauteurU;
            Banc.Verifie("la noue est le plus plat des quatorze", rapport >= 4.0, true);

            // Le puits pointe vers le BAS, le relevage vers le haut : ils se lisent
            // l'un contre l'autre.
            Banc.Verifie("le puits et le relevage ont le meme nombre de traits",
                         SymbolesConstatsRules.Spec(
                             ObjetDeConstat.PuitsInfiltration).Traits.Count,
                         SymbolesConstatsRules.Spec(
                             ObjetDeConstat.PosteDeRelevage).Traits.Count);
        }

        // ── entretien_reparation ──────────────────────────────────────────────────
        private static void LEntretien()
        {
            Banc.Groupe("Deux derniers : l'entretien, une obligation permanente");

            Banc.Verifie("douze posent la question",
                         EntretienReparationRules.NbQuiPosent, 12);
            Banc.Verifie("douze releves",
                         EntretienReparationRules.Territoires.Count, 12);
            Banc.Verifie("T3 n'en est pas",
                         EntretienReparationRules.Pose("T3"), false);
            Banc.Verifie("CPS non plus",
                         EntretienReparationRules.Pose("CPS"), false);
            Banc.Verifie("VGP si", EntretienReparationRules.Pose("VGP"), true);

            // CINQ partagent « ENTRETIEN ET REPARATION » mot pour mot.
            Banc.Verifie("cinq partagent le titre",
                         EntretienReparationRules.CombienPartagentLeTitre(), 5);

            // DEUX orthographes : T1 et T10 ecrivent sans l'espace.
            string[] sans = EntretienReparationRules.SansLEspace();
            Banc.Verifie("deux ecrivent sans l'espace", sans.Length, 2);
            Banc.Verifie("et ce sont T1 et T10",
                         Array.IndexOf(sans, "T1") >= 0
                         && Array.IndexOf(sans, "T10") >= 0, true);

            // T6 et T7 citent TROIS articles ; T12 les ecrit a l'envers.
            string[] trois = EntretienReparationRules.QuiCitentTroisArticles();
            Banc.Verifie("deux territoires citent trois articles", trois.Length, 2);
            Banc.Verifie("et ce sont T6 et T7",
                         Array.IndexOf(trois, "T6") >= 0
                         && Array.IndexOf(trois, "T7") >= 0, true);
            Banc.Verifie("T1 n'en cite qu'un",
                         EntretienReparationRules.NbArticles("T1"), 1);
            Banc.Verifie("T12 en cite deux",
                         EntretienReparationRules.NbArticles("T12"), 2);
            Banc.Verifie("et il les ecrit a l'envers",
                         EntretienReparationRules.Territoire("T12").Article,
                         "ARTICLE 51 / 33");
            Banc.Verifie("un inconnu n'en cite aucun",
                         EntretienReparationRules.NbArticles("T3"), 0);

            // Le verdict ne dit JAMAIS si l'entretien a ete fait.
            Banc.Verifie("non posee pour un territoire hors liste",
                         EntretienReparationRules.Juger("CPS", 3, 2),
                         VerdictEntretien.NonPosee);
            Banc.Verifie("rien a entretenir au plan",
                         EntretienReparationRules.Juger("T1", 0, 0),
                         VerdictEntretien.RienNeLAppelle);
            Banc.Verifie("des ouvrages designes",
                         EntretienReparationRules.Juger("T1", 2, 0),
                         VerdictEntretien.LePlanDesigneDesOuvrages);
            Banc.Verifie("des troncons classes aussi",
                         EntretienReparationRules.Juger("T1", 0, 5),
                         VerdictEntretien.LePlanDesigneDesOuvrages);
            Banc.Verifie("un compte negatif vaut zero",
                         EntretienReparationRules.Juger("T1", -3, 0),
                         VerdictEntretien.RienNeLAppelle);

            Banc.Verifie("la ligne cite l'article et le titre",
                         EntretienReparationRules.Ligne("T11"),
                         "T11 : ARTICLE 11.5 (« OBLIGATION D'ENTRETIEN ») -- «"
                         + " Entretien et reparation ! »");
            Banc.Verifie("pas de ligne pour un inconnu",
                         EntretienReparationRules.Ligne("T3"), null);

            // Il delegue a quatre modes, et n'en recalcule aucun.
            Banc.Verifie("quatre modes le preparent",
                         EntretienReparationRules.ModesQuiLePreparent.Count, 4);
        }

        // ── Les deux constats qui ne mesurent rien, et leur difference ────────────
        private static void LesDeuxQuiNeMesurentRien()
        {
            Banc.Groupe("Deux derniers : conclusion contre obligation");

            // T4 pose les DEUX : c'est le meme plan, le meme territoire, et deux
            // questions qui ne se repondent pas de la meme facon. (T1, lui, ne pose
            // pas la mise en conformite -- le banc me l'a appris en refusant ce test.)
            Banc.Verifie("T4 pose la mise en conformite",
                         ControleEtConformiteRules.Juger("T4", 1),
                         VerdictConformite.AppeleeParLePlan);
            Banc.Verifie("et sans defaut annote, rien ne l'appelle",
                         ControleEtConformiteRules.Juger("T4", 0),
                         VerdictConformite.RienNeLAppelle);
            Banc.Verifie("T4 pose aussi l'entretien",
                         EntretienReparationRules.Pose("T4"), true);
            // La difference : sans AUCUN defaut ni ouvrage, l'obligation d'entretien
            // tient toujours, la mise en conformite non.
            Banc.Verifie("et l'entretien ne depend d'aucun defaut",
                         EntretienReparationRules.Juger("T4", 0, 0),
                         VerdictEntretien.RienNeLAppelle);

            string d = EntretienReparationRules.ConclusionContreObligation();
            Banc.Verifie("la difference est ecrite",
                         d.Contains("CONCLUSION") && d.Contains("OBLIGATION"), true);

            string e = EntretienReparationRules.UnEtatPasUnActe();
            Banc.Verifie("le point d'exclamation est releve",
                         e.Contains("POINT D'EXCLAMATION"), true);
            Banc.Verifie("et c'est le quatrieme obstacle de temps",
                         e.Contains("quatrieme"), true);
            Banc.Verifie("les trois precedents sont nommes",
                         e.Contains("NOMbre") && e.Contains("PIScine")
                         && e.Contains("MISe"), true);

            // Le questionnaire canonique le disait dans une colonne : Q034 est la
            // SEULE des quarante dont la reponse par defaut soit « Toujours ».
            Banc.Verifie("la cle canonique", EntretienReparationRules.CleCanonique,
                         "Q034");
            Banc.Verifie("et son defaut est Toujours",
                         EntretienReparationRules.DefautCanonique, "Toujours");
            string tj = EntretienReparationRules.LeSeulDefautToujours();
            Banc.Verifie("le banc tient le compte des quarante",
                         tj.Contains("trente et une") && tj.Contains("six")
                         && tj.Contains("deux"), true);

            // Les deux questions que l'index laisse sans famille.
            Banc.Verifie("Q025 est nommee",
                         EffluentsNonDomestiquesRules.CleDeLaPresence, "Q025");
            Banc.Verifie("Q026 aussi",
                         EffluentsNonDomestiquesRules.CleDuRejetNonAutorise, "Q026");
            // CORRIGE AU REFERENTIEL : le trou n'etait pas dans le classeur mais
            // dans le classificateur, qui n'avait pas de motif pour l'acronyme seul.
            string df = EffluentsNonDomestiquesRules.LesDeuxQuestionsSansFamille();
            Banc.Verifie("la cause est nommee",
                         df.Contains("ACRONYME SEUL"), true);
            Banc.Verifie("et le remede aussi",
                         df.Contains("se classent desormais en euind"), true);
            Banc.Verifie("ce qui reste a trancher est l'article",
                         df.Contains("_sans_article"), true);

            // Les trois cles des descentes, et celle de la colonne mixte.
            Banc.Verifie("trois cles recoupees par l'avaloir",
                         GrilleAvaloirRules.ClesCanoniquesRecoupees.Length, 3);
            Banc.Verifie("dont Q031", Array.IndexOf(
                         GrilleAvaloirRules.ClesCanoniquesRecoupees, "Q031") >= 0, true);
            Banc.Verifie("la colonne mixte est Q032",
                         PiedDeChuteRules.CleDeLaColonneMixte, "Q032");

            string a = EntretienReparationRules.LArticleEtaitLeManque();
            Banc.Verifie("ce qui manquait est nomme",
                         a.Contains("il ne le choisit pas"), true);
            // Et le fichier d'origine le disait bien, mot pour mot.
            Banc.Verifie("EntretienRules le disait",
                         EntretienRules.ObligationParTerritoire
                             .Contains("il ne le choisit pas"), true);
        }

        // ── Le plafond du gabarit ─────────────────────────────────────────────────
        private static void Plafond()
        {
            Banc.Groupe("Deux derniers : le plafond U+00FF");

            List<string> textes = new List<string>
            {
                EtudeSolRules.LEtudeEstUnDocument(),
                EtudeSolRules.LeDeclencheurSeDessineDesormais(),
                EtudeSolRules.LeBassinNInfiltrePasForcement(),
                EtudeSolRules.DeuxArticlesQuiSeSuivent(),
                EtudeSolRules.UnSeulTerritoireLaPose(),
                EtudeSolRules.Article, EtudeSolRules.Titre, EtudeSolRules.Libelle,
                EtudeSolRules.TitreVoisin,
                EntretienReparationRules.UnEtatPasUnActe(),
                EntretienReparationRules.LArticleEtaitLeManque(),
                EntretienReparationRules.ConclusionContreObligation(),
                EntretienReparationRules.DeuxOrthographes(),
                EntretienReparationRules.TroisArticlesPourUneQuestion(),
                EntretienReparationRules.RienNEstRecalcule(),
                EntretienRules.PretraitementAbsentDuPlan,
                GrilleAvaloirRules.HorsControle
            };
            foreach (VerdictEtudeSol v in Enum.GetValues(typeof(VerdictEtudeSol)))
            {
                textes.Add(EtudeSolRules.NomVerdict(v));
                textes.Add(EtudeSolRules.Explication(v));
            }
            foreach (VerdictEntretien v in Enum.GetValues(typeof(VerdictEntretien)))
                textes.Add(EntretienReparationRules.NomVerdict(v));
            foreach (TerritoireEntretien t in EntretienReparationRules.Territoires)
            {
                textes.Add(t.Code); textes.Add(t.Article);
                textes.Add(t.Titre); textes.Add(t.Libelle);
                textes.Add(EntretienReparationRules.Ligne(t.Code));
            }
            foreach (string m in EntretienReparationRules.ModesQuiLePreparent)
                textes.Add(m);
            foreach (ObjetDeConstat o in EtudeSolRules.DispositifsDeGestionEp)
            {
                textes.Add(SymbolesConstatsRules.NomDuBloc(o));
                textes.Add(SymbolesConstatsRules.Spec(o).MotCle);
                textes.Add(SymbolesConstatsRules.Spec(o).Constat);
            }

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
