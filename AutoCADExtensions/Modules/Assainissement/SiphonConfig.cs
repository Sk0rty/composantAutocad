namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// Configuration de la commande SIPHON — siphons de sol et siphons té.
    ///
    /// Blocs relevés dans le gabarit : `Siphon de sol` (2 CIRCLE + 4 LINE) et `Siphon Té`
    /// (2 ARC + 5 LINE), tous deux statiques et posés sur le calque des ouvrages
    /// (6 et 5 instances réelles dans l'extrait, toutes sur `A600-ELEMENT ASSAINISSEMENT`).
    /// </summary>
    public static class SiphonConfig
    {
        /// <summary>Bloc du siphon de sol.</summary>
        public const string BlockSol = BlocsPiecesNoms.SiphonSol;

        /// <summary>Bloc du siphon té.</summary>
        public const string BlockTe = BlocsPiecesNoms.SiphonTe;

        /// <summary>Préfixe du repère (vocabulaire contrôlé AROD : « Siphon de sol SPH »).</summary>
        public const string PrefixeRepere = BlocsPiecesNoms.SiphonPrefixeRepere;

        internal static readonly OuvragePonctuelSpec Spec = new OuvragePonctuelSpec
        {
            LibelleGenitif = "du siphon",
            PrefixeRepere = PrefixeRepere,
            // Contrairement au té, le siphon est bien sur le calque des ouvrages.
            CalqueSymbole = ColonneConfig.LayerName,
            Variantes = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, string>>
            {
                new System.Collections.Generic.KeyValuePair<string, string>("Sol", BlockSol),
                new System.Collections.Generic.KeyValuePair<string, string>("Te", BlockTe)
            }
        };
    }
}
