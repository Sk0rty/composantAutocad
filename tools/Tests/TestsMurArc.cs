using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Batiment;

namespace ArodTests
{
    /// <summary>
    /// Murs COURBES : primitives d'arc et offset d'un chemin qui en contient.
    ///
    /// Les attendus ne sont pas des releves de ce que le code produit : ils sont
    /// calcules a la main sur un quart de cercle UNITE, dont le centre, le rayon et
    /// les tangentes sont connus d'avance. Le bulge d'un quart de cercle est
    /// tan(pi/8) = sqrt(2) - 1 ; son offset concentrique de 0.2 a pour rayon 0.8 et
    /// garde ce bulge, puisque decaler un arc ne change pas son balayage.
    /// </summary>
    internal static class TestsMurArc
    {
        /// <summary>Bulge d'un quart de cercle : tan(pi/8) = sqrt(2) - 1.</summary>
        private static readonly double Q = Math.Sqrt(2) - 1;

        private const double Deg = Math.PI / 180.0;

        internal static void Tout()
        {
            Primitives();
            Tangentes();
            BulgeTangent();
            OffsetArc();
            OffsetDroites();
            OffsetTangent();
            Chanfrein();
            Degenerescences();
            InversionChemin();
            ContourCourbe();
            TronconsCourbes();
            TroisPoints();
            AccordAvecOffsetRules();
            EchelleVoirie();
            SousChemins();
        }

        private static void SousChemins()
        {
            Banc.Groupe("MurArc.SousChemin — extraire une portion entre deux metrages");

            // Deux segments de 10 m. Prendre [5 ; 15] traverse le sommet du milieu, donc
            // la portion a TROIS sommets : le point coupe, le sommet d'origine, le second
            // point coupe.
            double[] t = { 0, 0, 10, 0, 20, 0 };
            Chemin c = MurArc.SousChemin(t, null, 5, 15);
            Banc.Verifie("[5 ; 15] : trois sommets", c.NbPoints, 3);
            Banc.Verifie("  -> debut", c.Pts[0], 5.0);
            Banc.Verifie("  -> sommet traverse", c.Pts[2], 10.0);
            Banc.Verifie("  -> fin", c.Pts[4], 15.0);
            Banc.Verifie("  -> longueur", MurArc.LongueurChemin(c.Pts, c.Bulges), 10.0);

            // A l'interieur d'un seul segment : deux sommets.
            Chemin d = MurArc.SousChemin(t, null, 2, 7);
            Banc.Verifie("[2 ; 7] : deux sommets", d.NbPoints, 2);
            Banc.Verifie("  -> longueur", MurArc.LongueurChemin(d.Pts, d.Bulges), 5.0);

            // Tout le chemin.
            Chemin tout = MurArc.SousChemin(t, null, 0, 20);
            Banc.Verifie("[0 ; 20] : le chemin entier", tout.NbPoints, 3);
            Banc.Verifie("  -> longueur", MurArc.LongueurChemin(tout.Pts, tout.Bulges), 20.0);

            // Bornes hors du chemin : ramenees, pas refusees.
            Banc.Verifie("[-5 ; 25] ramene a tout",
                MurArc.LongueurChemin(MurArc.SousChemin(t, null, -5, 25).Pts, null), 20.0);

            // L'INVARIANT : la longueur d'une portion [0 ; d] vaut d, pour tout d.
            double[] essais = { 0.3, 1, 4.7, 10, 10.0001, 13.2, 19.9 };
            for (int i = 0; i < essais.Length; i++)
            {
                Chemin pc = MurArc.SousChemin(t, null, 0, essais[i]);
                Banc.Verifie($"longueur de [0 ; {essais[i]}]",
                    MurArc.LongueurChemin(pc.Pts, pc.Bulges), essais[i]);
            }

            // Refus : intervalle vide ou inverse.
            Banc.Verifie("intervalle nul -> null", MurArc.SousChemin(t, null, 5, 5), null);
            Banc.Verifie("intervalle inverse -> null", MurArc.SousChemin(t, null, 15, 5), null);
            Banc.Verifie("chemin null -> null", MurArc.SousChemin(null, null, 0, 1), null);
            Banc.Verifie("un seul point -> null",
                MurArc.SousChemin(new double[] { 0, 0 }, null, 0, 1), null);

            Banc.Groupe("MurArc.SousChemin — dans un ARC");

            // Quart de cercle unite de (1,0) a (0,1) : longueur pi/2.
            double[] arc = { 1, 0, 0, 1 };
            double[] bul = { Q };
            Chemin moitie = MurArc.SousChemin(arc, bul, 0, Math.PI / 4);
            Banc.Verifie("premiere moitie : deux sommets", moitie.NbPoints, 2);
            Banc.Verifie("  -> depart inchange", moitie.Pts[0], 1.0);
            Banc.Verifie("  -> arrivee a 45 deg (x)", moitie.Pts[2], Math.Sqrt(2) / 2);
            Banc.Verifie("  -> arrivee a 45 deg (y)", moitie.Pts[3], Math.Sqrt(2) / 2);
            // Un demi-balayage donne tan(pi/16), pas la moitie du bulge.
            Banc.Verifie("  -> bulge du demi-arc", moitie.Bulges[0], Math.Tan(Math.PI / 16));
            Banc.Verifie("  -> longueur", MurArc.LongueurChemin(moitie.Pts, moitie.Bulges), Math.PI / 4);

            // La portion CENTRALE d'un arc reste sur le cercle unite.
            Chemin centre = MurArc.SousChemin(arc, bul, Math.PI / 8, 3 * Math.PI / 8);
            Banc.Verifie("portion centrale : longueur",
                MurArc.LongueurChemin(centre.Pts, centre.Bulges), Math.PI / 4);
            for (int i = 0; i + 1 < centre.Pts.Length; i += 2)
            {
                Banc.Verifie($"sommet {i / 2} sur le cercle unite",
                    Math.Sqrt(centre.Pts[i] * centre.Pts[i] + centre.Pts[i + 1] * centre.Pts[i + 1]), 1.0);
            }

            Banc.Groupe("MurArc.TangenteAuMetrage");

            // Sur un coude (0,0)->(10,0)->(10,10) : horizontale avant le coude,
            // verticale apres.
            double[] coude = { 0, 0, 10, 0, 10, 10 };
            double ang;
            Banc.Verifie("avant le coude : trouve",
                MurArc.TangenteAuMetrage(coude, null, 5, out ang), true);
            Banc.Verifie("  -> horizontale", ang, 0.0);
            MurArc.TangenteAuMetrage(coude, null, 15, out ang);
            Banc.Verifie("apres le coude : verticale", ang, Math.PI / 2);

            // Sur le quart de cercle : la tangente tourne du balayage parcouru. Au depart
            // elle vaut 90 deg, a mi-arc 135 deg, a l'arrivee 180 deg.
            MurArc.TangenteAuMetrage(arc, bul, 0, out ang);
            Banc.Verifie("arc, au depart : 90 deg", ang, Math.PI / 2);
            MurArc.TangenteAuMetrage(arc, bul, Math.PI / 4, out ang);
            Banc.Verifie("arc, a mi-parcours : 135 deg", ang, 3 * Math.PI / 4);
            MurArc.TangenteAuMetrage(arc, bul, Math.PI / 2, out ang);
            Banc.Verifie("arc, a l'arrivee : 180 deg", ang, Math.PI);

            Banc.Verifie("chemin null -> faux",
                MurArc.TangenteAuMetrage(null, null, 1, out ang), false);
        }

        private static void AccordAvecOffsetRules()
        {
            Banc.Groupe("MurArc.Offset vs OffsetRules — meme convention de cote");

            // OFFSETAROD choisit son implementation selon que le trace porte des arcs ou
            // non. Les deux doivent decaler DU MEME COTE pour un `cote` donne, sinon la
            // commande sauterait de l'autre cote du mur des qu'un arc apparait.
            double[][] formes =
            {
                new double[] { 0, 0, 5, 0 },
                new double[] { 0, 0, 5, 0, 5, 5 },
                new double[] { 0, 0, 3, 0, 6, 2, 9, 2 },
                new double[] { 0, 0, 2, 3, 4, 0, 6, 3 },
            };
            int[] cotes = { 1, -1 };
            double[] distances = { 0.10, 0.50, 1.25 };

            int compares = 0;
            foreach (double[] f in formes)
                foreach (int cote in cotes)
                    foreach (double d in distances)
                    {
                        double[] attendu = MurRules.DecalerTrace(f, Remplir(f.Length / 2 - 1, d * cote));
                        Chemin obtenu = MurArc.Offset(f, null, d * cote);
                        if (attendu == null || obtenu == null) continue;
                        for (int i = 0; i < attendu.Length; i++)
                        {
                            Banc.Verifie($"forme {f.Length / 2} pts, cote {cote}, d={d} [{i}]",
                                obtenu.Pts[i], attendu[i]);
                        }
                        compares++;
                    }
            Banc.Verifie("combinaisons comparees", compares, 24);
        }

        private static double[] Remplir(int n, double v)
        {
            double[] a = new double[n];
            for (int i = 0; i < n; i++) a[i] = v;
            return a;
        }

        private static void TroisPoints()
        {
            Banc.Groupe("MurArc — arc par trois points (premier segment courbe)");

            // Le quart de cercle (1,0) -> (0,1) passe par (cos45, sin45) sur le cercle
            // unite. Retrouver son bulge a partir de ces trois points, c'est le mode
            // « 3 points » dont a besoin le PREMIER segment d'un mur courbe.
            double r2 = Math.Sqrt(2) / 2;
            Banc.Verifie("quart de cercle par 3 points",
                MurArc.BulgeTroisPoints(1, 0, r2, r2, 0, 1), Q);

            // Le point intermediaire de l'autre cote de la corde : meme arc, sens
            // oppose, donc bulge oppose.
            Banc.Verifie("point intermediaire a l'oppose",
                MurArc.BulgeTroisPoints(1, 0, -r2, -r2, 0, 1), -(1 / Q));

            // Trois points alignes : pas d'arc.
            Banc.Verifie("points alignes -> droit",
                MurArc.BulgeTroisPoints(0, 0, 1, 0, 2, 0), 0.0);
            Banc.Verifie("centre introuvable si alignes",
                MurArc.CentreCirconscrit(0, 0, 2, 0, 1, 0, out r2, out r2), false);

            // Centre circonscrit d'un triangle rectangle : le milieu de l'hypotenuse.
            double ox, oy;
            Banc.Verifie("centre circonscrit trouve",
                MurArc.CentreCirconscrit(0, 0, 2, 0, 0, 2, out ox, out oy), true);
            Banc.Verifie("centre circonscrit x", ox, 1.0);
            Banc.Verifie("centre circonscrit y", oy, 1.0);

            // Rayon d'un segment : connu pour le quart de cercle unite, nul si droit.
            Banc.Verifie("rayon du quart de cercle", MurArc.RayonArc(1, 0, 0, 1, Q), 1.0);
            Banc.Verifie("rayon d'un droit", MurArc.RayonArc(0, 0, 1, 0, 0), 0.0);
        }

        private static void ContourCourbe()
        {
            Banc.Groupe("MurRules.ContourTronconArc — le contour d'un mur courbe");

            // Axe = quart de cercle de (1,0) a (0,1), centre a l'origine, rayon 1.
            // Mur de 20 cm : la face interieure a pour rayon 0.9, l'exterieure 1.1.
            // Le contour est donc un SECTEUR ANNULAIRE dont les 4 sommets sont connus :
            //   (0.9, 0) --arc--> (0, 0.9) --bouchon--> (0, 1.1) --arc--> (1.1, 0) --+
            //      ^-------------------------- bouchon de fermeture ----------------+
            double[] axe = { 1, 0, 0, 1 };
            double[] bul = { Q };

            Chemin a = MurRules.ContourTronconArc(axe, bul, 0.20);
            Banc.Verifie("quatre sommets", a.NbPoints, 4);
            Banc.Verifie("un bulge par sommet", a.Bulges.Length, 4);

            Banc.Verifie("face interieure, depart x", a.Pts[0], 0.9);
            Banc.Verifie("face interieure, depart y", a.Pts[1], 0.0);
            Banc.Verifie("face interieure, arrivee x", a.Pts[2], 0.0);
            Banc.Verifie("face interieure, arrivee y", a.Pts[3], 0.9);
            Banc.Verifie("face exterieure, depart x", a.Pts[4], 0.0);
            Banc.Verifie("face exterieure, depart y", a.Pts[5], 1.1);
            Banc.Verifie("face exterieure, arrivee x", a.Pts[6], 1.1);
            Banc.Verifie("face exterieure, arrivee y", a.Pts[7], 0.0);

            // Les deux faces courbent dans le MEME sens geometrique, donc en signes
            // OPPOSES puisqu'elles sont parcourues en sens inverse. Un bulge non inverse
            // ici retournerait la face exterieure et croiserait le contour.
            Banc.Verifie("bulge de la face interieure", a.Bulges[0], Q);
            Banc.Verifie("bouchon : droit", a.Bulges[1], 0.0);
            Banc.Verifie("bulge de la face exterieure : oppose", a.Bulges[2], -Q);
            Banc.Verifie("bouchon de fermeture : droit", a.Bulges[3], 0.0);

            // Un bouchon mesure exactement la largeur du mur : c'est la verification
            // d'epaisseur la plus directe.
            double bouchon = Math.Sqrt(Math.Pow(a.Pts[4] - a.Pts[2], 2) + Math.Pow(a.Pts[5] - a.Pts[3], 2));
            Banc.Verifie("le bouchon mesure la largeur", bouchon, 0.20);

            // Virage plus serre que la demi-largeur : la face interieure n'existe pas.
            // Rayon 1, largeur 2.0 -> rayon interieur nul.
            Banc.Verifie("virage trop serre -> null", MurRules.ContourTronconArc(axe, bul, 2.0), null);
            Banc.Verifie("juste assez large -> valide",
                MurRules.ContourTronconArc(axe, bul, 1.8) != null, true);

            // Sans arc, le contour courbe doit rendre EXACTEMENT l'ancien contour droit,
            // avec des bulges tous nuls : un mur droit ne doit pas changer d'apparence.
            double[] droit = { 0, 0, 1, 0, 1, 1 };
            Chemin c = MurRules.ContourTronconArc(droit, new double[] { 0, 0 }, 0.2);
            double[] reference = MurRules.ContourTroncon(droit, 0.2);
            Banc.Verifie("sans arc : meme nombre de sommets", c.Pts.Length, reference.Length);
            for (int i = 0; i < reference.Length; i++)
                Banc.Verifie("sans arc : point [" + i + "]", c.Pts[i], reference[i]);
            double sommeBulges = 0;
            for (int i = 0; i < c.Bulges.Length; i++) sommeBulges += Math.Abs(c.Bulges[i]);
            Banc.Verifie("sans arc : aucun bulge", sommeBulges, 0.0);

            // Bulges null : meme resultat.
            Banc.Verifie("bulges null : traite comme droit",
                MurRules.ContourTronconArc(droit, null, 0.2).NbPoints, reference.Length / 2);
        }

        private static void TronconsCourbes()
        {
            Banc.Groupe("MurRules.DecouperTroncons — un trace avec arcs");

            // Droite (0,0)->(1,0) puis quart de cercle tangent (1,0)->(2,1).
            double[] trace = { 0, 0, 1, 0, 2, 1 };
            double[] bul = { 0, Q };
            double[] larg = { 0.20, 0.20 };

            List<MurRules.Troncon> t = MurRules.DecouperTroncons(trace, bul, larg, null, Justification.Axe, false);
            Banc.Verifie("largeur constante -> un seul troncon", t.Count, 1);
            Banc.Verifie("l'axe garde ses trois sommets", t[0].AxePlat.Length / 2, 3);
            Banc.Verifie("le bulge de l'arc est conserve", t[0].Bulges[1], Q);
            Banc.Verifie("le segment droit reste droit", t[0].Bulges[0], 0.0);
            // Justification axe : l'axe n'est pas decale.
            Banc.Verifie("axe non decale", t[0].AxePlat[2], 1.0);

            // Justification sur une face : l'axe se decale de la demi-largeur, et
            // l'arc reste un arc.
            List<MurRules.Troncon> te = MurRules.DecouperTroncons(trace, bul, larg, null, Justification.Ext, false);
            Banc.Verifie("justifie : un troncon", te.Count, 1);
            Banc.Verifie("justifie : l'axe a bouge", Math.Abs(te[0].AxePlat[1] - 0.0) > 1e-9, true);
            Banc.Verifie("justifie : decalage = demi-largeur",
                Math.Abs(te[0].Decalage), 0.10);
            Banc.Verifie("justifie : l'arc reste un arc", te[0].Bulges[1], Q);

            // Changement de largeur en pleine courbe : deux troncons, chacun avec sa
            // part des bulges.
            double[] larg2 = { 0.20, 0.30 };
            List<MurRules.Troncon> t2 = MurRules.DecouperTroncons(trace, bul, larg2, null, Justification.Axe, false);
            Banc.Verifie("changement de largeur -> deux troncons", t2.Count, 2);
            Banc.Verifie("premier troncon : droit", t2[0].Bulges, null);
            Banc.Verifie("second troncon : courbe", t2[1].Bulges[0], Q);
            Banc.Verifie("second troncon : largeur", t2[1].Largeur, 0.30);

            // Un trace sans bulges du tout doit donner le meme resultat qu'avant :
            // la surcharge historique passe null.
            List<MurRules.Troncon> sansArc = MurRules.DecouperTroncons(trace, larg, null, Justification.Axe, false);
            Banc.Verifie("surcharge historique : un troncon", sansArc.Count, 1);
            Banc.Verifie("surcharge historique : aucun bulge", sansArc[0].Bulges, null);
        }

        private static void Primitives()
        {
            Banc.Groupe("MurArc — donnees d'un arc");

            Banc.Verifie("bulge d'un quart de cercle", Q, Math.Tan(Math.PI / 8));

            // Quart de cercle de (1,0) a (0,1), centre a l'origine, sens trigo.
            double cx, cy, r, a0, sweep;
            MurArc.DonneesArc(1, 0, 0, 1, Q, out cx, out cy, out r, out a0, out sweep);
            Banc.Verifie("centre x", cx, 0.0);
            Banc.Verifie("centre y", cy, 0.0);
            Banc.Verifie("rayon", r, 1.0);
            Banc.Verifie("angle de depart", a0, 0.0);
            Banc.Verifie("balayage = +90 deg", sweep, Math.PI / 2);

            // Bulge negatif = meme arc parcouru dans l'autre sens : le centre passe
            // de l'autre cote de la corde.
            MurArc.DonneesArc(1, 0, 0, 1, -Q, out cx, out cy, out r, out a0, out sweep);
            Banc.Verifie("bulge negatif : centre x", cx, 1.0);
            Banc.Verifie("bulge negatif : centre y", cy, 1.0);
            Banc.Verifie("bulge negatif : rayon", r, 1.0);
            Banc.Verifie("bulge negatif : balayage", sweep, -Math.PI / 2);

            // Demi-cercle : bulge 1, la corde est le diametre.
            MurArc.DonneesArc(0, 0, 2, 0, 1.0, out cx, out cy, out r, out a0, out sweep);
            Banc.Verifie("demi-cercle : centre x", cx, 1.0);
            Banc.Verifie("demi-cercle : centre y", cy, 0.0);
            Banc.Verifie("demi-cercle : rayon", r, 1.0);
            Banc.Verifie("demi-cercle : balayage", sweep, Math.PI);

            // Longueur developpee : un quart de cercle unite vaut pi/2, pas sqrt(2).
            Banc.Verifie("longueur d'un quart de cercle",
                MurArc.LongueurSegment(1, 0, 0, 1, Q), Math.PI / 2);
            Banc.Verifie("longueur d'un segment droit",
                MurArc.LongueurSegment(0, 0, 3, 4, 0), 5.0);

            Banc.Verifie("angle normalise : +190 deg -> -170 deg",
                MurArc.NormAngle(190 * Deg), -170 * Deg);
            Banc.Verifie("angle normalise : -270 deg -> +90 deg",
                MurArc.NormAngle(-270 * Deg), 90 * Deg);
        }

        private static void Tangentes()
        {
            Banc.Groupe("MurArc — tangentes");

            // Sur le quart de cercle (1,0) -> (0,1) en sens trigo, la tangente au
            // depart monte (+90 deg) et celle a l'arrivee part vers -x (180 deg).
            Banc.Verifie("tangente au depart", MurArc.TangenteDebut(1, 0, 0, 1, Q), 90 * Deg);
            Banc.Verifie("tangente a l'arrivee", MurArc.TangenteFin(1, 0, 0, 1, Q), 180 * Deg);

            // Un segment droit : les deux tangentes valent sa direction.
            Banc.Verifie("droit : tangente au depart", MurArc.TangenteDebut(0, 0, 1, 1, 0), 45 * Deg);
            Banc.Verifie("droit : tangente a l'arrivee", MurArc.TangenteFin(0, 0, 1, 1, 0), 45 * Deg);
        }

        private static void BulgeTangent()
        {
            Banc.Groupe("MurArc — arc tangent au segment precedent");

            // Partir de (1,0) vers le haut et viser (0,1) : c'est le quart de cercle.
            Banc.Verifie("quart de cercle reconstitue",
                MurArc.BulgeTangent(1, 0, 90 * Deg, 0, 1), Q);

            // Point d'arrivee dans l'axe de la tangente : rien a courber.
            Banc.Verifie("point aligne -> segment droit",
                MurArc.BulgeTangent(0, 0, 0, 5, 0), 0.0);

            // Ecart de 90 deg entre la tangente et la corde : bulge = tan(45 deg) = 1,
            // c'est un DEMI-cercle (le balayage vaut le double de l'ecart).
            Banc.Verifie("ecart de 90 deg -> demi-cercle",
                MurArc.BulgeTangent(0, 0, 0, 0, 1), 1.0);
            // Ecart de 45 deg : le quart de cercle.
            Banc.Verifie("ecart de 45 deg -> quart de cercle",
                MurArc.BulgeTangent(0, 0, 0, 1, 1), Q);

            // Au-dela de 165 deg l'arc se replierait en boucle : on rend un droit.
            Banc.Verifie("ecart de 177 deg refuse",
                MurArc.BulgeTangent(0, 0, 0, -1, 0.05), 0.0);
            Banc.Verifie("ecart de 160 deg accepte (non nul)",
                Math.Abs(MurArc.BulgeTangent(0, 0, 0, Math.Cos(160 * Deg), Math.Sin(160 * Deg))) > 1e-6, true);
        }

        private static void OffsetArc()
        {
            Banc.Groupe("MurArc — offset d'un arc seul");

            double[] pts = { 1, 0, 0, 1 };
            double[] bul = { Q };

            // +0.2 : le centre est du cote +d quand le bulge est positif, donc on se
            // RAPPROCHE du centre et le rayon tombe a 0.8.
            Chemin dedans = MurArc.Offset(pts, bul, 0.2);
            Banc.Verifie("interieur : nombre de sommets", dedans.NbPoints, 2);
            Banc.Verifie("interieur : x du depart", dedans.Pts[0], 0.8);
            Banc.Verifie("interieur : y du depart", dedans.Pts[1], 0.0);
            Banc.Verifie("interieur : x de l'arrivee", dedans.Pts[2], 0.0);
            Banc.Verifie("interieur : y de l'arrivee", dedans.Pts[3], 0.8);
            Banc.Verifie("interieur : bulge conserve", dedans.Bulges[0], Q);

            // -0.2 : on s'eloigne, rayon 1.2, bulge toujours identique.
            Chemin dehors = MurArc.Offset(pts, bul, -0.2);
            Banc.Verifie("exterieur : x du depart", dehors.Pts[0], 1.2);
            Banc.Verifie("exterieur : y de l'arrivee", dehors.Pts[3], 1.2);
            Banc.Verifie("exterieur : bulge conserve", dehors.Bulges[0], Q);

            // Le rayon tombe a zero, puis passe dans le negatif : l'offset n'existe pas.
            Banc.Verifie("offset egal au rayon -> null", MurArc.Offset(pts, bul, 1.0), null);
            Banc.Verifie("offset au-dela du rayon -> null", MurArc.Offset(pts, bul, 1.5), null);
            Banc.Verifie("offset juste en deca du rayon -> valide",
                MurArc.Offset(pts, bul, 0.999) != null, true);

            // Decalage nul : le chemin est recopie tel quel.
            Chemin zero = MurArc.Offset(pts, bul, 0);
            Banc.Verifie("decalage nul : sommets inchanges", zero.Pts[0], 1.0);
            Banc.Verifie("decalage nul : bulge inchange", zero.Bulges[0], Q);
        }

        private static void OffsetDroites()
        {
            Banc.Groupe("MurArc — offset sans arc (parite avec MurRules)");

            // Coude a 90 deg : (0,0) -> (1,0) -> (1,1). A +0.1, les deux droites
            // decalees se coupent en (0.9, 0.1) ; a -0.1, en (1.1, -0.1).
            double[] pts = { 0, 0, 1, 0, 1, 1 };
            double[] bul = { 0, 0 };

            Chemin g = MurArc.Offset(pts, bul, 0.1);
            Banc.Verifie("coude +0.1 : sommets", g.NbPoints, 3);
            Banc.Verifie("coude +0.1 : x du sommet", g.Pts[2], 0.9);
            Banc.Verifie("coude +0.1 : y du sommet", g.Pts[3], 0.1);
            Banc.Verifie("coude +0.1 : aucun bulge", g.Bulges[0] + g.Bulges[1], 0.0);

            Chemin d = MurArc.Offset(pts, bul, -0.1);
            Banc.Verifie("coude -0.1 : x du sommet", d.Pts[2], 1.1);
            Banc.Verifie("coude -0.1 : y du sommet", d.Pts[3], -0.1);

            // Le meme calcul que MurRules.DecalerTrace, qui n'a pas d'arcs : les deux
            // implementations doivent concorder, sinon un mur courbe et un mur droit
            // ne se raccorderaient pas.
            double[] ref1 = MurRules.DecalerTrace(pts, new double[] { 0.1, 0.1 });
            for (int i = 0; i < 6; i++)
                Banc.Verifie("accord avec DecalerTrace [" + i + "]", g.Pts[i], ref1[i]);

            // Bulges absents (null) : tout est droit.
            Chemin sansBulges = MurArc.Offset(pts, null, 0.1);
            Banc.Verifie("bulges null : x du sommet", sansBulges.Pts[2], 0.9);
        }

        private static void OffsetTangent()
        {
            Banc.Groupe("MurArc — jonction tangente (le cas d'un mur courbe)");

            // Une droite (0,0)->(1,0) puis un quart de cercle (1,0)->(2,1) TANGENT :
            // centre (1,1), rayon 1. C'est ce que produit le mode Arc, qui part
            // toujours tangent au segment precedent.
            double bulge = MurArc.BulgeTangent(1, 0, 0, 2, 1);
            Banc.Verifie("l'arc tangent est un quart de cercle", bulge, Q);

            double[] pts = { 0, 0, 1, 0, 2, 1 };
            double[] bul = { 0, bulge };

            // Face interieure (+0.1) : rayon 0.9. L'extremite de la droite decalee et
            // le depart de l'arc decale tombent sur LE MEME point (1, 0.1) : la
            // jonction est deja fermee, aucun raccord n'est necessaire.
            Chemin dedans = MurArc.Offset(pts, bul, 0.1);
            Banc.Verifie("face +0.1 : sommets", dedans.NbPoints, 3);
            Banc.Verifie("face +0.1 : depart", dedans.Pts[1], 0.1);
            Banc.Verifie("face +0.1 : jonction x", dedans.Pts[2], 1.0);
            Banc.Verifie("face +0.1 : jonction y", dedans.Pts[3], 0.1);
            Banc.Verifie("face +0.1 : arrivee x", dedans.Pts[4], 1.9);
            Banc.Verifie("face +0.1 : arrivee y", dedans.Pts[5], 1.0);
            Banc.Verifie("face +0.1 : segment droit", dedans.Bulges[0], 0.0);
            Banc.Verifie("face +0.1 : bulge de l'arc", dedans.Bulges[1], Q);

            // Face exterieure (-0.1) : rayon 1.1, meme nombre de sommets, MEME bulge.
            // C'est la propriete qui donne une epaisseur de mur constante dans un
            // virage — une approximation par cordes ne l'aurait pas.
            Chemin dehors = MurArc.Offset(pts, bul, -0.1);
            Banc.Verifie("face -0.1 : sommets", dehors.NbPoints, 3);
            Banc.Verifie("face -0.1 : jonction y", dehors.Pts[3], -0.1);
            Banc.Verifie("face -0.1 : arrivee x", dehors.Pts[4], 2.1);
            Banc.Verifie("face -0.1 : bulge de l'arc", dehors.Bulges[1], Q);

            // L'epaisseur mesuree entre les deux faces, au milieu de l'arc : les deux
            // arcs sont concentriques (centre (1,1)), donc 1.1 - 0.9 = 0.2.
            double cxI, cyI, rI, a0I, swI, cxE, cyE, rE, a0E, swE;
            MurArc.DonneesArc(dedans.Pts[2], dedans.Pts[3], dedans.Pts[4], dedans.Pts[5],
                dedans.Bulges[1], out cxI, out cyI, out rI, out a0I, out swI);
            MurArc.DonneesArc(dehors.Pts[2], dehors.Pts[3], dehors.Pts[4], dehors.Pts[5],
                dehors.Bulges[1], out cxE, out cyE, out rE, out a0E, out swE);
            Banc.Verifie("les deux faces sont concentriques : cx", cxI, cxE);
            Banc.Verifie("les deux faces sont concentriques : cy", cyI, cyE);
            Banc.Verifie("epaisseur constante dans le virage", rE - rI, 0.2);
        }

        private static void Chanfrein()
        {
            Banc.Groupe("MurArc — chanfrein quand aucun raccord n'existe");

            // Repli a 180 deg : (0,0) -> (1,0) -> (0,0). Les deux droites decalees
            // sont parallelles et de sens OPPOSE : pas d'intersection, pas de milieu
            // possible. Un segment droit comble la jonction, et le chemin gagne un
            // sommet — 4 au lieu de 3.
            double[] pts = { 0, 0, 1, 0, 0, 0 };
            double[] bul = { 0, 0 };

            Chemin c = MurArc.Offset(pts, bul, 0.1);
            Banc.Verifie("repli : un sommet de plus", c.NbPoints, 4);
            Banc.Verifie("repli : sommet 0 y", c.Pts[1], 0.1);
            Banc.Verifie("repli : chanfrein depart y", c.Pts[3], 0.1);
            Banc.Verifie("repli : chanfrein arrivee y", c.Pts[5], -0.1);
            Banc.Verifie("repli : arrivee y", c.Pts[7], -0.1);
            Banc.Verifie("repli : trois segments droits", c.Bulges.Length, 3);
        }

        private static void Degenerescences()
        {
            Banc.Groupe("MurArc — offsets qui n'existent pas");

            // Un segment trop court entre deux angles fermes : apres raccord il est
            // parcouru a l'envers, l'offset « se scinde ».
            double[] v = { 0, 1, 0, 0, 0.1, 0, 0.1, 1 };
            double[] b = { 0, 0, 0 };
            Banc.Verifie("segment inverse par le raccord -> null", MurArc.Offset(v, b, 0.5), null);
            // Du cote oppose, le meme trace s'ecarte : l'offset existe.
            Banc.Verifie("de l'autre cote -> valide", MurArc.Offset(v, b, -0.5) != null, true);

            // Un seul point : rien a decaler.
            Banc.Verifie("un seul point -> null", MurArc.Offset(new double[] { 0, 0 }, null, 0.1), null);
            Banc.Verifie("chemin null -> null", MurArc.Offset(null, null, 0.1), null);

            // Deux points confondus : longueur nulle, pas de direction.
            Banc.Verifie("points confondus -> null",
                MurArc.Offset(new double[] { 0, 0, 0, 0 }, new double[] { 0 }, 0.1), null);
        }

        private static void InversionChemin()
        {
            Banc.Groupe("MurArc — inversion d'un chemin");

            // Parcourir un arc a l'envers inverse le sens de son balayage : les bulges
            // sont remis a l'envers ET changes de signe. L'oublier retourne les faces
            // d'un mur courbe.
            Chemin c = new Chemin
            {
                Pts = new double[] { 0, 0, 1, 0, 2, 1 },
                Bulges = new double[] { 0.25, -0.5 }
            };
            Chemin inv = MurArc.Inverser(c);

            Banc.Verifie("sommets a l'envers : x0", inv.Pts[0], 2.0);
            Banc.Verifie("sommets a l'envers : y0", inv.Pts[1], 1.0);
            Banc.Verifie("sommets a l'envers : x2", inv.Pts[4], 0.0);
            Banc.Verifie("bulges inverses et opposes [0]", inv.Bulges[0], 0.5);
            Banc.Verifie("bulges inverses et opposes [1]", inv.Bulges[1], -0.25);

            // Inverser deux fois redonne le chemin de depart.
            Chemin retour = MurArc.Inverser(inv);
            for (int i = 0; i < 6; i++)
                Banc.Verifie("double inversion : point [" + i + "]", retour.Pts[i], c.Pts[i]);
            for (int i = 0; i < 2; i++)
                Banc.Verifie("double inversion : bulge [" + i + "]", retour.Bulges[i], c.Bulges[i]);
        }

        /// <summary>
        /// Le moteur des murs, a l'echelle d'une VOIRIE. C'est ce que `VOIRIE` reutilise
        /// desormais : une voie de 7 m est geometriquement le meme objet qu'un mur de 7 m,
        /// mais la demi-largeur y est GRANDE devant les rayons courants, et c'est la que
        /// l'offset d'un arc cesse d'exister.
        /// </summary>
        private static void EchelleVoirie()
        {
            Banc.Groupe("MurArc a l'echelle d'une voirie");

            // Quart de cercle de rayon 50, de (50,0) a (0,50), centre a l'origine.
            double bulge = Math.Tan(Math.PI / 8);          // tan(90/4)
            double[] axe = { 50, 0, 0, 50 };
            double[] bul = { bulge };

            Banc.Verifie("rayon de l'axe", MurArc.RayonArc(50, 0, 0, 50, bulge), 50.0);

            // Une voie de 7 m : les deux bords sont des arcs CONCENTRIQUES de rayon
            // 46,5 et 53,5 — et le bulge est conserve, parce qu'un offset concentrique
            // ne change pas l'angle balaye.
            // Le signe : pour cet arc parcouru dans le sens trigonometrique, le centre
            // est a GAUCHE, donc un offset POSITIF va vers le centre — le bord interieur.
            Chemin interieur = MurArc.Offset(axe, bul, 3.5);
            Chemin exterieur = MurArc.Offset(axe, bul, -3.5);
            Banc.Verifie("bord interieur existe", interieur != null, true);
            Banc.Verifie("bord exterieur existe", exterieur != null, true);
            Banc.Verifie("rayon du bord interieur",
                MurArc.RayonArc(interieur.Pts[0], interieur.Pts[1],
                                interieur.Pts[2], interieur.Pts[3], interieur.Bulges[0]), 46.5);
            Banc.Verifie("rayon du bord exterieur",
                MurArc.RayonArc(exterieur.Pts[0], exterieur.Pts[1],
                                exterieur.Pts[2], exterieur.Pts[3], exterieur.Bulges[0]), 53.5);
            Banc.Verifie("bulge conserve a l'interieur", interieur.Bulges[0], bulge);
            Banc.Verifie("bulge conserve a l'exterieur", exterieur.Bulges[0], bulge);

            // La chaussee suit l'arc : le contour ferme a bien des bulges NON NULS. C'est
            // ce qui permet a la hachure de suivre le virage au lieu de le couper a la
            // corde.
            Chemin anneau = MurRules.ContourTronconArc(axe, bul, 7.0);
            Banc.Verifie("contour de chaussee existe", anneau != null, true);
            bool aUnArc = false;
            foreach (double b in anneau.Bulges) if (Math.Abs(b) >= MurArc.EpsBulge) aUnArc = true;
            Banc.Verifie("le contour porte des arcs", aUnArc, true);

            // Un virage plus serre que la demi-largeur : le bord interieur se recouperait,
            // il n'existe AUCUN contour. C'est la base geometrique du refus que la commande
            // oppose a la saisie — et ce n'est pas une norme de giration, qu'on n'a pas.
            double[] serre = { 3, 0, 0, 3 };               // quart de cercle de rayon 3
            Banc.Verifie("rayon 3 < demi-largeur 3,5 : pas de bord interieur",
                MurArc.Offset(serre, bul, 3.5), null);
            // Le bord EXTERIEUR, lui, existe toujours : c'est bien l'interieur qui limite.
            Banc.Verifie("mais le bord exterieur existe",
                MurArc.Offset(serre, bul, -3.5) != null, true);

            // Pile a la demi-largeur, l'arc interieur degenere en un point.
            Banc.Verifie("rayon 3,5 = demi-largeur : degenere",
                MurArc.Offset(new double[] { 3.5, 0, 0, 3.5 }, bul, 3.5), null);

            // Et la longueur developpee d'un quart de cercle de rayon 50 vaut bien
            // 50 x pi/2 — un chainage de voirie se lit le long de l'axe.
            Banc.Verifie("longueur developpee de l'axe",
                MurArc.LongueurChemin(axe, bul), 50.0 * Math.PI / 2.0);
        }
    }
}
