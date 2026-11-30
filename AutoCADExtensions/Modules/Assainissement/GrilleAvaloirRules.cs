using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using AutoCADExtensions.Modules.Canalisations;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Une grille avaloir relevée sur le plan.</summary>
    public sealed class Avaloir
    {
        /// <summary>Nom du bloc, tel que lu.</summary>
        public string NomBloc;
        /// <summary>Repère, quand il a été lu.</summary>
        public string Repere;
        /// <summary>Position en plan.</summary>
        public double X;
        /// <summary>Position en plan.</summary>
        public double Y;
        /// <summary>Côté en cm, lu dans le nom de bloc ou l'étiquette. NaN sinon.</summary>
        public double CoteCm = double.NaN;
        /// <summary>Natures des canalisations qui y arrivent.</summary>
        public List<PipeType> Natures = new List<PipeType>();
        /// <summary>Descentes trouvées au pied, par nom de bloc.</summary>
        public List<string> Descentes = new List<string>();
        /// <summary>Trouvé en aval d'un regard de limite de propriété.</summary>
        public bool EnAvalDuRlp;
    }

    /// <summary>Ce qu'un passage de contrôle de la grille avaloir a trouvé.</summary>
    public sealed class BilanAvaloir
    {
        /// <summary>Les grilles relevées.</summary>
        public List<Avaloir> Avaloirs = new List<Avaloir>();
        /// <summary>Rayon de rattachement retenu (m), ou NaN.</summary>
        public double RayonM = double.NaN;
        /// <summary>Un regard de limite de propriété a-t-il été trouvé ?</summary>
        public bool RlpTrouve;
    }

    /// <summary>
    /// La GRILLE AVALOIR.
    ///
    /// ### Pas de prescription de la maison, et pas de prix non plus
    ///
    /// Comme le siphon de sol, la grille avaloir n'est dans **aucune** des trois
    /// prescriptions de `regles_conception.md` §6.1, et `regles_conception.md` ne dit rien
    /// du ruissellement ni de la collecte au sol — son §8 ne traite que les gouttières,
    /// chéneaux et descentes, c'est-à-dire la **toiture**.
    ///
    /// Mais elle va plus loin dans le silence : **elle n'a aucun prix**. Le gabarit en
    /// dessine **quatre tailles** — `Grille 30x30`, `40x40`, `50x50`, `60x60` — et
    /// `prix_base.md` n'en tarife **aucune**. La seule grille tarifée du classeur est
    /// « Caniveau grille fonte ml » à **85 EUR**, qui est le **caniveau** (repère `C` au
    /// vocabulaire, et non `G`), vendu au **mètre linéaire**. Voir
    /// <see cref="AucunPrixAucunPoste"/>.
    ///
    /// ### Ce que la bibliothèque dit de sa fonction, et ce qui en découle
    ///
    /// `bibliotheque_produits.json` donne : `{"type": "grille / avaloir", "blocs_plan":
    /// ["Grille 30x30 ... 60x60"], "note": "**collecte EP**"}`. Sa fonction est donc
    /// écrite — et c'est ce qui rend le contrôle de son raccordement possible : une grille
    /// qui déverse dans de l'**EU** rompt la séparativité, que `regles_conception.md` §7
    /// interdit (« les eaux usées et les eaux pluviales sont collectées dans des ouvrages
    /// distincts »), et que le constat `separation_eu_ep` porte.
    ///
    /// **C'est l'inverse du siphon de sol**, dont `COTATION SOL` a montré que deux
    /// règlements veulent le voir sur de l'**EU** quand il est intérieur. Même lecture de
    /// plan, attente opposée : c'est pourquoi les deux passages sont distincts, et pourquoi
    /// celui-ci **réutilise** <see cref="SiphonSolRules.Raccordement"/> plutôt que de le
    /// réécrire.
    ///
    /// ### Deux règlements interdisent qu'on s'y raccorde
    ///
    /// Au constat `descentes_gouttieres` :
    ///
    /// | Territoire | Article | Question |
    /// |---|---|---|
    /// | **T2** | ARTICLE 44 — *descente des gouttières* | « **Raccordement sur avaloirs ou grilles ?** » |
    /// | **VGP** | ARTICLE 93 — ***pratiques interdites*** | « Raccordement sur avaloirs ou grilles **du domaine public** ? » |
    ///
    /// Deux nuances, et elles comptent. VGP range la chose sous « **pratiques
    /// interdites** » — ce n'est plus une question, c'est une interdiction. Mais VGP la
    /// restreint au **domaine public**, alors que T2 ne restreint rien.
    ///
    /// Et le domaine public, **le plan sait en dire quelque chose** : `COTATION LIMite` a
    /// établi que le regard de limite de propriété marque la limite de responsabilité, le
    /// privé en amont et le public en aval. Une grille trouvée **en aval du RLP** est donc
    /// du côté public — et c'est <see cref="LimiteProprieteRules.EnAval"/>, déjà écrit, qui
    /// le dit. Voir <see cref="LeDomainePublicSeDeduitDuRlp"/>.
    ///
    /// ### Et une tension de fond, avec onze territoires
    ///
    /// Le constat `gestion_ep_parcelle` compte **onze** territoires qui demandent une
    /// gestion des EP **à la parcelle** — « zéro rejet », « maîtrise des ruissellements »,
    /// « gestion à la source ». Or un avaloir est exactement l'ouvrage qui **collecte** le
    /// ruissellement pour l'**envoyer au réseau** : son existence est une donnée de cette
    /// question. Ce passage les **compte** sans conclure, et rappelle que T2 limite sa
    /// propre exigence aux « nouveaux projets » quand le diagnostic porte sur de
    /// l'existant. Voir <see cref="LaTensionAvecLaGestionALaParcelle"/>.
    ///
    /// ### Ce que le barème d'accès en dit : rien, et c'est déjà écrit
    ///
    /// `RegardCoteRules.Acces` rend `SansObjet` pour une grille, quelle que soit sa taille :
    /// le barème de NF EN 476 via F70-I §6.2 ne vise que les **regards de visite** du réseau
    /// enterré. Une grille de 60x60 n'est pas un regard non visitable, c'est une grille. Ce
    /// passage le **réutilise** comme témoin plutôt que de le redire.
    ///
    /// **Ce passage ne dessine rien**, dix-huitième de suite.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class GrilleAvaloirRules
    {
        /// <summary>
        /// Les clés canoniques que ce passage recoupe, relevées verbatim :
        ///
        /// - **Q003** « Reseau non separatif pour immeuble dont PC delivre apres
        ///   03/08/1998 ? » (`separation_eu_ep`) — la DATE du permis de construire
        ///   n'est pas une donnée du dessin, et rien ici ne la devine ;
        /// - **Q031** « EP non conforme (piquee dans le sol) ? », `Art. 34`
        ///   (`descentes_gouttieres`) — l'une des **six** questions sur quarante dont
        ///   la réponse par défaut est « Oui » : le défaut y est présumé ;
        /// - **Q033** « Barbacanes sur le domaine public ? », `Art. 34` — aucune
        ///   barbacane n'a de bloc ni de calque, et ce n'est pas un ouvrage
        ///   d'assainissement.
        /// </summary>
        public static readonly string[] ClesCanoniquesRecoupees =
            { "Q003", "Q031", "Q033" };

        /// <summary>
        /// Les quatre tailles de grille du gabarit, côté en cm. Relevé DXF : il n'y a
        /// **pas** de 20x20, bien que l'étiquette interne du bloc dynamique en montre une
        /// (cf. <see cref="GrilleConfig"/>).
        /// </summary>
        public static readonly ReadOnlyCollection<double> TaillesDuGabaritCm =
            new ReadOnlyCollection<double>(new List<double> { 30.0, 40.0, 50.0, 60.0 });

        /// <summary>
        /// Les tailles de grille avaloir **tarifées** au classeur : **aucune**. La liste est
        /// vide, et c'est le constat, pas un oubli — voir
        /// <see cref="AucunPrixAucunPoste"/>.
        /// </summary>
        public static readonly ReadOnlyCollection<double> TaillesTarifeesCm =
            new ReadOnlyCollection<double>(new List<double>());

        /// <summary>
        /// La seule grille tarifée du classeur : « Caniveau grille fonte ml » à
        /// **85 EUR/ml**. C'est le **caniveau**, repère `C` au vocabulaire contrôlé, pas
        /// l'avaloir, repère `G` — et il se compte au mètre, pas à l'unité.
        /// </summary>
        public const double CaniveauGrilleFonteEuroMl = 85.0;

        /// <summary>
        /// Les deux territoires qui interdisent ou interrogent le raccordement sur un
        /// avaloir, au constat `descentes_gouttieres`.
        /// </summary>
        public static readonly ReadOnlyCollection<string> TerritoiresRaccordementInterdit =
            new ReadOnlyCollection<string>(new List<string>
            {
                "T2 : ARTICLE 44 -- DESCENTE DES GOUTTIERES"
                + " (« raccordement sur avaloirs ou grilles ? », sans restriction)",
                "VGP : ARTICLE 93 -- PRATIQUES INTERDITES"
                + " (« ... du DOMAINE PUBLIC ? », restreint au public)"
            });

        /// <summary>
        /// Les onze territoires qui demandent une gestion des EP à la parcelle, au constat
        /// `gestion_ep_parcelle`.
        /// </summary>
        public static readonly ReadOnlyCollection<string> TerritoiresGestionEp =
            new ReadOnlyCollection<string>(new List<string>
            {
                "T2 : ARTICLE 19 -- limitation des debits (NOUVEAU PROJET)",
                "T4 : ARTICLE 36 -- gestion a la parcelle (zero rejet)",
                "T5 : ART 4.3 -- gestion a la source",
                "T6 : ARTICLE 24 -- maitrise des ruissellements",
                "T7 : ARTICLE 31 -- maitrise des ruissellements",
                "T8 : ARTICLE 26 -- maitrise des ruissellements",
                "T9 : ARTICLE 29 -- maitrise des ruissellements",
                "T11 : ARTICLE 8.2 -- eaux admises dans le reseau EP",
                "T12 : ARTICLE 37 -- gestion des eaux pluviales",
                "CPS : ARTICLE 40 -- gestion a la source (zero rejet)",
                "VGP : ARTICLE 91 -- strategie de gestion des eaux pluviales"
            });

        /// <summary>
        /// Vrai si ce nom de bloc est une grille avaloir. **Délégué** à
        /// <see cref="SiphonSolRules.EstGrille"/>, écrit au passage précédent pour la même
        /// raison : une seule définition.
        /// </summary>
        public static bool EstAvaloir(string nomBloc)
        {
            return SiphonSolRules.EstGrille(nomBloc);
        }

        /// <summary>
        /// Cette taille est-elle au gabarit ? Le 20x20 de l'étiquette interne du bloc
        /// dynamique n'y est pas, et rend donc false.
        /// </summary>
        public static bool TailleDuGabarit(double coteCm)
        {
            if (double.IsNaN(coteCm) || double.IsInfinity(coteCm)) return false;
            foreach (double c in TaillesDuGabaritCm)
            {
                if (Math.Abs(c - coteCm) < 1e-6) return true;
            }
            return false;
        }

        /// <summary>
        /// Cette taille est-elle tarifée ? **Toujours false** : aucune grille avaloir n'a
        /// de prix au classeur. La fonction existe pour que le banc puisse le prouver sur
        /// les quatre tailles du gabarit plutôt que de le croire.
        /// </summary>
        public static bool Tarifee(double coteCm)
        {
            if (double.IsNaN(coteCm) || double.IsInfinity(coteCm)) return false;
            foreach (double c in TaillesTarifeesCm)
            {
                if (Math.Abs(c - coteCm) < 1e-6) return true;
            }
            return false;
        }

        /// <summary>
        /// La largeur de fouille pour poser une grille de ce côté (m) — **déléguée** à
        /// <see cref="TrancheeRules.FouilleOuvrageM"/>, qui la tient déjà et la documente
        /// comme un **minorant** (l'épaisseur des parois n'est pas au référentiel).
        /// </summary>
        public static double FouilleM(double coteCm)
        {
            return TrancheeRules.FouilleOuvrageM(coteCm);
        }

        /// <summary>
        /// Ce que le barème d'accès dit d'une grille : **rien**. Témoin, délégué à
        /// <see cref="RegardCoteRules.Acces"/> avec `estRegard` faux.
        /// </summary>
        public static AccesRegard Acces(double coteCm)
        {
            return RegardCoteRules.Acces(coteCm, coteCm, false);
        }

        /// <summary>
        /// Ce que le raccordement d'une grille signifie, sa fonction étant la **collecte
        /// EP**. Null quand il n'y a rien à dire.
        ///
        /// Le verdict lui-même est **délégué** à <see cref="SiphonSolRules.Raccordement"/> :
        /// même lecture de plan que le siphon de sol, attente opposée.
        /// </summary>
        public static string LectureFonction(VerdictRaccordement v)
        {
            switch (v)
            {
                case VerdictRaccordement.EauxPluviales:
                    return "C'est la fonction de l'ouvrage : la bibliotheque de pieces"
                         + " note « collecte EP » pour la famille grille / avaloir. Rien a"
                         + " signaler de ce chef.";
                case VerdictRaccordement.EauxUsees:
                    return "UNE GRILLE AVALOIR QUI DEVERSE DANS DE L'EU ROMPT LA"
                         + " SEPARATIVITE. regles_conception.md S7 l'interdit en clair --"
                         + " « les eaux usees et les eaux pluviales sont collectees dans"
                         + " des ouvrages DISTINCTS », confirme Regl. EPT T1 art. 2 -- et"
                         + " c'est le constat separation_eu_ep qui le porte. A verifier"
                         + " toutefois : en reseau public UNITAIRE, la separativite n'est"
                         + " due que jusqu'au regard de limite de propriete"
                         + " (conclusions_style.md), ce que COTATION BPE a etabli.";
                case VerdictRaccordement.Autre:
                    return "Un raccordement mixte ou sur un reseau unitaire ne se lit ni"
                         + " comme EP ni comme EU : le type de reseau du territoire entre"
                         + " en jeu, et ce passage ne tranche pas.";
                default: return null;
            }
        }

        /// <summary>
        /// Ce qu'une descente trouvée au pied d'un avaloir appelle. Null s'il n'y en a
        /// aucune.
        /// </summary>
        public static string LectureDescente(int nombreDescentes, bool enAvalDuRlp)
        {
            if (nombreDescentes <= 0) return null;
            string s = nombreDescentes.ToString(CultureInfo.InvariantCulture)
                     + " descente(s) tombe(nt) sur cette grille. « Raccordement sur"
                     + " avaloirs ou grilles ? » est une question de T2 art. 44, et VGP"
                     + " art. 93 la range sous PRATIQUES INTERDITES -- mais en la"
                     + " restreignant au DOMAINE PUBLIC.";
            s += enAvalDuRlp
                ? " Et cette grille est EN AVAL du regard de limite de propriete, donc du"
                + " cote PUBLIC : les deux lectures s'appliquent."
                : " Cette grille n'est pas en aval d'un regard de limite de propriete :"
                + " la lecture de VGP ne s'y applique donc pas telle quelle, celle de T2"
                + " si.";
            return s;
        }

        /// <summary>
        /// Le libellé d'un avaloir : `G1 (Grille 40x40, 40 cm) : raccorde sur de l'EP.`
        /// Null si l'avaloir est vide.
        /// </summary>
        public static string Libelle(Avaloir a)
        {
            if (a == null) return null;
            string s = string.IsNullOrWhiteSpace(a.Repere)
                ? (a.NomBloc ?? "?") : a.Repere.Trim() + " (" + (a.NomBloc ?? "?") + ")";
            if (!double.IsNaN(a.CoteCm))
                s += ", " + a.CoteCm.ToString("0.##", CultureInfo.InvariantCulture)
                   + " cm";
            s += " : " + SiphonSolRules.NomRaccordement(
                SiphonSolRules.Raccordement(a.Natures));
            if (a.Descentes.Count > 0)
                s += ", " + a.Descentes.Count.ToString(CultureInfo.InvariantCulture)
                   + " descente(s) au pied";
            if (a.EnAvalDuRlp) s += ", en aval du RLP";
            return s + ".";
        }

        /// <summary>Le bilan en une ligne.</summary>
        public static string Bilan(BilanAvaloir bilan)
        {
            if (bilan == null) return null;
            int surEu = 0, avecDescente = 0, publiques = 0, sansCote = 0, horsGabarit = 0;
            foreach (Avaloir a in bilan.Avaloirs)
            {
                if (a == null) continue;
                if (SiphonSolRules.Raccordement(a.Natures)
                    == VerdictRaccordement.EauxUsees) surEu++;
                if (a.Descentes.Count > 0) avecDescente++;
                if (a.EnAvalDuRlp) publiques++;
                if (double.IsNaN(a.CoteCm)) sansCote++;
                else if (!TailleDuGabarit(a.CoteCm)) horsGabarit++;
            }
            string s = bilan.Avaloirs.Count.ToString(CultureInfo.InvariantCulture)
                     + " grille(s) avaloir";
            if (surEu > 0)
                s += ", " + surEu.ToString(CultureInfo.InvariantCulture) + " sur de l'EU";
            if (avecDescente > 0)
                s += ", " + avecDescente.ToString(CultureInfo.InvariantCulture)
                   + " avec une descente au pied";
            if (publiques > 0)
                s += ", " + publiques.ToString(CultureInfo.InvariantCulture)
                   + " en aval du RLP";
            if (sansCote > 0)
                s += ", " + sansCote.ToString(CultureInfo.InvariantCulture)
                   + " sans cote lisible";
            if (horsGabarit > 0)
                s += ", " + horsGabarit.ToString(CultureInfo.InvariantCulture)
                   + " hors des quatre tailles du gabarit";
            return s + ".";
        }

        // ── Les textes ───────────────────────────────────────────────────────────

        /// <summary>
        /// Aucun prix, aucun poste : le silence va plus loin que pour le siphon de sol.
        /// </summary>
        public const string AucunPrixAucunPoste =
            "LA GRILLE AVALOIR N'A AUCUN PRIX ET AUCUN POSTE, ET LE GABARIT EN DESSINE"
            + " QUATRE TAILLES. prix_base.md tarife quatre REGARDS carres (30x30, 40x40,"
            + " 60x60, 70x70) et trois SIPHONS de sol, mais PAS UNE SEULE grille avaloir."
            + " La seule grille tarifee du classeur est « Caniveau grille fonte ml » a"
            + " 85 EUR -- c'est le CANIVEAU, repere C au vocabulaire controle, et non"
            + " l'avaloir, repere G ; et il se compte au METRE LINEAIRE, pas a l'unite."
            + " bordereau_type.md et comprehension_devis_travaux.md n'ont pas davantage de"
            + " ligne d'avaloir. Rien n'est donc chiffre ici, et surtout aucun prix de"
            + " regard n'est repris par ressemblance : un regard de 40x40 a 100 EUR n'est"
            + " pas une grille de 40x40.";

        /// <summary>
        /// La fonction, écrite par la bibliothèque, et la séparativité qui en découle.
        /// </summary>
        public const string LaFonctionEstEcrite =
            "SA FONCTION EST ECRITE, ET C'EST CE QUI REND LE CONTROLE POSSIBLE."
            + " bibliotheque_produits.json donne, pour la famille « grille / avaloir », la"
            + " note « COLLECTE EP ». Une grille qui deverse dans de l'EU rompt donc la"
            + " separativite, que regles_conception.md S7 interdit en clair et que le"
            + " constat separation_eu_ep porte. C'EST L'INVERSE DU SIPHON DE SOL, dont"
            + " COTATION SOL a montre que deux reglements veulent le voir sur de l'EU quand"
            + " il est interieur : meme lecture de plan, attente OPPOSEE. D'ou deux"
            + " passages distincts -- et d'ou la delegation : le verdict de raccordement"
            + " est celui de SiphonSolRules, pas un second.";

        /// <summary>
        /// Les deux règlements qui interdisent le raccordement, et leurs deux nuances.
        /// </summary>
        public const string DeuxReglementsDeuxNuances =
            "DEUX REGLEMENTS INTERDISENT QU'ON S'Y RACCORDE, ET LEURS DEUX NUANCES"
            + " COMPTENT. Au constat descentes_gouttieres : T2 art. 44 « descente des"
            + " gouttieres » demande « raccordement sur avaloirs ou grilles ? », SANS"
            + " RESTRICTION ; VGP art. 93 demande la meme chose « DU DOMAINE PUBLIC », et"
            + " son article s'intitule « PRATIQUES INTERDITES » -- ce n'est plus une"
            + " question, c'est une interdiction. Donc : VGP est plus severe sur la"
            + " qualification et plus etroit sur le perimetre, T2 l'inverse. Ce passage dit"
            + " les deux et ne choisit pas.";

        /// <summary>
        /// Le domaine public se déduit du RLP — et c'est du déjà-écrit.
        /// </summary>
        public const string LeDomainePublicSeDeduitDuRlp =
            "LE DOMAINE PUBLIC, LE PLAN SAIT EN DIRE QUELQUE CHOSE. COTATION LIMite a"
            + " etabli que le regard de limite de propriete marque la limite de"
            + " responsabilite -- le prive en amont, le domaine public en aval --, et"
            + " LimiteProprieteRules.EnAval le calcule deja. Une grille trouvee EN AVAL du"
            + " RLP est donc du cote public, et la lecture de VGP art. 93 s'y applique."
            + " Une grille qui n'y est pas ne releve que de T2. C'est une deduction du"
            + " corpus, pas une mesure : si le plan ne porte aucun RLP -- et COTATION LIMite"
            + " a dit combien c'est frequent --, la question du domaine public reste"
            + " entiere, et c'est dit.";

        /// <summary>
        /// La tension de fond avec la gestion des EP à la parcelle.
        /// </summary>
        public const string LaTensionAvecLaGestionALaParcelle =
            "UNE TENSION DE FOND, AVEC ONZE TERRITOIRES. Le constat gestion_ep_parcelle"
            + " compte ONZE territoires qui demandent une gestion des EP A LA PARCELLE --"
            + " « zero rejet » (T4, CPS), « maitrise des ruissellements » (T6 a T9),"
            + " « gestion a la source » (T5), « limitation des debits » (T2). Or un avaloir"
            + " est exactement l'ouvrage qui COLLECTE le ruissellement pour l'ENVOYER AU"
            + " RESEAU : son existence est une donnee de cette question. Ce passage les"
            + " COMPTE sans conclure, et pour deux raisons : T2 limite sa propre exigence"
            + " aux « nouveaux projets » alors qu'un diagnostic porte sur de l'existant, et"
            + " aucun de ces articles n'interdit l'avaloir -- ils demandent un dispositif"
            + " de gestion, dont l'avaloir peut faire partie en amont d'un stockage. Le"
            + " plan ne porte ni bassin ni noue : il ne peut donc pas en juger.";

        /// <summary>
        /// Le barème d'accès ne vise pas les grilles — et c'était déjà écrit.
        /// </summary>
        public const string LeBaremeDAccesNeLaVisePas =
            "LE BAREME D'ACCES NE LA VISE PAS, ET C'ETAIT DEJA ECRIT. RegardCoteRules.Acces"
            + " rend SansObjet pour une grille, quelle que soit sa taille : le bareme de la"
            + " NF EN 476 via F70-I S6.2 ne concerne que les REGARDS DE VISITE du reseau"
            + " enterre. Une grille de 60x60 n'est pas un regard non visitable, c'est une"
            + " grille. Ce passage le reutilise comme TEMOIN plutot que de le redire, et le"
            + " banc le rejoue sur les quatre tailles.";

        /// <summary>Ce qui reste hors contrôle.</summary>
        public const string HorsControle =
            "HORS CONTROLE, ET DIT PLUTOT QUE COMBLE. (1) Le DOMAINE PUBLIC autrement que"
            + " par deduction depuis le RLP, quand il y en a un. (2) La SURFACE COLLECTEE"
            + " par chaque avaloir : le plan ne porte ni bassin de collecte ni pente de"
            + " surface, donc le 0,05 l/m2/s du DTU 60.11 P3 ne s'applique a rien ici --"
            + " c'est la TOITURE qu'il dimensionne, pas le sol. (3) La CAPACITE d'avalement"
            + " de la grille elle-meme, qui n'est dans aucune source depouillee. (4) Le"
            + " DISPOSITIF DE GESTION EP -- bassin, noue, puits d'infiltration -- qu'onze"
            + " reglements demandent : il n'avait NI BLOC NI CALQUE, et il a desormais ses"
            + " trois symboles, poses par COTATION SYMbole et lus par COTATION"
            + " INFiltration ; ce qui reste hors controle ici, c'est le DIMENSIONNEMENT de"
            + " ces ouvrages, qui demande une pluie de projet. (5) L'ESPACEMENT de deux"
            + " avaloirs : le « 80 m » du referentiel est l'espacement de deux REGARDS DE"
            + " VISITE, et COTATION ENTretien comme COTATION TE ont deja eu a le desamorcer."
            + " (6) L'ETAT de la grille -- grille cassee, descellee, obstruee : c'est une"
            + " observation d'ITV, et le vocabulaire controle des treize libelles n'en a"
            + " aucun pour une grille.";

        /// <summary>Pourquoi ce passage ne dessine rien.</summary>
        public const string PourquoiAucunDessin =
            "CE PASSAGE NE DESSINE RIEN, dix-huitieme de suite. La grille est deja posee par"
            + " la commande GRILLE, avec son repere G et sa cote relevee dans son nom de"
            + " bloc. Et il n'ecrit presque aucune regle nouvelle : la reconnaissance vient"
            + " de SiphonSolRules, le verdict de raccordement aussi, la fouille de"
            + " TrancheeRules, le bareme d'acces de RegardCoteRules, et le domaine public de"
            + " LimiteProprieteRules. Ce qui s'ajoute, c'est le DEPOUILLEMENT : deux"
            + " reglements qui interdisent qu'on s'y raccorde, onze qui demandent de ne pas"
            + " en avoir besoin, et zero prix.";
    }
}
