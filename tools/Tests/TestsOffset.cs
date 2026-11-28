using System;
using AutoCADExtensions.Modules;
using AutoCADExtensions.Modules.Batiment;

namespace ArodTests
{
    /// <summary>
    /// Offset parallele : la geometrie de OFFSETAROD. Port de
    /// `arod-offset-geometry.js`, lui-meme port de la v1.31.
    /// </summary>
    internal static class TestsOffset
    {
        internal static void Tout()
        {
            Cote();
            Decalage();
            Accord();
        }

        private static void Cote()
        {
            Banc.Groupe("OffsetRules.CoteDuPoint — de quel cote on a clique");

            double[] horiz = { 0, 0, 10, 0 };
            // Segment vers +x : le cote +1 est celui des y positifs.
            Banc.Verifie("au-dessus", OffsetRules.CoteDuPoint(horiz, 5, 2).Cote, 1);
            Banc.Verifie("en dessous", OffsetRules.CoteDuPoint(horiz, 5, -2).Cote, -1);
            // Sur l'axe : le produit vectoriel est nul, donc +1 par convention.
            Banc.Verifie("sur l'axe -> +1", OffsetRules.CoteDuPoint(horiz, 5, 0).Cote, 1);
            Banc.Verifie("distance mesuree", OffsetRules.CoteDuPoint(horiz, 5, 2).Distance, 2.0);

            // Projection BORNEE : un clic au-dela du bout mesure jusqu'a l'extremite,
            // pas jusqu'a la droite prolongee.
            Banc.Verifie("clic au-dela du bout : distance a l'extremite",
                OffsetRules.CoteDuPoint(horiz, 13, 0).Distance, 3.0);

            // Le segment le PLUS PROCHE, pas le premier : c'est ce qui rend le geste
            // naturel sur un trace en L.
            double[] enL = { 0, 0, 10, 0, 10, 10 };
            Banc.Verifie("clic pres du 1er segment", OffsetRules.CoteDuPoint(enL, 5, 1).SegIndex, 0);
            Banc.Verifie("clic pres du 2e segment", OffsetRules.CoteDuPoint(enL, 11, 5).SegIndex, 1);
            // Pres du 2e segment (direction +y), le cote +1 est celui des x negatifs.
            Banc.Verifie("cote sur le 2e segment", OffsetRules.CoteDuPoint(enL, 11, 5).Cote, -1);
            Banc.Verifie("cote interieur du L", OffsetRules.CoteDuPoint(enL, 9, 5).Cote, 1);

            Banc.Groupe("OffsetRules.CoteDuPoint — refus");
            Banc.Verifie("un seul point", OffsetRules.CoteDuPoint(new double[] { 0, 0 }, 1, 1), null);
            Banc.Verifie("null", OffsetRules.CoteDuPoint(null, 1, 1), null);
            // Que des points confondus : aucun segment exploitable.
            Banc.Verifie("polyligne degeneree",
                OffsetRules.CoteDuPoint(new double[] { 3, 3, 3, 3 }, 1, 1), null);
        }

        private static void Decalage()
        {
            Banc.Groupe("OffsetRules.DecalerPolyligne — droit et coude");

            // Segment simple, 10 cm du cote +1.
            Banc.Verifie("segment, cote +1",
                OffsetRules.DecalerPolyligne(new double[] { 0, 0, 10, 0 }, 0.10, 1),
                new double[] { 0, 0.10, 10, 0.10 });
            Banc.Verifie("segment, cote -1",
                OffsetRules.DecalerPolyligne(new double[] { 0, 0, 10, 0 }, 0.10, -1),
                new double[] { 0, -0.10, 10, -0.10 });

            // Coude a 90 degres : le sommet interne est l'INTERSECTION des deux droites
            // decalees, donc le coude reste ferme. Cote +1 = interieur du L ici.
            Banc.Verifie("coude, sommet a l'intersection",
                OffsetRules.DecalerPolyligne(new double[] { 0, 0, 10, 0, 10, 10 }, 1.0, 1),
                new double[] { 0, 1, 9, 1, 9, 10 });
            Banc.Verifie("coude, autre cote",
                OffsetRules.DecalerPolyligne(new double[] { 0, 0, 10, 0, 10, 10 }, 1.0, -1),
                new double[] { 0, -1, 11, -1, 11, 10 });

            Banc.Groupe("OffsetRules.DecalerPolyligne — les trois cas particuliers");

            // Segments COLINEAIRES : pas d'intersection, on garde le decalage simple.
            Banc.Verifie("colineaires",
                OffsetRules.DecalerPolyligne(new double[] { 0, 0, 5, 0, 10, 0 }, 0.5, 1),
                new double[] { 0, 0.5, 5, 0.5, 10, 0.5 });

            // Sommet DOUBLE : la normale est indefinie, le point est RECOPIE tel quel.
            // C'est l'ecart voulu avec MurRules.DecalerTrace, qui refuse — ici on decale
            // un dessin existant, qui peut contenir des sommets doubles.
            double[] avecDouble = OffsetRules.DecalerPolyligne(
                new double[] { 0, 0, 5, 0, 5, 0, 10, 0 }, 0.5, 1);
            Banc.Verifie("sommet double : pas de refus", avecDouble == null, false);
            Banc.Verifie("le point double est recopie",
                new double[] { avecDouble[4], avecDouble[5] }, new double[] { 5, 0 });

            // Distance nulle : la polyligne ne bouge pas.
            Banc.Verifie("distance nulle",
                OffsetRules.DecalerPolyligne(new double[] { 0, 0, 10, 0 }, 0, 1),
                new double[] { 0, 0, 10, 0 });

            Banc.Groupe("OffsetRules.DecalerPolyligne — refus");
            Banc.Verifie("un seul point", OffsetRules.DecalerPolyligne(new double[] { 0, 0 }, 1, 1), null);
            Banc.Verifie("null", OffsetRules.DecalerPolyligne(null, 1, 1), null);

            Banc.Groupe("OffsetRules — la distance par defaut demandee");
            Banc.Verifie("10 cm", OffsetRules.DistanceDefaut, 0.10);
        }

        private static void Accord()
        {
            Banc.Groupe("Les DEUX offsets du depot doivent dire la MEME chose");

            // Il y a deux fonctions d'offset, pour deux usages (saisie vs dessin
            // existant) qui diffèrent sur le traitement des points degeneres. Leur
            // ARITHMETIQUE, elle, doit rester identique : ce test l'epingle, pour qu'une
            // divergence introduite dans l'une se voie tout de suite.
            double[][] traces =
            {
                new double[] { 0, 0, 10, 0 },
                new double[] { 0, 0, 10, 0, 10, 10 },
                new double[] { 0, 0, 5, 0, 10, 0 },
                new double[] { 0, 0, 4, 3, 8, 0 },
                new double[] { 1, 1, 6, 2, 9, 7, 2, 8 }
            };
            double[] distances = { 0.10, 0.5, 1.0, 2.5 };

            int compares = 0;
            foreach (double[] trace in traces)
            {
                int nseg = trace.Length / 2 - 1;
                foreach (double d in distances)
                {
                    foreach (int cote in new[] { 1, -1 })
                    {
                        double[] parOffset = OffsetRules.DecalerPolyligne(trace, d, cote);

                        // MurRules veut un decalage SIGNE par segment : +d va vers
                        // (-dy, dx), ce qui correspond exactement au cote +1 d'ici.
                        double[] dec = new double[nseg];
                        for (int i = 0; i < nseg; i++) dec[i] = d * cote;
                        double[] parMur = MurRules.DecalerTrace(trace, dec);

                        Banc.Verifie($"{nseg} seg · d={d} · cote={cote}", parOffset, parMur);
                        compares++;
                    }
                }
            }
            Banc.Verifie($"{compares} comparaisons", compares, traces.Length * distances.Length * 2);
        }
    }
}
