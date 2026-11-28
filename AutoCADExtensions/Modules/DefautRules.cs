using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace AutoCADExtensions.Modules
{
    /// <summary>Un défaut du vocabulaire contrôlé AROD.</summary>
    public sealed class Defaut
    {
        /// <summary>Mot-clé tapable dans AutoCAD : sans espace ni accent.</summary>
        public string MotCle;
        /// <summary>Libellé écrit sur le plan, accents compris.</summary>
        public string Libelle;
    }

    /// <summary>
    /// Règles PURES des défauts (observations) — aucun type AutoCAD.
    ///
    /// **Le vocabulaire n'est pas inventé ici** : les treize libellés viennent du
    /// vocabulaire contrôlé AROD (`skills/.../vocabulaire_controle_arod.md` §3), extrait
    /// des menus déroulants des trames Word de référence. C'est la liste que l'analyste
    /// choisit, et que la chaîne de rédaction attend ; en écrire d'autres rendrait le
    /// plan muet pour `arod-redaction-rapport`.
    ///
    /// **Ce qui n'est délibérément PAS fait** : associer chaque défaut à sa famille
    /// (structurel / étanchéité / fonctionnement hydraulique). Le vocabulaire donne les
    /// treize libellés ET les trois familles, mais **pas la correspondance** entre eux.
    /// La deviner serait inventer une donnée métier. La famille est donc demandée à part,
    /// et facultative.
    ///
    /// Idem pour la **sévérité** : le modèle maison la note de 1 à 5 selon EN 13508-2,
    /// par défaut depuis un catalogue (`obsSev` dans l'app). Ce catalogue n'est pas
    /// porté ici, donc la sévérité est SAISIE, jamais déduite.
    /// </summary>
    public static class DefautRules
    {
        /// <summary>
        /// Hauteur de texte des observations : **0,12**. Relevé sur le calque
        /// `A700-OBSERVATIONS` du gabarit, où c'est la hauteur dominante des MTEXT
        /// (« petite contrepente »). À ne pas confondre avec les 0,17 des canalisations
        /// ni les 0,2 des ouvrages.
        /// </summary>
        public const double HauteurTexte = 0.12;

        /// <summary>
        /// Les treize défauts du vocabulaire contrôlé, dans son ordre.
        ///
        /// Le mot-clé est une forme tapable dans une invite AutoCAD — pas d'espace, pas
        /// d'accent — et le libellé est ce qui s'écrit sur le plan.
        /// </summary>
        public static readonly ReadOnlyCollection<Defaut> Catalogue =
            new ReadOnlyCollection<Defaut>(new List<Defaut>
            {
                new Defaut { MotCle = "Fissures",      Libelle = "fissures" },
                new Defaut { MotCle = "Casse",         Libelle = "casse" },
                new Defaut { MotCle = "DepotDur",      Libelle = "dépôt dur incrusté" },
                new Defaut { MotCle = "Retention",     Libelle = "rétention d'effluents" },
                new Defaut { MotCle = "Flache",        Libelle = "flache" },
                new Defaut { MotCle = "Corrosion",     Libelle = "corrosion" },
                new Defaut { MotCle = "CorrosionPerf", Libelle = "corrosion perforante" },
                new Defaut { MotCle = "TeFuyard",      Libelle = "té de visite fuyard" },
                new Defaut { MotCle = "Ovalisation",   Libelle = "ovalisation" },
                new Defaut { MotCle = "Radicelles",    Libelle = "présence de radicelles" },
                new Defaut { MotCle = "Racines",       Libelle = "présence de racines" },
                new Defaut { MotCle = "Emboitement",   Libelle = "emboîtement incomplet" },
                new Defaut { MotCle = "AbsenceRegard", Libelle = "absence de regard de limite de propriété" }
            });

        /// <summary>
        /// Les trois familles du vocabulaire contrôlé. Demandées à part, et facultatives :
        /// voir la remarque de la classe sur l'absence de correspondance officielle.
        /// </summary>
        public static readonly ReadOnlyCollection<Defaut> Familles =
            new ReadOnlyCollection<Defaut>(new List<Defaut>
            {
                new Defaut { MotCle = "Structurel",    Libelle = "de type structurel" },
                new Defaut { MotCle = "Etancheite",    Libelle = "de type d'étanchéité" },
                new Defaut { MotCle = "Hydraulique",   Libelle = "de fonctionnement hydraulique" }
            });

        /// <summary>Le libellé d'un mot-clé, ou null s'il n'est pas au catalogue.</summary>
        public static string LibelleDe(string motCle)
        {
            if (string.IsNullOrWhiteSpace(motCle)) return null;
            foreach (Defaut d in Catalogue)
            {
                if (string.Equals(d.MotCle, motCle, StringComparison.OrdinalIgnoreCase)) return d.Libelle;
            }
            foreach (Defaut d in Familles)
            {
                if (string.Equals(d.MotCle, motCle, StringComparison.OrdinalIgnoreCase)) return d.Libelle;
            }
            return null;
        }

        /// <summary>
        /// Étiquette d'un relevé : un défaut par ligne, séparés par `\P` (saut de
        /// paragraphe MTEXT) — c'est ainsi que le gabarit écrit déjà ses observations
        /// multilignes (« dépôt dur \P incrusté »). Les lignes vides sont écartées.
        ///
        /// La sévérité, quand elle est donnée, se colle au libellé entre parenthèses :
        /// `fissures (3/5)`. Hors de 1..5 elle est ignorée plutôt que recopiée fausse.
        /// </summary>
        public static string Etiquette(IList<string> libelles, int severite = 0, string famille = null)
        {
            List<string> lignes = new List<string>();
            if (libelles != null)
            {
                foreach (string l in libelles)
                {
                    if (string.IsNullOrWhiteSpace(l)) continue;
                    string t = l.Trim();
                    if (severite >= 1 && severite <= 5)
                    {
                        t += " (" + severite.ToString(CultureInfo.InvariantCulture) + "/5)";
                    }
                    lignes.Add(t);
                }
            }
            if (lignes.Count == 0) return null;
            if (!string.IsNullOrWhiteSpace(famille)) lignes.Add(famille.Trim());
            return string.Join("\\P", lignes.ToArray());
        }

        /// <summary>Longueur développée d'une polyligne, en coordonnées plates.</summary>
        public static double LongueurPolyligne(IList<double> pts)
        {
            if (pts == null) return 0;
            int n = pts.Count / 2;
            double total = 0;
            for (int i = 0; i + 1 < n; i++)
            {
                double dx = pts[2 * i + 2] - pts[2 * i];
                double dy = pts[2 * i + 3] - pts[2 * i + 1];
                total += Math.Sqrt(dx * dx + dy * dy);
            }
            return total;
        }

        /// <summary>
        /// Point situé à <paramref name="distance"/> du DÉBUT de la polyligne, mesurée le
        /// long du tracé — et non à vol d'oiseau.
        ///
        /// C'est le geste du relevé d'inspection : un défaut est repéré par son métrage
        /// depuis le regard amont, pas par ses coordonnées. Au-delà de la longueur totale
        /// (ou en deçà de zéro) le point est ramené à l'extrémité et
        /// <paramref name="plafonne"/> passe à vrai, pour que la commande le DISE plutôt
        /// que de poser une étiquette au hasard.
        ///
        /// Faux si la polyligne n'a pas deux points exploitables.
        /// </summary>
        public static bool PointADistance(IList<double> pts, double distance,
                                          out double x, out double y, out bool plafonne)
        {
            x = 0; y = 0; plafonne = false;
            if (pts == null) return false;
            int n = pts.Count / 2;
            if (n < 2) return false;

            double totale = LongueurPolyligne(pts);
            if (totale <= 0) return false;

            double d = distance;
            if (d <= 0) { d = 0; plafonne = distance < 0; }
            if (d >= totale) { d = totale; plafonne = distance > totale; }

            double parcouru = 0;
            for (int i = 0; i + 1 < n; i++)
            {
                double ax = pts[2 * i], ay = pts[2 * i + 1];
                double bx = pts[2 * i + 2], by = pts[2 * i + 3];
                double len = Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
                if (len <= 0) continue;

                if (parcouru + len >= d - 1e-12)
                {
                    double t = (d - parcouru) / len;
                    if (t < 0) t = 0;
                    if (t > 1) t = 1;
                    x = ax + (bx - ax) * t;
                    y = ay + (by - ay) * t;
                    return true;
                }
                parcouru += len;
            }

            // Sécurité : on est allé au bout sans trancher (arrondis).
            x = pts[2 * (n - 1)];
            y = pts[2 * (n - 1) + 1];
            return true;
        }
    }
}
