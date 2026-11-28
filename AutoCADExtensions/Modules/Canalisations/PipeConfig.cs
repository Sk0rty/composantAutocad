using Autodesk.AutoCAD.Colors;

namespace AutoCADExtensions.Modules.Canalisations
{
    // PipeType a demenage dans CanalisationRules (couche PURE) : c'est une donnee
    // metier, et le banc de test doit pouvoir la compiler sans les assemblies AutoCAD,
    // que ce fichier-ci reference pour les couleurs.

    /// <summary>
    /// Configuration des canalisations
    /// </summary>
    public static class PipeConfig
    {
        // AutoConnectEnabled / AutoConnectTolerance ont ete SUPPRIMES : ils pilotaient
        // un « raccordement automatique » qui posait un cercle a chaque coude, sur un
        // calque « RACCORDS » jamais cree -- d'ou le eKeyNotFound signale. Ce cercle
        // n'existe dans aucun plan AROD. Garder un reglage qui ne pilote plus rien est
        // pire que de ne pas en avoir : CANALCONFIG annoncait « Activé » pour rien.
        // Les vrais defauts de saisie vivent dans CanalisationConfig.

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
        /// Calque AROD pour un type de canalisation et une situation.
        ///
        /// Ces calques s'appelaient ici « EAUX_USEES », « EAUX_PLUVIALES »… : des noms
        /// inventés, absents du gabarit. Le plan AROD utilise la série `A5x0`, et une
        /// seule source de vérité la porte désormais — <see cref="CanalisationRules.Calque"/>.
        /// Dessiner sur un calque inventé, c'est un plan que la chaîne de relecture ne
        /// voit pas.
        ///
        /// L'eau potable n'a pas de calque dans la série assainissement du gabarit : elle
        /// retombe sur l'unitaire, et c'est signalé plutôt que masqué.
        /// </summary>
        public static string GetLayerName(PipeType pipeType, Situation situation = Situation.Enterree)
        {
            return CanalisationRules.Calque(EffluentDe(pipeType), situation);
        }

        /// <summary>Code d'effluent — la règle vit dans la couche pure.</summary>
        public static string EffluentDe(PipeType pipeType)
        {
            return CanalisationRules.EffluentDe(pipeType);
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
