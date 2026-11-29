using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using AutoCADExtensions.Modules.Batiment;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// Le point de référence que la question nomme. Les treize territoires ne nomment
    /// pas le même.
    /// </summary>
    public enum ReferenceDuContrebas
    {
        /// <summary>Le libellé ne nomme aucune des trois références connues.</summary>
        Indeterminee,
        /// <summary>« en contrebas de l'égout » — neuf territoires.</summary>
        Egout,
        /// <summary>« en contrebas du collecteur » — CPS et VGP.</summary>
        Collecteur,
        /// <summary>« en contrebas de la voirie » — T8 et T9, et ce n'est PAS la même
        /// mesure. Voir <see cref="PourquoiLaVoirieEstAutreChose"/>.</summary>
        Voirie
    }

    /// <summary>Le fil d'eau EU, face au fil d'eau de la conduite publique.</summary>
    public enum VerdictContrebas
    {
        /// <summary>Une des deux profondeurs manque : rien n'est affirmé.</summary>
        NonControlable,
        /// <summary>Le fil d'eau EU est PLUS BAS : l'écoulement gravitaire ne passe pas.</summary>
        EnContrebas,
        /// <summary>Il est plus haut : le gravitaire est possible.</summary>
        AuDessus,
        /// <summary>Égalité à la résolution de lecture près : la pente serait nulle.</summary>
        AuMemeNiveau
    }

    /// <summary>
    /// La question de T8 et T9 — l'installation est-elle sous la voirie ? Elle se lit
    /// à l'ÉTAGE, pas au fil d'eau.
    /// </summary>
    public enum VerdictVoirie
    {
        /// <summary>Aucun étage reconnu : le nom ne dit pas le niveau.</summary>
        NonControlable,
        /// <summary>Niveau négatif — sous-sol : l'installation est sous la voirie.</summary>
        SousLaVoirie,
        /// <summary>Niveau nul ou positif.</summary>
        AuDessusDeLaVoirie
    }

    /// <summary>Un territoire, sa question et l'article qui la porte.</summary>
    public sealed class TerritoireContrebas
    {
        public string Code;
        /// <summary>L'article, verbatim — T2 en cite DEUX.</summary>
        public string Article;
        /// <summary>Le titre de l'article, verbatim.</summary>
        public string Titre;
        /// <summary>Le chapitre, verbatim.</summary>
        public string Chapitre;
        /// <summary>Le libellé de la question, verbatim.</summary>
        public string Libelle;
        /// <summary>La référence que ce libellé nomme.</summary>
        public ReferenceDuContrebas Reference;
    }

    /// <summary>Ce que le mode a mesuré sur un parcours.</summary>
    public sealed class BilanContrebas
    {
        public string RepereEu;
        public string RepereReference;
        /// <summary>Profondeur du fil d'eau EU (m), ou NaN.</summary>
        public double ProfondeurEu = double.NaN;
        /// <summary>Profondeur du fil d'eau de la conduite publique (m), ou NaN.</summary>
        public double ProfondeurReference = double.NaN;
        public VerdictContrebas Verdict = VerdictContrebas.NonControlable;
        /// <summary>Le territoire déclaré, ou null.</summary>
        public TerritoireContrebas Territoire;
    }

    /// <summary>
    /// **EU en contrebas de l'égout** — `COTATION CONtrebas`.
    ///
    /// Le constat `eu_contrebas_egout` de `constat_article_index.json` : **treize**
    /// territoires, et la clé canonique **Q039** (« EU en contrebas de l'égout ? »,
    /// défaut `Non`, sans parent, `Art. 33 — installations en contrebas`).
    ///
    /// **Trois choses que le relevé a données.**
    ///
    /// 1. **Quatre libellés, et trois points de référence.** Neuf territoires disent
    ///    « de l'égout », deux « du collecteur », deux « de la voirie ». Les deux
    ///    premiers nomment la même conduite ; le troisième nomme le **sol**, et ce n'est
    ///    pas la même mesure — voir <see cref="PourquoiLaVoirieEstAutreChose"/>.
    ///
    /// 2. **Six intitulés d'article pour une seule question.** Aucun constat de cette
    ///    série n'était aussi dispersé : la même question est rangée sous
    ///    « OBLIGATION DE RACCORDEMENT » (cinq territoires),
    ///    « MODALITÉS PARTICULIÈRES DE RÉALISATION » (deux),
    ///    « RACCORDEMENT NON GRAVITAIRE » (deux),
    ///    « INSTALLATION EN CONTREBAS DE LA VOIRIE » (deux),
    ///    « EU EN CONTREBAS DE L'ÉGOUT » (T2 seul) et
    ///    « STATION DE REFOULEMENT » (VGP seul). Et **T2 cite deux articles à la fois**,
    ///    ce qu'aucun autre territoire ne fait dans tout l'index.
    ///
    /// 3. **Le corpus ne chiffre rien, et le bordereau ne tarife pas la réponse.** Aucun
    ///    fichier de `arod-prescriptions` ne parle de contrebas, et le seul poste voisin
    ///    du bordereau est un **clapet anti-refoulement** — pas un relevage, qui est
    ///    pourtant ce que Q022 appelle. Voir <see cref="AucunPrixAuBordereau"/>.
    ///
    /// **Ce que le plan mesure, et ce qu'il suppose.** Le plan porte des
    /// **profondeurs** (`Fe : 1.90`), pas des altitudes : la comparaison est une
    /// différence de profondeurs, et elle ne vaut qu'à terrain naturel égal aux deux
    /// points. Le plan ne porte **aucun modèle de terrain**. La réserve est **nommée,
    /// pas comblée** — voir <see cref="LaMesureEstUneDifferenceDeProfondeur"/>.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class ContrebasEgoutRules
    {
        /// <summary>
        /// Résolution de lecture, en mètres : **0,01 m**. Ce n'est **pas** un seuil
        /// réglementaire — le corpus n'en donne aucun. C'est la précision de ce qui est
        /// écrit au plan : le gabarit écrit le fil d'eau à **deux décimales**
        /// (`format_plan_arod.md`, « `R1 80x80 Fe : 1.90` »), donc deux profondeurs qui
        /// ne diffèrent que d'un centimètre ne diffèrent pas de façon lisible.
        /// </summary>
        public const double ResolutionLectureM = 0.01;

        /// <summary>Le nombre de territoires qui posent la question : **treize**, tous.</summary>
        public const int NbTerritoiresAuTotal = 13;

        /// <summary>La clé canonique de la question.</summary>
        public const string CleCanonique = "Q039";

        /// <summary>La clé de la question APPARIÉE — le relevage (`Art. 33` elle aussi).</summary>
        public const string CleDuRelevage = "Q022";

        /// <summary>
        /// Les treize territoires, relevés dans `constat_article_index.json`, constat
        /// `eu_contrebas_egout`. Articles, titres, chapitres et libellés **verbatim**.
        /// </summary>
        public static readonly ReadOnlyCollection<TerritoireContrebas> Territoires =
            new ReadOnlyCollection<TerritoireContrebas>(new List<TerritoireContrebas>
            {
                new TerritoireContrebas { Code = "T1", Article = "ARTICLE 12",
                    Titre = "OBLIGATION DE RACCORDEMENT",
                    Chapitre = "III - LES EAUX USEES DOMESTIQUES",
                    Libelle = "EU en contre bas de l'egout ?",
                    Reference = ReferenceDuContrebas.Egout },
                new TerritoireContrebas { Code = "T2", Article = "ARTICLE 8 / ARTICLE 38",
                    Titre = "EU EN CONTREBAS DE L'EGOUT",
                    Chapitre = "CHAPITRE 2 - LES EAUX USEES DOMESTIQUES",
                    Libelle = "EU en contrebas de l'egout ?",
                    Reference = ReferenceDuContrebas.Egout },
                new TerritoireContrebas { Code = "T4", Article = "ARTICLE 12",
                    Titre = "MODALITES PARTICULIERES DE REALISATION",
                    Chapitre = "II - EAUX USEES DOMESTIQUES",
                    Libelle = "EU en contrebas de l'egout ?",
                    Reference = ReferenceDuContrebas.Egout },
                new TerritoireContrebas { Code = "T5", Article = "ART 2.4",
                    Titre = "MODALITES PARTICULIERES DE REALISATION",
                    Chapitre = "II - EAUX USEES DOMESTIQUES",
                    Libelle = "EU en contrebas de l'egout ?",
                    Reference = ReferenceDuContrebas.Egout },
                new TerritoireContrebas { Code = "T6", Article = "ARTICLE 39.2",
                    Titre = "RACCORDEMENT NON GRAVITAIRE",
                    Chapitre = "VI - BRANCHEMENTS",
                    Libelle = "EU en contrebas de l'egout ?",
                    Reference = ReferenceDuContrebas.Egout },
                new TerritoireContrebas { Code = "T7", Article = "ARTICLE 53",
                    Titre = "RACCORDEMENT NON GRAVITAIRE",
                    Chapitre = "IX - LES INSTALLATIONS SANITAIRES PRIVEES",
                    Libelle = "EU en contrebas de l'egout ?",
                    Reference = ReferenceDuContrebas.Egout },
                new TerritoireContrebas { Code = "T8", Article = "ARTICLE 40.4",
                    Titre = "INSTALLATION EN CONTREBAS DE LA VOIRIE",
                    Chapitre = "VII - BRANCHEMENTS",
                    Libelle = "EU en contrebas de la voirie ?",
                    Reference = ReferenceDuContrebas.Voirie },
                new TerritoireContrebas { Code = "T9", Article = "ARTICLE 44.4",
                    Titre = "INSTALLATION EN CONTREBAS DE LA VOIRIE",
                    Chapitre = "VIII - BRANCHEMENTS",
                    Libelle = "EU en contrebas de la voirie ?",
                    Reference = ReferenceDuContrebas.Voirie },
                new TerritoireContrebas { Code = "T10", Article = "ARTICLE 16",
                    Titre = "OBLIGATION DE RACCORDEMENT",
                    Chapitre = "III - LES EAUX USEES DOMESTIQUES",
                    Libelle = "EU en contre bas de l'egout ?",
                    Reference = ReferenceDuContrebas.Egout },
                new TerritoireContrebas { Code = "T11", Article = "ARTICLE 31.1",
                    Titre = "OBLIGATION DE RACCORDEMENT",
                    Chapitre = "TITRE III - RACCORDEMENT",
                    Libelle = "EU en contrebas de l'egout ?",
                    Reference = ReferenceDuContrebas.Egout },
                new TerritoireContrebas { Code = "T12", Article = "ARTICLE 19",
                    Titre = "OBLIGATION DE RACCORDEMENT",
                    Chapitre = "III - LES EAUX USEES DOMESTIQUES",
                    Libelle = "EU en contrebas de l'egout ?",
                    Reference = ReferenceDuContrebas.Egout },
                new TerritoireContrebas { Code = "CPS", Article = "ARTICLE 15",
                    Titre = "OBLIGATION DE RACCORDEMENT",
                    Chapitre = "IV - EAUX USEES DOMESTIQUES",
                    Libelle = "EU en contrebas du collecteur ?",
                    Reference = ReferenceDuContrebas.Collecteur },
                new TerritoireContrebas { Code = "VGP", Article = "ARTICLE 30",
                    Titre = "STATION DE REFOULEMENT",
                    Chapitre = "PARTIE 1 - INSTALLATIONS SANITAIRES PRIVEES",
                    Libelle = "EU en contrebas du collecteur ?",
                    Reference = ReferenceDuContrebas.Collecteur }
            });

        /// <summary>
        /// Les **quatre** libellés distincts, dans l'ordre où ils apparaissent au relevé.
        /// Quatre pour treize territoires : « contre bas » en deux mots chez T1 et T10.
        /// </summary>
        public static readonly ReadOnlyCollection<string> LesQuatreLibelles =
            new ReadOnlyCollection<string>(new List<string>
            {
                "EU en contre bas de l'egout ?",
                "EU en contrebas de l'egout ?",
                "EU en contrebas de la voirie ?",
                "EU en contrebas du collecteur ?"
            });

        /// <summary>
        /// Le seul territoire qui cite **deux** articles pour une question, dans tout
        /// l'index : T2. Relevé tel quel.
        /// </summary>
        public const string T2CiteDeuxArticles = "ARTICLE 8 / ARTICLE 38";

        /// <summary>
        /// Les postes du bordereau qui approchent la réponse, et aucun n'est un relevage.
        /// Relevés dans `bordereau_type.md` et `comprehension_devis_travaux.md`.
        /// </summary>
        public static readonly ReadOnlyCollection<string> LesPostesVoisins =
            new ReadOnlyCollection<string>(new List<string>
            {
                "Siphon de sol equipe de clapet anti-refoulement",
                "clapet anti-refoulement PVC",
                "Fourniture et pose de clapet anti-refoulement PVC dans regard"
            });

        // ─────────────────────────────────────────────────────────────────────────────

        /// <summary>La référence que nomme un libellé. Les trois mots sont cherchés du
        /// plus long au plus court, comme <see cref="BoiteBranchementRules.MotLu"/>.</summary>
        public static ReferenceDuContrebas Reference(string libelle)
        {
            string t = BoiteBranchementRules.SansAccent(
                (libelle ?? string.Empty).ToLowerInvariant());
            if (t.Length == 0) return ReferenceDuContrebas.Indeterminee;
            if (t.Contains("collecteur")) return ReferenceDuContrebas.Collecteur;
            if (t.Contains("voirie")) return ReferenceDuContrebas.Voirie;
            if (t.Contains("egout")) return ReferenceDuContrebas.Egout;
            return ReferenceDuContrebas.Indeterminee;
        }

        /// <summary>
        /// Deux références désignent-elles la **même mesure** ? L'égout et le collecteur
        /// nomment la conduite publique : la mesure est la même. La voirie nomme le
        /// **sol**, et ne l'est pas.
        ///
        /// Le lexique contrôlé (`vocabulaire_controle_arod.md`) n'a **aucune** entrée
        /// « collecteur » : l'équivalence avec « égout » est une LECTURE, pas un fait du
        /// référentiel, et elle est écrite ici pour être discutable.
        /// </summary>
        public static bool MemeMesure(ReferenceDuContrebas a, ReferenceDuContrebas b)
        {
            if (a == ReferenceDuContrebas.Indeterminee
                || b == ReferenceDuContrebas.Indeterminee) return false;
            return EstConduitePublique(a) == EstConduitePublique(b);
        }

        /// <summary>La référence nomme-t-elle la conduite publique (et non le sol) ?</summary>
        public static bool EstConduitePublique(ReferenceDuContrebas r)
        {
            return r == ReferenceDuContrebas.Egout || r == ReferenceDuContrebas.Collecteur;
        }

        /// <summary>Le nom d'une référence. Null hors des quatre valeurs.</summary>
        public static string NomReference(ReferenceDuContrebas r)
        {
            switch (r)
            {
                case ReferenceDuContrebas.Egout: return "l'egout";
                case ReferenceDuContrebas.Collecteur: return "le collecteur";
                case ReferenceDuContrebas.Voirie: return "la voirie";
                case ReferenceDuContrebas.Indeterminee: return "une reference non nommee";
                default: return null;
            }
        }

        /// <summary>
        /// Pourquoi « de la voirie » n'est pas « de l'égout ». Le texte est produit tel
        /// quel : c'est la réserve centrale du mode pour T8 et T9.
        /// </summary>
        public static string PourquoiLaVoirieEstAutreChose()
        {
            return "T8 ET T9 NE POSENT PAS LA MEME QUESTION QUE LES ONZE AUTRES. Leur"
                 + " libelle dit « en contrebas de la VOIRIE », et leurs articles le"
                 + " confirment : ARTICLE 40.4 et ARTICLE 44.4 sont tous deux titres"
                 + " « INSTALLATION EN CONTREBAS DE LA VOIRIE ». La voirie est le SOL,"
                 + " pas une conduite. Prise au mot, la question se repondrait « oui »"
                 + " sur tout plan, puisque TOUT fil d'eau enterre est sous la chaussee"
                 + " -- ce qui serait un controle vide. Ce n'est donc pas le fil d'eau du"
                 + " branchement qu'elle mesure, mais le niveau de l'INSTALLATION, et le"
                 + " constat voisin anti_refoulement_contrebas l'ecrit en clair :"
                 + " « Absence de dispositif anti-reflux alors que le fil d'eau est"
                 + " inferieur au niveau de la chaussee ? ». Ce mode la juge donc par"
                 + " l'ETAGE -- un niveau negatif est sous la voirie -- et laisse le fil"
                 + " d'eau aux onze autres territoires.";
        }

        /// <summary>
        /// Les six intitulés d'article sous lesquels la même question est rangée, dans
        /// l'ordre du relevé. **Six pour une question** : aucun constat de la série ne
        /// l'était autant.
        /// </summary>
        public static string[] SixIntitulesPourUneQuestion()
        {
            List<string> vus = new List<string>();
            foreach (TerritoireContrebas t in Territoires)
            {
                if (!vus.Contains(t.Titre)) vus.Add(t.Titre);
            }
            return vus.ToArray();
        }

        /// <summary>Les territoires qui nomment cette référence.</summary>
        public static string[] TerritoiresDe(ReferenceDuContrebas r)
        {
            List<string> l = new List<string>();
            foreach (TerritoireContrebas t in Territoires)
            {
                if (t.Reference == r) l.Add(t.Code);
            }
            return l.ToArray();
        }

        /// <summary>Le territoire d'un code, ou null. La casse est ignorée.</summary>
        public static TerritoireContrebas Territoire(string code)
        {
            string c = (code ?? string.Empty).Trim();
            foreach (TerritoireContrebas t in Territoires)
            {
                if (string.Equals(t.Code, c, StringComparison.OrdinalIgnoreCase)) return t;
            }
            return null;
        }

        // ─────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// La dénivelée entre le fil d'eau EU et celui de la conduite publique, en
        /// mètres : **positive quand l'EU est en contrebas**. Ce sont deux
        /// **profondeurs** — une profondeur plus grande est un fil d'eau plus bas — donc
        /// la soustraction se fait dans ce sens. NaN si l'une des deux manque.
        /// </summary>
        public static double Denivelee(double profondeurEu, double profondeurReference)
        {
            if (double.IsNaN(profondeurEu) || double.IsInfinity(profondeurEu)
                || double.IsNaN(profondeurReference)
                || double.IsInfinity(profondeurReference))
                return double.NaN;
            return profondeurEu - profondeurReference;
        }

        /// <summary>
        /// Le verdict, depuis les deux profondeurs. NaN rend
        /// <see cref="VerdictContrebas.NonControlable"/> : une profondeur absente n'est
        /// pas un contrebas.
        /// </summary>
        public static VerdictContrebas Juger(double profondeurEu,
                                             double profondeurReference)
        {
            double d = Denivelee(profondeurEu, profondeurReference);
            if (double.IsNaN(d)) return VerdictContrebas.NonControlable;
            if (d > ResolutionLectureM) return VerdictContrebas.EnContrebas;
            if (d < -ResolutionLectureM) return VerdictContrebas.AuDessus;
            return VerdictContrebas.AuMemeNiveau;
        }

        /// <summary>Le nom d'un verdict. Null hors des quatre valeurs.</summary>
        public static string NomVerdict(VerdictContrebas v)
        {
            switch (v)
            {
                case VerdictContrebas.NonControlable: return "non controlable";
                case VerdictContrebas.EnContrebas: return "EN CONTREBAS";
                case VerdictContrebas.AuDessus: return "au-dessus";
                case VerdictContrebas.AuMemeNiveau: return "au meme niveau";
                default: return null;
            }
        }

        /// <summary>
        /// L'ouvrage désigné est-il la **conduite publique** — celle dont la profondeur
        /// sert de référence aux onze territoires ?
        ///
        /// La reconnaissance est **déléguée** à
        /// <see cref="BranchementRectiligneRules.EstEgout"/>, écrite par
        /// `COTATION RECTiligne` : aucune seconde définition de « égout » n'est posée
        /// ici, et le banc le prouve en passant par la voie déléguée.
        ///
        /// « Collecteur » n'y ajoute rien : le lexique contrôlé n'a pas d'entrée pour ce
        /// mot, et le gabarit ne nomme aucun repère « collecteur » — ses repères de fin
        /// de parcours sont `Amont`, `Aval` et `Egout`.
        /// </summary>
        public static bool EstLaConduitePublique(string repere, string nomBloc)
        {
            return BranchementRectiligneRules.EstEgout(repere, nomBloc);
        }

        /// <summary>
        /// La question de T8 et T9, jugée par le nom de l'étage. La reconnaissance est
        /// **déléguée** à <see cref="EtageRules.NiveauDepuisNom"/>, qui connaît déjà
        /// `SS`, `SSOL`, `sous-sol` et `R-n` : aucune seconde définition n'est écrite.
        /// </summary>
        public static VerdictVoirie JugerParLEtage(string nomEtage)
        {
            bool reconnu;
            int niveau = EtageRules.NiveauDepuisNom(nomEtage, out reconnu);
            if (!reconnu) return VerdictVoirie.NonControlable;
            return niveau < 0 ? VerdictVoirie.SousLaVoirie
                              : VerdictVoirie.AuDessusDeLaVoirie;
        }

        /// <summary>Le nom d'un verdict de voirie. Null hors des trois valeurs.</summary>
        public static string NomVerdictVoirie(VerdictVoirie v)
        {
            switch (v)
            {
                case VerdictVoirie.NonControlable: return "niveau non lisible";
                case VerdictVoirie.SousLaVoirie: return "SOUS LA VOIRIE";
                case VerdictVoirie.AuDessusDeLaVoirie: return "au-dessus de la voirie";
                default: return null;
            }
        }

        // ─────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// La réserve centrale : ce que la mesure suppose. Produite avec chaque verdict
        /// qui n'est pas <see cref="VerdictContrebas.NonControlable"/>.
        /// </summary>
        public static string LaMesureEstUneDifferenceDeProfondeur()
        {
            return "CE QUI EST MESURE EST UNE DIFFERENCE DE PROFONDEURS, PAS D'ALTITUDES."
                 + " Le gabarit ecrit le fil d'eau en PROFONDEUR sous le terrain"
                 + " (format_plan_arod.md, « R1 80x80 Fe : 1.90 ») et le plan ne porte"
                 + " AUCUN modele de terrain : ni courbes de niveau au gabarit, ni"
                 + " altitude sur les ouvrages. La comparaison ne vaut donc qu'a terrain"
                 + " naturel EGAL aux deux points. Sur une parcelle plate c'est le cas"
                 + " usuel, mais le plan ne le DIT pas -- et une difference de terrain de"
                 + " l'ordre de la denivelee lue renverserait le verdict. La seule"
                 + " altitude absolue du dessin est celle des ETAGES, posee par ETAGE"
                 + " (AltitudeNGF), et elle ne porte pas sur l'egout. L'ecart est nomme,"
                 + " pas comble : le combler demanderait un leve de terrain.";
        }

        /// <summary>
        /// Ce que le bordereau sait tarifer de la réponse : **pas le relevage**.
        /// </summary>
        public static string AucunPrixAuBordereau()
        {
            return "LE CONSTAT APPELLE UN RELEVAGE, ET LE BORDEREAU N'EN A PAS LE POSTE."
                 + " La question appariee est " + CleDuRelevage + " (« Presence d'un"
                 + " relevage pour les EU ? »), sous le MEME article 33 que " + CleCanonique
                 + " : un fil d'eau en contrebas se traite par relevage, et VGP titre"
                 + " meme son article « STATION DE REFOULEMENT ». Les seuls postes"
                 + " voisins du bordereau sont " + LesPostesVoisins.Count
                     .ToString(CultureInfo.InvariantCulture) + " -- "
                 + string.Join(" ; ", Tableau(LesPostesVoisins)) + " --, et un clapet"
                 + " anti-refoulement n'est PAS un relevage : le premier empeche l'eau"
                 + " de remonter, le second la fait monter. Le chiffrage d'un poste de"
                 + " relevage est donc hors bordereau, comme l'etait le prix de la"
                 + " grille avaloir. A trancher au classeur de prix.";
        }

        /// <summary>Ce que le corpus technique dit du contrebas : rien.</summary>
        public static string LeCorpusNeChiffreRien()
        {
            return "AUCUN SEUIL, ET CE N'EST PAS UN OUBLI DE CE PASSAGE. Les six fichiers"
                 + " de arod-prescriptions -- regles_conception, regles_de_l_art, les"
                 + " trois dimensionnements et les coefficients de rugosite -- ne"
                 + " contiennent pas le mot « contrebas ». Le DTU 60.11 ne traite pas"
                 + " l'enterre sous voirie et le Fascicule 70 ne traite pas le privatif ;"
                 + " ni l'un ni l'autre ne fixe de hauteur a partir de laquelle un"
                 + " relevage devient du. La question est BINAIRE au reglement : en"
                 + " contrebas ou non. La resolution de "
                 + ResolutionLectureM.ToString("0.00", CultureInfo.InvariantCulture)
                 + " m employee ici n'est pas un seuil reglementaire, c'est la precision"
                 + " de ce qui est ECRIT au plan -- deux decimales.";
        }

        /// <summary>Six intitulés pour une question — le texte produit.</summary>
        public static string UneQuestionSixIntitules()
        {
            string[] six = SixIntitulesPourUneQuestion();
            return "UNE SEULE QUESTION, " + six.Length
                     .ToString(CultureInfo.InvariantCulture) + " INTITULES D'ARTICLE."
                 + " Les " + NbTerritoiresAuTotal.ToString(CultureInfo.InvariantCulture)
                 + " territoires la posent tous, et la rangent sous « "
                 + string.Join(" », « ", six) + " ». Le chapitre varie autant : des eaux"
                 + " usees domestiques chez les uns, les BRANCHEMENTS chez d'autres, les"
                 + " INSTALLATIONS SANITAIRES PRIVEES chez T7 et VGP. Et T2 cite DEUX"
                 + " articles pour cette seule question -- « " + T2CiteDeuxArticles
                 + " » --, ce qu'aucun autre territoire ne fait dans tout l'index. Le"
                 + " numero d'article ne se devine donc jamais : il se lit au territoire,"
                 + " et l'invite le demande.";
        }

        /// <summary>
        /// La description d'un territoire : son article, son titre, et la référence que
        /// son libellé nomme. Null si le territoire est null.
        /// </summary>
        public static string Description(TerritoireContrebas t)
        {
            if (t == null) return null;
            string r = NomReference(t.Reference);
            return t.Code + " pose la question sous " + t.Article + " (« " + t.Titre
                 + " », chapitre « " + t.Chapitre + " ») et la mesure par rapport a "
                 + r + (t.Reference == ReferenceDuContrebas.Voirie
                        ? " -- ce qui n'est pas la meme mesure" : string.Empty);
        }

        /// <summary>Le bilan en une ligne. Jamais null.</summary>
        public static string Bilan(BilanContrebas b)
        {
            if (b == null) return "aucun bilan";
            string d = double.IsNaN(Denivelee(b.ProfondeurEu, b.ProfondeurReference))
                ? "denivelee non calculable"
                : "denivelee "
                  + Denivelee(b.ProfondeurEu, b.ProfondeurReference)
                        .ToString("0.00", CultureInfo.InvariantCulture) + " m";
            return (b.RepereEu ?? "?") + " contre " + (b.RepereReference ?? "?")
                 + " : " + d + " -- " + NomVerdict(b.Verdict)
                 + (b.Territoire == null ? string.Empty
                    : " (" + b.Territoire.Code + ", " + b.Territoire.Article + ")");
        }

        /// <summary>Pourquoi ce mode ne dessine rien.</summary>
        public static string PourquoiAucunDessin()
        {
            return "CE PASSAGE NE DESSINE RIEN. Les deux profondeurs qu'il compare sont"
                 + " DEJA cotees au plan -- par COTATION Profondeurs, qui les pose depuis"
                 + " le calcul de COUPE. Le seul resultat propre a ce mode est une"
                 + " COMPARAISON, et une comparaison n'a pas de place sur un plan"
                 + " d'ouvrages : elle se lit en console, avec sa reserve.";
        }

        private static string[] Tableau(ReadOnlyCollection<string> l)
        {
            string[] a = new string[l.Count];
            for (int i = 0; i < l.Count; i++) a[i] = l[i];
            return a;
        }
    }
}
