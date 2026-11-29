using System;
using System.Collections.Generic;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// La nature de la surface à refaire. Le plan ne la connaît pas : elle est demandée.
    /// </summary>
    public enum Finition
    {
        /// <summary>Non renseignée : la surface est relevée, rien n'est chiffré.</summary>
        Inconnue,
        /// <summary>Dalle béton à découper puis à refaire en raccordement.</summary>
        DalleBeton,
        /// <summary>Dalle béton puis carrelage au plus proche de l'existant.</summary>
        Carrelage,
        /// <summary>Pavés (cour).</summary>
        Paves,
        /// <summary>Enrobé (cour, voirie).</summary>
        Enrobe,
        /// <summary>Grave-ciment (cour).</summary>
        GraveCiment,
        /// <summary>Terre ou espace vert : pas de réfection de surface.</summary>
        Aucune
    }

    /// <summary>Ce que le plan permet de dire de la réfection de surface.</summary>
    public enum VerdictRefection
    {
        /// <summary>Canalisation en élévation : pas de tranchée, pas de surface.</summary>
        SansObjet,
        /// <summary>Largeur ou longueur inconnues : pas de surface.</summary>
        Indeterminee,
        /// <summary>La surface est relevée.</summary>
        SurfaceRelevee
    }

    /// <summary>Ce qu'un passage de relevé de réfection a trouvé et fait.</summary>
    public sealed class BilanRefection
    {
        /// <summary>Canalisations dont la surface est relevée.</summary>
        public int Relevees;
        /// <summary>Canalisations en élévation.</summary>
        public int SansObjet;
        /// <summary>Surfaces non calculables.</summary>
        public int Indeterminees;
        /// <summary>Canalisations examinées.</summary>
        public int Examinees;
        /// <summary>Surface totale de tranchée, donc de réfection (m²).</summary>
        public double SurfaceM2;
    }

    /// <summary>
    /// La réfection de surface : la surface à rouvrir puis à refermer, ce qu'elle coûte
    /// quand les sources le permettent, et la **chaîne du devis** qu'elle alimente.
    ///
    /// **La surface est celle de la tranchée.** Le métré AROD est explicite : la ligne
    /// « Découpe et démolition de dalle béton, évacuation des gravois » est en m² et vaut
    /// `ROUNDUP(CoutX!N5, 0)`, où `N5` est la **surface de tranchée** `Σ L × l`
    /// (`comprehension_devis_travaux.md`). Pas de surlargeur de réfection : le référentiel
    /// n'en donne aucune, et en inventer une serait fabriquer des mètres carrés.
    ///
    /// **La même surface est facturée deux ou trois fois**, et c'est voulu — elle est
    /// démolie, puis refaite, puis éventuellement carrelée :
    ///
    /// | Ligne du devis | Unité | Quantité |
    /// |---|---|---|
    /// | Découpe et démolition de dalle béton, évacuation des gravois | m² | `ROUNDUP(N5, 0)` |
    /// | Réalisation de dalle béton en raccordement avec la dalle existante | m² | `= surface découpée` |
    /// | Fourniture et pose de carrelage au plus proche de l'existant | m² | `= surface de dalle` |
    ///
    /// Les deux dernières sont **chaînées par formule** à la première : les trois portent
    /// donc le **même entier**, l'arrondi au-dessus de la première se propageant aux
    /// suivantes. C'est un contrôle de cohérence que le plan peut faire : si les trois
    /// quantités divergent dans un devis, une formule a été écrasée à la main.
    ///
    /// **Un conflit de prix, qui n'en est pas un.** `prix_base.md` donne deux prix pour le
    /// pavé, dans deux blocs différents, et un grep naïf en choisirait un au hasard :
    ///
    /// | Bloc | Ligne | Prix |
    /// |---|---|---|
    /// | **Fourniture** (« consommables et éléments préfabriqués ») | `Pavé | m² | 100` | la **matière** |
    /// | **Sous-traitants** (« prestations sous-traitées … pavage/enrobé/asphalte ») | `Pavage m² | 55` | la **pose** |
    ///
    /// Ce ne sont pas deux estimations du même poste : c'est la fourniture et la pose, et
    /// elles **s'additionnent** — 155 EUR/m² posé. La structure en blocs que `prix_base.md`
    /// décrit lui-même le dit.
    ///
    /// **Et une omission qui parle.** Dans le bloc des sous-traitants, deux désignations
    /// portent leur unité dans leur nom — « Pavage **m²** », « Enrobé **m²** » — et la
    /// troisième, « Asphalte », ne la porte pas. L'omission est donc **informative** : on
    /// ne peut pas supposer que 45 soit un prix au m². L'asphalte est nommé, pas chiffré.
    /// Même discipline que pour le grillage avertisseur.
    ///
    /// **Ce que le plan ne sait pas.** La **nature** de la surface existante est une
    /// observation de terrain, pas une donnée du dessin : elle est **demandée**. Et
    /// l'**épaisseur de dalle** est une saisie du classeur (`C17`), sans valeur de
    /// référentiel : elle est demandée aussi, et son absence n'empêche que le volume de
    /// béton, pas la surface.
    ///
    /// **Ce passage ne dessine rien**, sixième de suite.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class RefectionRules
    {
        /// <summary>
        /// Le prix de **fourniture** du pavé : **100 EUR/m²** (`prix_base.md`, bloc
        /// Fourniture, « Pavé | m² | 100 »). La matière seule.
        /// </summary>
        public const double PaveFournitureEuroM2 = 100.0;

        /// <summary>
        /// Le prix de **pose** du pavage : **55 EUR/m²** (`prix_base.md`, bloc
        /// Sous-traitants, « Pavage m² | 55 »). La prestation seule.
        /// </summary>
        public const double PavagePoseEuroM2 = 55.0;

        /// <summary>
        /// Le prix de l'enrobé : **31 EUR/m²** (`prix_base.md`, bloc Sous-traitants,
        /// « Enrobé m² | 31 »).
        ///
        /// Aucune ligne de **fourniture** distincte n'existe pour l'enrobé, contrairement
        /// au pavé : ce prix est donc pris tel quel, sans addition.
        /// </summary>
        public const double EnrobeEuroM2 = 31.0;

        /// <summary>
        /// La surface de tranchée d'une canalisation, en m² : largeur × longueur
        /// **développée**. NaN si une donnée manque.
        /// </summary>
        public static double SurfaceM2(double largeurM, double longueurM)
        {
            if (double.IsNaN(largeurM) || double.IsInfinity(largeurM) || largeurM <= 0)
                return double.NaN;
            if (double.IsNaN(longueurM) || double.IsInfinity(longueurM) || longueurM < 0)
                return double.NaN;
            return largeurM * longueurM;
        }

        /// <summary>
        /// La surface portée au devis, en m² : `ROUNDUP(surface, 0)`.
        ///
        /// **Arrondi au-dessus**, et non à l'entier le plus proche comme la quantité de
        /// terrassement : le classeur emploie `ROUNDUP` ici et `ROUND` là, et les deux
        /// sont respectés tels quels. S'appliquer au **total** et non tronçon par tronçon :
        /// arrondir chaque tronçon au-dessus gonflerait la somme.
        /// </summary>
        public static double SurfaceDevisM2(double surfaceTotaleM2)
        {
            if (double.IsNaN(surfaceTotaleM2) || double.IsInfinity(surfaceTotaleM2)
                || surfaceTotaleM2 < 0)
                return double.NaN;
            return Math.Ceiling(surfaceTotaleM2 - Eps);
        }

        /// <summary>
        /// Le volume de béton de la dalle, en m³ : surface × épaisseur.
        ///
        /// NaN si l'épaisseur n'est pas renseignée — c'est une saisie du classeur
        /// (`C17`), aucune valeur du référentiel ne la fixe, et un défaut inventé ici
        /// passerait pour une prescription.
        /// </summary>
        public static double VolumeBetonM3(double surfaceM2, double epaisseurDalleM)
        {
            if (double.IsNaN(surfaceM2) || double.IsInfinity(surfaceM2) || surfaceM2 <= 0)
                return double.NaN;
            if (double.IsNaN(epaisseurDalleM) || double.IsInfinity(epaisseurDalleM)
                || epaisseurDalleM <= 0)
                return double.NaN;
            return surfaceM2 * epaisseurDalleM;
        }

        /// <summary>
        /// Le prix au m² d'une finition, ou NaN quand les sources ne le donnent pas.
        ///
        /// Le pavé **additionne** fourniture et pose, parce que ce sont deux blocs
        /// distincts de `prix_base.md` et non deux estimations du même poste. L'asphalte
        /// rend NaN : son prix existe, mais sans unité — voir <see cref="Tarif"/>.
        /// </summary>
        public static double PrixEuroM2(Finition finition)
        {
            switch (finition)
            {
                case Finition.Paves: return PaveFournitureEuroM2 + PavagePoseEuroM2;
                case Finition.Enrobe: return EnrobeEuroM2;
                default: return double.NaN;
            }
        }

        /// <summary>
        /// Le nombre de fois que la surface apparaît dans le devis, pour la chaîne de la
        /// dalle : deux pour une dalle béton (découpe puis réalisation), trois quand un
        /// carrelage la recouvre.
        ///
        /// Rend **un** pour les finitions de cour : le référentiel les traite dans un bloc
        /// « Surface de cour » distinct, saisi par zone, et non dans la chaîne de la dalle.
        /// Rend **zéro** quand il n'y a pas de réfection.
        /// </summary>
        public static int OccurrencesAuDevis(Finition finition)
        {
            switch (finition)
            {
                case Finition.Carrelage: return 3;
                case Finition.DalleBeton: return 2;
                case Finition.Paves:
                case Finition.Enrobe:
                case Finition.GraveCiment:
                case Finition.Inconnue: return 1;
                default: return 0;
            }
        }

        /// <summary>
        /// Le coût indicatif de la finition, en euros : la surface du devis au prix du m².
        /// NaN quand le prix n'est pas dans les sources.
        /// </summary>
        public static double CoutIndicatifEuro(double surfaceDevisM2, Finition finition)
        {
            double prix = PrixEuroM2(finition);
            if (double.IsNaN(prix)) return double.NaN;
            if (double.IsNaN(surfaceDevisM2) || double.IsInfinity(surfaceDevisM2)
                || surfaceDevisM2 < 0)
                return double.NaN;
            return surfaceDevisM2 * prix;
        }

        /// <summary>Le verdict.</summary>
        public static VerdictRefection Juger(double surfaceM2, bool enterree)
        {
            if (!enterree) return VerdictRefection.SansObjet;
            if (double.IsNaN(surfaceM2) || double.IsInfinity(surfaceM2)
                || surfaceM2 <= Eps)
                return VerdictRefection.Indeterminee;
            return VerdictRefection.SurfaceRelevee;
        }

        /// <summary>Le mot-clé d'invite d'une finition.</summary>
        public static string MotCle(Finition finition)
        {
            switch (finition)
            {
                case Finition.DalleBeton: return "Dalle";
                case Finition.Carrelage: return "Carrelage";
                case Finition.Paves: return "Paves";
                case Finition.Enrobe: return "Enrobe";
                case Finition.GraveCiment: return "GraveCiment";
                case Finition.Aucune: return "Aucune";
                default: return "Inconnue";
            }
        }

        /// <summary>
        /// La finition désignée par un mot-clé. Rend <see cref="Finition.Inconnue"/> pour
        /// tout ce qui n'est pas reconnu, y compris le vide et le nul : ne rien savoir est
        /// un état légitime ici, et il vaut mieux que de supposer une dalle.
        /// </summary>
        public static Finition FinitionDepuisMotCle(string motCle)
        {
            if (string.IsNullOrEmpty(motCle)) return Finition.Inconnue;
            string m = motCle.Trim();
            foreach (Finition f in new[] { Finition.DalleBeton, Finition.Carrelage,
                                            Finition.Paves, Finition.Enrobe,
                                            Finition.GraveCiment, Finition.Aucune })
            {
                if (string.Equals(m, MotCle(f), StringComparison.OrdinalIgnoreCase))
                    return f;
            }
            return Finition.Inconnue;
        }

        /// <summary>Le nom d'une finition, en clair.</summary>
        public static string NomFinition(Finition finition)
        {
            switch (finition)
            {
                case Finition.DalleBeton: return "dalle beton";
                case Finition.Carrelage: return "dalle beton + carrelage";
                case Finition.Paves: return "paves";
                case Finition.Enrobe: return "enrobe";
                case Finition.GraveCiment: return "grave-ciment";
                case Finition.Aucune: return "aucune (terre, espace vert)";
                default: return "non renseignee";
            }
        }

        /// <summary>
        /// Une ligne de relevé, pour la console. Rend null quand il n'y a rien à relever.
        /// </summary>
        public static string Ligne(string repere, double surfaceM2,
                                   VerdictRefection verdict)
        {
            if (verdict != VerdictRefection.SurfaceRelevee) return null;

            string r = (repere ?? string.Empty).Trim();
            return (r.Length == 0 ? "" : r + " " + Separateur + " ")
                 + Nombre(surfaceM2) + " m2 de surface";
        }

        /// <summary>Ce que le verdict signifie, en clair. Null quand il se suffit.</summary>
        public static string Explication(VerdictRefection verdict)
        {
            switch (verdict)
            {
                case VerdictRefection.Indeterminee:
                    return "Largeur ou longueur inconnues : la surface de tranchee ne se"
                         + " calcule pas. La largeur vient du Tableau 11, donc du diametre"
                         + " et de la profondeur -- CANALMODIF enregistre les diametres,"
                         + " FILEAU cale les profondeurs.";
                case VerdictRefection.SansObjet:
                    return "Canalisation en elevation : pas de tranchee, donc aucune"
                         + " surface a refaire.";
                default:
                    return null;
            }
        }

        /// <summary>Libellé court d'un verdict, pour un relevé en console.</summary>
        public static string NomVerdict(VerdictRefection verdict)
        {
            switch (verdict)
            {
                case VerdictRefection.SurfaceRelevee: return "surface relevee";
                case VerdictRefection.Indeterminee: return "surface incalculable";
                case VerdictRefection.SansObjet: return "en elevation (sans objet)";
                default: return null;
            }
        }

        /// <summary>
        /// La chaîne du devis : combien de fois la surface y passe, et par quelles
        /// formules. Rend null quand il n'y a pas de réfection.
        /// </summary>
        public static string ChaineDuDevis(Finition finition)
        {
            int n = OccurrencesAuDevis(finition);
            if (n <= 0)
            {
                return "Pas de refection de surface : rien a decouper, rien a refaire.";
            }
            if (finition == Finition.Paves || finition == Finition.Enrobe
                || finition == Finition.GraveCiment)
            {
                return "Finition de COUR : le referentiel la traite dans un bloc"
                     + " « Surface de cour » distinct, SAISI PAR ZONE (longueur, largeur,"
                     + " epaisseur terrassee, epaisseur de dalle), et non dans la chaine de"
                     + " la dalle. La surface de tranchee reste la base de la decoupe.";
            }
            if (finition == Finition.Inconnue)
            {
                return "Finition non renseignee : la surface est relevee, mais ni la chaine"
                     + " du devis ni le cout ne peuvent etre dits. La nature de la surface"
                     + " existante est une observation de terrain, pas une donnee du plan.";
            }

            string t = "LA MEME SURFACE EST FACTUREE " + (n == 3 ? "TROIS" : "DEUX")
                     + " FOIS, et c'est voulu : elle est demolie, puis refaite";
            if (n == 3) t += ", puis carrelee";
            t += ". (1) « Decoupe et demolition de dalle beton, evacuation des gravois »,"
               + " m2, ROUNDUP(N5,0). (2) « Realisation de dalle beton en raccordement avec"
               + " la dalle existante », m2, = surface decoupee.";
            if (n == 3)
            {
                t += " (3) « Fourniture et pose de carrelage au plus proche de"
                   + " l'existant », m2, = surface de dalle.";
            }
            t += " Les lignes suivantes sont CHAINEES PAR FORMULE a la premiere : elles"
               + " portent donc le MEME ENTIER, l'arrondi au-dessus se propageant. Si les"
               + (n == 3 ? " trois" : " deux") + " quantites divergent dans un devis, une"
               + " formule a ete ecrasee a la main.";
            return t;
        }

        /// <summary>
        /// Ce que les sources donnent comme prix pour cette finition, et ce qu'elles n'en
        /// donnent pas.
        /// </summary>
        public static string Tarif(Finition finition)
        {
            switch (finition)
            {
                case Finition.Paves:
                    return "PAVES : " + Seuil(PaveFournitureEuroM2) + " EUR/m2 de"
                         + " FOURNITURE (prix_base.md, bloc Fourniture, « Pave | m2 | 100 »)"
                         + " PLUS " + Seuil(PavagePoseEuroM2) + " EUR/m2 de POSE"
                         + " sous-traitee (bloc Sous-traitants, « Pavage m2 | 55 ») = "
                         + Seuil(PrixEuroM2(Finition.Paves)) + " EUR/m2 pose. Ce ne sont"
                         + " PAS deux estimations du meme poste : la structure en blocs que"
                         + " prix_base.md decrit lui-meme distingue la matiere de la"
                         + " prestation, et elles s'ADDITIONNENT. Un grep naif en aurait"
                         + " choisi une au hasard. A completer : ces "
                         + Seuil(PrixEuroM2(Finition.Paves)) + " EUR/m2 sont un COUT DE"
                         + " REVIENT, pas un prix de devis -- la matiere passe par les frais"
                         + " generaux de fourniture et la pose par ceux de sous-traitance,"
                         + " ce qui porte le pave pose a environ 223 EUR/m2 au devis."
                         + " COTATION ESSais donne la chaine en entier.";
                case Finition.Enrobe:
                    return "ENROBE : " + Seuil(EnrobeEuroM2) + " EUR/m2 (bloc"
                         + " Sous-traitants, « Enrobe m2 | 31 »). Aucune ligne de"
                         + " FOURNITURE distincte n'existe pour l'enrobe, contrairement au"
                         + " pave : ce prix est donc pris tel quel, sans addition.";
                case Finition.DalleBeton:
                case Finition.Carrelage:
                    return "AUCUN PRIX dans les sources depouillees, ni pour la dalle"
                         + " beton ni pour le carrelage : la surface et le volume de beton"
                         + " sont donnes, le cout non.";
                case Finition.GraveCiment:
                    return "AUCUN PRIX pour le grave-ciment dans les sources depouillees,"
                         + " alors que le pave et l'enrobe en ont un. La surface est donnee,"
                         + " le cout non.";
                case Finition.Aucune:
                    return null;
                default:
                    return "Finition non renseignee : aucun prix ne peut etre applique.";
            }
        }

        /// <summary>
        /// L'omission qui parle : l'asphalte n'a pas d'unité là où ses voisines en ont une.
        /// </summary>
        public const string Asphalte =
            "UNE OMISSION QUI PARLE. Dans le bloc des sous-traitants, deux designations"
            + " portent leur unite dans leur NOM -- « Pavage m2 », « Enrobe m2 » -- et la"
            + " troisieme, « Asphalte », ne la porte pas. L'omission est donc INFORMATIVE :"
            + " on ne peut pas supposer que 45 soit un prix au m2. L'asphalte est NOMME,"
            + " pas chiffre, et il n'est donc pas propose comme finition. Meme discipline"
            + " que pour le grillage avertisseur.";

        /// <summary>Pas de surlargeur de réfection, parce que le référentiel n'en donne pas.</summary>
        public const string PasDeSurlargeur =
            "LA SURFACE EST CELLE DE LA TRANCHEE, sans surlargeur. Le metre AROD est"
            + " explicite : la ligne de decoupe vaut ROUNDUP(N5,0), ou N5 est la SURFACE DE"
            + " TRANCHEE (somme des L x l). Les travaux de voirie ajoutent souvent une"
            + " surlargeur de refection ; le referentiel depouille n'en donne AUCUNE, et en"
            + " inventer une serait fabriquer des metres carres.";

        /// <summary>La largeur retenue, et pourquoi.</summary>
        public const string LargeurRetenue =
            "LA LARGEUR EST CELLE DU TABLEAU 11, comme pour COTATION DEblai et pour la meme"
            + " raison : le referentiel demande de RECALER IMPERATIVEMENT son repere de"
            + " pre-metre sur le tableau (regles_conception.md S4), et le classeur saisit"
            + " 0,5 m. La surface de refection calculee ici est donc PLUS GRANDE que celle"
            + " du classeur -- et elle entre deux ou trois fois dans le devis, ce qui"
            + " multiplie l'ecart d'autant.";

        /// <summary>L'épaisseur de dalle est une saisie, pas une valeur de référentiel.</summary>
        public const string EpaisseurEstUneSaisie =
            "L'EPAISSEUR DE DALLE est une SAISIE du classeur (C17), pas une valeur du"
            + " referentiel : aucune source depouillee ne la fixe. Elle est donc demandee,"
            + " et son absence n'empeche que le VOLUME DE BETON -- pas la surface, qui ne"
            + " depend pas d'elle. Un defaut invente ici passerait pour une prescription.";

        /// <summary>Ce que le référentiel ne permet pas de dire de la réfection.</summary>
        public const string HorsControle =
            "Hors de portee. La NATURE de la surface existante est une observation de"
            + " terrain, pas une donnee du dessin : elle est demandee, et « non renseignee »"
            + " reste un etat legitime -- mieux vaut cela que supposer une dalle. Le"
            + " referentiel ne dit pas non plus le delai de sechage du beton ni les"
            + " regles de raccord d'aspect (« au plus"
            + " proche de l'existant » est un engagement de resultat, pas une quantite). Ce"
            + " passage dit COMBIEN de surface est touchee et combien de fois elle passe au"
            + " devis ; il ne dit pas de quoi elle est faite. Quant a la SIGNALISATION de"
            + " chantier, elle n'est dans aucune source : COTATION CHantier le dit et"
            + " releve ce que les sources portent a la place.";

        /// <summary>Pourquoi ce passage ne dessine rien.</summary>
        public const string PourquoiAucunDessin =
            "Ce passage ne DESSINE rien, sixieme de suite : une surface de refection est"
            + " une quantite de metre. Et l'emprise qu'il pourrait hachurer est exactement"
            + " la tranchee, dont la largeur est deja celle que COTATION Tranchee cote.";

        /// <summary>Les totaux, dits en clair. Rend null quand il n'y a rien à fournir.</summary>
        public static string Total(double surfaceM2, Finition finition,
                                   double epaisseurDalleM)
        {
            if (double.IsNaN(surfaceM2) || double.IsInfinity(surfaceM2)
                || surfaceM2 <= Eps)
                return null;

            double devis = SurfaceDevisM2(surfaceM2);
            string t = Nombre(surfaceM2) + " m2 de surface de tranchee, "
                     + Nombre(devis) + " m2 au devis (arrondi AU-DESSUS), finition "
                     + NomFinition(finition) + ".";

            int n = OccurrencesAuDevis(finition);
            if (n > 1)
            {
                t += " Elle y passe " + n.ToString(CultureInfo.InvariantCulture)
                   + " fois, soit " + Nombre(devis * n) + " m2 factures.";
            }

            double beton = VolumeBetonM3(devis, epaisseurDalleM);
            if (!double.IsNaN(beton))
            {
                t += " Dalle de " + Nombre(epaisseurDalleM) + " m : "
                   + Nombre(beton) + " m3 de beton.";
            }

            double cout = CoutIndicatifEuro(devis, finition);
            if (!double.IsNaN(cout))
            {
                t += " Finition : " + Nombre(cout) + " EUR indicatifs a "
                   + Seuil(PrixEuroM2(finition)) + " EUR/m2.";
            }
            return t;
        }

        /// <summary>Le bilan en clair. Ne mentionne que ce qui est arrivé.</summary>
        public static string Bilan(BilanRefection b)
        {
            if (b == null) return null;

            List<string> parts = new List<string>();
            if (b.Relevees > 0)
                parts.Add(Compte(b.Relevees, "surface relevee", "surfaces relevees"));
            if (b.Indeterminees > 0)
                parts.Add(Compte(b.Indeterminees, "incalculable", "incalculables"));
            if (b.SansObjet > 0)
                parts.Add(Compte(b.SansObjet, "en elevation", "en elevation"));

            if (parts.Count == 0)
            {
                return b.Examinees == 0
                    ? "Rien a relever : aucune canalisation du reseau."
                    : "Rien a signaler.";
            }
            return string.Join(" " + Separateur + " ", parts.ToArray());
        }

        /// <summary>Pourquoi rien n'a été relevé, quand c'est le cas. Null sinon.</summary>
        public static string Explication(int relevees, int examinees, int enterrees)
        {
            if (relevees > 0) return null;
            if (examinees == 0)
            {
                return "Aucune canalisation raccordee a deux ouvrages : la surface se"
                     + " calcule sur la largeur du Tableau 11, donc sur le reseau."
                     + " Verifier le raccordement des traces.";
            }
            if (enterrees == 0)
            {
                return "Toutes les canalisations de ce plan sont en elevation : aucune"
                     + " surface a refaire.";
            }
            return "Aucune surface calculable : il manque les diametres, les profondeurs,"
                 + " ou les deux. FILEAU cale les profondeurs, CANALMODIF enregistre les"
                 + " diametres.";
        }

        /// <summary>Le séparateur des cotes du plan : le point médian du gabarit.</summary>
        private const string Separateur = "·";

        private const double Eps = 1e-9;

        private static string Nombre(double v)
        {
            double a = Math.Round(v, 2);
            if (a == 0.0) a = 0.0;
            return a.ToString("0.00", CultureInfo.InvariantCulture);
        }

        private static string Seuil(double v)
        {
            return v.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private static string Compte(int n, string singulier, string pluriel)
        {
            return n.ToString(CultureInfo.InvariantCulture) + " " + (n > 1 ? pluriel : singulier);
        }
    }
}
