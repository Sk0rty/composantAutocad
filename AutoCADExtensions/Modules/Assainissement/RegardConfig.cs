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

        /// <summary>
        /// Hauteur des étiquettes de REGARD : **0,2** — et non 0,17 comme les étiquettes de
        /// canalisation de <see cref="ColonneConfig.TextHeight"/>. Relevé dans le gabarit réel
        /// (`app/ui-v2/data/_trame-arod-extrait.dxf`, MTEXT « R1\P120x120\PFe : 0.85 »,
        /// code 40 = 0.2, code 71 = 1 haut-gauche). La doc annonçait 0,35–0,6 : c'est faux.
        /// </summary>
        public const double TextHeight = 0.20;

        // ── Mémoire de session ──────────────────────────────────────────────────
        /// <summary>Dernière cote saisie (cm) — proposée par défaut à l'appel suivant.</summary>
        public static double DerniereCoteCm { get; set; } = 60.0;

        /// <summary>Dernier fil d'eau saisi (m, texte libre ; "" = non renseigné).</summary>
        public static string DernierFilEau { get; set; } = "";
    }
}
