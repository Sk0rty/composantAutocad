using Autodesk.AutoCAD.Colors;

namespace AutoCADExtensions.Modules.Canalisations
{
    /// <summary>
    /// Types de canalisations disponibles
    /// </summary>
    public enum PipeType
    {
        EauxPluviales,  // Eaux pluviales
        EauxUsees,      // Eaux usées
        EauPotable,     // Eau potable
        Reseau          // Réseau général
    }

    /// <summary>
    /// Configuration des canalisations
    /// </summary>
    public static class PipeConfig
    {
        // Propriétés générales
        public static bool AutoConnectEnabled { get; set; } = true;
        public static double AutoConnectTolerance { get; set; } = 0.5; // 50 cm

        // Diamètres par défaut (en mm)
        private static readonly double EauxPluvialesDiameter = 100;
        private static readonly double EauxUseesDiameter = 110;
        private static readonly double EauPotableDiameter = 32;
        private static readonly double ReseauDiameter = 160;

        /// <summary>
        /// Obtient le diamètre par défaut selon le type de canalisation
        /// </summary>
        public static double GetDefaultDiameter(PipeType pipeType)
        {
            switch (pipeType)
            {
                case PipeType.EauxPluviales:
                    return EauxPluvialesDiameter;
                case PipeType.EauxUsees:
                    return EauxUseesDiameter;
                case PipeType.EauPotable:
                    return EauPotableDiameter;
                case PipeType.Reseau:
                    return ReseauDiameter;
                default:
                    return 100;
            }
        }

        /// <summary>
        /// Obtient le nom du calque pour le type de canalisation
        /// </summary>
        public static string GetLayerName(PipeType pipeType)
        {
            switch (pipeType)
            {
                case PipeType.EauxPluviales:
                    return "EAUX_PLUVIALES";
                case PipeType.EauxUsees:
                    return "EAUX_USEES";
                case PipeType.EauPotable:
                    return "EAU_POTABLE";
                case PipeType.Reseau:
                    return "RESEAU";
                default:
                    return "CANALISATIONS";
            }
        }

        /// <summary>
        /// Obtient la couleur pour le type de canalisation
        /// </summary>
        public static Color GetColor(PipeType pipeType)
        {
            switch (pipeType)
            {
                case PipeType.EauxPluviales:
                    return Color.FromColorIndex(ColorMethod.ByAci, 5); // Bleu
                case PipeType.EauxUsees:
                    return Color.FromColorIndex(ColorMethod.ByAci, 8); // Gris foncé
                case PipeType.EauPotable:
                    return Color.FromColorIndex(ColorMethod.ByAci, 4); // Cyan
                case PipeType.Reseau:
                    return Color.FromColorIndex(ColorMethod.ByAci, 6); // Magenta
                default:
                    return Color.FromColorIndex(ColorMethod.ByAci, 7); // Blanc
            }
        }

        /// <summary>
        /// Obtient le nom d'affichage pour le type de canalisation
        /// </summary>
        public static string GetDisplayName(PipeType pipeType)
        {
            switch (pipeType)
            {
                case PipeType.EauxPluviales:
                    return "Canalisation eaux pluviales";
                case PipeType.EauxUsees:
                    return "Canalisation eaux usées";
                case PipeType.EauPotable:
                    return "Canalisation eau potable";
                case PipeType.Reseau:
                    return "Canalisation réseau";
                default:
                    return "Canalisation";
            }
        }

        /// <summary>
        /// Types de raccords disponibles
        /// </summary>
        public enum FittingType
        {
            Coude,      // Coude
            Te,         // Té
            Culotte,    // Culotte
            Reduction   // Réduction
        }

        /// <summary>
        /// Angles standards pour les culottes et coudes
        /// </summary>
        public static readonly double[] StandardAngles = { 15, 30, 45, 67.5, 87.5, 90 };
    }
}
