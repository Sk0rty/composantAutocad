using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// La cotation automatique des dimensions d'ouvrage (`COTATION Regards`).
    ///
    /// Le gabarit n'a que des regards CARRES -- Regard 20x20 a 120x120, sans 90x90 et sans
    /// aucun regard rond (releve dans _trame-arod-extrait.dxf). Il n'y a donc pas de
    /// « diametre » a lire : la dimension est un cote, en centimetres.
    ///
    /// Le bareme vient de regles_conception.md §6.2, qui cite NF EN 476 via F70-I §2.7.3
    /// p.35 : DN/ID >= 1000 mm = visitables, 800 a 1000 = acces exceptionnel avec harnais.
    /// Sous 800, les sources depouillees ne disent rien.
    /// </summary>
    internal static class TestsRegardCote
    {
        internal static void Tout()
        {
            Lectures();
            Gouvernante();
            Acces();
            Catalogue();
            Textes();
            Selection();
            Bilans();
        }

        private static void Lectures()
        {
            Banc.Groupe("RegardCoteRules.Dimensions");

            double a, b;

            // Le format que RegardRules.FormatCote ecrit dans l'etiquette.
            Banc.Verifie("80x80", RegardCoteRules.Dimensions("80x80", out a, out b), true);
            Banc.Verifie("  a", a, 80.0);
            Banc.Verifie("  b", b, 80.0);

            // Le nom de bloc du gabarit : le prefixe ne gene pas.
            Banc.Verifie("Regard 100x100",
                         RegardCoteRules.Dimensions("Regard 100x100", out a, out b), true);
            Banc.Verifie("  a", a, 100.0);

            // Une saisie a la main : espaces, rectangle, virgule decimale, et le vrai
            // signe multiplier.
            Banc.Verifie("80 x 120", RegardCoteRules.Dimensions("80 x 120", out a, out b), true);
            Banc.Verifie("  a", a, 80.0);
            Banc.Verifie("  b", b, 120.0);
            Banc.Verifie("60,5x60,5",
                         RegardCoteRules.Dimensions("60,5x60,5", out a, out b), true);
            Banc.Verifie("  a", a, 60.5);
            Banc.Verifie("80×80 (U+00D7)",
                         RegardCoteRules.Dimensions("80×80", out a, out b), true);
            Banc.Verifie("  a", a, 80.0);
            Banc.Verifie("majuscule X", RegardCoteRules.Dimensions("80X80", out a, out b), true);

            // Ce qui n'est PAS lu, et pourquoi.
            Banc.Verifie("null", RegardCoteRules.Dimensions(null, out a, out b), false);
            Banc.Verifie("vide", RegardCoteRules.Dimensions("   ", out a, out b), false);
            Banc.Verifie("le tiret du gabarit", RegardCoteRules.Dimensions("-", out a, out b),
                         false);
            Banc.Verifie("un seul nombre", RegardCoteRules.Dimensions("80", out a, out b), false);

            // Un diametre : le gabarit n'a aucun regard rond, donc rien ne dit si 1000 est
            // en mm ou en cm. Le deviner serait pire que de ne rien coter.
            Banc.Verifie("un diametre n'est pas lu",
                         RegardCoteRules.Dimensions("Ø 1000", out a, out b), false);

            // Une dimension nulle ou negative n'est pas une dimension.
            Banc.Verifie("zero", RegardCoteRules.Dimensions("0x80", out a, out b), false);

            // Et les sorties sont NaN quand la lecture echoue, pas zero.
            RegardCoteRules.Dimensions("rien", out a, out b);
            Banc.Verifie("echec -> a est NaN", double.IsNaN(a), true);
            Banc.Verifie("echec -> b est NaN", double.IsNaN(b), true);
        }

        private static void Gouvernante()
        {
            Banc.Groupe("RegardCoteRules.CoteGouvernanteCm");

            // C'est la plus PETITE dimension qui decide si un homme passe. Choix raisonne,
            // pas une norme : NF EN 476 n'est pas reproduite au referentiel.
            Banc.Verifie("carre", RegardCoteRules.CoteGouvernanteCm(80, 80), 80.0);
            Banc.Verifie("rectangle, le petit cote",
                         RegardCoteRules.CoteGouvernanteCm(80, 120), 80.0);
            Banc.Verifie("et dans l'autre sens",
                         RegardCoteRules.CoteGouvernanteCm(120, 80), 80.0);
            Banc.Verifie("un seul cote connu",
                         RegardCoteRules.CoteGouvernanteCm(80, double.NaN), 80.0);
            Banc.Verifie("l'autre seul", RegardCoteRules.CoteGouvernanteCm(double.NaN, 80), 80.0);
            Banc.Verifie("aucun",
                         double.IsNaN(RegardCoteRules.CoteGouvernanteCm(double.NaN, double.NaN)),
                         true);
            Banc.Verifie("zero ne compte pas",
                         RegardCoteRules.CoteGouvernanteCm(0, 80), 80.0);
        }

        private static void Acces()
        {
            Banc.Groupe("RegardCoteRules.Acces");

            // Les deux seuils de NF EN 476, en millimetres, sur des cotes en centimetres.
            Banc.Verifie("100 cm = 1000 mm -> visitable",
                         RegardCoteRules.Acces(100, 100, true), AccesRegard.Visitable);
            Banc.Verifie("120 cm -> visitable",
                         RegardCoteRules.Acces(120, 120, true), AccesRegard.Visitable);
            Banc.Verifie("99,9 cm -> pas encore visitable",
                         RegardCoteRules.Acces(99.9, 99.9, true), AccesRegard.Harnais);
            Banc.Verifie("80 cm = 800 mm -> harnais",
                         RegardCoteRules.Acces(80, 80, true), AccesRegard.Harnais);
            Banc.Verifie("79,9 cm -> sous le bareme",
                         RegardCoteRules.Acces(79.9, 79.9, true), AccesRegard.NonQualifie);
            Banc.Verifie("60 cm -> sous le bareme",
                         RegardCoteRules.Acces(60, 60, true), AccesRegard.NonQualifie);

            // Un rectangle est juge sur son PETIT cote : un 80x200 ne devient pas
            // visitable parce qu'il est long.
            Banc.Verifie("80x200 reste le cas du harnais",
                         RegardCoteRules.Acces(80, 200, true), AccesRegard.Harnais);
            Banc.Verifie("60x120 reste sous le bareme",
                         RegardCoteRules.Acces(60, 120, true), AccesRegard.NonQualifie);

            // Le bareme ne s'applique qu'aux REGARDS de visite : F70-I §6.2 traite ceux du
            // reseau enterre. Une grille de 60x60 n'est pas un regard non visitable, c'est
            // une grille.
            Banc.Verifie("une grille est hors bareme",
                         RegardCoteRules.Acces(60, 60, false), AccesRegard.SansObjet);
            Banc.Verifie("meme grande",
                         RegardCoteRules.Acces(120, 120, false), AccesRegard.SansObjet);

            // Dimension inconnue : rien a qualifier.
            Banc.Verifie("inconnue",
                         RegardCoteRules.Acces(double.NaN, double.NaN, true),
                         AccesRegard.Inconnu);

            // Chaque acces a un nom et, sauf le cas vide, une explication.
            foreach (AccesRegard acc in (AccesRegard[])Enum.GetValues(typeof(AccesRegard)))
            {
                Banc.Verifie("l'acces " + acc + " a un nom",
                             !string.IsNullOrEmpty(RegardCoteRules.NomAcces(acc)), true);
            }
            Banc.Verifie("visitable s'explique",
                         RegardCoteRules.Explication(AccesRegard.Visitable)
                             .Contains("1000"), true);
            Banc.Verifie("le harnais dit qu'il n'est PAS visitable",
                         RegardCoteRules.Explication(AccesRegard.Harnais)
                             .Contains("pas un regard visitable"), true);
            Banc.Verifie("sous 800, les sources sont dites muettes",
                         RegardCoteRules.Explication(AccesRegard.NonQualifie)
                             .Contains("ne qualifient pas"), true);
            Banc.Verifie("et l'hors-bareme nomme F70-I",
                         RegardCoteRules.Explication(AccesRegard.SansObjet)
                             .Contains("F70-I"), true);
            Banc.Verifie("inconnu : rien a expliquer",
                         RegardCoteRules.Explication(AccesRegard.Inconnu), null);
        }

        private static void Catalogue()
        {
            Banc.Groupe("Le catalogue du gabarit face au bareme");

            // Les neuf tailles RELEVEES dans _trame-arod-extrait.dxf. Les deux seuils de
            // NF EN 476 tombent exactement entre deux d'entre elles, ce qui rend la
            // qualification immediatement lisible.
            int[] tailles = { 20, 30, 40, 50, 60, 70, 80, 100, 120 };
            AccesRegard[] attendus =
            {
                AccesRegard.NonQualifie, AccesRegard.NonQualifie, AccesRegard.NonQualifie,
                AccesRegard.NonQualifie, AccesRegard.NonQualifie, AccesRegard.NonQualifie,
                AccesRegard.Harnais, AccesRegard.Visitable, AccesRegard.Visitable
            };
            for (int i = 0; i < tailles.Length; i++)
            {
                Banc.Verifie("Regard " + tailles[i] + "x" + tailles[i],
                             RegardCoteRules.Acces(tailles[i], tailles[i], true), attendus[i]);
            }

            // Le gabarit saute de 80 a 100 : aucune taille ne tombe dans l'intervalle
            // 90-99, donc le cas du harnais est EXACTEMENT le 80x80 du gabarit.
            int harnais = 0, visitables = 0;
            foreach (int t in tailles)
            {
                AccesRegard acc = RegardCoteRules.Acces(t, t, true);
                if (acc == AccesRegard.Harnais) harnais++;
                if (acc == AccesRegard.Visitable) visitables++;
            }
            Banc.Verifie("une seule taille du gabarit demande le harnais", harnais, 1);
            Banc.Verifie("et deux sont visitables", visitables, 2);
        }

        private static void Textes()
        {
            Banc.Groupe("RegardCoteRules.FormatCote");

            Banc.Verifie("carre entier", RegardCoteRules.FormatCote(80, 80), "80x80");
            Banc.Verifie("rectangle", RegardCoteRules.FormatCote(80, 120), "80x120");
            Banc.Verifie("au dixieme", RegardCoteRules.FormatCote(60.5, 60.5), "60.5x60.5");
            Banc.Verifie("un seul cote connu -> carre",
                         RegardCoteRules.FormatCote(80, double.NaN), "80x80");
            Banc.Verifie("aucun -> null",
                         RegardCoteRules.FormatCote(double.NaN, double.NaN), null);

            Banc.Groupe("RegardCoteRules.Texte");

            // L'unite est EXPLICITE : sans elle, un « 80x80 » se lit en millimetres aussi
            // bien qu'en centimetres.
            Banc.Verifie("visitable",
                         RegardCoteRules.Texte("R1", 100, 100, true, false),
                         "R1 · 100x100 cm · visitable (NF EN 476)");
            Banc.Verifie("harnais",
                         RegardCoteRules.Texte("R2", 80, 80, true, false),
                         "R2 · 80x80 cm · harnais (NF EN 476)");

            // Sous 800 mm, la cote porte la dimension et RIEN d'autre : les sources ne
            // qualifient pas l'acces, et un « non visitable » qu'aucune source ne porte
            // n'a pas sa place sur un plan.
            Banc.Verifie("sous le bareme : la dimension seule",
                         RegardCoteRules.Texte("R3", 60, 60, true, false),
                         "R3 · 60x60 cm");

            // Une grille : la dimension, sans verdict.
            Banc.Verifie("une grille",
                         RegardCoteRules.Texte("G1", 40, 40, false, false),
                         "G1 · 40x40 cm");
            Banc.Verifie("une grande grille n'est pas visitable pour autant",
                         RegardCoteRules.Texte("G2", 120, 120, false, false),
                         "G2 · 120x120 cm");

            // La cote tiree du symbole le DIT : l'etiquette porte la cote mesuree, le
            // symbole une taille de catalogue.
            Banc.Verifie("depuis le symbole",
                         RegardCoteRules.Texte("R4", 80, 80, true, true),
                         "R4 · 80x80 cm (symbole) · harnais (NF EN 476)");

            Banc.Verifie("sans repere", RegardCoteRules.Texte("", 100, 100, true, false),
                         "100x100 cm · visitable (NF EN 476)");
            Banc.Verifie("dimension inconnue -> null",
                         RegardCoteRules.Texte("R5", double.NaN, double.NaN, true, false),
                         null);

            // Le plafond U+00FF du gabarit, sur tous les libelles.
            foreach (int t in new int[] { 20, 80, 100, 120 })
            {
                foreach (bool reg in new bool[] { true, false })
                {
                    foreach (bool sym in new bool[] { true, false })
                    {
                        string x = RegardCoteRules.Texte("R1", t, t, reg, sym);
                        if (x == null) continue;
                        int maxi = 0;
                        foreach (char c in x) if (c > maxi) maxi = c;
                        Banc.Verifie("aucun caractere au-dela de U+00FF (" + t + ")",
                                     maxi <= 0xFF, true);
                    }
                }
            }
        }

        private static void Selection()
        {
            Banc.Groupe("RegardCoteRules.ACoter");

            List<string> reperes = new List<string> { "R1", "G1", "R2" };

            // La selection est celle des cotes de profondeur, deleguee : meme question,
            // meme reponse, et la casse du repere ignoree comme dans tout le reseau.
            Banc.Verifie("les manquantes",
                         RegardCoteRules.ACoter(reperes, new List<string> { "G1" }, false).Count,
                         2);
            Banc.Verifie("toutes",
                         RegardCoteRules.ACoter(reperes, new List<string> { "G1" }, true).Count,
                         3);
            Banc.Verifie("la casse est ignoree",
                         RegardCoteRules.ACoter(reperes, new List<string> { "r2" }, false).Count,
                         2);
            Banc.Verifie("et le compte s'accorde",
                         RegardCoteRules.DejaCotees(reperes, new List<string> { "r2" }), 1);
            Banc.Verifie("temoin : c'est la meme selection que les profondeurs",
                         RegardCoteRules.ACoter(reperes, new List<string> { "r2" }, false)[0],
                         CoteProfondeurRules.ACoter(reperes, new List<string> { "r2" },
                                                     false)[0]);
        }

        private static void Bilans()
        {
            Banc.Groupe("RegardCoteRules.Bilan");

            Banc.Verifie("bilan null", RegardCoteRules.Bilan(null), null);
            Banc.Verifie("rien trouve", RegardCoteRules.Bilan(new BilanCoteRegard()),
                         "Rien a coter : aucun ouvrage repere.");

            BilanCoteRegard b = new BilanCoteRegard { Posees = 1 };
            Banc.Verifie("une seule", RegardCoteRules.Bilan(b), "1 cote posee");
            b.Posees = 5;
            Banc.Verifie("le pluriel s'accorde", RegardCoteRules.Bilan(b), "5 cotes posees");

            b = new BilanCoteRegard { Posees = 3, DepuisLeSymbole = 2, SansDimension = 1 };
            Banc.Verifie("plusieurs comptes", RegardCoteRules.Bilan(b),
                         "3 cotes posees · 2 cotees d'apres le symbole"
                         + " · 1 sans dimension lisible");

            Banc.Groupe("RegardCoteRules : les reserves");

            // La reserve du symbole n'est pas une anomalie : c'est une cote de second rang.
            Banc.Verifie("aucune cote du symbole -> rien a dire",
                         RegardCoteRules.ReserveSymbole(new BilanCoteRegard { Posees = 2 }),
                         null);
            string rs = RegardCoteRules.ReserveSymbole(
                new BilanCoteRegard { Posees = 2, DepuisLeSymbole = 1 });
            Banc.Verifie("sinon la reserve est dite", rs != null, true);
            Banc.Verifie("et elle cite FormatCote", rs.Contains("FormatCote"), true);
            Banc.Verifie("et le catalogue du gabarit", rs.Contains("neuf tailles"), true);

            // Aucune dimension du tout : c'est REGARD qui les ecrit, pas la cotation.
            string e = RegardCoteRules.Explication(new BilanCoteRegard { SansDimension = 3 });
            Banc.Verifie("aucune dimension -> renvoie a REGARD", e.Contains("REGARD"), true);
            string e2 = RegardCoteRules.Explication(
                new BilanCoteRegard { Posees = 1, SansDimension = 1 });
            Banc.Verifie("sinon : laissees sans cote",
                         e2.Contains("ne s'invente pas"), true);
            Banc.Verifie("et les deux diagnostics different", e == e2, false);
            Banc.Verifie("rien a expliquer",
                         RegardCoteRules.Explication(new BilanCoteRegard { Posees = 1 }), null);

            // L'hypothese du passage est dite, pas supposee en silence.
            Banc.Verifie("l'hypothese nomme les reperes de batiment",
                         RegardCoteRules.HypotheseEnterre.Contains("SPH"), true);
        }
    }
}
