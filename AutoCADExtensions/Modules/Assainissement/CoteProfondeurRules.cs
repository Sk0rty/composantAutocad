using AutoCADExtensions.Modules;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Ce qu'un passage de cotation des profondeurs a trouvé et fait.</summary>
    public sealed class BilanCoteProfondeur
    {
        /// <summary>Cotes posées.</summary>
        public int Posees;
        /// <summary>Ouvrages qui en portaient déjà une, et qu'on a laissés.</summary>
        public int DejaCotees;
        /// <summary>Anciennes cotes retirées avant d'en reposer une.</summary>
        public int Retirees;
        /// <summary>Ouvrages dont la profondeur reste inconnue : rien à coter.</summary>
        public int SansProfondeur;
        /// <summary>Ouvrages dont la position n'a pas pu être retrouvée.</summary>
        public int SansPosition;
    }

    /// <summary>
    /// La cotation automatique des profondeurs sur le plan.
    ///
    /// **Ce que le plan dit déjà, et ce qu'il ne dit pas.** Le gabarit écrit la profondeur
    /// dans l'attribut `FILEAUREGARD` de l'étiquette `txtRegard` d'un ouvrage, au format
    /// `Fe : 0.85` — c'est `FILEAU` qui la calcule et l'y écrit. Deux trous restent :
    ///
    /// 1. un ouvrage **sans étiquette** `txtRegard` n'a nulle part où porter sa
    ///    profondeur. `FILEAU` le dit lui-même (« leur fil d'eau est calculé mais n'a
    ///    nulle part à s'écrire ») et s'arrête là ;
    /// 2. le `Fe` est une profondeur **sous le plancher de l'étage où l'ouvrage se
    ///    trouve**, et rien sur le plan ne dit duquel. `profondeurs.py` du dépôt
    ///    `arod-ecosystem` documente la règle et en tire son option `--cote-ssol` :
    ///    « un regard dans l'emprise des murs de sous-sol a son fil d'eau référencé au
    ///    PLANCHER du sous-sol, ~2 à 3 m plus bas que le RDC » — d'où
    ///    `profondeur absolue = Fe + cote du plancher`. Deux ouvrages marqués
    ///    `Fe : 0.85` peuvent donc être à 3 m l'un de l'autre en profondeur réelle.
    ///
    /// Ce passage comble les deux : il pose la profondeur **en clair sur le plan**, et
    /// quand les étages sont cotés (`ETAGE`), il la rapporte à l'étage de RÉFÉRENCE pour
    /// que toutes les cotes du plan soient comparables entre elles.
    ///
    /// **Ce qu'il ne fait pas.** Il ne devine PAS à quel étage est un ouvrage : la règle
    /// de `profondeurs.py` parle de l'emprise des murs de sous-sol, et un contour de mur
    /// n'est pas l'emprise d'un local. L'étage est donc **demandé**, comme `--cote-ssol`
    /// demande sa cote. Rien n'est inventé à sa place.
    ///
    /// **Il ne recalcule pas non plus de son côté** : les profondeurs viennent de
    /// `FilEauRules.Calculer`, par le même appel que `COUPE`, de sorte qu'une cote du
    /// plan ne puisse jamais contredire le profil en long ni l'étiquette d'à côté.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class CoteProfondeurRules
    {
        /// <summary>
        /// Distance du texte de la cote au symbole de l'ouvrage, en unités de dessin
        /// (mètres) : **1,20 m**, soit dix hauteurs de texte d'observation.
        ///
        /// Choisi pour dégager le plus grand regard du gabarit — `Regard 120x120`, dont la
        /// demi-diagonale vaut 0,85 m. Ce n'est pas une règle de la charte : c'est un point
        /// de départ, et une ligne de repère AutoCAD se déplace à la souris. C'est
        /// exactement la raison pour laquelle `arod-cotes-anticollision.js` n'a pas été
        /// porté.
        /// </summary>
        public const double DistanceCote = 10 * DefautRules.HauteurTexte;

        /// <summary>
        /// Direction du texte quand rien n'encombre l'ouvrage : **en haut à droite**
        /// (45°). Convention de la commande, pas de la charte — il faut bien un point de
        /// départ, et c'est celui vers lequel va une ligne de repère par défaut.
        /// </summary>
        public const double DirectionDefaut = Math.PI / 4.0;

        // ═════════════════════════════════════════════════════════════════════════
        //  Le texte de la cote
        // ═════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Le texte de la cote : `R1 · Fe : 0.85`, ou, quand l'ouvrage est sur un étage
        /// autre que la référence, `R3 · Fe : 0.85 (SS) · prof. 4.20 m sous RDC`.
        ///
        /// <paramref name="decalage"/> est la hauteur dont le plancher de l'étage est
        /// SOUS celui de la référence (`altitudeReference − altitudeEtage`), donc positive
        /// pour un sous-sol. La profondeur absolue en découle : `Fe + decalage`, qui est
        /// la formule de `--cote-ssol`.
        ///
        /// Les cas, et ce qu'ils écrivent :
        /// - profondeur inconnue → **null** : il n'y a rien à coter ;
        /// - pas d'étage, ou l'étage EST la référence (decalage nul) → le `Fe` seul, parce
        ///   qu'alors la profondeur absolue est le `Fe` et qu'un second nombre identique
        ///   n'apprend rien ;
        /// - étage connu mais non coté (decalage NaN) → le `Fe`, son étage, et le fait que
        ///   l'altitude de cet étage manque. Mieux vaut une cote qui dit ce qu'elle ne
        ///   sait pas qu'une cote qui laisse croire à une profondeur absolue ;
        /// - profondeur absolue négative → `au-dessus de`, et non un nombre négatif : un
        ///   « -1.15 m de profondeur » se lit à contresens.
        ///
        /// À la différence de <see cref="CoupeRules.CoteProfondeur"/>, une profondeur
        /// NULLE est cotée : sur un plan, `Fe : 0.00` est une affirmation (fil d'eau au
        /// niveau du sol), là où sur un profil il n'y avait pas de trait à tirer.
        /// </summary>
        public static string Texte(string repere, double profondeur,
                                   string nomEtage, string nomReference, double decalage)
        {
            string fe = FilEauRules.Texte(profondeur);
            if (fe == null) return null;

            string r = (repere ?? string.Empty).Trim();
            string tete = r.Length == 0 ? fe : r + " " + Separateur + " " + fe;

            string etage = (nomEtage ?? string.Empty).Trim();
            if (etage.Length == 0) return tete;

            string reference = (nomReference ?? string.Empty).Trim();
            if (reference.Length == 0 || string.Equals(etage, reference,
                                                       StringComparison.OrdinalIgnoreCase))
                return tete;

            string avecEtage = tete + " (" + etage + ")";

            if (double.IsNaN(decalage) || double.IsInfinity(decalage))
            {
                return avecEtage + " " + Separateur + " altitude de " + etage + " inconnue";
            }
            if (Math.Abs(decalage) < 1e-9) return avecEtage;

            double absolue = profondeur + decalage;
            string ou = absolue < 0 ? "au-dessus du " : "sous ";
            return avecEtage + " " + Separateur + " prof. "
                 + Math.Abs(absolue).ToString("0.00", CultureInfo.InvariantCulture)
                 + " m " + ou + reference;
        }

        /// <summary>
        /// Profondeur absolue : `Fe + decalage`, où le décalage est la hauteur dont le
        /// plancher de l'étage est sous celui de la référence. NaN dès qu'un des deux
        /// manque — et c'est la bonne réponse, pas zéro.
        /// </summary>
        public static double Absolue(double profondeur, double decalage)
        {
            if (double.IsNaN(profondeur) || double.IsInfinity(profondeur)) return double.NaN;
            if (double.IsNaN(decalage) || double.IsInfinity(decalage)) return double.NaN;
            return profondeur + decalage;
        }

        /// <summary>
        /// Le décalage d'un étage sous la référence, depuis deux altitudes NGF :
        /// `altitudeReference − altitudeEtage`. Positif pour un sous-sol. NaN si l'une des
        /// deux n'est pas cotée.
        /// </summary>
        public static double Decalage(double altitudeEtage, double altitudeReference)
        {
            if (double.IsNaN(altitudeEtage) || double.IsInfinity(altitudeEtage))
                return double.NaN;
            if (double.IsNaN(altitudeReference) || double.IsInfinity(altitudeReference))
                return double.NaN;
            return altitudeReference - altitudeEtage;
        }

        /// <summary>Le séparateur des cotes du plan : le point médian du gabarit.</summary>
        private const string Separateur = "·";

        // ═════════════════════════════════════════════════════════════════════════
        //  Qui coter
        // ═════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Les ouvrages à coter, dans l'ordre où ils ont été lus.
        ///
        /// En mode normal, ceux qui ne portent pas déjà une cote de profondeur. En mode
        /// <paramref name="toutRefaire"/>, tous — ce qui sert quand une profondeur a
        /// changé sans que la cote suive, cas qu'on ne peut pas détecter autrement : la
        /// cote ne porte que le repère de son ouvrage, pas la valeur qu'elle affichait.
        ///
        /// **La casse est ignorée**, à la différence de l'étiquetage des diamètres qui
        /// compare des *handles*. Ici la clé est le REPÈRE, et tout le réseau l'indexe
        /// sans égard à la casse (<c>Reseau.Etiquettes</c>, <c>ResultatFilEau</c>) : si
        /// `R2` et `r2` devenaient deux ouvrages, le même regard recevrait deux cotes.
        /// </summary>
        public static List<string> ACoter(IList<string> reperes,
                                          ICollection<string> dejaCotees,
                                          bool toutRefaire)
        {
            List<string> sortie = new List<string>();
            if (reperes == null) return sortie;

            HashSet<string> vus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> faites = Ensemble(dejaCotees);

            foreach (string rep in reperes)
            {
                if (string.IsNullOrWhiteSpace(rep)) continue;
                string k = rep.Trim();
                if (!vus.Add(k)) continue;
                if (!toutRefaire && faites.Contains(k)) continue;
                sortie.Add(k);
            }
            return sortie;
        }

        /// <summary>
        /// Combien d'ouvrages portaient déjà une cote, parmi ceux lus. Compté sur les
        /// repères DÉDOUBLONNÉS, pour que le bilan et la liste à coter parlent du même
        /// ensemble.
        /// </summary>
        public static int DejaCotees(IList<string> reperes, ICollection<string> dejaCotees)
        {
            if (reperes == null || dejaCotees == null) return 0;

            HashSet<string> vus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> faites = Ensemble(dejaCotees);
            int n = 0;
            foreach (string rep in reperes)
            {
                if (string.IsNullOrWhiteSpace(rep)) continue;
                string k = rep.Trim();
                if (!vus.Add(k)) continue;
                if (faites.Contains(k)) n++;
            }
            return n;
        }

        /// <summary>
        /// Les repères déjà cotés, dans un ensemble qui ignore la casse et les blancs de
        /// bord — une cote relue dans le dessin peut porter « R2 » là où le symbole porte
        /// « r2 ».
        /// </summary>
        private static HashSet<string> Ensemble(ICollection<string> source)
        {
            HashSet<string> h = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (source == null) return h;
            foreach (string s in source)
            {
                if (string.IsNullOrWhiteSpace(s)) continue;
                h.Add(s.Trim());
            }
            return h;
        }

        // ═════════════════════════════════════════════════════════════════════════
        //  Où poser la cote
        // ═════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// La direction la plus libre autour d'un ouvrage : la bissectrice du plus grand
        /// vide angulaire entre les directions déjà occupées (les canalisations qui s'y
        /// raccordent, et l'étiquette de l'ouvrage).
        ///
        /// Une cote posée sur une canalisation ou sur l'étiquette n'est pas une cote : la
        /// poser dans le plus grand vide est le seul choix qui ne demande rien à
        /// l'opérateur. Les angles sont en radians, dans n'importe quel ordre et sans
        /// contrainte de domaine.
        ///
        /// - aucune direction occupée → <see cref="DirectionDefaut"/> ;
        /// - une seule → l'opposée, ce qui tombe du calcul (le vide fait un tour complet) ;
        /// - des directions confondues → elles comptent pour une, sinon un vide nul
        ///   l'emporterait sur un vrai vide à la faveur de l'ordre de lecture ;
        /// - des vides ÉGAUX → le premier lu, en tournant depuis le plus petit angle. La
        ///   comparaison se fait à <c>1e-9</c> près, et ce n'est pas une précaution de
        ///   style : trois branches à 120° donnent trois vides qui diffèrent d'un *ulp*,
        ///   et une comparaison stricte laisserait le bruit du calcul flottant choisir le
        ///   côté où la cote se pose.
        ///
        /// Le résultat est ramené dans [0, 2π[.
        /// </summary>
        public static double DirectionLibre(IList<double> anglesOccupes)
        {
            List<double> a = new List<double>();
            if (anglesOccupes != null)
            {
                foreach (double brut in anglesOccupes)
                {
                    if (double.IsNaN(brut) || double.IsInfinity(brut)) continue;
                    double n = Normalise(brut);
                    bool deja = false;
                    foreach (double v in a)
                    {
                        if (Math.Abs(v - n) < 1e-9) { deja = true; break; }
                    }
                    if (!deja) a.Add(n);
                }
            }

            if (a.Count == 0) return DirectionDefaut;
            if (a.Count == 1) return Normalise(a[0] + Math.PI);

            a.Sort();

            double meilleurDebut = a[0];
            double meilleurVide = -1;
            for (int i = 0; i < a.Count; i++)
            {
                double debut = a[i];
                double fin = i + 1 < a.Count ? a[i + 1] : a[0] + 2 * Math.PI;
                double vide = fin - debut;
                if (vide > meilleurVide + 1e-9)
                {
                    meilleurVide = vide;
                    meilleurDebut = debut;
                }
            }
            return Normalise(meilleurDebut + meilleurVide / 2.0);
        }

        /// <summary>Un angle ramené dans [0, 2π[.</summary>
        public static double Normalise(double angle)
        {
            double deuxPi = 2 * Math.PI;
            double a = angle % deuxPi;
            if (a < 0) a += deuxPi;
            // Le modulo d'un négatif très proche de zéro peut rendre exactement 2π.
            if (a >= deuxPi) a -= deuxPi;
            return a;
        }

        /// <summary>
        /// Le point où écrire la cote : à <paramref name="distance"/> de l'ouvrage, dans
        /// la direction donnée.
        /// </summary>
        public static void PointTexte(double x, double y, double angle, double distance,
                                      out double tx, out double ty)
        {
            tx = x + distance * Math.Cos(angle);
            ty = y + distance * Math.Sin(angle);
        }

        // ═════════════════════════════════════════════════════════════════════════
        //  Le bilan
        // ═════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Le bilan en clair. Ne mentionne que ce qui est arrivé : un plan déjà coté ne
        /// doit pas produire une liste de zéros.
        /// </summary>
        public static string Bilan(BilanCoteProfondeur b)
        {
            if (b == null) return null;

            List<string> parts = new List<string>();
            if (b.Posees > 0) parts.Add(Compte(b.Posees, "cote posée", "cotes posées"));
            if (b.Retirees > 0) parts.Add(Compte(b.Retirees, "ancienne retirée", "anciennes retirées"));
            if (b.DejaCotees > 0) parts.Add(Compte(b.DejaCotees, "déjà cotée", "déjà cotées"));
            if (b.SansProfondeur > 0)
                parts.Add(Compte(b.SansProfondeur, "sans profondeur", "sans profondeur"));
            if (b.SansPosition > 0)
                parts.Add(Compte(b.SansPosition, "sans position", "sans position"));

            if (parts.Count == 0) return "Rien à coter : aucun ouvrage repéré.";
            return string.Join(" " + Separateur + " ", parts.ToArray());
        }

        /// <summary>
        /// Ce que les ouvrages sans profondeur veulent dire, quand il y en a. Null sinon.
        ///
        /// Un réseau sans source calable ne donne aucune profondeur, et le dire renvoie à
        /// la bonne commande : c'est `FILEAU` qui les cale, pas la cotation.
        /// </summary>
        public static string Explication(BilanCoteProfondeur b)
        {
            if (b == null || b.SansProfondeur == 0) return null;

            if (b.Posees == 0 && b.DejaCotees == 0)
            {
                return "Aucune profondeur n'est connue sur ce plan : il n'y a rien à coter."
                     + " C'est FILEAU qui les cale, depuis les pentes des canalisations et"
                     + " la couverture du regard de tête.";
            }
            return "Les ouvrages sans profondeur sont laissés sans cote : une profondeur"
                 + " ne s'invente pas. FILEAU les calera s'ils sont raccordés au réseau.";
        }

        private static string Compte(int n, string singulier, string pluriel)
        {
            return n.ToString(CultureInfo.InvariantCulture) + " " + (n > 1 ? pluriel : singulier);
        }
    }
}
