namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// Configuration de la commande REGARD. Le calque, la hauteur de texte et le style
    /// sont ceux de <see cref="ColonneConfig"/> — c'est la même charte de plan, et la
    /// dupliquer, c'est se préparer à ce que les deux divergent.
    /// </summary>
    public static class RegardConfig
    {
        /// <summary>
        /// Préfixe des blocs de regard du gabarit : « Regard 20x20 » … « Regard 120x120 »
        /// (carrés, cotes en CENTIMÈTRES). Les tailles réellement présentes ne sont pas
        /// figées ici : elles sont découvertes dans la table des blocs du dessin
        /// (voir RegardCommands.TaillesDisponibles).
        /// </summary>
        public const string BlockPrefix = "Regard";

        /// <summary>Préfixe du repère des regards (vocabulaire contrôlé AROD : R01, R1…).</summary>
        public const string PrefixeRepere = "R";

        // ── Mémoire de session ──────────────────────────────────────────────────
        /// <summary>Dernière cote saisie (cm) — proposée par défaut à l'appel suivant.</summary>
        public static double DerniereCoteCm { get; set; } = 60.0;
    }
}
