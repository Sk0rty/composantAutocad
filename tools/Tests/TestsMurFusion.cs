using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Batiment;

namespace ArodTests
{
    /// <summary>
    /// Le banc de la FUSION des murs.
    ///
    /// Deux choses s'y mesurent. La règle — qui fusionne avec qui — et le RECHAÎNAGE,
    /// qui est la seule part de géométrie que le code fait lui-même : l'union booléenne
    /// est rendue par AutoCAD sous forme d'arêtes en vrac, et il faut les remettre bout
    /// à bout pour reposer une polyligne. Un rechaînage faux donnerait un mur ouvert,
    /// donc il se mesure ici.
    /// </summary>
    internal static class TestsMurFusion
    {
        internal static void Tout()
        {
            LaRegle();
            LesBoites();
            LesCandidats();
            LeChainage();
            LesArcs();
            LeRecollageComplet();
            Plafond();
        }

        /// <summary>
        /// LE GARDE-FOU QUI MANQUAIT : on n'efface que si le remplacement est prouve
        /// COMPLET. ChainerBoucles marque une arete comme prise des qu'elle l'essaie ;
        /// quand une chaine ne se referme pas, elle est abandonnee mais ses aretes
        /// restent prises, et elles ne reparaissent dans aucune boucle. La fusion
        /// posait alors ce qu'elle avait et effacait TOUS les contours d'origine : les
        /// murs traverses par un nouveau mur disparaissaient.
        /// </summary>
        private static void LeRecollageComplet()
        {
            Banc.Groupe("MurFusionRules.AretesUtilisees — les indices sont signes");
            List<List<int>> deux = new List<List<int>>
            {
                new List<int> { 1, 2, 3 },
                new List<int> { -4, 5 }
            };
            Banc.Verifie("cinq aretes employees", MurFusionRules.AretesUtilisees(deux), 5);
            Banc.Verifie("le signe ne cree pas de doublon",
                MurFusionRules.AretesUtilisees(new List<List<int>>
                    { new List<int> { 1, -1, 2 } }), 2);
            Banc.Verifie("aucune boucle", MurFusionRules.AretesUtilisees(null), 0);
            Banc.Verifie("une boucle vide",
                MurFusionRules.AretesUtilisees(new List<List<int>> { new List<int>() }), 0);

            Banc.Groupe("MurFusionRules.RecollageComplet — on n'efface pas a l'aveugle");

            // Un carre : quatre aretes, une boucle qui les prend toutes.
            List<double[]> carre = new List<double[]>
            {
                new double[] { 0, 0, 4, 0, 0 },
                new double[] { 4, 0, 4, 4, 0 },
                new double[] { 4, 4, 0, 4, 0 },
                new double[] { 0, 4, 0, 0, 0 }
            };
            List<List<int>> boucles = MurFusionRules.ChainerBoucles(
                carre, MurFusionRules.MargeContact);
            Banc.Verifie("une boucle", boucles.Count, 1);
            Banc.Verifie("et le recollage est complet",
                MurFusionRules.RecollageComplet(carre, boucles), true);

            // Le carre PLUS une arete qui ne mene nulle part : la chaine qui la prend
            // ne se referme pas, l'arete est consommee pour rien.
            List<double[]> avecOrpheline = new List<double[]>(carre)
            {
                new double[] { 10, 10, 12, 12, 0 }
            };
            List<List<int>> b2 = MurFusionRules.ChainerBoucles(
                avecOrpheline, MurFusionRules.MargeContact);
            Banc.Verifie("la boucle du carre est quand meme trouvee", b2.Count, 1);
            Banc.Verifie("mais une arete reste sur le carreau",
                MurFusionRules.AretesUtilisees(b2) < 5, true);
            Banc.Verifie("donc le recollage est INCOMPLET",
                MurFusionRules.RecollageComplet(avecOrpheline, b2), false);

            Banc.Verifie("aucune arete : rien a recoller, donc rien a effacer",
                MurFusionRules.RecollageComplet(new List<double[]>(), boucles), false);
            Banc.Verifie("aretes nulles",
                MurFusionRules.RecollageComplet(null, boucles), false);

            Banc.Groupe("MurFusionRules — le temoin de la regle");
            Banc.Verifie("il dit la regle",
                MurFusionRules.OnNEffaceQueSiLeRemplacementEstComplet()
                    .Contains("PROUVE COMPLET"), true);
            Banc.Verifie("et ce qu'elle a coute",
                MurFusionRules.OnNEffaceQueSiLeRemplacementEstComplet()
                    .Contains("murs traverses"), true);
        }

        // ── Qui fusionne avec qui ────────────────────────────────────────────────
        private static void LaRegle()
        {
            Banc.Groupe("Fusion : la regle des types");

            Banc.Verifie("sous-sol avec sous-sol",
                         MurFusionRules.PeutFusionner(WallType.Basement,
                                                      WallType.Basement), true);
            Banc.Verifie("RDC avec RDC",
                         MurFusionRules.PeutFusionner(WallType.GroundFloor,
                                                      WallType.GroundFloor), true);
            Banc.Verifie("cloison avec cloison",
                         MurFusionRules.PeutFusionner(WallType.Partition,
                                                      WallType.Partition), true);
            Banc.Verifie("muret avec muret",
                         MurFusionRules.PeutFusionner(WallType.Muret,
                                                      WallType.Muret), true);
            // Et JAMAIS entre types : ni le calque, ni la hachure, ni la hauteur.
            Banc.Verifie("cloison dans un mur de RDC : jamais",
                         MurFusionRules.PeutFusionner(WallType.Partition,
                                                      WallType.GroundFloor), false);
            Banc.Verifie("sous-sol avec RDC : jamais",
                         MurFusionRules.PeutFusionner(WallType.Basement,
                                                      WallType.GroundFloor), false);
            Banc.Verifie("muret avec cloison : jamais",
                         MurFusionRules.PeutFusionner(WallType.Muret,
                                                      WallType.Partition), false);
        }

        // ── Les boites ───────────────────────────────────────────────────────────
        private static void LesBoites()
        {
            Banc.Groupe("Fusion : les boites englobantes");

            double[] carre = { 0, 0, 2, 0, 2, 2, 0, 2 };
            double x0, y0, x1, y1;
            Banc.Verifie("une boite se calcule",
                         MurFusionRules.Boite(carre, out x0, out y0, out x1, out y1),
                         true);
            Banc.Verifie("   x0", x0, 0.0);
            Banc.Verifie("   x1", x1, 2.0);

            Banc.Verifie("un contour vide n'a pas de boite",
                         MurFusionRules.Boite(new double[0], out x0, out y0,
                                              out x1, out y1), false);
            Banc.Verifie("null non plus",
                         MurFusionRules.Boite(null, out x0, out y0, out x1, out y1),
                         false);
            // NaN n'est pas une position : la boite est refusee, pas devinee.
            Banc.Verifie("une coordonnee NaN refuse la boite",
                         MurFusionRules.Boite(new[] { 0.0, 0.0, double.NaN, 1.0 },
                                              out x0, out y0, out x1, out y1), false);

            double[] voisin = { 2, 0, 4, 0, 4, 2, 2, 2 };   // bord a bord
            double[] loin = { 10, 10, 12, 10, 12, 12, 10, 12 };
            Banc.Verifie("deux carres bord a bord se touchent",
                         MurFusionRules.BoitesSeTouchent(carre, voisin,
                             MurFusionRules.MargeContact), true);
            Banc.Verifie("deux carres eloignes, non",
                         MurFusionRules.BoitesSeTouchent(carre, loin,
                             MurFusionRules.MargeContact), false);
            // Un cheveu d'ecart : la marge de contact existe pour ca.
            double[] presque = { 2.0005, 0, 4, 0, 4, 2, 2.0005, 2 };
            Banc.Verifie("un demi-millimetre d'ecart se touche encore",
                         MurFusionRules.BoitesSeTouchent(carre, presque,
                             MurFusionRules.MargeContact), true);
            Banc.Verifie("la marge vaut 1 mm", MurFusionRules.MargeContact, 0.001);
        }

        // ── Les candidats ────────────────────────────────────────────────────────
        private static void LesCandidats()
        {
            Banc.Groupe("Fusion : les candidats deja au dessin");

            double[] pose = { 0, 0, 2, 0, 2, 2, 0, 2 };
            List<WallType> types = new List<WallType>
            {
                WallType.GroundFloor,   // 0 : meme type, touche      -> retenu
                WallType.Partition,     // 1 : autre type, touche     -> ecarte
                WallType.GroundFloor,   // 2 : meme type, loin        -> ecarte
                WallType.GroundFloor    // 3 : meme type, touche      -> retenu
            };
            List<double[]> boites = new List<double[]>
            {
                new double[] { 2, 0, 4, 0, 4, 2, 2, 2 },
                new double[] { 2, 0, 4, 0, 4, 2, 2, 2 },
                new double[] { 50, 50, 52, 50, 52, 52, 50, 52 },
                new double[] { -2, 0, 0, 0, 0, 2, -2, 2 }
            };
            List<int> retenus = MurFusionRules.Candidats(WallType.GroundFloor, pose,
                                                         types, boites);
            Banc.Verifie("deux candidats retenus", retenus.Count, 2);
            Banc.Verifie("le voisin de meme type", retenus.Contains(0), true);
            Banc.Verifie("la cloison est ecartee", retenus.Contains(1), false);
            Banc.Verifie("le mur lointain aussi", retenus.Contains(2), false);
            Banc.Verifie("et le voisin de gauche est pris", retenus.Contains(3), true);
            Banc.Verifie("des listes nulles ne cassent rien",
                         MurFusionRules.Candidats(WallType.Basement, pose, null,
                                                  null).Count, 0);
        }

        // ── Le rechainage ────────────────────────────────────────────────────────
        private static void LeChainage()
        {
            Banc.Groupe("Fusion : recoller ce que l'union rend");

            // Un carre, en DESORDRE et avec des sens inverses -- c'est exactement ce
            // qu'un Explode de region rend.
            List<double[]> carre = new List<double[]>
            {
                new double[] { 2, 2, 2, 0, 0 },   // droite, a l'envers
                new double[] { 0, 0, 2, 0, 0 },   // bas, a l'endroit
                new double[] { 0, 2, 0, 0, 0 },   // gauche, a l'envers
                new double[] { 2, 2, 0, 2, 0 }    // haut
            };
            List<List<int>> boucles = MurFusionRules.ChainerBoucles(carre, 1e-9);
            Banc.Verifie("une seule boucle", boucles.Count, 1);
            Banc.Verifie("et elle prend les quatre aretes", boucles[0].Count, 4);

            // La boucle se referme vraiment : le depart de la premiere arete est le
            // point d'arrivee de la derniere.
            double x, y;
            MurFusionRules.DepartOriente(carre, boucles[0][0], out x, out y);
            double xf, yf;
            MurFusionRules.DepartOriente(carre, boucles[0][boucles[0].Count - 1],
                                         out xf, out yf);
            Banc.Verifie("le depart est un sommet du carre",
                         (x == 0 || x == 2) && (y == 0 || y == 2), true);
            Banc.Verifie("la derniere arete part d'un sommet aussi",
                         (xf == 0 || xf == 2) && (yf == 0 || yf == 2), true);

            // DEUX carres disjoints : deux boucles, et aucune arete partagee.
            List<double[]> deux = new List<double[]>(carre);
            deux.Add(new double[] { 10, 10, 12, 10, 0 });
            deux.Add(new double[] { 12, 10, 12, 12, 0 });
            deux.Add(new double[] { 12, 12, 10, 12, 0 });
            deux.Add(new double[] { 10, 12, 10, 10, 0 });
            List<List<int>> d = MurFusionRules.ChainerBoucles(deux, 1e-9);
            Banc.Verifie("deux boucles pour deux carres", d.Count, 2);
            Banc.Verifie("quatre aretes chacune",
                         d[0].Count == 4 && d[1].Count == 4, true);

            // Une chaine OUVERTE est abandonnee : un contour ouvert n'est pas un mur.
            List<double[]> ouverte = new List<double[]>
            {
                new double[] { 0, 0, 2, 0, 0 },
                new double[] { 2, 0, 2, 2, 0 }
            };
            Banc.Verifie("une chaine ouverte ne rend aucune boucle",
                         MurFusionRules.ChainerBoucles(ouverte, 1e-9).Count, 0);

            Banc.Verifie("aucune arete : aucune boucle",
                         MurFusionRules.ChainerBoucles(new List<double[]>(), 1e-9).Count,
                         0);
            Banc.Verifie("null non plus",
                         MurFusionRules.ChainerBoucles(null, 1e-9).Count, 0);

            // Une arete illisible est ignoree au lieu de casser le chainage.
            List<double[]> sale = new List<double[]>(carre);
            sale.Insert(2, new double[] { double.NaN, 0, 1, 1, 0 });
            Banc.Verifie("une arete NaN n'empeche pas la boucle",
                         MurFusionRules.ChainerBoucles(sale, 1e-9).Count, 1);
        }

        // ── Les arcs ─────────────────────────────────────────────────────────────
        private static void LesArcs()
        {
            Banc.Groupe("Fusion : le bulge d'une arete retournee");

            List<double[]> a = new List<double[]>
            {
                new double[] { 0, 0, 1, 0, 0.5 }
            };
            Banc.Verifie("a l'endroit, le bulge est celui de l'arete",
                         MurFusionRules.BulgeOriente(a, 1), 0.5);
            // Un arc parcouru a l'envers tourne dans l'autre sens : le bulge change
            // de signe, sans quoi le mur courbe se retournerait.
            Banc.Verifie("a l'envers, il change de signe",
                         MurFusionRules.BulgeOriente(a, -1), -0.5);
            Banc.Verifie("hors des aretes, zero",
                         MurFusionRules.BulgeOriente(a, 9), 0.0);
            Banc.Verifie("indice zero, zero",
                         MurFusionRules.BulgeOriente(a, 0), 0.0);

            double x, y;
            MurFusionRules.DepartOriente(a, 1, out x, out y);
            Banc.Verifie("depart a l'endroit (x)", x, 0.0);
            MurFusionRules.DepartOriente(a, -1, out x, out y);
            Banc.Verifie("depart a l'envers (x)", x, 1.0);
        }

        // ── Le plafond du gabarit ────────────────────────────────────────────────
        private static void Plafond()
        {
            Banc.Groupe("Fusion : le plafond U+00FF");

            string[] textes =
            {
                MurFusionRules.PourquoiPasEntreTypes(),
                MurFusionRules.LaFusionFermeLeMur(),
                MurFusionRules.CeQueLaFusionEfface()
            };
            int maxi = 0;
            foreach (string s in textes)
                foreach (char c in s) { if (c > maxi) maxi = c; }
            Banc.Verifie("aucun caractere au-dessus de U+00FF", maxi <= 0xFF, true);
        }
    }
}
