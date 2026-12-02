using System;
using AutoCADExtensions.Modules.Batiment;

namespace ArodTests
{
    /// <summary>
    /// La porte CHOISIE PAR LA MESURE. Demande a l'essai : definir la largeur en
    /// cliquant deux points du dessin, pour les portes aussi. Une porte n'a pourtant pas
    /// de largeur libre -- le gabarit en porte quatre, et les redimensionner deformerait
    /// le vantail. La mesure ne regle donc pas la porte : elle la CHOISIT.
    /// </summary>
    internal static class TestsPorteMesuree
    {
        internal static void Tout()
        {
            Choix();
            Ecart();
            Refus();
        }

        private static void Choix()
        {
            Banc.Groupe("OuvertureRules.PorteLaPlusProche — le bloc le plus proche");
            double e;

            // Les percements releves : 0,81 · 0,91 · 1,01 · 1,54.
            Banc.Verifie("pile sur P73", OuvertureRules.PorteLaPlusProche(0.81, out e).Code, "P73");
            Banc.Verifie("ecart nul", Math.Round(e, 9), 0.0);
            Banc.Verifie("pile sur P83", OuvertureRules.PorteLaPlusProche(0.91, out e).Code, "P83");
            Banc.Verifie("pile sur P93", OuvertureRules.PorteLaPlusProche(1.01, out e).Code, "P93");
            Banc.Verifie("pile sur la double",
                OuvertureRules.PorteLaPlusProche(1.54, out e).Code, "PD");

            // Entre deux : c'est le plus proche qui gagne.
            Banc.Verifie("0,83 tire vers P73",
                OuvertureRules.PorteLaPlusProche(0.83, out e).Code, "P73");
            Banc.Verifie("0,89 tire vers P83",
                OuvertureRules.PorteLaPlusProche(0.89, out e).Code, "P83");
            Banc.Verifie("1,30 tire vers la double",
                OuvertureRules.PorteLaPlusProche(1.30, out e).Code, "PD");
            // Une baie bien plus large reste rattachee a la plus large du catalogue.
            Banc.Verifie("2,40 reste la double",
                OuvertureRules.PorteLaPlusProche(2.40, out e).Code, "PD");
        }

        private static void Ecart()
        {
            Banc.Groupe("OuvertureRules — l'ecart se dit");
            double e;

            // Le seuil : la moitie du pas entre deux portes voisines (0,81 · 0,91 · 1,01).
            Banc.Verifie("le seuil vaut 5 cm", OuvertureRules.EcartPorteAcceptable, 0.05);

            OuvertureRules.PorteLaPlusProche(0.93, out e);
            Banc.Verifie("0,93 : 2 cm d'ecart", Math.Round(e, 9), 0.02);
            Banc.Verifie("c'est acceptable", e <= OuvertureRules.EcartPorteAcceptable, true);

            OuvertureRules.PorteLaPlusProche(1.20, out e);
            Banc.Verifie("1,20 : 19 cm d'ecart", Math.Round(e, 9), 0.19);
            Banc.Verifie("la commande doit le dire",
                e > OuvertureRules.EcartPorteAcceptable, true);

            // Le pas du catalogue : 10 cm entre P73, P83 et P93. Un demi-pas, c'est
            // 5 cm -- d'ou le seuil, qui n'est donc pas un chiffre invente.
            double p73 = OuvertureRules.PorteDe("P73").Ouverture;
            double p83 = OuvertureRules.PorteDe("P83").Ouverture;
            Banc.Verifie("le pas du catalogue", Math.Round(p83 - p73, 9), 0.10);
            Banc.Verifie("le seuil en est la moitie",
                Math.Round(OuvertureRules.EcartPorteAcceptable * 2, 9),
                Math.Round(p83 - p73, 9));
        }

        private static void Refus()
        {
            Banc.Groupe("OuvertureRules.PorteLaPlusProche — ce qu'elle refuse");
            double e;
            Banc.Verifie("mesure nulle", OuvertureRules.PorteLaPlusProche(0, out e), null);
            Banc.Verifie("mesure negative", OuvertureRules.PorteLaPlusProche(-1, out e), null);
            Banc.Verifie("NaN", OuvertureRules.PorteLaPlusProche(double.NaN, out e), null);
            Banc.Verifie("l'ecart est alors NaN", double.IsNaN(e), true);
        }
    }
}
