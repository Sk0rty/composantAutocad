using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;
using AutoCADExtensions.Modules.Canalisations;

namespace ArodTests
{
    /// <summary>
    /// Le banc des trois aides de tracé demandées à l'essai : le chanfrein, le sens des
    /// étiquettes, et ce que chacune refuse de faire.
    /// </summary>
    internal static class TestsTraceAssiste
    {
        internal static void Tout()
        {
            LAngle();
            LeChanfrein();
            CeQuIlRefuse();
            LeSymboleDeChangement();
            Plafond();
        }

        // ── Le sens des etiquettes ───────────────────────────────────────────────
        private static void LAngle()
        {
            Banc.Groupe("Trace assiste : le sens des etiquettes");

            Banc.Verifie("sans inversion, l'angle du trace",
                         TraceAssisteRules.AngleEtiquette(0.5, false), 0.5);
            Banc.Verifie("inversee, un demi-tour",
                         Math.Abs(TraceAssisteRules.AngleEtiquette(0, true) - Math.PI)
                         < 1e-12, true);
            // Et le resultat reste dans [0, 2pi[ : une etiquette a -90 degres se lit
            // comme une etiquette a 270.
            double a = TraceAssisteRules.AngleEtiquette(-Math.PI / 2, false);
            Banc.Verifie("un angle negatif est ramene dans le tour",
                         a > 0 && a < 2 * Math.PI, true);
            Banc.Verifie("et il vaut bien 3pi/2",
                         Math.Abs(a - 3 * Math.PI / 2) < 1e-12, true);
            // Deux inversions ramenent au point de depart.
            double b = TraceAssisteRules.AngleEtiquette(
                TraceAssisteRules.AngleEtiquette(1.0, true), true);
            Banc.Verifie("deux inversions se neutralisent",
                         Math.Abs(b - 1.0) < 1e-12, true);
            Banc.Verifie("NaN ne casse rien",
                         TraceAssisteRules.AngleEtiquette(double.NaN, true), 0.0);
        }

        // ── Le chanfrein ─────────────────────────────────────────────────────────
        private static void LeChanfrein()
        {
            Banc.Groupe("Trace assiste : le chanfrein 0,1 x 0,1");

            Banc.Verifie("l'ecart demande", TraceAssisteRules.EcartChanfrein, 0.10);

            // Un L : trois points, un angle droit au milieu.
            double[] enL = { 0, 0, 5, 0, 5, 5 };
            Banc.Verifie("l'angle du L est droit",
                         TraceAssisteRules.AngleDroit(0, 0, 5, 0, 5, 5, 2.0), true);

            double[] apres = TraceAssisteRules.Chanfreiner(enL, null, 0.10, 2.0);
            // Le sommet est remplace par DEUX points : 3 -> 4.
            Banc.Verifie("quatre points apres chanfrein", apres.Length / 2, 4);
            Banc.Verifie("un seul chanfrein compte",
                         TraceAssisteRules.CombienDeChanfreins(enL, null, 0.10, 2.0), 1);
            // Les deux points sont a 10 cm du sommet, sur chaque branche.
            Banc.Verifie("premier point du chanfrein en x", apres[2], 4.90);
            Banc.Verifie("premier point du chanfrein en y", apres[3], 0.0);
            Banc.Verifie("second point du chanfrein en x", apres[4], 5.0);
            Banc.Verifie("second point du chanfrein en y", apres[5], 0.10);
            // Les extremites ne bougent pas.
            Banc.Verifie("depart inchange", apres[0] == 0 && apres[1] == 0, true);
            Banc.Verifie("arrivee inchangee",
                         apres[apres.Length - 2] == 5 && apres[apres.Length - 1] == 5,
                         true);

            // Un U : deux angles droits, deux chanfreins.
            double[] enU = { 0, 0, 5, 0, 5, 5, 0, 5 };
            Banc.Verifie("deux chanfreins sur un U",
                         TraceAssisteRules.CombienDeChanfreins(enU, null, 0.10, 2.0), 2);
            Banc.Verifie("six points apres",
                         TraceAssisteRules.Chanfreiner(enU, null, 0.10, 2.0).Length / 2,
                         6);
        }

        // ── Ce que le chanfrein refuse ───────────────────────────────────────────
        private static void CeQuIlRefuse()
        {
            Banc.Groupe("Trace assiste : ce que le chanfrein refuse");

            // Un angle QUELCONQUE n'est pas chanfreine : 0,1 x 0,1 ne veut rien dire la.
            double[] oblique = { 0, 0, 5, 0, 9, 3 };
            Banc.Verifie("un angle oblique n'est pas droit",
                         TraceAssisteRules.AngleDroit(0, 0, 5, 0, 9, 3, 2.0), false);
            Banc.Verifie("et il n'est pas chanfreine",
                         TraceAssisteRules.CombienDeChanfreins(oblique, null, 0.10, 2.0),
                         0);

            // Une branche plus courte que l'ecart : la coupe mangerait le voisin.
            double[] court = { 0, 0, 0.05, 0, 0.05, 5 };
            Banc.Verifie("une branche trop courte n'est pas chanfreinee",
                         TraceAssisteRules.CombienDeChanfreins(court, null, 0.10, 2.0),
                         0);
            // Pile a l'ecart : refuse aussi -- il ne resterait rien du segment.
            double[] pile = { 0, 0, 0.10, 0, 0.10, 5 };
            Banc.Verifie("pile a l'ecart non plus",
                         TraceAssisteRules.CombienDeChanfreins(pile, null, 0.10, 2.0), 0);

            // Un sommet en ARC est laisse tel quel : une courbe est deja un raccord.
            double[] arc = { 0, 0, 5, 0, 5, 5 };
            List<double> bulges = new List<double> { 0.3, 0 };
            Banc.Verifie("un sommet en arc n'est pas chanfreine",
                         TraceAssisteRules.CombienDeChanfreins(arc, bulges, 0.10, 2.0),
                         0);

            // Les entrees inexploitables rendent null plutot qu'une geometrie fausse.
            Banc.Verifie("deux points : rien a chanfreiner",
                         TraceAssisteRules.Chanfreiner(new double[] { 0, 0, 1, 1 }, null,
                                                       0.10, 2.0), null);
            Banc.Verifie("null rend null",
                         TraceAssisteRules.Chanfreiner(null, null, 0.10, 2.0), null);
            Banc.Verifie("un nombre impair de coordonnees est refuse",
                         TraceAssisteRules.Chanfreiner(new double[] { 0, 0, 1, 1, 2 },
                                                       null, 0.10, 2.0), null);

            // La tolerance : 89 degres passe, 80 non.
            Banc.Verifie("89 degres est encore droit",
                         TraceAssisteRules.AngleDroit(0, 0, 5, 0,
                             5 + 5 * Math.Cos(89 * Math.PI / 180),
                             5 * Math.Sin(89 * Math.PI / 180), 2.0), true);
            Banc.Verifie("80 degres, non",
                         TraceAssisteRules.AngleDroit(0, 0, 5, 0,
                             5 + 5 * Math.Cos(80 * Math.PI / 180),
                             5 * Math.Sin(80 * Math.PI / 180), 2.0), false);
        }

        // ── Le symbole de changement de diametre ─────────────────────────────────
        private static void LeSymboleDeChangement()
        {
            Banc.Groupe("Trace assiste : le bloc du changement de diametre");

            Banc.Verifie("le nom est celui demande",
                         SymboleChangementRules.NomDuBloc, "chgmtDnMat");
            Banc.Verifie("il se pose sur les elements ponctuels",
                         SymboleChangementRules.Calque(),
                         "A600-ELEMENT ASSAINISSEMENT");
            // Et SURTOUT pas sur A700 : un changement de diametre est un ouvrage, pas
            // une observation. C'est tout le sens du remplacement.
            Banc.Verifie("et jamais sur le calque des defauts",
                         SymboleChangementRules.Calque()
                         != AutoCADExtensions.Modules.CalquesArod.Observations, true);

            SpecSymbole sp = SymboleChangementRules.Spec();
            Banc.Verifie("la specification porte le nom", sp.NomDuBloc, "chgmtDnMat");
            Banc.Verifie("un seul trait", sp.Traits.Count, 1);
            Banc.Verifie("et c'est une polyligne fermee",
                         sp.Traits[0].Type, PrimitiveSymbole.PolyligneFermee);
            Banc.Verifie("quatre sommets", sp.Traits[0].Coords.Length / 2, 4);

            // Le cone : large a l'amont, etroit a l'aval -- c'est ce qui se lit.
            double[] c = sp.Traits[0].Coords;
            double hautGauche = Math.Abs(c[1] - c[3]);
            double hautDroit = Math.Abs(c[5] - c[7]);
            Banc.Verifie("l'amont est plus large que l'aval",
                         hautGauche > hautDroit, true);

            // Il tient dans son encombrement declare, comme les symboles de constat.
            double minX = double.MaxValue, maxX = double.MinValue;
            double minY = double.MaxValue, maxY = double.MinValue;
            for (int i = 0; i + 1 < c.Length; i += 2)
            {
                if (c[i] < minX) minX = c[i];
                if (c[i] > maxX) maxX = c[i];
                if (c[i + 1] < minY) minY = c[i + 1];
                if (c[i + 1] > maxY) maxY = c[i + 1];
            }
            Banc.Verifie("largeur reelle sous la declaree",
                         maxX - minX <= SymboleChangementRules.LargeurU + 1e-9, true);
            Banc.Verifie("hauteur reelle sous la declaree",
                         maxY - minY <= SymboleChangementRules.HauteurU + 1e-9, true);
            Banc.Verifie("et dans le registre de la charte",
                         SymboleChangementRules.LargeurU >= 0.2
                         && SymboleChangementRules.LargeurU <= 1.2, true);
        }

        private static void Plafond()
        {
            Banc.Groupe("Trace assiste : le plafond U+00FF");
            string[] textes =
            {
                TraceAssisteRules.CeQueLeChanfreinRefuse(),
                TraceAssisteRules.CeQueLInversionChange(),
                SymboleChangementRules.PourquoiUnBlocEtPasUneEtiquette(),
                SymboleChangementRules.LeBlocDuDessinPrimeSurLaCharte(),
                SymboleChangementRules.NomDuBloc
            };
            int maxi = 0;
            foreach (string s in textes)
                foreach (char c in s) { if (c > maxi) maxi = c; }
            Banc.Verifie("aucun caractere au-dessus de U+00FF", maxi <= 0xFF, true);
        }
    }
}
