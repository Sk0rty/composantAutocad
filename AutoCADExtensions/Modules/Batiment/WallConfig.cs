using Autodesk.AutoCAD.Colors;

namespace AutoCADExtensions.Modules.Batiment
{
    /// <summary>
    /// Types de murs disponibles
    /// </summary>
    public enum WallType
    {
        Basement,      // Mur de sous-sol
        GroundFloor,   // Mur de RDC
        Partition,     // Cloison
        /// <summary>
        /// Muret d'aménagement extérieur. Dessiné comme un mur — contour à deux faces,
        /// arcs, justification, guides — mais plus bas et sur `A800`. Les valeurs viennent
        /// de `KIND_DEFAULTS` de l'app, via <see cref="Modules.AmenagementRules"/>.
        /// </summary>
        Muret
    }

    /// <summary>
    /// Configuration des murs
    /// </summary>
    public static class WallConfig
    {
        // Propriétés par défaut
        public static double DefaultWidth { get; set; } = 0.20;  // 20 cm
        public static double DefaultHeight { get; set; } = 2.50; // 2.5 m

        // Largeur par type. Ces valeurs ne sont PAS `readonly` : la dernière largeur
        // saisie pour un type est mémorisée dans la session, comme l'outil Mur de l'app
        // (`getLastWidth` / `setLastWidth`). Valeurs de départ relevées dans
        // `app/ui-v2/data/arod-wall-config.js` : ssol 0,25 · rdc 0,20 · cloison 0,10.
        private static double BasementWallWidth = 0.25;    // 25 cm
        private static double GroundFloorWallWidth = 0.20; // 20 cm
        private static double PartitionWallWidth = 0.10;   // 10 cm

        /// <summary>
        /// Justification courante du tracé : le tracé cliqué est-il l'axe du mur, sa face
        /// extérieure ou sa face intérieure. Conservée d'une commande à l'autre dans la
        /// session — on dessine rarement un seul mur.
        /// </summary>
        public static Justification Justification { get; set; } = Justification.Axe;

        /// <summary>Faces échangées (touche « Inverser »).</summary>
        public static bool Inverse { get; set; } = false;

        /// <summary>
        /// Remplissage de l'intérieur des murs, posé sur les calques `AH*`.
        ///
        /// **Solide par défaut** : c'est ce que le gabarit porte sur chacun des trois
        /// calques de hachures. Voir <see cref="HachureMurRules"/> pour les deux autorités
        /// et pourquoi celle-ci gagne.
        /// </summary>
        public static RemplissageMur Remplissage { get; set; } = RemplissageMur.Solide;

        /// <summary>
        /// Aides de tracé actives (touche « Guides »). Le réglage est PARTAGÉ avec les
        /// autres commandes qui tracent — canalisations, clôtures, bordures — et vit donc
        /// dans <see cref="Modules.SaisiePoint"/> ; cette propriété n'est plus qu'un accès
        /// pour `MURCONFIG`.
        /// </summary>
        public static bool Guides
        {
            get { return Modules.SaisiePoint.GuidesActives; }
            set { Modules.SaisiePoint.GuidesActives = value; }
        }

        private static readonly double BasementWallHeight = 2.50;    // 2.5 m
        private static readonly double GroundFloorWallHeight = 2.50; // 2.5 m
        private static readonly double PartitionWallHeight = 2.50;   // 2.5 m

        /// <summary>
        /// Obtient la largeur du mur selon son type
        /// </summary>
        public static double GetWidth(WallType wallType)
        {
            switch (wallType)
            {
                case WallType.Basement:
                    return BasementWallWidth;
                case WallType.GroundFloor:
                    return GroundFloorWallWidth;
                case WallType.Partition:
                    return PartitionWallWidth;
                case WallType.Muret:
                    return Modules.AmenagementRules.Epaisseur(Modules.NatureAmenagement.Muret);
                default:
                    return DefaultWidth;
            }
        }

        /// <summary>
        /// Mémorise la dernière largeur saisie pour ce type de mur, pour la proposer au
        /// tracé suivant.
        /// </summary>
        public static void SetWidth(WallType wallType, double largeur)
        {
            if (!MurRules.LargeurValide(largeur)) return;
            switch (wallType)
            {
                case WallType.Basement:    BasementWallWidth = largeur; break;
                case WallType.GroundFloor: GroundFloorWallWidth = largeur; break;
                case WallType.Partition:   PartitionWallWidth = largeur; break;
                default:                   DefaultWidth = largeur; break;
            }
        }

        /// <summary>
        /// Obtient la hauteur du mur selon son type
        /// </summary>
        public static double GetHeight(WallType wallType)
        {
            switch (wallType)
            {
                case WallType.Basement:
                    return BasementWallHeight;
                case WallType.GroundFloor:
                    return GroundFloorWallHeight;
                case WallType.Partition:
                    return PartitionWallHeight;
                case WallType.Muret:
                    return Modules.AmenagementRules.Hauteur(Modules.NatureAmenagement.Muret);
                default:
                    return DefaultHeight;
            }
        }

        /// <summary>
        /// Calque AROD du type de mur.
        ///
        /// Ces calques s'appelaient « MURS_RDC », « MURS_SOUS_SOL », « CLOISONS » : des
        /// noms inventés, absents du gabarit. Les vrais sont relevés dans
        /// `app/ui-v2/data/_trame-arod-extrait.dxf`, qui en définit 27 et pas un de plus.
        /// Dessiner sur un calque inventé donne un plan que la chaîne de relecture ne voit
        /// pas et que le gabarit n'imprime pas.
        /// </summary>
        public static string GetLayerName(WallType wallType)
        {
            switch (wallType)
            {
                case WallType.Basement:
                    return CalquesArod.MursSsol;
                case WallType.GroundFloor:
                    return CalquesArod.MursRdc;
                case WallType.Partition:
                    return CalquesArod.CloisonsCaves;
                case WallType.Muret:
                    return Modules.AmenagementRules.Calque;
                default:
                    return CalquesArod.MursRdc;
            }
        }

        /// <summary>
        /// Calque de HACHURE du type de mur. Le gabarit en a un par type, et l'un d'eux
        /// porte une irrégularité à préserver telle quelle : « AH2 HACH MURS SS » s'écrit
        /// avec une ESPACE après AH2, là où ses deux voisins ont un tiret. Corriger cette
        /// faute de frappe créerait un 28e calque que le gabarit ignore.
        /// </summary>
        public static string GetHatchLayerName(WallType wallType)
        {
            switch (wallType)
            {
                case WallType.Basement:
                    return CalquesArod.HachMursSs;
                case WallType.Partition:
                    return CalquesArod.HachMursCloisons;
                default:
                    return CalquesArod.HachMursRdc;
            }
        }

        /// <summary>
        /// Obtient la couleur pour le type de mur
        /// </summary>
        public static Color GetColor(WallType wallType)
        {
            switch (wallType)
            {
                case WallType.Basement:
                    return Color.FromColorIndex(ColorMethod.ByAci, 4); // Cyan
                case WallType.GroundFloor:
                    return Color.FromColorIndex(ColorMethod.ByAci, 1); // Rouge
                case WallType.Partition:
                    return Color.FromColorIndex(ColorMethod.ByAci, 3); // Vert
                default:
                    return Color.FromColorIndex(ColorMethod.ByAci, 7); // Blanc
            }
        }

        /// <summary>
        /// Obtient le nom d'affichage pour le type de mur
        /// </summary>
        public static string GetDisplayName(WallType wallType)
        {
            switch (wallType)
            {
                case WallType.Basement:
                    return "Mur de sous-sol";
                case WallType.GroundFloor:
                    return "Mur de RDC";
                case WallType.Partition:
                    return "Cloison";
                case WallType.Muret:
                    return Modules.AmenagementRules.Libelle(Modules.NatureAmenagement.Muret);
                default:
                    return "Mur";
            }
        }
    }
}
