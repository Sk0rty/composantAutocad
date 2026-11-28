using System;
using System.Collections.Generic;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Ce que le plan permet de dire du remblai proprement dit.</summary>
    public enum VerdictRemblai
    {
        /// <summary>Canalisation en élévation : pas de tranchée, pas de remblai.</summary>
        SansObjet,
        /// <summary>Profondeur ou diamètre inconnus : rien à calculer.</summary>
        Indeterminee,
        /// <summary>La zone d'enrobage affleure : il n'y a rien à remblayer au-dessus.</summary>
        PasDeRemblai,
        /// <summary>Le remblai est calculé.</summary>
        Calcule
    }

    /// <summary>Ce qu'un passage de relevé de remblai a trouvé et fait.</summary>
    public sealed class BilanRemblai
    {
        /// <summary>Canalisations dont le remblai est relevé.</summary>
        public int Relevees;
        /// <summary>Canalisations sans remblai au-dessus de l'enrobage.</summary>
        public int SansRemblai;
        /// <summary>Canalisations dont le remblai est trop mince pour porter le grillage.</summary>
        public int SansGrillage;
        /// <summary>Canalisations en élévation.</summary>
        public int SansObjet;
        /// <summary>Remblais non calculables.</summary>
        public int Indeterminees;
        /// <summary>Canalisations examinées.</summary>
        public int Examinees;
        /// <summary>Volume total de remblai proprement dit (m³).</summary>
        public double VolumeM3;
        /// <summary>Volume total de déblai, toute la fouille (m³).</summary>
        public double DeblaiM3;
    }

    /// <summary>
    /// Le remblai proprement dit : ce qui comble la tranchée **au-dessus** de la zone
    /// d'enrobage, jusqu'au terrain.
    ///
    /// **Où il commence.** `regles_conception.md` §5, qui cite F70-I §5.1.2.2.2 et le
    /// fascicule 70 simplifié p. 56 : « lit de pose → assise → remblai latéral → remblai
    /// initial = zone d'enrobage ; **puis remblai proprement dit** ». Le remblai initial
    /// tient ses 0,15 m au-dessus de la génératrice supérieure (F70-I p. 72) : le remblai
    /// proprement dit part donc de là et monte au terrain.
    ///
    ///     hauteur de remblai = couverture - remblai initial = couverture - 0,15 m
    ///
    /// **Il complète exactement l'enrobage.** C'est la vérification qui donne confiance
    /// au calcul, et elle tombe juste :
    ///
    ///     enrobage          = lit + Dext + 0,15
    ///     remblai           = couverture - 0,15 = (Fe - Dext) - 0,15
    ///     enrobage+remblai  = lit + Fe = profondeur de fouille
    ///
    /// Les deux zones **pavent** la tranchée, sans trou ni recouvrement. Ce n'est pas une
    /// coïncidence : ce sont les deux seules zones du F70-I, et la fouille n'a pas de
    /// troisième étage. Le banc en fait un témoin, parce qu'une erreur de 0,15 m dans un
    /// sens ou dans l'autre serait invisible sur chaque calcul pris séparément.
    ///
    /// **Le volume ne retire pas le tuyau.** Contrairement à
    /// <see cref="EnrobageRules.SectionM2"/>, qui soustrait la section de la conduite
    /// parce qu'elle occupe la place : ici le tuyau est **entièrement en dessous** — il
    /// est dans l'enrobage. Section pleine, donc : largeur × hauteur × longueur
    /// développée.
    ///
    /// **Où passe le grillage avertisseur.** Il est posé à 0,30 m au-dessus de la
    /// génératrice supérieure (F70-I §6.8.3.3 p. 133), le remblai initial en occupe 0,15 :
    /// le grillage est donc **dans ce remblai**, à **0,15 m au-dessus de sa base** — une
    /// hauteur qui ne dépend pas de la profondeur de la conduite, puisque les deux
    /// constantes sont fixes. C'est aussi la raison d'être du grillage : il est la
    /// première chose qu'un terrassier rencontre après le remblai courant, avant d'avoir
    /// atteint quoi que ce soit de fragile. Si la couverture descend sous 0,30 m, le
    /// remblai n'a plus l'épaisseur de l'accueillir — `COTATION Grillage` le dit déjà.
    ///
    /// **Le compactage est nommé, pas contrôlé.** Le référentiel (§5, citant F70 simpl.
    /// p. 55–62 et F70-I tableaux 6–7) demande un remblayage « par couches successives,
    /// objectif de densification fixé au **CCTP** », un compactage qui « ne doit pas
    /// endommager le tuyau », et recommande le **retrait du blindage par couche AVANT
    /// compactage**. Aucune de ces trois exigences n'est une grandeur du plan : l'objectif
    /// de densification est renvoyé au marché, l'épaisseur des couches n'est pas chiffrée
    /// dans les sources dépouillées, et le mode de retrait est une méthode de chantier.
    /// Elles sont donc **rappelées** à chaque passage, et la troisième est rapprochée du
    /// constat de `COTATION Tranchee` : là où le blindage est obligatoire, c'est son
    /// retrait qui conditionne le remblai.
    ///
    /// **Correction.** Ce passage a d'abord affirmé que l'épaisseur des couches n'était
    /// chiffrée nulle part : elle l'est, à **0,20 m**, au bordereau type AROD — hors de la
    /// prescription, dans le devis, ce qui explique qu'elle ait été manquée.
    /// <see cref="CompactageRules"/> en tire le nombre de couches.
    ///
    /// **Ce passage ne dessine rien**, comme `COTATION Grillage` et `COTATION ENrobage` :
    /// hauteur, volume et déblai sont des quantités de métré, et la seule non-conformité
    /// qu'il pourrait poser — l'enrobage qui affleure — est déjà posée par
    /// `COTATION Couverture`.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class RemblaiRules
    {
        /// <summary>
        /// La hauteur à laquelle le grillage avertisseur se trouve **au-dessus de la
        /// base** du remblai proprement dit, en mètres.
        ///
        /// Le grillage est à 0,30 m au-dessus de la génératrice supérieure, la base du
        /// remblai est à 0,15 m au-dessus d'elle : la différence est **constante**, elle
        /// ne dépend pas de la profondeur de la conduite. Les deux constantes sont lues,
        /// jamais recopiées — <see cref="CouvertureRules.GrillageM"/> et
        /// <see cref="CouvertureRules.RemblaiInitialM"/>.
        /// </summary>
        public static readonly double GrillageAuDessusDeLaBaseM =
            CouvertureRules.GrillageM - CouvertureRules.RemblaiInitialM;

        /// <summary>
        /// La hauteur du remblai proprement dit, en mètres : la couverture moins le
        /// remblai initial.
        ///
        /// NaN si la couverture est inconnue. Rend une valeur **négative ou nulle** quand
        /// la zone d'enrobage affleure ou dépasse : c'est <see cref="Juger"/> qui en fait
        /// un verdict, pas cette fonction — une hauteur qui se corrigerait elle-même en
        /// zéro cacherait le cas.
        /// </summary>
        public static double HauteurM(double couverture)
        {
            if (double.IsNaN(couverture) || double.IsInfinity(couverture))
                return double.NaN;
            return couverture - CouvertureRules.RemblaiInitialM;
        }

        /// <summary>
        /// La moyenne de deux valeurs, en propageant l'inconnu : NaN si l'une des deux
        /// manque. Une moyenne calculee sur un seul bout connu serait une invention.
        /// </summary>
        public static double Moyenne(double a, double b)
        {
            if (double.IsNaN(a) || double.IsInfinity(a)) return double.NaN;
            if (double.IsNaN(b) || double.IsInfinity(b)) return double.NaN;
            return (a + b) / 2.0;
        }

        /// <summary>
        /// La hauteur MOYENNE du remblai sur une canalisation, en mètres, depuis les
        /// couvertures de ses deux extrémités.
        ///
        /// Le terrain est plat — les profondeurs se mesurent depuis lui — et le fil d'eau
        /// est en pente : la hauteur de remblai varie donc **linéairement** d'un bout à
        /// l'autre. Sa moyenne n'est pas une approximation commode, elle est la valeur
        /// **exacte** pour le volume d'un prisme à fond incliné et à dessus plat. Prendre
        /// un seul bout, ce serait minorer (l'amont) ou majorer (l'aval) tout le tronçon.
        /// </summary>
        public static double HauteurMoyenneM(double couvertureAmont, double couvertureAval)
        {
            return Moyenne(HauteurM(couvertureAmont), HauteurM(couvertureAval));
        }

        /// <summary>
        /// Le volume de remblai proprement dit, en m³ : largeur de tranchée × hauteur de
        /// remblai × longueur **développée**.
        ///
        /// **Section pleine** : le tuyau n'est pas retiré, parce qu'il est entièrement en
        /// dessous — il est dans la zone d'enrobage. NaN si une donnée manque, et NaN
        /// aussi si la hauteur n'est pas positive : il n'y a alors pas de remblai, et zéro
        /// se confondrait avec un volume mesuré.
        /// </summary>
        public static double VolumeM3(double largeurM, double hauteurM, double longueurM)
        {
            if (double.IsNaN(largeurM) || double.IsInfinity(largeurM) || largeurM <= 0)
                return double.NaN;
            if (double.IsNaN(hauteurM) || double.IsInfinity(hauteurM) || hauteurM <= 0)
                return double.NaN;
            if (double.IsNaN(longueurM) || double.IsInfinity(longueurM) || longueurM < 0)
                return double.NaN;
            return largeurM * hauteurM * longueurM;
        }

        /// <summary>
        /// Le volume de déblai, en m³ : toute la fouille, largeur × profondeur × longueur
        /// développée.
        ///
        /// La profondeur attendue est celle de <see cref="LitDePoseRules.Fouille"/> — fil
        /// d'eau plus lit de pose — donc **minorante**, la paroi de la conduite n'y étant
        /// pas comptée. NaN si une donnée manque.
        /// </summary>
        public static double DeblaiM3(double largeurM, double profondeurFouilleM,
                                      double longueurM)
        {
            if (double.IsNaN(largeurM) || double.IsInfinity(largeurM) || largeurM <= 0)
                return double.NaN;
            if (double.IsNaN(profondeurFouilleM) || double.IsInfinity(profondeurFouilleM)
                || profondeurFouilleM <= 0)
                return double.NaN;
            if (double.IsNaN(longueurM) || double.IsInfinity(longueurM) || longueurM < 0)
                return double.NaN;
            return largeurM * profondeurFouilleM * longueurM;
        }

        /// <summary>
        /// Le grillage avertisseur tient-il dans ce remblai ?
        ///
        /// Il lui faut <see cref="GrillageAuDessusDeLaBaseM"/> d'épaisseur sous le
        /// terrain, sinon il affleurerait. Faux aussi quand la hauteur est inconnue : on
        /// ne répond pas oui à une question qu'on ne sait pas poser.
        /// </summary>
        public static bool GrillageDedans(double hauteurM)
        {
            if (double.IsNaN(hauteurM) || double.IsInfinity(hauteurM)) return false;
            return hauteurM > GrillageAuDessusDeLaBaseM + Eps;
        }

        /// <summary>Le verdict.</summary>
        public static VerdictRemblai Juger(double hauteurM, bool enterree)
        {
            if (!enterree) return VerdictRemblai.SansObjet;
            if (double.IsNaN(hauteurM) || double.IsInfinity(hauteurM))
                return VerdictRemblai.Indeterminee;
            return hauteurM <= Eps ? VerdictRemblai.PasDeRemblai : VerdictRemblai.Calcule;
        }

        /// <summary>
        /// Une ligne de relevé, pour la console. Rend null quand il n'y a rien à relever.
        ///
        /// Deux hauteurs, et ce n'est pas une redondance : <paramref name="hauteurMoyM"/>
        /// est la mesure — la moyenne, exacte pour le volume — tandis que
        /// <paramref name="hauteurMiniM"/> est le **point le plus mince**, et c'est lui qui
        /// décide si le grillage avertisseur a la place d'y passer. Un remblai peut être
        /// suffisant en moyenne et trop mince à un bout. Le plus mince est normalement
        /// l'amont, mais pas toujours : sur une contre-pente c'est l'aval, et c'est
        /// pourquoi l'appelant passe un minimum plutôt qu'un bout nommé.
        /// </summary>
        public static string Ligne(string repere, double hauteurMoyM, double hauteurMiniM,
                                   double volumeM3, VerdictRemblai verdict)
        {
            if (verdict == VerdictRemblai.SansObjet
                || verdict == VerdictRemblai.Indeterminee) return null;

            string r = (repere ?? string.Empty).Trim();
            string t = r.Length == 0 ? "" : r + " " + Separateur + " ";

            if (verdict == VerdictRemblai.PasDeRemblai)
                return t + "pas de remblai : l'enrobage affleure";

            t += "remblai " + Nombre(hauteurMoyM) + " m de haut en moyenne";
            if (!double.IsNaN(volumeM3)) t += ", " + Nombre(volumeM3) + " m3";
            if (!GrillageDedans(hauteurMiniM))
                t += " " + Separateur + " trop mince pour le grillage";
            return t;
        }

        /// <summary>Ce que le verdict signifie, en clair. Null quand il se suffit.</summary>
        public static string Explication(VerdictRemblai verdict)
        {
            switch (verdict)
            {
                case VerdictRemblai.PasDeRemblai:
                    return "La zone d'enrobage monte jusqu'au terrain : le remblai initial"
                         + " reclame " + Seuil(CouvertureRules.RemblaiInitialM) + " m"
                         + " au-dessus de la generatrice superieure (F70-I p.72), et la"
                         + " couverture ne laisse rien de plus. Il n'y a donc pas de"
                         + " remblai proprement dit -- ce qui est le meme constat que"
                         + " COTATION Couverture et COTATION ENrobage, vu depuis le haut de"
                         + " la fouille.";
                case VerdictRemblai.Indeterminee:
                    return "Profondeur ou diametre inconnus : la couverture ne se calcule"
                         + " pas, donc le remblai non plus. FILEAU cale les profondeurs,"
                         + " CANALMODIF enregistre les diametres.";
                case VerdictRemblai.SansObjet:
                    return "Canalisation en elevation : pas de tranchee, donc pas de"
                         + " remblai.";
                default:
                    return null;
            }
        }

        /// <summary>Libellé court d'un verdict, pour un relevé en console.</summary>
        public static string NomVerdict(VerdictRemblai verdict)
        {
            switch (verdict)
            {
                case VerdictRemblai.Calcule: return "remblai releve";
                case VerdictRemblai.PasDeRemblai: return "sans remblai (enrobage affleurant)";
                case VerdictRemblai.Indeterminee: return "remblai incalculable";
                case VerdictRemblai.SansObjet: return "en elevation (sans objet)";
                default: return null;
            }
        }

        /// <summary>
        /// Les totaux, dits en clair. Rend null quand il n'y a rien à fournir.
        /// </summary>
        public static string Total(double remblaiM3, double deblaiM3)
        {
            bool r = !double.IsNaN(remblaiM3) && !double.IsInfinity(remblaiM3) && remblaiM3 > 0;
            bool d = !double.IsNaN(deblaiM3) && !double.IsInfinity(deblaiM3) && deblaiM3 > 0;
            if (!r && !d) return null;

            string t = "";
            if (d) t += Nombre(deblaiM3) + " m3 de deblai (toute la fouille)";
            if (r)
            {
                if (t.Length > 0) t += ", dont ";
                t += Nombre(remblaiM3) + " m3 de remblai proprement dit";
            }
            return t + ". Section PLEINE pour le remblai -- le tuyau est en dessous, dans"
                 + " l'enrobage -- sur la longueur DEVELOPPEE.";
        }

        /// <summary>
        /// Le pavage de la fouille : la vérification qui rend les deux calculs solidaires.
        /// </summary>
        public const string Partition =
            "Enrobage et remblai PAVENT la fouille, sans trou ni recouvrement : enrobage"
            + " (lit + Dext + 0,15) plus remblai (couverture - 0,15, soit Fe - Dext - 0,15)"
            + " font lit + Fe, c'est-a-dire exactement la profondeur de fouille. Ce sont"
            + " les deux seules zones du F70-I et la fouille n'a pas de troisieme etage."
            + " Le banc en fait un temoin : une erreur de 0,15 m dans un sens ou dans"
            + " l'autre serait invisible sur chacun des deux calculs pris separement.";

        /// <summary>
        /// Où passe le grillage avertisseur dans ce remblai, et pourquoi c'est là.
        /// </summary>
        public static string PlaceDuGrillage()
        {
            return "Le grillage avertisseur est DANS ce remblai, a "
                 + Seuil(GrillageAuDessusDeLaBaseM) + " m au-dessus de sa base : il est"
                 + " pose a " + Seuil(CouvertureRules.GrillageM) + " m au-dessus de la"
                 + " generatrice superieure (F70-I S6.8.3.3 p.133) et le remblai initial en"
                 + " occupe " + Seuil(CouvertureRules.RemblaiInitialM) + " m. Cette hauteur"
                 + " ne depend PAS de la profondeur de la conduite, les deux constantes"
                 + " etant fixes. C'est aussi sa raison d'etre : il est la premiere chose"
                 + " qu'un terrassier rencontre apres le remblai courant, avant d'avoir"
                 + " atteint quoi que ce soit de fragile.";
        }

        /// <summary>
        /// Les trois exigences de compactage du référentiel, nommées faute de pouvoir
        /// être contrôlées.
        /// </summary>
        public const string Compactage =
            "COMPACTAGE -- trois exigences du referentiel (S5, citant F70 simpl. p.55-62 et"
            + " F70-I tableaux 6-7). Les trois sont des exigences de MISE EN OEUVRE,"
            + " NON controlees ici ; COTATION COMpactage en tire ce qui est calculable."
            + " (1) Remblayage PAR COUCHES SUCCESSIVES, objectif de"
            + " densification fixe au CCTP : c'est le marche qui fixe l'objectif, mais"
            + " l'epaisseur de couche est connue -- 0,20 m au bordereau type AROD, voir"
            + " COTATION COMpactage, qui compte les couches. (2) Le"
            + " compactage NE DOIT PAS ENDOMMAGER LE TUYAU. (3) Le mode de retrait du"
            + " blindage influe sur le dimensionnement, et le retrait PAR COUCHE AVANT"
            + " compactage est recommande -- a rapprocher du constat de COTATION Tranchee :"
            + " la ou le blindage est obligatoire, c'est son retrait qui conditionne le"
            + " remblai.";

        /// <summary>
        /// Ce que le référentiel ne permet pas de dire du remblai.
        /// </summary>
        public const string HorsControle =
            "Hors de portee. La PRESCRIPTION ne dit pas si les DEBLAIS sont REUTILISABLES"
            + " en remblai proprement dit : c'est une question de nature de sol et"
            + " d'aptitude au compactage, renvoyee au CCTP. Le volume de remblai est donc"
            + " donne ici SANS PRIX -- trancher entre materiau du site et materiau d'apport"
            + " changerait le cout du tout au tout. A completer toutefois : ce passage"
            + " disait aussi ne pas savoir ce qui est evacue, et le DEVIS AROD tranche, lui,"
            + " en n'assumant AUCUN REEMPLOI (tout sort en decharge publique) ; COTATION"
            + " DEblai en donne le volume, les bennes et un prix indicatif. Le nombre de"
            + " passes par couche n'est pas chiffre non plus."
            + " L'EPAISSEUR de couche, elle, l'est : 0,20 m au bordereau type AROD --"
            + " corrige ici, ce passage affirmait d'abord qu'elle ne l'etait pas, et c'est"
            + " COTATION COMpactage qui en tire le nombre de couches.";

        /// <summary>
        /// Pourquoi ce passage ne dessine rien — même raison que grillage et enrobage.
        /// </summary>
        public const string PourquoiAucunDessin =
            "Ce passage ne DESSINE rien, comme COTATION Grillage et COTATION ENrobage :"
            + " hauteur, volume et deblai sont des quantites de metre, elles vont en"
            + " console. Et la seule non-conformite qu'il pourrait poser -- l'enrobage qui"
            + " affleure, donc pas de remblai -- est DEJA posee par COTATION Couverture.";

        /// <summary>Le bilan en clair. Ne mentionne que ce qui est arrivé.</summary>
        public static string Bilan(BilanRemblai b)
        {
            if (b == null) return null;

            List<string> parts = new List<string>();
            if (b.Relevees > 0)
                parts.Add(Compte(b.Relevees, "remblai releve", "remblais releves"));
            if (b.SansRemblai > 0)
                parts.Add(Compte(b.SansRemblai, "sans remblai", "sans remblai"));
            if (b.SansGrillage > 0)
                parts.Add(Compte(b.SansGrillage, "trop mince pour le grillage",
                                 "trop minces pour le grillage"));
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
                return "Aucune canalisation raccordee a deux ouvrages : le remblai se"
                     + " calcule depuis la couverture et la largeur de tranchee, donc"
                     + " depuis les profondeurs, donc depuis le reseau. Verifier le"
                     + " raccordement des traces.";
            }
            if (enterrees == 0)
            {
                return "Toutes les canalisations de ce plan sont en elevation : il n'y a"
                     + " pas de tranchee a remblayer.";
            }
            return "Aucun remblai calculable : il manque les diametres, les profondeurs, ou"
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
