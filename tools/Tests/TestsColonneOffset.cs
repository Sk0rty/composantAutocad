using System;
using AutoCADExtensions.Modules;
using AutoCADExtensions.Modules.Assainissement;
using AutoCADExtensions.Modules.Batiment;

namespace ArodTests
{
    /// <summary>
    /// Le centre d'une COLONNE place a l'intersection de DEUX AXES DECALES. Ce qui est
    /// verifie : la convention de cote est bien celle du reste de l'extension, l'arc est
    /// traite comme un cercle, le refus est net quand il n'y a pas d'intersection, et le
    /// point trouve est bien a la distance demandee de chaque support.
    /// </summary>
    internal static class TestsColonneOffset
    {
        // Un mur en L : de (0,0) a (10,0) puis a (10,8). Segment 0 horizontal, 1 vertical.
        private static readonly double[] MurEnL = { 0, 0, 10, 0, 10, 8 };

        internal static void Tout()
        {
            Conventions();
            DeuxDroites();
            AvecUnArc();
            Refus();
            Controles();
            Temoins();
            Accents();
        }

        private static void Conventions()
        {
            Banc.Groupe("ColonneOffsetRules.Support — la convention de cote de la charte");

            // Cote +1 = gauche du sens du trace. Le segment 0 va vers +x, donc sa gauche
            // est vers +y : le support decale de 0,15 passe par y = +0,15.
            SupportDecale g = ColonneOffsetRules.Support(MurEnL, null, 0, 0.15, +1);
            Banc.Verifie("droite, pas un cercle", g.EstCercle, false);
            Banc.Verifie("decale vers +y", Math.Round(g.Y, 9), 0.15);
            Banc.Verifie("x inchange", Math.Round(g.X, 9), 0.0);
            Banc.Verifie("direction gardee (dx)", Math.Round(g.Dx, 9), 1.0);
            Banc.Verifie("direction gardee (dy)", Math.Round(g.Dy, 9), 0.0);
            Banc.Verifie("le cote est memorise", g.Cote, 1);
            Banc.Verifie("le segment est memorise", g.Segment, 0);
            Banc.Verifie("la distance est memorisee", g.Distance, 0.15);

            SupportDecale d = ColonneOffsetRules.Support(MurEnL, null, 0, 0.15, -1);
            Banc.Verifie("cote -1 : decale vers -y", Math.Round(d.Y, 9), -0.15);

            // La meme convention que DecalerPolyligne, mot pour mot : un ecart ici
            // voudrait dire que deux offsets de l'extension ne s'accordent plus.
            double[] parOffsetRules = OffsetRules.DecalerPolyligne(MurEnL, 0.15, +1);
            Banc.Verifie("accord avec OffsetRules sur le premier point (x)",
                Math.Round(parOffsetRules[0], 9), Math.Round(g.X, 9));
            Banc.Verifie("accord avec OffsetRules sur le premier point (y)",
                Math.Round(parOffsetRules[1], 9), Math.Round(g.Y, 9));

            Banc.Verifie("la distance par defaut est celle de l'extension",
                ColonneOffsetRules.DistanceDefaut, OffsetRules.DistanceDefaut);
            Banc.Verifie("et elle vaut 10 cm", ColonneOffsetRules.DistanceDefaut, 0.10);
        }

        private static void DeuxDroites()
        {
            Banc.Groupe("ColonneOffsetRules.PointCentral — deux droites");

            // 0,15 m a l'interieur du L (vers +y du segment 0, vers -x du segment 1) :
            // le centre doit tomber a (10 - 0,30 ; 0,15) si on demande 0,30 du vertical.
            SupportDecale a = ColonneOffsetRules.Support(MurEnL, null, 0, 0.15, +1);
            SupportDecale b = ColonneOffsetRules.Support(MurEnL, null, 1, 0.30, +1);

            double x, y;
            int nb;
            Banc.Verifie("intersection trouvee",
                ColonneOffsetRules.PointCentral(a, b, 5, 4, out x, out y, out nb), true);
            Banc.Verifie("une seule solution", nb, 1);
            Banc.Verifie("x = 10 - 0,30", Math.Round(x, 9), 9.7);
            Banc.Verifie("y = 0,15", Math.Round(y, 9), 0.15);

            // Le controle qui compte : le point est bien a la distance demandee.
            Banc.Verifie("a 0,15 du premier support",
                Math.Round(ColonneOffsetRules.DistanceAuSupport(a, x, y), 9), 0.0);
            Banc.Verifie("a 0,30 du second support",
                Math.Round(ColonneOffsetRules.DistanceAuSupport(b, x, y), 9), 0.0);

            // Le cote compte : de l'autre cote du vertical, le centre sort du L.
            SupportDecale bDehors = ColonneOffsetRules.Support(MurEnL, null, 1, 0.30, -1);
            Banc.Verifie("cote oppose : intersection trouvee aussi",
                ColonneOffsetRules.PointCentral(a, bDehors, 5, 4, out x, out y, out nb), true);
            Banc.Verifie("mais de l'autre cote du mur", Math.Round(x, 9), 10.3);

            // Deux segments qui ne se TOUCHENT pas gardent leur intersection : c'est
            // voulu, le support n'a pas de bornes.
            double[] loin = { 0, 0, 2, 0 };
            double[] autre = { 50, -5, 50, 5 };
            SupportDecale s1 = ColonneOffsetRules.Support(loin, null, 0, 0.10, +1);
            SupportDecale s2 = ColonneOffsetRules.Support(autre, null, 0, 0.20, +1);
            Banc.Verifie("deux segments disjoints : centre quand meme",
                ColonneOffsetRules.PointCentral(s1, s2, 25, 0, out x, out y, out nb), true);
            Banc.Verifie("x sur la parallele du second", Math.Round(x, 9), 49.8);
            Banc.Verifie("y sur la parallele du premier", Math.Round(y, 9), 0.1);
        }

        private static void AvecUnArc()
        {
            Banc.Groupe("ColonneOffsetRules.Support — un segment en arc donne un CERCLE");

            // Un demi-cercle de (0,0) a (2,0), bulge 1 : rayon 1, centre (1,0).
            double[] arc = { 0, 0, 2, 0 };
            double[] bulges = { 1.0 };
            SupportDecale s = ColonneOffsetRules.Support(arc, bulges, 0, 0.25, +1);
            Banc.Verifie("c'est un cercle", s.EstCercle, true);
            Banc.Verifie("centre x", Math.Round(s.X, 9), 1.0);
            Banc.Verifie("centre y", Math.Round(s.Y, 9), 0.0);
            // Bulge positif : le centre est a gauche, donc +0,25 a gauche RAPPROCHE.
            Banc.Verifie("rayon decale vers l'interieur", Math.Round(s.R, 9), 0.75);
            SupportDecale sd = ColonneOffsetRules.Support(arc, bulges, 0, 0.25, -1);
            Banc.Verifie("de l'autre cote, il s'eloigne", Math.Round(sd.R, 9), 1.25);
            // La meme formule que MurArc.Offset, qui est au banc depuis les murs courbes.
            Banc.Verifie("le rayon de l'arc est bien 1",
                Math.Round(MurArc.RayonArc(0, 0, 2, 0, 1.0), 9), 1.0);

            Banc.Groupe("ColonneOffsetRules.PointCentral — droite et cercle");
            // L'axe x decale de 0 reste l'axe x ; il coupe le cercle de rayon 0,75 en
            // deux points, (0,25 ; 0) et (1,75 ; 0).
            double[] axeX = { -5, 0, 5, 0 };
            SupportDecale droite = ColonneOffsetRules.Support(axeX, null, 0, 0.0, +1);
            double x, y;
            int nb;
            Banc.Verifie("deux solutions trouvees",
                ColonneOffsetRules.PointCentral(droite, s, 0.0, 0.0, out x, out y, out nb), true);
            Banc.Verifie("et elles sont deux", nb, 2);
            Banc.Verifie("la plus proche du repere est prise", Math.Round(x, 9), 0.25);
            Banc.Verifie("repere deplace : l'autre est prise",
                ColonneOffsetRules.PointCentral(droite, s, 3.0, 0.0, out x, out y, out nb)
                && Math.Round(x, 9) == 1.75, true);
            // L'ordre des deux supports ne doit rien changer.
            double x2, y2;
            int nb2;
            ColonneOffsetRules.PointCentral(s, droite, 3.0, 0.0, out x2, out y2, out nb2);
            Banc.Verifie("l'ordre des supports est indifferent (x)", Math.Round(x2, 9), 1.75);
            Banc.Verifie("l'ordre des supports est indifferent (nb)", nb2, 2);

            Banc.Groupe("ColonneOffsetRules.PointCentral — deux cercles");
            double[] arc2 = { 1, -1, 1, 1 };     // demi-cercle, centre (1,0), rayon 1
            double[] b2 = { 1.0 };
            SupportDecale c2 = ColonneOffsetRules.Support(arc2, b2, 0, 0.0, +1);
            Banc.Verifie("rayon 1", Math.Round(c2.R, 9), 1.0);
            SupportDecale c1 = ColonneOffsetRules.Support(arc, bulges, 0, 0.0, +1);
            Banc.Verifie("deux cercles concentriques : aucun point",
                ColonneOffsetRules.PointCentral(c1, c2, 0, 0, out x, out y, out nb), false);
            Banc.Verifie("et zero solution annoncee", nb, 0);

            // Deux cercles de rayon 1, centres a distance 1 : deux intersections.
            double[] arc3 = { 1, 0, 3, 0 };
            SupportDecale c3 = ColonneOffsetRules.Support(arc3, bulges, 0, 0.0, +1);
            Banc.Verifie("centre decale", Math.Round(c3.X, 9), 2.0);
            Banc.Verifie("deux cercles secants : deux points",
                ColonneOffsetRules.PointCentral(c1, c3, 1.5, 5, out x, out y, out nb), true);
            Banc.Verifie("deux solutions", nb, 2);
            Banc.Verifie("x au milieu", Math.Round(x, 6), 1.5);
            Banc.Verifie("la plus haute est prise", Math.Round(y, 6), Math.Round(Math.Sqrt(3) / 2, 6));

            // Cercles TANGENTS : une seule solution, et il faut le dire ainsi.
            double[] arc4 = { 2, 0, 4, 0 };
            SupportDecale c4 = ColonneOffsetRules.Support(arc4, bulges, 0, 0.0, +1);
            Banc.Verifie("centre a distance 2", Math.Round(c4.X, 9), 3.0);
            Banc.Verifie("cercles tangents : un point",
                ColonneOffsetRules.PointCentral(c1, c4, 2, 0, out x, out y, out nb), true);
            Banc.Verifie("UNE solution, pas deux", nb, 1);
            Banc.Verifie("au point de tangence", Math.Round(x, 9), 2.0);
        }

        private static void Refus()
        {
            Banc.Groupe("ColonneOffsetRules — ce qui est refuse, et dit");

            // Deux segments PARALLELES : pas de centre, et c'est un refus net.
            double[] mur1 = { 0, 0, 10, 0 };
            double[] mur2 = { 0, 5, 10, 5 };
            SupportDecale a = ColonneOffsetRules.Support(mur1, null, 0, 0.15, +1);
            SupportDecale b = ColonneOffsetRules.Support(mur2, null, 0, 0.15, -1);
            double x, y;
            int nb;
            Banc.Verifie("paralleles : aucun centre",
                ColonneOffsetRules.PointCentral(a, b, 5, 2, out x, out y, out nb), false);
            Banc.Verifie("zero solution", nb, 0);

            // Droite qui passe a cote du cercle.
            double[] arc = { 0, 0, 2, 0 };
            double[] bulges = { 1.0 };
            SupportDecale cercle = ColonneOffsetRules.Support(arc, bulges, 0, 0.0, +1);
            double[] loinDuCercle = { -5, 9, 5, 9 };
            SupportDecale droite = ColonneOffsetRules.Support(loinDuCercle, null, 0, 0.0, +1);
            Banc.Verifie("droite exterieure au cercle : aucun centre",
                ColonneOffsetRules.PointCentral(droite, cercle, 0, 0, out x, out y, out nb), false);

            Banc.Groupe("ColonneOffsetRules.Support — les entrees impossibles");
            Banc.Verifie("polyligne nulle",
                ColonneOffsetRules.Support(null, null, 0, 0.1, 1), null);
            Banc.Verifie("segment hors bornes",
                ColonneOffsetRules.Support(mur1, null, 1, 0.1, 1), null);
            Banc.Verifie("segment negatif",
                ColonneOffsetRules.Support(mur1, null, -1, 0.1, 1), null);
            Banc.Verifie("distance NaN",
                ColonneOffsetRules.Support(mur1, null, 0, double.NaN, 1), null);
            Banc.Verifie("distance infinie",
                ColonneOffsetRules.Support(mur1, null, 0, double.PositiveInfinity, 1), null);
            double[] degenere = { 3, 3, 3, 3 };
            Banc.Verifie("segment degenere",
                ColonneOffsetRules.Support(degenere, null, 0, 0.1, 1), null);
            // Un arc dont le decalage mange le rayon : le support s'inverserait.
            Banc.Verifie("arc dont le rayon decale tombe a zero",
                ColonneOffsetRules.Support(arc, bulges, 0, 1.0, +1), null);
            Banc.Verifie("et au-dela",
                ColonneOffsetRules.Support(arc, bulges, 0, 1.5, +1), null);
            // Mais de l'autre cote, il grandit : rien a refuser.
            Banc.Verifie("de l'autre cote il grandit",
                ColonneOffsetRules.Support(arc, bulges, 0, 1.5, -1).R, 2.5);

            Banc.Groupe("ColonneOffsetRules.PointCentral — supports manquants");
            Banc.Verifie("premier support nul",
                ColonneOffsetRules.PointCentral(null, a, 0, 0, out x, out y, out nb), false);
            Banc.Verifie("second support nul",
                ColonneOffsetRules.PointCentral(a, null, 0, 0, out x, out y, out nb), false);
            Banc.Verifie("repere NaN",
                ColonneOffsetRules.PointCentral(a, a, double.NaN, 0, out x, out y, out nb), false);
        }

        private static void Controles()
        {
            Banc.Groupe("ColonneOffsetRules.RepereDuChoix — le milieu des deux clics");
            double x, y;
            ColonneOffsetRules.RepereDuChoix(0, 0, 4, 6, out x, out y);
            Banc.Verifie("milieu x", x, 2.0);
            Banc.Verifie("milieu y", y, 3.0);

            Banc.Groupe("ColonneOffsetRules.DistanceAuSupport — le controle apres coup");
            double[] mur = { 0, 0, 10, 0 };
            SupportDecale s = ColonneOffsetRules.Support(mur, null, 0, 0.15, +1);
            Banc.Verifie("sur le support : zero",
                Math.Round(ColonneOffsetRules.DistanceAuSupport(s, 5, 0.15), 9), 0.0);
            Banc.Verifie("a 1 m du support",
                Math.Round(ColonneOffsetRules.DistanceAuSupport(s, 5, 1.15), 9), 1.0);
            Banc.Verifie("et de l'autre cote aussi",
                Math.Round(ColonneOffsetRules.DistanceAuSupport(s, 5, -0.85), 9), 1.0);
            double[] arc = { 0, 0, 2, 0 };
            double[] bulges = { 1.0 };
            SupportDecale c = ColonneOffsetRules.Support(arc, bulges, 0, 0.25, +1);
            Banc.Verifie("sur le cercle : zero",
                Math.Round(ColonneOffsetRules.DistanceAuSupport(c, 1.75, 0), 9), 0.0);
            Banc.Verifie("au centre : le rayon",
                Math.Round(ColonneOffsetRules.DistanceAuSupport(c, 1, 0), 9), 0.75);
            Banc.Verifie("support nul : NaN",
                double.IsNaN(ColonneOffsetRules.DistanceAuSupport(null, 0, 0)), true);
        }

        private static void Temoins()
        {
            Banc.Groupe("ColonneOffsetRules — ce que la question a tranche");
            Banc.Verifie("deux axes, pas deux cercles de mesure",
                ColonneOffsetRules.DeuxAxesPasDeuxPoints().Contains("DEUX AXES DECALES"), true);
            Banc.Verifie("et le croisement n'a pas besoin d'exister",
                ColonneOffsetRules.DeuxAxesPasDeuxPoints().Contains("pas besoin d'exister"), true);
            Banc.Verifie("les bornes sont jetees expres",
                ColonneOffsetRules.PourquoiLeSupportEtPasLeSegment().Contains("JETEES EXPRES"), true);
            Banc.Verifie("le controle qui reste est nomme",
                ColonneOffsetRules.PourquoiLeSupportEtPasLeSegment().Contains("distance du point"), true);
            Banc.Verifie("deux solutions : le milieu des clics tranche",
                ColonneOffsetRules.PourquoiDeuxSolutionsParfois().Contains("MILIEU DES DEUX CLICS"), true);

            Banc.Groupe("ColonneOffsetRules.Libelle — le compte rendu");
            double[] mur = { 0, 0, 10, 0 };
            Banc.Verifie("droite, cote gauche",
                ColonneOffsetRules.Libelle(ColonneOffsetRules.Support(mur, null, 0, 0.15, +1)),
                "15 cm du segment 0, cote gauche");
            Banc.Verifie("droite, cote droit",
                ColonneOffsetRules.Libelle(ColonneOffsetRules.Support(mur, null, 0, 0.3, -1)),
                "30 cm du segment 0, cote droit");
            double[] arc = { 0, 0, 2, 0 };
            double[] bulges = { 1.0 };
            Banc.Verifie("un arc le dit",
                ColonneOffsetRules.Libelle(ColonneOffsetRules.Support(arc, bulges, 0, 0.25, +1))
                    .Contains("arc, rayon decale 0.75 m"), true);
            Banc.Verifie("support nul", ColonneOffsetRules.Libelle(null), "aucun support");
        }

        private static void Accents()
        {
            Banc.Groupe("ColonneOffsetRules — plafond U+00FF du gabarit");
            double[] mur = { 0, 0, 10, 0 };
            string[] produits =
            {
                ColonneOffsetRules.DeuxAxesPasDeuxPoints(),
                ColonneOffsetRules.PourquoiLeSupportEtPasLeSegment(),
                ColonneOffsetRules.PourquoiDeuxSolutionsParfois(),
                ColonneOffsetRules.Libelle(ColonneOffsetRules.Support(mur, null, 0, 0.15, +1)),
                ColonneOffsetRules.Libelle(null)
            };
            int maxi = 0;
            foreach (string s in produits)
            {
                foreach (char c in s ?? string.Empty)
                {
                    if (c > maxi) maxi = c;
                }
            }
            Banc.Verifie("aucun caractere au-dela de U+00FF", maxi <= 0xFF, true);
        }
    }
}
