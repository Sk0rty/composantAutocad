using System;

namespace AutoCADExtensions.Modules.Batiment
{
    /// <summary>Comment remplir l'intérieur d'un mur.</summary>
    public enum RemplissageMur
    {
        /// <summary>Aucun remplissage : le contour seul, comme avant.</summary>
        Aucun,
        /// <summary>Remplissage SOLIDE — ce que le gabarit porte sur les trois calques.</summary>
        Solide,
        /// <summary>Hachures à 45° — l'intention de l'app, et on voit à travers.</summary>
        Hachure45
    }

    /// <summary>
    /// Les hachures de mur : le dernier poste de la liste « encore faux », qui n'était pas
    /// un dessin faux mais une capacité inutilisée. Les trois calques existaient et
    /// <see cref="WallConfig.GetHatchLayerName"/> les exposait, mais aucune commande ne
    /// les employait.
    ///
    /// **Deux autorités, et elles divergent.** Relevé fait, les deux sont réelles :
    ///
    /// - **le gabarit** porte, sur chacun des trois calques `AH1` / `AH2` / `AH3`,
    ///   exactement **une hachure `SOLID`** (code 70 = 1, pas de motif, pas d'échelle).
    ///   C'est la preuve la plus directe, et elle porte précisément sur ces calques ;
    /// - **l'app** hachure les murs à **45°, pas 0,12 m** (`hatchLinesForLoops`) — mais en
    ///   émettant des **LINE clippées**, et son propre en-tête dit pourquoi :
    ///   « R12 sans HATCH ». C'est un substitut de hachure, pas une hachure.
    ///
    /// **Le gabarit gagne, donc `Solide` est le défaut.** Les hachures à 45° restent
    /// offertes (`MURCONFIG`), pour une raison de métier : un remplissage solide **masque
    /// ce qui passe dessous**, et sur un plan d'assainissement on a souvent besoin de voir
    /// une canalisation traverser un mur.
    ///
    /// **Et le pas des hachures vient du gabarit, pas de l'app.** `ANSI31` y est employé
    /// trois fois, aux échelles **0,05** et **0,1**. Le relevé de la définition du motif
    /// dans le DXF donne un espacement de base de **3,175 unités** — c'est la table de
    /// motifs **ISO** (3,175 mm = 1/8 de pouce), pas l'impériale à 0,125. Donc l'échelle
    /// 0,05 du gabarit donne 0,159 m, et c'est elle qu'on retient : le 0,12 de l'app est
    /// un nombre choisi pour un autre support.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class HachureMurRules
    {
        /// <summary>Motif du remplissage solide du gabarit.</summary>
        public const string MotifSolide = "SOLID";

        /// <summary>Motif à 45° : celui que le gabarit emploie déjà sur trois calques.</summary>
        public const string Motif45 = "ANSI31";

        /// <summary>
        /// Espacement de base d'`ANSI31`, en unités de dessin, relevé dans la définition
        /// du motif portée par les hachures du gabarit : 3,175 — la table ISO.
        /// </summary>
        public const double EspacementBase45 = 3.175;

        /// <summary>
        /// Échelle retenue pour les hachures à 45° : celle du gabarit. Donne un
        /// espacement de 0,159 m dans un plan au mètre.
        /// </summary>
        public const double Echelle45 = 0.05;

        /// <summary>
        /// Rotation de la hachure. **Zéro**, parce que la définition d'`ANSI31` est
        /// DÉJÀ à 45° — c'est ce que montre le relevé (code 53 = 45 pour une hachure dont
        /// la rotation, code 52, vaut 0). Y remettre 45° donnerait des hachures à 90°.
        /// </summary>
        public const double Angle45 = 0.0;

        /// <summary>Le motif à poser, ou null quand il n'y a rien à poser.</summary>
        public static string Motif(RemplissageMur remplissage)
        {
            switch (remplissage)
            {
                case RemplissageMur.Solide: return MotifSolide;
                case RemplissageMur.Hachure45: return Motif45;
                default: return null;
            }
        }

        /// <summary>L'échelle du motif. 1 pour un solide, qui n'en a pas besoin.</summary>
        public static double Echelle(RemplissageMur remplissage)
        {
            return remplissage == RemplissageMur.Hachure45 ? Echelle45 : 1.0;
        }

        /// <summary>Vrai s'il y a quelque chose à poser.</summary>
        public static bool Remplit(RemplissageMur remplissage)
        {
            return remplissage != RemplissageMur.Aucun;
        }

        /// <summary>
        /// Espacement réel des traits de hachure (m) pour une échelle donnée — ce qui
        /// permet de le DIRE à l'utilisateur plutôt que de lui donner une échelle sans
        /// signification.
        /// </summary>
        public static double Espacement(double echelle)
        {
            if (double.IsNaN(echelle) || echelle <= 0) return double.NaN;
            return EspacementBase45 * echelle;
        }

        /// <summary>Libellé d'un remplissage, pour les invites et les résumés.</summary>
        public static string Libelle(RemplissageMur remplissage)
        {
            switch (remplissage)
            {
                case RemplissageMur.Solide:
                    return "solide (gabarit)";
                case RemplissageMur.Hachure45:
                    return "hachures 45° à "
                         + Espacement(Echelle45).ToString("0.###",
                               System.Globalization.CultureInfo.InvariantCulture) + " m";
                default:
                    return "aucun";
            }
        }

        /// <summary>Mot-clé AutoCAD d'un remplissage — sans espace ni accent.</summary>
        public static string MotCle(RemplissageMur remplissage)
        {
            switch (remplissage)
            {
                case RemplissageMur.Solide: return "Solide";
                case RemplissageMur.Hachure45: return "Hachures";
                default: return "Aucun";
            }
        }

        /// <summary>
        /// **Le remplissage par défaut**, et il est RELEVÉ : le gabarit porte, sur
        /// chacun des trois calques `AH1` / `AH2` / `AH3`, exactement une hachure
        /// `SOLID`. Confirmé à l'essai — « motif solide par défaut ».
        /// </summary>
        public static RemplissageMur ParDefaut()
        {
            return RemplissageMur.Solide;
        }

        /// <summary>
        /// Comment la hachure est construite, et pourquoi elle l'a été autrement.
        /// </summary>
        public static string DepuisLesEntitesEtPasDesPoints()
        {
            return "LA HACHURE SE CONSTRUIT DEPUIS LES CONTOURS EUX-MEMES, pas depuis des"
                + " listes de points. En lui passant des points -- le contour, puis le"
                + " trou --, AutoCAD en tirait par endroits une frontiere CROISEE, et le"
                + " plan portait des coins blancs en triangle au lieu d'une epaisseur"
                + " pleine. Construite depuis les entites, c'est AutoCAD qui lit les"
                + " courbes et detecte les ilots, ce qui est son metier. La hachure est"
                + " donc posee APRES son contour, puis renvoyee AU FOND par l'ordre"
                + " d'affichage : sans cela un solide masquerait le trait du mur.";
        }

        /// <summary>Remplissage depuis son mot-clé, insensible à la casse.</summary>
        public static bool DepuisMotCle(string motCle, out RemplissageMur remplissage)
        {
            remplissage = RemplissageMur.Solide;
            if (string.IsNullOrWhiteSpace(motCle)) return false;
            string t = motCle.Trim();
            foreach (RemplissageMur r in (RemplissageMur[])Enum.GetValues(typeof(RemplissageMur)))
            {
                if (string.Equals(MotCle(r), t, StringComparison.OrdinalIgnoreCase))
                {
                    remplissage = r;
                    return true;
                }
            }
            return false;
        }
    }
}
