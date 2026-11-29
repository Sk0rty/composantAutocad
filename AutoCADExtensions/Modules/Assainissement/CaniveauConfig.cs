namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// Configuration de la commande CANIVEAU (grille caniveau, EP).
    ///
    /// Un caniveau n'est PAS un ouvrage carré : c'est un élément LINÉAIRE. Relevé dans
    /// `app/ui-v2/data/_trame-arod-extrait.dxf` : `G00caniveau` mesure 2,4544 × 0,25 m,
    /// contient une LWPOLYLINE et un MTEXT statique « caniveau-grille » en hauteur 0,12,
    /// et n'a AUCUNE propriété dynamique — ni états de visibilité, ni paramètre
    /// d'étirement. D'où un geste différent : point d'insertion + direction, pas de cote.
    /// </summary>
    public static class CaniveauConfig
    {
        /// <summary>Bloc du gabarit (non dynamique, longueur fixe ≈ 2,45 m).</summary>
        public const string BlockCaniveau = BlocsPiecesNoms.Caniveau;

        /// <summary>
        /// Préfixe de repère d'une grille caniveau : « C » (vocabulaire contrôlé AROD).
        /// ⚠ Le même « C » désigne aussi une colonne à l'import Canalyse — ambiguïté connue
        /// et tracée côté app (`canalyse_std_to_projet.py`), sans effet ici.
        /// </summary>
        public const string PrefixeRepere = BlocsPiecesNoms.CaniveauPrefixeRepere;

        /// <summary>Mémoire de session de la famille « caniveau » (fil d'eau seul).</summary>
        internal static readonly MemoireOuvrage Memoire = new MemoireOuvrage();
    }
}
