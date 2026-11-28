using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Canalisations;

namespace ArodTests
{
    /// <summary>
    /// Les branchements, et donc la culotte. Le relevé qui a refondé la commande : une
    /// culotte n'est pas un symbole dans AROD, c'est une piece au bordereau et une
    /// OBSERVATION au plan (BRCHT_RAC / BRCHT_RAC_DBL).
    /// </summary>
    internal static class TestsBranchement
    {
        internal static void Tout()
        {
            Vocabulaire();
            Qualificatifs();
            Numeros();
            LibelleSimple();
            LibelleDouble();
            DeuxLibelles();
            Numerotation();
            Horaires();
            Plafond();
        }

        private static void Vocabulaire()
        {
            Banc.Groupe("BranchementRules — les 8 types de raccordement");

            Banc.Verifie("huit types", BranchementRules.TypesRaccordement.Count, 8);
            // L'ordre de BRANCH_TYPES de l'app, et son premier element est son defaut.
            Banc.Verifie("le 1er est le piquage direct",
                BranchementRules.TypesRaccordement[0], BranchementRules.TypePiquage);
            Banc.Verifie("le 2e est la culotte",
                BranchementRules.TypesRaccordement[1], "raccordement par culotte");
            Banc.Verifie("le 3e est la culotte double",
                BranchementRules.TypesRaccordement[2], "raccordement par culotte double");
            Banc.Verifie("le dernier",
                BranchementRules.TypesRaccordement[7], "raccordement par regard non visitable");

            Banc.Verifie("culotte double -> double",
                BranchementRules.EstDouble(BranchementRules.TypeCulotteDouble), true);
            Banc.Verifie("culotte simple -> pas double",
                BranchementRules.EstDouble(BranchementRules.TypeCulotte), false);
            Banc.Verifie("piquage -> pas double",
                BranchementRules.EstDouble(BranchementRules.TypePiquage), false);
            Banc.Verifie("null -> pas double", BranchementRules.EstDouble(null), false);

            Banc.Verifie("les deux culottes sont des culottes",
                BranchementRules.EstCulotte(BranchementRules.TypeCulotte)
                && BranchementRules.EstCulotte(BranchementRules.TypeCulotteDouble), true);
            Banc.Verifie("le piquage n'en est pas une",
                BranchementRules.EstCulotte(BranchementRules.TypePiquage), false);

            // Le catalogue AROD n'a de code QUE pour les culottes : ne pas en inventer
            // pour les six autres types.
            Banc.Verifie("code culotte",
                BranchementRules.CodeAROD(BranchementRules.TypeCulotte), "BRCHT_RAC");
            Banc.Verifie("code culotte double",
                BranchementRules.CodeAROD(BranchementRules.TypeCulotteDouble), "BRCHT_RAC_DBL");
            Banc.Verifie("piquage : AUCUN code",
                BranchementRules.CodeAROD(BranchementRules.TypePiquage), null);
            Banc.Verifie("clips : AUCUN code",
                BranchementRules.CodeAROD("raccordement par clips"), null);

            Banc.Verifie("code d'observation", BranchementRules.Code, "BRCHT");

            // Les angles de la bibliotheque de pieces : 45 / 87.
            Banc.Verifie("deux angles de culotte", BranchementRules.AnglesCulotte.Count, 2);
            Banc.Verifie("45 degres", BranchementRules.AnglesCulotte[0], 45.0);
            Banc.Verifie("87 degres", BranchementRules.AnglesCulotte[1], 87.0);

            Banc.Groupe("BranchementRules — les 12 orientations horaires");
            Banc.Verifie("douze", BranchementRules.Orientations.Count, 12);
            Banc.Verifie("la 1re est 1h", BranchementRules.Orientations[0], "1h");
            Banc.Verifie("la derniere est 12h", BranchementRules.Orientations[11], "12h");
            Banc.Verifie("pas de 0h", BranchementRules.Orientations.Contains("0h"), false);

            Banc.Verifie("heure -> orientation", BranchementRules.OrientationDepuisHeure(3), "3h");
            Banc.Verifie("13h refuse", BranchementRules.OrientationDepuisHeure(13), null);
            Banc.Verifie("0h refuse", BranchementRules.OrientationDepuisHeure(0), null);
        }

        private static void Qualificatifs()
        {
            Banc.Groupe("BranchementRules — les 19 qualificatifs");

            Banc.Verifie("cinq groupes", BranchementRules.GroupesQualificatifs.Count, 5);
            Banc.Verifie("dix-neuf qualificatifs",
                BranchementRules.TousQualificatifs().Count, 19);

            // Les libelles et les tailles de chaque groupe, contre BRANCH_QUAL_GROUPS.
            string[] labs = { "Position", "Orientation", "Étanchéité", "Fonctionnement", "Structure" };
            int[] tailles = { 3, 2, 5, 5, 4 };
            for (int i = 0; i < 5; i++)
            {
                Banc.Verifie($"groupe {i + 1} : libelle",
                    BranchementRules.GroupesQualificatifs[i].Libelle, labs[i]);
                Banc.Verifie($"groupe {i + 1} : {tailles[i]} items",
                    BranchementRules.GroupesQualificatifs[i].Items.Count, tailles[i]);
            }

            Banc.Verifie("1er qualificatif",
                BranchementRules.TousQualificatifs()[0], "légèrement pénétrant");
            Banc.Verifie("dernier qualificatif",
                BranchementRules.TousQualificatifs()[18], "effondré");

            // Verifie sur la source : aucun qualificatif ne depasse U+00FF. Les accents
            // francais tiennent tous sous ce plafond, le gabarit peut donc les ecrire.
            int pire = 0;
            foreach (string q in BranchementRules.TousQualificatifs())
            {
                foreach (char c in q) if (c > pire) pire = c;
            }
            Banc.Verifie("aucun qualificatif au-dela de U+00FF", pire <= 0xFF, true);
            Banc.Verifie("mais bien des accents", pire > 0x7F, true);
        }

        private static void Numeros()
        {
            Banc.Groupe("BranchementRules.Numero");

            Banc.Verifie("rang 0 -> a", BranchementRules.Numero(1, 0), "1a");
            Banc.Verifie("rang 1 -> b", BranchementRules.Numero(1, 1), "1b");
            Banc.Verifie("numero 12", BranchementRules.Numero(12, 0), "12a");
            Banc.Verifie("rang 25 -> z", BranchementRules.Numero(3, 25), "3z");

            // L'app ferait charCodeAt+1 et produirait « 3{ ». Un numero illisible vaut
            // moins qu'un refus.
            Banc.Verifie("rang 26 refuse", BranchementRules.Numero(3, 26), null);
            Banc.Verifie("rang negatif refuse", BranchementRules.Numero(3, -1), null);
            Banc.Verifie("numero 0 refuse", BranchementRules.Numero(0, 0), null);
        }

        private static void LibelleSimple()
        {
            Banc.Groupe("BranchementRules.Libelle — simple (port de buildBranchTxt)");

            Banc.Verifie("tout renseigne",
                BranchementRules.Libelle("1a", "3h", BranchementRules.TypeCulotte,
                    new List<string> { "pénétrant", "obturé" }),
                "Branchement n°1a à 3h - raccordement par culotte - pénétrant, obturé");

            Banc.Verifie("sans qualificatif",
                BranchementRules.Libelle("1a", "3h", BranchementRules.TypeCulotte, null),
                "Branchement n°1a à 3h - raccordement par culotte");

            Banc.Verifie("sans orientation",
                BranchementRules.Libelle("2b", null, BranchementRules.TypeCulotte, null),
                "Branchement n°2b - raccordement par culotte");

            Banc.Verifie("sans type",
                BranchementRules.Libelle("1a", "9h", null, null),
                "Branchement n°1a à 9h");

            Banc.Verifie("numero seul",
                BranchementRules.Libelle("1a", null, null, null),
                "Branchement n°1a");

            // Une liste de qualificatifs vides ne doit pas poser un separateur orphelin.
            Banc.Verifie("qualificatifs vides ignores",
                BranchementRules.Libelle("1a", null, null, new List<string> { "", "  " }),
                "Branchement n°1a");

            Banc.Verifie("numero manquant -> null",
                BranchementRules.Libelle(null, "3h", BranchementRules.TypeCulotte, null), null);
        }

        private static void LibelleDouble()
        {
            Banc.Groupe("BranchementRules.Libelle — double : l'ORDRE change");

            // Ce n'est pas une inattention de l'app : pour un double, le type est COMMUN
            // aux deux branchements, donc il passe en QUEUE des deux libelles, apres les
            // qualificatifs qui, eux, sont propres a chacun.
            Banc.Verifie("double : le type en QUEUE",
                BranchementRules.Libelle("1a", "3h", BranchementRules.TypeCulotteDouble,
                    new List<string> { "pénétrant" }),
                "Branchement n°1a à 3h - pénétrant - raccordement par culotte double");

            // Le meme jeu de donnees en simple met le type AVANT. C'est le controle qui
            // donne du mordant au precedent.
            Banc.Verifie("simple : le type AVANT",
                BranchementRules.Libelle("1a", "3h", BranchementRules.TypeCulotte,
                    new List<string> { "pénétrant" }),
                "Branchement n°1a à 3h - raccordement par culotte - pénétrant");

            Banc.Verifie("double sans qualificatif",
                BranchementRules.Libelle("1b", "9h", BranchementRules.TypeCulotteDouble, null),
                "Branchement n°1b à 9h - raccordement par culotte double");
        }

        private static void DeuxLibelles()
        {
            Banc.Groupe("BranchementRules.Libelles");

            List<string> un = BranchementRules.Libelles(4, BranchementRules.TypeCulotte,
                "3h", null, null, null);
            Banc.Verifie("simple : un seul libelle", un.Count, 1);
            Banc.Verifie("simple : n°4a", un[0].Contains("n°4a"), true);

            List<string> deux = BranchementRules.Libelles(4,
                BranchementRules.TypeCulotteDouble,
                "3h", new List<string> { "pénétrant" },
                "9h", new List<string> { "obturé" });
            Banc.Verifie("double : DEUX libelles", deux.Count, 2);
            Banc.Verifie("double : lettres consecutives",
                deux[0].Contains("n°4a") && deux[1].Contains("n°4b"), true);
            // Chacun garde SON orientation et SES qualificatifs.
            Banc.Verifie("le 1er garde son orientation", deux[0].Contains("à 3h"), true);
            Banc.Verifie("le 2nd garde la sienne", deux[1].Contains("à 9h"), true);
            Banc.Verifie("qualificatifs propres au 1er",
                deux[0].Contains("pénétrant") && !deux[0].Contains("obturé"), true);
            Banc.Verifie("qualificatifs propres au 2nd",
                deux[1].Contains("obturé") && !deux[1].Contains("pénétrant"), true);
            // Et le type est le meme, en queue des deux.
            Banc.Verifie("le type en queue des deux",
                deux[0].EndsWith("raccordement par culotte double")
                && deux[1].EndsWith("raccordement par culotte double"), true);

            Banc.Verifie("numero 0 -> null",
                BranchementRules.Libelles(0, BranchementRules.TypeCulotte, null, null, null, null),
                null);
        }

        private static void Numerotation()
        {
            Banc.Groupe("BranchementRules.NumeroSuivant (port de nextBn)");

            Banc.Verifie("rien -> 1", BranchementRules.NumeroSuivant(null), 1);
            Banc.Verifie("liste vide -> 1",
                BranchementRules.NumeroSuivant(new List<string>()), 1);

            Banc.Verifie("un branchement n°1a -> 2",
                BranchementRules.NumeroSuivant(new List<string>
                    { "Branchement n°1a à 3h - raccordement par culotte" }), 2);

            // La LETTRE n'entre pas dans le compte : 1a et 1b sont les deux branchements
            // d'une meme culotte double, donc un SEUL numero.
            Banc.Verifie("1a et 1b -> 2",
                BranchementRules.NumeroSuivant(new List<string>
                    { "Branchement n°1a à 3h", "Branchement n°1b à 9h" }), 2);

            Banc.Verifie("le plus grand gagne, pas le dernier",
                BranchementRules.NumeroSuivant(new List<string>
                    { "Branchement n°7a", "Branchement n°2a" }), 8);

            // Une ligne de repere peut porter plusieurs lignes, separees par \P.
            Banc.Verifie("plusieurs sur une seule etiquette",
                BranchementRules.NumeroSuivant(new List<string>
                    { "Branchement n°3a à 3h\\PBranchement n°5b à 9h" }), 6);

            Banc.Verifie("insensible a la casse",
                BranchementRules.NumeroSuivant(new List<string> { "BRANCHEMENT N°9A" }), 10);

            // Un texte qui n'est pas un branchement ne compte pas.
            Banc.Verifie("un defaut ne compte pas",
                BranchementRules.NumeroSuivant(new List<string>
                    { "Fissure longitudinale", "R12 - 30x30" }), 1);
            Banc.Verifie("null dans la liste tolere",
                BranchementRules.NumeroSuivant(new List<string> { null, "Branchement n°2a" }), 3);
        }

        private static void Horaires()
        {
            Banc.Groupe("BranchementRules.CoteEnPlan — l'horaire se lit vers l'AVAL");

            Banc.Verifie("3h : a droite", BranchementRules.CoteEnPlan("3h"), 1);
            Banc.Verifie("9h : a gauche", BranchementRules.CoteEnPlan("9h"), -1);
            Banc.Verifie("1h : a droite", BranchementRules.CoteEnPlan("1h"), 1);
            Banc.Verifie("5h : a droite", BranchementRules.CoteEnPlan("5h"), 1);
            Banc.Verifie("7h : a gauche", BranchementRules.CoteEnPlan("7h"), -1);
            Banc.Verifie("11h : a gauche", BranchementRules.CoteEnPlan("11h"), -1);

            // Une arrivee en voute ou en radier est VERTICALE : aucune direction en plan.
            // Rendre 0 est une information, pas un echec — inventer un cote mettrait un
            // trait la ou le releve ne dit rien.
            Banc.Verifie("12h (voute) : aucune direction", BranchementRules.CoteEnPlan("12h"), 0);
            Banc.Verifie("6h (radier) : aucune direction", BranchementRules.CoteEnPlan("6h"), 0);

            Banc.Verifie("vide -> 0", BranchementRules.CoteEnPlan(""), 0);
            Banc.Verifie("null -> 0", BranchementRules.CoteEnPlan(null), 0);
            Banc.Verifie("13h -> 0", BranchementRules.CoteEnPlan("13h"), 0);
            Banc.Verifie("n'importe quoi -> 0", BranchementRules.CoteEnPlan("midi"), 0);

            Banc.Verifie("heure lue", BranchementRules.HeureDeOrientation("7h"), 7);
            Banc.Verifie("heure lue sans h", BranchementRules.HeureDeOrientation("7"), 7);
            Banc.Verifie("heure hors bornes", BranchementRules.HeureDeOrientation("25h"), 0);
        }

        private static void Plafond()
        {
            Banc.Groupe("BranchementRules — le plafond U+00FF du gabarit");

            // L'app separe les parties par un tiret demi-cadratin « – » (U+2013), qui est
            // au-dela du plafond. Quatrieme fois que ce plafond impose un ecart.
            Banc.Verifie("le separateur est un tiret ASCII",
                BranchementRules.Separateur, "-");

            string[] echantillons =
            {
                BranchementRules.Libelle("1a", "3h", BranchementRules.TypeCulotte,
                    BranchementRules.TousQualificatifs()),
                BranchementRules.Libelle("9z", "12h", BranchementRules.TypeCulotteDouble,
                    BranchementRules.TousQualificatifs()),
            };
            int pire = 0;
            foreach (string t in echantillons)
            {
                foreach (char c in t) if (c > pire) pire = c;
            }
            Banc.Verifie("aucun caractere au-dela de U+00FF", pire <= 0xFF, true);
            Banc.Verifie("pas de tiret U+2013", echantillons[0].IndexOf('–'), -1);
            Banc.Verifie("pas de tiret U+2014", echantillons[0].IndexOf('—'), -1);
            // Le degre, lui, est DANS le gabarit (0xB0) : « n° » est donc permis.
            Banc.Verifie("le symbole degre est garde",
                echantillons[0].IndexOf('°') >= 0, true);

            // Tous les types de raccordement aussi.
            int pireType = 0;
            foreach (string t in BranchementRules.TypesRaccordement)
            {
                foreach (char c in t) if (c > pireType) pireType = c;
            }
            Banc.Verifie("les 8 types tiennent sous U+00FF", pireType <= 0xFF, true);
        }
    }
}
