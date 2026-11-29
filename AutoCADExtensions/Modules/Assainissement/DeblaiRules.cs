using System;
using System.Collections.Generic;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Ce que le plan permet de dire de l'évacuation des déblais.</summary>
    public enum VerdictDeblai
    {
        /// <summary>Canalisation en élévation : pas de terrassement, pas de déblai.</summary>
        SansObjet,
        /// <summary>Largeur ou profondeur inconnues : rien à évacuer qu'on sache compter.</summary>
        Indeterminee,
        /// <summary>Le déblai est calculé.</summary>
        Calcule
    }

    /// <summary>Ce qu'un passage de relevé d'évacuation a trouvé et fait.</summary>
    public sealed class BilanDeblai
    {
        /// <summary>Canalisations dont le déblai est relevé.</summary>
        public int Relevees;
        /// <summary>Canalisations en élévation.</summary>
        public int SansObjet;
        /// <summary>Déblais non calculables.</summary>
        public int Indeterminees;
        /// <summary>Canalisations examinées.</summary>
        public int Examinees;
        /// <summary>Volume terrassé total, en place (m³).</summary>
        public double TerrasseM3;
        /// <summary>Longueur développée totale terrassée (m).</summary>
        public double LongueurM;
    }

    /// <summary>
    /// L'évacuation des déblais : le volume en place, le volume foisonné, les bennes, la
    /// quantité du devis — et, pour une fois, un prix.
    ///
    /// **Deux corrections d'abord**, parce que ce dépouillement en impose deux.
    ///
    /// 1. `COTATION REMblai` disait ne pas savoir si les déblais sont réutilisables. La
    ///    **prescription** ne le dit toujours pas — mais le **devis AROD**, lui, tranche :
    ///    la ligne du bordereau est « Terrassement manuel en tranchée, y compris coltinage
    ///    et **évacuation en décharge publique** — m3 », et sa quantité est le volume
    ///    terrassé **entier** majoré de 1,1 (`comprehension_devis_travaux.md` : `D =
    ///    ROUND(CoutX!N7 * 1.1, 0)`). Le devis AROD **n'assume donc aucun réemploi** : tout
    ///    sort, et le matériau de remblai est d'apport. Ce n'est pas une règle de l'art,
    ///    c'est une pratique de chiffrage — mais c'en est une, et elle répond à la
    ///    question.
    /// 2. `COTATION COMpactage` affirmait qu'aucune géométrie ne donne un nombre de jours.
    ///    C'était trop fort : le référentiel donne une **cadence de terrassement enterré de
    ///    3 m/jour** (`nb jours = L/3`). Les jours de **terrassement** se déduisent donc de
    ///    la longueur. Ce qui reste hors sources, c'est de savoir si le matériel de
    ///    compactage est loué sur cette même durée.
    ///
    /// **Trois volumes, parce qu'il y a trois questions.** C'est le cœur de ce passage, et
    /// les confondre serait l'erreur à ne pas faire :
    ///
    /// | Volume | Formule | À quoi il sert |
    /// |---|---|---|
    /// | **terrassé** (en place) | largeur × profondeur × longueur développée | la géométrie de la fouille |
    /// | **foisonné** | terrassé × **1,4** | ce qu'il faut transporter : la terre remuée gonfle |
    /// | **quantité du devis** | `ROUND(terrassé × 1,1)` | ce qui est facturé |
    ///
    /// Le **1,4** est physique (`comprehension_devis_travaux.md` : « volume foisonné =
    /// volume terrassé × 1,4 » ; `guide_etude_base.md` : `B8` = 1,4). Le **1,1** est
    /// commercial — une majoration de devis, pas un coefficient de sol. Les employer l'un
    /// pour l'autre donnerait un écart de **27 %** sur la facture ou de 21 % sur les
    /// bennes.
    ///
    /// **Une ambiguïté de la source, signalée et non masquée.** Le référentiel écrit
    /// `nb benne = ROUNDUP(vol/6,0)` en utilisant le **même symbole `vol`** que dans
    /// `Vol foisonné = Vol × 1,4`. Lequel des deux ? Physiquement, ce ne peut être que le
    /// **foisonné** : une benne transporte de la terre remuée, pas de la terre en place.
    /// C'est donc le foisonné qui est retenu, et la raison est dite — mais le classeur
    /// `_ETUDE BASE` mérite d'être vérifié sur ce point, d'autant que
    /// `guide_etude_base.md` signale déjà des `#REF!` et une **formule cassée** dans le
    /// bloc « Vol terre foisonnée ».
    ///
    /// **La largeur : celle du Tableau 11, pas celle du classeur.** Le classeur saisit une
    /// largeur typique de **0,5 m**, que le Tableau 11 contredit — il donne Dext + 500 mm
    /// au minimum, soit 0,70 m pour un Dext 200. Et c'est le référentiel lui-même qui
    /// arbitre : son « repère pratique de pré-métré » est à **recaler impérativement sur le
    /// Tableau 11** (`regles_conception.md` §4). Le volume calculé ici est donc **plus
    /// grand** que celui du classeur, et c'est voulu.
    ///
    /// **Et un prix, enfin.** `prix_base.md` donne « Gravat (raboni) | **m3** | 110 », avec
    /// une unité nette, et le `SKILL.md` d'AROD en fait explicitement sa ligne
    /// d'évacuation. Après trois refus de chiffrer — grillage sans unité, enrobage sans
    /// matériau, compactage sans durée —, celui-ci se calcule. Avec la réserve que le
    /// référentiel y attache lui-même : « **Estimation seulement**, le chiffrage de
    /// RÉFÉRENCE reste le classeur `_ETUDE BASE` ».
    ///
    /// **Ce passage ne dessine rien**, cinquième de suite : un volume de déblai est une
    /// quantité de métré.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class DeblaiRules
    {
        /// <summary>
        /// Le coefficient de foisonnement de la terre : **1,4**.
        ///
        /// Source : classeur AROD — `comprehension_devis_travaux.md` (« volume foisonné =
        /// volume terrassé × 1,4 ») et `guide_etude_base.md` (`B8` = 1,4). Coefficient
        /// **physique** : la terre remuée occupe plus de place que la terre en place.
        /// </summary>
        public const double Foisonnement = 1.4;

        /// <summary>
        /// Le volume d'une benne : **6 m³** (`comprehension_devis_travaux.md`,
        /// `guide_etude_base.md` : base 6 m³).
        /// </summary>
        public const double VolumeBenneM3 = 6.0;

        /// <summary>
        /// La majoration du terrassement dans le devis : **×1,1**
        /// (`D = ROUND(CoutX!N7 * 1.1, 0)`).
        ///
        /// Coefficient **commercial**, à ne pas confondre avec le
        /// <see cref="Foisonnement"/>, qui est physique.
        /// </summary>
        public const double MajorationDevis = 1.1;

        /// <summary>
        /// Le prix d'évacuation : **110 EUR/m³**, ligne « Gravat (raboni) | m3 | 110 » de
        /// `prix_base.md`, que le `SKILL.md` d'AROD désigne comme sa ligne d'évacuation.
        ///
        /// La ligne « Benne Gravat 6m3 | 250 | 300 » n'est **pas** employée : sa colonne
        /// « Unité » porte `250`, et `prix_base.md` avertit lui-même que cette colonne
        /// « reprend telle quelle l'indication du classeur (parfois … une référence de
        /// benne) ». Un prix dont on ne sait pas l'unité ne se multiplie pas.
        /// </summary>
        public const double PrixGravatEuroM3 = 110.0;

        /// <summary>
        /// La cadence de terrassement enterré : **3 m/jour** (`nb jours = L/3`).
        /// </summary>
        public const double CadenceTerrassementMJour = 3.0;

        /// <summary>
        /// Le volume terrassé, en place et en m³ : largeur × profondeur × longueur
        /// développée.
        ///
        /// Délégué à <see cref="RemblaiRules.DeblaiM3"/> : le déblai y était déjà défini,
        /// et une seconde définition serait une occasion de divergence. Un témoin au banc
        /// prouve que les deux passages rendent le même nombre.
        /// </summary>
        public static double TerrasseM3(double largeurM, double profondeurFouilleM,
                                        double longueurM)
        {
            return RemblaiRules.DeblaiM3(largeurM, profondeurFouilleM, longueurM);
        }

        /// <summary>
        /// Le volume foisonné, en m³ : le terrassé multiplié par
        /// <see cref="Foisonnement"/>. NaN si le terrassé est inconnu.
        /// </summary>
        public static double FoisonneM3(double terrasseM3)
        {
            if (double.IsNaN(terrasseM3) || double.IsInfinity(terrasseM3)
                || terrasseM3 < 0)
                return double.NaN;
            return terrasseM3 * Foisonnement;
        }

        /// <summary>
        /// Le nombre de bennes pour un volume donné : arrondi **au-dessus**, une benne
        /// étant indivisible (`ROUNDUP(vol/6,0)`).
        ///
        /// Le volume attendu est le **foisonné** — voir la discussion d'ambiguïté dans
        /// <see cref="AmbiguiteBenne"/>. Rend zéro quand il n'y a rien à évacuer, hauteur
        /// inconnue comprise : c'est <see cref="Juger"/> qui distingue les deux.
        /// </summary>
        public static int Bennes(double volumeM3)
        {
            if (double.IsNaN(volumeM3) || double.IsInfinity(volumeM3)) return 0;
            if (volumeM3 <= Eps) return 0;
            return (int)Math.Ceiling(volumeM3 / VolumeBenneM3 - Eps);
        }

        /// <summary>
        /// La quantité portée au devis, en m³ : `ROUND(terrassé × 1,1, 0)`.
        ///
        /// L'arrondi est celui d'Excel — **au plus loin de zéro** à la demie — et non
        /// l'arrondi **au pair** que .NET applique par défaut. Ce n'est pas une subtilité
        /// gratuite : sur 15 m³ terrassés, le produit vaut 16,5, et Excel porte **17** au
        /// devis là où `Math.Round` sans option en porterait **16**. Un mètre cube
        /// d'écart sur une ligne facturée, pour un défaut de réglage. NaN si le terrassé
        /// est inconnu.
        /// </summary>
        public static double QuantiteDevisM3(double terrasseM3)
        {
            if (double.IsNaN(terrasseM3) || double.IsInfinity(terrasseM3)
                || terrasseM3 < 0)
                return double.NaN;
            return Math.Round(terrasseM3 * MajorationDevis, 0,
                              MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// Le coût indicatif d'évacuation, en euros : la quantité du devis au prix du
        /// gravat.
        ///
        /// **Indicatif** : le référentiel attache lui-même cette réserve à son estimation
        /// bottom-up — voir <see cref="PrixEtReserve"/>. NaN si la quantité est inconnue.
        /// </summary>
        public static double CoutIndicatifEuro(double quantiteDevisM3)
        {
            if (double.IsNaN(quantiteDevisM3) || double.IsInfinity(quantiteDevisM3)
                || quantiteDevisM3 < 0)
                return double.NaN;
            return quantiteDevisM3 * PrixGravatEuroM3;
        }

        /// <summary>
        /// Les jours de terrassement, à la cadence de 3 m/jour : la longueur divisée par
        /// la cadence.
        ///
        /// Le classeur ne l'arrondit pas (`C23 = C3/C22`), donc on ne l'arrondit pas non
        /// plus. NaN si la longueur est inconnue.
        /// </summary>
        public static double JoursTerrassement(double longueurM)
        {
            if (double.IsNaN(longueurM) || double.IsInfinity(longueurM) || longueurM < 0)
                return double.NaN;
            return longueurM / CadenceTerrassementMJour;
        }

        /// <summary>Le verdict.</summary>
        public static VerdictDeblai Juger(double terrasseM3, bool enterree)
        {
            if (!enterree) return VerdictDeblai.SansObjet;
            if (double.IsNaN(terrasseM3) || double.IsInfinity(terrasseM3)
                || terrasseM3 <= Eps)
                return VerdictDeblai.Indeterminee;
            return VerdictDeblai.Calcule;
        }

        /// <summary>
        /// Une ligne de relevé, pour la console. Rend null quand il n'y a rien à relever.
        /// </summary>
        public static string Ligne(string repere, double terrasseM3, double foisonneM3,
                                   int bennes, VerdictDeblai verdict)
        {
            if (verdict != VerdictDeblai.Calcule) return null;

            string r = (repere ?? string.Empty).Trim();
            string t = (r.Length == 0 ? "" : r + " " + Separateur + " ")
                     + Nombre(terrasseM3) + " m3 en place";

            if (!double.IsNaN(foisonneM3))
                t += ", " + Nombre(foisonneM3) + " m3 foisonnes";
            if (bennes > 0)
                t += " " + Separateur + " " + Compte(bennes, "benne", "bennes");
            return t;
        }

        /// <summary>Ce que le verdict signifie, en clair. Null quand il se suffit.</summary>
        public static string Explication(VerdictDeblai verdict)
        {
            switch (verdict)
            {
                case VerdictDeblai.Indeterminee:
                    return "Largeur ou profondeur inconnues : le volume terrasse ne se"
                         + " calcule pas, donc ni le foisonne, ni les bennes, ni le cout."
                         + " FILEAU cale les profondeurs, CANALMODIF enregistre les"
                         + " diametres -- la largeur vient du Tableau 11, donc des deux.";
                case VerdictDeblai.SansObjet:
                    return "Canalisation en elevation : pas de terrassement, donc pas de"
                         + " deblai a evacuer.";
                default:
                    return null;
            }
        }

        /// <summary>Libellé court d'un verdict, pour un relevé en console.</summary>
        public static string NomVerdict(VerdictDeblai verdict)
        {
            switch (verdict)
            {
                case VerdictDeblai.Calcule: return "deblai releve";
                case VerdictDeblai.Indeterminee: return "deblai incalculable";
                case VerdictDeblai.SansObjet: return "en elevation (sans objet)";
                default: return null;
            }
        }

        /// <summary>Les trois volumes, et pourquoi il y en a trois.</summary>
        public const string TroisVolumes =
            "TROIS VOLUMES, parce qu'il y a trois questions, et les confondre est l'erreur"
            + " a ne pas faire. Le TERRASSE (largeur x profondeur x longueur developpee) est"
            + " la geometrie de la fouille. Le FOISONNE (terrasse x 1,4) est ce qu'il faut"
            + " transporter : la terre remuee gonfle -- coefficient PHYSIQUE. La QUANTITE DU"
            + " DEVIS (ROUND(terrasse x 1,1)) est ce qui est facture -- majoration"
            + " COMMERCIALE. Employer l'un pour l'autre donnerait 27 % d'ecart sur la"
            + " facture, ou 21 % sur les bennes.";

        /// <summary>L'ambiguïté de la source sur le volume des bennes, signalée.</summary>
        public const string AmbiguiteBenne =
            "AMBIGUITE DE LA SOURCE, signalee et non masquee : le referentiel ecrit"
            + " « nb benne = ROUNDUP(vol/6,0) » avec le MEME symbole « vol » que dans"
            + " « Vol foisonne = Vol x 1,4 ». Lequel des deux ? Physiquement ce ne peut etre"
            + " que le FOISONNE -- une benne transporte de la terre remuee, pas de la terre"
            + " en place -- et c'est celui qui est retenu ici. Mais le classeur _ETUDE BASE"
            + " merite verification sur ce point, d'autant que guide_etude_base.md signale"
            + " deja des #REF! et une FORMULE CASSEE dans le bloc « Vol terre foisonnee ».";

        /// <summary>
        /// Ce que le devis AROD assume du réemploi — et qui corrige `COTATION REMblai`.
        /// </summary>
        public const string PasDeReemploi =
            "REEMPLOI : la prescription ne dit pas si les deblais sont reutilisables, et"
            + " COTATION REMblai s'arretait la. Le DEVIS AROD, lui, tranche : sa ligne est"
            + " « Terrassement manuel en tranchee, y compris coltinage et EVACUATION EN"
            + " DECHARGE PUBLIQUE -- m3 », et sa quantite est le volume terrasse ENTIER"
            + " majore de 1,1. Le devis AROD n'assume donc AUCUN REEMPLOI : tout sort, et le"
            + " materiau de remblai est d'apport. Ce n'est pas une regle de l'art, c'est une"
            + " pratique de chiffrage -- mais c'en est une, et elle repond a la question.";

        /// <summary>La largeur retenue, et pourquoi ce n'est pas celle du classeur.</summary>
        public const string LargeurRetenue =
            "LA LARGEUR EST CELLE DU TABLEAU 11, pas celle du classeur. Le classeur saisit"
            + " une largeur typique de 0,5 m, que le Tableau 11 contredit : il donne"
            + " Dext + 500 mm au minimum, soit 0,70 m pour un Dext 200. Et c'est le"
            + " referentiel qui arbitre, pas moi : son « repere pratique de pre-metre » est"
            + " a RECALER IMPERATIVEMENT sur le Tableau 11 (regles_conception.md S4). Le"
            + " volume calcule ici est donc PLUS GRAND que celui du classeur, et c'est"
            + " voulu.";

        /// <summary>Le prix, et la réserve que le référentiel y attache lui-même.</summary>
        public const string PrixEtReserve =
            "UN PRIX, ENFIN. prix_base.md donne « Gravat (raboni) | m3 | 110 » avec une"
            + " unite nette, et le SKILL.md d'AROD en fait explicitement sa ligne"
            + " d'evacuation. Apres trois refus de chiffrer -- grillage sans unite, enrobage"
            + " sans materiau, compactage sans duree --, celui-ci se calcule. Avec la"
            + " reserve que le referentiel y attache LUI-MEME : « Estimation seulement, le"
            + " chiffrage de REFERENCE reste le classeur _ETUDE BASE ». A completer : ces"
            + " 110 EUR/m3 sont un COUT DE REVIENT, pas un prix de devis -- la chaine"
            + " d'assemblage du classeur (frais generaux, aleas, marge en division) les"
            + " majore, et COTATION ESSais la donne en entier. La ligne « Benne"
            + " Gravat 6m3 | 250 | 300 » n'est PAS employee : sa colonne « Unite » porte"
            + " 250, et le fichier avertit qu'elle reprend telle quelle l'indication du"
            + " classeur, parfois une reference de benne. Un prix dont on ne sait pas"
            + " l'unite ne se multiplie pas.";

        /// <summary>Les jours, et la correction qu'ils imposent à `COTATION COMpactage`.</summary>
        public const string LesJours =
            "LES JOURS SE DEDUISENT, et cela corrige COTATION COMpactage, qui affirmait"
            + " qu'aucune geometrie ne donne un nombre de jours. C'etait trop fort : le"
            + " referentiel donne une cadence de terrassement enterre de 3 m/jour"
            + " (nb jours = L/3). Les jours de TERRASSEMENT se deduisent donc de la"
            + " longueur. Ce qui reste hors sources, c'est de savoir si le materiel de"
            + " compactage est loue sur cette meme duree.";

        /// <summary>
        /// Une divergence trouvée en lisant le métré, hors du champ de ce passage mais
        /// signalée parce qu'elle touche la sécurité.
        /// </summary>
        public const string DivergenceBoisage =
            "TROUVE EN CHEMIN, hors du champ de ce passage et signale parce que cela touche"
            + " la securite : le classeur AROD declenche le BOISAGE si « prof > 1,4 m »,"
            + " alors que le decret du 8/1/1965 art. 66 -- que COTATION Tranchee applique --"
            + " impose le blindage des 1,30 m. Entre 1,30 et 1,40 m, le classeur ne"
            + " declenche donc PAS ce que la reglementation exige. Le decret prime ; c'est le"
            + " classeur qui doit etre recale, et COTATION Tranchee reste sur 1,30 m.";

        /// <summary>Ce que le référentiel ne permet pas de dire de l'évacuation.</summary>
        public const string HorsControle =
            "Hors de portee. La NATURE du sol evacue (inerte, pollue, amiante) n'est pas"
            + " dans les sources, et elle change la filiere comme le prix. La distance a la"
            + " decharge, le nombre de rotations et la part eventuellement reutilisable sur"
            + " site non plus -- le devis AROD tranche la derniere en n'assumant aucun"
            + " reemploi, mais c'est un choix de chiffrage, pas une mesure. Ce passage dit"
            + " COMBIEN sort ; il ne dit pas OU cela va.";

        /// <summary>Pourquoi ce passage ne dessine rien.</summary>
        public const string PourquoiAucunDessin =
            "Ce passage ne DESSINE rien, cinquieme de suite : un volume de deblai, un nombre"
            + " de bennes et un cout sont des quantites de metre, elles vont en console. Les"
            + " passages de mise en oeuvre RAPPORTENT ; ils ne redessinent pas ce qui est"
            + " deja sur le plan.";

        /// <summary>Les totaux, dits en clair. Rend null quand il n'y a rien à fournir.</summary>
        public static string Total(double terrasseM3, double longueurM)
        {
            if (double.IsNaN(terrasseM3) || double.IsInfinity(terrasseM3)
                || terrasseM3 <= Eps)
                return null;

            double foisonne = FoisonneM3(terrasseM3);
            double devis = QuantiteDevisM3(terrasseM3);
            double cout = CoutIndicatifEuro(devis);
            int bennes = Bennes(foisonne);

            string t = Nombre(terrasseM3) + " m3 terrasses en place, "
                     + Nombre(foisonne) + " m3 foisonnes (x "
                     + Seuil(Foisonnement) + "), "
                     + Compte(bennes, "benne de", "bennes de") + " "
                     + Seuil(VolumeBenneM3) + " m3.";

            if (!double.IsNaN(devis))
            {
                t += " Au devis : " + Nombre(devis) + " m3 (terrasse x "
                   + Seuil(MajorationDevis) + ", arrondi)";
                if (!double.IsNaN(cout))
                    t += ", soit " + Nombre(cout) + " EUR indicatifs a "
                       + Seuil(PrixGravatEuroM3) + " EUR/m3";
                t += ".";
            }

            double jours = JoursTerrassement(longueurM);
            if (!double.IsNaN(jours) && jours > 0)
            {
                t += " Terrassement : " + Nombre(jours) + " jours a "
                   + Seuil(CadenceTerrassementMJour) + " m/jour.";
            }
            return t;
        }

        /// <summary>Le bilan en clair. Ne mentionne que ce qui est arrivé.</summary>
        public static string Bilan(BilanDeblai b)
        {
            if (b == null) return null;

            List<string> parts = new List<string>();
            if (b.Relevees > 0)
                parts.Add(Compte(b.Relevees, "deblai releve", "deblais releves"));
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
                return "Aucune canalisation raccordee a deux ouvrages : le volume terrasse"
                     + " se calcule sur la largeur du Tableau 11 et la profondeur de"
                     + " fouille, donc sur le reseau. Verifier le raccordement des traces.";
            }
            if (enterrees == 0)
            {
                return "Toutes les canalisations de ce plan sont en elevation : il n'y a"
                     + " pas de deblai a evacuer.";
            }
            return "Aucun deblai calculable : il manque les diametres, les profondeurs, ou"
                 + " les deux. FILEAU cale les profondeurs, CANALMODIF enregistre les"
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
