using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Batiment;
using AutoCADExtensions.Modules.Canalisations;

namespace ArodTests
{
    /// <summary>
    /// `RACCORDER`, refondee. Six defauts trouves a l'audit, dont trois destructeurs : pas
    /// de recherche des bouts les plus proches, perte de TOUS les arcs, aucun controle de
    /// distance, ecrasement des donnees du second, etiquette orpheline, sens d'ecoulement
    /// muet.
    /// </summary>
    internal static class TestsRaccord
    {
        internal static void Tout()
        {
            Bouts();
            Tolerance();
            Donnees();
            FusionDroite();
            FusionArcs();
            FusionRetournee();
            LongueurConservee();
            Degenerescences();
        }

        private static Chemin C(double[] pts, params double[] bulges)
        {
            return new Chemin { Pts = pts, Bulges = bulges };
        }

        private static void Bouts()
        {
            Banc.Groupe("RaccordRules.Choisir — les quatre couples de bouts");

            // A va de (0,0) a (10,0). Les quatre positions possibles de B.
            double[] a = { 0, 0, 10, 0 };

            // fin A -> debut B : rien a retourner.
            Raccord r = RaccordRules.Choisir(a, new double[] { 10, 0, 20, 0 });
            Banc.Verifie("fin->debut : possible", r.Possible, true);
            Banc.Verifie("fin->debut : aucun retournement",
                r.InverserPremier || r.InverserSecond, false);
            Banc.Verifie("fin->debut : bouts confondus", r.BoutsConfondus, true);
            Banc.Verifie("fin->debut : ecart nul", r.Ecart, 0.0);

            // fin A -> fin B : B est tracee a contre-courant, il faut la retourner.
            r = RaccordRules.Choisir(a, new double[] { 20, 0, 10, 0 });
            Banc.Verifie("fin->fin : retourner le SECOND", r.InverserSecond, true);
            Banc.Verifie("fin->fin : pas le premier", r.InverserPremier, false);

            // debut A -> debut B : c'est A qui est a contre-courant.
            r = RaccordRules.Choisir(a, new double[] { 0, 0, -10, 0 });
            Banc.Verifie("debut->debut : retourner le PREMIER", r.InverserPremier, true);
            Banc.Verifie("debut->debut : pas le second", r.InverserSecond, false);

            // debut A -> fin B : les deux.
            r = RaccordRules.Choisir(a, new double[] { -10, 0, 0, 0 });
            Banc.Verifie("debut->fin : retourner les DEUX",
                r.InverserPremier && r.InverserSecond, true);

            // Le couple le plus PROCHE gagne, meme s'il demande un retournement — c'est
            // tout ce que l'ancienne commande ne faisait pas.
            r = RaccordRules.Choisir(a, new double[] { 10.1, 0, 30, 0 });
            Banc.Verifie("le plus proche gagne : debut de B a 0,1 m",
                r.InverserSecond, false);
            r = RaccordRules.Choisir(a, new double[] { 30, 0, 10.1, 0 });
            Banc.Verifie("le plus proche gagne : fin de B a 0,1 m",
                r.InverserSecond, true);
            Banc.Verifie("ecart lu", r.Ecart, 0.1);
        }

        private static void Tolerance()
        {
            Banc.Groupe("RaccordRules.Choisir — la tolerance");

            double[] a = { 0, 0, 10, 0 };

            // Pile a la tolerance : accepte.
            Raccord r = RaccordRules.Choisir(a, new double[] { 10.6, 0, 20, 0 });
            Banc.Verifie("pile a 0,60 m : accepte", r.Possible, true);
            Banc.Verifie("pas confondus", r.BoutsConfondus, false);

            // Juste au-dela : refuse, AVEC une raison.
            r = RaccordRules.Choisir(a, new double[] { 10.7, 0, 20, 0 });
            Banc.Verifie("0,70 m : refuse", r.Possible, false);
            Banc.Verifie("refus explique", r.Refus != null && r.Refus.Length > 20, true);
            Banc.Verifie("le refus donne l'ecart", r.Refus.Contains("0.7"), true);

            // Deux canalisations aux deux bouts du plan : l'ancienne les joignait en
            // silence par un segment droit de 200 m.
            r = RaccordRules.Choisir(a, new double[] { 200, 200, 210, 200 });
            Banc.Verifie("aux deux bouts du plan : refuse", r.Possible, false);

            Banc.Verifie("la tolerance est celle du fil d'eau",
                RaccordRules.EcartMax,
                AutoCADExtensions.Modules.Assainissement.FilEauRules.ToleranceRaccord);
        }

        private static void Donnees()
        {
            Banc.Groupe("RaccordRules.RefusDonnees");

            Banc.Verifie("identiques : aucun refus",
                RaccordRules.RefusDonnees(125, "PVC", 2.0, 125, "PVC", 2.0), null);
            Banc.Verifie("casse du materiau ignoree",
                RaccordRules.RefusDonnees(125, "PVC", 2.0, 125, "pvc", 2.0), null);
            Banc.Verifie("pentes inconnues des deux cotes : aucun refus",
                RaccordRules.RefusDonnees(125, "PVC", double.NaN, 125, "PVC", double.NaN),
                null);

            // Un diametre different n'est pas un empechement technique : c'est une
            // INFORMATION que la fusion effacerait.
            string r = RaccordRules.RefusDonnees(160, "PVC", 2.0, 125, "PVC", 2.0);
            Banc.Verifie("diametre different : refus", r != null, true);
            Banc.Verifie("le refus nomme le diametre", r.Contains("diamètre"), true);
            Banc.Verifie("et donne les deux valeurs",
                r.Contains("Ø160") && r.Contains("Ø125"), true);
            Banc.Verifie("et renvoie aux deux portions", r.Contains("portions"), true);

            r = RaccordRules.RefusDonnees(125, "PVC", 2.0, 125, "F", 2.0);
            Banc.Verifie("materiau different : refus", r != null, true);
            Banc.Verifie("le refus nomme le materiau", r.Contains("matériau"), true);

            // Le piege du NaN : une comparaison naive manquerait cette frontiere, parce
            // que Math.Abs(NaN - 2) > 1e-9 vaut FAUX.
            r = RaccordRules.RefusDonnees(125, "PVC", double.NaN, 125, "PVC", 2.0);
            Banc.Verifie("pente connue d'un seul cote : refus", r != null, true);
            Banc.Verifie("le refus nomme la pente", r.Contains("pente"), true);
            Banc.Verifie("et dit laquelle est inconnue", r.Contains("inconnue"), true);

            r = RaccordRules.RefusDonnees(160, "F", 3.0, 125, "PVC", 2.0);
            Banc.Verifie("les trois a la fois : les trois cites",
                r.Contains("diamètre") && r.Contains("matériau") && r.Contains("pente"), true);
        }

        private static void FusionDroite()
        {
            Banc.Groupe("RaccordRules.Fusionner — droit");

            Chemin a = C(new double[] { 0, 0, 10, 0 }, 0);
            Chemin b = C(new double[] { 10, 0, 20, 0 }, 0);
            Raccord r = RaccordRules.Choisir(a.Pts, b.Pts);
            Chemin f = RaccordRules.Fusionner(a, b, r);

            // Bouts confondus : le sommet du joint n'est ecrit QU'UNE FOIS.
            Banc.Verifie("3 sommets, pas 4", f.NbPoints, 3);
            Banc.Verifie("2 bulges", f.Bulges.Length, 2);
            Banc.Verifie("le joint est bien a 10", f.Pts[2], 10.0);
            Banc.Verifie("le bout est bien a 20", f.Pts[4], 20.0);

            // Avec un ecart : le sommet est ecrit DEUX fois et le segment qui les relie
            // est droit — on n'a aucune raison d'y mettre une courbure.
            Chemin b2 = C(new double[] { 10.3, 0, 20, 0 }, 0);
            Raccord r2 = RaccordRules.Choisir(a.Pts, b2.Pts);
            Chemin f2 = RaccordRules.Fusionner(a, b2, r2);
            Banc.Verifie("ecart : 4 sommets", f2.NbPoints, 4);
            Banc.Verifie("ecart : le segment de jonction est droit", f2.Bulges[1], 0.0);
        }

        private static void FusionArcs()
        {
            Banc.Groupe("RaccordRules.Fusionner — les ARCS, que l'ancienne perdait");

            double q = Math.Tan(Math.PI / 8);          // quart de cercle

            // A : un segment droit puis un quart de cercle. B : un quart de cercle.
            Chemin a = C(new double[] { -5, 0, 0, 0, 1, 1 }, 0, q);
            Chemin b = C(new double[] { 1, 1, 2, 2 }, q);

            Raccord r = RaccordRules.Choisir(a.Pts, b.Pts);
            Banc.Verifie("bouts confondus", r.BoutsConfondus, true);
            Chemin f = RaccordRules.Fusionner(a, b, r);

            Banc.Verifie("4 sommets", f.NbPoints, 4);
            Banc.Verifie("3 bulges", f.Bulges.Length, 3);
            Banc.Verifie("le droit reste droit", f.Bulges[0], 0.0);
            Banc.Verifie("l'arc de A est CONSERVE", f.Bulges[1], q);
            // C'est le controle qui compte : l'ancienne commande ecrivait 0 ici.
            Banc.Verifie("l'arc de B est CONSERVE", f.Bulges[2], q);

            // Deux arcs de part et d'autre du joint, avec un ecart : les deux survivent et
            // le segment de jonction reste droit entre eux.
            Chemin b2 = C(new double[] { 1.2, 1, 2.2, 2 }, -q);
            Raccord r2 = RaccordRules.Choisir(a.Pts, b2.Pts);
            Chemin f2 = RaccordRules.Fusionner(a, b2, r2);
            Banc.Verifie("ecart : 5 sommets", f2.NbPoints, 5);
            Banc.Verifie("ecart : arc de A conserve", f2.Bulges[1], q);
            Banc.Verifie("ecart : jonction droite", f2.Bulges[2], 0.0);
            Banc.Verifie("ecart : arc de B conserve, signe compris", f2.Bulges[3], -q);
        }

        private static void FusionRetournee()
        {
            Banc.Groupe("RaccordRules.Fusionner — avec retournement");

            double q = Math.Tan(Math.PI / 8);

            // B est tracee a contre-courant : sa FIN touche la fin de A. La retourner doit
            // NEGER et RENVERSER ses bulges — ce que MurArc.Inverser fait.
            Chemin a = C(new double[] { 0, 0, 10, 0 }, 0);
            Chemin b = C(new double[] { 20, 5, 15, 2, 10, 0 }, q, 0);

            Raccord r = RaccordRules.Choisir(a.Pts, b.Pts);
            Banc.Verifie("retourner le second", r.InverserSecond, true);
            Banc.Verifie("bouts confondus", r.BoutsConfondus, true);

            Chemin f = RaccordRules.Fusionner(a, b, r);
            Banc.Verifie("4 sommets", f.NbPoints, 4);
            // B retournee se lit (10,0) -> (15,2) -> (20,5), bulges [-0, -q].
            Banc.Verifie("B retournee : 1er sommet apres le joint", f.Pts[4], 15.0);
            Banc.Verifie("B retournee : dernier sommet", f.Pts[6], 20.0);
            Banc.Verifie("B retournee : bulge du 1er segment", f.Bulges[1], 0.0);
            Banc.Verifie("B retournee : bulge NEGE et RENVERSE", f.Bulges[2], -q);

            // Les deux retournees : le resultat part de la fin de A.
            Chemin b3 = C(new double[] { -10, 0, 0, 0 }, 0);
            Raccord r3 = RaccordRules.Choisir(a.Pts, b3.Pts);
            Banc.Verifie("les deux retournees",
                r3.InverserPremier && r3.InverserSecond, true);
            Chemin f3 = RaccordRules.Fusionner(a, b3, r3);
            Banc.Verifie("part de la fin de A", f3.Pts[0], 10.0);
            Banc.Verifie("finit au debut de B", f3.Pts[f3.Pts.Length - 2], -10.0);
        }

        private static void LongueurConservee()
        {
            Banc.Groupe("RaccordRules.Fusionner — la longueur developpee se conserve");

            double q = Math.Tan(Math.PI / 8);

            // Un invariant qui mord : la longueur de la fusion vaut la somme des deux,
            // plus l'ecart. Si les bulges etaient perdus, la fusion serait PLUS COURTE —
            // c'est exactement ce que faisait l'ancienne commande.
            Chemin a = C(new double[] { 0, 0, 5, 0, 6, 1 }, 0, q);
            Chemin b = C(new double[] { 6, 1, 7, 2, 12, 2 }, q, 0);

            double la = MurArc.LongueurChemin(a.Pts, a.Bulges);
            double lb = MurArc.LongueurChemin(b.Pts, b.Bulges);

            Raccord r = RaccordRules.Choisir(a.Pts, b.Pts);
            Chemin f = RaccordRules.Fusionner(a, b, r);
            double lf = MurArc.LongueurChemin(f.Pts, f.Bulges);

            Banc.Verifie("longueur conservee", lf, la + lb);

            // Et le controle qui donne du mordant : en ignorant les bulges, la meme
            // fusion serait STRICTEMENT plus courte.
            double[] sansBulges = new double[f.Bulges.Length];
            Banc.Verifie("sans les bulges, ce serait plus court",
                MurArc.LongueurChemin(f.Pts, sansBulges) < lf - 1e-6, true);

            // Avec un ecart, la longueur gagne exactement l'ecart.
            Chemin b2 = C(new double[] { 6.25, 1, 7.25, 2, 12, 2 }, q, 0);
            Raccord r2 = RaccordRules.Choisir(a.Pts, b2.Pts);
            Chemin f2 = RaccordRules.Fusionner(a, b2, r2);
            Banc.Verifie("longueur = somme + ecart",
                MurArc.LongueurChemin(f2.Pts, f2.Bulges),
                la + MurArc.LongueurChemin(b2.Pts, b2.Bulges) + r2.Ecart);
        }

        private static void Degenerescences()
        {
            Banc.Groupe("RaccordRules — les refus de bornes");

            Banc.Verifie("premier null", RaccordRules.Choisir(null, new double[] { 0, 0, 1, 0 }).Possible, false);
            Banc.Verifie("second null", RaccordRules.Choisir(new double[] { 0, 0, 1, 0 }, null).Possible, false);
            Banc.Verifie("un seul point", RaccordRules.Choisir(new double[] { 0, 0 },
                new double[] { 0, 0, 1, 0 }).Possible, false);
            Banc.Verifie("un seul point : explique",
                RaccordRules.Choisir(new double[] { 0, 0 },
                    new double[] { 0, 0, 1, 0 }).Refus != null, true);

            Chemin a = C(new double[] { 0, 0, 10, 0 }, 0);
            Chemin b = C(new double[] { 10, 0, 20, 0 }, 0);
            Banc.Verifie("fusion sans raccord -> null", RaccordRules.Fusionner(a, b, null), null);
            Banc.Verifie("fusion d'un raccord refuse -> null",
                RaccordRules.Fusionner(a, b, new Raccord { Possible = false }), null);
            Banc.Verifie("fusion avec un chemin null -> null",
                RaccordRules.Fusionner(null, b, RaccordRules.Choisir(a.Pts, b.Pts)), null);
        }
    }
}
