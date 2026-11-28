using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// Les regles des ouvrages carres (REGARD, GRILLE) et la numerotation des reperes,
    /// qui sert aussi a TE et SIPHON.
    /// </summary>
    internal static class TestsRegard
    {
        // Les NEUF tailles reellement presentes dans le gabarit : ni 90, ni 110.
        private static readonly int[] TaillesRegard = { 20, 30, 40, 50, 60, 70, 80, 100, 120 };
        // Les QUATRE tailles de grille : pas de 20x20, malgre l'etiquette interne du bloc.
        private static readonly int[] TaillesGrille = { 30, 40, 50, 60 };

        internal static void Tout()
        {
            Tailles();
            NomsDeBlocs();
            Reperes();
            Etiquettes();
        }

        private static void Tailles()
        {
            Banc.Groupe("RegardRules.TailleRegard — la plus petite taille >= la cote");
            Banc.Verifie("cote 15", RegardRules.TailleRegard(15, TaillesRegard), 20);
            Banc.Verifie("cote 20", RegardRules.TailleRegard(20, TaillesRegard), 20);
            Banc.Verifie("cote 45", RegardRules.TailleRegard(45, TaillesRegard), 50);
            Banc.Verifie("cote 60", RegardRules.TailleRegard(60, TaillesRegard), 60);
            // 90 n'existe pas chez les « Regard NxN » : on monte a 100.
            Banc.Verifie("cote 90 -> 100", RegardRules.TailleRegard(90, TaillesRegard), 100);
            Banc.Verifie("cote 120", RegardRules.TailleRegard(120, TaillesRegard), 120);
            Banc.Verifie("cote 130 plafonne", RegardRules.TailleRegard(130, TaillesRegard), 120);

            Banc.Groupe("RegardRules.EstPlafonne");
            Banc.Verifie("cote 120", RegardRules.EstPlafonne(120, TaillesRegard), false);
            Banc.Verifie("cote 121", RegardRules.EstPlafonne(121, TaillesRegard), true);

            Banc.Groupe("RegardRules.TailleRegard — famille grille, 4 tailles");
            Banc.Verifie("cote 25 -> 30", RegardRules.TailleRegard(25, TaillesGrille), 30);
            Banc.Verifie("cote 40",       RegardRules.TailleRegard(40, TaillesGrille), 40);
            Banc.Verifie("cote 70 plafonne", RegardRules.TailleRegard(70, TaillesGrille), 60);
            Banc.Verifie("aucune taille -> null", RegardRules.TailleRegard(40, new int[0]), null);
        }

        private static void NomsDeBlocs()
        {
            Banc.Groupe("RegardRules.NomBloc / TailleDepuisNomBloc — par famille");
            Banc.Verifie("regard 60",  RegardRules.NomBloc(60), "Regard 60x60");
            Banc.Verifie("grille 40",  RegardRules.NomBloc(40, "Grille"), "Grille 40x40");

            Banc.Verifie("lecture regard", RegardRules.TailleDepuisNomBloc("Regard 60x60"), 60);
            Banc.Verifie("lecture grille", RegardRules.TailleDepuisNomBloc("Grille 40x40", "Grille"), 40);

            // Le piege : un bloc d'une AUTRE famille ne doit pas etre lu comme une taille,
            // sinon REGARD proposerait des tailles de grille et inversement.
            Banc.Verifie("« Regard 60x60 » n'est pas une grille",
                RegardRules.TailleDepuisNomBloc("Regard 60x60", "Grille"), null);
            Banc.Verifie("« Grille 40x40 » n'est pas un regard",
                RegardRules.TailleDepuisNomBloc("Grille 40x40"), null);
            Banc.Verifie("« R01Carre » n'est pas une taille",
                RegardRules.TailleDepuisNomBloc("R01Carre"), null);
            Banc.Verifie("« G01grille » n'est pas une taille",
                RegardRules.TailleDepuisNomBloc("G01grille", "Grille"), null);
            Banc.Verifie("« txtRegard » n'est pas une taille",
                RegardRules.TailleDepuisNomBloc("txtRegard"), null);
            Banc.Verifie("non carre refuse",
                RegardRules.TailleDepuisNomBloc("Regard 60x40"), null);
        }

        private static void Reperes()
        {
            Banc.Groupe("RegardRules.PremiereLigneNue — les etiquettes REELLES du gabarit");
            // Sans ca, l'auto-increment ne trouve jamais rien sur un plan existant.
            Banc.Verifie("MTEXT multi-ligne du gabarit",
                RegardRules.PremiereLigneNue("\\pxql;R1\\P\\pq*;120x120\\P\\pql;Fe : 0.85"), "R1");
            Banc.Verifie("sans code inline",
                RegardRules.PremiereLigneNue("R2\\P60x60\\PFe : 1.10"), "R2");
            Banc.Verifie("etiquette une ligne",
                RegardRules.PremiereLigneNue("R13 - 30x30 Fe : 0.65"), "R13 - 30x30 Fe : 0.65");
            Banc.Verifie("grille", RegardRules.PremiereLigneNue("G1\\P\\pxql;40x40\\PFe : 0.00"), "G1");

            Banc.Groupe("RegardRules.RepereSuivant — plan melange R/G/C/T/SPH");
            string[] plan = {
                "\\pxql;R1\\P120x120\\PFe : 0.85",
                "R2\\P60x60\\PFe : 1.10",
                "G1\\P\\pxql;40x40\\PFe : 0.00",
                "C1", "SPH", "SPH1", "T1",
                "T13 - 30x30 Fe : 0.65",
                "FONTE 125", "EP FØ100"
            };
            // Chaque famille compte la sienne et IGNORE les autres.
            Banc.Verifie("prefixe R",   RegardRules.RepereSuivant(plan, "R"),   "R3");
            Banc.Verifie("prefixe G",   RegardRules.RepereSuivant(plan, "G"),   "G2");
            Banc.Verifie("prefixe C",   RegardRules.RepereSuivant(plan, "C"),   "C2");
            Banc.Verifie("prefixe T",   RegardRules.RepereSuivant(plan, "T"),   "T14");
            Banc.Verifie("prefixe SPH", RegardRules.RepereSuivant(plan, "SPH"), "SPH2");

            Banc.Groupe("RegardRules.RepereSuivant — padding et cas limites");
            Banc.Verifie("plan vide",        RegardRules.RepereSuivant(new string[0], "R"), "R01");
            Banc.Verifie("T sur plan vide",  RegardRules.RepereSuivant(new string[0], "T"), "T01");
            Banc.Verifie("largeur 1",        RegardRules.RepereSuivant(new[] { "T1", "T9" }, "T"), "T10");
            Banc.Verifie("largeur 2",        RegardRules.RepereSuivant(new[] { "T01", "T02" }, "T"), "T03");
            Banc.Verifie("largeur dominante",RegardRules.RepereSuivant(new[] { "T1", "T01", "T02" }, "T"), "T03");
            // « SPH » nu est ce qu'ecrit le gabarit : ce n'est PAS un numero.
            Banc.Verifie("code nu ignore",   RegardRules.RepereSuivant(new[] { "SPH" }, "SPH"), "SPH01");
            // Un prefixe court ne doit pas capter un prefixe long, ni l'inverse.
            Banc.Verifie("S ne capte pas SPH1", RegardRules.RepereSuivant(new[] { "SPH1" }, "S"), "S01");
            Banc.Verifie("T ne capte pas SPH1", RegardRules.RepereSuivant(new[] { "SPH1" }, "T"), "T01");
            Banc.Verifie("SPH ne capte pas T1", RegardRules.RepereSuivant(new[] { "T1" }, "SPH"), "SPH01");
            Banc.Verifie("un nom de bloc n'est pas un repere",
                RegardRules.RepereSuivant(new[] { "TxtF125" }, "T"), "T01");
            Banc.Verifie("T123 lu en entier", RegardRules.RepereSuivant(new[] { "T123" }, "T"), "T124");
            Banc.Verifie("null tolere",       RegardRules.RepereSuivant(null, "R"), "R01");
        }

        private static void Etiquettes()
        {
            Banc.Groupe("RegardRules.Etiquette — 3 lignes, « Fe : » que profondeurs.py lit");
            Banc.Verifie("avec fil d'eau",
                RegardRules.Etiquette("R3", 60, "0.85"), "R3\\P60x60\\PFe : 0.85");
            Banc.Verifie("sans fil d'eau",
                RegardRules.Etiquette("R3", 60, ""), "R3\\P60x60");
            // La cote ECRITE est celle saisie, pas la taille du bloc : cote 45 -> bloc 50,
            // etiquette 45x45, comme un Ø 200 prend le bloc 150 et s'ecrit FØ200.
            Banc.Verifie("cote saisie, pas taille de bloc",
                RegardRules.Etiquette("R1", 45, "1.20"), "R1\\P45x45\\PFe : 1.20");

            Banc.Groupe("RegardRules.FormatCote — rend la PAIRE « NxN », pas un nombre");
            Banc.Verifie("cote entiere",  RegardRules.FormatCote(60), "60x60");
            Banc.Verifie("cote decimale", RegardRules.FormatCote(62.5), "62.5x62.5");
            Banc.Verifie("arrondi au dixieme", RegardRules.FormatCote(62.54), "62.5x62.5");

            Banc.Groupe("RegardRules.FormatFilEau — rend « Fe : x.xx », prefixe compris");
            // Le prefixe fait partie du format : c'est « Fe : » que profondeurs.py cherche.
            Banc.Verifie("virgule acceptee",     RegardRules.FormatFilEau("0,85"), "Fe : 0.85");
            Banc.Verifie("point conserve",       RegardRules.FormatFilEau("1.20"), "Fe : 1.20");
            Banc.Verifie("toujours 2 decimales", RegardRules.FormatFilEau("  0.9  "), "Fe : 0.90");
            Banc.Verifie("rien saisi -> null",   RegardRules.FormatFilEau(""), null);
            Banc.Verifie("pas un nombre -> null",RegardRules.FormatFilEau("abc"), null);


            Banc.Groupe("RegardRules.EtatsVisibiliteCandidats — on essaie, on ne devine pas");
            string[] etats = RegardRules.EtatsVisibiliteCandidats(50);
            Banc.Verifie("3 orthographes essayees", etats.Length, 3);
            Banc.Verifie("la 1re est le cote en cm", etats[0], "50");

            Banc.Groupe("RegardRules.ValeursEtiquette — les 3 attributs de txtRegard");
            Dictionary<string, string> v = RegardRules.ValeursEtiquette(
                "R4", 80, "1.35", "NOM", "DIMENSIONREGARD", "FILEAUREGARD", "-");
            Banc.Verifie("NOM",             v["NOM"], "R4");
            Banc.Verifie("DIMENSIONREGARD", v["DIMENSIONREGARD"], "80x80");
            Banc.Verifie("FILEAUREGARD",    v["FILEAUREGARD"], "Fe : 1.35");

            Dictionary<string, string> sans = RegardRules.ValeursEtiquette(
                "R5", 60, "", "NOM", "DIMENSIONREGARD", "FILEAUREGARD", "-");
            // Fil d'eau inconnu -> le defaut du gabarit, « - », pas une valeur inventee.
            Banc.Verifie("fil d'eau inconnu -> « - »", sans["FILEAUREGARD"], "-");
        }
    }
}
