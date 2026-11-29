using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// Le banc des DEFAUTS SUR LE BRANCHEMENT (`COTATION DEFauts`).
    ///
    /// Ce passage atteste la repartition des treize desordres en TROIS portees -- onze
    /// situables, un lie a un ouvrage, un qui est l'absence meme de la frontiere --, la
    /// consequence de l'article 10 sur ce qui est chiffrable, et le constat de session :
    /// les cles Qxxx ne sont pas portables d'un territoire a l'autre.
    /// </summary>
    internal static class TestsDefauts
    {
        internal static void Tout()
        {
            Portees();
            Chiffrable();
            Relecture();
            Verdicts();
            Bilans();
            Textes();
            Plafond();
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Portees()
        {
            Banc.Groupe("Defauts : onze se localisent, un ne peut pas");

            // Les trois portees, recomptees depuis le catalogue : 11 + 1 + 1 = 13.
            Banc.Verifie("onze desordres sur un parcours",
                         DefautsBranchementRules.Combien(
                             PorteeDuDefaut.SurUnParcours), 11);
            Banc.Verifie("un lie a un ouvrage nomme",
                         DefautsBranchementRules.Combien(
                             PorteeDuDefaut.LieeAUnOuvrage), 1);
            Banc.Verifie("une absence non localisable",
                         DefautsBranchementRules.Combien(
                             PorteeDuDefaut.AbsenceNonLocalisable), 1);
            Banc.Verifie("les trois portees font les treize du catalogue",
                         DefautsBranchementRules.Combien(PorteeDuDefaut.SurUnParcours)
                         + DefautsBranchementRules.Combien(
                               PorteeDuDefaut.LieeAUnOuvrage)
                         + DefautsBranchementRules.Combien(
                               PorteeDuDefaut.AbsenceNonLocalisable),
                         DefautRules.Catalogue.Count);
            Banc.Verifie("et le catalogue en tient treize",
                         DefautRules.Catalogue.Count, 13);

            // CHAQUE desordre du catalogue a une portee determinee : aucun trou.
            foreach (Defaut d in DefautRules.Catalogue)
            {
                Banc.Verifie("« " + d.Libelle + " » a une portee",
                             DefautsBranchementRules.Portee(d.MotCle)
                             != PorteeDuDefaut.Indeterminee, true);
                Banc.Verifie("« " + d.Libelle + " » se retrouve par son libelle",
                             DefautsBranchementRules.PorteeDuLibelle(d.Libelle),
                             DefautsBranchementRules.Portee(d.MotCle));
            }

            // LES DEUX CAS PARTICULIERS, nommement.
            Banc.Verifie("l'absence est celle du regard de limite",
                         DefautRules.LibelleDe(
                             DefautsBranchementRules.MotCleDeLAbsence),
                         "absence de regard de limite de propriété");
            Banc.Verifie("et sa portee est l'absence",
                         DefautsBranchementRules.Portee(
                             DefautsBranchementRules.MotCleDeLAbsence),
                         PorteeDuDefaut.AbsenceNonLocalisable);
            Banc.Verifie("le desordre d'ouvrage est le te fuyard",
                         DefautsBranchementRules.MotCleLieAUnOuvrage(),
                         TeVisiteRules.MotCleFuyard);
            Banc.Verifie("et sa portee est l'ouvrage",
                         DefautsBranchementRules.Portee(
                             DefautsBranchementRules.MotCleLieAUnOuvrage()),
                         PorteeDuDefaut.LieeAUnOuvrage);

            // Hors catalogue : rien n'est classe.
            foreach (string x in new[] { "Inconnu", "", null, "regard", "Absence" })
            {
                Banc.Verifie("« " + (x ?? "null") + " » n'est pas un mot-cle du catalogue",
                             DefautsBranchementRules.Portee(x),
                             PorteeDuDefaut.Indeterminee);
            }
            // Le mot-cle est insensible a la casse, comme DefautRules le veut.
            Banc.Verifie("« fissures » en minuscules trouve le mot-cle « Fissures »",
                         DefautsBranchementRules.Portee("fissures"),
                         PorteeDuDefaut.SurUnParcours);
            Banc.Verifie("et « ABSENCEREGARD » trouve l'absence",
                         DefautsBranchementRules.Portee("ABSENCEREGARD"),
                         PorteeDuDefaut.AbsenceNonLocalisable);
            Banc.Verifie("un libelle hors catalogue non plus",
                         DefautsBranchementRules.PorteeDuLibelle("vetuste"),
                         PorteeDuDefaut.Indeterminee);
            Banc.Verifie("ni un libelle vide",
                         DefautsBranchementRules.PorteeDuLibelle(""),
                         PorteeDuDefaut.Indeterminee);

            // LA SITUABILITE : seule la premiere portee.
            Banc.Verifie("un desordre de parcours est situable",
                         DefautsBranchementRules.EstSituable(
                             PorteeDuDefaut.SurUnParcours), true);
            foreach (PorteeDuDefaut p in new[] { PorteeDuDefaut.LieeAUnOuvrage,
                                                 PorteeDuDefaut.AbsenceNonLocalisable,
                                                 PorteeDuDefaut.Indeterminee })
            {
                Banc.Verifie("« " + p + " » n'est pas situable",
                             DefautsBranchementRules.EstSituable(p), false);
                Banc.Verifie("« " + p + " » a un nom en clair",
                             !string.IsNullOrEmpty(
                                 DefautsBranchementRules.NomPortee(p)), true);
            }

            // Les onze sont NOMMES, pas seulement comptes.
            List<string> onze = DefautsBranchementRules.LibellesDe(
                PorteeDuDefaut.SurUnParcours);
            Banc.Verifie("les onze sont nommes", onze.Count, 11);
            Banc.Verifie("fissures en est", onze.Contains("fissures"), true);
            Banc.Verifie("le te fuyard n'en est pas",
                         onze.Contains("té de visite fuyard"), false);
            Banc.Verifie("et l'absence de regard non plus",
                         onze.Contains("absence de regard de limite de propriété"),
                         false);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Chiffrable()
        {
            Banc.Groupe("Defauts : la frontiere decide si c'est chiffrable");

            Banc.Verifie("cote prive : chiffrable",
                         DefautsBranchementRules.EstChiffrable(CoteDeLaLimite.Privee),
                         true);
            Banc.Verifie("cote public : NON chiffrable",
                         DefautsBranchementRules.EstChiffrable(CoteDeLaLimite.Publique),
                         false);
            Banc.Verifie("cote non determinable : non chiffrable non plus",
                         DefautsBranchementRules.EstChiffrable(
                             CoteDeLaLimite.NonDeterminable), false);
            foreach (CoteDeLaLimite c in new[] { CoteDeLaLimite.NonDeterminable,
                                                 CoteDeLaLimite.Privee,
                                                 CoteDeLaLimite.Publique })
            {
                Banc.Verifie("« " + c + " » a un nom en clair",
                             !string.IsNullOrEmpty(
                                 DefautsBranchementRules.NomCote(c)), true);
            }
            Banc.Verifie("le cote public renvoie au signalement",
                         DefautsBranchementRules.NomCote(CoteDeLaLimite.Publique)
                         .Contains("signaler au service"), true);

            // Les neuf declencheurs du devis, et AUCUN n'est en partie publique.
            Banc.Verifie("neuf declencheurs au tableau du devis",
                         DefautsBranchementRules.LesNeufDeclencheurs.Count, 9);
            foreach (string d in DefautsBranchementRules.LesNeufDeclencheurs)
            {
                Banc.Verifie("« " + d.Substring(0, Math.Min(28, d.Length))
                             + "... » porte une fleche vers un poste",
                             d.Contains("->"), true);
            }
            // Le seul qui touche la limite est une CREATION, donc du proprietaire.
            Banc.Verifie("le declencheur de la limite est une CREATION",
                         DefautsBranchementRules.LesNeufDeclencheurs[6].Contains(
                             "creation d'un regard de limite"), true);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Relecture()
        {
            Banc.Groupe("Defauts : la relecture, entierement deleguee a ItvRules");

            // Une annotation d'une seule ligne.
            List<LigneLue> l1 = DefautsBranchementRules.LireAnnotation("fissures");
            Banc.Verifie("une ligne lue", l1.Count, 1);
            Banc.Verifie("au vocabulaire", l1[0].AuVocabulaire, true);
            Banc.Verifie("pas une famille", l1[0].EstFamille, false);
            Banc.Verifie("situable", l1[0].Portee, PorteeDuDefaut.SurUnParcours);
            Banc.Verifie("sans severite", l1[0].Severite, 0);

            // La severite est RETIREE du libelle avant classement : sinon la portee
            // tomberait a Indeterminee.
            List<LigneLue> l2 = DefautsBranchementRules.LireAnnotation("fissures (3/5)");
            Banc.Verifie("la severite est lue", l2[0].Severite, 3);
            Banc.Verifie("le libelle en est nettoye", l2[0].Libelle, "fissures");
            Banc.Verifie("et la portee reste trouvee",
                         l2[0].Portee, PorteeDuDefaut.SurUnParcours);

            // Les familles ne sont PAS des desordres : portee indeterminee, et comptees
            // a part.
            List<LigneLue> l3 = DefautsBranchementRules.LireAnnotation(
                "de type structurel");
            Banc.Verifie("une famille est au vocabulaire", l3[0].AuVocabulaire, true);
            Banc.Verifie("elle est reconnue comme famille", l3[0].EstFamille, true);
            Banc.Verifie("et sa portee reste indeterminee",
                         l3[0].Portee, PorteeDuDefaut.Indeterminee);

            // Le decoupage MTEXT \\P est celui d'ItvRules.
            List<LigneLue> multi = DefautsBranchementRules.LireAnnotation(
                "fissures\\Pcasse\\Pde type structurel");
            Banc.Verifie("trois lignes decoupees", multi.Count, 3);
            Banc.Verifie("deux desordres",
                         DefautsBranchementRules.CombienDeDesordres(multi), 2);
            Banc.Verifie("et la famille n'en est pas un",
                         DefautsBranchementRules.CombienLues(
                             multi, PorteeDuDefaut.Indeterminee), 0);

            // L'absence de regard est lue comme telle.
            List<LigneLue> abs = DefautsBranchementRules.LireAnnotation(
                "absence de regard de limite de propriété");
            Banc.Verifie("l'absence est au vocabulaire", abs[0].AuVocabulaire, true);
            Banc.Verifie("et classee comme absence",
                         abs[0].Portee, PorteeDuDefaut.AbsenceNonLocalisable);

            // Hors vocabulaire : lu, mais pas classe.
            List<LigneLue> hv = DefautsBranchementRules.LireAnnotation("vetuste");
            Banc.Verifie("hors vocabulaire", hv[0].AuVocabulaire, false);
            Banc.Verifie("et sans portee", hv[0].Portee, PorteeDuDefaut.Indeterminee);
            Banc.Verifie("donc ce n'est pas un desordre compte",
                         DefautsBranchementRules.CombienDeDesordres(hv), 0);

            // Texte vide ou nul : rien, et rien ne casse.
            Banc.Verifie("texte vide",
                         DefautsBranchementRules.LireAnnotation("").Count, 0);
            Banc.Verifie("texte nul",
                         DefautsBranchementRules.LireAnnotation(null).Count, 0);
            Banc.Verifie("liste nulle : aucun desordre",
                         DefautsBranchementRules.CombienDeDesordres(null), 0);
            Banc.Verifie("et aucune portee comptee",
                         DefautsBranchementRules.CombienLues(
                             null, PorteeDuDefaut.SurUnParcours), 0);

            // LES TREIZE sont relus un par un sans retomber sur indetermine.
            foreach (Defaut d in DefautRules.Catalogue)
            {
                List<LigneLue> lu = DefautsBranchementRules.LireAnnotation(d.Libelle);
                Banc.Verifie("« " + d.Libelle + " » est relu au vocabulaire",
                             lu.Count == 1 && lu[0].AuVocabulaire, true);
                Banc.Verifie("« " + d.Libelle + " » est classe",
                             lu[0].Portee != PorteeDuDefaut.Indeterminee, true);
            }
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Verdicts()
        {
            Banc.Groupe("Defauts : le verdict s'arrete a « non situes »");

            Banc.Verifie("aucune annotation",
                         DefautsBranchementRules.Juger(0, null),
                         VerdictDefauts.AucuneAnnotation);
            Banc.Verifie("un compte negatif compte comme aucune",
                         DefautsBranchementRules.Juger(-1, null),
                         VerdictDefauts.AucuneAnnotation);
            Banc.Verifie("des annotations, aucun desordre",
                         DefautsBranchementRules.Juger(3,
                             DefautsBranchementRules.LireAnnotation("vetuste")),
                         VerdictDefauts.AucunDefautAuVocabulaire);
            Banc.Verifie("une famille seule ne fait pas un desordre",
                         DefautsBranchementRules.Juger(1,
                             DefautsBranchementRules.LireAnnotation(
                                 "de type structurel")),
                         VerdictDefauts.AucunDefautAuVocabulaire);
            Banc.Verifie("un desordre : lu mais NON SITUE",
                         DefautsBranchementRules.Juger(1,
                             DefautsBranchementRules.LireAnnotation("casse")),
                         VerdictDefauts.DefautsNonSitues);
            Banc.Verifie("l'absence de regard compte comme desordre lu",
                         DefautsBranchementRules.Juger(1,
                             DefautsBranchementRules.LireAnnotation(
                                 "absence de regard de limite de propriété")),
                         VerdictDefauts.DefautsNonSitues);

            foreach (VerdictDefauts v in new[] { VerdictDefauts.AucuneAnnotation,
                                                 VerdictDefauts.AucunDefautAuVocabulaire,
                                                 VerdictDefauts.DefautsNonSitues })
            {
                Banc.Verifie("« " + v + " » a un nom",
                             !string.IsNullOrEmpty(
                                 DefautsBranchementRules.NomVerdict(v)), true);
                Banc.Verifie("« " + v + " » a une explication",
                             DefautsBranchementRules.Explication(v).Length > 150, true);
            }

            // LE REFUS EST PRECIS : le metrage, le troncon non nomme, la tolerance.
            Banc.Verifie("le refus nomme le metrage",
                         DefautsBranchementRules.Explication(
                             VerdictDefauts.DefautsNonSitues).Contains("METRAGE"), true);
            Banc.Verifie("il dit que le texte ne nomme pas le troncon",
                         DefautsBranchementRules.Explication(
                             VerdictDefauts.DefautsNonSitues)
                         .Contains("NOMME PAS ce troncon"), true);
            Banc.Verifie("et il nomme la consequence : qui repare, et le chiffrable",
                         DefautsBranchementRules.Explication(
                             VerdictDefauts.DefautsNonSitues).Contains("QUI REPARE")
                         && DefautsBranchementRules.Explication(
                             VerdictDefauts.DefautsNonSitues).Contains("CHIFFRABLE"),
                         true);
            Banc.Verifie("l'absence de desordre lu n'est pas une absence de desordre",
                         DefautsBranchementRules.Explication(
                             VerdictDefauts.AucunDefautAuVocabulaire)
                         .Contains("n'est pas une absence de desordre"), true);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Bilans()
        {
            Banc.Groupe("Defauts : le bilan et les lignes par portee");

            Banc.Verifie("bilan nul",
                         DefautsBranchementRules.Bilan(null), "Aucun bilan.");
            Banc.Verifie("lignes d'un bilan nul",
                         DefautsBranchementRules.LignesParPortee(null).Count, 0);

            BilanDefauts b = new BilanDefauts { Annotations = 0 };
            Banc.Verifie("rien lu",
                         DefautsBranchementRules.Bilan(b),
                         "0 desordre(s) du catalogue sur 0 ligne(s), dans 0 annotation(s)");

            b.Annotations = 4;
            b.Lignes.AddRange(DefautsBranchementRules.LireAnnotation(
                "fissures (3/5)\\Pcasse\\Pde type structurel\\Pvetuste"));
            Banc.Verifie("quatre lignes lues", b.Lignes.Count, 4);
            Banc.Verifie("deux desordres du catalogue",
                         DefautsBranchementRules.Bilan(b).StartsWith(
                             "2 desordre(s) du catalogue sur 4 ligne(s)"), true);
            Banc.Verifie("aucune absence annoncee",
                         DefautsBranchementRules.Bilan(b).Contains("ABSENCE"), false);

            List<string> lignes = DefautsBranchementRules.LignesParPortee(b);
            Banc.Verifie("une seule portee presente", lignes.Count, 1);
            Banc.Verifie("et elle est dite situable",
                         lignes[0].Contains("(situable"), true);

            // L'ABSENCE est annoncee a part : c'est la frontiere elle-meme.
            b.Lignes.AddRange(DefautsBranchementRules.LireAnnotation(
                "absence de regard de limite de propriété"));
            Banc.Verifie("l'absence est annoncee en capitales",
                         DefautsBranchementRules.Bilan(b).Contains(
                             "1 ABSENCE(S) de regard de limite"), true);
            Banc.Verifie("et dite etre la frontiere",
                         DefautsBranchementRules.Bilan(b).Contains(
                             "la frontiere elle-meme"), true);
            lignes = DefautsBranchementRules.LignesParPortee(b);
            Banc.Verifie("deux portees maintenant", lignes.Count, 2);
            Banc.Verifie("la seconde est dite NON situable",
                         lignes[1].Contains("(non situable)"), true);

            // Les libelles d'une portee se listent, et tronquent au-dela de six.
            Banc.Verifie("les onze libelles tronquent a six",
                         DefautsBranchementRules.ListeDesLibelles(
                             PorteeDuDefaut.SurUnParcours).Contains("et 5 autre(s)"),
                         true);
            Banc.Verifie("l'absence seule ne tronque pas",
                         DefautsBranchementRules.ListeDesLibelles(
                             PorteeDuDefaut.AbsenceNonLocalisable),
                         "absence de regard de limite de propriété");
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Textes()
        {
            Banc.Groupe("Defauts : les textes, et le constat sur les cles");

            string fr = DefautsBranchementRules.LaFrontiereDecideSiCEstChiffrable();
            Banc.Verifie("la frontiere est dite decider",
                         fr.Contains("DECIDE SI UN DESORDRE EST CHIFFRABLE"), true);
            Banc.Verifie("l'article 10 est cite avec son titre",
                         fr.Contains("entretien partie publique"), true);
            Banc.Verifie("les neuf declencheurs sont recomptes",
                         fr.Contains("il porte 9 lignes"), true);
            Banc.Verifie("et AUCUN n'est en partie publique",
                         fr.Contains("AUCUNE n'est une reparation en partie publique"),
                         true);
            Banc.Verifie("le renvoi a RECTiligne est fait",
                         fr.Contains("COTATION RECTiligne"), true);

            string onze = DefautsBranchementRules.OnzeSeLocalisentUnNePeutPas();
            Banc.Verifie("les trois comptes sont recalcules",
                         onze.Contains("13,") && onze.Contains(" 11 ")
                         && onze.Contains(" 1 "), true);
            Banc.Verifie("le treizieme est dit definir la frontiere",
                         onze.Contains("c'est ELLE qui definit la frontiere"), true);
            Banc.Verifie("et ce qui arrive quand elle est vraie",
                         onze.Contains("perd son point d'appui"), true);

            string cles = DefautsBranchementRules.LesClesNeSontPasPortables;
            Banc.Verifie("le constat des cles s'annonce",
                         cles.Contains("NE SONT PAS PORTABLES"), true);
            Banc.Verifie("il cite l'en-tete du classifieur",
                         cles.Contains("ne sont PAS alignees entre territoires"), true);
            Banc.Verifie("il donne les trois exemples de T5",
                         cles.Contains("ANTI-RETOUR") && cles.Contains("contrebas")
                         && cles.Contains("NOMBRE de branchements"), true);
            Banc.Verifie("il dit que T3 est l'exception",
                         cles.Contains("recopies verbatim"), true);
            Banc.Verifie("et il nomme les numeros cites par la serie",
                         cles.Contains("Q011, Q012, Q013, Q014, Q019"), true);

            foreach (string s in new[] { DefautsBranchementRules.HorsControle,
                                         DefautsBranchementRules.PourquoiAucunDessin })
            {
                Banc.Verifie("un texte de fond fait au moins 250 signes",
                             s.Length >= 250, true);
            }
            Banc.Verifie("le hors-controle dit la delegation entiere a ItvRules",
                         DefautsBranchementRules.HorsControle.Contains(
                             "reutilise entierement la lecture"), true);
            Banc.Verifie("et qu'il ne remplace pas la commande DEFAUT",
                         DefautsBranchementRules.HorsControle.Contains(
                             "ne remplace pas"), true);

            // LA CORRECTION apportee a MODification, verifiee depuis ce cote.
            Banc.Verifie("MODification porte la precision sur les cles",
                         ModificationPubliqueRules.PourUneFoisLaMajorite().Contains(
                             "PRECISION APPORTEE PAR COTATION DEFauts"), true);
            Banc.Verifie("et dit que les onze partagent LE TEXTE",
                         ModificationPubliqueRules.PourUneFoisLaMajorite().Contains(
                             "LE TEXTE, pas la cle"), true);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Plafond()
        {
            Banc.Groupe("Defauts : le plafond U+00FF du gabarit");

            List<string> textes = new List<string>
            {
                DefautsBranchementRules.LaFrontiereDecideSiCEstChiffrable(),
                DefautsBranchementRules.OnzeSeLocalisentUnNePeutPas(),
                DefautsBranchementRules.LesClesNeSontPasPortables,
                DefautsBranchementRules.HorsControle,
                DefautsBranchementRules.PourquoiAucunDessin,
                DefautsBranchementRules.ArticleDeQ013,
                DefautsBranchementRules.MotCleDeLAbsence,
                DefautsBranchementRules.MotCleLieAUnOuvrage(),
                ModificationPubliqueRules.PourUneFoisLaMajorite()
            };
            foreach (PorteeDuDefaut p in new[] { PorteeDuDefaut.Indeterminee,
                                                 PorteeDuDefaut.SurUnParcours,
                                                 PorteeDuDefaut.LieeAUnOuvrage,
                                                 PorteeDuDefaut.AbsenceNonLocalisable })
            {
                textes.Add(DefautsBranchementRules.NomPortee(p));
            }
            foreach (CoteDeLaLimite c in new[] { CoteDeLaLimite.NonDeterminable,
                                                 CoteDeLaLimite.Privee,
                                                 CoteDeLaLimite.Publique })
            {
                textes.Add(DefautsBranchementRules.NomCote(c));
            }
            foreach (VerdictDefauts v in new[] { VerdictDefauts.AucuneAnnotation,
                                                 VerdictDefauts.AucunDefautAuVocabulaire,
                                                 VerdictDefauts.DefautsNonSitues })
            {
                textes.Add(DefautsBranchementRules.NomVerdict(v));
                textes.Add(DefautsBranchementRules.Explication(v));
            }
            foreach (string x in DefautsBranchementRules.LesNeufDeclencheurs)
                textes.Add(x);

            BilanDefauts b = new BilanDefauts { Annotations = 2 };
            b.Lignes.AddRange(DefautsBranchementRules.LireAnnotation("fissures (2/5)"));
            textes.Add(DefautsBranchementRules.Bilan(b));
            foreach (string l in DefautsBranchementRules.LignesParPortee(b))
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
