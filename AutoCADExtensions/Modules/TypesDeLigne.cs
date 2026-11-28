using Autodesk.AutoCAD.DatabaseServices;

namespace AutoCADExtensions.Modules
{
    /// <summary>
    /// Les types de ligne du gabarit AROD, et comment les appliquer sans casser.
    ///
    /// **Pourquoi ce fichier existe.** Affecter à une entité un type de ligne absent du
    /// dessin lève `eKeyNotFound` et fait échouer toute la commande. Or le gabarit AROD ne
    /// porte que sept motifs, relevés dans sa table `LTYPE` :
    ///
    /// <code>
    ///   Continuous · CONTINU            ligne continue
    ///   CACHE                           tirets, motif 9,525 u
    ///   CACHEX2                         tirets, motif 0,75 u
    ///   INTERROMPU                      tirets longs, motif 19,05 u
    ///   RAYITAS                         tirets fins, motif 0,375 u
    ///   LIMITE1                         ligne-cercles (limite), motif 36,83 u
    ///   ACAD_ISO12W100                  tiret deux points (axe), motif 21 u
    /// </code>
    ///
    /// `DASHED`, `DASHDOT`, `DOT` et `CENTER` n'y sont **pas** — ce sont les noms du
    /// `acad.lin` anglais, et `VOIRIE` les posait, donc elle échouait dans un dessin issu
    /// du gabarit. C'est le même piège que le calque `RACCORDS` d'avant, déjà corrigé.
    ///
    /// D'où la règle : on n'applique un motif que **s'il est dans le dessin**, et une ligne
    /// continue vaut mieux qu'une commande qui échoue.
    /// </summary>
    internal static class TypesDeLigne
    {
        // Les NOMS et les longueurs de motif vivent dans TypesDeLigneNoms, un fichier PUR :
        // des regles pures en ont besoin (RecolementRules controle l'accord entre la
        // situation enregistree et le type de ligne porte), et ce fichier-ci manipule des
        // types Autodesk, donc il n'entre pas au banc. Une seule definition, lue des deux
        // cotes.

        /// <summary>Tirets. Motif de 9,525 unités.</summary>
        internal const string Cache = TypesDeLigneNoms.Cache;
        internal const double LongueurCache = TypesDeLigneNoms.LongueurCache;

        /// <summary>Tirets longs. Motif de 19,05 unités.</summary>
        internal const string Interrompu = TypesDeLigneNoms.Interrompu;
        internal const double LongueurInterrompu = TypesDeLigneNoms.LongueurInterrompu;

        /// <summary>Tiret deux points — le motif d'AXE du gabarit. Motif de 21 unités.</summary>
        internal const string Axe = TypesDeLigneNoms.Axe;
        internal const double LongueurAxe = TypesDeLigneNoms.LongueurAxe;

        /// <summary>
        /// Applique un motif à une entité, et règle son échelle pour que le motif se
        /// répète environ `repetitions` fois sur `longueurTracee`.
        ///
        /// Les motifs du gabarit sont dessinés en unités de planche (9,5 à 37 unités) : à
        /// l'échelle 1 dans un plan au mètre, un seul tiret couvrirait toute une rue. Sans
        /// réglage d'échelle, un type de ligne tireté est donc invisible ou inutile.
        ///
        /// Rend faux si le dessin ne porte pas le motif — l'entité garde alors son type de
        /// ligne par défaut, et l'appelant peut le dire.
        /// </summary>
        internal static bool Appliquer(Transaction tr, Database db, Entity entite,
                                       string motif, double longueurMotif,
                                       double longueurTracee, double repetitions)
        {
            if (entite == null || db == null || string.IsNullOrEmpty(motif)) return false;

            LinetypeTable ltt = tr.GetObject(db.LinetypeTableId, OpenMode.ForRead) as LinetypeTable;
            if (ltt == null || !ltt.Has(motif)) return false;

            entite.Linetype = motif;

            if (longueurMotif > 0 && longueurTracee > 0 && repetitions > 0)
            {
                double echelle = longueurTracee / repetitions / longueurMotif;
                if (echelle < 0.01) echelle = 0.01;
                if (echelle > 100.0) echelle = 100.0;
                entite.LinetypeScale = echelle;
            }
            return true;
        }
    }
}
