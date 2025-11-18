using Autodesk.AutoCAD.Colors;

namespace AutoCADExtensions.Modules.VRD
{
    /// <summary>
    /// Types de voies disponibles
    /// </summary>
    public enum RoadType
    {
        Route,    // Route principale
        Rue,      // Rue urbaine
        Chemin,   // Chemin/voie secondaire
        Parking   // Parking/aire de stationnement
    }

    /// <summary>
    /// Types de réseaux disponibles
    /// </summary>
    public enum NetworkType
    {
        Electrique,       // Réseau électrique
        Gaz,              // Réseau de gaz
        Telecom,          // Réseau télécom/fibre
        EclairagePublic   // Éclairage public
    }

    /// <summary>
    /// Configuration du module VRD
    /// </summary>
    public static class VRDConfig
    {
        // Options générales
        public static bool AddRoadSurface { get; set; } = true;
        public static bool AddRoadMarking { get; set; } = true;
        public static bool AddNetworkSymbols { get; set; } = true;

        // Largeurs par défaut des voies (en mètres)
        private static readonly double RouteWidth = 7.0;      // 7 m
        private static readonly double RueWidth = 5.0;        // 5 m
        private static readonly double CheminWidth = 3.0;     // 3 m
        private static readonly double ParkingWidth = 5.0;    // 5 m

        /// <summary>
        /// Obtient la largeur par défaut selon le type de voie
        /// </summary>
        public static double GetDefaultWidth(RoadType roadType)
        {
            switch (roadType)
            {
                case RoadType.Route:
                    return RouteWidth;
                case RoadType.Rue:
                    return RueWidth;
                case RoadType.Chemin:
                    return CheminWidth;
                case RoadType.Parking:
                    return ParkingWidth;
                default:
                    return 5.0;
            }
        }

        /// <summary>
        /// Obtient le nom du calque pour le type de voie
        /// </summary>
        public static string GetLayerName(RoadType roadType)
        {
            switch (roadType)
            {
                case RoadType.Route:
                    return "ROUTES";
                case RoadType.Rue:
                    return "RUES";
                case RoadType.Chemin:
                    return "CHEMINS";
                case RoadType.Parking:
                    return "PARKINGS";
                default:
                    return "VOIRIE";
            }
        }

        /// <summary>
        /// Obtient la couleur pour le type de voie
        /// </summary>
        public static Color GetColor(RoadType roadType)
        {
            switch (roadType)
            {
                case RoadType.Route:
                    return Color.FromColorIndex(ColorMethod.ByAci, 1); // Rouge
                case RoadType.Rue:
                    return Color.FromColorIndex(ColorMethod.ByAci, 3); // Vert
                case RoadType.Chemin:
                    return Color.FromColorIndex(ColorMethod.ByAci, 6); // Magenta
                case RoadType.Parking:
                    return Color.FromColorIndex(ColorMethod.ByAci, 4); // Cyan
                default:
                    return Color.FromColorIndex(ColorMethod.ByAci, 7); // Blanc
            }
        }

        /// <summary>
        /// Obtient le nom d'affichage pour le type de voie
        /// </summary>
        public static string GetDisplayName(RoadType roadType)
        {
            switch (roadType)
            {
                case RoadType.Route:
                    return "Route";
                case RoadType.Rue:
                    return "Rue";
                case RoadType.Chemin:
                    return "Chemin";
                case RoadType.Parking:
                    return "Parking";
                default:
                    return "Voie";
            }
        }

        // Configuration des réseaux

        /// <summary>
        /// Obtient le nom du calque pour le type de réseau
        /// </summary>
        public static string GetNetworkLayerName(NetworkType networkType)
        {
            switch (networkType)
            {
                case NetworkType.Electrique:
                    return "RESEAU_ELECTRIQUE";
                case NetworkType.Gaz:
                    return "RESEAU_GAZ";
                case NetworkType.Telecom:
                    return "RESEAU_TELECOM";
                case NetworkType.EclairagePublic:
                    return "ECLAIRAGE_PUBLIC";
                default:
                    return "RESEAUX";
            }
        }

        /// <summary>
        /// Obtient la couleur pour le type de réseau
        /// </summary>
        public static Color GetNetworkColor(NetworkType networkType)
        {
            switch (networkType)
            {
                case NetworkType.Electrique:
                    return Color.FromColorIndex(ColorMethod.ByAci, 1); // Rouge
                case NetworkType.Gaz:
                    return Color.FromColorIndex(ColorMethod.ByAci, 30); // Orange
                case NetworkType.Telecom:
                    return Color.FromColorIndex(ColorMethod.ByAci, 5); // Bleu
                case NetworkType.EclairagePublic:
                    return Color.FromColorIndex(ColorMethod.ByAci, 50); // Jaune
                default:
                    return Color.FromColorIndex(ColorMethod.ByAci, 7); // Blanc
            }
        }

        /// <summary>
        /// Obtient le type de ligne pour le type de réseau
        /// </summary>
        public static string GetNetworkLineType(NetworkType networkType)
        {
            switch (networkType)
            {
                case NetworkType.Electrique:
                    return "DASHDOT";
                case NetworkType.Gaz:
                    return "DASHED";
                case NetworkType.Telecom:
                    return "DOT";
                case NetworkType.EclairagePublic:
                    return "CONTINUOUS";
                default:
                    return "CONTINUOUS";
            }
        }

        /// <summary>
        /// Obtient le nom d'affichage pour le type de réseau
        /// </summary>
        public static string GetNetworkDisplayName(NetworkType networkType)
        {
            switch (networkType)
            {
                case NetworkType.Electrique:
                    return "Réseau électrique";
                case NetworkType.Gaz:
                    return "Réseau de gaz";
                case NetworkType.Telecom:
                    return "Réseau télécom";
                case NetworkType.EclairagePublic:
                    return "Éclairage public";
                default:
                    return "Réseau";
            }
        }

        /// <summary>
        /// Standards de voirie française
        /// </summary>
        public static class Standards
        {
            // Largeurs minimales réglementaires
            public const double MinRouteWidth = 6.0;     // 6 m minimum pour une route
            public const double MinRueWidth = 4.0;       // 4 m minimum pour une rue
            public const double MinCheminWidth = 2.5;    // 2.5 m minimum pour un chemin

            // Rayons de courbure minimaux
            public const double MinRouteCurveRadius = 50.0;   // 50 m pour une route
            public const double MinRueCurveRadius = 15.0;     // 15 m pour une rue
            public const double MinCheminCurveRadius = 10.0;  // 10 m pour un chemin

            // Pentes maximales (en %)
            public const double MaxRouteSlope = 5.0;      // 5% max pour une route
            public const double MaxRueSlope = 8.0;        // 8% max pour une rue
            public const double MaxCheminSlope = 12.0;    // 12% max pour un chemin
        }
    }
}
