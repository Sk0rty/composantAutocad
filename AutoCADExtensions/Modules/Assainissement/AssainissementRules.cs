using System;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// Règles de plan PURES du module — aucune dépendance AutoCAD, donc relisibles et
    /// vérifiables sans ouvrir le logiciel.
    /// </summary>
    internal static class AssainissementRules
    {
        /// <summary>
        /// Calque de canalisation selon le réseau et la situation.
        ///
        /// Les huit calques `A5x0` du gabarit vont par paires (enterré / élévation), et la
        /// règle reprend `choisir_calque` du générateur maison
        /// (`skills/arod-plan-genere/scripts/genere_plan.py`), étendue à l'élévation —
        /// le générateur ne connaît que l'enterré parce qu'il ne dessine que ça.
        ///
        /// Réseau inconnu ⇒ unitaire, comme le générateur : c'est le repli qui n'affirme
        /// rien de faux sur la séparation des eaux.
        /// </summary>
        internal static string CalqueCanalisation(string reseau, bool enterre)
        {
            string r = (reseau ?? "").Trim().ToUpperInvariant();

            if (r.StartsWith("EP", StringComparison.Ordinal) || r.Contains("PLUVIAL"))
                return enterre ? "A530-CANA EP ENT" : "A540-CANA EP ELEV";

            if (r.StartsWith("EU", StringComparison.Ordinal) || r.Contains("USEE") || r.Contains("USÉE"))
                return enterre ? "A510-CANA EU ENT" : "A520-CANA EU ELEV";

            return enterre ? "A550-CANA UNITAIRE ENT" : "A560-CANA UNITAIRE ELEV";
        }
    }

    /// <summary>
    /// Charte des étiquettes d'ouvrage PONCTUEL (té, siphon).
    ///
    /// Relevé de première main dans `app/ui-v2/data/_trame-arod-extrait.dxf` : le bloc
    /// `SphD` du gabarit écrit « SPH » en MTEXT **hauteur 0,17 sur `AT1-TEXTE`**, attachement
    /// haut-gauche — c'est-à-dire la charte des CANALISATIONS, pas celle des ouvrages
    /// carrés (0,2 sur `A600-ELEMENT ASSAINISSEMENT`).
    ///
    /// ⚠ Limite assumée : `SphD` est le SEUL précédent sourcé. Aucune étiquette de té de
    /// visite n'existe dans l'extrait — on applique donc au té la convention du siphon,
    /// faute de mieux, et c'est à confirmer au premier plan réel.
    /// </summary>
    internal static class EtiquetteConfig
    {
        /// <summary>Calque des étiquettes ponctuelles : `AT1-TEXTE` (cf. bloc `SphD`).</summary>
        public const string Calque = "AT1-TEXTE";

        /// <summary>Hauteur : 0,17 — celle des canalisations, pas les 0,2 des regards.</summary>
        public const double Hauteur = 0.17;
    }
}
