using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using AutoCADExtensions.Modules;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Forme du CADRE du regard : ce qu'on voit depuis la surface.</summary>
    public enum FormeRegard
    {
        /// <summary>Cadre carré — une seule cote. C'est ce que le gabarit porte en blocs.</summary>
        Carre,
        /// <summary>Cadre rectangulaire — longueur × largeur, deux cotes distinctes.</summary>
        Rectangle
    }

    /// <summary>Forme de la CHAMBRE, à l'intérieur du cadre.</summary>
    public enum FormeChambre
    {
        /// <summary>Chambre circulaire — buse, élément préfabriqué rond. Tracée en trait caché.</summary>
        Circulaire,
        /// <summary>Chambre rectangulaire — béton coulé, préfabriqué carré. Tracée en trait caché.</summary>
        Rectangulaire,
        /// <summary>
        /// Pas de chambre tracée : le SYMBOLE DU GABARIT, tel quel. C'est ce que la
        /// commande posait avant ce choix — le bloc `Regard NxN`, qui dessine lui-même sa
        /// chambre, ronde et en trait plein.
        /// </summary>
        Gabarit
    }

    /// <summary>Par quel chemin le regard est posé.</summary>
    public enum RouteDuRegard
    {
        /// <summary>Bloc du gabarit par dimension (« Regard 60x60 »), inchangé.</summary>
        BlocDuGabarit,
        /// <summary>Cadre et chambre DESSINÉS, dans un bloc créé pour ces cotes.</summary>
        Dessin
    }

    /// <summary>
    /// **Le regard carré ou rectangulaire, et sa chambre intérieure.** Demandé à l'essai :
    /// « pour les regards on doit pouvoir choisir si l'on met un regard carré ou rectangle
    /// avec une chambre intérieure rectangulaire ou circulaire ; la chambre intérieure
    /// doit être dessinée dans le calque A600 en type de ligne caché ».
    ///
    /// ## Ce que le gabarit porte — et pourquoi il ne suffit pas
    ///
    /// Relevé dans `app/ui-v2/data/_trame-arod-extrait.dxf`, bloc par bloc :
    ///
    ///   • `Regard NxN` (neuf tailles : 20, 30, 40, 50, 60, 70, 80, 100, 120) sur
    ///     `A600-REGARDS` : un carré, **trois cercles** concentriques et un point de
    ///     centre. C'est un cadre carré avec une chambre CIRCULAIRE en double trait ;
    ///   • `R02Rectangle` sur `A600-ELEMENT ASSAINISSEMENT` : vingt polylignes — dix états
    ///     de visibilité, **deux carrés concentriques** chacun, le second à 11/12 du
    ///     premier. Un cadre carré avec une chambre RECTANGULAIRE ;
    ///   • `R01Carre` : dix INSERT des `Regard NxN`, le même contenu en bloc dynamique.
    ///
    /// Le choix chambre ronde / chambre carrée existe donc **déjà** au gabarit, en deux
    /// blocs — ce qui explique enfin `R02Rectangle`, que l'extension n'exploitait pas, un
    /// point que <see cref="RegardCoteRules"/> avait relevé sans pouvoir le trancher.
    ///
    /// **Et pourtant aucun des deux ne répond à la demande**, pour trois raisons qui se
    /// vérifient dans le DXF :
    ///
    ///   1. leurs chambres sont en **trait plein** (`ParCalque`), pas en `CACHE` ;
    ///   2. ils sont **carrés**. Malgré son nom, `R02Rectangle` l'est aussi : ses dix
    ///      étiquettes figées disent « 20x20 » … « 120x120 » et ses polylignes sont des
    ///      carrés. Aucun des 138 blocs du gabarit ne porte deux cotes distinctes ;
    ///   3. chaque état de ces deux blocs embarque son **MTEXT figé** (« R1 / 60x60 /
    ///      Fe : 0.00 »), qui appartient à la définition : on ne peut pas le corriger par
    ///      instance, et c'est pourquoi <see cref="OuvrageCarre"/> n'ose pas poser
    ///      d'étiquette par-dessus un bloc dynamique.
    ///
    /// D'où la règle : **la chambre demandée est TRACÉE**, en `CACHE` sur
    /// `A600-ELEMENT ASSAINISSEMENT`, et le symbole du gabarit reste accessible tel quel
    /// par <see cref="FormeChambre.Gabarit"/> — qui est le comportement d'avant, pour
    /// qu'une touche Entrée ne change pas un plan déjà commencé.
    ///
    /// ## Aucune épaisseur de paroi ne se déduit
    ///
    /// On pourrait croire la chambre calculable depuis le cadre. Elle ne l'est pas.
    /// Rapport du rayon de chambre au demi-côté, relevé bloc par bloc : 20x20 → 0,90 ·
    /// 60x60 → 0,83 · 100x100 → 0,80 · 120x120 → 0,67 — ce dernier reprenant telles
    /// quelles les cercles du 100x100. Quatre valeurs pour quatre tailles : ces cercles
    /// ont été dessinés à la main. La chambre est donc **SAISIE**, et proposée à l'aplomb
    /// du cadre — ce qui se voit et se corrige — plutôt qu'en retrait inventé, qui ne se
    /// verrait pas. Le point de centre du gabarit n'est pas repris non plus : son rayon
    /// varie lui aussi (0,01 au 20x20, 0,02 ailleurs).
    ///
    /// ## Le calque et le type de ligne
    ///
    /// `A600-ELEMENT ASSAINISSEMENT` et `CACHE`, comme demandé. Ce n'est pas une
    /// convention nouvelle : <see cref="FosseCommands"/> dessine déjà l'emprise enterrée
    /// d'une fosse ainsi, douze tirets sur le périmètre. La chambre est sous le tampon, on
    /// ne la voit pas depuis la surface ; le cadre, lui, reste en trait plein.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class RegardFormeRules
    {
        /// <summary>
        /// Le bloc du gabarit qui porte un cadre carré à chambre rectangulaire. **Il n'est
        /// pas posé** : voir <see cref="PourquoiPasR02Rectangle"/>. Nommé ici parce qu'un
        /// relevé vaut d'être écrit, même quand il ne sert pas.
        /// </summary>
        public const string BlocChambreRectangulaire = "R02Rectangle";

        /// <summary>Préfixe des blocs tracés : celui du gabarit, pour que le réseau les lise.</summary>
        public const string PrefixeBlocTrace = "Regard";

        /// <summary>
        /// Nombre de tirets visés sur le périmètre de la chambre — douze, comme l'emprise
        /// de <see cref="FosseCommands"/>. Même convention, un seul réglage.
        /// </summary>
        public const double RepetitionsMotif = 12.0;

        /// <summary>
        /// Deux cotes sont « la même » à moins d'un demi-millimètre près : un regard saisi
        /// 60 × 60,0001 est un carré, et doit pouvoir prendre le bloc du gabarit.
        /// </summary>
        public const double ToleranceCoteCm = 0.05;

        /// <summary>
        /// Rapports relevés du rayon de chambre au demi-côté du cadre, dans les blocs
        /// `Regard NxN` du gabarit — la preuve qu'aucune épaisseur de paroi ne s'en déduit.
        /// </summary>
        public static readonly ReadOnlyCollection<double> RapportsReleves =
            new ReadOnlyCollection<double>(new[] { 0.90, 0.8333, 0.80, 0.6667 });

        /// <summary>Les tailles auxquelles <see cref="RapportsReleves"/> se rapporte.</summary>
        public static readonly ReadOnlyCollection<int> TaillesRelevees =
            new ReadOnlyCollection<int>(new[] { 20, 60, 100, 120 });

        /// <summary>Le calque de la chambre : A600, celui des éléments d'assainissement.</summary>
        public static string CalqueChambre() { return CalquesArod.ElementAssainissement; }

        /// <summary>Le calque du cadre tracé : le même, en trait plein.</summary>
        public static string CalqueCadre() { return CalquesArod.ElementAssainissement; }

        /// <summary>Le type de ligne de la chambre : le motif tireté du gabarit.</summary>
        public static string TypeDeLigneChambre() { return TypesDeLigneNoms.Cache; }

        /// <summary>Longueur du motif tireté, pour en régler l'échelle.</summary>
        public static double LongueurMotifChambre() { return TypesDeLigneNoms.LongueurCache; }

        /// <summary>Vrai si les deux cotes diffèrent assez pour que ce soit un rectangle.</summary>
        public static bool EstRectangulaire(double longueurCm, double largeurCm)
        {
            if (double.IsNaN(longueurCm) || double.IsNaN(largeurCm)) return false;
            return Math.Abs(longueurCm - largeurCm) > ToleranceCoteCm;
        }

        /// <summary>
        /// Par quel chemin poser ce regard.
        ///
        /// Le bloc du gabarit ne sert que pour un cadre CARRÉ dont on n'a pas demandé de
        /// chambre : c'est le geste d'avant, et une touche Entrée doit le retrouver. Dès
        /// qu'une chambre est demandée — ronde ou rectangulaire — elle est tracée en trait
        /// caché, ce que le bloc ne sait pas faire ; et un cadre rectangulaire n'a aucun
        /// bloc au gabarit. Quand le bloc manque du dessin, on trace plutôt que de
        /// refuser : un plan ouvert sans le gabarit reste exploitable.
        /// </summary>
        public static RouteDuRegard Route(FormeRegard forme, FormeChambre chambre,
                                          bool blocDuGabaritDisponible)
        {
            if (forme == FormeRegard.Carre
                && chambre == FormeChambre.Gabarit
                && blocDuGabaritDisponible)
            {
                return RouteDuRegard.BlocDuGabarit;
            }
            return RouteDuRegard.Dessin;
        }

        /// <summary>Vrai si une chambre doit être tracée en trait caché.</summary>
        public static bool ChambreTracee(FormeChambre chambre)
        {
            return chambre == FormeChambre.Circulaire || chambre == FormeChambre.Rectangulaire;
        }

        /// <summary>
        /// Cote formatée pour l'étiquette : « 60x60 » pour un carré, « 60x40 » pour un
        /// rectangle — longueur d'abord. Le lecteur de plans accepte les deux :
        /// `profondeurs.py` lit `(\d+\s*[xX]\s*\d+)`, vérifié, pas supposé.
        /// </summary>
        public static string FormatCote(double longueurCm, double largeurCm)
        {
            return Nombre(longueurCm) + "x" + Nombre(largeurCm);
        }

        private static string Nombre(double cm)
        {
            if (double.IsNaN(cm)) return "NaN";
            double a = Math.Round(cm, 1, MidpointRounding.AwayFromZero);
            return Math.Abs(a - Math.Round(a)) < 1e-9
                ? ((long)Math.Round(a)).ToString(CultureInfo.InvariantCulture)
                : a.ToString("0.#", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Nom du bloc tracé. Trois exigences, et chacune a coûté une tentative :
        ///
        ///   • il commence par « Regard », parce que <see cref="ReseauLecture.EstSymboleOuvrage"/>
        ///     reconnaît les ouvrages à ce préfixe : un regard tracé hors bloc serait
        ///     INVISIBLE au calcul de fil d'eau et aux coupes ;
        ///   • il ne doit PAS ressembler à « Regard NxN », sinon
        ///     <see cref="RegardRules.TailleDepuisNomBloc"/> l'offrirait comme une taille du
        ///     gabarit alors qu'il n'en porte pas le dessin. D'où le suffixe, toujours
        ///     présent — « cadre » quand il n'y a pas de chambre ;
        ///   • il décrit la géométrie qu'il contient, chambre comprise : deux regards
        ///     60 × 40 dont l'un a une chambre ronde et l'autre une chambre carrée sont
        ///     DEUX blocs, et un seul nom pour les deux en écraserait un.
        ///
        /// Aucun caractère interdit dans un nom de bloc AutoCAD (`&lt; &gt; / \ " : ; ? * | , =`) :
        /// ni virgule — les cotes décimales s'écrivent au point —, ni ponctuation ajoutée.
        /// </summary>
        public static string NomBlocTrace(double longueurCm, double largeurCm,
                                          FormeChambre chambre, double aCm, double bCm)
        {
            string tete = PrefixeBlocTrace + " " + FormatCote(longueurCm, largeurCm);
            if (chambre == FormeChambre.Circulaire) return tete + " chambre D" + Nombre(aCm);
            if (chambre == FormeChambre.Rectangulaire)
                return tete + " chambre " + FormatCote(aCm, bCm);
            return tete + " cadre";
        }

        /// <summary>
        /// Diamètre de chambre circulaire proposé par défaut : le PETIT côté du cadre — le
        /// plus grand cercle qui y tienne. Ce n'est pas une mesure, c'est une proposition à
        /// l'aplomb du cadre ; aucun retrait n'est supposé (voir les quatre rapports
        /// relevés, en tête de ce fichier).
        /// </summary>
        public static double DiametreChambreParDefautCm(double longueurCm, double largeurCm)
        {
            if (double.IsNaN(longueurCm) || double.IsNaN(largeurCm)) return double.NaN;
            return Math.Min(longueurCm, largeurCm);
        }

        /// <summary>
        /// Vrai si la chambre saisie sort du cadre — à dire, parce que c'est presque
        /// toujours une faute de frappe, et jamais à corriger en silence.
        /// </summary>
        public static bool ChambreDeborde(FormeChambre chambre,
                                          double longueurCm, double largeurCm,
                                          double aCm, double bCm)
        {
            if (!ChambreTracee(chambre)) return false;
            if (double.IsNaN(longueurCm) || double.IsNaN(largeurCm)) return false;
            if (chambre == FormeChambre.Circulaire)
            {
                if (double.IsNaN(aCm)) return false;
                return aCm > longueurCm + ToleranceCoteCm
                    || aCm > largeurCm + ToleranceCoteCm;
            }
            if (double.IsNaN(aCm) || double.IsNaN(bCm)) return false;
            return aCm > longueurCm + ToleranceCoteCm
                || bCm > largeurCm + ToleranceCoteCm;
        }

        /// <summary>
        /// Longueur tracée de la chambre, en unités dessin (mètres) : le périmètre du
        /// rectangle, la circonférence du cercle. C'est ce qui règle l'échelle du motif
        /// tireté — douze tirets sur le tour, comme l'emprise d'une fosse.
        /// </summary>
        public static double LongueurTraceeChambre(FormeChambre chambre, double aM, double bM)
        {
            if (!ChambreTracee(chambre)) return 0.0;
            if (chambre == FormeChambre.Circulaire) return Math.PI * aM;
            return 2.0 * (aM + bM);
        }

        /// <summary>
        /// Les cotes en MÈTRES, dans l'ordre où le tracé les attend : cadre puis chambre.
        /// Un seul endroit divise par cent — le gabarit dessine au mètre (un `Regard 60x60`
        /// mesure 0,60 unité de côté, relevé), les cotes sont saisies en centimètres, et
        /// deux conversions finiraient par différer.
        /// </summary>
        public static double[] CotesEnMetres(double longueurCm, double largeurCm,
                                             double aCm, double bCm)
        {
            return new[] { longueurCm / 100.0, largeurCm / 100.0, aCm / 100.0, bCm / 100.0 };
        }

        /// <summary>Ce que le gabarit porte, pour qui relit le code plutôt que le DXF.</summary>
        public static string CeQueLeGabaritPorte()
        {
            return "LE CHOIX CHAMBRE RONDE / CHAMBRE CARREE EST DANS LE GABARIT DEPUIS"
                + " TOUJOURS. « Regard NxN » dessine un cadre carre et trois cercles :"
                + " chambre CIRCULAIRE. « " + BlocChambreRectangulaire + " » dessine dix"
                + " etats de deux carres concentriques, le second a 11/12 du premier :"
                + " chambre RECTANGULAIRE. Les deux blocs existaient ; l'extension n'en"
                + " exploitait qu'un.";
        }

        /// <summary>Pourquoi la chambre est tracée et non prise au bloc du gabarit.</summary>
        public static string PourquoiPasR02Rectangle()
        {
            return "« " + BlocChambreRectangulaire + " » N'EST PAS POSE, POUR TROIS RAISONS"
                + " QUI SE LISENT DANS LE DXF : sa chambre est en trait PLEIN et non en "
                + TypeDeLigneChambre() + ", alors que c'est le trait cache qui a ete"
                + " demande ; il est CARRE malgre son nom -- ses dix etiquettes figees"
                + " disent 20x20 ... 120x120 --, donc il ne porte pas deux cotes"
                + " distinctes ; et chacun de ses etats embarque son MTEXT fige, qui"
                + " appartient a la definition et ne se corrige pas par instance. La"
                + " chambre demandee est donc TRACEE, sur " + CalqueChambre()
                + ", et le symbole du gabarit reste accessible tel quel.";
        }

        /// <summary>Pourquoi la chambre est saisie et non calculée.</summary>
        public static string AucuneEpaisseurDeParoiNeSeDeduit()
        {
            return "AUCUNE EPAISSEUR DE PAROI N'EST DEDUCTIBLE DU CADRE. Rapport du rayon"
                + " de chambre au demi-cote, releve dans les blocs du gabarit : 20x20 ->"
                + " 0,90 · 60x60 -> 0,83 · 100x100 -> 0,80 · 120x120 -> 0,67, ce dernier"
                + " reprenant les cercles du 100x100. Quatre valeurs pour quatre tailles :"
                + " ces cercles ont ete dessines a la main. La chambre est donc SAISIE, et"
                + " proposee a l'aplomb du cadre -- ce qui se voit -- plutot qu'en retrait"
                + " invente, qui ne se verrait pas.";
        }

        /// <summary>Pourquoi le tracé est enfermé dans un bloc.</summary>
        public static string PourquoiUnBlocEtPasDesTraits()
        {
            return "LE TRACE EST ENFERME DANS UN BLOC PARCE QUE LE RESEAU SE LIT AUX"
                + " BLOCS. ReseauLecture ne retient que des BlockReference, et reconnait"
                + " un ouvrage au prefixe « " + PrefixeBlocTrace + " » : un regard pose en"
                + " polylignes libres serait invisible au calcul de fil d'eau, aux coupes"
                + " et a COTATION. Le nom porte un suffixe pour ne pas se faire passer"
                + " pour un « " + PrefixeBlocTrace + " NxN » du gabarit, dont il n'a pas le"
                + " dessin.";
        }

        /// <summary>Le mot à afficher dans le compte rendu de la commande.</summary>
        public static string Libelle(FormeRegard forme, FormeChambre chambre)
        {
            string f = forme == FormeRegard.Rectangle ? "rectangulaire" : "carre";
            string c;
            if (chambre == FormeChambre.Circulaire) c = "chambre circulaire en trait cache";
            else if (chambre == FormeChambre.Rectangulaire) c = "chambre rectangulaire en trait cache";
            else c = "symbole du gabarit, sans chambre tracee";
            return "regard " + f + ", " + c;
        }

        /// <summary>Les mots de l'invite de forme, dans l'ordre offert.</summary>
        public static ReadOnlyCollection<string> MotsForme()
        {
            return new ReadOnlyCollection<string>(new List<string> { "Carre", "Rectangle" });
        }

        /// <summary>
        /// Les mots de l'invite de chambre, dans l'ordre offert. `Gabarit` en dernier et
        /// par défaut : c'est le geste d'avant, et Entrée doit le retrouver.
        /// </summary>
        public static ReadOnlyCollection<string> MotsChambre()
        {
            return new ReadOnlyCollection<string>(
                new List<string> { "Circulaire", "Rectangulaire", "Gabarit" });
        }

        /// <summary>
        /// La chambre proposée par défaut selon la forme du cadre. Un cadre rectangulaire
        /// n'a pas de bloc au gabarit : lui proposer `Gabarit` serait proposer un chemin
        /// qui n'existe pas.
        /// </summary>
        public static FormeChambre ChambreParDefaut(FormeRegard forme)
        {
            return forme == FormeRegard.Rectangle
                ? FormeChambre.Circulaire
                : FormeChambre.Gabarit;
        }
    }
}
