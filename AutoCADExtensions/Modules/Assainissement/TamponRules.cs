using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Ce que porte l'étiquette d'un regard, côté cote.</summary>
    public enum CoteLue
    {
        /// <summary>Aucune étiquette trouvée pour ce regard.</summary>
        SansEtiquette,
        /// <summary>L'étiquette est là, mais le fil d'eau vaut le « - » du gabarit.</summary>
        FilEauInconnu,
        /// <summary>Un fil d'eau est écrit.</summary>
        FilEauEcrit
    }

    /// <summary>Ce qu'un passage de contrôle du tampon a trouvé.</summary>
    public sealed class BilanTampon
    {
        /// <summary>Regards examinés.</summary>
        public int Regards;
        /// <summary>Regards dont l'étiquette porte un fil d'eau écrit.</summary>
        public int AvecFilEau;
        /// <summary>Regards dont le fil d'eau vaut le « - » du gabarit.</summary>
        public int FilEauInconnu;
        /// <summary>Regards sans étiquette du tout.</summary>
        public int SansEtiquette;
        /// <summary>Les repères dont le fil d'eau manque, dits en clair.</summary>
        public List<string> ReperesSansCote = new List<string>();
    }

    /// <summary>
    /// Le TAMPON.
    ///
    /// ### Il est l'origine du modèle de profondeur, et sa cote n'est nulle part
    ///
    /// C'est le fait central, et il explique deux limites déjà signalées.
    /// `regles_conception.md` §1 écrit la profondeur ainsi :
    ///
    /// > « La **profondeur mini en chaque point** = (cote terrain / **tampon** au point) −
    /// > (cote fil d'eau calculée au point) »
    ///
    /// Le tampon est donc **l'origine** dont toute profondeur se compte. Et le même
    /// fichier ajoute, repris mot pour mot dans `arod-prescriptions/SKILL.md` : « les cotes
    /// (fil d'eau, **tampon**, profondeur) **se lisent dans les étiquettes des regards sur
    /// le plan** ».
    ///
    /// **Or aucune étiquette ne porte la cote du tampon.** L'étiquette du gabarit,
    /// `txtRegard`, a **trois** attributs — `NOM`, `DIMENSIONREGARD`, `FILEAUREGARD` — et
    /// le bloc `AROD_REGARD` du LISP en a **neuf** — `NOM`, `FORME`, `LEXT`, `lEXT`,
    /// `LINT`, `lINT`, `FE`, `PROF`, `OBS`. **Ni l'un ni l'autre n'a de tampon.** Le
    /// référentiel nomme une cote que rien ne porte. Voir
    /// <see cref="LaCoteQuiNestNullePart"/>.
    ///
    /// ### Et c'est la cause des deux limites que `SOL` et `CANiveau` ont rencontrées
    ///
    /// `COTATION SOL` n'a pas pu trancher « le fil d'eau est inférieur au niveau de la
    /// chaussée », et `COTATION CANiveau` n'a pu donner qu'un **signal** de refoulement au
    /// lieu d'une mesure. Les deux fois, la raison était la même : l'extension travaille en
    /// **profondeur** et non en altitude. **La cause est ici** — l'origine des altitudes,
    /// c'est le tampon, et sa cote manque. Une seule donnée absente, deux contrôles
    /// bornés. Voir <see cref="UneDonneeDeuxLimites"/>.
    ///
    /// ### Le référentiel du chantier est ambigu, et l'outil le dit lui-même
    ///
    /// `logique_metier_plan_arod.md` : « le **référentiel** (NGF vs profondeur relative au
    /// **tampon**) **dépend du chantier** : `FE` suggère une cote absolue, `PROF` une
    /// profondeur relative ; **les deux sont exclusifs dans l'outil**. À confirmer au cas
    /// par cas. » Donc même avec une cote, on ne sait pas dans quel repère elle est — sauf
    /// à le demander. Ce que ce passage **compte**, c'est combien de regards portent une
    /// cote écrite et combien portent le « - » du gabarit : c'est la moitié lisible de la
    /// question.
    ///
    /// ### Trois registres ne s'accordent pas sur le tampon manquant
    ///
    /// | Registre | Ce qu'il dit du tampon absent |
    /// |---|---|
    /// | `arod-conventions` | le tampon est un **non-défaut**, « élément de repérage, **à ne pas compter comme anomalie** » |
    /// | vocabulaire contrôlé (13 libellés) | **aucun** libellé de tampon |
    /// | observations de **regard** | famille `TC`, « **TC01 absent**… » — donc un défaut |
    ///
    /// Et `calibration_rapports_reels.md` constate que l'outil de la maison **ajoute**
    /// « Regard sans tampon » au tableau III, **ce que les rapports réels ne reportent
    /// pas**, et range la chose parmi les **décisions à prendre**. Ce passage ne la prend
    /// pas : voir <see cref="TroisRegistresUnDesaccord"/>.
    ///
    /// ### Ce qui est tarifé, et ce qui est prescrit
    ///
    /// `COTATION BPE` l'avait déjà dit pour le regard de limite : le **tampon hermétique
    /// agréé** du §6.1 n'est pas au tarif. Ce passage complète l'inventaire — le bordereau
    /// porte **deux** variantes de regard, « à **tampon fonte** » et « **à carreler** », et
    /// `prix_base.md` un seul tampon, « Tampon a sceller » à **73,17 EUR**, sans dire ni
    /// fonte ni hermétique. Voir <see cref="DeuxVariantesUnSeulPrix"/>.
    ///
    /// **Ce passage ne dessine rien**, vingt-et-unième de suite.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class TamponRules
    {
        /// <summary>
        /// Les trois attributs de l'étiquette `txtRegard` du gabarit. **Aucun n'est un
        /// tampon.**
        /// </summary>
        public static readonly ReadOnlyCollection<string> AttributsDuGabarit =
            new ReadOnlyCollection<string>(new List<string>
            {
                BlocsPiecesNoms.RegardTagNom, BlocsPiecesNoms.RegardTagDimension,
                BlocsPiecesNoms.RegardTagFilEau
            });

        /// <summary>
        /// Les neuf attributs du bloc `AROD_REGARD` **du LISP**, qui n'est pas dans le
        /// gabarit. **Aucun n'est un tampon** non plus.
        /// </summary>
        public static readonly ReadOnlyCollection<string> AttributsDuLisp =
            new ReadOnlyCollection<string>(new List<string>
            {
                "NOM", "FORME", "LEXT", "lEXT", "LINT", "lINT", "FE", "PROF", "OBS"
            });

        /// <summary>
        /// Les deux variantes de regard que le bordereau tarife, par leur fermeture.
        /// </summary>
        public static readonly ReadOnlyCollection<string> VariantesDuBordereau =
            new ReadOnlyCollection<string>(new List<string>
            {
                "regard de visite normalise a TAMPON FONTE",
                "regard de visite normalise A CARRELER"
            });

        /// <summary>
        /// Vrai si l'un de ces noms d'attribut désigne une cote de tampon. **Toujours
        /// faux** sur les deux listes du référentiel : la fonction existe pour que le banc
        /// puisse le prouver attribut par attribut, plutôt qu'on le croie.
        ///
        /// La reconnaissance est large à dessein — `TAMPON`, `CTAMPON`, `COTETAMPON`,
        /// `TN` — pour que le jour où un gabarit en gagnerait un, il soit vu.
        /// </summary>
        public static bool EstAttributDeTampon(string tag)
        {
            string t = (tag ?? string.Empty).Trim().ToUpperInvariant();
            if (t.Length == 0) return false;
            return t.Contains("TAMPON") || t == "TN" || t == "CT";
        }

        /// <summary>
        /// Le prix de revient du seul tampon tarifé — **délégué** à
        /// <see cref="RegardBranchementRules.TamponAScellerEuro"/>, relevé au passage du
        /// regard de branchement. Une seule déclaration pour les deux passages.
        /// </summary>
        public static double TamponEuro()
        {
            return RegardBranchementRules.TamponAScellerEuro;
        }

        /// <summary>
        /// Ce que l'étiquette d'un regard porte comme cote. Le « - » du gabarit
        /// (<see cref="BlocsPiecesNoms.RegardFilEauInconnu"/>) compte comme **inconnu**, pas comme
        /// une valeur.
        /// </summary>
        public static CoteLue Lire(string valeurFilEau, bool etiquetteTrouvee)
        {
            if (!etiquetteTrouvee) return CoteLue.SansEtiquette;
            string v = (valeurFilEau ?? string.Empty).Trim();
            if (v.Length == 0) return CoteLue.FilEauInconnu;
            if (string.Equals(v, BlocsPiecesNoms.RegardFilEauInconnu, StringComparison.Ordinal))
                return CoteLue.FilEauInconnu;
            return CoteLue.FilEauEcrit;
        }

        /// <summary>Le nom d'un état de cote.</summary>
        public static string NomCote(CoteLue c)
        {
            switch (c)
            {
                case CoteLue.FilEauEcrit: return "fil d'eau ecrit";
                case CoteLue.FilEauInconnu:
                    return "fil d'eau au « - » du gabarit : inconnu";
                case CoteLue.SansEtiquette: return "aucune etiquette txtRegard";
                default: return null;
            }
        }

        /// <summary>
        /// La part des regards qui portent une cote écrite, en %. NaN quand il n'y a aucun
        /// regard — et non zéro, qui passerait pour un constat.
        /// </summary>
        public static double PartAvecCotePct(BilanTampon bilan)
        {
            if (bilan == null || bilan.Regards <= 0) return double.NaN;
            return 100.0 * bilan.AvecFilEau / bilan.Regards;
        }

        /// <summary>Le bilan en une ligne.</summary>
        public static string Bilan(BilanTampon bilan)
        {
            if (bilan == null) return null;
            string s = bilan.Regards.ToString(CultureInfo.InvariantCulture)
                     + " regard(s), "
                     + bilan.AvecFilEau.ToString(CultureInfo.InvariantCulture)
                     + " avec un fil d'eau ecrit";
            if (bilan.FilEauInconnu > 0)
                s += ", " + bilan.FilEauInconnu.ToString(CultureInfo.InvariantCulture)
                   + " au « - »";
            if (bilan.SansEtiquette > 0)
                s += ", " + bilan.SansEtiquette.ToString(CultureInfo.InvariantCulture)
                   + " sans etiquette";
            double part = PartAvecCotePct(bilan);
            if (!double.IsNaN(part))
                s += " (" + part.ToString("0.#", CultureInfo.InvariantCulture)
                   + " % cotes)";
            return s + ". AUCUN ne porte de cote de TAMPON : aucun attribut n'existe pour"
                 + " elle.";
        }

        // ── Les textes ───────────────────────────────────────────────────────────

        /// <summary>
        /// Le fait central : la cote du tampon n'est portée par aucun attribut.
        /// </summary>
        public const string LaCoteQuiNestNullePart =
            "LE TAMPON EST L'ORIGINE DU MODELE DE PROFONDEUR, ET SA COTE N'EST NULLE PART."
            + " regles_conception.md S1 ecrit la profondeur ainsi : « la PROFONDEUR MINI EN"
            + " CHAQUE POINT = (cote terrain / TAMPON au point) - (cote fil d'eau calculee"
            + " au point) ». Le tampon est donc l'ORIGINE dont toute profondeur se compte."
            + " Et le meme fichier ajoute, repris mot pour mot dans"
            + " arod-prescriptions/SKILL.md : « les cotes (fil d'eau, TAMPON, profondeur) SE"
            + " LISENT DANS LES ETIQUETTES DES REGARDS sur le plan ». OR AUCUNE ETIQUETTE NE"
            + " LA PORTE. L'etiquette du gabarit, txtRegard, a TROIS attributs -- NOM,"
            + " DIMENSIONREGARD, FILEAUREGARD -- et le bloc AROD_REGARD du LISP en a NEUF --"
            + " NOM, FORME, LEXT, lEXT, LINT, lINT, FE, PROF, OBS. NI L'UN NI L'AUTRE n'a de"
            + " tampon. Le referentiel nomme une cote que rien ne porte, et ce passage la"
            + " cherche attribut par attribut pour pouvoir le dire plutot que le supposer.";

        /// <summary>
        /// Une donnée absente, deux limites déjà signalées.
        /// </summary>
        public const string UneDonneeDeuxLimites =
            "UNE SEULE DONNEE ABSENTE, DEUX CONTROLES BORNES -- ET C'EST ICI QUE LA CAUSE"
            + " SE TROUVE. COTATION SOL n'a pas pu trancher le critere que T2 ecrit en"
            + " clair, « le fil d'eau est inferieur au NIVEAU DE LA CHAUSSEE », et douze"
            + " territoires posent cette question. COTATION CANiveau n'a pu donner qu'un"
            + " SIGNAL de refoulement au lieu d'une mesure, alors que conclusions_style.md"
            + " decrit la panne par « l'altitude d'arrivee n'etant pas assez elevee ». Les"
            + " deux fois, la raison annoncee etait la meme : l'extension travaille en"
            + " PROFONDEUR et non en altitude. La cause, elle, est celle-ci : l'origine des"
            + " altitudes est le TAMPON, et sa cote manque. Ce qui rendrait les deux"
            + " controles exacts n'est donc pas du code : c'est UN ATTRIBUT DE PLUS sur"
            + " l'etiquette de regard, du cote du GABARIT.";

        /// <summary>
        /// Le référentiel du chantier est ambigu, et la source le dit.
        /// </summary>
        public const string LeReferentielDependDuChantier =
            "ET MEME AVEC UNE COTE, ON NE SAURAIT PAS DANS QUEL REPERE ELLE EST."
            + " logique_metier_plan_arod.md le dit sans detour : « le REFERENTIEL (NGF vs"
            + " profondeur relative au TAMPON) DEPEND DU CHANTIER : FE suggere une cote"
            + " absolue, PROF une profondeur relative ; LES DEUX SONT EXCLUSIFS DANS"
            + " L'OUTIL. A confirmer au cas par cas. » Le tampon est donc deux fois en"
            + " cause : il est l'origine du repere relatif, et c'est son absence qui empeche"
            + " de passer de l'un a l'autre. Ce que ce passage COMPTE, c'est la moitie"
            + " lisible de la question : combien de regards portent une cote ecrite, et"
            + " combien portent le « - » du gabarit.";

        /// <summary>
        /// Trois registres, un désaccord, et une décision qui n'est pas la mienne.
        /// </summary>
        public const string TroisRegistresUnDesaccord =
            "TROIS REGISTRES NE S'ACCORDENT PAS SUR LE TAMPON MANQUANT, ET CE PASSAGE NE"
            + " TRANCHE PAS. (1) arod-conventions range le TAMPON parmi les NON-DEFAUTS --"
            + " « elements de reperage, A NE PAS COMPTER COMME ANOMALIES », avec le coude,"
            + " le te de visite et le regard de visite. (2) Le vocabulaire controle des"
            + " TREIZE libelles n'a AUCUN libelle de tampon -- COTATION DEFAUT ne peut donc"
            + " pas en poser un. (3) Les observations de REGARD ont au contraire une famille"
            + " TC avec « TC01 ABSENT », donc un defaut -- mais par l'attribut OBS du bloc"
            + " LISP, inatteignable sur un plan du gabarit. ET LA MAISON A DEJA VU LE"
            + " PROBLEME : calibration_rapports_reels.md constate que son outil AJOUTE"
            + " « Regard sans tampon » au tableau III, « que le reel ne reporte PAS », le"
            + " range parmi les « ecarts mineurs assumes », et pose en clair la decision a"
            + " prendre : « decider si « Regard sans tampon » doit figurer dans le tableau"
            + " III ». Cette decision appartient a la maison, pas a ce passage.";

        /// <summary>
        /// Deux variantes au bordereau, un seul tampon au tarif.
        /// </summary>
        public static string DeuxVariantesUnSeulPrix()
        {
            return "DEUX VARIANTES AU BORDEREAU, UN SEUL TAMPON AU TARIF. COTATION BPE"
                 + " l'avait deja dit pour le regard de limite : le TAMPON HERMETIQUE"
                 + " AGREE que regles_conception.md S6.1 exige n'est PAS au tarif. Ce"
                 + " passage complete l'inventaire. Le bordereau porte DEUX variantes de"
                 + " regard par leur fermeture -- « regard de visite normalise a TAMPON"
                 + " FONTE » et « A CARRELER » -- et comprehension_devis_travaux.md les"
                 + " metre a l'unite, « nb de regards (en dur) ». prix_base.md, lui, ne"
                 + " tarife QU'UN tampon : « Tampon a sceller » a "
                 + TamponEuro().ToString("0.##", CultureInfo.InvariantCulture)
                 + " EUR, sans dire ni fonte, ni a carreler, ni hermetique. Les lignes de"
                 + " regard, elles, portent « Plq trot » -- une plaque de trottoir. Le prix"
                 + " employe ici est celui-la, et il est etiquete pour ce qu'il est.";
        }

        /// <summary>
        /// La virgule française : déjà traitée, et le banc le rejoue.
        /// </summary>
        public const string LaVirguleEstDejaTraitee =
            "UN PIEGE DE LECTURE, DEJA DESAMORCE. logique_metier_plan_arod.md avertit :"
            + " « virgule francaise en saisie/attribut (0,44), convertie en point pour le"
            + " calcul. NE JAMAIS LIRE 25,5 COMME 2550. » C'est exactement le genre d'erreur"
            + " qui ferait d'une cote de 0,44 m une cote de 44 m. Le depot le traite deja --"
            + " RegardCoteRules et RegardRules convertissent la virgule avant de lire -- et"
            + " ce passage le REJOUE au banc plutot que d'ajouter une seconde conversion :"
            + " deux facons de lire le meme nombre dans le meme module finissent par"
            + " diverger.";

        /// <summary>Ce qui reste hors contrôle.</summary>
        public const string HorsControle =
            "HORS CONTROLE, ET DIT PLUTOT QUE COMBLE. (1) La COTE DU TAMPON : aucun"
            + " attribut ne la porte, et c'est le constat central de ce passage. (2) Le"
            + " REPERE de la cote lue -- NGF ou relatif -- qui depend du chantier et qui est"
            + " « a confirmer au cas par cas ». (3) La PRESENCE du tampon : elle se constate"
            + " sur site, et les trois registres du referentiel ne s'accordent meme pas sur"
            + " le fait qu'elle soit un defaut. (4) L'ETANCHEITE et l'AGREMENT du modele,"
            + " que le S6.1 exige pour le regard de limite et que rien ne tarife. (5) La"
            + " CLASSE du tampon -- B125, C250, D400 : aucune source depouillee ne la"
            + " mentionne, comme pour la grille de caniveau. (6) Le DESCELLEMENT et le"
            + " TAMPON ENTERRE : le second a pourtant un code, DV03 « regard enterre », mais"
            + " dans la famille DIVERS des observations de regard, donc inatteignable.";

        /// <summary>Pourquoi ce passage ne dessine rien.</summary>
        public const string PourquoiAucunDessin =
            "CE PASSAGE NE DESSINE RIEN, vingt-et-unieme de suite -- et pour une fois ce"
            + " n'est pas faute d'avoir quelque chose a poser, c'est faute d'avoir quelque"
            + " chose a LIRE. Le tampon n'a ni bloc, ni calque, ni attribut : il n'est"
            + " present au plan que comme le dessus du regard, et le regard est deja pose"
            + " par REGARD et cote par COTATION Regards. Ce que ce passage apporte n'est"
            + " donc pas une cote de plus : c'est le DIAGNOSTIC d'un manque, et le fait que"
            + " ce manque explique deux limites deja signalees ailleurs.";
    }
}
