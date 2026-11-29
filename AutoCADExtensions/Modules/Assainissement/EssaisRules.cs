using System;
using System.Collections.Generic;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Un essai que le référentiel nomme et tarife, en sous-traitance.</summary>
    public enum EssaiSousTraite
    {
        /// <summary>Carottage.</summary>
        Carottage,
        /// <summary>Pénétromètre — le contrôle de compactage.</summary>
        Penetrometre
    }

    /// <summary>Ce qu'un passage de relevé d'essais a trouvé sur le plan.</summary>
    public sealed class BilanEssais
    {
        /// <summary>Tronçons enterrés, le périmètre des essais d'étanchéité.</summary>
        public int Troncons;
        /// <summary>Longueur développée enterrée (m).</summary>
        public double LongueurM;
        /// <summary>Ouvrages du réseau.</summary>
        public int Regards;
        /// <summary>Ouvrages où un agent descend : l'essai y demande une habilitation.</summary>
        public int AccesHumain;
        /// <summary>Canalisations examinées.</summary>
        public int Examinees;
    }

    /// <summary>
    /// Les essais de réception : ce que le référentiel n'en dit pas, ce qu'il en tarife, et
    /// le périmètre que le plan peut en donner.
    ///
    /// **Le protocole n'est pas dans les sources, et il ne le sera pas ici.** Les essais de
    /// réception des réseaux d'assainissement relèvent de la **NF EN 1610**, que le
    /// référentiel **nomme** deux fois — cadre normatif de `regles_conception.md` §12 et de
    /// `regles_de_l_art.md` §F — et ne développe jamais. C'est une **norme payante** : ses
    /// pressions d'épreuve, ses durées, ses hauteurs d'eau et ses méthodes à l'air ne sont
    /// pas reproduites ici, et aucune valeur n'en est devinée.
    ///
    /// Conséquence qu'il faut dire en entier : **le plan ne peut même pas compter les
    /// essais**. C'est le protocole qui fixe l'unité d'épreuve — par tronçon, par section
    /// entre regards, par ouvrage —, et sans lui le nombre d'essais n'est pas déductible.
    /// Ce qui reste déductible, c'est le **périmètre** : combien de tronçons, quelle
    /// longueur, combien d'ouvrages, et combien d'entre eux demandent une descente.
    ///
    /// **Ce que le référentiel tarife, en revanche.** Deux essais figurent au bloc
    /// sous-traitants de `prix_base.md`, et le **pénétromètre est précisément le contrôle de
    /// compactage** que `COTATION COMpactage` ne pouvait que nommer :
    ///
    /// | Essai | Prix de revient | Unité |
    /// |---|---|---|
    /// | **carottage** | 732 EUR | **absente** du fichier |
    /// | **pénétromètre** | 1300 EUR | **absente** du fichier |
    ///
    /// Le bloc sous-traitants n'a que deux colonnes — désignation et prix unitaire —, et
    /// contrairement à « Pavage m² » ou « Enrobé m² », ces deux désignations ne portent pas
    /// leur unité dans leur nom. Elles ne se multiplient donc pas : c'est **un prix par
    /// intervention, pour une intervention dont le nombre dépend du protocole absent**.
    ///
    /// **Mais leur prix de devis, lui, se calcule.** Et c'est l'apport de ce passage :
    /// `comprehension_devis_travaux.md` donne la **chaîne d'assemblage complète** du
    /// classeur, et elle s'applique telle quelle à un prix de sous-traitant :
    ///
    ///     prix de devis = ROUNDUP( revient x 1,20 x 1,05 / 0,90 , dizaine )
    ///                              \_ FG ST  \_ aleas  \_ marge
    ///
    /// Soit **1 820 EUR** pour un pénétromètre et **1 030 EUR** pour un carottage. Ce ne
    /// sont pas des estimations : ce sont les coefficients du classeur, appliqués dans son
    /// ordre.
    ///
    /// **Et cela corrige la lecture de deux passages précédents.** `COTATION DEblai` donne
    /// l'évacuation à 110 EUR/m³ et `COTATION REFection` le pavé posé à 155 EUR/m² : ce sont
    /// des **coûts de revient**, pas des prix de devis. La chaîne les majore de moitié
    /// environ — voir <see cref="LectureDesCouts"/>. Les deux passages le disaient
    /// « indicatif » ; ils ne disaient pas de quoi.
    ///
    /// **Une séquence d'ITV existe, mais ailleurs.** Le poste « Chemisage » porte **trois**
    /// inspections télévisées — « ITV validant la technique », « ITV avant chemisage »,
    /// « **ITV de contrôle** » —, la dernière étant bien une réception. Mais le chemisage
    /// est une décision de travaux issue du diagnostic, pas une donnée du plan : ce passage
    /// la nomme sans pouvoir la compter.
    ///
    /// **Ce passage ne dessine rien**, neuvième de suite.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class EssaisRules
    {
        /// <summary>
        /// Le coefficient de frais généraux sur les sous-traitants : **×1,20**
        /// (`comprehension_devis_travaux.md`, étape 5 de l'assemblage).
        /// </summary>
        public const double FgSousTraitant = 1.20;

        /// <summary>
        /// Les aléas globaux : **+5 %** (étape 6, sur FM×FG + Perso×FG + ST×FG).
        /// </summary>
        public const double Aleas = 1.05;

        /// <summary>
        /// La marge : **10 %**, appliquée en division — `C.A. = TOTAL / (1 − 0,10)`
        /// (étape 8). Une marge **sur prix de vente**, non une majoration du revient :
        /// diviser par 0,90 majore de **11,1 %** et non de 10 %, donc un ×1,10
        /// sous-estimerait le prix de **1 %**.
        /// </summary>
        public const double Marge = 0.10;

        /// <summary>Prix de revient du carottage : **732 EUR** (bloc sous-traitants).</summary>
        public const double CarottageEuro = 732.0;

        /// <summary>Prix de revient du pénétromètre : **1300 EUR** (bloc sous-traitants).</summary>
        public const double PenetrometreEuro = 1300.0;

        /// <summary>Le prix de revient d'un essai sous-traité. NaN si inconnu.</summary>
        public static double RevientEuro(EssaiSousTraite essai)
        {
            switch (essai)
            {
                case EssaiSousTraite.Carottage: return CarottageEuro;
                case EssaiSousTraite.Penetrometre: return PenetrometreEuro;
                default: return double.NaN;
            }
        }

        /// <summary>Le nom d'un essai sous-traité.</summary>
        public static string NomEssai(EssaiSousTraite essai)
        {
            switch (essai)
            {
                case EssaiSousTraite.Carottage: return "carottage";
                case EssaiSousTraite.Penetrometre:
                    return "penetrometre (controle de compactage)";
                default: return null;
            }
        }

        /// <summary>
        /// Le prix de devis d'un prix de revient de sous-traitant, par la chaîne du
        /// classeur : FG sous-traitant, aléas, marge, puis arrondi **au-dessus à la
        /// dizaine**.
        ///
        /// L'arrondi suit les **mots** du référentiel — « arrondi à la dizaine » — et non
        /// l'argument qu'il écrit dans la formule, `ROUNDUP(..., −10)` : les deux ne
        /// s'accordent pas, Excel arrondissant à la dizaine avec −1. Le désaccord est
        /// signalé dans <see cref="ChaineAssemblage"/> plutôt que tranché en silence, et
        /// c'est l'intention écrite en clair qui est suivie.
        ///
        /// NaN si le revient est inconnu.
        /// </summary>
        public static double PrixDevisEuro(double revientEuro)
        {
            if (double.IsNaN(revientEuro) || double.IsInfinity(revientEuro)
                || revientEuro < 0)
                return double.NaN;
            double brut = revientEuro * FgSousTraitant * Aleas / (1.0 - Marge);
            return Math.Ceiling(brut / 10.0 - Eps) * 10.0;
        }

        /// <summary>
        /// Le facteur global de la chaîne, avant arrondi : ce par quoi un prix de revient
        /// de sous-traitant est multiplié pour devenir un prix de devis.
        /// </summary>
        public static double FacteurChaine()
        {
            return FgSousTraitant * Aleas / (1.0 - Marge);
        }

        /// <summary>
        /// Le refus, dit d'emblée : le protocole n'est pas dans les sources, et le nombre
        /// d'essais n'en découle donc pas.
        /// </summary>
        public const string ProtocoleNonSpecifie =
            "LE PROTOCOLE DES ESSAIS DE RECEPTION N'EST PAS DANS LES SOURCES. Il releve de"
            + " la NF EN 1610, que le referentiel NOMME deux fois -- cadre normatif de"
            + " regles_conception.md S12 et de regles_de_l_art.md SF -- et ne developpe"
            + " JAMAIS. C'est une norme PAYANTE : ses pressions d'epreuve, ses durees, ses"
            + " hauteurs d'eau et ses methodes a l'air ne sont pas reproduites ici, et"
            + " aucune valeur n'en est devinee. Consequence a dire en entier : le plan ne"
            + " peut meme pas COMPTER les essais, car c'est le protocole qui fixe l'unite"
            + " d'epreuve -- par troncon, par section entre regards, par ouvrage. Ce qui"
            + " reste deductible, c'est le PERIMETRE.";

        /// <summary>
        /// Ce que le référentiel tarife, et pourquoi ces prix ne se multiplient pas.
        /// </summary>
        public const string DeuxEssaisTarifes =
            "DEUX ESSAIS SONT TARIFES au bloc sous-traitants de prix_base.md -- carottage"
            + " 732 EUR, PENETROMETRE 1300 EUR --, et le penetrometre est precisement le"
            + " CONTROLE DE COMPACTAGE que COTATION COMpactage ne pouvait que nommer. Mais"
            + " ce bloc n'a que deux colonnes, designation et prix unitaire, et"
            + " contrairement a « Pavage m2 » ou « Enrobe m2 », ces deux designations ne"
            + " portent PAS leur unite dans leur nom. Elles ne se multiplient donc pas :"
            + " c'est un prix PAR INTERVENTION, pour une intervention dont le nombre depend"
            + " du protocole absent.";

        /// <summary>
        /// La chaîne d'assemblage du classeur, et le désaccord qu'elle porte.
        /// </summary>
        public const string ChaineAssemblage =
            "LA CHAINE D'ASSEMBLAGE, elle, est donnee en entier"
            + " (comprehension_devis_travaux.md) : fourniture + 5 % de petites fournitures,"
            + " materiel + 5 % de divers, FM x 1,25 de frais generaux, personnel + 5 %"
            + " d'aleas puis x 1,30 en enterre (1,25 en elevation), SOUS-TRAITANTS x 1,20,"
            + " aleas global + 5 %, et marge de 10 % appliquee EN DIVISION --"
            + " « C.A. = TOTAL / (1 - 0,10) », arrondi a la dizaine. Une marge sur PRIX DE"
            + " VENTE, non une majoration du revient : diviser par 0,90 majore de"
            + " 11,1 % et non de 10 %, donc un x 1,10"
            + " sous-estimerait le prix de 1 %. DESACCORD SIGNALE : le referentiel"
            + " ecrit"
            + " « arrondi a la dizaine » en clair et « ROUNDUP(..., -10) » dans la formule,"
            + " alors qu'Excel arrondit a la dizaine avec -1. C'est l'intention ecrite en"
            + " clair qui est suivie ici, et le desaccord est dit plutot que tranche en"
            + " silence.";

        /// <summary>
        /// Comment lire les coûts donnés par les passages précédents — une correction.
        /// </summary>
        public const string LectureDesCouts =
            "A CORRIGER DANS LA LECTURE DE DEUX PASSAGES. COTATION DEblai donne l'evacuation"
            + " a 110 EUR/m3 et COTATION REFection le pave pose a 155 EUR/m2 : ce sont des"
            + " COUTS DE REVIENT, pas des prix de devis. Les deux passages le disaient"
            + " « indicatif » ; ils ne disaient pas DE QUOI. La chaine du classeur les"
            + " majore : un prix de sous-traitant est multiplie par 1,40 avant arrondi"
            + " (1,20 x 1,05 / 0,90), une fourniture passe par 1,25 au lieu de 1,20. Pour le"
            + " pave, dont la matiere est une fourniture et la pose une sous-traitance, cela"
            + " donne environ 223 EUR/m2 au devis contre 155 de revient -- 44 % d'ecart. Les"
            + " chiffres de revient restent justes ; c'est leur etiquette qui manquait.";

        /// <summary>
        /// La séquence d'ITV du poste chemisage : nommée, non comptable depuis le plan.
        /// </summary>
        public const string SequenceITVChemisage =
            "UNE SEQUENCE D'ITV EXISTE, MAIS AILLEURS. Le poste « Chemisage » porte TROIS"
            + " inspections televisees -- « Inspection televisee validant la technique »,"
            + " « ITV avant chemisage » et « ITV DE CONTROLE » --, et la derniere est bien"
            + " une reception. Mais le chemisage est une decision de travaux issue du"
            + " diagnostic, pas une donnee du plan : ce passage la nomme sans pouvoir la"
            + " compter. Le metre du chemisage se fait par TIR, saisi par diametre dans la"
            + " feuille coutChemis.";

        /// <summary>
        /// Le nota météo du chemisage, dont la source est elle-même tronquée.
        /// </summary>
        public const string MeteoTronquee =
            "LA SOURCE EST TRONQUEE SUR UN POINT, et cela se signale : le nota meteo du"
            + " chemisage interdit l'intervention par pluie et hors plage de temperature,"
            + " mais le referentiel l'ecrit « T < 5 degres ou > ... degres » -- avec des"
            + " points de suspension A LA PLACE DE LA BORNE HAUTE. La borne basse est donc"
            + " connue, la haute ne l'est pas, et il n'y a rien a deviner : c'est la fiche"
            + " du produit de chemisage qui la porte.";

        /// <summary>
        /// Le périmètre des essais, que le plan peut donner. Null quand il n'y a rien.
        /// </summary>
        public static string Perimetre(BilanEssais b)
        {
            if (b == null || b.Troncons <= 0) return null;

            string t = "PERIMETRE DES ESSAIS, ce que le plan sait : "
                     + Compte(b.Troncons, "troncon enterre", "troncons enterres");
            if (!double.IsNaN(b.LongueurM) && b.LongueurM > 0)
                t += " sur " + Nombre(b.LongueurM) + " m developpes";
            t += ", " + Compte(b.Regards, "ouvrage", "ouvrages");
            if (b.AccesHumain > 0)
            {
                t += " dont " + b.AccesHumain.ToString(CultureInfo.InvariantCulture)
                   + " a descente humaine (CATEC, voir COTATION CHantier)";
            }
            return t + ". Le NOMBRE d'essais, lui, depend du protocole : il n'est pas"
                 + " deductible du plan.";
        }

        /// <summary>
        /// Une ligne de tarif pour un essai, du revient au devis.
        /// </summary>
        public static string Ligne(EssaiSousTraite essai)
        {
            double revient = RevientEuro(essai);
            if (double.IsNaN(revient)) return null;
            double devis = PrixDevisEuro(revient);

            string t = NomEssai(essai) + " " + Separateur + " " + Nombre(revient)
                     + " EUR de revient";
            if (!double.IsNaN(devis))
                t += " " + Separateur + " " + Nombre(devis) + " EUR au devis";
            return t + " (unite absente du fichier : prix PAR INTERVENTION)";
        }

        /// <summary>Le bilan en clair.</summary>
        public static string Bilan(BilanEssais b)
        {
            if (b == null) return null;
            if (b.Examinees == 0)
                return "Rien a relever : aucune canalisation du reseau.";
            if (b.Troncons == 0)
            {
                return "Aucun troncon enterre : les essais d'etancheite d'un reseau"
                     + " enterre n'ont pas d'objet ici.";
            }
            return Compte(b.Troncons, "troncon a eprouver", "troncons a eprouver")
                 + " " + Separateur + " " + Compte(b.Regards, "ouvrage", "ouvrages");
        }

        /// <summary>Ce que ce passage ne dit pas.</summary>
        public const string HorsControle =
            "Hors de portee. Outre le protocole lui-meme : le nombre d'essais, les criteres"
            + " de reussite, les suites d'un essai manque, la nature du fluide d'epreuve, le"
            + " materiel, et qui les realise. Le carottage et le penetrometre sont"
            + " sous-traites, donc leur mise en oeuvre est hors du champ d'AROD. Ce passage"
            + " dit SUR QUOI les essais porteront et CE QU'ILS COUTENT a l'intervention ; il"
            + " ne dit ni combien ni comment.";

        /// <summary>Pourquoi ce passage ne dessine rien.</summary>
        public const string PourquoiAucunDessin =
            "Ce passage ne DESSINE rien, neuvieme de suite : un perimetre d'essais est deja"
            + " le reseau entier, que le plan montre, et un prix n'est pas une cote.";

        /// <summary>Le séparateur des cotes du plan : le point médian du gabarit.</summary>
        private const string Separateur = "·";

        private const double Eps = 1e-9;

        private static string Nombre(double v)
        {
            double a = Math.Round(v, 2);
            if (a == 0.0) a = 0.0;
            return a.ToString("0.00", CultureInfo.InvariantCulture);
        }

        private static string Compte(int n, string singulier, string pluriel)
        {
            return n.ToString(CultureInfo.InvariantCulture) + " " + (n > 1 ? pluriel : singulier);
        }
    }
}
