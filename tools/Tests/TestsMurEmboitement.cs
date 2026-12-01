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
