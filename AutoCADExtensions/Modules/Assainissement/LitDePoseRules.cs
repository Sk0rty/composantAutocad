using System;
using System.Collections.Generic;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>La nature du sol, qui fixe l'épaisseur du lit de pose.</summary>
    public enum NatureSol
    {
        /// <summary>Sol normal : lit de pose de 0,10 m.</summary>
        Normal,
        /// <summary>Sol dur ou rocheux : lit de pose de 0,15 m.</summary>
        Dur
    }

    /// <summary>Ce que le lit de pose donne, ou ne donne pas, pour une canalisation.</summary>
    public enum VerdictLit
    {
        /// <summary>Canalisation en élévation : il n'y a pas de fouille.</summary>
        SansObjet,
        /// <summary>Profondeur inconnue : la fouille ne se calcule pas.</summary>
        Indeterminee,
        /// <summary>La fouille est calculée, et la pente du projet est connue.</summary>
        Calculee,
        /// <summary>
        /// La fouille est calculée, mais aucune pente n'est enregistrée : le lit n'a pas
        /// de pente à dresser.
        /// </summary>
        SansPenteADresser
    }

    /// <summary>Ce qu'un passage de cotation du lit de pose a trouvé et fait.</summary>
    public sealed class BilanLit
    {
        /// <summary>Cotes posées.</summary>
        public int Posees;
        /// <summary>Canalisations qui en portaient déjà une, et qu'on a laissées.</summary>
        public int DejaCotees;
        /// <summary>Anciennes cotes retirées avant d'en reposer une.</summary>
        public int Retirees;
        /// <summary>Canalisations sans pente enregistrée : pas de pente à dresser.</summary>
        public int SansPente;
        /// <summary>Canalisations en élévation : pas de fouille.</summary>
        public int SansObjet;
        /// <summary>Fouilles non calculables.</summary>
        public int Indeterminees;
        /// <summary>Canalisations examinées.</summary>
        public int Examinees;
    }

    /// <summary>
    /// Le lit de pose, et la profondeur de fouille qu'il implique.
    ///
    /// **Les valeurs, et leur source.** `regles_conception.md` §5, qui cite F70-I
    /// §5.1.2.2.2 p. 72 et le fascicule 70 simplifié p. 43/59 :
    ///
    /// | Sol | Épaisseur du lit |
    /// |---|---|
    /// | normal | **≥ 0,10 m** |
    /// | dur ou rocheux | **≥ 0,15 m** |
    ///
    /// L'épaisseur se mesure **sous la génératrice inférieure**, et le même texte ajoute
    /// deux prescriptions : « lit dressé à la **pente du projet** ; **niches** au droit des
    /// collets/emboîtures ».
    ///
    /// **Ce qui se contrôle, et ce qui ne se contrôle pas.** L'épaisseur posée sur le
    /// chantier n'est pas dans le dessin : ce n'est pas un défaut du plan, c'est une
    /// grandeur de mise en œuvre. Prétendre la juger serait inventer. Ce que le plan
    /// détermine, en revanche, c'est la **profondeur de fouille** que le lit impose :
    ///
    ///     fouille = profondeur du fil d'eau + epaisseur de paroi + lit de pose
    ///
    /// C'est un nombre que le plan n'a nulle part et **qu'un terrassier lit** — comme la
    /// couverture, et pour la même raison. Ce passage le cote.
    ///
    /// **Et c'est un MINORANT**, exactement à l'inverse de la couverture :
    ///
    /// - l'**épaisseur de paroi** n'est pas au référentiel. Elle est donc omise, ce qui
    ///   **sous-estime** la fouille d'une épaisseur de paroi ;
    /// - la profondeur d'un ouvrage est celle du fil d'eau le plus BAS qui s'y raccorde
    ///   (<see cref="FilEauRules"/>), ce qui **sur**-estime la fouille d'une canalisation
    ///   dont le radier est plus haut.
    ///
    /// Les deux ne tirent pas dans le même sens, à la différence de la couverture. La
    /// seule chose qu'on puisse affirmer est donc la plus faible : la fouille **ne peut
    /// pas être moins profonde que le fil d'eau plus le lit**, et c'est ce que la cote
    /// écrit — `fouille 1.45 m mini`.
    ///
    /// **Le point coté est l'AVAL.** La fouille est la plus profonde à l'aval, et c'est la
    /// profondeur maximale qui dimensionne le blindage et le volume terrassé. C'est
    /// l'inverse du contrôle de couverture, qui regarde l'amont parce que la couverture y
    /// est la plus faible : chaque contrôle regarde là où il peut être mis en défaut.
    ///
    /// **Un seul verdict, et il est sourcé.** Le lit se dresse « à la pente du projet » :
    /// une canalisation qui n'enregistre aucune pente n'a donc **pas de pente à dresser**,
    /// et c'est dit. La contre-pente, elle, est déjà signalée par `COTATION Pentes` — la
    /// redire ici serait du bruit.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class LitDePoseRules
    {
        /// <summary>
        /// Lit de pose sur sol normal : **0,10 m** sous la génératrice inférieure.
        /// F70-I §5.1.2.2.2 p. 72 ; F70 simplifié p. 43/59.
        /// </summary>
        public const double LitNormalM = 0.10;

        /// <summary>
        /// Lit de pose sur sol dur ou rocheux : **0,15 m**. Même source.
        /// </summary>
        public const double LitDurM = 0.15;

        /// <summary>L'épaisseur de lit qu'impose une nature de sol.</summary>
        public static double Epaisseur(NatureSol sol)
        {
            return sol == NatureSol.Dur ? LitDurM : LitNormalM;
        }

        /// <summary>Le libellé d'une nature de sol, tel que le référentiel la nomme.</summary>
        public static string NomSol(NatureSol sol)
        {
            return sol == NatureSol.Dur ? "sol dur ou rocheux" : "sol normal";
        }

        /// <summary>Le mot-clé d'invite d'une nature de sol.</summary>
        public static string MotCle(NatureSol sol)
        {
            return sol == NatureSol.Dur ? "Dur" : "Normal";
        }

        /// <summary>
        /// La nature de sol d'un mot-clé. Tout ce qui n'est pas reconnu rend
        /// <see cref="NatureSol.Normal"/> : c'est le cas le plus fréquent, et le lit le
        /// plus mince — donc la fouille la moins profonde, qui ne surestime rien.
        /// </summary>
        public static NatureSol SolDepuisMotCle(string motCle)
        {
            string m = (motCle ?? string.Empty).Trim();
            return m.StartsWith("D", StringComparison.OrdinalIgnoreCase)
                ? NatureSol.Dur : NatureSol.Normal;
        }

        /// <summary>
        /// La profondeur de fouille minimale : le fil d'eau plus le lit de pose.
        ///
        /// L'épaisseur de paroi est OMISE, faute d'être au référentiel : la vraie fouille
        /// est plus profonde d'une paroi. D'où « mini » sur la cote. NaN si la profondeur
        /// de fil d'eau est inconnue.
        /// </summary>
        public static double Fouille(double profondeurFilEau, NatureSol sol)
        {
            if (double.IsNaN(profondeurFilEau) || double.IsInfinity(profondeurFilEau))
                return double.NaN;
            return profondeurFilEau + Epaisseur(sol);
        }

        /// <summary>
        /// Le verdict : la fouille est-elle calculable, et le lit a-t-il une pente à
        /// dresser ?
        ///
        /// <paramref name="enterree"/> dit si la canalisation est enterrée : en élévation,
        /// il n'y a pas de fouille. <paramref name="pente"/> est la pente enregistrée, NaN
        /// quand elle manque.
        /// </summary>
        public static VerdictLit Juger(double fouille, bool enterree, double pente)
        {
            if (!enterree) return VerdictLit.SansObjet;
            if (double.IsNaN(fouille) || double.IsInfinity(fouille))
                return VerdictLit.Indeterminee;
            if (double.IsNaN(pente) || double.IsInfinity(pente))
                return VerdictLit.SansPenteADresser;
            return VerdictLit.Calculee;
        }

        /// <summary>
        /// Le texte de la cote, ou **null** quand il n'y a rien à coter.
        ///
        /// `mini` n'est pas une précaution de style : la paroi du tuyau manque au calcul,
        /// donc le nombre écrit est un plancher. L'épaisseur du lit et la nature du sol
        /// retenue sont écrites aussi — sans elles, le nombre ne serait pas
        /// reproductible, et c'est l'opérateur qui a choisi le sol.
        /// </summary>
        public static string Texte(string repere, double fouille, VerdictLit verdict,
                                   NatureSol sol)
        {
            if (verdict == VerdictLit.SansObjet || verdict == VerdictLit.Indeterminee)
                return null;

            string r = (repere ?? string.Empty).Trim();
            string t = (r.Length == 0 ? "" : r + " " + Separateur + " ")
                     + "fouille " + Nombre(fouille) + " m mini "
                     + Separateur + " lit " + Seuil(Epaisseur(sol)) + " m sur "
                     + NomSol(sol);

            if (verdict == VerdictLit.SansPenteADresser)
                t += " " + Separateur + " pas de pente a dresser";

            return t;
        }

        /// <summary>
        /// Ce que le verdict signifie, en clair, pour la console. Null quand il se suffit.
        /// </summary>
        public static string Explication(VerdictLit verdict)
        {
            switch (verdict)
            {
                case VerdictLit.SansPenteADresser:
                    return "F70-I demande un lit DRESSE A LA PENTE DU PROJET : sans pente"
                         + " enregistree, il n'y a pas de pente a dresser. CANALMODIF"
                         + " l'enregistrera. La contre-pente, elle, est deja signalee par"
                         + " COTATION Pentes -- la redire ici serait du bruit.";
                case VerdictLit.Indeterminee:
                    return "Profondeur de fil d'eau inconnue : la fouille ne se calcule"
                         + " pas. FILEAU la cale depuis les pentes et la couverture du"
                         + " regard de tete.";
                case VerdictLit.SansObjet:
                    return "Canalisation en elevation : il n'y a pas de fouille.";
                default:
                    return null;
            }
        }

        /// <summary>
        /// Ce que ce passage ne contrôle PAS, dit plutôt que laissé croire. C'est la
        /// limite de l'exercice, et elle est large.
        /// </summary>
        public const string HorsControle =
            "L'EPAISSEUR POSEE sur le chantier n'est pas dans le dessin : ce n'est pas un"
            + " defaut du plan, c'est une grandeur de mise en oeuvre, et pretendre la juger"
            + " serait inventer. Ne sont pas controlees non plus les NICHES au droit des"
            + " collets et emboitures, que F70-I S5.1.2.2.2 demande au meme endroit, ni"
            + " l'assise ni le remblai lateral de la zone d'enrobage. Ce passage cote la"
            + " profondeur de fouille que le lit implique, et c'est tout ce que le plan"
            + " permet d'en dire.";

        /// <summary>
        /// Pourquoi la fouille cotée est un MINORANT, dit une fois par passage.
        /// </summary>
        public const string Reserve =
            "La fouille cotee est un MINORANT : l'epaisseur de paroi du tuyau n'est pas au"
            + " referentiel, donc elle est omise, et la vraie fouille est plus profonde"
            + " d'une paroi. En sens inverse, la profondeur d'un ouvrage est celle du fil"
            + " d'eau le plus BAS qui s'y raccorde. Les deux ne tirent pas du meme cote --"
            + " a la difference de la couverture, dont les deux approximations se cumulent"
            + " -- donc seule la borne basse est affirmee.";

        /// <summary>
        /// Pourquoi l'AVAL est le point coté, dit une fois aussi : c'est le choix inverse
        /// de celui du contrôle de couverture, et la raison vaut d'être lue.
        /// </summary>
        public const string PourquoiAval =
            "Le point cote est l'AVAL de chaque canalisation : la fouille y est la plus"
            + " profonde, et c'est la profondeur maximale qui dimensionne le blindage et le"
            + " volume terrasse. COTATION Couverture regarde l'AMONT, a l'inverse, parce"
            + " que la couverture y est la plus faible. Chaque controle regarde la ou il"
            + " peut etre mis en defaut.";

        /// <summary>Libellé court d'un verdict, pour un relevé en console.</summary>
        public static string NomVerdict(VerdictLit verdict)
        {
            switch (verdict)
            {
                case VerdictLit.Calculee: return "fouille cotee";
                case VerdictLit.SansPenteADresser: return "sans pente a dresser";
                case VerdictLit.Indeterminee: return "fouille incalculable";
                case VerdictLit.SansObjet: return "en elevation (sans objet)";
                default: return null;
            }
        }

        /// <summary>
        /// Le bilan en clair. Ne mentionne que ce qui est arrivé.
        /// </summary>
        public static string Bilan(BilanLit b)
        {
            if (b == null) return null;

            List<string> parts = new List<string>();
            if (b.Posees > 0) parts.Add(Compte(b.Posees, "cote posee", "cotes posees"));
            if (b.Retirees > 0)
                parts.Add(Compte(b.Retirees, "ancienne retiree", "anciennes retirees"));
            if (b.DejaCotees > 0) parts.Add(Compte(b.DejaCotees, "deja cotee", "deja cotees"));
            if (b.SansPente > 0)
                parts.Add(Compte(b.SansPente, "sans pente a dresser", "sans pente a dresser"));
            if (b.Indeterminees > 0)
                parts.Add(Compte(b.Indeterminees, "incalculable", "incalculables"));
            if (b.SansObjet > 0)
                parts.Add(Compte(b.SansObjet, "en elevation", "en elevation"));

            if (parts.Count == 0)
            {
                return b.Examinees == 0
                    ? "Rien a coter : aucune canalisation du reseau."
                    : "Rien a signaler.";
            }
            return string.Join(" " + Separateur + " ", parts.ToArray());
        }

        /// <summary>
        /// Pourquoi rien n'a été coté, quand c'est le cas. Null sinon. Les mêmes trois
        /// situations que pour la couverture, et pour la même raison : les confondre
        /// ferait chercher.
        /// </summary>
        public static string Explication(int cotees, int examinees, int enterrees)
        {
            if (cotees > 0) return null;
            if (examinees == 0)
            {
                return "Aucune canalisation raccordee a deux ouvrages : la fouille se"
                     + " calcule depuis la profondeur d'un ouvrage, donc depuis le reseau."
                     + " Verifier le raccordement des traces.";
            }
            if (enterrees == 0)
            {
                return "Toutes les canalisations de ce plan sont en elevation : il n'y a"
                     + " pas de fouille a coter.";
            }
            return "Aucune profondeur de fil d'eau n'est connue : FILEAU les cale depuis"
                 + " les pentes et la couverture du regard de tete.";
        }

        /// <summary>Le séparateur des cotes du plan : le point médian du gabarit.</summary>
        private const string Separateur = "·";

        /// <summary>Une profondeur au centimètre : c'est un relevé.</summary>
        private static string Nombre(double metres)
        {
            double arrondie = Math.Round(metres, 2);
            if (arrondie == 0.0) arrondie = 0.0;
            return arrondie.ToString("0.00", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Un SEUIL, sans décimales inutiles : `0.1` et non `0.10`. Même distinction que
        /// pour les 80 m de l'espacement et les 0,8 m de la couverture.
        /// </summary>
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
