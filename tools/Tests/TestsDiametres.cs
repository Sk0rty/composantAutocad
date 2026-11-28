using System;
using AutoCADExtensions.Modules.Canalisations;

namespace ArodTests
{
    /// <summary>
    /// Les diametres par materiau. Je notais trois « a_verifier » qui demandaient des
    /// normes payantes : le releve a montre que la bibliotheque de pieces porte SEPT
    /// series sourcees, que le PP y est resolu, et que le cuivre et l'acier ne sont pas
    /// bloques par une norme mais par une ABSENCE au referentiel.
    /// </summary>
    internal static class TestsDiametres
    {
        internal static void Tout()
        {
            Series();
            Resolues();
            NonResolues();
            Situation();
            Proximite();
            Textes();
        }

        private static void Series()
        {
            Banc.Groupe("DiametresRules — les sept series sourcees");

            SerieDiametres[] toutes =
            {
                DiametresRules.FonteBatiment, DiametresRules.FonteDuctile,
                DiametresRules.PvcEnterre, DiametresRules.Gres, DiametresRules.Beton,
                DiametresRules.PpEnterre, DiametresRules.EvacuationBatiment,
                DiametresRules.FonteGabarit,
            };
            foreach (SerieDiametres s in toutes)
            {
                Banc.Verifie($"« {s.Norme} » a des DN", s.Dn.Count > 0, true);
                Banc.Verifie($"« {s.Norme} » a une source",
                    !string.IsNullOrWhiteSpace(s.Source), true);
                Banc.Verifie($"« {s.Norme} » dit son type de DN",
                    s.TypeDN == DiametresRules.DnInterieur
                    || s.TypeDN == DiametresRules.DnExterieur, true);

                // Toute serie est STRICTEMENT croissante : un catalogue ne se lit pas dans
                // le desordre, et un doublon serait une faute de transcription.
                bool croissante = true;
                for (int i = 1; i < s.Dn.Count; i++)
                    if (s.Dn[i] <= s.Dn[i - 1]) croissante = false;
                Banc.Verifie($"« {s.Norme} » strictement croissante", croissante, true);

                // Et tous les DN sont positifs et entiers en mm.
                bool sains = true;
                foreach (double d in s.Dn)
                    if (d <= 0 || Math.Abs(d - Math.Round(d)) > 1e-9) sains = false;
                Banc.Verifie($"« {s.Norme} » DN entiers positifs", sains, true);
            }

            // Le type de DN n'est pas decoratif : il dit si le nombre est l'INTERIEUR ou
            // l'EXTERIEUR, ce qui change le dimensionnement.
            Banc.Verifie("la fonte est en DN interieur",
                DiametresRules.FonteBatiment.TypeDN, DiametresRules.DnInterieur);
            Banc.Verifie("le PVC enterre est en DN/OD exterieur",
                DiametresRules.PvcEnterre.TypeDN, DiametresRules.DnExterieur);
            Banc.Verifie("le PP enterre est en DN/OD exterieur",
                DiametresRules.PpEnterre.TypeDN, DiametresRules.DnExterieur);

            // Les valeurs exactes, transcrites de la bibliotheque.
            Banc.Verifie("PVC enterre commence a 110", DiametresRules.PvcEnterre.Dn[0], 110.0);
            Banc.Verifie("PVC enterre finit a 630",
                DiametresRules.PvcEnterre.Dn[DiametresRules.PvcEnterre.Dn.Count - 1], 630.0);
            Banc.Verifie("beton commence a 300", DiametresRules.Beton.Dn[0], 300.0);
            Banc.Verifie("evacuation batiment commence a 32",
                DiametresRules.EvacuationBatiment.Dn[0], 32.0);

            // Le relevE du gabarit porte des valeurs que la NORME n'a pas : 135 et 180.
            // C'est exactement pourquoi il est garde a part.
            Banc.Verifie("le gabarit a 135",
                DiametresRules.DansLaSerie(DiametresRules.FonteGabarit, 135), true);
            Banc.Verifie("le gabarit a 180",
                DiametresRules.DansLaSerie(DiametresRules.FonteGabarit, 180), true);
            Banc.Verifie("NF EN 877 n'a PAS 135",
                DiametresRules.DansLaSerie(DiametresRules.FonteBatiment, 135), false);
            Banc.Verifie("NF EN 877 n'a PAS 180",
                DiametresRules.DansLaSerie(DiametresRules.FonteBatiment, 180), false);
            // Et le gabarit n'est pas une norme : il le dit dans son champ.
            Banc.Verifie("le gabarit se declare comme un releve",
                DiametresRules.FonteGabarit.Norme.Contains("relev"), true);
        }

        private static void Resolues()
        {
            Banc.Groupe("DiametresRules — le PP, qui etait « a_verifier »");

            SerieDiametres pp = DiametresRules.Serie("PP", true);
            Banc.Verifie("le PP enterre a une serie", pp != null, true);
            // C'est NF EN 1852-1 que la bibliotheque cite, pas NF EN 1451-1 que
            // l'extension citait sans source.
            Banc.Verifie("sous NF EN 1852-1", pp.Norme.Contains("1852-1"), true);
            Banc.Verifie("et PAS NF EN 1451-1", pp.Norme.Contains("1451-1"), false);
            Banc.Verifie("huit DN", pp.Dn.Count, 8);
            Banc.Verifie("de 110 a 500", pp.Dn[0], 110.0);
            Banc.Verifie("source citee", pp.Source.Contains("PP MASTER"), true);
            Banc.Verifie("pas de refus a expliquer",
                DiametresRules.Pourquoi("PP", true), null);

            // Les autres materiaux resolus par la bibliotheque.
            Banc.Verifie("fonte batiment", DiametresRules.Serie("F", false) != null, true);
            Banc.Verifie("fonte ductile", DiametresRules.Serie("FD", true) != null, true);
            Banc.Verifie("gres", DiametresRules.Serie("G", true) != null, true);
            Banc.Verifie("beton", DiametresRules.Serie("B", true) != null, true);
            Banc.Verifie("insensible a la casse", DiametresRules.Serie("pp", true) != null, true);
            Banc.Verifie("espaces tolerers", DiametresRules.Serie("  FD  ", true) != null, true);
        }

        private static void NonResolues()
        {
            Banc.Groupe("DiametresRules — ce qui n'est pas resolu, et POURQUOI");

            // Le cuivre : la bibliotheque le porte avec « norme : — ». Ce n'est donc pas
            // une norme payante qui manque, c'est le referentiel qui n'en cite aucune.
            Banc.Verifie("cuivre : pas de serie", DiametresRules.Serie("Cu", true), null);
            string cu = DiametresRules.Pourquoi("Cu", true);
            Banc.Verifie("cuivre : explique", cu != null, true);
            Banc.Verifie("cuivre : dit que la norme n'est pas citee",
                cu.Contains("norme") && cu.Contains("légende du gabarit"), true);

            // L'acier : absent des 17 codes de la bibliotheque.
            Banc.Verifie("acier : pas de serie", DiametresRules.Serie("A", true), null);
            string ac = DiametresRules.Pourquoi("A", true);
            Banc.Verifie("acier : dit qu'il est absent du referentiel",
                ac.Contains("ne figure PAS"), true);
            Banc.Verifie("acier : cite les 17 codes", ac.Contains("17"), true);

            // Le plomb : « ancien », sans serie en vigueur.
            Banc.Verifie("plomb : explique",
                DiametresRules.Pourquoi("Pb", true).Contains("ancien"), true);
            // Le zinc : descentes EP, aucune serie.
            Banc.Verifie("zinc : explique",
                DiametresRules.Pourquoi("Zn", false).Contains("EP"), true);

            // Les quatre messages disent tous que le diametre reste LIBRE : la commande
            // n'interdit rien, elle informe.
            foreach (string code in new[] { "Cu", "A", "Pb", "Zn" })
            {
                Banc.Verifie($"{code} : le diametre reste libre",
                    DiametresRules.Pourquoi(code, true).Contains("reste libre"), true);
            }

            // Un code inconnu a aussi son message, et il ne plante pas.
            Banc.Verifie("code inconnu explique",
                DiametresRules.Pourquoi("XYZ", true) != null, true);
            Banc.Verifie("code null explique",
                DiametresRules.Pourquoi(null, true) != null, true);

            // Et quand il y a une serie, il n'y a RIEN a expliquer.
            Banc.Verifie("serie presente : pas de message",
                DiametresRules.Pourquoi("F", false), null);
        }

        private static void Situation()
        {
            Banc.Groupe("DiametresRules — la situation change la serie");

            // La bibliotheque distingue le tube de BATIMENT du tube ENTERRE par un code
            // different (PVC contre PVC-A), avec deux normes et deux series. Le meme
            // materiau n'a donc pas les memes diametres selon ou il est pose.
            SerieDiametres ent = DiametresRules.Serie("PVC", true);
            SerieDiametres elev = DiametresRules.Serie("PVC", false);
            Banc.Verifie("PVC enterre : NF EN 1401-1", ent.Norme.Contains("1401-1"), true);
            Banc.Verifie("PVC elevation : serie d'evacuation",
                elev.Norme.Contains("vacuation"), true);
            Banc.Verifie("les deux series diffErent", ent.Dn.Count == elev.Dn.Count, false);
            // Le 32 de l'evacuation n'existe pas en enterre, et le 630 de l'enterre pas en
            // evacuation : ce ne sont pas les memes produits.
            Banc.Verifie("32 en elevation seulement",
                DiametresRules.DansLaSerie(elev, 32) && !DiametresRules.DansLaSerie(ent, 32),
                true);
            Banc.Verifie("630 en enterre seulement",
                DiametresRules.DansLaSerie(ent, 630) && !DiametresRules.DansLaSerie(elev, 630),
                true);

            // Le PP n'a de serie QU'EN enterre : c'est la ou la bibliotheque le dit
            // « materiau impose AROD ».
            Banc.Verifie("PP enterre : une serie", DiametresRules.Serie("PP", true) != null, true);
            Banc.Verifie("PP elevation : aucune", DiametresRules.Serie("PP", false), null);
            Banc.Verifie("PP elevation : explique que c'est l'enterre qui est source",
                DiametresRules.Pourquoi("PP", false).Contains("ENTERR"), true);

            // La fonte, elle, ne depend pas de la situation.
            Banc.Verifie("fonte : meme serie des deux cotes",
                DiametresRules.Serie("F", true), DiametresRules.Serie("F", false));
        }

        private static void Proximite()
        {
            Banc.Groupe("DiametresRules.PlusProche et DansLaSerie");

            SerieDiametres s = DiametresRules.PvcEnterre;   // 110 125 160 200 250 315 400 500 630

            Banc.Verifie("160 est dans la serie", DiametresRules.DansLaSerie(s, 160), true);
            Banc.Verifie("150 n'y est pas", DiametresRules.DansLaSerie(s, 150), false);

            Banc.Verifie("150 -> 160", DiametresRules.PlusProche(s, 150), 160.0);
            Banc.Verifie("140 -> 125", DiametresRules.PlusProche(s, 140), 125.0);
            Banc.Verifie("en dessous de tout -> le plus petit",
                DiametresRules.PlusProche(s, 10), 110.0);
            Banc.Verifie("au-dessus de tout -> le plus grand",
                DiametresRules.PlusProche(s, 9999), 630.0);
            // Pile au milieu : le PREMIER rencontre gagne, l'ordre de la serie tranche.
            Banc.Verifie("pile entre 110 et 125", DiametresRules.PlusProche(s, 117.5), 110.0);
            // Une valeur de la serie est son propre plus proche.
            foreach (double d in s.Dn)
                Banc.Verifie($"{d} est son propre plus proche",
                    DiametresRules.PlusProche(s, d), d);

            Banc.Verifie("serie null -> NaN",
                double.IsNaN(DiametresRules.PlusProche(null, 100)), true);
            Banc.Verifie("valeur NaN -> NaN",
                double.IsNaN(DiametresRules.PlusProche(s, double.NaN)), true);
            Banc.Verifie("DansLaSerie(null) -> faux", DiametresRules.DansLaSerie(null, 100), false);
        }

        private static void Textes()
        {
            Banc.Groupe("DiametresRules.Texte");

            Banc.Verifie("grEs en clair", DiametresRules.Texte(DiametresRules.Gres),
                "100 · 125 · 150 · 200 · 250 · 300");
            Banc.Verifie("serie null -> null", DiametresRules.Texte(null), null);

            // Point decimal et aucun separateur de milliers : le beton monte a 1200.
            string beton = DiametresRules.Texte(DiametresRules.Beton);
            Banc.Verifie("1200 sans separateur", beton.Contains("1200"), true);
            Banc.Verifie("pas d'espace fine", beton.Contains("1 200"), false);

            // Tout tient sous le plafond U+00FF du gabarit : ces textes peuvent finir dans
            // un message, et le · y est (0xB7).
            int pire = 0;
            foreach (char c in beton) if (c > pire) pire = c;
            Banc.Verifie("aucun caractere au-dela de U+00FF", pire <= 0xFF, true);
        }
    }
}
