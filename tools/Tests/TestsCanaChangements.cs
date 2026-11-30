using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Canalisations;

namespace ArodTests
{
    /// <summary>
    /// Changement de diametre ou de materiau EN COURS DE ROUTE : decoupage en portions
    /// homogenes, et les textes d'annotation.
    ///
    /// Port du modele d'« assocs » de l'app (`arod-cana-assocs.js`) : une portion
    /// homogene par assoc, et les codes AUG / RED / CHG de `_obsFromPair`.
    /// </summary>
    internal static class TestsCanaChangements
    {
        internal static void Tout()
        {
            Decoupage();
            Cumul();
            SansEffet();
            Refus();
            CodesEtTextes();
            Metrage();
            CanalisationCourbe();
            Pentes();
            LaSituation();
        }

        private static void Pentes()
        {
            Banc.Groupe("CanalisationRules.MemePente — le piege du NaN");

            // Une comparaison naive se tromperait : Math.Abs(NaN - 2) > 1e-9 vaut FAUX,
            // parce que toute comparaison avec NaN est fausse. Une pente qui passe de
            // « non renseignee » a 2 % n'ouvrirait donc aucune frontiere.
            Banc.Verifie("deux absentes : la meme",
                CanalisationRules.MemePente(double.NaN, double.NaN), true);
            Banc.Verifie("absente vs 2 % : DIFFERENTE",
                CanalisationRules.MemePente(double.NaN, 2), false);
            Banc.Verifie("2 % vs absente : DIFFERENTE",
                CanalisationRules.MemePente(2, double.NaN), false);
            Banc.Verifie("2 % vs 2 % : la meme", CanalisationRules.MemePente(2, 2), true);
            Banc.Verifie("2 % vs 3 % : differente", CanalisationRules.MemePente(2, 3), false);
            Banc.Verifie("ecart negligeable : la meme",
                CanalisationRules.MemePente(2, 2 + 1e-12), true);

            Banc.Groupe("CanalisationRules.DecouperTroncons — la pente par PORTION");

            double[] trace = Trace();   // trois segments de 10 m

            // Pente uniforme : une seule portion, qui la porte.
            List<CanalisationRules.TronconCana> un = CanalisationRules.DecouperTroncons(
                trace, null, null, 125, "PVC", 2.0);
            Banc.Verifie("pente uniforme -> une portion", un.Count, 1);
            Banc.Verifie("  -> et elle la porte", un[0].Pente, 2.0);

            // Sans pente : la portion le dit, plutot que de pretendre a une valeur.
            List<CanalisationRules.TronconCana> sans = CanalisationRules.DecouperTroncons(
                trace, null, null, 125, "PVC");
            Banc.Verifie("surcharge sans pente : NaN", double.IsNaN(sans[0].Pente), true);

            // Changement de pente SEUL : il ouvre une portion. C'est ce qui lui donne un
            // sens — une polyligne est une canalisation pour FILEAU, et une canalisation a
            // UNE pente.
            List<CanalisationRules.ChangementCana> ch = new List<CanalisationRules.ChangementCana>
            {
                new CanalisationRules.ChangementCana { SegIndex = 2, Pente = 0.5 }
            };
            List<CanalisationRules.TronconCana> deux = CanalisationRules.DecouperTroncons(
                trace, null, ch, 125, "PVC", 2.0);
            Banc.Verifie("changement de pente -> deux portions", deux.Count, 2);
            Banc.Verifie("1re portion : 2 %", deux[0].Pente, 2.0);
            Banc.Verifie("2e portion : 0,5 %", deux[1].Pente, 0.5);
            // Le diametre et le materiau, eux, sont conserves.
            Banc.Verifie("2e portion : diametre conserve", deux[1].DiametreMm, 125.0);
            Banc.Verifie("2e portion : materiau conserve", deux[1].Materiau, "PVC");
            // Et les deux portions portent donc la MEME etiquette : voulu, puisque le plan
            // n'affiche pas la pente.
            Banc.Verifie("meme etiquette sur les deux portions",
                CanalisationRules.Etiquette(deux[0].Materiau, deux[0].DiametreMm),
                CanalisationRules.Etiquette(deux[1].Materiau, deux[1].DiametreMm));

            // Donner la pente quand il n'y en avait pas ouvre aussi une portion : c'est
            // exactement le cas que le piege du NaN aurait laisse passer.
            List<CanalisationRules.TronconCana> apparue = CanalisationRules.DecouperTroncons(
                trace, null, ch, 125, "PVC");
            Banc.Verifie("pente apparue -> deux portions", apparue.Count, 2);
            Banc.Verifie("  -> la 1re n'en a pas", double.IsNaN(apparue[0].Pente), true);
            Banc.Verifie("  -> la 2e en a une", apparue[1].Pente, 0.5);

            // Redonner la MEME pente ne coupe pas.
            List<CanalisationRules.ChangementCana> idem = new List<CanalisationRules.ChangementCana>
            {
                new CanalisationRules.ChangementCana { SegIndex = 2, Pente = 2.0 }
            };
            Banc.Verifie("meme pente -> une seule portion",
                CanalisationRules.DecouperTroncons(trace, null, idem, 125, "PVC", 2.0).Count, 1);

            // Pente nulle : une valeur comme une autre, et differente de « absente ».
            List<CanalisationRules.ChangementCana> nulle = new List<CanalisationRules.ChangementCana>
            {
                new CanalisationRules.ChangementCana { SegIndex = 1, Pente = 0 }
            };
            List<CanalisationRules.TronconCana> zero = CanalisationRules.DecouperTroncons(
                trace, null, nulle, 125, "PVC", 2.0);
            Banc.Verifie("pente nulle -> deux portions", zero.Count, 2);
            Banc.Verifie("  -> et elle vaut zero", zero[1].Pente, 0.0);

            // Pente ET diametre au meme point : UNE frontiere, pas deux.
            List<CanalisationRules.ChangementCana> cumul = new List<CanalisationRules.ChangementCana>
            {
                new CanalisationRules.ChangementCana { SegIndex = 1, DiametreMm = 160, Pente = 1.0 }
            };
            List<CanalisationRules.TronconCana> tc = CanalisationRules.DecouperTroncons(
                trace, null, cumul, 125, "PVC", 2.0);
            Banc.Verifie("diametre + pente -> deux portions", tc.Count, 2);
            Banc.Verifie("  -> diametre", tc[1].DiametreMm, 160.0);
            Banc.Verifie("  -> pente", tc[1].Pente, 1.0);

            // Le changement de pente n'est PAS annote : l'app ne produit d'observation que
            // pour la section (AUG/RED) et le materiau (CHG).
            Banc.Verifie("un changement de pente seul ne s'annote pas",
                CanalisationRules.Changements(125, "PVC", 125, "PVC").Count, 0);
        }

        private static void CanalisationCourbe()
        {
            Banc.Groupe("Canalisation COURBE — le decoupage ne perd rien");

            // Un collecteur droit puis en quart de cercle, avec un changement de diametre
            // en pleine courbe. C'est le cas que le mode arc de CANALISATION produit.
            double Q = Math.Sqrt(2) - 1;
            double[] trace = { 0, 0, 1, 0, 2, 1, 3, 1 };
            double[] bul = { 0, Q, 0 };
            double[] larg = { 125, 125, 160 };          // changement au 3e segment

            // L'arc va de (1,0) a (2,1) : sa corde vaut sqrt(2) et, pour un bulge de
            // tan(pi/8), son RAYON vaut 1 — donc sa longueur developpee vaut pi/2, soit
            // 11 % de plus que sa corde.
            double avant = CanalisationRules.LongueurDeveloppee(trace, bul);
            Banc.Verifie("longueur developpee du trace", avant, 1 + Math.PI / 2 + 1);
            Banc.Verifie("  -> et c'est plus que les cordes",
                avant - CanalisationRules.LongueurDeveloppee(trace, null),
                Math.PI / 2 - Math.Sqrt(2));

            List<CanalisationRules.ChangementCana> ch = new List<CanalisationRules.ChangementCana>
            {
                new CanalisationRules.ChangementCana { SegIndex = 2, DiametreMm = 160 }
            };
            List<CanalisationRules.TronconCana> t = CanalisationRules.DecouperTroncons(
                trace, bul, ch, 125, "PVC");

            Banc.Verifie("deux portions", t.Count, 2);
            Banc.Verifie("1re portion : l'arc est dedans", t[0].Bulges[1], Q);
            Banc.Verifie("1re portion : diametre", t[0].DiametreMm, 125.0);
            Banc.Verifie("2e portion : droite", t[1].Bulges, null);
            Banc.Verifie("2e portion : diametre", t[1].DiametreMm, 160.0);

            // L'INVARIANT qui compte : la somme des longueurs developpees des portions
            // redonne celle du trace. Un bulge perdu au decoupage se verrait ici — la
            // corde d'un quart de cercle est 10 % plus courte que son arc.
            double apres = 0;
            for (int k = 0; k < t.Count; k++)
                apres += CanalisationRules.LongueurDeveloppee(t[k].Pts, t[k].Bulges);
            Banc.Verifie("les portions refont la longueur totale", apres, avant);

            // Et pour montrer que le controle a du mordant : la meme somme en IGNORANT
            // les bulges serait plus courte.
            double cordes = 0;
            for (int k = 0; k < t.Count; k++)
                cordes += CanalisationRules.LongueurDeveloppee(t[k].Pts, null);
            Banc.Verifie("sans les bulges, ce serait plus court", cordes < avant - 0.05, true);

            // Un metrage au milieu de la portion courbe doit tomber SUR l'arc.
            // Mi-arc : 1 m de droit, puis la moitie de pi/2.
            CanalisationRules.Insertion ins = CanalisationRules.InsererAuMetrage(
                t[0].Pts, t[0].Bulges, 1 + Math.PI / 4);
            Banc.Verifie("metrage en pleine courbe : un sommet de plus",
                ins.Pts.Length / 2, t[0].Pts.Length / 2 + 1);
            // Le quart de cercle va de (1,0) a (2,1), centre (1,1), rayon 1 : son milieu
            // est a 45 deg, donc en (1 + sin45 ; 1 - cos45).
            Banc.Verifie("  -> x sur l'arc", ins.Pts[4], 1 + Math.Sqrt(2) / 2);
            Banc.Verifie("  -> y sur l'arc", ins.Pts[5], 1 - Math.Sqrt(2) / 2);
        }

        private static void Metrage()
        {
            Banc.Groupe("CanalisationRules.InsererAuMetrage — couper a un metrage");

            // Deux segments de 10 m : la longueur developpee vaut 20.
            double[] t = { 0, 0, 10, 0, 20, 0 };
            Banc.Verifie("longueur developpee d'un trace droit",
                CanalisationRules.LongueurDeveloppee(t, null), 20.0);

            // Couper a 15 m : dans le second segment, a mi-longueur.
            CanalisationRules.Insertion i15 = CanalisationRules.InsererAuMetrage(t, null, 15);
            Banc.Verifie("15 m : un sommet de plus", i15.Pts.Length / 2, 4);
            Banc.Verifie("15 m : index du sommet insere", i15.IndexNouveau, 2);
            Banc.Verifie("15 m : x du sommet", i15.Pts[4], 15.0);
            Banc.Verifie("15 m : y du sommet", i15.Pts[5], 0.0);
            Banc.Verifie("15 m : les sommets d'origine suivent", i15.Pts[6], 20.0);
            Banc.Verifie("15 m : trois segments", i15.Bulges.Length, 3);

            // Couper a 5 m : dans le premier segment.
            CanalisationRules.Insertion i5 = CanalisationRules.InsererAuMetrage(t, null, 5);
            Banc.Verifie("5 m : index du sommet insere", i5.IndexNouveau, 1);
            Banc.Verifie("5 m : x du sommet", i5.Pts[2], 5.0);
            Banc.Verifie("5 m : le sommet d'origine suit", i5.Pts[4], 10.0);

            // PILE sur un sommet existant : rien n'est insere, le sommet est simplement
            // designe. Inserer donnerait un sommet double, donc un segment de longueur
            // nulle, que tout le reste du module refuse.
            CanalisationRules.Insertion i10 = CanalisationRules.InsererAuMetrage(t, null, 10);
            Banc.Verifie("pile sur un sommet : aucun ajout", i10.Pts.Length / 2, 3);
            Banc.Verifie("pile sur un sommet : il est designe", i10.IndexNouveau, 1);
            Banc.Verifie("pile sur un sommet : c'est le bon", i10.Pts[2], 10.0);

            // Les extremites ne coupent rien.
            Banc.Verifie("0 m -> null", CanalisationRules.InsererAuMetrage(t, null, 0), null);
            Banc.Verifie("20 m (le bout) -> null", CanalisationRules.InsererAuMetrage(t, null, 20), null);
            Banc.Verifie("au-dela -> null", CanalisationRules.InsererAuMetrage(t, null, 25), null);
            Banc.Verifie("negatif -> null", CanalisationRules.InsererAuMetrage(t, null, -3), null);
            Banc.Verifie("un seul point -> null",
                CanalisationRules.InsererAuMetrage(new double[] { 0, 0 }, null, 1), null);

            // Le metrage suit le TRACE, pas le vol d'oiseau : sur un coude 3-4-5, 7 m
            // tombe a 2 m sur la seconde branche.
            double[] coude = { 0, 0, 3, 0, 3, 4 };
            CanalisationRules.Insertion ic = CanalisationRules.InsererAuMetrage(coude, null, 5);
            Banc.Verifie("coude : x", ic.Pts[4], 3.0);
            Banc.Verifie("coude : y a 2 m sur la 2e branche", ic.Pts[5], 2.0);

            Banc.Groupe("CanalisationRules.InsererAuMetrage — couper dans un ARC");

            // Quart de cercle unite de (1,0) a (0,1), bulge tan(pi/8). Sa longueur
            // developpee vaut pi/2, pas la corde sqrt(2) : c'est ce que mesure un metrage.
            double Q = Math.Sqrt(2) - 1;
            double[] arc = { 1, 0, 0, 1 };
            double[] bul = { Q };
            Banc.Verifie("longueur developpee d'un arc",
                CanalisationRules.LongueurDeveloppee(arc, bul), Math.PI / 2);

            // A mi-arc : le point est a 45 deg sur le cercle unite.
            CanalisationRules.Insertion ia = CanalisationRules.InsererAuMetrage(arc, bul, Math.PI / 4);
            Banc.Verifie("mi-arc : trois sommets", ia.Pts.Length / 2, 3);
            Banc.Verifie("mi-arc : x du sommet", ia.Pts[2], Math.Sqrt(2) / 2);
            Banc.Verifie("mi-arc : y du sommet", ia.Pts[3], Math.Sqrt(2) / 2);

            // Les deux moities sont des arcs de MEME cercle : le bulge valant
            // tan(balayage / 4), chaque moitie vaut tan(pi/16). Prendre la corde a la
            // place aurait deplace le trait.
            Banc.Verifie("mi-arc : bulge de la 1re moitie", ia.Bulges[0], Math.Tan(Math.PI / 16));
            Banc.Verifie("mi-arc : bulge de la 2e moitie", ia.Bulges[1], Math.Tan(Math.PI / 16));

            // La verification qui compte : les deux moities ont le MEME centre et le MEME
            // rayon que l'arc d'origine.
            double cx, cy, r, a0, sweep;
            AutoCADExtensions.Modules.Batiment.MurArc.DonneesArc(
                ia.Pts[0], ia.Pts[1], ia.Pts[2], ia.Pts[3], ia.Bulges[0],
                out cx, out cy, out r, out a0, out sweep);
            Banc.Verifie("1re moitie : meme centre x", cx, 0.0);
            Banc.Verifie("1re moitie : meme centre y", cy, 0.0);
            Banc.Verifie("1re moitie : meme rayon", r, 1.0);
            AutoCADExtensions.Modules.Batiment.MurArc.DonneesArc(
                ia.Pts[2], ia.Pts[3], ia.Pts[4], ia.Pts[5], ia.Bulges[1],
                out cx, out cy, out r, out a0, out sweep);
            Banc.Verifie("2e moitie : meme centre x", cx, 0.0);
            Banc.Verifie("2e moitie : meme rayon", r, 1.0);

            // Et la somme des deux longueurs redonne celle de l'arc.
            Banc.Verifie("les deux moities refont l'arc",
                CanalisationRules.LongueurDeveloppee(ia.Pts, ia.Bulges), Math.PI / 2);
        }

        /// <summary>Un trace droit de quatre points : trois segments de 10 m.</summary>
        private static double[] Trace()
        {
            return new double[] { 0, 0, 10, 0, 20, 0, 30, 0 };
        }

        private static void Decoupage()
        {
            Banc.Groupe("CanalisationRules.DecouperTroncons — portions homogenes");

            // Sans changement : une seule portion, qui couvre tout.
            List<CanalisationRules.TronconCana> un = CanalisationRules.DecouperTroncons(
                Trace(), null, null, 125, "PVC");
            Banc.Verifie("aucun changement -> une portion", un.Count, 1);
            Banc.Verifie("  -> quatre sommets", un[0].Pts.Length / 2, 4);
            Banc.Verifie("  -> diametre", un[0].DiametreMm, 125.0);
            Banc.Verifie("  -> materiau", un[0].Materiau, "PVC");
            Banc.Verifie("  -> du segment 0", un[0].SegDebut, 0);
            Banc.Verifie("  -> au segment 3 exclu", un[0].SegFin, 3);

            // Changement de diametre au 2e segment : deux portions.
            List<CanalisationRules.ChangementCana> ch = new List<CanalisationRules.ChangementCana>
            {
                new CanalisationRules.ChangementCana { SegIndex = 1, DiametreMm = 160 }
            };
            List<CanalisationRules.TronconCana> deux = CanalisationRules.DecouperTroncons(
                Trace(), null, ch, 125, "PVC");
            Banc.Verifie("changement de diametre -> deux portions", deux.Count, 2);
            Banc.Verifie("1re portion : diametre", deux[0].DiametreMm, 125.0);
            Banc.Verifie("1re portion : deux sommets", deux[0].Pts.Length / 2, 2);
            Banc.Verifie("2e portion : diametre", deux[1].DiametreMm, 160.0);
            Banc.Verifie("2e portion : trois sommets", deux[1].Pts.Length / 2, 3);
            // Le point de frontiere appartient aux DEUX : sinon le trait serait coupe.
            Banc.Verifie("frontiere partagee : fin de la 1re", deux[0].Pts[2], 10.0);
            Banc.Verifie("frontiere partagee : debut de la 2e", deux[1].Pts[0], 10.0);
            // Le materiau non nomme est CONSERVE.
            Banc.Verifie("2e portion : materiau conserve", deux[1].Materiau, "PVC");

            // Changement de materiau seul.
            List<CanalisationRules.ChangementCana> cm = new List<CanalisationRules.ChangementCana>
            {
                new CanalisationRules.ChangementCana { SegIndex = 2, Materiau = "F" }
            };
            List<CanalisationRules.TronconCana> dm = CanalisationRules.DecouperTroncons(
                Trace(), null, cm, 125, "PVC");
            Banc.Verifie("changement de materiau -> deux portions", dm.Count, 2);
            Banc.Verifie("2e portion : materiau", dm[1].Materiau, "F");
            Banc.Verifie("2e portion : diametre conserve", dm[1].DiametreMm, 125.0);

            // Les deux d'un coup, au meme point : UNE seule frontiere.
            List<CanalisationRules.ChangementCana> cd = new List<CanalisationRules.ChangementCana>
            {
                new CanalisationRules.ChangementCana { SegIndex = 1, DiametreMm = 200, Materiau = "F" }
            };
            List<CanalisationRules.TronconCana> db2 = CanalisationRules.DecouperTroncons(
                Trace(), null, cd, 125, "PVC");
            Banc.Verifie("diametre ET materiau -> deux portions", db2.Count, 2);
            Banc.Verifie("  -> diametre", db2[1].DiametreMm, 200.0);
            Banc.Verifie("  -> materiau", db2[1].Materiau, "F");
        }

        private static void Cumul()
        {
            Banc.Groupe("CanalisationRules.DecouperTroncons — les changements se CUMULENT");

            // Comme la largeur d'un mur : chaque changement vaut jusqu'au suivant.
            // Diametre au segment 1, materiau au segment 2 : trois portions, et la
            // derniere porte LES DEUX changements.
            List<CanalisationRules.ChangementCana> ch = new List<CanalisationRules.ChangementCana>
            {
                new CanalisationRules.ChangementCana { SegIndex = 1, DiametreMm = 160 },
                new CanalisationRules.ChangementCana { SegIndex = 2, Materiau = "F" }
            };
            List<CanalisationRules.TronconCana> t = CanalisationRules.DecouperTroncons(
                Trace(), null, ch, 125, "PVC");
            Banc.Verifie("deux changements -> trois portions", t.Count, 3);
            Banc.Verifie("portion 1 : PVC 125", t[0].Materiau + " " + t[0].DiametreMm, "PVC 125");
            Banc.Verifie("portion 2 : PVC 160", t[1].Materiau + " " + t[1].DiametreMm, "PVC 160");
            Banc.Verifie("portion 3 : F 160 (cumul)", t[2].Materiau + " " + t[2].DiametreMm, "F 160");

            // Deux changements au MEME segment : le dernier gagne.
            List<CanalisationRules.ChangementCana> doublon = new List<CanalisationRules.ChangementCana>
            {
                new CanalisationRules.ChangementCana { SegIndex = 1, DiametreMm = 160 },
                new CanalisationRules.ChangementCana { SegIndex = 1, DiametreMm = 200 }
            };
            List<CanalisationRules.TronconCana> dd = CanalisationRules.DecouperTroncons(
                Trace(), null, doublon, 125, "PVC");
            Banc.Verifie("meme segment : le dernier gagne", dd[1].DiametreMm, 200.0);

            // Un changement au segment 0 remplace la valeur initiale, sans couper.
            List<CanalisationRules.ChangementCana> zero = new List<CanalisationRules.ChangementCana>
            {
                new CanalisationRules.ChangementCana { SegIndex = 0, DiametreMm = 200 }
            };
            List<CanalisationRules.TronconCana> tz = CanalisationRules.DecouperTroncons(
                Trace(), null, zero, 125, "PVC");
            Banc.Verifie("changement au 1er segment : une portion", tz.Count, 1);
            Banc.Verifie("  -> et c'est la nouvelle valeur", tz[0].DiametreMm, 200.0);
        }

        private static void SansEffet()
        {
            Banc.Groupe("CanalisationRules.DecouperTroncons — ce qui ne coupe PAS");

            // Redonner les valeurs courantes ne coupe pas : sinon on obtiendrait deux
            // portions et donc deux etiquettes IDENTIQUES sur le plan.
            List<CanalisationRules.ChangementCana> rien = new List<CanalisationRules.ChangementCana>
            {
                new CanalisationRules.ChangementCana { SegIndex = 1, DiametreMm = 125, Materiau = "PVC" }
            };
            Banc.Verifie("memes valeurs -> une seule portion",
                CanalisationRules.DecouperTroncons(Trace(), null, rien, 125, "PVC").Count, 1);

            // Un changement vide ne nomme rien, donc ne change rien.
            List<CanalisationRules.ChangementCana> vide = new List<CanalisationRules.ChangementCana>
            {
                new CanalisationRules.ChangementCana { SegIndex = 1 }
            };
            Banc.Verifie("changement vide -> une seule portion",
                CanalisationRules.DecouperTroncons(Trace(), null, vide, 125, "PVC").Count, 1);

            // Un changement hors du trace est sans objet.
            List<CanalisationRules.ChangementCana> horsBornes = new List<CanalisationRules.ChangementCana>
            {
                new CanalisationRules.ChangementCana { SegIndex = 99, DiametreMm = 160 }
            };
            Banc.Verifie("segment inexistant -> une seule portion",
                CanalisationRules.DecouperTroncons(Trace(), null, horsBornes, 125, "PVC").Count, 1);
        }

        private static void Refus()
        {
            Banc.Groupe("CanalisationRules.DecouperTroncons — refus");

            Banc.Verifie("trace null -> null",
                CanalisationRules.DecouperTroncons(null, null, null, 125, "PVC"), null);
            Banc.Verifie("un seul point -> null",
                CanalisationRules.DecouperTroncons(new double[] { 0, 0 }, null, null, 125, "PVC"), null);

            // Les bulges survivent au decoupage : une canalisation courbe restera courbe
            // quand la boucle de saisie saura en tracer.
            double[] bul = { 0, 0.4, 0 };
            List<CanalisationRules.ChangementCana> ch = new List<CanalisationRules.ChangementCana>
            {
                new CanalisationRules.ChangementCana { SegIndex = 2, DiametreMm = 160 }
            };
            List<CanalisationRules.TronconCana> t = CanalisationRules.DecouperTroncons(
                Trace(), bul, ch, 125, "PVC");
            Banc.Verifie("portion courbe : bulge conserve", t[0].Bulges[1], 0.4);
            Banc.Verifie("portion droite : aucun bulge", t[1].Bulges, null);
        }

        private static void CodesEtTextes()
        {
            Banc.Groupe("CanalisationRules — codes et textes de changement");

            Banc.Verifie("125 -> 160 : augmentation",
                CanalisationRules.CodeChangementSection(125, 160), "AUG");
            Banc.Verifie("160 -> 125 : reduction",
                CanalisationRules.CodeChangementSection(160, 125), "RED");
            Banc.Verifie("meme diametre -> rien",
                CanalisationRules.CodeChangementSection(125, 125), null);
            Banc.Verifie("diametre inconnu -> rien",
                CanalisationRules.CodeChangementSection(0, 125), null);

            // Le texte porte le caractere O barre, comme les etiquettes, et « de ... a ... »
            // plutot que la fleche U+2192 de l'app : le gabarit ne contient AUCUN
            // caractere au-dessus de U+00FF, et une police SHX l'afficherait en « ? ».
            Banc.Verifie("texte d'une reduction",
                CanalisationRules.TexteChangementSection(160, 125),
                "Réduction de section de Ø160 à Ø125");
            Banc.Verifie("texte d'une augmentation",
                CanalisationRules.TexteChangementSection(125, 160),
                "Augmentation de section de Ø125 à Ø160");
            Banc.Verifie("pas de changement -> pas de texte",
                CanalisationRules.TexteChangementSection(125, 125), null);

            // Aucun caractere hors du repertoire du gabarit : c'est la verification qui
            // compte, plus que le libelle lui-meme.
            string t = CanalisationRules.TexteChangementSection(160, 125);
            int hors = 0;
            foreach (char c in t) if (c > 0xFF) hors++;
            Banc.Verifie("aucun caractere au-dessus de U+00FF", hors, 0);

            // Le materiau : les CODES de la charte, pas abaisses en minuscules — « f »
            // ou « pvc » seraient faux, alors que l'app abaisse ses noms, qui sont des mots.
            Banc.Verifie("texte d'un changement de materiau",
                CanalisationRules.TexteChangementMateriau("PVC", "F"),
                "Changement de matériau : de PVC à F");
            Banc.Verifie("meme materiau -> rien",
                CanalisationRules.TexteChangementMateriau("PVC", "PVC"), null);
            Banc.Verifie("materiau manquant -> rien",
                CanalisationRules.TexteChangementMateriau("", "F"), null);
            Banc.Verifie("materiau null -> rien",
                CanalisationRules.TexteChangementMateriau(null, "F"), null);

            // L'ordre de l'app : la section d'abord, le materiau ensuite.
            List<string> deux = CanalisationRules.Changements(160, "PVC", 125, "F");
            Banc.Verifie("les deux : deux textes", deux.Count, 2);
            Banc.Verifie("  -> la section d'abord", deux[0].StartsWith("Réduction"), true);
            Banc.Verifie("  -> le materiau ensuite", deux[1].StartsWith("Changement"), true);

            Banc.Verifie("rien a dire -> liste vide",
                CanalisationRules.Changements(125, "PVC", 125, "PVC").Count, 0);

            // L'etiquette finale passe par le MEME assembleur que les defauts : un seul
            // endroit ou les observations A700 sont mises en forme.
            Banc.Verifie("etiquette assemblee avec \\P",
                AutoCADExtensions.Modules.DefautRules.Etiquette(deux),
                "Réduction de section de Ø160 à Ø125\\PChangement de matériau : de PVC à F");
        }

        // ── La SITUATION coupe la portion, comme un diametre ─────────────────────
        internal static void LaSituation()
        {
            Banc.Groupe("Canalisation : changer de situation en cours de trace");

            // Un trace de trois segments, enterre, qui passe en elevation au 2e.
            double[] trace = { 0, 0, 10, 0, 20, 0, 30, 0 };
            List<CanalisationRules.ChangementCana> ch =
                new List<CanalisationRules.ChangementCana>
                {
                    new CanalisationRules.ChangementCana
                    {
                        SegIndex = 1, NouvelleSituation = Situation.Elevation
                    }
                };

            Banc.Verifie("le changement est vu au bon segment",
                         CanalisationRules.ChangeDeSituation(ch, 1), true);
            Banc.Verifie("et pas ailleurs",
                         CanalisationRules.ChangeDeSituation(ch, 0), false);
            Banc.Verifie("une liste nulle ne change rien",
                         CanalisationRules.ChangeDeSituation(null, 1), false);

            List<CanalisationRules.TronconCana> t = CanalisationRules.DecouperTroncons(
                trace, null, ch, 100, "PVC", double.NaN, Situation.Enterree);
            // DEUX portions : le calque n'est pas une etiquette, une entite n'en
            // porte qu'un.
            Banc.Verifie("deux portions", t.Count, 2);
            Banc.Verifie("la premiere est enterree", t[0].Situation, Situation.Enterree);
            Banc.Verifie("la seconde en elevation", t[1].Situation, Situation.Elevation);
            Banc.Verifie("la coupure est au bon segment", t[1].SegDebut, 1);
            // Le diametre et le materiau, eux, n'ont pas bouge.
            Banc.Verifie("meme diametre de part et d'autre",
                         t[0].DiametreMm, t[1].DiametreMm);
            Banc.Verifie("meme materiau", t[0].Materiau, t[1].Materiau);

            // Sans changement : une seule portion, et elle porte la situation de depart.
            List<CanalisationRules.TronconCana> u = CanalisationRules.DecouperTroncons(
                trace, null, null, 100, "PVC", double.NaN, Situation.SupposeeEnterree);
            Banc.Verifie("sans changement, une portion", u.Count, 1);
            Banc.Verifie("et la situation de depart",
                         u[0].Situation, Situation.SupposeeEnterree);

            // Deux changements : trois portions, chacune sa situation.
            ch.Add(new CanalisationRules.ChangementCana
            {
                SegIndex = 2, NouvelleSituation = Situation.SupposeeElevation
            });
            List<CanalisationRules.TronconCana> v = CanalisationRules.DecouperTroncons(
                trace, null, ch, 100, "PVC", double.NaN, Situation.Enterree);
            Banc.Verifie("trois portions", v.Count, 3);
            Banc.Verifie("la troisieme est supposee en elevation",
                         v[2].Situation, Situation.SupposeeElevation);

            // Les quatre situations donnent quatre calques distincts : c'est ce qui
            // rend le decoupage necessaire.
            List<string> calques = new List<string>();
            foreach (Situation sit in Enum.GetValues(typeof(Situation)))
            {
                string c = CanalisationRules.Calque(PipeType.EauxUsees, sit);
                Banc.Verifie(sit + " a un calque", string.IsNullOrEmpty(c), false);
                if (!calques.Contains(c)) calques.Add(c);
            }
            Banc.Verifie("quatre situations, quatre calques", calques.Count, 4);
        }
    }
}
