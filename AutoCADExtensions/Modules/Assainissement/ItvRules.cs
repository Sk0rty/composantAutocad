using System;
using System.Collections.Generic;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Ce qu'un passage de contrôle d'ITV a trouvé sur le plan.</summary>
    public sealed class BilanItv
    {
        /// <summary>Annotations lues sur le calque des observations.</summary>
        public int Annotations;
        /// <summary>Lignes d'observation au vocabulaire contrôlé.</summary>
        public int AuVocabulaire;
        /// <summary>Lignes d'observation hors vocabulaire contrôlé.</summary>
        public int HorsVocabulaire;
        /// <summary>Les premières lignes hors vocabulaire, pour les nommer.</summary>
        public List<string> Fautives = new List<string>();
        /// <summary>Tronçons enterrés : le périmètre de l'ITV.</summary>
        public int Troncons;
        /// <summary>Longueur développée enterrée (m).</summary>
        public double LongueurM;
        /// <summary>Observations portant une sévérité.</summary>
        public int AvecSeverite;
        /// <summary>Observations portant une famille.</summary>
        public int AvecFamille;
        /// <summary>Annotations portant la marque de leur tronçon.</summary>
        public int Marquees;
        /// <summary>Annotations sans marque : antérieures au marquage, ou posées sans tronçon.</summary>
        public int NonMarquees;
        /// <summary>Tronçons portant au moins une observation marquée.</summary>
        public int TronconsAvecObs;
        /// <summary>Les tronçons sans observation marquée, par leur repère amont.</summary>
        public List<string> Muets = new List<string>();
    }

    /// <summary>
    /// L'inspection télévisée : ce que le plan peut contrôler de ce qu'elle a produit.
    ///
    /// **Ici le référentiel est abondant, et c'est un autre problème.** Contrairement à la
    /// signalisation ou aux essais, l'ITV est le cœur du métier AROD : le vocabulaire
    /// contrôlé, la codification NF EN 13508-2 portée par `canalyse_codes_defauts.json`,
    /// les trames de rapport, le poste 2.2 du devis. Mais tout cela vit dans le **dossier
    /// d'inspection**, pas dans le dessin. Ce que le dessin porte, ce sont les
    /// **observations** posées sur `A700-OBSERVATIONS` par la commande `DEFAUT` — et c'est
    /// de cela, et de cela seulement, que ce passage parle.
    ///
    /// **Le vocabulaire est aligné, et vérifié dans les deux sens.** Les treize libellés de
    /// <see cref="DefautRules.Catalogue"/> et les trois familles de
    /// <see cref="DefautRules.Familles"/> sont exactement ceux du vocabulaire contrôlé
    /// (`vocabulaire_controle_arod.md` §3), dans son ordre. Le banc le prouve libellé par
    /// libellé plutôt que de le supposer : c'est la condition pour que
    /// `arod-redaction-rapport` lise le plan, et le référentiel le demande explicitement
    /// (« → aligner … sur ce lexique »).
    ///
    /// **Le contrôle, lui, porte sur deux choses que seul le dessin sait.**
    ///
    /// 1. **Le vocabulaire effectivement écrit.** `DEFAUT` pose des libellés du catalogue,
    ///    mais rien n'empêche un MTEXT tapé à la main sur le calque des observations. Une
    ///    ligne qui ne correspond à aucun des treize libellés ni à aucune des trois
    ///    familles est **muette pour la chaîne de rédaction** : elle sera sur le plan et
    ///    absente du rapport.
    /// 2. **Le périmètre** : combien de tronçons enterrés, sur quelle longueur — ce qui
    ///    alimente le poste 2.2 du devis d'inspection.
    ///
    /// 3. **La couverture**, tronçon par tronçon, depuis le **marquage** que `DEFAUT`
    ///    inscrit désormais dans chaque annotation : le handle de la canalisation
    ///    concernée. Au métrage il est gratuit — le tronçon est déjà désigné pour relever
    ///    la distance ; au clic il est demandé, et Entrée passe.
    ///
    /// **Et la couverture n'est fiable que si tout est marqué.** Les annotations posées
    /// avant ce marquage, et celles où l'opérateur a passé la désignation, rendent le
    /// résultat **incomplet** — pas faux : un tronçon compté muet peut porter une
    /// observation non marquée. Le passage le dit à chaque fois, parce qu'un inventaire
    /// incomplet lu comme complet est pire que pas d'inventaire. Voir
    /// <see cref="MarquageEtHeritage"/>.
    ///
    /// **Et la réserve capitale, qui est tout le sens de ce passage :** un tronçon sans
    /// observation est soit **sain**, soit **non inspecté**, et *le plan ne sait pas
    /// lequel*. L'absence d'observation n'est pas un constat de conformité. Le dessin ne
    /// porte pas la trace du passage de la caméra — seulement celle de ce qu'elle a
    /// trouvé.
    ///
    /// **Trois manques du référentiel, dont deux déjà documentés** et un nouveau :
    ///
    /// | Manque | État |
    /// |---|---|
    /// | la correspondance **défaut → famille** | absente du vocabulaire, qui donne les deux listes et pas le lien — et prévoit même la « **combinaison** » |
    /// | la **sévérité** 1–5 selon EN 13508-2 | son catalogue (`obsSev`) n'est pas porté dans l'extension : elle est **saisie**, jamais déduite |
    /// | la **table des codes EN 13508-2** | le modèle de données de Canalyse a bien un champ `code` et la codification existe en propre, mais **aucune table ne dit quel code va avec lequel des treize libellés AROD** |
    ///
    /// **Ce passage ne dessine rien**, dixième de suite : il lit ce que `DEFAUT` a posé.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class ItvRules
    {
        /// <summary>
        /// Découpe une annotation en lignes d'observation : séparateur de paragraphe MTEXT
        /// <c>\P</c> et retours à la ligne. Les lignes vides sont écartées.
        ///
        /// Le texte attendu est le texte **brut** d'un MTEXT, sans ses codes de mise en
        /// forme — voir <see cref="LimiteDeLecture"/>.
        /// </summary>
        public static List<string> Lignes(string texte)
        {
            List<string> sortie = new List<string>();
            if (string.IsNullOrEmpty(texte)) return sortie;

            string t = texte.Replace("\\P", "\n").Replace("\r", "\n");
            foreach (string brut in t.Split('\n'))
            {
                string l = brut.Trim();
                if (l.Length > 0) sortie.Add(l);
            }
            return sortie;
        }

        /// <summary>
        /// Retire la sévérité collée au libellé — <c>fissures (3/5)</c> devient
        /// <c>fissures</c>.
        ///
        /// Ne retire que la forme exacte que <see cref="DefautRules.Etiquette"/> écrit :
        /// une parenthèse finale contenant un chiffre de 1 à 5, une barre oblique et un 5.
        /// Toute autre parenthèse est laissée en place — ce n'est pas une sévérité, et la
        /// supprimer masquerait du texte.
        /// </summary>
        public static string SansSeverite(string ligne)
        {
            if (string.IsNullOrEmpty(ligne)) return ligne;
            string l = ligne.TrimEnd();
            if (l.Length < 6 || l[l.Length - 1] != ')') return ligne;

            int ouvre = l.LastIndexOf('(');
            if (ouvre <= 0) return ligne;
            string dedans = l.Substring(ouvre + 1, l.Length - ouvre - 2);
            if (dedans.Length != 3 || dedans[1] != '/' || dedans[2] != '5') return ligne;
            if (dedans[0] < '1' || dedans[0] > '5') return ligne;

            return l.Substring(0, ouvre).TrimEnd();
        }

        /// <summary>
        /// La sévérité portée par une ligne, ou **zéro** quand elle n'en porte pas.
        /// Jamais déduite : seulement lue.
        /// </summary>
        public static int Severite(string ligne)
        {
            if (string.IsNullOrEmpty(ligne)) return 0;
            string l = ligne.TrimEnd();
            if (l.Length < 6 || l[l.Length - 1] != ')') return 0;
            int ouvre = l.LastIndexOf('(');
            if (ouvre <= 0) return 0;
            string dedans = l.Substring(ouvre + 1, l.Length - ouvre - 2);
            if (dedans.Length != 3 || dedans[1] != '/' || dedans[2] != '5') return 0;
            if (dedans[0] < '1' || dedans[0] > '5') return 0;
            return dedans[0] - '0';
        }

        /// <summary>
        /// Cette ligne est-elle au vocabulaire contrôlé ? Vrai pour un des treize libellés
        /// de défaut **ou** une des trois familles, sévérité retirée.
        ///
        /// Les deux listes sont lues chez <see cref="DefautRules"/> et jamais recopiées.
        /// La comparaison ignore la casse, parce qu'un plan ancien peut porter une
        /// capitale initiale, mais **pas les accents** : « depot dur incruste » n'est pas
        /// le libellé du vocabulaire, et le laisser passer rendrait le contrôle inutile.
        /// </summary>
        public static bool AuVocabulaire(string ligne)
        {
            string l = SansSeverite(ligne);
            if (string.IsNullOrWhiteSpace(l)) return false;
            l = l.Trim();

            foreach (Defaut d in DefautRules.Catalogue)
            {
                if (string.Equals(l, d.Libelle, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            foreach (Defaut f in DefautRules.Familles)
            {
                if (string.Equals(l, f.Libelle, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        /// <summary>Cette ligne est-elle une des trois familles ?</summary>
        public static bool EstFamille(string ligne)
        {
            string l = SansSeverite(ligne);
            if (string.IsNullOrWhiteSpace(l)) return false;
            l = l.Trim();
            foreach (Defaut f in DefautRules.Familles)
            {
                if (string.Equals(l, f.Libelle, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Les lignes d'une annotation qui ne sont pas au vocabulaire contrôlé. Liste vide
        /// quand tout est conforme.
        /// </summary>
        public static List<string> HorsVocabulaire(string texte)
        {
            List<string> sortie = new List<string>();
            foreach (string l in Lignes(texte))
            {
                if (!AuVocabulaire(l)) sortie.Add(l);
            }
            return sortie;
        }

        /// <summary>
        /// La couverture est-elle **fiable** ? Seulement quand toutes les annotations
        /// portent la marque de leur tronçon.
        ///
        /// Une seule annotation non marquée suffit à la rendre incomplète : le tronçon
        /// qu'elle concerne serait compté muet alors qu'il porte une observation. Le
        /// résultat n'est donc pas faux, il est **incomplet** — et il faut le dire, parce
        /// qu'un inventaire incomplet lu comme complet est pire que pas d'inventaire.
        /// </summary>
        public static bool CouvertureFiable(BilanItv b)
        {
            return b != null && b.NonMarquees == 0;
        }

        /// <summary>
        /// La couverture de l'inspection, tronçon par tronçon. Null quand il n'y a pas de
        /// tronçon à couvrir.
        /// </summary>
        public static string Couverture(BilanItv b)
        {
            if (b == null || b.Troncons <= 0) return null;

            int muets = b.Troncons - b.TronconsAvecObs;
            if (muets < 0) muets = 0;

            string t = "COUVERTURE : " + b.TronconsAvecObs.ToString(
                           CultureInfo.InvariantCulture)
                     + " troncon(s) sur " + b.Troncons.ToString(CultureInfo.InvariantCulture)
                     + " portent une observation marquee";

            if (muets > 0)
            {
                t += " ; " + Compte(muets, "troncon sans observation",
                                    "troncons sans observation");
                if (b.Muets != null && b.Muets.Count > 0)
                {
                    int montre = b.Muets.Count > MaxVues ? MaxVues : b.Muets.Count;
                    List<string> cites = new List<string>();
                    for (int i = 0; i < montre; i++) cites.Add(b.Muets[i]);
                    t += " (" + string.Join(", ", cites.ToArray());
                    if (b.Muets.Count > montre)
                    {
                        t += " et " + (b.Muets.Count - montre).ToString(
                            CultureInfo.InvariantCulture) + " autre"
                           + (b.Muets.Count - montre > 1 ? "s" : "");
                    }
                    t += ")";
                }
            }
            t += ".";

            if (!CouvertureFiable(b))
            {
                t += " ATTENTION, INCOMPLETE : "
                   + Compte(b.NonMarquees, "annotation n'est pas marquee",
                            "annotations ne sont pas marquees")
                   + ", donc un troncon compte comme muet peut en porter une. Voir plus"
                   + " bas.";
            }
            return t;
        }

        /// <summary>
        /// La réserve capitale : l'absence d'observation n'est pas un constat de
        /// conformité.
        /// </summary>
        public const string AbsenceNestPasConformite =
            "RESERVE CAPITALE : un troncon SANS OBSERVATION est soit SAIN, soit NON"
            + " INSPECTE, et le plan NE SAIT PAS LEQUEL. L'absence d'observation n'est donc"
            + " pas un constat de conformite, et le marquage n'y change rien : il dit"
            + " QUELS troncons portent une observation, pas lesquels ont ete INSPECTES. Le"
            + " dessin ne porte pas la trace du passage de la camera : seulement celle de"
            + " ce qu'elle a trouve. C'est au dossier d'inspection de dire ce qui a ete vu.";

        /// <summary>Le vocabulaire est aligné, et pourquoi cela compte.</summary>
        public const string VocabulaireAligne =
            "VOCABULAIRE ALIGNE : les treize libelles de defaut et les trois familles que"
            + " l'extension pose sont exactement ceux du vocabulaire controle"
            + " (vocabulaire_controle_arod.md S3), dans son ordre, et le banc le prouve"
            + " libelle par libelle plutot que de le supposer. C'est la condition pour que"
            + " arod-redaction-rapport lise le plan, et le referentiel le demande en propres"
            + " termes : « aligner ... sur ce lexique ». Une ligne hors vocabulaire est"
            + " MUETTE pour la chaine de redaction : elle sera sur le plan et absente du"
            + " rapport.";

        /// <summary>La correspondance défaut → famille, absente des sources.</summary>
        public const string CorrespondanceFamilleAbsente =
            "LA CORRESPONDANCE DEFAUT -> FAMILLE N'EST PAS DANS LES SOURCES. Le vocabulaire"
            + " donne les treize libelles ET les trois familles -- structurel, etancheite,"
            + " fonctionnement hydraulique -- mais PAS le lien entre eux, et il prevoit meme"
            + " la « combinaison », donc un defaut peut en porter plusieurs. La deviner"
            + " serait inventer une donnee metier : la famille est donc SAISIE et"
            + " facultative, ici comme dans la commande DEFAUT.";

        /// <summary>La sévérité, lue et jamais déduite.</summary>
        public const string SeveriteJamaisDeduite =
            "LA SEVERITE EST LUE, JAMAIS DEDUITE. Le modele maison la note de 1 a 5 selon"
            + " EN 13508-2, par defaut depuis un catalogue (obsSev dans l'app) qui n'est PAS"
            + " porte dans l'extension. Elle est donc saisie a la pose et seulement RELUE"
            + " ici, au format que DEFAUT ecrit -- « fissures (3/5) ». Une parenthese d'une"
            + " autre forme n'est pas prise pour une severite et reste dans le texte :"
            + " l'effacer masquerait ce que l'analyste a ecrit.";

        /// <summary>
        /// Le manque nouveau : la codification existe, la table de correspondance non.
        /// </summary>
        public const string CodesEn13508SansTable =
            "AUCUNE TABLE NE RELIE LES TREIZE LIBELLES AUX CODES NF EN 13508-2. La"
            + " codification existe en propre dans l'ecosysteme"
            + " (canalyse_codes_defauts.json), et le modele de donnees de Canalyse porte"
            + " bien un champ « code » dans ses observations -- mais rien ne dit QUEL code va"
            + " avec LEQUEL des treize libelles AROD. Ce passage ne code donc aucune"
            + " observation : il verifie le libelle, pas le code. Une table de"
            + " correspondance, meme partielle, rendrait le codage automatique -- elle est a"
            + " ecrire du cote du referentiel, pas a deviner ici.";

        /// <summary>
        /// Une référence cassée trouvée en chemin, signalée parce qu'elle touche ce sujet.
        /// </summary>
        public const string ReferenceCassee =
            "TROUVE EN CHEMIN, et signale parce que cela touche ce sujet : le SKILL.md de"
            + " canalyse-entrainement renvoie, pour le « vocabulaire defauts / EN 13508-2 »,"
            + " a « data/lexique_defauts_en13508.md ». Ce fichier N'EXISTE PAS -- le dossier"
            + " data/ du skill n'existe pas non plus, il ne contient que son SKILL.md. La"
            + " reference est donc morte, et c'est peut-etre la table de correspondance qui"
            + " manque ci-dessus. A corriger du cote du referentiel.";

        /// <summary>
        /// Le constat qui limite la couverture : une observation ne dit pas quel tronçon
        /// elle concerne.
        /// </summary>
        public const string MarquageEtHeritage =
            "LE MARQUAGE EXISTE DESORMAIS : DEFAUT inscrit dans chaque annotation le HANDLE"
            + " de la canalisation qu'elle concerne, et c'est ce qui rend la couverture"
            + " ci-dessus calculable. Au METRAGE le marquage est gratuit -- le troncon est"
            + " deja designe pour relever la distance ; au CLIC il est demande, et Entree"
            + " passe. DEUX CAS RESTENT NON MARQUES, et ils ne sont pas des erreurs : les"
            + " annotations posees AVANT ce marquage, et celles ou l'operateur a passe la"
            + " designation. Elles rendent la couverture INCOMPLETE et non fausse : un"
            + " troncon compte comme muet peut porter une observation non marquee. Pour les"
            + " rattraper, il faut reposer l'annotation ou la marquer a la main -- aucun"
            + " rattrapage automatique n'est possible, car deviner par proximite"
            + " geometrique reste ce que c'etait : une observation posee entre deux traces"
            + " appartiendrait au plus proche, ce qui n'est pas un critere.";

        /// <summary>La limite de lecture d'un MTEXT, dite plutôt que subie.</summary>
        public const string LimiteDeLecture =
            "LIMITE DE LECTURE : le controle porte sur le TEXTE BRUT d'une annotation, codes"
            + " de mise en forme MTEXT exclus. Un libelle conforme noye dans un formatage"
            + " inhabituel pourrait donc etre signale a tort -- le cas est rare, puisque"
            + " DEFAUT pose du texte simple, mais il vaut mieux le dire que le subir. Le"
            + " controle ignore la CASSE, parce qu'un plan ancien peut porter une capitale"
            + " initiale, mais PAS les accents : « depot dur incruste » n'est pas le libelle"
            + " du vocabulaire, et le laisser passer rendrait le controle inutile.";

        /// <summary>
        /// Le périmètre de l'ITV, que le plan donne. Null quand il n'y a rien.
        /// </summary>
        public static string Perimetre(BilanItv b)
        {
            if (b == null || b.Troncons <= 0) return null;

            string t = "PERIMETRE DE L'ITV : "
                     + Compte(b.Troncons, "troncon enterre", "troncons enterres");
            if (!double.IsNaN(b.LongueurM) && b.LongueurM > 0)
                t += " sur " + Nombre(b.LongueurM) + " m developpes";
            return t + ". C'est ce qui alimente le poste 2.2 « Inspection televisee » du"
                 + " devis d'inspection.";
        }

        /// <summary>
        /// Une ligne de relevé des lignes fautives. Null quand tout est au vocabulaire.
        /// </summary>
        public static string LigneHorsVocabulaire(int hors, int total, IList<string> vues)
        {
            if (hors <= 0) return null;

            string t = Compte(hors, "ligne hors vocabulaire", "lignes hors vocabulaire")
                     + " sur " + total.ToString(CultureInfo.InvariantCulture);
            if (vues != null && vues.Count > 0)
            {
                int montre = vues.Count > MaxVues ? MaxVues : vues.Count;
                List<string> citees = new List<string>();
                for (int i = 0; i < montre; i++) citees.Add("« " + vues[i] + " »");
                t += " " + Separateur + " " + string.Join(", ", citees.ToArray());
                if (vues.Count > montre)
                {
                    t += " et " + (vues.Count - montre).ToString(CultureInfo.InvariantCulture)
                       + " autre" + (vues.Count - montre > 1 ? "s" : "");
                }
            }
            return t;
        }

        /// <summary>Le bilan en clair.</summary>
        public static string Bilan(BilanItv b)
        {
            if (b == null) return null;
            if (b.Annotations == 0)
            {
                return "Aucune observation sur le calque " + CalquesArod.Observations
                     + " : rien a controler du cote de l'ITV.";
            }

            string t = Compte(b.Annotations, "annotation", "annotations") + " "
                     + Separateur + " " + Compte(b.AuVocabulaire, "ligne au vocabulaire",
                                                  "lignes au vocabulaire");
            if (b.HorsVocabulaire > 0)
            {
                t += " " + Separateur + " "
                   + Compte(b.HorsVocabulaire, "hors vocabulaire", "hors vocabulaire");
            }
            return t;
        }

        /// <summary>
        /// Ce que les observations portent en propre : sévérité et famille, toutes deux
        /// saisies. Null quand il n'y a rien à dire.
        /// </summary>
        public static string Facultatifs(BilanItv b)
        {
            if (b == null || b.Annotations == 0) return null;
            return b.AvecSeverite.ToString(CultureInfo.InvariantCulture)
                 + " observation(s) portent une severite, "
                 + b.AvecFamille.ToString(CultureInfo.InvariantCulture)
                 + " une famille. Les deux sont FACULTATIVES et SAISIES : leur absence"
                 + " n'est pas un defaut du plan.";
        }

        /// <summary>Ce que ce passage ne dit pas.</summary>
        public const string HorsControle =
            "Hors de portee. Tout ce qui vit dans le DOSSIER d'inspection et non dans le"
            + " dessin : la video, les photos, les metrages d'observation, le code"
            + " EN 13508-2 de chaque defaut, la qualification de l'operateur, et le rapport"
            + " lui-meme. Le plan ne dit pas non plus si la camera est passee -- voir la"
            + " reserve capitale -- ni si l'observation est JUSTE : il verifie qu'elle est"
            + " DICIBLE par la chaine de redaction.";

        /// <summary>Pourquoi ce passage ne dessine rien.</summary>
        public const string PourquoiAucunDessin =
            "Ce passage ne DESSINE rien, dixieme de suite : il LIT ce que la commande DEFAUT"
            + " a pose. Poser une observation est le travail de DEFAUT ; verifier qu'elle"
            + " sera lue est celui-ci.";

        /// <summary>Le séparateur des cotes du plan : le point médian du gabarit.</summary>
        private const string Separateur = "·";

        /// <summary>Combien de lignes fautives sont citées avant de compter le reste.</summary>
        private const int MaxVues = 6;

        private static string Nombre(double v)
        {
            double a = Math.Round(v, 2);
            if (a == 0.0) a = 0.0;
            return a.ToString("0.00", CultureInfo.InvariantCulture);
        }

        private static string Compte(int n, string singulier, string pluriel)
        {
            return n.ToString(CultureInfo.InvariantCulture) + " " + (n > 1 ? pluriel : singulier);
        }
    }
}
