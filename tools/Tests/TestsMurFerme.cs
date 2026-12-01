using System;
using AutoCADExtensions.Modules.Batiment;

namespace ArodTests
{
    /// <summary>
    /// La FERMETURE d'un mur. Signale a l'essai : « tu sembles avoir du mal a fermer les
    /// murs » -- et la copie d'ecran montrait, au point de depart du trace, une pointe
    /// emoussee avec une encoche au lieu d'un angle propre.
    ///
    /// La cause : [F]ermer ajoute le premier point a la fin, puis le contour etait
    /// construit comme un trace OUVERT. Le sommet de la couture recevait donc deux
    /// BOUCHONS droits au lieu d'un onglet.
    /// </summary>
    internal static class TestsMurFerme
    {
        // Un carre de 4 m de cote, parcouru dans le sens direct, referme sur son depart.
        private static readonly double[] Carre =
            { 0, 0, 4, 0, 4, 4, 0, 4, 0, 0 };

        internal static void Tout()
        {
            Detection();
            Decalage();
            Anneaux();
            LeDefautCorrige();
            Refus();
        }

        private static void Detection()
        {
            Banc.Groupe("MurRules.TraceFerme — le trace revient-il a son depart");
            Banc.Verifie("un carre referme", MurRules.TraceFerme(Carre), true);
            Banc.Verifie("un L ouvert",
                MurRules.TraceFerme(new double[] { 0, 0, 4, 0, 4, 4 }), false);
            // La tolerance de saisie, pas plus : un ecart d'un demi-millimetre ferme.
            Banc.Verifie("a 0,5 mm pres, c'est ferme",
                MurRules.TraceFerme(new double[] { 0, 0, 4, 0, 4, 4, 0, 4, 0, 0.0005 }), true);
            Banc.Verifie("a 5 mm, ce ne l'est plus",
                MurRules.TraceFerme(new double[] { 0, 0, 4, 0, 4, 4, 0, 4, 0, 0.005 }), false);
            // Deux points qui se repetent ne font pas un tour.
            Banc.Verifie("un aller-retour n'est pas un tour",
                MurRules.TraceFerme(new double[] { 0, 0, 4, 0, 0, 0 }), false);
            Banc.Verifie("trace nul", MurRules.TraceFerme(null), false);
        }

        private static void Decalage()
        {
            Banc.Groupe("MurRules.DecalerTraceFermee — l'onglet A TOUS les sommets");

            // Carre direct, decalage +0,10 : le cote « + » est la GAUCHE du trace, donc
            // l'interieur. Les quatre sommets reculent de 0,10 en x et en y.
            double[] dedans = MurRules.DecalerTraceFermee(Carre, 0.10);
            Banc.Verifie("quatre sommets, sans repetition du premier", dedans.Length / 2, 4);
            Banc.Verifie("sommet 0 x", Math.Round(dedans[0], 9), 0.10);
            Banc.Verifie("sommet 0 y", Math.Round(dedans[1], 9), 0.10);
            Banc.Verifie("sommet 1 x", Math.Round(dedans[2], 9), 3.90);
            Banc.Verifie("sommet 1 y", Math.Round(dedans[3], 9), 0.10);
            Banc.Verifie("sommet 2 x", Math.Round(dedans[4], 9), 3.90);
            Banc.Verifie("sommet 2 y", Math.Round(dedans[5], 9), 3.90);
            Banc.Verifie("sommet 3 x", Math.Round(dedans[6], 9), 0.10);
            Banc.Verifie("sommet 3 y", Math.Round(dedans[7], 9), 3.90);

            // LE POINT DU CORRECTIF : le sommet 0 est l'onglet entre le DERNIER segment
            // et le premier. Decale simplement, il vaudrait (0 ; 0,10) -- sur la face du
            // premier segment seulement, et la couture se verrait.
            Banc.Verifie("le sommet de la couture est bien mitre, pas decale simple",
                Math.Round(dedans[0], 9) != 0.0, true);

            double[] dehors = MurRules.DecalerTraceFermee(Carre, -0.10);
            Banc.Verifie("de l'autre cote, le carre grandit", Math.Round(dehors[0], 9), -0.10);
            Banc.Verifie("et son sommet oppose aussi", Math.Round(dehors[4], 9), 4.10);

            Banc.Groupe("MurRules.DecalerTraceFermee — l'aire suit le cote");
            // Le trace est direct (aire > 0) : la gauche est l'interieur, donc l'anneau
            // « + » a une aire PLUS PETITE. C'est ce qui permet de nommer les deux faces.
            Banc.Verifie("aire du trace", Math.Round(MurRules.AirePolygone(Carre), 9), 16.0);
            Banc.Verifie("l'anneau gauche est plus petit",
                Math.Round(Math.Abs(MurRules.AirePolygone(dedans)), 6), 14.44);
            Banc.Verifie("l'anneau droit est plus grand",
                Math.Round(Math.Abs(MurRules.AirePolygone(dehors)), 6), 17.64);

            Banc.Groupe("MurRules.DecalerTraceFermee — ce qu'elle refuse");
            Banc.Verifie("trace nul", MurRules.DecalerTraceFermee(null, 0.1), null);
            Banc.Verifie("deux segments ne font pas un anneau",
                MurRules.DecalerTraceFermee(new double[] { 0, 0, 1, 0, 0, 0 }, 0.1), null);
            Banc.Verifie("segment degenere",
                MurRules.DecalerTraceFermee(new double[] { 0, 0, 0, 0, 4, 4, 0, 4, 0, 0 }, 0.1),
                null);
        }

        private static void Anneaux()
        {
            Banc.Groupe("MurRules.ContourFerme — l'exterieur entoure l'interieur");

            MurRules.AnneauxFermes a = MurRules.ContourFerme(Carre, null, 0.20);
            Banc.Verifie("deux anneaux rendus", a != null, true);
            Banc.Verifie("quatre sommets dehors", a.Exterieur.NbPoints, 4);
            Banc.Verifie("quatre sommets dedans", a.Interieur.NbPoints, 4);

            double aireDehors = Math.Abs(MurRules.AirePolygone(a.Exterieur.Pts));
            double aireDedans = Math.Abs(MurRules.AirePolygone(a.Interieur.Pts));
            Banc.Verifie("l'exterieur est le plus grand", aireDehors > aireDedans, true);
            Banc.Verifie("aire exterieure (4,2 x 4,2)", Math.Round(aireDehors, 6), 17.64);
            Banc.Verifie("aire interieure (3,8 x 3,8)", Math.Round(aireDedans, 6), 14.44);

            // L'aire de la MATIERE : le perimetre moyen par l'epaisseur. Pour un carre de
            // 4 m d'axe et 0,20 d'epaisseur : 4 x 4 x 0,20 = 3,20 m2.
            Banc.Verifie("la matiere entre les deux", Math.Round(aireDehors - aireDedans, 6), 3.20);

            // Le SENS DE PARCOURS ne doit rien changer : un carre trace a l'envers rend
            // le meme couple d'anneaux.
            double[] inverse = { 0, 0, 0, 4, 4, 4, 4, 0, 0, 0 };
            MurRules.AnneauxFermes b = MurRules.ContourFerme(inverse, null, 0.20);
            Banc.Verifie("trace inverse : deux anneaux aussi", b != null, true);
            Banc.Verifie("meme aire exterieure",
                Math.Round(Math.Abs(MurRules.AirePolygone(b.Exterieur.Pts)), 6),
                Math.Round(aireDehors, 6));
            Banc.Verifie("meme aire interieure",
                Math.Round(Math.Abs(MurRules.AirePolygone(b.Interieur.Pts)), 6),
                Math.Round(aireDedans, 6));

            Banc.Groupe("MurRules.ContourFerme — les bulges sont nuls et complets");
            Banc.Verifie("un bulge par sommet dehors",
                a.Exterieur.Bulges.Length, a.Exterieur.NbPoints);
            Banc.Verifie("un bulge par sommet dedans",
                a.Interieur.Bulges.Length, a.Interieur.NbPoints);
            double maxi = 0;
            foreach (double v in a.Exterieur.Bulges) maxi = Math.Max(maxi, Math.Abs(v));
            Banc.Verifie("tous nuls", maxi, 0.0);
        }

        private static void LeDefautCorrige()
        {
            Banc.Groupe("La couture : ce que l'ancien contour laissait, et ce qui le remplace");

            // L'ANCIEN chemin, celui qui a produit la pointe emoussee : le contour d'un
            // trace ferme traite comme OUVERT. Il existe toujours -- c'est le chemin des
            // murs ouverts -- et on l'interroge ici pour montrer la difference.
            Chemin ouvert = MurRules.ContourTronconArc(Carre, null, 0.20);
            Banc.Verifie("le contour ouvert existe toujours", ouvert != null, true);
            // Cinq points d'axe, deux faces : dix sommets, dont les deux bouchons de la
            // couture -- ce sont eux qui se voyaient.
            Banc.Verifie("il porte dix sommets, bouchons compris", ouvert.NbPoints, 10);

            MurRules.AnneauxFermes ferme = MurRules.ContourFerme(Carre, null, 0.20);
            Banc.Verifie("le contour ferme en porte quatre par anneau",
                ferme.Exterieur.NbPoints, 4);

            // LA PREUVE EST DANS LA FORME, pas dans l'aire : l'encoche de la couture
            // ne change presque rien a l'aire -- je l'ai cru, le banc m'a repris --,
            // mais elle change le COIN, et c'est ce qui se voyait a l'ecran.
            //
            // Le carre d'axe part de (0 ; 0). Sur la face interieure, le coin attendu
            // est (0,10 ; 0,10). Le contour OUVERT ne l'a pas : il porte a la place les
            // deux bouts de bouchon (0 ; 0,10) et (0,10 ; 0) -- le coin est coupe, et
            // c'est exactement la pointe emoussee de la copie d'ecran.
            Banc.Verifie("l'ancien contour porte le bout du premier bouchon",
                Contient(ouvert.Pts, 0.0, 0.10), true);
            Banc.Verifie("et le bout du dernier", Contient(ouvert.Pts, 0.10, 0.0), true);
            Banc.Verifie("mais PAS le coin interieur",
                Contient(ouvert.Pts, 0.10, 0.10), false);

            Banc.Verifie("l'anneau interieur, lui, porte le coin",
                Contient(ferme.Interieur.Pts, 0.10, 0.10), true);
            Banc.Verifie("et aucun bout de bouchon",
                Contient(ferme.Interieur.Pts, 0.0, 0.10)
                || Contient(ferme.Interieur.Pts, 0.10, 0.0), false);
            // Le meme controle dehors : le coin exterieur est (-0,10 ; -0,10).
            Banc.Verifie("l'anneau exterieur porte le sien",
                Contient(ferme.Exterieur.Pts, -0.10, -0.10), true);

            // L'aire, elle, vaut bien celle de la matiere -- et c'est l'ancien contour
            // qui s'en approchait aussi : raison de plus pour ne pas s'y fier.
            double aireMatiere = Math.Abs(MurRules.AirePolygone(ferme.Exterieur.Pts))
                               - Math.Abs(MurRules.AirePolygone(ferme.Interieur.Pts));
            Banc.Verifie("la matiere vaut 3,20 m2", Math.Round(aireMatiere, 6), 3.20);
        }

        /// <summary>Ce point est-il un sommet du contour, au dixieme de millimetre ?</summary>
        private static bool Contient(double[] plat, double x, double y)
        {
            for (int i = 0; i + 1 < plat.Length; i += 2)
            {
                if (Math.Abs(plat[i] - x) < 1e-4 && Math.Abs(plat[i + 1] - y) < 1e-4)
                    return true;
            }
            return false;
        }

        private static void Refus()
        {
            Banc.Groupe("MurRules.ContourFerme — ce qu'elle refuse, et le dit par un null");
            Banc.Verifie("un trace ouvert",
                MurRules.ContourFerme(new double[] { 0, 0, 4, 0, 4, 4 }, null, 0.2), null);
            Banc.Verifie("largeur nulle", MurRules.ContourFerme(Carre, null, 0), null);
            Banc.Verifie("largeur negative", MurRules.ContourFerme(Carre, null, -0.2), null);
            // Un anneau COURBE n'est pas traite : l'appelant garde le contour ouvert et
            // le dit, plutot que de dessiner un decalage faux.
            Banc.Verifie("un arc dans l'anneau",
                MurRules.ContourFerme(Carre, new double[] { 0, 0.5, 0, 0 }, 0.2), null);
            // Un bulge nul partout n'est pas un arc : il doit passer.
            Banc.Verifie("des bulges tous nuls passent",
                MurRules.ContourFerme(Carre, new double[] { 0, 0, 0, 0 }, 0.2) != null, true);
        }
    }
}
