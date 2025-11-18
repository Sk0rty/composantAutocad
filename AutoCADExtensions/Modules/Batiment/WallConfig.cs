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
        Partition      // Cloison
    }

    /// <summary>
    /// Configuration des murs
    /// </summary>
    public static class WallConfig
    {
        // Propriétés par défaut
        public static double DefaultWidth { get; set; } = 0.20;  // 20 cm
        public static double DefaultHeight { get; set; } = 2.50; // 2.5 m

        // Propriétés spécifiques par type de mur
        private static readonly double BasementWallWidth = 0.25;    // 25 cm
        private static readonly double GroundFloorWallWidth = 0.20; // 20 cm
        private static readonly double PartitionWallWidth = 0.10;   // 10 cm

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
                default:
                    return DefaultWidth;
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
                default:
                    return DefaultHeight;
            }
        }

        /// <summary>
        /// Obtient le nom du calque pour le type de mur
        /// </summary>
        public static string GetLayerName(WallType wallType)
        {
            switch (wallType)
            {
                case WallType.Basement:
                    return "MURS_SOUS_SOL";
                case WallType.GroundFloor:
                    return "MURS_RDC";
                case WallType.Partition:
                    return "CLOISONS";
                default:
                    return "MURS";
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
                default:
                    return "Mur";
            }
        }
    }
}
