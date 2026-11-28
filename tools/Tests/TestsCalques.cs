using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.VRD;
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
            Voirie();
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

        /// <summary>
        /// La voirie : son calque doit etre DANS les 27, apres la correction des six noms
        /// inventes (ROUTES, RUES, CHEMINS, PARKINGS, AXES_VOIRIE, MARQUAGE_SOL).
        /// </summary>
        private static void Voirie()
        {
            Banc.Groupe("VoirieRules — la voirie est dans la charte");

            foreach (NatureVoie n
                     in (NatureVoie[])
                        Enum.GetValues(typeof(NatureVoie)))
            {
                string c = VoirieRules.Calque(n);
                Banc.Verifie($"Calque({n}) dans les 27", CalquesArod.Existe(c), true);
                Banc.Verifie($"Calque({n}) = A800", c, CalquesArod.AmenagementExterieur);
            }

            // Les anciens noms doivent rester refuses : s'ils revenaient, ce test
            // tomberait avec celui des pieges plus bas.
            foreach (string invente in new[] { "ROUTES", "RUES", "CHEMINS", "PARKINGS",
                                               "AXES_VOIRIE", "MARQUAGE_SOL" })
            {
                Banc.Verifie($"« {invente} » reste hors charte",
                    CalquesArod.Existe(invente), false);
            }

            // Le precedent qui a tranche : BORDURE dessine des bordures de VOIRIE, et
            // elle est deja sur ce calque.
            Banc.Verifie("meme calque que l'amenagement exterieur",
                VoirieRules.Calque(
                    NatureVoie.Route),
                AmenagementRules.Calque);

            Banc.Groupe("VoirieRules — natures de voie");
            Banc.Verifie("largeur proposee route",
                VoirieRules.LargeurProposee(
                    NatureVoie.Route), 7.0);
            Banc.Verifie("largeur proposee chemin",
                VoirieRules.LargeurProposee(
                    NatureVoie.Chemin), 3.0);

            // Le marquage n'a de sens que sur une chaussee circulee.
            Banc.Verifie("marquage sur une route",
                VoirieRules.AdmetMarquage(
                    NatureVoie.Route), true);
            Banc.Verifie("marquage sur une rue",
                VoirieRules.AdmetMarquage(
                    NatureVoie.Rue), true);
            Banc.Verifie("pas de marquage sur un chemin",
                VoirieRules.AdmetMarquage(
                    NatureVoie.Chemin), false);
            Banc.Verifie("pas de marquage sur un parking",
                VoirieRules.AdmetMarquage(
                    NatureVoie.Parking), false);

            // Les mots-cles sont tapables dans AutoCAD, et relisibles.
            foreach (NatureVoie n
                     in (NatureVoie[])
                        Enum.GetValues(typeof(NatureVoie)))
            {
                string mc = VoirieRules.MotCle(n);
                Banc.Verifie($"« {mc} » sans espace ni accent",
                    mc.IndexOf(' ') < 0 && EstAscii(mc), true);
                NatureVoie relu;
                Banc.Verifie($"« {mc} » se relit",
                    VoirieRules.NatureDepuisMotCle(
                        mc.ToLowerInvariant(), out relu) && relu == n, true);
            }

            NatureVoie bidon;
            Banc.Verifie("mot-cle inconnu refuse",
                VoirieRules.NatureDepuisMotCle("autoroute",
                    out bidon), false);
            Banc.Verifie("mot-cle vide refuse",
                VoirieRules.NatureDepuisMotCle("", out bidon),
                false);
        }

        private static bool EstAscii(string s)
        {
            foreach (char c in s) if (c > 0x7F) return false;
            return true;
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
