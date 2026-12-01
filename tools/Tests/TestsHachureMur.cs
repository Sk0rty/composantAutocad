using System;
using AutoCADExtensions.Modules;
using AutoCADExtensions.Modules.Batiment;

namespace ArodTests
{
    /// <summary>
    /// Les hachures de mur : le dernier poste de la liste « encore faux ». Deux autorites
    /// divergentes, releve fait, et c'est le gabarit qui gagne.
    /// </summary>
    internal static class TestsHachureMur
    {
        internal static void Tout()
        {
            Motifs();
            Echelles();
            Calques();
            MotsCles();
            Libelles();
        }

        private static void Motifs()
        {
            Banc.Groupe("HachureMurRules — le defaut est SOLIDE, et il est releve");
            // Le gabarit porte une hachure SOLID sur chacun des trois calques AH*, et
            // l'essai l'a confirme : « motif solide par defaut ».
            Banc.Verifie("le defaut", HachureMurRules.ParDefaut(), RemplissageMur.Solide);
            Banc.Verifie("son motif est SOLID",
                HachureMurRules.Motif(HachureMurRules.ParDefaut()), "SOLID");
            Banc.Verifie("et il remplit vraiment",
                HachureMurRules.Remplit(HachureMurRules.ParDefaut()), true);

            Banc.Groupe("HachureMurRules — d'ou vient la frontiere de la hachure");
            Banc.Verifie("depuis les entites",
                HachureMurRules.DepuisLesEntitesEtPasDesPoints().Contains("DEPUIS LES CONTOURS"),
                true);
            Banc.Verifie("le defaut qu'elle corrige est nomme",
                HachureMurRules.DepuisLesEntitesEtPasDesPoints().Contains("frontiere CROISEE"),
                true);
            Banc.Verifie("et l'ordre d'affichage aussi",
                HachureMurRules.DepuisLesEntitesEtPasDesPoints().Contains("AU FOND"), true);
            int maxiH = 0;
            foreach (char c in HachureMurRules.DepuisLesEntitesEtPasDesPoints())
                if (c > maxiH) maxiH = c;
            Banc.Verifie("aucun caractere au-dela de U+00FF", maxiH <= 0xFF, true);

            Banc.Groupe("HachureMurRules — les motifs");

            // Le gabarit porte UNE hachure sur chacun des trois calques AH*, et les trois
            // sont SOLID (code 70 = 1). C'est la preuve la plus directe, et elle porte
            // precisement sur ces calques.
            Banc.Verifie("solide -> SOLID",
                HachureMurRules.Motif(RemplissageMur.Solide), "SOLID");

            // ANSI31 est le motif a 45 degres, et le gabarit l'emploie DEJA sur trois
            // autres calques : ce n'est pas un nom invente.
            Banc.Verifie("hachures -> ANSI31",
                HachureMurRules.Motif(RemplissageMur.Hachure45), "ANSI31");

            Banc.Verifie("aucun -> pas de motif",
                HachureMurRules.Motif(RemplissageMur.Aucun), null);

            Banc.Verifie("solide remplit", HachureMurRules.Remplit(RemplissageMur.Solide), true);
            Banc.Verifie("hachures remplissent",
                HachureMurRules.Remplit(RemplissageMur.Hachure45), true);
            Banc.Verifie("aucun ne remplit pas",
                HachureMurRules.Remplit(RemplissageMur.Aucun), false);

            // Le piege non evident : la definition d'ANSI31 est DEJA a 45 degres (code 53
            // = 45 pour une hachure dont la rotation, code 52, vaut 0, releve dans le
            // gabarit). Y remettre 45 donnerait des hachures a 90.
            Banc.Verifie("rotation NULLE : ANSI31 est deja a 45", HachureMurRules.Angle45, 0.0);
        }

        private static void Echelles()
        {
            Banc.Groupe("HachureMurRules — l'espacement, releve dans le gabarit");

            // L'espacement de base vient de la DEFINITION du motif portee par les hachures
            // du gabarit : 3,175 unites. C'est la table de motifs ISO (3,175 mm = 1/8 de
            // pouce), pas l'imperiale a 0,125.
            Banc.Verifie("espacement de base ISO", HachureMurRules.EspacementBase45, 3.175);

            // Les deux echelles que le gabarit emploie reellement, et leurs espacements
            // tels qu'ils y figurent — deux observations independantes qui concordent.
            Banc.Verifie("echelle 0,05 -> 0,15875 m (vu sur A600)",
                HachureMurRules.Espacement(0.05), 0.15875);
            Banc.Verifie("echelle 0,1 -> 0,3175 m (vu sur A002-CADASTRE)",
                HachureMurRules.Espacement(0.1), 0.3175);

            // L'echelle retenue est celle du gabarit, pas le 0,12 de l'app : ce dernier
            // est un nombre choisi pour un autre support (des LINE clippees en R12).
            Banc.Verifie("echelle retenue", HachureMurRules.Echelle45, 0.05);
            Banc.Verifie("echelle du remplissage hachure",
                HachureMurRules.Echelle(RemplissageMur.Hachure45), 0.05);
            // Un solide n'a pas d'echelle a regler : 1 est neutre.
            Banc.Verifie("echelle d'un solide", HachureMurRules.Echelle(RemplissageMur.Solide), 1.0);
            Banc.Verifie("echelle d'aucun", HachureMurRules.Echelle(RemplissageMur.Aucun), 1.0);

            // L'espacement retenu est plus large que celui de l'app (0,12), et c'est
            // assume : il vient du gabarit.
            Banc.Verifie("plus large que le 0,12 de l'app",
                HachureMurRules.Espacement(HachureMurRules.Echelle45) > 0.12, true);

            Banc.Verifie("echelle nulle -> pas d'espacement",
                double.IsNaN(HachureMurRules.Espacement(0)), true);
            Banc.Verifie("echelle negative -> pas d'espacement",
                double.IsNaN(HachureMurRules.Espacement(-1)), true);
            Banc.Verifie("echelle NaN -> pas d'espacement",
                double.IsNaN(HachureMurRules.Espacement(double.NaN)), true);
        }

        private static void Calques()
        {
            Banc.Groupe("Les trois calques de hachures");

            // Ils existaient depuis le debut et etaient exposes ; aucune commande ne les
            // employait. Ils font bien partie des 27.
            Banc.Verifie("AH1 dans les 27", CalquesArod.Existe(CalquesArod.HachMursRdc), true);
            Banc.Verifie("AH2 dans les 27", CalquesArod.Existe(CalquesArod.HachMursSs), true);
            Banc.Verifie("AH3 dans les 27",
                CalquesArod.Existe(CalquesArod.HachMursCloisons), true);

            // Le piege du gabarit : AH2 porte une ESPACE la ou ses voisins ont un tiret.
            // Le « corriger » creerait un 28e calque que rien ne connait.
            Banc.Verifie("AH2 a bien une espace apres AH2",
                CalquesArod.HachMursSs.StartsWith("AH2 "), true);
            Banc.Verifie("AH1 a bien un tiret",
                CalquesArod.HachMursRdc.StartsWith("AH1-"), true);
            Banc.Verifie("AH3 a bien un tiret",
                CalquesArod.HachMursCloisons.StartsWith("AH3-"), true);

            // Et ils sont distincts : un remplissage de cloison ne doit pas se geler avec
            // celui d'un mur de RDC.
            Banc.Verifie("les trois sont distincts",
                CalquesArod.HachMursRdc != CalquesArod.HachMursSs
                && CalquesArod.HachMursSs != CalquesArod.HachMursCloisons
                && CalquesArod.HachMursRdc != CalquesArod.HachMursCloisons, true);

            // Ce ne sont PAS les calques des murs : c'est toute leur raison d'etre.
            Banc.Verifie("AH1 n'est pas A210",
                CalquesArod.HachMursRdc != CalquesArod.MursRdc, true);
            Banc.Verifie("AH2 n'est pas A220",
                CalquesArod.HachMursSs != CalquesArod.MursSsol, true);
        }

        private static void MotsCles()
        {
            Banc.Groupe("HachureMurRules — les mots-cles");

            foreach (RemplissageMur r in (RemplissageMur[])Enum.GetValues(typeof(RemplissageMur)))
            {
                string mc = HachureMurRules.MotCle(r);
                Banc.Verifie($"« {mc} » sans espace", mc.IndexOf(' '), -1);
                bool ascii = true;
                foreach (char c in mc) if (c > 0x7F) ascii = false;
                Banc.Verifie($"« {mc} » sans accent", ascii, true);

                RemplissageMur relu;
                Banc.Verifie($"« {mc} » se relit",
                    HachureMurRules.DepuisMotCle(mc.ToLowerInvariant(), out relu) && relu == r,
                    true);
            }

            // Les trois mots-cles sont distincts, sinon l'invite serait ambigue.
            Banc.Verifie("les trois mots-cles distincts",
                HachureMurRules.MotCle(RemplissageMur.Solide)
                    != HachureMurRules.MotCle(RemplissageMur.Hachure45)
                && HachureMurRules.MotCle(RemplissageMur.Hachure45)
                    != HachureMurRules.MotCle(RemplissageMur.Aucun), true);

            RemplissageMur bidon;
            Banc.Verifie("mot-cle inconnu refuse",
                HachureMurRules.DepuisMotCle("croisillons", out bidon), false);
            Banc.Verifie("mot-cle vide refuse",
                HachureMurRules.DepuisMotCle("  ", out bidon), false);
            Banc.Verifie("null refuse", HachureMurRules.DepuisMotCle(null, out bidon), false);
        }

        private static void Libelles()
        {
            Banc.Groupe("HachureMurRules — les libelles");

            Banc.Verifie("solide dit d'ou il vient",
                HachureMurRules.Libelle(RemplissageMur.Solide).Contains("gabarit"), true);
            Banc.Verifie("aucun", HachureMurRules.Libelle(RemplissageMur.Aucun), "aucun");

            // Le libelle des hachures donne l'espacement REEL, pas une echelle sans
            // signification pour qui lit.
            string h = HachureMurRules.Libelle(RemplissageMur.Hachure45);
            Banc.Verifie("les hachures donnent l'espacement", h.Contains("0.159"), true);
            Banc.Verifie("en metres", h.Contains(" m"), true);
            // Point decimal, pas virgule : la culture invariante, comme partout ailleurs.
            Banc.Verifie("point decimal", h.Contains("0,159"), false);
            // Le degre tient sous le plafond U+00FF du gabarit.
            int pire = 0;
            foreach (char c in h) if (c > pire) pire = c;
            Banc.Verifie("aucun caractere au-dela de U+00FF", pire <= 0xFF, true);
        }
    }
}
