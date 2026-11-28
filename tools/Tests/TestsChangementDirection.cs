using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// Le controle des changements de direction (`COTATION Direction`).
    ///
    /// La REGLE est sourcee : CEREMA 2014 p.15-16, dans la phrase meme qui donne les 80 m
    /// -- « regard de visite tous les 80 m maxi (standard 50 m), regard a chaque
    /// changement de pente/direction ». Le SEUIL ne l'est pas : aucun texte depouille ne
    /// dit a partir de quel angle il y a changement de direction. D'ou un seuil demande,
    /// dont le defaut (15 deg) est le plus petit coude du catalogue AROD
    /// (bibliotheque_produits.json : PP/PVC enterre 15/30/45/87,5 deg).
    /// </summary>
    internal static class TestsChangementDirection
    {
        internal static void Tout()
        {
            Deviations();
            LesArcs();
            Seuils();
            Releves();
            Textes();
            Cles();
            Bilans();
        }

        private static List<double> Pts(params double[] v) { return new List<double>(v); }
        private static List<double> B(params double[] v) { return new List<double>(v); }

        /// <summary>Le bulge d'un arc dont l'angle balaye vaut <paramref name="deg"/>.</summary>
        private static double BulgeDe(double deg)
        {
            return Math.Tan(deg * Math.PI / 180.0 / 4.0);
        }

        private static void Deviations()
        {
            Banc.Groupe("ChangementDirectionRules.DeviationDeg");

            // Trois points alignes : aucun coude.
            Banc.Verifie("aligne",
                         ChangementDirectionRules.DeviationDeg(
                             Pts(0, 0, 10, 0, 20, 0), B(0, 0), 1), 0.0);

            // L'angle droit.
            Banc.Verifie("angle droit",
                         ChangementDirectionRules.DeviationDeg(
                             Pts(0, 0, 10, 0, 10, 10), B(0, 0), 1), 90.0);

            // Et dans l'autre sens : la deviation est toujours POSITIVE, c'est l'angle
            // dont le trace tourne, pas son signe.
            Banc.Verifie("angle droit a droite",
                         ChangementDirectionRules.DeviationDeg(
                             Pts(0, 0, 10, 0, 10, -10), B(0, 0), 1), 90.0);

            // 45 deg.
            Banc.Verifie("45 deg",
                         ChangementDirectionRules.DeviationDeg(
                             Pts(0, 0, 10, 0, 20, 10), B(0, 0), 1), 45.0);

            // Un demi-tour.
            Banc.Verifie("180 deg",
                         ChangementDirectionRules.DeviationDeg(
                             Pts(0, 0, 10, 0, 0, 0.0), B(0, 0), 1), 180.0);

            // Les cas ou il n'y a rien a calculer, et NaN plutot que zero : un zero
            // ferait passer un trace douteux pour un trace droit.
            Banc.Verifie("trace null",
                         double.IsNaN(ChangementDirectionRules.DeviationDeg(null, null, 1)),
                         true);
            Banc.Verifie("deux points seulement",
                         double.IsNaN(ChangementDirectionRules.DeviationDeg(
                             Pts(0, 0, 10, 0), B(0), 1)), true);
            Banc.Verifie("sommet de depart : pas interieur",
                         double.IsNaN(ChangementDirectionRules.DeviationDeg(
                             Pts(0, 0, 10, 0, 20, 0), B(0, 0), 0)), true);
            Banc.Verifie("sommet d'arrivee : pas interieur",
                         double.IsNaN(ChangementDirectionRules.DeviationDeg(
                             Pts(0, 0, 10, 0, 20, 0), B(0, 0), 2)), true);
            Banc.Verifie("sommet negatif",
                         double.IsNaN(ChangementDirectionRules.DeviationDeg(
                             Pts(0, 0, 10, 0, 20, 0), B(0, 0), -1)), true);

            // Un segment de longueur nulle n'a pas de direction : NaN, pas zero.
            Banc.Verifie("sommet double",
                         double.IsNaN(ChangementDirectionRules.DeviationDeg(
                             Pts(0, 0, 0, 0, 10, 0), B(0, 0), 1)), true);
            Banc.Verifie("sommet double apres",
                         double.IsNaN(ChangementDirectionRules.DeviationDeg(
                             Pts(0, 0, 10, 0, 10, 0), B(0, 0), 1)), true);

            // Des bulges absents ou aberrants valent zero : un arc dont le bulge est NaN
            // est un segment droit, pas une erreur qui propage.
            Banc.Verifie("bulges null",
                         ChangementDirectionRules.DeviationDeg(
                             Pts(0, 0, 10, 0, 10, 10), null, 1), 90.0);
            Banc.Verifie("bulge NaN -> droit",
                         ChangementDirectionRules.DeviationDeg(
                             Pts(0, 0, 10, 0, 10, 10), B(double.NaN, double.NaN), 1), 90.0);
        }

        private static void LesArcs()
        {
            Banc.Groupe("ChangementDirectionRules : les arcs");

            // LE point du controle. Un arc de 90 deg de (0,0) a (10,10) : sa corde est a
            // 45 deg, sa tangente de sortie a 45 + 45 = 90 deg, donc vers le haut.
            double b90 = BulgeDe(90);

            // Prolonge par un segment VERTICAL, le raccordement est TANGENT : zero. Une
            // courbe lisse n'est pas un coude.
            Banc.Verifie("arc puis droite tangente -> aucun coude",
                         ChangementDirectionRules.DeviationDeg(
                             Pts(0, 0, 10, 10, 10, 20), B(b90, 0), 1), 0.0);

            // Prolonge par un segment dans la direction de la CORDE, il y a bien un coude
            // de 45 deg. C'est le temoin que les arcs sont pris en compte : comparer les
            // directions de corde donnerait zero ici, et manquerait le coude.
            double devCorde = ChangementDirectionRules.DeviationDeg(
                Pts(0, 0, 10, 10, 20, 20), B(b90, 0), 1);
            Banc.Verifie("arc puis droite dans l'axe de la corde -> 45 deg", devCorde, 45.0);
            Banc.Verifie("  et la corde seule aurait dit zero",
                         ChangementDirectionRules.DeviationDeg(
                             Pts(0, 0, 10, 10, 20, 20), B(0, 0), 1), 0.0);

            // Deux arcs sur la MEME corde (45 deg), et le resultat est contre-intuitif :
            // ce sont ceux de sens OPPOSE qui se raccordent tangentiellement. Le premier
            // arrive cap au nord (tangente 90) ; pour rejoindre (20,20), qui est au
            // nord-EST, le second doit revenir vers la droite, donc tourner en sens
            // inverse. Le banc a corrige l'intuition inverse.
            Banc.Verifie("arc puis contre-arc, meme corde -> raccordement tangent",
                         ChangementDirectionRules.DeviationDeg(
                             Pts(0, 0, 10, 10, 20, 20), B(b90, -b90), 1), 0.0);

            // Deux arcs de MEME sens sur la meme corde forment donc un vrai coude : le
            // premier arrive a 90 deg, le second repart a 45 - 45 = 0 deg.
            Banc.Verifie("deux arcs de meme sens, meme corde -> coude de 90 deg",
                         ChangementDirectionRules.DeviationDeg(
                             Pts(0, 0, 10, 10, 20, 20), B(b90, b90), 1), 90.0);

            // Un arc faible ne cree pas de coude artificiel : un arc de 2 deg prolonge
            // tangentiellement reste a zero.
            double b2 = BulgeDe(2);
            Banc.Verifie("arc de 2 deg, prolonge tangent",
                         Math.Abs(ChangementDirectionRules.DeviationDeg(
                             Pts(0, 0, 10, 0.17455, 20, 0.69809), B(b2, b2), 1)) < 0.01,
                         true);
        }

        private static void Seuils()
        {
            Banc.Groupe("ChangementDirectionRules.SeuilValide");

            // Le defaut a une origine tracable : le plus petit coude du catalogue AROD.
            Banc.Verifie("le defaut est 15 deg", ChangementDirectionRules.SeuilDefautDeg, 15.0);
            Banc.Verifie("NaN retombe sur le defaut",
                         ChangementDirectionRules.SeuilValide(double.NaN), 15.0);
            Banc.Verifie("l'infini aussi",
                         ChangementDirectionRules.SeuilValide(double.PositiveInfinity), 15.0);

            // Les bornes : sous 1 deg tout trace serait un coude, au-dela de 180 rien n'en
            // serait un.
            Banc.Verifie("trop petit -> 1 deg", ChangementDirectionRules.SeuilValide(0.1), 1.0);
            Banc.Verifie("negatif -> 1 deg", ChangementDirectionRules.SeuilValide(-5), 1.0);
            Banc.Verifie("trop grand -> 180 deg",
                         ChangementDirectionRules.SeuilValide(500), 180.0);
            Banc.Verifie("une valeur utile passe",
                         ChangementDirectionRules.SeuilValide(45), 45.0);
            Banc.Verifie("les bornes sont ordonnees",
                         ChangementDirectionRules.SeuilMinDeg
                             < ChangementDirectionRules.SeuilDefautDeg
                         && ChangementDirectionRules.SeuilDefautDeg
                             < ChangementDirectionRules.SeuilMaxDeg,
                         true);

            // L'origine du seuil est DITE, et elle ne cite le catalogue que quand c'est
            // bien le defaut qui est en vigueur.
            string o15 = ChangementDirectionRules.OrigineSeuil(15);
            Banc.Verifie("le defaut cite le catalogue",
                         o15.Contains("bibliotheque_produits.json"), true);
            Banc.Verifie("et dit que ce n'est pas une norme",
                         o15.Contains("pas une norme"), true);
            string o45 = ChangementDirectionRules.OrigineSeuil(45);
            Banc.Verifie("un autre seuil ne cite pas le catalogue",
                         o45.Contains("bibliotheque_produits.json"), false);
            Banc.Verifie("mais rappelle que la regle est sourcee et pas le seuil",
                         o45.Contains("CEREMA") && o45.Contains("PAS le seuil"), true);
        }

        private static void Releves()
        {
            Banc.Groupe("ChangementDirectionRules.Coudes");

            int ind;

            // Deux coudes sur un meme trace, dans l'ordre des sommets.
            List<Coude> c = ChangementDirectionRules.Coudes(
                Pts(0, 0, 10, 0, 10, 10, 20, 10), B(0, 0, 0), 15, out ind);
            Banc.Verifie("deux coudes", c.Count, 2);
            Banc.Verifie("  le premier sommet", c[0].Sommet, 1);
            Banc.Verifie("  sa position x", c[0].X, 10.0);
            Banc.Verifie("  sa position y", c[0].Y, 0.0);
            Banc.Verifie("  sa deviation", c[0].DeviationDeg, 90.0);
            Banc.Verifie("  le second sommet", c[1].Sommet, 2);
            Banc.Verifie("  aucun indetermine", ind, 0);

            // Le seuil filtre. Un coude de 45 deg passe a 15 et a 45, pas a 46.
            Banc.Verifie("45 deg au seuil de 15",
                         ChangementDirectionRules.Coudes(
                             Pts(0, 0, 10, 0, 20, 10), B(0, 0), 15, out ind).Count, 1);
            Banc.Verifie("45 deg au seuil de 45 : la borne est comprise",
                         ChangementDirectionRules.Coudes(
                             Pts(0, 0, 10, 0, 20, 10), B(0, 0), 45, out ind).Count, 1);
            Banc.Verifie("45 deg au seuil de 46 : ecarte",
                         ChangementDirectionRules.Coudes(
                             Pts(0, 0, 10, 0, 20, 10), B(0, 0), 46, out ind).Count, 0);

            // Un trace droit n'a aucun coude, quel que soit le seuil.
            Banc.Verifie("trace droit",
                         ChangementDirectionRules.Coudes(
                             Pts(0, 0, 10, 0, 20, 0, 30, 0), B(0, 0, 0), 1, out ind).Count, 0);

            // Les sommets indetermines sont COMPTES : les taire ferait passer un trace
            // douteux pour un trace propre.
            ChangementDirectionRules.Coudes(
                Pts(0, 0, 10, 0, 10, 0, 20, 10), B(0, 0, 0), 15, out ind);
            Banc.Verifie("un sommet double est compte indetermine", ind >= 1, true);

            // Un seuil absurde retombe sur le defaut, et le releve reste coherent.
            Banc.Verifie("seuil NaN -> defaut de 15",
                         ChangementDirectionRules.Coudes(
                             Pts(0, 0, 10, 0, 20, 10), B(0, 0), double.NaN, out ind).Count, 1);

            Banc.Verifie("trace null",
                         ChangementDirectionRules.Coudes(null, null, 15, out ind).Count, 0);
            Banc.Verifie("deux points : aucun sommet interieur",
                         ChangementDirectionRules.Coudes(
                             Pts(0, 0, 10, 0), B(0), 15, out ind).Count, 0);
        }

        private static void Textes()
        {
            Banc.Groupe("ChangementDirectionRules.Texte");

            Coude c = new Coude { Sommet = 1, X = 10, Y = 0, DeviationDeg = 90 };

            // Un coude conforme ne recoit AUCUNE annotation : c'est un controle, et un
            // plan couvert de mentions « conforme » ne se lit plus.
            Banc.Verifie("avec regard -> null",
                         ChangementDirectionRules.Texte(c, VerdictCoude.AvecRegard, "R1"),
                         null);

            Banc.Verifie("sans ouvrage",
                         ChangementDirectionRules.Texte(c, VerdictCoude.SansOuvrage, null),
                         "coude 90° · aucun regard (CEREMA 2014)");
            Banc.Verifie("un ouvrage qui n'est pas un regard",
                         ChangementDirectionRules.Texte(c, VerdictCoude.OuvrageNonRegard, "G1"),
                         "coude 90° · G1 n'est pas un regard de visite");
            Banc.Verifie("ouvrage sans nom",
                         ChangementDirectionRules.Texte(c, VerdictCoude.OuvrageNonRegard, ""),
                         "coude 90° · ouvrage n'est pas un regard de visite");
            Banc.Verifie("coude null", ChangementDirectionRules.Texte(
                             null, VerdictCoude.SansOuvrage, null), null);

            // Au dixieme quand il le faut, entier sinon.
            Banc.Verifie("au dixieme",
                         ChangementDirectionRules.Texte(
                             new Coude { DeviationDeg = 87.5 }, VerdictCoude.SansOuvrage, null)
                             .StartsWith("coude 87.5°", StringComparison.Ordinal),
                         true);

            // Le signe degre (U+00B0) est dans le gabarit, contrairement au Delta des
            // cotes : le plafond U+00FF est respecte.
            foreach (VerdictCoude v in (VerdictCoude[])Enum.GetValues(typeof(VerdictCoude)))
            {
                string t = ChangementDirectionRules.Texte(c, v, "G1");
                if (t == null) continue;
                int maxi = 0;
                foreach (char ch in t) if (ch > maxi) maxi = ch;
                Banc.Verifie("aucun caractere au-dela de U+00FF (" + v + ")", maxi <= 0xFF, true);
                Banc.Verifie("  et le signe degre y est", t.Contains("°"), true);
            }

            // Chaque verdict a un nom ; seuls les non-conformes s'expliquent.
            foreach (VerdictCoude v in (VerdictCoude[])Enum.GetValues(typeof(VerdictCoude)))
            {
                Banc.Verifie("le verdict " + v + " a un nom",
                             !string.IsNullOrEmpty(ChangementDirectionRules.NomVerdict(v)), true);
            }
            Banc.Verifie("sans ouvrage : ni inspectable ni curable",
                         ChangementDirectionRules.Explication(VerdictCoude.SansOuvrage)
                             .Contains("curable"), true);
            Banc.Verifie("l'ambiguite du texte CEREMA est dite",
                         ChangementDirectionRules.Explication(VerdictCoude.OuvrageNonRegard)
                             .Contains("ambigue"), true);
            Banc.Verifie("avec regard : rien a expliquer",
                         ChangementDirectionRules.Explication(VerdictCoude.AvecRegard), null);

            // Le changement de PENTE est situe, et il l'est maintenant par son propre
            // mode : j'avais d'abord ecrit qu'une lecture du reseau suffisait, ce qui
            // etait incomplet -- une pente qui change sur une grille laisse le reseau
            // correctement raccorde.
            Banc.Verifie("le changement de pente renvoie a son mode",
                         ChangementDirectionRules.HorsControle.Contains("Rupture"), true);
            Banc.Verifie("et le cas que le reseau ne voit pas est nomme",
                         ChangementDirectionRules.HorsControle.Contains("grille"), true);
        }

        private static void Cles()
        {
            Banc.Groupe("ChangementDirectionRules.Cle");

            Banc.Verifie("handle et rang", ChangementDirectionRules.Cle("1A", 3), "1A#3");
            Banc.Verifie("deux sommets d'une meme polyligne diffèrent",
                         ChangementDirectionRules.Cle("1A", 1)
                             == ChangementDirectionRules.Cle("1A", 2), false);
            Banc.Verifie("handle vide -> null", ChangementDirectionRules.Cle("  ", 1), null);
            Banc.Verifie("handle null -> null", ChangementDirectionRules.Cle(null, 1), null);
            Banc.Verifie("sommet negatif -> null", ChangementDirectionRules.Cle("1A", -1), null);
            Banc.Verifie("sommet zero accepte", ChangementDirectionRules.Cle("1A", 0), "1A#0");
        }

        private static void Bilans()
        {
            Banc.Groupe("ChangementDirectionRules.Bilan");

            Banc.Verifie("null", ChangementDirectionRules.Bilan(null), null);

            // Aucun coude releve et aucun coude signale : deux messages differents, parce
            // que ce ne sont pas deux situations identiques.
            Banc.Verifie("aucun coude releve",
                         ChangementDirectionRules.Bilan(new BilanCoude()),
                         "Aucun changement de direction au-dela du seuil.");
            Banc.Verifie("des coudes releves, mais rien a signaler",
                         ChangementDirectionRules.Bilan(new BilanCoude { Releves = 3 }),
                         "Rien a signaler.");

            BilanCoude b = new BilanCoude { Posees = 1, Releves = 1 };
            Banc.Verifie("un seul", ChangementDirectionRules.Bilan(b), "1 coude signale");
            b.Posees = 4;
            Banc.Verifie("le pluriel s'accorde", ChangementDirectionRules.Bilan(b),
                         "4 coudes signales");

            b = new BilanCoude { Posees = 2, Conformes = 3, Indeterminees = 1, Releves = 5 };
            Banc.Verifie("plusieurs comptes", ChangementDirectionRules.Bilan(b),
                         "2 coudes signales · 3 coudes avec regard"
                         + " · 1 sommet indetermine");

            Banc.Groupe("ChangementDirectionRules : pourquoi aucun coude");

            Banc.Verifie("des coudes -> rien a expliquer",
                         ChangementDirectionRules.Explication(2, 5, 15), null);

            // Aucune canalisation portant des donnees : ce n'est pas un plan sans coude,
            // c'est un plan que l'extension n'a pas trace.
            string a = ChangementDirectionRules.Explication(0, 0, 15);
            Banc.Verifie("aucune canalisation", a.Contains("CANALISATION"), true);

            // Des canalisations mais aucun coude : le seuil est nomme, et on dit qu'un
            // seuil plus bas en revelerait davantage.
            string d = ChangementDirectionRules.Explication(0, 4, 45);
            Banc.Verifie("le seuil applique est nomme", d.Contains("45"), true);
            Banc.Verifie("et l'effet d'un seuil plus bas est dit",
                         d.Contains("plus bas"), true);
            Banc.Verifie("les deux diagnostics different", a == d, false);
        }
    }
}
