using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Runtime;

namespace AutoCADExtensions
{
    /// <summary>
    /// Point d'entrée principal de l'extension AutoCAD
    /// </summary>
    public class ExtensionApplication : IExtensionApplication
    {
        public void Initialize()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            if (doc != null)
            {
                Editor ed = doc.Editor;
                ed.WriteMessage("\n╔════════════════════════════════════════════╗");
                ed.WriteMessage("\n║  Extensions AutoCAD - Outils Construction ║");
                ed.WriteMessage("\n╚════════════════════════════════════════════╝");
                ed.WriteMessage("\n");
                ed.WriteMessage("\n🏗️  Module Bâtiment chargé");
                ed.WriteMessage("\n🚰 Module Canalisations chargé");
                ed.WriteMessage("\n🛣️  Module VRD chargé");
                ed.WriteMessage("\n\U0001F573\uFE0F  Module Assainissement chargé");
                ed.WriteMessage("\n");
                ed.WriteMessage("\n" + DitDouVient());
                ed.WriteMessage("\nTapez 'AIDE' pour voir les commandes disponibles\n");
            }
        }

        /// <summary>
        /// **D'OU vient le code qui tourne.** Un bundle peut etre installe en
        /// plusieurs endroits a la fois -- %APPDATA%, %PROGRAMDATA%, Program Files --
        /// et AutoCAD n'en charge qu'un. Remplacer la mauvaise copie donne alors
        /// exactement le symptome d'une mise a jour qui n'aurait servi a rien : les
        /// commandes repondent, mais c'est l'ancienne version qui repond.
        ///
        /// La seule facon de trancher, c'est de demander a l'assembly chargee ou elle
        /// est. On l'affiche au demarrage et dans AIDE.
        /// </summary>
        internal static string DitDouVient()
        {
            try
            {
                System.Reflection.Assembly a =
                    System.Reflection.Assembly.GetExecutingAssembly();
                string ou = a.Location;
                if (string.IsNullOrEmpty(ou)) ou = "(emplacement inconnu)";
                string quand = "";
                try
                {
                    if (!string.IsNullOrEmpty(a.Location))
                        quand = " du " + System.IO.File.GetLastWriteTime(a.Location)
                                             .ToString("dd/MM/yyyy HH:mm");
                }
                catch (System.Exception) { }
                return "DLL chargee" + quand + " : " + ou;
            }
            catch (System.Exception)
            {
                return "DLL chargee : emplacement indisponible";
            }
        }

        public void Terminate()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            if (doc != null)
            {
                Editor ed = doc.Editor;
                ed.WriteMessage("\nExtensions AutoCAD déchargées.\n");
            }
        }
    }

    /// <summary>
    /// Commandes d'aide
    /// </summary>
    public class HelpCommands
    {
        [CommandMethod("AIDE")]
        public void ShowHelp()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Editor ed = doc.Editor;

            ed.WriteMessage("\n╔════════════════════════════════════════════╗");
            ed.WriteMessage("\n║      COMMANDES DISPONIBLES                 ║");
            ed.WriteMessage("\n╚════════════════════════════════════════════╝");
            ed.WriteMessage("\n" + ExtensionApplication.DitDouVient());
            ed.WriteMessage("\n");
            ed.WriteMessage("\n🏗️  MODULE BÂTIMENT:");
            ed.WriteMessage("\n  MURSOUSOL    - Créer un mur de sous-sol");
            ed.WriteMessage("\n  MURRDC       - Créer un mur de RDC");
            ed.WriteMessage("\n  CLOISON      - Créer une cloison");
            ed.WriteMessage("\n     en cours de trace : [T]ype [L]argeur [D]euxFaces"
                + " [J]ustification [I]nverser [A]rc [G]uides [F]ermer [U]ndo");
            ed.WriteMessage("\n     [T]ype : cycle sous-sol -> RDC -> cloison ; il porte"
                + " TOUT le mur (calque, hauteur, hachure) et rend la largeur que ce"
                + " type avait en memoire");
            ed.WriteMessage("\n     [D]euxFaces : le [F]2Faces de l'app -- designez"
                + " l'arete d'une face puis un point sur l'autre : largeur ="
                + " perpendiculaire, depart = milieu, justification forcee sur l'AXE."
                + " Avant le 1er point seulement ; F est deja pris par Fermer");
            ed.WriteMessage("\n     [A]rc : chaque point trace un arc tangent au segment precedent"
                + " (le 1er demande un point intermediaire)");
            ed.WriteMessage("\n     [G]uides : apercu dynamique, directions et alignements"
                + " des murs existants (actif par defaut)");
            ed.WriteMessage("\n     l'apercu montre le mur AVEC SA LARGEUR et sa"
                + " justification, calcule par les memes regles que le dessin final");
            ed.WriteMessage("\n     jonction : un bout qui tombe dans le corps d'un mur du"
                + " MEME type rejoint son AXE -- c'est ainsi que les logiciels de batiment"
                + " font un T propre, quel que soit le clic");
            ed.WriteMessage("\n     [F]ermer pose DEUX contours, exterieur et interieur :"
                + " un mur ferme entoure un vide, il n'a pas de bout a boucher");
            ed.WriteMessage("\n     toute largeur se MESURE : repondez [P]oints a l'invite"
                + " et cliquez deux points du dessin. Vaut pour la largeur du mur,"
                + " MURCONFIG, la longueur d'OUVERTURE et le choix de la PORTE");
            ed.WriteMessage("\n  PORTE        - Percer un mur et y poser une porte du gabarit");
            ed.WriteMessage("\n  OUVERTURE    - Percer un mur (baie, sans bloc)");
            ed.WriteMessage("\n  MURET        - Muret d'amenagement exterieur (A800)");
            ed.WriteMessage("\n  CLOTURE      - Cloture : axe + poteaux tous les 2,5 m (A800)");
            ed.WriteMessage("\n  BORDURE      - Bordure de voirie, 14 types au catalogue (A800)");
            ed.WriteMessage("\n  ETAGE        - Niveaux du batiment et altitudes NGF"
                + " (Lister/Ajouter/Modifier/Supprimer/Deduire)");
            ed.WriteMessage("\n  MURCONFIG    - Largeur, hauteur, guides, et REMPLISSAGE"
                + " des murs [Solide/Hachures/Aucun]");
            ed.WriteMessage("\n     le remplissage va sur AH1/AH2/AH3 selon le type :"
                + " gele ce calque pour voir ce qui passe sous le mur");
            ed.WriteMessage("\n     la derniere question REPREND le remplissage de TOUS les"
                + " murs du dessin : c'est ainsi qu'on repare un plan dessine avec une"
                + " version anterieure, ou qu'on passe tout un plan de Solide a Hachures");
            ed.WriteMessage("\n");
            ed.WriteMessage("\n🚰 MODULE CANALISATIONS:");
            ed.WriteMessage("\n  CANALISATION - Créer une canalisation");
            ed.WriteMessage("\n     en cours de trace : [D]iametre [M]ateriau [P]ente"
                + " [S]ituation [CH]anfrein [I]nverser [O]ffset [A]rc [G]uides [U]ndo");
            ed.WriteMessage("\n     [CH]anfrein : coupe chaque angle DROIT a 10 x 10 cm ;"
                + " un angle quelconque ou une branche trop courte restent vifs");
            ed.WriteMessage("\n     [I]nverser : fleche, diametre et materiau a rebours"
                + " du trace ; le sens d'ECOULEMENT ne bouge pas");
            ed.WriteMessage("\n     [O]ffset : designez un mur ou une canalisation et le"
                + " cote, le trace reprend sa ligne decalee de 10 cm");
            ed.WriteMessage("\n     [S]ituation : enterre / elevation / suppose, en cours"
                + " de trace. Elle choisit le CALQUE, donc elle ouvre une portion neuve"
                + " -- une entite ne porte qu'un calque");
            ed.WriteMessage("\n     chaque changement ouvre une PORTION : sa polyligne,"
                + " sa fleche, son etiquette");
            ed.WriteMessage("\n     et le bloc chgmtDnMat a la frontiere : un changement"
                + " de diametre est un OUVRAGE, pas une observation sur A700");
            ed.WriteMessage("\n     le type se choisit d'abord : EauxPluviales / EauxUsees /"
                + " EauPotable / Unitaire, puis la situation");
            ed.WriteMessage("\n  CULOTTE      - Relever un BRANCHEMENT sur une canalisation"
                + " (alias BRANCHEMENT)");
            ed.WriteMessage("\n     8 types de raccordement, orientation horaire 1h-12h,"
                + " 19 qualificatifs ; une culotte DOUBLE pose deux branchements");
            ed.WriteMessage("\n  RACCORDER    - Fusionner deux canalisations en une"
                + " (arcs conserves, sens d'ecoulement verifie)");
            ed.WriteMessage("\n  CANALMODIF   - Changer le Ø / materiau d'une canalisation DEJA tracee");
            ed.WriteMessage("\n  CANALCONFIG  - Configurer les canalisations");
            ed.WriteMessage("\n");
            ed.WriteMessage("\n🛣️  MODULE VRD:");
            ed.WriteMessage("\n  VOIRIE       - Tracer une voie : contour, chaussee, axe,"
                + " marquage (A800-AMENAGEMENT EXTERIEUR)");
            ed.WriteMessage("\n     en cours de trace : [L]argeur [A]rc [G]uides [B]ord"
                + " [I]nverser [F]ermer [U]ndo");
            ed.WriteMessage("\n     [B]ord : le trace suit un bord de chaussee au lieu de"
                + " l'axe ; [I]nverser choisit de quel cote est la chaussee");
            ed.WriteMessage("\n  VRDCONFIG    - Hachure de chaussee et marquage au sol");
            ed.WriteMessage("\n");
            ed.WriteMessage("\n\U0001F573\uFE0F  MODULE ASSAINISSEMENT:");
            ed.WriteMessage("\n  COLONNE      - Poser un element de colonne (C00..C04) + etiquette materiau");
            ed.WriteMessage("\n     [O]ffset au point d'insertion -- COLONNE, REGARD, GRILLE, TE et SIPHON :"
                + " le centre se place a l'intersection de DEUX AXES DECALES ; designez deux objets"
                + " (mur, cloison, canalisation), le cote et la distance de chacun");
            ed.WriteMessage("\n  REGARD       - Poser un regard de visite + etiquette :"
                + " cadre [C]arre ou [R]ectangle, chambre interieure [C]irculaire,"
                + " [R]ectangulaire ou [G]abarit");
            ed.WriteMessage("\n     la chambre demandee est TRACEE en CACHE sur"
                + " A600 ; [G]abarit pose le bloc Regard NxN tel quel, avec sa"
                + " chambre ronde en trait plein (le geste d'avant)");
            ed.WriteMessage("\n  GRILLE       - Poser une grille avaloir carree + etiquette");
            ed.WriteMessage("\n  CANIVEAU     - Poser un caniveau-grille oriente + etiquette");
            ed.WriteMessage("\n  TE           - Poser un te de visite / pied de chute + repere");
            ed.WriteMessage("\n  SIPHON       - Poser un siphon de sol / siphon te + repere");
            ed.WriteMessage("\n  FILEAU       - Caler automatiquement les profondeurs du reseau");
            ed.WriteMessage("\n  COUPE        - Profil en long d'une branche (A002-LEGENDE),"
                + " avec les niveaux declares par ETAGE");
            ed.WriteMessage("\n  FOSSE        - Relever une ancienne fosse (CONSTAT du"
                + " reglement, 13 territoires) ou un bassin existant");
            ed.WriteMessage("\n     emprise relevee sur A600, constat en ligne de repere sur"
                + " A700 ; aucun dimensionnement de bassin");
            ed.WriteMessage("\n  COTATION     - Coter"
                + " [Points/Canalisation/Branche/Diametres/Profondeurs/Pentes/"
                + "Regards/Espacement/Direction/Rupture/Couverture/Lit/Grillage/"
                + "Tranchee/ENrobage/REMblai/COMpactage/DEblai/REFection/"
                + "CHantier/REColement/ESSais/ITV/CUrage/ENTretien/LIMite/BPE/TE/"
                + "SIPhon/SOL/AValoir/CANiveau/VISite/TAMpon/PIed/BOIte/DISpositif/"
                + "MATerialisation/RECTiligne/EQUipement/"
                + "MODification/DEFauts/ETUde/CONtrebas/ANTirefoulement/NOMbre/"
                + "CLAndestin/EMPrise/SYMbole/"
                + "PREtraitement/BROyeur/PIScine/STOckage/"
                + "PUBlic/AEP/REJets/EUNd/MISe/MINi/INFiltration/REParation]"
                + " (A610-COTES OUVRAGES, sauf Diametres)");
            ed.WriteMessage("\n     Points : vraie cote AutoCAD, associative ;"
                + " Entree au texte = la mesure, un texte impose = mode schema");
            ed.WriteMessage("\n     Canalisation / Branche : L = 12.50 m  dH = -0.45 m"
                + "  p = 2.0 %, longueur DEVELOPPEE et pente reelle");
            ed.WriteMessage("\n     couronne contre couronne (fascicule 70) ; le sens vient du trace");
            ed.WriteMessage("\n     Diametres : etiquette tout le plan d'un coup"
                + " [Manquantes/Toutes], par le code et le calque de CANALISATION");
            ed.WriteMessage("\n     Profondeurs : cote tout le plan d'un coup, par le calcul"
                + " de COUPE ; rapportees a l'etage de reference quand ETAGE les a cotes");
            ed.WriteMessage("\n     Pentes : cote tout le plan d'un coup, avec le verdict"
                + " du referentiel (cible AROD 2-3 %, planchers DTU 60.11 / CEREMA)");
            ed.WriteMessage("\n     Regards : cote la dimension de chaque ouvrage et ce"
                + " qu'elle dit de l'acces (NF EN 476 : 800 harnais, 1000 visitable)");
            ed.WriteMessage("\n     Espacement : controle la distance entre regards de"
                + " VISITE, le long du reseau (CEREMA : 80 m maxi, 50 m standard)");
            ed.WriteMessage("\n     Direction : signale les coudes sans regard (regle"
                + " CEREMA ; le seuil d'angle est demande, il n'est dans aucune source)");
            ed.WriteMessage("\n     Rupture : signale les changements de PENTE sans regard"
                + " -- y compris sur une grille, ou le reseau est pourtant raccorde");
            ed.WriteMessage("\n     Couverture : terre au-dessus de la generatrice SUP."
                + " = Fe - diametre exterieur (F70-I : 0,8 m sous chaussee, 0,6 sous"
                + " trottoir)");
            ed.WriteMessage("\n     Lit : profondeur de FOUILLE que le lit de pose impose"
                + " sous la generatrice INF. (F70-I : 0,1 m sol normal, 0,15 m sol dur)");
            ed.WriteMessage("\n     Grillage : RELEVE la profondeur de pose (couv. - 0,3 m)"
                + " et la longueur ; ne dessine rien, Couverture le fait deja");
            ed.WriteMessage("\n     Tranchee : largeur par le Tableau 11 (F70-I p.127) et"
                + " BLINDAGE obligatoire (decret du 8/1/1965 art. 66)");
            ed.WriteMessage("\n     ENrobage : hauteur (lit + Dext + remblai initial) et"
                + " VOLUME de materiau, section moins celle du tuyau ; ne dessine rien");
            ed.WriteMessage("\n     REMblai : le remblai proprement dit AU-DESSUS de"
                + " l'enrobage (couv. - 0,15 m), son volume et le DEBLAI total ;"
                + " ne dessine rien");
            ed.WriteMessage("\n     COMpactage : nombre de COUCHES de 0,20 m (bordereau"
                + " AROD) par zone, retraits de blindage, et ou la methode doit changer");
            ed.WriteMessage("\n     DEblai : volume en place, FOISONNE (x1,4), bennes de"
                + " 6 m3, quantite de devis (x1,1) et cout indicatif a 110 EUR/m3");
            ed.WriteMessage("\n     REFection : surface de tranchee a refaire, les 2 ou 3"
                + " fois qu'elle passe au devis, volume de beton et prix de finition");
            ed.WriteMessage("\n     CHantier : habilitations exigees (AIPR/CATEC/SS4),"
                + " jours et stationnement ; la SIGNALISATION n'est dans aucune source");
            ed.WriteMessage("\n     REColement : inventaire des donnees manquantes au plan"
                + " et la COMMANDE qui comble chacune ; le dossier n'est pas specifie");
            ed.WriteMessage("\n     ESSais : perimetre des essais et prix de DEVIS du"
                + " penetrometre et du carottage ; le protocole NF EN 1610 n'est pas aux"
                + " sources");
            ed.WriteMessage("\n     ITV : les observations du plan sont-elles au VOCABULAIRE"
                + " controle ? Une ligne hors lexique est absente du rapport");
            ed.WriteMessage("\n     CUrage : AUTO-curage par Manning-Strickler (Ks 70, sans"
                + " debit), et les troncons a hydrocurer d'apres les depots releves");
            ed.WriteMessage("\n     ENTretien : classe les troncons par besoin d'entretien ;"
                + " la FREQUENCE n'est dans aucune source -- l'ordre, oui");
            ed.WriteMessage("\n     LIMite : le regard de limite de propriete -- presence,"
                + " compte, et ce qui est en AVAL ; la limite n'est pas dessinee");
            ed.WriteMessage("\n     BPE : le regard de BRANCHEMENT -- meme ouvrage, quatre"
                + " noms ; compte attendu selon le reseau PUBLIC, et separativite EU/EP"
                + " lue au regard");
            ed.WriteMessage("\n     TE : la piece au pied de chaque descente -- un TE en"
                + " EU/EV, un SIPHON DE PARCOURS en EP ; la forme, elle, est hors"
                + " sources");
            ed.WriteMessage("\n     SIPhon : la moitie EP du precedent -- presence au pied,"
                + " non-reduction du diametre, Tableau 3 du DTU ; la garde d'eau, elle,"
                + " est introuvable");
            ed.WriteMessage("\n     SOL : le siphon de sol et la grille -- nature du"
                + " raccordement et raccordement MULTIPLE ; la maison, elle, n'en prescrit"
                + " rien");
            ed.WriteMessage("\n     AValoir : la grille avaloir -- fonction EP, descente"
                + " raccordee dessus, cote public deduit du RLP ; et AUCUN prix au"
                + " classeur");
            ed.WriteMessage("\n     CANiveau : la grille caniveau -- le seul METRE au metre"
                + " (85 EUR/ml), et le refoulement que la maison a elle-meme decrit");
            ed.WriteMessage("\n     VISite : le regard de visite -- la CUNETTE, troisieme"
                + " regle du S6.2 que rien ne lisait, et le ROLE de chaque regard");
            ed.WriteMessage("\n     TAMpon : le tampon -- origine de toute profondeur, et sa"
                + " cote n'est dans AUCUN des douze attributs connus");
            ed.WriteMessage("\n     PIed : le te de visite en pied de chute -- ONZE"
                + " territoires sur l'EP (corrige TE), et le DN mini 100 mm de la colonne");
            ed.WriteMessage("\n     BOIte : la boite de branchement -- le MOT de T7 et T12"
                + " pour l'ouvrage de LIMite et BPE ; a elargi le recogniseur a SEPT noms");
            ed.WriteMessage("\n     DISpositif : le dispositif de raccordement -- la seule"
                + " question que les TREIZE territoires posent, et rien ne dit ce que c'est");
            ed.WriteMessage("\n     MATerialisation : la limite public/prive -- TROIS sens du"
                + " mot, et le calque A002-CADASTRE que LIMite croyait absent");
            ed.WriteMessage("\n     RECTiligne : le trace du branchement -- MESURE, et deux"
                + " autorites qui chiffrent deux objets differents (T1 art. 4.2 / DTU 60.11)");
            ed.WriteMessage("\n     EQUipement : l'equipement privatif -- une question de"
                + " POSITION, qui termine ce que LIMite refusait de qualifier");
            ed.WriteMessage("\n     MODification : la partie publique sans autorisation --"
                + " HUIT types de raccordement, et le plus suspect est le defaut de l'app");
            ed.WriteMessage("\n     DEFauts : les defauts sur le branchement -- la FRONTIERE"
                + " decide si un desordre est chiffrable, et les cles Qxxx ne sont pas portables");
            ed.WriteMessage("\n     ETUde : l'etude jusqu'au branchement -- une question que le"
                + " modele T1 n'a PAS, posee par trois territoires en trois orthographes");
            ed.WriteMessage("\n     CONtrebas : l'EU en contrebas de l'egout -- les TREIZE la"
                + " posent, sous SIX intitules d'article, et deux ne mesurent pas la meme chose");
            ed.WriteMessage("\n     ANTirefoulement : la protection contre le reflux -- CINQ"
                + " questions, un seul territoire les pose toutes, et T1 pas celle de son titre");
            ed.WriteMessage("\n     NOMbre : le nombre de branchements -- HUIT unites de"
                + " compte, deux seulement au plan, et la tension de BPE qui se dissout");
            ed.WriteMessage("\n     CLAndestin : le branchement clandestin -- DEUX territoires,"
                + " et un plan ne peut designer que des CANDIDATS, jamais le verdict");
            ed.WriteMessage("\n     EMPrise : les reseaux publics sous emprise privee -- UN seul"
                + " territoire, et la charte ne classe JAMAIS par propriete");
            ed.WriteMessage("\n     SYMbole : pose les ONZE symboles que la charte n'avait pas"
                + " (separateurs, broyeurs, bassin, deux cuves, clapet, relevage,"
                + " fourreau) -- le seul mode");
            ed.WriteMessage("\n       de la serie qui DESSINE ; les blocs sont crees a la"
                + " premiere pose, et la decision de charte est dite a chaque fois");
            ed.WriteMessage("\n     PREtraitement : graisses, hydrocarbures et entretien --"
                + " TROIS constats en un, parce que CPS les range sous un seul article");
            ed.WriteMessage("\n     BROyeur : le dispositif de broyage -- DEUX objets sous un"
                + " constat, et l'interdiction depend de l'age du batiment, hors du plan");
            ed.WriteMessage("\n     PIScine : la vidange de bassin -- CINQ conditions qui ne"
                + " s'impliquent pas, et une vidange est un EVENEMENT, pas un etat");
            ed.WriteMessage("\n     STOckage : les produits liquides -- trois voies pour dire"
                + " l'absence de retention, depuis que le dixieme symbole existe");
            ed.WriteMessage("\n     PUBlic : declare des traces PUBLICS sur A590-CANA PUBLIC --"
                + " le calque que la charte n'avait pas, elle ne classait pas par propriete");
            ed.WriteMessage("\n     AEP : l'independance des reseaux interieurs -- MESURABLE par"
                + " la nature EauPotable, que Separativite avait mise de cote");
            ed.WriteMessage("\n     REJets : les deversements interdits -- 20 libelles, et le"
                + " seuil de 30 degres est le chiffre le PLUS STABLE du corpus");
            ed.WriteMessage("\n     EUNd : l'effluent non domestique -- TROIS constats, aucun au"
                + " plan : un document, une analyse, une activite");
            ed.WriteMessage("\n     MISe : la mise en conformite -- le seul constat de l'index qui"
                + " soit une CONCLUSION, et il se deduit au lieu de se mesurer");
            ed.WriteMessage("\n     MINi : le diametre mini AU SEUIL DU TERRITOIRE --"
                + " NEUF le posent, CINQ valeurs distinctes de 125 a 300 mm, et BPE"
                + " jugeait tout le monde aux 160/200 de T1");
            ed.WriteMessage("\n     INFiltration : l'etude de sol -- CPS SEUL la pose,"
                + " l'etude est un document, mais le PUITS et la NOUE qui la rendent"
                + " exigible se dessinent depuis la charte a 14 symboles");
            ed.WriteMessage("\n     REParation : l'obligation d'entretien -- DOUZE"
                + " territoires, un point d'EXCLAMATION et non d'interrogation ; ce"
                + " mode choisit l'ARTICLE, ce que ENTretien ne pouvait pas faire");
            ed.WriteMessage("\n");
            ed.WriteMessage("\n\U0001F4D0 OUTILS:");
            ed.WriteMessage("\n  OFFSETAROD   - Dessiner un mur / une canalisation parallele (defaut 10 cm)");
            ed.WriteMessage("\n  DEFAUT       - Annoter un defaut : au clic ou au metrage, plusieurs d'un coup");
            ed.WriteMessage("\n");
        }
    }
}
