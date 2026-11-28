using AutoCADExtensions.Modules.Assainissement;
using AutoCADExtensions.Modules.Batiment;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace AutoCADExtensions.Modules.Canalisations
{
    /// <summary>Ce qu'un raccordement exige, et ce qu'il refuse.</summary>
    public sealed class Raccord
    {
        /// <summary>Vrai si les deux tracés peuvent être fusionnés.</summary>
        public bool Possible;
        /// <summary>Pourquoi pas, en clair. Null quand c'est possible.</summary>
        public string Refus;
        /// <summary>Le premier tracé doit être retourné pour que son AVAL soit au joint.</summary>
        public bool InverserPremier;
        /// <summary>Le second tracé doit être retourné pour que son AMONT soit au joint.</summary>
        public bool InverserSecond;
        /// <summary>Distance entre les deux bouts raccordés (m).</summary>
        public double Ecart;
        /// <summary>Les deux bouts sont confondus : rien à combler.</summary>
        public bool BoutsConfondus;
    }

    /// <summary>
    /// `RACCORDER` — ce qu'elle doit vérifier avant de fusionner deux canalisations.
    ///
    /// **Pourquoi ce fichier existe.** La commande d'origine n'avait jamais été relue, et
    /// l'audit a trouvé six défauts, dont trois destructeurs :
    ///
    /// 1. **elle ne cherchait PAS les extrémités les plus proches**, malgré son
    ///    commentaire. Elle prenait le DERNIER sommet du premier tracé et le PREMIER du
    ///    second, sans condition — la variable `end1` était calculée et jamais utilisée.
    ///    Deux tuyaux qui se font face par leurs débuts donnaient une polyligne qui
    ///    traversait tout le plan ;
    /// 2. **elle perdait tous les ARCS** : chaque sommet recopié recevait un bulge de 0.
    ///    Raccorder deux collecteurs courbes les redressait ;
    /// 3. **elle ne vérifiait aucune distance** : deux canalisations aux deux bouts du
    ///    plan étaient jointes par un segment droit, sans un mot ;
    /// 4. **elle écrasait les données du second** : la polyligne fusionnée gardait le
    ///    Ø et le matériau du premier, donc elle AFFIRMAIT un faux diamètre sur toute la
    ///    longueur du second ;
    /// 5. **elle laissait l'étiquette et la flèche du second orphelines**, flottant
    ///    au-dessus d'une canalisation effacée ;
    /// 6. le sens d'écoulement n'était ni vérifié ni annoncé, alors que la convention du
    ///    dépôt est claire : premier point = amont, dernier = aval.
    ///
    /// **Le refus qui compte.** Deux canalisations de Ø, de matériau ou de pente
    /// différents ne se fusionnent **pas**, et c'est volontaire : le dépôt modélise un
    /// changement de section comme **deux portions adjacentes** — c'est ce que
    /// `DecouperTroncons` produit, ce que `CANALISATION` dessine et ce que `CANALMODIF`
    /// manipule. Les fondre en une seule polyligne détruirait l'information que le dessin
    /// portait correctement.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class RaccordRules
    {
        /// <summary>
        /// Écart maximal admis entre les deux bouts (m).
        ///
        /// C'est la tolérance de raccord du fil d'eau, empruntée exprès : là elle dit
        /// « ce bout touche cet ouvrage », ici « ces deux bouts sont le même joint » — c'est
        /// la même idée physique, et une seule valeur dans le dépôt vaut mieux que deux qui
        /// divergeront. Au-delà, rien ne dit que les deux canalisations étaient censées se
        /// rejoindre, et les joindre inventerait un tronçon.
        /// </summary>
        public const double EcartMax = FilEauRules.ToleranceRaccord;

        /// <summary>En dessous, les deux bouts sont le même point.</summary>
        public const double TolSommet = MurRules.TolerancePoint;

        /// <summary>
        /// Choisit le couple de bouts le plus proche parmi les quatre, et en déduit les
        /// retournements nécessaires pour que le résultat se lise de l'amont vers l'aval.
        ///
        /// Le joint doit être le bout AVAL du premier et le bout AMONT du second. Quand ce
        /// n'est pas le cas, il faut retourner l'un des deux — ce qui **change le sens
        /// d'écoulement déclaré**, donc la commande doit le dire.
        /// </summary>
        public static Raccord Choisir(IList<double> ptsA, IList<double> ptsB)
        {
            if (ptsA == null || ptsB == null || ptsA.Count < 4 || ptsB.Count < 4)
            {
                return new Raccord
                {
                    Possible = false,
                    Refus = "Il faut deux tracés d'au moins deux points."
                };
            }

            double axd = ptsA[0], ayd = ptsA[1];
            double axf = ptsA[ptsA.Count - 2], ayf = ptsA[ptsA.Count - 1];
            double bxd = ptsB[0], byd = ptsB[1];
            double bxf = ptsB[ptsB.Count - 2], byf = ptsB[ptsB.Count - 1];

            // Les quatre couples, dans l'ordre de préférence : celui qui ne demande AUCUN
            // retournement d'abord, pour qu'à égalité de distance on ne touche pas au sens
            // d'écoulement que l'utilisateur a tracé.
            double[] d = new double[4];
            d[0] = Dist(axf, ayf, bxd, byd);   // fin A -> debut B : rien a faire
            d[1] = Dist(axf, ayf, bxf, byf);   // fin A -> fin B   : retourner B
            d[2] = Dist(axd, ayd, bxd, byd);   // debut A -> debut B : retourner A
            d[3] = Dist(axd, ayd, bxf, byf);   // debut A -> fin B : retourner les deux

            int best = 0;
            for (int i = 1; i < 4; i++) if (d[i] < d[best] - 1e-12) best = i;

            Raccord r = new Raccord
            {
                Ecart = d[best],
                BoutsConfondus = d[best] <= TolSommet,
                InverserPremier = (best == 2 || best == 3),
                InverserSecond = (best == 1 || best == 3),
            };

            if (d[best] > EcartMax)
            {
                r.Possible = false;
                r.Refus = "Les bouts les plus proches sont à "
                    + d[best].ToString("0.##", CultureInfo.InvariantCulture)
                    + " m, au-delà de la tolérance de "
                    + EcartMax.ToString("0.##", CultureInfo.InvariantCulture)
                    + " m. Rien ne dit que ces deux canalisations se rejoignent.";
                return r;
            }

            r.Possible = true;
            return r;
        }

        /// <summary>
        /// Pourquoi deux canalisations ne se fusionnent pas, d'après leurs données. Rend
        /// null quand elles sont fusionnables.
        ///
        /// Un Ø, un matériau ou une pente qui diffère n'est pas un empêchement technique :
        /// c'est une INFORMATION que la fusion effacerait. Le dessin porte déjà la bonne
        /// représentation — deux portions adjacentes.
        /// </summary>
        public static string RefusDonnees(double diamA, string matA, double penteA,
                                          double diamB, string matB, double penteB)
        {
            List<string> ecarts = new List<string>();

            if (Math.Abs(diamA - diamB) > 1e-9)
            {
                ecarts.Add("le diamètre (Ø"
                    + CanalisationRules.FormatDiametre(diamA) + " contre Ø"
                    + CanalisationRules.FormatDiametre(diamB) + ")");
            }
            if (!string.Equals((matA ?? string.Empty).Trim(), (matB ?? string.Empty).Trim(),
                               StringComparison.OrdinalIgnoreCase))
            {
                ecarts.Add("le matériau (" + Mat(matA) + " contre " + Mat(matB) + ")");
            }
            // Le piege du NaN : une comparaison naive manquerait la frontiere entre
            // « pas de pente » et une pente connue. MemePente le gere deja.
            if (!CanalisationRules.MemePente(penteA, penteB))
            {
                ecarts.Add("la pente (" + Pente(penteA) + " contre " + Pente(penteB) + ")");
            }

            if (ecarts.Count == 0) return null;

            return "Ces deux canalisations ne diffèrent pas par hasard : "
                + string.Join(", ", ecarts.ToArray())
                + ". Les fusionner effacerait ce changement, que le dessin porte"
                + " correctement comme deux portions adjacentes.";
        }

        /// <summary>
        /// Fusionne les deux chemins, retournements appliqués, **bulges conservés**.
        ///
        /// Le sommet du joint n'est écrit qu'une fois quand les deux bouts sont
        /// confondus ; sinon le segment qui les relie est droit (bulge nul) — on n'a
        /// aucune raison d'y mettre une courbure que personne n'a demandée.
        ///
        /// Rend null si le raccord n'est pas possible.
        /// </summary>
        public static Chemin Fusionner(Chemin a, Chemin b, Raccord r)
        {
            if (a == null || b == null || r == null || !r.Possible) return null;

            Chemin ca = r.InverserPremier ? MurArc.Inverser(a) : a;
            Chemin cb = r.InverserSecond ? MurArc.Inverser(b) : b;
            if (ca == null || cb == null) return null;

            int na = ca.NbPoints, nb = cb.NbPoints;
            if (na < 2 || nb < 2) return null;

            // Le premier sommet de B est saute quand il est confondu avec le dernier de A.
            int depart = r.BoutsConfondus ? 1 : 0;
            int n = na + (nb - depart);

            double[] pts = new double[n * 2];
            double[] bulges = new double[n - 1];

            for (int i = 0; i < na; i++)
            {
                pts[2 * i] = ca.Pts[2 * i];
                pts[2 * i + 1] = ca.Pts[2 * i + 1];
            }
            for (int i = 0; i < na - 1; i++)
            {
                bulges[i] = ca.Bulges != null && i < ca.Bulges.Length ? ca.Bulges[i] : 0;
            }

            // Le segment de jonction : droit, et il n'existe que si les bouts sont
            // distincts. Sinon le dernier sommet de A EST le premier de B.
            int k = na;
            if (!r.BoutsConfondus) bulges[na - 1] = 0;

            for (int i = depart; i < nb; i++)
            {
                pts[2 * k] = cb.Pts[2 * i];
                pts[2 * k + 1] = cb.Pts[2 * i + 1];
                if (k > 0 && k - 1 < bulges.Length && i > depart)
                {
                    bulges[k - 1] = cb.Bulges != null && i - 1 < cb.Bulges.Length
                                    ? cb.Bulges[i - 1] : 0;
                }
                k++;
            }

            // Quand les bouts sont confondus, le bulge du premier segment de B porte sur
            // le segment qui part du sommet du joint : il se place en na-1.
            if (r.BoutsConfondus && cb.Bulges != null && cb.Bulges.Length > 0
                && na - 1 < bulges.Length)
            {
                bulges[na - 1] = cb.Bulges[0];
            }

            return new Chemin { Pts = pts, Bulges = bulges };
        }

        private static double Dist(double x1, double y1, double x2, double y2)
        {
            double dx = x2 - x1, dy = y2 - y1;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        private static string Mat(string m)
        {
            return string.IsNullOrWhiteSpace(m) ? "inconnu" : m.Trim();
        }

        private static string Pente(double p)
        {
            return double.IsNaN(p) ? "inconnue"
                 : p.ToString("0.##", CultureInfo.InvariantCulture) + " %";
        }
    }
}
