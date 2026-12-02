using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;

namespace AutoCADExtensions.Modules.Batiment
{
    /// <summary>
    /// **Une distance saisie au clavier, ou MESURÉE sur le dessin par deux points.**
    ///
    /// Demandé à l'essai : « pour la largeur du mur il faut que tu ajoutes une option
    /// point pour définir la largeur en cliquant sur deux points sur le dessin », puis
    /// « pareil pour les ouvertures et les portes ».
    ///
    /// C'est le geste du relevé : on a sous les yeux un fond de plan, deux faces de mur
    /// existantes, et la largeur qu'on cherche est **déjà dessinée**. La retaper après
    /// l'avoir lue au réglet, c'est ajouter une erreur de copie à une mesure.
    ///
    /// **Pourquoi un mot-clé et non `GetDistance`.** AutoCAD sait déjà prendre une
    /// distance par deux points, mais toujours en UNITÉS DE DESSIN — des mètres ici.
    /// Or ces invites-là se tapent en centimètres depuis toujours, et changer leur
    /// unité ferait saisir des murs de 20 m. Le mot-clé garde le clavier en
    /// centimètres et la souris en mètres, chacun dans son unité, et la conversion est
    /// faite ici, en un seul endroit.
    /// </summary>
    internal static class SaisieDistance
    {
        /// <summary>Le mot-clé, écrit une fois pour toutes les commandes qui l'offrent.</summary>
        internal const string MotCle = "Points";

        /// <summary>
        /// Demande une distance. <paramref name="enCentimetres"/> dit l'unité du
        /// clavier et celle de la valeur rendue ; la mesure à la souris est toujours
        /// prise en unités de dessin et convertie.
        ///
        /// Rend faux si l'utilisateur abandonne — la valeur par défaut est alors
        /// inchangée, et l'appelant garde la sienne.
        /// </summary>
        internal static bool Demander(Editor ed, string invite, bool enCentimetres,
                                      double defaut, out double valeur)
        {
            valeur = defaut;

            PromptDoubleOptions opts = new PromptDoubleOptions(
                invite + " [" + MotCle + "]: ")
            {
                DefaultValue = defaut,
                UseDefaultValue = true,
                AllowNegative = false,
                AllowZero = false
            };
            opts.Keywords.Add(MotCle);

            PromptDoubleResult res = ed.GetDouble(opts);

            if (res.Status == PromptStatus.Keyword
                || (res.Status == PromptStatus.OK && double.IsNaN(res.Value)))
            {
                return ParDeuxPoints(ed, enCentimetres, ref valeur);
            }
            if (res.Status == PromptStatus.None) return true;      // Entrée = la valeur par défaut
            if (res.Status != PromptStatus.OK) return false;

            valeur = res.Value;
            return true;
        }

        /// <summary>
        /// La mesure : deux points, et la distance entre eux. Le second point s'appuie
        /// sur le premier, donc AutoCAD montre la mesure en cours — c'est ce qui permet
        /// de viser une face plutôt qu'un pixel.
        /// </summary>
        private static bool ParDeuxPoints(Editor ed, bool enCentimetres, ref double valeur)
        {
            PromptPointResult p1 = ed.GetPoint(
                new PromptPointOptions("\n  Premier point de la mesure: "));
            if (p1.Status != PromptStatus.OK) return false;

            PromptPointOptions o2 = new PromptPointOptions("\n  Second point de la mesure: ")
            {
                UseBasePoint = true,
                BasePoint = p1.Value,
                UseDashedLine = true
            };
            PromptPointResult p2 = ed.GetPoint(o2);
            if (p2.Status != PromptStatus.OK) return false;

            double metres = p1.Value.DistanceTo(p2.Value);
            if (metres <= 0)
            {
                ed.WriteMessage("\n  Les deux points sont confondus : mesure ignorée.");
                return false;
            }

            valeur = enCentimetres ? metres * 100.0 : metres;
            ed.WriteMessage("\n  Mesuré : "
                + (metres * 100).ToString("0.#",
                      System.Globalization.CultureInfo.InvariantCulture) + " cm.");
            return true;
        }
    }
}
