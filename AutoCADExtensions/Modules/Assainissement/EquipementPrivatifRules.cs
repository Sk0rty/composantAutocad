using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// Ce que le plan trouve en aval du regard de limite de propriété, par famille.
    /// </summary>
    public enum FamilleEnAval
    {
        /// <summary>Famille non reconnue : à nommer, pas à qualifier.</summary>
        Inconnue,
        /// <summary>L'égout lui-même, ou un repère de fin de parcours.</summary>
        Egout,
        /// <summary>Un autre regard de branchement — le cas du séparatif.</summary>
        AutreBoite,
        /// <summary>Un regard de visite.</summary>
        RegardDeVisite,
        /// <summary>Un té de visite, ou une pièce de pied.</summary>
        TeDeVisite,
        /// <summary>Un siphon — de parcours, de sol, de cour.</summary>
        Siphon,
        /// <summary>Une grille — avaloir ou caniveau.</summary>
        Grille
    }

    /// <summary>Ce que Q011 peut recevoir, une fois l'aval lu.</summary>
    public enum VerdictEquipement
    {
        /// <summary>Aucun regard de limite : il n'y a pas d'aval à lire.</summary>
        SansLimite,
        /// <summary>Rien en aval du regard de limite.</summary>
        RienEnAval,
        /// <summary>Seuls l'égout ou une autre boîte : l'attendu.</summary>
        AttenduSeul,
        /// <summary>
        /// Des ouvrages d'une autre famille sont en aval : à soumettre à l'article du
        /// territoire. Ce mode ne déclare **pas** la non-conformité.
        /// </summary>
        ASoumettre
    }

    /// <summary>Un ouvrage trouvé en aval, avec sa famille.</summary>
    public sealed class OuvrageEnAval
    {
        /// <summary>Son repère.</summary>
        public string Repere;
        /// <summary>Son nom de bloc, si lu.</summary>
        public string NomBloc;
        /// <summary>La famille reconnue.</summary>
        public FamilleEnAval Famille = FamilleEnAval.Inconnue;
    }

    /// <summary>Ce que le plan donne sur l'aval du regard de limite.</summary>
    public sealed class BilanEquipement
    {
        /// <summary>Ouvrages ponctuels du plan.</summary>
        public int Ouvrages;
        /// <summary>Les regards de limite reconnus.</summary>
        public List<string> Limites = new List<string>();
        /// <summary>Ce qui se trouve en aval, par famille.</summary>
        public List<OuvrageEnAval> Aval = new List<OuvrageEnAval>();
    }

    /// <summary>
    /// **COTATION EQUipement** — le contrôle de l'équipement privatif sur le branchement.
    ///
    /// ## Q011 est une question de POSITION, pas de nature
    ///
    /// « Équipement privatif sur le branchement particulier ? » (Q011, Art. 4.1 —
    /// *interdiction d'équipement privé en partie publique*) ne demande pas ce qu'est un
    /// équipement : le référentiel nomme les équipements **ailleurs**, chacun avec sa
    /// propre question et son propre article, dans d'autres sections du questionnaire —
    /// relevage (Q022, Art. 33), séparateur à graisses (Q028, Art. 21.1), séparateur à
    /// hydrocarbures (Q029/Q030, Art. 21.2), prétraitement. Aucun n'est illicite en
    /// soi : ils le deviennent **par leur position**.
    ///
    /// Or la position est précisément ce qu'un plan sait. Le regard de limite de propriété
    /// marque la frontière de responsabilité : en amont le privé, en aval le domaine
    /// public. Tout ce qui est en aval est donc dans la partie **publique**, et l'article
    /// 4.1 y interdit l'équipement privé.
    ///
    /// ## Ce mode termine ce que COTATION LIMite avait refusé de faire
    ///
    /// `LIMite` calcule déjà <see cref="LimiteProprieteRules.EnAval"/> — ce qui se trouve
    /// en aval du regard — et refuse explicitement d'en tirer un verdict :
    /// « **ce passage LOCALISE, le règlement QUALIFIE** […] un branchement particulier et
    /// l'égout lui-même le sont — c'est précisément à quoi le RLP se raccorde. Un regard,
    /// un siphon ou un té en aval le sont beaucoup moins […] Rien n'est donc déclaré non
    /// conforme ici : ce qui est en aval est **NOMMÉ, pour être soumis au règlement** ».
    ///
    /// Ce mode fait le pas suivant, et pas un de plus : il **classe par famille** ce que
    /// `LIMite` ne faisait que lister, en déléguant chaque reconnaissance à celui qui la
    /// porte déjà. Il ne déclare toujours **aucune** non-conformité, parce que le contenu
    /// de l'article 4.1 n'est pas reproduit dans les sources — seul son **titre** l'est.
    ///
    /// ## Quatre préconditions dans une seule section
    ///
    /// Le relevé complet de la section I de `questions_canoniques.md` donne **quatre**
    /// motifs de précondition, et Q011 est du plus fort :
    ///
    /// | Précondition | Questions |
    /// |---|---|
    /// | **aucune** — toujours active | Q011, Q012, Q013 |
    /// | `Q001=Oui` — réseau **séparatif** | Q009, Q010 (les diamètres) |
    /// | `Q004=Oui` — branchement **ouvert** | Q006, Q015 à Q019 |
    /// | `Q005=Oui` — branchement **fermé** | Q014 (le rectiligne) |
    ///
    /// Q011 n'a **pas de parent** : elle est posée quel que soit le type de branchement, et
    /// sa seule exclusivité est Q008 — l'assainissement autonome, où il n'y a pas de
    /// branchement sur quoi poser quoi que ce soit. C'est la précondition la plus large de
    /// la section, là où le rectiligne exige le fermé et la famille du RLP l'ouvert.
    ///
    /// **Et c'est ce relevé qui a trouvé une précondition manquante dans le code** :
    /// Q009/Q010 ont pour parent `Q001=Oui`, donc les minima de 160 et 200 mm ne sont pas
    /// demandés en unitaire. `COTATION BPE` les citait tout en les appliquant quel que soit
    /// le réseau — voir <see cref="RegardBranchementRules.DiametresActifs"/>.
    ///
    /// ## T1 seule, pour la troisième fois
    ///
    /// Des **trois** questions sans parent de T1, les onze autres territoires en gardent
    /// **deux** — la modification de la partie publique et les défauts — et laissent
    /// tomber celle de l'équipement. Q011 est donc la **troisième** question propre à T1 de
    /// cette série, après Q019 (matérialisation) et Q014 (rectiligne). T1 pose sept
    /// questions là où onze en posent deux.
    ///
    /// Une exception en préparation : le brouillon T3 de `maj_classeur_T3_T5.md` mappe
    /// **Q011 et Q013 ensemble** sur `ART. 17 GPSO — Surveillance, entretien, réparations,
    /// renouvellement`. T3 la poserait donc, une fois l'onglet validé — seconde
    /// conséquence de ce brouillon, après celle que `COTATION BOIte` avait relevée.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class EquipementPrivatifRules
    {
        /// <summary>Le seul territoire de l'index qui pose Q011.</summary>
        public const string TerritoireDeQ011 = "T1";

        /// <summary>
        /// Le territoire qui la poserait, d'après le brouillon T3, et son article.
        /// </summary>
        public const string TerritoireEnBrouillon = "T3";

        /// <summary>L'article du brouillon T3 pour Q011 et Q013.</summary>
        public const string ArticleDuBrouillonT3 =
            "ART. 17 GPSO -- Surveillance, entretien, reparations, renouvellement";

        private const string Separateur = "·";
        private const int MaxVus = 6;

        /// <summary>
        /// Les trois questions **sans parent** de la section I, celles qui sont posées quel
        /// que soit le type de branchement. Relevées dans `questions_canoniques.md`.
        /// </summary>
        public static readonly ReadOnlyCollection<string> LesTroisSansParent =
            new ReadOnlyCollection<string>(new List<string>
            {
                "Q011 : Equipement privatif sur le branchement particulier ?",
                "Q012 : Modification de la partie publique du branchement sans accord ?",
                "Q013 : Defauts sur le branchement ?"
            });

        /// <summary>
        /// Les deux que les onze autres territoires gardent, sur ces trois.
        /// </summary>
        public static readonly ReadOnlyCollection<string> LesDeuxGardees =
            new ReadOnlyCollection<string>(new List<string> { "Q012", "Q013" });

        /// <summary>
        /// Les équipements que le référentiel nomme, chacun avec SA question et SON
        /// article — et aucun n'est dans la section du branchement. C'est ce qui montre
        /// que Q011 porte sur la POSITION et non sur la nature.
        /// </summary>
        public static readonly ReadOnlyCollection<string> EquipementsNommesAilleurs =
            new ReadOnlyCollection<string>(new List<string>
            {
                "relevage des EU : Q022, Art. 33 (section II)",
                "separateur a graisses : Q028, Art. 21.1 (section III)",
                "separateur a hydrocarbures : Q029/Q030, Art. 21.2 (section III)",
                "clapet anti-retour : tarife 220 EUR au bloc fourniture de prix_base.md"
            });

        /// <summary>
        /// Les quatre motifs de précondition de la section I, avec leurs questions.
        /// </summary>
        public static readonly ReadOnlyCollection<string> QuatrePreconditions =
            new ReadOnlyCollection<string>(new List<string>
            {
                "aucune, toujours active : Q011, Q012, Q013",
                "Q001=Oui, reseau SEPARATIF : Q009, Q010 (les diametres)",
                "Q004=Oui, branchement OUVERT : Q006, Q015 a Q019",
                "Q005=Oui, branchement FERME : Q014 (le rectiligne)"
            });

        /// <summary>
        /// Q011 est-elle active ? **Toujours**, sauf en assainissement autonome — sa
        /// seule exclusivité est Q008. Aucun type de branchement ne la désactive, et c'est
        /// ce qui la distingue de Q014 et de la famille du RLP.
        /// </summary>
        public static bool QuestionActive(TypeBranchement type, bool euNonRaccordees)
        {
            return !euNonRaccordees;
        }

        /// <summary>
        /// Combien des quatre types de branchement laissent Q011 active : les **quatre**.
        /// Compté, pour que le contraste avec Q014 et le RLP soit prouvé et non affirmé.
        /// </summary>
        public static int CombienDeTypesLaissentActive()
        {
            int n = 0;
            foreach (TypeBranchement t in new[] { TypeBranchement.Inconnu,
                                                  TypeBranchement.Ouvert,
                                                  TypeBranchement.Ferme,
                                                  TypeBranchement.Canalise })
            {
                if (QuestionActive(t, false)) n++;
            }
            return n;
        }

        /// <summary>
        /// La famille d'un ouvrage trouvé en aval. Chaque reconnaissance est **déléguée**
        /// à celui qui la porte déjà, dans un ordre qui va du plus spécifique au plus
        /// large : l'égout avant la boîte, parce qu'un repère de fin de parcours n'est pas
        /// un ouvrage ; la boîte avant le regard de visite, parce qu'une boîte est aussi
        /// un regard.
        /// </summary>
        public static FamilleEnAval Famille(string repere, string nomBloc)
        {
            if (BranchementRectiligneRules.EstEgout(repere, nomBloc))
                return FamilleEnAval.Egout;
            if (LimiteProprieteRules.EstLimite(repere, nomBloc))
                return FamilleEnAval.AutreBoite;
            if (TeVisiteRules.EstTe(nomBloc)
                || TeVisiteRules.EstSiphonDeParcours(nomBloc))
            {
                return TeVisiteRules.EstTe(nomBloc)
                    ? FamilleEnAval.TeDeVisite : FamilleEnAval.Siphon;
            }
            if (SiphonSolRules.EstSiphonDeSol(nomBloc)) return FamilleEnAval.Siphon;
            if (SiphonSolRules.EstGrille(nomBloc)) return FamilleEnAval.Grille;
            if (CaniveauRules.EstCaniveau(nomBloc)) return FamilleEnAval.Grille;
            if (EstRegardDeVisite(repere, nomBloc)) return FamilleEnAval.RegardDeVisite;
            return FamilleEnAval.Inconnue;
        }

        /// <summary>
        /// Un regard de visite, au repère `R` suivi d'un numéro — la convention des neuf
        /// repères du plan. Testé **après** la boîte, qui est aussi un regard.
        /// </summary>
        public static bool EstRegardDeVisite(string repere, string nomBloc)
        {
            string r = (repere ?? string.Empty).Trim();
            if (r.Length >= 2 && (r[0] == 'R' || r[0] == 'r')
                && char.IsDigit(r[1])) return true;
            string n = (nomBloc ?? string.Empty).Trim();
            return n.StartsWith("Regard ", StringComparison.OrdinalIgnoreCase)
                || string.Equals(n, "AROD_REGARD", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>La famille, en clair.</summary>
        public static string NomFamille(FamilleEnAval f)
        {
            switch (f)
            {
                case FamilleEnAval.Egout: return "l'egout, ou une fin de parcours";
                case FamilleEnAval.AutreBoite: return "une autre boite de branchement";
                case FamilleEnAval.RegardDeVisite: return "un regard de visite";
                case FamilleEnAval.TeDeVisite: return "un te de visite";
                case FamilleEnAval.Siphon: return "un siphon";
                case FamilleEnAval.Grille: return "une grille";
                default: return "famille non reconnue";
            }
        }

        /// <summary>
        /// Cette famille est-elle **attendue** en aval du regard de limite ?
        ///
        /// Deux seulement : l'égout, et une autre boîte de branchement — le cas du
        /// séparatif, où `regles_conception.md` §7 prescrit « deux antennes jusqu'aux
        /// regards de branchement DISTINCTS ». La phrase est de `LIMite` :
        /// « un branchement particulier et l'égout lui-même le sont ».
        /// </summary>
        public static bool FamilleAttendue(FamilleEnAval f)
        {
            return f == FamilleEnAval.Egout || f == FamilleEnAval.AutreBoite;
        }

        /// <summary>
        /// Le verdict. Il n'y en a **aucun** de non-conformité : la famille la plus grave
        /// que ce mode produise est « à soumettre ».
        /// </summary>
        public static VerdictEquipement Juger(int nombreLimites,
                                              IEnumerable<OuvrageEnAval> aval)
        {
            if (nombreLimites <= 0) return VerdictEquipement.SansLimite;
            if (aval == null) return VerdictEquipement.RienEnAval;
            int total = 0, inattendus = 0;
            foreach (OuvrageEnAval o in aval)
            {
                if (o == null) continue;
                total++;
                if (!FamilleAttendue(o.Famille)) inattendus++;
            }
            if (total == 0) return VerdictEquipement.RienEnAval;
            return inattendus > 0 ? VerdictEquipement.ASoumettre
                                  : VerdictEquipement.AttenduSeul;
        }

        /// <summary>Le nom du verdict.</summary>
        public static string NomVerdict(VerdictEquipement v)
        {
            switch (v)
            {
                case VerdictEquipement.RienEnAval:
                    return "rien en aval du regard de limite";
                case VerdictEquipement.AttenduSeul:
                    return "en aval, l'attendu seul";
                case VerdictEquipement.ASoumettre:
                    return "des ouvrages A SOUMETTRE a l'article du territoire";
                default:
                    return "aucun regard de limite : pas d'aval a lire";
            }
        }

        /// <summary>Ce que le verdict veut dire, et surtout ce qu'il ne dit pas.</summary>
        public static string Explication(VerdictEquipement v)
        {
            switch (v)
            {
                case VerdictEquipement.ASoumettre:
                    return "Des ouvrages d'une autre famille que l'egout ou une autre boite"
                         + " se trouvent en aval du regard de limite, donc dans la partie"
                         + " PUBLIQUE. L'article 4.1 y interdit l'equipement prive, et ce"
                         + " mode ne declare PAS pour autant la non-conformite : seul le"
                         + " TITRE de l'article est dans les sources, pas son texte. Ce qui"
                         + " est nomme ici est a SOUMETTRE a l'article du territoire, que"
                         + " constat_article_index.md donne territoire par territoire."
                         + " Localiser n'est pas qualifier -- c'est la phrase de COTATION"
                         + " LIMite, et elle tient.";
                case VerdictEquipement.AttenduSeul:
                    return "En aval du regard de limite, seuls l'egout ou une autre boite"
                         + " de branchement. C'est l'attendu : le RLP se raccorde a"
                         + " l'egout, et regles_conception.md S7 prescrit en separatif"
                         + " « deux antennes jusqu'aux regards de branchement DISTINCTS »."
                         + " Rien a soumettre.";
                case VerdictEquipement.RienEnAval:
                    return "Rien en aval du regard de limite. Attention a ce que ca ne"
                         + " prouve PAS : le branchement jusqu'a l'egout n'est peut-etre"
                         + " simplement pas dessine -- c'est le cas le plus courant, le"
                         + " plan s'arretant souvent a la limite. Une absence d'aval LU"
                         + " n'est pas une absence d'equipement.";
                default:
                    return "Aucun regard de limite reconnu sur ce plan : il n'y a pas"
                         + " d'aval a lire, donc rien a juger. La frontiere privee/publique"
                         + " est ce qui donne un sens a « en partie publique », et c'est le"
                         + " regard qui la porte. COTATION LIMite et COTATION BPE jugent sa"
                         + " presence ; ce mode en depend.";
            }
        }

        /// <summary>Q011 porte sur la position, et la preuve en est ailleurs.</summary>
        public static string UneQuestionDePosition()
        {
            return "Q011 EST UNE QUESTION DE POSITION, PAS DE NATURE. Elle ne demande pas"
                 + " ce qu'est un equipement : le referentiel les nomme AILLEURS, chacun"
                 + " avec sa propre question et son propre article, dans d'autres sections"
                 + " du questionnaire -- "
                 + string.Join(" ; ", Tableau(EquipementsNommesAilleurs))
                 + ". Aucun n'est illicite EN SOI : ils le deviennent par leur POSITION,"
                 + " l'article 4.1 interdisant l'equipement prive en partie PUBLIQUE. Or la"
                 + " position est precisement ce qu'un plan sait : le regard de limite"
                 + " marque la frontiere de responsabilite, en amont le prive et en aval le"
                 + " domaine public.";
        }

        /// <summary>Ce mode termine ce que LIMite avait refuse de faire.</summary>
        public const string LeMotDeLaFinDeLIMite =
            "CE MODE TERMINE CE QUE COTATION LIMite AVAIT REFUSE DE FAIRE. LIMite calcule"
            + " deja l'aval du regard et refuse d'en tirer un verdict, en ces termes : « ce"
            + " passage LOCALISE, le reglement QUALIFIE [...] ce qui est en aval est NOMME,"
            + " pour etre soumis au reglement ». Ce mode fait le pas suivant, et pas un de"
            + " plus : il CLASSE PAR FAMILLE ce que LIMite ne faisait que lister, en"
            + " deleguant chaque reconnaissance a celui qui la porte deja -- l'egout a"
            + " BranchementRectiligneRules, la boite a LimiteProprieteRules, le te et le"
            + " siphon de parcours a TeVisiteRules, le siphon de sol et la grille a"
            + " SiphonSolRules, le caniveau a CaniveauRules. Il ne declare toujours AUCUNE"
            + " non-conformite, parce que seul le TITRE de l'article 4.1 est dans les"
            + " sources, pas son texte.";

        /// <summary>Les quatre préconditions de la section, et la place de Q011.</summary>
        public static string QuatrePreconditionsDansUneSection()
        {
            return "QUATRE PRECONDITIONS DANS UNE SEULE SECTION, ET Q011 EST DE LA PLUS"
                 + " LARGE. Le releve complet de la section I de questions_canoniques.md"
                 + " en donne "
                 + QuatrePreconditions.Count.ToString(CultureInfo.InvariantCulture)
                 + " : " + string.Join(" ; ", Tableau(QuatrePreconditions))
                 + ". Q011 n'a PAS DE PARENT -- elle est posee quel que soit le type de"
                 + " branchement, et sa seule exclusivite est Q008, l'assainissement"
                 + " autonome, ou il n'y a pas de branchement sur quoi poser quoi que ce"
                 + " soit. Verifie : les "
                 + CombienDeTypesLaissentActive().ToString(CultureInfo.InvariantCulture)
                 + " types de branchement la laissent active, la ou le rectiligne exige le"
                 + " FERME et la famille du RLP l'OUVERT.";
        }

        /// <summary>La precondition manquante que ce releve a trouvee dans le code.</summary>
        public const string LaPreconditionTrouveeDansLeCode =
            "ET CE RELEVE A TROUVE UNE PRECONDITION MANQUANTE DANS LE CODE. Q009 et Q010 --"
            + " « diametre EU < 160 mm » et « diametre EP < 200 mm dans le branchement » --"
            + " ont pour parent Q001=Oui, reseau SEPARATIF. Elles ne sont donc pas posees"
            + " en unitaire, ou une seule conduite porte les deux natures et ou un"
            + " « diametre EU » distinct d'un « diametre EP » n'a pas de sens. COTATION BPE"
            + " citait pourtant ces deux questions comme autorite de ses minima tout en les"
            + " appliquant quel que soit le reseau -- alors qu'il DEMANDE deja le type."
            + " Corrige : RegardBranchementRules.DiametresActifs porte la precondition, et"
            + " en unitaire le passage dit pourquoi il ne juge rien au lieu d'annoncer un"
            + " ecart contre un seuil que le corpus n'y fixe pas.";

        /// <summary>T1 seule, pour la troisieme fois, et le brouillon T3.</summary>
        public static string T1SeuleTroisiemeFois()
        {
            return "T1 SEULE, POUR LA TROISIEME FOIS. Des "
                 + LesTroisSansParent.Count.ToString(CultureInfo.InvariantCulture)
                 + " questions SANS PARENT de T1, les onze autres territoires en gardent "
                 + LesDeuxGardees.Count.ToString(CultureInfo.InvariantCulture)
                 + " -- " + string.Join(" et ", Tableau(LesDeuxGardees))
                 + ", la modification de la partie publique et les defauts -- et laissent"
                 + " tomber celle de l'EQUIPEMENT. Q011 est donc la troisieme question"
                 + " propre a T1 de cette serie, apres Q019 sur la materialisation et Q014"
                 + " sur le rectiligne. T1 pose SEPT questions dans ce constat la ou onze en"
                 + " posent DEUX. Une exception se prepare : le brouillon " + TerritoireEnBrouillon
                 + " de maj_classeur_T3_T5.md mappe Q011 ET Q013 ENSEMBLE sur "
                 + ArticleDuBrouillonT3 + ". T3 la poserait donc une fois l'onglet valide --"
                 + " seconde consequence de ce brouillon, apres celle que COTATION BOIte"
                 + " avait relevee.";
        }

        /// <summary>Ce qui est controle ailleurs.</summary>
        public const string HorsControle =
            "HORS CONTROLE ICI. La presence et le compte du regard de limite sont dans"
            + " COTATION LIMite et COTATION BPE -- ce mode en DEPEND, puisque sans"
            + " frontiere il n'y a pas de « partie publique ». La NATURE de chaque"
            + " equipement, et sa conformite propre, sont dans les sections II et III du"
            + " questionnaire, chacune avec son article : le relevage, les deux separateurs,"
            + " l'entretien du pretraitement. Et la modification de la partie publique sans"
            + " accord, Q012, est la question VOISINE de celle-ci -- meme article 4.1, meme"
            + " absence de parent, et onze territoires la gardent quand ils laissent tomber"
            + " Q011.";

        /// <summary>Pourquoi ce mode ne dessine rien.</summary>
        public const string PourquoiAucunDessin =
            "AUCUN DESSIN. Ce mode ne produit aucun verdict de conformite -- la famille la"
            + " plus grave qu'il rende est « A SOUMETTRE » --, donc il n'a rien a annoter :"
            + " une annotation sur un plan se lit comme un constat, et ce serait qualifier"
            + " ce que seul l'article du territoire qualifie. Il ne va pas non plus dessiner"
            + " la frontiere privee/publique, pour la raison que COTATION MATerialisation a"
            + " etablie : une limite de propriete est une donnee fonciere, et rien sur le"
            + " plan ne la designe.";

        /// <summary>Le compte par famille, pour le bilan.</summary>
        public static int Combien(IEnumerable<OuvrageEnAval> aval, FamilleEnAval famille)
        {
            if (aval == null) return 0;
            int n = 0;
            foreach (OuvrageEnAval o in aval)
            {
                if (o != null && o.Famille == famille) n++;
            }
            return n;
        }

        /// <summary>Les repères d'une famille, pour les nommer plutôt que les compter.</summary>
        public static List<string> ReperesDe(IEnumerable<OuvrageEnAval> aval,
                                             FamilleEnAval famille)
        {
            List<string> l = new List<string>();
            if (aval == null) return l;
            foreach (OuvrageEnAval o in aval)
            {
                if (o == null || o.Famille != famille) continue;
                string r = (o.Repere ?? string.Empty).Trim();
                if (r.Length > 0 && !l.Contains(r)) l.Add(r);
            }
            return l;
        }

        /// <summary>Le bilan.</summary>
        public static string Bilan(BilanEquipement bilan)
        {
            if (bilan == null) return "Aucun bilan.";
            string s = bilan.Limites.Count.ToString(CultureInfo.InvariantCulture)
                     + " regard(s) de limite sur "
                     + bilan.Ouvrages.ToString(CultureInfo.InvariantCulture)
                     + " ouvrage(s)";
            if (bilan.Limites.Count > 0) s += " : " + Liste(bilan.Limites);
            s += " " + Separateur + " "
               + bilan.Aval.Count.ToString(CultureInfo.InvariantCulture)
               + " ouvrage(s) en aval";
            return s;
        }

        /// <summary>Une ligne par famille présente en aval, l'attendu signalé comme tel.</summary>
        public static List<string> LignesParFamille(BilanEquipement bilan)
        {
            List<string> lignes = new List<string>();
            if (bilan == null) return lignes;
            foreach (FamilleEnAval f in new[] { FamilleEnAval.Egout,
                                                FamilleEnAval.AutreBoite,
                                                FamilleEnAval.RegardDeVisite,
                                                FamilleEnAval.TeDeVisite,
                                                FamilleEnAval.Siphon,
                                                FamilleEnAval.Grille,
                                                FamilleEnAval.Inconnue })
            {
                List<string> reperes = ReperesDe(bilan.Aval, f);
                if (reperes.Count == 0) continue;
                lignes.Add(reperes.Count.ToString(CultureInfo.InvariantCulture) + " "
                         + NomFamille(f) + " : " + Liste(reperes)
                         + (FamilleAttendue(f) ? " (attendu)" : " (A SOUMETTRE)"));
            }
            return lignes;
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

        private static string[] Tableau(ReadOnlyCollection<string> l)
        {
            string[] t = new string[l.Count];
            for (int i = 0; i < l.Count; i++) t[i] = l[i];
            return t;
        }
    }
}
