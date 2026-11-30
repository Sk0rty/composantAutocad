using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using AutoCADExtensions.Modules.Canalisations;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// L'objet sur lequel le territoire écrit un diamètre minimal. Les neuf
    /// règlements qui posent `branchement_diametre_insuffisant` ne parlent **pas du
    /// même tuyau** : trois mots distincts désignent trois périmètres distincts, et
    /// deux territoires en emploient plusieurs dans la même question.
    /// </summary>
    public enum ObjetDuDiametre
    {
        /// <summary>Hors des objets relevés.</summary>
        Indetermine,
        /// <summary>« dans le branchement », eaux usées.</summary>
        BranchementEu,
        /// <summary>« dans le branchement », eaux pluviales.</summary>
        BranchementEp,
        /// <summary>« dans le branchement », réseau unitaire — T7 et T10 seuls.</summary>
        BranchementUnitaire,
        /// <summary>« conduites enterrées » — T2, T4, T7.</summary>
        ConduiteEnterree,
        /// <summary>
        /// « canalisations », sans autre précision : T5 seul, sous un article pourtant
        /// intitulé « CARACTERISTIQUES TECHNIQUES DES BRANCHEMENTS ».
        /// </summary>
        CanalisationIndistincte,
        /// <summary>« canalisations d'eaux usées en domaine privé » — CPS seul.</summary>
        CanalisationPriveeEu
    }

    /// <summary>Ce que le relevé dit d'un diamètre mesuré.</summary>
    public enum VerdictDiametreTerritoire
    {
        /// <summary>Diamètre illisible, nul ou négatif : rien n'est jugé.</summary>
        NonControlable,
        /// <summary>Le territoire n'écrit aucun seuil pour cet objet.</summary>
        SeuilNonEcrit,
        /// <summary>Au moins le minimum.</summary>
        Conforme,
        /// <summary>Sous le minimum du territoire.</summary>
        SousLeMini
    }

    /// <summary>Un seuil relevé : un territoire, un objet, un nombre, sa source.</summary>
    public sealed class SeuilDiametre
    {
        /// <summary>Le code du territoire.</summary>
        public string Territoire;
        /// <summary>L'objet visé.</summary>
        public ObjetDuDiametre Objet;
        /// <summary>Le minimum, en millimètres.</summary>
        public double MiniMm;
        /// <summary>L'article, verbatim.</summary>
        public string Article;
        /// <summary>Le titre de l'article, verbatim (sans accents).</summary>
        public string Titre;
        /// <summary>La question du classeur, verbatim (sans accents).</summary>
        public string Libelle;
        /// <summary>Ce que ce relevé ne garantit pas. Null quand il n'y a rien à dire.</summary>
        public string Reserve;
    }

    /// <summary>
    /// **Le diamètre minimal, territoire par territoire** — et la correction d'un
    /// défaut que cette page avait elle-même signalé.
    ///
    /// ## Ce qui n'allait pas
    ///
    /// <see cref="RegardBranchementRules.DiametreMiniEuMm"/> vaut 160 et
    /// <see cref="RegardBranchementRules.DiametreMiniEpMm"/> vaut 200. Ces deux nombres
    /// sont **justes**, et leur source est citée : Q009 et Q010, `Art. 4.1`, le
    /// règlement de **T1**. Mais `COTATION BPE` les appliquait à n'importe quel plan,
    /// quel que soit son territoire — et sur un plan T11, dont l'`ARTICLE 20` exige
    /// **300 mm** en eaux pluviales, un Ø 200 passait pour conforme alors que son
    /// règlement le refuse. Le défaut n'était pas dans le nombre, il était dans sa
    /// **portée**.
    ///
    /// Ce fichier porte le relevé entier, et ne transpose rien.
    ///
    /// ## Ce que le relevé donne
    ///
    /// **Neuf** territoires posent le constat. **Huit** écrivent au moins un diamètre :
    /// T12 pose la question et n'écrit **que** la pente, ce qui en fait le seul
    /// territoire dont ce constat ne se mesure pas au diamètre.
    ///
    /// Les valeurs distinctes sont **cinq** — 125, 150, 160, 200, 300 mm —, et elles ne
    /// se répartissent pas par nature mais par **objet** :
    ///
    /// | Objet | Seuils relevés |
    /// |---|---|
    /// | branchement EU | 150 (T2, T11, CPS n'est pas du lot) ou 160 (T1, T7, T10) |
    /// | branchement EP | 150 (T2), 200 (T1, T7, T10), **300 (T11)** |
    /// | branchement unitaire | 200 (T7, T10) |
    /// | conduites enterrées | **125 (T7)** ou 150 (T2, T4) |
    /// | canalisations, sans précision | 150 (T5) |
    /// | canalisations EU en domaine privé | 150 (CPS) |
    ///
    /// Deux observations que le tableau rend visibles :
    ///
    /// - **T7 écrit les deux extrêmes** : 160 mm dans le branchement et **125 mm** en
    ///   conduite enterrée, le seuil le plus bas du corpus. Un même plan y est jugé par
    ///   deux nombres selon l'endroit du tuyau, et c'est le `Situation` de la
    ///   canalisation, pas sa nature, qui dit lequel s'applique ;
    /// - **T11 est seul à 300 mm** en eaux pluviales, soit une fois et demie le seuil le
    ///   plus répandu. C'est l'écart qui rendait le défaut visible.
    ///
    /// ## La pente, qui voyage avec le diamètre
    ///
    /// **Six** territoires écrivent, dans la **même question**, un plancher de pente de
    /// **3 %** : T2, T4, T5, T7, T11, T12. Ce n'est pas la cible de conception AROD de
    /// <see cref="PenteRules"/> (2 à 3 %, bonne pratique) ni le plancher hydraulique du
    /// CEREMA (0,3 %) : c'est une **exigence réglementaire**, et elle est au-dessus des
    /// deux. Voir <see cref="LesTroisAutoritesDeLaPente"/>.
    ///
    /// ## Ce que ce fichier ne juge pas
    ///
    /// La colonne de chute a son propre minimum — **100 mm**, chez T4, CPS et VGP — mais
    /// il appartient à `colonnes_chute_eu` et à `descentes_gouttieres`, pas à ce
    /// constat-ci. Il n'est pas repris ici : deux constats distincts ne se mélangent pas
    /// parce que leurs nombres se ressemblent.
    ///
    /// **Ce passage ne dessine rien.** Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class DiametreTerritoireRules
    {
        /// <summary>Les territoires qui posent le constat : **neuf**.</summary>
        public const int NbQuiPosent = 9;

        /// <summary>Les territoires de l'index, toutes questions confondues.</summary>
        public const int NbTerritoiresAuTotal = 13;

        /// <summary>
        /// Le plancher de pente que six règlements écrivent dans la même question :
        /// **3 %**.
        /// </summary>
        public const double PenteMiniPourcent = 3.0;

        /// <summary>Marge de lecture, en millimètres : un Ø se lit au millimètre.</summary>
        public const double EpsMm = 1e-6;

        /// <summary>
        /// Le minimum de colonne de chute — **100 mm** — qui appartient à un AUTRE
        /// constat. Déclaré pour que le banc puisse vérifier qu'il n'entre dans aucun
        /// jugement d'ici.
        /// </summary>
        public const double ColonneDeChuteMmAilleurs = 100.0;

        /// <summary>Le relevé complet, verbatim.</summary>
        public static readonly ReadOnlyCollection<SeuilDiametre> Seuils =
            new ReadOnlyCollection<SeuilDiametre>(new List<SeuilDiametre>
            {
                S("T1", ObjetDuDiametre.BranchementEu, 160.0, "ARTICLE 4.1",
                  "DIAMETRE RACCORDEMENT EU INSUFFISANT",
                  "Diametre EU inf a 160mm dans le branchement ?", null),
                S("T1", ObjetDuDiametre.BranchementEp, 200.0, "ARTICLE 4.1",
                  "DIAMETRE RACCORDEMENT EU INSUFFISANT",
                  "Diametre EP inf a 200mm dans le branchement ?",
                  "Le titre de l'article ne parle que des EU ; la question, elle,"
                  + " vise les EP."),

                S("T2", ObjetDuDiametre.BranchementEu, 150.0, "ARTICLE 21 / ARTICLE 45",
                  "DIAMETRE RACCORDEMENT EU INSUFFISANT",
                  "Diametre EU inf a 150mm dans le branchement ?", null),
                S("T2", ObjetDuDiametre.BranchementEp, 150.0, "ARTICLE 21 / ARTICLE 45",
                  "DIAMETRE RACCORDEMENT EU INSUFFISANT",
                  "Diametre EP inf a 150mm dans le branchement ?", null),
                S("T2", ObjetDuDiametre.ConduiteEnterree, 150.0,
                  "ARTICLE 21 / ARTICLE 45",
                  "DIAMETRE RACCORDEMENT EU INSUFFISANT",
                  "Pente des conduites enterrees insuffisante (<3%) ou diametre"
                  + " insuffisant (<150mm) ?",
                  "La pente et le diametre sont dans la MEME question : un plan peut"
                  + " etre en defaut par l'un sans l'autre, et le classeur ne le"
                  + " distingue pas."),

                S("T4", ObjetDuDiametre.ConduiteEnterree, 150.0, "ARTICLE 50",
                  "CONDUITES ENTERREES",
                  "Diametre de conduites enterrees inf a 150mm ?", null),

                S("T5", ObjetDuDiametre.CanalisationIndistincte, 150.0, "ART 2.5",
                  "CARACTERISTIQUES TECHNIQUES DES BRANCHEMENTS",
                  "Diametre de canalisations inf a 150mm ?",
                  "La question dit « canalisations » sans autre mot, sous un article"
                  + " intitule « branchements » : le perimetre n'est pas ecrit."),

                S("T7", ObjetDuDiametre.BranchementEu, 160.0, "ARTICLE 50",
                  "DISPOSITIONS GENERALES SUR LES INSTALLATIONS SANITAIRES PRIVEES",
                  "Diametre EU inf a 160mm dans le branchement ?", null),
                S("T7", ObjetDuDiametre.BranchementEp, 200.0, "ARTICLE 50",
                  "DISPOSITIONS GENERALES SUR LES INSTALLATIONS SANITAIRES PRIVEES",
                  "Diametre EP ou unitaire inf a 200mm dans le branchement ?",
                  "Une seule question pour DEUX natures : le pluvial et l'unitaire y"
                  + " sont au meme seuil."),
                S("T7", ObjetDuDiametre.BranchementUnitaire, 200.0, "ARTICLE 50",
                  "DISPOSITIONS GENERALES SUR LES INSTALLATIONS SANITAIRES PRIVEES",
                  "Diametre EP ou unitaire inf a 200mm dans le branchement ?",
                  "Une seule question pour DEUX natures : le pluvial et l'unitaire y"
                  + " sont au meme seuil."),
                S("T7", ObjetDuDiametre.ConduiteEnterree, 125.0, "ARTICLE 50",
                  "DISPOSITIONS GENERALES SUR LES INSTALLATIONS SANITAIRES PRIVEES",
                  "Diametre de conduites enterrees inferieur a 125mm ?",
                  "125 mm est le seuil le PLUS BAS du corpus, et le meme territoire"
                  + " exige 160 mm dans le branchement : l'endroit du tuyau decide."),

                S("T10", ObjetDuDiametre.BranchementUnitaire, 200.0, "ARTICLE 9",
                  "DEFINITION DU BRANCHEMENT",
                  "Diametre unitaire inf a 200mm dans le branchement ?", null),
                S("T10", ObjetDuDiametre.BranchementEu, 160.0, "ARTICLE 9",
                  "DEFINITION DU BRANCHEMENT",
                  "Diametre EU inf a 160mm dans le branchement ?", null),
                S("T10", ObjetDuDiametre.BranchementEp, 200.0, "ARTICLE 9",
                  "DEFINITION DU BRANCHEMENT",
                  "Diametre EP 200mm dans le branchement ?",
                  "La question n'ecrit AUCUN comparateur -- ni « inf a », ni « < » --"
                  + " la ou les deux autres questions du meme article l'ecrivent. Le"
                  + " sens « moins de 200 mm » est le seul qui s'accorde avec elles,"
                  + " mais il est DEDUIT, et le classeur est a corriger a la source."),

                S("T11", ObjetDuDiametre.BranchementEu, 150.0, "ARTICLE 20",
                  "CARACTERISTIQUES TECHNIQUES DU BRANCHEMENT",
                  "Diametre EU inf a 150mm dans le branchement ?", null),
                S("T11", ObjetDuDiametre.BranchementEp, 300.0, "ARTICLE 20",
                  "CARACTERISTIQUES TECHNIQUES DU BRANCHEMENT",
                  "Diametre EP inf a 300mm dans le branchement ?",
                  "300 mm est le seuil le PLUS HAUT du corpus, une fois et demie le"
                  + " plus repandu. C'est l'ecart qui a rendu le defaut visible."),

                S("CPS", ObjetDuDiametre.CanalisationPriveeEu, 150.0, "CHAPITRE III",
                  "DISPOSITIONS CONSTRUCTIVES DES RESEAUX",
                  "Canalisations d'eaux usees en domaine prive non conformes"
                  + " (diametre < 150 mm) ?",
                  "CPS vise le domaine PRIVE, quand les autres visent le branchement :"
                  + " ce n'est pas le meme tuyau.")
            });

        /// <summary>
        /// Les territoires qui écrivent le plancher de pente de 3 % dans la question du
        /// diamètre : **six**.
        /// </summary>
        public static readonly ReadOnlyCollection<string> QuiEcriventLaPente =
            new ReadOnlyCollection<string>(new List<string>
            { "T2", "T4", "T5", "T7", "T11", "T12" });

        /// <summary>
        /// Les neuf territoires qui posent le constat, dans l'ordre de l'index. T12 y
        /// figure bien qu'il n'écrive aucun diamètre.
        /// </summary>
        public static readonly ReadOnlyCollection<string> QuiPosent =
            new ReadOnlyCollection<string>(new List<string>
            { "T1", "T2", "T4", "T5", "T7", "T10", "T11", "T12", "CPS" });

        private static SeuilDiametre S(string terr, ObjetDuDiametre o, double mini,
                                       string art, string titre, string lib,
                                       string reserve)
        {
            return new SeuilDiametre
            {
                Territoire = terr, Objet = o, MiniMm = mini, Article = art,
                Titre = titre, Libelle = lib, Reserve = reserve
            };
        }

        // ─────────────────────────────────────────────────────────────────────────────

        /// <summary>Ce territoire pose-t-il le constat ? La casse est ignorée.</summary>
        public static bool Pose(string territoire)
        {
            string k = (territoire ?? string.Empty).Trim();
            foreach (string t in QuiPosent)
            {
                if (string.Equals(t, k, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        /// <summary>Les seuils d'un territoire, dans l'ordre du relevé.</summary>
        public static SeuilDiametre[] SeuilsDe(string territoire)
        {
            string k = (territoire ?? string.Empty).Trim();
            List<SeuilDiametre> l = new List<SeuilDiametre>();
            foreach (SeuilDiametre s in Seuils)
            {
                if (string.Equals(s.Territoire, k, StringComparison.OrdinalIgnoreCase))
                    l.Add(s);
            }
            return l.ToArray();
        }

        /// <summary>Le seuil d'un territoire pour un objet, ou null.</summary>
        public static SeuilDiametre Seuil(string territoire, ObjetDuDiametre objet)
        {
            foreach (SeuilDiametre s in SeuilsDe(territoire))
            {
                if (s.Objet == objet) return s;
            }
            return null;
        }

        /// <summary>
        /// Le minimum d'un territoire pour un objet, ou **NaN** quand il n'en écrit pas.
        /// NaN n'est pas zéro : un seuil non écrit n'est pas un seuil de zéro.
        /// </summary>
        public static double MiniMm(string territoire, ObjetDuDiametre objet)
        {
            SeuilDiametre s = Seuil(territoire, objet);
            return s == null ? double.NaN : s.MiniMm;
        }

        /// <summary>
        /// L'objet que le plan établit pour une canalisation : sa <c>Situation</c> dit
        /// si elle est enterrée, sa nature dit laquelle des trois questions de
        /// branchement la vise. Un tracé **supposé** compte comme enterré — c'est ce
        /// que le calque `A570-CANA ENT SUPPOSE` déclare.
        /// </summary>
        public static ObjetDuDiametre ObjetDuPlan(PipeType nature, Situation situation,
                                                  bool dansLeBranchement)
        {
            if (!dansLeBranchement)
            {
                if (situation == Situation.Enterree
                    || situation == Situation.SupposeeEnterree)
                    return ObjetDuDiametre.ConduiteEnterree;
                return ObjetDuDiametre.Indetermine;
            }

            switch (nature)
            {
                case PipeType.EauxUsees: return ObjetDuDiametre.BranchementEu;
                case PipeType.EauxPluviales: return ObjetDuDiametre.BranchementEp;
                case PipeType.Reseau: return ObjetDuDiametre.BranchementUnitaire;
                default: return ObjetDuDiametre.Indetermine;
            }
        }

        /// <summary>
        /// Le jugement. Un diamètre illisible, nul, négatif ou infini n'est **jamais**
        /// un défaut : il est non contrôlable. Un territoire sans seuil pour cet objet
        /// rend <see cref="VerdictDiametreTerritoire.SeuilNonEcrit"/>, et surtout pas
        /// le seuil d'un autre territoire.
        /// </summary>
        public static VerdictDiametreTerritoire Juger(string territoire,
                                                      ObjetDuDiametre objet,
                                                      double diametreMm)
        {
            if (double.IsNaN(diametreMm) || double.IsInfinity(diametreMm)
                || diametreMm <= 0)
                return VerdictDiametreTerritoire.NonControlable;

            double mini = MiniMm(territoire, objet);
            if (double.IsNaN(mini)) return VerdictDiametreTerritoire.SeuilNonEcrit;

            return diametreMm + EpsMm < mini
                ? VerdictDiametreTerritoire.SousLeMini
                : VerdictDiametreTerritoire.Conforme;
        }

        /// <summary>Le nom lisible d'un objet.</summary>
        public static string NomObjet(ObjetDuDiametre o)
        {
            switch (o)
            {
                case ObjetDuDiametre.BranchementEu: return "branchement EU";
                case ObjetDuDiametre.BranchementEp: return "branchement EP";
                case ObjetDuDiametre.BranchementUnitaire: return "branchement unitaire";
                case ObjetDuDiametre.ConduiteEnterree: return "conduite enterree";
                case ObjetDuDiametre.CanalisationIndistincte:
                    return "canalisation, sans precision";
                case ObjetDuDiametre.CanalisationPriveeEu:
                    return "canalisation EU en domaine prive";
                default: return "objet indetermine";
            }
        }

        /// <summary>
        /// Le libellé d'un écart : `R3 branchement EP Ø200 &lt; 300 mm (T11, ARTICLE 20)`.
        /// Null quand il n'y a pas d'écart.
        /// </summary>
        public static string LibelleEcart(string repere, string territoire,
                                          ObjetDuDiametre objet, double diametreMm)
        {
            if (Juger(territoire, objet, diametreMm)
                != VerdictDiametreTerritoire.SousLeMini) return null;
            SeuilDiametre s = Seuil(territoire, objet);
            return (string.IsNullOrEmpty(repere) ? "?" : repere) + " " + NomObjet(objet)
                 + " Ø" + diametreMm.ToString("0.##", CultureInfo.InvariantCulture)
                 + " < " + s.MiniMm.ToString("0.##", CultureInfo.InvariantCulture)
                 + " mm (" + s.Territoire + ", " + s.Article + ")";
        }

        /// <summary>Les valeurs distinctes relevées, triées : **cinq**.</summary>
        public static double[] ValeursDistinctes()
        {
            List<double> l = new List<double>();
            foreach (SeuilDiametre s in Seuils)
            {
                if (!l.Contains(s.MiniMm)) l.Add(s.MiniMm);
            }
            l.Sort();
            return l.ToArray();
        }

        /// <summary>Les territoires qui écrivent au moins un diamètre : **huit**.</summary>
        public static string[] QuiEcriventUnDiametre()
        {
            List<string> l = new List<string>();
            foreach (SeuilDiametre s in Seuils)
            {
                if (!l.Contains(s.Territoire)) l.Add(s.Territoire);
            }
            return l.ToArray();
        }

        /// <summary>Les seuils relevés pour un objet, tous territoires confondus.</summary>
        public static double[] ValeursPourLObjet(ObjetDuDiametre o)
        {
            List<double> l = new List<double>();
            foreach (SeuilDiametre s in Seuils)
            {
                if (s.Objet == o && !l.Contains(s.MiniMm)) l.Add(s.MiniMm);
            }
            l.Sort();
            return l.ToArray();
        }

        /// <summary>Ce territoire écrit-il le plancher de pente de 3 % ?</summary>
        public static bool EcritLaPente(string territoire)
        {
            string k = (territoire ?? string.Empty).Trim();
            foreach (string t in QuiEcriventLaPente)
            {
                if (string.Equals(t, k, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }

        /// <summary>La pente mesurée est-elle sous le plancher réglementaire ?</summary>
        public static bool SousLaPenteMini(string territoire, double pentePourcent)
        {
            if (!EcritLaPente(territoire)) return false;
            if (double.IsNaN(pentePourcent) || double.IsInfinity(pentePourcent))
                return false;
            return Math.Abs(pentePourcent) + 1e-9 < PenteMiniPourcent;
        }

        // ─── Ce que le relevé oblige à dire ──────────────────────────────────────────

        /// <summary>
        /// La correction, écrite pour qu'on ne la perde pas : ce que valait l'ancien
        /// jugement, et pourquoi il était faux hors de T1.
        /// </summary>
        public static string LaPorteeEtaitLeDefaut()
        {
            return "LE DEFAUT N'ETAIT PAS LE NOMBRE, C'ETAIT SA PORTEE. 160 mm en EU et"
                + " 200 mm en EP sont les seuils de T1 (Q009, Q010, Art. 4.1), et"
                + " COTATION BPE les appliquait a tout plan, quel que soit son"
                + " territoire. Sur un plan T11, dont l'ARTICLE 20 exige 300 mm en EP,"
                + " un diametre 200 passait pour conforme alors que son reglement le"
                + " refuse. Les seuils sont desormais lus au territoire, et aucun n'est"
                + " transpose d'un reglement a un autre.";
        }

        /// <summary>Ce que l'objet du seuil change, et pourquoi T7 le montre.</summary>
        public static string LEndroitDuTuyauDecide()
        {
            return "LE SEUIL SUIT L'OBJET, PAS LA NATURE. T7 ecrit 160 mm dans le"
                + " branchement et 125 mm en conduite enterree -- le seuil le plus bas"
                + " du corpus --, donc un meme tuyau d'un meme plan y est juge par deux"
                + " nombres selon l'endroit ou il passe. C'est la Situation de la"
                + " canalisation qui le dit, pas sa nature : enterree ou supposee"
                + " enterree, elle releve du second ; dans le branchement, du premier.";
        }

        /// <summary>
        /// Ce que le plan ne dit pas : où le branchement commence. Sans la limite, la
        /// part « dans le branchement » des questions reste à établir par ailleurs.
        /// </summary>
        public static string LaLimiteDecideEtElleManqueSouvent()
        {
            return "OU LE BRANCHEMENT COMMENCE N'EST PAS UNE DONNEE DU DESSIN. Cinq"
                + " territoires ecrivent « dans le branchement », et ce perimetre se"
                + " lit a la limite de propriete, que COTATION MATerialisation releve"
                + " sur A002-CADASTRE et que COTATION LIMite dit souvent absente. Ce"
                + " mode prend donc pour « branchement » les canalisations qui"
                + " aboutissent a un regard de branchement, comme COTATION BPE, et il"
                + " juge toutes les autres en conduite enterree quand leur Situation le"
                + " declare. Une limite dessinee rendrait ce partage certain.";
        }

        /// <summary>Les trois autorités qui chiffrent une pente, et ce qui les sépare.</summary>
        public static string LesTroisAutoritesDeLaPente()
        {
            return "TROIS AUTORITES CHIFFRENT LA PENTE, ET LA PLUS EXIGEANTE EST LE"
                + " REGLEMENT. Six territoires ecrivent un plancher de 3 % dans la"
                + " question meme du diametre ; la cible de conception AROD est de 2 a"
                + " 3 %, une BONNE PRATIQUE ; le plancher hydraulique du CEREMA est de"
                + " 0,3 %. Une pente de 2 % est donc dans la cible AROD, largement"
                + " au-dessus du plancher hydraulique, et en defaut reglementaire chez"
                + " ces six territoires. Les trois ne disent pas la meme chose et"
                + " aucune ne remplace les autres.";
        }

        /// <summary>Ce que ce mode ne juge pas, et où cela se juge.</summary>
        public static string LaColonneDeChuteEstUnAutreConstat()
        {
            return "LES 100 mm DE LA COLONNE DE CHUTE NE SONT PAS D'ICI. T4, CPS et VGP"
                + " ecrivent un minimum de 100 mm pour la colonne de chute, mais sous"
                + " colonnes_chute_eu et descentes_gouttieres, pas sous ce constat. Il"
                + " n'entre dans aucun jugement de ce mode : deux constats distincts ne"
                + " se melangent pas parce que leurs nombres se ressemblent.";
        }

        /// <summary>Le territoire qui pose la question sans écrire de diamètre.</summary>
        public static string T12NEcritQueLaPente()
        {
            return "T12 POSE LE CONSTAT ET N'ECRIT AUCUN DIAMETRE. Son ARTICLE 49,"
                + " intitule « CONDUITES ENTERREES », ne pose qu'une question : « Pente"
                + " de conduites enterrees insuffisante (< 3%) ? ». C'est le seul des"
                + " neuf dont ce constat ne se mesure pas au diametre, et un plan T12"
                + " n'y est donc jamais en defaut de diametre -- ce qui n'est pas la"
                + " meme chose qu'etre conforme.";
        }
    }
}
