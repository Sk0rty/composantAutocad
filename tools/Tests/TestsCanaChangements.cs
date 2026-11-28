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
    }
}
