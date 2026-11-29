using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using AutoCADExtensions.Modules;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// Les trois sens du mot « matérialisation », qu'il ne faut pas confondre.
    /// </summary>
    public enum SensMaterialisation
    {
        /// <summary>
        /// **Sur le terrain** : quelque chose marque physiquement la frontière. C'est ce
        /// que Q019 demande, et le plan ne le voit pas.
        /// </summary>
        SurLeTerrain,
        /// <summary>
        /// **Au plan** : le dessin documente la frontière, par un fond cadastral. Lisible,
        /// et c'est le seul des trois que ce mode mesure.
        /// </summary>
        AuPlan,
        /// <summary>
        /// **Désignée** : une entité du dessin dit « ceci EST la limite ». N'existe pas.
        /// </summary>
        Designee
    }

    /// <summary>Ce que le dessin documente de la frontière.</summary>
    public enum VerdictFondCadastral
    {
        /// <summary>Le calque n'est pas dans le dessin : rien n'est documenté.</summary>
        CalqueAbsent,
        /// <summary>Le calque existe mais ne porte aucune entité.</summary>
        CalqueVide,
        /// <summary>
        /// Le calque porte si peu d'entités qu'il ne peut pas s'agir d'un parcellaire —
        /// le cas du gabarit lui-même.
        /// </summary>
        TropPeuPourUnParcellaire,
        /// <summary>Le calque porte un fond substantiel.</summary>
        FondPresent
    }

    /// <summary>
    /// Ce que Q019 peut recevoir, une fois ce que le plan sait pris en compte.
    /// </summary>
    public enum VerdictQ019
    {
        /// <summary>Le territoire ne pose pas la question.</summary>
        NonDemandee,
        /// <summary>
        /// Un ouvrage est sur le plan : il matérialise la frontière, donc « absence de
        /// matérialisation » est contredite par le dessin.
        /// </summary>
        ContreditParLeDessin,
        /// <summary>
        /// Aucun ouvrage sur le plan : la question reste entière, et c'est une observation
        /// de terrain, pas une lecture de dessin.
        /// </summary>
        ResteAuTerrain
    }

    /// <summary>Ce que le dessin donne sur la matérialisation.</summary>
    public sealed class BilanMaterialisation
    {
        /// <summary>Ouvrages ponctuels du plan.</summary>
        public int Ouvrages;
        /// <summary>Boîtes de branchement reconnues.</summary>
        public int Boites;
        /// <summary>Le calque de fond cadastral est-il dans la table du dessin ?</summary>
        public bool CalqueCadastrePresent;
        /// <summary>Entités portées par ce calque.</summary>
        public int EntitesSurLeCadastre;
        /// <summary>Code du territoire.</summary>
        public string Territoire;
    }

    /// <summary>
    /// **COTATION MATerialisation** — le contrôle de la matérialisation de la limite
    /// public/privé.
    ///
    /// ## Trois sens d'un mot, et le plan n'en atteint qu'un
    ///
    /// « Matérialisation de la limite » se dit de trois choses différentes, et les
    /// confondre est l'erreur naturelle :
    ///
    /// | Sens | Ce que c'est | Le plan peut-il ? |
    /// |---|---|---|
    /// | **sur le terrain** | quelque chose marque physiquement la frontière | **non** — observation de terrain |
    /// | **au plan** | le dessin documente la frontière (fond cadastral) | **oui**, et c'est neuf |
    /// | **désignée** | une entité dit « ceci EST la limite » | **jamais** — rien ne la désigne |
    ///
    /// Q019 — « Absence de matérialisation de la limite public/privé ? », défaut **Non**,
    /// parent **Q004=Oui**, exclusivité **Q008 seule**, Art. 4.2.2 — parle du **premier**
    /// sens. Elle n'est posée que par **T1**, un territoire sur treize, comme
    /// `COTATION DISpositif` l'a établi. Le second sens est celui que ce mode mesure.
    ///
    /// ## Ce que ce mode corrige de COTATION LIMite
    ///
    /// `LIMite` affirmait : « **le gabarit n'a ni calque ni bloc pour elle** ». La seconde
    /// moitié est vraie et la première est fausse, et c'est celle qui compte.
    ///
    /// Le gabarit **a** un calque pour ça : **`A002-CADASTRE`**, dont
    /// `logique_metier_plan_arod.md` déclare l'usage « **Fond cadastral** », ACI 251, type
    /// de ligne `Continuous`, et que `format_plan_arod.md` reprend dans sa liste. La
    /// mention de légende, ✅ VÉRIFIÉ, dit l'usage réel : « D'après relevé sur place, fond
    /// de plan fourni et **extrait cadastral**… ». Il était même déjà dans
    /// `CalquesArod.Tous` — mais **sans constante**, donc aucune commande ne pouvait le
    /// lire. C'est corrigé.
    ///
    /// Ce que `LIMite` avait raison de dire tient par ailleurs : le mot « limite »
    /// n'apparaît **qu'une fois** dans `logique_metier_plan_arod.md`, dans le libellé de
    /// défaut, et **aucun** calque ni bloc ne porte son nom. Et sa **conclusion** —
    /// « au plus près » n'est pas mesurable — reste entière, pour une raison plus précise
    /// que celle qu'il donnait : non pas que la limite soit absente du plan, mais que
    /// **rien ne la désigne**. Un extrait cadastral est une géométrie indifférenciée ;
    /// aucune de ses lignes ne se déclare être la limite de LA parcelle concernée.
    ///
    /// ## Le gabarit livre ce calque quasi vide — relevé de première main
    ///
    /// Dans `_trame-arod-extrait.dxf`, `A002-CADASTRE` porte **deux** entités, et deux
    /// seulement : une LWPOLYLINE ouverte de deux sommets, longue de **17,247 m**, de
    /// largeur globale 0,015 et d'échelle de type de ligne 0,35 ; et une HATCH de motif
    /// **`ANSI31`** à une boucle de quatre arêtes. Deux entités ne sont pas un
    /// parcellaire. La couche existe, nommée pour cet usage, et sans données — c'est
    /// pourquoi <see cref="VerdictFondCadastral.TropPeuPourUnParcellaire"/> existe comme
    /// verdict à part.
    ///
    /// ## Et l'app sait déjà faire ce qui manque
    ///
    /// Le chemin de données existe, du côté de l'app : `arod-shapefile-import.js` importe
    /// des shapefiles en **EPSG:2154** et **préserve les polygones tels quels**, avec ce
    /// commentaire — « permet à l'utilisateur de réimporter des **parcelles cadastre** sous
    /// forme de **planches** au lieu d'ouvrages » ; `arod-pdf-paths.js` extrait les
    /// vecteurs d'un extrait `cadastre.gouv.fr` ; `arod-geojson-export.js` exporte le
    /// réseau en Lambert 93 en composant la **calibration L93 d'une planche cadastre**.
    /// Une limite géoréférencée est donc atteignable — mais elle arrive comme **planche**,
    /// explicitement « au lieu d'ouvrages », et aucune entité n'y est désignée.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class MaterialisationRules
    {
        /// <summary>
        /// Entités portées par `A002-CADASTRE` dans le gabarit de référence. Relevé sur
        /// `_trame-arod-extrait.dxf`, pas estimé.
        /// </summary>
        public const int EntitesDuGabarit = 2;

        /// <summary>
        /// Longueur, en mètres, de l'unique polyligne du calque dans le gabarit.
        /// </summary>
        public const double LongueurDeLaPolyligneM = 17.247;

        /// <summary>Motif de l'unique hachure du calque dans le gabarit.</summary>
        public const string MotifDeLaHachure = "ANSI31";

        /// <summary>
        /// En dessous de ce nombre d'entités, le calque ne peut pas porter un parcellaire.
        /// Le seuil n'est pas une norme : c'est le constat du gabarit, qui en porte deux,
        /// arrondi au-dessus pour laisser passer une variante.
        /// </summary>
        public const int SeuilParcellaire = 10;

        /// <summary>
        /// Le seul territoire qui pose Q019. Lu chez
        /// <see cref="DispositifRaccordementRules"/>, jamais recopié.
        /// </summary>
        public const string TerritoireDeQ019 = "T1";

        /// <summary>
        /// Les trois fonds que la mention de légende du gabarit admet, dans son ordre.
        /// </summary>
        public static readonly ReadOnlyCollection<string> LesTroisFonds =
            new ReadOnlyCollection<string>(new List<string>
            {
                "releve sur place",
                "fond de plan fourni",
                "extrait cadastral"
            });

        /// <summary>
        /// Les modules de l'app qui savent deja traiter le cadastre, avec ce qu'ils font.
        /// </summary>
        public static readonly ReadOnlyCollection<string> ChaineCadastraleDeLApp =
            new ReadOnlyCollection<string>(new List<string>
            {
                "arod-shapefile-import.js : importe en EPSG:2154 et PRESERVE les"
                    + " polygones, pour « reimporter des parcelles cadastre sous forme de"
                    + " planches au lieu d'ouvrages »",
                "arod-pdf-paths.js : extrait les vecteurs d'un extrait cadastre.gouv.fr",
                "arod-cadastre-streets.js : deduit la direction urbaine dominante du"
                    + " parcellaire",
                "arod-geojson-export.js : exporte le reseau en Lambert 93 en composant la"
                    + " calibration L93 d'une planche cadastre"
            });

        private const string Separateur = "·";

        /// <summary>Le nom du calque de fond cadastral. Lu chez la charte.</summary>
        public static string CalqueDuFond() { return CalquesArod.Cadastre; }

        /// <summary>Sa couleur ACI, d'après la charte.</summary>
        public static short AciDuFond() { return CalquesArod.CadastreAci; }

        /// <summary>
        /// Ce calque appartient-il bien au gabarit ? Témoin de la correction : il y était
        /// déjà, sans constante.
        /// </summary>
        public static bool LeCalqueEstDansLaCharte()
        {
            return CalquesArod.Existe(CalquesArod.Cadastre);
        }

        /// <summary>Le sens, en clair.</summary>
        public static string NomSens(SensMaterialisation s)
        {
            switch (s)
            {
                case SensMaterialisation.SurLeTerrain:
                    return "sur le terrain -- quelque chose marque physiquement la"
                         + " frontiere";
                case SensMaterialisation.AuPlan:
                    return "au plan -- le dessin documente la frontiere";
                case SensMaterialisation.Designee:
                    return "designee -- une entite dit « ceci EST la limite »";
                default: return "sens non determine";
            }
        }

        /// <summary>Ce mode peut-il répondre dans ce sens ?</summary>
        public static bool LePlanPeutRepondre(SensMaterialisation s)
        {
            return s == SensMaterialisation.AuPlan;
        }

        /// <summary>
        /// Ce que le dessin documente de la frontière. Le calque absent et le calque vide
        /// sont distingués : le premier dit que le dessin n'a pas été monté sur le
        /// gabarit, le second que le fond n'a pas été posé.
        /// </summary>
        public static VerdictFondCadastral JugerFond(bool calquePresent, int entites)
        {
            if (!calquePresent) return VerdictFondCadastral.CalqueAbsent;
            if (entites <= 0) return VerdictFondCadastral.CalqueVide;
            return entites < SeuilParcellaire
                ? VerdictFondCadastral.TropPeuPourUnParcellaire
                : VerdictFondCadastral.FondPresent;
        }

        /// <summary>Le nom du verdict de fond.</summary>
        public static string NomVerdictFond(VerdictFondCadastral v)
        {
            switch (v)
            {
                case VerdictFondCadastral.CalqueAbsent:
                    return "le calque de fond cadastral n'est pas dans ce dessin";
                case VerdictFondCadastral.CalqueVide:
                    return "le calque existe, et ne porte rien";
                case VerdictFondCadastral.TropPeuPourUnParcellaire:
                    return "TROP PEU D'ENTITES pour un parcellaire -- comme le gabarit";
                default: return "un fond cadastral est pose";
            }
        }

        /// <summary>Ce que ce verdict veut dire, et ce qu'il ne veut pas dire.</summary>
        public static string Explication(VerdictFondCadastral v)
        {
            switch (v)
            {
                case VerdictFondCadastral.CalqueAbsent:
                    return "Le calque « " + CalquesArod.Cadastre + " » n'est pas dans la"
                         + " table du dessin. Ce dessin n'a donc pas ete monte sur le"
                         + " gabarit AROD, ou son fond a ete purge. Rien n'y documente la"
                         + " frontiere privee/publique -- ce qui ne dit RIEN de ce qui la"
                         + " materialise sur le terrain.";
                case VerdictFondCadastral.CalqueVide:
                    return "Le calque est la, et vide : le fond cadastral n'a pas ete pose"
                         + " sur ce dossier. La mention de legende du gabarit admet trois"
                         + " fonds -- "
                         + string.Join(", ", Tableau(LesTroisFonds))
                         + " -- et celui-ci n'en a aucun de cadastral.";
                case VerdictFondCadastral.TropPeuPourUnParcellaire:
                    return "Le calque porte moins de "
                         + SeuilParcellaire.ToString(CultureInfo.InvariantCulture)
                         + " entites : ce n'est pas un parcellaire. C'est l'etat du"
                         + " GABARIT lui-meme, qui n'en porte que "
                         + EntitesDuGabarit.ToString(CultureInfo.InvariantCulture)
                         + " -- une polyligne de "
                         + LongueurDeLaPolyligneM.ToString("0.000",
                               CultureInfo.InvariantCulture)
                         + " m et une hachure " + MotifDeLaHachure + ". Le dessin a donc"
                         + " herite du calque sans recevoir de fond.";
                default:
                    return "Un fond cadastral est pose, donc la frontiere est tres"
                         + " probablement DESSINEE quelque part la-dedans. Attention a ce"
                         + " que ca ne prouve PAS : un extrait cadastral est une geometrie"
                         + " INDIFFERENCIEE -- parcelles, batis, voirie melanges --, et"
                         + " aucune de ses lignes ne se declare etre la limite de LA"
                         + " parcelle concernee. La distance du regard a la limite reste"
                         + " donc incalculable, et c'est la vraie raison du refus de"
                         + " COTATION LIMite.";
            }
        }

        /// <summary>
        /// Ce que le dessin fait à Q019. Un ouvrage sur le plan CONTREDIT « absence de
        /// matérialisation » : un regard matérialise la frontière, c'est ce qu'il est.
        /// Sinon la question reste une observation de terrain, et le dessin se taît.
        /// </summary>
        public static VerdictQ019 JugerQ019(string territoire, int boites)
        {
            if (!EstLeTerritoireDeQ019(territoire)) return VerdictQ019.NonDemandee;
            return boites > 0 ? VerdictQ019.ContreditParLeDessin
                              : VerdictQ019.ResteAuTerrain;
        }

        /// <summary>
        /// Ce territoire est-il celui qui pose Q019 ? Confronté à
        /// <see cref="DispositifRaccordementRules"/>, pour que les deux ne divergent pas.
        /// </summary>
        public static bool EstLeTerritoireDeQ019(string territoire)
        {
            return DispositifRaccordementRules.DemandeLaMaterialisation(territoire);
        }

        /// <summary>Le nom du verdict Q019.</summary>
        public static string NomVerdictQ019(VerdictQ019 v)
        {
            switch (v)
            {
                case VerdictQ019.ContreditParLeDessin:
                    return "« absence de materialisation » est CONTREDITE par le dessin";
                case VerdictQ019.ResteAuTerrain:
                    return "la question reste entiere, et elle est de TERRAIN";
                default:
                    return "ce territoire ne pose pas la question";
            }
        }

        /// <summary>Pourquoi, et jusqu'où ça va.</summary>
        public static string ExplicationQ019(VerdictQ019 v)
        {
            switch (v)
            {
                case VerdictQ019.ContreditParLeDessin:
                    return "Une boite de branchement est reconnue sur le plan. Un regard"
                         + " MATERIALISE la frontiere -- c'est ce qu'il EST --, donc"
                         + " repondre « Oui » a Q019 contredirait le dessin. Le formulaire"
                         + " ne l'interdit pas, Q019 ne portant que Q008 en exclusivite :"
                         + " c'est la contradiction que COTATION DISpositif signale sans la"
                         + " refuser.";
                case VerdictQ019.ResteAuTerrain:
                    return "Aucune boite reconnue sur le plan. Et ca ne repond PAS a Q019 :"
                         + " un piquet, une borne, un marquage au sol, un muret peuvent"
                         + " materialiser la frontiere sans etre des ouvrages"
                         + " d'assainissement, donc sans figurer sur un plan"
                         + " d'assainissement. La question reste une OBSERVATION DE"
                         + " TERRAIN, et ce mode ne la tranche pas.";
                default:
                    return "Q019 n'est posee que par " + TerritoireDeQ019 + ", un"
                         + " territoire sur "
                         + DispositifRaccordementRules.CombienDemandentLAbsence()
                               .ToString(CultureInfo.InvariantCulture)
                         + " -- le depouillement est dans COTATION DISpositif. Ailleurs,"
                         + " l'echelle de la limite n'a que deux barreaux, et il n'y a pas"
                         + " de question de materialisation a trancher.";
            }
        }

        /// <summary>
        /// La correction de COTATION LIMite, avec les deux moitiés distinguées.
        /// </summary>
        public static string LeCalqueExistePourtant()
        {
            return "CORRECTION DE COTATION LIMite. Il affirmait « LE GABARIT N'A NI CALQUE"
                 + " NI BLOC POUR ELLE » : la seconde moitie est vraie, la premiere est"
                 + " FAUSSE, et c'est celle qui compte. Le gabarit a un calque pour ca --"
                 + " « " + CalquesArod.Cadastre + " », usage « Fond cadastral », ACI "
                 + CalquesArod.CadastreAci.ToString(CultureInfo.InvariantCulture)
                 + ", type de ligne Continuous --, declare par"
                 + " logique_metier_plan_arod.md et repris par format_plan_arod.md, et la"
                 + " mention de legende VERIFIE l'usage reel : « d'apres releve sur place,"
                 + " fond de plan fourni et EXTRAIT CADASTRAL ». Il etait meme deja dans"
                 + " CalquesArod.Tous, mais SANS CONSTANTE, donc aucune commande ne pouvait"
                 + " le lire : ce mode lui en donne une. Ce que LIMite avait raison de dire"
                 + " tient : aucun calque ni bloc ne porte le NOM de la limite, et le mot"
                 + " « limite » n'apparait qu'UNE fois dans logique_metier_plan_arod.md,"
                 + " dans le libelle de defaut.";
        }

        /// <summary>
        /// La conclusion de LIMite tient, mais pour une raison plus precise.
        /// </summary>
        public const string LaConclusionTientLaRaisonChange =
            "LA CONCLUSION DE COTATION LIMite TIENT, SA RAISON CHANGE. « Au plus pres de"
            + " la limite » reste INCALCULABLE, mais pas parce que la limite serait absente"
            + " du plan : tres souvent elle y est, dans le fond cadastral. C'est parce que"
            + " RIEN NE LA DESIGNE. Un extrait cadastral est une geometrie"
            + " INDIFFERENCIEE -- parcelles, batis, voirie, tout sur la meme couche de"
            + " fond --, et aucune de ses lignes ne se declare etre la limite de LA"
            + " parcelle concernee. La difference n'est pas academique : elle change la"
            + " recommandation. LIMite demandait « donnez-lui un nom de calque » ; le"
            + " calque existe. Ce qu'il faut est une ENTITE DESIGNEE.";

        /// <summary>
        /// Le chemin de donnees existe deja, du cote de l'app.
        /// </summary>
        public static string LAppSaitDejaFaireCeQuiManque()
        {
            return "ET L'APP SAIT DEJA FAIRE CE QUI MANQUE. "
                 + ChaineCadastraleDeLApp.Count.ToString(CultureInfo.InvariantCulture)
                 + " modules traitent le cadastre : "
                 + string.Join(" ; ", Tableau(ChaineCadastraleDeLApp))
                 + ". Une limite GEOREFERENCEE est donc atteignable aujourd'hui. Mais elle"
                 + " arrive comme PLANCHE -- le commentaire du code le dit en propres"
                 + " termes, « au lieu d'ouvrages » --, c'est-a-dire comme fond, et aucune"
                 + " entite n'y est designee. Le maillon qui manque n'est ni la donnee ni"
                 + " le calque : c'est la DESIGNATION, et elle vaudrait les trois"
                 + " controles que LIMite a listes comme hors de portee.";
        }

        /// <summary>Les trois sens, et celui que le plan atteint.</summary>
        public static string TroisSensUnSeulAtteint()
        {
            int atteints = 0;
            foreach (SensMaterialisation s in new[] { SensMaterialisation.SurLeTerrain,
                                                      SensMaterialisation.AuPlan,
                                                      SensMaterialisation.Designee })
            {
                if (LePlanPeutRepondre(s)) atteints++;
            }
            return "TROIS SENS D'UN MOT, ET LE PLAN N'EN ATTEINT QU'"
                 + atteints.ToString(CultureInfo.InvariantCulture)
                 + ". « Materialisation de la limite » se dit de trois choses, et les"
                 + " confondre est l'erreur naturelle. SUR LE TERRAIN : quelque chose"
                 + " marque physiquement la frontiere -- c'est ce que Q019 demande, et un"
                 + " plan d'assainissement ne le voit pas, un piquet ou une borne n'y"
                 + " figurant pas. AU PLAN : le dessin documente la frontiere par un fond"
                 + " cadastral -- lisible, et c'est le seul des trois que ce mode mesure."
                 + " DESIGNEE : une entite dit « ceci EST la limite » -- n'existe pas."
                 + " Repondre a Q019 depuis le fond cadastral serait confondre le premier"
                 + " sens avec le second.";
        }

        /// <summary>Ce qui est controle ailleurs.</summary>
        public const string HorsControle =
            "HORS CONTROLE ICI. La presence et le compte du regard sont dans COTATION"
            + " LIMite et COTATION BPE ; le mot du territoire et la grille des quatre"
            + " questions dans COTATION BOIte ; le depouillement des treize territoires et"
            + " l'echelle a trois barreaux dans COTATION DISpositif, qui juge deja la"
            + " contradiction entre un ouvrage present et une materialisation declaree"
            + " absente. Ce mode ajoute deux choses et pas une de plus : il LIT le fond"
            + " cadastral du dessin, et il separe les trois sens du mot.";

        /// <summary>Pourquoi ce mode ne dessine rien.</summary>
        public const string PourquoiAucunDessin =
            "AUCUN DESSIN, ET SURTOUT PAS CELUI-LA. Une limite de propriete est une donnee"
            + " FONCIERE : elle se releve ou se lit au cadastre, elle ne se deduit pas d'un"
            + " reseau. La deduire d'une cloture, d'un mur ou de l'alignement des regards"
            + " serait prendre un ouvrage pour un titre de propriete -- c'est le refus que"
            + " COTATION LIMite posait deja, et il est maintenu mot pour mot. Ce mode LIT"
            + " le fond cadastral ; il n'en trace aucun.";

        /// <summary>Le bilan.</summary>
        public static string Bilan(BilanMaterialisation bilan)
        {
            if (bilan == null) return "Aucun bilan.";
            VerdictFondCadastral v = JugerFond(bilan.CalqueCadastrePresent,
                                               bilan.EntitesSurLeCadastre);
            string s = bilan.Boites.ToString(CultureInfo.InvariantCulture)
                     + " boite(s) sur "
                     + bilan.Ouvrages.ToString(CultureInfo.InvariantCulture)
                     + " ouvrage(s) " + Separateur + " fond cadastral : "
                     + NomVerdictFond(v);
            if (bilan.CalqueCadastrePresent)
            {
                s += " (" + bilan.EntitesSurLeCadastre.ToString(
                         CultureInfo.InvariantCulture) + " entite(s))";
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
