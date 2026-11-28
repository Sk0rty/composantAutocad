namespace AutoCADExtensions.Modules.VRD
{
    /// <summary>
    /// Les deux options de `VOIRIE`, réglables par `VRDCONFIG`.
    ///
    /// **Ce qui en a disparu**, et pourquoi, le détail étant dans <see cref="VoirieRules"/>
    /// et dans `docs/FONCTIONNALITES.md` :
    ///
    /// - les **calques** `ROUTES` / `RUES` / `CHEMINS` / `PARKINGS` : inventés. La voirie
    ///   va sur `A800-AMENAGEMENT EXTERIEUR`, par le précédent de `BORDURE` ;
    /// - les **couleurs** par nature de voie : dans la charte, c'est le calque qui donne la
    ///   couleur ;
    /// - tout le volet **réseaux secs** (`NetworkType` et ses quatre calques inventés) :
    ///   la commande `RESEAU` est supprimée, la charte AROD n'ayant aucun calque pour eux ;
    /// - les **types de ligne** `CENTER` / `DASHED` / `DASHDOT` / `DOT` : absents du
    ///   gabarit, donc ils faisaient échouer la commande. Voir
    ///   <see cref="Modules.TypesDeLigne"/> ;
    /// - la classe **`Standards`** (« Standards de voirie française » : largeurs minimales,
    ///   rayons de courbure, pentes maximales) : aucune source dans l'écosystème, et elle
    ///   n'était utilisée par rien. Une valeur réglementaire sans référence est pire
    ///   qu'une valeur absente, parce qu'on la croit.
    /// </summary>
    public static class VRDConfig
    {
        /// <summary>Hachurer l'emprise de la chaussée.</summary>
        public static bool HachurerChaussee { get; set; } = true;

        /// <summary>Poser un marquage axial sur une route ou une rue.</summary>
        public static bool MarquageAuSol { get; set; } = true;
    }
}
