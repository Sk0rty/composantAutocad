using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Batiment;

namespace ArodTests
{
    /// <summary>
    /// LA BANDE D'UN MUR TROUE EN UNE SEULE BOUCLE -- le « trou de serrure ».
    ///
    /// Le remplissage d'un mur ferme demande normalement deux boucles et laisse AutoCAD
    /// reconnaitre l'ilot. Quand sa detection ne prend pas, le plan porte une piece
    /// noyee de solide ou des coins blancs en triangle : signale deux fois a l'essai.
    /// Le repli trace donc UNE frontiere, et il ne reste rien a detecter.
    /// </summary>
    internal static class TestsMurBande
    {
        // Un mur ferme de 4 m de cote, 0,20 d'epaisseur.
        private static Chemin Dehors()
        {
            return new Chemin
            {
                Pts = new double[] { -0.1, -0.1, 4.1, -0.1, 4.1, 4.1, -0.1, 4.1 },
                Bulges = new double[4]
            };
        }

        private static Chemin Dedans()
        {
            return new Chemin
            {
                Pts = new double[] { 0.1, 0.1, 3.9, 0.1, 3.9, 3.9, 0.1, 3.9 },
                Bulges = new double[4]
            };
        }

        internal static void Tout()
        {
            SansTrou();
            UnTrou();
            TrouDejaALEnvers();
            DeuxTrous();
            Arcs();
            Refus();
            Temoin();
        }

        private static void SansTrou()
        {
            Banc.Groupe("MurRules.BandeEnUneBoucle — un mur sans trou reste lui-meme");
            Chemin b = MurRules.BandeEnUneBoucle(Dehors(), null);
            Banc.Verifie("quatre sommets", b.NbPoints, 4);
            Banc.Verifie("premier sommet x", b.Pts[0], -0.1);
            Banc.Verifie("aire inchangee",
                Math.Round(Math.Abs(MurRules.AirePolygone(b.Pts)), 6),
                Math.Round(Math.Abs(MurRules.AirePolygone(Dehors().Pts)), 6));
            Banc.Verifie("liste de trous vide : pareil",
                MurRules.BandeEnUneBoucle(Dehors(), new List<Chemin>()).NbPoints, 4);
        }

        private static void UnTrou()
        {
            Banc.Groupe("MurRules.BandeEnUneBoucle — le trou de serrure");
            Chemin b = MurRules.BandeEnUneBoucle(Dehors(),
                new List<Chemin> { Dedans() });

            // 4 sommets dehors + le retour au depart + 5 pour le trou (4 + sa fermeture).
            Banc.Verifie("dix sommets", b.NbPoints, 10);
            Banc.Verifie("un bulge par sommet", b.Bulges.Length, 10);

            // Le pont part du PREMIER sommet du nu exterieur et y revient.
            Banc.Verifie("le pont part du depart (x)", b.Pts[8], -0.1);
            Banc.Verifie("le pont part du depart (y)", b.Pts[9], -0.1);
            // Le sommet du trou choisi est le PLUS PROCHE du depart : (0,1 ; 0,1).
            Banc.Verifie("le pont vise le sommet le plus proche (x)", b.Pts[10], 0.1);
            Banc.Verifie("le pont vise le sommet le plus proche (y)", b.Pts[11], 0.1);
            // Et il y revient : le dernier sommet est le meme.
            Banc.Verifie("le pont revient par le meme sommet (x)", b.Pts[18], 0.1);
            Banc.Verifie("le pont revient par le meme sommet (y)", b.Pts[19], 0.1);

            // LE CONTROLE QUI COMPTE : l'aire de la boucle est celle de la MATIERE.
            // Les deux bords du pont sont confondus, donc le pont ne couvre rien, et
            // le trou parcouru a l'envers se retranche.
            double aire = Math.Abs(MurRules.AirePolygone(b.Pts));
            Banc.Verifie("l'aire vaut celle de la matiere (4,2² - 3,8²)",
                Math.Round(aire, 6), Math.Round(4.2 * 4.2 - 3.8 * 3.8, 6));
            Banc.Verifie("soit 3,20 m2", Math.Round(aire, 6), 3.20);

            // Le trou est bien parcouru A L'ENVERS : son premier pas va vers le sommet
            // qui le PRECEDE dans le sens direct.
            Banc.Verifie("premier pas du trou, a l'envers (x)", b.Pts[12], 0.1);
            Banc.Verifie("premier pas du trou, a l'envers (y)", b.Pts[13], 3.9);
        }

        /// <summary>
        /// LE TRAIT PARASITE de l'essai. Je retournais le trou systematiquement, en
        /// pensant que c'etait cela qui le retranchait. C'est le sens RELATIF qui
        /// compte : quand une union rendait deja le trou a l'envers, le retourner le
        /// remettait dans le sens du nu exterieur -- il s'AJOUTAIT. La piece se
        /// remplissait, et le pont, frontiere de plus rien, se voyait en travers du plan.
        /// </summary>
        private static void TrouDejaALEnvers()
        {
            Banc.Groupe("MurRules.BandeEnUneBoucle — le sens du trou est CALCULE");

            Chemin dehors = Dehors();
            Chemin dedans = Dedans();

            // Le meme trou, parcouru dans l'autre sens -- ce que rend parfois une union.
            Chemin aLEnvers = new Chemin
            {
                Pts = new double[] { 0.1, 3.9, 3.9, 3.9, 3.9, 0.1, 0.1, 0.1 },
                Bulges = new double[4]
            };
            Banc.Verifie("les deux trous tournent bien a l'envers l'un de l'autre",
                (MurRules.AirePolygone(dedans.Pts) > 0)
                != (MurRules.AirePolygone(aLEnvers.Pts) > 0), true);

            double aireDroit = Math.Abs(MurRules.AirePolygone(
                MurRules.BandeEnUneBoucle(dehors, new List<Chemin> { dedans }).Pts));
            double aireInverse = Math.Abs(MurRules.AirePolygone(
                MurRules.BandeEnUneBoucle(dehors, new List<Chemin> { aLEnvers }).Pts));

            Banc.Verifie("le trou donne dans un sens : 3,20 m2",
                Math.Round(aireDroit, 6), 3.20);
            Banc.Verifie("et dans l'autre : 3,20 m2 aussi",
                Math.Round(aireInverse, 6), 3.20);
            Banc.Verifie("les deux sont identiques",
                Math.Round(aireDroit, 6), Math.Round(aireInverse, 6));

            // Le nu exterieur retourne, lui aussi : rien ne doit changer non plus.
            Chemin dehorsInverse = new Chemin
            {
                Pts = new double[] { -0.1, 4.1, 4.1, 4.1, 4.1, -0.1, -0.1, -0.1 },
                Bulges = new double[4]
            };
            Banc.Verifie("nu exterieur retourne : toujours 3,20 m2",
                Math.Round(Math.Abs(MurRules.AirePolygone(
                    MurRules.BandeEnUneBoucle(dehorsInverse,
                        new List<Chemin> { dedans }).Pts)), 6), 3.20);
            Banc.Verifie("les deux retournes : toujours 3,20 m2",
                Math.Round(Math.Abs(MurRules.AirePolygone(
                    MurRules.BandeEnUneBoucle(dehorsInverse,
                        new List<Chemin> { aLEnvers }).Pts)), 6), 3.20);
        }

        private static void DeuxTrous()
        {
            Banc.Groupe("MurRules.BandeEnUneBoucle — deux pieces dans un meme mur");
            Chemin t1 = new Chemin
            {
                Pts = new double[] { 0.1, 0.1, 1.9, 0.1, 1.9, 3.9, 0.1, 3.9 },
                Bulges = new double[4]
            };
            Chemin t2 = new Chemin
            {
                Pts = new double[] { 2.1, 0.1, 3.9, 0.1, 3.9, 3.9, 2.1, 3.9 },
                Bulges = new double[4]
            };
            Chemin b = MurRules.BandeEnUneBoucle(Dehors(), new List<Chemin> { t1, t2 });
            Banc.Verifie("quatre + deux ponts de cinq + deux retours", b.NbPoints, 16);

            double attendue = 4.2 * 4.2 - (1.8 * 3.8) * 2;
            Banc.Verifie("l'aire retranche les DEUX pieces",
                Math.Round(Math.Abs(MurRules.AirePolygone(b.Pts)), 6),
                Math.Round(attendue, 6));
        }

        private static void Arcs()
        {
            Banc.Groupe("MurRules.BandeEnUneBoucle — un trou en arc change de signe");
            // Un trou dont une arete porte un bulge : parcouru a l'envers, le bulge
            // doit changer de SIGNE, sinon l'arc se retourne et la bande se recoupe.
            Chemin trou = new Chemin
            {
                Pts = new double[] { 0.1, 0.1, 3.9, 0.1, 3.9, 3.9, 0.1, 3.9 },
                Bulges = new double[] { 0.3, 0, 0, 0 }
            };
            Chemin b = MurRules.BandeEnUneBoucle(Dehors(), new List<Chemin> { trou });

            double somme = 0;
            foreach (double v in b.Bulges) somme += v;
            Banc.Verifie("le bulge se retrouve, en negatif", Math.Round(somme, 9), -0.3);

            bool negatifPresent = false;
            foreach (double v in b.Bulges) if (Math.Round(v, 9) == -0.3) negatifPresent = true;
            Banc.Verifie("et il est bien a -0,3", negatifPresent, true);
        }

        private static void Refus()
        {
            Banc.Groupe("MurRules.BandeEnUneBoucle — ce qu'elle refuse");
            Banc.Verifie("contour nul", MurRules.BandeEnUneBoucle(null, null), null);
            Chemin deuxPoints = new Chemin
            {
                Pts = new double[] { 0, 0, 1, 1 },
                Bulges = new double[2]
            };
            Banc.Verifie("deux sommets ne font pas un contour",
                MurRules.BandeEnUneBoucle(deuxPoints, null), null);
            // Un trou degenere est SAUTE, pas refuse : le mur garde son remplissage.
            Chemin b = MurRules.BandeEnUneBoucle(Dehors(),
                new List<Chemin> { deuxPoints, Dedans() });
            Banc.Verifie("un trou degenere est saute", b.NbPoints, 10);
        }

        private static void Temoin()
        {
            Banc.Groupe("MurRules — le temoin du trou de serrure");
            Banc.Verifie("il dit pourquoi il y a un repli",
                MurRules.PourquoiLeTrouDeSerrure().Contains("DETERMINISTE"), true);
            Banc.Verifie("et ce que la detection d'ilot ratait",
                MurRules.PourquoiLeTrouDeSerrure().Contains("noyee de solide"), true);
            int maxi = 0;
            foreach (char c in MurRules.PourquoiLeTrouDeSerrure()) if (c > maxi) maxi = c;
            Banc.Verifie("aucun caractere au-dela de U+00FF", maxi <= 0xFF, true);
        }
    }
}
