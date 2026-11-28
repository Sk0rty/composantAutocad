namespace AutoCADExtensions.Modules
{
    /// <summary>
    /// Les **noms** des types de ligne du gabarit AROD, et les longueurs de leurs motifs.
    ///
    /// **Pourquoi ce fichier est séparé de <see cref="TypesDeLigne"/>.** Celui-là applique
    /// les motifs, donc il manipule des types Autodesk et ne peut pas entrer au banc. Les
    /// noms, eux, sont de simples chaînes, et des règles pures en ont besoin —
    /// <see cref="Assainissement.RecolementRules"/> contrôle que le type de ligne porté par
    /// une polyligne s'accorde à la situation enregistrée. Les recopier là-bas aurait créé
    /// une seconde définition, et deux définitions d'une même valeur finissent toujours par
    /// diverger. Elles sont donc ici, dans un fichier **pur**, et
    /// <see cref="TypesDeLigne"/> les lit comme tout le monde.
    ///
    /// Les sept motifs relevés dans la table `LTYPE` du gabarit sont documentés sur
    /// <see cref="TypesDeLigne"/> ; seuls ceux que le code emploie sont nommés ici.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    internal static class TypesDeLigneNoms
    {
        /// <summary>
        /// Ligne continue, nom usuel d'AutoCAD.
        ///
        /// Le gabarit la porte sous **deux** noms — « Continuous » et « CONTINU » —, selon
        /// la langue du dessin d'origine. Les deux désignent le même motif : voir
        /// <see cref="ContinuAlias"/>. Un contrôle qui n'accepterait que l'un signalerait à
        /// tort tous les tracés de l'autre.
        /// </summary>
        internal const string Continu = "Continuous";

        /// <summary>L'autre nom de la ligne continue dans le gabarit.</summary>
        internal const string ContinuAlias = "CONTINU";

        /// <summary>Tirets. Motif de 9,525 unités.</summary>
        internal const string Cache = "CACHE";

        /// <summary>Tirets longs. Motif de 19,05 unités.</summary>
        internal const string Interrompu = "INTERROMPU";

        /// <summary>Tiret deux points — le motif d'AXE du gabarit. Motif de 21 unités.</summary>
        internal const string Axe = "ACAD_ISO12W100";

        /// <summary>Longueur du motif <see cref="Cache"/>, en unités de planche.</summary>
        internal const double LongueurCache = 9.525;

        /// <summary>Longueur du motif <see cref="Interrompu"/>.</summary>
        internal const double LongueurInterrompu = 19.05;

        /// <summary>Longueur du motif <see cref="Axe"/>.</summary>
        internal const double LongueurAxe = 21.0;
    }
}
