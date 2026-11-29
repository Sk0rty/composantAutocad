using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Le rôle d'un regard dans le réseau, d'après ce qui y arrive et en part.</summary>
    public enum RoleRegard
    {
        /// <summary>Ni arrivée ni départ : isolé, ou non raccordé au relevé.</summary>
        Isole,
        /// <summary>Aucune arrivée, un départ : tête de réseau.</summary>
        Tete,
        /// <summary>Au moins une arrivée, un départ : le cas courant.</summary>
        Intermediaire,
        /// <summary>Des arrivées, aucun départ : terminus.</summary>
        Terminus,
        /// <summary>Plusieurs départs : une division d'écoulement.</summary>
        PlusieursDeparts
    }

    /// <summary>Ce que le plan permet de dire de la largeur de cunette.</summary>
    public enum VerdictCunette
    {
        /// <summary>Aucun départ lisible : pas de borne.</summary>
        SansBorne,
        /// <summary>Un seul départ : la borne est son diamètre.</summary>
        BorneUnique,
        /// <summary>Plusieurs départs : la borne retenue est la plus contraignante.</summary>
        BorneLaPlusContraignante
    }

    /// <summary>Un regard de visite relevé sur le plan.</summary>
    public sealed class RegardDeVisite
    {
        /// <summary>Repère.</summary>
        public string Repere;
        /// <summary>Côté en cm, quand il a pu être lu. NaN sinon.</summary>
        public double CoteCm = double.NaN;
        /// <summary>Diamètres des canalisations qui arrivent (mm).</summary>
        public List<double> DiametresArrivee = new List<double>();
        /// <summary>Diamètres des canalisations qui partent (mm).</summary>
        public List<double> DiametresDepart = new List<double>();
        /// <summary>Reconnu comme regard de limite de propriété.</summary>
        public bool EstRlp;
    }

    /// <summary>Ce qu'un passage de contrôle du regard de visite a trouvé.</summary>
    public sealed class BilanRegardVisite
    {
        /// <summary>Les regards relevés.</summary>
        public List<RegardDeVisite> Regards = new List<RegardDeVisite>();
        /// <summary>Ouvrages examinés, toutes familles confondues.</summary>
        public int Ouvrages;
    }

    /// <summary>
    /// Le REGARD DE VISITE.
    ///
    /// C'est l'ouvrage le **mieux** couvert du référentiel — l'inverse exact de la grille
    /// caniveau — et c'est pourquoi ce passage commence par dire **ce qu'il ne refait
    /// pas** :
    ///
    /// | Déjà contrôlé | Par |
    /// |---|---|
    /// | ses **dimensions** et ce qu'elles disent de l'accès | `COTATION Regards`, `RegardCoteRules` |
    /// | la **distance** de 80 m entre deux consécutifs | `COTATION Espacement`, `EspacementRegardsRules` |
    /// | sa **profondeur** et son **fil d'eau** | `COTATION Profondeurs`, `FILEAU` |
    /// | la **pente** des canalisations qui s'y raccordent | `COTATION Pentes` |
    /// | le cas particulier du **regard de limite de propriété** | `COTATION LIMite`, `COTATION BPE` |
    /// | son **prix** par taille | `RegardBranchementRules.PrixRegardEuro` |
    ///
    /// Reste trois choses, et ce passage les prend.
    ///
    /// ### 1. La cunette — une prescription que rien ne contrôlait
    ///
    /// `regles_conception.md` §6.2 porte, à côté du 80 m et du barème d'accès, une
    /// troisième règle que **aucun mode ne lisait** :
    ///
    /// > « La **largeur de la cunette** ne doit pas excéder celle de la **canalisation
    /// > sortante** » (F70-I p. 35).
    ///
    /// La largeur de la cunette n'est pas sur le plan — c'est un relevé. Mais **la borne,
    /// elle, l'est** : c'est le diamètre de la canalisation qui part, et le plan le porte
    /// dans ses XData. Ce passage rend donc **la borne par regard**, ce qui est la moitié
    /// du contrôle, et dit laquelle. Voir <see cref="LaCunetteEtSaBorne"/>.
    ///
    /// ### 2. Les arrivées et les départs — le rôle de chaque regard
    ///
    /// Le schéma de regard de la maison (`schema_troncon_regard_analysecana.json`) porte
    /// `nombreArrivees` et `nombreDeparts`, et le plan les donne. De quoi nommer le rôle
    /// de chaque regard — tête, intermédiaire, terminus — et signaler les deux cas qui
    /// méritent un regard : **aucun départ** (attendu pour un RLP, suspect ailleurs) et
    /// **plusieurs départs**, qui est une division d'écoulement.
    ///
    /// ### 3. Les défauts du schéma, qui disent où se portent les attentes
    ///
    /// Trois booléens du schéma, et leurs valeurs par défaut :
    ///
    /// | Champ | Défaut | Ce que le défaut dit |
    /// |---|---|---|
    /// | `presenceCunette` | **false** | la cunette est présumée **absente** |
    /// | `estEtanche` | **true** | l'étanchéité est présumée **acquise** |
    /// | `dispositifAntiIntrusion` | **false** | le verrou est présumé **absent** |
    ///
    /// Aucun des trois ne se lit sur un plan. Mais `calibration_rapports_reels.md` montre
    /// un cas réel où l'absence de cunette déclenche des travaux : « **R4 sans cunette** »
    /// → « remplacement + réhab R4 ». Voir <see cref="LesTroisDefautsDuSchema"/>.
    ///
    /// ### Et dix familles de désordres, dont deux sans code
    ///
    /// Le pont `arod-unified` donne les **dix** familles de désordres de regard :
    /// `tampon`, `structure`, `tv`, `etancheite`, `cunette`, `echelons`, `obstruction`,
    /// `branchements`, `dauphin`, `divers`. `logique_metier_plan_arod.md` en donne les
    /// préfixes de code — mais pour **huit** seulement : `tv` et `dauphin` n'en ont pas.
    /// Et tous passent par l'attribut `OBS` du bloc `AROD_REGARD` **du LISP**, donc
    /// inatteignable sur un plan du gabarit, comme `COTATION TE` l'a déjà établi pour
    /// `OB05`. Voir <see cref="DixFamillesHuitCodes"/>.
    ///
    /// **Ce passage ne dessine rien**, vingtième de suite.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class RegardVisiteRules
    {
        /// <summary>
        /// Les dix familles de désordres de regard, dans l'ordre du pont `arod-unified`.
        /// </summary>
        public static readonly ReadOnlyCollection<string> FamillesDesordres =
            new ReadOnlyCollection<string>(new List<string>
            {
                "tampon", "structure", "tv", "etancheite", "cunette",
                "echelons", "obstruction", "branchements", "dauphin", "divers"
            });

        /// <summary>
        /// Les préfixes de code que `logique_metier_plan_arod.md` donne, famille par
        /// famille. **Deux familles n'en ont pas** : `tv` et `dauphin`.
        /// </summary>
        public static string CodeDeFamille(string famille)
        {
            switch ((famille ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "tampon": return "TC";
                case "structure": return "ST";
                case "etancheite": return "ET";
                case "cunette": return "CU";
                case "echelons": return "EC";
                case "obstruction": return "OB";
                case "branchements": return "BR";
                case "divers": return "DV";
                default: return null;   // tv et dauphin : aucun code aux sources
            }
        }

        /// <summary>
        /// La largeur maximale admissible de la cunette, en mm : celle de la canalisation
        /// **sortante** (`regles_conception.md` §6.2, F70-I p. 35).
        ///
        /// Avec **plusieurs** départs, la borne retenue est **la plus petite** — la plus
        /// contraignante. Rien à faire d'autre : la règle parle de « la canalisation
        /// sortante » au singulier, et choisir la plus grande reviendrait à autoriser une
        /// cunette plus large que l'un des départs.
        ///
        /// NaN quand aucun départ n'est lisible : pas de borne, et aucune n'est inventée.
        /// </summary>
        public static double CunetteMaxiMm(IEnumerable<double> diametresDepart)
        {
            if (diametresDepart == null) return double.NaN;
            double mini = double.NaN;
            foreach (double d in diametresDepart)
            {
                if (double.IsNaN(d) || double.IsInfinity(d) || d <= 0) continue;
                if (double.IsNaN(mini) || d < mini) mini = d;
            }
            return mini;
        }

        /// <summary>Ce que le plan permet de dire de la cunette, à ce regard.</summary>
        public static VerdictCunette JugerCunette(IList<double> diametresDepart)
        {
            if (double.IsNaN(CunetteMaxiMm(diametresDepart)))
                return VerdictCunette.SansBorne;
            int lisibles = 0;
            foreach (double d in diametresDepart)
            {
                if (!double.IsNaN(d) && !double.IsInfinity(d) && d > 0) lisibles++;
            }
            return lisibles > 1
                ? VerdictCunette.BorneLaPlusContraignante : VerdictCunette.BorneUnique;
        }

        /// <summary>Le nom d'un verdict de cunette.</summary>
        public static string NomVerdictCunette(VerdictCunette v)
        {
            switch (v)
            {
                case VerdictCunette.BorneUnique:
                    return "borne lue sur la canalisation sortante";
                case VerdictCunette.BorneLaPlusContraignante:
                    return "plusieurs departs : borne la plus contraignante retenue";
                case VerdictCunette.SansBorne:
                    return "aucun depart lisible : aucune borne de cunette";
                default: return null;
            }
        }

        /// <summary>
        /// Le rôle d'un regard, d'après le nombre d'arrivées et de départs.
        ///
        /// **Plusieurs départs l'emporte** sur les autres lectures : c'est le cas qui
        /// mérite d'être vu, une division d'écoulement n'étant pas ordinaire en
        /// assainissement gravitaire.
        /// </summary>
        public static RoleRegard Role(int arrivees, int departs)
        {
            if (arrivees < 0) arrivees = 0;
            if (departs < 0) departs = 0;
            if (departs > 1) return RoleRegard.PlusieursDeparts;
            if (arrivees == 0 && departs == 0) return RoleRegard.Isole;
            if (arrivees == 0) return RoleRegard.Tete;
            if (departs == 0) return RoleRegard.Terminus;
            return RoleRegard.Intermediaire;
        }

        /// <summary>Le nom d'un rôle.</summary>
        public static string NomRole(RoleRegard r)
        {
            switch (r)
            {
                case RoleRegard.Isole:
                    return "isole : ni arrivee ni depart";
                case RoleRegard.Tete: return "tete de reseau";
                case RoleRegard.Intermediaire: return "intermediaire";
                case RoleRegard.Terminus: return "TERMINUS : aucun depart";
                case RoleRegard.PlusieursDeparts:
                    return "PLUSIEURS DEPARTS : division d'ecoulement";
                default: return null;
            }
        }

        /// <summary>
        /// Ce qu'un rôle appelle. Null quand il se suffit — un regard intermédiaire ou une
        /// tête de réseau n'ont rien à dire de plus.
        /// </summary>
        public static string Explication(RoleRegard r, bool estRlp)
        {
            switch (r)
            {
                case RoleRegard.Terminus:
                    return estRlp
                        ? "C'est le cas ATTENDU pour un regard de limite de propriete :"
                        + " COTATION LIMite l'a etabli, le RLP est le terminus du reseau"
                        + " prive."
                        : "Un regard sans depart n'est le terminus attendu que pour un"
                        + " REGARD DE LIMITE DE PROPRIETE, et celui-ci n'en est pas un."
                        + " A lever : une canalisation non tracee, un raccordement non"
                        + " releve, ou un ouvrage en attente.";
                case RoleRegard.PlusieursDeparts:
                    return "Une division d'ecoulement n'est pas ordinaire en"
                         + " assainissement gravitaire. A lever : deux departs reellement"
                         + " poses, un sens d'ecoulement inverse sur l'un des deux, ou"
                         + " deux reseaux distincts qui se croisent au meme repere.";
                case RoleRegard.Isole:
                    return "Aucune canalisation ne s'y raccorde au releve. Ce peut etre un"
                         + " ouvrage pose et pas encore relie, ou un trace manquant.";
                default: return null;
            }
        }

        /// <summary>
        /// Le libellé d'un regard : `R3 : intermediaire, 2 arrivee(s) / 1 depart,
        /// cunette <= 160 mm.` Null si le regard est vide.
        /// </summary>
        public static string Libelle(RegardDeVisite r)
        {
            if (r == null) return null;
            string s = string.IsNullOrWhiteSpace(r.Repere) ? "?" : r.Repere.Trim();
            if (r.EstRlp) s += " (RLP)";
            if (!double.IsNaN(r.CoteCm))
                s += " " + r.CoteCm.ToString("0.##", CultureInfo.InvariantCulture)
                   + " cm";
            s += " : " + NomRole(Role(r.DiametresArrivee.Count,
                                      r.DiametresDepart.Count));
            s += ", " + r.DiametresArrivee.Count.ToString(CultureInfo.InvariantCulture)
               + " arrivee(s) / "
               + r.DiametresDepart.Count.ToString(CultureInfo.InvariantCulture)
               + " depart(s)";
            double maxi = CunetteMaxiMm(r.DiametresDepart);
            if (!double.IsNaN(maxi))
                s += ", cunette <= "
                   + maxi.ToString("0.##", CultureInfo.InvariantCulture) + " mm";
            return s + ".";
        }

        /// <summary>Le bilan en une ligne.</summary>
        public static string Bilan(BilanRegardVisite bilan)
        {
            if (bilan == null) return null;
            Dictionary<RoleRegard, int> comptes = Comptes(bilan);
            int sansBorne = 0;
            foreach (RegardDeVisite r in bilan.Regards)
            {
                if (r == null) continue;
                if (double.IsNaN(CunetteMaxiMm(r.DiametresDepart))) sansBorne++;
            }
            string s = bilan.Regards.Count.ToString(CultureInfo.InvariantCulture)
                     + " regard(s) de visite sur "
                     + bilan.Ouvrages.ToString(CultureInfo.InvariantCulture)
                     + " ouvrage(s)";
            int terminus = comptes[RoleRegard.Terminus];
            int divisions = comptes[RoleRegard.PlusieursDeparts];
            int isoles = comptes[RoleRegard.Isole];
            if (terminus > 0)
                s += ", " + terminus.ToString(CultureInfo.InvariantCulture)
                   + " terminus";
            if (divisions > 0)
                s += ", " + divisions.ToString(CultureInfo.InvariantCulture)
                   + " a plusieurs departs";
            if (isoles > 0)
                s += ", " + isoles.ToString(CultureInfo.InvariantCulture) + " isole(s)";
            if (sansBorne > 0)
                s += ", " + sansBorne.ToString(CultureInfo.InvariantCulture)
                   + " sans borne de cunette";
            return s + ".";
        }

        /// <summary>Combien de regards portent chaque rôle.</summary>
        public static Dictionary<RoleRegard, int> Comptes(BilanRegardVisite bilan)
        {
            Dictionary<RoleRegard, int> d = new Dictionary<RoleRegard, int>();
            foreach (RoleRegard r in Enum.GetValues(typeof(RoleRegard))) d[r] = 0;
            if (bilan == null) return d;
            foreach (RegardDeVisite r in bilan.Regards)
            {
                if (r == null) continue;
                RoleRegard role = Role(r.DiametresArrivee.Count,
                                       r.DiametresDepart.Count);
                d[role] = d[role] + 1;
            }
            return d;
        }

        // ── Les textes ───────────────────────────────────────────────────────────

        /// <summary>
        /// Ce que ce passage ne refait pas, et qui le fait.
        /// </summary>
        public const string CeQuiEstDejaControle =
            "C'EST L'OUVRAGE LE MIEUX COUVERT DU REFERENTIEL, ET CE PASSAGE COMMENCE PAR"
            + " DIRE CE QU'IL NE REFAIT PAS. Ses DIMENSIONS et ce qu'elles disent de"
            + " l'acces : COTATION Regards et RegardCoteRules. La DISTANCE de 80 m entre"
            + " deux consecutifs : COTATION Espacement. Sa PROFONDEUR et son FIL D'EAU :"
            + " COTATION Profondeurs et FILEAU. La PENTE des canalisations qui s'y"
            + " raccordent : COTATION Pentes. Le cas du REGARD DE LIMITE DE PROPRIETE :"
            + " COTATION LIMite et COTATION BPE. Son PRIX par taille :"
            + " RegardBranchementRules. Reste trois choses, et ce passage les prend : la"
            + " CUNETTE, le ROLE de chaque regard dans le reseau, et les trois defauts du"
            + " schema de la maison.";

        /// <summary>
        /// La cunette, sa règle, et ce que le plan en dit.
        /// </summary>
        public const string LaCunetteEtSaBorne =
            "LA CUNETTE : UNE PRESCRIPTION QUE RIEN NE CONTROLAIT. regles_conception.md"
            + " S6.2 porte TROIS regles de regard de visite -- le 80 m, le bareme d'acces,"
            + " et celle-ci : « la LARGEUR DE LA CUNETTE ne doit pas exceder celle de la"
            + " CANALISATION SORTANTE » (F70-I p. 35). Les deux premieres sont controlees"
            + " depuis longtemps ; la troisieme ne l'etait PAS. La largeur de la cunette"
            + " n'est pas sur le plan -- c'est un releve, et le schema de regard de la"
            + " maison la range parmi les desordres, pas parmi les dimensions. Mais LA"
            + " BORNE, elle, est sur le plan : c'est le diametre de la canalisation qui"
            + " part, porte par ses XData. Ce passage rend donc LA BORNE PAR REGARD, ce qui"
            + " est la moitie du controle, et dit laquelle. Avec plusieurs departs, la"
            + " borne retenue est LA PLUS PETITE -- la plus contraignante : la regle parle"
            + " de « la canalisation sortante » au singulier, et retenir la plus grande"
            + " autoriserait une cunette plus large que l'un des departs.";

        /// <summary>
        /// Les arrivées et les départs, et les deux cas qui méritent un regard.
        /// </summary>
        public const string ArriveesEtDeparts =
            "LES ARRIVEES ET LES DEPARTS, ET LE ROLE QUI EN DECOULE. Le schema de regard de"
            + " la maison -- schema_troncon_regard_analysecana.json -- porte"
            + " « nombreArrivees » et « nombreDeparts », et le plan les donne. De quoi"
            + " nommer le role de chaque regard : tete de reseau, intermediaire, terminus."
            + " DEUX CAS MERITENT D'ETRE VUS. Un regard SANS DEPART est le terminus attendu"
            + " d'un regard de limite de propriete -- COTATION LIMite l'a etabli -- et"
            + " seulement de lui : ailleurs, c'est une canalisation non tracee, un"
            + " raccordement non releve, ou un ouvrage en attente. Et un regard a PLUSIEURS"
            + " DEPARTS est une division d'ecoulement, ce qui n'est pas ordinaire en"
            + " gravitaire. Ni l'un ni l'autre n'est declare non conforme : ils sont A"
            + " LEVER.";

        /// <summary>
        /// Les trois défauts du schéma, et ce qu'ils disent.
        /// </summary>
        public const string LesTroisDefautsDuSchema =
            "TROIS DEFAUTS DU SCHEMA, ET ILS DISENT OU SE PORTENT LES ATTENTES."
            + " « presenceCunette » a pour defaut FALSE : la cunette est presumee ABSENTE."
            + " « estEtanche » a pour defaut TRUE : l'etancheite est presumee ACQUISE."
            + " « dispositifAntiIntrusion » a pour defaut FALSE : le verrou est presume"
            + " absent. Aucun des trois ne se lit sur un plan, et aucun n'est devine ici."
            + " Mais le premier n'est pas une vue de l'esprit :"
            + " calibration_rapports_reels.md porte un cas REEL ou l'absence de cunette"
            + " declenche des travaux -- « R4 SANS CUNETTE » et, en preconisation,"
            + " « remplacement + rehab R4 ». C'est le meme genre de defaut que le « Oui »"
            + " de Q035 que COTATION TE avait releve : un formulaire qui presume le manque"
            + " dit quelque chose du terrain.";

        /// <summary>
        /// Dix familles de désordres, huit codes, et toutes inatteignables.
        /// </summary>
        public const string DixFamillesHuitCodes =
            "DIX FAMILLES DE DESORDRES, HUIT CODES, ET TOUTES INATTEIGNABLES. Le pont"
            + " arod-unified donne les DIX familles de desordres de regard : tampon,"
            + " structure, tv, etancheite, cunette, echelons, obstruction, branchements,"
            + " dauphin, divers. logique_metier_plan_arod.md en donne les prefixes de code"
            + " -- TC, ST, ET, CU, EC, OB, BR, DV -- mais pour HUIT seulement : « tv » et"
            + " « dauphin » n'en ont AUCUN aux sources depouillees. Et tous passent par"
            + " l'attribut OBS du bloc AROD_REGARD DU LISP, qui n'est pas dans le gabarit :"
            + " inatteignables sur un plan du gabarit, comme COTATION TE l'avait deja"
            + " etabli pour OB05. Le pont ajoute une regle de conduite qui vaut d'etre"
            + " citee : ces champs n'ayant pas de saisie dediee cote Canalyse, ils sont"
            + " remontes « en INFO par l'orchestrateur, JAMAIS CLIQUES EN AVEUGLE ».";

        /// <summary>
        /// La forme : le gabarit n'a que du carré.
        /// </summary>
        public const string LaFormeEstCarree =
            "LE GABARIT N'A QUE DES REGARDS CARRES, LE SCHEMA EN PREVOIT TROIS FORMES. Le"
            + " schema de la maison porte un champ « forme » avec largeur, hauteur ET"
            + " diametre, et le bloc AROD_REGARD du LISP a des etats CARRE, RECT, ROND et"
            + " GRILLE. Mais le gabarit, lui, ne porte que neuf regards CARRES -- releve"
            + " DXF de RegardCoteRules, de 20 a 120 cm, sans aucun rond. Un plan trace avec"
            + " le gabarit NE PEUT DONC PAS exprimer un regard rond, alors que le bareme"
            + " d'acces de la NF EN 476 est ecrit en DN/ID. A quoi s'ajoute un trou connu :"
            + " le 90x90 n'est atteignable par AUCUNE commande -- les neuf blocs s'arretent"
            + " a 80 puis sautent a 100, et seul R02Rectangle porte un etat 90, au prix de"
            + " son etiquette figee. Les deux faits sont deja dans le README du module ;"
            + " ils sont rappeles, pas redecouverts.";

        /// <summary>Ce qui reste hors contrôle.</summary>
        public const string HorsControle =
            "HORS CONTROLE, ET DIT PLUTOT QUE COMBLE. (1) La LARGEUR de la cunette"
            + " elle-meme : seule sa borne est calculable. (2) Les DIX FAMILLES de"
            + " desordres, dont l'etancheite, le tampon et les echelons : attribut OBS du"
            + " bloc LISP, absent du gabarit. (3) Le BRANCHEMENT AU RADIER contre le"
            + " BRANCHEMENT EN CHUTE, que le schema distingue par deux booleens et que le"
            + " plan ne distingue pas -- alors que BranchementRules porte bien « avec"
            + " chute » parmi ses qualificatifs d'ITV. (4) La DECANTATION"
            + " (« presenceDecantation ») et l'ETAT DES PALIERS, deux champs de securite du"
            + " schema sans equivalent au plan. (5) Le MATERIAU du regard : le schema a un"
            + " champ, le gabarit n'a qu'une geometrie. (6) La FORME ronde, que le gabarit"
            + " ne sait pas dessiner.";

        /// <summary>Pourquoi ce passage ne dessine rien.</summary>
        public const string PourquoiAucunDessin =
            "CE PASSAGE NE DESSINE RIEN, vingtieme de suite -- et c'est ici que la serie"
            + " boucle. Le regard de visite est l'ouvrage que l'extension dessine et cote"
            + " le mieux : REGARD le pose, COTATION Regards le cote, COTATION Espacement le"
            + " verifie, FILEAU le cale. Ce qui manquait n'etait donc ni un trait ni une"
            + " cote : c'etait la TROISIEME regle du S6.2, celle de la cunette, que les"
            + " deux autres avaient eclipsee, et le ROLE de chaque regard dans le reseau --"
            + " que le plan sait dire depuis toujours et que personne ne lui demandait.";
    }
}
