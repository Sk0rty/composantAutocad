using System;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// La zone d'enrobage (`COTATION ENrobage`).
    ///
    /// F70-I §5.1.2.2.2 et F70 simpl. p.56, cites par regles_conception.md §5 : « lit de
    /// pose -> assise -> remblai lateral -> remblai initial = ZONE D'ENROBAGE ; puis
    /// remblai proprement dit ».
    ///
    /// Le referentiel ne chiffre que DEUX des quatre sous-zones. Mais l'assise et le
    /// remblai lateral entourent le tuyau, donc leur epaisseur verticale vaut le diametre :
    /// la hauteur TOTALE est connue meme si sa REPARTITION ne l'est pas.
    /// </summary>
    internal static class TestsEnrobage
    {
        internal static void Tout()
        {
            LaHauteur();
            LaSection();
            LeVolume();
            Verdicts();
            Lignes();
            CeQuiNestPasDit();
            Bilans();
        }

        private static void LaHauteur()
        {
            Banc.Groupe("EnrobageRules.HauteurM");

            // lit + diametre exterieur + remblai initial. Un 200 sur sol normal :
            // 0,10 + 0,20 + 0,15 = 0,45 m.
            Banc.Verifie("200 mm sur sol normal",
                         EnrobageRules.HauteurM(NatureSol.Normal, 200), 0.45);
            Banc.Verifie("et sur sol dur : 5 cm de plus",
                         EnrobageRules.HauteurM(NatureSol.Dur, 200), 0.50);
            Banc.Verifie("500 mm sur sol normal",
                         EnrobageRules.HauteurM(NatureSol.Normal, 500), 0.75);

            // Les deux constantes viennent d'ailleurs, et ne sont pas redeclarees : une
            // seule definition par valeur.
            Banc.Verifie("le lit vient de LitDePoseRules",
                         EnrobageRules.HauteurM(NatureSol.Normal, 1000)
                             - 1.0 - CouvertureRules.RemblaiInitialM,
                         LitDePoseRules.Epaisseur(NatureSol.Normal));
            Banc.Verifie("et le remblai initial de CouvertureRules",
                         CouvertureRules.RemblaiInitialM, 0.15);

            Banc.Verifie("diametre inconnu",
                         double.IsNaN(EnrobageRules.HauteurM(NatureSol.Normal, double.NaN)),
                         true);
            Banc.Verifie("diametre nul",
                         double.IsNaN(EnrobageRules.HauteurM(NatureSol.Normal, 0)), true);

            // La hauteur depasse TOUJOURS le diametre : c'est ce que les deux couches
            // ajoutent, de part et d'autre.
            foreach (double d in new double[] { 110, 200, 500, 1200 })
            {
                Banc.Verifie("la hauteur depasse le diametre (" + d + ")",
                             EnrobageRules.HauteurM(NatureSol.Normal, d) > d / 1000.0, true);
            }

            // Le collet est DECLARE mais pas utilise : le dire sans l'employer est le seul
            // moyen de ne pas laisser croire qu'on l'a verifie.
            Banc.Verifie("la seconde condition du remblai initial est declaree",
                         EnrobageRules.RemblaiInitialColletM, 0.10);
        }

        private static void LaSection()
        {
            Banc.Groupe("EnrobageRules.SectionM2");

            // Une tranchee de 0,70 m de large sur 0,45 m de haut fait 0,315 m2 ; un tuyau
            // de 200 en occupe pi x 0,1^2 = 0,0314 m2. Reste 0,2836 m2.
            double s = EnrobageRules.SectionM2(0.70, 0.45, 200);
            Banc.Verifie("la section brute moins le tuyau",
                         Math.Abs(s - (0.70 * 0.45 - Math.PI * 0.01)) < 1e-12, true);

            // LE POINT : le tuyau occupe cette place. L'oublier surestimerait le materiau.
            Banc.Verifie("le tuyau est bien retire", s < 0.70 * 0.45, true);
            Banc.Verifie("et de sa section exacte",
                         Math.Abs((0.70 * 0.45 - s) - Math.PI * 0.01) < 1e-12, true);

            // Un gros tuyau retire beaucoup : un 500 dans 1,30 x 0,75.
            double s500 = EnrobageRules.SectionM2(1.30, 0.75, 500);
            Banc.Verifie("un 500 retire pres de 0,2 m2",
                         Math.Abs((1.30 * 0.75 - s500) - Math.PI * 0.0625) < 1e-12, true);

            Banc.Verifie("largeur inconnue",
                         double.IsNaN(EnrobageRules.SectionM2(double.NaN, 0.45, 200)), true);
            Banc.Verifie("hauteur inconnue",
                         double.IsNaN(EnrobageRules.SectionM2(0.70, double.NaN, 200)), true);
            Banc.Verifie("diametre inconnu",
                         double.IsNaN(EnrobageRules.SectionM2(0.70, 0.45, double.NaN)), true);
            Banc.Verifie("largeur nulle",
                         double.IsNaN(EnrobageRules.SectionM2(0, 0.45, 200)), true);

            // Une section negative serait un non-sens a propager : zero plutot. Le cas ne
            // devrait pas arriver, la largeur du Tableau 11 depassant toujours le
            // diametre, mais le garde-fou existe.
            Banc.Verifie("section negative ramenee a zero",
                         EnrobageRules.SectionM2(0.20, 0.20, 500), 0.0);
        }

        private static void LeVolume()
        {
            Banc.Groupe("EnrobageRules.VolumeM3");

            double s = EnrobageRules.SectionM2(0.70, 0.45, 200);
            Banc.Verifie("la section par la longueur",
                         Math.Abs(EnrobageRules.VolumeM3(0.70, 0.45, 200, 50) - s * 50)
                             < 1e-9, true);

            // Un ordre de grandeur verifiable a la main : ~0,28 m2 sur 50 m font ~14 m3.
            double v = EnrobageRules.VolumeM3(0.70, 0.45, 200, 50);
            Banc.Verifie("14 m3 environ", v > 14.0 && v < 14.3, true);

            Banc.Verifie("longueur nulle", EnrobageRules.VolumeM3(0.70, 0.45, 200, 0), 0.0);
            Banc.Verifie("longueur inconnue",
                         double.IsNaN(EnrobageRules.VolumeM3(0.70, 0.45, 200, double.NaN)),
                         true);
            Banc.Verifie("longueur negative",
                         double.IsNaN(EnrobageRules.VolumeM3(0.70, 0.45, 200, -5)), true);
            Banc.Verifie("section inconnue",
                         double.IsNaN(EnrobageRules.VolumeM3(double.NaN, 0.45, 200, 50)),
                         true);

            // Le total est dit en clair, avec les deux precisions qui le rendent lisible.
            string t = EnrobageRules.Total(142.5);
            Banc.Verifie("le total est rendu", t.Contains("142.50 m3"), true);
            Banc.Verifie("la soustraction du tuyau est dite", t.Contains("MOINS celle du tuyau"),
                         true);
            Banc.Verifie("et la longueur developpee aussi", t.Contains("DEVELOPPEE"), true);
            Banc.Verifie("rien a fournir -> null", EnrobageRules.Total(0), null);
            Banc.Verifie("NaN -> null", EnrobageRules.Total(double.NaN), null);
        }

        private static void Verdicts()
        {
            Banc.Groupe("EnrobageRules.Juger");

            Banc.Verifie("en elevation", EnrobageRules.Juger(0.45, 0.80, false),
                         VerdictEnrobage.SansObjet);
            Banc.Verifie("hauteur inconnue",
                         EnrobageRules.Juger(double.NaN, 0.80, true),
                         VerdictEnrobage.Indeterminee);
            Banc.Verifie("couverture inconnue",
                         EnrobageRules.Juger(0.45, double.NaN, true),
                         VerdictEnrobage.Indeterminee);

            Banc.Verifie("le cas normal", EnrobageRules.Juger(0.45, 0.80, true),
                         VerdictEnrobage.Calcule);

            // LA seule condition verifiable du remblai initial : ses 0,15 m au-dessus de
            // la generatrice superieure.
            Banc.Verifie("0,15 m pile : le remblai tient",
                         EnrobageRules.Juger(0.45, 0.15, true), VerdictEnrobage.Calcule);
            Banc.Verifie("0,14 m : il ne tient plus",
                         EnrobageRules.Juger(0.45, 0.14, true),
                         VerdictEnrobage.RemblaiInsuffisant);
            Banc.Verifie("couverture nulle",
                         EnrobageRules.Juger(0.45, 0.0, true),
                         VerdictEnrobage.RemblaiInsuffisant);

            // LE TEMOIN : c'est exactement le constat que COTATION Couverture nomme
            // SousRemblaiInitial, et les deux lisent la meme constante.
            foreach (double couv in new double[] { 0.05, 0.10, 0.14 })
            {
                Banc.Verifie("accord avec COTATION Couverture (" + couv + ")",
                             EnrobageRules.Juger(0.45, couv, true)
                                 == VerdictEnrobage.RemblaiInsuffisant
                             && (CouvertureRules.Juger(couv, true)
                                     == VerdictCouverture.SousRemblaiInitial
                                 || CouvertureRules.Juger(couv, true)
                                     == VerdictCouverture.Decouverte),
                             true);
            }
            Banc.Verifie("et au-dessus du seuil, les deux sont d'accord aussi",
                         EnrobageRules.Juger(0.45, 0.20, true) == VerdictEnrobage.Calcule
                         && CouvertureRules.Juger(0.20, true)
                                != VerdictCouverture.SousRemblaiInitial,
                         true);

            foreach (VerdictEnrobage v in
                     (VerdictEnrobage[])Enum.GetValues(typeof(VerdictEnrobage)))
            {
                Banc.Verifie("le verdict " + v + " a un nom",
                             !string.IsNullOrEmpty(EnrobageRules.NomVerdict(v)), true);
            }
            Banc.Verifie("le cas normal n'a rien a expliquer",
                         EnrobageRules.Explication(VerdictEnrobage.Calcule), null);
            Banc.Verifie("le remblai insuffisant renvoie a Couverture",
                         EnrobageRules.Explication(VerdictEnrobage.RemblaiInsuffisant)
                             .Contains("COTATION Couverture"), true);
        }

        private static void Lignes()
        {
            Banc.Groupe("EnrobageRules.Ligne");

            Banc.Verifie("le cas normal",
                         EnrobageRules.Ligne("R1", 0.45, 14.18, VerdictEnrobage.Calcule,
                                              false),
                         "R1 · enrobage 0.45 m de haut, 14.18 m3");
            Banc.Verifie("majorant",
                         EnrobageRules.Ligne("R2", 0.45, 14.18, VerdictEnrobage.Calcule,
                                              true),
                         "R2 · enrobage 0.45 m de haut, 14.18 m3 (majorant)");
            Banc.Verifie("remblai insuffisant",
                         EnrobageRules.Ligne("R3", 0.45, 14.18,
                                              VerdictEnrobage.RemblaiInsuffisant, false),
                         "R3 · enrobage 0.45 m de haut, 14.18 m3"
                         + " · remblai initial insuffisant");

            // Un volume inconnu n'empeche pas de donner la hauteur : les deux ne viennent
            // pas des memes donnees.
            Banc.Verifie("sans volume",
                         EnrobageRules.Ligne("R4", 0.45, double.NaN,
                                              VerdictEnrobage.Calcule, false),
                         "R4 · enrobage 0.45 m de haut");

            Banc.Verifie("en elevation -> null",
                         EnrobageRules.Ligne("R5", 0.45, 1.0, VerdictEnrobage.SansObjet,
                                              false), null);
            Banc.Verifie("incalculable -> null",
                         EnrobageRules.Ligne("R5", double.NaN, 1.0,
                                              VerdictEnrobage.Indeterminee, false), null);
            Banc.Verifie("sans repere",
                         EnrobageRules.Ligne("", 0.45, 14.18, VerdictEnrobage.Calcule,
                                              false),
                         "enrobage 0.45 m de haut, 14.18 m3");

            // Le zero n'a pas de signe -- meme garde-fou qu'ailleurs.
            Banc.Verifie("le zero n'a pas de signe",
                         EnrobageRules.Ligne("R1", 0.45, -1e-12, VerdictEnrobage.Calcule,
                                              false).Contains("0.00 m3"), true);

            // Le plafond U+00FF du gabarit.
            foreach (VerdictEnrobage v in
                     (VerdictEnrobage[])Enum.GetValues(typeof(VerdictEnrobage)))
            {
                string x = EnrobageRules.Ligne("R1", 0.45, 14.18, v, true);
                if (x == null) continue;
                int maxi = 0;
                foreach (char c in x) if (c > maxi) maxi = c;
                Banc.Verifie("aucun caractere au-dela de U+00FF (" + v + ")", maxi <= 0xFF,
                             true);
            }
        }

        private static void CeQuiNestPasDit()
        {
            Banc.Groupe("EnrobageRules : ce qu'on ignore et ce qu'on deduit");

            // LA distinction qui fonde le calcul : la repartition est hors sources, le
            // total ne l'est pas.
            string r = EnrobageRules.Repartition;
            Banc.Verifie("les quatre sous-zones sont nommees",
                         r.Contains("lit de pose") && r.Contains("assise")
                         && r.Contains("remblai lateral") && r.Contains("remblai initial"),
                         true);
            Banc.Verifie("deux seulement sont chiffrees au referentiel",
                         r.Contains("que DEUX"), true);
            Banc.Verifie("l'epaisseur des deux autres vaut le diametre",
                         r.Contains("vaut le diametre"), true);
            Banc.Verifie("et la distinction est explicite",
                         r.Contains("ce qu'on ignore et ce qu'on peut deduire"), true);

            // DEUX choses hors de portee, et chacune est precise.
            string h = EnrobageRules.HorsControle;
            Banc.Verifie("le collet est nomme", h.Contains("COLLET"), true);
            Banc.Verifie("et la raison est une donnee de produit",
                         h.Contains("donnee de produit"), true);
            Banc.Verifie("le materiau manque", h.Contains("AUCUN MATERIAU"), true);

            // LE PARALLELE avec le grillage : la, l'unite manquait ; ici, la nature du
            // materiau. Dans les deux cas, multiplier serait fabriquer un chiffre.
            Banc.Verifie("le prix du sable est cite avec son unite",
                         h.Contains("110 EUR/m3") && h.Contains("AVEC son unite"), true);
            Banc.Verifie("le parallele avec le grillage est fait",
                         h.Contains("grillage c'est l'unite qui manquait"), true);
            Banc.Verifie("et la conclusion est la meme",
                         h.Contains("fabriquer un chiffre"), true);

            // POURQUOI RIEN N'EST DESSINE : la meme raison que pour le grillage.
            string d = EnrobageRules.PourquoiAucunDessin;
            Banc.Verifie("le grillage est cite comme precedent",
                         d.Contains("COTATION Grillage"), true);
            Banc.Verifie("Couverture est designe comme celui qui pose deja",
                         d.Contains("COTATION Couverture"), true);
            Banc.Verifie("et le verdict exact y est",
                         d.Contains("pas de remblai initial"), true);
        }

        private static void Bilans()
        {
            Banc.Groupe("EnrobageRules.Bilan");

            Banc.Verifie("null", EnrobageRules.Bilan(null), null);
            Banc.Verifie("aucune canalisation", EnrobageRules.Bilan(new BilanEnrobage()),
                         "Rien a relever : aucune canalisation du reseau.");
            Banc.Verifie("des canalisations, mais rien a dire",
                         EnrobageRules.Bilan(new BilanEnrobage { Examinees = 2 }),
                         "Rien a signaler.");

            BilanEnrobage b = new BilanEnrobage { Relevees = 1, Examinees = 1 };
            Banc.Verifie("une seule", EnrobageRules.Bilan(b), "1 zone relevee");
            b.Relevees = 8;
            Banc.Verifie("le pluriel s'accorde", EnrobageRules.Bilan(b), "8 zones relevees");

            b = new BilanEnrobage
            { Relevees = 4, RemblaiInsuffisant = 2, Indeterminees = 1, SansObjet = 3,
              Examinees = 10 };
            Banc.Verifie("plusieurs comptes", EnrobageRules.Bilan(b),
                         "4 zones relevees · 2 remblais initiaux insuffisants"
                         + " · 1 incalculable · 3 en elevation");

            // Le pluriel irregulier de « remblai initial insuffisant ».
            Banc.Verifie("un seul remblai insuffisant",
                         EnrobageRules.Bilan(new BilanEnrobage
                         { RemblaiInsuffisant = 1, Examinees = 1 }),
                         "1 remblai initial insuffisant");

            Banc.Groupe("EnrobageRules : pourquoi rien de releve");

            Banc.Verifie("des releves -> rien a expliquer",
                         EnrobageRules.Explication(3, 5, 5), null);

            string a = EnrobageRules.Explication(0, 0, 0);
            string e = EnrobageRules.Explication(0, 4, 0);
            string i = EnrobageRules.Explication(0, 4, 4);
            Banc.Verifie("aucune canalisation du reseau",
                         a.Contains("raccordee a deux ouvrages"), true);
            Banc.Verifie("toutes en elevation", e.Contains("en elevation"), true);
            Banc.Verifie("aucune zone calculable", i.Contains("FILEAU"), true);
            Banc.Verifie("les trois diagnostics sont distincts",
                         a != e && e != i && a != i, true);
        }
    }
}
