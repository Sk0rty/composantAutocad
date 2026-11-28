using System;

namespace AutoCADExtensions.Modules.VRD
{
    /// <summary>Les natures de voie que la commande sait tracer.</summary>
    public enum NatureVoie
    {
        Route,
        Rue,
        Chemin,
        Parking
    }

    /// <summary>
    /// La voirie — et le calque sur lequel elle va.
    ///
    /// **La décision de ce fichier.** `VOIRIE` écrivait sur `ROUTES`, `RUES`, `CHEMINS`,
    /// `PARKINGS`, `AXES_VOIRIE` et `MARQUAGE_SOL` : six noms qui ne sont ni dans les 27
    /// calques du gabarit, ni dans les 26 que déclare `arod-design-system.js`. Ils étaient
    /// inventés.
    ///
    /// Tout part désormais sur `A800-AMENAGEMENT EXTERIEUR`, et ce n'est **pas** un choix
    /// par défaut : c'est un précédent du dépôt. `BORDURE` y dessine déjà des **bordures de
    /// voirie** (14 types au catalogue), et `MURET` et `CLOTURE` y vont aussi. Une chaussée
    /// est de l'aménagement extérieur dans cette charte, au même titre que la bordure qui
    /// la borde.
    ///
    /// **La couleur ne vient plus de la nature de voie.** L'ancien code posait du rouge
    /// pour une route, du vert pour une rue, du magenta pour un chemin. Dans la charte
    /// AROD, c'est le CALQUE qui donne la couleur — `A800` est en ACI 7 — et une couleur
    /// d'entité par-dessus un calque de charte est hors charte. Les entités héritent donc
    /// du calque.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class VoirieRules
    {
        /// <summary>
        /// Le calque de toute voirie. Un seul, pour les quatre natures : la charte n'en a
        /// qu'un pour l'aménagement extérieur, et inventer `A810-VOIRIE` serait retomber
        /// dans le défaut qu'on corrige.
        /// </summary>
        public static string Calque(NatureVoie nature)
        {
            return CalquesArod.AmenagementExterieur;
        }

        /// <summary>
        /// Largeur proposée à l'invite, en mètres.
        ///
        /// **Ce sont des ORDRES DE GRANDEUR, pas une norme.** L'ancien code les présentait
        /// dans une classe `Standards` nommée « Standards de voirie française », avec des
        /// largeurs minimales, des rayons de courbure et des pentes maximales — aucune
        /// source dans l'écosystème, et cette classe n'était utilisée par rien. Elle est
        /// supprimée : une valeur réglementaire sans référence est pire qu'une valeur
        /// absente, parce qu'on la croit.
        ///
        /// Ce qui reste est une simple proposition d'invite, que l'utilisateur remplace.
        /// `a_verifier` si elle doit un jour être affirmée.
        /// </summary>
        public static double LargeurProposee(NatureVoie nature)
        {
            switch (nature)
            {
                case NatureVoie.Route: return 7.0;
                case NatureVoie.Rue: return 5.0;
                case NatureVoie.Chemin: return 3.0;
                case NatureVoie.Parking: return 5.0;
                default: return 5.0;
            }
        }

        /// <summary>Nom lisible de la nature de voie.</summary>
        public static string Libelle(NatureVoie nature)
        {
            switch (nature)
            {
                case NatureVoie.Route: return "Route";
                case NatureVoie.Rue: return "Rue";
                case NatureVoie.Chemin: return "Chemin";
                case NatureVoie.Parking: return "Parking";
                default: return "Voie";
            }
        }

        /// <summary>Mot-clé AutoCAD de la nature — sans espace ni accent.</summary>
        public static string MotCle(NatureVoie nature)
        {
            return Libelle(nature);
        }

        /// <summary>
        /// Le marquage au sol n'a de sens que sur une chaussée circulée : ni sur un chemin,
        /// ni sur un parking. C'est la règle qu'appliquait déjà l'ancien code.
        /// </summary>
        public static bool AdmetMarquage(NatureVoie nature)
        {
            return nature == NatureVoie.Route || nature == NatureVoie.Rue;
        }

        /// <summary>Nature depuis son mot-clé, insensible à la casse.</summary>
        public static bool NatureDepuisMotCle(string motCle, out NatureVoie nature)
        {
            nature = NatureVoie.Rue;
            if (string.IsNullOrWhiteSpace(motCle)) return false;
            string t = motCle.Trim();
            foreach (NatureVoie n in (NatureVoie[])Enum.GetValues(typeof(NatureVoie)))
            {
                if (string.Equals(MotCle(n), t, StringComparison.OrdinalIgnoreCase))
                {
                    nature = n;
                    return true;
                }
            }
            return false;
        }
    }
}
