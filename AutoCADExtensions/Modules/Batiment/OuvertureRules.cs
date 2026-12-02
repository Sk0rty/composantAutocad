using System;
using System.Collections.Generic;

namespace AutoCADExtensions.Modules.Batiment
{
    /// <summary>Un bloc de porte du gabarit, avec ce qu'on a MESURÉ de lui.</summary>
    public sealed class BlocPorte
    {
        /// <summary>Code tapable dans une invite.</summary>
        public string Code;
        /// <summary>Nom EXACT du bloc dans le gabarit.</summary>
        public string Nom;
        public string Libelle;
        /// <summary>Longueur du percement dans le mur (m) — l'étendue X mesurée du bloc.</summary>
        public double Ouverture;
    }

    /// <summary>
    /// Ouvertures dans un mur : portes et baies. C'est la fonctionnalité qui distingue un
    /// outil de bâtiment d'un outil de dessin — Revit et ArchiCAD la portent comme un
    /// élément HÉBERGÉ par le mur, qui le perce.
    ///
    /// Ici le percement n'est pas un découpage de polygone : un mur étant dessiné par le
    /// contour de son tronçon, une ouverture le coupe en DEUX tronçons séparés par un vide.
    /// Les deux bouts reçoivent alors leurs bouchons de contour, qui sont exactement les
    /// jambages — la bonne géométrie, obtenue par du code déjà éprouvé
    /// (<see cref="MurArc.SousChemin"/> et <see cref="MurDessin"/>), sans clipping.
    ///
    /// ═══ CE QUI A ÉTÉ MESURÉ DANS LE GABARIT, ET POURQUOI C'EST IMPORTANT ═══
    ///
    /// Les cinq blocs de porte du gabarit sont DÉFINIS mais JAMAIS INSÉRÉS : il ne dit donc
    /// ni sur quel calque les poser, ni comment. Ce qu'on a pu relever directement sur leur
    /// géométrie :
    ///
    ///   • leur **origine est au jambage GAUCHE** (étendue X de 0 à la largeur), pas au
    ///     milieu. Insérer au milieu de l'ouverture décalerait la porte d'une demi-largeur ;
    ///   • leur largeur n'est **pas** celle du nom : `Porte73` mesure **0,81 m**, `Porte83`
    ///     **0,91 m**, `Porte93` **1,01 m** — le vantail plus 8 cm d'huisserie. C'est la
    ///     largeur du PERCEMENT, et la déduire du nom aurait donné 8 cm de trop court ;
    ///   • leur **Y va de 0 à 0,07** : l'huisserie est dessinée pour une cloison de **7 cm**,
    ///     ce que confirme la description du bloc (« Porte largeur 73 pour cloison de 7 »).
    ///     Sur un mur plus épais, les traits d'huisserie du bloc ne traversent donc pas
    ///     l'épaisseur. La commande le DIT plutôt que de redimensionner le bloc, ce qui
    ///     déformerait le vantail et l'arc de débattement.
    ///
    /// `PORTE CF Ventousée` est **exclue** du placement automatique : son origine n'est pas
    /// à un jambage et sa géométrie enjambe l'origine (X de −0,43 à 1,00, Y négatif). La
    /// placer demanderait une convention que le gabarit ne donne pas.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class OuvertureRules
    {
        /// <summary>Longueur de porte par défaut (m) — `DOOR_LENGTH` de l'app.</summary>
        public const double LongueurPorteDefaut = 0.90;

        /// <summary>Longueur de baie par défaut (m) — `OPENING_LENGTH` de l'app.</summary>
        public const double LongueurOuvertureDefaut = 1.00;

        /// <summary>En dessous, ce n'est plus une ouverture.</summary>
        public const double LongueurMin = 0.05;

        /// <summary>Épaisseur de cloison pour laquelle les blocs sont dessinés (m).</summary>
        public const double EpaisseurHuisserieBlocs = 0.07;

        /// <summary>
        /// Les quatre blocs plaçables, avec la largeur de percement MESURÉE sur leur
        /// géométrie dans le gabarit — pas déduite de leur nom.
        /// </summary>
        public static readonly IList<BlocPorte> Portes = new List<BlocPorte>
        {
            new BlocPorte { Code = "P73", Nom = "Porte73 avec symétries",
                            Libelle = "porte 73 (vantail 73 cm)", Ouverture = 0.81 },
            new BlocPorte { Code = "P83", Nom = "Porte83 avec symétries",
                            Libelle = "porte 83 (vantail 83 cm)", Ouverture = 0.91 },
            new BlocPorte { Code = "P93", Nom = "Porte93 avec symétries",
                            Libelle = "porte 93 (vantail 93 cm)", Ouverture = 1.01 },
            new BlocPorte { Code = "PD",  Nom = "Porte double",
                            Libelle = "porte double",             Ouverture = 1.54 }
        }.AsReadOnly();

        /// <summary>
        /// **Le bloc de porte dont le percement est le plus proche d'une mesure.**
        ///
        /// Demandé à l'essai : pouvoir définir la largeur en cliquant deux points du
        /// dessin, pour les portes aussi. Une porte n'a pourtant pas de largeur libre —
        /// le gabarit en porte quatre, et les redimensionner déformerait le vantail et
        /// son arc de débattement. Ce que la mesure peut faire, c'est **choisir** : on
        /// relève la baie existante, et c'est le bloc le plus proche qui est proposé.
        ///
        /// L'écart est rendu par <paramref name="ecart"/> pour que la commande puisse le
        /// dire : une baie de 1,20 m n'a pas de porte au gabarit, et mieux vaut l'écrire
        /// que de poser une porte double de 1,54 sans prévenir.
        ///
        /// Null si la mesure n'est pas un nombre utilisable.
        /// </summary>
        public static BlocPorte PorteLaPlusProche(double ouvertureM, out double ecart)
        {
            ecart = double.NaN;
            if (double.IsNaN(ouvertureM) || double.IsInfinity(ouvertureM)) return null;
            if (!(ouvertureM > 0)) return null;

            BlocPorte meilleure = null;
            double meilleurEcart = double.MaxValue;
            foreach (BlocPorte b in Portes)
            {
                double d = Math.Abs(b.Ouverture - ouvertureM);
                if (d < meilleurEcart) { meilleurEcart = d; meilleure = b; }
            }
            ecart = meilleurEcart;
            return meilleure;
        }

        /// <summary>
        /// Au-delà de cet écart, la mesure ne désigne plus vraiment un bloc du gabarit
        /// et la commande le dit : **5 cm**, soit la moitié du pas entre deux portes
        /// voisines du catalogue (0,81 · 0,91 · 1,01). En deçà, la mesure tombe sans
        /// ambiguïté sur l'une d'elles.
        /// </summary>
        public const double EcartPorteAcceptable = 0.05;

        /// <summary>Un bloc par son code, insensible à la casse ; null si inconnu.</summary>
        public static BlocPorte PorteDe(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return null;
            string c = code.Trim();
            for (int i = 0; i < Portes.Count; i++)
                if (string.Equals(Portes[i].Code, c, StringComparison.OrdinalIgnoreCase))
                    return Portes[i];
            return null;
        }

        /// <summary>Le mur percé : ce qu'il reste de part et d'autre, et où poser la porte.</summary>
        public sealed class Percement
        {
            /// <summary>Le mur en amont de l'ouverture, ou null si elle commence au bout.</summary>
            public Chemin Amont;
            /// <summary>Le mur en aval, ou null si elle finit au bout.</summary>
            public Chemin Aval;
            /// <summary>Jambage GAUCHE : le point d'insertion d'un bloc de porte.</summary>
            public double JambeX, JambeY;
            /// <summary>Jambage droit.</summary>
            public double JambeDroiteX, JambeDroiteY;
            /// <summary>Tangente du mur au milieu de l'ouverture (radians).</summary>
            public double Angle;
            /// <summary>Métrage du milieu, et longueur retenue.</summary>
            public double Metrage, Longueur;
            /// <summary>Longueur développée du mur d'origine.</summary>
            public double LongueurMur;
        }

        /// <summary>
        /// Perce l'axe d'un mur : une ouverture de <paramref name="longueur"/> centrée au
        /// métrage donné, le long de la longueur DÉVELOPPÉE.
        ///
        /// Rend **null** dans les trois cas où il n'y a pas de percement possible, plutôt
        /// que de produire un mur faux :
        ///
        ///   • la longueur est négligeable, ou couvre tout le mur — il ne resterait rien ;
        ///   • l'ouverture **dépasse** d'un bout ou de l'autre. On ne la recentre pas
        ///     d'autorité : l'utilisateur a visé un endroit, et déplacer sa porte sans le
        ///     dire serait pire que de refuser ;
        ///   • le mur n'a pas de longueur exploitable.
        ///
        /// Une ouverture qui commence exactement au bout du mur est ACCEPTÉE : `Amont` est
        /// alors null, et c'est la bonne réponse — une porte en extrémité de mur existe.
        /// </summary>
        public static Percement Percer(IList<double> pts, IList<double> bulges,
                                       double metrage, double longueur)
        {
            if (pts == null || pts.Count < 4) return null;
            if (!(longueur >= LongueurMin)) return null;

            double total = MurArc.LongueurChemin(pts, bulges);
            if (!(total > 0)) return null;
            if (longueur >= total - 1e-9) return null;         // il ne resterait rien

            double d1 = metrage - longueur / 2.0;
            double d2 = metrage + longueur / 2.0;
            if (d1 < -1e-9 || d2 > total + 1e-9) return null;  // elle dépasse
            if (d1 < 0) d1 = 0;
            if (d2 > total) d2 = total;

            Chemin amont = MurArc.SousChemin(pts, bulges, 0, d1);
            Chemin aval = MurArc.SousChemin(pts, bulges, d2, total);
            if (amont == null && aval == null) return null;

            double jx, jy, jdx, jdy, angle;
            bool plafonne;
            if (!MurArc.PointSurChemin(pts, bulges, d1, out jx, out jy, out plafonne)) return null;
            if (!MurArc.PointSurChemin(pts, bulges, d2, out jdx, out jdy, out plafonne)) return null;
            if (!MurArc.TangenteAuMetrage(pts, bulges, metrage, out angle)) return null;

            return new Percement
            {
                Amont = amont,
                Aval = aval,
                JambeX = jx, JambeY = jy,
                JambeDroiteX = jdx, JambeDroiteY = jdy,
                Angle = angle,
                Metrage = metrage,
                Longueur = longueur,
                LongueurMur = total
            };
        }

        /// <summary>
        /// Point d'insertion d'un bloc de porte : le jambage gauche, décalé d'une
        /// DEMI-ÉPAISSEUR perpendiculairement, du côté choisi.
        ///
        /// Le Y du bloc part de 0 sur une FACE du mur, pas sur son axe : inséré sur l'axe,
        /// son huisserie serait à moitié dans le mur. Le côté décide de quel bord part le
        /// débattement.
        /// </summary>
        public static void PointInsertion(Percement p, double epaisseurMur, int cote,
                                          out double x, out double y)
        {
            double s = cote >= 0 ? 1.0 : -1.0;
            double nx = -Math.Sin(p.Angle) * s, ny = Math.Cos(p.Angle) * s;
            x = p.JambeX + nx * epaisseurMur / 2.0;
            y = p.JambeY + ny * epaisseurMur / 2.0;
        }
    }
}
