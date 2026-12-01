using System;
using AutoCADExtensions.Modules.Batiment;

namespace ArodTests
{
    /// <summary>
    /// Le CONTACT entre deux contours de mur : ce qui decide d'une fusion, donc ce qui
    /// decide d'un EFFACEMENT. Signale a l'essai : « tes fusions de mur ne sont pas
    /// bonnes ». La cause tenait en une ligne : la seule condition etait que les BOITES
    /// englobantes se touchent -- or la boite d'un mur de facade couvre tout l'etage.
    /// </summary>
    internal static class TestsMurContact
    {
        private const double M = MurFusionRules.MargeContact;   // 1 mm

        // Un mur horizontal : de (0,0) a (10,0), epaisseur 0,20.
        private static readonly double[] MurBas = { 0, -0.1, 10, -0.1, 10, 0.1, 0, 0.1 };

        internal static void Tout()
        {
            LeDefaut();
            BordABord();
            Recouvrement();
            Loin();
            Arcs();
            Primitives();
        }

        private static void LeDefaut()
        {
            Banc.Groupe("Le defaut : la boite dit oui la ou la forme dit non");

            // Un refend vertical a 9 m du mur du bas, qui ne le touche pas : il monte
            // de y = 5 a y = 9. Les BOITES se recouvrent en x, mais pas en y...
            double[] refendLoin = { 4.9, 5, 5.1, 5, 5.1, 9, 4.9, 9 };
            Banc.Verifie("boites disjointes en y : meme la boite dit non",
                MurFusionRules.BoitesSeTouchent(MurBas, refendLoin, M), false);

            // ... le cas qui comptait est celui-ci : un mur en L pose en DEUX contours.
            // La boite du contour diagonal englobe celle d'un refend qui ne le touche
            // pas. La boite dit oui, la forme dit non.
            double[] diagonale = { 0, 0, 10, 9.9, 10, 10.1, 0, 0.2 };
            double[] refendIsole = { 8, 1, 8.2, 1, 8.2, 3, 8, 3 };
            Banc.Verifie("la BOITE les declare en contact",
                MurFusionRules.BoitesSeTouchent(diagonale, refendIsole, M), true);
            Banc.Verifie("la FORME non, et c'est elle qui tranche",
                MurFusionRules.ContoursSeTouchent(diagonale, null, refendIsole, null, M), false);
        }

        private static void BordABord()
        {
            Banc.Groupe("MurFusionRules.ContoursSeTouchent — deux murs bord a bord");

            // Un refend qui arrive exactement sur la face superieure du mur du bas.
            double[] refend = { 4.9, 0.1, 5.1, 0.1, 5.1, 3, 4.9, 3 };
            Banc.Verifie("face contre face : contact",
                MurFusionRules.ContoursSeTouchent(MurBas, null, refend, null, M), true);

            // A un demi-millimetre : la marge de 1 mm doit encore les reunir, sinon
            // l'arithmetique flottante deciderait au hasard.
            double[] presque = { 4.9, 0.1005, 5.1, 0.1005, 5.1, 3, 4.9, 3 };
            Banc.Verifie("a 0,5 mm : contact",
                MurFusionRules.ContoursSeTouchent(MurBas, null, presque, null, M), true);

            // A 5 mm : non. Un jour c'etait oui pour tout le monde.
            double[] ecarte = { 4.9, 0.105, 5.1, 0.105, 5.1, 3, 4.9, 3 };
            Banc.Verifie("a 5 mm : pas de contact",
                MurFusionRules.ContoursSeTouchent(MurBas, null, ecarte, null, M), false);

            // Bout a bout, dans le prolongement.
            double[] suite = { 10, -0.1, 18, -0.1, 18, 0.1, 10, 0.1 };
            Banc.Verifie("bout a bout : contact",
                MurFusionRules.ContoursSeTouchent(MurBas, null, suite, null, M), true);
        }

        private static void Recouvrement()
        {
            Banc.Groupe("MurFusionRules.ContoursSeTouchent — recouvrement franc");

            // Un refend qui MORD dans le mur du bas : c'est le cas que la fusion doit
            // traiter, celui qui fait disparaitre le trait en travers de l'angle.
            double[] mordant = { 4.9, -0.05, 5.1, -0.05, 5.1, 3, 4.9, 3 };
            Banc.Verifie("qui mord : contact",
                MurFusionRules.ContoursSeTouchent(MurBas, null, mordant, null, M), true);

            // Entierement DEDANS, sans qu'aucun bord ne soit proche : seul le test
            // d'appartenance peut le voir.
            double[] dedans = { 4, -0.05, 6, -0.05, 6, 0.05, 4, 0.05 };
            Banc.Verifie("un contour entierement dedans : contact",
                MurFusionRules.ContoursSeTouchent(MurBas, null, dedans, null, M), true);
            Banc.Verifie("et dans l'autre sens aussi",
                MurFusionRules.ContoursSeTouchent(dedans, null, MurBas, null, M), true);

            Banc.Groupe("MurFusionRules.PointDansPolygone");
            Banc.Verifie("le centre du mur est dedans",
                MurFusionRules.PointDansPolygone(MurBas, 5, 0), true);
            Banc.Verifie("un point au-dessus est dehors",
                MurFusionRules.PointDansPolygone(MurBas, 5, 1), false);
            Banc.Verifie("un point au-dela du bout est dehors",
                MurFusionRules.PointDansPolygone(MurBas, 11, 0), false);
            Banc.Verifie("polygone nul", MurFusionRules.PointDansPolygone(null, 0, 0), false);
        }

        private static void Loin()
        {
            Banc.Groupe("MurFusionRules.ContoursSeTouchent — ce qui ne se touche pas");

            double[] ailleurs = { 40, 40, 42, 40, 42, 42, 40, 42 };
            Banc.Verifie("a trente metres : non",
                MurFusionRules.ContoursSeTouchent(MurBas, null, ailleurs, null, M), false);
            Banc.Verifie("le pre-filtre suffisait deja",
                MurFusionRules.BoitesSeTouchent(MurBas, ailleurs, M), false);

            // Deux murs paralleles separes de 1 cm : ils ne se touchent pas, et une
            // fusion les aurait reunis en un bloc plein. Ici le pre-filtre suffit --
            // leurs boites sont disjointes en y, de 1 cm. Le cas ou la boite se trompe
            // est celui de LeDefaut(), avec un contour en diagonale.
            double[] parallele = { 0, 0.11, 10, 0.11, 10, 0.31, 0, 0.31 };
            Banc.Verifie("paralleles a 1 cm : non",
                MurFusionRules.ContoursSeTouchent(MurBas, null, parallele, null, M), false);
            Banc.Verifie("leurs boites non plus ne se touchent pas",
                MurFusionRules.BoitesSeTouchent(MurBas, parallele, M), false);

            Banc.Verifie("contour nul",
                MurFusionRules.ContoursSeTouchent(null, null, MurBas, null, M), false);
            Banc.Verifie("contour vide",
                MurFusionRules.ContoursSeTouchent(new double[0], null, MurBas, null, M), false);
        }

        private static void Arcs()
        {
            Banc.Groupe("MurFusionRules.Tesseller — les arcs deviennent des cordes");

            // Un demi-disque dont l'arc passe PAR LE HAUT : (0,0) a (2,0) avec un bulge
            // NEGATIF -- le sens direct ferait plonger l'arc sous l'axe, et c'est le
            // banc qui me l'a rappele. Centre (1,0), rayon 1, sommet en (1,1).
            double[] demi = { 0, 0, 2, 0 };
            double[] bul = { -1.0, 0.0 };
            double[] droit = MurFusionRules.Tesseller(demi, null, 0.001);
            Banc.Verifie("sans bulge, le contour est recopie", droit.Length, 4);

            double[] courbe = MurFusionRules.Tesseller(demi, bul, 0.001);
            Banc.Verifie("avec un arc, il y a plus de points", courbe.Length > 4, true);

            // Le controle qui compte : tous les points de l'arc sont sur le cercle de
            // centre (1,0) et de rayon 1, a mieux que la fleche demandee.
            double pire = 0;
            for (int i = 0; i + 1 < courbe.Length; i += 2)
            {
                double dx = courbe[i] - 1.0, dy = courbe[i + 1];
                double r = Math.Sqrt(dx * dx + dy * dy);
                // Le second sommet du contour ferme le diametre : il est sur le cercle
                // lui aussi, donc le controle vaut pour tous.
                pire = Math.Max(pire, Math.Abs(r - 1.0));
            }
            Banc.Verifie("tous les points sont sur le cercle", pire < 1e-9, true);

            // Une fleche plus large demande moins de cordes.
            double[] grossier = MurFusionRules.Tesseller(demi, bul, 0.1);
            Banc.Verifie("une fleche plus large coute moins de points",
                grossier.Length < courbe.Length, true);

            Banc.Groupe("ContoursSeTouchent — avec un mur courbe");
            // Un petit carre pose sur le haut du demi-disque, en (1 ; 1).
            double[] dessus = { 0.9, 1.0, 1.1, 1.0, 1.1, 1.5, 0.9, 1.5 };
            Banc.Verifie("pose sur la courbe : contact",
                MurFusionRules.ContoursSeTouchent(demi, bul, dessus, null, M), true);
            // Le piege que le banc a attrape : la boite des SOMMETS du demi-disque est
            // plate (y = 0), le carre est a y = 1, et un pre-filtre sur les sommets
            // bruts les declarait disjoints. C'est le contour TESSELLE qui est encadre.
            Banc.Verifie("la boite des sommets bruts, elle, les separe",
                MurFusionRules.BoitesSeTouchent(demi, dessus, M), false);
            Banc.Verifie("celle du contour tessele les reunit",
                MurFusionRules.BoitesSeTouchent(
                    MurFusionRules.Tesseller(demi, bul, M / 4.0), dessus, M), true);
            // Le meme carre, mais a 1 cm au-dessus.
            double[] auDessus = { 0.9, 1.01, 1.1, 1.01, 1.1, 1.5, 0.9, 1.5 };
            Banc.Verifie("a 1 cm de la courbe : pas de contact",
                MurFusionRules.ContoursSeTouchent(demi, bul, auDessus, null, M), false);
            // Si l'arc etait pris pour sa CORDE, le carre serait a 1 m du mur et le
            // contact d'avant aurait ete manque : c'est ce que la tessellation evite.
            Banc.Verifie("la corde seule aurait manque le contact",
                MurFusionRules.ContoursSeTouchent(demi, null, dessus, null, M), false);
        }

        private static void Primitives()
        {
            Banc.Groupe("MurFusionRules.DistancePointSegment");
            Banc.Verifie("au milieu",
                Math.Round(MurFusionRules.DistancePointSegment(5, 3, 0, 0, 10, 0), 9), 3.0);
            Banc.Verifie("au-dela du bout, c'est le bout qui compte",
                Math.Round(MurFusionRules.DistancePointSegment(13, 4, 0, 0, 10, 0), 9), 5.0);
            Banc.Verifie("sur le segment",
                Math.Round(MurFusionRules.DistancePointSegment(5, 0, 0, 0, 10, 0), 9), 0.0);
            Banc.Verifie("segment degenere : distance au point",
                Math.Round(MurFusionRules.DistancePointSegment(3, 4, 0, 0, 0, 0), 9), 5.0);

            Banc.Groupe("MurFusionRules.DistanceSegments");
            Banc.Verifie("deux segments qui se croisent : zero",
                MurFusionRules.DistanceSegments(0, 0, 10, 0, 5, -5, 5, 5), 0.0);
            Banc.Verifie("paralleles a 2 m",
                Math.Round(MurFusionRules.DistanceSegments(0, 0, 10, 0, 0, 2, 10, 2), 9), 2.0);
            Banc.Verifie("en T, le pied touche",
                Math.Round(MurFusionRules.DistanceSegments(0, 0, 10, 0, 5, 0, 5, 5), 9), 0.0);
            Banc.Verifie("bout a bout",
                Math.Round(MurFusionRules.DistanceSegments(0, 0, 10, 0, 10, 0, 20, 0), 9), 0.0);
            Banc.Verifie("en diagonale",
                Math.Round(MurFusionRules.DistanceSegments(0, 0, 1, 0, 3, 4, 4, 4), 9), 
                Math.Round(Math.Sqrt(4 + 16), 9));
        }
    }
}
