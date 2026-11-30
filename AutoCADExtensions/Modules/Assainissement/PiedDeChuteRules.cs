using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using AutoCADExtensions.Modules.Canalisations;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Le diamètre d'une colonne de chute, face au DN mini.</summary>
    public enum VerdictColonne
    {
        /// <summary>Diamètre illisible : rien à juger.</summary>
        NonControlable,
        /// <summary>Au moins le DN mini.</summary>
        Conforme,
        /// <summary>Sous le DN mini de 100 mm.</summary>
        SousLeDnMini
    }

    /// <summary>Une colonne de chute relevée, avec ce que son étiquette dit.</summary>
    public sealed class ColonneDeChute
    {
        /// <summary>Nom du bloc, tel que lu.</summary>
        public string NomBloc;
        /// <summary>Position en plan.</summary>
        public double X;
        /// <summary>Position en plan.</summary>
        public double Y;
        /// <summary>Nature lue, quand elle l'a été.</summary>
        public PipeType Nature;
        /// <summary>La nature a-t-elle été lue ?</summary>
        public bool NatureLue;
        /// <summary>Diamètre lu dans l'étiquette (mm), NaN sinon.</summary>
        public double DiametreMm = double.NaN;
        /// <summary>Code matériau lu dans l'étiquette.</summary>
        public string CodeMateriau;
        /// <summary>Pièces de pied trouvées, par nom de bloc.</summary>
        public List<string> Pieces = new List<string>();
    }

    /// <summary>Ce qu'un passage de contrôle du pied de chute a trouvé.</summary>
    public sealed class BilanPiedDeChute
    {
        /// <summary>Les colonnes de chute relevées.</summary>
        public List<ColonneDeChute> Colonnes = new List<ColonneDeChute>();
        /// <summary>Tolérance de rapprochement retenue (m), ou NaN.</summary>
        public double ToleranceM = double.NaN;
    }

    /// <summary>
    /// Le TÉ DE VISITE EN PIED DE CHUTE.
    ///
    /// ### Ce passage corrige `COTATION TE`, et le dépouillement est sans ambiguïté
    ///
    /// `COTATION TE` avait lu la prescription dans `regles_conception.md` §6.1 — « té (ou
    /// tampon) de visite/curage en pied de chaque colonne de chute **EU/EV** » — et en
    /// avait tiré une dichotomie : **té** pour l'EU, **siphon de parcours** pour l'EP. Il
    /// avait aussi signalé comme une bizarrerie que Q035 siège dans la section « Réseau en
    /// élévation / **eaux pluviales** » du questionnaire alors que son article parle des
    /// colonnes d'eaux usées, et avait conclu : « le décalage est dit, pas corrigé ».
    ///
    /// **Le décalage n'existe pas, et c'était une erreur de lecture.** Le constat-type
    /// `te_visite_pied_chute` de `constat_article_index` couvre **onze** territoires, et
    /// **tous les onze posent la question sur les colonnes EP** :
    ///
    /// | Formulation | Territoires |
    /// |---|---|
    /// | « Absence d'un **té de visite** en pied de chute des colonnes **EP** ? » | T1, T2, T7, T8, T9, T10 — **six** |
    /// | « Absence de **dispositif de visite** en pied de chute **EP** ? » | T4, T5, T6, T11, T12 — **cinq** |
    ///
    /// La section du questionnaire est donc **cohérente** : la question appartient bien aux
    /// eaux pluviales. Voir <see cref="LeDecalageNexistePas"/>.
    ///
    /// ### Deux autorités, et elles ne s'excluent pas
    ///
    /// Au pied d'une **descente EP**, deux choses sont dues, pas une :
    ///
    /// - un **siphon de parcours**, par la règle de la maison (`regles_conception.md`
    ///   §6.1) ;
    /// - un **té ou dispositif de visite**, par **onze** règlements de territoire.
    ///
    /// Et le gabarit porte exactement le bloc qui satisfait les deux : **`Siphon Té`**,
    /// « siphon de parcours **avec té de visite** ». `COTATION TE` et `COTATION SIPhon`
    /// l'avaient tous deux relevé ; on sait maintenant **pourquoi** il existe. Voir
    /// <see cref="DeuxAutoritesUnSeulBloc"/>.
    ///
    /// ### Cinq noms, un constat — et une exception
    ///
    /// Le constat déclare ses synonymes : « té de visite », « té de visite en pied de
    /// chute », « **dispositif** de visite en pied de chute », « **té de dégorgement** »,
    /// « pied de chute ». Cinq formulations, un seul constat — et « dispositif » est plus
    /// large qu'un té, ce qui rejoint le « té **ou tampon** » du §6.1.
    ///
    /// **T10 est le seul à poser une seconde question, et elle porte sur l'EU** : « Pas de
    /// **té de dégorgement** en pied de chute colonne **EU** ? » Voir
    /// <see cref="LExceptionT10"/>.
    ///
    /// ### Les deux blocs que `COTATION TE` confondait
    ///
    /// Le gabarit a **deux** blocs de té — `Té de visite` et `Té pied de chute` — et
    /// `TeVisiteRules.EstTe` les accepte indifféremment, avec le `Siphon Té`. Pour ce
    /// contrôle-ci, c'est le second qui porte le nom de la prescription. Les deux restent
    /// comptés, mais **distingués**. Voir <see cref="DeuxBlocsDistingues"/>.
    ///
    /// ### Et un contrôle vraiment nouveau : le diamètre de la colonne
    ///
    /// Deux autorités indépendantes donnent le même nombre :
    ///
    /// - `regles_conception.md` §8 : « **Colonne de chute EV : DN mini 100 mm** »
    ///   (DTU 60.11 P2 §5.4, p. 14) ;
    /// - le constat `colonnes_chute_eu` : « Colonne de chute EU non conforme (**diamètre
    ///   &lt; 100 mm**, non verticale) ? » — CPS art. 57/58, VGP art. 35 — et le constat
    ///   `descentes_gouttieres` reprend « diamètre &lt; 100 mm » pour T4.
    ///
    /// Le diamètre est dans l'étiquette de la colonne, et
    /// <see cref="SiphonParcoursRules.MateriauEtDiametre"/> sait déjà la lire. C'est donc
    /// un contrôle **complet**, pas une demi-mesure.
    ///
    /// **Ce passage ne dessine rien**, vingt-deuxième de suite.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class PiedDeChuteRules
    {
        /// <summary>
        /// La clé canonique de la colonne mixte : **Q032**, « EP non conforme (colonne
        /// mixte EU+EP) ? », `Art. 35 -- separation EU/EP en elevation`. La nature
        /// d'une colonne est dans ses XData ; une colonne qui porterait les deux
        /// natures est donc lisible, et c'est le seul des trois défauts de
        /// `descentes_gouttieres` qui le soit.
        /// </summary>
        public const string CleDeLaColonneMixte = "Q032";

        /// <summary>
        /// DN mini d'une colonne de chute : **100 mm**. Deux autorités indépendantes le
        /// donnent — `regles_conception.md` §8 via le DTU 60.11 P2 §5.4, et les constats
        /// de territoire (CPS art. 57/58, VGP art. 35, T4).
        /// </summary>
        public const double DnMiniColonneMm = 100.0;

        /// <summary>
        /// Les six territoires qui demandent un **té** de visite en pied de chute EP.
        /// </summary>
        public static readonly ReadOnlyCollection<string> TerritoiresTeDeVisite =
            new ReadOnlyCollection<string>(new List<string>
            {
                "T1 : ARTICLE 34 -- DESCENTES DES GOUTTIERES",
                "T2 : ARTICLE 44 -- DESCENTE DES GOUTTIERES",
                "T7 : ARTICLE 50 -- DISPOSITIONS GENERALES",
                "T8 : ARTICLE 44 -- DISPOSITIONS GENERALES",
                "T9 : ARTICLE 47 -- DISPOSITIONS GENERALES",
                "T10 : ARTICLE 49 -- DESCENTES DES GOUTTIERES"
            });

        /// <summary>
        /// Les cinq territoires qui demandent un **dispositif** de visite — plus large
        /// qu'un té.
        /// </summary>
        public static readonly ReadOnlyCollection<string> TerritoiresDispositif =
            new ReadOnlyCollection<string>(new List<string>
            {
                "T4 : ARTICLE 49 -- DESCENTES DE GOUTTIERES",
                "T5 : ART 2.5 -- CARACTERISTIQUES TECHNIQUES",
                "T6 : ARTICLE 42 -- DISPOSITIONS GENERALES",
                "T11 : ARTICLE 11.1 -- GENERALITES",
                "T12 : ARTICLE 48 -- DESCENTE DE GOUTTIERES"
            });

        /// <summary>
        /// Les cinq synonymes que le constat déclare pour lui-même.
        /// </summary>
        public static readonly ReadOnlyCollection<string> SynonymesDuConstat =
            new ReadOnlyCollection<string>(new List<string>
            {
                "te de visite", "te de visite en pied de chute",
                "dispositif de visite en pied de chute", "te de degorgement",
                "pied de chute"
            });

        /// <summary>
        /// Les trois territoires qui interrogent la conformité de la colonne EU
        /// elle-même — diamètre et ventilation.
        /// </summary>
        public static readonly ReadOnlyCollection<string> TerritoiresColonneEu =
            new ReadOnlyCollection<string>(new List<string>
            {
                "CPS : ARTICLE 57, ARTICLE 58 -- COLONNES DE CHUTES / VENTILATION",
                "VGP : ARTICLE 35 -- VENTILATION",
                "T4 : ARTICLE 47 -- COLONNE DE CHUTES D'EAUX USEES"
            });

        /// <summary>
        /// Le nombre total de territoires du constat `te_visite_pied_chute` : **onze**, et
        /// tous posent la question sur l'**EP**.
        /// </summary>
        public static int TerritoiresEnTout()
        {
            return TerritoiresTeDeVisite.Count + TerritoiresDispositif.Count;
        }

        /// <summary>
        /// Vrai si ce nom de bloc est le **té pied de chute** — celui dont le nom porte la
        /// prescription. Lu chez <see cref="BlocsPiecesNoms"/>.
        /// </summary>
        public static bool EstTePiedDeChute(string nomBloc)
        {
            return string.Equals((nomBloc ?? string.Empty).Trim(),
                                 BlocsPiecesNoms.TePiedDeChute,
                                 StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Vrai si ce nom de bloc satisfait la demande des onze territoires : un **té ou
        /// dispositif de visite** au pied. Les cinq territoires qui disent « dispositif »
        /// étant plus larges qu'un té, le siphon té compte aussi — il **porte** un té de
        /// visite.
        ///
        /// **Délégué** à <see cref="TeVisiteRules.EstTe"/> : c'est la même famille, et il
        /// n'en est pas écrit une seconde.
        /// </summary>
        public static bool EstDispositifDeVisite(string nomBloc)
        {
            return TeVisiteRules.EstTe(nomBloc);
        }

        /// <summary>
        /// Le diamètre d'une colonne de chute, face au DN mini de 100 mm. Un diamètre
        /// illisible rend <see cref="VerdictColonne.NonControlable"/> — jamais un défaut.
        /// </summary>
        public static VerdictColonne JugerColonne(double diametreMm)
        {
            if (double.IsNaN(diametreMm) || double.IsInfinity(diametreMm)
                || diametreMm <= 0)
                return VerdictColonne.NonControlable;
            return diametreMm + 1e-9 < DnMiniColonneMm
                ? VerdictColonne.SousLeDnMini : VerdictColonne.Conforme;
        }

        /// <summary>Le nom d'un verdict de colonne.</summary>
        public static string NomVerdictColonne(VerdictColonne v)
        {
            switch (v)
            {
                case VerdictColonne.Conforme: return "au moins le DN mini de 100 mm";
                case VerdictColonne.SousLeDnMini:
                    return "SOUS LE DN MINI de 100 mm";
                case VerdictColonne.NonControlable:
                    return "diametre illisible : rien a juger";
                default: return null;
            }
        }

        /// <summary>
        /// Ce que le sous-dimensionnement appelle, avec ses deux sources. Null hors écart.
        /// </summary>
        public static string ExplicationColonne(VerdictColonne v, double diametreMm)
        {
            if (v != VerdictColonne.SousLeDnMini) return null;
            return "Ø" + diametreMm.ToString("0.##", CultureInfo.InvariantCulture)
                 + " < " + DnMiniColonneMm.ToString("0", CultureInfo.InvariantCulture)
                 + " mm. DEUX autorites independantes donnent ce nombre :"
                 + " regles_conception.md S8 -- « colonne de chute EV : DN mini 100 mm »,"
                 + " DTU 60.11 P2 S5.4 p. 14 -- et les constats de territoire, qui posent"
                 + " « colonne de chute EU non conforme (diametre < 100 mm, non"
                 + " verticale) ? » a CPS art. 57/58 et VGP art. 35, et « diametre <"
                 + " 100mm » a T4.";
        }

        /// <summary>
        /// Ce que le pied d'une colonne appelle, selon sa nature. Null quand la nature n'a
        /// pas été lue : rien n'est alors attendu, et rien n'est deviné.
        /// </summary>
        public static string Attendu(PipeType nature, bool natureLue)
        {
            if (!natureLue) return null;
            switch (nature)
            {
                case PipeType.EauxPluviales:
                    return "DEUX pieces sont dues au pied d'une descente EP, et elles ne"
                         + " s'excluent pas : un SIPHON DE PARCOURS par la regle de la"
                         + " maison (regles_conception.md S6.1), et un TE OU DISPOSITIF DE"
                         + " VISITE par ONZE reglements de territoire. Le bloc « Siphon"
                         + " Te » du gabarit satisfait les deux.";
                case PipeType.EauxUsees:
                    return "Au pied d'une colonne EU/EV, regles_conception.md S6.1 demande"
                         + " un « te (ou tampon) de visite/curage ». Les onze reglements du"
                         + " constat, eux, portent sur l'EP -- seul T10 ajoute une question"
                         + " EU, et elle nomme un TE DE DEGORGEMENT.";
                default:
                    return "Ni EU ni EP : ni le S6.1 ni les onze reglements ne nomment"
                         + " cette nature, et rien ne lui est donc attendu ici.";
            }
        }

        /// <summary>
        /// Le libellé d'une colonne : `C03Colonne EP FØ100 : 1 piece(s) au pied.`
        /// Null si la colonne est vide.
        /// </summary>
        public static string Libelle(ColonneDeChute c)
        {
            if (c == null) return null;
            string s = c.NomBloc ?? "?";
            if (c.NatureLue) s += " " + CanalisationRules.EffluentDe(c.Nature);
            if (!string.IsNullOrWhiteSpace(c.CodeMateriau)) s += " " + c.CodeMateriau;
            if (!double.IsNaN(c.DiametreMm))
                s += "Ø" + c.DiametreMm.ToString("0.##",
                         CultureInfo.InvariantCulture);
            s += " : " + c.Pieces.Count.ToString(CultureInfo.InvariantCulture)
               + " piece(s) au pied";
            VerdictColonne v = JugerColonne(c.DiametreMm);
            if (v != VerdictColonne.NonControlable)
                s += ", " + NomVerdictColonne(v);
            return s + ".";
        }

        /// <summary>Le bilan en une ligne.</summary>
        public static string Bilan(BilanPiedDeChute bilan)
        {
            if (bilan == null) return null;
            int sansPiece = 0, sousDn = 0, tesPiedDeChute = 0, sansNature = 0;
            foreach (ColonneDeChute c in bilan.Colonnes)
            {
                if (c == null) continue;
                if (c.Pieces.Count == 0) sansPiece++;
                if (JugerColonne(c.DiametreMm) == VerdictColonne.SousLeDnMini) sousDn++;
                if (!c.NatureLue) sansNature++;
                foreach (string p in c.Pieces)
                {
                    if (EstTePiedDeChute(p)) tesPiedDeChute++;
                }
            }
            string s = bilan.Colonnes.Count.ToString(CultureInfo.InvariantCulture)
                     + " colonne(s) de chute";
            if (sansPiece > 0)
                s += ", " + sansPiece.ToString(CultureInfo.InvariantCulture)
                   + " sans piece au pied";
            if (tesPiedDeChute > 0)
                s += ", " + tesPiedDeChute.ToString(CultureInfo.InvariantCulture)
                   + " te(s) PIED DE CHUTE proprement dit(s)";
            if (sousDn > 0)
                s += ", " + sousDn.ToString(CultureInfo.InvariantCulture)
                   + " sous le DN mini";
            if (sansNature > 0)
                s += ", " + sansNature.ToString(CultureInfo.InvariantCulture)
                   + " sans nature lisible";
            return s + ".";
        }

        // ── Les textes ───────────────────────────────────────────────────────────

        /// <summary>
        /// La correction : le décalage signalé par `COTATION TE` n'existe pas.
        /// </summary>
        public static string LeDecalageNexistePas()
        {
            return "CORRECTION DE COTATION TE : LE DECALAGE N'EXISTE PAS. Ce passage-la"
                 + " avait signale comme une bizarrerie que Q035 siege dans la section"
                 + " « Reseau en elevation / EAUX PLUVIALES » du questionnaire alors que"
                 + " son article parle des colonnes d'eaux usees, et avait conclu : « le"
                 + " decalage est dit, pas corrige ». C'ETAIT UNE ERREUR DE LECTURE. Le"
                 + " constat-type te_visite_pied_chute couvre "
                 + TerritoiresEnTout().ToString(CultureInfo.InvariantCulture)
                 + " territoires, et TOUS LES "
                 + TerritoiresEnTout().ToString(CultureInfo.InvariantCulture)
                 + " posent la question sur les colonnes EP : "
                 + TerritoiresTeDeVisite.Count.ToString(CultureInfo.InvariantCulture)
                 + " avec « te de visite » et "
                 + TerritoiresDispositif.Count.ToString(CultureInfo.InvariantCulture)
                 + " avec « dispositif de visite ». Et cinq de leurs articles s'intitulent"
                 + " « DESCENTES DE GOUTTIERES » -- des gouttieres, donc de l'EP. La"
                 + " section du questionnaire est COHERENTE ; c'est ma lecture qui ne"
                 + " l'etait pas.";
        }

        /// <summary>
        /// Deux autorités, un seul bloc, et la raison d'être du siphon té.
        /// </summary>
        public const string DeuxAutoritesUnSeulBloc =
            "DEUX AUTORITES, ET ELLES NE S'EXCLUENT PAS. Au pied d'une descente EP, DEUX"
            + " choses sont dues et non une : un SIPHON DE PARCOURS par la regle de la"
            + " maison (regles_conception.md S6.1), et un TE OU DISPOSITIF DE VISITE par"
            + " onze reglements de territoire. La dichotomie que COTATION TE avait posee --"
            + " te pour l'EU, siphon pour l'EP -- decrivait fidelement le S6.1, mais le S6.1"
            + " n'est pas la seule autorite. ET C'EST CE QUI EXPLIQUE LE GABARIT : il porte"
            + " le bloc « Siphon Te », que sa legende nomme « siphon de parcours AVEC te de"
            + " visite ». COTATION TE et COTATION SIPhon l'avaient tous deux releve comme"
            + " une commodite ; on sait maintenant POURQUOI il existe -- c'est la seule"
            + " piece qui satisfait les deux autorites d'un coup.";

        /// <summary>
        /// Cinq noms, un constat.
        /// </summary>
        public const string CinqNomsUnConstat =
            "CINQ NOMS, UN SEUL CONSTAT. constat_article_index.md declare les synonymes du"
            + " constat : « te de visite », « te de visite en pied de chute »,"
            + " « DISPOSITIF de visite en pied de chute », « TE DE DEGORGEMENT », « pied de"
            + " chute ». Cinq formulations pour un seul constat -- donc le te de degorgement"
            + " n'est pas une autre piece, c'est un autre MOT. Et « dispositif » est plus"
            + " large qu'un te, ce qui rejoint exactement le « te OU TAMPON de"
            + " visite/curage » du S6.1 : cinq territoires sur onze emploient ce mot plus"
            + " large, et un tampon de visite leur suffirait.";

        /// <summary>
        /// L'exception T10, et le té de dégorgement ailleurs.
        /// </summary>
        public const string LExceptionT10 =
            "T10 EST LE SEUL A POSER UNE SECONDE QUESTION, ET ELLE PORTE SUR L'EU : « Pas"
            + " de TE DE DEGORGEMENT en pied de chute colonne EU ? » Le mot se retrouve"
            + " deux fois ailleurs dans le corpus, et les deux fois il compte. Une question"
            + " de territoire couple « absence de regard de limite de propriete ET absence"
            + " de te de degorgement ACCESSIBLE ? » -- donc l'accessibilite est en jeu, pas"
            + " seulement la presence. Et le vocabulaire controle porte une condition"
            + " reglementaire entiere : en voie separative, les eaux pluviales peuvent"
            + " transiter « dans un tuyau ferme hermetiquement et MUNI D'UN TE DE"
            + " DEGORGEMENT », a condition qu'il s'agisse d'un bien ancien. Le te de"
            + " degorgement est donc la piece qui rend acceptable un EP ferme. Le gabarit,"
            + " lui, n'a AUCUN bloc de degorgement : ni COTATION TE ni ce passage ne"
            + " peuvent le distinguer d'un te de visite.";

        /// <summary>
        /// Les deux blocs que `COTATION TE` confondait.
        /// </summary>
        public const string DeuxBlocsDistingues =
            "DEUX BLOCS, QUE COTATION TE CONFONDAIT. Le gabarit a « Te de visite » (2"
            + " LWPOLYLINE) et « Te pied de chute » (3 LINE + 1 CIRCLE), et"
            + " TeVisiteRules.EstTe les accepte indifferemment, avec le « Siphon Te ».Pour"
            + " le controle de la PRESENCE d'un dispositif de visite au pied, c'est juste :"
            + " les trois satisfont la demande, et les cinq territoires qui disent"
            + " « dispositif » sont encore plus larges. Mais pour DIRE ce qui est pose,"
            + " c'est insuffisant -- l'un des deux porte le nom meme de la prescription. Ce"
            + " passage les compte donc separement, sans rien changer a la reconnaissance :"
            + " elle reste deleguee, et c'est le RENDU qui distingue.";

        /// <summary>
        /// Le diamètre de la colonne : le contrôle complet.
        /// </summary>
        public const string LeDiametreEstUnControleComplet =
            "ET UN CONTROLE VRAIMENT NOUVEAU, CELUI-LA COMPLET. Deux autorites"
            + " independantes donnent le meme nombre : regles_conception.md S8 -- « colonne"
            + " de chute EV : DN MINI 100 MM », DTU 60.11 P2 S5.4 p. 14 -- et les constats"
            + " de territoire, qui posent « colonne de chute EU non conforme (DIAMETRE <"
            + " 100 MM, non verticale) ? » a CPS art. 57/58 et VGP art. 35, et reprennent"
            + " « diametre < 100mm » a T4. Le diametre, lui, est dans l'etiquette de la"
            + " colonne, et SiphonParcoursRules.MateriauEtDiametre sait deja la lire. Ce"
            + " n'est donc pas une demi-mesure comme la borne de cunette : le plan porte la"
            + " valeur ET la regle est chiffree.";

        /// <summary>Ce qui reste hors contrôle.</summary>
        public const string HorsControle =
            "HORS CONTROLE, ET DIT PLUTOT QUE COMBLE. (1) Le TE DE DEGORGEMENT : aucun bloc"
            + " au gabarit, donc indistinguable d'un te de visite. (2) La VERTICALITE de la"
            + " colonne, que CPS et VGP interrogent : en plan, une colonne est un point."
            + " (3) La VENTILATION, que trois territoires interrogent et que"
            + " dimensionnement_eu_dtu60-11.md detaille -- « prolongee en ventilation dans"
            + " son diametre jusqu'a l'air libre » : ni bloc ni calque. (4) Le « di"
            + " CONSTANT sur toute la hauteur » du meme fichier : le plan ne porte qu'une"
            + " etiquette par colonne, donc un seul diametre -- un changement de section en"
            + " hauteur ne se verrait pas. (5) Le NOMBRE D'APPAREILS raccordes, dont le S8"
            + " fait dependre le DN au-dela de onze. (6) L'ACCESSIBILITE du dispositif, que"
            + " la question du te de degorgement exige explicitement.";

        /// <summary>Pourquoi ce passage ne dessine rien.</summary>
        public const string PourquoiAucunDessin =
            "CE PASSAGE NE DESSINE RIEN, vingt-deuxieme de suite, et il n'ecrit presque"
            + " aucune regle nouvelle : la reconnaissance du dispositif est deleguee a"
            + " TeVisiteRules, la lecture de l'etiquette a SiphonParcoursRules, la nature a"
            + " TeVisiteRules encore. Ce qu'il apporte est ailleurs : UNE CORRECTION -- onze"
            + " territoires contre une bizarrerie que j'avais cru voir --, une EXPLICATION"
            + " -- pourquoi le gabarit porte un bloc qui est a la fois siphon et te --, et"
            + " UN CONTROLE COMPLET, le DN mini de la colonne, que deux autorites chiffrent"
            + " et que le plan porte.";
    }
}
