namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// Les NOMS des blocs de pièces du gabarit — tés et siphons — et leurs préfixes de
    /// repère, **isolés dans un fichier PUR**.
    ///
    /// `TeConfig` et `SiphonConfig` les portaient déjà, mais ces deux classes construisent
    /// un `OuvragePonctuelSpec`, qui est un type du dialogue AutoCAD : le banc de test ne
    /// peut donc pas les compiler. Plutôt que de retaper « Té de visite » dans les règles —
    /// deux façons d'écrire le même nom dans le même module, donc une divergence qui finit
    /// par se voir —, les noms descendent ici et les deux Config les relisent.
    ///
    /// C'est le même geste que `TypesDeLigneNoms`, pour la même raison.
    ///
    /// Tous relevés dans le gabarit (`app/ui-v2/data/_trame-arod-extrait.dxf`) ; les
    /// préfixes de repère viennent du vocabulaire contrôlé
    /// (`vocabulaire_controle_arod.md` §2 : « Té de visite **T** », « Siphon de sol
    /// **SPH** »).
    /// </summary>
    public static class BlocsPiecesNoms
    {
        /// <summary>Bloc du té de visite (2 LWPOLYLINE).</summary>
        public const string TeVisite = "Té de visite";

        /// <summary>Bloc du té pied de chute (3 LINE + 1 CIRCLE).</summary>
        public const string TePiedDeChute = "Té pied de chute";

        /// <summary>Préfixe de repère du té.</summary>
        public const string TePrefixeRepere = "T";

        /// <summary>Bloc du siphon de sol (2 CIRCLE + 4 LINE).</summary>
        public const string SiphonSol = "Siphon de sol";

        /// <summary>
        /// Bloc du siphon té (2 ARC + 5 LINE), que la légende du gabarit nomme « siphon de
        /// parcours **avec té de visite** » : il vaut donc pour les deux familles.
        /// </summary>
        public const string SiphonTe = "Siphon Té";

        /// <summary>
        /// Bloc du siphon de parcours « nu ». Il est dans le gabarit mais **aucune
        /// commande ne le pose** : le README du module le range parmi les « autres blocs du
        /// gabarit sans commande », avec `EP Dauphin` et `Départ de chute`.
        /// </summary>
        public const string SiphonParcours = "sphParcours";

        /// <summary>Préfixe de repère du siphon.</summary>
        public const string SiphonPrefixeRepere = "SPH";

        /// <summary>Bloc de la descente EP en dauphin (code `DAU`).</summary>
        public const string EpDauphin = "EP Dauphin";

        /// <summary>
        /// Préfixe des blocs de grille avaloir, cotés en cm : `Grille 30x30` …
        /// `Grille 60x60`. Quatre tailles au gabarit.
        /// </summary>
        public const string GrillePrefixe = "Grille";

        /// <summary>Bloc dynamique de grille (états par dimension).</summary>
        public const string GrilleGeometrie = "G01grille";

        /// <summary>Préfixe de repère de la grille avaloir.</summary>
        public const string GrillePrefixeRepere = "G";

        /// <summary>
        /// Bloc de la grille caniveau. **Non dynamique** et de longueur fixe : relevé dans
        /// le DXF à 2,4544 × 0,25 m, une LWPOLYLINE et un MTEXT statique
        /// « caniveau-grille », sans aucun paramètre d'étirement.
        /// </summary>
        public const string Caniveau = "G00caniveau";

        /// <summary>Bloc de l'étiquette de regard, aux trois attributs du gabarit.</summary>
        public const string RegardEtiquette = "txtRegard";

        /// <summary>Tag du repère sur l'étiquette de regard.</summary>
        public const string RegardTagNom = "NOM";

        /// <summary>Tag des dimensions sur l'étiquette de regard.</summary>
        public const string RegardTagDimension = "DIMENSIONREGARD";

        /// <summary>
        /// Tag du fil d'eau sur l'étiquette de regard. **C'est la seule cote que
        /// l'étiquette porte** : il n'y a d'attribut ni pour le tampon ni pour la
        /// profondeur.
        /// </summary>
        public const string RegardTagFilEau = "FILEAUREGARD";

        /// <summary>La valeur que le gabarit écrit pour un fil d'eau inconnu.</summary>
        public const string RegardFilEauInconnu = "-";

        /// <summary>
        /// Préfixe de repère de la grille caniveau. **Le même `C` désigne aussi une
        /// colonne** à l'import Canalyse — ambiguïté connue et tracée.
        /// </summary>
        public const string CaniveauPrefixeRepere = "C";
    }
}
