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
        /// (voir OuvrageCarre.TaillesDisponibles).
        /// </summary>
        public const string BlockPrefix = "Regard";

        /// <summary>
        /// Bloc DYNAMIQUE du gabarit portant la géométrie du regard carré. Relevé dans
        /// `app/ui-v2/data/_trame-arod-extrait.dxf` : il imbrique les blocs `Regard NxN`
        /// et son paramètre de visibilité vaut le CÔTÉ EN CM (« 50 »). Absent du dessin,
        /// la commande retombe sur le bloc `Regard NxN` correspondant.
        /// </summary>
        public const string BlockGeometrie = "R01Carre";

        /// <summary>
        /// Bloc d'ÉTIQUETTE du gabarit. Vérifié : il ne contient QUE trois ATTDEF, aucun
        /// texte statique — chaque attribut porte donc tout son contenu, « Fe : » compris.
        /// Hauteur des attributs : 0,2.
        /// </summary>
        public const string BlockEtiquette = BlocsPiecesNoms.RegardEtiquette;

        /// <summary>Tag du repère (valeur par défaut du gabarit : « R1 »).</summary>
        public const string TagNom = BlocsPiecesNoms.RegardTagNom;
        /// <summary>Tag des dimensions (valeur par défaut du gabarit : vide).</summary>
        public const string TagDimension = BlocsPiecesNoms.RegardTagDimension;
        /// <summary>Tag du fil d'eau (valeur par défaut du gabarit : « - »).</summary>
        public const string TagFilEau = BlocsPiecesNoms.RegardTagFilEau;

        /// <summary>Ce qu'écrit le gabarit quand le fil d'eau n'est pas connu.</summary>
        public const string FilEauInconnu = BlocsPiecesNoms.RegardFilEauInconnu;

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
        /// <summary>Mémoire de session de la famille « regard ».</summary>
        internal static readonly MemoireOuvrage Memoire = new MemoireOuvrage();

        /// <summary>Ce qui distingue un regard d'une grille : rien que des noms.</summary>
        internal static OuvrageCarreSpec Spec()
        {
            return new OuvrageCarreSpec
            {
                LibelleGenitif = "du regard",
                BlocPrefix = BlockPrefix,
                BlocGeometrie = BlockGeometrie,
                PrefixeRepere = PrefixeRepere,
                Memoire = Memoire,
                // Le regard, et lui seul, offre le choix du cadre et de la chambre : le
                // gabarit n'a ni grille rectangulaire ni chambre de grille.
                FormeAuChoix = true
            };
        }
    }
}
