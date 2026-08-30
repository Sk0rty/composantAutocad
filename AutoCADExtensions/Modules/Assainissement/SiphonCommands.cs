using Autodesk.AutoCAD.Runtime;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// Commande SIPHON : pose un siphon de sol ou un siphon té, et son repère.
    /// La mécanique est dans <see cref="OuvragePonctuel.Poser"/> — ici, le nom et la famille.
    /// </summary>
    public class SiphonCommands
    {
        [CommandMethod("SIPHON")]
        public void InsertSiphon()
        {
            OuvragePonctuel.Poser(SiphonConfig.Spec);
        }
    }
}
