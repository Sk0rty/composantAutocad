using System;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// Justification de l'étiquette. Le texte s'ÉCARTE du symbole : si le symbole est
    /// à gauche, le texte part vers la droite (donc calé à gauche), et inversement.
    /// </summary>
    public enum JustifEtiquette
    {
        HautGauche,
        HautDroite
    }

    /// <summary>
    /// Règles PURES de la commande COLONNE — aucune dépendance à l'API AutoCAD.
    /// Tout ce qui décide (taille du bloc, texte de l'étiquette, justification) vit ici,
    /// pour être relu et vérifié sans ouvrir AutoCAD ; <see cref="ColonneCommands"/> ne
    /// fait que dialoguer avec l'utilisateur et dessiner.
    /// </summary>
    public static class ColonneRules
    {
        /// <summary>Le symbole Ø (U+00D8). Le fichier est en UTF-8 : conserver cet encodage à l'édition.</summary>
        public const string Diam = "\u00D8";

        /// <summary>Saut de paragraphe MTEXT.</summary>
        private const string SautLigne = "\\P";

        /// <summary>
        /// Taille de bloc à insérer pour un diamètre donné (mm) :
        /// Ø ≤ 75 → 75 · ≤ 100 → 100 · ≤ 125 → 125 · au-delà → 150.
        /// Les blocs C00…C04 ne montent pas plus haut : un Ø 200 prend donc le bloc 150,
        /// et c'est l'ÉTIQUETTE qui porte la valeur réelle (voir <see cref="Etiquette"/>).
        /// </summary>
        public static int TailleBloc(double diametreMm)
        {
            if (diametreMm <= 75.0) return 75;
            if (diametreMm <= 100.0) return 100;
            if (diametreMm <= 125.0) return 125;
            return 150;
        }

        /// <summary>
        /// Vrai si le diamètre dépasse la plus grande taille de bloc disponible : la commande
        /// le signale à l'utilisateur pour qu'il sache que le symbole est plafonné.
        /// </summary>
        public static bool EstPlafonne(double diametreMm)
        {
            return diametreMm > 150.0;
        }

        /// <summary>
        /// Nom de l'état de visibilité : "125" ou "125P" (P = variante hachurée / pleine).
        /// </summary>
        public static string EtatVisibilite(int taille, bool plein)
        {
            return plein
                ? taille.ToString(CultureInfo.InvariantCulture) + "P"
                : taille.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Diamètre formaté pour l'étiquette : entier quand il l'est (125), sinon au
        /// dixième (42,4 → "42.4"). Toujours en culture invariante : un plan ne doit pas
        /// changer de texte selon la locale du poste.
        /// </summary>
        public static string FormatDiametre(double diametreMm)
        {
            double arrondi = Math.Round(diametreMm, 1, MidpointRounding.AwayFromZero);
            return Math.Abs(arrondi - Math.Round(arrondi)) < 1e-9
                ? ((long)Math.Round(arrondi)).ToString(CultureInfo.InvariantCulture)
                : arrondi.ToString("0.#", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Contenu MTEXT de l'étiquette : "FØ125", ou "EPM\PGØ150" quand un effluent
        /// est précisé (le préfixe d'effluent occupe sa propre ligne, comme sur les plans AROD).
        /// </summary>
        /// <param name="codeMateriau">F, PVC, Cu, Pb, Zn, A, G, PP…</param>
        /// <param name="diametreMm">diamètre RÉEL, pas la taille du bloc</param>
        /// <param name="effluent">null / "" / "EU" / "EP" / "EPM"</param>
        public static string Etiquette(string codeMateriau, double diametreMm, string effluent)
        {
            string code = (codeMateriau ?? string.Empty).Trim();
            string corps = code + Diam + FormatDiametre(diametreMm);
            string eff = (effluent ?? string.Empty).Trim();
            return eff.Length == 0 ? corps : eff + SautLigne + corps;
        }

        /// <summary>
        /// Justification déduite de la position du texte par rapport au symbole :
        /// texte à DROITE du symbole → calé à gauche ; texte à GAUCHE → calé à droite.
        /// Un texte exactement à l'aplomb du symbole est traité comme « à droite »
        /// (cas dégénéré, il faut bien trancher).
        /// </summary>
        public static JustifEtiquette Justification(double xSymbole, double xTexte)
        {
            return xTexte < xSymbole ? JustifEtiquette.HautDroite : JustifEtiquette.HautGauche;
        }
    }
}
