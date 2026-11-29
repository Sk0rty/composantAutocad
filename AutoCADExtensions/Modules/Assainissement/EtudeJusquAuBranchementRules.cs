using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Jusqu'où le DESSIN va — ce qui n'est pas jusqu'où l'étude est allée.</summary>
    public enum ExtensionDuDessin
    {
        /// <summary>Rien d'exploitable : ni limite, ni égout, ni canalisation.</summary>
        NonControlable,
        /// <summary>
        /// Le dessin n'atteint même pas la limite de propriété : aucune boîte reconnue.
        /// </summary>
        EnDeca,
        /// <summary>
        /// Le dessin va jusqu'à la limite — une boîte est là — mais rien ne la prolonge
        /// vers l'égout. C'est le cas le plus courant.
        /// </summary>
        JusquALaLimite,
        /// <summary>
        /// Une canalisation aboutit à un repère d'égout : le dessin va jusqu'au
        /// branchement.
        /// </summary>
        JusquALEgout
    }

    /// <summary>Ce que le plan peut répondre à la question des trois territoires.</summary>
    public enum VerdictEtude
    {
        /// <summary>Ce territoire ne pose pas la question.</summary>
        NonDemandee,
        /// <summary>Le dessin le dit, mais le dessin n'est pas l'étude.</summary>
        LeDessinRepond,
        /// <summary>Le dessin ne porte rien d'exploitable.</summary>
        LeDessinSeTait
    }

    /// <summary>Un territoire qui pose la question, avec son libellé EXACT.</summary>
    public sealed class TerritoireEtude
    {
        /// <summary>Code AROD.</summary>
        public string Code;
        /// <summary>
        /// Le libellé **tel quel**, apostrophe et accent compris — les trois diffèrent.
        /// </summary>
        public string Libelle;
        /// <summary>L'article du constat, celui du regard de limite de propriété.</summary>
        public string Article;
    }

    /// <summary>Ce que le plan donne sur son propre bord.</summary>
    public sealed class BilanEtude
    {
        /// <summary>Ouvrages ponctuels du plan.</summary>
        public int Ouvrages;
        /// <summary>Boîtes de branchement reconnues.</summary>
        public int Limites;
        /// <summary>Repères d'égout reconnus.</summary>
        public int Egouts;
        /// <summary>Canalisations dont un bout est un repère d'égout.</summary>
        public int CanauxVersEgout;
        /// <summary>Code du territoire, tel que donné.</summary>
        public string Territoire;
    }

    /// <summary>
    /// **COTATION ETUde** — le contrôle de l'étude jusqu'au branchement.
    ///
    /// ## Une question sur le PÉRIMÈTRE, pas sur un ouvrage
    ///
    /// « Étude jusqu'au branchement ? » ne porte sur aucun ouvrage : elle demande si
    /// l'investigation **est allée jusque-là**. C'est la première question de cette série
    /// qui interroge l'étude elle-même, et la première qui **n'existe pas dans le modèle
    /// canonique T1** — à sa place, T1 pose « Branchement non accessible en tout temps ? ».
    /// C'est la démonstration de ce que `COTATION DEFauts` venait d'établir : les
    /// territoires ont leurs propres questions, et le modèle T1 n'est pas leur somme.
    ///
    /// **Trois** territoires la posent, et les trois l'écrivent différemment :
    ///
    /// | Territoire | Libellé exact | Article |
    /// |---|---|---|
    /// | T2 | `Etude jusqu'au branchement ?` — sans accent, apostrophe droite | ARTICLE 21 |
    /// | T10 | `Etude jusqu’au branchement ?` — sans accent, apostrophe **courbe** U+2019 | ARTICLE 9.1 |
    /// | VGP | `Étude jusqu'au branchement ?` — **É accentué**, apostrophe droite | ARTICLE 9 |
    ///
    /// Sept mots, trois orthographes. C'est la quatrième divergence de ce genre relevée
    /// dans la série, et la plus nette.
    ///
    /// ## Quatre autorités, et la réponse n'est pas dans le plan
    ///
    /// | Où | Quoi | Source |
    /// |---|---|---|
    /// | **section I** — Objet de la demande | l'étendue **commandée** de l'ITV | le **devis**, poste 2.2 |
    /// | **section II** — Positionnement | le parcours et le **branchement à l'égout** | rédaction + connaissance du site |
    /// | **section V** — Conclusions | **interdit** d'y décrire le parcours ou l'arrivée à l'égout | `conclusions_style.md` |
    /// | **le plan** | jusqu'où le **dessin** va | ce mode |
    ///
    /// Les deux interdits de style sont textuels, et ils visent précisément cette
    /// question : « **Ne décris pas le parcours** ni où le réseau commence dans les
    /// conclusions (ça va en II. Positionnement) : pas de […] « jusqu'au branchement à
    /// l'égout sous la rue… » », et « **Pas de phrase** « L'inspection s'est poursuivie
    /// jusqu'à l'arrivée à l'égout, confirmant le raccordement… » ».
    ///
    /// Ce n'est donc **pas** interdit de le dire : c'est interdit de le dire **là**. La
    /// réponse va en section II, et son étendue commandée vient du devis.
    ///
    /// ## Et le dessin n'est pas l'étude
    ///
    /// Ce mode lit jusqu'où le **dessin** va — en déléguant à
    /// <see cref="LimiteProprieteRules.EstLimite"/> pour la boîte et à
    /// <see cref="BranchementRectiligneRules.EstEgout"/> pour l'égout. Mais un plan peut
    /// s'arrêter à la limite quand l'ITV est allée plus loin, et l'inverse. Le verdict
    /// porte sur le trait, la question porte sur l'intervention : l'écart est nommé, pas
    /// comblé.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class EtudeJusquAuBranchementRules
    {
        private const string Separateur = "·";

        /// <summary>
        /// Les trois territoires qui posent la question, avec leur libellé **verbatim**.
        /// Relevés dans `constat_article_index.json`, constat `regard_limite_propriete`.
        /// </summary>
        // ATTENTION, ne pas « corriger » les deux libelles ci-dessous : celui de T10
        // porte l'apostrophe COURBE U+2019 et celui de VGP le E ACCENTUE, tels que le
        // referentiel les ecrit. Ce sont les SEULES chaines de ce fichier au-dessus de
        // U+00FF, et elles ne sont JAMAIS imprimees -- Description() les decrit a leur
        // place, et le banc verifie qu'aucun texte produit ne les porte.
        public static readonly ReadOnlyCollection<TerritoireEtude> LesTroisQuiLaPosent =
            new ReadOnlyCollection<TerritoireEtude>(new List<TerritoireEtude>
            {
                new TerritoireEtude { Code = "T2",
                    Libelle = "Etude jusqu'au branchement ?",
                    Article = "ARTICLE 21" },
                new TerritoireEtude { Code = "T10",
                    Libelle = "Etude jusqu’au branchement ?",
                    Article = "ARTICLE 9.1" },
                new TerritoireEtude { Code = "VGP",
                    Libelle = "Étude jusqu'au branchement ?",
                    Article = "ARTICLE 9" }
            });

        /// <summary>
        /// Ce que T1 pose **à la place**, dans le même constat. La preuve que le modèle
        /// canonique n'est pas la somme des territoires.
        /// </summary>
        public const string CeQueT1PoseALaPlace =
            "Branchement non accessible en tout temps ?";

        /// <summary>
        /// Les quatre autorités, et ce que chacune décide. Dans l'ordre du rapport.
        /// </summary>
        public static readonly ReadOnlyCollection<string> LesQuatreAutorites =
            new ReadOnlyCollection<string>(new List<string>
            {
                "section I, Objet de la demande : l'etendue COMMANDEE de l'ITV, source"
                    + " le DEVIS (poste 2.2)",
                "section II, Positionnement : le parcours et le branchement a l'egout,"
                    + " source la redaction et la connaissance du site",
                "section V, Conclusions : INTERDIT d'y decrire le parcours ou l'arrivee a"
                    + " l'egout (conclusions_style.md)",
                "le plan : jusqu'ou le DESSIN va -- ce mode, et rien de plus"
            });

        /// <summary>
        /// Les deux interdits de style, cités verbatim. Ils visent cette question.
        /// </summary>
        public static readonly ReadOnlyCollection<string> LesDeuxInterditsDeStyle =
            new ReadOnlyCollection<string>(new List<string>
            {
                "Ne decris pas le parcours ni ou le reseau commence dans les conclusions"
                    + " (ca va en II. Positionnement) : pas de « jusqu'au branchement a"
                    + " l'egout sous la rue... »",
                "Pas de phrase « L'inspection s'est poursuivie jusqu'a l'arrivee a"
                    + " l'egout, confirmant le raccordement... »"
            });

        /// <summary>Combien de territoires posent la question. Compté.</summary>
        public static int CombienLaPosent() { return LesTroisQuiLaPosent.Count; }

        /// <summary>Le territoire de ce code parmi les trois, ou null.</summary>
        public static TerritoireEtude Trouver(string code)
        {
            string c = (code ?? string.Empty).Trim();
            if (c.Length == 0) return null;
            foreach (TerritoireEtude t in LesTroisQuiLaPosent)
            {
                if (string.Equals(t.Code, c, StringComparison.OrdinalIgnoreCase)) return t;
            }
            return null;
        }

        /// <summary>Ce territoire pose-t-il la question ?</summary>
        public static bool DemandeLEtude(string code) { return Trouver(code) != null; }

        /// <summary>
        /// Les trois libellés sont-ils tous différents ? Vrai — et c'est le constat.
        /// Calculé, pour qu'un alignement futur de la source le rende faux.
        /// </summary>
        public static bool LesTroisLibellesDifferent()
        {
            List<string> vus = new List<string>();
            foreach (TerritoireEtude t in LesTroisQuiLaPosent)
            {
                if (vus.Contains(t.Libelle)) return false;
                vus.Add(t.Libelle);
            }
            return true;
        }

        /// <summary>
        /// Les trois libellés ramenés à une seule forme — minuscules, sans accent,
        /// apostrophe courbe ramenée à la droite. Sert à prouver qu'ils ne diffèrent **que**
        /// par l'orthographe, et disent bien la même chose.
        /// </summary>
        public static string FormeNormalisee(string libelle)
        {
            string s = (libelle ?? string.Empty).Trim().ToLowerInvariant();
            s = s.Replace('’', '\'');
            return BoiteBranchementRules.SansAccent(s);
        }

        /// <summary>
        /// Les trois libellés disent-ils la même chose, une fois normalisés ? Vrai.
        /// </summary>
        public static bool LesTroisDisentLaMemeChose()
        {
            string reference = null;
            foreach (TerritoireEtude t in LesTroisQuiLaPosent)
            {
                string f = FormeNormalisee(t.Libelle);
                if (reference == null) reference = f;
                else if (!string.Equals(reference, f, StringComparison.Ordinal))
                    return false;
            }
            return reference != null;
        }

        /// <summary>
        /// Jusqu'où le **dessin** va. Une canalisation qui aboutit à un repère d'égout
        /// l'emporte ; à défaut, une boîte reconnue dit « jusqu'à la limite » ; sinon le
        /// dessin reste en deçà.
        /// </summary>
        public static ExtensionDuDessin Juger(int limites, int egouts,
                                              int canauxVersEgout)
        {
            if (limites < 0 || egouts < 0 || canauxVersEgout < 0)
                return ExtensionDuDessin.NonControlable;
            if (canauxVersEgout > 0) return ExtensionDuDessin.JusquALEgout;
            if (limites > 0) return ExtensionDuDessin.JusquALaLimite;
            if (egouts > 0) return ExtensionDuDessin.JusquALEgout;
            return ExtensionDuDessin.EnDeca;
        }

        /// <summary>L'extension, en clair.</summary>
        public static string NomExtension(ExtensionDuDessin e)
        {
            switch (e)
            {
                case ExtensionDuDessin.JusquALEgout:
                    return "le DESSIN va jusqu'a l'egout";
                case ExtensionDuDessin.JusquALaLimite:
                    return "le DESSIN va jusqu'a la limite, et pas au-dela";
                case ExtensionDuDessin.EnDeca:
                    return "le DESSIN n'atteint pas la limite";
                default: return "extension du dessin non controlable";
            }
        }

        /// <summary>Ce que ça veut dire, et ce que ça ne dit pas.</summary>
        public static string Explication(ExtensionDuDessin e)
        {
            switch (e)
            {
                case ExtensionDuDessin.JusquALEgout:
                    return "Une canalisation aboutit a un repere d'egout, ou un tel repere"
                         + " est pose : le trace va jusqu'au branchement. Mais LE DESSIN"
                         + " N'EST PAS L'ETUDE. Un plan peut porter l'egout parce que le"
                         + " fond cadastral le donne, ou parce que le redacteur l'a"
                         + " ajoute, sans que la camera y soit allee. L'etendue COMMANDEE"
                         + " est au devis, poste 2.2, et c'est la section I qui la dit.";
                case ExtensionDuDessin.JusquALaLimite:
                    return "Une boite de branchement est reconnue, et rien ne la prolonge"
                         + " vers l'egout. C'est le cas LE PLUS COURANT, et il ne repond"
                         + " pas a la question : un plan s'arrete tres souvent a la limite"
                         + " de propriete parce que c'est la que s'arrete la"
                         + " responsabilite du proprietaire, non parce que l'etude s'y"
                         + " serait arretee. COTATION MATerialisation avait fait le meme"
                         + " constat sur le fond cadastral.";
                case ExtensionDuDessin.EnDeca:
                    return "Aucune boite de branchement reconnue : le dessin n'atteint"
                         + " meme pas la limite. La question « etude jusqu'au"
                         + " branchement ? » recevrait donc « non » du plan -- mais c'est"
                         + " le plan qui ne va pas jusque-la, et COTATION LIMite a deja"
                         + " dit que l'absence de boite AU PLAN n'est pas une absence de"
                         + " boite sur le terrain.";
                default:
                    return "Des comptes negatifs ont ete passes : rien n'est juge. Un"
                         + " compte d'ouvrages n'est pas une mesure approximative, c'est"
                         + " un entier ou rien -- un negatif signale une erreur de lecture"
                         + " en amont, pas un plan pauvre. Le mode prefere donc se taire"
                         + " plutot que de rendre « en deca », qui serait une reponse a"
                         + " une question que personne n'a pu poser correctement.";
            }
        }

        /// <summary>Le verdict, qui tient compte du territoire.</summary>
        public static VerdictEtude Juger(string territoire, ExtensionDuDessin extension)
        {
            if (!DemandeLEtude(territoire)) return VerdictEtude.NonDemandee;
            return extension == ExtensionDuDessin.NonControlable
                ? VerdictEtude.LeDessinSeTait : VerdictEtude.LeDessinRepond;
        }

        /// <summary>Le nom du verdict.</summary>
        public static string NomVerdict(VerdictEtude v)
        {
            switch (v)
            {
                case VerdictEtude.LeDessinRepond:
                    return "le dessin repond, et ce n'est pas l'etude";
                case VerdictEtude.LeDessinSeTait:
                    return "le dessin ne porte rien d'exploitable";
                default: return "ce territoire ne pose pas la question";
            }
        }

        /// <summary>
        /// La nature de la question, et pourquoi elle n'est pas dans le modèle T1.
        /// </summary>
        public static string UneQuestionSurLePerimetre()
        {
            return "UNE QUESTION SUR LE PERIMETRE, PAS SUR UN OUVRAGE. « Etude jusqu'au"
                 + " branchement ? » ne porte sur aucun ouvrage : elle demande si"
                 + " l'investigation EST ALLEE jusque-la. C'est la premiere question de"
                 + " cette serie qui interroge l'etude elle-meme -- et la premiere qui"
                 + " N'EXISTE PAS DANS LE MODELE CANONIQUE T1. A sa place, T1 pose « "
                 + CeQueT1PoseALaPlace + " ». C'est la demonstration de ce que COTATION"
                 + " DEFauts venait d'etablir : les territoires ont leurs propres"
                 + " questions, et le modele T1 n'est pas leur somme. "
                 + CombienLaPosent().ToString(CultureInfo.InvariantCulture)
                 + " territoires la posent, et aucun d'eux n'est T1.";
        }

        /// <summary>Sept mots, trois orthographes.</summary>
        public static string SeptMotsTroisOrthographes()
        {
            string s = "SEPT MOTS, TROIS ORTHOGRAPHES. Les "
                 + CombienLaPosent().ToString(CultureInfo.InvariantCulture)
                 + " territoires qui posent la question l'ecrivent chacun autrement, et"
                 + " les trois libelles sont "
                 + (LesTroisLibellesDifferent() ? "bien tous DIFFERENTS"
                                                : "identiques, contre toute attente")
                 + " alors qu'ils "
                 + (LesTroisDisentLaMemeChose() ? "disent la MEME chose une fois"
                                                  + " normalises"
                                                : "ne disent meme pas la meme chose")
                 + " : ";
            List<string> parts = new List<string>();
            foreach (TerritoireEtude t in LesTroisQuiLaPosent)
            {
                // Le libelle BRUT n'est pas imprime : celui de T10 porte une apostrophe
                // courbe U+2019, AU-DESSUS du plafond du gabarit. Il est DECRIT.
                parts.Add(t.Code + " " + Description(t) + " (" + t.Article + ")");
            }
            s += string.Join(" ; ", parts.ToArray());
            return s + ". T2 ecrit sans accent et avec l'apostrophe droite, T10 sans"
                 + " accent et avec l'apostrophe COURBE U+2019, VGP avec le E ACCENTUE et"
                 + " l'apostrophe droite. C'est la quatrieme divergence d'orthographe"
                 + " relevee dans cette serie, apres les quatre mots de la boite, les deux"
                 + " longueurs du dispositif et les deux libelles de la modification --"
                 + " et la plus nette, parce qu'ici rien ne change QUE l'orthographe.";
        }

        /// <summary>
        /// Le libellé **décrit** plutôt que cité : « sans accent, apostrophe droite »…
        ///
        /// Et ce détour n'est pas une coquetterie : le libellé de T10 porte une
        /// **apostrophe courbe U+2019**, qui est **au-dessus du plafond U+00FF** du
        /// gabarit. L'imprimer tel quel violerait la règle que tout le dépôt respecte ; le
        /// réécrire avec une apostrophe droite falsifierait un relevé. Il est donc gardé
        /// **verbatim dans la donnée** — là où le banc le confronte — et **décrit** dans
        /// le texte produit, ce qui dit mieux ce qui diffère que le caractère lui-même.
        /// </summary>
        public static string Description(TerritoireEtude t)
        {
            if (t == null) return "libelle inconnu";
            string lib = t.Libelle ?? string.Empty;
            bool accent = lib.IndexOf('\u00c9') >= 0 || lib.IndexOf('\u00e9') >= 0;
            bool courbe = lib.IndexOf('\u2019') >= 0;
            return "« Etude jusqu'au branchement ? » ecrit "
                 + (accent ? "AVEC le E accentue" : "sans accent")
                 + " et avec l'apostrophe "
                 + (courbe ? "COURBE U+2019" : "droite");
        }

        /// <summary>
        /// Le constat que ce détour a fait surgir.
        /// </summary>
        public const string LApostropheDeT10DepasseLePlafond =
            "ET LE LIBELLE DE T10 PORTE UN CARACTERE QUE LE GABARIT NE SAIT PAS RENDRE."
            + " Son apostrophe est l'APOSTROPHE COURBE U+2019, pas la droite U+0027 : elle"
            + " est AU-DESSUS du plafond U+00FF que tout le depot respecte, et que le banc"
            + " verifie sur chaque texte produit. Deux mauvaises issues se presentaient :"
            + " l'imprimer tel quel, et violer la regle ; la reecrire avec une apostrophe"
            + " droite, et falsifier un releve. Aucune n'est prise. Le libelle est garde"
            + " VERBATIM dans la donnee, ou le banc confronte les trois, et il est DECRIT"
            + " dans le texte produit -- « sans accent et avec l'apostrophe courbe"
            + " U+2019 » --, ce qui dit mieux ce qui differe que le caractere lui-meme."
            + " C'est le meme plafond qui avait impose « dH » au lieu de « delta-H » et le"
            + " tiret ASCII au lieu du vrai signe moins ; la difference est qu'ici le"
            + " caractere vient du REFERENTIEL, non de l'app.";

        /// <summary>Les quatre autorités, et l'interdit de style qui les ordonne.</summary>
        public static string QuatreAutoritesEtDeuxInterdits()
        {
            return "QUATRE AUTORITES, ET LA REPONSE N'EST PAS DANS LE PLAN. "
                 + string.Join(" ; ", Tableau(LesQuatreAutorites))
                 + ". Et deux interdits de style de conclusions_style.md visent"
                 + " precisement cette question : « "
                 + string.Join(" » et « ", Tableau(LesDeuxInterditsDeStyle))
                 + " ». Ce n'est donc PAS interdit de le dire : c'est interdit de le dire"
                 + " LA. La reponse va en section II, Positionnement, ou"
                 + " sections_rapport_sources.md place « le parcours du reseau, le"
                 + " branchement a l'egout » ; et l'etendue COMMANDEE vient du devis,"
                 + " poste 2.2, par la section I.";
        }

        /// <summary>L'ecart central, nomme et non comble.</summary>
        public const string LeDessinNestPasLEtude =
            "LE DESSIN N'EST PAS L'ETUDE, ET C'EST TOUT L'ECART DE CE MODE. Il lit jusqu'ou"
            + " le TRAIT va -- la boite par LimiteProprieteRules.EstLimite, l'egout par"
            + " BranchementRectiligneRules.EstEgout, deux recogniseurs deja ecrits. Mais un"
            + " plan peut s'arreter a la limite quand l'ITV est allee plus loin, et il peut"
            + " porter l'egout sans que la camera y soit entree -- le fond cadastral le"
            + " donne, ou le redacteur l'a ajoute. Le verdict porte sur le TRAIT, la"
            + " question porte sur l'INTERVENTION. L'ecart est nomme, pas comble : le"
            + " combler demanderait de savoir ce qui a ete commande, et ca n'est pas sur le"
            + " plan.";

        /// <summary>Ce qui est controle ailleurs.</summary>
        public const string HorsControle =
            "HORS CONTROLE ICI. L'etendue commandee de l'ITV est au DEVIS, poste 2.2, et la"
            + " section I du rapport la dit : ce mode ne la lit pas. La couverture des"
            + " annotations d'ITV est dans COTATION ITV, qui juge si ce qui a ete inspecte"
            + " est annote -- une autre question que celle de savoir jusqu'ou on est alle."
            + " Le perimetre des essais est dans COTATION ESSais. Et la presence de la"
            + " boite elle-meme est dans COTATION LIMite et COTATION BPE, dont ce mode"
            + " REUTILISE la reconnaissance sans la rejuger.";

        /// <summary>Pourquoi ce mode ne dessine rien.</summary>
        public const string PourquoiAucunDessin =
            "AUCUN DESSIN. Ce mode mesure le BORD du dessin : il serait absurde qu'il le"
            + " deplace. Et il n'a aucun verdict de conformite a poser -- la question"
            + " n'oppose pas un attendu a un constate, elle demande un PERIMETRE, dont la"
            + " reponse est au devis et se redige en section II. Trentieme passage de suite"
            + " sans rien dessiner, et le plus clair sur sa raison : on n'annote pas une"
            + " etendue d'intervention sur un plan d'ouvrages.";

        /// <summary>Le bilan.</summary>
        public static string Bilan(BilanEtude bilan)
        {
            if (bilan == null) return "Aucun bilan.";
            ExtensionDuDessin e = Juger(bilan.Limites, bilan.Egouts,
                                        bilan.CanauxVersEgout);
            string s = bilan.Limites.ToString(CultureInfo.InvariantCulture)
                     + " boite(s) " + Separateur + " "
                     + bilan.Egouts.ToString(CultureInfo.InvariantCulture)
                     + " repere(s) d'egout " + Separateur + " "
                     + bilan.CanauxVersEgout.ToString(CultureInfo.InvariantCulture)
                     + " canalisation(s) vers l'egout, sur "
                     + bilan.Ouvrages.ToString(CultureInfo.InvariantCulture)
                     + " ouvrage(s)";
            s += " " + Separateur + " " + NomExtension(e);
            TerritoireEtude t = Trouver(bilan.Territoire);
            if (t != null)
            {
                s += " " + Separateur + " " + t.Code + " pose la question, "
                   + Description(t) + " (" + t.Article + ")";
            }
            return s;
        }

        private static string[] Tableau(ReadOnlyCollection<string> l)
        {
            string[] t = new string[l.Count];
            for (int i = 0; i < l.Count; i++) t[i] = l[i];
            return t;
        }
    }
}
