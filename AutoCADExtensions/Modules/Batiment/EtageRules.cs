using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

namespace AutoCADExtensions.Modules.Batiment
{
    /// <summary>Un étage : son nom, et son altitude NGF si elle est connue.</summary>
    public sealed class Etage
    {
        /// <summary>Nom de l'étage : `RDC`, `R+1`, `SS`, `Combles`…</summary>
        public string Nom;
        /// <summary>Altitude NGF (m), ou NaN si elle n'est pas renseignée.</summary>
        public double AltitudeNGF = double.NaN;
    }

    /// <summary>
    /// Étages d'un bâtiment — l'équivalent des **Levels** de Revit, dont
    /// `arod-etages-store.js` se dit lui-même inspiré.
    ///
    /// Ce qui compte pour le dessin, c'est l'**altitude NGF** : c'est elle qui donne la
    /// ligne de sol d'un profil en long et la cohérence des fils d'eau entre niveaux.
    ///
    /// **Ce qui n'est PAS porté, et pourquoi.** L'app attache à chaque étage une couleur
    /// (huit hexadécimaux web cyclés) et un drapeau de visibilité : ce sont des besoins
    /// d'affichage d'un canevas où tous les niveaux se superposent. Dans la charte AROD,
    /// c'est le CALQUE qui donne la couleur — inventer une correspondance ACI pour ces
    /// huit teintes serait une invention sans autorité. Les planches de fond non plus :
    /// elles n'ont pas d'équivalent dans un dessin AutoCAD.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class EtageRules
    {
        /// <summary>
        /// Hauteur d'étage par défaut (m), pour déduire une altitude d'un nom.
        /// `computeEtageZ` de l'app : 3 m.
        /// </summary>
        public const double HauteurEtageDefaut = 3.0;

        /// <summary>
        /// Niveau déduit du nom : `RDC` → 0, `R+2` → 2, `R-1` → −1.
        ///
        /// **Ajout par rapport à l'app** : `SS`, `SSOL` et `sous-sol` → −1. L'app ne
        /// reconnaît que `R-n`, alors que la charte AROD nomme elle-même un calque
        /// `A220-MURS SSOL` — le sous-sol est donc un niveau de son vocabulaire, et le
        /// nommer ainsi est le réflexe. `SS-2` donne −2.
        ///
        /// Le tiret accepte aussi le vrai signe moins U+2212, comme l'app : un nom peut
        /// venir d'un copier-coller.
        /// </summary>
        public static int NiveauDepuisNom(string nom, out bool reconnu)
        {
            reconnu = false;
            string n = (nom ?? string.Empty).Trim();
            if (n.Length == 0) return 0;

            if (Regex.IsMatch(n, @"^RDC$", RegexOptions.IgnoreCase)) { reconnu = true; return 0; }

            Match m = Regex.Match(n, @"^R\+(\d+)$", RegexOptions.IgnoreCase);
            if (m.Success) { reconnu = true; return int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture); }

            m = Regex.Match(n, @"^R[-−](\d+)$", RegexOptions.IgnoreCase);
            if (m.Success) { reconnu = true; return -int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture); }

            // Le sous-sol, que la charte nomme elle-même (« A220-MURS SSOL »).
            if (Regex.IsMatch(n, @"^(SS|SSOL|sous-?sol)$", RegexOptions.IgnoreCase))
            {
                reconnu = true;
                return -1;
            }
            m = Regex.Match(n, @"^(?:SS|SSOL|sous-?sol)[\s\-−]*(\d+)$", RegexOptions.IgnoreCase);
            if (m.Success) { reconnu = true; return -int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture); }

            return 0;
        }

        /// <summary>
        /// Altitude déduite du nom : le niveau multiplié par la hauteur d'étage.
        /// Rend NaN quand le nom n'est pas reconnu — mieux vaut une altitude absente
        /// qu'une altitude inventée, parce qu'un fil d'eau s'y rapporte.
        /// </summary>
        public static double AltitudeDepuisNom(string nom, double hauteurEtage)
        {
            if (double.IsNaN(hauteurEtage) || hauteurEtage <= 0) hauteurEtage = HauteurEtageDefaut;
            bool reconnu;
            int niveau = NiveauDepuisNom(nom, out reconnu);
            return reconnu ? niveau * hauteurEtage : double.NaN;
        }

        /// <summary>
        /// Les étages triés par altitude CROISSANTE ; ceux sans altitude restent à la fin,
        /// dans leur ordre d'origine — exactement comme `listEtages` de l'app. Le tri est
        /// STABLE : deux étages de même altitude gardent leur ordre.
        /// </summary>
        public static List<Etage> Trier(IList<Etage> etages)
        {
            List<Etage> avec = new List<Etage>();
            List<Etage> sans = new List<Etage>();
            if (etages != null)
            {
                foreach (Etage e in etages)
                {
                    if (e == null) continue;
                    if (double.IsNaN(e.AltitudeNGF)) sans.Add(e);
                    else avec.Add(e);
                }
            }
            // Tri stable : on compare les altitudes, et l'index d'origine départage.
            List<int> index = new List<int>();
            for (int i = 0; i < avec.Count; i++) index.Add(i);
            index.Sort(delegate (int a, int b)
            {
                int c = avec[a].AltitudeNGF.CompareTo(avec[b].AltitudeNGF);
                return c != 0 ? c : a.CompareTo(b);
            });

            List<Etage> sortie = new List<Etage>();
            for (int i = 0; i < index.Count; i++) sortie.Add(avec[index[i]]);
            sortie.AddRange(sans);
            return sortie;
        }

        /// <summary>
        /// Libellé d'un étage : `RDC (+0.00 m)`, ou `Combles (altitude inconnue)`.
        /// Le signe est explicite, parce qu'une altitude NGF sans signe se lit mal.
        /// </summary>
        public static string Libelle(Etage e)
        {
            if (e == null) return null;
            string nom = (e.Nom ?? string.Empty).Trim();
            if (nom.Length == 0) nom = "(sans nom)";
            if (double.IsNaN(e.AltitudeNGF)) return nom + " (altitude inconnue)";
            string signe = e.AltitudeNGF < 0 ? "-" : "+";
            return nom + " (" + signe
                 + Math.Abs(e.AltitudeNGF).ToString("0.00", CultureInfo.InvariantCulture) + " m)";
        }

        /// <summary>
        /// Un nom d'étage utilisable : non vide, et sans les caractères qui empêcheraient
        /// de le taper dans une invite AutoCAD ou de le relire dans un dictionnaire.
        /// </summary>
        public static bool NomValide(string nom)
        {
            string n = (nom ?? string.Empty).Trim();
            if (n.Length == 0 || n.Length > 64) return false;
            // Les caractères interdits dans un nom de table AutoCAD, par prudence.
            return n.IndexOfAny(new[] { '<', '>', '/', '\\', '"', ':', ';', '?', '*', '|', ',', '=', '`' }) < 0;
        }

        /// <summary>
        /// L'étage auquel rapporter un profil en long : son altitude devient celle de la
        /// ligne de sol, et les autres niveaux se placent par rapport à elle.
        ///
        /// On retient le RDC quand il est déclaré et coté — c'est le niveau de référence
        /// d'un bâtiment français, et celui sur lequel courent les réseaux enterrés. Sinon
        /// le plus bas niveau coté, parce qu'un profil se lit depuis le bas. Rend null si
        /// aucun étage ne porte d'altitude : il n'y a alors rien à quoi se rapporter.
        /// </summary>
        public static Etage Reference(IList<Etage> etages)
        {
            if (etages == null) return null;
            Etage basse = null;
            foreach (Etage e in etages)
            {
                if (e == null || double.IsNaN(e.AltitudeNGF)) continue;
                bool reconnu;
                if (NiveauDepuisNom(e.Nom, out reconnu) == 0 && reconnu) return e;
                if (basse == null || e.AltitudeNGF < basse.AltitudeNGF) basse = e;
            }
            return basse;
        }

        /// <summary>
        /// Libellé d'un niveau sur un profil : son nom et sa hauteur AU-DESSUS de la
        /// référence — `R+1 (+3.00 m)`, comme l'app.
        ///
        /// Volontairement relatif : la ligne de sol porte déjà l'altitude absolue, et
        /// écrire « 3.00 NGF » pour une altitude déduite d'un nom laisserait croire à un
        /// relevé. Rend null si l'étage ou la référence n'est pas coté : un niveau sans
        /// altitude ne se dessine pas, il se signale.
        /// </summary>
        public static string LibelleCoupe(Etage e, double altitudeReference)
        {
            if (e == null || double.IsNaN(e.AltitudeNGF) || double.IsNaN(altitudeReference))
                return null;
            double d = e.AltitudeNGF - altitudeReference;
            string signe = d < 0 ? "-" : "+";
            return (string.IsNullOrWhiteSpace(e.Nom) ? "?" : e.Nom.Trim())
                 + " (" + signe
                 + Math.Abs(d).ToString("0.00", CultureInfo.InvariantCulture) + " m)";
        }

        /// <summary>
        /// L'étage dont l'altitude est la plus proche de celle demandée, ou null. Sert à
        /// retrouver « le sol » d'une branche de réseau quand l'altitude est connue.
        /// </summary>
        public static Etage LePlusProche(IList<Etage> etages, double altitude)
        {
            if (etages == null || double.IsNaN(altitude)) return null;
            Etage meilleur = null;
            double ecart = double.MaxValue;
            foreach (Etage e in etages)
            {
                if (e == null || double.IsNaN(e.AltitudeNGF)) continue;
                double d = Math.Abs(e.AltitudeNGF - altitude);
                if (d < ecart) { ecart = d; meilleur = e; }
            }
            return meilleur;
        }
    }
}
