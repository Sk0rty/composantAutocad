using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Batiment;

namespace ArodTests
{
    /// <summary>
    /// Etages d'un batiment — l'equivalent des Levels de Revit, dont
    /// `arod-etages-store.js` se dit lui-meme inspire.
    /// </summary>
    internal static class TestsEtage
    {
        internal static void Tout()
        {
            Niveaux();
            SousSol();
            Altitudes();
            Tri();
            Libelles();
            Noms();
            PlusProche();
            Reference();
            LibellesCoupe();
        }

        private static Etage E(string nom, double alt = double.NaN)
        {
            return new Etage { Nom = nom, AltitudeNGF = alt };
        }

        private static void Niveaux()
        {
            Banc.Groupe("EtageRules.NiveauDepuisNom — ce que l'app reconnait");

            bool ok;
            Banc.Verifie("RDC -> 0", EtageRules.NiveauDepuisNom("RDC", out ok), 0);
            Banc.Verifie("  reconnu", ok, true);
            Banc.Verifie("rdc : casse ignoree", EtageRules.NiveauDepuisNom("rdc", out ok), 0);
            Banc.Verifie("  reconnu", ok, true);

            Banc.Verifie("R+1 -> 1", EtageRules.NiveauDepuisNom("R+1", out ok), 1);
            Banc.Verifie("R+2 -> 2", EtageRules.NiveauDepuisNom("R+2", out ok), 2);
            Banc.Verifie("R+10 -> 10", EtageRules.NiveauDepuisNom("R+10", out ok), 10);
            Banc.Verifie("R-1 -> -1", EtageRules.NiveauDepuisNom("R-1", out ok), -1);
            Banc.Verifie("R-2 -> -2", EtageRules.NiveauDepuisNom("R-2", out ok), -2);

            // Le vrai signe moins U+2212, comme l'app : un nom peut venir d'un
            // copier-coller.
            Banc.Verifie("R−1 (signe moins) -> -1",
                EtageRules.NiveauDepuisNom("R−1", out ok), -1);
            Banc.Verifie("  reconnu", ok, true);

            // Un nom libre n'est PAS reconnu : mieux vaut une altitude absente qu'une
            // altitude inventee, puisqu'un fil d'eau s'y rapporte.
            EtageRules.NiveauDepuisNom("Combles", out ok);
            Banc.Verifie("Combles : non reconnu", ok, false);
            EtageRules.NiveauDepuisNom("", out ok);
            Banc.Verifie("vide : non reconnu", ok, false);
            EtageRules.NiveauDepuisNom(null, out ok);
            Banc.Verifie("null : non reconnu", ok, false);
            EtageRules.NiveauDepuisNom("R+", out ok);
            Banc.Verifie("R+ sans chiffre : non reconnu", ok, false);
            EtageRules.NiveauDepuisNom("etage 1", out ok);
            Banc.Verifie("« etage 1 » : non reconnu", ok, false);
        }

        private static void SousSol()
        {
            Banc.Groupe("EtageRules.NiveauDepuisNom — le sous-sol, AJOUT a l'app");

            // L'app ne reconnait que R-n. Or la charte AROD nomme elle-meme un calque
            // « A220-MURS SSOL » : le sous-sol est un niveau de son vocabulaire, et le
            // nommer ainsi est le reflexe.
            bool ok;
            Banc.Verifie("SS -> -1", EtageRules.NiveauDepuisNom("SS", out ok), -1);
            Banc.Verifie("  reconnu", ok, true);
            Banc.Verifie("SSOL -> -1", EtageRules.NiveauDepuisNom("SSOL", out ok), -1);
            Banc.Verifie("sous-sol -> -1", EtageRules.NiveauDepuisNom("sous-sol", out ok), -1);
            Banc.Verifie("soussol -> -1", EtageRules.NiveauDepuisNom("soussol", out ok), -1);
            Banc.Verifie("SS-2 -> -2", EtageRules.NiveauDepuisNom("SS-2", out ok), -2);
            Banc.Verifie("SSOL 2 -> -2", EtageRules.NiveauDepuisNom("SSOL 2", out ok), -2);
        }

        private static void Altitudes()
        {
            Banc.Groupe("EtageRules.AltitudeDepuisNom");

            Banc.Verifie("hauteur d'etage par defaut", EtageRules.HauteurEtageDefaut, 3.0);

            Banc.Verifie("RDC -> 0", EtageRules.AltitudeDepuisNom("RDC", 3), 0.0);
            Banc.Verifie("R+1 a 3 m -> 3", EtageRules.AltitudeDepuisNom("R+1", 3), 3.0);
            Banc.Verifie("R+2 a 2,7 m -> 5,4", EtageRules.AltitudeDepuisNom("R+2", 2.7), 5.4);
            Banc.Verifie("SS a 3 m -> -3", EtageRules.AltitudeDepuisNom("SS", 3), -3.0);
            Banc.Verifie("R-2 a 2,5 m -> -5", EtageRules.AltitudeDepuisNom("R-2", 2.5), -5.0);

            // Nom non reconnu : NaN, et pas zero. Zero serait une altitude affirmee.
            Banc.Verifie("Combles -> NaN",
                double.IsNaN(EtageRules.AltitudeDepuisNom("Combles", 3)), true);

            // Hauteur absurde : le defaut s'applique.
            Banc.Verifie("hauteur nulle -> defaut", EtageRules.AltitudeDepuisNom("R+1", 0), 3.0);
            Banc.Verifie("hauteur negative -> defaut", EtageRules.AltitudeDepuisNom("R+1", -2), 3.0);
        }

        private static void Tri()
        {
            Banc.Groupe("EtageRules.Trier — altitude croissante, sans-altitude a la fin");

            List<Etage> e = new List<Etage>
            {
                E("R+1", 3), E("SS", -3), E("Combles"), E("RDC", 0), E("Reserve"), E("R+2", 6)
            };
            List<Etage> t = EtageRules.Trier(e);

            Banc.Verifie("six etages", t.Count, 6);
            Banc.Verifie("1er : le sous-sol", t[0].Nom, "SS");
            Banc.Verifie("2e : le RDC", t[1].Nom, "RDC");
            Banc.Verifie("3e : R+1", t[2].Nom, "R+1");
            Banc.Verifie("4e : R+2", t[3].Nom, "R+2");
            // Les sans-altitude restent a la fin, DANS LEUR ORDRE D'ORIGINE.
            Banc.Verifie("5e : Combles (1er sans altitude)", t[4].Nom, "Combles");
            Banc.Verifie("6e : Reserve", t[5].Nom, "Reserve");

            // Le tri est STABLE : deux etages de meme altitude gardent leur ordre.
            List<Etage> ex = new List<Etage> { E("A", 2), E("B", 2), E("C", 1) };
            List<Etage> tx = EtageRules.Trier(ex);
            Banc.Verifie("stable : C d'abord", tx[0].Nom, "C");
            Banc.Verifie("stable : puis A", tx[1].Nom, "A");
            Banc.Verifie("stable : puis B", tx[2].Nom, "B");

            Banc.Verifie("liste vide", EtageRules.Trier(new List<Etage>()).Count, 0);
            Banc.Verifie("null -> vide", EtageRules.Trier(null).Count, 0);
            Banc.Verifie("entree null ignoree",
                EtageRules.Trier(new List<Etage> { null, E("RDC", 0) }).Count, 1);
        }

        private static void Libelles()
        {
            Banc.Groupe("EtageRules.Libelle");

            // Le signe est explicite : une altitude NGF sans signe se lit mal.
            Banc.Verifie("RDC au niveau zero", EtageRules.Libelle(E("RDC", 0)), "RDC (+0.00 m)");
            Banc.Verifie("R+1", EtageRules.Libelle(E("R+1", 3)), "R+1 (+3.00 m)");
            Banc.Verifie("sous-sol", EtageRules.Libelle(E("SS", -3)), "SS (-3.00 m)");
            Banc.Verifie("altitude NGF reelle",
                EtageRules.Libelle(E("RDC", 35.5)), "RDC (+35.50 m)");
            Banc.Verifie("altitude inconnue : DITE",
                EtageRules.Libelle(E("Combles")), "Combles (altitude inconnue)");
            Banc.Verifie("sans nom", EtageRules.Libelle(E("", 0)), "(sans nom) (+0.00 m)");
            Banc.Verifie("null -> null", EtageRules.Libelle(null), null);

            // Aucun caractere hors du repertoire du gabarit.
            string l = EtageRules.Libelle(E("SS", -3));
            int hors = 0;
            foreach (char c in l) if (c > 0xFF) hors++;
            Banc.Verifie("aucun caractere au-dessus de U+00FF", hors, 0);
        }

        private static void Noms()
        {
            Banc.Groupe("EtageRules.NomValide");

            Banc.Verifie("RDC", EtageRules.NomValide("RDC"), true);
            Banc.Verifie("R+1", EtageRules.NomValide("R+1"), true);
            Banc.Verifie("Combles amenagees", EtageRules.NomValide("Combles amenagees"), true);

            Banc.Verifie("vide refuse", EtageRules.NomValide(""), false);
            Banc.Verifie("espaces seuls refuses", EtageRules.NomValide("   "), false);
            Banc.Verifie("null refuse", EtageRules.NomValide(null), false);

            // Les caracteres interdits dans un nom de table AutoCAD.
            foreach (string mauvais in new[] { "R/1", "R\\1", "R:1", "R*", "R?", "R|1", "R,1", "R=1", "R<1", "R>1", "R\"1", "R;1", "R`1" })
            {
                Banc.Verifie($"« {mauvais} » refuse", EtageRules.NomValide(mauvais), false);
            }
            Banc.Verifie("nom trop long refuse", EtageRules.NomValide(new string('A', 65)), false);
            Banc.Verifie("64 caracteres accepte", EtageRules.NomValide(new string('A', 64)), true);
        }

        private static void PlusProche()
        {
            Banc.Groupe("EtageRules.LePlusProche");

            List<Etage> e = new List<Etage> { E("SS", -3), E("RDC", 0), E("R+1", 3), E("X") };

            Banc.Verifie("0,2 -> RDC", EtageRules.LePlusProche(e, 0.2).Nom, "RDC");
            Banc.Verifie("2,9 -> R+1", EtageRules.LePlusProche(e, 2.9).Nom, "R+1");
            Banc.Verifie("-10 -> SS", EtageRules.LePlusProche(e, -10).Nom, "SS");
            // A egale distance, le premier rencontre gagne — l'ordre de la liste tranche.
            Banc.Verifie("1,5 : a egale distance, le 1er", EtageRules.LePlusProche(e, 1.5).Nom, "RDC");

            Banc.Verifie("altitude inconnue -> null",
                EtageRules.LePlusProche(e, double.NaN), null);
            Banc.Verifie("liste sans altitude -> null",
                EtageRules.LePlusProche(new List<Etage> { E("X") }, 0), null);
            Banc.Verifie("liste null -> null", EtageRules.LePlusProche(null, 0), null);
        }

        private static void Reference()
        {
            Banc.Groupe("EtageRules.Reference");

            // Le RDC gagne, meme s'il n'est pas le plus bas ni le premier.
            List<Etage> a = new List<Etage> { E("SS", -3), E("R+1", 3), E("RDC", 12) };
            Banc.Verifie("RDC cote gagne", EtageRules.Reference(a).Nom, "RDC");

            // RDC non cote : on prend le plus bas cote.
            List<Etage> b = new List<Etage> { E("RDC"), E("R+2", 6), E("R+1", 3) };
            Banc.Verifie("RDC non cote -> le plus bas cote", EtageRules.Reference(b).Nom, "R+1");

            // Un sous-sol cote est plus bas que le R+1 : c'est lui.
            List<Etage> c = new List<Etage> { E("R+1", 3), E("SS", -3) };
            Banc.Verifie("le plus bas cote", EtageRules.Reference(c).Nom, "SS");

            // « Rez » n'est pas « RDC » : nom non reconnu, donc pas de passe-droit.
            List<Etage> d = new List<Etage> { E("Rez", 10), E("Haut", 20) };
            Banc.Verifie("nom non reconnu : le plus bas", EtageRules.Reference(d).Nom, "Rez");

            Banc.Verifie("aucun cote -> null",
                EtageRules.Reference(new List<Etage> { E("X"), E("Y") }), null);
            Banc.Verifie("liste vide -> null", EtageRules.Reference(new List<Etage>()), null);
            Banc.Verifie("null -> null", EtageRules.Reference(null), null);
        }

        private static void LibellesCoupe()
        {
            Banc.Groupe("EtageRules.LibelleCoupe");

            Banc.Verifie("au-dessus", EtageRules.LibelleCoupe(E("R+1", 145.5), 142.5),
                "R+1 (+3.00 m)");
            Banc.Verifie("en dessous", EtageRules.LibelleCoupe(E("SS", 139.5), 142.5),
                "SS (-3.00 m)");
            Banc.Verifie("la reference elle-meme",
                EtageRules.LibelleCoupe(E("RDC", 142.5), 142.5), "RDC (+0.00 m)");

            // Le trait est un tiret ASCII : le gabarit AROD ne porte aucun caractere
            // au-dela de U+00FF, le signe moins typographique y serait illisible.
            Banc.Verifie("tiret ASCII",
                EtageRules.LibelleCoupe(E("SS", -1), 2).IndexOf('\u2212'), -1);

            // Pas d'altitude, pas de ligne : un niveau non cote se signale, il ne se
            // dessine pas a une altitude inventee.
            Banc.Verifie("etage non cote -> null", EtageRules.LibelleCoupe(E("X"), 0), null);
            Banc.Verifie("reference inconnue -> null",
                EtageRules.LibelleCoupe(E("RDC", 0), double.NaN), null);
            Banc.Verifie("etage null -> null", EtageRules.LibelleCoupe(null, 0), null);

            Banc.Verifie("nom vide tolere", EtageRules.LibelleCoupe(E("  ", 1), 0), "? (+1.00 m)");
        }
    }
}
