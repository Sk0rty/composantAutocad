using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>Les regles de la commande COLONNE (elements de colonne de chute).</summary>
    internal static class TestsColonne
    {
        internal static void Tout()
        {
            Banc.Groupe("ColonneRules.TailleBloc — Ø <= 75 -> 75, 75 < Ø <= 100 -> 100 ...");
            Banc.Verifie("Ø 60",  ColonneRules.TailleBloc(60),  75);
            Banc.Verifie("Ø 75",  ColonneRules.TailleBloc(75),  75);
            Banc.Verifie("Ø 76",  ColonneRules.TailleBloc(76),  100);
            Banc.Verifie("Ø 100", ColonneRules.TailleBloc(100), 100);
            Banc.Verifie("Ø 101", ColonneRules.TailleBloc(101), 125);
            Banc.Verifie("Ø 125", ColonneRules.TailleBloc(125), 125);
            Banc.Verifie("Ø 126", ColonneRules.TailleBloc(126), 150);
            Banc.Verifie("Ø 150", ColonneRules.TailleBloc(150), 150);
            // Au-dela de 150 le bloc PLAFONNE : il n'en existe pas de plus grand.
            Banc.Verifie("Ø 160 plafonne", ColonneRules.TailleBloc(160), 150);
            Banc.Verifie("Ø 300 plafonne", ColonneRules.TailleBloc(300), 150);

            Banc.Groupe("ColonneRules.EstPlafonne — et il faut le DIRE a l'utilisateur");
            Banc.Verifie("Ø 150", ColonneRules.EstPlafonne(150), false);
            Banc.Verifie("Ø 151", ColonneRules.EstPlafonne(151), true);
            Banc.Verifie("Ø 300", ColonneRules.EstPlafonne(300), true);

            Banc.Groupe("ColonneRules.EtatVisibilite — le « P » est la variante hachuree");
            Banc.Verifie("100 creux", ColonneRules.EtatVisibilite(100, false), "100");
            Banc.Verifie("100 plein", ColonneRules.EtatVisibilite(100, true),  "100P");
            Banc.Verifie("75 plein",  ColonneRules.EtatVisibilite(75, true),   "75P");

            Banc.Groupe("ColonneRules.Etiquette — materiau, Ø, et l'effluent en option");
            Banc.Verifie("fonte 125 sans effluent",
                ColonneRules.Etiquette("F", 125, null), "F\u00d8125");
            Banc.Verifie("fonte 100 en EP",
                ColonneRules.Etiquette("F", 100, "EP"), "EP\\PF\u00d8100");
            Banc.Verifie("gres 150 en EU",
                ColonneRules.Etiquette("G", 150, "EU"), "EU\\PG\u00d8150");
            Banc.Verifie("fonte 100 en EPM",
                ColonneRules.Etiquette("F", 100, "EPM"), "EPM\\PF\u00d8100");
            Banc.Verifie("effluent vide = pas de ligne",
                ColonneRules.Etiquette("PVC", 110, ""), "PVC\u00d8110");

            Banc.Groupe("ColonneRules.Justification — le texte s'ECARTE du symbole");
            // Symbole a gauche du texte -> le texte est cale a gauche, et inversement.
            Banc.Verifie("symbole a gauche",
                ColonneRules.Justification(0, 10), JustifEtiquette.HautGauche);
            Banc.Verifie("symbole a droite",
                ColonneRules.Justification(10, 0), JustifEtiquette.HautDroite);
            Banc.Verifie("meme abscisse -> gauche par defaut",
                ColonneRules.Justification(5, 5), JustifEtiquette.HautGauche);

            Banc.Groupe("ColonneRules.FormatDiametre");
            Banc.Verifie("entier",   ColonneRules.FormatDiametre(125),  "125");
            Banc.Verifie("decimale", ColonneRules.FormatDiametre(32.5), "32.5");
        }
    }
}
