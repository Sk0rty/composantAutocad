using System;
using AutoCADExtensions.Modules.Batiment;

namespace ArodTests
{
    /// <summary>
    /// L'ACCROCHAGE DE JONCTION, repris de ce que font les logiciels de batiment : un mur
    /// se raccorde par son AXE, pas par ses faces. Demande a l'essai : « inspire-toi des
    /// autres logiciels qui arrivent a dessiner des murs ».
    /// </summary>
    internal static class TestsMurJonction
    {
        // Un mur existant de 0,20 m d'epaisseur, d'axe horizontal de (0,0) a (10,0).
        private static readonly double[] AxeExistant = { 0, 0, 10, 0 };
        private const double Largeur = 0.20;

        internal static void Tout()
        {
            Projection();
            DansLeCorps();
            Dehors();
            QuandNePasAccrocher();
            SurUnMurFusionne();
            Temoins();
        }

        private static void Projection()
        {
            Banc.Groupe("MurJonctionRules.PointLePlusProche — sur l'axe, pas sur un sommet");
            double qx, qy, d;
            Banc.Verifie("au-dessus du milieu",
                MurJonctionRules.PointLePlusProche(AxeExistant, null, 5, 0.07,
                                                   out qx, out qy, out d), true);
            Banc.Verifie("x projete", Math.Round(qx, 9), 5.0);
            Banc.Verifie("y projete", Math.Round(qy, 9), 0.0);
            Banc.Verifie("distance", Math.Round(d, 9), 0.07);

            // Au-dela du bout, c'est le bout qui repond : un axe ne se prolonge pas tout
            // seul a l'infini.
            MurJonctionRules.PointLePlusProche(AxeExistant, null, 12, 0, out qx, out qy, out d);
            Banc.Verifie("au-dela du bout, x", Math.Round(qx, 9), 10.0);
            Banc.Verifie("au-dela du bout, distance", Math.Round(d, 9), 2.0);

            // Un axe en L : le point le plus proche peut etre sur le second segment.
            double[] enL = { 0, 0, 10, 0, 10, 10 };
            MurJonctionRules.PointLePlusProche(enL, null, 9.95, 5, out qx, out qy, out d);
            Banc.Verifie("sur le second segment, x", Math.Round(qx, 9), 10.0);
            Banc.Verifie("sur le second segment, y", Math.Round(qy, 9), 5.0);

            Banc.Verifie("axe nul",
                MurJonctionRules.PointLePlusProche(null, null, 0, 0, out qx, out qy, out d),
                false);
            Banc.Verifie("un seul point n'est pas un axe",
                MurJonctionRules.PointLePlusProche(new double[] { 1, 1 }, null, 0, 0,
                                                   out qx, out qy, out d), false);
        }

        private static void DansLeCorps()
        {
            Banc.Groupe("MurJonctionRules.Accroche — le bout tombe DANS la matiere");
            double qx, qy;

            // Pile sur la face superieure (y = +0,10) : c'est le cas courant, le clic
            // accroche a la face du mur existant. Il doit rejoindre l'axe.
            Banc.Verifie("sur la face",
                MurJonctionRules.Accroche(5, 0.10, AxeExistant, null, Largeur, out qx, out qy),
                true);
            Banc.Verifie("et il rejoint l'axe", Math.Round(qy, 9), 0.0);
            Banc.Verifie("sans bouger en x", Math.Round(qx, 9), 5.0);

            Banc.Verifie("dans la matiere",
                MurJonctionRules.Accroche(5, 0.04, AxeExistant, null, Largeur, out qx, out qy),
                true);
            Banc.Verifie("sur l'axe lui-meme",
                MurJonctionRules.Accroche(5, 0, AxeExistant, null, Largeur, out qx, out qy),
                true);
            Banc.Verifie("de l'autre cote aussi",
                MurJonctionRules.Accroche(5, -0.10, AxeExistant, null, Largeur, out qx, out qy),
                true);
            // Le millimetre de contact : un clic a 1 mm DEHORS compte encore.
            Banc.Verifie("a 1 mm dehors",
                MurJonctionRules.Accroche(5, 0.101, AxeExistant, null, Largeur, out qx, out qy),
                true);

            Banc.Groupe("MurJonctionRules.Deplacement — de combien le bout a bouge");
            Banc.Verifie("d'une demi-largeur",
                Math.Round(MurJonctionRules.Deplacement(5, 0.10, 5, 0), 9), 0.10);
            Banc.Verifie("de rien quand il y etait deja",
                MurJonctionRules.Deplacement(5, 0, 5, 0), 0.0);
        }

        private static void Dehors()
        {
            Banc.Groupe("MurJonctionRules.Accroche — ce qui n'est PAS une jonction");
            double qx, qy;

            // A 2 cm au-dessus de la face : le bout est dehors. Ce n'est pas une
            // jonction, c'est un mur qui s'arrete a cote, et le deplacer trahirait le
            // releve.
            Banc.Verifie("2 cm au-dessus de la face",
                MurJonctionRules.Accroche(5, 0.12, AxeExistant, null, Largeur, out qx, out qy),
                false);
            Banc.Verifie("un metre plus haut",
                MurJonctionRules.Accroche(5, 1.0, AxeExistant, null, Largeur, out qx, out qy),
                false);
            Banc.Verifie("au-dela du bout du mur",
                MurJonctionRules.Accroche(12, 0, AxeExistant, null, Largeur, out qx, out qy),
                false);
            Banc.Verifie("largeur nulle : aucun corps, aucune jonction",
                MurJonctionRules.Accroche(5, 0, AxeExistant, null, 0, out qx, out qy), false);

            // La distance de nettoyage SUIT l'epaisseur : un mur plus epais attrape de
            // plus loin, et c'est juste -- son corps est plus large.
            Banc.Verifie("un mur de 0,50 attrape a 0,24",
                MurJonctionRules.Accroche(5, 0.24, AxeExistant, null, 0.50, out qx, out qy),
                true);
            Banc.Verifie("mais pas a 0,30",
                MurJonctionRules.Accroche(5, 0.30, AxeExistant, null, 0.50, out qx, out qy),
                false);
        }

        private static void QuandNePasAccrocher()
        {
            Banc.Groupe("MurJonctionRules.CherchelaJonction — un tracé fermé n'a pas de bout");
            Banc.Verifie("un L ouvert",
                MurJonctionRules.CherchelaJonction(new double[] { 0, 0, 4, 0, 4, 4 }), true);
            Banc.Verifie("un carre ferme",
                MurJonctionRules.CherchelaJonction(
                    new double[] { 0, 0, 4, 0, 4, 4, 0, 4, 0, 0 }), false);
            Banc.Verifie("rien", MurJonctionRules.CherchelaJonction(null), false);

            Banc.Groupe("MurJonctionRules.IndicesDesBouts — les deux seuls points deplacables");
            int[] bouts = MurJonctionRules.IndicesDesBouts(new double[] { 0, 0, 4, 0, 4, 4 });
            Banc.Verifie("deux bouts", bouts.Length, 2);
            Banc.Verifie("le premier", bouts[0], 0);
            Banc.Verifie("le dernier", bouts[1], 2);
            // Le sommet intermediaire n'y est pas : un mur qui LONGE un autre mur ne
            // doit pas se faire aspirer par lui.
            Banc.Verifie("l'intermediaire n'y est pas", Array.IndexOf(bouts, 1), -1);
            Banc.Verifie("trace vide", MurJonctionRules.IndicesDesBouts(null).Length, 0);
        }

        /// <summary>
        /// L'accrochage sur un mur FUSIONNE, qui n'a plus d'axe. C'est ce qui faisait
        /// que « sur le deuxieme mur et les murs suivants tu ne fusionnes plus » : la
        /// jonction ne voyait plus le mur fusionne, le bout restait ou le clic etait
        /// tombe, et les deux corps ne se touchaient pas.
        /// </summary>
        private static void SurUnMurFusionne()
        {
            Banc.Groupe("MurJonctionRules.AccrocheSurContour — l'axe a une demi-largeur");

            // Le contour d'un mur horizontal de 0,20, sans axe : (0,-0.1) a (10,0.1).
            double[] contour = { 0, -0.1, 10, -0.1, 10, 0.1, 0, 0.1 };
            double qx, qy;

            // Un point pose sur la face superieure : l'axe est 0,10 plus bas.
            Banc.Verifie("sur la face du haut",
                MurJonctionRules.AccrocheSurContour(5, 0.1, contour, null, 0.20,
                                                    out qx, out qy), true);
            Banc.Verifie("x inchange", Math.Round(qx, 9), 5.0);
            Banc.Verifie("y sur l'axe", Math.Round(qy, 9), 0.0);

            // Un point dans la matiere, plus pres de la face du bas.
            Banc.Verifie("dans la matiere, cote bas",
                MurJonctionRules.AccrocheSurContour(5, -0.07, contour, null, 0.20,
                                                    out qx, out qy), true);
            Banc.Verifie("il remonte sur l'axe", Math.Round(qy, 9), 0.0);

            // Hors de la matiere : pas de jonction.
            Banc.Verifie("2 cm au-dessus de la face",
                MurJonctionRules.AccrocheSurContour(5, 0.12, contour, null, 0.20,
                                                    out qx, out qy), false);
            Banc.Verifie("loin au-dessus",
                MurJonctionRules.AccrocheSurContour(5, 3, contour, null, 0.20,
                                                    out qx, out qy), false);
            Banc.Verifie("au-dela du bout",
                MurJonctionRules.AccrocheSurContour(12, 0, contour, null, 0.20,
                                                    out qx, out qy), false);

            // Un contour en L, comme en rend une fusion : l'accrochage suit la face la
            // plus proche, pas un axe qui n'existe plus.
            double[] enL = { 0, -0.1, 10, -0.1, 10, 5, 9.8, 5, 9.8, 0.1, 0, 0.1 };
            Banc.Verifie("sur la branche verticale du L",
                MurJonctionRules.AccrocheSurContour(9.8, 3, enL, null, 0.20,
                                                    out qx, out qy), true);
            Banc.Verifie("l'axe est 0,10 a droite", Math.Round(qx, 9), 9.9);
            Banc.Verifie("et la hauteur ne bouge pas", Math.Round(qy, 9), 3.0);

            Banc.Verifie("contour nul",
                MurJonctionRules.AccrocheSurContour(0, 0, null, null, 0.2, out qx, out qy),
                false);
            Banc.Verifie("largeur nulle",
                MurJonctionRules.AccrocheSurContour(5, 0, contour, null, 0, out qx, out qy),
                false);

            Banc.Groupe("MurJonctionRules — le temoin du mur fusionne");
            Banc.Verifie("il dit qu'un mur fusionne n'a plus d'axe",
                MurJonctionRules.UnMurFusionneNAPlusDAxe().Contains("N'A PLUS D'AXE"), true);
            Banc.Verifie("et ou l'axe se retrouve",
                MurJonctionRules.UnMurFusionneNAPlusDAxe().Contains("DEMI-LARGEUR"), true);
        }

        private static void Temoins()
        {
            Banc.Groupe("MurJonctionRules — d'ou vient la regle");
            Banc.Verifie("elle dit que le raccord se fait par l'axe",
                MurJonctionRules.PourquoiParLAxe().Contains("PAR SON AXE"), true);
            Banc.Verifie("et nomme ce que font les autres logiciels",
                MurJonctionRules.PourquoiParLAxe().Contains("wall cleanup"), true);
            Banc.Verifie("la distance est une mesure, pas un reglage",
                MurJonctionRules.LaDistanceEstUneMesure().Contains("DEMI-LARGEUR"), true);
            // Une seule marge de contact dans le module du batiment.
            Banc.Verifie("la marge est celle de la fusion",
                MurJonctionRules.MargeContact, MurFusionRules.MargeContact);

            Banc.Groupe("MurJonctionRules — plafond U+00FF du gabarit");
            string[] produits =
            {
                MurJonctionRules.PourquoiParLAxe(),
                MurJonctionRules.LaDistanceEstUneMesure()
            };
            int maxi = 0;
            foreach (string s in produits)
                foreach (char c in s ?? string.Empty)
                    if (c > maxi) maxi = c;
            Banc.Verifie("aucun caractere au-dela de U+00FF", maxi <= 0xFF, true);
        }
    }
}
