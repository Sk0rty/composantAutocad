using AutoCADExtensions.Modules.Batiment;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Un changement de direction relevé sur un tracé.</summary>
    public sealed class Coude
    {
        /// <summary>Rang du sommet sur la polyligne (toujours un sommet INTÉRIEUR).</summary>
        public int Sommet;
        /// <summary>Position du sommet.</summary>
        public double X;
        /// <summary>Position du sommet.</summary>
        public double Y;
        /// <summary>Déviation en degrés, toujours positive : l'angle dont le tracé tourne.</summary>
        public double DeviationDeg;
    }

    /// <summary>Ce qu'on trouve, ou non, au sommet d'un coude.</summary>
    public enum VerdictCoude
    {
        /// <summary>Un regard de visite est au sommet : la règle est tenue.</summary>
        AvecRegard,
        /// <summary>Un ouvrage est là, mais ce n'est pas un regard de visite.</summary>
        OuvrageNonRegard,
        /// <summary>Aucun ouvrage au sommet.</summary>
        SansOuvrage
    }

    /// <summary>Ce qu'un contrôle des changements de direction a trouvé et fait.</summary>
    public sealed class BilanCoude
    {
        /// <summary>Annotations posées.</summary>
        public int Posees;
        /// <summary>Coudes qui en portaient déjà une, et qu'on a laissés.</summary>
        public int DejaSignales;
        /// <summary>Anciennes annotations retirées avant d'en reposer une.</summary>
        public int Retirees;
        /// <summary>Coudes conformes : un regard est au sommet, rien à signaler.</summary>
        public int Conformes;
        /// <summary>Coudes relevés en tout, seuil appliqué.</summary>
        public int Releves;
        /// <summary>Sommets dont la déviation n'a pas pu être calculée.</summary>
        public int Indeterminees;
    }

    /// <summary>
    /// Le contrôle des changements de direction sans regard.
    ///
    /// **La règle, et sa source.** CEREMA 2014 p. 15-16, dans la même phrase qui donne les
    /// 80 m : « regard de visite tous les 80 m maxi (standard 50 m), **regard à chaque
    /// changement de pente/direction** ».
    ///
    /// **Le seuil n'est PAS dans les sources.** Les textes dépouillés ne disent nulle part
    /// à partir de quel angle il y a « changement de direction » — et la question n'est pas
    /// rhétorique : un collecteur courbe change de direction continûment sans qu'aucun
    /// coude existe. Deux conséquences, assumées :
    ///
    /// 1. **le seuil est demandé**, pas imposé. L'opérateur le règle selon son CCTP ;
    /// 2. **le défaut vaut 15°**, et il a une origine traçable : c'est le **plus petit
    ///    coude du catalogue AROD**. `bibliotheque_produits.json` du dépôt
    ///    `arod-ecosystem` liste, pour le PP/PVC enterré, « coudes 15/30/45/87,5° », et
    ///    pour la fonte de bâtiment « coudes 22/45/68/88° ». Sous 15°, **aucune pièce
    ///    n'existe** : une déviation plus petite n'est pas un coude posé, c'est un tracé
    ///    approximatif ou une courbe à grand rayon.
    ///
    /// Ce défaut est donc une **convention de la commande fondée sur un catalogue**, et non
    /// un seuil normatif. Le dire est la seule façon honnête de rendre ce contrôle
    /// utilisable : la règle est sourcée, le seuil ne l'est pas, et les deux ne doivent pas
    /// être confondus.
    ///
    /// **La déviation tient compte des arcs.** Elle est mesurée entre la tangente de
    /// SORTIE du segment qui précède et la tangente d'ENTRÉE de celui qui suit
    /// (`MurArc.TangenteFin` et `MurArc.TangenteDebut`). Un raccordement tangent
    /// arc-droite donne donc **zéro** : une courbe lisse n'est pas un coude, et c'est tout
    /// l'intérêt de ne pas comparer de simples directions de corde.
    ///
    /// **Seuls les sommets INTÉRIEURS sont examinés.** Un angle entre deux canalisations
    /// distinctes n'est pas un sommet : si leur jonction ne porte pas d'ouvrage,
    /// `ReseauLecture` la signale déjà comme « canalisation non raccordée ».
    ///
    /// **Et le changement de PENTE ?** La même phrase CEREMA le demande aussi, et il a son
    /// propre passage : <see cref="RupturePenteRules"/>, `COTATION Rupture`.
    ///
    /// J'avais d'abord soutenu qu'il n'en avait pas besoin — un changement de pente étant
    /// forcément une frontière entre deux polylignes, et une frontière sans ouvrage étant
    /// déjà rapportée comme « canalisation non raccordée ». C'était **incomplet** : une
    /// jonction peut porter un ouvrage qui n'est pas un regard de visite, auquel cas le
    /// réseau est correctement raccordé et rien ne le dit.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class ChangementDirectionRules
    {
        /// <summary>
        /// Seuil par défaut : **15°**, le plus petit coude du catalogue AROD
        /// (`bibliotheque_produits.json`, PP/PVC enterré : 15/30/45/87,5°).
        ///
        /// Convention de la commande fondée sur un catalogue, **pas un seuil normatif** :
        /// aucune source dépouillée ne donne l'angle à partir duquel un regard devient
        /// exigible.
        /// </summary>
        public const double SeuilDefautDeg = 15.0;

        /// <summary>Seuil minimal acceptable : 1°. En dessous, tout tracé serait un coude.</summary>
        public const double SeuilMinDeg = 1.0;

        /// <summary>Seuil maximal acceptable : 180°, un demi-tour.</summary>
        public const double SeuilMaxDeg = 180.0;

        /// <summary>
        /// La déviation du tracé au sommet intérieur donné, en degrés, toujours positive.
        ///
        /// Mesurée entre la tangente de SORTIE du segment précédent et celle d'ENTRÉE du
        /// suivant : un raccordement tangent rend zéro, même entre un arc et une droite.
        /// NaN quand le sommet n'est pas intérieur, que le tracé est inexploitable ou qu'un
        /// segment est de longueur nulle — un segment sans longueur n'a pas de direction.
        /// </summary>
        public static double DeviationDeg(IList<double> tracePlat, IList<double> bulges,
                                          int sommet)
        {
            if (tracePlat == null) return double.NaN;
            int n = tracePlat.Count / 2;
            if (n < 3) return double.NaN;
            if (sommet < 1 || sommet > n - 2) return double.NaN;

            double ax = tracePlat[2 * (sommet - 1)], ay = tracePlat[2 * (sommet - 1) + 1];
            double bx = tracePlat[2 * sommet], by = tracePlat[2 * sommet + 1];
            double cx = tracePlat[2 * (sommet + 1)], cy = tracePlat[2 * (sommet + 1) + 1];

            if (Confondus(ax, ay, bx, by) || Confondus(bx, by, cx, cy)) return double.NaN;

            double bAvant = Bulge(bulges, sommet - 1);
            double bApres = Bulge(bulges, sommet);

            double entrant = MurArc.TangenteFin(ax, ay, bx, by, bAvant);
            double sortant = MurArc.TangenteDebut(bx, by, cx, cy, bApres);

            double d = MurArc.NormAngle(sortant - entrant);
            if (double.IsNaN(d) || double.IsInfinity(d)) return double.NaN;
            return Math.Abs(d) * 180.0 / Math.PI;
        }

        /// <summary>
        /// Les changements de direction d'un tracé qui atteignent le seuil, dans l'ordre
        /// des sommets.
        ///
        /// <paramref name="indeterminees"/> compte les sommets dont la déviation n'a pas pu
        /// être calculée : les taire ferait passer un tracé douteux pour un tracé propre.
        /// </summary>
        public static List<Coude> Coudes(IList<double> tracePlat, IList<double> bulges,
                                         double seuilDeg, out int indeterminees)
        {
            indeterminees = 0;
            List<Coude> sortie = new List<Coude>();
            if (tracePlat == null) return sortie;

            double seuil = SeuilValide(seuilDeg);
            int n = tracePlat.Count / 2;

            for (int i = 1; i <= n - 2; i++)
            {
                double dev = DeviationDeg(tracePlat, bulges, i);
                if (double.IsNaN(dev)) { indeterminees++; continue; }
                if (dev < seuil - Eps) continue;

                sortie.Add(new Coude
                {
                    Sommet = i,
                    X = tracePlat[2 * i],
                    Y = tracePlat[2 * i + 1],
                    DeviationDeg = dev
                });
            }
            return sortie;
        }

        /// <summary>
        /// Le seuil ramené dans ses bornes. Un seuil hors bornes ou absurde retombe sur le
        /// défaut plutôt que de rendre le contrôle muet ou bavard à l'extrême.
        /// </summary>
        public static double SeuilValide(double seuilDeg)
        {
            if (double.IsNaN(seuilDeg) || double.IsInfinity(seuilDeg)) return SeuilDefautDeg;
            if (seuilDeg < SeuilMinDeg) return SeuilMinDeg;
            if (seuilDeg > SeuilMaxDeg) return SeuilMaxDeg;
            return seuilDeg;
        }

        /// <summary>
        /// Le texte de l'annotation, ou **null** quand il n'y a rien à signaler.
        ///
        /// Un coude qui porte son regard ne reçoit **aucune** annotation : c'est un
        /// contrôle, et un plan couvert de mentions « conforme » ne se lit plus. Le compte
        /// des conformes va en console.
        ///
        /// Le degré s'écrit avec son signe `°` (U+00B0) : il est dans le gabarit, qui ne
        /// porte aucun caractère au-delà de U+00FF — contrairement au `Δ` des cotes.
        /// </summary>
        public static string Texte(Coude c, VerdictCoude verdict, string ouvrage)
        {
            if (c == null || verdict == VerdictCoude.AvecRegard) return null;

            string t = "coude " + Nombre(c.DeviationDeg) + "°";
            if (verdict == VerdictCoude.SansOuvrage)
                return t + " " + Separateur + " aucun regard (CEREMA 2014)";

            string nom = (ouvrage ?? string.Empty).Trim();
            return t + " " + Separateur + " "
                 + (nom.Length == 0 ? "ouvrage" : nom)
                 + " n'est pas un regard de visite";
        }

        /// <summary>
        /// Ce que le verdict signifie, en clair, pour la console. Null quand il n'y a rien
        /// à dire.
        /// </summary>
        public static string Explication(VerdictCoude verdict)
        {
            switch (verdict)
            {
                case VerdictCoude.SansOuvrage:
                    return "CEREMA 2014 p.15-16 demande un regard a CHAQUE changement de"
                         + " direction : sans regard au coude, le troncon n'est ni"
                         + " inspectable ni curable au-dela.";
                case VerdictCoude.OuvrageNonRegard:
                    return "Un ouvrage est bien au sommet, mais ce n'est pas un regard de"
                         + " VISITE. La phrase CEREMA dit « regard » sans repeter"
                         + " « de visite » : l'exigence exacte est ambigue, et c'est"
                         + " pourquoi ce cas est compte a part plutot que declare non"
                         + " conforme.";
                default:
                    return null;
            }
        }

        /// <summary>
        /// D'où vient le seuil, dit à chaque passage parce que c'est la limite du contrôle.
        /// </summary>
        public static string OrigineSeuil(double seuilDeg)
        {
            double s = SeuilValide(seuilDeg);
            string t = "Seuil de " + Nombre(s) + " deg. La REGLE est sourcee (CEREMA 2014"
                     + " p.15-16) mais PAS le seuil : aucun texte depouille ne dit a partir"
                     + " de quel angle il y a changement de direction.";
            if (Math.Abs(s - SeuilDefautDeg) < Eps)
            {
                t += " Le defaut de " + Nombre(SeuilDefautDeg) + " deg est le plus petit"
                   + " coude du catalogue AROD (bibliotheque_produits.json : PP/PVC enterre"
                   + " 15/30/45/87,5 deg ; fonte batiment 22/45/68/88 deg) -- sous 15 deg,"
                   + " aucune piece n'existe. C'est une convention de la commande fondee"
                   + " sur un catalogue, pas une norme.";
            }
            return t;
        }

        /// <summary>Ce que ce passage ne contrôle pas, dit plutôt que laissé croire.</summary>
        public const string HorsControle =
            "Le changement de PENTE, que la meme phrase CEREMA demande aussi, est controle"
            + " par COTATION Rupture -- y compris le cas qu'une lecture du reseau ne voit"
            + " pas : une pente qui change sur une grille ou un te, ou les canalisations"
            + " sont pourtant correctement raccordees.";

        /// <summary>Libellé court d'un verdict, pour un relevé en console.</summary>
        public static string NomVerdict(VerdictCoude verdict)
        {
            switch (verdict)
            {
                case VerdictCoude.AvecRegard: return "coude(s) avec regard";
                case VerdictCoude.OuvrageNonRegard: return "coude(s) sur un ouvrage qui n'est pas un regard";
                case VerdictCoude.SansOuvrage: return "coude(s) SANS regard";
                default: return null;
            }
        }

        /// <summary>
        /// La clé d'un coude, pour le retrouver d'un passage à l'autre : le handle de sa
        /// polyligne et le rang du sommet.
        ///
        /// Le rang et non la position : un sommet déplacé reste le même sommet, et
        /// l'annotation doit suivre. Un sommet INSÉRÉ décale les suivants et déplace donc
        /// leurs annotations d'un rang — conséquence assumée, parce que l'alternative
        /// (la position) perdrait le lien au premier déplacement, qui est bien plus
        /// fréquent qu'une insertion.
        /// </summary>
        public static string Cle(string handle, int sommet)
        {
            if (string.IsNullOrWhiteSpace(handle)) return null;
            if (sommet < 0) return null;
            return handle.Trim() + "#" + sommet.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Le bilan en clair. Ne mentionne que ce qui est arrivé.
        /// </summary>
        public static string Bilan(BilanCoude b)
        {
            if (b == null) return null;

            List<string> parts = new List<string>();
            if (b.Posees > 0) parts.Add(Compte(b.Posees, "coude signale", "coudes signales"));
            if (b.Retirees > 0)
                parts.Add(Compte(b.Retirees, "ancienne retiree", "anciennes retirees"));
            if (b.DejaSignales > 0)
                parts.Add(Compte(b.DejaSignales, "deja signale", "deja signales"));
            if (b.Conformes > 0)
                parts.Add(Compte(b.Conformes, "coude avec regard", "coudes avec regard"));
            if (b.Indeterminees > 0)
                parts.Add(Compte(b.Indeterminees, "sommet indetermine", "sommets indetermines"));

            if (parts.Count == 0)
            {
                return b.Releves == 0
                    ? "Aucun changement de direction au-dela du seuil."
                    : "Rien a signaler.";
            }
            return string.Join(" " + Separateur + " ", parts.ToArray());
        }

        /// <summary>
        /// Pourquoi aucun coude n'a été relevé, quand c'est le cas. Null sinon.
        ///
        /// Un plan sans coude au-delà du seuil est un bon plan, mais ce peut aussi être un
        /// plan sans canalisation tracée par l'extension — et les deux ne se confondent
        /// pas.
        /// </summary>
        public static string Explication(int releves, int canalisations, double seuilDeg)
        {
            if (releves > 0) return null;
            if (canalisations == 0)
            {
                return "Aucune canalisation portant des donnees : ce plan n'a pas ete trace"
                     + " par CANALISATION, il n'y a aucun trace a examiner.";
            }
            return "Aucun sommet ne devie de " + Nombre(SeuilValide(seuilDeg)) + " deg ou"
                 + " plus : les traces de ce plan sont droits ou en courbes lisses. Un seuil"
                 + " plus bas en reveleraient davantage.";
        }

        private static double Bulge(IList<double> bulges, int segment)
        {
            if (bulges == null || segment < 0 || segment >= bulges.Count) return 0.0;
            double b = bulges[segment];
            return double.IsNaN(b) || double.IsInfinity(b) ? 0.0 : b;
        }

        private static bool Confondus(double ax, double ay, double bx, double by)
        {
            return Math.Abs(bx - ax) < TolPoint && Math.Abs(by - ay) < TolPoint;
        }

        /// <summary>
        /// Deux points confondus, au sens du dessin : la tolérance des murs
        /// (`MurRules.TolerancePoint`), parce qu'un sommet dupliqué vient du même geste de
        /// saisie et doit se reconnaître de la même façon partout.
        /// </summary>
        private static readonly double TolPoint = MurRules.TolerancePoint;

        /// <summary>Le séparateur des cotes du plan : le point médian du gabarit.</summary>
        private const string Separateur = "·";

        private const double Eps = 1e-9;

        private static string Nombre(double degres)
        {
            return degres.ToString("0.#", CultureInfo.InvariantCulture);
        }

        private static string Compte(int n, string singulier, string pluriel)
        {
            return n.ToString(CultureInfo.InvariantCulture) + " " + (n > 1 ? pluriel : singulier);
        }
    }
}
