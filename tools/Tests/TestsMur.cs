using System.Collections.Generic;
using AutoCADExtensions.Modules.Batiment;

namespace ArodTests
{
    /// <summary>
    /// Justification (axe / ext / int) et largeur variable en cours de trace.
    /// Port de `arod-wall-contour.js` et `arod-wall-offset.js` de l'app, qui sont
    /// eux-memes le port d'une version AutoCAD : les valeurs attendues ici sont donc
    /// celles d'une logique deja eprouvee, pas des miennes.
    /// </summary>
    internal static class TestsMur
    {
        internal static void Tout()
        {
            Bases();
            Deltas();
            Decalages();
            Onglet();
            Angles();
        }

        private static void Bases()
        {
            Banc.Groupe("MurRules — constantes et cycle");
            Banc.Verifie("largeur minimale", MurRules.LargeurMin, 0.01);
            Banc.Verifie("angle de sommet minimal", MurRules.AngleSommetMinDeg, 15.0);

            // Le cycle de la touche « Justif », dans l'ordre de l'app : axe -> ext -> int.
            Banc.Verifie("axe -> ext", MurRules.Suivante(Justification.Axe), Justification.Ext);
            Banc.Verifie("ext -> int", MurRules.Suivante(Justification.Ext), Justification.Int);
            Banc.Verifie("int -> axe", MurRules.Suivante(Justification.Int), Justification.Axe);

            Banc.Verifie("largeur 0.20 valide", MurRules.LargeurValide(0.20), true);
            Banc.Verifie("largeur 0.01 valide (limite)", MurRules.LargeurValide(0.01), true);
            Banc.Verifie("largeur 0.005 refusee", MurRules.LargeurValide(0.005), false);
            Banc.Verifie("largeur 0 refusee", MurRules.LargeurValide(0), false);
            Banc.Verifie("largeur negative refusee", MurRules.LargeurValide(-0.2), false);

            Banc.Groupe("MurRules.CoteClique — quel cote reste affleurant");
            // Trace vers +x : le cote « +1 » est (-dy, dx) = (0, 1), donc y > 0.
            Banc.Verifie("point a gauche du sens de trace", MurRules.CoteClique(1, 0, 0, 5), 1);
            Banc.Verifie("point a droite", MurRules.CoteClique(1, 0, 0, -5), -1);
            Banc.Verifie("point sur l'axe -> 0", MurRules.CoteClique(1, 0, 3, 0), 0);
            Banc.Verifie("direction nulle -> 0", MurRules.CoteClique(0, 0, 1, 1), 0);
            // Trace vers +y : le cote « +1 » est (-1, 0), donc x < 0.
            Banc.Verifie("trace vers le haut, point a gauche", MurRules.CoteClique(0, 1, -5, 0), 1);
            Banc.Verifie("trace vers le haut, point a droite", MurRules.CoteClique(0, 1, 5, 0), -1);
        }

        private static void Deltas()
        {
            Banc.Groupe("MurRules.DeltaAlignement — 0.20 vers 0.10");
            // Axes alignes : le mur s'affine symetriquement, l'axe ne bouge pas.
            Banc.Verifie("axe", MurRules.DeltaAlignement(0.20, 0.10, ModeAlignement.Axe, 0, 1), 0.0);
            // Face exterieure affleurante : l'axe se deplace d'un demi-ecart.
            Banc.Verifie("ext", MurRules.DeltaAlignement(0.20, 0.10, ModeAlignement.Ext, 0, 1), -0.05);
            Banc.Verifie("int", MurRules.DeltaAlignement(0.20, 0.10, ModeAlignement.Int, 0, 1), 0.05);
            // Mur inverse : les deux faces echangent leurs roles.
            Banc.Verifie("ext, mur inverse", MurRules.DeltaAlignement(0.20, 0.10, ModeAlignement.Ext, 0, -1), 0.05);
            Banc.Verifie("int, mur inverse", MurRules.DeltaAlignement(0.20, 0.10, ModeAlignement.Int, 0, -1), -0.05);

            // Un cote CLIQUE est prioritaire sur la justification globale : c'est la
            // regle du C# d'origine, conservee par l'app (« Side != 0 »).
            Banc.Verifie("cote +1 prioritaire sur ext",
                MurRules.DeltaAlignement(0.20, 0.10, ModeAlignement.Ext, 1, 1), 0.05);
            Banc.Verifie("cote -1 prioritaire sur int",
                MurRules.DeltaAlignement(0.20, 0.10, ModeAlignement.Int, -1, 1), -0.05);
            Banc.Verifie("cote prioritaire meme sur mur inverse",
                MurRules.DeltaAlignement(0.20, 0.10, ModeAlignement.Ext, 1, -1), 0.05);

            Banc.Groupe("MurRules.DeltaAlignement — elargissement 0.10 vers 0.25");
            Banc.Verifie("ext", MurRules.DeltaAlignement(0.10, 0.25, ModeAlignement.Ext, 0, 1), 0.075);
            Banc.Verifie("int", MurRules.DeltaAlignement(0.10, 0.25, ModeAlignement.Int, 0, 1), -0.075);
            Banc.Verifie("meme largeur -> aucun decalage",
                MurRules.DeltaAlignement(0.20, 0.20, ModeAlignement.Ext, 0, 1), 0.0);
        }

        private static void Decalages()
        {
            Banc.Groupe("MurRules.DecalagesParSegment — largeur constante");
            double[] w3 = { 0.20, 0.20, 0.20 };

            // Axe : le trace clique EST l'axe, aucun decalage.
            Banc.Verifie("axe", MurRules.DecalagesParSegment(w3, null, Justification.Axe, false),
                new double[] { 0, 0, 0 });
            // Ext : le trace clique est la face exterieure, l'axe part d'un demi-mur.
            Banc.Verifie("ext", MurRules.DecalagesParSegment(w3, null, Justification.Ext, false),
                new double[] { 0.1, 0.1, 0.1 });
            Banc.Verifie("int", MurRules.DecalagesParSegment(w3, null, Justification.Int, false),
                new double[] { -0.1, -0.1, -0.1 });
            // Inverser echange les deux faces.
            Banc.Verifie("ext inverse", MurRules.DecalagesParSegment(w3, null, Justification.Ext, true),
                new double[] { -0.1, -0.1, -0.1 });

            Banc.Groupe("MurRules.DecalagesParSegment — largeur changee en cours de trace");
            double[] w2 = { 0.20, 0.10 };
            List<ChangementLargeur> chAxe = new List<ChangementLargeur>
                { new ChangementLargeur { SegIndex = 1, Alignement = ModeAlignement.Axe } };
            List<ChangementLargeur> chExt = new List<ChangementLargeur>
                { new ChangementLargeur { SegIndex = 1, Alignement = ModeAlignement.Ext } };
            List<ChangementLargeur> chCote = new List<ChangementLargeur>
                { new ChangementLargeur { SegIndex = 1, Alignement = ModeAlignement.Cote, Cote = 1 } };

            Banc.Verifie("axes alignes", MurRules.DecalagesParSegment(w2, chAxe, Justification.Axe, false),
                new double[] { 0, 0 });
            Banc.Verifie("face ext affleurante", MurRules.DecalagesParSegment(w2, chExt, Justification.Axe, false),
                new double[] { 0, -0.05 });
            Banc.Verifie("cote clique +1", MurRules.DecalagesParSegment(w2, chCote, Justification.Axe, false),
                new double[] { 0, 0.05 });

            // Justification ext ET changement ext : la face exterieure reste sur le trace
            // clique d'un bout a l'autre. C'est le cas qui prouve que le cumul est juste.
            Banc.Verifie("ext + ext : la face exterieure ne bouge pas",
                MurRules.DecalagesParSegment(w2, chExt, Justification.Ext, false),
                new double[] { 0.1, 0.05 });

            Banc.Groupe("MurRules.DecalagesParSegment — cas limites");
            // Un « changement » vers la MEME largeur ne doit rien decaler, sinon le mur
            // se deplacerait sans raison visible.
            Banc.Verifie("changement sans variation de largeur",
                MurRules.DecalagesParSegment(new double[] { 0.20, 0.20 }, chExt, Justification.Axe, false),
                new double[] { 0, 0 });
            // Une largeur qui varie SANS changement declare : on garde le decalage courant.
            Banc.Verifie("variation non declaree",
                MurRules.DecalagesParSegment(w2, null, Justification.Axe, false),
                new double[] { 0, 0 });
            Banc.Verifie("aucun segment", MurRules.DecalagesParSegment(new double[0], null, Justification.Ext, false),
                new double[0]);
            Banc.Verifie("null tolere", MurRules.DecalagesParSegment(null, null, Justification.Ext, false),
                new double[0]);
        }

        private static void Onglet()
        {
            Banc.Groupe("MurRules.DecalerTrace — raccord en onglet");

            // Alignement droit : l'onglet n'a rien a intersecter, les points se decalent
            // simplement. 0,0 -> 5,0 -> 10,0 decale de 2 vers (0,1).
            Banc.Verifie("trace droit",
                MurRules.DecalerTrace(new double[] { 0, 0, 5, 0, 10, 0 }, new double[] { 2, 2 }),
                new double[] { 0, 2, 5, 2, 10, 2 });

            // Angle droit : 0,0 -> 10,0 -> 10,10 decale de 1.
            // Segment 0 decale sur y=1 ; segment 1 decale sur x=9 ; ils se coupent en (9,1).
            // Sans onglet, le sommet resterait en (10,1) et laisserait une encoche.
            Banc.Verifie("angle droit",
                MurRules.DecalerTrace(new double[] { 0, 0, 10, 0, 10, 10 }, new double[] { 1, 1 }),
                new double[] { 0, 1, 9, 1, 9, 10 });

            // Decalage negatif : l'angle s'ouvre au lieu de se fermer.
            Banc.Verifie("angle droit, decalage negatif",
                MurRules.DecalerTrace(new double[] { 0, 0, 10, 0, 10, 10 }, new double[] { -1, -1 }),
                new double[] { 0, -1, 11, -1, 11, 10 });

            // Changement de largeur sur un alignement DROIT : les deux droites decalees
            // sont paralleles, donc l'axe fait un ressaut. C'est le comportement juste —
            // l'app comble l'encoche au rendu (buildBoundaryPatches), pas en bougeant l'axe.
            Banc.Verifie("ressaut sur trace droit",
                MurRules.DecalerTrace(new double[] { 0, 0, 5, 0, 10, 0 }, new double[] { 1, 2 }),
                new double[] { 0, 1, 5, 1, 10, 2 });

            Banc.Verifie("decalage nul = trace inchange",
                MurRules.DecalerTrace(new double[] { 0, 0, 3, 4 }, new double[] { 0 }),
                new double[] { 0, 0, 3, 4 });

            Banc.Groupe("MurRules.DecalerTrace — refus");
            Banc.Verifie("un seul point", MurRules.DecalerTrace(new double[] { 0, 0 }, new double[] { 1 }), null);
            Banc.Verifie("segment de longueur nulle",
                MurRules.DecalerTrace(new double[] { 0, 0, 0, 0, 5, 0 }, new double[] { 1, 1 }), null);
            Banc.Verifie("pas assez de decalages",
                MurRules.DecalerTrace(new double[] { 0, 0, 5, 0, 10, 0 }, new double[] { 1 }), null);
            Banc.Verifie("null", MurRules.DecalerTrace(null, new double[] { 1 }), null);
        }

        private static void Angles()
        {
            Banc.Groupe("MurRules.AngleTropAigu — seuil 15 degres");
            // Angle droit : admis.
            Banc.Verifie("90 degres", MurRules.AngleTropAigu(0, 10, 0, 0, 10, 0), false);
            // Demi-tour franc : 180 degres, admis.
            Banc.Verifie("180 degres", MurRules.AngleTropAigu(-10, 0, 0, 0, 10, 0), false);
            // Repli sur soi-meme : 0 degre, refuse.
            Banc.Verifie("0 degre (repli)", MurRules.AngleTropAigu(10, 0, 0, 0, 10, 0), true);
            // Juste au-dessus et juste en dessous du seuil.
            Banc.Verifie("20 degres admis",
                MurRules.AngleTropAigu(10, 0, 0, 0, 9.3969, 3.4202), false);
            Banc.Verifie("10 degres refuse",
                MurRules.AngleTropAigu(10, 0, 0, 0, 9.8481, 1.7365), true);
            Banc.Verifie("point confondu -> pas de refus",
                MurRules.AngleTropAigu(0, 0, 0, 0, 10, 0), false);
        }
    }
}
