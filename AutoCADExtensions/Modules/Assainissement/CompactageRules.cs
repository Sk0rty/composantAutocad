using System;
using System.Collections.Generic;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Ce que le plan permet de dire du compactage d'une tranchée.</summary>
    public enum VerdictCompactage
    {
        /// <summary>Canalisation en élévation : pas de tranchée à compacter.</summary>
        SansObjet,
        /// <summary>Profondeur ou diamètre inconnus : rien à compter.</summary>
        Indeterminee,
        /// <summary>Sous la couverture minimale : méthode adaptée à préciser au marché.</summary>
        MethodeAdaptee,
        /// <summary>Compactage courant : couches successives, objectif au CCTP.</summary>
        Courant
    }

    /// <summary>Ce qu'un passage de relevé de compactage a trouvé et fait.</summary>
    public sealed class BilanCompactage
    {
        /// <summary>Canalisations dont le compactage est relevé.</summary>
        public int Relevees;
        /// <summary>Canalisations réclamant une méthode de compactage adaptée.</summary>
        public int MethodeAdaptee;
        /// <summary>Canalisations dont la tranchée réclame un blindage.</summary>
        public int Blindees;
        /// <summary>Canalisations en élévation.</summary>
        public int SansObjet;
        /// <summary>Compactages non calculables.</summary>
        public int Indeterminees;
        /// <summary>Canalisations examinées.</summary>
        public int Examinees;
        /// <summary>Total des couches à compacter, enrobage et remblai confondus.</summary>
        public int Couches;
        /// <summary>Total des couches de remblai, celles qui suivent un retrait de blindage.</summary>
        public int CouchesBlindees;
    }

    /// <summary>
    /// Le compactage : combien de couches, où la méthode doit changer, et ce qui reste au
    /// marché.
    ///
    /// **Une correction d'abord.** `COTATION REMblai` affirmait que l'épaisseur des
    /// couches n'était chiffrée nulle part dans les sources. C'était faux, et le dépouillement
    /// du compactage l'a montré : elle est au **bordereau type AROD** —
    /// `arod-devis-travaux/references/bordereau_type.md` : « Remblaiement et compactage
    /// **par couches de 20 cm** », repris à l'identique dans
    /// `comprehension_devis_travaux.md`. Ce n'est pas le F70-I qui la donne : le fascicule
    /// renvoie l'objectif de densification au **CCTP** (§5, citant F70 simpl. p. 55–62 et
    /// F70-I tableaux 6–7) et ne chiffre pas la couche. Les 20 cm sont donc la **pratique
    /// AROD**, qui vient remplir exactement la case que la norme laisse au marché. Les deux
    /// sources ne se contredisent pas, elles se complètent — mais il faut dire laquelle
    /// parle, parce qu'elles n'ont pas la même autorité.
    ///
    /// **Ce qui se compte.** Deux zones, deux comptes, parce que l'exigence n'y est pas la
    /// même :
    ///
    /// | Zone | Hauteur | Exigence propre |
    /// |---|---|---|
    /// | zone d'enrobage | <see cref="EnrobageRules.HauteurM"/> | le compactage **ne doit pas endommager le tuyau** (§5) |
    /// | remblai proprement dit | <see cref="RemblaiRules.HauteurM"/> | couches successives, objectif au CCTP |
    ///
    /// **La largeur de tranchée est une donnée de compactage.** C'est le référentiel qui le
    /// dit, et c'est facile à manquer : les largeurs du Tableau 11 vont **au-delà** des
    /// minima NF EN 1610 « pour permettre l'accès du personnel **et le compactage** »
    /// (F70-I §6.7.4, p. 126). La largeur que `COTATION Tranchee` calcule déjà n'est donc
    /// pas qu'une affaire de pose : c'est la **condition de faisabilité** du compactage. Là
    /// où elle manque, le nombre de couches ne veut plus rien dire.
    ///
    /// **Le blindage et le compactage sont couplés.** Le référentiel recommande le retrait
    /// du blindage **par couche, avant compactage** (§5). Là où `COTATION Tranchee` rend le
    /// blindage obligatoire, le nombre de couches du remblai est donc **aussi** le nombre
    /// d'opérations de retrait — une conséquence que ni l'un ni l'autre des deux passages
    /// ne tire seul.
    ///
    /// **Où la méthode doit changer.** Sous la couverture minimale de 0,80 m, le F70-I
    /// (p. 70) sort du domaine de son calcul mécanique et demande « conditions spéciales /
    /// **méthode de compactage adaptée** à préciser au marché ». Le plan sait exactement où
    /// c'est, puisqu'il sait la couverture : le verdict est **déduit** de
    /// <see cref="CouvertureRules.Juger"/>, jamais remesuré, et un témoin au banc prouve que
    /// la déduction coïncide au centimètre avec le seuil de 0,80 m.
    ///
    /// **Ce qui ne se chiffre pas, et pourquoi c'est un cas nouveau.** L'**objectif de
    /// densification** est explicitement renvoyé au CCTP par le fascicule : il n'est pas
    /// absent des sources, il y est désigné comme ne leur appartenant pas. Et le **matériel**
    /// est bien tarifé — `prix_base.md` donne la pilonneuse à 30 EUR et la plaque vibrante à
    /// 56 EUR, **par jour de location** —, mais c'est la **durée** qui manque. (Corrigé
    /// depuis : le référentiel donne une cadence de terrassement de 3 m/jour, dont
    /// <see cref="DeblaiRules.JoursTerrassement"/> tire les jours de terrassement ; reste
    /// à savoir si le matériel de compactage est loué sur cette même durée.) Troisième
    /// manque, de troisième nature : pour le grillage le
    /// prix était sans unité, pour l'enrobage le matériau n'était pas spécifié, ici le prix
    /// et l'unité sont nets et c'est la **quantité** qui est hors du plan. Le bordereau AROD
    /// tranche d'ailleurs la question à sa façon : le remblaiement-compactage y est au
    /// **forfait**, quantité 1 — le nombre de couches change le **chantier**, pas le devis.
    ///
    /// **Ce passage ne dessine rien** : tout ce qu'il pourrait poser est déjà posé, la
    /// couverture par `COTATION Couverture` et le blindage par `COTATION Tranchee`.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class CompactageRules
    {
        /// <summary>
        /// L'épaisseur d'une couche de remblayage : **0,20 m**.
        ///
        /// Source : **bordereau type AROD** — « Remblaiement et compactage par couches de
        /// 20 cm » (`arod-devis-travaux/references/bordereau_type.md`, repris dans
        /// `comprehension_devis_travaux.md`). **Pas** le F70-I, qui renvoie l'objectif de
        /// densification au CCTP sans chiffrer la couche : c'est une pratique AROD qui
        /// remplit la case laissée au marché, et elle n'a donc pas l'autorité d'une valeur
        /// normative.
        /// </summary>
        public const double EpaisseurCoucheM = 0.20;

        /// <summary>
        /// Le nombre de couches nécessaires pour une hauteur donnée : la hauteur divisée
        /// par l'épaisseur de couche, **arrondie au-dessus**.
        ///
        /// Rend **zéro** quand il n'y a rien à compacter — hauteur nulle, négative,
        /// inconnue ou infinie. Zéro ne distingue donc pas « rien » de « on ne sait pas » :
        /// c'est <see cref="Juger"/> qui le dit, comme partout ailleurs ici.
        /// </summary>
        public static int Couches(double hauteurM)
        {
            if (double.IsNaN(hauteurM) || double.IsInfinity(hauteurM)) return 0;
            if (hauteurM <= Eps) return 0;
            return (int)Math.Ceiling(hauteurM / EpaisseurCoucheM - Eps);
        }

        /// <summary>
        /// L'épaisseur de la **dernière** couche, en mètres : ce qui reste après les
        /// couches pleines. Vaut <see cref="EpaisseurCoucheM"/> quand la hauteur tombe
        /// juste. NaN quand il n'y a pas de couche.
        ///
        /// Elle est donnée parce qu'elle appelle une réserve : une dernière couche de 2 cm
        /// n'est pas une passe de compactage, c'est un reliquat que le chantier répartit
        /// sur les couches précédentes. Le compte est un **ordre de passes**, pas une
        /// prescription de mise en œuvre.
        /// </summary>
        public static double DerniereCoucheM(double hauteurM)
        {
            int n = Couches(hauteurM);
            if (n <= 0) return double.NaN;
            double reste = hauteurM - (n - 1) * EpaisseurCoucheM;
            return reste <= Eps ? EpaisseurCoucheM : reste;
        }

        /// <summary>
        /// La couverture oblige-t-elle à une **méthode de compactage adaptée** ?
        ///
        /// Oui pour tout ce qui est sous la couverture minimale de
        /// <see cref="CouvertureRules.MiniChausseeM"/> : « En deçà → conditions spéciales /
        /// méthode de compactage adaptée à préciser au marché » (F70-I p. 70). Le verdict
        /// est **déduit** de celui de la couverture, jamais remesuré — une seule mesure, un
        /// seul arbitre. Un témoin au banc prouve que la déduction coïncide au centimètre
        /// avec le seuil.
        /// </summary>
        public static bool MethodeAdaptee(VerdictCouverture couverture)
        {
            switch (couverture)
            {
                case VerdictCouverture.Decouverte:
                case VerdictCouverture.SousRemblaiInitial:
                case VerdictCouverture.SansGrillage:
                case VerdictCouverture.ConditionsSpeciales:
                case VerdictCouverture.SousChaussee:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Le verdict, déduit de celui de la couverture.</summary>
        public static VerdictCompactage Juger(VerdictCouverture couverture, bool enterree)
        {
            if (!enterree) return VerdictCompactage.SansObjet;
            if (couverture == VerdictCouverture.SansObjet
                || couverture == VerdictCouverture.Indeterminee)
                return VerdictCompactage.Indeterminee;
            return MethodeAdaptee(couverture)
                ? VerdictCompactage.MethodeAdaptee
                : VerdictCompactage.Courant;
        }

        /// <summary>
        /// Une ligne de relevé, pour la console. Rend null quand il n'y a rien à relever.
        ///
        /// Les deux comptes sont donnés séparément parce que les deux zones n'ont pas la
        /// même exigence : l'enrobage ne doit pas endommager le tuyau, le remblai suit
        /// l'objectif du CCTP.
        /// </summary>
        public static string Ligne(string repere, int couchesEnrobage, int couchesRemblai,
                                   double derniereM, VerdictCompactage verdict, bool blindage)
        {
            if (verdict == VerdictCompactage.SansObjet
                || verdict == VerdictCompactage.Indeterminee) return null;

            int total = couchesEnrobage + couchesRemblai;
            if (total <= 0) return null;

            string r = (repere ?? string.Empty).Trim();
            string t = (r.Length == 0 ? "" : r + " " + Separateur + " ")
                     + Compte(total, "couche", "couches") + " de "
                     + Seuil(EpaisseurCoucheM) + " m";

            if (couchesEnrobage > 0 && couchesRemblai > 0)
            {
                t += " (" + couchesEnrobage.ToString(CultureInfo.InvariantCulture)
                   + " enrobage + " + couchesRemblai.ToString(CultureInfo.InvariantCulture)
                   + " remblai)";
            }
            if (!double.IsNaN(derniereM) && derniereM < EpaisseurCoucheM - Eps)
                t += ", derniere " + Nombre(derniereM) + " m";
            if (blindage && couchesRemblai > 0)
            {
                t += " " + Separateur + " "
                   + Compte(couchesRemblai, "retrait de blindage", "retraits de blindage");
            }
            if (verdict == VerdictCompactage.MethodeAdaptee)
                t += " " + Separateur + " methode adaptee a preciser au marche";

            return t;
        }

        /// <summary>Ce que le verdict signifie, en clair. Null quand il se suffit.</summary>
        public static string Explication(VerdictCompactage verdict)
        {
            switch (verdict)
            {
                case VerdictCompactage.MethodeAdaptee:
                    return "Sous " + Seuil(CouvertureRules.MiniChausseeM) + " m de"
                         + " couverture, le F70-I (p.70) sort du domaine de son calcul"
                         + " mecanique et demande « conditions speciales / METHODE DE"
                         + " COMPACTAGE ADAPTEE a preciser au marche ». Le plan dit ou,"
                         + " le marche dit comment. Ce verdict est deduit de celui de"
                         + " COTATION Couverture, pas remesure.";
                case VerdictCompactage.Indeterminee:
                    return "Profondeur ou diametre inconnus : la couverture ne se calcule"
                         + " pas, donc ni les hauteurs ni les couches. FILEAU cale les"
                         + " profondeurs, CANALMODIF enregistre les diametres.";
                case VerdictCompactage.SansObjet:
                    return "Canalisation en elevation : pas de tranchee a compacter.";
                default:
                    return null;
            }
        }

        /// <summary>Libellé court d'un verdict, pour un relevé en console.</summary>
        public static string NomVerdict(VerdictCompactage verdict)
        {
            switch (verdict)
            {
                case VerdictCompactage.Courant: return "compactage courant";
                case VerdictCompactage.MethodeAdaptee: return "methode adaptee a preciser";
                case VerdictCompactage.Indeterminee: return "compactage incalculable";
                case VerdictCompactage.SansObjet: return "en elevation (sans objet)";
                default: return null;
            }
        }

        /// <summary>D'où viennent les 20 cm, et de quelle autorité.</summary>
        public const string SourceEpaisseur =
            "Les couches de 0,20 m viennent du BORDEREAU TYPE AROD (« Remblaiement et"
            + " compactage par couches de 20 cm »), PAS du F70-I, qui renvoie l'objectif de"
            + " densification au CCTP sans chiffrer la couche. C'est donc une pratique AROD"
            + " qui remplit la case laissee au marche : elle n'a pas l'autorite d'une valeur"
            + " normative, et le CCTP d'une affaire peut la changer. A corriger ici : le"
            + " passage COTATION REMblai affirmait que cette epaisseur n'etait chiffree"
            + " nulle part -- c'etait faux, elle etait simplement dans le devis et non dans"
            + " la prescription.";

        /// <summary>Les deux zones, et pourquoi on les compte séparément.</summary>
        public const string DeuxZones =
            "DEUX ZONES, deux comptes, parce que l'exigence n'y est pas la meme. La zone"
            + " d'enrobage (lit + Dext + remblai initial) doit etre compactee SANS"
            + " ENDOMMAGER LE TUYAU (S5) -- c'est la que la precaution porte. Le remblai"
            + " proprement dit, au-dessus, suit l'objectif de densification du CCTP. Un"
            + " total unique aurait masque cette difference.";

        /// <summary>
        /// La largeur de tranchée est une donnée de compactage — dit par le référentiel.
        /// </summary>
        public const string LargeurEtCompactage =
            "LA LARGEUR EST UNE DONNEE DE COMPACTAGE, et c'est facile a manquer : les"
            + " largeurs du Tableau 11 vont AU-DELA des minima NF EN 1610 « pour permettre"
            + " l'acces du personnel ET LE COMPACTAGE » (F70-I S6.7.4, p.126). La largeur"
            + " que COTATION Tranchee calcule deja n'est donc pas qu'une affaire de pose :"
            + " c'est la CONDITION DE FAISABILITE du compactage. La ou elle manque, le"
            + " nombre de couches ne veut plus rien dire.";

        /// <summary>Le couplage blindage / compactage, et ce qu'il implique.</summary>
        public const string RetraitBlindage =
            "BLINDAGE ET COMPACTAGE SONT COUPLES : le referentiel recommande le retrait du"
            + " blindage PAR COUCHE, AVANT compactage (S5 ; F70 simpl. p.55-62). La ou"
            + " COTATION Tranchee rend le blindage obligatoire, le nombre de couches du"
            + " remblai est donc AUSSI le nombre d'operations de retrait -- une consequence"
            + " que ni l'un ni l'autre des deux passages ne tire seul.";

        /// <summary>Ce qui est renvoyé au marché, et qui n'est pas un oubli.</summary>
        public const string Objectif =
            "L'OBJECTIF DE DENSIFICATION est fixe au CCTP (S5, citant F70 simpl. p.55-62 et"
            + " F70-I tableaux 6-7). Il n'est pas ABSENT des sources : il y est DESIGNE"
            + " comme ne leur appartenant pas. La nuance compte -- une valeur absente"
            + " pourrait etre retrouvee ailleurs, une valeur renvoyee au marche ne peut pas"
            + " l'etre.";

        /// <summary>
        /// Le matériel est tarifé, la durée non : un manque d'une troisième nature.
        /// </summary>
        public const string Materiel =
            "LE MATERIEL EST TARIFE, LA DUREE NON. prix_base.md donne la pilonneuse a"
            + " 30 EUR et la plaque vibrante a 56 EUR, PAR JOUR DE LOCATION : le prix et"
            + " l'unite sont nets, c'est la QUANTITE -- un nombre de JOURS -- qui manque."
            + " A corriger ici : ce passage a d'abord dit qu'aucune geometrie ne la donne,"
            + " et c'etait trop fort. Le referentiel donne une cadence de terrassement"
            + " enterre de 3 m/jour, dont COTATION DEblai tire les jours de TERRASSEMENT ;"
            + " ce qui reste hors sources, c'est de savoir si le materiel de compactage est"
            + " loue sur cette meme duree. Troisieme manque, de troisieme nature : pour le"
            + " grillage le prix etait sans unite, pour l'enrobage le materiau n'etait pas"
            + " specifie, ici le defaut est du cote du PLAN et non du referentiel. Le"
            + " bordereau AROD tranche d'ailleurs a sa facon : le remblaiement-compactage y"
            + " est au FORFAIT, quantite 1 -- le nombre de couches change le CHANTIER, pas"
            + " le devis.";

        /// <summary>La réserve sur le compte lui-même.</summary>
        public const string Reserve =
            "Le compte est un ORDRE DE PASSES, pas une prescription de mise en oeuvre : une"
            + " derniere couche de quelques centimetres n'est pas une passe, c'est un"
            + " reliquat que le chantier repartit sur les couches precedentes. Et les"
            + " hauteurs dont il part heritent de leurs propres reserves -- couverture"
            + " majorante, fouille minorante.";

        /// <summary>Ce que le référentiel ne permet pas de contrôler.</summary>
        public const string HorsControle =
            "Hors de portee. L'objectif de densification (renvoye au CCTP), l'energie de"
            + " compactage, le nombre de passes par couche et le choix du materiel ne sont"
            + " pas des grandeurs du plan. Le « compactage ne doit pas endommager le tuyau »"
            + " non plus : c'est une methode de chantier, pas une mesure. Ce passage dit"
            + " COMBIEN de couches et OU la methode doit changer ; il ne dit pas COMMENT"
            + " compacter.";

        /// <summary>Pourquoi ce passage ne dessine rien.</summary>
        public const string PourquoiAucunDessin =
            "Ce passage ne DESSINE rien, comme Grillage, ENrobage et REMblai : tout ce"
            + " qu'il pourrait poser est deja pose -- la couverture insuffisante par"
            + " COTATION Couverture, le blindage obligatoire par COTATION Tranchee. Les"
            + " quatre passages de mise en oeuvre RAPPORTENT, ils ne redessinent pas ce qui"
            + " est deja sur le plan.";

        /// <summary>Les totaux, dits en clair. Rend null quand il n'y a rien à fournir.</summary>
        public static string Total(int couches, int couchesBlindees)
        {
            if (couches <= 0) return null;
            string t = Compte(couches, "couche", "couches") + " de "
                     + Seuil(EpaisseurCoucheM) + " m a compacter au total";
            if (couchesBlindees > 0)
            {
                t += ", dont " + couchesBlindees.ToString(CultureInfo.InvariantCulture)
                   + " precedees d'un retrait de blindage";
            }
            return t + ".";
        }

        /// <summary>Le bilan en clair. Ne mentionne que ce qui est arrivé.</summary>
        public static string Bilan(BilanCompactage b)
        {
            if (b == null) return null;

            List<string> parts = new List<string>();
            if (b.Relevees > 0)
                parts.Add(Compte(b.Relevees, "tranchee relevee", "tranchees relevees"));
            if (b.MethodeAdaptee > 0)
                parts.Add(Compte(b.MethodeAdaptee, "methode adaptee a preciser",
                                 "methodes adaptees a preciser"));
            if (b.Blindees > 0)
                parts.Add(Compte(b.Blindees, "avec retrait de blindage",
                                 "avec retrait de blindage"));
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

        /// <summary>Pourquoi rien n'a été relevé, quand c'est le cas. Null sinon.</summary>
        public static string Explication(int relevees, int examinees, int enterrees)
        {
            if (relevees > 0) return null;
            if (examinees == 0)
            {
                return "Aucune canalisation raccordee a deux ouvrages : les couches se"
                     + " comptent sur les hauteurs d'enrobage et de remblai, donc sur les"
                     + " profondeurs, donc sur le reseau. Verifier le raccordement des"
                     + " traces.";
            }
            if (enterrees == 0)
            {
                return "Toutes les canalisations de ce plan sont en elevation : il n'y a"
                     + " pas de tranchee a compacter.";
            }
            return "Aucune couche calculable : il manque les diametres, les profondeurs, ou"
                 + " les deux. FILEAU cale les profondeurs, CANALMODIF enregistre les"
                 + " diametres.";
        }

        /// <summary>Le séparateur des cotes du plan : le point médian du gabarit.</summary>
        private const string Separateur = "·";

        private const double Eps = 1e-9;

        private static string Nombre(double v)
        {
            double a = Math.Round(v, 2);
            if (a == 0.0) a = 0.0;
            return a.ToString("0.00", CultureInfo.InvariantCulture);
        }

        private static string Seuil(double v)
        {
            return v.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private static string Compte(int n, string singulier, string pluriel)
        {
            return n.ToString(CultureInfo.InvariantCulture) + " " + (n > 1 ? pluriel : singulier);
        }
    }
}
