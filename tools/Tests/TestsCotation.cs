using System;
using System.Globalization;
using System.Threading;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// La cotation — port de `arod-cotation.js`. Les cas T1 a T4 reprennent ceux du banc
    /// de l'app (`_cotation_test.mjs`), pour que le port se verifie contre son original.
    /// </summary>
    internal static class TestsCotation
    {
        internal static void Tout()
        {
            Horizontale();
            PenteDescendante();
            Verticale();
            Refus();
            SigneEtSens();
            Developpe();
            Libelles();
            Arrondis();
            Culture();
        }

        private static void Horizontale()
        {
            Banc.Groupe("CotationRules — cote horizontale (app T1)");

            MetriquesCotation m = CotationRules.Metriques(0, 1, 10, 1);
            Banc.Verifie("portee = 10", m.Portee, 10.0);
            Banc.Verifie("dProf = 0", m.DProf, 0.0);
            Banc.Verifie("dist = 10", m.Dist, 10.0);
            Banc.Verifie("pente = 0 %", m.PentePct, 0.0);
        }

        private static void PenteDescendante()
        {
            Banc.Groupe("CotationRules — pente 2 % descendante (app T2)");

            MetriquesCotation m = CotationRules.Metriques(0, 1.0, 50, 2.0);
            Banc.Verifie("portee = 50", m.Portee, 50.0);
            Banc.Verifie("dProf = 1 (s'enfonce)", m.DProf, 1.0);
            Banc.Verifie("pente = 2,0 %", m.PentePct, 2.0);
            // La distance VRAIE est l'hypotenuse, pas la portee : 50,01 m.
            Banc.Verifie("dist = hypotenuse", m.Dist, Math.Sqrt(50 * 50 + 1));
            Banc.Verifie("dist > portee", m.Dist > m.Portee, true);
        }

        private static void Verticale()
        {
            Banc.Groupe("CotationRules — vertical pur (app T3)");

            MetriquesCotation m = CotationRules.Metriques(5, 1, 5, 3);
            Banc.Verifie("portee = 0", m.Portee, 0.0);
            Banc.Verifie("dProf = 2", m.DProf, 2.0);
            Banc.Verifie("dist = 2", m.Dist, 2.0);
            // L'app rend null ; ici NaN. Une pente sans portee n'est pas infinie : elle
            // n'existe pas.
            Banc.Verifie("pente non definie", double.IsNaN(m.PentePct), true);

            // Juste SOUS le seuil de l'app (1e-3) : toujours pas de pente.
            Banc.Verifie("portee 1e-4 : pas de pente",
                double.IsNaN(CotationRules.Metriques(0, 0, 1e-4, 1).PentePct), true);
            // Juste AU-DESSUS : une pente, aussi absurde soit-elle.
            Banc.Verifie("portee 1e-2 : une pente",
                double.IsNaN(CotationRules.Metriques(0, 0, 1e-2, 1).PentePct), false);
        }

        private static void Refus()
        {
            Banc.Groupe("CotationRules — refus (app T4)");

            // L'app leve une exception ; ici un null, qui se teste et se rattrape a
            // l'invite sans traverser la transaction.
            Banc.Verifie("x manquant -> null",
                CotationRules.Metriques(double.NaN, 0, 1, 1), null);
            Banc.Verifie("profondeur manquante -> null",
                CotationRules.Metriques(0, double.NaN, 1, 1), null);
            Banc.Verifie("infini -> null",
                CotationRules.Metriques(0, 0, double.PositiveInfinity, 1), null);
            Banc.Verifie("profondeur infinie -> null",
                CotationRules.Metriques(0, 0, 1, double.NegativeInfinity), null);

            Banc.Verifie("developpe : longueur NaN -> null",
                CotationRules.AuDeveloppe(double.NaN, 0, 1), null);
            Banc.Verifie("developpe : longueur negative -> null",
                CotationRules.AuDeveloppe(-5, 0, 1), null);
            Banc.Verifie("developpe : profondeur NaN -> null",
                CotationRules.AuDeveloppe(10, double.NaN, 1), null);

            Banc.Verifie("Format(null) -> vide", CotationRules.Format(null, true), "");
        }

        private static void SigneEtSens()
        {
            Banc.Groupe("CotationRules — le signe vient du denivele, pas du sens");

            // Le second point est a GAUCHE (portee negative) et PLUS PROFOND : ca descend,
            // donc la pente est POSITIVE. C'est tout l'effet de la valeur absolue au
            // denominateur ; sans elle on lirait -10 % et le controle se tromperait.
            MetriquesCotation gauche = CotationRules.Metriques(10, 1, 0, 2);
            Banc.Verifie("portee negative", gauche.Portee, -10.0);
            Banc.Verifie("vers la gauche en s'enfoncant : pente POSITIVE",
                gauche.PentePct, 10.0);

            // En revanche inverser l'ORDRE des deux points inverse bien le signe : de
            // l'aval vers l'amont, on remonte.
            MetriquesCotation ab = CotationRules.Metriques(0, 1, 50, 2);
            MetriquesCotation ba = CotationRules.Metriques(50, 2, 0, 1);
            Banc.Verifie("ordre inverse : pente opposee", ba.PentePct, -ab.PentePct);
            Banc.Verifie("ordre inverse : meme distance", ba.Dist, ab.Dist);
        }

        private static void Developpe()
        {
            Banc.Groupe("CotationRules.AuDeveloppe");

            MetriquesCotation m = CotationRules.AuDeveloppe(50, 1.0, 2.0);
            Banc.Verifie("portee = la longueur developpee", m.Portee, 50.0);
            Banc.Verifie("dProf = 1", m.DProf, 1.0);
            Banc.Verifie("pente = 2 %", m.PentePct, 2.0);

            // La pente est DELEGUEE a CoupeRules.PenteReelle : une cote qui contredirait
            // le profil du meme reseau serait pire que pas de cote.
            Banc.Verifie("accord avec PenteReelle",
                m.PentePct, CoupeRules.PenteReelle(1.0, 2.0, 50));

            // Un collecteur courbe est plus long que sa corde, donc sa pente est plus
            // DOUCE que ce qu'une cote a vol d'oiseau laisserait croire. C'est la raison
            // d'etre de ce calcul.
            MetriquesCotation corde = CotationRules.Metriques(0, 1.0, 50, 2.0);
            MetriquesCotation courbe = CotationRules.AuDeveloppe(58, 1.0, 2.0);
            Banc.Verifie("courbe : pente plus douce que la corde",
                courbe.PentePct < corde.PentePct, true);

            // Longueur nulle : PenteReelle exige longueur > 0.
            Banc.Verifie("longueur nulle : pas de pente",
                double.IsNaN(CotationRules.AuDeveloppe(0, 1, 2).PentePct), true);
            Banc.Verifie("longueur nulle : dist = denivele",
                CotationRules.AuDeveloppe(0, 1, 2).Dist, 1.0);

            // Un fil d'eau qui REMONTE : pente negative. Le controle doit la rendre.
            Banc.Verifie("fil d'eau qui remonte",
                CotationRules.AuDeveloppe(20, 2.0, 1.5).PentePct, -2.5);
        }

        private static void Libelles()
        {
            Banc.Groupe("CotationRules.Format");

            // dH est la variation d'ALTITUDE : s'enfoncer s'ecrit negatif.
            Banc.Verifie("descente",
                CotationRules.Format(CotationRules.AuDeveloppe(50, 1.0, 2.0), true),
                "L = 50.01 m   dH = -1.00 m   p = 2.0 %");

            Banc.Verifie("remontee",
                CotationRules.Format(CotationRules.AuDeveloppe(20, 2.0, 1.5), true),
                "L = 20.01 m   dH = +0.50 m   p = -2.5 %");

            // Denivele nul : PAS de signe, comme l'app (chaine vide).
            Banc.Verifie("denivele nul sans signe",
                CotationRules.Format(CotationRules.AuDeveloppe(10, 1.0, 1.0), true),
                "L = 10.00 m   dH = 0.00 m   p = 0.0 %");

            // Pente non definie : elle DISPARAIT du libelle, elle ne vaut pas zero.
            Banc.Verifie("pente absente : deux termes",
                CotationRules.Format(CotationRules.Metriques(5, 1, 5, 3), true),
                "L = 2.00 m   dH = -2.00 m");

            Banc.Verifie("avecPente faux : deux termes",
                CotationRules.Format(CotationRules.AuDeveloppe(50, 1.0, 2.0), false),
                "L = 50.01 m   dH = -1.00 m");

            // Le gabarit AROD ne porte AUCUN caractere au-dela de U+00FF : ni le Delta
            // (U+0394) de l'app, ni son signe moins typographique (U+2212).
            string[] echantillons =
            {
                CotationRules.Format(CotationRules.AuDeveloppe(50, 1.0, 2.0), true),
                CotationRules.Format(CotationRules.AuDeveloppe(20, 2.0, 1.5), true),
                CotationRules.Format(CotationRules.Metriques(5, 1, 5, 3), true),
                CotationRules.Portee2D(12.5),
                CotationRules.Portee2D(double.NaN),
            };
            int pire = 0;
            foreach (string t in echantillons)
            {
                foreach (char c in t) if (c > pire) pire = c;
            }
            Banc.Verifie("aucun caractere au-dela de U+00FF", pire <= 0xFF, true);
            Banc.Verifie("pas de Delta U+0394",
                echantillons[0].IndexOf('Δ'), -1);
            Banc.Verifie("pas de signe moins U+2212",
                echantillons[0].IndexOf('−'), -1);

            Banc.Verifie("portee 2D", CotationRules.Portee2D(12.5), "12.50 m");
            Banc.Verifie("portee 2D inconnue", CotationRules.Portee2D(double.NaN), "? m");
            Banc.Verifie("portee 2D infinie",
                CotationRules.Portee2D(double.PositiveInfinity), "? m");
        }

        private static void Arrondis()
        {
            Banc.Groupe("CotationRules — le zero n'a pas de signe");

            // -0,001 m d'altitude : arrondi a deux decimales c'est zero, et un zero ne
            // porte pas de moins. Le signe se lit sur la valeur ARRONDIE.
            string t = CotationRules.Format(CotationRules.AuDeveloppe(10, 0, 0.001), true);
            Banc.Verifie("pas de « -0.00 »", t.Contains("-0.00"), false);
            Banc.Verifie("ecrit « dH = 0.00 m »", t.Contains("dH = 0.00 m"), true);

            // Pente de -0,004 % : au dixieme c'est zero, pas « -0.0 ».
            string p = CotationRules.Format(CotationRules.AuDeveloppe(1000, 0, -0.04), true);
            Banc.Verifie("pas de « -0.0 % »", p.Contains("-0.0 %"), false);
            Banc.Verifie("ecrit « p = 0.0 % »", p.Contains("p = 0.0 %"), true);
        }

        private static void Culture()
        {
            Banc.Groupe("CotationRules — culture invariante");

            // Un dessin partage ne doit pas changer de libelle selon les reglages
            // regionaux de qui l'ouvre : en francais la virgule decimale ferait « 50,01 ».
            //
            // Le banc tourne en mode globalisation INVARIANTE (InvariantGlobalization
            // dans Tests.csproj, pour qu'il n'exige aucune donnee ICU) : « fr-FR » y est
            // refuse. On fabrique donc une culture a virgule decimale a partir de
            // l'invariante — ce qui teste exactement la propriete voulue : le format ne
            // consulte PAS CurrentCulture.
            CultureInfo virgule = (CultureInfo)CultureInfo.InvariantCulture.Clone();
            virgule.NumberFormat.NumberDecimalSeparator = ",";
            virgule.NumberFormat.NumberGroupSeparator = " ";

            CultureInfo avant = Thread.CurrentThread.CurrentCulture;
            try
            {
                Thread.CurrentThread.CurrentCulture = virgule;
                // Controle du dispositif : sans culture explicite, ce nombre prendrait
                // bien la virgule. Si cette ligne echoue, le test ne prouve plus rien.
                Banc.Verifie("temoin : la culture courante met une virgule",
                    (50.01).ToString("F2"), "50,01");

                Banc.Verifie("point decimal malgre la culture courante",
                    CotationRules.Format(CotationRules.AuDeveloppe(50, 1.0, 2.0), true),
                    "L = 50.01 m   dH = -1.00 m   p = 2.0 %");
                Banc.Verifie("portee 2D : point decimal, pas de separateur de milliers",
                    CotationRules.Portee2D(1234.5), "1234.50 m");
            }
            finally
            {
                Thread.CurrentThread.CurrentCulture = avant;
            }
        }
    }
}
