using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Un ouvrage sur le profil : son métrage et sa profondeur.</summary>
    public sealed class PointCoupe
    {
        public string Repere;
        /// <summary>Métrage cumulé depuis l'ouvrage de tête du profil (m).</summary>
        public double Chainage;
        /// <summary>Profondeur du fil d'eau (m), ou NaN si inconnue.</summary>
        public double Profondeur = double.NaN;
        /// <summary>Regard de limite de propriété — repéré à part, cf. fascicule 70.</summary>
        public bool LimiteProp;
    }

    /// <summary>Un tronçon du profil, entre deux ouvrages consécutifs.</summary>
    public sealed class SegmentCoupe
    {
        public int IndexAmont, IndexAval;
        /// <summary>Étiquette à poser au milieu : matériau et Ø.</summary>
        public string Etiquette;
        public double Longueur;
        /// <summary>Pente réelle déduite des deux profondeurs (% descendants), ou NaN.</summary>
        public double PenteReelle = double.NaN;
    }

    /// <summary>Un profil en long complet, prêt à dessiner.</summary>
    public sealed class Coupe
    {
        public List<PointCoupe> Points = new List<PointCoupe>();
        public List<SegmentCoupe> Segments = new List<SegmentCoupe>();
        /// <summary>Métrage total (m).</summary>
        public double Longueur;
        /// <summary>Profondeur maximale rencontrée (m) — 0 si aucune n'est connue.</summary>
        public double ProfondeurMax;
    }

    /// <summary>
    /// Profil en long (« coupe verticale ») d'une branche de réseau — l'équivalent d'une
    /// coupe Revit, dans la représentation classique du métier assainissement :
    ///
    /// <code>
    ///   sol  ────●─────────────────●──────────  +0.00 m
    ///            │                 │
    ///            │ -2.50 m         │ -2.10 m
    ///            ●─────────────────●            (fil d'eau)
    ///           R1                R2
    /// </code>
    ///
    /// Port de `arod-coupe-verticale.js`. Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class CoupeRules
    {
        /// <summary>
        /// Exagération verticale par défaut. L'app rend 10 px/m à l'horizontale contre
        /// 20 px/m à la verticale, soit **×2** — et ce n'est pas un ornement : sur une
        /// branche de 60 m creusée à 1,50 m, un profil à l'échelle 1:1 est illisible.
        /// </summary>
        public const double ExagerationDefaut = 2.0;

        /// <summary>
        /// Reconnaît le **regard de limite de propriété** (RLP / BPE), prescrit par le
        /// fascicule 70 et la plupart des règlements : c'est lui qui marque la limite de
        /// responsabilité, donc le profil le signale à part.
        ///
        /// Reconnaissance large, comme l'app : un type connu, ou un nom qui le dit.
        /// </summary>
        public static bool EstLimiteProp(string type, string nom)
        {
            string t = (type ?? string.Empty).Trim().ToLowerInvariant();
            if (t == "rlp" || t == "bpe" || t == "limiteprop"
                || t == "regardlimiteprop" || t == "regard-lp") return true;

            string n = (nom ?? string.Empty).Trim();
            if (n.Length == 0) return false;
            if (Regex.IsMatch(n, @"limite\s+de\s+propri[ée]t[ée]", RegexOptions.IgnoreCase)) return true;
            return Regex.IsMatch(n, @"^BPE\b", RegexOptions.IgnoreCase);
        }

        /// <summary>
        /// Cote de profondeur sous un ouvrage : `-2.50 m`.
        ///
        /// L'app écrit un vrai signe moins U+2212 ; le gabarit ne contient **aucun**
        /// caractère au-dessus de U+00FF, donc on écrit le trait d'union — même raison que
        /// pour la flèche des changements de section.
        /// Rend null si la profondeur est inconnue ou nulle : il n'y a alors rien à coter.
        /// </summary>
        public static string CoteProfondeur(double profondeur)
        {
            if (double.IsNaN(profondeur) || double.IsInfinity(profondeur)) return null;
            if (profondeur <= 0) return null;
            return "-" + profondeur.ToString("0.00", CultureInfo.InvariantCulture) + " m";
        }

        /// <summary>Libellé de la ligne de sol : `sol (+0.00 m)`.</summary>
        public static string LibelleSol(double altitude)
        {
            string signe = altitude < 0 ? "-" : "+";
            return "sol (" + signe
                 + Math.Abs(altitude).ToString("0.00", CultureInfo.InvariantCulture) + " m)";
        }

        /// <summary>
        /// Pas de la graduation horizontale : celui de la série 1 / 2 / 5 / 10 / 20 / 50…
        /// qui donne entre 4 et 10 graduations.
        ///
        /// **Écart assumé avec l'app**, qui gradue tous les 10 m en dur : une branche de
        /// 12 m n'aurait alors que deux graduations, et une de 400 m en aurait quarante.
        /// </summary>
        public static double PasEchelle(double longueur)
        {
            if (!(longueur > 0) || double.IsInfinity(longueur)) return 1;
            double[] serie = { 0.5, 1, 2, 5, 10, 20, 50, 100, 200, 500, 1000 };
            for (int i = 0; i < serie.Length; i++)
            {
                if (longueur / serie[i] <= 10) return serie[i];
            }
            return serie[serie.Length - 1];
        }

        /// <summary>
        /// Pente réellement obtenue entre deux ouvrages, en % descendants, déduite des
        /// profondeurs calées. C'est un CONTRÔLE : elle doit retomber sur la pente saisie,
        /// et un écart signale un diamètre qui change ou une profondeur verrouillée.
        /// Rend NaN si l'une des deux profondeurs manque, ou si la longueur est nulle.
        /// </summary>
        public static double PenteReelle(double profAmont, double profAval, double longueur)
        {
            if (double.IsNaN(profAmont) || double.IsNaN(profAval)) return double.NaN;
            if (!(longueur > 0) || double.IsInfinity(longueur)) return double.NaN;
            return (profAval - profAmont) / longueur * 100.0;
        }

        /// <summary>
        /// Assemble le profil : les métrages cumulés, les étiquettes, les pentes réelles,
        /// et les bornes nécessaires à la mise en page.
        ///
        /// Les longueurs sont celles des canalisations — donc leur longueur DÉVELOPPÉE
        /// quand elles sont courbes. Un profil en long se lit le long du réseau, pas à vol
        /// d'oiseau : c'est la même règle que le métrage d'inspection.
        ///
        /// Rend null s'il y a moins de deux ouvrages : un profil d'un seul point n'existe pas.
        /// </summary>
        public static Coupe Construire(IList<PointCoupe> points, IList<SegmentCoupe> segments)
        {
            if (points == null || points.Count < 2) return null;

            Coupe c = new Coupe();
            double cumul = 0;
            for (int i = 0; i < points.Count; i++)
            {
                PointCoupe p = points[i];
                if (i > 0 && segments != null && i - 1 < segments.Count)
                {
                    double L = segments[i - 1].Longueur;
                    if (!double.IsNaN(L) && L > 0) cumul += L;
                }
                c.Points.Add(new PointCoupe
                {
                    Repere = p.Repere,
                    Chainage = cumul,
                    Profondeur = p.Profondeur,
                    LimiteProp = p.LimiteProp
                });
                if (!double.IsNaN(p.Profondeur) && p.Profondeur > c.ProfondeurMax)
                    c.ProfondeurMax = p.Profondeur;
            }
            c.Longueur = cumul;

            if (segments != null)
            {
                for (int i = 0; i < segments.Count && i + 1 < c.Points.Count; i++)
                {
                    c.Segments.Add(new SegmentCoupe
                    {
                        IndexAmont = i,
                        IndexAval = i + 1,
                        Etiquette = segments[i].Etiquette,
                        Longueur = segments[i].Longueur,
                        PenteReelle = PenteReelle(c.Points[i].Profondeur,
                                                  c.Points[i + 1].Profondeur,
                                                  segments[i].Longueur)
                    });
                }
            }
            return c;
        }
    }
}
