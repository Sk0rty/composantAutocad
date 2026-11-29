using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using AutoCADExtensions.Modules;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// Ce qu'un défaut du vocabulaire contrôlé peut désigner — et donc si le plan peut le
    /// situer sur un parcours.
    /// </summary>
    public enum PorteeDuDefaut
    {
        /// <summary>Ce mot-clé n'est pas au catalogue des treize.</summary>
        Indeterminee,
        /// <summary>
        /// Un désordre **sur un parcours** : il a un métrage, donc une position.
        /// </summary>
        SurUnParcours,
        /// <summary>
        /// Une **absence** d'ouvrage : elle n'a pas de métrage, et c'est elle qui définit
        /// la frontière que les autres se font localiser par.
        /// </summary>
        AbsenceNonLocalisable,
        /// <summary>
        /// Un désordre **d'un ouvrage nommé** : le té de visite fuyard nomme sa pièce.
        /// </summary>
        LieeAUnOuvrage
    }

    /// <summary>De quel côté de la limite un désordre se trouve.</summary>
    public enum CoteDeLaLimite
    {
        /// <summary>Le plan ne permet pas de trancher.</summary>
        NonDeterminable,
        /// <summary>En amont de la limite : partie privative.</summary>
        Privee,
        /// <summary>En aval de la limite : partie publique.</summary>
        Publique
    }

    /// <summary>Ce que le plan peut dire de Q013.</summary>
    public enum VerdictDefauts
    {
        /// <summary>Aucune annotation sur le calque des observations.</summary>
        AucuneAnnotation,
        /// <summary>Des annotations, mais aucune au vocabulaire des treize.</summary>
        AucunDefautAuVocabulaire,
        /// <summary>
        /// Des désordres lus, mais le plan ne dit pas de quel côté de la limite — donc ni
        /// qui répare, ni si c'est chiffrable.
        /// </summary>
        DefautsNonSitues
    }

    /// <summary>Une ligne d'annotation, relue.</summary>
    public sealed class LigneLue
    {
        /// <summary>La ligne, sévérité retirée.</summary>
        public string Libelle;
        /// <summary>La sévérité lue, ou 0 si aucune.</summary>
        public int Severite;
        /// <summary>Est-ce l'une des trois familles plutôt qu'un désordre ?</summary>
        public bool EstFamille;
        /// <summary>Au vocabulaire contrôlé ?</summary>
        public bool AuVocabulaire;
        /// <summary>La portée, si le libellé est au catalogue.</summary>
        public PorteeDuDefaut Portee = PorteeDuDefaut.Indeterminee;
    }

    /// <summary>Ce que le plan donne sur les désordres.</summary>
    public sealed class BilanDefauts
    {
        /// <summary>Annotations lues sur le calque des observations.</summary>
        public int Annotations;
        /// <summary>Lignes relues, toutes annotations confondues.</summary>
        public List<LigneLue> Lignes = new List<LigneLue>();
    }

    /// <summary>
    /// **COTATION DEFauts** — le contrôle des défauts sur le branchement.
    ///
    /// ## La frontière décide si un désordre est chiffrable
    ///
    /// Q013 — « Défauts sur le branchement ? », défaut **Non**, **sans parent**,
    /// exclusivité **Q008**, **Art. 10 — entretien partie publique** — ferme la chaîne des
    /// trois questions sans parent : Q011 tient l'article 4.1, Q012 les deux, Q013
    /// l'article 10 seul.
    ///
    /// Et l'article 10 ne parle pas du désordre, il parle de **qui entretient**. D'où la
    /// conséquence pratique, et c'est elle qui compte : **la même annotation « fissures »
    /// est une ligne de devis d'un côté de la limite, et un signalement au service de
    /// l'autre.** Le tableau des déclencheurs de `comprehension_devis_travaux.md` le
    /// confirme à l'envers : il porte **neuf** lignes « élément du plan → poste du
    /// devis », et **aucune** n'est une réparation en partie publique. Il chiffre le réseau
    /// privatif, et la **création** du regard de limite — qui est, elle, du propriétaire.
    ///
    /// ## Onze des treize désordres se localisent, un ne peut pas
    ///
    /// Le vocabulaire contrôlé tient **treize** désordres, déjà au dépôt dans
    /// <see cref="DefautRules.Catalogue"/> — une seule liste, que `ItvRules` lit déjà.
    /// Mais ils ne sont pas de même nature :
    ///
    /// | Portée | Combien | Lesquels |
    /// |---|---|---|
    /// | **sur un parcours** — un métrage, donc une position | **onze** | fissures, casse, dépôt dur incrusté, rétention d'effluents, flache, corrosion, corrosion perforante, ovalisation, radicelles, racines, emboîtement incomplet |
    /// | **liée à un ouvrage nommé** | **un** | té de visite fuyard |
    /// | **absence non localisable** | **un** | absence de regard de limite de propriété |
    ///
    /// Et le treizième est le plus intéressant : **l'absence de regard de limite de
    /// propriété n'a pas de position, et c'est elle qui définit la frontière** par laquelle
    /// les onze autres deviendraient situables. Quand elle est vraie, il n'y a plus de
    /// côté privé ni de côté public à distinguer — la question de savoir qui répare perd
    /// son point d'appui.
    ///
    /// ## Ce que ce mode ne fait pas
    ///
    /// Il ne **situe** pas les désordres. Une annotation de `DEFAUT` est posée à un
    /// **métrage** sur un tronçon, et son texte ne nomme pas ce tronçon : l'apparier
    /// demanderait une tolérance de proximité que le corpus ne donne pas, comme pour les
    /// pièces de pied. Le mode lit, classe par portée et par sévérité, et dit que le côté
    /// de la limite reste **non déterminable** — plutôt que de deviner lequel.
    ///
    /// Il ne **remplace** pas la commande `DEFAUT`, qui pose les annotations : il les
    /// **relit**, comme `COTATION MODification` relit celles de `BRANCHEMENT`.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class DefautsBranchementRules
    {
        /// <summary>
        /// Le mot-clé du désordre **lié à un ouvrage** : le té de visite fuyard. Lu chez
        /// <see cref="TeVisiteRules.MotCleFuyard"/>, jamais recopié.
        /// </summary>
        public static string MotCleLieAUnOuvrage() { return TeVisiteRules.MotCleFuyard; }

        /// <summary>Le mot-clé de l'**absence**, celle qui définit la frontière.</summary>
        public const string MotCleDeLAbsence = "AbsenceRegard";

        /// <summary>L'article de Q013, et il parle de qui entretient.</summary>
        public const string ArticleDeQ013 = "Art. 10 -- entretien partie publique";

        private const string Separateur = "·";
        private const int MaxVus = 6;

        /// <summary>
        /// Les neuf lignes du tableau « élément du plan → poste du devis » de
        /// `comprehension_devis_travaux.md`, dans son ordre. **Aucune** n'est une
        /// réparation en partie publique, et c'est le constat.
        /// </summary>
        public static readonly ReadOnlyCollection<string> LesNeufDeclencheurs =
            new ReadOnlyCollection<string>(new List<string>
            {
                "EP de facade non conforme -> colonne pluviale sur rue",
                "canalisation enterree vetuste sous sous-sol/parking -> reseau enterre",
                "canalisation enterree vetuste sous cour -> reseau enterre sous cour",
                "canalisation en elevation fissuree/vetuste -> reseau en elevation",
                "colonne EU/EP a reprendre en cuivre -> reseau AEP en elevation",
                "collecteur rehabilitable sans casse -> chemisage",
                "pas de regard en limite de propriete -> creation d'un regard de limite",
                "branchement repere sur le trace -> +1 raccordement de branchement (u)",
                "coude / te / siphon sur le trace -> pieces annexes"
            });

        /// <summary>
        /// La portée d'un désordre du catalogue, par son mot-clé. Indeterminee hors
        /// catalogue — on ne classe pas ce qu'on ne reconnaît pas.
        /// </summary>
        public static PorteeDuDefaut Portee(string motCle)
        {
            string m = (motCle ?? string.Empty).Trim();
            if (m.Length == 0) return PorteeDuDefaut.Indeterminee;
            if (DefautRules.LibelleDe(m) == null) return PorteeDuDefaut.Indeterminee;
            if (string.Equals(m, MotCleDeLAbsence, StringComparison.OrdinalIgnoreCase))
                return PorteeDuDefaut.AbsenceNonLocalisable;
            if (string.Equals(m, MotCleLieAUnOuvrage(),
                              StringComparison.OrdinalIgnoreCase))
                return PorteeDuDefaut.LieeAUnOuvrage;
            return PorteeDuDefaut.SurUnParcours;
        }

        /// <summary>
        /// La portée d'un **libellé** plutôt que d'un mot-clé — ce que porte une
        /// annotation. Indeterminee si le libellé n'est pas au catalogue.
        /// </summary>
        public static PorteeDuDefaut PorteeDuLibelle(string libelle)
        {
            string l = (libelle ?? string.Empty).Trim();
            if (l.Length == 0) return PorteeDuDefaut.Indeterminee;
            foreach (Defaut d in DefautRules.Catalogue)
            {
                if (string.Equals(l, d.Libelle, StringComparison.OrdinalIgnoreCase))
                    return Portee(d.MotCle);
            }
            return PorteeDuDefaut.Indeterminee;
        }

        /// <summary>Combien des treize ont cette portée. Compté depuis le catalogue.</summary>
        public static int Combien(PorteeDuDefaut portee)
        {
            int n = 0;
            foreach (Defaut d in DefautRules.Catalogue)
            {
                if (Portee(d.MotCle) == portee) n++;
            }
            return n;
        }

        /// <summary>Les libellés de cette portée, dans l'ordre du catalogue.</summary>
        public static List<string> LibellesDe(PorteeDuDefaut portee)
        {
            List<string> l = new List<string>();
            foreach (Defaut d in DefautRules.Catalogue)
            {
                if (Portee(d.MotCle) == portee) l.Add(d.Libelle);
            }
            return l;
        }

        /// <summary>La portée, en clair.</summary>
        public static string NomPortee(PorteeDuDefaut p)
        {
            switch (p)
            {
                case PorteeDuDefaut.SurUnParcours:
                    return "desordre sur un parcours -- un metrage, donc une position";
                case PorteeDuDefaut.LieeAUnOuvrage:
                    return "desordre d'un ouvrage nomme";
                case PorteeDuDefaut.AbsenceNonLocalisable:
                    return "absence d'ouvrage -- aucun metrage";
                default: return "hors du catalogue des treize";
            }
        }

        /// <summary>
        /// Un désordre de cette portée est-il **situable** sur un parcours ? Seul le
        /// premier cas, et la nuance porte tout le reste du contrôle.
        /// </summary>
        public static bool EstSituable(PorteeDuDefaut p)
        {
            return p == PorteeDuDefaut.SurUnParcours;
        }

        /// <summary>
        /// Un désordre de ce côté est-il **chiffrable** au bordereau ? Côté privé
        /// seulement : les neuf déclencheurs du devis sont tous du réseau privatif, et
        /// l'article 10 met l'entretien de la partie publique à la charge du service.
        /// </summary>
        public static bool EstChiffrable(CoteDeLaLimite cote)
        {
            return cote == CoteDeLaLimite.Privee;
        }

        /// <summary>Le côté, en clair.</summary>
        public static string NomCote(CoteDeLaLimite c)
        {
            switch (c)
            {
                case CoteDeLaLimite.Privee:
                    return "partie privative -- chiffrable au bordereau";
                case CoteDeLaLimite.Publique:
                    return "partie publique -- a signaler au service, non chiffrable";
                default:
                    return "cote de la limite NON DETERMINABLE depuis le plan";
            }
        }

        /// <summary>
        /// Relit une annotation, ligne par ligne, en déléguant entièrement à
        /// <see cref="ItvRules"/> : le découpage, la sévérité, le vocabulaire et les
        /// familles. Rien n'est réécrit ici.
        /// </summary>
        public static List<LigneLue> LireAnnotation(string texte)
        {
            List<LigneLue> sortie = new List<LigneLue>();
            foreach (string ligne in ItvRules.Lignes(texte))
            {
                string sansSev = ItvRules.SansSeverite(ligne);
                LigneLue l = new LigneLue
                {
                    Libelle = sansSev,
                    Severite = ItvRules.Severite(ligne),
                    EstFamille = ItvRules.EstFamille(ligne),
                    AuVocabulaire = ItvRules.AuVocabulaire(ligne)
                };
                l.Portee = l.EstFamille ? PorteeDuDefaut.Indeterminee
                                        : PorteeDuLibelle(sansSev);
                sortie.Add(l);
            }
            return sortie;
        }

        /// <summary>Combien de lignes lues sont des désordres du catalogue.</summary>
        public static int CombienDeDesordres(IEnumerable<LigneLue> lignes)
        {
            if (lignes == null) return 0;
            int n = 0;
            foreach (LigneLue l in lignes)
            {
                if (l != null && !l.EstFamille
                    && l.Portee != PorteeDuDefaut.Indeterminee) n++;
            }
            return n;
        }

        /// <summary>Combien de lignes lues ont une portée donnée.</summary>
        public static int CombienLues(IEnumerable<LigneLue> lignes, PorteeDuDefaut p)
        {
            if (lignes == null) return 0;
            int n = 0;
            foreach (LigneLue l in lignes)
            {
                if (l != null && !l.EstFamille && l.Portee == p) n++;
            }
            return n;
        }

        /// <summary>
        /// Le verdict. Il n'y en a **aucun** qui situe : le plus loin que ce mode aille
        /// est « lus, non situés ».
        /// </summary>
        public static VerdictDefauts Juger(int annotations,
                                           IEnumerable<LigneLue> lignes)
        {
            if (annotations <= 0) return VerdictDefauts.AucuneAnnotation;
            return CombienDeDesordres(lignes) > 0
                ? VerdictDefauts.DefautsNonSitues
                : VerdictDefauts.AucunDefautAuVocabulaire;
        }

        /// <summary>Le nom du verdict.</summary>
        public static string NomVerdict(VerdictDefauts v)
        {
            switch (v)
            {
                case VerdictDefauts.AucunDefautAuVocabulaire:
                    return "des annotations, aucun desordre du catalogue";
                case VerdictDefauts.DefautsNonSitues:
                    return "des desordres LUS, mais NON SITUES par rapport a la limite";
                default: return "aucune annotation sur le calque des observations";
            }
        }

        /// <summary>Ce que le verdict veut dire, et ce qu'il refuse de dire.</summary>
        public static string Explication(VerdictDefauts v)
        {
            switch (v)
            {
                case VerdictDefauts.DefautsNonSitues:
                    return "Des desordres du vocabulaire controle sont lus sur le plan. Ce"
                         + " mode s'arrete la, et le refus est precis : une annotation de"
                         + " DEFAUT est posee a un METRAGE sur un troncon, et son texte ne"
                         + " NOMME PAS ce troncon. Les apparier demanderait une tolerance"
                         + " de proximite que le corpus ne donne pas -- la meme qui"
                         + " manquait pour les pieces de pied. Or sans le cote de la"
                         + " limite, on ne sait ni QUI REPARE ni si c'est CHIFFRABLE :"
                         + " la meme « fissures » est une ligne de devis d'un cote et un"
                         + " signalement au service de l'autre.";
                case VerdictDefauts.AucunDefautAuVocabulaire:
                    return "Des annotations existent, mais aucune ne porte un desordre des"
                         + " treize. Deux lectures, et le plan ne tranche pas : soit les"
                         + " annotations sont d'une autre nature -- un repere, une cote, un"
                         + " libelle de branchement --, soit elles sont HORS VOCABULAIRE,"
                         + " ce que COTATION ITV juge deja et compte. Une absence de"
                         + " desordre LU n'est pas une absence de desordre.";
                default:
                    return "Aucune annotation sur le calque des observations. Le plan ne"
                         + " porte donc aucun desordre a classer -- ce qui peut vouloir"
                         + " dire qu'il n'y en a pas, ou que l'ITV n'a pas ete reportee."
                         + " COTATION ITV juge cette couverture, et dit que l'absence"
                         + " d'annotation n'est pas une conformite.";
            }
        }

        /// <summary>La conséquence pratique de l'article 10.</summary>
        public static string LaFrontiereDecideSiCEstChiffrable()
        {
            return "LA FRONTIERE DECIDE SI UN DESORDRE EST CHIFFRABLE, ET C'EST LA LE FOND"
                 + " DE Q013. L'article 10 ne parle pas du desordre, il parle de QUI"
                 + " ENTRETIENT : « " + ArticleDeQ013 + " ». Consequence : LA MEME"
                 + " ANNOTATION « fissures » est une ligne de devis d'un cote de la limite,"
                 + " et un signalement au service de l'autre. Le tableau des declencheurs"
                 + " de comprehension_devis_travaux.md le confirme a l'envers : il porte "
                 + LesNeufDeclencheurs.Count.ToString(CultureInfo.InvariantCulture)
                 + " lignes « element du plan -> poste du devis », et AUCUNE n'est une"
                 + " reparation en partie publique. Il chiffre le reseau PRIVATIF, et la"
                 + " CREATION du regard de limite -- qui est, elle, du proprietaire. C'est"
                 + " le meme constat que COTATION RECTiligne avait fait sur l'absence de"
                 + " poste, vu depuis le devis plutot que depuis le reglement.";
        }

        /// <summary>Les trois portées, recomptées, et le sort du treizième.</summary>
        public static string OnzeSeLocalisentUnNePeutPas()
        {
            return "ONZE DES TREIZE DESORDRES SE LOCALISENT, UN NE PEUT PAS, ET C'EST LE"
                 + " PLUS INTERESSANT. Le vocabulaire controle en tient "
                 + DefautRules.Catalogue.Count.ToString(CultureInfo.InvariantCulture)
                 + ", deja au depot dans DefautRules.Catalogue -- une seule liste, que"
                 + " ItvRules lit deja. Mais ils ne sont pas de meme nature : "
                 + Combien(PorteeDuDefaut.SurUnParcours).ToString(
                       CultureInfo.InvariantCulture)
                 + " sont des desordres SUR UN PARCOURS, donc a un metrage ; "
                 + Combien(PorteeDuDefaut.LieeAUnOuvrage).ToString(
                       CultureInfo.InvariantCulture)
                 + " est le desordre d'un OUVRAGE NOMME -- le te de visite fuyard, qui"
                 + " nomme sa piece ; et "
                 + Combien(PorteeDuDefaut.AbsenceNonLocalisable).ToString(
                       CultureInfo.InvariantCulture)
                 + " est une ABSENCE. Or cette absence est celle du REGARD DE LIMITE DE"
                 + " PROPRIETE : elle n'a pas de position, et c'est ELLE qui definit la"
                 + " frontiere par laquelle les onze autres deviendraient situables. Quand"
                 + " elle est vraie, il n'y a plus de cote prive ni de cote public a"
                 + " distinguer, et la question de savoir qui repare perd son point"
                 + " d'appui.";
        }

        /// <summary>
        /// Le constat de session : les cles Qxxx ne sont pas portables.
        /// </summary>
        public const string LesClesNeSontPasPortables =
            "LES CLES Qxxx NE SONT PAS PORTABLES D'UN TERRITOIRE A L'AUTRE, ET IL FAUT LE"
            + " DIRE POUR TOUTE CETTE SERIE. taxonomie_constats.py l'ecrit dans son"
            + " en-tete : « les cles Qxxx ne sont PAS alignees entre territoires. On"
            + " regroupe donc les questions par THEME/CONSTAT en s'appuyant sur le TEXTE de"
            + " la question ». Et maj_classeur_T3_T5.md le montre : l'onglet T5, qui"
            + " EXISTAIT DEJA avec 36 questions, a ses propres cles -- son Q014 est le"
            + " dispositif ANTI-RETOUR, non le branchement non rectiligne ; ses Q018/Q019"
            + " sont le contrebas et le relevage, non les absences de dispositif et de"
            + " materialisation ; son Q008 est le NOMBRE de branchements, non"
            + " l'assainissement autonome. Tandis que l'onglet T3, lui, est « integralement"
            + " repris de T1 (cles Qxxx, sections, libelles, reponses par defaut, parents"
            + " J/K/L, exclusivites M) -- recopies verbatim ». CONSEQUENCE : chaque fois"
            + " que ces modes citent un numero -- Q011, Q012, Q013, Q014, Q019 --, c'est"
            + " celui du MODELE CANONIQUE T1, qui vaut aussi pour T3 et pour personne"
            + " d'autre a coup sur. Ce qui identifie une question d'un territoire a l'autre"
            + " est son TEXTE, et c'est pourquoi le classifieur de la maison travaille par"
            + " mots-cles et non par cle.";

        /// <summary>Ce qui est controle ailleurs.</summary>
        public const string HorsControle =
            "HORS CONTROLE ICI. Le vocabulaire des annotations, leur severite, leur"
            + " marquage et la COUVERTURE de l'ITV sont dans COTATION ITV, dont ce mode"
            + " reutilise entierement la lecture -- decoupage des lignes, retrait de la"
            + " severite, appartenance au vocabulaire, familles. La POSE des annotations"
            + " est la commande DEFAUT, que ce mode ne remplace pas : il les RELIT, comme"
            + " COTATION MODification relit celles de BRANCHEMENT. Le cote de la limite"
            + " demanderait l'appariement d'un metrage a un troncon, et le troncon du"
            + " branchement est celui qui atteint l'egout -- COTATION RECTiligne sait le"
            + " trouver, mais la tolerance de proximite manque au corpus.";

        /// <summary>Pourquoi ce mode ne dessine rien.</summary>
        public const string PourquoiAucunDessin =
            "AUCUN DESSIN, ET POUR LA MEME RAISON QUE COTATION MODification : les"
            + " annotations existent DEJA sur le calque des observations, posees par la"
            + " commande DEFAUT, et ce mode ne fait que les relire. En ajouter serait"
            + " doubler ce qui est ecrit. Et il n'y a rien d'autre a poser : le seul"
            + " resultat qu'il produise est un CLASSEMENT, et un classement se lit en"
            + " console, pas sur un plan.";

        /// <summary>Le bilan.</summary>
        public static string Bilan(BilanDefauts bilan)
        {
            if (bilan == null) return "Aucun bilan.";
            int desordres = CombienDeDesordres(bilan.Lignes);
            string s = desordres.ToString(CultureInfo.InvariantCulture)
                     + " desordre(s) du catalogue sur "
                     + bilan.Lignes.Count.ToString(CultureInfo.InvariantCulture)
                     + " ligne(s), dans "
                     + bilan.Annotations.ToString(CultureInfo.InvariantCulture)
                     + " annotation(s)";
            int absences = CombienLues(bilan.Lignes,
                                       PorteeDuDefaut.AbsenceNonLocalisable);
            if (absences > 0)
            {
                s += " " + Separateur + " dont "
                   + absences.ToString(CultureInfo.InvariantCulture)
                   + " ABSENCE(S) de regard de limite -- la frontiere elle-meme";
            }
            return s;
        }

        /// <summary>Une ligne par portée présente, avec ce qu'elle implique.</summary>
        public static List<string> LignesParPortee(BilanDefauts bilan)
        {
            List<string> lignes = new List<string>();
            if (bilan == null) return lignes;
            foreach (PorteeDuDefaut p in new[] { PorteeDuDefaut.SurUnParcours,
                                                 PorteeDuDefaut.LieeAUnOuvrage,
                                                 PorteeDuDefaut.AbsenceNonLocalisable })
            {
                int n = CombienLues(bilan.Lignes, p);
                if (n == 0) continue;
                lignes.Add(n.ToString(CultureInfo.InvariantCulture) + " "
                         + NomPortee(p)
                         + (EstSituable(p) ? " (situable, si la limite etait appariee)"
                                           : " (non situable)"));
            }
            return lignes;
        }

        /// <summary>Les libellés d'une portée, pour les nommer dans la console.</summary>
        public static string ListeDesLibelles(PorteeDuDefaut portee)
        {
            return Liste(LibellesDe(portee));
        }

        private static string Liste(List<string> l)
        {
            if (l == null || l.Count == 0) return string.Empty;
            if (l.Count <= MaxVus) return string.Join(", ", l.ToArray());
            string[] vus = new string[MaxVus];
            l.CopyTo(0, vus, 0, MaxVus);
            return string.Join(", ", vus) + ", et "
                 + (l.Count - MaxVus).ToString(CultureInfo.InvariantCulture) + " autre(s)";
        }
    }
}
