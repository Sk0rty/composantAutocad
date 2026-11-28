using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// Le controle de la distance entre regards de visite (`COTATION Espacement`).
    ///
    /// Deux textes donnent le meme maximum et l'un ajoute un standard : CEREMA 2014
    /// p.15-16 (« regard de visite tous les 80 m maxi, standard 50 m ») et F70-I §2.7.3
    /// p.35, qui fixe le meme maximum au CCTP pour les regards DN/ID >= 1000.
    ///
    /// La distance se mesure LE LONG DU RESEAU, et une grille ne coupe pas une portee :
    /// la regle parle de regards de VISITE.
    /// </summary>
    internal static class TestsEspacementRegards
    {
        internal static void Tout()
        {
            Chaines();
            Traversees();
            Embranchements();
            Pathologies();
            Verdicts();
            Textes();
            Cles();
            Explications();
            Bilans();
        }

        private static CanalFilEau C(string amont, string aval, double longueur)
        {
            return new CanalFilEau
            {
                Id = amont + "-" + aval, AmontId = amont, AvalId = aval, Longueur = longueur
            };
        }

        private static List<string> L(params string[] v) { return new List<string>(v); }

        private static List<PorteeEntreRegards> P(List<string> ouvrages,
                                                   List<CanalFilEau> canaux,
                                                   params string[] regards)
        {
            return EspacementRegardsRules.Portees(ouvrages, canaux, L(regards));
        }

        private static void Chaines()
        {
            Banc.Groupe("EspacementRegardsRules.Portees : les chaines");

            // Le cas simple : deux regards, une canalisation.
            List<PorteeEntreRegards> p = P(L("R1", "R2"), new List<CanalFilEau> { C("R1", "R2", 42.5) },
                                            "R1", "R2");
            Banc.Verifie("une portee", p.Count, 1);
            Banc.Verifie("  amont", p[0].Amont, "R1");
            Banc.Verifie("  aval", p[0].Aval, "R2");
            Banc.Verifie("  longueur", p[0].Longueur, 42.5);
            Banc.Verifie("  rien de traverse", p[0].Traverses.Count, 0);
            Banc.Verifie("  un seul canal", p[0].Canaux.Count, 1);

            // Trois regards en ligne : DEUX portees, et non une de bout en bout. Un
            // regard de visite coupe la portee -- c'est le but du controle.
            p = P(L("R1", "R2", "R3"),
                  new List<CanalFilEau> { C("R1", "R2", 30), C("R2", "R3", 40) },
                  "R1", "R2", "R3");
            Banc.Verifie("deux portees", p.Count, 2);
            Banc.Verifie("  la premiere", p[0].Longueur, 30.0);
            Banc.Verifie("  la seconde", p[1].Longueur, 40.0);

            // La casse du repere est ignoree, comme partout dans le reseau.
            p = P(L("r1", "R2"), new List<CanalFilEau> { C("R1", "r2", 10) }, "R1", "R2");
            Banc.Verifie("casse ignoree", p.Count, 1);

            // Un repere en double ne produit pas deux portees identiques.
            p = P(L("R1", "R1", "R2"), new List<CanalFilEau> { C("R1", "R2", 10) }, "R1", "R2");
            Banc.Verifie("depart dedoublonne", p.Count, 1);

            // Les cas vides.
            Banc.Verifie("ouvrages null",
                         EspacementRegardsRules.Portees(null, new List<CanalFilEau>(), L()).Count,
                         0);
            Banc.Verifie("canaux null",
                         EspacementRegardsRules.Portees(L("R1"), null, L("R1")).Count, 0);
            Banc.Verifie("aucun regard",
                         P(L("G1", "G2"), new List<CanalFilEau> { C("G1", "G2", 10) }).Count, 0);
        }

        private static void Traversees()
        {
            Banc.Groupe("EspacementRegardsRules.Portees : une grille ne coupe pas");

            // LE point du controle. R1 -> G1 -> R2, 60 + 60 : c'est UNE portee de 120 m
            // entre deux regards de visite, et non deux de 60. La lecture inverse
            // declarerait conforme un collecteur de 120 m sans regard intermediaire.
            List<PorteeEntreRegards> p = P(L("R1", "G1", "R2"),
                new List<CanalFilEau> { C("R1", "G1", 60), C("G1", "R2", 60) }, "R1", "R2");
            Banc.Verifie("une seule portee", p.Count, 1);
            Banc.Verifie("  de bout en bout", p[0].Longueur, 120.0);
            Banc.Verifie("  amont", p[0].Amont, "R1");
            Banc.Verifie("  aval", p[0].Aval, "R2");
            Banc.Verifie("  la grille est relevee", p[0].Traverses.Count, 1);
            Banc.Verifie("  et nommee", p[0].Traverses[0], "G1");
            Banc.Verifie("  deux canaux parcourus", p[0].Canaux.Count, 2);
            Banc.Verifie("  et le verdict est au-dela du maximum",
                         EspacementRegardsRules.Juger(p[0]),
                         VerdictEspacement.AuDelaDuMaximum);

            // Deux ouvrages traverses, dans l'ordre.
            p = P(L("R1", "G1", "C1", "R2"),
                  new List<CanalFilEau> { C("R1", "G1", 10), C("G1", "C1", 10), C("C1", "R2", 10) },
                  "R1", "R2");
            Banc.Verifie("trois canaux", p[0].Canaux.Count, 3);
            Banc.Verifie("deux traverses", p[0].Traverses.Count, 2);
            Banc.Verifie("  dans l'ordre", p[0].Traverses[0] + "," + p[0].Traverses[1], "G1,C1");
            Banc.Verifie("  et la longueur cumule", p[0].Longueur, 30.0);

            // Le te de visite et le siphon ne sont pas des regards de visite non plus.
            p = P(L("R1", "T1", "SPH1", "R2"),
                  new List<CanalFilEau> { C("R1", "T1", 5), C("T1", "SPH1", 5), C("SPH1", "R2", 5) },
                  "R1", "R2");
            Banc.Verifie("te et siphon traverses", p[0].Traverses.Count, 2);
        }

        private static void Embranchements()
        {
            Banc.Groupe("EspacementRegardsRules.Portees : les embranchements");

            // Un embranchement SUR UNE GRILLE donne une portee par branche : les deux
            // chemins doivent etre controles.
            List<PorteeEntreRegards> p = P(L("R1", "G1", "R2", "R3"),
                new List<CanalFilEau> { C("R1", "G1", 10), C("G1", "R2", 20), C("G1", "R3", 30) },
                "R1", "R2", "R3");
            Banc.Verifie("deux portees depuis R1", p.Count, 2);

            double somme = 0;
            bool versR2 = false, versR3 = false;
            foreach (PorteeEntreRegards q in p)
            {
                somme += q.Longueur;
                if (q.Aval == "R2") versR2 = true;
                if (q.Aval == "R3") versR3 = true;
                Banc.Verifie("  chaque branche part de R1", q.Amont, "R1");
            }
            Banc.Verifie("  l'une va vers R2", versR2, true);
            Banc.Verifie("  l'autre vers R3", versR3, true);
            Banc.Verifie("  et les longueurs sont 30 et 40", somme, 70.0);

            // Un regard avec DEUX canalisations sortantes : deux portees aussi.
            p = P(L("R1", "R2", "R3"),
                  new List<CanalFilEau> { C("R1", "R2", 10), C("R1", "R3", 20) },
                  "R1", "R2", "R3");
            Banc.Verifie("deux sorties -> deux portees", p.Count, 2);
        }

        private static void Pathologies()
        {
            Banc.Groupe("EspacementRegardsRules.Portees : les reseaux douteux");

            // Un chemin qui n'aboutit a aucun regard : un collecteur qui finit sur une
            // grille n'est pas curable. Ce n'est pas une portee, mais c'est une
            // information.
            List<PorteeEntreRegards> p = P(L("R1", "G1"),
                new List<CanalFilEau> { C("R1", "G1", 10) }, "R1");
            Banc.Verifie("une entree rendue", p.Count, 1);
            Banc.Verifie("  sans aval", p[0].Aval, null);
            Banc.Verifie("  et le verdict le dit", EspacementRegardsRules.Juger(p[0]),
                         VerdictEspacement.SansAval);

            // Une boucle : sans garde, le parcours tournerait indefiniment.
            p = P(L("R1", "G1", "G2"),
                  new List<CanalFilEau> { C("R1", "G1", 10), C("G1", "G2", 10), C("G2", "G1", 10) },
                  "R1");
            Banc.Verifie("la boucle est coupee", p.Count >= 1, true);
            bool bouclee = false;
            foreach (PorteeEntreRegards q in p) if (q.Boucle) bouclee = true;
            Banc.Verifie("  et signalee", bouclee, true);

            // Une longueur inexploitable rend le CUMUL NaN : une portee sous-estimee se
            // dirait conforme a tort.
            p = P(L("R1", "G1", "R2"),
                  new List<CanalFilEau> { C("R1", "G1", 60), C("G1", "R2", double.NaN) },
                  "R1", "R2");
            Banc.Verifie("NaN contamine le cumul", double.IsNaN(p[0].Longueur), true);
            Banc.Verifie("  et la portee n'est pas jugee",
                         EspacementRegardsRules.Juger(p[0]), VerdictEspacement.Indeterminee);
            Banc.Verifie("  donc rien a coter", EspacementRegardsRules.Texte(p[0]), null);

            // Une longueur negative n'est pas une longueur.
            p = P(L("R1", "R2"), new List<CanalFilEau> { C("R1", "R2", -5) }, "R1", "R2");
            Banc.Verifie("longueur negative -> NaN", double.IsNaN(p[0].Longueur), true);

            // Une longueur NULLE est acceptee : deux ouvrages accoles existent.
            p = P(L("R1", "R2"), new List<CanalFilEau> { C("R1", "R2", 0) }, "R1", "R2");
            Banc.Verifie("longueur nulle acceptee", p[0].Longueur, 0.0);
            Banc.Verifie("  et conforme", EspacementRegardsRules.Juger(p[0]),
                         VerdictEspacement.DansLeStandard);

            // Le garde-fou : le parcours est borne, et la borne est tres au-dela d'un plan
            // reel.
            Banc.Verifie("la borne est annoncee", EspacementRegardsRules.MaxPortees, 200);
            List<string> ouvrages = new List<string>();
            List<CanalFilEau> canaux = new List<CanalFilEau>();
            for (int i = 0; i < 300; i++)
            {
                ouvrages.Add("R" + i);
                canaux.Add(C("R0", "R" + (i + 1), 10));
                ouvrages.Add("R" + (i + 1));
            }
            List<string> tous = new List<string>(ouvrages);
            Banc.Verifie("le parcours ne depasse pas la borne",
                         EspacementRegardsRules.Portees(ouvrages, canaux, tous).Count
                             <= EspacementRegardsRules.MaxPortees,
                         true);
        }

        private static void Verdicts()
        {
            Banc.Groupe("EspacementRegardsRules.Juger");

            Banc.Verifie("null", EspacementRegardsRules.Juger(null),
                         VerdictEspacement.Indeterminee);

            // Les deux seuils, bornes comprises.
            Banc.Verifie("50 m pile : dans le standard", Verdict(50.0),
                         VerdictEspacement.DansLeStandard);
            Banc.Verifie("50,1 m : au-dela du standard", Verdict(50.1),
                         VerdictEspacement.AuDelaDuStandard);
            Banc.Verifie("80 m pile : encore sous le maximum", Verdict(80.0),
                         VerdictEspacement.AuDelaDuStandard);
            Banc.Verifie("80,1 m : au-dela du maximum", Verdict(80.1),
                         VerdictEspacement.AuDelaDuMaximum);
            Banc.Verifie("120 m", Verdict(120.0), VerdictEspacement.AuDelaDuMaximum);

            // Le standard n'est pas un maximum : les deux seuils sont distincts et
            // ordonnes.
            Banc.Verifie("le standard est sous le maximum",
                         EspacementRegardsRules.StandardM < EspacementRegardsRules.MaximumM,
                         true);
            Banc.Verifie("maximum", EspacementRegardsRules.MaximumM, 80.0);
            Banc.Verifie("standard", EspacementRegardsRules.StandardM, 50.0);

            // Une boucle n'est pas une portee, meme courte.
            PorteeEntreRegards b = new PorteeEntreRegards
            { Amont = "R1", Aval = "R2", Longueur = 10, Boucle = true };
            Banc.Verifie("une boucle n'est pas jugee sur sa longueur",
                         EspacementRegardsRules.Juger(b), VerdictEspacement.SansAval);

            // Chaque verdict a un nom.
            foreach (VerdictEspacement v in
                     (VerdictEspacement[])Enum.GetValues(typeof(VerdictEspacement)))
            {
                Banc.Verifie("le verdict " + v + " a un nom",
                             !string.IsNullOrEmpty(EspacementRegardsRules.NomVerdict(v)), true);
            }
        }

        private static VerdictEspacement Verdict(double longueur)
        {
            return EspacementRegardsRules.Juger(new PorteeEntreRegards
            { Amont = "R1", Aval = "R2", Longueur = longueur });
        }

        private static void Textes()
        {
            Banc.Groupe("EspacementRegardsRules.Texte");

            Banc.Verifie("dans le standard",
                         EspacementRegardsRules.Texte(new PorteeEntreRegards
                         { Amont = "R1", Aval = "R2", Longueur = 42.5 }),
                         "R1 - R2 · 42.50 m");
            Banc.Verifie("au-dela du standard",
                         EspacementRegardsRules.Texte(new PorteeEntreRegards
                         { Amont = "R1", Aval = "R2", Longueur = 62.4 }),
                         "R1 - R2 · 62.40 m · au-dela du standard de 50 m");
            // Un seuil de reglement est un nombre rond : « 80 m », et non « 80.00 m »,
            // qui laisserait croire a une precision que le texte n'a pas. Une longueur
            // MESUREE, elle, se donne au centimetre.
            Banc.Verifie("au-dela du maximum : la source est citee",
                         EspacementRegardsRules.Texte(new PorteeEntreRegards
                         { Amont = "R1", Aval = "R2", Longueur = 92.4 }),
                         "R1 - R2 · 92.40 m · au-dela du maximum de 80 m (CEREMA 2014)");

            // Les traverses expliquent une portee longue : c'est la grille au milieu.
            PorteeEntreRegards p = new PorteeEntreRegards
            { Amont = "R1", Aval = "R2", Longueur = 120 };
            p.Traverses.Add("G1");
            Banc.Verifie("par G1", EspacementRegardsRules.Texte(p),
                         "R1 - R2 (par G1) · 120.00 m · au-dela du maximum de 80 m"
                         + " (CEREMA 2014)");
            p.Traverses.Add("C1");
            Banc.Verifie("par G1, C1",
                         EspacementRegardsRules.Texte(p).Contains("(par G1, C1)"), true);

            // Rien a coter.
            Banc.Verifie("sans aval -> null",
                         EspacementRegardsRules.Texte(new PorteeEntreRegards
                         { Amont = "R1", Longueur = 10 }), null);
            Banc.Verifie("longueur inconnue -> null",
                         EspacementRegardsRules.Texte(new PorteeEntreRegards
                         { Amont = "R1", Aval = "R2", Longueur = double.NaN }), null);

            // Le plafond U+00FF du gabarit.
            foreach (double d in new double[] { 10, 62.4, 92.4 })
            {
                string t = EspacementRegardsRules.Texte(new PorteeEntreRegards
                { Amont = "R1", Aval = "R2", Longueur = d });
                int maxi = 0;
                foreach (char c in t) if (c > maxi) maxi = c;
                Banc.Verifie("aucun caractere au-dela de U+00FF (" + d + ")", maxi <= 0xFF, true);
            }
        }

        private static void Cles()
        {
            Banc.Groupe("EspacementRegardsRules.Cle");

            Banc.Verifie("les deux bouts",
                         EspacementRegardsRules.Cle(new PorteeEntreRegards
                         { Amont = "R1", Aval = "R2" }), "R1>R2");

            // Les traverses FONT PARTIE de la cle : deux chemins differents peuvent
            // relier les memes regards, et une cle reduite aux bouts n'en coterait qu'un.
            PorteeEntreRegards a = new PorteeEntreRegards { Amont = "R1", Aval = "R2" };
            a.Traverses.Add("G1");
            PorteeEntreRegards b = new PorteeEntreRegards { Amont = "R1", Aval = "R2" };
            b.Traverses.Add("G2");
            Banc.Verifie("par G1", EspacementRegardsRules.Cle(a), "R1>G1>R2");
            Banc.Verifie("par G2", EspacementRegardsRules.Cle(b), "R1>G2>R2");
            Banc.Verifie("et les deux cles different",
                         EspacementRegardsRules.Cle(a) == EspacementRegardsRules.Cle(b), false);

            // Le sens compte : sur un reseau mal trace, les deux peuvent exister.
            Banc.Verifie("le sens compte",
                         EspacementRegardsRules.Cle(new PorteeEntreRegards
                         { Amont = "R2", Aval = "R1" }), "R2>R1");

            Banc.Verifie("sans aval -> null",
                         EspacementRegardsRules.Cle(new PorteeEntreRegards { Amont = "R1" }),
                         null);
            Banc.Verifie("null -> null", EspacementRegardsRules.Cle(null), null);
        }

        private static void Explications()
        {
            Banc.Groupe("EspacementRegardsRules.Explication");

            // La citation de F70-I est CONDITIONNELLE : il enonce le maximum pour les
            // regards DN/ID >= 1000. La citer a tort serait aussi faux que l'omettre.
            string avec = EspacementRegardsRules.Explication(
                VerdictEspacement.AuDelaDuMaximum, true);
            string sans = EspacementRegardsRules.Explication(
                VerdictEspacement.AuDelaDuMaximum, false);
            Banc.Verifie("CEREMA est cite dans les deux cas",
                         avec.Contains("CEREMA") && sans.Contains("CEREMA"), true);
            Banc.Verifie("F70-I est cite quand les deux regards sont visitables",
                         avec.Contains("le fixe aussi au CCTP"), true);
            Banc.Verifie("et sa condition est dite quand ils ne le sont pas",
                         sans.Contains("DN/ID"), true);
            Banc.Verifie("les deux explications different", avec == sans, false);

            // Le standard n'est pas un maximum, et le dire evite de prendre 60 m pour une
            // non-conformite.
            string std = EspacementRegardsRules.Explication(
                VerdictEspacement.AuDelaDuStandard, false);
            Banc.Verifie("le standard n'est pas un maximum",
                         std.Contains("n'est pas un maximum"), true);
            Banc.Verifie("et il reste sous le maximum", std.Contains("Sous le maximum"), true);

            // Un collecteur sans regard aval n'est pas curable, et le message renvoie au
            // sens des traces -- la cause la plus frequente.
            Banc.Verifie("sans aval : pas curable",
                         EspacementRegardsRules.Explication(VerdictEspacement.SansAval, false)
                             .Contains("curable"), true);
            Banc.Verifie("et le sens des traces est nomme",
                         EspacementRegardsRules.Explication(VerdictEspacement.SansAval, false)
                             .Contains("sens des traces"), true);
            Banc.Verifie("indeterminee : sous-estimee donc conforme a tort",
                         EspacementRegardsRules.Explication(VerdictEspacement.Indeterminee, false)
                             .Contains("sous-estimee"), true);
            Banc.Verifie("dans le standard : rien a expliquer",
                         EspacementRegardsRules.Explication(VerdictEspacement.DansLeStandard,
                                                             false),
                         null);

            // Ce qui n'est PAS controle est dit, pas laisse croire.
            Banc.Verifie("le changement de direction est annonce comme non controle",
                         EspacementRegardsRules.HorsControle.Contains("changement de pente"),
                         true);
            Banc.Verifie("et la raison est donnee",
                         EspacementRegardsRules.HorsControle.Contains("a partir de quel angle"),
                         true);
        }

        private static void Bilans()
        {
            Banc.Groupe("EspacementRegardsRules.Bilan");

            Banc.Verifie("null", EspacementRegardsRules.Bilan(null), null);
            Banc.Verifie("rien trouve", EspacementRegardsRules.Bilan(new BilanEspacement()),
                         "Rien a controler : aucune portee entre deux regards de visite.");

            BilanEspacement b = new BilanEspacement { Posees = 1 };
            Banc.Verifie("une seule", EspacementRegardsRules.Bilan(b), "1 cote posee");
            b.Posees = 3;
            Banc.Verifie("le pluriel s'accorde", EspacementRegardsRules.Bilan(b),
                         "3 cotes posees");

            b = new BilanEspacement { Posees = 2, Retirees = 1, DejaCotees = 1,
                                      SansLongueur = 1 };
            Banc.Verifie("plusieurs comptes", EspacementRegardsRules.Bilan(b),
                         "2 cotes posees · 1 ancienne retiree · 1 deja cotee"
                         + " · 1 sans longueur exploitable");

            Banc.Groupe("EspacementRegardsRules : pourquoi aucune portee");

            Banc.Verifie("des portees -> rien a expliquer",
                         EspacementRegardsRules.Explication(2, 5, 3), null);
            Banc.Verifie("aucun ouvrage -> FILEAU le dit deja",
                         EspacementRegardsRules.Explication(0, 0, 0), null);

            // Un plan de grilles et de caniveaux : le controle n'a pas d'objet, et le dire
            // evite de chercher.
            string g = EspacementRegardsRules.Explication(0, 4, 0);
            Banc.Verifie("aucun regard R", g != null && g.Contains("repere R"), true);

            // Des regards, mais pas relies : la cause la plus frequente est le sens.
            string s = EspacementRegardsRules.Explication(0, 4, 2);
            Banc.Verifie("des regards non relies", s.Contains("sens des traces"), true);
            Banc.Verifie("et les deux diagnostics different", g == s, false);
        }
    }
}
