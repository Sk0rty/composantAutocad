using System.Collections.Generic;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Élément de colonne de chute à insérer.</summary>
    public enum ElementColonne
    {
        Cote,       // C00 — cote
        Raccord,    // C01 — raccord
        Depart,     // C02 — départ
        Colonne,    // C03 — colonne
        Dau         // C04 — dauphin (DAU)
    }

    /// <summary>
    /// Configuration du module Assainissement : charte de dessin AROD, catalogue des
    /// blocs de colonne, et mémoire de session (dernier matériau / diamètre / effluent
    /// saisis — même principe que WallConfig pour les largeurs de mur).
    /// </summary>
    public static class ColonneConfig
    {
        // ── Charte de dessin ────────────────────────────────────────────────────
        // Calque vérifié sur le gabarit AROD (logique_metier_plan_arod.md §3) : les
        // ouvrages d'assainissement (regards, tés, siphons, colonnes) y sont tous.
        public const string LayerName = "A600-ELEMENT ASSAINISSEMENT";

        /// <summary>Hauteur des étiquettes de plan, relevée sur les plans AROD.</summary>
        public const double TextHeight = 0.17;

        /// <summary>Style de texte des étiquettes (celui du gabarit).</summary>
        public const string TextStyle = "Standard";

        // ── Blocs de colonne ────────────────────────────────────────────────────
        // Les blocs réels s'appellent C00Cote, C01Raccord, C02Depart, C03Colonne,
        // C04DAU — mais le suffixe exact varie d'un gabarit à l'autre. On ne résout
        // donc QUE par préfixe, à l'exécution, dans la table des blocs du dessin.
        public static readonly Dictionary<ElementColonne, string> BlockPrefix =
            new Dictionary<ElementColonne, string>
            {
                { ElementColonne.Cote,    "C00" },
                { ElementColonne.Raccord, "C01" },
                { ElementColonne.Depart,  "C02" },
                { ElementColonne.Colonne, "C03" },
                { ElementColonne.Dau,     "C04" }
            };

        /// <summary>Tailles disponibles dans les états de visibilité des blocs C00…C04.</summary>
        public static readonly int[] TaillesBloc = { 75, 100, 125, 150 };

        /// <summary>
        /// Noms possibles de la propriété dynamique de visibilité, selon la langue de
        /// l'AutoCAD qui a créé le bloc. La recherche par valeurs autorisées reste le
        /// filet de sécurité (voir ColonneCommands.SetVisibiliteState).
        /// </summary>
        public static readonly string[] VisibilityPropertyNames =
            { "Visibilité", "Visibilite", "Visibility", "Vue" };

        // ── Vocabulaire ─────────────────────────────────────────────────────────
        /// <summary>Codes matériau, tels qu'ils s'écrivent sur le plan (FØ125, GØ150…).</summary>
        public static readonly string[] Materiaux = { "F", "PVC", "Cu", "Pb", "Zn", "A", "G", "PP" };

        /// <summary>Préfixes d'effluent. "" = pas de préfixe.</summary>
        public static readonly string[] Effluents = { "", "EU", "EP", "EPM" };

        // ── Mémoire de session ──────────────────────────────────────────────────
        public static string DernierMateriau { get; set; } = "F";
        public static double DernierDiametre { get; set; } = 100.0;
        public static string DernierEffluent { get; set; } = "";
        public static bool DernierPlein { get; set; } = false;
        public static ElementColonne DernierElement { get; set; } = ElementColonne.Colonne;

        /// <summary>
        /// Dernière distance saisie pour le placement par deux axes décalés. Mémorisée
        /// parce qu'un relevé enchaîne souvent des colonnes à la même distance du même
        /// mur ; proposée, jamais imposée — c'est une mesure, et elle se saisit.
        /// </summary>
        public static double DerniereDistanceOffset { get; set; } = ColonneOffsetRules.DistanceDefaut;
    }
}
