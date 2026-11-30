using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace AutoCADExtensions.Modules
{
    /// <summary>
    /// Les calques du gabarit AROD — **relevés**, pas choisis.
    ///
    /// Liste établie en lisant la table LAYER de `app/ui-v2/data/_trame-arod-extrait.dxf` :
    /// elle en définit **27**, et pas un de plus. Tout calque qu'une commande écrit doit
    /// figurer ici, sinon le plan produit sort de la charte — invisible pour la chaîne de
    /// relecture, absent des jeux d'impression du gabarit.
    ///
    /// Trois modules écrivaient des noms inventés (« MURS_RDC », « EAUX_USEES »,
    /// « ROUTES »…) ; le banc de test vérifie désormais l'appartenance à cette liste, ce
    /// qui transforme la règle « tout dans les bons calques » en quelque chose qu'une
    /// machine refuse au lieu d'un principe qu'on oublie.
    ///
    /// Fichier PUR : aucun type AutoCAD, donc testable hors AutoCAD.
    /// </summary>
    public static class CalquesArod
    {
        // ── Bâtiment ────────────────────────────────────────────────────────────
        /// <summary>Murs de rez-de-chaussée.</summary>
        /// <summary>
        /// Calque de la légende, et plus largement des DIAGRAMMES encadrés posés à côté du
        /// plan. Relevé dans le gabarit : il porte 26 lignes, 29 polylignes, 162 MTEXT, des
        /// arcs, un cercle, des hachures et un bloc — ce n'est pas une simple liste de mots
        /// mais bien la couche du dessin d'accompagnement. C'est pourquoi le PROFIL EN LONG
        /// y va : la charte n'a pas de calque dédié, et c'est le seul qui corresponde.
        /// </summary>
        public const string Legende = "A002-LEGENDE";

        /// <summary>
        /// Calque du **FOND CADASTRAL**. Il était dans <see cref="Tous"/> sans constante,
        /// donc aucune commande ne pouvait le lire : `COTATION MATerialisation` en avait
        /// besoin, et c'est ce qui lui en donne une.
        ///
        /// Relevé par deux autorités — `logique_metier_plan_arod.md` le déclare
        /// « Fond cadastral », ACI **251**, type de ligne `Continuous`, et
        /// `format_plan_arod.md` le reprend dans sa liste. La mention de légende du
        /// gabarit, ✅ VÉRIFIÉ, dit l'usage réel : « D'après relevé sur place, fond de plan
        /// fourni et **extrait cadastral**… », le fond pouvant être cadastre, image
        /// (<c>A001-IMAGE</c>) et/ou relevé.
        ///
        /// **Mais le gabarit le livre quasi vide**, et c'est un relevé de première main sur
        /// `_trame-arod-extrait.dxf` : il n'y porte que **deux** entités — une LWPOLYLINE
        /// ouverte de deux sommets, longue de **17,247 m**, et une HATCH de motif `ANSI31`
        /// à une boucle de quatre arêtes. Deux entités ne sont pas un parcellaire. La
        /// couche existe donc, nommée pour cet usage, et n'a pas de données.
        /// </summary>
        public const string Cadastre = "A002-CADASTRE";

        /// <summary>Couleur ACI du fond cadastral, d'après `logique_metier_plan_arod.md`.</summary>
        public const short CadastreAci = 251;

        /// <summary>
        /// Calque des COTES. **Le seul de cette classe qui ne soit PAS dans les 27 du
        /// gabarit** — et c'est voulu.
        ///
        /// Le gabarit ne porte aucun calque de cotation : j'ai relevé ses 27, aucun nom ne
        /// parle de cote. Mais `arod-design-system.js` en déclare deux, et ce sont
        /// exactement les **deux seuls** calques que le design system déclare et que le
        /// gabarit n'a pas :
        ///
        /// - `A610-COTES OUVRAGES`, ACI 5, type de ligne `Continuous` ;
        /// - `A611-COTES OFFSETS`, ACI 6, type de ligne `CACHE` (cotes d'offset TV).
        ///
        /// L'explication tient : un gabarit ne contient pas de cotes, parce qu'une cote se
        /// dessine, elle n'est pas du mobilier de fond de plan. Le nom suit la
        /// nomenclature `Annn-` de la charte, et `A610` est le voisin immédiat de
        /// `A600-ELEMENT ASSAINISSEMENT`. C'est donc une autorité de la charte, pas une
        /// invention — mais une autorité plus faible que le gabarit, et dite comme telle.
        ///
        /// Conséquence pratique : la commande doit le CRÉER, avec la couleur et le type de
        /// ligne que le design system déclare. Il n'est pas dans <see cref="Tous"/>, et un
        /// test vérifie qu'il n'y est pas.
        /// </summary>
        public const string CotesOuvrages = "A610-COTES OUVRAGES";

        /// <summary>Couleur ACI de <see cref="CotesOuvrages"/>, d'après le design system.</summary>
        public const short CotesOuvragesAci = 5;

        public const string MursRdc = "A210-MURS RDC";
        /// <summary>Murs de sous-sol.</summary>
        public const string MursSsol = "A220-MURS SSOL";
        /// <summary>Cloisons de caves.</summary>
        public const string CloisonsCaves = "A230-CLOISONS CAVES";
        /// <summary>Hachure des murs de RDC.</summary>
        public const string HachMursRdc = "AH1-HACH MURS RDC";
        /// <summary>
        /// Hachure des murs de sous-sol. ⚠ Une ESPACE après « AH2 », là où ses deux
        /// voisins ont un tiret : c'est ainsi dans le gabarit, et le corriger créerait un
        /// 28e calque que rien ne connaît.
        /// </summary>
        public const string HachMursSs = "AH2 HACH MURS SS";
        /// <summary>Hachure des cloisons.</summary>
        public const string HachMursCloisons = "AH3-HACH MURS CLOISONS";

        // ── Canalisations ───────────────────────────────────────────────────────
        /// <summary>Eaux usées, enterrées.</summary>
        public const string CanaEuEnt = "A510-CANA EU ENT";
        /// <summary>Eaux usées, en élévation.</summary>
        public const string CanaEuElev = "A520-CANA EU ELEV";
        /// <summary>Eaux pluviales, enterrées.</summary>
        public const string CanaEpEnt = "A530-CANA EP ENT";
        /// <summary>Eaux pluviales, en élévation.</summary>
        public const string CanaEpElev = "A540-CANA EP ELEV";
        /// <summary>Unitaire, enterré.</summary>
        public const string CanaUnitaireEnt = "A550-CANA UNITAIRE ENT";
        /// <summary>Unitaire, en élévation.</summary>
        public const string CanaUnitaireElev = "A560-CANA UNITAIRE ELEV";
        /// <summary>Tracé supposé, enterré.</summary>
        public const string CanaEntSuppose = "A570-CANA ENT SUPPOSE";
        /// <summary>Tracé supposé, en élévation.</summary>
        public const string CanaElevSuppose = "A580-CANA ELEV SUPPOSE";

        /// <summary>
        /// **Réseau PUBLIC** — le calque que le gabarit n'a pas, et qui manquait à
        /// `COTATION EMPrise` : ses 27 calques classent par nature d'effluent, par
        /// situation, par bâti, par annotation, **jamais par propriété**.
        ///
        /// Il n'est **pas** dans <see cref="Tous"/>, et c'est voulu : cette liste est le
        /// **relevé** du gabarit, pas la liste des calques permis. Le précédent existe —
        /// <see cref="CotesOuvrages"/> est lui aussi créé par l'extension sans être au
        /// gabarit.
        ///
        /// **Le numéro suit la règle du gabarit**, et il n'en reste qu'un : `format_plan_arod.md`
        /// écrit « CANA : `A5x0` ; x0 pair = ELEV, impair = ENT ». `A590` est donc ENT, ce
        /// qui convient — un réseau public d'assainissement est enterré sous voirie, jamais
        /// en élévation —, et après lui la série `A5x0` est **épuisée** : `A600` est déjà
        /// l'élément d'assainissement. Voir `CalquePublicRules`.
        /// </summary>
        public const string CanaPublic = "A590-CANA PUBLIC";

        /// <summary>
        /// Couleur ACI de <see cref="CanaPublic"/> : **252**.
        ///
        /// La charte veut que « la couleur porte le sens » — EU 170, EP 140, unitaire 86,
        /// supposé 6, observations 1, cadastre 251, cotes 5. Aucune n'est libre pour le
        /// public, et le corpus n'en fixe pas : **252 est une décision**, prise sur le même
        /// raisonnement que le reste. Le réseau public appartient à la même catégorie que
        /// le fond cadastral — un **contexte**, pas l'objet du relevé — donc il prend
        /// l'index voisin du sien dans la même rampe de gris, lisible contre lui sans
        /// revendiquer une couleur de nature.
        /// </summary>
        public const short CanaPublicAci = 252;

        // ── Ouvrages, textes, divers ────────────────────────────────────────────
        /// <summary>Symboles d'ouvrage et étiquettes de canalisation.</summary>
        public const string ElementAssainissement = "A600-ELEMENT ASSAINISSEMENT";
        /// <summary>
        /// Calque de regards du gabarit. Vérifié : il ne porte **aucun INSERT** dans
        /// l'extrait — les regards réels sont sur `A600-ELEMENT ASSAINISSEMENT`. Deux
        /// documents du dépôt affirment le contraire ; ils ont tort.
        /// </summary>
        public const string Regards = "A600-REGARDS";
        /// <summary>Observations et défauts.</summary>
        public const string Observations = "A700-OBSERVATIONS";
        /// <summary>Textes — porte les étiquettes de siphon (« SPH », h 0,17).</summary>
        public const string Texte = "AT1-TEXTE";
        /// <summary>Aménagement extérieur : c'est là que tombe le VRD.</summary>
        public const string AmenagementExterieur = "A800-AMENAGEMENT EXTERIEUR";
        /// <summary>Aménagement intérieur.</summary>
        public const string AmenagementInterieur = "A801-AMENAGEMENT INTERIEUR";
        /// <summary>Espaces verts.</summary>
        public const string EspacesVerts = "AH4-ESP VERTS";

        /// <summary>
        /// Les 27 calques du gabarit, dans l'ordre où AutoCAD les liste. Les deux qui
        /// n'ont pas de constante ci-dessus (image, cartouche) sont là en clair pour que la
        /// vérification d'appartenance soit complète.
        ///
        /// **C'est un RELEVÉ, pas une liste de permissions.** Deux calques que l'extension
        /// crée n'y sont donc pas, et ne doivent pas y entrer : <see cref="CotesOuvrages"/>
        /// et <see cref="CanaPublic"/>. Les y ajouter ferait dire au relevé ce que le
        /// gabarit ne contient pas — voir <see cref="AjoutsDeLExtension"/>.
        /// </summary>
        public static readonly ReadOnlyCollection<string> Tous =
            new ReadOnlyCollection<string>(new List<string>
            {
                "0",
                "A001-IMAGE",
                Cadastre,
                Legende,
                "A005-CARTOUCHE",
                MursRdc, MursSsol, CloisonsCaves,
                CanaEuEnt, CanaEuElev, CanaEpEnt, CanaEpElev,
                CanaUnitaireEnt, CanaUnitaireElev, CanaEntSuppose, CanaElevSuppose,
                ElementAssainissement, Regards, Observations,
                AmenagementExterieur, AmenagementInterieur,
                HachMursRdc, HachMursSs, HachMursCloisons, EspacesVerts,
                Texte,
                "Defpoints"
            });

        /// <summary>
        /// Les calques que l'**extension** crée et que le gabarit n'a pas. Ils sont ici et
        /// non dans <see cref="Tous"/>, qui est un relevé : la distinction compte, parce
        /// qu'un contrôle qui confondrait les deux affirmerait que le gabarit porte ce
        /// qu'il ne porte pas.
        ///
        /// `A610-COTES OUVRAGES` y était depuis les premières cotations ; `A590-CANA
        /// PUBLIC` s'y ajoute pour le classement par propriété, que `COTATION EMPrise`
        /// avait trouvé manquant.
        /// </summary>
        public static readonly ReadOnlyCollection<string> AjoutsDeLExtension =
            new ReadOnlyCollection<string>(new List<string>
            {
                CotesOuvrages, CanaPublic
            });

        /// <summary>
        /// Ce calque fait-il partie du gabarit ? Comparaison insensible à la casse, comme
        /// AutoCAD compare les noms de calques.
        /// </summary>
        public static bool Existe(string nom)
        {
            if (string.IsNullOrWhiteSpace(nom)) return false;
            foreach (string c in Tous)
            {
                if (string.Equals(c, nom, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }
    }
}
