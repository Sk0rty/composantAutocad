using Autodesk.AutoCAD.Runtime;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// Commande GRILLE : pose une grille avaloir (EP) du gabarit et son étiquette.
    /// Même mécanique que REGARD — <see cref="OuvrageCarre.Poser"/> — avec les blocs
    /// « Grille NxN » / « G01grille » et le préfixe de repère « G ».
    /// </summary>
    public class GrilleCommands
    {
        [CommandMethod("GRILLE")]
        public void InsertGrille()
        {
            OuvrageCarre.Poser(GrilleConfig.Spec());
        }
    }
}
