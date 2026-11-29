using System;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// La refection de surface (`COTATION REFection`).
    ///
    /// La surface est celle de la tranchee : ROUNDUP(N5,0), N5 = somme des L x l
    /// (comprehension_devis_travaux.md). Pas de surlargeur -- le referentiel n'en donne
    /// aucune.
    ///
    /// Les deux temoins de ce fichier : la MEME surface passe deux ou trois fois au devis,
    /// chainee par formule ; et les deux prix du pave, dans deux blocs differents de
    /// prix_base.md, s'ADDITIONNENT au lieu de se concurrencer -- fourniture 100 plus pose
    /// sous-traitee 55 = 155 EUR/m2 pose.
    /// </summary>
    internal static class TestsRefection
    {
        internal static void Tout()
        {
            LaSurface();
            LArrondiAuDessus();
            LeBeton();
            LesPrix();
            LaChaineDuDevis();
            LesMotsCles();
            Verdicts();
            Lignes();
            LesTotaux();
            CeQuiEstDit();
            Bilans();
        }

        private static void LaSurface()
        {
            Banc.Groupe("Refection : la surface");

            Banc.Verifie("0,70 m de large sur 100 m -> 70 m2",
                         Math.Round(RefectionRules.SurfaceM2(0.70, 100.0), 6), 70.0);
            Banc.Verifie("longueur nulle -> surface nulle",
                         RefectionRules.SurfaceM2(0.70, 0.0), 0.0);
            Banc.Verifie("largeur inconnue -> NaN",
                         double.IsNaN(RefectionRules.SurfaceM2(double.NaN, 100.0)), true);
            Banc.Verifie("largeur nulle -> NaN",
                         double.IsNaN(RefectionRules.SurfaceM2(0.0, 100.0)), true);
            Banc.Verifie("longueur inconnue -> NaN",
                         double.IsNaN(RefectionRules.SurfaceM2(0.70, double.NaN)), true);
            Banc.Verifie("longueur negative -> NaN",
                         double.IsNaN(RefectionRules.SurfaceM2(0.70, -10.0)), true);

            // La surface de refection est bien la surface de tranchee : le meme produit
            // largeur x longueur que celui dont le deblai tire son volume.
            double largeur = 0.70, longueur = 100.0, prof = 1.60;
            Banc.Verifie("surface x profondeur = volume terrasse",
                         Math.Round(RefectionRules.SurfaceM2(largeur, longueur) * prof, 6),
                         Math.Round(DeblaiRules.TerrasseM3(largeur, prof, longueur), 6));
        }

        private static void LArrondiAuDessus()
        {
            Banc.Groupe("Refection : l'arrondi AU-DESSUS");

            // ROUNDUP, et non ROUND : le classeur emploie l'un ici et l'autre pour le
            // terrassement, et les deux sont respectes tels quels.
            Banc.Verifie("70,01 m2 -> 71 m2 au devis",
                         RefectionRules.SurfaceDevisM2(70.01), 71.0);
            Banc.Verifie("70,99 m2 -> 71 m2 au devis",
                         RefectionRules.SurfaceDevisM2(70.99), 71.0);
            Banc.Verifie("0,10 m2 -> 1 m2 au devis",
                         RefectionRules.SurfaceDevisM2(0.10), 1.0);

            // Le piege : un entier EXACT ne doit pas gagner un metre carre.
            for (int n = 0; n <= 30; n++)
            {
                Banc.Verifie("entier exact " + n + " m2 -> " + n + " m2",
                             RefectionRules.SurfaceDevisM2(n), (double)n);
            }

            // Et l'arrondi du terrassement, lui, est AU PLUS PROCHE : les deux regles du
            // classeur ne se confondent pas.
            Banc.Verifie("la surface arrondit au-dessus",
                         RefectionRules.SurfaceDevisM2(70.01), 71.0);
            Banc.Verifie("le terrassement, lui, arrondit au plus proche",
                         DeblaiRules.QuantiteDevisM3(63.64), 70.0);

            Banc.Verifie("surface inconnue -> NaN",
                         double.IsNaN(RefectionRules.SurfaceDevisM2(double.NaN)), true);
            Banc.Verifie("surface negative -> NaN",
                         double.IsNaN(RefectionRules.SurfaceDevisM2(-1.0)), true);
        }

        private static void LeBeton()
        {
            Banc.Groupe("Refection : le volume de beton");

            Banc.Verifie("71 m2 sur 0,15 m -> 10,65 m3",
                         Math.Round(RefectionRules.VolumeBetonM3(71.0, 0.15), 6), 10.65);

            // L'epaisseur est une SAISIE : sans elle, pas de volume, et aucun defaut
            // n'est invente.
            Banc.Verifie("epaisseur non renseignee -> NaN",
                         double.IsNaN(RefectionRules.VolumeBetonM3(71.0, 0.0)), true);
            Banc.Verifie("epaisseur inconnue -> NaN",
                         double.IsNaN(RefectionRules.VolumeBetonM3(71.0, double.NaN)),
                         true);
            Banc.Verifie("epaisseur negative -> NaN",
                         double.IsNaN(RefectionRules.VolumeBetonM3(71.0, -0.15)), true);
            Banc.Verifie("surface nulle -> NaN",
                         double.IsNaN(RefectionRules.VolumeBetonM3(0.0, 0.15)), true);
            Banc.Verifie("surface inconnue -> NaN",
                         double.IsNaN(RefectionRules.VolumeBetonM3(double.NaN, 0.15)),
                         true);
        }

        private static void LesPrix()
        {
            Banc.Groupe("Refection : les prix (temoin d'addition)");

            Banc.Verifie("fourniture du pave : 100 EUR/m2",
                         RefectionRules.PaveFournitureEuroM2, 100.0);
            Banc.Verifie("pose du pavage : 55 EUR/m2",
                         RefectionRules.PavagePoseEuroM2, 55.0);

            // TEMOIN : les deux prix du pave ne se concurrencent pas, ils s'ADDITIONNENT.
            // Un grep naif en aurait pris un au hasard et se serait trompe de 45 ou de 100.
            Banc.Verifie("le pave pose vaut la somme des deux blocs",
                         RefectionRules.PrixEuroM2(Finition.Paves),
                         RefectionRules.PaveFournitureEuroM2
                         + RefectionRules.PavagePoseEuroM2);
            Banc.Verifie("soit 155 EUR/m2",
                         RefectionRules.PrixEuroM2(Finition.Paves), 155.0);
            Banc.Verifie("prendre la fourniture seule se tromperait de 55",
                         RefectionRules.PrixEuroM2(Finition.Paves)
                         - RefectionRules.PaveFournitureEuroM2, 55.0);
            Banc.Verifie("prendre la pose seule se tromperait de 100",
                         RefectionRules.PrixEuroM2(Finition.Paves)
                         - RefectionRules.PavagePoseEuroM2, 100.0);

            // L'enrobe, lui, n'a PAS de ligne de fourniture distincte : pas d'addition.
            Banc.Verifie("l'enrobe vaut 31 EUR/m2, sans addition",
                         RefectionRules.PrixEuroM2(Finition.Enrobe), 31.0);
            Banc.Verifie("et c'est bien la constante du bloc sous-traitants",
                         RefectionRules.PrixEuroM2(Finition.Enrobe),
                         RefectionRules.EnrobeEuroM2);

            // Ce qui n'a pas de prix rend NaN, et ne vaut surtout pas zero.
            foreach (Finition f in new[] { Finition.DalleBeton, Finition.Carrelage,
                                            Finition.GraveCiment, Finition.Aucune,
                                            Finition.Inconnue })
            {
                Banc.Verifie("aucun prix pour " + RefectionRules.NomFinition(f),
                             double.IsNaN(RefectionRules.PrixEuroM2(f)), true);
            }

            // Le cout.
            Banc.Verifie("71 m2 de paves -> 11 005 EUR",
                         Math.Round(RefectionRules.CoutIndicatifEuro(71.0,
                                    Finition.Paves), 6), 11005.0);
            Banc.Verifie("71 m2 d'enrobe -> 2 201 EUR",
                         Math.Round(RefectionRules.CoutIndicatifEuro(71.0,
                                    Finition.Enrobe), 6), 2201.0);
            Banc.Verifie("une finition sans prix -> NaN, pas zero",
                         double.IsNaN(RefectionRules.CoutIndicatifEuro(71.0,
                                      Finition.Carrelage)), true);
            Banc.Verifie("surface inconnue -> NaN",
                         double.IsNaN(RefectionRules.CoutIndicatifEuro(double.NaN,
                                      Finition.Paves)), true);
        }

        private static void LaChaineDuDevis()
        {
            Banc.Groupe("Refection : la chaine du devis (temoin)");

            // TEMOIN : la meme surface passe deux fois pour une dalle, trois avec un
            // carrelage -- demolie, refaite, carrelee.
            Banc.Verifie("dalle beton : deux fois",
                         RefectionRules.OccurrencesAuDevis(Finition.DalleBeton), 2);
            Banc.Verifie("carrelage : trois fois",
                         RefectionRules.OccurrencesAuDevis(Finition.Carrelage), 3);
            Banc.Verifie("le carrelage en ajoute exactement une a la dalle",
                         RefectionRules.OccurrencesAuDevis(Finition.Carrelage)
                         - RefectionRules.OccurrencesAuDevis(Finition.DalleBeton), 1);

            // Les finitions de cour relevent d'un bloc distinct : une seule occurrence.
            foreach (Finition f in new[] { Finition.Paves, Finition.Enrobe,
                                            Finition.GraveCiment, Finition.Inconnue })
            {
                Banc.Verifie("une seule occurrence pour "
                             + RefectionRules.NomFinition(f),
                             RefectionRules.OccurrencesAuDevis(f), 1);
            }
            Banc.Verifie("aucune refection : zero occurrence",
                         RefectionRules.OccurrencesAuDevis(Finition.Aucune), 0);

            string dalle = RefectionRules.ChaineDuDevis(Finition.DalleBeton);
            Banc.Verifie("la chaine de la dalle dit DEUX FOIS",
                         dalle.Contains("DEUX FOIS"), true);
            Banc.Verifie("elle cite la ligne de decoupe avec sa formule",
                         dalle.Contains("ROUNDUP(N5,0)"), true);
            Banc.Verifie("et la realisation chainee a la surface decoupee",
                         dalle.Contains("= surface decoupee"), true);
            Banc.Verifie("sans parler de carrelage", dalle.Contains("carrelage"), false);

            string carrelage = RefectionRules.ChaineDuDevis(Finition.Carrelage);
            Banc.Verifie("la chaine du carrelage dit TROIS FOIS",
                         carrelage.Contains("TROIS FOIS"), true);
            Banc.Verifie("et cite la troisieme ligne",
                         carrelage.Contains("au plus proche de l'existant"), true);
            Banc.Verifie("le chainage par formule est dit",
                         carrelage.Contains("CHAINEES PAR FORMULE"), true);
            Banc.Verifie("et le controle de coherence qu'il permet",
                         carrelage.Contains("ecrasee a la main"), true);
            Banc.Verifie("avec le bon nombre dans l'avertissement",
                         carrelage.Contains("les trois quantites divergent"), true);
            Banc.Verifie("et deux pour la dalle",
                         dalle.Contains("les deux quantites divergent"), true);

            string cour = RefectionRules.ChaineDuDevis(Finition.Paves);
            Banc.Verifie("les finitions de cour renvoient a leur bloc",
                         cour.Contains("SAISI PAR ZONE"), true);
            string rien = RefectionRules.ChaineDuDevis(Finition.Aucune);
            Banc.Verifie("aucune refection : rien a decouper",
                         rien.Contains("rien a decouper"), true);
            string inconnue = RefectionRules.ChaineDuDevis(Finition.Inconnue);
            Banc.Verifie("non renseignee : la surface seule est dite",
                         inconnue.Contains("observation de terrain"), true);
        }

        private static void LesMotsCles()
        {
            Banc.Groupe("Refection : les mots-cles");

            Finition[] toutes =
            {
                Finition.DalleBeton, Finition.Carrelage, Finition.Paves,
                Finition.Enrobe, Finition.GraveCiment, Finition.Aucune
            };
            foreach (Finition f in toutes)
            {
                Banc.Verifie("aller-retour du mot-cle " + RefectionRules.MotCle(f),
                             RefectionRules.FinitionDepuisMotCle(
                                 RefectionRules.MotCle(f)), f);
            }
            Banc.Verifie("la casse n'importe pas",
                         RefectionRules.FinitionDepuisMotCle("pAvEs"), Finition.Paves);
            Banc.Verifie("les espaces non plus",
                         RefectionRules.FinitionDepuisMotCle("  Enrobe "),
                         Finition.Enrobe);

            // Ne rien savoir est un etat legitime : mieux vaut cela que supposer une dalle.
            Banc.Verifie("mot-cle inconnu -> Inconnue",
                         RefectionRules.FinitionDepuisMotCle("Asphalte"),
                         Finition.Inconnue);
            Banc.Verifie("vide -> Inconnue",
                         RefectionRules.FinitionDepuisMotCle(""), Finition.Inconnue);
            Banc.Verifie("null -> Inconnue",
                         RefectionRules.FinitionDepuisMotCle(null), Finition.Inconnue);
            Banc.Verifie("et surtout pas une dalle par defaut",
                         RefectionRules.FinitionDepuisMotCle(null) == Finition.DalleBeton,
                         false);

            // Les mots-cles sont tous distincts et tapables.
            System.Collections.Generic.HashSet<string> vus =
                new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int doublons = 0;
            foreach (Finition f in toutes) if (!vus.Add(RefectionRules.MotCle(f))) doublons++;
            Banc.Verifie("aucun mot-cle en double", doublons, 0);
        }

        private static void Verdicts()
        {
            Banc.Groupe("Refection : verdicts");

            Banc.Verifie("en elevation -> sans objet",
                         RefectionRules.Juger(70.0, false), VerdictRefection.SansObjet);
            Banc.Verifie("en elevation, meme sans surface -> sans objet",
                         RefectionRules.Juger(double.NaN, false),
                         VerdictRefection.SansObjet);
            Banc.Verifie("surface inconnue -> indeterminee",
                         RefectionRules.Juger(double.NaN, true),
                         VerdictRefection.Indeterminee);
            Banc.Verifie("surface nulle -> indeterminee",
                         RefectionRules.Juger(0.0, true), VerdictRefection.Indeterminee);
            Banc.Verifie("70 m2 -> relevee",
                         RefectionRules.Juger(70.0, true),
                         VerdictRefection.SurfaceRelevee);
        }

        private static void Lignes()
        {
            Banc.Groupe("Refection : lignes de releve");

            string l = RefectionRules.Ligne("R1", 70.0, VerdictRefection.SurfaceRelevee);
            Banc.Verifie("la ligne nomme le repere", l.StartsWith("R1"), true);
            Banc.Verifie("et donne la surface", l.Contains("70.00 m2 de surface"), true);

            Banc.Verifie("sans objet : pas de ligne",
                         RefectionRules.Ligne("R2", 70.0, VerdictRefection.SansObjet),
                         null);
            Banc.Verifie("indeterminee : pas de ligne",
                         RefectionRules.Ligne("R2", double.NaN,
                                              VerdictRefection.Indeterminee), null);

            string sansRepere = RefectionRules.Ligne("", 70.0,
                                                      VerdictRefection.SurfaceRelevee);
            Banc.Verifie("repere vide : la ligne commence par la mesure",
                         sansRepere.StartsWith("70.00"), true);
            Banc.Verifie("repere nul : pas de plantage",
                         RefectionRules.Ligne(null, 70.0,
                                              VerdictRefection.SurfaceRelevee)
                             .StartsWith("70.00"), true);

            System.Collections.Generic.List<string> textes =
                new System.Collections.Generic.List<string>
            {
                l, sansRepere,
                RefectionRules.NomVerdict(VerdictRefection.SurfaceRelevee),
                RefectionRules.NomVerdict(VerdictRefection.Indeterminee),
                RefectionRules.NomVerdict(VerdictRefection.SansObjet),
                RefectionRules.Explication(VerdictRefection.Indeterminee),
                RefectionRules.Explication(VerdictRefection.SansObjet),
                RefectionRules.Total(70.0, Finition.Carrelage, 0.15),
                RefectionRules.Total(70.0, Finition.Paves, 0.0),
                RefectionRules.Asphalte, RefectionRules.PasDeSurlargeur,
                RefectionRules.LargeurRetenue, RefectionRules.EpaisseurEstUneSaisie,
                RefectionRules.HorsControle, RefectionRules.PourquoiAucunDessin
            };
            foreach (Finition f in new[] { Finition.DalleBeton, Finition.Carrelage,
                                            Finition.Paves, Finition.Enrobe,
                                            Finition.GraveCiment, Finition.Aucune,
                                            Finition.Inconnue })
            {
                textes.Add(RefectionRules.ChaineDuDevis(f));
                textes.Add(RefectionRules.Tarif(f));
                textes.Add(RefectionRules.NomFinition(f));
                textes.Add(RefectionRules.MotCle(f));
            }
            foreach (string x in textes)
            {
                if (x == null) continue;
                int maxi = 0;
                foreach (char c in x) if (c > maxi) maxi = c;
                Banc.Verifie("aucun caractere au-dela de U+00FF ("
                             + x.Substring(0, Math.Min(22, x.Length)) + ")",
                             maxi <= 0xFF, true);
            }

            Banc.Verifie("le verdict releve n'a pas d'explication a donner",
                         RefectionRules.Explication(VerdictRefection.SurfaceRelevee),
                         null);
            Banc.Verifie("aucune refection : pas de tarif a donner",
                         RefectionRules.Tarif(Finition.Aucune), null);
        }

        private static void LesTotaux()
        {
            Banc.Groupe("Refection : les totaux");

            string t = RefectionRules.Total(70.40, Finition.Carrelage, 0.15);
            Banc.Verifie("le total donne la surface de tranchee",
                         t.Contains("70.40 m2 de surface de tranchee"), true);
            Banc.Verifie("la surface du devis, arrondie au-dessus",
                         t.Contains("71.00 m2 au devis (arrondi AU-DESSUS)"), true);
            Banc.Verifie("la finition", t.Contains("dalle beton + carrelage"), true);
            Banc.Verifie("les trois passages et leur produit",
                         t.Contains("3 fois, soit 213.00 m2 factures"), true);
            Banc.Verifie("et le volume de beton sur la surface du DEVIS",
                         t.Contains("10.65 m3 de beton"), true);
            Banc.Verifie("sans cout, le carrelage n'en ayant pas",
                         t.Contains("EUR indicatifs"), false);

            string paves = RefectionRules.Total(70.40, Finition.Paves, 0.0);
            Banc.Verifie("les paves ont un cout",
                         paves.Contains("11005.00 EUR indicatifs a 155 EUR/m2"), true);
            Banc.Verifie("et pas de passage multiple annonce",
                         paves.Contains("fois, soit"), false);
            Banc.Verifie("ni de beton sans epaisseur",
                         paves.Contains("m3 de beton"), false);

            string aucune = RefectionRules.Total(70.40, Finition.Aucune, 0.0);
            Banc.Verifie("aucune finition : la surface est dite quand meme",
                         aucune.Contains("70.40 m2"), true);
            Banc.Verifie("mais aucun passage au devis",
                         aucune.Contains("fois, soit"), false);

            Banc.Verifie("surface nulle -> null",
                         RefectionRules.Total(0.0, Finition.Paves, 0.15), null);
            Banc.Verifie("surface inconnue -> null",
                         RefectionRules.Total(double.NaN, Finition.Paves, 0.15), null);
        }

        private static void CeQuiEstDit()
        {
            Banc.Groupe("Refection : ce qui est dit et ce qui ne l'est pas");

            // La lecture des deux blocs de prix, qui est le vrai travail ici.
            string tp = RefectionRules.Tarif(Finition.Paves);
            Banc.Verifie("le tarif du pave nomme la FOURNITURE",
                         tp.Contains("FOURNITURE"), true);
            Banc.Verifie("et la POSE sous-traitee", tp.Contains("POSE"), true);
            Banc.Verifie("il dit que les deux s'additionnent",
                         tp.Contains("s'ADDITIONNENT"), true);
            Banc.Verifie("et pourquoi : la structure en blocs du fichier",
                         tp.Contains("structure en blocs"), true);
            Banc.Verifie("avec le piege nomme",
                         tp.Contains("grep naif"), true);
            Banc.Verifie("et le total",
                         tp.Contains("155 EUR/m2 pose"), true);
            // Complete depuis : 155 EUR/m2 est un cout de REVIENT. La chaine du classeur
            // le porte a environ 223 EUR/m2 au devis, et COTATION ESSais la donne.
            Banc.Verifie("le prix est dit cout de revient",
                         tp.Contains("COUT DE REVIENT"), true);
            Banc.Verifie("le prix de devis approche est donne",
                         tp.Contains("223 EUR/m2 au devis"), true);
            Banc.Verifie("et le renvoi au passage qui donne la chaine",
                         tp.Contains("COTATION ESSais"), true);

            string te = RefectionRules.Tarif(Finition.Enrobe);
            Banc.Verifie("l'enrobe n'a pas de ligne de fourniture, et c'est dit",
                         te.Contains("Aucune ligne de FOURNITURE distincte"), true);
            Banc.Verifie("donc sans addition", te.Contains("sans addition"), true);

            Banc.Verifie("la dalle et le carrelage sont dits sans prix",
                         RefectionRules.Tarif(Finition.Carrelage)
                             .Contains("AUCUN PRIX"), true);
            Banc.Verifie("le grave-ciment aussi, par contraste",
                         RefectionRules.Tarif(Finition.GraveCiment)
                             .Contains("alors que le pave et l'enrobe en ont un"), true);

            // L'omission qui parle : l'asphalte sans unite.
            Banc.Verifie("l'asphalte est traite",
                         RefectionRules.Asphalte.Contains("OMISSION QUI PARLE"), true);
            Banc.Verifie("ses voisines portent leur unite dans leur nom",
                         RefectionRules.Asphalte.Contains("« Pavage m2 »"), true);
            Banc.Verifie("et lui non",
                         RefectionRules.Asphalte.Contains("ne la porte pas"), true);
            Banc.Verifie("donc nomme et non chiffre",
                         RefectionRules.Asphalte.Contains("NOMME,"), true);
            Banc.Verifie("et il n'est pas propose comme finition",
                         RefectionRules.FinitionDepuisMotCle("Asphalte"),
                         Finition.Inconnue);

            // Pas de surlargeur inventee.
            Banc.Verifie("la surface est celle de la tranchee",
                         RefectionRules.PasDeSurlargeur.Contains("sans surlargeur"), true);
            Banc.Verifie("l'usage de la voirie est nomme pour etre ecarte",
                         RefectionRules.PasDeSurlargeur.Contains("Les travaux de voirie"),
                         true);
            Banc.Verifie("et le refus d'inventer est dit",
                         RefectionRules.PasDeSurlargeur.Contains("fabriquer des metres"),
                         true);

            // La largeur, et le fait que l'ecart au classeur est multiplie.
            Banc.Verifie("la largeur est celle du Tableau 11",
                         RefectionRules.LargeurRetenue.Contains("TABLEAU 11"), true);
            Banc.Verifie("et l'ecart au classeur est dit multiplie par les passages",
                         RefectionRules.LargeurRetenue.Contains("multiplie l'ecart"), true);

            // L'epaisseur est une saisie.
            Banc.Verifie("l'epaisseur est dite saisie, pas prescrite",
                         RefectionRules.EpaisseurEstUneSaisie.Contains("SAISIE du"
                                                                      + " classeur"), true);
            Banc.Verifie("son absence n'empeche que le beton",
                         RefectionRules.EpaisseurEstUneSaisie.Contains("pas la surface"),
                         true);
            Banc.Verifie("et le defaut invente est refuse",
                         RefectionRules.EpaisseurEstUneSaisie.Contains("passerait pour une"
                                                                       + " prescription"),
                         true);

            Banc.Verifie("la nature de la surface est dite hors plan",
                         RefectionRules.HorsControle.Contains("observation de terrain"),
                         true);
            Banc.Verifie("« non renseignee » est dit legitime",
                         RefectionRules.HorsControle.Contains("etat legitime"), true);
            Banc.Verifie("« au plus proche de l'existant » est dit engagement, pas quantite",
                         RefectionRules.HorsControle.Contains("engagement de resultat"),
                         true);
            // Complete depuis : ce passage renvoie desormais au passage qui traite la
            // signalisation -- en disant qu'elle n'est dans aucune source.
            Banc.Verifie("la signalisation est renvoyee au passage qui la traite",
                         RefectionRules.HorsControle.Contains("COTATION CHantier"), true);
            Banc.Verifie("le passage dit qu'il ne dessine rien",
                         RefectionRules.PourquoiAucunDessin.Contains("ne DESSINE rien"),
                         true);
            Banc.Verifie("et pourquoi hachurer l'emprise serait redondant",
                         RefectionRules.PourquoiAucunDessin.Contains("COTATION Tranchee"),
                         true);
        }

        private static void Bilans()
        {
            Banc.Groupe("Refection : bilans");

            Banc.Verifie("bilan nul -> null", RefectionRules.Bilan(null), null);

            BilanRefection vide = new BilanRefection();
            Banc.Verifie("rien d'examine : le bilan le dit",
                         RefectionRules.Bilan(vide).Contains("aucune canalisation"), true);
            vide.Examinees = 4;
            Banc.Verifie("examine mais rien a dire -> rien a signaler",
                         RefectionRules.Bilan(vide), "Rien a signaler.");

            BilanRefection b = new BilanRefection
            {
                Relevees = 3, Indeterminees = 1, SansObjet = 2, Examinees = 6
            };
            string s = RefectionRules.Bilan(b);
            Banc.Verifie("le pluriel des surfaces",
                         s.Contains("3 surfaces relevees"), true);
            Banc.Verifie("les incalculables", s.Contains("1 incalculable"), true);
            Banc.Verifie("et les elevations", s.Contains("2 en elevation"), true);

            BilanRefection un = new BilanRefection { Relevees = 1, Examinees = 1 };
            Banc.Verifie("une seule : singulier",
                         RefectionRules.Bilan(un), "1 surface relevee");

            Banc.Verifie("des releves : pas d'explication a donner",
                         RefectionRules.Explication(3, 6, 4), null);
            Banc.Verifie("rien d'examine : le reseau est en cause",
                         RefectionRules.Explication(0, 0, 0).Contains("raccordement"),
                         true);
            Banc.Verifie("tout en elevation : aucune surface",
                         RefectionRules.Explication(0, 5, 0).Contains("aucune"), true);
            Banc.Verifie("sinon : diametres ou profondeurs",
                         RefectionRules.Explication(0, 5, 5).Contains("FILEAU"), true);
        }
    }
}
