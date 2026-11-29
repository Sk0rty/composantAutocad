using System;
using System.Collections.Generic;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Ce que le plan dit du regard de limite de propriété.</summary>
    public enum VerdictLimite
    {
        /// <summary>Aucun RLP sur le plan.</summary>
        Absent,
        /// <summary>Un seul, comme le bordereau l'attend.</summary>
        Unique,
        /// <summary>Plusieurs : le bordereau n'en prévoit qu'un.</summary>
        Multiple
    }

    /// <summary>Ce qu'un passage de contrôle de limite de propriété a trouvé.</summary>
    public sealed class BilanLimite
    {
        /// <summary>Ouvrages examinés.</summary>
        public int Ouvrages;
        /// <summary>Les repères reconnus comme regard de limite de propriété.</summary>
        public List<string> Rlp = new List<string>();
        /// <summary>Ce qui se trouve en aval du RLP, par repère.</summary>
        public List<string> EnAval = new List<string>();
        /// <summary>Observations « absence de regard de limite de propriété » relevées.</summary>
        public int AbsencesRelevees;
    }

    /// <summary>
    /// La limite de propriété — et il faut commencer par ce que le plan **ne porte pas**.
    ///
    /// **La limite elle-même n'est pas dessinée.** Le gabarit n'a ni calque ni bloc pour
    /// elle : le dépouillement de `logique_metier_plan_arod.md` ne trouve le mot « limite »
    /// qu'une seule fois, dans le **libellé de défaut** « absence de regard de limite de
    /// propriété ». Conséquence directe : la prescription « **en limite de propriété, le
    /// plus près possible de celle-ci** » (`regles_conception.md` §6.1) n'est **pas
    /// mesurable**. Aucune distance n'est calculée ici, et aucune limite n'est devinée
    /// depuis une clôture ou un mur — ce serait prendre un ouvrage pour une donnée
    /// foncière.
    ///
    /// **Ce qui est contrôlable, en revanche, tient à trois choses.**
    ///
    /// 1. **La présence.** Le regard est une **prescription réglementaire** (règle AROD,
    ///    confirmée par le règlement de l'EPT T1 Paris, art. 4–5), et son absence est l'un
    ///    des **treize libellés** du vocabulaire contrôlé — c'est dire qu'elle se constate
    ///    et se rapporte. Le plan sait si un RLP y figure.
    /// 2. **Le compte.** Le bordereau porte « Création de regard de visite normalisé de
    ///    limite de propriété » à l'unité, quantité « **0 ou 1** ». **Ce passage en avait
    ///    tiré qu'il n'y a qu'une limite, et c'était faux** : ce « 1 » est la quantité du
    ///    poste de devis, pas un plafond par site, et `regles_conception.md` §7 prescrit
    ///    « deux antennes (EU, EP) jusqu'aux regards de branchement **distincts** » en
    ///    séparatif. L'attendu dépend du réseau **public** —
    ///    `COTATION BPE` le demande et confronte.
    /// 3. **Ce qui se trouve en aval.** Le RLP marque la limite de responsabilité : en
    ///    amont le privé, en aval le domaine public. Or le règlement **interdit
    ///    l'équipement privé en partie publique** (`questions_canoniques.md` Q011 →
    ///    art. 4.1). Le plan sait ce qu'il y a en aval du RLP ; il ne sait pas si c'est
    ///    légitime — un branchement et l'égout lui-même le sont. **Ce passage localise, le
    ///    règlement qualifie.**
    ///
    /// **La reconnaissance n'est pas réécrite.** Elle vient de
    /// <see cref="CoupeRules.EstLimiteProp"/>, qui sert déjà au profil en long pour
    /// signaler la limite de responsabilité — un type connu (`RLP`, `BPE`, `limiteProp`…)
    /// ou un nom qui le dit. Une seule définition, deux usages.
    ///
    /// **Avec une différence d'appel, trouvée au banc et signalée.** Ce recogniseur traite
    /// le **type** et le **nom** différemment : le type est comparé à une liste exacte, le
    /// nom à des motifs. Un repère littéralement nommé `RLP` n'est donc reconnu que par la
    /// voie du type. `COUPE` ne passe les chaînes que comme **noms**
    /// (`EstLimiteProp(null, e.OuvrageId)`) : il laisse donc filer ce cas, et le profil en
    /// long ne signalerait pas un RLP ainsi nommé. Ce passage-ci essaie **les deux voies**.
    /// La divergence est dite plutôt que corrigée en passant : changer `COUPE` sort de ce
    /// qui est demandé ici.
    ///
    /// **Et ce que le référentiel demande d'autre n'est pas du dessin** : le regard doit
    /// être « de visite et de curage », fermé par **tampon hermétique**, « modèle **agréé
    /// par le service** ». Le modèle et l'emplacement précis sont fixés par le règlement de
    /// **chaque** territoire — une donnée du dossier, pas du plan.
    ///
    /// **Ce qui rendrait la mesure possible**, et c'est une recommandation précise : un
    /// **calque de limite de propriété** dans le gabarit. La distance du RLP à la limite
    /// deviendrait alors calculable, et « au plus près » vérifiable. C'est le même genre
    /// d'ajout que le marquage des annotations de `DEFAUT` — et il est du côté du gabarit,
    /// pas du code.
    ///
    /// **Ce passage ne dessine rien**, treizième de suite.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class LimiteProprieteRules
    {
        /// <summary>
        /// La quantité que le bordereau prévoit pour **le poste de devis** : **0 ou 1**
        /// regard à créer.
        ///
        /// **Ce n'est PAS un plafond par site, et ce passage l'avait dit à tort.**
        /// `regles_conception.md` §7 prescrit l'inverse en séparatif : « deux antennes
        /// (EU, EP) jusqu'aux regards de branchement **distincts** ». L'attendu dépend du
        /// réseau **public** — 1 en unitaire, 2 en séparatif —, et c'est
        /// <see cref="RegardBranchementRules.QuantiteAttendue"/> qui le porte, parce que
        /// c'est lui qui demande le type du réseau. Ici la constante ne sert plus qu'à
        /// nommer le seuil au-delà duquel le compte **mérite d'être levé**.
        /// </summary>
        public const int QuantiteAttendueMaxi = 1;

        /// <summary>
        /// Ce repère ou ce nom de bloc désigne-t-il le regard de limite de propriété ?
        ///
        /// Délégué à <see cref="CoupeRules.EstLimiteProp"/> — la reconnaissance qui sert
        /// déjà au profil en long.
        ///
        /// **Chaque chaîne est passée comme type ET comme nom**, et ce n'est pas une
        /// précaution gratuite : ce recogniseur traite les deux différemment. Le **type**
        /// est comparé à une liste exacte (`RLP`, `BPE`, `limiteProp`, `regard-lp`…), le
        /// **nom** à des motifs. Un repère littéralement nommé `RLP` n'est donc reconnu que
        /// par la voie du **type**, et un bloc `BPE` par les deux. Ne passer les chaînes que
        /// comme noms — ce que fait `COUPE` — laisse filer le premier cas.
        ///
        /// **Élargi par `COTATION BOIte`.** Ce passage disait que les motifs de nom étaient
        /// « limite de propriété » ou un nom commençant par `BPE` : c'était vrai, et c'était
        /// le défaut. Cet ouvrage a **sept** désignations dans le référentiel — les quatre
        /// mots que les treize territoires emploient selon leur règlement, le synonyme court
        /// « regard de limite », le repère métier `Brchmt` et l'étiquette MTEXT « B.P.E. » —
        /// et six échappaient. Conséquence directe sur CE fichier : un plan T7, T12, T6 ou
        /// l'un des sept territoires qui disent « regard de branchement » voyait sa boîte
        /// **non comptée**, donc <see cref="Juger"/> rendait `Absent`. La liste complète et
        /// le choix d'écarter `Égout` sont dans <see cref="BoiteBranchementRules"/>.
        /// </summary>
        public static bool EstLimite(string repere, string nomBloc)
        {
            return CoupeRules.EstLimiteProp(repere, repere)
                || CoupeRules.EstLimiteProp(nomBloc, nomBloc);
        }

        /// <summary>Le verdict de présence.</summary>
        public static VerdictLimite Juger(int nombreRlp)
        {
            if (nombreRlp <= 0) return VerdictLimite.Absent;
            return nombreRlp > QuantiteAttendueMaxi
                ? VerdictLimite.Multiple : VerdictLimite.Unique;
        }

        /// <summary>
        /// Les ouvrages directement en aval d'un repère, d'après les liaisons du réseau.
        ///
        /// Les deux listes sont parallèles : <paramref name="amonts"/>[i] est relié à
        /// <paramref name="avals"/>[i]. Comparaison insensible à la casse, comme partout
        /// pour les repères. Rend une liste vide quand le repère est le terminus — ce qui
        /// est le cas **attendu** pour un RLP.
        /// </summary>
        public static List<string> EnAval(string repere, IList<string> amonts,
                                          IList<string> avals)
        {
            List<string> sortie = new List<string>();
            if (string.IsNullOrWhiteSpace(repere) || amonts == null || avals == null)
                return sortie;

            string r = repere.Trim();
            for (int i = 0; i < amonts.Count && i < avals.Count; i++)
            {
                if (!string.Equals((amonts[i] ?? string.Empty).Trim(), r,
                                   StringComparison.OrdinalIgnoreCase)) continue;
                string aval = (avals[i] ?? string.Empty).Trim();
                if (aval.Length > 0 && !sortie.Contains(aval)) sortie.Add(aval);
            }
            return sortie;
        }

        /// <summary>Libellé court d'un verdict.</summary>
        public static string NomVerdict(VerdictLimite verdict)
        {
            switch (verdict)
            {
                case VerdictLimite.Absent:
                    return "aucun regard de limite de propriete";
                case VerdictLimite.Unique: return "un regard de limite de propriete";
                case VerdictLimite.Multiple:
                    return "plusieurs regards de limite de propriete";
                default: return null;
            }
        }

        /// <summary>Ce que le verdict signifie. Null quand il se suffit.</summary>
        public static string Explication(VerdictLimite verdict)
        {
            switch (verdict)
            {
                case VerdictLimite.Absent:
                    return "Le regard de limite de propriete est une PRESCRIPTION"
                         + " REGLEMENTAIRE (regle AROD, confirmee par le reglement de l'EPT"
                         + " T1 Paris art. 4-5), et son absence est l'un des TREIZE libelles"
                         + " du vocabulaire controle -- « absence de regard de limite de"
                         + " propriete ». Elle se constate et se rapporte. Attention"
                         + " toutefois : le plan peut n'en porter aucun parce qu'il n'y en a"
                         + " pas, ou parce qu'il n'est pas dessine. Seul le releve sur site"
                         + " tranche.";
                case VerdictLimite.Multiple:
                    return "CORRECTION : ce passage affirmait qu'il n'y a qu'une limite de"
                         + " propriete, et que plusieurs RLP sont donc une anomalie. C'est"
                         + " FAUX EN SEPARATIF. Le « 0 ou 1 » du bordereau est la quantite"
                         + " du POSTE DE DEVIS, pas un plafond par site, et"
                         + " regles_conception.md S7 prescrit « deux antennes (EU, EP)"
                         + " jusqu'aux regards de branchement DISTINCTS ». Plusieurs"
                         + " regards sont donc a LEVER, non a condamner : l'attendu est 1"
                         + " en reseau public unitaire et 2 en separatif. COTATION BPE"
                         + " demande le type du reseau et tranche.";
                case VerdictLimite.Unique:
                    return null;
                default:
                    return null;
            }
        }

        /// <summary>
        /// Le refus central : la limite n'est pas dessinée, donc « au plus près » n'est pas
        /// mesurable.
        /// </summary>
        public const string LimiteNonDessinee =
            "LA LIMITE DE PROPRIETE N'EST PAS DESIGNEE. Aucun calque ni bloc ne porte son"
            + " NOM, et le depouillement de logique_metier_plan_arod.md ne trouve le mot"
            + " « limite » qu'une seule fois, dans le LIBELLE DE DEFAUT « absence de regard"
            + " de limite de propriete ». Consequence directe : la prescription « EN LIMITE"
            + " DE PROPRIETE, LE PLUS PRES POSSIBLE DE CELLE-CI » (regles_conception.md"
            + " S6.1) n'est PAS MESURABLE. Aucune distance n'est calculee ici, et aucune"
            + " limite n'est devinee depuis une cloture ou un mur -- ce serait prendre un"
            + " ouvrage pour une donnee fonciere."
            + " CORRECTION APPORTEE PAR COTATION MATerialisation : ce passage disait"
            + " « LE GABARIT N'A NI CALQUE NI BLOC POUR ELLE », et la premiere moitie etait"
            + " FAUSSE. Le gabarit a un calque pour ca -- « A002-CADASTRE », usage « Fond"
            + " cadastral », ACI 251 --, et il etait meme deja dans CalquesArod.Tous, sans"
            + " constante pour le lire. La limite est donc souvent SUR le plan, dans le"
            + " fond cadastral ; ce qui manque n'est pas la couche, c'est que rien ne"
            + " DESIGNE laquelle de ses lignes est la limite de LA parcelle concernee. Le"
            + " refus ci-dessus tient donc entier, mais sa raison est celle-la.";

        /// <summary>Ce qui rendrait la mesure possible — une recommandation précise.</summary>
        public const string CeQuiRendraitMesurable =
            "CE QUI RENDRAIT LA MESURE POSSIBLE : une ENTITE DESIGNEE comme limite de"
            + " propriete. La distance du RLP a la limite deviendrait calculable, et « au"
            + " plus pres » verifiable -- avec, en prime, la separation prive/public pour"
            + " tout le reste du reseau. C'est le meme genre d'ajout que le marquage des"
            + " annotations de DEFAUT, et il est du cote du DESSIN, pas du code."
            + " CORRIGE PAR COTATION MATerialisation : ce passage demandait « un CALQUE DE"
            + " LIMITE DE PROPRIETE dans le gabarit » et concluait « donnez-lui un nom de"
            + " calque et le controle suit ». Le calque EXISTE deja -- A002-CADASTRE, fond"
            + " cadastral --, donc ce n'etait pas le bon remede. Et le chemin de donnees"
            + " existe aussi : l'app importe des parcelles cadastre en EPSG:2154 et calibre"
            + " une planche cadastre en L93. Le maillon qui manque est la DESIGNATION --"
            + " une entite dont on puisse dire qu'elle EST la limite --, pas une couche de"
            + " plus.";

        /// <summary>Les trois points que le plan sait contrôler.</summary>
        public const string TroisPointsControlables =
            "TROIS POINTS RESTENT CONTROLABLES. (1) LA PRESENCE : le regard est une"
            + " prescription reglementaire et son absence est l'un des treize libelles du"
            + " vocabulaire controle. (2) LE COMPTE : le bordereau porte le poste a"
            + " l'unite, quantite « 0 ou 1 » -- mais l'attendu par SITE depend du reseau"
            + " public, 1 en unitaire et 2 en separatif (regles_conception.md S7), et"
            + " c'est COTATION BPE qui le confronte. (3) CE QUI SE TROUVE EN"
            + " AVAL : le RLP marque la limite de responsabilite, en amont le prive et en"
            + " aval le domaine public, et le reglement INTERDIT L'EQUIPEMENT PRIVE EN"
            + " PARTIE PUBLIQUE (questions_canoniques.md Q011 -> art. 4.1).";

        /// <summary>
        /// La limite de ce que le passage peut dire de l'aval : il localise, le règlement
        /// qualifie.
        /// </summary>
        public const string LocaliserNestPasQualifier =
            "CE PASSAGE LOCALISE, LE REGLEMENT QUALIFIE. Le plan sait ce qu'il y a en aval"
            + " du RLP ; il ne sait pas si c'est legitime. Un branchement particulier et"
            + " l'egout lui-meme le sont -- c'est precisement a quoi le RLP se raccorde. Un"
            + " regard, un siphon ou un te en aval le sont beaucoup moins, et c'est l'article"
            + " du territoire qui le dit : l'index constat_article_index.md le donne"
            + " territoire par territoire. Rien n'est donc declare non conforme ici : ce qui"
            + " est en aval est NOMME, pour etre soumis au reglement.";

        /// <summary>Ce que le référentiel demande d'autre, et qui n'est pas du dessin.</summary>
        public const string TamponEtModele =
            "CE QUE LE REFERENTIEL DEMANDE D'AUTRE N'EST PAS DU DESSIN : le regard doit etre"
            + " « de visite ET DE CURAGE », ferme par TAMPON HERMETIQUE, « modele AGREE PAR"
            + " LE SERVICE ». Le modele et l'emplacement precis sont fixes par le reglement"
            + " de CHAQUE territoire -- une donnee du dossier, pas du plan. Le referentiel"
            + " renvoie lui-meme au skill arod-formulaire-reglement pour les verifier.";

        /// <summary>Ce que ce passage ne dit pas.</summary>
        public const string HorsControle =
            "Hors de portee. La distance du regard a la limite, faute de limite DESIGNEE"
            + " -- voir la correction dans LimiteNonDessinee."
            + " Le modele de tampon et son agrement. La propriete fonciere elle-meme -- un"
            + " plan d'assainissement n'est pas un document cadastral. Et la question de"
            + " savoir QUI entretient de part et d'autre : la limite la decide, le reglement"
            + " l'ecrit, et COTATION ENTretien le rappelle sans pouvoir trancher.";

        /// <summary>Pourquoi ce passage ne dessine rien.</summary>
        public const string PourquoiAucunDessin =
            "Ce passage ne DESSINE rien, treizieme de suite. Il ne va surtout pas dessiner"
            + " la limite : une limite de propriete est une donnee fonciere, elle se releve"
            + " ou se lit au cadastre, elle ne se deduit pas d'un reseau. La seule"
            + " non-conformite qu'il pourrait poser -- l'absence du regard -- est un LIBELLE"
            + " du vocabulaire, donc le travail de DEFAUT.";

        /// <summary>
        /// Le relevé de ce qui se trouve en aval du RLP. Null quand il n'y a rien.
        /// </summary>
        public static string Aval(BilanLimite b)
        {
            if (b == null || b.EnAval == null || b.EnAval.Count == 0) return null;

            string t = "EN AVAL DU RLP : "
                     + Compte(b.EnAval.Count, "ouvrage", "ouvrages") + " (";
            int montre = b.EnAval.Count > MaxVus ? MaxVus : b.EnAval.Count;
            List<string> cites = new List<string>();
            for (int i = 0; i < montre; i++) cites.Add(b.EnAval[i]);
            t += string.Join(", ", cites.ToArray());
            if (b.EnAval.Count > montre)
            {
                t += " et " + (b.EnAval.Count - montre).ToString(CultureInfo.InvariantCulture)
                   + " autre" + (b.EnAval.Count - montre > 1 ? "s" : "");
            }
            return t + "). A soumettre au reglement du territoire : l'equipement prive en"
                 + " partie publique est interdit, mais un branchement et l'egout ne sont"
                 + " pas un equipement prive.";
        }

        /// <summary>Le bilan en clair.</summary>
        public static string Bilan(BilanLimite b)
        {
            if (b == null) return null;
            if (b.Ouvrages == 0)
                return "Rien a controler : aucun ouvrage sur ce plan.";

            VerdictLimite v = Juger(b.Rlp == null ? 0 : b.Rlp.Count);
            string t = NomVerdict(v);

            if (v != VerdictLimite.Absent && b.Rlp != null && b.Rlp.Count > 0)
            {
                t += " (" + string.Join(", ", b.Rlp.ToArray()) + ")";
            }
            if (b.AbsencesRelevees > 0)
            {
                t += " " + Separateur + " "
                   + Compte(b.AbsencesRelevees, "absence relevee a l'ITV",
                            "absences relevees a l'ITV");
            }
            return t + ".";
        }

        /// <summary>
        /// Le rapprochement entre ce que le plan porte et ce que l'ITV a relevé. Null
        /// quand il n'y a rien à rapprocher.
        /// </summary>
        public static string Rapprochement(BilanLimite b)
        {
            if (b == null) return null;
            int rlp = b.Rlp == null ? 0 : b.Rlp.Count;

            if (rlp == 0 && b.AbsencesRelevees > 0)
            {
                return "ACCORD : le plan ne porte aucun RLP et l'ITV en a releve"
                     + " l'absence. Le constat est coherent, et c'est le poste « creation de"
                     + " regard de limite de propriete » du bordereau qui suit.";
            }
            if (rlp > 0 && b.AbsencesRelevees > 0)
            {
                return "CONTRADICTION A LEVER : le plan porte un RLP et l'ITV a pourtant"
                     + " releve son ABSENCE. L'un des deux a tort -- un repere mal nomme, un"
                     + " regard pose mais non conforme, ou une observation mal placee. Ce"
                     + " passage ne tranche pas : il signale.";
            }
            if (rlp == 0)
            {
                return "Le plan ne porte aucun RLP et l'ITV n'en a pas releve l'absence :"
                     + " soit il n'y en a pas et personne ne l'a dit, soit il n'est pas"
                     + " dessine. A lever au releve.";
            }
            return null;
        }

        /// <summary>Le séparateur des cotes du plan : le point médian du gabarit.</summary>
        private const string Separateur = "·";

        /// <summary>Combien d'ouvrages sont nommés avant de compter le reste.</summary>
        private const int MaxVus = 6;

        private static string Compte(int n, string singulier, string pluriel)
        {
            return n.ToString(CultureInfo.InvariantCulture) + " " + (n > 1 ? pluriel : singulier);
        }
    }
}
