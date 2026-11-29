namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// Configuration de la commande TE — tés de visite et tés pied de chute.
    ///
    /// Blocs relevés dans le gabarit (`_trame-arod-extrait.dxf`) : `Té de visite`
    /// (2 LWPOLYLINE) et `Té pied de chute` (3 LINE + 1 CIRCLE). Statiques tous les deux :
    /// aucune propriété dynamique, donc aucune taille à choisir.
    /// </summary>
    public static class TeConfig
    {
        /// <summary>Bloc du té de visite.</summary>
        public const string BlockVisite = BlocsPiecesNoms.TeVisite;

        /// <summary>Bloc du té pied de chute.</summary>
        public const string BlockPiedDeChute = BlocsPiecesNoms.TePiedDeChute;

        /// <summary>Préfixe du repère (vocabulaire contrôlé AROD : « Té de visite T »).</summary>
        public const string PrefixeRepere = BlocsPiecesNoms.TePrefixeRepere;

        internal static readonly OuvragePonctuelSpec Spec = new OuvragePonctuelSpec
        {
            LibelleGenitif = "du té",
            PrefixeRepere = PrefixeRepere,
            // Calque null ⇒ la commande demande le réseau : un té de visite suit la
            // canalisation à laquelle il appartient, pas le calque des ouvrages. Relevé :
            // la seule instance réelle de l'extrait est sur « A520-CANA EU ELEV », et le
            // gabarit en contient sur les quatre calques EU/EP × ENT/ÉLÉV.
            CalqueSymbole = null,
            Variantes = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<string, string>>
            {
                new System.Collections.Generic.KeyValuePair<string, string>("Visite", BlockVisite),
                new System.Collections.Generic.KeyValuePair<string, string>("PiedDeChute", BlockPiedDeChute)
            }
        };
    }
}
