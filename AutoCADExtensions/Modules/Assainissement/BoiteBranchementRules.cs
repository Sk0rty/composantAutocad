using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Le mot que le règlement du territoire emploie pour CET ouvrage.</summary>
    public enum MotDuTerritoire
    {
        /// <summary>Territoire non renseigné, ou absent de l'index des constats.</summary>
        Indetermine,
        /// <summary>T1, T2, T10 — « regard de limite de propriété ».</summary>
        RegardLimitePropriete,
        /// <summary>T4, T5, T8, T9, T11, CPS, VGP — « regard de branchement ».</summary>
        RegardBranchement,
        /// <summary>T6 — « regard de façade ».</summary>
        RegardFacade,
        /// <summary>T7, T12 — « boîte de branchement ».</summary>
        BoiteBranchement
    }

    /// <summary>Le mot écrit dans le rapport, confronté à celui du territoire.</summary>
    public enum VerdictMot
    {
        /// <summary>Territoire inconnu, ou rien d'écrit : rien à confronter.</summary>
        NonControlable,
        /// <summary>Le mot écrit est celui du règlement local.</summary>
        LeBonMot,
        /// <summary>Un autre synonyme du même ouvrage : hors vocabulaire local.</summary>
        MauvaisMot
    }

    /// <summary>
    /// Laquelle des deux échelles d'exclusivité s'applique aux quatre questions.
    /// </summary>
    public enum EchelleExclusivite
    {
        /// <summary>
        /// Celle de `questions_canoniques.md` (modèle T1) : une **absence** exclut les
        /// **deux** non-étanchéités, celle de l'ouvrage comme celle du dispositif.
        /// </summary>
        Canonique,
        /// <summary>
        /// Celle que l'onglet T12 réalise : l'exclusivité ne joue **qu'à l'intérieur de
        /// chaque côté** — absence de boîte contre boîte non étanche, absence de
        /// dispositif contre dispositif non étanche.
        /// </summary>
        ParCote
    }

    /// <summary>Verdict sur la cohérence des quatre réponses.</summary>
    public enum VerdictGrille
    {
        /// <summary>Rien de renseigné : aucune contradiction à chercher.</summary>
        NonControlable,
        /// <summary>Combinaison admise par l'échelle du territoire.</summary>
        Admissible,
        /// <summary>Un ouvrage déclaré absent est déclaré non étanche.</summary>
        AbsenceEtNonEtanche,
        /// <summary>L'ouvrage ET le dispositif déclarés non étanches tous les deux.</summary>
        DeuxNonEtanches
    }

    /// <summary>Ce que l'absence ou l'inaccessibilité de la boîte fait à l'essai à l'eau.</summary>
    public enum FaisabiliteEssai
    {
        /// <summary>Le compte ou l'accès n'est pas connu.</summary>
        NonControlable,
        /// <summary>Une boîte est là et accessible : la mise en charge a son point.</summary>
        Realisable,
        /// <summary>Aucune boîte : il n'y a pas de point de mise en charge.</summary>
        NonRealisableFauteDOuvrage,
        /// <summary>La boîte est là mais hors d'atteinte : essai non concluant.</summary>
        NonConcluantFauteDAcces
    }

    /// <summary>Un territoire de l'index, avec SON mot et SON article.</summary>
    public sealed class TerritoireBoite
    {
        /// <summary>Code AROD : T1..T12, CPS, VGP.</summary>
        public string Code;
        /// <summary>L'EPT compétent, tel que `arod-conventions/SKILL.md` le nomme.</summary>
        public string Ept;
        /// <summary>Le mot que ce règlement emploie pour l'ouvrage.</summary>
        public MotDuTerritoire Mot;
        /// <summary>Le mot de l'ouvrage APPARIÉ, celui des deux autres questions.</summary>
        public string MotDuDispositif;
        /// <summary>L'article du règlement local.</summary>
        public string Article;
        /// <summary>Son intitulé.</summary>
        public string Titre;
        /// <summary>Nombre de questions que ce territoire pose dans ce constat.</summary>
        public int NbQuestions;
    }

    /// <summary>Ce que le plan donne sur les boîtes de branchement.</summary>
    public sealed class BilanBoite
    {
        /// <summary>Ouvrages ponctuels du plan, toutes familles.</summary>
        public int Ouvrages;
        /// <summary>Les repères reconnus comme boîte de branchement.</summary>
        public List<string> Boites = new List<string>();
        /// <summary>Les noms rencontrés que le recogniseur ne reconnaît pas.</summary>
        public List<string> NonReconnus = new List<string>();
        /// <summary>Code du territoire, tel que l'opérateur l'a donné.</summary>
        public string Territoire;
    }

    /// <summary>
    /// **COTATION BOIte** — le contrôle de la boîte de branchement.
    ///
    /// ## Le même ouvrage, sous le nom que le territoire lui donne
    ///
    /// « Boîte de branchement » n'est pas un ouvrage de plus : c'est le mot de **T7 et
    /// T12** pour celui que `COTATION LIMite` et `COTATION BPE` traitent déjà.
    /// `constat_article_index.md` le dit en toutes lettres à sa ligne de synonymes du
    /// constat-type `regard_limite_propriete` : « regard de limite de propriété, regard de
    /// limite, rlp, **boîte de branchement**, regard de branchement, regard de façade,
    /// dispositif de limite ».
    ///
    /// Il n'y a donc **rien à recontrôler** — la quantité, la séparativité, le diamètre et
    /// le prix sont dans `BPE`, la présence et la position en aval dans `LIMite`. Ce qui
    /// manquait, et ce que ce mode apporte, c'est **le mot**. Les treize territoires de
    /// l'index en emploient quatre :
    ///
    /// | Mot | Territoires | Dispositif apparié |
    /// |---|---|---|
    /// | regard de limite de propriété | T1, T2, T10 | dispositif de limite de propriété |
    /// | regard de branchement | T4, T5, T8, T9, T11, CPS, VGP | dispositif de raccordement au réseau public |
    /// | regard de façade | T6 | dispositif de raccordement au réseau public |
    /// | boîte de branchement | T7, T12 | dispositif de raccordement au réseau public |
    ///
    /// Et ce n'est pas cosmétique : `marque_arod.json` tient une section
    /// `vocabulaire_a_respecter_dans_le_corps` dont les exemples critiques sont de cette
    /// nature exacte — « « regard de visite » (et non « regard d'inspection » ) ». Écrire
    /// « regard de limite de propriété » dans un rapport T7 est la même faute.
    ///
    /// ## Ce que ce mode a corrigé dans le code
    ///
    /// Le recogniseur partagé `CoupeRules.EstLimiteProp` — celui de `COUPE`, de `LIMite`
    /// et de `BPE` — ne connaissait **qu'un** des mots. Il ignorait « boîte de
    /// branchement » (2 territoires), « regard de branchement » (7), « regard de façade »
    /// (1), « regard de limite » (la liste de synonymes), le **repère métier `Brchmt`** et
    /// l'**étiquette MTEXT « B.P.E. »** du gabarit — ces deux derniers marqués ✅ VÉRIFIÉ
    /// par `logique_metier_plan_arod.md` §2.4. Un plan T7 dont la boîte porte le mot de
    /// son règlement n'était **pas comptée**, donc `LIMite` la déclarait absente et `BPE`
    /// jugeait un compte faux. C'est corrigé, et le banc en porte les six témoins.
    ///
    /// ## Les quatre questions, et deux échelles d'exclusivité qui divergent
    ///
    /// Chacun des treize territoires pose les mêmes quatre questions : absence de
    /// l'ouvrage, absence du dispositif, ouvrage non étanche, dispositif non étanche.
    /// Mais les deux seules sources qui documentent leurs **exclusivités** ne disent pas
    /// la même chose, et il faut le dire :
    ///
    /// - `questions_canoniques.md` (modèle T1) : Q017 « absence de regard » porte
    ///   `excl = Q008,Q015,Q016` et Q018 « absence de dispositif » la même chose. Une
    ///   absence exclut donc les **deux** non-étanchéités.
    /// - L'en-tête de `dossiers_complets_T12.js` : « Q010 et Q012 s'excluent (absence de
    ///   boîte de branchement contre boîte non étanche), **Q011 et Q013 de même côté**
    ///   dispositif de raccordement ». L'exclusivité ne joue qu'**à l'intérieur de chaque
    ///   côté**.
    ///
    /// La différence est réelle : sous l'échelle canonique, « il n'y a pas de boîte, et le
    /// dispositif qui la remplace n'est pas étanche » est **indéclarable**. Sous celle de
    /// T12, elle se déclare. Les deux échelles sont donc implémentées et nommées, et c'est
    /// le territoire qui choisit — T12 la sienne, les douze autres la canonique, parce que
    /// `questions_canoniques.md` prescrit de garder la colonne M en transposant. Pour les
    /// onze territoires dont l'onglet n'est pas documenté ici, c'est une **présomption**,
    /// pas un relevé.
    ///
    /// Une chose est commune aux deux : les deux **absences** peuvent coexister (plus rien
    /// en limite), et les deux **non-étanchéités** ne peuvent pas sous l'échelle canonique
    /// (Q015 et Q016 s'excluent) alors qu'elles peuvent sous celle de T12. C'est
    /// l'asymétrie que <see cref="LaGrilleEstAsymetrique"/> énonce.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class BoiteBranchementRules
    {
        /// <summary>
        /// Les quatorze codes AROD. `intercommunalites.json` le pose : « Le code AROD
        /// (T1..T12, CPS, VGP) d'un territoire correspond a l'EPT competent en
        /// assainissement », et `arod-conventions/SKILL.md` en tient la table.
        /// </summary>
        public const int NbTerritoiresAuTotal = 14;

        /// <summary>
        /// Les treize territoires de l'index, chacun avec SON mot et SON article. Relevés
        /// un par un dans `constat_article_index.json`, constat `regard_limite_propriete`.
        /// T3 n'y est pas — voir <see cref="T3EstDansUnBrouillon"/>.
        /// </summary>
        public static readonly ReadOnlyCollection<TerritoireBoite> Territoires =
            new ReadOnlyCollection<TerritoireBoite>(new List<TerritoireBoite>
            {
                new TerritoireBoite { Code = "T1", Ept = "Paris (Ville de Paris)",
                    Mot = MotDuTerritoire.RegardLimitePropriete,
                    MotDuDispositif = "dispositif de limite de propriete",
                    Article = "ARTICLE 4.2.2.",
                    Titre = "REGARD DE LIMITE DE PROPRIETE ETANCHE", NbQuestions = 6 },
                new TerritoireBoite { Code = "T2", Ept = "Vallee Sud Grand Paris",
                    Mot = MotDuTerritoire.RegardLimitePropriete,
                    MotDuDispositif = "dispositif de limite de propriete",
                    Article = "ARTICLE 21 (ou ARTICLE 46)",
                    Titre = "REGARD DE LIMITE DE PROPRIETE", NbQuestions = 6 },
                new TerritoireBoite { Code = "T4", Ept = "Paris Ouest La Defense",
                    Mot = MotDuTerritoire.RegardBranchement,
                    MotDuDispositif = "dispositif de raccordement au reseau public",
                    Article = "ARTICLE 6",
                    Titre = "DEFINITION DU BRANCHEMENT", NbQuestions = 4 },
                new TerritoireBoite { Code = "T5", Ept = "Boucle Nord de Seine",
                    Mot = MotDuTerritoire.RegardBranchement,
                    MotDuDispositif = "dispositif de raccordement au reseau public",
                    Article = "ART 1.5",
                    Titre = "DESCRIPTION ET PROPRIETE DU BRANCHEMENT", NbQuestions = 4 },
                new TerritoireBoite { Code = "T6", Ept = "Plaine Commune",
                    Mot = MotDuTerritoire.RegardFacade,
                    MotDuDispositif = "dispositif de raccordement au reseau public",
                    Article = "ARTICLE 34",
                    Titre = "DESCRIPTION ET PROPRIETE DU BRANCHEMENT", NbQuestions = 4 },
                new TerritoireBoite { Code = "T7", Ept = "Paris Terres d'Envol",
                    Mot = MotDuTerritoire.BoiteBranchement,
                    MotDuDispositif = "dispositif de raccordement au reseau public",
                    Article = "ARTICLE 41",
                    Titre = "DESCRIPTION ET PROPRIETE DU BRANCHEMENT", NbQuestions = 4 },
                new TerritoireBoite { Code = "T8", Ept = "Est Ensemble",
                    Mot = MotDuTerritoire.RegardBranchement,
                    MotDuDispositif = "dispositif de raccordement au reseau public",
                    Article = "ARTICLE 35",
                    Titre = "DESCRIPTION ET PROPRIETE DU BRANCHEMENT", NbQuestions = 4 },
                new TerritoireBoite { Code = "T9", Ept = "Grand Paris Grand Est",
                    Mot = MotDuTerritoire.RegardBranchement,
                    MotDuDispositif = "dispositif de raccordement au reseau public",
                    Article = "ARTICLE 39",
                    Titre = "DESCRIPTION ET PROPRIETE DU BRANCHEMENT", NbQuestions = 4 },
                new TerritoireBoite { Code = "T10", Ept = "Paris Est Marne et Bois",
                    Mot = MotDuTerritoire.RegardLimitePropriete,
                    MotDuDispositif = "dispositif de limite de propriete",
                    Article = "ARTICLE 9.1 (ou ARTICLE 9, ARTICLE 9.3)",
                    Titre = "REGARD DE LIMITE DE PROPRIETE", NbQuestions = 7 },
                new TerritoireBoite { Code = "T11", Ept = "Grand Paris Sud Est Avenir",
                    Mot = MotDuTerritoire.RegardBranchement,
                    MotDuDispositif = "dispositif de raccordement au reseau public",
                    Article = "ARTICLE 18",
                    Titre = "DEFINITION DU BRANCHEMENT", NbQuestions = 4 },
                new TerritoireBoite { Code = "T12", Ept = "Grand-Orly Seine Bievre",
                    Mot = MotDuTerritoire.BoiteBranchement,
                    MotDuDispositif = "dispositif de raccordement au reseau public",
                    Article = "ARTICLE 7.1 (ou ARTICLE 12)",
                    Titre = "ELEMENTS CONSTITUTIFS D'UN BRANCHEMENT", NbQuestions = 5 },
                new TerritoireBoite { Code = "CPS", Ept = "Communaute Paris-Saclay",
                    Mot = MotDuTerritoire.RegardBranchement,
                    MotDuDispositif = "dispositif de raccordement au reseau public",
                    Article = "ARTICLE 5",
                    Titre = "DEFINITION DU BRANCHEMENT PARTICULIER", NbQuestions = 4 },
                new TerritoireBoite { Code = "VGP", Ept = "Versailles Grand Parc",
                    Mot = MotDuTerritoire.RegardBranchement,
                    MotDuDispositif = "dispositif de raccordement au reseau public",
                    Article = "ARTICLE 9",
                    Titre = "DEFINITION ET DESCRIPTION DU BRANCHEMENT", NbQuestions = 5 }
            });

        /// <summary>
        /// Les sept désignations de CET ouvrage que le recogniseur doit attraper : les
        /// quatre mots des règlements, le synonyme court, le repère métier du gabarit et
        /// son étiquette MTEXT ponctuée. Six manquaient avant ce mode.
        /// </summary>
        public static readonly ReadOnlyCollection<string> NomsDeLOuvrage =
            new ReadOnlyCollection<string>(new List<string>
            {
                "regard de limite de propriete",
                "regard de limite",
                "regard de branchement",
                "regard de facade",
                "boite de branchement",
                "Brchmt",
                "B.P.E."
            });

        private const string Separateur = "·";
        private const int MaxVus = 6;

        /// <summary>Nombre de territoires que l'index couvre pour ce constat.</summary>
        public static int NbDansLIndex() { return Territoires.Count; }

        /// <summary>
        /// Combien de territoires manquent à l'index : quatorze au total, treize dedans.
        /// Recalculé, pour qu'un ajout ne laisse pas un chiffre faux dans les textes.
        /// </summary>
        public static int NbHorsIndex()
        {
            return NbTerritoiresAuTotal - Territoires.Count;
        }

        /// <summary>Le territoire de ce code, ou null s'il est hors index.</summary>
        public static TerritoireBoite Trouver(string code)
        {
            string c = (code ?? string.Empty).Trim();
            if (c.Length == 0) return null;
            foreach (TerritoireBoite t in Territoires)
            {
                if (string.Equals(t.Code, c, StringComparison.OrdinalIgnoreCase)) return t;
            }
            return null;
        }

        /// <summary>Le mot de ce territoire, Indetermine s'il est hors index.</summary>
        public static MotDuTerritoire Mot(string code)
        {
            TerritoireBoite t = Trouver(code);
            return t == null ? MotDuTerritoire.Indetermine : t.Mot;
        }

        /// <summary>Le mot, en clair et sans accent.</summary>
        public static string NomDuMot(MotDuTerritoire mot)
        {
            switch (mot)
            {
                case MotDuTerritoire.RegardLimitePropriete:
                    return "regard de limite de propriete";
                case MotDuTerritoire.RegardBranchement: return "regard de branchement";
                case MotDuTerritoire.RegardFacade: return "regard de facade";
                case MotDuTerritoire.BoiteBranchement: return "boite de branchement";
                default: return "mot du territoire non determine";
            }
        }

        /// <summary>
        /// Combien de territoires emploient ce mot. Compté, jamais écrit en dur.
        /// </summary>
        public static int CombienDisent(MotDuTerritoire mot)
        {
            int n = 0;
            foreach (TerritoireBoite t in Territoires) if (t.Mot == mot) n++;
            return n;
        }

        /// <summary>
        /// Les codes des territoires qui emploient ce mot, dans l'ordre de l'index.
        /// </summary>
        public static List<string> QuiDisent(MotDuTerritoire mot)
        {
            List<string> l = new List<string>();
            foreach (TerritoireBoite t in Territoires) if (t.Mot == mot) l.Add(t.Code);
            return l;
        }

        /// <summary>
        /// Le mot écrit dans le rapport est-il celui du règlement local ? La comparaison
        /// est faite sur le mot CANONIQUE que le texte contient, pas sur sa casse : un
        /// rapport T7 qui écrit « regard de branchement » reçoit MauvaisMot, parce que le
        /// mot de T7 est « boite de branchement ».
        /// </summary>
        public static VerdictMot JugerMot(string code, string motEcrit)
        {
            TerritoireBoite t = Trouver(code);
            string m = (motEcrit ?? string.Empty).Trim();
            if (t == null || m.Length == 0) return VerdictMot.NonControlable;
            MotDuTerritoire lu = MotLu(m);
            if (lu == MotDuTerritoire.Indetermine) return VerdictMot.NonControlable;
            return lu == t.Mot ? VerdictMot.LeBonMot : VerdictMot.MauvaisMot;
        }

        /// <summary>
        /// Quel des quatre mots ce texte emploie-t-il ? « limite de propriete » est testé
        /// AVANT « regard de limite », sinon le mot long serait lu comme le court.
        /// </summary>
        public static MotDuTerritoire MotLu(string texte)
        {
            string s = (texte ?? string.Empty).Trim().ToLowerInvariant();
            if (s.Length == 0) return MotDuTerritoire.Indetermine;
            s = SansAccent(s);
            if (s.Contains("limite de propriete")) return MotDuTerritoire.RegardLimitePropriete;
            if (s.Contains("boite de branchement")) return MotDuTerritoire.BoiteBranchement;
            if (s.Contains("regard de facade")) return MotDuTerritoire.RegardFacade;
            if (s.Contains("regard de branchement")) return MotDuTerritoire.RegardBranchement;
            if (s.Contains("regard de limite")) return MotDuTerritoire.RegardLimitePropriete;
            return MotDuTerritoire.Indetermine;
        }

        /// <summary>
        /// Les lettres accentuées que les règlements emploient dans ces mots, ramenées à
        /// leur base. Seules celles-là : ce n'est pas un translitérateur général.
        /// </summary>
        public static string SansAccent(string texte)
        {
            if (string.IsNullOrEmpty(texte)) return texte ?? string.Empty;
            char[] c = texte.ToCharArray();
            for (int i = 0; i < c.Length; i++)
            {
                switch (c[i])
                {
                    case 'é': case 'è': case 'ê': case 'ë': c[i] = 'e'; break;
                    case 'î': case 'ï': c[i] = 'i'; break;
                    case 'ç': c[i] = 'c'; break;
                    case 'à': case 'â': c[i] = 'a'; break;
                    case 'ô': case 'ö': c[i] = 'o'; break;
                    case 'û': case 'ù': case 'ü': c[i] = 'u'; break;
                }
            }
            return new string(c);
        }

        /// <summary>
        /// Laquelle des deux échelles d'exclusivité s'applique à ce territoire. T12 a la
        /// sienne, relevée dans l'en-tête de ses dossiers ; pour les douze autres c'est la
        /// canonique, par PRÉSOMPTION — `questions_canoniques.md` prescrit de garder la
        /// colonne M en transposant, mais leurs onglets ne sont pas documentés ici.
        /// </summary>
        public static EchelleExclusivite EchelleDuTerritoire(string code)
        {
            string c = (code ?? string.Empty).Trim();
            return string.Equals(c, "T12", StringComparison.OrdinalIgnoreCase)
                ? EchelleExclusivite.ParCote : EchelleExclusivite.Canonique;
        }

        /// <summary>
        /// Les quatre réponses sont-elles compatibles avec l'échelle du territoire ?
        ///
        /// Sous les DEUX échelles : un ouvrage déclaré absent ne peut pas être déclaré non
        /// étanche de son propre côté. Sous la canonique SEULEMENT : une absence exclut
        /// aussi la non-étanchéité de l'AUTRE côté, et les deux non-étanchéités
        /// s'excluent entre elles.
        /// </summary>
        public static VerdictGrille JugerGrille(bool absenceOuvrage, bool absenceDispositif,
                                                bool ouvrageNonEtanche,
                                                bool dispositifNonEtanche,
                                                EchelleExclusivite echelle)
        {
            if (!absenceOuvrage && !absenceDispositif
                && !ouvrageNonEtanche && !dispositifNonEtanche)
                return VerdictGrille.NonControlable;

            // Commun aux deux echelles : chacun de son cote.
            if (absenceOuvrage && ouvrageNonEtanche) return VerdictGrille.AbsenceEtNonEtanche;
            if (absenceDispositif && dispositifNonEtanche)
                return VerdictGrille.AbsenceEtNonEtanche;

            if (echelle == EchelleExclusivite.Canonique)
            {
                // L'absence croise l'autre cote, et les deux fuites s'excluent.
                if (absenceOuvrage && dispositifNonEtanche)
                    return VerdictGrille.AbsenceEtNonEtanche;
                if (absenceDispositif && ouvrageNonEtanche)
                    return VerdictGrille.AbsenceEtNonEtanche;
                if (ouvrageNonEtanche && dispositifNonEtanche)
                    return VerdictGrille.DeuxNonEtanches;
            }
            return VerdictGrille.Admissible;
        }

        /// <summary>Le nom du verdict de grille.</summary>
        public static string NomVerdictGrille(VerdictGrille v)
        {
            switch (v)
            {
                case VerdictGrille.Admissible: return "combinaison admise";
                case VerdictGrille.AbsenceEtNonEtanche:
                    return "ABSENCE ET NON-ETANCHEITE ensemble";
                case VerdictGrille.DeuxNonEtanches:
                    return "LES DEUX NON ETANCHES ensemble";
                default: return "aucune reponse : rien a confronter";
            }
        }

        /// <summary>Pourquoi cette combinaison est refusée, et par quelle source.</summary>
        public static string Explication(VerdictGrille v, EchelleExclusivite echelle)
        {
            string ou = echelle == EchelleExclusivite.ParCote
                ? "l'echelle de T12 (en-tete de ses dossiers)"
                : "l'echelle canonique (questions_canoniques.md, modele T1)";
            switch (v)
            {
                case VerdictGrille.AbsenceEtNonEtanche:
                    return "REFUSE par " + ou + " : ce qui est declare ABSENT ne peut pas"
                         + " etre declare NON ETANCHE. Sous l'echelle canonique la regle"
                         + " va plus loin -- une absence exclut aussi la non-etancheite de"
                         + " l'AUTRE cote --, et c'est la que les deux sources divergent.";
                case VerdictGrille.DeuxNonEtanches:
                    return "REFUSE par l'echelle canonique seule : Q015 et Q016 portent"
                         + " chacune l'autre en exclusivite, donc le regard ET le"
                         + " dispositif ne peuvent pas etre declares non etanches"
                         + " ensemble. Sous l'echelle de T12, cette combinaison PASSE :"
                         + " l'exclusivite n'y joue qu'a l'interieur de chaque cote.";
                case VerdictGrille.Admissible:
                    return "Admise par " + ou + ". Les deux ABSENCES peuvent coexister"
                         + " sous les deux echelles : Q017 et Q018 ne se portent pas en"
                         + " exclusivite, et c'est le cas ou il n'y a plus rien en limite.";
                default:
                    return "Les quatre reponses sont a Non : aucune contradiction a"
                         + " chercher. La grille ne juge pas l'ouvrage, elle juge la"
                         + " COHERENCE de ce qui est declare sur lui.";
            }
        }

        /// <summary>
        /// Ce que le compte des boîtes fait à l'essai à l'eau. Le lien n'est pas déduit :
        /// `scenarios.js` porte un scénario T2 dont la seule réponse réglementaire est
        /// Q017 = Oui (absence de regard de limite de propriété) et dont l'essai à l'eau
        /// porte « Test non réalisable », motif « l'installation d'un regard de visite en
        /// limite de propriété permettant la mise en charge du réseau ».
        /// </summary>
        public static FaisabiliteEssai Faisabilite(int nombreBoites, bool accesConnu,
                                                   bool accessible)
        {
            if (nombreBoites < 0) return FaisabiliteEssai.NonControlable;
            if (nombreBoites == 0) return FaisabiliteEssai.NonRealisableFauteDOuvrage;
            if (!accesConnu) return FaisabiliteEssai.NonControlable;
            return accessible ? FaisabiliteEssai.Realisable
                              : FaisabiliteEssai.NonConcluantFauteDAcces;
        }

        /// <summary>Ce que l'essai devient, dans les mots de la maison.</summary>
        public static string NomFaisabilite(FaisabiliteEssai f)
        {
            switch (f)
            {
                case FaisabiliteEssai.Realisable:
                    return "la mise en charge a son point d'appui";
                case FaisabiliteEssai.NonRealisableFauteDOuvrage:
                    return "Test non realisable";
                case FaisabiliteEssai.NonConcluantFauteDAcces:
                    return "essai non concluant, motif acces";
                default: return "faisabilite non controlable";
            }
        }

        /// <summary>
        /// Le motif que la maison écrit quand la boîte manque, repris mot pour mot de
        /// `scenarios.js` -- il nomme le travail à faire, pas le defaut constate.
        /// </summary>
        public const string MotifNonRealisable =
            "l'installation d'un regard de visite en limite de propriete permettant la"
            + " mise en charge du reseau";

        /// <summary>
        /// Le prix du poste, délégué : c'est le MEME ouvrage, donc le meme bordereau.
        /// </summary>
        public static double PrixDevisEuro(double revientEuro)
        {
            return RegardBranchementRules.PrixDevisEuro(revientEuro);
        }

        /// <summary>
        /// Les sept noms, les quatre mots et les treize territoires -- recomptés, pas
        /// écrits en dur.
        /// </summary>
        public static string SeptNomsUnOuvrage()
        {
            return "SEPT NOMS POUR UN SEUL OUVRAGE. « Boite de branchement » n'est pas un"
                 + " ouvrage de plus : c'est le mot de "
                 + CombienDisent(MotDuTerritoire.BoiteBranchement)
                       .ToString(CultureInfo.InvariantCulture)
                 + " territoires -- "
                 + string.Join(", ", QuiDisent(MotDuTerritoire.BoiteBranchement).ToArray())
                 + " -- pour celui que COTATION LIMite et COTATION BPE traitent deja."
                 + " constat_article_index.md le dit a sa ligne de synonymes du"
                 + " constat-type regard_limite_propriete. Les "
                 + NbDansLIndex().ToString(CultureInfo.InvariantCulture)
                 + " territoires de l'index emploient QUATRE mots : « regard de limite de"
                 + " propriete » ("
                 + CombienDisent(MotDuTerritoire.RegardLimitePropriete)
                       .ToString(CultureInfo.InvariantCulture)
                 + "), « regard de branchement » ("
                 + CombienDisent(MotDuTerritoire.RegardBranchement)
                       .ToString(CultureInfo.InvariantCulture)
                 + "), « regard de facade » ("
                 + CombienDisent(MotDuTerritoire.RegardFacade)
                       .ToString(CultureInfo.InvariantCulture)
                 + "), « boite de branchement » ("
                 + CombienDisent(MotDuTerritoire.BoiteBranchement)
                       .ToString(CultureInfo.InvariantCulture)
                 + "). Il n'y a donc RIEN a recontroler ici : ce mode apporte LE MOT.";
        }

        /// <summary>
        /// La correction que ce mode a faite dans le code, et ce qu'elle valait.
        /// </summary>
        public static string LeRecogniseurEnIgnoraitSix()
        {
            return "CORRIGE PAR CE MODE : le recogniseur partage"
                 + " CoupeRules.EstLimiteProp -- celui de COUPE, de LIMite et de BPE --"
                 + " ne connaissait qu'UN des "
                 + NomsDeLOuvrage.Count.ToString(CultureInfo.InvariantCulture)
                 + " noms de cet ouvrage. Il ignorait « boite de branchement » (le mot de "
                 + CombienDisent(MotDuTerritoire.BoiteBranchement)
                       .ToString(CultureInfo.InvariantCulture)
                 + " territoires), « regard de branchement » ("
                 + CombienDisent(MotDuTerritoire.RegardBranchement)
                       .ToString(CultureInfo.InvariantCulture)
                 + "), « regard de facade » ("
                 + CombienDisent(MotDuTerritoire.RegardFacade)
                       .ToString(CultureInfo.InvariantCulture)
                 + "), « regard de limite » de la liste de synonymes, le repere metier"
                 + " « Brchmt » et l'etiquette MTEXT « B.P.E. » du gabarit -- ces deux"
                 + " derniers marques VERIFIE par logique_metier_plan_arod.md S2.4, le"
                 + " second echappant a « ^BPE » a cause de ses points. Ce que ca coutait"
                 + " n'est pas cosmetique : un plan T7 dont la boite porte le mot de son"
                 + " reglement n'etait PAS COMPTEE, donc LIMite la declarait absente et"
                 + " BPE jugeait un compte faux. Le banc en porte les six temoins.";
        }

        /// <summary>
        /// Pourquoi « Égout » n'est pas entré dans le recogniseur avec « Brchmt ».
        /// </summary>
        public const string PourquoiPasEgout =
            "« EGOUT » N'EST PAS ENTRE DANS LE RECOGNISEUR, ET C'EST UN CHOIX."
            + " logique_metier_plan_arod.md S2.4 donne au BPE « repere metier Brchmt /"
            + " Egout », donc les deux. Mais « Egout » figure aussi dans la liste generale"
            + " des reperes du meme fichier, a cote de « Amont » et « Aval » : c'est le"
            + " marqueur de FIN DE PARCOURS. Le reconnaitre ferait compter une boite de"
            + " branchement a chaque branche qui atteint l'egout -- et ce compte est"
            + " precisement ce que LIMite et BPE jugent. Un faux positif y coute plus"
            + " cher qu'un faux negatif, donc seul « Brchmt » entre. Le « dispositif de"
            + " limite » de la liste de synonymes reste dehors pour une autre raison : ce"
            + " n'est pas un autre nom de la boite, c'est l'ouvrage APPARIE que les"
            + " treize territoires lui opposent dans leurs quatre questions.";

        /// <summary>
        /// T3 : non couvert par l'index, mais son article est connu et en brouillon.
        /// </summary>
        public static string T3EstDansUnBrouillon()
        {
            return "LE TERRITOIRE QUI MANQUE A L'INDEX N'EST PAS UN TROU, C'EST UN"
                 + " BROUILLON. L'index couvre "
                 + NbDansLIndex().ToString(CultureInfo.InvariantCulture)
                 + " territoires sur "
                 + NbTerritoiresAuTotal.ToString(CultureInfo.InvariantCulture)
                 + " -- il en manque "
                 + NbHorsIndex().ToString(CultureInfo.InvariantCulture)
                 + " : T3, Grand Paris Seine Ouest. Son avertissement dit « un territoire"
                 + " absent d'un constat = non couvert », donc un rapport T3 n'aurait pas"
                 + " d'article a citer. Or l'article EXISTE et il est releve :"
                 + " maj_classeur_T3_T5.md du 21/05/2026 mappe Q015-Q019 -- les cinq"
                 + " questions de cet ouvrage -- sur ART. 6 GPSO, « Definition et"
                 + " patrimonialite du branchement », avec les memes cles que T1. Mais cet"
                 + " onglet porte un bandeau « BROUILLON A VALIDER » dans une COPIE DE"
                 + " TRAVAIL du classeur, l'original etant verifie non modifie (SHA256"
                 + " inchange), et la derniere action a faire y est ecrite noir sur blanc :"
                 + " « Une fois valide, fusionner les onglets T3 et T5 corriges dans le"
                 + " classeur maitre original ». L'index derive du maitre ; voila pourquoi"
                 + " il ne voit pas T3. A citer comme brouillon, jamais comme article"
                 + " acquis.";
        }

        /// <summary>L'asymétrie de la grille, et ce qu'elle rend indéclarable.</summary>
        public const string LaGrilleEstAsymetrique =
            "LA GRILLE EST ASYMETRIQUE, ET L'ASYMETRIE N'EST PAS LA MEME SELON LA SOURCE."
            + " Les deux ABSENCES peuvent coexister : Q017 et Q018 ne se portent pas en"
            + " exclusivite, et c'est le cas ou il n'y a plus rien en limite. Les deux"
            + " NON-ETANCHEITES, elles, s'excluent sous l'echelle canonique (Q015 porte"
            + " Q016 et Q016 porte Q015) : « le regard fuit ET le dispositif fuit » est"
            + " indeclarable. Et sous la canonique une absence exclut la non-etancheite de"
            + " l'AUTRE cote, donc « il n'y a pas de boite, et le dispositif qui la"
            + " remplace n'est pas etanche » est indeclarable aussi -- alors que l'onglet"
            + " T12 l'admet. C'est une divergence entre deux sources du referentiel, pas"
            + " un choix de ce mode : les deux echelles sont implementees et nommees, et"
            + " pour les onze territoires dont l'onglet n'est pas documente, la canonique"
            + " est une PRESOMPTION.";

        /// <summary>
        /// Les cinq entrées du palettier qui dessinent la même chose.
        /// </summary>
        public const string CinqSymbolesUneGeometrie =
            "CINQ ENTREES DU PALETTIER, UNE SEULE GEOMETRIE. arod-symboles-trame.js offre"
            + " « Boite de branchement Ø75 », « Ø100 », « Ø125 », « Ø150 » dans"
            + " ouvrages_par_diametre, plus « Boite de branchement (BPE) » dans les"
            + " symboles isoles. Les cinq portent le MEME blockName « BPE », la meme bbox"
            + " 1,10 x 2,00 m et -- verifie caractere par caractere -- le MEME svgPath : le"
            + " diametre du libelle n'est pas celui de la boite, c'est la case de diametre"
            + " de CANALISATION dans laquelle le symbole est offert. Les quatre « Regard"
            + " Ø75 » a « Ø150 » de ces memes cases sont dans le meme cas, tous sur le bloc"
            + " « Regard 30x30 ». A ne pas lire comme une gamme de boites : il n'y a pas de"
            + " boite Ø75, et une boite Ø75 serait d'ailleurs sous le mini de 160 mm que"
            + " RegardBranchementRules fait respecter en EU.";

        /// <summary>
        /// L'essai à l'eau : une mesure, deux exemples, aucun seuil.
        /// </summary>
        public const string LEssaiSansSeuil =
            "L'ESSAI A L'EAU SE MESURE ICI EN DEPERDITION, ET N'A AUCUN SEUIL ECRIT."
            + " conclusions_style.md, exemple 4, donne la mesure et les deux verdicts dans"
            + " la meme phrase : « environ 15 cm de deperdition en 10 minutes (reseau non"
            + " etanche) » et « tres faible deperdition (reseau etanche) ». Une hauteur, une"
            + " duree, un verdict -- et pas de frontiere entre les deux. Aucune valeur n'en"
            + " est devinee, pour la raison que EssaisRules.ProtocoleNonSpecifie donne"
            + " deja : le protocole releve de la NF EN 1610, que le referentiel nomme deux"
            + " fois et ne developpe jamais, et qui est payante. Ce que ce mode peut dire"
            + " de l'essai, c'est donc s'il a un POINT D'APPUI, pas s'il est concluant.";

        /// <summary>
        /// T10 demande une cote que le gabarit ne porte pas -- la meme que TAMpon.
        /// </summary>
        public const string LaPartieBasseExigeUneCote =
            "T10 POSE UNE QUESTION QUE LE PLAN NE PEUT PAS TRANCHER, ET C'EST ENCORE LA"
            + " COTE MANQUANTE. Parmi ses sept questions, T10 demande « Raccordement sur"
            + " les boites de branchement HORS PARTIE BASSE ? » : un raccordement doit"
            + " arriver en partie basse de la boite, ce qui se juge sur un fil d'eau"
            + " d'arrivee contre un fil d'eau de fond. Or c'est exactement ce que"
            + " TamponRules a etabli : aucun attribut de bloc ne porte de cote, et le"
            + " gabarit n'a pour le tampon que trois attributs dont aucun n'est un fil"
            + " d'eau. La question est donc hors controle pour la meme raison unique que"
            + " les limites deja dites de COTATION SOL et de COTATION CANiveau. T10 demande"
            + " aussi « Absence de separation EU/EP dans le RLP ? » et T12 « Boite de"
            + " branchement mixte (EU+EP) ? » : celles-la, COTATION BPE les tranche deja"
            + " par la separativite des canaux qui arrivent.";

        /// <summary>
        /// Les deux inexactitudes de ce mode que `COTATION DISpositif` a corrigées.
        /// </summary>
        public const string CorrigeParDispositif =
            "CORRIGE PAR COTATION DISpositif, SUR DEUX POINTS. (1) Ce mode posait ses"
            + " quatre questions avec le nom LONG du dispositif des deux cotes, alors que"
            + " le referentiel change de longueur selon la question : « absence de"
            + " dispositif de raccordement AU RESEAU PUBLIC ? » mais « dispositif de"
            + " raccordement non etanche ? ». Les libelles exacts sont desormais lus chez"
            + " DispositifRaccordementRules, un par territoire. (2) Plus grave : ce mode"
            + " posait les deux questions d'etancheite a TOUS les territoires, or T10 n'en"
            + " pose AUCUNE dans ce constat -- ni sur l'ouvrage ni sur le dispositif. Il"
            + " les remplace par quatre questions de fonctionnement. Les deux questions"
            + " sont maintenant SAUTEES quand le territoire ne les pose pas, au lieu"
            + " d'etre posees a vide.";

        /// <summary>Ce que ce mode ne contrôle pas, et ou c'est controle.</summary>
        public const string HorsControle =
            "HORS CONTROLE ICI, ET CE N'EST PAS UN MANQUE : la quantite attendue contre le"
            + " reseau public, la separativite, le diametre mini et le prix du poste sont"
            + " dans COTATION BPE, qui demande le type de branchement et le type de reseau"
            + " public pour les trancher. La presence et la position en aval sont dans"
            + " COTATION LIMite. Ce mode ne les refait pas : il nomme l'ouvrage comme son"
            + " territoire le nomme, verifie la coherence des quatre reponses, et dit ce"
            + " que l'absence de boite fait a l'essai a l'eau.";

        /// <summary>Pourquoi ce mode ne dessine rien.</summary>
        public const string PourquoiAucunDessin =
            "AUCUN DESSIN. Un mot n'est pas une cote : le bon terme va dans le RAPPORT, pas"
            + " sur le plan, et le plan porte deja l'ouvrage. Ce mode lit, confronte et"
            + " dit. La seule trace qu'il laisse est dans le code : le recogniseur"
            + " reconnait maintenant les sept noms.";

        /// <summary>Le compte des boîtes lues, avec leurs repères.</summary>
        public static string Bilan(BilanBoite bilan)
        {
            if (bilan == null) return "Aucun bilan.";
            string s = bilan.Boites.Count.ToString(CultureInfo.InvariantCulture)
                     + " boite(s) de branchement sur "
                     + bilan.Ouvrages.ToString(CultureInfo.InvariantCulture)
                     + " ouvrage(s)";
            if (bilan.Boites.Count > 0)
            {
                s += " : " + Liste(bilan.Boites);
            }
            if (bilan.NonReconnus.Count > 0)
            {
                s += " " + Separateur + " "
                   + bilan.NonReconnus.Count.ToString(CultureInfo.InvariantCulture)
                   + " nom(s) non reconnu(s) : " + Liste(bilan.NonReconnus);
            }
            return s;
        }

        /// <summary>
        /// Les noms de cette liste que le recogniseur partage ne reconnait PAS. Vide
        /// attendu sur <see cref="NomsDeLOuvrage"/> : c'est le temoin de la correction.
        /// </summary>
        public static List<string> NonReconnus(IEnumerable<string> noms)
        {
            List<string> l = new List<string>();
            if (noms == null) return l;
            foreach (string n in noms)
            {
                if (string.IsNullOrEmpty((n ?? string.Empty).Trim())) continue;
                if (!LimiteProprieteRules.EstLimite(n, n)) l.Add(n);
            }
            return l;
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
