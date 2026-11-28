using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace AutoCADExtensions.Modules.Canalisations
{
    /// <summary>Une série de diamètres normalisés, avec sa provenance.</summary>
    public sealed class SerieDiametres
    {
        /// <summary>Norme ou référence du produit, telle qu'elle est à la bibliothèque.</summary>
        public string Norme;
        /// <summary>Ce que le nombre désigne : DN intérieur, ou DN/OD extérieur.</summary>
        public string TypeDN;
        /// <summary>Les diamètres, en millimètres.</summary>
        public ReadOnlyCollection<double> Dn;
        /// <summary>Source citée par la bibliothèque.</summary>
        public string Source;
    }

    /// <summary>
    /// Les diamètres par matériau — et la fin du poste `a_verifier`.
    ///
    /// **Le relevé a changé la nature du blocage.** Je notais « trois diamètres
    /// `a_verifier` (acier EN 1123-2, PP EN 1451-1, cuivre), qui demandent des normes
    /// payantes ». C'était faux sur les trois points :
    ///
    /// 1. la bibliothèque de pièces de la maison
    ///    (`skills/arod-pieces/references/bibliotheque_produits.json`) porte un bloc
    ///    `normes_produits` avec **sept séries de DN sourcées**, plus un bloc
    ///    `diametres_courants_mm` avec la série d'évacuation du DTU et **les diamètres de
    ///    fonte relevés sur les étiquettes du gabarit** ;
    /// 2. le **PP y est résolu** : `NF EN 1852-1` + `NF EN 13476-2`, DN/OD
    ///    110 à 500, sourcé sur le dossier technique PP MASTER. Ce n'est PAS
    ///    `NF EN 1451-1`, que l'extension citait sans source — et la bibliothèque précise
    ///    que le PP est le « matériau imposé AROD » pour l'enterré gravitaire ;
    /// 3. le **cuivre** et l'**acier** ne sont pas bloqués par une norme payante mais par
    ///    la bibliothèque elle-même : le cuivre y figure avec `norme = "—"` et pour seule
    ///    source « légende du gabarit », et l'**acier n'y figure pas du tout** parmi ses
    ///    17 codes. Il n'y a donc rien à aller chercher : il y a à le DIRE.
    ///
    /// Au passage, `CanalisationRules` citait `data/diametres_canalisations.md` comme son
    /// référentiel. **Ce fichier n'existe pas** dans le dépôt de l'app. La référence
    /// correcte est la bibliothèque de pièces, et elle est corrigée.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class DiametresRules
    {
        private static SerieDiametres S(string norme, string typeDn, string source,
                                        params double[] dn)
        {
            return new SerieDiametres
            {
                Norme = norme,
                TypeDN = typeDn,
                Dn = new ReadOnlyCollection<double>(new List<double>(dn)),
                Source = source
            };
        }

        /// <summary>DN intérieur : le nombre est le diamètre INTÉRIEUR.</summary>
        public const string DnInterieur = "DN (diamètre intérieur nominal)";
        /// <summary>DN/OD : le nombre est le diamètre EXTÉRIEUR.</summary>
        public const string DnExterieur = "DN/OD (diamètre extérieur)";

        /// <summary>
        /// Fonte de bâtiment, `NF EN 877`. DN intérieur.
        /// </summary>
        public static readonly SerieDiametres FonteBatiment = S(
            "NF EN 877 ; ISO 6594", DnInterieur,
            "NF EN 877 (AFNOR) ; Guide PAM",
            40, 50, 75, 100, 125, 150, 200, 250, 300, 400, 500, 600);

        /// <summary>Fonte ductile de réseau, `NF EN 598`. DN intérieur.</summary>
        public static readonly SerieDiametres FonteDuctile = S(
            "NF EN 598 ; ISO 7186", DnInterieur,
            "NF EN 598 (AFNOR) ; Electrosteel ; Frans Bonhomme",
            80, 100, 125, 150, 200, 250, 300, 400, 500, 600);

        /// <summary>PVC-U d'assainissement ENTERRÉ, `NF EN 1401-1`. DN/OD.</summary>
        public static readonly SerieDiametres PvcEnterre = S(
            "NF EN 1401-1", DnExterieur,
            "NF EN 1401-1 (AFNOR) ; DYKA + Wavin Eco-TP",
            110, 125, 160, 200, 250, 315, 400, 500, 630);

        /// <summary>Grès vitrifié, `NF EN 295`. DN intérieur.</summary>
        public static readonly SerieDiametres Gres = S(
            "NF EN 295 (parties 1 à 7)", DnInterieur,
            "NF EN 295-1..-7 (AFNOR) ; marque NF121",
            100, 125, 150, 200, 250, 300);

        /// <summary>Béton armé, `NF EN 1916`. DN intérieur.</summary>
        public static readonly SerieDiametres Beton = S(
            "NF EN 1916 + NF P 16-345-2", DnInterieur,
            "NF EN 1916 + NF P 16-345-2 (AFNOR) ; CERIB",
            300, 400, 500, 600, 800, 1000, 1200);

        /// <summary>
        /// Polypropylène d'assainissement enterré, `NF EN 1852-1`. DN/OD.
        ///
        /// **C'est la série qui lève le `a_verifier` du PP** — et elle montre que
        /// `NF EN 1451-1`, que l'extension citait, n'est pas la référence de la maison.
        /// La bibliothèque note le PP comme « matériau imposé AROD » pour l'enterré.
        /// </summary>
        public static readonly SerieDiametres PpEnterre = S(
            "NF EN 1852-1 ; NF EN 13476-2", DnExterieur,
            "PP MASTER (Pipelife), dossier technique ; index normes_produits",
            110, 125, 160, 200, 250, 315, 400, 500);

        /// <summary>
        /// Série d'évacuation de BÂTIMENT du DTU, tous matériaux plastiques confondus.
        /// C'est la série que la bibliothèque donne sous `evacuation_batiment_DTU` : elle
        /// n'est pas propre à un matériau, d'où son emploi pour les tubes d'évacuation en
        /// élévation.
        /// </summary>
        public static readonly SerieDiametres EvacuationBatiment = S(
            "DTU 60.1 / série d'évacuation bâtiment", DnExterieur,
            "bibliotheque_produits.json, bloc diametres_courants_mm",
            32, 40, 50, 63, 75, 90, 100, 110, 125, 160, 200);

        /// <summary>
        /// Les diamètres de fonte **relevés sur les étiquettes du gabarit AROD** lui-même.
        ///
        /// Pas une norme : un relevé. Et il contient des valeurs que `NF EN 877` n'a pas
        /// — `135` et `180` — ce qui est exactement pourquoi il est conservé à part.
        /// </summary>
        public static readonly SerieDiametres FonteGabarit = S(
            "relevé sur les étiquettes du gabarit AROD", DnInterieur,
            "bibliotheque_produits.json, diametres_courants_mm.fonte_gabarit_AROD"
            + " (logique_metier §2.2)",
            75, 100, 125, 135, 150, 180, 200, 250, 300);

        /// <summary>
        /// La série d'un code matériau, selon qu'on est enterré ou en élévation. Null
        /// quand la bibliothèque n'en donne pas — et <see cref="Pourquoi"/> dit alors
        /// pourquoi.
        ///
        /// La situation compte pour le PVC et le PP, et ce n'est pas un raffinement : la
        /// bibliothèque distingue le tube de bâtiment du tube enterré par un **code
        /// différent** (`PVC` contre `PVC-A`), avec deux normes et deux séries. Le même
        /// matériau n'a donc pas les mêmes diamètres selon où il est posé.
        /// </summary>
        public static SerieDiametres Serie(string codeMateriau, bool enterre)
        {
            string c = (codeMateriau ?? string.Empty).Trim().ToUpperInvariant();
            switch (c)
            {
                case "F":   return FonteBatiment;
                case "FD":  return FonteDuctile;
                case "G":   return Gres;
                case "B":
                case "BA":  return Beton;
                case "PVC": return enterre ? PvcEnterre : EvacuationBatiment;
                case "PP":  return enterre ? PpEnterre : null;
                default:    return null;
            }
        }

        /// <summary>
        /// Pourquoi il n'y a pas de série, en clair. Null quand il y en a une.
        ///
        /// C'est le cœur du travail : le blocage n'est pas une norme inaccessible, c'est
        /// une absence dans le référentiel de la maison, et le dire est plus utile que de
        /// combler avec une série trouvée ailleurs.
        /// </summary>
        public static string Pourquoi(string codeMateriau, bool enterre)
        {
            if (Serie(codeMateriau, enterre) != null) return null;
            string c = (codeMateriau ?? string.Empty).Trim().ToUpperInvariant();

            switch (c)
            {
                case "CU":
                    return "Le cuivre figure à la bibliothèque de pièces avec"
                         + " « norme : — » et pour seule source la légende du gabarit :"
                         + " aucune série de DN n'y est donnée. Le Ø reste libre.";
                case "A":
                    return "L'acier ne figure PAS parmi les 17 codes matériau de la"
                         + " bibliothèque de pièces. Il n'y a donc ni norme ni série à citer"
                         + " ici. Le Ø reste libre.";
                case "PB":
                    return "Le plomb est noté « ancien » à la bibliothèque, sans série en"
                         + " vigueur : un tube de plomb se mesure, il ne se choisit pas dans"
                         + " un catalogue. Le Ø reste libre.";
                case "ZN":
                    return "Le zinc figure à la bibliothèque avec « norme : — », pour les"
                         + " descentes EP : aucune série de DN. Le Ø reste libre.";
                case "PP":
                    return "La bibliothèque ne donne la série du PP que pour l'ENTERRÉ"
                         + " (NF EN 1852-1, où il est le matériau imposé AROD). En élévation,"
                         + " elle n'en donne aucune. Le Ø reste libre.";
                default:
                    return "Aucune série de DN pour ce code à la bibliothèque de pièces."
                         + " Le Ø reste libre.";
            }
        }

        /// <summary>
        /// Le diamètre de la série le plus proche d'une valeur, ou NaN si la série est
        /// vide. Sert à DIRE qu'une saisie sort de la série, sans la refuser : les séries
        /// de la bibliothèque sont dites « courantes », pas exhaustives.
        /// </summary>
        public static double PlusProche(SerieDiametres serie, double valeur)
        {
            if (serie == null || serie.Dn == null || serie.Dn.Count == 0) return double.NaN;
            if (double.IsNaN(valeur) || double.IsInfinity(valeur)) return double.NaN;

            double meilleur = serie.Dn[0];
            double ecart = Math.Abs(valeur - meilleur);
            foreach (double d in serie.Dn)
            {
                double e = Math.Abs(valeur - d);
                if (e < ecart) { ecart = e; meilleur = d; }
            }
            return meilleur;
        }

        /// <summary>Vrai si la valeur est exactement dans la série.</summary>
        public static bool DansLaSerie(SerieDiametres serie, double valeur)
        {
            if (serie == null || serie.Dn == null) return false;
            foreach (double d in serie.Dn)
            {
                if (Math.Abs(d - valeur) < 1e-9) return true;
            }
            return false;
        }

        /// <summary>La série en clair : `110 · 125 · 160 · 200…`.</summary>
        public static string Texte(SerieDiametres serie)
        {
            if (serie == null || serie.Dn == null || serie.Dn.Count == 0) return null;
            List<string> l = new List<string>();
            foreach (double d in serie.Dn)
            {
                l.Add(d.ToString("0.##", CultureInfo.InvariantCulture));
            }
            return string.Join(" · ", l.ToArray());
        }
    }
}
