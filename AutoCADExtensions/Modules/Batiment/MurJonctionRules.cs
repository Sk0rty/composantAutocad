using System;
using System.Collections.Generic;

namespace AutoCADExtensions.Modules.Batiment
{
    /// <summary>
    /// **L'accrochage de jonction — ce que font les logiciels de bâtiment, et que celui-ci
    /// ne faisait pas.**
    ///
    /// Demandé à l'essai : « inspire-toi des autres logiciels qui arrivent à dessiner des
    /// murs pour améliorer ta fonction ». Le relevé de ce qu'ils font tous, sous des noms
    /// différents — *wall cleanup* dans AutoCAD Architecture, *wall join* dans Revit,
    /// *connexion* dans ArchiCAD — tient en une phrase :
    ///
    /// > **un mur ne se raccorde pas par ses faces, il se raccorde par son AXE.**
    ///
    /// Quand on amène un refend sur un pan existant, ces logiciels ne laissent pas le
    /// nouveau mur s'arrêter là où le clic est tombé : ils **prolongent son axe jusqu'à
    /// l'axe du mur rencontré**, et nettoient le raccord. C'est pour cela qu'un T y est
    /// toujours propre, alors qu'ici il dépendait de la précision du clic — un clic à
    /// deux centimètres près laissait soit un interstice, soit un bout de mur qui
    /// dépassait, et la fusion n'avait rien à unir puisque les deux corps ne se
    /// touchaient pas vraiment.
    ///
    /// ## La règle, et elle ne contient aucune valeur inventée
    ///
    /// Un bout de tracé s'accroche à l'axe d'un mur existant **quand il tombe dans le
    /// CORPS de ce mur** — c'est-à-dire à moins d'une demi-largeur de son axe. La
    /// distance de nettoyage n'est donc pas un réglage : c'est l'épaisseur du mur
    /// rencontré, qui est une mesure. Un bout qui tombe à l'extérieur du mur n'est pas
    /// une jonction, c'est un autre mur, et on n'y touche pas.
    ///
    /// À cela s'ajoute <see cref="MargeContact"/>, un millimètre, pour que le clic posé
    /// pile sur la face extérieure compte lui aussi.
    ///
    /// ## Ce que l'accrochage n'est pas
    ///
    /// Il ne déplace **que les deux bouts** du tracé. Un sommet intermédiaire qui frôle
    /// un mur n'est pas une jonction : c'est un mur qui longe un autre mur, et le
    /// déplacer trahirait le relevé. Et il ne s'applique pas à un tracé **fermé**, qui
    /// n'a pas de bout libre.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class MurJonctionRules
    {
        /// <summary>
        /// Le millimètre de tolérance, repris de <see cref="MurFusionRules.MargeContact"/> :
        /// une seule marge de contact dans le module du bâtiment, pas deux.
        /// </summary>
        public const double MargeContact = MurFusionRules.MargeContact;

        /// <summary>
        /// Le point de l'axe le plus proche de (px, py), et sa distance. L'axe est donné
        /// à plat ; ses arcs sont tessellés par
        /// <see cref="MurFusionRules.Tesseller"/> — la même, parce que deux façons de
        /// découper un arc finiraient par ne plus donner le même point.
        ///
        /// L'axe est traité comme une ligne OUVERTE : il ne se referme pas sur lui-même.
        /// Faux s'il n'a pas au moins deux points.
        /// </summary>
        public static bool PointLePlusProche(IList<double> axe, IList<double> bulges,
                                             double px, double py,
                                             out double qx, out double qy, out double distance)
        {
            qx = 0; qy = 0; distance = double.MaxValue;
            if (axe == null || axe.Count < 4) return false;
            if (double.IsNaN(px) || double.IsNaN(py)) return false;

            double[] pts = MurFusionRules.Tesseller(axe, bulges, MargeContact / 4.0);
            if (pts == null || pts.Length < 4) return false;

            // Attention : Tesseller referme le contour (il boucle sur le premier point).
            // Un AXE n'est pas un contour : on s'arrête au dernier segment réel.
            int n = pts.Length / 2;
            bool trouve = false;
            for (int i = 0; i + 1 < n; i++)
            {
                double ax = pts[2 * i], ay = pts[2 * i + 1];
                double bx = pts[2 * i + 2], by = pts[2 * i + 3];
                double vx = bx - ax, vy = by - ay;
                double l2 = vx * vx + vy * vy;
                double t = l2 < 1e-24 ? 0 : ((px - ax) * vx + (py - ay) * vy) / l2;
                if (t < 0) t = 0; else if (t > 1) t = 1;
                double cx = ax + t * vx, cy = ay + t * vy;
                double d = Math.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
                if (d < distance)
                {
                    distance = d; qx = cx; qy = cy; trouve = true;
                }
            }
            return trouve;
        }

        /// <summary>
        /// Ce bout tombe-t-il dans le corps du mur existant, et où son axe l'attend-il ?
        ///
        /// Vrai quand la distance à l'axe ne dépasse pas la demi-largeur du mur plus le
        /// millimètre de contact — autrement dit quand le point est **dans la matière**,
        /// ou pile sur une face. Le point rendu est celui de l'axe : c'est là que le mur
        /// doit aller, et nulle part ailleurs.
        /// </summary>
        public static bool Accroche(double px, double py,
                                    IList<double> axeExistant, IList<double> bulgesExistant,
                                    double largeurExistante,
                                    out double qx, out double qy)
        {
            qx = 0; qy = 0;
            if (!(largeurExistante > 0)) return false;

            double d;
            if (!PointLePlusProche(axeExistant, bulgesExistant, px, py, out qx, out qy, out d))
                return false;

            return d <= largeurExistante / 2.0 + MargeContact;
        }

        /// <summary>
        /// **Accroche un point sur l'axe d'un mur dont on n'a que le CONTOUR.**
        ///
        /// Un mur FUSIONNÉ n'a plus d'axe : l'union de plusieurs murs n'en a pas un, et
        /// les XData du résultat n'en portent donc aucun. La jonction ne le voyait plus,
        /// et c'est ce qui faisait que **le deuxième mur ne fusionnait plus** : son bout
        /// restait là où le clic était tombé, les deux corps ne se touchaient pas, et il
        /// n'y avait rien à unir.
        ///
        /// On retrouve l'axe là où il est : à **une demi-largeur de la face**. Le point
        /// le plus proche du contour donne la face ; la normale rentrante donne la
        /// direction ; la demi-largeur donne la distance. Pour un pan droit, c'est
        /// exactement l'axe.
        ///
        /// Trois refus :
        ///
        ///   • le point est **hors de la matière** — plus loin d'une demi-largeur de
        ///     toute face, ou carrément dehors ;
        ///   • la largeur n'est pas connue ;
        ///   • le contour n'a pas trois sommets.
        ///
        /// **La limite, dite plutôt que tue** : un point tombé au milieu d'une PIÈCE
        /// plus étroite que l'épaisseur du mur serait pris pour un point de la matière.
        /// Une pièce plus étroite qu'un mur n'existe pas dans un relevé.
        /// </summary>
        public static bool AccrocheSurContour(double px, double py,
                                              IList<double> contour, IList<double> bulges,
                                              double largeur, out double qx, out double qy)
        {
            qx = 0; qy = 0;
            if (contour == null || !(largeur > 0)) return false;
            if (double.IsNaN(px) || double.IsNaN(py)) return false;

            double[] pts = MurFusionRules.Tesseller(contour, bulges, MargeContact / 4.0);
            if (pts == null || pts.Length < 6) return false;
            int n = pts.Length / 2;

            // La face la plus proche, et le point de cette face.
            double meilleure = double.MaxValue;
            double fx = 0, fy = 0, ex = 0, ey = 0;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                double ax = pts[2 * i], ay = pts[2 * i + 1];
                double bx = pts[2 * j], by = pts[2 * j + 1];
                double vx = bx - ax, vy = by - ay;
                double l2 = vx * vx + vy * vy;
                if (l2 < 1e-24) continue;
                double tt = ((px - ax) * vx + (py - ay) * vy) / l2;
                if (tt < 0) tt = 0; else if (tt > 1) tt = 1;
                double cx = ax + tt * vx, cy = ay + tt * vy;
                double d = Math.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
                if (d < meilleure)
                {
                    meilleure = d; fx = cx; fy = cy;
                    double L = Math.Sqrt(l2);
                    ex = vx / L; ey = vy / L;
                }
            }
            if (meilleure == double.MaxValue) return false;

            // Dans la matière : à moins d'une demi-largeur de la face, et dedans.
            if (meilleure > largeur / 2.0 + MargeContact) return false;
            if (meilleure > MargeContact && !MurFusionRules.PointDansPolygone(pts, px, py))
                return false;

            // La normale RENTRANTE : celle des deux qui mène à l'intérieur.
            double nx = -ey, ny = ex;
            double essai = Math.Max(MargeContact, largeur / 1000.0);
            if (!MurFusionRules.PointDansPolygone(pts, fx + nx * essai, fy + ny * essai))
            {
                nx = -nx; ny = -ny;
                if (!MurFusionRules.PointDansPolygone(pts, fx + nx * essai, fy + ny * essai))
                    return false;                       // ni d'un côté ni de l'autre
            }

            qx = fx + nx * (largeur / 2.0);
            qy = fy + ny * (largeur / 2.0);
            return true;
        }

        /// <summary>Pourquoi un mur fusionne doit rester accrochable.</summary>
        public static string UnMurFusionneNAPlusDAxe()
        {
            return "UN MUR FUSIONNE N'A PLUS D'AXE : l'union de plusieurs murs n'en a pas"
                + " un seul, et les XData du resultat n'en portent aucun. La jonction ne"
                + " le voyait donc plus, et le mur suivant ne s'accrochait pas : son bout"
                + " restait ou le clic etait tombe, les deux corps ne se touchaient pas,"
                + " et il n'y avait rien a unir. On retrouve l'axe la ou il est -- a une"
                + " DEMI-LARGEUR DE LA FACE, sur la normale rentrante.";
        }

        /// <summary>
        /// Faut-il chercher une jonction pour ce tracé ? Non s'il est fermé — il n'a pas
        /// de bout libre — ni s'il n'a pas au moins deux points.
        /// </summary>
        public static bool CherchelaJonction(IList<double> tracePlat)
        {
            if (tracePlat == null || tracePlat.Count < 4) return false;
            return !MurRules.TraceFerme(tracePlat);
        }

        /// <summary>
        /// Les deux bouts d'un tracé : l'indice du premier et du dernier POINT. Ce sont
        /// les seuls qu'un accrochage a le droit de déplacer.
        /// </summary>
        public static int[] IndicesDesBouts(IList<double> tracePlat)
        {
            if (tracePlat == null || tracePlat.Count < 4) return new int[0];
            return new[] { 0, tracePlat.Count / 2 - 1 };
        }

        /// <summary>De combien un accrochage a-t-il déplacé le bout ? Pour le dire.</summary>
        public static double Deplacement(double px, double py, double qx, double qy)
        {
            return Math.Sqrt((qx - px) * (qx - px) + (qy - py) * (qy - py));
        }

        /// <summary>Ce que les autres logiciels font, et pourquoi on le fait aussi.</summary>
        public static string PourquoiParLAxe()
        {
            return "UN MUR SE RACCORDE PAR SON AXE, PAS PAR SES FACES. C'est ce que font"
                + " tous les logiciels de batiment -- wall cleanup, wall join, connexion"
                + " --, et c'est ce qui rend un T propre quel que soit le clic : le"
                + " nouveau mur est PROLONGE jusqu'a l'axe du mur rencontre. Sans cela,"
                + " un clic a deux centimetres pres laisse un interstice ou un depassement,"
                + " et la fusion n'a rien a unir puisque les deux corps ne se touchent pas.";
        }

        /// <summary>La distance de nettoyage n'est pas un reglage.</summary>
        public static string LaDistanceEstUneMesure()
        {
            return "LA DISTANCE DE NETTOYAGE N'EST PAS UN REGLAGE INVENTE : c'est la"
                + " DEMI-LARGEUR du mur rencontre, plus le millimetre de contact. Un bout"
                + " qui tombe dans la matiere d'un mur veut le rejoindre ; un bout qui"
                + " tombe dehors est un autre mur, et on n'y touche pas.";
        }
    }
}
