namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// Configuration de la commande GRILLE (grille avaloir, EP). Une grille avaloir est
    /// un ouvrage carré exactement comme un regard : seuls changent les noms de blocs et
    /// le préfixe de repère. La charte de plan reste celle de <see cref="ColonneConfig"/>,
    /// la hauteur d'étiquette celle de <see cref="RegardConfig.TextHeight"/> (0,2).
    /// </summary>
    public static class GrilleConfig
    {
        /// <summary>
        /// Préfixe des blocs par dimension du gabarit. Relevé dans
        /// `app/ui-v2/data/_trame-arod-extrait.dxf` : « Grille 30x30 », « 40x40 »,
        /// « 50x50 », « 60x60 » — quatre tailles, PAS de 20x20 (bien que l'étiquette
        /// interne du bloc dynamique en montre une). D'où la découverte à l'exécution.
        /// </summary>
        public const string BlockPrefix = BlocsPiecesNoms.GrillePrefixe;

        /// <summary>
        /// Bloc DYNAMIQUE du gabarit, qui imbrique les « Grille NxN » — vérifié dans le
        /// DXF. Son étiquette interne suit le même moule que le regard : « G1 / 40x40 /
        /// Fe : 0.00 », hauteur 0,2.
        /// </summary>
        public const string BlockGeometrie = BlocsPiecesNoms.GrilleGeometrie;

        /// <summary>
        /// Préfixe de repère d'une grille avaloir : « G » (vocabulaire contrôlé AROD,
        /// `vocabulaire_controle_arod.md` — « Grille avaloir G », « Grille caniveau C »).
        /// </summary>
        public const string PrefixeRepere = BlocsPiecesNoms.GrillePrefixeRepere;

        /// <summary>Mémoire de session de la famille « grille avaloir ».</summary>
        internal static readonly MemoireOuvrage Memoire = new MemoireOuvrage { CoteCm = 40.0 };

        /// <summary>Ce qui distingue une grille d'un regard : rien que des noms.</summary>
        internal static OuvrageCarreSpec Spec()
        {
            return new OuvrageCarreSpec
            {
                LibelleGenitif = "de la grille",
                BlocPrefix = BlockPrefix,
                BlocGeometrie = BlockGeometrie,
                PrefixeRepere = PrefixeRepere,
                Memoire = Memoire
            };
        }
    }
}
