using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// La cotation automatique des profondeurs (`COTATION Profondeurs`).
    ///
    /// Le plan porte la profondeur dans l'attribut `FILEAUREGARD` de l'etiquette, au
    /// format « Fe : 0.85 », et c'est FILEAU qui l'y ecrit. Deux trous restent : un
    /// ouvrage SANS etiquette n'a nulle part ou la porter, et un Fe ne dit pas de quel
    /// plancher il descend. `profondeurs.py` du depot arod-ecosystem documente la regle
    /// et en tire son option --cote-ssol : profondeur absolue = Fe + cote du plancher.
    /// </summary>
    internal static class TestsCoteProfondeur
    {
        internal static void Tout()
        {
            Textes();
            Arithmetique();
            Selection();
            Comptes();
            Directions();
            Bilans();
        }

        private static List<string> L(params string[] v)
        {
            return new List<string>(v);
        }

        private static void Textes()
        {
            Banc.Groupe("CoteProfondeurRules.Texte");

            // Le cas courant : le repere et le Fe, au format du gabarit.
            Banc.Verifie("Fe seul", CoteProfondeurRules.Texte("R1", 0.85, null, null, double.NaN),
                         "R1 · Fe : 0.85");

            // Deux decimales toujours, comme l'etiquette du gabarit.
            Banc.Verifie("entier cote a deux decimales",
                         CoteProfondeurRules.Texte("R2", 1.0, null, null, double.NaN),
                         "R2 · Fe : 1.00");

            // Profondeur inconnue : rien a coter, et on le dit par null.
            Banc.Verifie("NaN -> null",
                         CoteProfondeurRules.Texte("R1", double.NaN, null, null, double.NaN), null);
            Banc.Verifie("infini -> null",
                         CoteProfondeurRules.Texte("R1", double.PositiveInfinity, null, null, 0.0),
                         null);

            // Une profondeur NULLE est cotee : « fil d'eau au niveau du sol » est une
            // affirmation. C'est l'ecart assume avec CoupeRules.CoteProfondeur, qui rend
            // null a zero parce qu'il n'y avait pas de trait a tirer sur un profil.
            Banc.Verifie("zero est cote",
                         CoteProfondeurRules.Texte("R3", 0.0, null, null, double.NaN),
                         "R3 · Fe : 0.00");
            Banc.Verifie("temoin : le profil, lui, rend null a zero",
                         CoupeRules.CoteProfondeur(0.0), null);

            // Sans repere, le Fe tient seul : pas de separateur en tete.
            Banc.Verifie("sans repere", CoteProfondeurRules.Texte("", 0.85, null, null, double.NaN),
                         "Fe : 0.85");
            Banc.Verifie("repere null", CoteProfondeurRules.Texte(null, 0.85, null, null, 0.0),
                         "Fe : 0.85");

            // L'etage de REFERENCE n'ajoute rien : la profondeur absolue y EST le Fe, et
            // un second nombre identique n'apprend rien.
            Banc.Verifie("etage = reference",
                         CoteProfondeurRules.Texte("R1", 0.85, "RDC", "RDC", 0.0),
                         "R1 · Fe : 0.85");
            Banc.Verifie("etage = reference, casse differente",
                         CoteProfondeurRules.Texte("R1", 0.85, "rdc", "RDC", 0.0),
                         "R1 · Fe : 0.85");
            Banc.Verifie("decalage nul sur un autre etage",
                         CoteProfondeurRules.Texte("R1", 0.85, "Cave", "RDC", 0.0),
                         "R1 · Fe : 0.85 (Cave)");

            // Le sous-sol : la formule de --cote-ssol, 0.85 + 3.35 = 4.20.
            Banc.Verifie("sous-sol",
                         CoteProfondeurRules.Texte("R3", 0.85, "SS", "RDC", 3.35),
                         "R3 · Fe : 0.85 (SS) · prof. 4.20 m sous RDC");

            // Un etage AU-DESSUS : « au-dessus de », et non une profondeur negative, qui
            // se lirait a contresens.
            Banc.Verifie("etage superieur",
                         CoteProfondeurRules.Texte("R9", 0.85, "R+1", "RDC", -3.0),
                         "R9 · Fe : 0.85 (R+1) · prof. 2.15 m au-dessus du RDC");

            // Etage connu mais non cote : la cote dit ce qu'elle ne sait pas.
            Banc.Verifie("etage sans altitude",
                         CoteProfondeurRules.Texte("R4", 0.85, "Combles", "RDC", double.NaN),
                         "R4 · Fe : 0.85 (Combles) · altitude de Combles inconnue");

            // Pas de reference : on ne peut rapporter a rien, on garde le Fe.
            Banc.Verifie("sans reference",
                         CoteProfondeurRules.Texte("R5", 1.20, "SS", null, 3.0),
                         "R5 · Fe : 1.20");

            // Le plafond U+00FF du gabarit : rien au-dela, point median compris (0xB7).
            string t = CoteProfondeurRules.Texte("R3", 0.85, "SS", "RDC", 3.35);
            int maxi = 0;
            foreach (char c in t) if (c > maxi) maxi = c;
            Banc.Verifie("aucun caractere au-dela de U+00FF", maxi <= 0xFF, true);
        }

        private static void Arithmetique()
        {
            Banc.Groupe("CoteProfondeurRules.Decalage / Absolue");

            // Le decalage est positif vers le BAS : un plancher a 139.15 sous un RDC a
            // 142.50 est 3.35 m plus bas.
            Banc.Verifie("sous-sol", CoteProfondeurRules.Decalage(139.15, 142.50), 3.35);
            Banc.Verifie("meme niveau", CoteProfondeurRules.Decalage(142.50, 142.50), 0.0);
            Banc.Verifie("etage superieur", CoteProfondeurRules.Decalage(145.50, 142.50), -3.0);

            Banc.Verifie("etage non cote",
                         double.IsNaN(CoteProfondeurRules.Decalage(double.NaN, 142.50)), true);
            Banc.Verifie("reference non cotee",
                         double.IsNaN(CoteProfondeurRules.Decalage(139.15, double.NaN)), true);

            // La formule de --cote-ssol.
            Banc.Verifie("Fe + cote", CoteProfondeurRules.Absolue(0.85, 3.35), 4.20);
            Banc.Verifie("decalage nul", CoteProfondeurRules.Absolue(0.85, 0.0), 0.85);
            Banc.Verifie("profondeur inconnue",
                         double.IsNaN(CoteProfondeurRules.Absolue(double.NaN, 3.35)), true);
            Banc.Verifie("decalage inconnu",
                         double.IsNaN(CoteProfondeurRules.Absolue(0.85, double.NaN)), true);

            // Et le bout a bout : ce que la cote affiche est bien cette somme.
            double abs = CoteProfondeurRules.Absolue(
                1.10, CoteProfondeurRules.Decalage(139.15, 142.50));
            Banc.Verifie("bout a bout", abs, 4.45);
            Banc.Verifie("la cote affiche cette somme",
                         CoteProfondeurRules.Texte("R7", 1.10, "SS", "RDC",
                             CoteProfondeurRules.Decalage(139.15, 142.50)),
                         "R7 · Fe : 1.10 (SS) · prof. 4.45 m sous RDC");
        }

        private static void Selection()
        {
            Banc.Groupe("CoteProfondeurRules.ACoter");

            List<string> reperes = L("R1", "R2", "R3");

            List<string> manquantes = CoteProfondeurRules.ACoter(reperes, L("R2"), false);
            Banc.Verifie("deux manquantes", manquantes.Count, 2);
            Banc.Verifie("la 1re", manquantes[0], "R1");
            Banc.Verifie("la 2e", manquantes[1], "R3");

            List<string> toutes = CoteProfondeurRules.ACoter(reperes, L("R2"), true);
            Banc.Verifie("toutes reprend les trois", toutes.Count, 3);
            Banc.Verifie("l'ordre de lecture est conserve", toutes[1], "R2");

            // LA difference avec l'etiquetage des diametres : la casse est ignoree, parce
            // que la cle est un REPERE et que tout le reseau l'indexe ainsi. Sans cela le
            // meme regard recevrait deux cotes.
            Banc.Verifie("r2 est le meme ouvrage que R2",
                         CoteProfondeurRules.ACoter(reperes, L("r2"), false).Count, 2);
            Banc.Verifie("temoin : l'etiquetage des diametres, lui, distingue la casse",
                         AutoCADExtensions.Modules.Canalisations.EtiquetageRules.AEtiqueter(
                             L("1A", "1B"),
                             new List<string> { "1b" }, false).Count, 2);

            // Les blancs de bord ne font pas un second ouvrage.
            Banc.Verifie("blancs de bord", CoteProfondeurRules.ACoter(reperes, L(" R2 "), false).Count, 2);
            List<string> avecBlancs = CoteProfondeurRules.ACoter(L(" R1 ", "R2"), L(), false);
            Banc.Verifie("le repere est rendu sans blancs", avecBlancs[0], "R1");

            // Un ouvrage lu deux fois ne recoit pas deux cotes.
            Banc.Verifie("doublons ecartes",
                         CoteProfondeurRules.ACoter(L("R1", "R1", "r1"), L(), false).Count, 1);

            // Les cas vides.
            Banc.Verifie("liste nulle", CoteProfondeurRules.ACoter(null, L(), false).Count, 0);
            Banc.Verifie("deja nul", CoteProfondeurRules.ACoter(reperes, null, false).Count, 3);
            Banc.Verifie("entrees vides ecartees",
                         CoteProfondeurRules.ACoter(L("R1", "", "  ", null), L(), false).Count, 1);
        }

        private static void Comptes()
        {
            Banc.Groupe("CoteProfondeurRules.DejaCotees");

            List<string> reperes = L("R1", "R2", "R3", "R2");

            Banc.Verifie("une seule deja cotee",
                         CoteProfondeurRules.DejaCotees(reperes, L("R2")), 1);
            Banc.Verifie("la casse ne compte pas",
                         CoteProfondeurRules.DejaCotees(reperes, L("r2", "R3")), 2);
            Banc.Verifie("une cote orpheline ne compte pas",
                         CoteProfondeurRules.DejaCotees(reperes, L("R9")), 0);
            Banc.Verifie("liste nulle", CoteProfondeurRules.DejaCotees(null, L("R1")), 0);
            Banc.Verifie("deja nul", CoteProfondeurRules.DejaCotees(reperes, null), 0);

            // L'invariant : « a coter » plus « deja cotees » redonne le total DEDOUBLONNE,
            // quelle que soit la repartition. Sans lui, le bilan et le travail fait
            // parleraient de deux ensembles differents.
            string[][] repartitions = new string[][]
            {
                new string[] { },
                new string[] { "R1" },
                new string[] { "R2", "R3" },
                new string[] { "r1", "R2", "R3" }
            };
            foreach (string[] deja in repartitions)
            {
                List<string> d = new List<string>(deja);
                int total = CoteProfondeurRules.ACoter(reperes, d, false).Count
                          + CoteProfondeurRules.DejaCotees(reperes, d);
                Banc.Verifie("a coter + deja cotees = 3 (deja = " + deja.Length + ")", total, 3);
            }
        }

        private static void Directions()
        {
            Banc.Groupe("CoteProfondeurRules.DirectionLibre");

            double q = Math.PI / 2.0;

            // Rien autour : la convention de la commande, en haut a droite.
            Banc.Verifie("aucune direction occupee",
                         CoteProfondeurRules.DirectionLibre(null),
                         CoteProfondeurRules.DirectionDefaut);
            Banc.Verifie("liste vide",
                         CoteProfondeurRules.DirectionLibre(new List<double>()),
                         CoteProfondeurRules.DirectionDefaut);

            // Une seule : l'opposee. Un regard de tete a une seule canalisation.
            Banc.Verifie("une seule -> l'opposee",
                         CoteProfondeurRules.DirectionLibre(L2(0.0)), Math.PI);
            Banc.Verifie("une seule, vers le haut",
                         CoteProfondeurRules.DirectionLibre(L2(q)), 3 * q);

            // Un regard de passage, canalisations alignees : la cote part de cote.
            double perp = CoteProfondeurRules.DirectionLibre(L2(0.0, Math.PI));
            Banc.Verifie("deux opposees -> perpendiculaire", perp, q);

            // Trois branches a 120 degres : les trois vides sont egaux, et c'est le
            // premier lu qui gagne. Le piege est reel : les trois differences diffferent
            // d'un ulp, et une comparaison stricte laisserait le bruit du calcul flottant
            // choisir le cote ou la cote se pose. D'ou la comparaison a 1e-9 pres.
            double tiers = 2 * Math.PI / 3.0;
            Banc.Verifie("trois a 120 deg",
                         CoteProfondeurRules.DirectionLibre(L2(0.0, tiers, 2 * tiers)), tiers / 2.0);
            Banc.Verifie("et l'ordre d'entree n'y change rien",
                         CoteProfondeurRules.DirectionLibre(L2(2 * tiers, 0.0, tiers)), tiers / 2.0);

            // Le plus GRAND vide, et non le premier : ici le quart nord-ouest est libre.
            Banc.Verifie("le plus grand vide l'emporte",
                         CoteProfondeurRules.DirectionLibre(L2(0.0, q / 2.0, q)), q + 3 * q / 2.0);

            // Des directions confondues comptent pour une : sinon un vide NUL pourrait
            // l'emporter sur un vrai vide a la faveur de l'ordre de lecture.
            Banc.Verifie("confondues -> une seule",
                         CoteProfondeurRules.DirectionLibre(L2(0.0, 0.0, 0.0)), Math.PI);
            Banc.Verifie("un tour complet est la meme direction",
                         CoteProfondeurRules.DirectionLibre(L2(0.0, 2 * Math.PI)), Math.PI);

            // Les angles entrent dans n'importe quel ordre et n'importe quel domaine.
            Banc.Verifie("ordre indifferent",
                         CoteProfondeurRules.DirectionLibre(L2(Math.PI, 0.0)), q);
            Banc.Verifie("angle negatif",
                         CoteProfondeurRules.DirectionLibre(L2(-q)), q);
            Banc.Verifie("NaN ecarte",
                         CoteProfondeurRules.DirectionLibre(L2(double.NaN, 0.0)), Math.PI);
            Banc.Verifie("infini ecarte",
                         CoteProfondeurRules.DirectionLibre(L2(double.PositiveInfinity)),
                         CoteProfondeurRules.DirectionDefaut);

            // Le resultat est toujours dans [0, 2pi[.
            double[] essais = new double[] { -7.0, -1.0, 0.0, 1.0, 7.0, 100.0 };
            foreach (double a in essais)
            {
                double d = CoteProfondeurRules.DirectionLibre(L2(a));
                Banc.Verifie("dans [0, 2pi[ (" + a + ")",
                             d >= 0 && d < 2 * Math.PI + 1e-12, true);
            }
            Banc.Verifie("Normalise(-pi/2)", CoteProfondeurRules.Normalise(-q), 3 * q);
            Banc.Verifie("Normalise(2pi)", CoteProfondeurRules.Normalise(2 * Math.PI), 0.0);

            Banc.Groupe("CoteProfondeurRules.PointTexte");

            double tx, ty;
            CoteProfondeurRules.PointTexte(10.0, 20.0, 0.0, 1.2, out tx, out ty);
            Banc.Verifie("vers l'est, x", tx, 11.2);
            Banc.Verifie("vers l'est, y", ty, 20.0);
            CoteProfondeurRules.PointTexte(10.0, 20.0, q, 1.2, out tx, out ty);
            Banc.Verifie("vers le nord, y", ty, 21.2);

            // La distance degage le plus grand regard du gabarit (120x120, demi-diagonale
            // 0,85 m) : sans quoi la cote tomberait DANS le symbole.
            Banc.Verifie("la distance degage un Regard 120x120",
                         CoteProfondeurRules.DistanceCote > 1.2 * Math.Sqrt(2) / 2.0, true);
        }

        private static List<double> L2(params double[] v)
        {
            return new List<double>(v);
        }

        private static void Bilans()
        {
            Banc.Groupe("CoteProfondeurRules.Bilan");

            Banc.Verifie("bilan null", CoteProfondeurRules.Bilan(null), null);
            Banc.Verifie("rien trouve", CoteProfondeurRules.Bilan(new BilanCoteProfondeur()),
                         "Rien à coter : aucun ouvrage repéré.");

            // Le bilan ne dit QUE ce qui est arrive : un plan deja cote ne produit pas
            // une liste de zeros.
            BilanCoteProfondeur b = new BilanCoteProfondeur { Posees = 1 };
            Banc.Verifie("une seule posee", CoteProfondeurRules.Bilan(b), "1 cote posée");
            b.Posees = 4;
            Banc.Verifie("le pluriel s'accorde", CoteProfondeurRules.Bilan(b), "4 cotes posées");

            b = new BilanCoteProfondeur { Posees = 2, Retirees = 2, DejaCotees = 1 };
            Banc.Verifie("plusieurs comptes", CoteProfondeurRules.Bilan(b),
                         "2 cotes posées · 2 anciennes retirées · 1 déjà cotée");

            // « sans profondeur » est invariable : trois ouvrages sans profondeur, pas
            // trois profondeurs.
            b = new BilanCoteProfondeur { Posees = 1, SansProfondeur = 3 };
            Banc.Verifie("sans profondeur invariable", CoteProfondeurRules.Bilan(b),
                         "1 cote posée · 3 sans profondeur");

            b = new BilanCoteProfondeur { SansPosition = 1 };
            Banc.Verifie("sans position", CoteProfondeurRules.Bilan(b), "1 sans position");

            Banc.Groupe("CoteProfondeurRules.Explication");

            Banc.Verifie("rien a expliquer",
                         CoteProfondeurRules.Explication(new BilanCoteProfondeur { Posees = 2 }),
                         null);
            Banc.Verifie("explication null", CoteProfondeurRules.Explication(null), null);

            // Aucune profondeur du tout : c'est FILEAU qu'il faut lancer, et le dire
            // evite de chercher longtemps pourquoi rien ne se cote.
            string e = CoteProfondeurRules.Explication(
                new BilanCoteProfondeur { SansProfondeur = 4 });
            Banc.Verifie("aucune profondeur -> renvoie a FILEAU", e != null && e.Contains("FILEAU"),
                         true);
            Banc.Verifie("et dit qu'il n'y a rien a coter",
                         e.Contains("rien à coter"), true);

            // Des profondeurs existent : les autres sont seulement laissees sans cote.
            string e2 = CoteProfondeurRules.Explication(
                new BilanCoteProfondeur { Posees = 3, SansProfondeur = 1 });
            Banc.Verifie("bascule des qu'une seule est cotee",
                         e2 != null && e2.Contains("laissés sans cote"), true);
            Banc.Verifie("et l'un n'est pas l'autre", e == e2, false);

            // Une deja cotee suffit aussi a faire basculer le diagnostic.
            string e3 = CoteProfondeurRules.Explication(
                new BilanCoteProfondeur { DejaCotees = 1, SansProfondeur = 1 });
            Banc.Verifie("une deja cotee suffit", e3, e2);
        }
    }
}
