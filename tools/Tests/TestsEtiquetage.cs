using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Canalisations;

namespace ArodTests
{
    /// <summary>
    /// L'etiquetage automatique des diametres sur le plan (`COTATION Diametres`). Le lien
    /// etiquette ↔ canalisation existe deja : chaque etiquette porte le HANDLE de sa
    /// polyligne, pose la pour que CANALMODIF retrouve la bonne.
    /// </summary>
    internal static class TestsEtiquetage
    {
        internal static void Tout()
        {
            Selection();
            Comptes();
            Bilans();
            Explications();
        }

        private static HashSet<string> Set(params string[] h)
        {
            return new HashSet<string>(h, StringComparer.Ordinal);
        }

        private static void Selection()
        {
            Banc.Groupe("EtiquetageRules.AEtiqueter");

            List<string> canaux = new List<string> { "1A", "1B", "1C" };

            // Le cas normal : seules les manquantes.
            List<string> manquantes = EtiquetageRules.AEtiqueter(canaux, Set("1B"), false);
            Banc.Verifie("deux manquantes", manquantes.Count, 2);
            Banc.Verifie("la 1re", manquantes[0], "1A");
            Banc.Verifie("la 2e", manquantes[1], "1C");
            Banc.Verifie("l'etiquetee est ecartee", manquantes.Contains("1B"), false);

            // « Toutes » les reprend, etiquetees comprises.
            Banc.Verifie("tout refaire : les trois",
                EtiquetageRules.AEtiqueter(canaux, Set("1B"), true).Count, 3);

            // Un plan deja en ordre ne donne rien a faire.
            Banc.Verifie("tout deja etiquete : rien a faire",
                EtiquetageRules.AEtiqueter(canaux, Set("1A", "1B", "1C"), false).Count, 0);

            // L'ORDRE DE LECTURE est conserve : le parcours de l'espace objet est
            // deterministe, le resultat doit l'etre aussi.
            List<string> ordre = EtiquetageRules.AEtiqueter(
                new List<string> { "9Z", "2B", "5C" }, Set(), false);
            Banc.Verifie("ordre conserve 1", ordre[0], "9Z");
            Banc.Verifie("ordre conserve 2", ordre[1], "2B");
            Banc.Verifie("ordre conserve 3", ordre[2], "5C");

            // Un DOUBLON ne doit pas recevoir deux etiquettes.
            Banc.Verifie("doublon ecarte",
                EtiquetageRules.AEtiqueter(new List<string> { "1A", "1A", "1B" }, Set(), false)
                    .Count, 2);

            // Les handles sont compares exactement : AutoCAD les ecrit en hexadecimal
            // MAJUSCULE, et « 1a » n'est pas « 1A ».
            Banc.Verifie("comparaison sensible a la casse",
                EtiquetageRules.AEtiqueter(new List<string> { "1A" }, Set("1a"), false).Count, 1);

            // Les espaces autour d'un handle sont ignores, mais pas la valeur.
            Banc.Verifie("espaces tolerers",
                EtiquetageRules.AEtiqueter(new List<string> { "  1A  " }, Set("1A"), false)
                    .Count, 0);

            // Degenerescences.
            Banc.Verifie("vides ignores",
                EtiquetageRules.AEtiqueter(new List<string> { "", "  ", "1A" }, Set(), false)
                    .Count, 1);
            Banc.Verifie("liste null -> vide",
                EtiquetageRules.AEtiqueter(null, Set(), false).Count, 0);
            Banc.Verifie("set null -> tout a faire",
                EtiquetageRules.AEtiqueter(canaux, null, false).Count, 3);
        }

        private static void Comptes()
        {
            Banc.Groupe("EtiquetageRules.DejaEtiquetees");

            List<string> canaux = new List<string> { "1A", "1B", "1C" };
            Banc.Verifie("une sur trois",
                EtiquetageRules.DejaEtiquetees(canaux, Set("1B")), 1);
            Banc.Verifie("les trois",
                EtiquetageRules.DejaEtiquetees(canaux, Set("1A", "1B", "1C")), 3);
            Banc.Verifie("aucune", EtiquetageRules.DejaEtiquetees(canaux, Set()), 0);

            // Une etiquette qui designe une canalisation ABSENTE du plan ne compte pas :
            // elle est orpheline, pas en trop.
            Banc.Verifie("etiquette orpheline ignoree",
                EtiquetageRules.DejaEtiquetees(canaux, Set("1B", "FFFF")), 1);

            // Le compte et la liste a etiqueter parlent du MEME ensemble : sur un plan
            // sans doublon, les deux s'additionnent au nombre de canalisations.
            foreach (string[] deja in new[] { new string[0], new[] { "1A" },
                                              new[] { "1A", "1C" },
                                              new[] { "1A", "1B", "1C" } })
            {
                int aFaire = EtiquetageRules.AEtiqueter(canaux, Set(deja), false).Count;
                int faites = EtiquetageRules.DejaEtiquetees(canaux, Set(deja));
                Banc.Verifie($"{deja.Length} deja : la somme fait le total",
                    aFaire + faites, canaux.Count);
            }

            // Avec un doublon, le compte le dedoublonne lui aussi.
            Banc.Verifie("doublon dedoublonne au compte",
                EtiquetageRules.DejaEtiquetees(new List<string> { "1A", "1A" }, Set("1A")), 1);

            Banc.Verifie("null -> 0", EtiquetageRules.DejaEtiquetees(null, Set("1A")), 0);
            Banc.Verifie("set null -> 0",
                EtiquetageRules.DejaEtiquetees(canaux, null), 0);
        }

        private static void Bilans()
        {
            Banc.Groupe("EtiquetageRules.Bilan");

            // Un plan deja en ordre ne doit pas produire une liste de zeros.
            Banc.Verifie("rien fait, rien trouve",
                EtiquetageRules.Bilan(new BilanEtiquetage()),
                "Rien à étiqueter : aucune canalisation trouvée.");

            Banc.Verifie("une posee",
                EtiquetageRules.Bilan(new BilanEtiquetage { Posees = 1 }),
                "1 étiquette posée");
            // Le pluriel, parce qu'un bilan se lit.
            Banc.Verifie("trois posees",
                EtiquetageRules.Bilan(new BilanEtiquetage { Posees = 3 }),
                "3 étiquettes posées");

            Banc.Verifie("posees et deja",
                EtiquetageRules.Bilan(new BilanEtiquetage { Posees = 2, DejaEtiquetees = 5 }),
                "2 étiquettes posées · 5 déjà étiquetées");

            Banc.Verifie("tout refait",
                EtiquetageRules.Bilan(new BilanEtiquetage { Posees = 4, Retirees = 4 }),
                "4 étiquettes posées · 4 anciennes retirées");

            // Ce qui est a zero n'est PAS mentionne.
            string b = EtiquetageRules.Bilan(new BilanEtiquetage { Posees = 1, SansDonnees = 0 });
            Banc.Verifie("les zeros ne sont pas dits", b.Contains("0 "), false);

            Banc.Verifie("un seul singulier",
                EtiquetageRules.Bilan(new BilanEtiquetage { TropCourtes = 1 }),
                "1 tracé trop court");

            Banc.Verifie("null -> null", EtiquetageRules.Bilan(null), null);

            // Rien au-dela du plafond U+00FF : ce bilan peut finir ailleurs qu'a l'ecran.
            int pire = 0;
            foreach (char c in EtiquetageRules.Bilan(new BilanEtiquetage
                { Posees = 2, Retirees = 1, DejaEtiquetees = 3, TropCourtes = 1, SansDonnees = 4 }))
                if (c > pire) pire = c;
            Banc.Verifie("aucun caractere au-dela de U+00FF", pire <= 0xFF, true);
        }

        private static void Explications()
        {
            Banc.Groupe("EtiquetageRules.Explication");

            // Rien a expliquer quand toutes les polylignes portaient des donnees.
            Banc.Verifie("aucune sans donnees : rien a dire",
                EtiquetageRules.Explication(new BilanEtiquetage { Posees = 3 }), null);

            // Des polylignes sans donnees, mais des canalisations aussi : c'est normal, un
            // plan contient autre chose que des canalisations.
            string melange = EtiquetageRules.Explication(
                new BilanEtiquetage { Posees = 2, SansDonnees = 40 });
            Banc.Verifie("melange : rassure", melange != null, true);
            Banc.Verifie("melange : dit que c'est normal",
                melange.Contains("ne sont pas des canalisations"), true);

            // QUE des polylignes sans donnees : le plan n'a pas ete trace par l'extension,
            // et le dire evite de chercher longtemps pourquoi rien ne s'etiquette.
            string aucune = EtiquetageRules.Explication(
                new BilanEtiquetage { SansDonnees = 120 });
            Banc.Verifie("aucune canalisation : l'explique",
                aucune.Contains("n'a pas été tracé par CANALISATION"), true);
            Banc.Verifie("et dit qu'un Ø ne se devine pas",
                aucune.Contains("ne peut pas être deviné"), true);

            // Une seule canalisation deja etiquetee suffit a changer le diagnostic.
            Banc.Verifie("une deja etiquetee : ce n'est plus le meme cas",
                EtiquetageRules.Explication(
                    new BilanEtiquetage { DejaEtiquetees = 1, SansDonnees = 120 })
                        .Contains("n'a pas été tracé"), false);

            Banc.Verifie("null -> null", EtiquetageRules.Explication(null), null);
        }
    }
}
