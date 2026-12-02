using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Batiment;

namespace ArodTests
{
    /// <summary>
    /// Le rechaînage de ce que l'union rend, et la fermeture de la pile d'emboîtement.
    /// Deux défauts constatés sur plan : des murs qui ne fusionnent pas, et des murs
    /// qui disparaissent en creusant ceux qu'ils touchent.
    /// </summary>
    internal static class TestsMurRechainage
    {
        private static double[] Seg(double x0, double y0, double x1, double y1)
        {
            return new double[] { x0, y0, x1, y1, 0.0 };
        }

        /// <summary>Les arêtes d'un anneau fermé, dans l'ordre.</summary>
        private static List<double[]> Anneau(params double[] xy)
        {
            List<double[]> a = new List<double[]>();
            int n = xy.Length / 2;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                a.Add(Seg(xy[2 * i], xy[2 * i + 1], xy[2 * j], xy[2 * j + 1]));
            }
            return a;
        }

        /// <summary>Le même jeu d'arêtes, mélangé et à moitié retourné.</summary>
        private static List<double[]> Brasser(IList<double[]> a, int graine)
        {
            List<double[]> c = new List<double[]>(a);
            Random r = new Random(graine);
            for (int i = c.Count - 1; i > 0; i--)
            {
                int j = r.Next(i + 1);
                double[] t = c[i]; c[i] = c[j]; c[j] = t;
            }
            for (int i = 0; i < c.Count; i++)
                if (r.Next(2) == 0)
                    c[i] = new double[] { c[i][2], c[i][3], c[i][0], c[i][1], -c[i][4] };
            return c;
        }

        private static int Employees(List<List<int>> boucles)
        {
            return MurFusionRules.AretesUtilisees(boucles);
        }

        /// <summary>Une boucle se recoupe-t-elle elle-même ? Un huit, c'est non.</summary>
        private static bool PasseDeuxFoisParUnSommet(IList<double[]> aretes, List<int> boucle)
        {
            List<double> vus = new List<double>();
            foreach (int signe in boucle)
            {
                double x, y;
                MurFusionRules.DepartOriente(aretes, signe, out x, out y);
                for (int i = 0; i + 1 < vus.Count; i += 2)
                    if (Math.Abs(vus[i] - x) < 1e-6 && Math.Abs(vus[i + 1] - y) < 1e-6)
                        return true;
                vus.Add(x); vus.Add(y);
            }
            return false;
        }

        public static void Tout()
        {
            Banc.Groupe("Murs - rechainage de l'union");

            // ---- Un carré, quel que soit l'ordre des arêtes ----------------------
            List<double[]> carre = Anneau(0, 0, 1, 0, 1, 1, 0, 1);
            for (int g = 0; g < 20; g++)
            {
                List<double[]> a = Brasser(carre, g);
                List<List<int>> b = MurFusionRules.ChainerBoucles(a, MurFusionRules.MargeContact);
                Banc.Verifie("carre melange " + g + " : une boucle", b.Count, 1);
                Banc.Verifie("carre melange " + g + " : 4 aretes", Employees(b), 4);
            }

            // ---- La croix de deux murs : une seule boucle de douze arêtes --------
            List<double[]> croix = Anneau(1, 0, 2, 0, 2, 1, 3, 1, 3, 2, 2, 2,
                                          2, 3, 1, 3, 1, 2, 0, 2, 0, 1, 1, 1);
            for (int g = 0; g < 20; g++)
            {
                List<double[]> a = Brasser(croix, g);
                List<List<int>> b = MurFusionRules.ChainerBoucles(a, MurFusionRules.MargeContact);
                Banc.Verifie("croix melangee " + g + " : une boucle", b.Count, 1);
                Banc.Verifie("croix melangee " + g + " : 12 aretes", Employees(b), 12);
            }

            // ---- LE CAS QUI RATAIT : deux contours qui se touchent par un sommet.
            // Le glouton y traversait d'un contour a l'autre et rendait un HUIT.
            List<double[]> deux = new List<double[]>();
            deux.AddRange(Anneau(0, 0, 1, 0, 1, 1, 0, 1));
            deux.AddRange(Anneau(1, 1, 2, 1, 2, 2, 1, 2));
            for (int g = 0; g < 30; g++)
            {
                List<double[]> a = Brasser(deux, g);
                List<List<int>> b = MurFusionRules.ChainerBoucles(a, MurFusionRules.MargeContact);
                Banc.Verifie("sommet commun " + g + " : DEUX boucles, pas un huit",
                             b.Count, 2);
                Banc.Verifie("sommet commun " + g + " : 8 aretes", Employees(b), 8);
                bool huit = false;
                foreach (List<int> bo in b) huit |= PasseDeuxFoisParUnSommet(a, bo);
                Banc.Verifie("sommet commun " + g + " : aucune boucle ne se recoupe",
                             huit, false);
            }

            // ---- Un anneau : nu exterieur et nu interieur restent deux boucles ---
            List<double[]> mur = new List<double[]>();
            mur.AddRange(Anneau(0, 0, 4, 0, 4, 4, 0, 4));
            mur.AddRange(Anneau(0.2, 0.2, 3.8, 0.2, 3.8, 3.8, 0.2, 3.8));
            for (int g = 0; g < 20; g++)
            {
                List<double[]> a = Brasser(mur, g);
                List<List<int>> b = MurFusionRules.ChainerBoucles(a, MurFusionRules.MargeContact);
                Banc.Verifie("anneau melange " + g + " : deux boucles", b.Count, 2);
                Banc.Verifie("anneau melange " + g + " : 8 aretes", Employees(b), 8);
            }

            // ---- Des aretes qui ne se referment pas : elles sont RENDUES ---------
            // Un carre complet, plus deux aretes orphelines qui ne menent nulle part.
            List<double[]> avecOrphelines = new List<double[]>(carre);
            avecOrphelines.Insert(0, Seg(10, 10, 11, 10));
            avecOrphelines.Add(Seg(20, 20, 21, 21));
            List<List<int>> bo2 = MurFusionRules.ChainerBoucles(
                avecOrphelines, MurFusionRules.MargeContact);
            Banc.Verifie("orphelines : le carre est quand meme trouve", bo2.Count, 1);
            Banc.Verifie("orphelines : 4 aretes employees", Employees(bo2), 4);
            Banc.Verifie("orphelines : le recollage est declare incomplet",
                         MurFusionRules.RecollageComplet(avecOrphelines, bo2), false);

            // ---- Les tangentes d'un arc ------------------------------------------
            // Demi-cercle parcouru dans le sens trigonometrique, de (1,0) a (-1,0).
            double[] demi = new double[] { 1, 0, -1, 0, 1.0 };
            Banc.Verifie("tangente de depart du demi-cercle (degres)",
                         Math.Round(MurFusionRules.DirectionDepart(demi, false)
                                    * 180.0 / Math.PI, 6), 90.0);
            Banc.Verifie("tangente d'arrivee du demi-cercle (degres)",
                         Math.Round(MurFusionRules.DirectionArrivee(demi, false)
                                    * 180.0 / Math.PI, 6), 270.0);
            Banc.Verifie("retourne, le depart est l'inverse de l'arrivee",
                         Math.Round(MurFusionRules.DirectionDepart(demi, true)
                                    * 180.0 / Math.PI, 6), 90.0);

            Banc.Groupe("Murs - fermeture de la pile d'emboitement");

            // Une piece fermee : nu exterieur, nu interieur. Et une cloison DEDANS,
            // qui ne touche que le nu interieur.
            double[] nuExt = new double[] { 0, 0, 10, 0, 10, 5, 0, 5 };
            double[] nuInt = new double[] { 0.2, 0.2, 9.8, 0.2, 9.8, 4.8, 0.2, 4.8 };
            // La cloison ne traverse PAS la piece : elle part du nu interieur et
            // s'arrete en plein milieu. Ses deux sommets du haut sont donc
            // franchement a l'interieur -- c'est ce qui la faisait prendre pour un
            // trou. (Une cloison qui traverse de part en part a ses QUATRE sommets
            // sur le bord, et l'emboitement ne tranchait deja pas.)
            double[] cloison = new double[] { 5, 0.2, 5.2, 0.2, 5.2, 3.0, 5, 3.0 };
            double[] rien = new double[0];

            // (1) Ce que voyait le calcul : la cloison et le seul nu interieur.
            List<double[]> tronquee = new List<double[]> { nuInt, cloison };
            List<double[]> bulT = new List<double[]> { rien, rien };
            int[] pT = MurFusionRules.Parents(tronquee, bulT, MurFusionRules.MargeContact);
            int[] profT = MurFusionRules.Profondeurs(pT);
            Banc.Verifie("pile tronquee : la cloison passe pour un TROU",
                         MurFusionRules.EstUnTrou(profT[1]), true);

            // (2) Avec le nu exterieur, la meme cloison est un plein.
            List<double[]> entiere = new List<double[]> { nuInt, cloison, nuExt };
            List<double[]> bulE = new List<double[]> { rien, rien, rien };
            int[] pE = MurFusionRules.Parents(entiere, bulE, MurFusionRules.MargeContact);
            int[] profE = MurFusionRules.Profondeurs(pE);
            Banc.Verifie("pile entiere : le nu interieur est un trou",
                         MurFusionRules.EstUnTrou(profE[0]), true);
            Banc.Verifie("pile entiere : la cloison est un PLEIN",
                         MurFusionRules.EstUnTrou(profE[1]), false);
            Banc.Verifie("pile entiere : le nu exterieur est un plein",
                         MurFusionRules.EstUnTrou(profE[2]), false);

            // (3) La fermeture va chercher le nu exterieur dans le vivier.
            List<int> ajouts = MurFusionRules.FermerParEmboitement(
                tronquee, bulT, new List<double[]> { nuExt }, new List<double[]> { rien },
                MurFusionRules.MargeContact);
            Banc.Verifie("la fermeture ramene le nu exterieur", ajouts.Count, 1);
            Banc.Verifie("la fermeture ramene le BON contour", ajouts[0], 0);

            // (4) Elle ne ramene PAS un mur voisin qui n'emboite rien.
            double[] ailleurs = new double[] { 30, 0, 34, 0, 34, 0.2, 30, 0.2 };
            List<int> rienDuTout = MurFusionRules.FermerParEmboitement(
                tronquee, bulT, new List<double[]> { ailleurs },
                new List<double[]> { rien }, MurFusionRules.MargeContact);
            Banc.Verifie("la fermeture ne ramene pas un mur etranger",
                         rienDuTout.Count, 0);

            // (5) Elle est transitive : piece dans piece dans piece.
            double[] grandExt = new double[] { -1, -1, 11, -1, 11, 6, -1, 6 };
            List<int> enChaine = MurFusionRules.FermerParEmboitement(
                new List<double[]> { cloison }, new List<double[]> { rien },
                new List<double[]> { nuInt, grandExt, nuExt },
                new List<double[]> { rien, rien, rien }, MurFusionRules.MargeContact);
            Banc.Verifie("la fermeture est transitive : les trois sont ramenes",
                         enChaine.Count, 3);

            // ---- Les glosses ----------------------------------------------------
            Banc.Verifie("gloss parcours de face",
                         MurFusionRules.PourquoiLeParcoursDeFace().Length > 80, true);
            Banc.Verifie("gloss pile entiere",
                         MurFusionRules.LEmboitementSeCalculeSurLaPileEntiere().Length > 80,
                         true);

            int maxi = 0;
            foreach (string s in new string[] {
                MurFusionRules.PourquoiLeParcoursDeFace(),
                MurFusionRules.LEmboitementSeCalculeSurLaPileEntiere() })
                foreach (char c in s) if (c > maxi) maxi = c;
            Banc.Verifie("aucun caractere au-dessus de U+00FF", maxi <= 0xFF, true);
        }
    }
}
