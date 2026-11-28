using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Batiment;

namespace AutoCADExtensions.Modules
{
    /// <summary>Les trois natures d'aménagement extérieur de l'outil Mur de l'app.</summary>
    public enum NatureAmenagement
    {
        /// <summary>Muret : un mur bas, dessiné comme un mur.</summary>
        Muret,
        /// <summary>Clôture : un axe et des poteaux, PAS un contour à deux faces.</summary>
        Cloture,
        /// <summary>Bordure de voirie : un axe, un côté de chute, et son type.</summary>
        Bordure
    }

    /// <summary>Un type de bordure du catalogue.</summary>
    public sealed class TypeBordure
    {
        public string Code;
        public string Libelle;
        public double Epaisseur;
        public double Hauteur;
    }

    /// <summary>
    /// Murets, clôtures et bordures : les valeurs et la répartition des poteaux.
    ///
    /// Port de `KIND_DEFAULTS` et `BORDURES_NF_P98302` (`data/arod-wall-config.js`), qui
    /// sont eux-mêmes une copie fidèle de la v1.31. **Toutes les valeurs viennent de là** —
    /// aucune n'est de mon cru.
    ///
    /// Le CALQUE est celui que l'app utilise déjà pour son export DXF de ces trois natures
    /// (`DXF_LAYER_AMENAGEMENT`) : `A800-AMENAGEMENT EXTERIEUR`, qui fait partie des 27
    /// calques du gabarit. Ce n'est donc pas un calque inventé — c'est le seul du gabarit
    /// qui couvre l'extérieur, et l'app y envoie déjà ces éléments.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class AmenagementRules
    {
        /// <summary>Calque des trois natures : celui de l'export DXF de l'app.</summary>
        public static string Calque { get { return CalquesArod.AmenagementExterieur; } }

        // ─── Valeurs par nature (`KIND_DEFAULTS` de l'app) ───────────────────────

        /// <summary>Épaisseur par défaut (m).</summary>
        public static double Epaisseur(NatureAmenagement n)
        {
            switch (n)
            {
                case NatureAmenagement.Muret: return 0.20;
                case NatureAmenagement.Cloture: return 0.05;
                case NatureAmenagement.Bordure: return 0.15;
                default: return 0.20;
            }
        }

        /// <summary>Hauteur par défaut (m).</summary>
        public static double Hauteur(NatureAmenagement n)
        {
            switch (n)
            {
                case NatureAmenagement.Muret: return 0.80;
                case NatureAmenagement.Cloture: return 1.50;
                case NatureAmenagement.Bordure: return 0.15;
                default: return 0.80;
            }
        }

        /// <summary>Matériau par défaut.</summary>
        public static string Materiau(NatureAmenagement n)
        {
            return n == NatureAmenagement.Cloture ? "grillage" : "beton";
        }

        /// <summary>Libellé.</summary>
        public static string Libelle(NatureAmenagement n)
        {
            switch (n)
            {
                case NatureAmenagement.Muret: return "Muret";
                case NatureAmenagement.Cloture: return "Clôture";
                case NatureAmenagement.Bordure: return "Bordure";
                default: return "Aménagement";
            }
        }

        // ─── Poteaux de clôture ──────────────────────────────────────────────────

        /// <summary>Espacement des poteaux par défaut (m) — `poteau_espacement` de l'app.</summary>
        public const double EspacementPoteaux = 2.5;

        /// <summary>Rayon d'un poteau (m) — `POST_R_M` de `arod-elemlin-render.js`.</summary>
        public const double RayonPoteau = 0.04;

        /// <summary>Garde-fou : au-delà, l'espacement demandé est jugé inexploitable.</summary>
        public const int MaxPoteaux = 5000;

        /// <summary>
        /// Positions des poteaux le long de la LONGUEUR DÉVELOPPÉE — un arc compte pour son
        /// arc, pas pour sa corde, sinon les poteaux se resserreraient dans les virages.
        ///
        /// Trois règles reprises de `_renderCloture` :
        ///
        ///   • les abscisses valent `k · espacement` **exactement**, calculées à chaque fois
        ///     et non accumulées : une addition répétée dériverait sur une longue clôture ;
        ///   • le premier poteau est à 0, le dernier à la longueur totale si elle est un
        ///     multiple de l'espacement ;
        ///   • sur un tracé FERMÉ, le poteau de l'abscisse totale est celui du départ :
        ///     il n'est pas doublé.
        ///
        /// Rend les positions à plat (x, y, x, y…), vide si le tracé est inexploitable.
        /// </summary>
        public static double[] PositionsPoteaux(IList<double> pts, IList<double> bulges,
                                                double espacement, bool ferme)
        {
            List<double> sortie = new List<double>();
            if (pts == null || pts.Count < 4) return sortie.ToArray();
            if (!(espacement > 0)) espacement = EspacementPoteaux;

            double total = MurArc.LongueurChemin(pts, bulges);
            if (!(total > 0)) return sortie.ToArray();

            // Un espacement plus fin que ce garde-fou donnerait des milliers de poteaux :
            // c'est une saisie fautive, pas une clôture.
            if (total / espacement > MaxPoteaux) return sortie.ToArray();

            for (int k = 0; k <= MaxPoteaux; k++)
            {
                double s = k * espacement;
                if (s > total + 1e-6) break;
                if (ferme && s >= total - 1e-6) break;    // le 1er poteau n'est pas doublé

                double x, y;
                bool plafonne;
                if (!MurArc.PointSurChemin(pts, bulges, Math.Min(s, total), out x, out y, out plafonne))
                    break;
                sortie.Add(x);
                sortie.Add(y);
            }
            return sortie.ToArray();
        }

        // ─── Catalogue de bordures ───────────────────────────────────────────────

        /// <summary>
        /// Les quatorze types de bordure, dans l'ordre de l'app.
        ///
        /// Copie de `BORDURES_NF_P98302` (`data/arod-wall-config.js`), que l'app documente
        /// comme des épaisseurs et hauteurs **indicatives** reprises de la v1.31. La norme
        /// **NF P 98-302 est payante** : ces valeurs ne la reproduisent pas, elles sont
        /// celles que l'écosystème porte déjà, et c'est à ce titre qu'on les reprend. Pour
        /// un ouvrage à coter, c'est la norme qui tranche, pas cette table.
        /// </summary>
        public static readonly IList<TypeBordure> Bordures = new List<TypeBordure>
        {
            new TypeBordure { Code = "T1",     Libelle = "T1 — trottoir bas",       Epaisseur = 0.15, Hauteur = 0.15 },
            new TypeBordure { Code = "T2",     Libelle = "T2 — trottoir standard",  Epaisseur = 0.15, Hauteur = 0.20 },
            new TypeBordure { Code = "T3",     Libelle = "T3 — trottoir haut",      Epaisseur = 0.20, Hauteur = 0.25 },
            new TypeBordure { Code = "T4",     Libelle = "T4 — trottoir très haut", Epaisseur = 0.20, Hauteur = 0.30 },
            new TypeBordure { Code = "A1",     Libelle = "A1 — arasée plate",       Epaisseur = 0.15, Hauteur = 0.08 },
            new TypeBordure { Code = "A2",     Libelle = "A2 — arasée haute",       Epaisseur = 0.20, Hauteur = 0.15 },
            new TypeBordure { Code = "P1",     Libelle = "P1 — pied (chasse-roue)", Epaisseur = 0.12, Hauteur = 0.20 },
            new TypeBordure { Code = "P2",     Libelle = "P2 — pied haut",          Epaisseur = 0.15, Hauteur = 0.25 },
            new TypeBordure { Code = "CS1",    Libelle = "CS1 — caniveau simple",   Epaisseur = 0.20, Hauteur = 0.10 },
            new TypeBordure { Code = "CS2",    Libelle = "CS2 — caniveau double",   Epaisseur = 0.30, Hauteur = 0.10 },
            new TypeBordure { Code = "CS3",    Libelle = "CS3 — caniveau profond",  Epaisseur = 0.30, Hauteur = 0.15 },
            new TypeBordure { Code = "CS4",    Libelle = "CS4 — caniveau spécial",  Epaisseur = 0.40, Hauteur = 0.15 },
            new TypeBordure { Code = "I1",     Libelle = "I1 — îlot",               Epaisseur = 0.30, Hauteur = 0.18 },
            new TypeBordure { Code = "pierre", Libelle = "Bordure pierre (custom)", Epaisseur = 0.20, Hauteur = 0.20 }
        }.AsReadOnly();

        /// <summary>Un type de bordure par son code, insensible à la casse ; null si inconnu.</summary>
        public static TypeBordure BordureDe(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return null;
            string c = code.Trim();
            for (int i = 0; i < Bordures.Count; i++)
            {
                if (string.Equals(Bordures[i].Code, c, StringComparison.OrdinalIgnoreCase))
                    return Bordures[i];
            }
            return null;
        }
    }
}
