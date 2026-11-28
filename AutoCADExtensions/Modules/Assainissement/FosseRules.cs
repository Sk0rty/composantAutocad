using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Le constat « ancienne fosse » d'un territoire, et son article.</summary>
    public sealed class ConstatFosse
    {
        /// <summary>Territoire : `T1`…`T12`, `CPS`, `VGP`.</summary>
        public string Territoire;
        /// <summary>Article du règlement, tel qu'il figure à l'index.</summary>
        public string Article;
        /// <summary>Le constat, tel qu'il est posé en question dans le classeur maître.</summary>
        public string Question;
    }

    /// <summary>Ce qu'on relève : la forme de l'emprise.</summary>
    public enum FormeFosse
    {
        /// <summary>Emprise rectangulaire, longueur × largeur.</summary>
        Rectangle,
        /// <summary>Emprise circulaire, un diamètre.</summary>
        Rond
    }

    /// <summary>Ce qu'on relève : la nature de l'ouvrage.</summary>
    public enum NatureFosse
    {
        /// <summary>Ancienne fosse : un CONSTAT du règlement, à supprimer.</summary>
        Fosse,
        /// <summary>Bassin de rétention existant : relevé, mais sans constat ni article.</summary>
        Bassin
    }

    /// <summary>
    /// Les fosses et les bassins. Le dernier poste ouvert, et le relevé a changé la
    /// question.
    ///
    /// **Ce que trois sources disent, et elles concordent.** J'avais noté ce poste comme
    /// bloqué « faute de bloc au gabarit et de code repère ». C'est vrai, et ce n'est pas
    /// le sujet :
    ///
    /// - le **gabarit** n'a aucun bloc de fosse ni de bassin — relevé sur ses 138 ;
    /// - le **vocabulaire contrôlé** n'a aucun code repère pour eux, et aucune de ses 34
    ///   entrées ne les nomme ;
    /// - mais `constat_article_index.json`, l'index des constats du règlement, porte une
    ///   famille entière nommée **`ancienne_fosse`**, déclinée sur les **13 territoires**,
    ///   dont les titres sont « SUPPRESSION DES ANCIENNES INSTALLATIONS (FOSSES…) ». Et le
    ///   questionnaire réglementaire pose `Q038b` : « Ancienne fosse d'aisance présente ? ».
    ///
    /// **Donc une fosse n'est pas un ouvrage à dessiner : c'est un CONSTAT à relever, dont
    /// l'issue est la suppression.** Comme la culotte s'est révélée être une observation et
    /// non un symbole. Ce qui se dessine, c'est son **emprise relevée** et le constat qui
    /// s'y attache, avec **son article** quand le territoire est connu.
    ///
    /// **Les bassins de rétention, eux, restent hors périmètre pour le calcul.** Ils
    /// n'apparaissent dans l'écosystème que comme un renvoi : `dimensionnement_collecteurs`
    /// les met dans « À compléter par le web (hors corpus local) » et
    /// `dimensionnement_ep_dtu60-11` dit « hors DTU 60.11 : voir règlements EPT /
    /// Instruction technique 1977 / NF EN 752 ». On relève donc l'emprise d'un bassin
    /// existant — c'est une mesure de terrain — mais on ne **dimensionne** rien : ni
    /// volume, ni débit de fuite, ni période de retour.
    ///
    /// Les 13 articles sont transcrits tels quels. L'index le dit lui-même dans son
    /// en-tête : « **Aucun n° d'article inventé** ».
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class FosseRules
    {
        /// <summary>Nom de la famille de constats, tel qu'il est dans l'index.</summary>
        public const string Famille = "ancienne_fosse";

        /// <summary>
        /// Les 13 constats « ancienne fosse », un par territoire, transcrits depuis
        /// `constat_article_index.json`. Le texte varie d'un territoire à l'autre : trois
        /// formulations distinctes, et autant d'articles.
        /// </summary>
        public static readonly ReadOnlyCollection<ConstatFosse> Constats =
            new ReadOnlyCollection<ConstatFosse>(new List<ConstatFosse>
            {
                C("T1",  "ARTICLE 31", "Ancienne fosse d'aisance"),
                C("T2",  "ARTICLE 36", "Ancienne fosse d'aisance"),
                C("T4",  "ARTICLE 43", "Ancienne fosse d'aisance"),
                C("T5",  "ART 2.5",    "Ancienne fosse d'aisance"),
                C("T6",  "ARTICLE 44", "Ancienne fosse d'aisance"),
                C("T7",  "ARTICLE 53", "Ancienne fosse d'aisance"),
                C("T8",  "ARTICLE 46", "Ancienne fosse d'aisance"),
                C("T9",  "ARTICLE 50", "Ancienne fosse d'aisance"),
                C("T10", "ARTICLE 43", "Ancienne fosse d'aisance"),
                C("T11", "ARTICLE 31", "Ancienne fosse d'aisance non neutralisée"),
                C("T12", "ARTICLE 43", "Ancienne fosse d'aisance"),
                C("CPS", "ARTICLE 54", "Fosse septique non supprimée malgré existence du branchement"),
                C("VGP", "ARTICLE 31", "Fosse septique non supprimée malgré existence du branchement"),
            });

        private static ConstatFosse C(string t, string a, string q)
        {
            return new ConstatFosse { Territoire = t, Article = a, Question = q };
        }

        /// <summary>
        /// Le constat d'un territoire, ou null. **Pas de repli sur un territoire par
        /// défaut** : un article faux est pire qu'un article absent.
        /// </summary>
        public static ConstatFosse Constat(string territoire)
        {
            if (string.IsNullOrWhiteSpace(territoire)) return null;
            string t = territoire.Trim();
            foreach (ConstatFosse c in Constats)
            {
                if (string.Equals(c.Territoire, t, StringComparison.OrdinalIgnoreCase)) return c;
            }
            return null;
        }

        /// <summary>Les codes de territoire, dans l'ordre de l'index.</summary>
        public static List<string> Territoires()
        {
            List<string> l = new List<string>();
            foreach (ConstatFosse c in Constats) l.Add(c.Territoire);
            return l;
        }

        /// <summary>
        /// Le libellé par défaut d'une nature, quand aucun territoire n'est donné.
        ///
        /// Pour une fosse c'est la formulation la plus répandue de l'index : onze
        /// territoires sur treize écrivent « Ancienne fosse d'aisance ». Pour un bassin,
        /// c'est le terme technique — l'écosystème n'a **aucun** constat à lui opposer, et
        /// c'est dit à l'invite.
        /// </summary>
        public static string LibelleNature(NatureFosse nature)
        {
            return nature == NatureFosse.Bassin
                ? "Bassin de rétention"
                : "Ancienne fosse d'aisance";
        }

        /// <summary>
        /// L'étiquette posée sur le plan : le constat, les emprises relevées, et l'article
        /// quand le territoire est connu. Les lignes sont séparées par `\P`, comme le
        /// gabarit le fait.
        ///
        /// Deux emprises quand il y a des plaques, parce que ce sont deux mesures
        /// différentes et qu'elles ne se déduisent pas l'une de l'autre : une dalle
        /// déborde ou non, et la **dimension intérieure** est celle qui dit le volume de
        /// l'ouvrage.
        ///
        /// Rend null si l'emprise intérieure est inexploitable : une étiquette sans mesure
        /// n'apprendrait rien de plus qu'un point.
        /// </summary>
        public static string Etiquette(NatureFosse nature, ConstatFosse constat,
                                       FormeFosse forme, double a, double b = 0,
                                       double plaqueA = 0, double plaqueB = 0,
                                       int nombrePlaques = 1)
        {
            string interieur = TexteEmprise(forme, a, b);
            if (interieur == null) return null;

            string tete = constat != null && nature == NatureFosse.Fosse
                ? constat.Question
                : LibelleNature(nature);

            string mesures = "int. " + interieur;
            string plaques = TexteEmprise(FormeFosse.Rectangle, plaqueA, plaqueB);
            if (plaques != null)
            {
                int n = nombrePlaques < 1 ? 1 : nombrePlaques;
                // Le nombre n'est écrit que s'il y en a plusieurs : « 1 plaque »
                // alourdirait pour ne rien dire de plus.
                mesures += n > 1
                    ? " · " + n.ToString(CultureInfo.InvariantCulture) + " plaques " + plaques
                    : " · plaques " + plaques;
            }

            if (constat != null && nature == NatureFosse.Fosse)
            {
                mesures += " · " + constat.Article + " (" + constat.Territoire + ")";
            }
            return tete + "\\P" + mesures;
        }

        /// <summary>
        /// L'emprise en clair : `2.50 x 1.20 m` ou `Ø1.50 m`. Rend null hors bornes.
        ///
        /// Les dimensions viennent du RELEVÉ, jamais d'un catalogue : le gabarit n'a aucun
        /// bloc de fosse, donc aucune taille à proposer. Une fosse mesurée est une donnée,
        /// une fosse standard serait une invention.
        /// </summary>
        public static string TexteEmprise(FormeFosse forme, double a, double b = 0)
        {
            if (forme == FormeFosse.Rond)
            {
                if (!Positif(a)) return null;
                return "Ø" + N(a) + " m";
            }
            if (!Positif(a) || !Positif(b)) return null;
            return N(a) + " x " + N(b) + " m";
        }

        /// <summary>
        /// Surface de l'emprise (m²), ou NaN hors bornes. C'est une mesure, pas un
        /// dimensionnement : elle découle des côtes relevées.
        /// </summary>
        public static double Surface(FormeFosse forme, double a, double b = 0)
        {
            if (forme == FormeFosse.Rond)
            {
                if (!Positif(a)) return double.NaN;
                return Math.PI * a * a / 4.0;
            }
            if (!Positif(a) || !Positif(b)) return double.NaN;
            return a * b;
        }

        /// <summary>
        /// Pourquoi l'extension ne dimensionne pas un bassin, avec les renvois que
        /// l'écosystème se donne à lui-même.
        /// </summary>
        public static string RefusDimensionnement()
        {
            return "L'extension relève l'emprise d'un bassin existant, elle ne le"
                 + " DIMENSIONNE pas : ni volume, ni débit de fuite, ni période de retour."
                 + " L'écosystème AROD met ce calcul hors de son corpus local et renvoie aux"
                 + " règlements EPT, à l'Instruction technique de 1977 et à la NF EN 752.";
        }

        /// <summary>
        /// Pourquoi il n'y a pas de repère. Dit à l'utilisateur plutôt que de lui inventer
        /// un préfixe.
        /// </summary>
        public static string PasDeRepere()
        {
            return "Pas de repère : le vocabulaire contrôlé AROD n'a pas de code pour une"
                 + " fosse ni pour un bassin, là où il en a pour les regards (R), les grilles"
                 + " (G), les cani" + "veaux (C), les tés (T) et les siphons (SPH)."
                 + " En inventer un rendrait le plan illisible à la chaîne de relecture.";
        }

        /// <summary>
        /// Le CENTRE d'un rectangle, déduit d'un **coin** désigné, de la direction de son
        /// grand côté et du côté où le corps se développe.
        ///
        /// C'est le geste réel d'un relevé : on accroche un coin existant — l'angle d'un
        /// mur, un coin de dalle — et l'ouvrage part de là. Les côtes, elles, sont
        /// SAISIES : les deux points désignent le coin et la direction, jamais la longueur.
        /// Sinon un clic approximatif deviendrait une mesure.
        ///
        /// <paramref name="cote"/> vaut +1 ou -1 : de quel côté de la direction se trouve
        /// la largeur. Rend faux hors bornes.
        /// </summary>
        public static bool CentreDepuisCoin(double coinX, double coinY, double angle,
                                            double longueur, double largeur, int cote,
                                            out double cx, out double cy)
        {
            cx = 0; cy = 0;
            if (!Positif(longueur) || !Positif(largeur)) return false;
            if (double.IsNaN(angle) || double.IsInfinity(angle)) return false;
            int c = cote >= 0 ? 1 : -1;

            double ux = Math.Cos(angle), uy = Math.Sin(angle);
            // La perpendiculaire du côté demandé : la direction tournée de +90° pour +1.
            double vx = -uy * c, vy = ux * c;

            cx = coinX + ux * longueur / 2.0 + vx * largeur / 2.0;
            cy = coinY + uy * longueur / 2.0 + vy * largeur / 2.0;
            return true;
        }

        /// <summary>
        /// Les quatre coins d'un rectangle centré et tourné, en coordonnées plates
        /// (x, y, x, y…), dans le sens trigonométrique. Rend null hors bornes.
        /// </summary>
        public static double[] Coins(double cx, double cy, double longueur, double largeur,
                                     double angle)
        {
            if (!Positif(longueur) || !Positif(largeur)) return null;
            if (double.IsNaN(angle) || double.IsInfinity(angle)) return null;
            if (double.IsNaN(cx) || double.IsNaN(cy)) return null;

            double c = Math.Cos(angle), s = Math.Sin(angle);
            double dl = longueur / 2.0, dla = largeur / 2.0;
            double[,] locaux = { { -dl, -dla }, { dl, -dla }, { dl, dla }, { -dl, dla } };

            double[] sortie = new double[8];
            for (int i = 0; i < 4; i++)
            {
                sortie[2 * i] = locaux[i, 0] * c - locaux[i, 1] * s + cx;
                sortie[2 * i + 1] = locaux[i, 0] * s + locaux[i, 1] * c + cy;
            }
            return sortie;
        }

        /// <summary>
        /// Nombre maximal de plaques accepté — au-delà, c'est une erreur de saisie, pas un
        /// ouvrage : une fosse à cinquante tampons n'existe pas.
        /// </summary>
        public const int MaxPlaques = 50;

        /// <summary>
        /// Les abscisses des centres de plaques, le long du grand côté de l'ouvrage et
        /// comptées depuis SON centre.
        ///
        /// La longueur est divisée en `n` parts égales et chaque plaque est centrée dans
        /// la sienne : la rangée est donc **symétrique** par rapport à l'ouvrage, et le
        /// calcul ne suppose rien de la taille des plaques — elles n'ont pas à paver la
        /// longueur exactement, ce qui n'arrive jamais sur un relevé.
        ///
        /// Pour une seule plaque, l'abscisse est 0 : le cas à une plaque n'est pas un cas
        /// particulier, c'est le même calcul.
        ///
        /// Rend null hors bornes.
        /// </summary>
        public static double[] AbscissesPlaques(int nombre, double longueurOuvrage)
        {
            if (nombre < 1 || nombre > MaxPlaques) return null;
            if (!Positif(longueurOuvrage)) return null;

            double pas = longueurOuvrage / nombre;
            double[] x = new double[nombre];
            for (int k = 0; k < nombre; k++)
            {
                // Recalculé à chaque rang plutôt qu'accumulé : un cumul de flottants
                // dériverait sur une longue rangée.
                x[k] = -longueurOuvrage / 2.0 + (k + 0.5) * pas;
            }
            return x;
        }

        /// <summary>
        /// Entraxe des plaques (m) : la longueur divisée par leur nombre. NaN hors bornes.
        /// </summary>
        public static double EntraxePlaques(int nombre, double longueurOuvrage)
        {
            if (nombre < 1 || nombre > MaxPlaques) return double.NaN;
            if (!Positif(longueurOuvrage)) return double.NaN;
            return longueurOuvrage / nombre;
        }

        /// <summary>
        /// Étendue d'une plaque LE LONG de l'axe de la rangée, quand elle est tournée de
        /// `angleRelatif` par rapport à l'ouvrage.
        ///
        /// Une plaque de travers occupe plus de place dans l'axe que sa seule longueur :
        /// c'est la projection de son rectangle, `|L·cosθ| + |l·sinθ|`. Sans cette
        /// correction, le jour et le débordement annoncés seraient faux dès qu'une plaque
        /// n'est plus alignée — et c'est justement le cas qu'on vient d'ouvrir.
        ///
        /// À 0° elle rend la longueur, à 90° la largeur, à 45° `(L+l)/√2`.
        /// </summary>
        public static double EtendueDansAxe(double longueur, double largeur,
                                            double angleRelatif = 0)
        {
            if (!Positif(longueur) || !Positif(largeur)) return double.NaN;
            if (double.IsNaN(angleRelatif) || double.IsInfinity(angleRelatif)) return double.NaN;
            return Math.Abs(longueur * Math.Cos(angleRelatif))
                 + Math.Abs(largeur * Math.Sin(angleRelatif));
        }

        /// <summary>
        /// Étendue d'une plaque EN TRAVERS de l'axe de la rangée : l'autre projection,
        /// `|L·sinθ| + |l·cosθ|`. À 0° elle rend la largeur.
        /// </summary>
        public static double EtendueEnTravers(double longueur, double largeur,
                                              double angleRelatif = 0)
        {
            if (!Positif(longueur) || !Positif(largeur)) return double.NaN;
            if (double.IsNaN(angleRelatif) || double.IsInfinity(angleRelatif)) return double.NaN;
            return Math.Abs(longueur * Math.Sin(angleRelatif))
                 + Math.Abs(largeur * Math.Cos(angleRelatif));
        }

        /// <summary>
        /// Jour entre deux plaques voisines (m) : l'entraxe moins leur longueur. **Négatif
        /// si elles se chevauchent**, et c'est une information — un chevauchement veut
        /// dire que les deux mesures ne sont pas compatibles, et la commande le dit plutôt
        /// que de dessiner un empilement silencieux.
        ///
        /// NaN pour une seule plaque : il n'y a pas de jour.
        /// </summary>
        public static double JourEntrePlaques(int nombre, double longueurOuvrage,
                                              double longueurPlaque,
                                              double largeurPlaque = 0,
                                              double angleRelatif = 0)
        {
            if (nombre < 2) return double.NaN;
            double e = EntraxePlaques(nombre, longueurOuvrage);
            if (double.IsNaN(e) || !Positif(longueurPlaque)) return double.NaN;

            // Avec une plaque TOURNÉE, ce qui compte n'est plus sa longueur mais son
            // étendue projetée sur l'axe. Sans largeur donnée on garde l'ancien calcul,
            // qui est le cas aligné.
            if (Positif(largeurPlaque))
            {
                double etendue = EtendueDansAxe(longueurPlaque, largeurPlaque, angleRelatif);
                if (!double.IsNaN(etendue)) return e - etendue;
            }
            return e - longueurPlaque;
        }

        /// <summary>
        /// Le centre d'une plaque en coordonnées du dessin, depuis son abscisse le long du
        /// grand côté et son décalage TRANSVERSAL.
        ///
        /// Les deux décalages relevés s'appliquent différemment, et c'est voulu : le
        /// **longitudinal** s'ajoute à l'abscisse, donc il glisse toute la rangée le long
        /// du grand côté sans changer l'entraxe ; le **transversal** pousse les plaques
        /// perpendiculairement, du côté positif de la direction.
        /// </summary>
        public static void CentrePlaque(double cx, double cy, double angle, double abscisse,
                                        out double px, out double py,
                                        double decalageTransversal = 0)
        {
            double ux = Math.Cos(angle), uy = Math.Sin(angle);
            px = cx + ux * abscisse - uy * decalageTransversal;
            py = cy + uy * abscisse + ux * decalageTransversal;
        }

        /// <summary>
        /// De combien la rangée de plaques déborde de l'emprise de l'ouvrage, en mètres,
        /// dans les trois directions où ça peut arriver. Zéro ou négatif = pas de
        /// débordement.
        ///
        /// **Ce n'est pas une erreur.** Une dalle déborde souvent de la fosse qu'elle
        /// couvre, et c'est précisément pour ça que les deux emprises sont deux mesures
        /// distinctes. Mais un débordement de 40 cm sur une fosse de 2 m est plus
        /// probablement une faute de saisie, donc la commande l'annonce et laisse juger.
        ///
        /// Les trois sorties : vers le **début** du grand côté, vers sa **fin**, et
        /// **latéralement** (la plus grande des deux moitiés, le décalage étant signé).
        /// Rend faux hors bornes.
        /// </summary>
        public static bool Debordements(int nombre, double longueurOuvrage,
                                        double largeurOuvrage, double longueurPlaque,
                                        double largeurPlaque, double decalageLongitudinal,
                                        double decalageTransversal,
                                        out double debordDebut, out double debordFin,
                                        out double debordLateral,
                                        double angleRelatif = 0)
        {
            debordDebut = 0; debordFin = 0; debordLateral = 0;

            double[] x = AbscissesPlaques(nombre, longueurOuvrage);
            if (x == null) return false;
            if (!Positif(longueurPlaque) || !Positif(largeurPlaque)) return false;
            if (!Positif(largeurOuvrage)) return false;
            if (double.IsNaN(decalageLongitudinal) || double.IsInfinity(decalageLongitudinal))
                return false;
            if (double.IsNaN(decalageTransversal) || double.IsInfinity(decalageTransversal))
                return false;

            // Les ÉTENDUES PROJETÉES, et non les côtes : une plaque tournée occupe plus
            // de place dans les deux directions que son rectangle aligné.
            double dansAxe = EtendueDansAxe(longueurPlaque, largeurPlaque, angleRelatif);
            double enTravers = EtendueEnTravers(longueurPlaque, largeurPlaque, angleRelatif);
            if (double.IsNaN(dansAxe) || double.IsNaN(enTravers)) return false;

            double demiL = longueurOuvrage / 2.0;
            double demiLa = largeurOuvrage / 2.0;

            // La rangée, bords des plaques compris, décalée.
            double bordDebut = x[0] + decalageLongitudinal - dansAxe / 2.0;
            double bordFin = x[x.Length - 1] + decalageLongitudinal + dansAxe / 2.0;

            debordDebut = -demiL - bordDebut;        // > 0 si ça sort avant le début
            debordFin = bordFin - demiL;             // > 0 si ça sort après la fin
            debordLateral = Math.Abs(decalageTransversal) + enTravers / 2.0 - demiLa;
            return true;
        }

        /// <summary>
        /// Vrai si des plaques ont été relevées. Les plaques sont FACULTATIVES : une fosse
        /// dont on n'a pas mesuré la dalle se relève quand même.
        /// </summary>
        public static bool AvecPlaques(double plaqueA, double plaqueB)
        {
            return Positif(plaqueA) && Positif(plaqueB);
        }

        private static bool Positif(double v)
        {
            return !double.IsNaN(v) && !double.IsInfinity(v) && v > 0;
        }

        private static string N(double v)
        {
            return v.ToString("0.00", CultureInfo.InvariantCulture);
        }
    }
}
