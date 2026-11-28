namespace AutoCADExtensions.Modules.Canalisations
{
    /// <summary>
    /// Charte de dessin des canalisations, relevée dans le gabarit réel
    /// (`app/ui-v2/data/_trame-arod-extrait.dxf`) — pas dans la doc, qui se contredit
    /// sur plusieurs points.
    /// </summary>
    public static class CanalisationConfig
    {
        /// <summary>
        /// Bloc du gabarit qui porte la flèche de sens d'écoulement ET son étiquette.
        /// Relevé : 1 HATCH + 3 LINE (tous sur le calque 0, donc la flèche prend la
        /// COULEUR DE SON INSERT, c'est-à-dire celle de la canalisation) et **un ATTDEF
        /// `CANA`**, hauteur 0,17, justification haut-gauche, valeur par défaut `F%%C100`.
        /// </summary>
        public const string BlockFleche = "Flèche canalisation";

        /// <summary>Tag de l'attribut d'étiquette de la flèche.</summary>
        public const string TagEtiquette = "CANA";

        /// <summary>
        /// Hauteur de l'étiquette : 0,17 — celle de l'ATTDEF du bloc, et celle du seul
        /// MTEXT de diamètre du gabarit (« FØ75 »). C'est aussi celle des étiquettes de
        /// COLONNE. À ne pas confondre avec les 0,2 des ouvrages (regards, grilles).
        /// </summary>
        public const double HauteurEtiquette = 0.17;

        /// <summary>
        /// Calque de l'étiquette quand on retombe sur un MTEXT libre, faute de la flèche
        /// du gabarit : `A600-ELEMENT ASSAINISSEMENT`, relevé sur le MTEXT « FØ75 ».
        /// </summary>
        public static string CalqueEtiquette { get { return Modules.CalquesArod.ElementAssainissement; } }

        /// <summary>Style de texte, comme le reste du module.</summary>
        public const string StyleTexte = "Standard";

        // ── Mémoire de session ──────────────────────────────────────────────────
        /// <summary>Dernier effluent saisi (EU / EP / Unitaire).</summary>
        public static string Effluent { get; set; } = "EU";

        /// <summary>Dernière situation saisie.</summary>
        public static Situation Situation { get; set; } = Situation.Enterree;

        /// <summary>Dernier code matériau saisi.</summary>
        public static string Materiau { get; set; } = "PVC";

        /// <summary>Dernier diamètre saisi, en millimètres.</summary>
        public static double DiametreMm { get; set; } = 100;

        /// <summary>
        /// Pente par défaut des canalisations (% descendants), mémorisée pour la session.
        /// 2 % comme l'app (`PENTE_DEFAUT_POURCENT` de `arod-fil-eau.js`).
        /// </summary>
        public static double PentePourcent { get; set; } =
            Modules.Assainissement.FilEauRules.PenteDefautPourcent;
    }
}
