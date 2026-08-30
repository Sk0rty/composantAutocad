using Autodesk.AutoCAD.Runtime;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// Commande TE : pose un té de visite ou un té pied de chute, et son repère.
    /// La mécanique est dans <see cref="OuvragePonctuel.Poser"/> — ici, le nom et la famille.
    /// </summary>
    public class TeCommands
    {
        [CommandMethod("TE")]
        public void InsertTe()
        {
            OuvragePonctuel.Poser(TeConfig.Spec);
        }
    }
}
