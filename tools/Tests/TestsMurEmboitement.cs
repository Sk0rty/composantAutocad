using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Batiment;

namespace ArodTests
{
    /// <summary>
    /// L'EMBOITEMENT des contours : qui est plein, qui est un trou. C'est ce qui permet
    /// a un mur ferme -- pose en deux anneaux -- d'entrer de nouveau dans une fusion,
    /// comme demande a l'essai : « lorsque je redessine des murs de meme type ou cloison
    /// ils doivent fusionner ».
    ///
    /// Une version precedente les en ecartait, de peur que l'union ne comble la piece.
    /// C'etait vrai, et c'etait refuser de fusionner la moitie des murs d'un plan.
    /// </summary>
    internal static class TestsMurEmboitement
    {
        private const double M = MurFusionRules.MargeContact;

        // Un mur ferme de 4 m de cote, 0,20 d'epaisseur : nu exterieur et nu interieur.
        private static readonly double[] Dehors = { -0.1, -0.1, 4.1, -0.1, 4.1, 4.1, -0.1, 4.1 };
        private static readonly double[] Dedans = { 0.1, 0.1, 3.9, 0.1, 3.9, 3.9, 0.1, 3.9 };

        internal static void Tout()
        {
            UnMurFerme();
            PlusieursMurs();
            Imbrications();
            LeMurEnU();
            UnMurQuiCommenceDansUnAutre();
            RienNUni();
            Temoin();
        }

        private static void UnMurFerme()
        {
            Banc.Groupe("MurFusionRules.Parents — les deux anneaux d'un mur ferme");

            List<double[]> contours = new List<double[]> { Dehors, Dedans };
            int[] par = MurFusionRules.Parents(contours, null, M);
            Banc.Verifie("le nu exterieur n'est contenu par rien", par[0], -1);
            Banc.Verifie("le nu interieur l'est par le premier", par[1], 0);

            int[] prof = MurFusionRules.Profondeurs(par);
            Banc.Verifie("profondeur du plein", prof[0], 0);
            Banc.Verifie("profondeur du trou", prof[1], 1);
            Banc.Verifie("le plein n'est pas un trou", MurFusionRules.EstUnTrou(prof[0]), false);
            Banc.Verifie("le trou en est un", MurFusionRules.EstUnTrou(prof[1]), true);

            // L'ORDRE ne doit rien changer : la fusion ne controle pas dans quel ordre
            // les contours lui arrivent.
            int[] parInv = MurFusionRules.Parents(
                new List<double[]> { Dedans, Dehors }, null, M);
            Banc.Verifie("ordre inverse : le trou est reconnu", parInv[0], 1);
            Banc.Verifie("et le plein aussi", parInv[1], -1);
        }

        private static void PlusieursMurs()
        {
            Banc.Groupe("MurFusionRules.Parents — un mur ferme et un refend a cote");

            // Un refend plein, pose contre le mur ferme, qui ne contient rien et n'est
            // contenu par rien : il doit rester un plein.
            double[] refend = { 4.1, 1, 6, 1, 6, 1.2, 4.1, 1.2 };
            List<double[]> contours = new List<double[]> { Dehors, Dedans, refend };
            int[] prof = MurFusionRules.Profondeurs(
                MurFusionRules.Parents(contours, null, M));
            Banc.Verifie("le mur ferme : plein", MurFusionRules.EstUnTrou(prof[0]), false);
            Banc.Verifie("son vide : trou", MurFusionRules.EstUnTrou(prof[1]), true);
            Banc.Verifie("le refend : plein", MurFusionRules.EstUnTrou(prof[2]), false);

            // Deux murs fermes cote a cote : deux pleins, deux trous, et chaque trou
            // appartient au BON mur.
            double[] dehors2 = { 10, -0.1, 14, -0.1, 14, 4, 10, 4 };
            double[] dedans2 = { 10.2, 0.1, 13.8, 0.1, 13.8, 3.8, 10.2, 3.8 };
            List<double[]> deux = new List<double[]> { Dehors, Dedans, dehors2, dedans2 };
            int[] par2 = MurFusionRules.Parents(deux, null, M);
            Banc.Verifie("le premier trou va au premier mur", par2[1], 0);
            Banc.Verifie("le second trou va au second mur", par2[3], 2);
            Banc.Verifie("les deux pleins n'ont pas de parent",
                par2[0] == -1 && par2[2] == -1, true);
        }

        private static void Imbrications()
        {
            Banc.Groupe("MurFusionRules — une piece DANS une piece");

            // Un mur ferme, et dans sa piece un second mur ferme : quatre contours,
            // profondeurs 0, 1, 2, 3. Le troisieme est un PLEIN malgre sa profondeur.
            double[] dehorsInt = { 1, 1, 3, 1, 3, 3, 1, 3 };
            double[] dedansInt = { 1.2, 1.2, 2.8, 1.2, 2.8, 2.8, 1.2, 2.8 };
            List<double[]> contours = new List<double[]> { Dehors, Dedans, dehorsInt, dedansInt };
            int[] par = MurFusionRules.Parents(contours, null, M);
            int[] prof = MurFusionRules.Profondeurs(par);

            Banc.Verifie("profondeur 0", prof[0], 0);
            Banc.Verifie("profondeur 1", prof[1], 1);
            Banc.Verifie("profondeur 2", prof[2], 2);
            Banc.Verifie("profondeur 3", prof[3], 3);
            Banc.Verifie("le mur interieur est un PLEIN",
                MurFusionRules.EstUnTrou(prof[2]), false);
            Banc.Verifie("sa piece est un trou", MurFusionRules.EstUnTrou(prof[3]), true);
            Banc.Verifie("le parent direct du mur interieur est le VIDE du grand",
                par[2], 1);

            Banc.Groupe("MurFusionRules.Parents — les cas degeneres");
            Banc.Verifie("un seul contour n'a pas de parent",
                MurFusionRules.Parents(new List<double[]> { Dehors }, null, M)[0], -1);
            Banc.Verifie("aucun contour", MurFusionRules.Parents(null, null, M).Length, 0);
            Banc.Verifie("profondeurs sans parents",
                MurFusionRules.Profondeurs(null).Length, 0);
            // Deux contours identiques ne s'emboitent pas : l'aire ne departage pas, et
            // se declarer mutuellement parent ferait une boucle infinie.
            int[] jumeaux = MurFusionRules.Parents(
                new List<double[]> { Dehors, Dehors }, null, M);
            Banc.Verifie("deux jumeaux : aucun parent",
                jumeaux[0] == -1 && jumeaux[1] == -1, true);
        }

        /// <summary>
        /// LE CAS DE L'ESSAI, celui qui a fait disparaitre un mur : une piece fermee, et
        /// un mur en U amene dessous dont les DEUX bouts ont ete accroches sur l'axe du
        /// mur ferme. Le U a donc son premier sommet DANS la matiere du mur -- et il
        /// etait pris pour un trou, donc soustrait : il disparaissait du plan en ne
        /// laissant qu'une encoche la ou il arrivait.
        /// </summary>
        private static void LeMurEnU()
        {
            Banc.Groupe("Le mur en U amene sur une piece fermee — il n'est PAS un trou");

            // La piece fermee : axe (0,0)-(12,0)-(12,6)-(0,6), largeur 0,20.
            double[] dehors = { -0.1, -0.1, 12.1, -0.1, 12.1, 6.1, -0.1, 6.1 };
            double[] dedans = { 0.1, 0.1, 11.9, 0.1, 11.9, 5.9, 0.1, 5.9 };
            // Le U, bouts accroches sur l'axe y = 0 : son contour MORD dans le mur.
            double[] u = { 3.1, 0.0, 3.1, -3.9, 8.9, -3.9, 8.9, 0.0,
                           9.1, 0.0, 9.1, -4.1, 2.9, -4.1, 2.9, 0.0 };

            // Le piege, et il est reel : le premier sommet du U est bien dans le
            // rectangle exterieur.
            Banc.Verifie("le premier sommet du U est dans le contour exterieur",
                MurFusionRules.PointDansPolygone(dehors, u[0], u[1]), true);
            // ... mais le U TRAVERSE ce contour : il n'y est pas niche.
            Banc.Verifie("et pourtant il n'y est pas emboite",
                MurFusionRules.EstEmboite(u, dehors, M), false);
            // Le nu interieur, lui, l'est vraiment.
            Banc.Verifie("le nu interieur, lui, est emboite",
                MurFusionRules.EstEmboite(dedans, dehors, M), true);

            List<double[]> contours = new List<double[]> { u, dehors, dedans };
            int[] par = MurFusionRules.Parents(contours, null, M);
            int[] prof = MurFusionRules.Profondeurs(par);

            Banc.Verifie("le U n'a pas de parent", par[0], -1);
            Banc.Verifie("donc il est PLEIN", MurFusionRules.EstUnTrou(prof[0]), false);
            Banc.Verifie("le mur ferme est plein", MurFusionRules.EstUnTrou(prof[1]), false);
            Banc.Verifie("sa piece reste un trou", MurFusionRules.EstUnTrou(prof[2]), true);

            Banc.Groupe("MurFusionRules.EstEmboite — ce qu'il faut pour etre niche");
            // A CHEVAL sur le bord : la moitie dedans, la moitie dehors. C'est le cas
            // du refend qui arrive sur un mur, et il ne doit jamais passer pour un trou.
            double[] aCheval = { 3.0, -0.3, 4.0, -0.3, 4.0, 0.3, 3.0, 0.3 };
            Banc.Verifie("un contour a cheval sur le bord n'est pas emboite",
                MurFusionRules.EstEmboite(aCheval, dehors, M), false);
            // Un contour POSE sur le bord par l'interieur, lui, est bien niche : il est
            // entierement dedans, il touche seulement. Un sommet sur le bord ne tranche
            // pas, c'est un sommet FRANC qui decide.
            double[] colle = { -0.1, -0.1, 0.5, -0.1, 0.5, 0.5, -0.1, 0.5 };
            Banc.Verifie("un contour colle au bord par l'interieur est emboite",
                MurFusionRules.EstEmboite(colle, dehors, M), true);

            // LA LIMITE DU MODELE, inscrite ici pour qu'elle reste un choix. Un contour
            // entierement contenu dans l'EPAISSEUR d'un mur -- sans en croiser les
            // faces -- est compte comme un trou, par la regle de parite. C'est un mur
            // plus court que l'epaisseur d'un autre et pose dedans : une faute de
            // dessin plutot qu'un ouvrage. Le jour ou ce cas se presente vraiment, il
            // faudra apparier les anneaux autrement qu'a la geometrie.
            double[] dansLEpaisseur = { 5.0, -0.08, 5.5, -0.08, 5.5, 0.08, 5.0, 0.08 };
            Banc.Verifie("dans l'epaisseur : compte comme un trou (limite connue)",
                MurFusionRules.EstEmboite(dansLEpaisseur, dehors, M), true);
            // Un contour entierement dedans, loin des bords : emboite.
            double[] ilot = { 3, 3, 4, 3, 4, 4, 3, 4 };
            Banc.Verifie("un ilot franc est emboite",
                MurFusionRules.EstEmboite(ilot, dehors, M), true);
            Banc.Verifie("et dans la piece aussi",
                MurFusionRules.EstEmboite(ilot, dedans, M), true);
            // L'inverse est faux : le grand n'est pas emboite dans le petit.
            Banc.Verifie("le grand n'est pas emboite dans le petit",
                MurFusionRules.EstEmboite(dehors, ilot, M), false);
            Banc.Verifie("contours nuls",
                MurFusionRules.EstEmboite(null, dehors, M), false);
        }

        /// <summary>
        /// Le second garde-fou : « rien n'a ete uni ». Il comptait les boucles, et ce
        /// compte refusait la bonne fusion -- unir un U a une piece fermee rend TROIS
        /// boucles pour TROIS contours donnes.
        /// </summary>
        /// <summary>
        /// L'AUTRE CAS DE L'ESSAI : un mur droit qui COMMENCE DANS un autre mur. Son
        /// premier sommet est dans la matiere -- c'est le but de la jonction --, et le
        /// resultat attendu est un T franc : le morceau de face du mur porteur compris
        /// entre les deux faces du nouveau mur disparait.
        /// </summary>
        private static void UnMurQuiCommenceDansUnAutre()
        {
            Banc.Groupe("Un mur qui commence DANS un autre — le T");

            // Le mur porteur, trace ouvert : axe (0,0)-(20,0), largeur 0,20.
            double[] porteur = { 0, -0.1, 20, -0.1, 20, 0.1, 0, 0.1 };
            // Le nouveau mur, accroche sur l'axe du porteur : de (10,0) a (10,-3).
            double[] refend = { 9.9, 0, 9.9, -3, 10.1, -3, 10.1, 0 };

            // Le piege, le meme qu'avec le U : le premier sommet est bien dans le
            // porteur, puisque la jonction l'y a amene.
            Banc.Verifie("le premier sommet du refend est dans le porteur",
                MurFusionRules.PointDansPolygone(porteur, refend[0], refend[1]), true);
            // Mais il TRAVERSE sa face inferieure : ce n'est pas un emboitement.
            Banc.Verifie("il n'y est pourtant pas emboite",
                MurFusionRules.EstEmboite(refend, porteur, M), false);

            List<double[]> contours = new List<double[]> { refend, porteur };
            int[] prof = MurFusionRules.Profondeurs(
                MurFusionRules.Parents(contours, null, M));
            Banc.Verifie("le refend est PLEIN", MurFusionRules.EstUnTrou(prof[0]), false);
            Banc.Verifie("le porteur aussi", MurFusionRules.EstUnTrou(prof[1]), false);

            // Et ils se touchent vraiment : le refend mord dans la matiere du porteur.
            Banc.Verifie("ils se touchent",
                MurFusionRules.ContoursSeTouchent(porteur, null, refend, null, M), true);

            // L'union rend UNE boucle en T pour DEUX contours : quelque chose a ete uni.
            double[] enT = { 0, -0.1, 9.9, -0.1, 9.9, -3, 10.1, -3, 10.1, -0.1,
                             20, -0.1, 20, 0.1, 0, 0.1 };
            Banc.Verifie("une boucle en T, et ce n'est pas un contour d'entree",
                MurFusionRules.RienNAEteUni(contours, new List<double[]> { enT }, M), false);

            // Un refend pose CONTRE la face, sans mordre : pas de contact, pas de
            // fusion -- et c'est la jonction qui l'evite en l'amenant sur l'axe.
            double[] poseContre = { 9.9, -0.1, 9.9, -3, 10.1, -3, 10.1, -0.1 };
            Banc.Verifie("pose pile sur la face : ils se touchent encore",
                MurFusionRules.ContoursSeTouchent(porteur, null, poseContre, null, M), true);
            double[] aUnCentimetre = { 9.9, -0.11, 9.9, -3, 10.1, -3, 10.1, -0.11 };
            Banc.Verifie("a un centimetre sous la face : plus de contact",
                MurFusionRules.ContoursSeTouchent(porteur, null, aUnCentimetre, null, M), false);
        }

        private static void RienNUni()
        {
            Banc.Groupe("MurFusionRules.RienNAEteUni — comparer, et non compter");

            double[] a = { 0, 0, 4, 0, 4, 1, 0, 1 };
            double[] b = { 10, 0, 14, 0, 14, 1, 10, 1 };
            List<double[]> entres = new List<double[]> { a, b };

            // L'union n'a rien fait : elle a rendu les memes contours.
            Banc.Verifie("les memes, dans le meme ordre",
                MurFusionRules.RienNAEteUni(entres, new List<double[]> { a, b }, M), true);
            // Meme chose, l'ordre ayant change : l'union ne garantit pas l'ordre.
            Banc.Verifie("les memes, dans l'autre ordre",
                MurFusionRules.RienNAEteUni(entres, new List<double[]> { b, a }, M), true);
            // Meme chose, le point de depart ayant tourne.
            double[] aTourne = { 4, 1, 0, 1, 0, 0, 4, 0 };
            Banc.Verifie("le meme, parcouru depuis un autre sommet",
                MurFusionRules.RienNAEteUni(entres, new List<double[]> { aTourne, b }, M), true);

            // Trois boucles pour trois contours, mais ce ne sont PAS les memes : c'est
            // le cas du mur en U, et l'ancien compte le refusait.
            double[] pourtour = { -0.1, -4.1, 12.1, -4.1, 12.1, 6.1, -0.1, 6.1 };
            double[] piece1 = { 0.1, 0.1, 11.9, 0.1, 11.9, 5.9, 0.1, 5.9 };
            double[] piece2 = { 3.1, -3.9, 8.9, -3.9, 8.9, -0.1, 3.1, -0.1 };
            List<double[]> troisEntrees = new List<double[]>
            {
                new double[] { -0.1, -0.1, 12.1, -0.1, 12.1, 6.1, -0.1, 6.1 },
                piece1,
                new double[] { 3.1, 0.0, 3.1, -3.9, 8.9, -3.9, 8.9, 0.0,
                               9.1, 0.0, 9.1, -4.1, 2.9, -4.1, 2.9, 0.0 }
            };
            List<double[]> troisSorties = new List<double[]> { pourtour, piece1, piece2 };
            Banc.Verifie("trois boucles pour trois contours, mais differentes",
                MurFusionRules.RienNAEteUni(troisEntrees, troisSorties, M), false);

            Banc.Groupe("MurFusionRules.MemesSommets");
            Banc.Verifie("identiques", MurFusionRules.MemesSommets(a, a, M), true);
            Banc.Verifie("tourne", MurFusionRules.MemesSommets(a, aTourne, M), true);
            Banc.Verifie("differents", MurFusionRules.MemesSommets(a, b, M), false);
            Banc.Verifie("pas le meme nombre de sommets",
                MurFusionRules.MemesSommets(a, pourtour.Length == a.Length ? b : new double[] { 0, 0, 1, 0, 1, 1 }, M),
                false);
            Banc.Verifie("a un millimetre pres, les memes",
                MurFusionRules.MemesSommets(a, new double[] { 0, 0, 4.0005, 0, 4, 1, 0, 1 }, M),
                true);
            Banc.Verifie("a un centimetre, non",
                MurFusionRules.MemesSommets(a, new double[] { 0, 0, 4.01, 0, 4, 1, 0, 1 }, M),
                false);
        }

        private static void Temoin()
        {
            Banc.Groupe("MurFusionRules — pourquoi un mur ferme fusionne de nouveau");
            Banc.Verifie("le temoin dit que le trou se soustrait",
                MurFusionRules.LeTrouSeSOUSTRAIT().Contains("SOUSTRAYANT SON TROU"), true);
            Banc.Verifie("et pourquoi la geometrie plutot que les XData",
                MurFusionRules.LeTrouSeSOUSTRAIT().Contains("deja fusionne"), true);
            int maxi = 0;
            foreach (char c in MurFusionRules.LeTrouSeSOUSTRAIT()) if (c > maxi) maxi = c;
            Banc.Verifie("aucun caractere au-dela de U+00FF", maxi <= 0xFF, true);
        }
    }
}
