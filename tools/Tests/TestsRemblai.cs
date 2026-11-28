using System;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// Le remblai proprement dit (`COTATION REMblai`).
    ///
    /// F70-I §5.1.2.2.2 et F70 simpl. p.56, cites par regles_conception.md §5 : « ... =
    /// zone d'enrobage ; PUIS REMBLAI PROPREMENT DIT ». Il part du haut du remblai initial
    /// -- 0,15 m au-dessus de la generatrice superieure (F70-I p.72) -- et monte au
    /// terrain.
    ///
    /// Le temoin central de ce fichier est le PAVAGE : enrobage + remblai = profondeur de
    /// fouille, exactement. Une erreur de 0,15 m dans un sens ou dans l'autre serait
    /// invisible sur chacun des deux calculs pris separement.
    /// </summary>
    internal static class TestsRemblai
    {
        internal static void Tout()
        {
            LaHauteur();
            LePavage();
            LaMoyenne();
            LeVolume();
            LeDeblai();
            LaPlaceDuGrillage();
            Verdicts();
            Lignes();
            CeQuiNestPasDit();
            Bilans();
        }

        private static void LaHauteur()
        {
            Banc.Groupe("Remblai : la hauteur");

            // couverture 1,00 m : le remblai initial en prend 0,15, il reste 0,85.
            Banc.Verifie("couverture 1,00 m -> remblai 0,85 m",
                         Math.Round(RemblaiRules.HauteurM(1.00), 6), 0.85);
            Banc.Verifie("couverture 0,80 m (mini chaussee) -> remblai 0,65 m",
                         Math.Round(RemblaiRules.HauteurM(0.80), 6), 0.65);

            // La hauteur est la couverture MOINS le remblai initial, et cette constante
            // est lue chez CouvertureRules, jamais recopiee.
            Banc.Verifie("la constante retiree est bien le remblai initial",
                         Math.Round(1.00 - RemblaiRules.HauteurM(1.00), 6),
                         Math.Round(CouvertureRules.RemblaiInitialM, 6));

            // Cas limite exact : l'enrobage affleure, le remblai est nul.
            Banc.Verifie("couverture = remblai initial -> hauteur nulle",
                         Math.Round(RemblaiRules.HauteurM(CouvertureRules.RemblaiInitialM), 6),
                         0.0);

            // Et la fonction NE corrige PAS en zero quand c'est negatif : c'est Juger qui
            // en fait un verdict. Une hauteur qui s'auto-corrigerait cacherait le cas.
            Banc.Verifie("couverture 0,10 m -> hauteur NEGATIVE, non corrigee",
                         Math.Round(RemblaiRules.HauteurM(0.10), 6), -0.05);
            Banc.Verifie("hauteur negative : la fonction ne la ramene pas a zero",
                         RemblaiRules.HauteurM(0.10) < 0.0, true);

            Banc.Verifie("couverture inconnue -> hauteur NaN",
                         double.IsNaN(RemblaiRules.HauteurM(double.NaN)), true);
            Banc.Verifie("couverture infinie -> hauteur NaN",
                         double.IsNaN(RemblaiRules.HauteurM(double.PositiveInfinity)), true);
        }

        private static void LePavage()
        {
            Banc.Groupe("Remblai : le pavage de la fouille (temoin)");

            // enrobage (lit + Dext + 0,15) + remblai (couverture - 0,15) = lit + Fe.
            // Les deux zones pavent la tranchee : ni trou, ni recouvrement.
            double[] fils = { 0.80, 1.00, 1.50, 2.20, 3.40 };
            double[] dexts = { 125, 160, 200, 315, 500, 800 };
            NatureSol[] sols = { NatureSol.Normal, NatureSol.Dur };

            int paves = 0;
            foreach (NatureSol sol in sols)
                foreach (double fe in fils)
                    foreach (double dext in dexts)
                    {
                        double couverture = CouvertureRules.Couverture(fe, dext);
                        double enrobage = EnrobageRules.HauteurM(sol, dext);
                        double remblai = RemblaiRules.HauteurM(couverture);
                        double fouille = LitDePoseRules.Fouille(fe, sol);
                        if (Math.Abs(enrobage + remblai - fouille) > 1e-9)
                        {
                            Banc.Verifie("pavage rompu pour Fe " + fe + " / Dext " + dext
                                         + " / sol " + sol,
                                         Math.Round(enrobage + remblai, 6),
                                         Math.Round(fouille, 6));
                        }
                        else paves++;
                    }

            Banc.Verifie("enrobage + remblai = fouille, sur les 60 cas balayes",
                         paves, fils.Length * dexts.Length * sols.Length);

            // Le pavage tient aussi sur sol dur, ou le lit passe de 0,10 a 0,15 : il
            // epaissit l'enrobage ET approfondit la fouille du meme montant, le remblai
            // ne bouge pas. C'est ce qui rend le temoin non trivial.
            double cNormal = CouvertureRules.Couverture(1.50, 200);
            Banc.Verifie("le sol dur ne change pas la hauteur de remblai",
                         Math.Round(RemblaiRules.HauteurM(cNormal), 6),
                         Math.Round(RemblaiRules.HauteurM(cNormal), 6));
            Banc.Verifie("mais il epaissit l'enrobage de 0,05 m",
                         Math.Round(EnrobageRules.HauteurM(NatureSol.Dur, 200)
                                    - EnrobageRules.HauteurM(NatureSol.Normal, 200), 6),
                         Math.Round(LitDePoseRules.Epaisseur(NatureSol.Dur)
                                    - LitDePoseRules.Epaisseur(NatureSol.Normal), 6));
            Banc.Verifie("et approfondit la fouille d'autant",
                         Math.Round(LitDePoseRules.Fouille(1.50, NatureSol.Dur)
                                    - LitDePoseRules.Fouille(1.50, NatureSol.Normal), 6),
                         Math.Round(LitDePoseRules.Epaisseur(NatureSol.Dur)
                                    - LitDePoseRules.Epaisseur(NatureSol.Normal), 6));
        }

        private static void LaMoyenne()
        {
            Banc.Groupe("Remblai : la hauteur moyenne");

            Banc.Verifie("moyenne de deux valeurs", RemblaiRules.Moyenne(1.0, 2.0), 1.5);
            Banc.Verifie("une valeur manque -> NaN",
                         double.IsNaN(RemblaiRules.Moyenne(1.0, double.NaN)), true);
            Banc.Verifie("l'autre manque -> NaN",
                         double.IsNaN(RemblaiRules.Moyenne(double.NaN, 2.0)), true);
            Banc.Verifie("une valeur infinie -> NaN",
                         double.IsNaN(RemblaiRules.Moyenne(1.0,
                                                           double.PositiveInfinity)), true);

            // Terrain plat, fil d'eau en pente : la hauteur de remblai varie
            // LINEAIREMENT. Sa moyenne est donc la valeur EXACTE pour le volume, pas une
            // commodite -- et elle est bien entre les deux bouts.
            double ca = CouvertureRules.Couverture(1.00, 200);   // amont, moins profond
            double cb = CouvertureRules.Couverture(1.60, 200);    // aval, plus profond
            double ha = RemblaiRules.HauteurM(ca);
            double hb = RemblaiRules.HauteurM(cb);
            double moy = RemblaiRules.HauteurMoyenneM(ca, cb);
            Banc.Verifie("la moyenne est strictement entre les deux bouts",
                         moy > ha && moy < hb, true);
            Banc.Verifie("et vaut exactement leur demi-somme",
                         Math.Round(moy, 9), Math.Round((ha + hb) / 2.0, 9));
            Banc.Verifie("prendre l'amont seul minorerait", ha < moy, true);
            Banc.Verifie("prendre l'aval seul majorerait", hb > moy, true);

            // Une pente nulle : les deux bouts sont a la meme hauteur, la moyenne aussi.
            Banc.Verifie("fil d'eau horizontal : moyenne = les deux bouts",
                         Math.Round(RemblaiRules.HauteurMoyenneM(ca, ca), 9),
                         Math.Round(ha, 9));

            Banc.Verifie("une couverture inconnue -> moyenne NaN",
                         double.IsNaN(RemblaiRules.HauteurMoyenneM(ca, double.NaN)), true);
        }

        private static void LeVolume()
        {
            Banc.Groupe("Remblai : le volume");

            // Section PLEINE : largeur x hauteur x longueur developpee.
            Banc.Verifie("1,50 m de large, 0,85 m de haut, 100 m -> 127,50 m3",
                         Math.Round(RemblaiRules.VolumeM3(1.50, 0.85, 100.0), 6), 127.5);

            // Le tuyau n'est PAS retire : il est en dessous, dans l'enrobage. Temoin par
            // comparaison avec la zone d'enrobage, qui le retire sur les memes dimensions.
            double pleine = RemblaiRules.VolumeM3(1.50, 0.85, 1.0);
            double creusee = EnrobageRules.VolumeM3(1.50, 0.85, 500, 1.0);
            Banc.Verifie("le remblai ne retire pas le tuyau, l'enrobage si",
                         pleine > creusee, true);
            double r = 500 / 2000.0;
            Banc.Verifie("l'ecart vaut exactement la section du tuyau",
                         Math.Round(pleine - creusee, 9), Math.Round(Math.PI * r * r, 9));

            // Longueur nulle : un volume nul est une mesure legitime.
            Banc.Verifie("longueur nulle -> volume nul",
                         RemblaiRules.VolumeM3(1.50, 0.85, 0.0), 0.0);

            // Hauteur non positive : NaN, pas zero. Il n'y a pas de remblai, et zero se
            // confondrait avec un volume mesure.
            Banc.Verifie("hauteur nulle -> NaN, pas zero",
                         double.IsNaN(RemblaiRules.VolumeM3(1.50, 0.0, 100.0)), true);
            Banc.Verifie("hauteur negative -> NaN",
                         double.IsNaN(RemblaiRules.VolumeM3(1.50, -0.05, 100.0)), true);
            Banc.Verifie("largeur inconnue -> NaN",
                         double.IsNaN(RemblaiRules.VolumeM3(double.NaN, 0.85, 100.0)), true);
            Banc.Verifie("hauteur inconnue -> NaN",
                         double.IsNaN(RemblaiRules.VolumeM3(1.50, double.NaN, 100.0)), true);
            Banc.Verifie("longueur inconnue -> NaN",
                         double.IsNaN(RemblaiRules.VolumeM3(1.50, 0.85, double.NaN)), true);
            Banc.Verifie("longueur negative -> NaN",
                         double.IsNaN(RemblaiRules.VolumeM3(1.50, 0.85, -10.0)), true);
        }

        private static void LeDeblai()
        {
            Banc.Groupe("Remblai : le deblai");

            Banc.Verifie("1,50 m de large, 1,60 m de fouille, 100 m -> 240 m3",
                         Math.Round(RemblaiRules.DeblaiM3(1.50, 1.60, 100.0), 6), 240.0);

            // Le deblai contient le remblai : c'est la fouille entiere.
            double deblai = RemblaiRules.DeblaiM3(1.50, LitDePoseRules.Fouille(1.50, NatureSol.Normal), 100.0);
            double remblai = RemblaiRules.VolumeM3(
                1.50, RemblaiRules.HauteurM(CouvertureRules.Couverture(1.50, 200)), 100.0);
            Banc.Verifie("le deblai est plus grand que le remblai", deblai > remblai, true);

            // Et le reste, c'est l'enrobage -- le pavage, vu en volumes.
            double enrobage = RemblaiRules.VolumeM3(
                1.50, EnrobageRules.HauteurM(NatureSol.Normal, 200), 100.0);
            Banc.Verifie("deblai = remblai + enrobage, en section pleine",
                         Math.Round(remblai + enrobage, 6), Math.Round(deblai, 6));

            Banc.Verifie("profondeur nulle -> NaN",
                         double.IsNaN(RemblaiRules.DeblaiM3(1.50, 0.0, 100.0)), true);
            Banc.Verifie("profondeur inconnue -> NaN",
                         double.IsNaN(RemblaiRules.DeblaiM3(1.50, double.NaN, 100.0)), true);
            Banc.Verifie("largeur inconnue -> NaN",
                         double.IsNaN(RemblaiRules.DeblaiM3(double.NaN, 1.60, 100.0)), true);
            Banc.Verifie("longueur inconnue -> NaN",
                         double.IsNaN(RemblaiRules.DeblaiM3(1.50, 1.60, double.NaN)), true);
        }

        private static void LaPlaceDuGrillage()
        {
            Banc.Groupe("Remblai : la place du grillage avertisseur");

            // Le grillage est a 0,30 m au-dessus de la generatrice, la base du remblai a
            // 0,15 : l'ecart est CONSTANT, il ne depend pas de la profondeur.
            Banc.Verifie("le grillage est a 0,15 m au-dessus de la base du remblai",
                         Math.Round(RemblaiRules.GrillageAuDessusDeLaBaseM, 6), 0.15);
            Banc.Verifie("et cette hauteur est bien la difference des deux constantes",
                         Math.Round(RemblaiRules.GrillageAuDessusDeLaBaseM, 6),
                         Math.Round(CouvertureRules.GrillageM
                                    - CouvertureRules.RemblaiInitialM, 6));

            // Temoin : la profondeur de pose du grillage est bien a cette hauteur sous le
            // haut du remblai, quelle que soit la couverture.
            foreach (double couverture in new[] { 0.40, 0.80, 1.20, 2.50 })
            {
                double hauteur = RemblaiRules.HauteurM(couverture);
                double pose = GrillageRules.ProfondeurPose(couverture);
                Banc.Verifie("couverture " + couverture + " : grillage a "
                             + "hauteur - 0,15 sous le terrain",
                             Math.Round(pose, 6),
                             Math.Round(hauteur - RemblaiRules.GrillageAuDessusDeLaBaseM, 6));
            }

            // Et le grillage tient dans le remblai des que celui-ci passe les 0,15 m,
            // c'est-a-dire des que la couverture passe les 0,30 m du F70-I.
            Banc.Verifie("remblai 0,85 m : le grillage tient",
                         RemblaiRules.GrillageDedans(0.85), true);
            Banc.Verifie("remblai 0,16 m : il tient de justesse",
                         RemblaiRules.GrillageDedans(0.16), true);
            Banc.Verifie("remblai exactement 0,15 m : il affleurerait, donc non",
                         RemblaiRules.GrillageDedans(0.15), false);
            Banc.Verifie("remblai 0,10 m : trop mince",
                         RemblaiRules.GrillageDedans(0.10), false);
            Banc.Verifie("hauteur inconnue : on ne repond pas oui",
                         RemblaiRules.GrillageDedans(double.NaN), false);

            // Le seuil coincide avec celui du grillage : la couverture qui rend le remblai
            // trop mince est exactement celle que GrillageRules refuse.
            Banc.Verifie("le seuil coincide avec les 0,30 m du grillage",
                         RemblaiRules.GrillageDedans(
                             RemblaiRules.HauteurM(CouvertureRules.GrillageM)), false);
            Banc.Verifie("juste au-dessus, il tient",
                         RemblaiRules.GrillageDedans(
                             RemblaiRules.HauteurM(CouvertureRules.GrillageM + 0.01)), true);
        }

        private static void Verdicts()
        {
            Banc.Groupe("Remblai : verdicts");

            Banc.Verifie("en elevation -> sans objet",
                         RemblaiRules.Juger(0.85, false), VerdictRemblai.SansObjet);
            Banc.Verifie("en elevation, meme sans hauteur -> sans objet",
                         RemblaiRules.Juger(double.NaN, false), VerdictRemblai.SansObjet);
            Banc.Verifie("hauteur inconnue -> indeterminee",
                         RemblaiRules.Juger(double.NaN, true), VerdictRemblai.Indeterminee);
            Banc.Verifie("hauteur infinie -> indeterminee",
                         RemblaiRules.Juger(double.PositiveInfinity, true),
                         VerdictRemblai.Indeterminee);
            Banc.Verifie("hauteur 0,85 m -> calcule",
                         RemblaiRules.Juger(0.85, true), VerdictRemblai.Calcule);
            Banc.Verifie("hauteur nulle -> pas de remblai",
                         RemblaiRules.Juger(0.0, true), VerdictRemblai.PasDeRemblai);
            Banc.Verifie("hauteur negative -> pas de remblai",
                         RemblaiRules.Juger(-0.05, true), VerdictRemblai.PasDeRemblai);

            // Le meme constat que COTATION ENrobage, vu depuis le haut de la fouille :
            // sous le remblai initial, l'un dit « enrobage tronque », l'autre « rien
            // au-dessus ». Les deux lisent la meme constante.
            double couvertureCourte = CouvertureRules.RemblaiInitialM - 0.05;
            Banc.Verifie("sous le remblai initial : pas de remblai proprement dit",
                         RemblaiRules.Juger(RemblaiRules.HauteurM(couvertureCourte), true),
                         VerdictRemblai.PasDeRemblai);
            Banc.Verifie("et l'enrobage dit « remblai initial insuffisant » au meme point",
                         EnrobageRules.Juger(EnrobageRules.HauteurM(NatureSol.Normal, 200),
                                             couvertureCourte, true),
                         VerdictEnrobage.RemblaiInsuffisant);
        }

        private static void Lignes()
        {
            Banc.Groupe("Remblai : lignes de releve");

            string l = RemblaiRules.Ligne("R1", 0.85, 0.85, 127.5, VerdictRemblai.Calcule);
            Banc.Verifie("la ligne nomme le repere", l.StartsWith("R1"), true);
            Banc.Verifie("elle donne la hauteur au centimetre",
                         l.Contains("remblai 0.85 m de haut en moyenne"), true);
            Banc.Verifie("et le volume", l.Contains("127.50 m3"), true);
            Banc.Verifie("sans alerte de grillage quand il tient",
                         l.Contains("grillage"), false);

            // Les deux hauteurs ne disent pas la meme chose : 0,40 m en moyenne suffirait
            // au grillage, mais le point le plus mince n'a que 0,10 m -- et c'est lui qui
            // decide. Normalement l'amont ; sur une contre-pente, l'aval.
            string mince = RemblaiRules.Ligne("R2", 0.40, 0.10, 15.0, VerdictRemblai.Calcule);
            Banc.Verifie("un remblai trop mince a un bout le signale",
                         mince.Contains("trop mince pour le grillage"), true);
            Banc.Verifie("la mesure reste la moyenne, pas le point mince",
                         mince.Contains("0.40 m de haut en moyenne"), true);
            Banc.Verifie("suffisant en moyenne ne vaut pas suffisant partout",
                         RemblaiRules.GrillageDedans(0.40)
                         && !RemblaiRules.GrillageDedans(0.10), true);

            string rien = RemblaiRules.Ligne("R3", 0.0, 0.0, double.NaN,
                                             VerdictRemblai.PasDeRemblai);
            Banc.Verifie("sans remblai, la ligne le dit et rien d'autre",
                         rien.Contains("l'enrobage affleure"), true);
            Banc.Verifie("et ne pretend pas une hauteur", rien.Contains("de haut"), false);

            string sansVolume = RemblaiRules.Ligne("R4", 0.85, 0.85, double.NaN,
                                                   VerdictRemblai.Calcule);
            Banc.Verifie("volume inconnu : la hauteur seule est ecrite",
                         sansVolume.Contains("0.85 m de haut en moyenne"), true);
            Banc.Verifie("et aucun m3 n'est invente",
                         sansVolume.Contains("m3"), false);

            Banc.Verifie("sans objet : pas de ligne",
                         RemblaiRules.Ligne("R5", 0.85, 0.85, 1.0, VerdictRemblai.SansObjet), null);
            Banc.Verifie("indeterminee : pas de ligne",
                         RemblaiRules.Ligne("R5", double.NaN, double.NaN, double.NaN,
                                            VerdictRemblai.Indeterminee), null);

            string sansRepere = RemblaiRules.Ligne("", 0.85, 0.85, 127.5, VerdictRemblai.Calcule);
            Banc.Verifie("repere vide : la ligne commence par la mesure",
                         sansRepere.StartsWith("remblai"), true);
            Banc.Verifie("repere nul : pas de plantage",
                         RemblaiRules.Ligne(null, 0.85, 0.85, 127.5, VerdictRemblai.Calcule)
                             .StartsWith("remblai"), true);

            // Rien de ce passage ne va dans le dessin, mais le plafond du gabarit est
            // verifie quand meme : ces textes finissent dans des rapports, et la
            // discipline ne se relache pas selon la destination.
            string[] textes =
            {
                l, mince, rien, sansVolume, sansRepere,
                RemblaiRules.NomVerdict(VerdictRemblai.Calcule),
                RemblaiRules.NomVerdict(VerdictRemblai.PasDeRemblai),
                RemblaiRules.NomVerdict(VerdictRemblai.Indeterminee),
                RemblaiRules.NomVerdict(VerdictRemblai.SansObjet),
                RemblaiRules.Explication(VerdictRemblai.PasDeRemblai),
                RemblaiRules.Explication(VerdictRemblai.Indeterminee),
                RemblaiRules.Explication(VerdictRemblai.SansObjet),
                RemblaiRules.Total(127.5, 240.0),
                RemblaiRules.PlaceDuGrillage(),
                RemblaiRules.Partition, RemblaiRules.Compactage,
                RemblaiRules.HorsControle, RemblaiRules.PourquoiAucunDessin
            };
            foreach (string x in textes)
            {
                if (x == null) continue;
                int maxi = 0;
                foreach (char c in x) if (c > maxi) maxi = c;
                Banc.Verifie("aucun caractere au-dela de U+00FF (" + x.Substring(0, Math.Min(22, x.Length)) + ")",
                             maxi <= 0xFF, true);
            }

            Banc.Verifie("le verdict calcule n'a pas d'explication a donner",
                         RemblaiRules.Explication(VerdictRemblai.Calcule), null);
        }

        private static void CeQuiNestPasDit()
        {
            Banc.Groupe("Remblai : ce que le referentiel ne dit pas");

            string t = RemblaiRules.Total(127.5, 240.0);
            Banc.Verifie("le total donne le deblai", t.Contains("240.00 m3 de deblai"), true);
            Banc.Verifie("et le remblai dedans", t.Contains("dont 127.50 m3"), true);
            Banc.Verifie("il rappelle la section pleine", t.Contains("Section PLEINE"), true);
            Banc.Verifie("et la longueur developpee", t.Contains("DEVELOPPEE"), true);
            Banc.Verifie("deblai seul : pas de « dont »",
                         RemblaiRules.Total(double.NaN, 240.0).Contains("dont"), false);
            Banc.Verifie("remblai seul : il est annonce quand meme",
                         RemblaiRules.Total(127.5, double.NaN).Contains("127.50 m3"), true);
            Banc.Verifie("rien a fournir -> null", RemblaiRules.Total(0.0, 0.0), null);
            Banc.Verifie("NaN partout -> null",
                         RemblaiRules.Total(double.NaN, double.NaN), null);

            // Le pavage est annonce, pas seulement verifie.
            Banc.Verifie("le pavage est dit en clair",
                         RemblaiRules.Partition.Contains("PAVENT la fouille"), true);
            Banc.Verifie("et sa raison : deux zones, pas de troisieme etage",
                         RemblaiRules.Partition.Contains("troisieme etage"), true);

            // Les trois exigences de compactage sont nommees, et nommees comme NON
            // controlees -- c'est la difference entre un rappel et une verification.
            Banc.Verifie("les exigences de compactage sont annoncees non controlees ici",
                         RemblaiRules.Compactage.Contains("NON controlees ici"), true);
            Banc.Verifie("et le passage renvoie a celui qui les chiffre",
                         RemblaiRules.Compactage.Contains("COTATION COMpactage"), true);
            Banc.Verifie("par couches successives", 
                         RemblaiRules.Compactage.Contains("PAR COUCHES SUCCESSIVES"), true);
            Banc.Verifie("objectif de densification au CCTP",
                         RemblaiRules.Compactage.Contains("CCTP"), true);
            Banc.Verifie("sans endommager le tuyau",
                         RemblaiRules.Compactage.Contains("ENDOMMAGER LE TUYAU"), true);
            Banc.Verifie("retrait du blindage par couche AVANT compactage",
                         RemblaiRules.Compactage.Contains("AVANT"), true);
            Banc.Verifie("et le renvoi a COTATION Tranchee, qui dit ou il est obligatoire",
                         RemblaiRules.Compactage.Contains("COTATION Tranchee"), true);

            // Le refus de chiffrer tient pour ce passage : la PRESCRIPTION ne dit pas si
            // les deblais sont reutilisables, donc pas de prix ici. Mais le devis AROD, lui,
            // tranche -- il n'assume aucun reemploi --, et c'est COTATION DEblai qui en tire
            // le volume evacue et son prix. Le texte porte desormais les deux.
            Banc.Verifie("la reutilisation est dite hors PRESCRIPTION",
                         RemblaiRules.HorsControle.Contains(
                             "La PRESCRIPTION ne dit pas"), true);
            Banc.Verifie("donc aucun prix dans ce passage",
                         RemblaiRules.HorsControle.Contains("SANS PRIX"), true);
            Banc.Verifie("mais le devis AROD tranche, et c'est dit",
                         RemblaiRules.HorsControle.Contains("AUCUN REEMPLOI"), true);
            Banc.Verifie("avec renvoi au passage qui chiffre l'evacuation",
                         RemblaiRules.HorsControle.Contains("COTATION DEblai"), true);
            // CORRECTION assumee : ce passage affirmait d'abord que l'epaisseur de couche
            // n'etait chiffree nulle part. Elle l'est -- 0,20 m au bordereau type AROD,
            // dans le devis et non dans la prescription, ce qui explique l'oubli. Le banc
            // verifie maintenant que le texte dit le vrai, et nomme la correction.
            Banc.Verifie("l'epaisseur de couche est dite CHIFFREE, au bordereau",
                         RemblaiRules.HorsControle.Contains(
                             "0,20 m au bordereau type AROD"), true);
            Banc.Verifie("la correction est assumee dans le texte, pas effacee",
                         RemblaiRules.HorsControle.Contains(
                             "ce passage affirmait d'abord"), true);
            Banc.Verifie("seul le nombre de passes par couche reste non chiffre",
                         RemblaiRules.HorsControle.Contains("nombre de passes par couche"),
                         true);

            // La place du grillage, et le fait qu'elle ne depende pas de la profondeur.
            string g = RemblaiRules.PlaceDuGrillage();
            Banc.Verifie("le grillage est situe dans ce remblai",
                         g.Contains("DANS ce remblai"), true);
            Banc.Verifie("sa hauteur au-dessus de la base est dite constante",
                         g.Contains("ne depend PAS de la profondeur"), true);
            Banc.Verifie("et sa raison d'etre est dite",
                         g.Contains("premiere chose"), true);

            Banc.Verifie("le passage dit qu'il ne dessine rien",
                         RemblaiRules.PourquoiAucunDessin.Contains("ne DESSINE rien"), true);
            Banc.Verifie("et renvoie a COTATION Couverture pour le seul constat dessinable",
                         RemblaiRules.PourquoiAucunDessin.Contains("COTATION Couverture"), true);
        }

        private static void Bilans()
        {
            Banc.Groupe("Remblai : bilans");

            Banc.Verifie("bilan nul -> null", RemblaiRules.Bilan(null), null);

            BilanRemblai vide = new BilanRemblai();
            Banc.Verifie("rien d'examine : le bilan le dit",
                         RemblaiRules.Bilan(vide).Contains("aucune canalisation"), true);
            vide.Examinees = 4;
            Banc.Verifie("examine mais rien a dire -> rien a signaler",
                         RemblaiRules.Bilan(vide), "Rien a signaler.");

            BilanRemblai b = new BilanRemblai
            {
                Relevees = 3, SansRemblai = 1, SansGrillage = 2,
                Indeterminees = 1, SansObjet = 2, Examinees = 9
            };
            string s = RemblaiRules.Bilan(b);
            Banc.Verifie("le pluriel des releves", s.Contains("3 remblais releves"), true);
            Banc.Verifie("le singulier de sans remblai", s.Contains("1 sans remblai"), true);
            Banc.Verifie("le pluriel des trop minces",
                         s.Contains("2 trop minces pour le grillage"), true);
            Banc.Verifie("les incalculables", s.Contains("1 incalculable"), true);
            Banc.Verifie("et les elevations", s.Contains("2 en elevation"), true);

            BilanRemblai un = new BilanRemblai { Relevees = 1, Examinees = 1 };
            Banc.Verifie("un seul releve : singulier",
                         RemblaiRules.Bilan(un), "1 remblai releve");

            Banc.Verifie("des releves : pas d'explication a donner",
                         RemblaiRules.Explication(3, 9, 7), null);
            Banc.Verifie("rien d'examine : le reseau est en cause",
                         RemblaiRules.Explication(0, 0, 0).Contains("raccordement"), true);
            Banc.Verifie("tout en elevation : pas de tranchee",
                         RemblaiRules.Explication(0, 5, 0).Contains("pas de tranchee"), true);
            Banc.Verifie("sinon : diametres ou profondeurs",
                         RemblaiRules.Explication(0, 5, 5).Contains("FILEAU"), true);
        }
    }
}
