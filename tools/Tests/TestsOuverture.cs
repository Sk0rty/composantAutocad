using System;
using AutoCADExtensions.Modules.Batiment;

namespace ArodTests
{
    /// <summary>
    /// Ouvertures dans un mur : portes et baies.
    ///
    /// Les largeurs attendues ici ont ete MESUREES sur la geometrie des blocs du gabarit
    /// (etendue X), pas deduites de leur nom — `Porte73` mesure 0,81 m et non 0,73.
    /// </summary>
    internal static class TestsOuverture
    {
        internal static void Tout()
        {
            Catalogue();
            Percements();
            Refus();
            PercementCourbe();
            Insertion();
        }

        private static void Catalogue()
        {
            Banc.Groupe("OuvertureRules — les blocs du gabarit, MESURES");

            Banc.Verifie("quatre blocs placables", OuvertureRules.Portes.Count, 4);

            // LA verification qui compte : la largeur de percement est celle de la
            // geometrie, pas celle du nom. 73 cm de vantail + 8 cm d'huisserie = 81 cm.
            Banc.Verifie("Porte73 perce 0,81 m", OuvertureRules.PorteDe("P73").Ouverture, 0.81);
            Banc.Verifie("Porte83 perce 0,91 m", OuvertureRules.PorteDe("P83").Ouverture, 0.91);
            Banc.Verifie("Porte93 perce 1,01 m", OuvertureRules.PorteDe("P93").Ouverture, 1.01);
            Banc.Verifie("Porte double perce 1,54 m", OuvertureRules.PorteDe("PD").Ouverture, 1.54);

            // L'ecart de 8 cm est constant sur les trois portes simples : c'est
            // l'huisserie, et c'est ce qui montre que la mesure est coherente.
            Banc.Verifie("huisserie : 73 -> 81", OuvertureRules.PorteDe("P73").Ouverture - 0.73, 0.08);
            Banc.Verifie("huisserie : 83 -> 91", OuvertureRules.PorteDe("P83").Ouverture - 0.83, 0.08);
            Banc.Verifie("huisserie : 93 -> 101", OuvertureRules.PorteDe("P93").Ouverture - 0.93, 0.08);

            // Les noms doivent etre EXACTS, sinon l'insertion echoue a l'execution.
            Banc.Verifie("nom exact du bloc 73",
                OuvertureRules.PorteDe("P73").Nom, "Porte73 avec symétries");
            Banc.Verifie("nom exact du bloc double",
                OuvertureRules.PorteDe("PD").Nom, "Porte double");

            Banc.Verifie("casse ignoree", OuvertureRules.PorteDe("p93").Code, "P93");
            Banc.Verifie("code inconnu -> null", OuvertureRules.PorteDe("P99"), null);
            Banc.Verifie("code vide -> null", OuvertureRules.PorteDe(""), null);
            Banc.Verifie("code null -> null", OuvertureRules.PorteDe(null), null);

            // Les codes doivent etre tapables dans une invite et distincts.
            int fautifs = 0;
            for (int i = 0; i < OuvertureRules.Portes.Count; i++)
            {
                string c = OuvertureRules.Portes[i].Code;
                if (c.IndexOf(' ') >= 0) fautifs++;
                foreach (char ch in c) if (ch > 127) fautifs++;
                for (int j = 0; j < i; j++)
                    if (string.Equals(OuvertureRules.Portes[j].Code, c, StringComparison.OrdinalIgnoreCase))
                        fautifs++;
            }
            Banc.Verifie("codes tapables et distincts", fautifs, 0);

            Banc.Verifie("epaisseur d'huisserie des blocs",
                OuvertureRules.EpaisseurHuisserieBlocs, 0.07);
            Banc.Verifie("porte par defaut", OuvertureRules.LongueurPorteDefaut, 0.90);
            Banc.Verifie("baie par defaut", OuvertureRules.LongueurOuvertureDefaut, 1.00);
        }

        private static void Percements()
        {
            Banc.Groupe("OuvertureRules.Percer — le mur coupe en deux");

            // Un mur droit de 10 m, une porte de 1 m centree a 5 m.
            double[] mur = { 0, 0, 10, 0 };
            OuvertureRules.Percement p = OuvertureRules.Percer(mur, null, 5, 1);

            Banc.Verifie("longueur du mur", p.LongueurMur, 10.0);
            Banc.Verifie("amont existe", p.Amont != null, true);
            Banc.Verifie("aval existe", p.Aval != null, true);
            Banc.Verifie("amont : 4,5 m",
                MurArc.LongueurChemin(p.Amont.Pts, p.Amont.Bulges), 4.5);
            Banc.Verifie("aval : 4,5 m",
                MurArc.LongueurChemin(p.Aval.Pts, p.Aval.Bulges), 4.5);

            // L'INVARIANT : ce qui reste, plus l'ouverture, refait le mur.
            Banc.Verifie("amont + ouverture + aval = le mur",
                MurArc.LongueurChemin(p.Amont.Pts, p.Amont.Bulges) + 1
                    + MurArc.LongueurChemin(p.Aval.Pts, p.Aval.Bulges), 10.0);

            // Les jambages encadrent l'ouverture.
            Banc.Verifie("jambage gauche a 4,5 m", p.JambeX, 4.5);
            Banc.Verifie("jambage droit a 5,5 m", p.JambeDroiteX, 5.5);
            Banc.Verifie("jambages sur l'axe", p.JambeY + p.JambeDroiteY, 0.0);
            Banc.Verifie("tangente horizontale", p.Angle, 0.0);

            // Une porte PILE au bout du mur : il n'y a pas d'amont, et c'est la bonne
            // reponse — une porte en extremite de mur existe.
            OuvertureRules.Percement bout = OuvertureRules.Percer(mur, null, 0.5, 1);
            Banc.Verifie("au bout : pas d'amont", bout.Amont, null);
            Banc.Verifie("au bout : aval de 9 m",
                MurArc.LongueurChemin(bout.Aval.Pts, bout.Aval.Bulges), 9.0);
            Banc.Verifie("au bout : jambage gauche a 0", bout.JambeX, 0.0);

            OuvertureRules.Percement fin = OuvertureRules.Percer(mur, null, 9.5, 1);
            Banc.Verifie("a l'autre bout : pas d'aval", fin.Aval, null);
            Banc.Verifie("a l'autre bout : amont de 9 m",
                MurArc.LongueurChemin(fin.Amont.Pts, fin.Amont.Bulges), 9.0);

            // Un mur coude : la porte apres le coude, et l'amont garde le coude.
            double[] coude = { 0, 0, 10, 0, 10, 10 };
            OuvertureRules.Percement pc = OuvertureRules.Percer(coude, null, 15, 1);
            Banc.Verifie("coude : amont de 14,5 m",
                MurArc.LongueurChemin(pc.Amont.Pts, pc.Amont.Bulges), 14.5);
            Banc.Verifie("coude : amont garde le sommet", pc.Amont.NbPoints, 3);
            Banc.Verifie("coude : jambage sur la 2e branche (x)", pc.JambeX, 10.0);
            Banc.Verifie("coude : jambage sur la 2e branche (y)", pc.JambeY, 4.5);
            Banc.Verifie("coude : tangente verticale", pc.Angle, Math.PI / 2);
        }

        private static void Refus()
        {
            Banc.Groupe("OuvertureRules.Percer — les trois refus");

            double[] mur = { 0, 0, 10, 0 };

            // Elle DEPASSE : on ne la recentre pas d'autorite. L'utilisateur a vise un
            // endroit, et deplacer sa porte sans le dire serait pire que de refuser.
            Banc.Verifie("depasse a gauche -> null", OuvertureRules.Percer(mur, null, 0.3, 1), null);
            Banc.Verifie("depasse a droite -> null", OuvertureRules.Percer(mur, null, 9.8, 1), null);
            Banc.Verifie("metrage negatif -> null", OuvertureRules.Percer(mur, null, -2, 1), null);
            Banc.Verifie("metrage au-dela -> null", OuvertureRules.Percer(mur, null, 12, 1), null);

            // Elle couvre tout : il ne resterait rien.
            Banc.Verifie("aussi longue que le mur -> null", OuvertureRules.Percer(mur, null, 5, 10), null);
            Banc.Verifie("plus longue que le mur -> null", OuvertureRules.Percer(mur, null, 5, 12), null);

            // Trop courte pour etre une ouverture.
            Banc.Verifie("longueur negligeable -> null", OuvertureRules.Percer(mur, null, 5, 0.01), null);
            Banc.Verifie("longueur nulle -> null", OuvertureRules.Percer(mur, null, 5, 0), null);
            Banc.Verifie("longueur negative -> null", OuvertureRules.Percer(mur, null, 5, -1), null);

            // A la limite exacte : acceptee.
            Banc.Verifie("longueur minimale acceptee",
                OuvertureRules.Percer(mur, null, 5, OuvertureRules.LongueurMin) != null, true);

            Banc.Verifie("axe null -> null", OuvertureRules.Percer(null, null, 5, 1), null);
            Banc.Verifie("un seul point -> null",
                OuvertureRules.Percer(new double[] { 0, 0 }, null, 5, 1), null);
            Banc.Verifie("mur de longueur nulle -> null",
                OuvertureRules.Percer(new double[] { 0, 0, 0, 0 }, null, 5, 1), null);
        }

        private static void PercementCourbe()
        {
            Banc.Groupe("OuvertureRules.Percer — dans un mur COURBE");

            // Quart de cercle unite de (1,0) a (0,1) : longueur pi/2 = 1,5708.
            // Une porte de 0,5 m centree a mi-arc.
            double Q = Math.Sqrt(2) - 1;
            double[] mur = { 1, 0, 0, 1 };
            double[] bul = { Q };
            OuvertureRules.Percement p = OuvertureRules.Percer(mur, bul, Math.PI / 4, 0.5);

            Banc.Verifie("longueur du mur courbe", p.LongueurMur, Math.PI / 2);
            Banc.Verifie("amont + ouverture + aval = le mur",
                MurArc.LongueurChemin(p.Amont.Pts, p.Amont.Bulges) + 0.5
                    + MurArc.LongueurChemin(p.Aval.Pts, p.Aval.Bulges), Math.PI / 2);

            // Les deux morceaux restent des ARCS du cercle unite : leurs sommets sont a
            // distance 1 de l'origine. Un bulge perdu au percement se verrait ici.
            Banc.Verifie("amont courbe", Math.Abs(p.Amont.Bulges[0]) > 1e-9, true);
            Banc.Verifie("aval courbe", Math.Abs(p.Aval.Bulges[0]) > 1e-9, true);
            for (int i = 0; i + 1 < p.Amont.Pts.Length; i += 2)
            {
                Banc.Verifie($"amont, sommet {i / 2} sur le cercle",
                    Math.Sqrt(p.Amont.Pts[i] * p.Amont.Pts[i] + p.Amont.Pts[i + 1] * p.Amont.Pts[i + 1]), 1.0);
            }
            // Les jambages aussi.
            Banc.Verifie("jambage gauche sur le cercle",
                Math.Sqrt(p.JambeX * p.JambeX + p.JambeY * p.JambeY), 1.0);
            Banc.Verifie("jambage droit sur le cercle",
                Math.Sqrt(p.JambeDroiteX * p.JambeDroiteX + p.JambeDroiteY * p.JambeDroiteY), 1.0);

            // A mi-arc la tangente vaut 135 deg : la porte suit le mur.
            Banc.Verifie("tangente au milieu de l'arc", p.Angle, 3 * Math.PI / 4);
        }

        private static void Insertion()
        {
            Banc.Groupe("OuvertureRules.PointInsertion — le bloc part d'une FACE");

            // Mur horizontal de 20 cm, porte centree a 5 m : le jambage gauche est en
            // (4,5 ; 0) sur l'AXE. Le bloc, dont le Y part de 0 sur une face, doit donc
            // etre insere decale d'une demi-epaisseur.
            double[] mur = { 0, 0, 10, 0 };
            OuvertureRules.Percement p = OuvertureRules.Percer(mur, null, 5, 1);

            double x, y;
            OuvertureRules.PointInsertion(p, 0.20, 1, out x, out y);
            Banc.Verifie("cote 1 : x au jambage", x, 4.5);
            Banc.Verifie("cote 1 : y sur une face", y, 0.10);

            OuvertureRules.PointInsertion(p, 0.20, -1, out x, out y);
            Banc.Verifie("cote -1 : x au jambage", x, 4.5);
            Banc.Verifie("cote -1 : y sur l'autre face", y, -0.10);

            // Les deux points sont distants de l'EPAISSEUR du mur : c'est la verification
            // la plus directe.
            double x2, y2;
            OuvertureRules.PointInsertion(p, 0.20, 1, out x, out y);
            OuvertureRules.PointInsertion(p, 0.20, -1, out x2, out y2);
            Banc.Verifie("les deux faces sont a l'epaisseur l'une de l'autre",
                Math.Sqrt((x - x2) * (x - x2) + (y - y2) * (y - y2)), 0.20);

            // Sur un mur vertical, le decalage est horizontal.
            double[] vert = { 0, 0, 0, 10 };
            OuvertureRules.Percement pv = OuvertureRules.Percer(vert, null, 5, 1);
            OuvertureRules.PointInsertion(pv, 0.20, 1, out x, out y);
            Banc.Verifie("mur vertical : x decale", x, -0.10);
            Banc.Verifie("mur vertical : y au jambage", y, 4.5);
        }
    }
}
