using System;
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
            Contours();
            Patchs();
            Angles();
            TypeEtDeuxFaces();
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


        private static void Contours()
        {
            Banc.Groupe("MurRules.ContourTroncon — un contour unique, angles fermes");

            // Mur droit de 10 m, large de 0.20 : un rectangle, parcouru face +w/2 puis
            // face -w/2 a l'envers. 4 points, pas 5 : le dernier ne repete pas le premier.
            Banc.Verifie("mur droit",
                MurRules.ContourTroncon(new double[] { 0, 0, 10, 0 }, 0.20),
                new double[] { 0, 0.1, 10, 0.1, 10, -0.1, 0, -0.1 });

            // Angle droit, largeur 0.20. Les DEUX faces sont decalees en onglet : la face
            // interieure se replie en (9.9, 9.9...) et l'exterieure en (10.1, ...).
            // C'est ce que ne savait pas faire le rectangle par segment, qui laissait une
            // encoche en V du cote saillant.
            double[] coude = MurRules.ContourTroncon(new double[] { 0, 0, 10, 0, 10, 10 }, 0.20);
            Banc.Verifie("angle droit : 6 points", coude == null ? -1 : coude.Length / 2, 6);
            Banc.Verifie("sommet face interieure", new double[] { coude[2], coude[3] }, new double[] { 9.9, 0.1 });
            Banc.Verifie("sommet face exterieure", new double[] { coude[8], coude[9] }, new double[] { 10.1, -0.1 });
            // L'aire doit valoir la longueur developpee x la largeur, a l'onglet pres :
            // 20 m d'axe x 0.20 = 4.00 m2 ; l'onglet retire un carre de 0.1x0.1 d'un cote
            // et l'ajoute de l'autre, donc l'aire exacte reste 4.00.
            Banc.Verifie("aire = longueur x largeur", Math.Abs(MurRules.AirePolygone(coude)), 4.0);

            Banc.Groupe("MurRules.ContourTroncon — refus");
            Banc.Verifie("largeur nulle", MurRules.ContourTroncon(new double[] { 0, 0, 10, 0 }, 0), null);
            Banc.Verifie("largeur negative", MurRules.ContourTroncon(new double[] { 0, 0, 10, 0 }, -0.2), null);
            Banc.Verifie("un seul point", MurRules.ContourTroncon(new double[] { 0, 0 }, 0.2), null);
            Banc.Verifie("null", MurRules.ContourTroncon(null, 0.2), null);

            Banc.Groupe("MurRules.DecouperTroncons");
            double[] trace = { 0, 0, 10, 0, 10, 10 };

            // Largeur uniforme : UN seul troncon, donc aucune frontiere, donc aucun patch.
            List<MurRules.Troncon> t1 = MurRules.DecouperTroncons(
                trace, new double[] { 0.20, 0.20 }, null, Justification.Axe, false);
            Banc.Verifie("largeur uniforme -> 1 troncon", t1 == null ? -1 : t1.Count, 1);
            Banc.Verifie("il couvre les 2 segments", t1[0].SegFin - t1[0].SegDebut, 2);
            Banc.Verifie("sa largeur", t1[0].Largeur, 0.20);

            // Largeur changee au 2e segment : DEUX troncons, donc une frontiere.
            List<ChangementLargeur> ch = new List<ChangementLargeur>
                { new ChangementLargeur { SegIndex = 1, Alignement = ModeAlignement.Axe } };
            List<MurRules.Troncon> t2 = MurRules.DecouperTroncons(
                trace, new double[] { 0.20, 0.10 }, ch, Justification.Axe, false);
            Banc.Verifie("largeur variable -> 2 troncons", t2 == null ? -1 : t2.Count, 2);
            Banc.Verifie("1er troncon : 0.20", t2[0].Largeur, 0.20);
            Banc.Verifie("2e troncon : 0.10", t2[1].Largeur, 0.10);
            Banc.Verifie("le 1er s'arrete au sommet", new double[] { t2[0].AxePlat[2], t2[0].AxePlat[3] },
                new double[] { 10, 0 });
            Banc.Verifie("le 2e repart du sommet", new double[] { t2[1].AxePlat[0], t2[1].AxePlat[1] },
                new double[] { 10, 0 });

            Banc.Verifie("trace trop court", MurRules.DecouperTroncons(
                new double[] { 0, 0 }, new double[] { 0.2 }, null, Justification.Axe, false), null);
        }

        private static void Patchs()
        {
            Banc.Groupe("MurRules.PatchsDeRaccord — l'encoche en V, comblee");

            // LE cas qui justifie tout : changement de largeur DANS un angle. Les deux
            // bouchons ne se font pas face, et l'union des deux contours laisse un V.
            double[] trace = { 0, 0, 10, 0, 10, 10 };
            List<ChangementLargeur> ch = new List<ChangementLargeur>
                { new ChangementLargeur { SegIndex = 1, Alignement = ModeAlignement.Axe } };
            List<MurRules.Troncon> t = MurRules.DecouperTroncons(
                trace, new double[] { 0.20, 0.10 }, ch, Justification.Axe, false);
            List<double[]> p = MurRules.PatchsDeRaccord(t);

            Banc.Verifie("une frontiere -> un patch", p.Count, 1);
            Banc.Verifie("le patch a une aire non nulle", Math.Abs(MurRules.AirePolygone(p[0])) > 1e-9, true);
            // 4 coins de bouchons + le point d'onglet du cote saillant.
            Banc.Verifie("5 sommets (4 coins + onglet)", p[0].Length / 2, 5);

            Banc.Groupe("MurRules.PatchsDeRaccord — les deux non-patchs voulus");

            // Changement de largeur sur un alignement DROIT : les 4 coins sont alignes,
            // l'aire est nulle, il n'y a rien a combler. Le mur fait un ressaut dans son
            // contour, et c'est la bonne geometrie.
            List<MurRules.Troncon> droit = MurRules.DecouperTroncons(
                new double[] { 0, 0, 5, 0, 10, 0 }, new double[] { 0.20, 0.10 }, ch, Justification.Axe, false);
            Banc.Verifie("trace droit -> aucun patch", MurRules.PatchsDeRaccord(droit).Count, 0);

            // Un seul troncon : aucune frontiere.
            List<MurRules.Troncon> un = MurRules.DecouperTroncons(
                trace, new double[] { 0.20, 0.20 }, null, Justification.Axe, false);
            Banc.Verifie("1 troncon -> aucun patch", MurRules.PatchsDeRaccord(un).Count, 0);
            Banc.Verifie("null tolere", MurRules.PatchsDeRaccord(null).Count, 0);

            Banc.Groupe("MurRules.PatchsDeRaccord — le chanfrein quand l'onglet part trop loin");
            // Le garde porte de l'app : si l'onglet du cote saillant depasse
            // 4 x (hwA + hwB), on le laisse tomber et on garde les 4 coins -- ce qui
            // donne un chanfrein au lieu d'une pointe qui part a l'infini.
            //
            // Cas calcule : deux troncons de 1 m de large qui se rejoignent a 10 degres.
            // hwA = hwB = 0.5, donc la borne vaut 4. L'onglet, lui, tombe a environ
            // 5.74 du sommet : au-dela, donc ecarte.
            double a10 = 170.0 * Math.PI / 180.0;   // direction sortante : 170 degres
            double[] traceAigu = { 0, 0, 10, 0, 10 + 10 * Math.Cos(a10), 10 * Math.Sin(a10) };
            List<ChangementLargeur> chLarge = new List<ChangementLargeur>
                { new ChangementLargeur { SegIndex = 1, Alignement = ModeAlignement.Cote, Cote = 1 } };
            List<MurRules.Troncon> aigu = MurRules.DecouperTroncons(
                traceAigu, new double[] { 1.0, 0.999 }, chLarge, Justification.Axe, false);
            List<double[]> pAigu = MurRules.PatchsDeRaccord(aigu);
            Banc.Verifie("un patch quand meme", pAigu.Count, 1);
            Banc.Verifie("4 coins, pas d'onglet (chanfrein)", pAigu[0].Length / 2, 4);

            // Le meme angle avec des murs FINS garde son onglet : la borne est
            // proportionnelle aux largeurs, donc le garde ne depend que de la geometrie
            // relative. 10 cm -> borne 0.4, onglet a ~0.57 : ecarte aussi.
            // A 90 degres en revanche, l'onglet est court et conserve.
            List<MurRules.Troncon> droitAngle = MurRules.DecouperTroncons(
                new double[] { 0, 0, 10, 0, 10, 10 }, new double[] { 0.20, 0.10 },
                new List<ChangementLargeur> { new ChangementLargeur { SegIndex = 1, Alignement = ModeAlignement.Axe } },
                Justification.Axe, false);
            Banc.Verifie("90 degres : onglet conserve",
                MurRules.PatchsDeRaccord(droitAngle)[0].Length / 2, 5);

            Banc.Groupe("MurRules.EnveloppeConvexe");
            // Carre donne en desordre : trie autour du centre, il redevient un carre.
            Banc.Verifie("carre en desordre, aire 1",
                Math.Abs(MurRules.AirePolygone(MurRules.EnveloppeConvexe(
                    new double[] { 0, 0, 1, 1, 1, 0, 0, 1 }))), 1.0);
            // Points ALIGNES : aire nulle, donc pas de patch. C'est ce test qui garantit
            // qu'on ne pose pas de polygone degenere dans le dessin.
            Banc.Verifie("points alignes -> null",
                MurRules.EnveloppeConvexe(new double[] { 0, 0, 1, 0, 2, 0 }), null);
            Banc.Verifie("doublons retires -> moins de 3 points -> null",
                MurRules.EnveloppeConvexe(new double[] { 0, 0, 0, 0, 1, 1 }), null);
            Banc.Verifie("deux points -> null", MurRules.EnveloppeConvexe(new double[] { 0, 0, 1, 1 }), null);

            Banc.Groupe("MurRules.AirePolygone");
            Banc.Verifie("carre unite", Math.Abs(MurRules.AirePolygone(new double[] { 0, 0, 1, 0, 1, 1, 0, 1 })), 1.0);
            Banc.Verifie("triangle", Math.Abs(MurRules.AirePolygone(new double[] { 0, 0, 2, 0, 0, 2 })), 2.0);
            Banc.Verifie("moins de 3 points", MurRules.AirePolygone(new double[] { 0, 0, 1, 1 }), 0.0);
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

        // ── [T]ype et [F]2Faces : les deux dernieres touches du HUD de l'app ──────
        private static void TypeEtDeuxFaces()
        {
            Banc.Groupe("Mur : la touche [T]ype");

            // L'ordre de l'app : ssol -> rdc -> cloison -> ssol.
            Banc.Verifie("trois types cyclent", MurRules.OrdreDesTypes.Count, 3);
            Banc.Verifie("sous-sol -> RDC",
                         MurRules.TypeSuivant(WallType.Basement),
                         WallType.GroundFloor);
            Banc.Verifie("RDC -> cloison",
                         MurRules.TypeSuivant(WallType.GroundFloor),
                         WallType.Partition);
            Banc.Verifie("cloison -> sous-sol : le cycle boucle",
                         MurRules.TypeSuivant(WallType.Partition),
                         WallType.Basement);

            // Le muret est un KIND dans l'app, pas un type : cycleType y sort sans
            // rien changer, et la touche ne doit donc pas lui etre offerte.
            Banc.Verifie("le muret ne cycle pas",
                         MurRules.TypeCyclable(WallType.Muret), false);
            Banc.Verifie("et il se rend lui-meme",
                         MurRules.TypeSuivant(WallType.Muret), WallType.Muret);
            Banc.Verifie("les trois autres cyclent",
                         MurRules.TypeCyclable(WallType.Basement)
                         && MurRules.TypeCyclable(WallType.GroundFloor)
                         && MurRules.TypeCyclable(WallType.Partition), true);

            // Trois tours ramenent au depart : un cycle est un cycle.
            WallType t = WallType.Basement;
            for (int i = 0; i < 3; i++) t = MurRules.TypeSuivant(t);
            Banc.Verifie("trois tours reviennent au depart", t, WallType.Basement);

            Banc.Groupe("Mur : la touche [F]2Faces");

            // Deux faces face a face : la distance EST l'epaisseur.
            Banc.Verifie("deux points face a face",
                         MurRules.LargeurEntreFaces(0, 0, 0, 0.2, 0, 0), 0.2);

            // En biais, SANS direction de face : la distance est trop grande, et c'est
            // ce que l'app fait aussi quand elle n'a pas de faceDir.
            double biais = MurRules.LargeurEntreFaces(0, 0, 0.3, 0.2, 0, 0);
            Banc.Verifie("en biais, sans arete, la mesure est la distance",
                         Math.Abs(biais - Math.Sqrt(0.09 + 0.04)) < 1e-12, true);

            // Avec la direction de la face -- une arete horizontale --, c'est la
            // distance PERPENDICULAIRE : le biais du clic ne compte plus.
            Banc.Verifie("avec l'arete, le biais ne compte plus",
                         MurRules.LargeurEntreFaces(0, 0, 0.3, 0.2, 1, 0), 0.2);
            Banc.Verifie("l'arete peut pointer dans l'autre sens",
                         MurRules.LargeurEntreFaces(0, 0, 0.3, 0.2, -1, 0), 0.2);
            Banc.Verifie("sa longueur ne change rien : elle est normalisee",
                         MurRules.LargeurEntreFaces(0, 0, 0.3, 0.2, 7.5, 0), 0.2);
            Banc.Verifie("une arete oblique mesure bien la perpendiculaire",
                         Math.Abs(MurRules.LargeurEntreFaces(0, 0, 1, 1, 1, 1)) < 1e-12,
                         true);

            // Une direction inutilisable retombe sur la distance simple.
            Banc.Verifie("direction nulle -> distance simple",
                         MurRules.LargeurEntreFaces(0, 0, 0, 0.2, 0, 0), 0.2);
            Banc.Verifie("direction NaN -> distance simple",
                         MurRules.LargeurEntreFaces(0, 0, 0.3, 0.2, double.NaN, 0),
                         Math.Sqrt(0.09 + 0.04));

            // Le milieu : c'est le depart du mur.
            double mx, my;
            MurRules.MilieuDesFaces(0, 0, 0.3, 0.2, out mx, out my);
            Banc.Verifie("milieu en x", mx, 0.15);
            Banc.Verifie("milieu en y", my, 0.1);

            // Le minimum de l'app, MIN_WIDTH = 0,01 m, vaut ici aussi.
            Banc.Verifie("1 cm passe", MurRules.LargeurValide(0.01), true);
            Banc.Verifie("5 mm non", MurRules.LargeurValide(0.005), false);
            Banc.Verifie("et le minimum est bien celui de l'app",
                         MurRules.LargeurMin, 0.01);

            // La touche ne s'offre qu'avant le premier point.
            Banc.Verifie("offerte a zero point", MurRules.DeuxFacesPossible(0), true);
            Banc.Verifie("plus a un point", MurRules.DeuxFacesPossible(1), false);
            Banc.Verifie("ni a trois", MurRules.DeuxFacesPossible(3), false);

            Banc.Groupe("Mur : les options offertes, et le rappel qui les repete");

            // L'audit avait trouve un rappel d'etat qui promettait [T]ype sur un muret
            // et [D]euxFaces apres le premier point : les deux viennent desormais de
            // la MEME liste, et c'est elle qu'on mesure ici.
            List<string> depart = MurRules.OptionsDuTrace(WallType.Basement, 0);
            Banc.Verifie("au depart, Type est offert",
                         depart.Contains("Type"), true);
            Banc.Verifie("et DeuxFaces aussi", depart.Contains("DeuxFaces"), true);
            Banc.Verifie("mais ni Fermer", depart.Contains("Fermer"), false);
            Banc.Verifie("ni Undo", depart.Contains("Undo"), false);

            List<string> unPoint = MurRules.OptionsDuTrace(WallType.Basement, 1);
            Banc.Verifie("au premier point, DeuxFaces disparait",
                         unPoint.Contains("DeuxFaces"), false);
            Banc.Verifie("et Undo apparait", unPoint.Contains("Undo"), true);
            Banc.Verifie("Fermer attend trois points",
                         MurRules.OptionsDuTrace(WallType.Basement, 2)
                             .Contains("Fermer"), false);
            Banc.Verifie("et apparait au troisieme",
                         MurRules.OptionsDuTrace(WallType.Basement, 3)
                             .Contains("Fermer"), true);

            // Le muret n'a pas de type a cycler : la touche ne lui est pas offerte.
            Banc.Verifie("le muret n'a pas de Type",
                         MurRules.OptionsDuTrace(WallType.Muret, 0).Contains("Type"),
                         false);
            Banc.Verifie("mais il a DeuxFaces",
                         MurRules.OptionsDuTrace(WallType.Muret, 0)
                             .Contains("DeuxFaces"), true);

            // Aucune abreviation en double dans une meme invite : AutoCAD refuserait.
            foreach (WallType wt in new[] { WallType.Basement, WallType.GroundFloor,
                                            WallType.Partition, WallType.Muret })
            {
                for (int n2 = 0; n2 <= 4; n2++)
                {
                    List<string> l = MurRules.OptionsDuTrace(wt, n2);
                    List<string> abr = new List<string>();
                    bool collision = false;
                    foreach (string m in l)
                    {
                        string a = MurRules.Raccourci(m);
                        a = a.Substring(1, a.IndexOf(']') - 1);
                        foreach (string d in abr)
                        {
                            if (a.StartsWith(d) || d.StartsWith(a)) collision = true;
                        }
                        abr.Add(a);
                    }
                    Banc.Verifie(wt + " a " + n2 + " point(s) : aucune abreviation"
                                 + " ambigue", collision, false);
                }
            }

            Banc.Verifie("l'encadrement prend les majuscules de tete",
                         MurRules.Raccourci("DeuxFaces"), "[D]euxFaces");
            Banc.Verifie("un mot d'une seule majuscule aussi",
                         MurRules.Raccourci("Largeur"), "[L]argeur");
            Banc.Verifie("un mot sans majuscule garde sa premiere lettre",
                         MurRules.Raccourci("undo"), "[u]ndo");
            Banc.Verifie("null ne casse rien", MurRules.Raccourci(null), "");
            Banc.Verifie("une liste nulle non plus", MurRules.Raccourcis(null), "");
            Banc.Verifie("le rappel reprend MOT POUR MOT les options",
                         MurRules.Raccourcis(depart).Split(' ').Length, depart.Count);

            // Le plafond du gabarit sur les trois textes produits.
            string[] textes = {
                MurRules.PourquoiDeuxFacesAvantLePremierPoint(),
                MurRules.LeTypeChangeToutLeMur(),
                MurRules.LaMemoireDeLargeurEstParType()
            };
            int maxi = 0;
            foreach (string x in textes)
                foreach (char c in x) { if (c > maxi) maxi = c; }
            Banc.Verifie("aucun caractere au-dessus de U+00FF", maxi <= 0xFF, true);
        }
    }
}
