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
            Rangee();
            Decalages();
            RotationPlaques();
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

        private static void Rangee()
        {
            Banc.Groupe("FosseRules — plusieurs plaques, reparties");

            // Une seule plaque n'est pas un cas particulier : c'est le meme calcul, et
            // son abscisse est 0.
            double[] une = FosseRules.AbscissesPlaques(1, 2.5);
            Banc.Verifie("une plaque : une abscisse", une.Length, 1);
            Banc.Verifie("une plaque : centree", une[0], 0.0);

            // Trois plaques sur 3 m : la longueur est divisee en trois parts d'1 m,
            // chacune centree dans la sienne.
            double[] trois = FosseRules.AbscissesPlaques(3, 3.0);
            Banc.Verifie("trois abscisses", trois.Length, 3);
            Banc.Verifie("la 1re a -1 m", trois[0], -1.0);
            Banc.Verifie("la 2e au centre", trois[1], 0.0);
            Banc.Verifie("la 3e a +1 m", trois[2], 1.0);

            // La rangee est SYMETRIQUE par rapport a l'ouvrage, quel que soit le nombre :
            // la somme des abscisses est nulle.
            foreach (int n in new[] { 1, 2, 3, 4, 7, 12, 50 })
            {
                double[] x = FosseRules.AbscissesPlaques(n, 4.0);
                double somme = 0;
                foreach (double v in x) somme += v;
                Banc.Verifie($"{n} plaques : rangee symetrique", Math.Abs(somme) < 1e-9, true);
                Banc.Verifie($"{n} plaques : toutes dans l'ouvrage",
                    x[0] > -2.0 && x[x.Length - 1] < 2.0, true);
            }

            // Deux plaques sur 2 m : a +-0,5 m, donc l'entraxe vaut 1 m.
            double[] deux = FosseRules.AbscissesPlaques(2, 2.0);
            Banc.Verifie("deux plaques : -0,5", deux[0], -0.5);
            Banc.Verifie("deux plaques : +0,5", deux[1], 0.5);
            Banc.Verifie("entraxe = longueur / nombre",
                FosseRules.EntraxePlaques(2, 2.0), 1.0);
            Banc.Verifie("entraxe = l'ecart entre deux abscisses voisines",
                deux[1] - deux[0], FosseRules.EntraxePlaques(2, 2.0));

            Banc.Groupe("FosseRules — le jour entre plaques");

            // Trois plaques de 0,80 m sur 3 m : entraxe 1 m, donc 0,20 m de jour.
            Banc.Verifie("jour = entraxe - longueur de plaque",
                FosseRules.JourEntrePlaques(3, 3.0, 0.80), 0.20);

            // Une seule plaque : il n'y a PAS de jour, et ce n'est pas zero.
            Banc.Verifie("une plaque : pas de jour",
                double.IsNaN(FosseRules.JourEntrePlaques(1, 3.0, 0.8)), true);

            // Chevauchement : le jour est NEGATIF, et c'est une information — les deux
            // mesures ne sont pas compatibles, et la commande le dit.
            double chev = FosseRules.JourEntrePlaques(3, 2.0, 0.90);
            Banc.Verifie("chevauchement : jour negatif", chev < 0, true);
            Banc.Verifie("de combien", chev, 2.0 / 3.0 - 0.90);

            // Pile jointives : jour nul, ni chevauchement ni ecart.
            Banc.Verifie("jointives : jour nul",
                FosseRules.JourEntrePlaques(4, 4.0, 1.0), 0.0);

            Banc.Groupe("FosseRules — refus de bornes de la rangee");

            Banc.Verifie("zero plaque refuse", FosseRules.AbscissesPlaques(0, 2.5), null);
            Banc.Verifie("nombre negatif refuse", FosseRules.AbscissesPlaques(-3, 2.5), null);
            // Au-dela du plafond c'est une erreur de saisie, pas un ouvrage.
            Banc.Verifie("plafond accepte", FosseRules.AbscissesPlaques(50, 2.5) != null, true);
            Banc.Verifie("au-dela du plafond refuse",
                FosseRules.AbscissesPlaques(51, 2.5), null);
            Banc.Verifie("longueur nulle refusee", FosseRules.AbscissesPlaques(3, 0), null);
            Banc.Verifie("longueur NaN refusee",
                FosseRules.AbscissesPlaques(3, double.NaN), null);
            Banc.Verifie("entraxe hors bornes",
                double.IsNaN(FosseRules.EntraxePlaques(0, 2.5)), true);

            Banc.Groupe("FosseRules.CentrePlaque");

            // Direction +X : l'abscisse se lit en X.
            double px, py;
            FosseRules.CentrePlaque(10, 5, 0, 1.5, out px, out py);
            Banc.Verifie("direction 0 : x decale", px, 11.5);
            Banc.Verifie("direction 0 : y inchange", py, 5.0);

            // Direction 90 degres : elle se lit en Y.
            FosseRules.CentrePlaque(10, 5, Math.PI / 2, 1.5, out px, out py);
            Banc.Verifie("direction 90 : x inchange", px, 10.0);
            Banc.Verifie("direction 90 : y decale", py, 6.5);

            // Une abscisse nulle laisse la plaque au centre de l'ouvrage.
            FosseRules.CentrePlaque(10, 5, 0.7, 0, out px, out py);
            Banc.Verifie("abscisse nulle : au centre", px, 10.0);

            // Les plaques posees restent sur l'AXE de l'ouvrage : leur distance au centre
            // vaut |abscisse| quelle que soit la direction.
            foreach (double ang in new[] { 0.0, 0.3, Math.PI / 4, 2.0, -1.1 })
            {
                FosseRules.CentrePlaque(3, 7, ang, -1.25, out px, out py);
                double d = Math.Sqrt((px - 3) * (px - 3) + (py - 7) * (py - 7));
                Banc.Verifie($"sur l'axe a {ang:0.##} rad", d, 1.25);
            }

            Banc.Groupe("FosseRules.Etiquette — le nombre de plaques");

            // Plusieurs : le nombre est ecrit.
            Banc.Verifie("trois plaques dites",
                FosseRules.Etiquette(NatureFosse.Fosse, null, FormeFosse.Rectangle,
                    3.0, 1.2, 0.8, 0.8, 3),
                "Ancienne fosse d'aisance\\Pint. 3.00 x 1.20 m · 3 plaques 0.80 x 0.80 m");

            // Une seule : le nombre n'est PAS ecrit — « 1 plaque » alourdirait pour ne
            // rien dire de plus.
            Banc.Verifie("une plaque : pas de nombre",
                FosseRules.Etiquette(NatureFosse.Fosse, null, FormeFosse.Rectangle,
                    3.0, 1.2, 0.8, 0.8, 1).Contains("1 plaque"), false);

            // Un nombre absurde ne casse pas l'etiquette : il retombe a une plaque.
            Banc.Verifie("nombre nul tolere a l'etiquette",
                FosseRules.Etiquette(NatureFosse.Fosse, null, FormeFosse.Rectangle,
                    3.0, 1.2, 0.8, 0.8, 0).Contains("plaques 0.80"), true);
        }

        private static void Decalages()
        {
            Banc.Groupe("FosseRules — le decalage TRANSVERSAL des plaques");

            // Direction +X : le decalage transversal pousse en +Y.
            double px, py;
            FosseRules.CentrePlaque(10, 5, 0, 0, out px, out py, 0.4);
            Banc.Verifie("direction 0 : x inchange", px, 10.0);
            Banc.Verifie("direction 0 : y pousse", py, 5.4);

            // Negatif : de l'autre cote.
            FosseRules.CentrePlaque(10, 5, 0, 0, out px, out py, -0.4);
            Banc.Verifie("negatif : y pousse a l'oppose", py, 4.6);

            // Direction 90 degres : le transversal pousse en -X.
            FosseRules.CentrePlaque(10, 5, Math.PI / 2, 0, out px, out py, 0.4);
            Banc.Verifie("direction 90 : x pousse", px, 9.6);
            Banc.Verifie("direction 90 : y inchange", py, 5.0);

            // Les deux decalages sont PERPENDICULAIRES : a toute direction, la distance de
            // la plaque a l'axe de l'ouvrage vaut exactement le decalage transversal,
            // quelle que soit son abscisse.
            foreach (double ang in new[] { 0.0, 0.37, Math.PI / 4, 2.1, -1.3 })
            {
                FosseRules.CentrePlaque(3, 7, ang, 1.8, out px, out py, 0.55);
                // Distance du point a la droite (centre, direction).
                double ux = Math.Cos(ang), uy = Math.Sin(ang);
                double dx = px - 3, dy = py - 7;
                double dist = Math.Abs(-uy * dx + ux * dy);
                Banc.Verifie($"transversal perpendiculaire a {ang:0.##} rad", dist, 0.55);
                // Et l'abscisse le long de l'axe reste celle demandee.
                Banc.Verifie($"abscisse conservee a {ang:0.##} rad", ux * dx + uy * dy, 1.8);
            }

            // Decalage nul : on retombe exactement sur la version sans decalage.
            double ax, ay, bx, by;
            FosseRules.CentrePlaque(2, 9, 0.8, 1.1, out ax, out ay);
            FosseRules.CentrePlaque(2, 9, 0.8, 1.1, out bx, out by, 0);
            Banc.Verifie("decalage nul : meme point en x", ax, bx);
            Banc.Verifie("decalage nul : meme point en y", ay, by);

            Banc.Groupe("FosseRules.Debordements");

            double dd, df, dl;

            // Une plaque de 0,80 centree sur une fosse de 2,50 x 1,20 : elle ne deborde
            // de rien, dans aucune direction.
            Banc.Verifie("centree : calcul possible",
                FosseRules.Debordements(1, 2.5, 1.2, 0.8, 0.8, 0, 0,
                    out dd, out df, out dl), true);
            Banc.Verifie("centree : pas de debord au debut", dd <= 0, true);
            Banc.Verifie("centree : pas de debord a la fin", df <= 0, true);
            Banc.Verifie("centree : pas de debord lateral", dl <= 0, true);
            // Le jeu restant est symetrique : (2,50 - 0,80) / 2 de chaque cote.
            Banc.Verifie("jeu au debut", dd, -(2.5 - 0.8) / 2);
            Banc.Verifie("jeu a la fin", df, -(2.5 - 0.8) / 2);

            // Un decalage dans l'axe pousse la plaque vers la fin : le jeu se reporte.
            FosseRules.Debordements(1, 2.5, 1.2, 0.8, 0.8, 0.6, 0, out dd, out df, out dl);
            Banc.Verifie("decalee : encore dedans a la fin", df <= 0, true);
            FosseRules.Debordements(1, 2.5, 1.2, 0.8, 0.8, 1.2, 0, out dd, out df, out dl);
            Banc.Verifie("trop decalee : deborde a la fin", df > 0, true);
            Banc.Verifie("de combien", df, 1.2 + 0.4 - 1.25);

            // L'INVARIANT : glisser la rangee ne change pas le debordement TOTAL. Le jeu
            // se reporte d'un bout a l'autre, il ne se cree pas.
            foreach (double d in new[] { -1.0, -0.3, 0.0, 0.45, 2.0 })
            {
                FosseRules.Debordements(1, 2.5, 1.2, 0.8, 0.8, d, 0,
                    out dd, out df, out dl);
                Banc.Verifie($"total conserve a {d:0.##} m", dd + df, 0.8 - 2.5);
            }

            // Une dalle plus LARGE que la fosse deborde lateralement — et ce n'est pas une
            // erreur, c'est le cas normal d'une dalle de couverture.
            FosseRules.Debordements(1, 2.5, 1.0, 0.8, 1.4, 0, 0, out dd, out df, out dl);
            Banc.Verifie("dalle plus large : deborde lateralement", dl, 0.2);

            // Un decalage en travers deborde du cote ou il pousse, dans les deux sens.
            FosseRules.Debordements(1, 2.5, 1.2, 0.8, 0.8, 0, 0.5, out dd, out df, out dl);
            Banc.Verifie("decalage en travers : deborde", dl, 0.5 + 0.4 - 0.6);
            double dl2;
            FosseRules.Debordements(1, 2.5, 1.2, 0.8, 0.8, 0, -0.5, out dd, out df, out dl2);
            Banc.Verifie("le signe du travers ne change pas le debord", dl2, dl);

            // Trois plaques : le debord se mesure aux bords de la RANGEE, pas d'une seule.
            FosseRules.Debordements(3, 3.0, 1.2, 0.8, 0.8, 0, 0, out dd, out df, out dl);
            Banc.Verifie("rangee de 3 : jeu au debut", dd, -(3.0 / 3 - 0.8) / 2);
            Banc.Verifie("rangee de 3 : symetrique", dd, df);

            Banc.Groupe("FosseRules.Debordements — refus de bornes");

            Banc.Verifie("zero plaque refuse",
                FosseRules.Debordements(0, 2.5, 1.2, 0.8, 0.8, 0, 0,
                    out dd, out df, out dl), false);
            Banc.Verifie("longueur d'ouvrage nulle refusee",
                FosseRules.Debordements(1, 0, 1.2, 0.8, 0.8, 0, 0,
                    out dd, out df, out dl), false);
            Banc.Verifie("largeur d'ouvrage nulle refusee",
                FosseRules.Debordements(1, 2.5, 0, 0.8, 0.8, 0, 0,
                    out dd, out df, out dl), false);
            Banc.Verifie("plaque nulle refusee",
                FosseRules.Debordements(1, 2.5, 1.2, 0, 0.8, 0, 0,
                    out dd, out df, out dl), false);
            Banc.Verifie("decalage NaN refuse",
                FosseRules.Debordements(1, 2.5, 1.2, 0.8, 0.8, double.NaN, 0,
                    out dd, out df, out dl), false);
            Banc.Verifie("decalage infini refuse",
                FosseRules.Debordements(1, 2.5, 1.2, 0.8, 0.8, 0,
                    double.PositiveInfinity, out dd, out df, out dl), false);
        }

        private static void RotationPlaques()
        {
            Banc.Groupe("FosseRules — les etendues PROJETEES d'une plaque tournee");

            // Alignee : l'etendue dans l'axe EST la longueur, et en travers la largeur.
            Banc.Verifie("0 deg : dans l'axe = longueur",
                FosseRules.EtendueDansAxe(0.8, 0.6, 0), 0.8);
            Banc.Verifie("0 deg : en travers = largeur",
                FosseRules.EtendueEnTravers(0.8, 0.6, 0), 0.6);

            // A 90 degres les deux s'echangent : c'est le controle qui prouve que la
            // projection est la bonne.
            Banc.Verifie("90 deg : dans l'axe = largeur",
                FosseRules.EtendueDansAxe(0.8, 0.6, Math.PI / 2), 0.6);
            Banc.Verifie("90 deg : en travers = longueur",
                FosseRules.EtendueEnTravers(0.8, 0.6, Math.PI / 2), 0.8);

            // A 45 degres : (L + l) / racine de 2, dans les deux directions.
            Banc.Verifie("45 deg : dans l'axe",
                FosseRules.EtendueDansAxe(0.8, 0.6, Math.PI / 4), (0.8 + 0.6) / Math.Sqrt(2));
            Banc.Verifie("45 deg : en travers",
                FosseRules.EtendueEnTravers(0.8, 0.6, Math.PI / 4), (0.8 + 0.6) / Math.Sqrt(2));

            // Une plaque de travers occupe TOUJOURS au moins autant de place que la plus
            // grande de ses cotes : c'est pourquoi la correction est necessaire.
            foreach (double ang in new[] { 0.1, 0.4, 0.9, 1.2, 2.5, -0.7 })
            {
                double ax = FosseRules.EtendueDansAxe(0.8, 0.6, ang);
                Banc.Verifie($"a {ang:0.##} rad : au moins la plus petite cote", ax >= 0.6 - 1e-9, true);
                Banc.Verifie($"a {ang:0.##} rad : au plus la somme des cotes",
                    ax <= 0.8 + 0.6 + 1e-9, true);
            }

            // Le signe de l'angle ne change rien : une plaque tournee de -30 occupe la
            // meme place qu'a +30.
            Banc.Verifie("le signe de l'angle est indifferent",
                FosseRules.EtendueDansAxe(0.8, 0.6, 0.52),
                FosseRules.EtendueDansAxe(0.8, 0.6, -0.52));
            // Et un demi-tour non plus.
            Banc.Verifie("un demi-tour est indifferent",
                FosseRules.EtendueDansAxe(0.8, 0.6, 0.3),
                FosseRules.EtendueDansAxe(0.8, 0.6, 0.3 + Math.PI));

            Banc.Verifie("cote nulle -> pas d'etendue",
                double.IsNaN(FosseRules.EtendueDansAxe(0, 0.6, 0)), true);
            Banc.Verifie("angle NaN -> pas d'etendue",
                double.IsNaN(FosseRules.EtendueDansAxe(0.8, 0.6, double.NaN)), true);

            Banc.Groupe("FosseRules — le jour et le debord d'une plaque tournee");

            // Trois plaques de 0,80 x 0,60 sur 3 m, alignees : jour de 0,20 m.
            Banc.Verifie("alignees : jour inchange",
                FosseRules.JourEntrePlaques(3, 3.0, 0.8, 0.6, 0), 0.20);

            // Les memes tournees de 90 degres n'occupent plus que 0,60 m dans l'axe :
            // le jour s'ELARGIT a 0,40 m.
            Banc.Verifie("a 90 deg : le jour s'elargit",
                FosseRules.JourEntrePlaques(3, 3.0, 0.8, 0.6, Math.PI / 2), 0.40);

            // Sans largeur donnee, on garde l'ancien calcul — le cas aligne.
            Banc.Verifie("sans largeur : ancien calcul",
                FosseRules.JourEntrePlaques(3, 3.0, 0.8), 0.20);

            // Une plaque tournee deborde plus qu'alignee, dans les DEUX directions.
            double dd0, df0, dl0, dd45, df45, dl45;
            FosseRules.Debordements(1, 1.0, 0.7, 0.8, 0.6, 0, 0,
                out dd0, out df0, out dl0, 0);
            FosseRules.Debordements(1, 1.0, 0.7, 0.8, 0.6, 0, 0,
                out dd45, out df45, out dl45, Math.PI / 4);
            Banc.Verifie("tournee : deborde plus dans l'axe", dd45 > dd0, true);
            Banc.Verifie("tournee : deborde plus en travers", dl45 > dl0, true);
            // Et le chiffre : (0,8+0,6)/racine(2) / 2 - 0,5 de chaque cote.
            Banc.Verifie("de combien dans l'axe",
                dd45, (0.8 + 0.6) / Math.Sqrt(2) / 2 - 0.5);

            // A 90 degres sur une fosse etroite et longue, la plaque rentre MIEUX dans
            // l'axe et moins bien en travers : les deux effets sont independants.
            double dd90, df90, dl90;
            FosseRules.Debordements(1, 1.0, 0.7, 0.8, 0.6, 0, 0,
                out dd90, out df90, out dl90, Math.PI / 2);
            Banc.Verifie("a 90 deg : rentre mieux dans l'axe", dd90 < dd0, true);
            Banc.Verifie("a 90 deg : rentre moins bien en travers", dl90 > dl0, true);

            // L'invariant du debordement total tient AUSSI avec une rotation : glisser la
            // rangee ne cree pas de jeu, quel que soit l'angle des plaques.
            foreach (double d in new[] { -0.8, 0.0, 0.35, 1.5 })
            {
                double x1, x2, x3;
                FosseRules.Debordements(2, 2.5, 1.2, 0.8, 0.6, d, 0,
                    out x1, out x2, out x3, 0.6);
                double[] abs = FosseRules.AbscissesPlaques(2, 2.5);
                double attendu = abs[1] - abs[0]
                    + FosseRules.EtendueDansAxe(0.8, 0.6, 0.6) - 2.5;
                Banc.Verifie($"total conserve a {d:0.##} m, plaques tournees",
                    x1 + x2, attendu);
            }
        }
    }
}
