using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>De quel côté de la limite un tracé se trouve, d'après son calque.</summary>
    public enum CoteDuTrace
    {
        /// <summary>Le calque ne dit rien : ni public, ni canalisation connue.</summary>
        NonClasse,
        /// <summary>
        /// Le tracé est sur `A590-CANA PUBLIC` : il est **déclaré** public. Déclaré, pas
        /// déduit — c'est l'opérateur qui l'a mis là.
        /// </summary>
        DeclarePublic,
        /// <summary>
        /// Le tracé est sur l'un des huit calques de canalisation du gabarit : il est
        /// **privé par défaut**, et ce défaut est celui du gabarit lui-même.
        /// </summary>
        PriveParDefaut
    }

    /// <summary>
    /// **Le calque public/privé** — `A590-CANA PUBLIC`.
    ///
    /// `COTATION EMPrise` avait établi le dernier obstacle de la série : la charte
    /// **ne classe jamais par propriété**. Ses 27 calques classent par nature d'effluent
    /// (`A510` EU, `A530` EP, `A550` unitaire), par situation (enterré, élévation,
    /// supposé), par bâti, par annotation — et un réseau public dessiné sur `A510` y est,
    /// au dessin, indiscernable d'un réseau privé. C'était le seul des trois termes de sa
    /// question dont le remède ne fût pas un symbole mais un **calque**.
    ///
    /// ## Un seul calque, et non deux
    ///
    /// Le public est marqué ; le privé ne l'est pas. Ce n'est pas une économie : le
    /// gabarit est le relevé d'un **branchement particulier**, donc tout ce qu'il porte
    /// est privé **par défaut**, et le public n'y apparaissait que par le repère `Egout`
    /// et le bloc `BPE` — des points. Marquer les deux côtés aurait doublé les huit calques
    /// de canalisation en seize, et aurait demandé de reclasser tout plan existant. Marquer
    /// le seul côté exceptionnel ne demande rien : un plan antérieur reste juste, et il
    /// dit ce qu'il a toujours dit. Voir <see cref="UnSeulCoteEstMarque"/>.
    ///
    /// ## Ce que le numéro et la couleur doivent au gabarit, et ce qu'ils lui doivent pas
    ///
    /// Le **numéro** suit sa règle : `format_plan_arod.md` écrit « CANA : `A5x0` ; x0 pair
    /// = ELEV, impair = ENT », donc `A590` est ENT — ce qui convient, un réseau public
    /// d'assainissement étant enterré sous voirie. Et il **épuise** la série : après lui,
    /// `A600` est déjà pris.
    ///
    /// La **couleur**, elle, est une décision. La charte veut que « la couleur porte le
    /// sens », et aucune n'était libre : **252** place le public dans la même rampe de
    /// gris que le fond cadastral (251), parce qu'il appartient à la même catégorie — un
    /// **contexte**, pas l'objet du relevé. Voir <see cref="LaCouleurEstUneDecision"/>.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class CalquePublicRules
    {
        /// <summary>Le calque du réseau public.</summary>
        public static string Calque() { return CalquesArod.CanaPublic; }

        /// <summary>Sa couleur ACI.</summary>
        public static short Aci() { return CalquesArod.CanaPublicAci; }

        /// <summary>Celle du fond cadastral, dont il est le voisin de rampe.</summary>
        public static short AciDuFondCadastral() { return CalquesArod.CadastreAci; }

        /// <summary>Le nombre de calques relevés au gabarit : **27**, inchangé.</summary>
        public const int CalquesDuGabarit = 27;

        /// <summary>
        /// Les huit calques de canalisation du gabarit — ceux qui portent le réseau
        /// **privé** par défaut. L'ordre est celui de la charte.
        /// </summary>
        public static readonly ReadOnlyCollection<string> CalquesDeCanalisation =
            new ReadOnlyCollection<string>(new List<string>
            {
                CalquesArod.CanaEuEnt, CalquesArod.CanaEuElev,
                CalquesArod.CanaEpEnt, CalquesArod.CanaEpElev,
                CalquesArod.CanaUnitaireEnt, CalquesArod.CanaUnitaireElev,
                CalquesArod.CanaEntSuppose, CalquesArod.CanaElevSuppose
            });

        /// <summary>
        /// Les critères par lesquels la charte classe ses calques — et la propriété n'en
        /// était pas. Relevés dans `logique_metier_plan_arod.md`.
        /// </summary>
        public static readonly ReadOnlyCollection<string> CriteresDeLaCharte =
            new ReadOnlyCollection<string>(new List<string>
            {
                "la nature de l'effluent", "la situation (enterre, elevation, suppose)",
                "le bati", "l'annotation"
            });

        // ─────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// De quel côté un tracé se trouve, d'après son calque seul. Un calque inconnu
        /// rend <see cref="CoteDuTrace.NonClasse"/> — rien n'est supposé, et surtout pas
        /// « privé » : un texte ou une hachure ne sont pas des canalisations privées.
        /// </summary>
        public static CoteDuTrace Cote(string calque)
        {
            string c = (calque ?? string.Empty).Trim();
            if (c.Length == 0) return CoteDuTrace.NonClasse;
            if (string.Equals(c, CalquesArod.CanaPublic,
                              StringComparison.OrdinalIgnoreCase))
                return CoteDuTrace.DeclarePublic;
            foreach (string k in CalquesDeCanalisation)
            {
                if (string.Equals(c, k, StringComparison.OrdinalIgnoreCase))
                    return CoteDuTrace.PriveParDefaut;
            }
            return CoteDuTrace.NonClasse;
        }

        /// <summary>Ce calque est-il celui du réseau public ?</summary>
        public static bool EstPublic(string calque)
        {
            return Cote(calque) == CoteDuTrace.DeclarePublic;
        }

        /// <summary>Le nom d'un côté. Null hors des trois valeurs.</summary>
        public static string NomCote(CoteDuTrace c)
        {
            switch (c)
            {
                case CoteDuTrace.NonClasse: return "non classe par son calque";
                case CoteDuTrace.DeclarePublic: return "DECLARE PUBLIC";
                case CoteDuTrace.PriveParDefaut: return "prive par defaut";
                default: return null;
            }
        }

        /// <summary>
        /// La charte classe-t-elle par propriété ? **Oui, désormais** — et ce fichier
        /// existe parce qu'elle ne le faisait pas.
        /// </summary>
        public static bool LaCharteClasseParPropriete() { return true; }

        // ─────────────────────────────────────────────────────────────────────────────

        /// <summary>Un seul côté est marqué, et pourquoi. Texte produit.</summary>
        public static string UnSeulCoteEstMarque()
        {
            return "UN SEUL CALQUE, ET NON DEUX : LE PUBLIC EST MARQUE, LE PRIVE NE L'EST"
                 + " PAS. Ce n'est pas une economie. Le gabarit est le releve d'un"
                 + " BRANCHEMENT PARTICULIER : tout ce qu'il porte est prive par defaut, et"
                 + " le public n'y apparaissait que par le repere « Egout » et le bloc BPE,"
                 + " qui sont des POINTS. Marquer les deux cotes aurait double les "
                 + CalquesDeCanalisation.Count.ToString(CultureInfo.InvariantCulture)
                 + " calques de canalisation en "
                 + (CalquesDeCanalisation.Count * 2)
                       .ToString(CultureInfo.InvariantCulture) + ", et il aurait fallu"
                 + " reclasser tout plan existant. Marquer le seul cote EXCEPTIONNEL ne"
                 + " demande rien : un plan anterieur reste juste, et il dit ce qu'il a"
                 + " toujours dit -- du prive. C'est aussi pourquoi « declare public » et"
                 + " « prive par defaut » ne sont pas symetriques : le premier est une"
                 + " DECLARATION de l'operateur, le second un DEFAUT du gabarit.";
        }

        /// <summary>La couleur est une décision. Texte produit.</summary>
        public static string LaCouleurEstUneDecision()
        {
            return "LE NUMERO SUIT LA REGLE DU GABARIT, LA COULEUR EST UNE DECISION."
                 + " format_plan_arod.md ecrit « CANA : A5x0 ; x0 pair = ELEV, impair ="
                 + " ENT » : A590 est donc ENT, ce qui convient -- un reseau public"
                 + " d'assainissement est enterre sous voirie, jamais en elevation -- et il"
                 + " EPUISE la serie, puisque A600 est deja l'element d'assainissement. La"
                 + " couleur, elle, n'avait pas de place libre : la charte veut que « la"
                 + " couleur porte le sens » et elle a deja EU 170, EP 140, unitaire 86,"
                 + " suppose 6, observations 1, cadastre "
                 + AciDuFondCadastral().ToString(CultureInfo.InvariantCulture)
                 + ", cotes 5. L'ACI "
                 + Aci().ToString(CultureInfo.InvariantCulture) + " est donc choisi, et sur"
                 + " un raisonnement : le reseau public appartient a la meme categorie que"
                 + " le fond cadastral -- un CONTEXTE, pas l'objet du releve --, donc il"
                 + " prend l'index voisin du sien dans la meme rampe de gris, lisible"
                 + " contre lui sans revendiquer une couleur de nature.";
        }

        /// <summary>
        /// Le relevé du gabarit ne gagne pas de calque, et c'est une distinction de fond.
        /// </summary>
        public static string LeReleveNeGagnePasDeCalque()
        {
            return "LE RELEVE DU GABARIT RESTE A "
                 + CalquesDuGabarit.ToString(CultureInfo.InvariantCulture)
                 + " CALQUES, ET CE CALQUE N'Y ENTRE PAS. CalquesArod.Tous est un RELEVE --"
                 + " ce que le gabarit contient --, pas une liste de permissions. Y ajouter"
                 + " A590 lui ferait dire que le gabarit porte ce qu'il ne porte pas, et"
                 + " c'est exactement l'erreur que COTATION LIMite avait commise en"
                 + " affirmant que le calque cadastral n'existait pas. Les calques que"
                 + " l'extension CREE sont donc listes a part, dans"
                 + " CalquesArod.AjoutsDeLExtension : A610-COTES OUVRAGES y etait depuis"
                 + " les premieres cotations, A590-CANA PUBLIC s'y ajoute. Deux listes, deux"
                 + " sens -- et le banc verifie que la premiere n'a pas bouge.";
        }

        /// <summary>
        /// Ce que le calque ne dit pas pour autant. Produit à chaque emploi.
        /// </summary>
        public static string CeQueLeCalqueNeDitPas()
        {
            return "LE CALQUE DIT CE QUE L'OPERATEUR A DECLARE, PAS CE QUE LE CADASTRE"
                 + " ETABLIT. Un trace sur A590 est public parce que quelqu'un l'y a mis :"
                 + " c'est une DECLARATION, et elle vaut ce que vaut le releve. Le plan ne"
                 + " la verifie pas, et il ne peut pas -- la domanialite se lit a un acte,"
                 + " a une servitude ou au plan du concessionnaire, pas a un trait. Ce"
                 + " calque rend donc la question CONTROLABLE, il ne la rend pas VRAIE :"
                 + " il permet de dire « ce que vous avez declare public passe sous la"
                 + " parcelle », ce qu'aucun plan ne pouvait dire avant lui.";
        }

        /// <summary>Les critères de la charte, et celui qui manquait.</summary>
        public static string LeCritereQuiManquait()
        {
            return "LA CHARTE CLASSAIT PAR " + CriteresDeLaCharte.Count
                       .ToString(CultureInfo.InvariantCulture) + " CRITERES, ET LA"
                 + " PROPRIETE N'EN ETAIT PAS : " + string.Join(", ", Tableau(CriteresDeLaCharte))
                 + ". COTATION EMPrise l'avait etabli en passant sur les "
                 + CalquesDuGabarit.ToString(CultureInfo.InvariantCulture)
                 + " calques et en comptant ZERO occurrence des mots « public » et"
                 + " « prive ». C'etait le dernier des trois termes de sa question a rester"
                 + " sans objet, et le seul dont le remede ne fut pas un symbole mais un"
                 + " CALQUE. Le critere existe maintenant, et le banc compte desormais UNE"
                 + " occurrence -- la sienne.";
        }

        private static string[] Tableau(ReadOnlyCollection<string> l)
        {
            string[] a = new string[l.Count];
            for (int i = 0; i < l.Count; i++) a[i] = l[i];
            return a;
        }
    }
}
