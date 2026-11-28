using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// Les fosses et bassins. Poste note bloque « faute de bloc au gabarit et de code
    /// repere » — les deux manques sont reels, mais le releve a change la question : l'index
    /// des constats porte une famille entiere `ancienne_fosse`, sur 13 territoires.
    /// </summary>
    internal static class TestsFosse
    {
        internal static void Tout()
        {
            Constats();
            Emprises();
            Etiquettes();
            Geometrie();
            Plaques();
            Refus();
        }

        private static void Constats()
        {
            Banc.Groupe("FosseRules — les 13 constats du classeur maitre");

            Banc.Verifie("treize territoires", FosseRules.Constats.Count, 13);
            Banc.Verifie("la famille porte son nom d'index", FosseRules.Famille, "ancienne_fosse");

            // Les codes de territoire du classeur : T3 n'existe PAS, et c'est ainsi dans
            // la source. L'inventer serait ajouter un territoire.
            List<string> t = FosseRules.Territoires();
            Banc.Verifie("T1 present", t.Contains("T1"), true);
            Banc.Verifie("T3 ABSENT, comme dans la source", t.Contains("T3"), false);
            Banc.Verifie("T12 present", t.Contains("T12"), true);
            Banc.Verifie("CPS present", t.Contains("CPS"), true);
            Banc.Verifie("VGP present", t.Contains("VGP"), true);

            // Les articles, transcrits tels quels. L'index le dit lui-meme : « Aucun n°
            // d'article invente ».
            Banc.Verifie("T1 -> ARTICLE 31", FosseRules.Constat("T1").Article, "ARTICLE 31");
            Banc.Verifie("T2 -> ARTICLE 36", FosseRules.Constat("T2").Article, "ARTICLE 36");
            // T5 ne s'ecrit PAS comme les autres : « ART 2.5 ». Le normaliser serait le
            // reecrire.
            Banc.Verifie("T5 -> ART 2.5 (forme differente, gardee)",
                FosseRules.Constat("T5").Article, "ART 2.5");
            Banc.Verifie("CPS -> ARTICLE 54", FosseRules.Constat("CPS").Article, "ARTICLE 54");

            // Trois formulations distinctes du constat, et elles comptent : l'etiquette
            // posee sur le plan doit etre celle du territoire.
            Banc.Verifie("T1 : formulation courante",
                FosseRules.Constat("T1").Question, "Ancienne fosse d'aisance");
            Banc.Verifie("T11 : non neutralisee",
                FosseRules.Constat("T11").Question,
                "Ancienne fosse d'aisance non neutralisée");
            Banc.Verifie("VGP : fosse septique",
                FosseRules.Constat("VGP").Question,
                "Fosse septique non supprimée malgré existence du branchement");

            int distinctes = 0;
            List<string> vues = new List<string>();
            foreach (ConstatFosse c in FosseRules.Constats)
            {
                if (!vues.Contains(c.Question)) { vues.Add(c.Question); distinctes++; }
            }
            Banc.Verifie("trois formulations distinctes", distinctes, 3);

            Banc.Verifie("insensible a la casse", FosseRules.Constat("t1").Article, "ARTICLE 31");
            // Pas de repli sur un territoire par defaut : un article faux est pire qu'un
            // article absent.
            Banc.Verifie("territoire inconnu -> null", FosseRules.Constat("T99"), null);
            Banc.Verifie("vide -> null", FosseRules.Constat("  "), null);
            Banc.Verifie("null -> null", FosseRules.Constat(null), null);
        }

        private static void Emprises()
        {
            Banc.Groupe("FosseRules — l'emprise RELEVEE");

            Banc.Verifie("rectangle", FosseRules.TexteEmprise(FormeFosse.Rectangle, 2.5, 1.2),
                "2.50 x 1.20 m");
            Banc.Verifie("rond", FosseRules.TexteEmprise(FormeFosse.Rond, 1.5), "Ø1.50 m");

            // Point decimal, pas virgule : la culture invariante, comme partout.
            Banc.Verifie("point decimal",
                FosseRules.TexteEmprise(FormeFosse.Rectangle, 2.5, 1.2).Contains("2,50"), false);

            // Le degre et le Ø tiennent sous le plafond U+00FF du gabarit.
            int pire = 0;
            foreach (char c in FosseRules.TexteEmprise(FormeFosse.Rond, 1.5))
                if (c > pire) pire = c;
            Banc.Verifie("aucun caractere au-dela de U+00FF", pire <= 0xFF, true);

            Banc.Verifie("surface rectangle",
                FosseRules.Surface(FormeFosse.Rectangle, 2.5, 1.2), 3.0);
            Banc.Verifie("surface rond",
                FosseRules.Surface(FormeFosse.Rond, 2.0), Math.PI);

            // Une cote nulle ou absente n'est pas une emprise : rien a ecrire.
            Banc.Verifie("longueur nulle refusee",
                FosseRules.TexteEmprise(FormeFosse.Rectangle, 0, 1.2), null);
            Banc.Verifie("largeur nulle refusee",
                FosseRules.TexteEmprise(FormeFosse.Rectangle, 2.5, 0), null);
            Banc.Verifie("diametre nul refuse",
                FosseRules.TexteEmprise(FormeFosse.Rond, 0), null);
            Banc.Verifie("negatif refuse",
                FosseRules.TexteEmprise(FormeFosse.Rectangle, -2, 1), null);
            Banc.Verifie("NaN refuse",
                FosseRules.TexteEmprise(FormeFosse.Rond, double.NaN), null);
            Banc.Verifie("surface d'une cote nulle",
                double.IsNaN(FosseRules.Surface(FormeFosse.Rectangle, 0, 1)), true);

            // Pour un rond, la seconde cote n'entre pas dans le calcul.
            Banc.Verifie("le rond ignore la 2e cote",
                FosseRules.TexteEmprise(FormeFosse.Rond, 1.5, 99), "Ø1.50 m");
        }

        private static void Etiquettes()
        {
            Banc.Groupe("FosseRules.Etiquette");

            // Avec territoire : le constat du territoire, son emprise, SON article.
            Banc.Verifie("fosse T1",
                FosseRules.Etiquette(NatureFosse.Fosse, FosseRules.Constat("T1"),
                    FormeFosse.Rectangle, 2.5, 1.2),
                "Ancienne fosse d'aisance\\Pint. 2.50 x 1.20 m · ARTICLE 31 (T1)");

            // Le constat de T11 est formule autrement, et l'etiquette le suit.
            Banc.Verifie("fosse T11 : autre formulation",
                FosseRules.Etiquette(NatureFosse.Fosse, FosseRules.Constat("T11"),
                    FormeFosse.Rond, 1.5),
                "Ancienne fosse d'aisance non neutralisée\\Pint. Ø1.50 m · ARTICLE 31 (T11)");

            // Sans territoire : la formulation la plus repandue, et AUCUN article.
            string sans = FosseRules.Etiquette(NatureFosse.Fosse, null,
                FormeFosse.Rectangle, 2.5, 1.2);
            Banc.Verifie("sans territoire : pas d'article", sans.Contains("ARTICLE"), false);
            Banc.Verifie("sans territoire : le constat reste",
                sans.StartsWith("Ancienne fosse d'aisance"), true);

            // Un bassin ne porte JAMAIS d'article : l'ecosysteme n'a aucun constat pour
            // lui. Meme si un territoire est passe par erreur.
            string bassin = FosseRules.Etiquette(NatureFosse.Bassin, FosseRules.Constat("T1"),
                FormeFosse.Rectangle, 10, 8);
            Banc.Verifie("bassin : aucun article malgre le territoire",
                bassin.Contains("ARTICLE"), false);
            Banc.Verifie("bassin : son terme technique",
                bassin.StartsWith("Bassin de rétention"), true);

            // Deux lignes, separees comme le gabarit le fait.
            Banc.Verifie("deux lignes", sans.Contains("\\P"), true);

            Banc.Verifie("emprise inexploitable -> pas d'etiquette",
                FosseRules.Etiquette(NatureFosse.Fosse, null, FormeFosse.Rectangle, 0, 1.2),
                null);

            Banc.Verifie("libelle d'une fosse",
                FosseRules.LibelleNature(NatureFosse.Fosse), "Ancienne fosse d'aisance");
            Banc.Verifie("libelle d'un bassin",
                FosseRules.LibelleNature(NatureFosse.Bassin), "Bassin de rétention");
        }

        private static void Refus()
        {
            Banc.Groupe("FosseRules — les deux refus, et ce qu'ils disent");

            // On releve l'emprise d'un bassin, on ne le dimensionne pas : l'ecosysteme met
            // ce calcul hors de son corpus local et le dit.
            string r = FosseRules.RefusDimensionnement();
            Banc.Verifie("le refus nomme ce qu'il ne fait pas",
                r.Contains("volume") && r.Contains("fuite") && r.Contains("retour"), true);
            Banc.Verifie("et donne les renvois de l'ecosysteme",
                r.Contains("EPT") && r.Contains("1977") && r.Contains("752"), true);

            // Pas de repere, et on dit lesquels existent — plutot que d'en inventer un.
            string p = FosseRules.PasDeRepere();
            Banc.Verifie("le refus cite les prefixes existants",
                p.Contains("(R)") && p.Contains("(G)") && p.Contains("(SPH)"), true);

            // Les deux messages tiennent sous le plafond du gabarit : ils peuvent finir
            // dans une etiquette si un jour on les y met.
            int pire = 0;
            foreach (char c in r + p) if (c > pire) pire = c;
            Banc.Verifie("aucun caractere au-dela de U+00FF", pire <= 0xFF, true);
        }

        private static void Geometrie()
        {
            Banc.Groupe("FosseRules — positionner par un COIN");

            // Coin a l'origine, direction +X, cote gauche (+1) : l'ouvrage se developpe
            // vers +X et +Y, son centre est donc au milieu.
            double cx, cy;
            Banc.Verifie("coin + direction + cote -> centre",
                FosseRules.CentreDepuisCoin(0, 0, 0, 2.0, 1.0, 1, out cx, out cy), true);
            Banc.Verifie("centre x", cx, 1.0);
            Banc.Verifie("centre y", cy, 0.5);

            // Cote droite : la largeur part vers -Y.
            FosseRules.CentreDepuisCoin(0, 0, 0, 2.0, 1.0, -1, out cx, out cy);
            Banc.Verifie("cote droite : y oppose", cy, -0.5);
            Banc.Verifie("cote droite : x inchange", cx, 1.0);

            // Direction a 90 degres : la longueur part vers +Y, la largeur vers -X.
            FosseRules.CentreDepuisCoin(0, 0, Math.PI / 2, 2.0, 1.0, 1, out cx, out cy);
            Banc.Verifie("direction 90 : centre x", cx, -0.5);
            Banc.Verifie("direction 90 : centre y", cy, 1.0);

            // Le coin designe se RETROUVE parmi les quatre coins du rectangle : c'est
            // l'invariant du positionnement. Si l'accroche ne tombait pas sur un coin,
            // l'ouvrage serait decale de son releve.
            FosseRules.CentreDepuisCoin(10, 5, 0.3, 2.5, 1.2, 1, out cx, out cy);
            double[] coins = FosseRules.Coins(cx, cy, 2.5, 1.2, 0.3);
            bool trouve = false;
            for (int i = 0; i < 4; i++)
            {
                if (Math.Abs(coins[2 * i] - 10) < 1e-9 && Math.Abs(coins[2 * i + 1] - 5) < 1e-9)
                    trouve = true;
            }
            Banc.Verifie("le coin accroche EST un coin du rectangle", trouve, true);

            Banc.Groupe("FosseRules.Coins");

            double[] c0 = FosseRules.Coins(0, 0, 2.0, 1.0, 0);
            Banc.Verifie("huit coordonnees", c0.Length, 8);
            Banc.Verifie("coin bas gauche x", c0[0], -1.0);
            Banc.Verifie("coin bas gauche y", c0[1], -0.5);
            Banc.Verifie("coin haut droit x", c0[4], 1.0);
            Banc.Verifie("coin haut droit y", c0[5], 0.5);

            // Les quatre cotes font bien longueur, largeur, longueur, largeur.
            double d01 = Dist(c0, 0, 1), d12 = Dist(c0, 1, 2);
            Banc.Verifie("1er cote = longueur", d01, 2.0);
            Banc.Verifie("2e cote = largeur", d12, 1.0);

            // Tourne de 45 degres : le rectangle garde ses cotes.
            double[] c45 = FosseRules.Coins(0, 0, 2.0, 1.0, Math.PI / 4);
            Banc.Verifie("tourne : longueur conservee", Dist(c45, 0, 1), 2.0);
            Banc.Verifie("tourne : largeur conservee", Dist(c45, 1, 2), 1.0);

            Banc.Verifie("cote nulle -> null", FosseRules.Coins(0, 0, 0, 1, 0), null);
            Banc.Verifie("angle NaN -> null",
                FosseRules.Coins(0, 0, 2, 1, double.NaN), null);
            Banc.Verifie("centre depuis coin : cote nulle refusee",
                FosseRules.CentreDepuisCoin(0, 0, 0, 0, 1, 1, out cx, out cy), false);
            Banc.Verifie("centre depuis coin : angle infini refuse",
                FosseRules.CentreDepuisCoin(0, 0, double.PositiveInfinity, 2, 1, 1,
                    out cx, out cy), false);
        }

        private static double Dist(double[] c, int i, int j)
        {
            double dx = c[2 * j] - c[2 * i], dy = c[2 * j + 1] - c[2 * i + 1];
            return Math.Sqrt(dx * dx + dy * dy);
        }

        private static void Plaques()
        {
            Banc.Groupe("FosseRules — les plaques, et les deux emprises");

            Banc.Verifie("deux cotes positives -> des plaques",
                FosseRules.AvecPlaques(0.8, 0.8), true);
            // Les plaques sont FACULTATIVES : une fosse dont on n'a pas mesure la dalle se
            // releve quand meme.
            Banc.Verifie("une seule cote -> pas de plaques",
                FosseRules.AvecPlaques(0.8, 0), false);
            Banc.Verifie("aucune -> pas de plaques", FosseRules.AvecPlaques(0, 0), false);
            Banc.Verifie("NaN -> pas de plaques",
                FosseRules.AvecPlaques(double.NaN, 0.8), false);

            // L'etiquette porte les DEUX mesures : elles ne se deduisent pas l'une de
            // l'autre, une dalle deborde ou non.
            Banc.Verifie("les deux emprises",
                FosseRules.Etiquette(NatureFosse.Fosse, FosseRules.Constat("T1"),
                    FormeFosse.Rectangle, 2.5, 1.2, 0.8, 0.8),
                "Ancienne fosse d'aisance\\Pint. 2.50 x 1.20 m · plaques 0.80 x 0.80 m · ARTICLE 31 (T1)");

            // Sans plaque : l'etiquette ne mentionne que l'interieur.
            string sansPlaque = FosseRules.Etiquette(NatureFosse.Fosse, null,
                FormeFosse.Rectangle, 2.5, 1.2);
            Banc.Verifie("sans plaque : pas mentionnees",
                sansPlaque.Contains("plaques"), false);
            Banc.Verifie("sans plaque : l'interieur est dit",
                sansPlaque.Contains("int. 2.50 x 1.20 m"), true);

            // Une plaque sur une fosse RONDE : la dalle est rectangulaire meme si la
            // fosse ne l'est pas, et l'etiquette dit les deux formes.
            string rond = FosseRules.Etiquette(NatureFosse.Fosse, null,
                FormeFosse.Rond, 1.5, 0, 1.2, 1.2);
            Banc.Verifie("fosse ronde, plaque rectangulaire",
                rond.Contains("int. Ø1.50 m") && rond.Contains("plaques 1.20 x 1.20 m"), true);

            // Une plaque incomplete est ignoree, pas ecrite a moitie.
            Banc.Verifie("plaque incomplete ignoree",
                FosseRules.Etiquette(NatureFosse.Fosse, null, FormeFosse.Rectangle,
                    2.5, 1.2, 0.8, 0).Contains("plaques"), false);
        }
    }
}
