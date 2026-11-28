using System;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// Le grillage avertisseur (`COTATION Grillage`).
    ///
    /// F70-I §6.8.3.3 p.133, cite par regles_conception.md §5 : grillage avertisseur
    /// « pose a 0,30 m au-dessus de la generatrice superieure, conforme NF P 98-332 ».
    ///
    /// Ce passage ne DESSINE rien : la seule non-conformite qu'il pourrait poser est deja
    /// posee par COTATION Couverture, et la profondeur de pose est la couverture moins une
    /// constante.
    /// </summary>
    internal static class TestsGrillage
    {
        internal static void Tout()
        {
            LaProfondeur();
            Verdicts();
            Lignes();
            LeMetre();
            CeQuiNestPasDit();
            Bilans();
        }

        private static void LaProfondeur()
        {
            Banc.Groupe("GrillageRules.ProfondeurPose");

            // LA constante n'est pas redeclaree : c'est celle du controle de couverture.
            // Une seule definition, donc les deux passages ne peuvent pas se contredire.
            Banc.Verifie("la hauteur vient de CouvertureRules",
                         CouvertureRules.GrillageM, 0.30);

            // Une couverture de 0,80 m met le grillage a 0,50 m du sol.
            Banc.Verifie("couverture 0,80 m", GrillageRules.ProfondeurPose(0.80), 0.50);
            Banc.Verifie("couverture 1,20 m", GrillageRules.ProfondeurPose(1.20), 0.90);
            Banc.Verifie("couverture 0,30 m pile : le grillage affleure",
                         GrillageRules.ProfondeurPose(0.30), 0.0);

            // Le resultat peut etre negatif, et le calcul ne le cache pas : c'est au
            // verdict de dire ce que cela signifie.
            Banc.Verifie("couverture 0,20 m -> negatif",
                         GrillageRules.ProfondeurPose(0.20), -0.10);

            Banc.Verifie("couverture inconnue",
                         double.IsNaN(GrillageRules.ProfondeurPose(double.NaN)), true);
            Banc.Verifie("couverture infinie",
                         double.IsNaN(GrillageRules.ProfondeurPose(double.PositiveInfinity)),
                         true);

            // Le grillage est TOUJOURS moins profond que la generatrice superieure, de la
            // hauteur prescrite exactement.
            foreach (double couv in new double[] { 0.4, 0.8, 1.5, 3.0 })
            {
                Banc.Verifie("l'ecart vaut la hauteur prescrite (" + couv + ")",
                             couv - GrillageRules.ProfondeurPose(couv),
                             CouvertureRules.GrillageM);
            }

            Banc.Verifie("la norme du produit est citee", GrillageRules.Norme, "NF P 98-332");
        }

        private static void Verdicts()
        {
            Banc.Groupe("GrillageRules.Juger");

            // En elevation, pas de terre, donc pas de grillage.
            Banc.Verifie("en elevation", GrillageRules.Juger(1.20, false),
                         VerdictGrillage.SansObjet);
            Banc.Verifie("en elevation, couverture absurde",
                         GrillageRules.Juger(double.NaN, false), VerdictGrillage.SansObjet);

            Banc.Verifie("couverture inconnue", GrillageRules.Juger(double.NaN, true),
                         VerdictGrillage.Indeterminee);

            Banc.Verifie("le cas normal", GrillageRules.Juger(0.80, true),
                         VerdictGrillage.Pose);
            Banc.Verifie("juste au-dessus du seuil", GrillageRules.Juger(0.31, true),
                         VerdictGrillage.Pose);

            // A 0,30 m pile, le grillage affleurerait : il n'a pas sa place.
            Banc.Verifie("0,30 m pile : pas de place",
                         GrillageRules.Juger(0.30, true), VerdictGrillage.PasDePlace);
            Banc.Verifie("0,20 m", GrillageRules.Juger(0.20, true),
                         VerdictGrillage.PasDePlace);
            Banc.Verifie("couverture nulle", GrillageRules.Juger(0.0, true),
                         VerdictGrillage.PasDePlace);
            Banc.Verifie("couverture negative", GrillageRules.Juger(-0.10, true),
                         VerdictGrillage.PasDePlace);

            // LE TEMOIN qui compte : le cas « pas de place » est exactement celui que le
            // controle de couverture appelle SansGrillage. Les deux lisent la meme
            // constante, donc ils ne peuvent pas diverger.
            foreach (double couv in new double[] { 0.10, 0.20, 0.29 })
            {
                Banc.Verifie("accord avec COTATION Couverture (" + couv + ")",
                             GrillageRules.Juger(couv, true) == VerdictGrillage.PasDePlace
                             && (CouvertureRules.Juger(couv, true)
                                     == VerdictCouverture.SansGrillage
                                 || CouvertureRules.Juger(couv, true)
                                     == VerdictCouverture.SousRemblaiInitial
                                 || CouvertureRules.Juger(couv, true)
                                     == VerdictCouverture.Decouverte),
                             true);
            }
            Banc.Verifie("et au-dessus du seuil, les deux sont d'accord aussi",
                         GrillageRules.Juger(0.65, true) == VerdictGrillage.Pose
                         && CouvertureRules.Juger(0.65, true) != VerdictCouverture.SansGrillage,
                         true);

            foreach (VerdictGrillage v in
                     (VerdictGrillage[])Enum.GetValues(typeof(VerdictGrillage)))
            {
                Banc.Verifie("le verdict " + v + " a un nom",
                             !string.IsNullOrEmpty(GrillageRules.NomVerdict(v)), true);
            }
            Banc.Verifie("le cas normal n'a rien a expliquer",
                         GrillageRules.Explication(VerdictGrillage.Pose), null);
        }

        private static void Lignes()
        {
            Banc.Groupe("GrillageRules.Ligne");

            Banc.Verifie("le cas normal",
                         GrillageRules.Ligne("R1", 0.80, VerdictGrillage.Pose, false),
                         "R1 · grillage a 0.50 m");

            // Le (majorant) suit la couverture dont la profondeur est tiree : si elle
            // surestime, la profondeur de pose surestime d'autant.
            Banc.Verifie("majorant",
                         GrillageRules.Ligne("R2", 0.80, VerdictGrillage.Pose, true),
                         "R2 · grillage a 0.50 m (majorant)");

            Banc.Verifie("pas de place",
                         GrillageRules.Ligne("R3", 0.20, VerdictGrillage.PasDePlace, false),
                         "R3 · pas de place : couv. 0.20 m sous 0.3 m (F70-I)");

            Banc.Verifie("en elevation -> null",
                         GrillageRules.Ligne("R4", 1.0, VerdictGrillage.SansObjet, false),
                         null);
            Banc.Verifie("incalculable -> null",
                         GrillageRules.Ligne("R4", double.NaN,
                                              VerdictGrillage.Indeterminee, false), null);
            Banc.Verifie("sans repere",
                         GrillageRules.Ligne("", 0.80, VerdictGrillage.Pose, false),
                         "grillage a 0.50 m");

            // Une MESURE va au centimetre, un SEUIL s'ecrit en nombre rond : « 0.3 m » et
            // non « 0.30 m ».
            string t = GrillageRules.Ligne("R3", 0.20, VerdictGrillage.PasDePlace, false);
            Banc.Verifie("la mesure est au centimetre", t.Contains("0.20 m"), true);
            Banc.Verifie("le seuil est un nombre rond", t.Contains("0.3 m"), true);
            Banc.Verifie("et non 0.30 m", t.Contains("0.30 m"), false);

            // Le zero n'a pas de signe -- meme garde-fou qu'ailleurs.
            Banc.Verifie("le zero n'a pas de signe",
                         GrillageRules.Ligne("R1", 0.30 - 1e-12, VerdictGrillage.PasDePlace,
                                              false).Contains("couv. 0.30 m"), true);

            // Le plafond U+00FF du gabarit.
            foreach (VerdictGrillage v in
                     (VerdictGrillage[])Enum.GetValues(typeof(VerdictGrillage)))
            {
                string x = GrillageRules.Ligne("R1", 0.50, v, true);
                if (x == null) continue;
                int maxi = 0;
                foreach (char c in x) if (c > maxi) maxi = c;
                Banc.Verifie("aucun caractere au-dela de U+00FF (" + v + ")", maxi <= 0xFF,
                             true);
            }
        }

        private static void LeMetre()
        {
            Banc.Groupe("GrillageRules.Metre");

            string m = GrillageRules.Metre(142.5);
            Banc.Verifie("la longueur est rendue", m.Contains("142.50 m"), true);

            // Et elle est DEVELOPPEE : un collecteur courbe demande plus de grillage que
            // sa corde. C'est dit, sans quoi on croirait a une mesure a vol d'oiseau.
            Banc.Verifie("la longueur developpee est annoncee",
                         m.Contains("DEVELOPPEE"), true);
            Banc.Verifie("et la courbe est nommee", m.Contains("courbe"), true);

            Banc.Verifie("rien a poser -> null", GrillageRules.Metre(0), null);
            Banc.Verifie("negatif -> null", GrillageRules.Metre(-5), null);
            Banc.Verifie("NaN -> null", GrillageRules.Metre(double.NaN), null);
        }

        private static void CeQuiNestPasDit()
        {
            Banc.Groupe("GrillageRules : ce qui n'est PAS dit");

            // TROIS manques, et chacun est precis.
            string h = GrillageRules.HorsControle;
            Banc.Verifie("la conformite du produit n'est pas du dessin",
                         h.Contains("CONFORMITE"), true);
            Banc.Verifie("et la norme y est nommee", h.Contains("NF P 98-332"), true);

            // LA COULEUR : NF P 98-332 code les reseaux par couleur, mais le referentiel
            // AROD n'en reproduit pas la table. L'inventer serait sans autorite.
            Banc.Verifie("la couleur est declaree absente des sources",
                         h.Contains("COULEUR") && h.Contains("aucune source"), true);
            Banc.Verifie("et l'invention est explicitement ecartee",
                         h.Contains("sans autorite"), true);

            // LE COUT : prix_base.json porte bien 2 EUR, mais avec une unite NULLE. Sans
            // unite, multiplier serait fabriquer un chiffre.
            Banc.Verifie("le prix existe et est cite", h.Contains("2 EUR"), true);
            Banc.Verifie("son fichier est nomme", h.Contains("prix_base.json"), true);
            Banc.Verifie("l'unite manquante est le motif", h.Contains("unite NULLE"), true);
            Banc.Verifie("et les trois unites possibles sont enumerees",
                         h.Contains("metre lineaire") && h.Contains("metre carre")
                         && h.Contains("rouleau"), true);
            Banc.Verifie("la conclusion est nette", h.Contains("Le COUT"), true);

            // POURQUOI RIEN N'EST DESSINE : les deux raisons sont dites.
            string d = GrillageRules.PourquoiAucunDessin;
            Banc.Verifie("la premiere raison : Couverture le pose deja",
                         d.Contains("COTATION Couverture"), true);
            Banc.Verifie("et le verdict exact y est cite",
                         d.Contains("pas de grillage"), true);
            Banc.Verifie("la seconde raison : moins une constante",
                         d.Contains("MOINS UNE CONSTANTE"), true);
            Banc.Verifie("et c'est presente comme voulu, pas comme un manque",
                         d.Contains("c'est voulu"), true);
        }

        private static void Bilans()
        {
            Banc.Groupe("GrillageRules.Bilan");

            Banc.Verifie("null", GrillageRules.Bilan(null), null);
            Banc.Verifie("aucune canalisation", GrillageRules.Bilan(new BilanGrillage()),
                         "Rien a relever : aucune canalisation du reseau.");
            Banc.Verifie("des canalisations, mais rien a dire",
                         GrillageRules.Bilan(new BilanGrillage { Examinees = 2 }),
                         "Rien a signaler.");

            BilanGrillage b = new BilanGrillage { Relevees = 1, Examinees = 1 };
            Banc.Verifie("un seul", GrillageRules.Bilan(b), "1 grillage releve");
            b.Relevees = 7;
            Banc.Verifie("le pluriel s'accorde", GrillageRules.Bilan(b),
                         "7 grillages releves");

            b = new BilanGrillage
            { Relevees = 4, SansPlace = 2, Indeterminees = 1, SansObjet = 3, Examinees = 10 };
            Banc.Verifie("plusieurs comptes", GrillageRules.Bilan(b),
                         "4 grillages releves · 2 sans place · 1 incalculable"
                         + " · 3 en elevation");

            Banc.Groupe("GrillageRules : pourquoi rien de releve");

            Banc.Verifie("des releves -> rien a expliquer",
                         GrillageRules.Explication(3, 5, 5), null);

            string a = GrillageRules.Explication(0, 0, 0);
            string e = GrillageRules.Explication(0, 4, 0);
            string i = GrillageRules.Explication(0, 4, 4);
            Banc.Verifie("aucune canalisation du reseau",
                         a.Contains("raccordee a deux ouvrages"), true);
            Banc.Verifie("toutes en elevation", e.Contains("en elevation"), true);
            Banc.Verifie("aucune couverture calculable", i.Contains("FILEAU"), true);
            Banc.Verifie("les trois diagnostics sont distincts",
                         a != e && e != i && a != i, true);
        }
    }
}
