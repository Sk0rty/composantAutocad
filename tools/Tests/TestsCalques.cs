using System.Collections.Generic;
using AutoCADExtensions.Modules;
using AutoCADExtensions.Modules.Canalisations;

namespace ArodTests
{
    /// <summary>
    /// « Tout doit toujours etre mis dans les bons calques. »
    ///
    /// Ce groupe transforme cette regle en quelque chose qu'une machine refuse. Il verifie
    /// que CHAQUE calque qu'une commande peut produire appartient aux 27 du gabarit. Trois
    /// modules ecrivaient des noms inventes ; ce test les aurait arretes.
    /// </summary>
    internal static class TestsCalques
    {
        internal static void Tout()
        {
            Reference();
            ToutCalqueProduitExiste();
            LesPieges();
        }

        private static void Reference()
        {
            Banc.Groupe("CalquesArod — la liste relevee dans le gabarit");
            Banc.Verifie("27 calques", CalquesArod.Tous.Count, 27);
            Banc.Verifie("le calque 0 en fait partie", CalquesArod.Existe("0"), true);
            Banc.Verifie("insensible a la casse", CalquesArod.Existe("a210-murs rdc"), true);
            Banc.Verifie("null", CalquesArod.Existe(null), false);
            Banc.Verifie("vide", CalquesArod.Existe("   "), false);

            // La SEULE exception du depot, et elle est explicite : le gabarit ne porte
            // aucun calque de cotation, mais `arod-design-system.js` en declare deux —
            // les deux seuls qu'il declare et que le gabarit n'a pas. A610 est donc une
            // autorite de la charte, plus faible que le gabarit, et la commande COTATION
            // doit le CREER. Ce test est la pour que l'exception reste voulue : si
            // quelqu'un l'ajoutait aux 27, il echouerait.
            Banc.Verifie("A610-COTES OUVRAGES n'est PAS dans les 27",
                CalquesArod.Existe(CalquesArod.CotesOuvrages), false);
            Banc.Verifie("son nom suit la nomenclature Annn- de la charte",
                CalquesArod.CotesOuvrages.StartsWith("A6"), true);
            Banc.Verifie("sa couleur ACI est celle du design system",
                (int)CalquesArod.CotesOuvragesAci, 5);
        }

        private static void ToutCalqueProduitExiste()
        {
            Banc.Groupe("Tout calque produit par CanalisationRules existe dans le gabarit");

            Situation[] situations =
            {
                Situation.Enterree, Situation.Elevation,
                Situation.SupposeeEnterree, Situation.SupposeeElevation
            };
            string[] effluents = { "EU", "EP", "Unitaire", "eaux usees", "eaux pluviales", "", null, "n'importe quoi" };

            int verifies = 0;
            foreach (Situation sit in situations)
            {
                foreach (string eff in effluents)
                {
                    string calque = CanalisationRules.Calque(eff, sit);
                    if (!CalquesArod.Existe(calque))
                    {
                        Banc.Verifie($"Calque({eff ?? "null"}, {sit}) hors gabarit", calque, "(un des 27 calques)");
                    }
                    verifies++;
                }
            }
            Banc.Verifie($"{verifies} combinaisons effluent x situation, toutes dans le gabarit", true, true);

            foreach (PipeType t in new[] { PipeType.EauxUsees, PipeType.EauxPluviales, PipeType.EauPotable, PipeType.Reseau })
            {
                foreach (Situation sit in situations)
                {
                    Banc.Verifie($"{t} / {sit}", CalquesArod.Existe(CanalisationRules.Calque(t, sit)), true);
                }
            }
        }

        private static void LesPieges()
        {
            Banc.Groupe("Les noms inventes doivent etre REFUSES");
            // Exactement ceux que les trois modules ecrivaient avant correction.
            string[] inventes =
            {
                "EAUX_USEES", "EAUX_PLUVIALES", "EAU_POTABLE", "RESEAU", "CANALISATIONS",
                "RACCORDS", "MURS", "MURS_RDC", "MURS_SOUS_SOL", "CLOISONS",
                "ROUTES", "RUES", "CHEMINS", "PARKINGS", "VOIRIE", "RESEAUX",
                "RESEAU_ELECTRIQUE", "RESEAU_GAZ", "RESEAU_TELECOM", "ECLAIRAGE_PUBLIC"
            };
            foreach (string nom in inventes)
            {
                Banc.Verifie($"« {nom} » n'est pas un calque AROD", CalquesArod.Existe(nom), false);
            }

            Banc.Groupe("L'irregularite du gabarit, preservee telle quelle");
            // « AH2 HACH MURS SS » a une ESPACE la ou ses voisins ont un tiret.
            Banc.Verifie("AH2 avec une espace", CalquesArod.Existe("AH2 HACH MURS SS"), true);
            Banc.Verifie("AH2 avec un tiret n'existe PAS", CalquesArod.Existe("AH2-HACH MURS SS"), false);
            Banc.Verifie("AH1 a bien un tiret", CalquesArod.Existe("AH1-HACH MURS RDC"), true);
        }
    }
}
