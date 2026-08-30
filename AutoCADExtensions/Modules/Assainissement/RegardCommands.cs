using Autodesk.AutoCAD.Runtime;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// Commande REGARD : pose un regard de visite du gabarit et son étiquette.
    /// Le geste est celui de tout ouvrage carré — voir <see cref="OuvrageCarre.Poser"/>,
    /// qui porte la mécanique ; ici il n'y a que le nom de la commande et la famille.
    /// </summary>
    public class RegardCommands
    {
        [CommandMethod("REGARD")]
        public void InsertRegard()
        {
            OuvrageCarre.Poser(RegardConfig.Spec());
        }
    }
}
