using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// Le banc de la BOITE DE BRANCHEMENT (`COTATION BOIte`).
    ///
    /// Ce passage PROUVE une correction de code, pas seulement un depouillement : le
    /// recogniseur partage `CoupeRules.EstLimiteProp` ignorait six des sept noms de cet
    /// ouvrage, et les temoins ci-dessous le verifient nom par nom. Il tient aussi les
    /// quatre mots des treize territoires, les DEUX echelles d'exclusivite qui divergent,
    /// et le lien entre l'absence de boite et l'essai a l'eau.
    /// </summary>
    internal static class TestsBoiteBranchement
    {
        internal static void Tout()
        {
            Territoires();
            Mots();
            Recogniseur();
            Grille();
            Essai();
            Prix();
            Bilans();
            Textes();
            Plafond();
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Territoires()
        {
            Banc.Groupe("Boite de branchement : treize territoires dans l'index, quatorze en tout");

            Banc.Verifie("treize territoires dans l'index",
                         BoiteBranchementRules.NbDansLIndex(), 13);
            Banc.Verifie("quatorze codes AROD au total",
                         BoiteBranchementRules.NbTerritoiresAuTotal, 14);
            Banc.Verifie("il en manque un a l'index",
                         BoiteBranchementRules.NbHorsIndex(), 1);

            // T3 est CELUI qui manque : il n'est pas trouvable.
            Banc.Verifie("T3 est hors index",
                         BoiteBranchementRules.Trouver("T3") == null, true);
            Banc.Verifie("T3 n'a donc pas de mot",
                         BoiteBranchementRules.Mot("T3"),
                         MotDuTerritoire.Indetermine);

            // Les treize, un par un, sont trouvables.
            foreach (string c in new[] { "T1", "T2", "T4", "T5", "T6", "T7", "T8", "T9",
                                         "T10", "T11", "T12", "CPS", "VGP" })
            {
                Banc.Verifie("« " + c + " » est dans l'index",
                             BoiteBranchementRules.Trouver(c) != null, true);
            }

            // Le code est insensible a la casse, comme partout ailleurs.
            Banc.Verifie("« t7 » en minuscules est trouve",
                         BoiteBranchementRules.Trouver("t7") != null, true);
            Banc.Verifie("un code vide ne trouve rien",
                         BoiteBranchementRules.Trouver("") == null, true);
            Banc.Verifie("un code nul ne trouve rien",
                         BoiteBranchementRules.Trouver(null) == null, true);

            // Chaque territoire porte un article et un titre : aucun trou.
            foreach (TerritoireBoite t in BoiteBranchementRules.Territoires)
            {
                Banc.Verifie("« " + t.Code + " » porte un article",
                             !string.IsNullOrEmpty(t.Article), true);
                Banc.Verifie("« " + t.Code + " » porte un titre",
                             !string.IsNullOrEmpty(t.Titre), true);
                Banc.Verifie("« " + t.Code + " » porte un dispositif apparie",
                             !string.IsNullOrEmpty(t.MotDuDispositif), true);
                Banc.Verifie("« " + t.Code + " » pose au moins quatre questions",
                             t.NbQuestions >= 4, true);
                Banc.Verifie("« " + t.Code + " » a un mot determine",
                             t.Mot != MotDuTerritoire.Indetermine, true);
            }

            // Les articles releves, nommement, pour les deux territoires de la boite.
            Banc.Verifie("T7 : ARTICLE 41",
                         BoiteBranchementRules.Trouver("T7").Article, "ARTICLE 41");
            Banc.Verifie("T12 : ARTICLE 7.1 et son alternatif",
                         BoiteBranchementRules.Trouver("T12").Article,
                         "ARTICLE 7.1 (ou ARTICLE 12)");
            Banc.Verifie("T7 est Paris Terres d'Envol",
                         BoiteBranchementRules.Trouver("T7").Ept,
                         "Paris Terres d'Envol");

            // T10 pose SEPT questions, T12 cinq, le cas courant quatre.
            Banc.Verifie("T10 pose sept questions",
                         BoiteBranchementRules.Trouver("T10").NbQuestions, 7);
            Banc.Verifie("T12 en pose cinq",
                         BoiteBranchementRules.Trouver("T12").NbQuestions, 5);
            Banc.Verifie("T4 en pose quatre",
                         BoiteBranchementRules.Trouver("T4").NbQuestions, 4);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Mots()
        {
            Banc.Groupe("Boite de branchement : quatre mots pour un ouvrage");

            // Le depouillement : combien de territoires disent quoi. 3+7+1+2 = 13.
            Banc.Verifie("trois disent « regard de limite de propriete »",
                         BoiteBranchementRules.CombienDisent(
                             MotDuTerritoire.RegardLimitePropriete), 3);
            Banc.Verifie("sept disent « regard de branchement »",
                         BoiteBranchementRules.CombienDisent(
                             MotDuTerritoire.RegardBranchement), 7);
            Banc.Verifie("un seul dit « regard de facade »",
                         BoiteBranchementRules.CombienDisent(
                             MotDuTerritoire.RegardFacade), 1);
            Banc.Verifie("deux disent « boite de branchement »",
                         BoiteBranchementRules.CombienDisent(
                             MotDuTerritoire.BoiteBranchement), 2);
            Banc.Verifie("les quatre comptes font les treize",
                         BoiteBranchementRules.CombienDisent(
                             MotDuTerritoire.RegardLimitePropriete)
                         + BoiteBranchementRules.CombienDisent(
                             MotDuTerritoire.RegardBranchement)
                         + BoiteBranchementRules.CombienDisent(
                             MotDuTerritoire.RegardFacade)
                         + BoiteBranchementRules.CombienDisent(
                             MotDuTerritoire.BoiteBranchement),
                         BoiteBranchementRules.NbDansLIndex());

            // QUI dit « boite de branchement » : T7 et T12, dans l'ordre de l'index.
            List<string> boite = BoiteBranchementRules.QuiDisent(
                MotDuTerritoire.BoiteBranchement);
            Banc.Verifie("« boite de branchement » : deux territoires", boite.Count, 2);
            Banc.Verifie("le premier est T7", boite[0], "T7");
            Banc.Verifie("le second est T12", boite[1], "T12");
            Banc.Verifie("T6 est le seul a dire « regard de facade »",
                         string.Join(",", BoiteBranchementRules.QuiDisent(
                             MotDuTerritoire.RegardFacade).ToArray()), "T6");

            // Le mot de chaque territoire.
            Banc.Verifie("T1 dit « regard de limite de propriete »",
                         BoiteBranchementRules.Mot("T1"),
                         MotDuTerritoire.RegardLimitePropriete);
            Banc.Verifie("T7 dit « boite de branchement »",
                         BoiteBranchementRules.Mot("T7"),
                         MotDuTerritoire.BoiteBranchement);
            Banc.Verifie("T12 aussi",
                         BoiteBranchementRules.Mot("T12"),
                         MotDuTerritoire.BoiteBranchement);
            Banc.Verifie("T6 dit « regard de facade »",
                         BoiteBranchementRules.Mot("T6"),
                         MotDuTerritoire.RegardFacade);
            Banc.Verifie("CPS dit « regard de branchement »",
                         BoiteBranchementRules.Mot("CPS"),
                         MotDuTerritoire.RegardBranchement);

            // Le mot en clair, sans accent.
            Banc.Verifie("le mot de T7 en clair",
                         BoiteBranchementRules.NomDuMot(MotDuTerritoire.BoiteBranchement),
                         "boite de branchement");
            Banc.Verifie("le mot de T6 en clair",
                         BoiteBranchementRules.NomDuMot(MotDuTerritoire.RegardFacade),
                         "regard de facade");

            // La lecture d'un texte : le mot LONG passe avant le court.
            Banc.Verifie("« regard de limite de propriete » est lu long",
                         BoiteBranchementRules.MotLu("le regard de limite de propriete R9"),
                         MotDuTerritoire.RegardLimitePropriete);
            Banc.Verifie("« regard de limite » seul est lu comme le meme ouvrage",
                         BoiteBranchementRules.MotLu("regard de limite"),
                         MotDuTerritoire.RegardLimitePropriete);
            Banc.Verifie("« boite de branchement » accentue est lu",
                         BoiteBranchementRules.MotLu("boîte de branchement"),
                         MotDuTerritoire.BoiteBranchement);
            Banc.Verifie("« regard de facade » accentue est lu",
                         BoiteBranchementRules.MotLu("Regard de façade"),
                         MotDuTerritoire.RegardFacade);
            Banc.Verifie("un texte sans aucun des quatre mots",
                         BoiteBranchementRules.MotLu("regard de visite R1"),
                         MotDuTerritoire.Indetermine);
            Banc.Verifie("texte vide", BoiteBranchementRules.MotLu(""),
                         MotDuTerritoire.Indetermine);
            Banc.Verifie("texte nul", BoiteBranchementRules.MotLu(null),
                         MotDuTerritoire.Indetermine);

            // Le verdict : ecrire le mot d'un autre territoire est une faute.
            Banc.Verifie("T7 + « boite de branchement » = le bon mot",
                         BoiteBranchementRules.JugerMot("T7", "la boite de branchement"),
                         VerdictMot.LeBonMot);
            Banc.Verifie("T7 + « regard de limite de propriete » = mauvais mot",
                         BoiteBranchementRules.JugerMot(
                             "T7", "le regard de limite de propriete"),
                         VerdictMot.MauvaisMot);
            Banc.Verifie("T1 + « boite de branchement » = mauvais mot aussi",
                         BoiteBranchementRules.JugerMot("T1", "la boite de branchement"),
                         VerdictMot.MauvaisMot);
            Banc.Verifie("T6 + « regard de branchement » = mauvais mot",
                         BoiteBranchementRules.JugerMot("T6", "regard de branchement"),
                         VerdictMot.MauvaisMot);
            Banc.Verifie("T12 + « boite de branchement » = le bon mot",
                         BoiteBranchementRules.JugerMot("T12", "boite de branchement"),
                         VerdictMot.LeBonMot);
            Banc.Verifie("territoire hors index : rien a confronter",
                         BoiteBranchementRules.JugerMot("T3", "boite de branchement"),
                         VerdictMot.NonControlable);
            Banc.Verifie("rien d'ecrit : rien a confronter",
                         BoiteBranchementRules.JugerMot("T7", ""),
                         VerdictMot.NonControlable);
            Banc.Verifie("un texte qui ne nomme aucun des quatre mots",
                         BoiteBranchementRules.JugerMot("T7", "l'ouvrage en limite"),
                         VerdictMot.NonControlable);

            // Le depliage d'accents ne touche QUE les lettres qu'il connait.
            Banc.Verifie("depliage de l'accent circonflexe",
                         BoiteBranchementRules.SansAccent("boîte"), "boite");
            Banc.Verifie("depliage de la cedille",
                         BoiteBranchementRules.SansAccent("façade"), "facade");
            Banc.Verifie("depliage de l'accent aigu",
                         BoiteBranchementRules.SansAccent("propriété"),
                         "propriete");
            Banc.Verifie("ce qui n'est pas accentue ne bouge pas",
                         BoiteBranchementRules.SansAccent("Brchmt"), "Brchmt");
            Banc.Verifie("chaine vide", BoiteBranchementRules.SansAccent(""), "");
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Recogniseur()
        {
            Banc.Groupe("Boite de branchement : les six noms que le recogniseur ignorait");

            Banc.Verifie("sept noms pour cet ouvrage",
                         BoiteBranchementRules.NomsDeLOuvrage.Count, 7);

            // LE TEMOIN DE LA CORRECTION : plus un seul nom non reconnu.
            Banc.Verifie("aucun des sept noms n'echappe plus au recogniseur",
                         BoiteBranchementRules.NonReconnus(
                             BoiteBranchementRules.NomsDeLOuvrage).Count, 0);

            // Nom par nom, par la voie du NOM comme par celle du type.
            Banc.Verifie("« boite de branchement » est reconnu -- T7, T12",
                         LimiteProprieteRules.EstLimite(null, "boite de branchement"), true);
            Banc.Verifie("« boîte de branchement » accentue aussi",
                         LimiteProprieteRules.EstLimite(
                             null, "Boîte de branchement Ø100"), true);
            Banc.Verifie("« regard de branchement » est reconnu -- sept territoires",
                         LimiteProprieteRules.EstLimite(null, "Regard de branchement"), true);
            Banc.Verifie("« regard de façade » est reconnu -- T6",
                         LimiteProprieteRules.EstLimite(null, "regard de façade"), true);
            Banc.Verifie("« regard de facade » sans cedille aussi",
                         LimiteProprieteRules.EstLimite(null, "regard de facade"), true);
            Banc.Verifie("« regard de limite » seul est reconnu",
                         LimiteProprieteRules.EstLimite(null, "regard de limite"), true);
            Banc.Verifie("le repere metier « Brchmt » est reconnu",
                         LimiteProprieteRules.EstLimite("Brchmt", null), true);
            Banc.Verifie("« Brchmt 1 » aussi",
                         LimiteProprieteRules.EstLimite(null, "Brchmt 1"), true);
            Banc.Verifie("l'etiquette MTEXT « B.P.E. » est reconnue",
                         LimiteProprieteRules.EstLimite(
                             null, "B.P.E. / branchement particulier a l'egout"), true);

            // Ce que le recogniseur savait DEJA reste vrai : aucune regression.
            Banc.Verifie("« RLP » en type, toujours",
                         LimiteProprieteRules.EstLimite("RLP", null), true);
            Banc.Verifie("« BPE » en type, toujours",
                         LimiteProprieteRules.EstLimite("BPE", null), true);
            Banc.Verifie("« BPE 1 » en nom, toujours",
                         LimiteProprieteRules.EstLimite(null, "BPE 1"), true);
            Banc.Verifie("« regard limite de propriete » sans « de », toujours",
                         LimiteProprieteRules.EstLimite(
                             null, "Regard limite de propriete"), true);
            Banc.Verifie("« regard-lp » en type, toujours",
                         LimiteProprieteRules.EstLimite("regard-lp", null), true);

            // ET SURTOUT : aucun faux positif nouveau. L'elargissement exige les mots
            // ENTIERS ; « Regard » ou « branchement » seuls ne suffisent pas.
            foreach (string x in new[] { "R1", "R12", "Regard", "T1", "S1", "",
                                         "regard", "branchement", "facade", "boite",
                                         "limite", "Regard de visite", "SOUSBPE",
                                         "R3 pres du BPE", "Egout", "Amont", "Aval" })
            {
                Banc.Verifie("« " + x + " » n'est toujours pas une boite",
                             LimiteProprieteRules.EstLimite(x, x), false);
            }

            // « Egout » dehors, et c'est le choix explique : il marque la fin de parcours.
            Banc.Verifie("« Egout » reste dehors",
                         LimiteProprieteRules.EstLimite("Egout", "Egout"), false);
            Banc.Verifie("« Égout » accentue reste dehors aussi",
                         LimiteProprieteRules.EstLimite(
                             "Égout", "Égout"), false);
            // Le dispositif apparie reste dehors : ce n'est pas le meme ouvrage, et le
            // motif historique l'attrapait -- faux positif ANTERIEUR, ecarte ici.
            Banc.Verifie("« dispositif de limite de propriete » n'est pas une boite",
                         LimiteProprieteRules.EstLimite(
                             null, "dispositif de limite de propriete"), false);
            Banc.Verifie("« dispositif de raccordement au reseau public » non plus",
                         LimiteProprieteRules.EstLimite(
                             null, "dispositif de raccordement au reseau public"), false);
            // Mais le mot « dispositif » PLUS LOIN dans le nom ne disqualifie pas.
            Banc.Verifie("« regard de limite de propriete avec dispositif » reste une boite",
                         LimiteProprieteRules.EstLimite(
                             null, "regard de limite de propriete avec dispositif"), true);

            // Les deux voies restent distinctes, comme LimiteProprieteRules le dit.
            Banc.Verifie("« RLP » en NOM seul n'est pas reconnu",
                         CoupeRules.EstLimiteProp(null, "RLP"), false);
            Banc.Verifie("mais en TYPE il l'est",
                         CoupeRules.EstLimiteProp("RLP", null), true);
            Banc.Verifie("et EstLimite passe la chaine aux deux",
                         LimiteProprieteRules.EstLimite("RLP", null), true);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Grille()
        {
            Banc.Groupe("Boite de branchement : deux echelles d'exclusivite qui divergent");

            Banc.Verifie("T12 a son echelle",
                         BoiteBranchementRules.EchelleDuTerritoire("T12"),
                         EchelleExclusivite.ParCote);
            Banc.Verifie("T7 suit la canonique",
                         BoiteBranchementRules.EchelleDuTerritoire("T7"),
                         EchelleExclusivite.Canonique);
            Banc.Verifie("un territoire inconnu suit la canonique",
                         BoiteBranchementRules.EchelleDuTerritoire(null),
                         EchelleExclusivite.Canonique);

            // Rien de declare : rien a confronter.
            Banc.Verifie("quatre Non : non controlable",
                         BoiteBranchementRules.JugerGrille(
                             false, false, false, false, EchelleExclusivite.Canonique),
                         VerdictGrille.NonControlable);

            // Commun aux deux echelles : absent de son cote ne peut pas fuir.
            foreach (EchelleExclusivite e in new[] { EchelleExclusivite.Canonique,
                                                     EchelleExclusivite.ParCote })
            {
                Banc.Verifie("ouvrage absent ET non etanche : refuse",
                             BoiteBranchementRules.JugerGrille(
                                 true, false, true, false, e),
                             VerdictGrille.AbsenceEtNonEtanche);
                Banc.Verifie("dispositif absent ET non etanche : refuse",
                             BoiteBranchementRules.JugerGrille(
                                 false, true, false, true, e),
                             VerdictGrille.AbsenceEtNonEtanche);
                // Et les deux ABSENCES passent sous les deux echelles.
                Banc.Verifie("les deux absences coexistent",
                             BoiteBranchementRules.JugerGrille(
                                 true, true, false, false, e),
                             VerdictGrille.Admissible);
                // Une seule declaration passe toujours.
                Banc.Verifie("ouvrage absent, seul",
                             BoiteBranchementRules.JugerGrille(
                                 true, false, false, false, e),
                             VerdictGrille.Admissible);
                Banc.Verifie("ouvrage non etanche, seul",
                             BoiteBranchementRules.JugerGrille(
                                 false, false, true, false, e),
                             VerdictGrille.Admissible);
            }

            // LA DIVERGENCE, en deux paires de temoins.
            Banc.Verifie("canonique : absence de l'un + fuite de l'AUTRE = refuse",
                         BoiteBranchementRules.JugerGrille(
                             true, false, false, true, EchelleExclusivite.Canonique),
                         VerdictGrille.AbsenceEtNonEtanche);
            Banc.Verifie("T12 : la MEME combinaison passe",
                         BoiteBranchementRules.JugerGrille(
                             true, false, false, true, EchelleExclusivite.ParCote),
                         VerdictGrille.Admissible);
            Banc.Verifie("canonique : les deux fuites ensemble = refuse",
                         BoiteBranchementRules.JugerGrille(
                             false, false, true, true, EchelleExclusivite.Canonique),
                         VerdictGrille.DeuxNonEtanches);
            Banc.Verifie("T12 : les deux fuites ensemble passent",
                         BoiteBranchementRules.JugerGrille(
                             false, false, true, true, EchelleExclusivite.ParCote),
                         VerdictGrille.Admissible);
            Banc.Verifie("canonique : dispositif absent + ouvrage qui fuit = refuse",
                         BoiteBranchementRules.JugerGrille(
                             false, true, true, false, EchelleExclusivite.Canonique),
                         VerdictGrille.AbsenceEtNonEtanche);
            Banc.Verifie("T12 : celle-la passe",
                         BoiteBranchementRules.JugerGrille(
                             false, true, true, false, EchelleExclusivite.ParCote),
                         VerdictGrille.Admissible);

            // Les noms de verdict et les explications existent pour les quatre.
            foreach (VerdictGrille v in new[] { VerdictGrille.NonControlable,
                                                VerdictGrille.Admissible,
                                                VerdictGrille.AbsenceEtNonEtanche,
                                                VerdictGrille.DeuxNonEtanches })
            {
                Banc.Verifie("« " + v + " » a un nom",
                             !string.IsNullOrEmpty(
                                 BoiteBranchementRules.NomVerdictGrille(v)), true);
                Banc.Verifie("« " + v + " » a une explication",
                             BoiteBranchementRules.Explication(
                                 v, EchelleExclusivite.Canonique).Length > 60, true);
            }
            // L'explication NOMME la source de l'echelle appliquee.
            Banc.Verifie("l'explication canonique cite questions_canoniques.md",
                         BoiteBranchementRules.Explication(
                             VerdictGrille.Admissible,
                             EchelleExclusivite.Canonique)
                         .Contains("questions_canoniques.md"), true);
            Banc.Verifie("celle de T12 cite T12",
                         BoiteBranchementRules.Explication(
                             VerdictGrille.Admissible,
                             EchelleExclusivite.ParCote).Contains("T12"), true);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Essai()
        {
            Banc.Groupe("Boite de branchement : ce que son absence fait a l'essai a l'eau");

            Banc.Verifie("aucune boite : essai non realisable",
                         BoiteBranchementRules.Faisabilite(0, true, true),
                         FaisabiliteEssai.NonRealisableFauteDOuvrage);
            Banc.Verifie("aucune boite, acces inconnu : toujours non realisable",
                         BoiteBranchementRules.Faisabilite(0, false, false),
                         FaisabiliteEssai.NonRealisableFauteDOuvrage);
            Banc.Verifie("une boite accessible : la mise en charge a son point",
                         BoiteBranchementRules.Faisabilite(1, true, true),
                         FaisabiliteEssai.Realisable);
            Banc.Verifie("une boite inaccessible : non concluant",
                         BoiteBranchementRules.Faisabilite(1, true, false),
                         FaisabiliteEssai.NonConcluantFauteDAcces);
            Banc.Verifie("une boite, acces non renseigne : non controlable",
                         BoiteBranchementRules.Faisabilite(1, false, false),
                         FaisabiliteEssai.NonControlable);
            Banc.Verifie("un compte negatif ne juge rien",
                         BoiteBranchementRules.Faisabilite(-1, true, true),
                         FaisabiliteEssai.NonControlable);
            Banc.Verifie("deux boites accessibles : realisable aussi",
                         BoiteBranchementRules.Faisabilite(2, true, true),
                         FaisabiliteEssai.Realisable);

            // Les mots de la maison, repris tels quels.
            Banc.Verifie("« Test non realisable » est le libelle de la maison",
                         BoiteBranchementRules.NomFaisabilite(
                             FaisabiliteEssai.NonRealisableFauteDOuvrage),
                         "Test non realisable");
            Banc.Verifie("le motif nomme le travail a faire, pas le defaut",
                         BoiteBranchementRules.MotifNonRealisable.Contains(
                             "permettant la mise en charge du reseau"), true);
            foreach (FaisabiliteEssai f in new[] { FaisabiliteEssai.NonControlable,
                                                   FaisabiliteEssai.Realisable,
                                                   FaisabiliteEssai.NonRealisableFauteDOuvrage,
                                                   FaisabiliteEssai.NonConcluantFauteDAcces })
            {
                Banc.Verifie("« " + f + " » a un libelle",
                             !string.IsNullOrEmpty(
                                 BoiteBranchementRules.NomFaisabilite(f)), true);
            }
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Prix()
        {
            Banc.Groupe("Boite de branchement : le prix est celui du MEME ouvrage");

            // La delegation n'est pas decorative : le banc la PROUVE sur trois valeurs.
            foreach (double r in new[] { 100.0, 700.0, 73.17 })
            {
                Banc.Verifie("revient " + r + " : meme prix que RegardBranchement",
                             BoiteBranchementRules.PrixDevisEuro(r),
                             RegardBranchementRules.PrixDevisEuro(r));
            }
            // NaN se propage, il ne devient pas zero.
            Banc.Verifie("NaN reste NaN",
                         double.IsNaN(BoiteBranchementRules.PrixDevisEuro(double.NaN)),
                         true);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Bilans()
        {
            Banc.Groupe("Boite de branchement : le bilan");

            Banc.Verifie("bilan nul", BoiteBranchementRules.Bilan(null), "Aucun bilan.");

            BilanBoite b = new BilanBoite { Ouvrages = 9, Territoire = "T7" };
            Banc.Verifie("aucune boite sur neuf ouvrages",
                         BoiteBranchementRules.Bilan(b),
                         "0 boite(s) de branchement sur 9 ouvrage(s)");

            b.Boites.Add("Brchmt");
            Banc.Verifie("une boite, nommee",
                         BoiteBranchementRules.Bilan(b),
                         "1 boite(s) de branchement sur 9 ouvrage(s) : Brchmt");

            b.NonReconnus.Add("R7 limite");
            Banc.Verifie("un nom non reconnu est dit a part",
                         BoiteBranchementRules.Bilan(b).Contains("1 nom(s) non reconnu(s)"),
                         true);

            // Au-dela de six repères, le bilan tronque et dit combien il en reste.
            BilanBoite gros = new BilanBoite { Ouvrages = 20 };
            for (int i = 1; i <= 9; i++) gros.Boites.Add("B" + i);
            Banc.Verifie("neuf boites : six vues, trois annoncees",
                         BoiteBranchementRules.Bilan(gros).Contains("et 3 autre(s)"), true);

            // NonReconnus ne retient que ce qui echappe VRAIMENT.
            Banc.Verifie("une liste nulle ne donne rien",
                         BoiteBranchementRules.NonReconnus(null).Count, 0);
            Banc.Verifie("les vides sont ignores",
                         BoiteBranchementRules.NonReconnus(
                             new[] { "", "  ", null }).Count, 0);
            List<string> nr = BoiteBranchementRules.NonReconnus(
                new[] { "boite de branchement", "Regard de visite R1", "Brchmt", "R4" });
            Banc.Verifie("deux noms sur quatre echappent", nr.Count, 2);
            Banc.Verifie("le premier est le regard de visite", nr[0], "Regard de visite R1");
            Banc.Verifie("le second est R4", nr[1], "R4");
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Textes()
        {
            Banc.Groupe("Boite de branchement : les textes et ce qu'ils recomptent");

            // Les textes qui comptent RECOMPTENT : les chiffres y sont ceux des listes.
            string sept = BoiteBranchementRules.SeptNomsUnOuvrage();
            Banc.Verifie("le texte des sept noms dit « T7, T12 »",
                         sept.Contains("T7, T12"), true);
            Banc.Verifie("il dit les treize de l'index", sept.Contains("13"), true);
            Banc.Verifie("il renvoie a LIMite et a BPE",
                         sept.Contains("COTATION LIMite") && sept.Contains("COTATION BPE"),
                         true);

            string six = BoiteBranchementRules.LeRecogniseurEnIgnoraitSix();
            Banc.Verifie("la correction annonce les sept noms", six.Contains("7"), true);
            Banc.Verifie("elle dit ce que ca coutait",
                         six.Contains("PAS COMPTEE"), true);
            Banc.Verifie("elle cite la source des deux designations de plan",
                         six.Contains("logique_metier_plan_arod.md"), true);

            string t3 = BoiteBranchementRules.T3EstDansUnBrouillon();
            Banc.Verifie("T3 est nomme", t3.Contains("T3"), true);
            Banc.Verifie("son article est cite", t3.Contains("ART. 6 GPSO"), true);
            Banc.Verifie("et son statut de brouillon aussi",
                         t3.Contains("BROUILLON A VALIDER"), true);
            Banc.Verifie("le compte y est recalcule : 14 - 13 = 1",
                         t3.Contains("il en manque 1"), true);

            foreach (string s in new[] { BoiteBranchementRules.PourquoiPasEgout,
                                         BoiteBranchementRules.LaGrilleEstAsymetrique,
                                         BoiteBranchementRules.CinqSymbolesUneGeometrie,
                                         BoiteBranchementRules.LEssaiSansSeuil,
                                         BoiteBranchementRules.LaPartieBasseExigeUneCote,
                                         BoiteBranchementRules.HorsControle,
                                         BoiteBranchementRules.PourquoiAucunDessin })
            {
                Banc.Verifie("un texte de fond fait au moins 200 signes",
                             s.Length >= 200, true);
            }

            // Les textes qui ETABLISSENT un lien le nomment.
            Banc.Verifie("l'essai renvoie au protocole absent",
                         BoiteBranchementRules.LEssaiSansSeuil.Contains(
                             "EssaisRules.ProtocoleNonSpecifie"), true);
            Banc.Verifie("la partie basse renvoie a TamponRules",
                         BoiteBranchementRules.LaPartieBasseExigeUneCote.Contains(
                             "TamponRules"), true);
            Banc.Verifie("les cinq symboles disent le mini de 160",
                         BoiteBranchementRules.CinqSymbolesUneGeometrie.Contains(
                             "160 mm"), true);

            // Les DEUX passages devenus caducs par la correction renvoient maintenant
            // ici : les temoins le verifient depuis ce cote, pour qu'un retrait du
            // renvoi fasse rougir le banc.
            Banc.Verifie("COTATION BPE dit maintenant que le delegue n'en reconnaissait"
                         + " qu'un",
                         RegardBranchementRules.QuatreNomsUnOuvrage.Contains(
                             "COMPLETE PAR COTATION BOIte"), true);
            Banc.Verifie("et il renvoie au texte qui dit lesquels",
                         RegardBranchementRules.QuatreNomsUnOuvrage.Contains(
                             "LeRecogniseurEnIgnoraitSix"), true);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Plafond()
        {
            Banc.Groupe("Boite de branchement : le plafond U+00FF du gabarit");

            List<string> textes = new List<string>
            {
                BoiteBranchementRules.SeptNomsUnOuvrage(),
                BoiteBranchementRules.LeRecogniseurEnIgnoraitSix(),
                BoiteBranchementRules.T3EstDansUnBrouillon(),
                BoiteBranchementRules.PourquoiPasEgout,
                BoiteBranchementRules.LaGrilleEstAsymetrique,
                BoiteBranchementRules.CinqSymbolesUneGeometrie,
                BoiteBranchementRules.LEssaiSansSeuil,
                BoiteBranchementRules.LaPartieBasseExigeUneCote,
                BoiteBranchementRules.HorsControle,
                BoiteBranchementRules.PourquoiAucunDessin,
                BoiteBranchementRules.MotifNonRealisable
            };
            foreach (MotDuTerritoire m in new[] { MotDuTerritoire.Indetermine,
                                                  MotDuTerritoire.RegardLimitePropriete,
                                                  MotDuTerritoire.RegardBranchement,
                                                  MotDuTerritoire.RegardFacade,
                                                  MotDuTerritoire.BoiteBranchement })
            {
                textes.Add(BoiteBranchementRules.NomDuMot(m));
            }
            foreach (VerdictGrille v in new[] { VerdictGrille.NonControlable,
                                                VerdictGrille.Admissible,
                                                VerdictGrille.AbsenceEtNonEtanche,
                                                VerdictGrille.DeuxNonEtanches })
            {
                textes.Add(BoiteBranchementRules.NomVerdictGrille(v));
                textes.Add(BoiteBranchementRules.Explication(
                    v, EchelleExclusivite.Canonique));
                textes.Add(BoiteBranchementRules.Explication(
                    v, EchelleExclusivite.ParCote));
            }
            foreach (FaisabiliteEssai f in new[] { FaisabiliteEssai.NonControlable,
                                                   FaisabiliteEssai.Realisable,
                                                   FaisabiliteEssai.NonRealisableFauteDOuvrage,
                                                   FaisabiliteEssai.NonConcluantFauteDAcces })
            {
                textes.Add(BoiteBranchementRules.NomFaisabilite(f));
            }
            foreach (TerritoireBoite t in BoiteBranchementRules.Territoires)
            {
                textes.Add(t.Code); textes.Add(t.Ept);
                textes.Add(t.Article); textes.Add(t.Titre);
                textes.Add(t.MotDuDispositif);
            }
            foreach (string n in BoiteBranchementRules.NomsDeLOuvrage) textes.Add(n);

            BilanBoite b = new BilanBoite { Ouvrages = 3, Territoire = "T7" };
            b.Boites.Add("Brchmt");
            textes.Add(BoiteBranchementRules.Bilan(b));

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
