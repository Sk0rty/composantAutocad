using System;
using System.Collections.Generic;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Ce que le plan permet de dire du grillage avertisseur d'une canalisation.</summary>
    public enum VerdictGrillage
    {
        /// <summary>Canalisation en élévation : pas de grillage.</summary>
        SansObjet,
        /// <summary>Couverture inconnue : la profondeur de pose ne se calcule pas.</summary>
        Indeterminee,
        /// <summary>La couverture ne laisse pas 0,30 m au grillage.</summary>
        PasDePlace,
        /// <summary>Le grillage se pose, et sa profondeur est connue.</summary>
        Pose
    }

    /// <summary>Ce qu'un passage de cotation du grillage a trouvé et fait.</summary>
    public sealed class BilanGrillage
    {
        /// <summary>Canalisations dont la profondeur de pose est relevée.</summary>
        public int Relevees;
        /// <summary>Canalisations où le grillage n'a pas sa place.</summary>
        public int SansPlace;
        /// <summary>Canalisations en élévation.</summary>
        public int SansObjet;
        /// <summary>Profondeurs de pose non calculables.</summary>
        public int Indeterminees;
        /// <summary>Canalisations examinées.</summary>
        public int Examinees;
        /// <summary>Longueur développée totale de grillage à poser (m).</summary>
        public double LongueurM;
    }

    /// <summary>
    /// Le grillage avertisseur : à quelle profondeur il se pose, et combien il en faut.
    ///
    /// **La prescription, et sa source.** `regles_conception.md` §5, qui cite F70-I
    /// §6.8.3.3 p. 133 : grillage avertisseur « posé **à 0,30 m au-dessus de la génératrice
    /// supérieure**, conforme **NF P 98-332** ».
    ///
    /// La hauteur de 0,30 m n'est pas redéclarée ici : c'est
    /// <see cref="CouvertureRules.GrillageM"/>, déjà posée pour le contrôle de couverture.
    /// Une seule définition, donc les deux passages ne peuvent pas se contredire.
    ///
    /// **Ce que le plan permet d'en dire.** Deux choses, et elles sont utiles :
    ///
    /// 1. **la profondeur de pose** : `couverture − 0,30 m`. Un nombre que le plan n'a
    ///    nulle part et que lit celui qui ouvre la tranchée ;
    /// 2. **la longueur à poser** : la longueur **développée** cumulée des canalisations
    ///    enterrées — celle que `ReseauLecture` relève déjà. Un collecteur courbe demande
    ///    plus de grillage que sa corde.
    ///
    /// **Ce que le plan ne permet PAS d'en dire**, et qui est dit plutôt que deviné :
    ///
    /// - **la conformité du produit** à NF P 98-332 n'est pas une propriété du dessin.
    ///   C'est une pièce achetée ; le plan ne peut que rappeler la norme ;
    /// - **la couleur** n'est dans aucune source dépouillée. NF P 98-332 code les réseaux
    ///   par couleur, mais le référentiel AROD n'en reproduit pas la table : l'inventer
    ///   serait une invention sans autorité, et le dire est la seule réponse juste ;
    /// - **le coût** : `skills/arod-devis-travaux/references/prix_base.json` porte bien
    ///   « Grillage avertisseur » à **2 €**, mais avec `unite: null`. Sans unité — le
    ///   mètre linéaire ? le mètre carré ? le rouleau ? — multiplier serait fabriquer un
    ///   chiffre. La longueur est donc donnée, et le prix seulement signalé comme
    ///   inutilisable en l'état.
    ///
    /// **Et ce passage ne DESSINE rien.** C'est le constat qui a décidé de sa forme, et il
    /// mérite d'être écrit :
    ///
    /// - la seule non-conformité qu'il pourrait dessiner — « le grillage n'a pas sa
    ///   place » — est **déjà dessinée** par `COTATION Couverture`, dont le verdict
    ///   `sous 0,30 m (pas de grillage)` dit exactement cela, en lisant la même constante ;
    /// - la profondeur de pose, elle, est la couverture **moins une constante**. Une
    ///   étiquette de plus, à côté de la cote de couverture, pour un nombre obtenu en
    ///   soustrayant 0,30 m, serait une étiquette qui n'apprend rien.
    ///
    /// Ce passage est donc un **relevé**, et non une cotation : il écrit en console la
    /// profondeur de pose ouvrage par ouvrage — comme `FILEAU` le fait de ses
    /// profondeurs — la longueur à poser, et ce qu'il ne peut pas dire. Un contrôle qui
    /// rapporte est un contrôle ; un contrôle qui redessine ce qui est déjà dessiné est du
    /// bruit.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class GrillageRules
    {
        /// <summary>
        /// La norme du produit, telle que le référentiel la cite. Le plan ne peut pas la
        /// vérifier : il la rappelle.
        /// </summary>
        public const string Norme = "NF P 98-332";

        /// <summary>
        /// La profondeur de pose du grillage sous le sol : la couverture moins les 0,30 m
        /// qui le séparent de la génératrice supérieure.
        ///
        /// NaN si la couverture est inconnue. Le résultat peut être nul ou négatif — c'est
        /// alors que le grillage n'a pas sa place, et c'est au verdict de le dire, pas au
        /// calcul de le cacher.
        /// </summary>
        public static double ProfondeurPose(double couverture)
        {
            if (double.IsNaN(couverture) || double.IsInfinity(couverture))
                return double.NaN;
            return couverture - CouvertureRules.GrillageM;
        }

        /// <summary>
        /// Le verdict. <paramref name="enterree"/> dit si la canalisation est enterrée :
        /// au-dessus du sol, il n'y a pas de grillage à poser.
        /// </summary>
        public static VerdictGrillage Juger(double couverture, bool enterree)
        {
            if (!enterree) return VerdictGrillage.SansObjet;
            if (double.IsNaN(couverture) || double.IsInfinity(couverture))
                return VerdictGrillage.Indeterminee;

            double p = ProfondeurPose(couverture);
            return p <= Eps ? VerdictGrillage.PasDePlace : VerdictGrillage.Pose;
        }

        /// <summary>
        /// Une ligne de relevé, pour la console — ce passage ne dessine rien, et la raison
        /// est sur la classe.
        ///
        /// Le `(majorant)` suit la couverture dont la profondeur de pose est tirée : si la
        /// couverture surestime, la profondeur de pose surestime d'autant, et celui qui lit
        /// ce nombre doit le savoir.
        ///
        /// Rend null quand il n'y a rien à relever.
        /// </summary>
        public static string Ligne(string repere, double couverture,
                                   VerdictGrillage verdict, bool majorant)
        {
            if (verdict == VerdictGrillage.SansObjet
                || verdict == VerdictGrillage.Indeterminee) return null;

            string r = (repere ?? string.Empty).Trim();
            string tete = r.Length == 0 ? "" : r + " " + Separateur + " ";

            if (verdict == VerdictGrillage.PasDePlace)
            {
                return tete + "pas de place : couv. " + Nombre(couverture) + " m sous "
                     + Seuil(CouvertureRules.GrillageM) + " m (F70-I)";
            }

            string t = tete + "grillage a " + Nombre(ProfondeurPose(couverture)) + " m";
            if (majorant) t += " (majorant)";
            return t;
        }

        /// <summary>
        /// Ce que le verdict signifie, en clair, pour la console. Null quand il se suffit.
        /// </summary>
        public static string Explication(VerdictGrillage verdict)
        {
            switch (verdict)
            {
                case VerdictGrillage.PasDePlace:
                    return "Le grillage se pose a " + Seuil(CouvertureRules.GrillageM)
                         + " m au-dessus de la generatrice superieure (F70-I S6.8.3.3"
                         + " p.133) : sous cette couverture, il serait au niveau du sol ou"
                         + " au-dessus. C'est le meme constat que COTATION Couverture, vu"
                         + " de l'autre cote -- elle le nomme « sous 0,30 m (pas de"
                         + " grillage) », et les deux lisent la meme constante.";
                case VerdictGrillage.Indeterminee:
                    return "Couverture inconnue : la profondeur de pose ne se calcule pas."
                         + " Il manque la profondeur de fil d'eau, le diametre, ou les"
                         + " deux. FILEAU cale les profondeurs, CANALMODIF enregistre les"
                         + " diametres.";
                case VerdictGrillage.SansObjet:
                    return "Canalisation en elevation : il n'y a pas de terre, donc pas de"
                         + " grillage avertisseur.";
                default:
                    return null;
            }
        }

        /// <summary>
        /// La longueur de grillage, dite en clair — et le prix dit INUTILISABLE, parce
        /// qu'il l'est.
        ///
        /// Rend null quand il n'y a rien à poser.
        /// </summary>
        public static string Metre(double longueurM)
        {
            if (double.IsNaN(longueurM) || double.IsInfinity(longueurM) || longueurM <= 0)
                return null;
            return Nombre(longueurM) + " m de grillage a poser, en longueur DEVELOPPEE :"
                 + " un collecteur courbe en demande plus que sa corde.";
        }

        /// <summary>
        /// Ce que le référentiel ne permet pas de dire, dit une fois par passage. Trois
        /// manques, et chacun est précis.
        /// </summary>
        public const string HorsControle =
            "Trois choses que ce passage ne dit PAS, faute de source. La CONFORMITE du"
            + " produit a " + Norme + " n'est pas une propriete du dessin : c'est une piece"
            + " achetee, le plan ne peut que rappeler la norme. La COULEUR n'est dans"
            + " aucune source depouillee -- " + Norme + " code les reseaux par couleur,"
            + " mais le referentiel AROD n'en reproduit pas la table, et l'inventer serait"
            + " sans autorite. Le COUT enfin : prix_base.json du skill arod-devis-travaux"
            + " porte « Grillage avertisseur » a 2 EUR, mais avec une unite NULLE -- le"
            + " metre lineaire ? le metre carre ? le rouleau ? Sans unite, multiplier"
            + " serait fabriquer un chiffre. La longueur est donnee, le prix non.";

        /// <summary>
        /// Pourquoi ce passage ne dessine rien, dit une fois — sans quoi on le croirait
        /// incomplet.
        /// </summary>
        public const string PourquoiAucunDessin =
            "Ce passage ne DESSINE rien, et c'est voulu. La seule non-conformite qu'il"
            + " pourrait poser -- le grillage n'a pas sa place -- est DEJA posee par"
            + " COTATION Couverture, dont le verdict « sous 0,30 m (pas de grillage) » dit"
            + " exactement cela en lisant la meme constante. Et la profondeur de pose est"
            + " la couverture MOINS UNE CONSTANTE : une etiquette de plus, a cote de la"
            + " cote de couverture, pour un nombre obtenu en soustrayant 0,30 m,"
            + " n'apprendrait rien.";

        /// <summary>Libellé court d'un verdict, pour un relevé en console.</summary>
        public static string NomVerdict(VerdictGrillage verdict)
        {
            switch (verdict)
            {
                case VerdictGrillage.Pose: return "grillage releve";
                case VerdictGrillage.PasDePlace: return "sans place pour le grillage";
                case VerdictGrillage.Indeterminee: return "profondeur de pose incalculable";
                case VerdictGrillage.SansObjet: return "en elevation (sans objet)";
                default: return null;
            }
        }

        /// <summary>
        /// Le bilan en clair. Ne mentionne que ce qui est arrivé.
        /// </summary>
        public static string Bilan(BilanGrillage b)
        {
            if (b == null) return null;

            List<string> parts = new List<string>();
            if (b.Relevees > 0)
                parts.Add(Compte(b.Relevees, "grillage releve", "grillages releves"));
            if (b.SansPlace > 0)
                parts.Add(Compte(b.SansPlace, "sans place", "sans place"));
            if (b.Indeterminees > 0)
                parts.Add(Compte(b.Indeterminees, "incalculable", "incalculables"));
            if (b.SansObjet > 0)
                parts.Add(Compte(b.SansObjet, "en elevation", "en elevation"));

            if (parts.Count == 0)
            {
                return b.Examinees == 0
                    ? "Rien a relever : aucune canalisation du reseau."
                    : "Rien a signaler.";
            }
            return string.Join(" " + Separateur + " ", parts.ToArray());
        }

        /// <summary>
        /// Pourquoi rien n'a été relevé, quand c'est le cas. Null sinon. Les mêmes trois
        /// situations que pour la couverture et le lit de pose.
        /// </summary>
        public static string Explication(int relevees, int examinees, int enterrees)
        {
            if (relevees > 0) return null;
            if (examinees == 0)
            {
                return "Aucune canalisation raccordee a deux ouvrages : la profondeur de"
                     + " pose se calcule depuis la couverture, donc depuis le reseau."
                     + " Verifier le raccordement des traces.";
            }
            if (enterrees == 0)
            {
                return "Toutes les canalisations de ce plan sont en elevation : il n'y a"
                     + " pas de grillage avertisseur a poser.";
            }
            return "Aucune couverture calculable : il manque les profondeurs, les"
                 + " diametres, ou les deux. FILEAU cale les profondeurs depuis les pentes"
                 + " et la couverture du regard de tete.";
        }

        /// <summary>Le séparateur des cotes du plan : le point médian du gabarit.</summary>
        private const string Separateur = "·";

        private const double Eps = 1e-9;

        /// <summary>Une profondeur ou une longueur au centimètre : c'est un relevé.</summary>
        private static string Nombre(double metres)
        {
            double arrondie = Math.Round(metres, 2);
            if (arrondie == 0.0) arrondie = 0.0;
            return arrondie.ToString("0.00", CultureInfo.InvariantCulture);
        }

        /// <summary>Un SEUIL, sans décimales inutiles : `0.3` et non `0.30`.</summary>
        private static string Seuil(double metres)
        {
            return metres.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private static string Compte(int n, string singulier, string pluriel)
        {
            return n.ToString(CultureInfo.InvariantCulture) + " " + (n > 1 ? pluriel : singulier);
        }
    }
}
