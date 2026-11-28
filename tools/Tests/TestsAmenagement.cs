using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules;
using AutoCADExtensions.Modules.Batiment;

namespace ArodTests
{
    /// <summary>
    /// Murets, clotures et bordures. Toutes les valeurs attendues ici viennent de
    /// `data/arod-wall-config.js` (KIND_DEFAULTS, BORDURES_NF_P98302) et de
    /// `arod-elemlin-render.js` (POST_R_M, _renderCloture) : aucune n'est de mon cru.
    /// </summary>
    internal static class TestsAmenagement
    {
        internal static void Tout()
        {
            Valeurs();
            Calque();
            Poteaux();
            PoteauxCourbes();
            PoteauxRefus();
            Catalogue();
            Chemins();
        }

        private static void Valeurs()
        {
            Banc.Groupe("AmenagementRules — valeurs de l'app (KIND_DEFAULTS)");

            Banc.Verifie("muret : epaisseur", AmenagementRules.Epaisseur(NatureAmenagement.Muret), 0.20);
            Banc.Verifie("muret : hauteur", AmenagementRules.Hauteur(NatureAmenagement.Muret), 0.80);
            Banc.Verifie("muret : materiau", AmenagementRules.Materiau(NatureAmenagement.Muret), "beton");

            Banc.Verifie("cloture : epaisseur", AmenagementRules.Epaisseur(NatureAmenagement.Cloture), 0.05);
            Banc.Verifie("cloture : hauteur", AmenagementRules.Hauteur(NatureAmenagement.Cloture), 1.50);
            Banc.Verifie("cloture : materiau", AmenagementRules.Materiau(NatureAmenagement.Cloture), "grillage");

            Banc.Verifie("bordure : epaisseur", AmenagementRules.Epaisseur(NatureAmenagement.Bordure), 0.15);
            Banc.Verifie("bordure : hauteur", AmenagementRules.Hauteur(NatureAmenagement.Bordure), 0.15);

            Banc.Verifie("espacement des poteaux", AmenagementRules.EspacementPoteaux, 2.5);
            Banc.Verifie("rayon d'un poteau", AmenagementRules.RayonPoteau, 0.04);

            Banc.Verifie("libelle muret", AmenagementRules.Libelle(NatureAmenagement.Muret), "Muret");
            Banc.Verifie("libelle cloture", AmenagementRules.Libelle(NatureAmenagement.Cloture), "Clôture");
            Banc.Verifie("libelle bordure", AmenagementRules.Libelle(NatureAmenagement.Bordure), "Bordure");
        }

        private static void Calque()
        {
            Banc.Groupe("AmenagementRules.Calque — celui de l'export DXF de l'app");

            // L'app exporte deja ces trois natures sur ce calque
            // (`DXF_LAYER_AMENAGEMENT`), et il fait partie des 27 du gabarit : ce n'est
            // donc pas un calque invente.
            Banc.Verifie("calque des trois natures",
                AmenagementRules.Calque, "A800-AMENAGEMENT EXTERIEUR");
            Banc.Verifie("et il est bien du gabarit",
                CalquesArod.Existe(AmenagementRules.Calque), true);
        }

        private static void Poteaux()
        {
            Banc.Groupe("AmenagementRules.PositionsPoteaux — trace droit");

            // 10 m droits, poteaux tous les 2,5 m : 0 / 2,5 / 5 / 7,5 / 10 = CINQ poteaux.
            // Le dernier tombe pile au bout parce que 10 est un multiple de 2,5.
            double[] t = { 0, 0, 10, 0 };
            double[] p = AmenagementRules.PositionsPoteaux(t, null, 2.5, false);
            Banc.Verifie("10 m / 2,5 m -> cinq poteaux", p.Length / 2, 5);
            Banc.Verifie("1er poteau au depart", p[0], 0.0);
            Banc.Verifie("2e poteau a 2,5 m", p[2], 2.5);
            Banc.Verifie("5e poteau pile au bout", p[8], 10.0);
            Banc.Verifie("tous sur l'axe", p[1] + p[3] + p[5] + p[7] + p[9], 0.0);

            // 9 m : 0 / 2,5 / 5 / 7,5 = quatre, le reliquat de 1,5 m n'en porte pas.
            double[] t9 = { 0, 0, 9, 0 };
            double[] p9 = AmenagementRules.PositionsPoteaux(t9, null, 2.5, false);
            Banc.Verifie("9 m / 2,5 m -> quatre poteaux", p9.Length / 2, 4);
            Banc.Verifie("dernier a 7,5 m", p9[6], 7.5);

            // Les abscisses valent k x espacement EXACTEMENT, recalculees et non
            // accumulees : sur 100 m, le dernier poteau doit tomber pile a 100.
            double[] t100 = { 0, 0, 100, 0 };
            double[] p100 = AmenagementRules.PositionsPoteaux(t100, null, 0.1, false);
            Banc.Verifie("100 m / 0,1 m -> 1001 poteaux", p100.Length / 2, 1001);
            Banc.Verifie("le dernier tombe pile a 100", p100[2000], 100.0);

            // Le metrage suit le TRACE : sur un coude 3-4-5, le poteau a 5 m est a 2 m
            // sur la seconde branche, pas a 5 m du depart en vol d'oiseau.
            double[] coude = { 0, 0, 3, 0, 3, 4 };
            double[] pc = AmenagementRules.PositionsPoteaux(coude, null, 5, false);
            Banc.Verifie("coude : deux poteaux (0 et 5)", pc.Length / 2, 2);
            Banc.Verifie("coude : le 2e en x", pc[2], 3.0);
            Banc.Verifie("coude : le 2e en y", pc[3], 2.0);

            // Trace FERME : le poteau de l'abscisse totale est celui du depart, il n'est
            // pas double. 10 m fermes tous les 2,5 m -> quatre, pas cinq.
            double[] pf = AmenagementRules.PositionsPoteaux(t, null, 2.5, true);
            Banc.Verifie("ferme : le 1er poteau n'est pas double", pf.Length / 2, 4);
            Banc.Verifie("ferme : dernier a 7,5 m", pf[6], 7.5);
        }

        private static void PoteauxCourbes()
        {
            Banc.Groupe("AmenagementRules.PositionsPoteaux — sur un ARC");

            // Quart de cercle unite : sa longueur developpee vaut pi/2 = 1,5708, pas la
            // corde sqrt(2) = 1,4142. Des poteaux repartis sur la corde se resserreraient
            // dans le virage.
            double Q = Math.Sqrt(2) - 1;
            double[] arc = { 1, 0, 0, 1 };
            double[] bul = { Q };

            // Espacement = pi/4 : poteaux a 0, pi/4 et pi/2, donc TROIS.
            double[] p = AmenagementRules.PositionsPoteaux(arc, bul, Math.PI / 4, false);
            Banc.Verifie("arc : trois poteaux", p.Length / 2, 3);
            Banc.Verifie("1er poteau au depart (x)", p[0], 1.0);
            Banc.Verifie("1er poteau au depart (y)", p[1], 0.0);
            // Celui du milieu est a 45 deg sur le cercle unite — et c'est la preuve que la
            // repartition suit l'arc : sur la corde il serait en (0.5 ; 0.5).
            Banc.Verifie("poteau du milieu (x)", p[2], Math.Sqrt(2) / 2);
            Banc.Verifie("poteau du milieu (y)", p[3], Math.Sqrt(2) / 2);
            Banc.Verifie("dernier poteau a l'arrivee (x)", p[4], 0.0);
            Banc.Verifie("dernier poteau a l'arrivee (y)", p[5], 1.0);

            // Tous les poteaux restent sur le cercle unite : rayon 1 depuis l'origine.
            for (int i = 0; i + 1 < p.Length; i += 2)
            {
                Banc.Verifie($"poteau {i / 2} sur le cercle",
                    Math.Sqrt(p[i] * p[i] + p[i + 1] * p[i + 1]), 1.0);
            }
        }

        private static void PoteauxRefus()
        {
            Banc.Groupe("AmenagementRules.PositionsPoteaux — refus");

            Banc.Verifie("trace null -> aucun",
                AmenagementRules.PositionsPoteaux(null, null, 2.5, false).Length, 0);
            Banc.Verifie("un seul point -> aucun",
                AmenagementRules.PositionsPoteaux(new double[] { 0, 0 }, null, 2.5, false).Length, 0);
            Banc.Verifie("longueur nulle -> aucun",
                AmenagementRules.PositionsPoteaux(new double[] { 0, 0, 0, 0 }, null, 2.5, false).Length, 0);

            // Espacement absurde : des millions de poteaux ne sont pas une cloture, c'est
            // une saisie fautive. On rend vide plutot que de noyer le dessin.
            Banc.Verifie("espacement trop fin -> aucun",
                AmenagementRules.PositionsPoteaux(new double[] { 0, 0, 1000, 0 }, null, 0.001, false).Length, 0);

            // Espacement nul ou negatif : on retombe sur le defaut de l'app.
            double[] t = { 0, 0, 10, 0 };
            Banc.Verifie("espacement nul -> defaut 2,5 m",
                AmenagementRules.PositionsPoteaux(t, null, 0, false).Length / 2, 5);
            Banc.Verifie("espacement negatif -> defaut 2,5 m",
                AmenagementRules.PositionsPoteaux(t, null, -1, false).Length / 2, 5);
        }

        private static void Catalogue()
        {
            Banc.Groupe("AmenagementRules.Bordures — le catalogue de l'app");

            Banc.Verifie("quatorze types", AmenagementRules.Bordures.Count, 14);
            Banc.Verifie("le premier est T1", AmenagementRules.Bordures[0].Code, "T1");
            Banc.Verifie("le dernier est pierre", AmenagementRules.Bordures[13].Code, "pierre");

            TypeBordure t2 = AmenagementRules.BordureDe("T2");
            Banc.Verifie("T2 trouve", t2 != null, true);
            Banc.Verifie("T2 : epaisseur", t2.Epaisseur, 0.15);
            Banc.Verifie("T2 : hauteur", t2.Hauteur, 0.20);
            Banc.Verifie("T2 : libelle", t2.Libelle, "T2 — trottoir standard");

            // Le plus epais du catalogue, et le plus bas : deux valeurs faciles a
            // verifier a l'oeil contre `BORDURES_NF_P98302`.
            Banc.Verifie("CS4 : la plus epaisse", AmenagementRules.BordureDe("CS4").Epaisseur, 0.40);
            Banc.Verifie("A1 : la plus basse", AmenagementRules.BordureDe("A1").Hauteur, 0.08);

            Banc.Verifie("casse ignoree", AmenagementRules.BordureDe("cs1").Code, "CS1");
            Banc.Verifie("code inconnu -> null", AmenagementRules.BordureDe("Z9"), null);
            Banc.Verifie("code vide -> null", AmenagementRules.BordureDe(""), null);
            Banc.Verifie("code null -> null", AmenagementRules.BordureDe(null), null);

            // Les codes doivent etre TAPABLES dans une invite AutoCAD : ni espace, ni
            // accent, et tous distincts. Un mot-cle fautif n'est refuse qu'a l'execution.
            HashSet<string> vus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int fautifs = 0;
            foreach (TypeBordure b in AmenagementRules.Bordures)
            {
                if (b.Code.IndexOf(' ') >= 0) fautifs++;
                foreach (char c in b.Code) if (c > 127) fautifs++;
                if (!vus.Add(b.Code)) fautifs++;
            }
            Banc.Verifie("tous les codes sont tapables et distincts", fautifs, 0);
        }

        private static void Chemins()
        {
            Banc.Groupe("MurArc.LongueurChemin / PointSurChemin");

            double[] coude = { 0, 0, 3, 0, 3, 4 };
            Banc.Verifie("longueur d'un coude 3-4-5", MurArc.LongueurChemin(coude, null), 7.0);

            double x, y;
            bool plafonne;
            Banc.Verifie("point a 5 m trouve",
                MurArc.PointSurChemin(coude, null, 5, out x, out y, out plafonne), true);
            Banc.Verifie("  -> x", x, 3.0);
            Banc.Verifie("  -> y", y, 2.0);
            Banc.Verifie("  -> pas plafonne", plafonne, false);

            // Hors bornes : ramene a l'extremite, ET c'est signale — un appelant qui
            // repartit des poteaux doit savoir qu'il a depasse.
            MurArc.PointSurChemin(coude, null, 99, out x, out y, out plafonne);
            Banc.Verifie("au-dela : ramene au bout (x)", x, 3.0);
            Banc.Verifie("au-dela : ramene au bout (y)", y, 4.0);
            Banc.Verifie("au-dela : plafonne signale", plafonne, true);

            MurArc.PointSurChemin(coude, null, -5, out x, out y, out plafonne);
            Banc.Verifie("negatif : ramene au debut (x)", x, 0.0);
            Banc.Verifie("negatif : plafonne signale", plafonne, true);

            Banc.Verifie("pile au bout : pas plafonne",
                MurArc.PointSurChemin(coude, null, 7, out x, out y, out plafonne) && !plafonne, true);
            Banc.Verifie("chemin null -> faux",
                MurArc.PointSurChemin(null, null, 1, out x, out y, out plafonne), false);
            Banc.Verifie("longueur nulle -> faux",
                MurArc.PointSurChemin(new double[] { 0, 0, 0, 0 }, null, 1,
                                      out x, out y, out plafonne), false);
        }
    }
}
