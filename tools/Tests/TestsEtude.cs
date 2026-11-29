using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// Le banc de l'ETUDE JUSQU'AU BRANCHEMENT (`COTATION ETUde`).
    ///
    /// Ce passage atteste une question qui N'EXISTE PAS dans le modele canonique T1 --
    /// la demonstration de ce que TestsDefauts venait d'etablir --, ses trois
    /// orthographes, et le fait que le libelle de T10 porte une apostrophe courbe U+2019
    /// AU-DESSUS du plafond du gabarit.
    /// </summary>
    internal static class TestsEtude
    {
        internal static void Tout()
        {
            LesTrois();
            Orthographes();
            Extension();
            Verdicts();
            Autorites();
            Bilans();
            Textes();
            Plafond();
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void LesTrois()
        {
            Banc.Groupe("Etude : trois territoires, et T1 n'en est pas");

            Banc.Verifie("trois territoires la posent",
                         EtudeJusquAuBranchementRules.CombienLaPosent(), 3);
            foreach (string c in new[] { "T2", "T10", "VGP" })
            {
                Banc.Verifie("« " + c + " » la pose",
                             EtudeJusquAuBranchementRules.DemandeLEtude(c), true);
                Banc.Verifie("« " + c + " » est trouve",
                             EtudeJusquAuBranchementRules.Trouver(c) != null, true);
            }

            // T1 NE LA POSE PAS : c'est le point.
            Banc.Verifie("T1 ne la pose PAS",
                         EtudeJusquAuBranchementRules.DemandeLEtude("T1"), false);
            Banc.Verifie("et il pose autre chose a la place",
                         EtudeJusquAuBranchementRules.CeQueT1PoseALaPlace,
                         "Branchement non accessible en tout temps ?");
            // Les dix autres territoires de l'index ne la posent pas non plus.
            foreach (string c in new[] { "T1", "T4", "T5", "T6", "T7", "T8", "T9",
                                         "T11", "T12", "CPS" })
            {
                Banc.Verifie("« " + c + " » ne la pose pas",
                             EtudeJusquAuBranchementRules.DemandeLEtude(c), false);
            }
            // Trois + dix = les treize de l'index.
            Banc.Verifie("trois plus dix font les treize de l'index",
                         EtudeJusquAuBranchementRules.CombienLaPosent() + 10,
                         BoiteBranchementRules.NbDansLIndex());
            // Et les trois sont bien dans l'index.
            foreach (TerritoireEtude t in EtudeJusquAuBranchementRules.LesTroisQuiLaPosent)
            {
                Banc.Verifie("« " + t.Code + " » est dans l'index des constats",
                             BoiteBranchementRules.Trouver(t.Code) != null, true);
                Banc.Verifie("« " + t.Code + " » porte son article",
                             !string.IsNullOrEmpty(t.Article), true);
                Banc.Verifie("« " + t.Code + " » porte son libelle",
                             !string.IsNullOrEmpty(t.Libelle), true);
            }

            Banc.Verifie("un code hors des trois",
                         EtudeJusquAuBranchementRules.Trouver("T3") == null, true);
            Banc.Verifie("code vide",
                         EtudeJusquAuBranchementRules.Trouver("") == null, true);
            Banc.Verifie("code nul",
                         EtudeJusquAuBranchementRules.Trouver(null) == null, true);
            Banc.Verifie("la casse est ignoree",
                         EtudeJusquAuBranchementRules.DemandeLEtude("vgp"), true);

            // Les articles sont ceux du constat du regard de limite.
            Banc.Verifie("T2 : ARTICLE 21",
                         EtudeJusquAuBranchementRules.Trouver("T2").Article,
                         "ARTICLE 21");
            Banc.Verifie("T10 : ARTICLE 9.1",
                         EtudeJusquAuBranchementRules.Trouver("T10").Article,
                         "ARTICLE 9.1");
            Banc.Verifie("VGP : ARTICLE 9",
                         EtudeJusquAuBranchementRules.Trouver("VGP").Article, "ARTICLE 9");
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Orthographes()
        {
            Banc.Groupe("Etude : sept mots, trois orthographes, et un U+2019");

            Banc.Verifie("les trois libelles DIFFERENT",
                         EtudeJusquAuBranchementRules.LesTroisLibellesDifferent(), true);
            Banc.Verifie("mais ils disent la MEME chose",
                         EtudeJusquAuBranchementRules.LesTroisDisentLaMemeChose(), true);

            // La normalisation : minuscules, accents deplies, apostrophe courbe ramenee.
            string reference = EtudeJusquAuBranchementRules.FormeNormalisee(
                "Etude jusqu'au branchement ?");
            foreach (TerritoireEtude t in EtudeJusquAuBranchementRules.LesTroisQuiLaPosent)
            {
                Banc.Verifie("« " + t.Code + " » se normalise comme les autres",
                             EtudeJusquAuBranchementRules.FormeNormalisee(t.Libelle),
                             reference);
            }
            Banc.Verifie("la forme normalisee est bien celle attendue",
                         reference, "etude jusqu'au branchement ?");
            Banc.Verifie("l'apostrophe courbe est ramenee a la droite",
                         EtudeJusquAuBranchementRules.FormeNormalisee(
                             "jusqu’au"), "jusqu'au");
            Banc.Verifie("le E accentue est deplie",
                         EtudeJusquAuBranchementRules.FormeNormalisee(
                             "Étude"), "etude");
            Banc.Verifie("texte vide", EtudeJusquAuBranchementRules.FormeNormalisee(""),
                         "");
            Banc.Verifie("texte nul", EtudeJusquAuBranchementRules.FormeNormalisee(null),
                         "");

            // LE RELEVE EST VERBATIM : chaque orthographe est verifiee caractere pour
            // caractere, et c'est ce qui prouve la divergence.
            Banc.Verifie("T2 ecrit sans accent, apostrophe droite",
                         EtudeJusquAuBranchementRules.Trouver("T2").Libelle,
                         "Etude jusqu'au branchement ?");
            Banc.Verifie("T10 porte l'apostrophe COURBE U+2019",
                         EtudeJusquAuBranchementRules.Trouver("T10").Libelle.IndexOf(
                             '’') >= 0, true);
            Banc.Verifie("et pas l'apostrophe droite",
                         EtudeJusquAuBranchementRules.Trouver("T10").Libelle.IndexOf(
                             '\'') >= 0, false);
            Banc.Verifie("VGP porte le E accentue",
                         EtudeJusquAuBranchementRules.Trouver("VGP").Libelle.StartsWith(
                             "É"), true);
            Banc.Verifie("T2 ne le porte pas",
                         EtudeJusquAuBranchementRules.Trouver("T2").Libelle.StartsWith(
                             "E"), true);

            // L'APOSTROPHE DE T10 DEPASSE LE PLAFOND : c'est le constat.
            int maxiT10 = 0;
            foreach (char ch in EtudeJusquAuBranchementRules.Trouver("T10").Libelle)
            {
                if (ch > maxiT10) maxiT10 = ch;
            }
            Banc.Verifie("le libelle de T10 depasse U+00FF", maxiT10 > 0xFF, true);
            Banc.Verifie("et c'est exactement U+2019", maxiT10, 0x2019);
            // Les deux autres, eux, tiennent sous le plafond.
            foreach (string c in new[] { "T2", "VGP" })
            {
                int m = 0;
                foreach (char ch in EtudeJusquAuBranchementRules.Trouver(c).Libelle)
                {
                    if (ch > m) m = ch;
                }
                Banc.Verifie("« " + c + " » tient sous le plafond", m <= 0xFF, true);
            }

            // LA DESCRIPTION, elle, tient sous le plafond -- c'est son objet.
            foreach (TerritoireEtude t in EtudeJusquAuBranchementRules.LesTroisQuiLaPosent)
            {
                string d = EtudeJusquAuBranchementRules.Description(t);
                int m = 0;
                foreach (char ch in d) { if (ch > m) m = ch; }
                Banc.Verifie("la description de « " + t.Code + " » tient sous le plafond",
                             m <= 0xFF, true);
            }
            Banc.Verifie("celle de T10 nomme l'apostrophe courbe",
                         EtudeJusquAuBranchementRules.Description(
                             EtudeJusquAuBranchementRules.Trouver("T10"))
                         .Contains("COURBE U+2019"), true);
            Banc.Verifie("celle de VGP nomme l'accent",
                         EtudeJusquAuBranchementRules.Description(
                             EtudeJusquAuBranchementRules.Trouver("VGP"))
                         .Contains("AVEC le E accentue"), true);
            Banc.Verifie("celle de T2 dit droite et sans accent",
                         EtudeJusquAuBranchementRules.Description(
                             EtudeJusquAuBranchementRules.Trouver("T2"))
                         .Contains("sans accent") , true);
            Banc.Verifie("un territoire nul se decrit sans casser",
                         EtudeJusquAuBranchementRules.Description(null),
                         "libelle inconnu");
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Extension()
        {
            Banc.Groupe("Etude : jusqu'ou le DESSIN va");

            Banc.Verifie("une canalisation vers l'egout : jusqu'a l'egout",
                         EtudeJusquAuBranchementRules.Juger(1, 1, 1),
                         ExtensionDuDessin.JusquALEgout);
            Banc.Verifie("meme sans boite",
                         EtudeJusquAuBranchementRules.Juger(0, 1, 1),
                         ExtensionDuDessin.JusquALEgout);
            Banc.Verifie("un repere d'egout pose, sans canalisation : jusqu'a l'egout",
                         EtudeJusquAuBranchementRules.Juger(0, 1, 0),
                         ExtensionDuDessin.JusquALEgout);
            Banc.Verifie("une boite, aucun egout : jusqu'a la limite",
                         EtudeJusquAuBranchementRules.Juger(1, 0, 0),
                         ExtensionDuDessin.JusquALaLimite);
            Banc.Verifie("la boite PRIME le repere d'egout non raccorde",
                         EtudeJusquAuBranchementRules.Juger(1, 1, 0),
                         ExtensionDuDessin.JusquALaLimite);
            Banc.Verifie("rien du tout : en deca",
                         EtudeJusquAuBranchementRules.Juger(0, 0, 0),
                         ExtensionDuDessin.EnDeca);
            Banc.Verifie("un compte negatif ne juge rien",
                         EtudeJusquAuBranchementRules.Juger(-1, 0, 0),
                         ExtensionDuDessin.NonControlable);
            Banc.Verifie("ni un autre",
                         EtudeJusquAuBranchementRules.Juger(0, 0, -5),
                         ExtensionDuDessin.NonControlable);

            foreach (ExtensionDuDessin e in new[] { ExtensionDuDessin.NonControlable,
                                                    ExtensionDuDessin.EnDeca,
                                                    ExtensionDuDessin.JusquALaLimite,
                                                    ExtensionDuDessin.JusquALEgout })
            {
                Banc.Verifie("« " + e + " » a un nom",
                             !string.IsNullOrEmpty(
                                 EtudeJusquAuBranchementRules.NomExtension(e)), true);
                Banc.Verifie("« " + e + " » a une explication",
                             EtudeJusquAuBranchementRules.Explication(e).Length > 150,
                             true);
            }

            // LES TROIS RESERVES, chacune a sa place.
            Banc.Verifie("« jusqu'a l'egout » rappelle que le dessin n'est pas l'etude",
                         EtudeJusquAuBranchementRules.Explication(
                             ExtensionDuDessin.JusquALEgout)
                         .Contains("N'EST PAS L'ETUDE"), true);
            Banc.Verifie("et renvoie le devis au poste 2.2",
                         EtudeJusquAuBranchementRules.Explication(
                             ExtensionDuDessin.JusquALEgout).Contains("poste 2.2"), true);
            Banc.Verifie("« jusqu'a la limite » dit que c'est le cas LE PLUS COURANT",
                         EtudeJusquAuBranchementRules.Explication(
                             ExtensionDuDessin.JusquALaLimite)
                         .Contains("LE PLUS COURANT"), true);
            Banc.Verifie("et renvoie a MATerialisation",
                         EtudeJusquAuBranchementRules.Explication(
                             ExtensionDuDessin.JusquALaLimite)
                         .Contains("COTATION MATerialisation"), true);
            Banc.Verifie("« en deca » renvoie au refus de LIMite",
                         EtudeJusquAuBranchementRules.Explication(
                             ExtensionDuDessin.EnDeca).Contains("COTATION LIMite"), true);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Verdicts()
        {
            Banc.Groupe("Etude : le verdict tient compte du territoire");

            Banc.Verifie("hors des trois : non demandee",
                         EtudeJusquAuBranchementRules.Juger(
                             "T1", ExtensionDuDessin.JusquALEgout),
                         VerdictEtude.NonDemandee);
            Banc.Verifie("meme avec un dessin complet",
                         EtudeJusquAuBranchementRules.Juger(
                             "T7", ExtensionDuDessin.JusquALEgout),
                         VerdictEtude.NonDemandee);
            Banc.Verifie("l'un des trois, dessin exploitable : le dessin repond",
                         EtudeJusquAuBranchementRules.Juger(
                             "T2", ExtensionDuDessin.JusquALaLimite),
                         VerdictEtude.LeDessinRepond);
            Banc.Verifie("meme en deca, le dessin repond",
                         EtudeJusquAuBranchementRules.Juger(
                             "VGP", ExtensionDuDessin.EnDeca),
                         VerdictEtude.LeDessinRepond);
            Banc.Verifie("l'un des trois, dessin inexploitable : il se tait",
                         EtudeJusquAuBranchementRules.Juger(
                             "T10", ExtensionDuDessin.NonControlable),
                         VerdictEtude.LeDessinSeTait);
            Banc.Verifie("territoire nul : non demandee",
                         EtudeJusquAuBranchementRules.Juger(
                             null, ExtensionDuDessin.JusquALEgout),
                         VerdictEtude.NonDemandee);

            foreach (VerdictEtude v in new[] { VerdictEtude.NonDemandee,
                                               VerdictEtude.LeDessinRepond,
                                               VerdictEtude.LeDessinSeTait })
            {
                Banc.Verifie("« " + v + " » a un nom",
                             !string.IsNullOrEmpty(
                                 EtudeJusquAuBranchementRules.NomVerdict(v)), true);
            }
            Banc.Verifie("le verdict qui repond dit AUSSITOT que ce n'est pas l'etude",
                         EtudeJusquAuBranchementRules.NomVerdict(
                             VerdictEtude.LeDessinRepond)
                         .Contains("ce n'est pas l'etude"), true);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Autorites()
        {
            Banc.Groupe("Etude : quatre autorites, deux interdits de style");

            Banc.Verifie("quatre autorites relevees",
                         EtudeJusquAuBranchementRules.LesQuatreAutorites.Count, 4);
            Banc.Verifie("la premiere est le devis",
                         EtudeJusquAuBranchementRules.LesQuatreAutorites[0].Contains(
                             "DEVIS (poste 2.2)"), true);
            Banc.Verifie("la deuxieme est la section II",
                         EtudeJusquAuBranchementRules.LesQuatreAutorites[1].Contains(
                             "section II"), true);
            Banc.Verifie("la troisieme est l'interdit de la section V",
                         EtudeJusquAuBranchementRules.LesQuatreAutorites[2].Contains(
                             "INTERDIT"), true);
            Banc.Verifie("et la quatrieme est le plan, « rien de plus »",
                         EtudeJusquAuBranchementRules.LesQuatreAutorites[3].Contains(
                             "rien de plus"), true);

            Banc.Verifie("deux interdits de style",
                         EtudeJusquAuBranchementRules.LesDeuxInterditsDeStyle.Count, 2);
            Banc.Verifie("le premier interdit la description du parcours",
                         EtudeJusquAuBranchementRules.LesDeuxInterditsDeStyle[0]
                         .Contains("Ne decris pas le parcours"), true);
            Banc.Verifie("et renvoie a la section II",
                         EtudeJusquAuBranchementRules.LesDeuxInterditsDeStyle[0]
                         .Contains("II. Positionnement"), true);
            Banc.Verifie("le second interdit la phrase de l'arrivee a l'egout",
                         EtudeJusquAuBranchementRules.LesDeuxInterditsDeStyle[1]
                         .Contains("L'inspection s'est poursuivie"), true);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Bilans()
        {
            Banc.Groupe("Etude : le bilan");

            Banc.Verifie("bilan nul",
                         EtudeJusquAuBranchementRules.Bilan(null), "Aucun bilan.");

            BilanEtude b = new BilanEtude { Ouvrages = 9 };
            Banc.Verifie("rien lu : le dessin n'atteint pas la limite",
                         EtudeJusquAuBranchementRules.Bilan(b).Contains(
                             "n'atteint pas la limite"), true);
            Banc.Verifie("et les trois comptes sont donnes",
                         EtudeJusquAuBranchementRules.Bilan(b).StartsWith(
                             "0 boite(s)"), true);
            Banc.Verifie("sans territoire, aucune question n'est nommee",
                         EtudeJusquAuBranchementRules.Bilan(b).Contains(
                             "pose la question"), false);

            b.Limites = 1;
            Banc.Verifie("une boite : jusqu'a la limite",
                         EtudeJusquAuBranchementRules.Bilan(b).Contains(
                             "jusqu'a la limite"), true);

            b.Egouts = 1; b.CanauxVersEgout = 1;
            Banc.Verifie("une canalisation vers l'egout : jusqu'a l'egout",
                         EtudeJusquAuBranchementRules.Bilan(b).Contains(
                             "jusqu'a l'egout"), true);

            b.Territoire = "T10";
            Banc.Verifie("T10 : la question est nommee",
                         EtudeJusquAuBranchementRules.Bilan(b).Contains(
                             "T10 pose la question"), true);
            Banc.Verifie("et son apostrophe est DECRITE, pas imprimee",
                         EtudeJusquAuBranchementRules.Bilan(b).Contains(
                             "COURBE U+2019"), true);
            Banc.Verifie("le bilan tient donc sous le plafond",
                         LePlafondDe(EtudeJusquAuBranchementRules.Bilan(b)) <= 0xFF, true);

            b.Territoire = "T7";
            Banc.Verifie("un territoire hors des trois n'est pas nomme",
                         EtudeJusquAuBranchementRules.Bilan(b).Contains(
                             "pose la question"), false);
        }

        private static int LePlafondDe(string s)
        {
            int m = 0;
            if (s == null) return 0;
            foreach (char ch in s) { if (ch > m) m = ch; }
            return m;
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Textes()
        {
            Banc.Groupe("Etude : les textes et les renvois");

            string per = EtudeJusquAuBranchementRules.UneQuestionSurLePerimetre();
            Banc.Verifie("la nature de la question est dite",
                         per.Contains("QUESTION SUR LE PERIMETRE"), true);
            Banc.Verifie("l'absence dans le modele T1 est dite",
                         per.Contains("N'EXISTE PAS DANS LE MODELE CANONIQUE T1"), true);
            Banc.Verifie("ce que T1 pose a la place est cite",
                         per.Contains("non accessible en tout temps"), true);
            Banc.Verifie("et le renvoi a DEFauts est fait",
                         per.Contains("COTATION DEFauts"), true);
            Banc.Verifie("les trois sont recomptes", per.Contains(" 3 territoires"), true);

            string ort = EtudeJusquAuBranchementRules.SeptMotsTroisOrthographes();
            Banc.Verifie("les trois libelles sont dits differents",
                         ort.Contains("bien tous DIFFERENTS"), true);
            Banc.Verifie("et dire la meme chose une fois normalises",
                         ort.Contains("disent la MEME chose"), true);
            Banc.Verifie("les trois codes y sont",
                         ort.Contains("T2") && ort.Contains("T10")
                         && ort.Contains("VGP"), true);
            Banc.Verifie("c'est la quatrieme divergence relevee",
                         ort.Contains("quatrieme divergence"), true);
            Banc.Verifie("et le texte tient sous le plafond",
                         LePlafondDe(ort) <= 0xFF, true);

            string aut = EtudeJusquAuBranchementRules.QuatreAutoritesEtDeuxInterdits();
            Banc.Verifie("les quatre autorites sont dites",
                         aut.Contains("QUATRE AUTORITES"), true);
            Banc.Verifie("l'interdit est dit porter sur le LIEU, pas sur le fond",
                         aut.Contains("interdit de le dire LA"), true);
            Banc.Verifie("la section II est nommee avec sa source",
                         aut.Contains("sections_rapport_sources.md"), true);

            foreach (string s in new[] {
                         EtudeJusquAuBranchementRules.LApostropheDeT10DepasseLePlafond,
                         EtudeJusquAuBranchementRules.LeDessinNestPasLEtude,
                         EtudeJusquAuBranchementRules.HorsControle,
                         EtudeJusquAuBranchementRules.PourquoiAucunDessin })
            {
                Banc.Verifie("un texte de fond fait au moins 250 signes",
                             s.Length >= 250, true);
                Banc.Verifie("et tient sous le plafond", LePlafondDe(s) <= 0xFF, true);
            }
            Banc.Verifie("le constat du U+2019 refuse les DEUX mauvaises issues",
                         EtudeJusquAuBranchementRules.LApostropheDeT10DepasseLePlafond
                         .Contains("Aucune n'est prise"), true);
            Banc.Verifie("et renvoie au plafond deja rencontre",
                         EtudeJusquAuBranchementRules.LApostropheDeT10DepasseLePlafond
                         .Contains("vient du REFERENTIEL"), true);
            Banc.Verifie("l'ecart central nomme les deux recogniseurs reutilises",
                         EtudeJusquAuBranchementRules.LeDessinNestPasLEtude
                         .Contains("EstLimite")
                         && EtudeJusquAuBranchementRules.LeDessinNestPasLEtude
                            .Contains("EstEgout"), true);
            Banc.Verifie("le hors-controle renvoie a ITV et a ESSais",
                         EtudeJusquAuBranchementRules.HorsControle.Contains("COTATION ITV")
                         && EtudeJusquAuBranchementRules.HorsControle.Contains(
                             "COTATION ESSais"), true);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Plafond()
        {
            Banc.Groupe("Etude : le plafond U+00FF du gabarit");

            List<string> textes = new List<string>
            {
                EtudeJusquAuBranchementRules.UneQuestionSurLePerimetre(),
                EtudeJusquAuBranchementRules.SeptMotsTroisOrthographes(),
                EtudeJusquAuBranchementRules.QuatreAutoritesEtDeuxInterdits(),
                EtudeJusquAuBranchementRules.LApostropheDeT10DepasseLePlafond,
                EtudeJusquAuBranchementRules.LeDessinNestPasLEtude,
                EtudeJusquAuBranchementRules.HorsControle,
                EtudeJusquAuBranchementRules.PourquoiAucunDessin,
                EtudeJusquAuBranchementRules.CeQueT1PoseALaPlace
            };
            foreach (ExtensionDuDessin e in new[] { ExtensionDuDessin.NonControlable,
                                                    ExtensionDuDessin.EnDeca,
                                                    ExtensionDuDessin.JusquALaLimite,
                                                    ExtensionDuDessin.JusquALEgout })
            {
                textes.Add(EtudeJusquAuBranchementRules.NomExtension(e));
                textes.Add(EtudeJusquAuBranchementRules.Explication(e));
            }
            foreach (VerdictEtude v in new[] { VerdictEtude.NonDemandee,
                                               VerdictEtude.LeDessinRepond,
                                               VerdictEtude.LeDessinSeTait })
            {
                textes.Add(EtudeJusquAuBranchementRules.NomVerdict(v));
            }
            foreach (string x in EtudeJusquAuBranchementRules.LesQuatreAutorites)
                textes.Add(x);
            foreach (string x in EtudeJusquAuBranchementRules.LesDeuxInterditsDeStyle)
                textes.Add(x);
            foreach (TerritoireEtude t in EtudeJusquAuBranchementRules.LesTroisQuiLaPosent)
            {
                textes.Add(t.Code);
                textes.Add(t.Article);
                textes.Add(EtudeJusquAuBranchementRules.Description(t));
                // NOTE : t.Libelle n'est PAS ajoute, et c'est voulu -- celui de T10
                // depasse le plafond, et c'est pour ca que Description existe.
            }

            BilanEtude b = new BilanEtude { Ouvrages = 9, Limites = 1, Egouts = 1,
                                            CanauxVersEgout = 1, Territoire = "T10" };
            textes.Add(EtudeJusquAuBranchementRules.Bilan(b));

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
