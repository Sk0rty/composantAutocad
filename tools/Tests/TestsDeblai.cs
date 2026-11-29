using System;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// L'evacuation des deblais (`COTATION DEblai`).
    ///
    /// Toutes les valeurs viennent du classeur AROD : foisonnement 1,4, benne 6 m3,
    /// majoration de devis 1,1, Gravat (raboni) 110 EUR/m3, cadence 3 m/jour. Aucune n'est
    /// du F70-I, qui ne chiffre pas l'evacuation.
    ///
    /// Les deux temoins de ce fichier : le TERRASSE est le meme nombre que celui de
    /// RemblaiRules (une seule definition du deblai), et l'ARRONDI du devis est celui
    /// d'Excel et non celui de .NET -- 15 m3 terrasses donnent 17 m3 au devis, pas 16.
    /// </summary>
    internal static class TestsDeblai
    {
        internal static void Tout()
        {
            LesConstantes();
            LeTerrasse();
            LeFoisonne();
            LesBennes();
            LaQuantiteDuDevis();
            LeCout();
            LesJours();
            Verdicts();
            Lignes();
            LesTotaux();
            CeQuiEstDit();
            Bilans();
        }

        private static void LesConstantes()
        {
            Banc.Groupe("Deblai : les constantes du classeur");

            Banc.Verifie("foisonnement 1,4", DeblaiRules.Foisonnement, 1.4);
            Banc.Verifie("benne 6 m3", DeblaiRules.VolumeBenneM3, 6.0);
            Banc.Verifie("majoration de devis 1,1", DeblaiRules.MajorationDevis, 1.1);
            Banc.Verifie("gravat 110 EUR/m3", DeblaiRules.PrixGravatEuroM3, 110.0);
            Banc.Verifie("cadence 3 m/jour", DeblaiRules.CadenceTerrassementMJour, 3.0);

            // Les deux coefficients sont DIFFERENTS et ne doivent jamais etre confondus :
            // 1,4 est physique, 1,1 est commercial.
            Banc.Verifie("foisonnement et majoration ne sont pas le meme nombre",
                         DeblaiRules.Foisonnement == DeblaiRules.MajorationDevis, false);
            // L'ecart qu'une confusion couterait, chiffre dans le texte du passage.
            Banc.Verifie("confondre les deux ferait 27 % d'ecart",
                         Math.Round((DeblaiRules.Foisonnement / DeblaiRules.MajorationDevis
                                     - 1.0) * 100, 0), 27.0);
        }

        private static void LeTerrasse()
        {
            Banc.Groupe("Deblai : le volume terrasse (temoin)");

            // TEMOIN : une seule definition du deblai. DeblaiRules delegue a RemblaiRules,
            // et les deux rendent donc le meme nombre -- pas deux formules a maintenir.
            foreach (double largeur in new[] { 0.70, 1.50, 2.20 })
                foreach (double prof in new[] { 0.90, 1.60, 3.10 })
                    foreach (double lg in new[] { 0.0, 12.5, 100.0 })
                    {
                        Banc.Verifie("terrasse = deblai de RemblaiRules ("
                                     + largeur + "/" + prof + "/" + lg + ")",
                                     DeblaiRules.TerrasseM3(largeur, prof, lg),
                                     RemblaiRules.DeblaiM3(largeur, prof, lg));
                    }

            Banc.Verifie("0,70 x 1,60 x 100 -> 112 m3",
                         Math.Round(DeblaiRules.TerrasseM3(0.70, 1.60, 100.0), 6), 112.0);
            Banc.Verifie("largeur inconnue -> NaN",
                         double.IsNaN(DeblaiRules.TerrasseM3(double.NaN, 1.60, 100.0)),
                         true);
            Banc.Verifie("profondeur nulle -> NaN",
                         double.IsNaN(DeblaiRules.TerrasseM3(0.70, 0.0, 100.0)), true);
        }

        private static void LeFoisonne()
        {
            Banc.Groupe("Deblai : le volume foisonne");

            Banc.Verifie("100 m3 en place -> 140 m3 foisonnes",
                         Math.Round(DeblaiRules.FoisonneM3(100.0), 6), 140.0);
            Banc.Verifie("le foisonne est toujours plus grand que le terrasse",
                         DeblaiRules.FoisonneM3(112.0) > 112.0, true);
            Banc.Verifie("volume nul -> foisonne nul", DeblaiRules.FoisonneM3(0.0), 0.0);
            Banc.Verifie("terrasse inconnu -> NaN",
                         double.IsNaN(DeblaiRules.FoisonneM3(double.NaN)), true);
            Banc.Verifie("terrasse negatif -> NaN",
                         double.IsNaN(DeblaiRules.FoisonneM3(-1.0)), true);
            Banc.Verifie("terrasse infini -> NaN",
                         double.IsNaN(DeblaiRules.FoisonneM3(double.PositiveInfinity)),
                         true);
        }

        private static void LesBennes()
        {
            Banc.Groupe("Deblai : les bennes");

            // Arrondi AU-DESSUS : une benne est indivisible.
            Banc.Verifie("6 m3 -> 1 benne", DeblaiRules.Bennes(6.0), 1);
            Banc.Verifie("6,01 m3 -> 2 bennes", DeblaiRules.Bennes(6.01), 2);
            Banc.Verifie("0,5 m3 -> 1 benne quand meme", DeblaiRules.Bennes(0.5), 1);
            Banc.Verifie("140 m3 -> 24 bennes", DeblaiRules.Bennes(140.0), 24);

            // Le piege du ceil sur flottant, sur les multiples exacts de 6.
            for (int n = 1; n <= 25; n++)
            {
                Banc.Verifie("multiple exact " + n + " x 6 m3 -> " + n + " bennes",
                             DeblaiRules.Bennes(n * DeblaiRules.VolumeBenneM3), n);
            }

            // Les bennes se comptent sur le FOISONNE, pas sur le terrasse : l'ecart est
            // visible et c'est tout l'enjeu de l'ambiguite signalee.
            double terrasse = 100.0;
            int surTerrasse = DeblaiRules.Bennes(terrasse);
            int surFoisonne = DeblaiRules.Bennes(DeblaiRules.FoisonneM3(terrasse));
            Banc.Verifie("sur le terrasse : 17 bennes", surTerrasse, 17);
            Banc.Verifie("sur le foisonne : 24 bennes", surFoisonne, 24);
            Banc.Verifie("l'ambiguite de la source coute 7 bennes sur 100 m3",
                         surFoisonne - surTerrasse, 7);

            Banc.Verifie("volume nul -> 0 benne", DeblaiRules.Bennes(0.0), 0);
            Banc.Verifie("volume negatif -> 0 benne", DeblaiRules.Bennes(-1.0), 0);
            Banc.Verifie("volume inconnu -> 0 benne",
                         DeblaiRules.Bennes(double.NaN), 0);
        }

        private static void LaQuantiteDuDevis()
        {
            Banc.Groupe("Deblai : la quantite du devis (temoin d'arrondi)");

            // TEMOIN : l'arrondi est celui d'EXCEL, au plus loin de zero a la demie, et
            // non l'arrondi AU PAIR de .NET par defaut. 15 m3 terrasses donnent un produit
            // de 16,5 : Excel porte 17 au devis, Math.Round sans option porterait 16.
            Banc.Verifie("15 m3 terrasses -> 17 m3 au devis (Excel)",
                         DeblaiRules.QuantiteDevisM3(15.0), 17.0);
            Banc.Verifie("et Math.Round par defaut aurait dit 16",
                         Math.Round(15.0 * DeblaiRules.MajorationDevis, 0), 16.0);
            Banc.Verifie("l'ecart est bien d'un metre cube facture",
                         DeblaiRules.QuantiteDevisM3(15.0)
                         - Math.Round(15.0 * DeblaiRules.MajorationDevis, 0), 1.0);

            Banc.Verifie("100 m3 -> 110 m3 au devis",
                         DeblaiRules.QuantiteDevisM3(100.0), 110.0);
            Banc.Verifie("112 m3 -> 123 m3 au devis",
                         DeblaiRules.QuantiteDevisM3(112.0), 123.0);
            Banc.Verifie("la quantite du devis est un entier",
                         DeblaiRules.QuantiteDevisM3(112.0) % 1.0, 0.0);

            // Le devis majore MOINS que le foisonnement : les deux repondent a des
            // questions differentes.
            Banc.Verifie("la quantite du devis est sous le foisonne",
                         DeblaiRules.QuantiteDevisM3(100.0)
                         < DeblaiRules.FoisonneM3(100.0), true);
            Banc.Verifie("mais au-dessus du terrasse",
                         DeblaiRules.QuantiteDevisM3(100.0) > 100.0, true);

            Banc.Verifie("volume nul -> 0 au devis",
                         DeblaiRules.QuantiteDevisM3(0.0), 0.0);
            Banc.Verifie("terrasse inconnu -> NaN",
                         double.IsNaN(DeblaiRules.QuantiteDevisM3(double.NaN)), true);
        }

        private static void LeCout()
        {
            Banc.Groupe("Deblai : le cout indicatif");

            Banc.Verifie("110 m3 au devis -> 12 100 EUR",
                         Math.Round(DeblaiRules.CoutIndicatifEuro(110.0), 6), 12100.0);
            Banc.Verifie("le cout part de la quantite du DEVIS, pas du foisonne",
                         Math.Round(DeblaiRules.CoutIndicatifEuro(
                             DeblaiRules.QuantiteDevisM3(100.0)), 6),
                         Math.Round(110.0 * DeblaiRules.PrixGravatEuroM3, 6));
            Banc.Verifie("quantite nulle -> cout nul",
                         DeblaiRules.CoutIndicatifEuro(0.0), 0.0);
            Banc.Verifie("quantite inconnue -> NaN",
                         double.IsNaN(DeblaiRules.CoutIndicatifEuro(double.NaN)), true);
            Banc.Verifie("quantite negative -> NaN",
                         double.IsNaN(DeblaiRules.CoutIndicatifEuro(-1.0)), true);
        }

        private static void LesJours()
        {
            Banc.Groupe("Deblai : les jours de terrassement");

            Banc.Verifie("30 m a 3 m/jour -> 10 jours",
                         Math.Round(DeblaiRules.JoursTerrassement(30.0), 6), 10.0);
            // Le classeur n'arrondit PAS (C23 = C3/C22), donc on n'arrondit pas non plus.
            Banc.Verifie("10 m -> 3,33 jours, non arrondis",
                         Math.Round(DeblaiRules.JoursTerrassement(10.0), 2), 3.33);
            Banc.Verifie("longueur nulle -> 0 jour",
                         DeblaiRules.JoursTerrassement(0.0), 0.0);
            Banc.Verifie("longueur inconnue -> NaN",
                         double.IsNaN(DeblaiRules.JoursTerrassement(double.NaN)), true);
            Banc.Verifie("longueur negative -> NaN",
                         double.IsNaN(DeblaiRules.JoursTerrassement(-5.0)), true);
        }

        private static void Verdicts()
        {
            Banc.Groupe("Deblai : verdicts");

            Banc.Verifie("en elevation -> sans objet",
                         DeblaiRules.Juger(112.0, false), VerdictDeblai.SansObjet);
            Banc.Verifie("en elevation, meme sans volume -> sans objet",
                         DeblaiRules.Juger(double.NaN, false), VerdictDeblai.SansObjet);
            Banc.Verifie("volume inconnu -> indeterminee",
                         DeblaiRules.Juger(double.NaN, true), VerdictDeblai.Indeterminee);
            Banc.Verifie("volume nul -> indeterminee",
                         DeblaiRules.Juger(0.0, true), VerdictDeblai.Indeterminee);
            Banc.Verifie("volume infini -> indeterminee",
                         DeblaiRules.Juger(double.PositiveInfinity, true),
                         VerdictDeblai.Indeterminee);
            Banc.Verifie("112 m3 -> calcule",
                         DeblaiRules.Juger(112.0, true), VerdictDeblai.Calcule);
        }

        private static void Lignes()
        {
            Banc.Groupe("Deblai : lignes de releve");

            string l = DeblaiRules.Ligne("R1", 112.0, 156.8, 27, VerdictDeblai.Calcule);
            Banc.Verifie("la ligne nomme le repere", l.StartsWith("R1"), true);
            Banc.Verifie("elle donne le volume en place",
                         l.Contains("112.00 m3 en place"), true);
            Banc.Verifie("et le foisonne", l.Contains("156.80 m3 foisonnes"), true);
            Banc.Verifie("et les bennes", l.Contains("27 bennes"), true);

            string une = DeblaiRules.Ligne("R2", 4.0, 5.6, 1, VerdictDeblai.Calcule);
            Banc.Verifie("une seule benne : singulier", une.Contains("1 benne"), true);
            Banc.Verifie("et pas « bennes »", une.Contains("bennes"), false);

            string sansFoisonne = DeblaiRules.Ligne("R3", 112.0, double.NaN, 0,
                                                     VerdictDeblai.Calcule);
            Banc.Verifie("foisonne inconnu : le volume en place seul",
                         sansFoisonne.Contains("112.00 m3 en place"), true);
            Banc.Verifie("et aucun foisonne invente",
                         sansFoisonne.Contains("foisonnes"), false);
            Banc.Verifie("ni benne inventee", sansFoisonne.Contains("benne"), false);

            Banc.Verifie("sans objet : pas de ligne",
                         DeblaiRules.Ligne("R4", 112.0, 156.8, 27,
                                           VerdictDeblai.SansObjet), null);
            Banc.Verifie("indeterminee : pas de ligne",
                         DeblaiRules.Ligne("R4", double.NaN, double.NaN, 0,
                                           VerdictDeblai.Indeterminee), null);

            string sansRepere = DeblaiRules.Ligne("", 112.0, 156.8, 27,
                                                   VerdictDeblai.Calcule);
            Banc.Verifie("repere vide : la ligne commence par la mesure",
                         sansRepere.StartsWith("112.00"), true);
            Banc.Verifie("repere nul : pas de plantage",
                         DeblaiRules.Ligne(null, 112.0, 156.8, 27, VerdictDeblai.Calcule)
                             .StartsWith("112.00"), true);

            string[] textes =
            {
                l, une, sansFoisonne, sansRepere,
                DeblaiRules.NomVerdict(VerdictDeblai.Calcule),
                DeblaiRules.NomVerdict(VerdictDeblai.Indeterminee),
                DeblaiRules.NomVerdict(VerdictDeblai.SansObjet),
                DeblaiRules.Explication(VerdictDeblai.Indeterminee),
                DeblaiRules.Explication(VerdictDeblai.SansObjet),
                DeblaiRules.Total(112.0, 100.0),
                DeblaiRules.TroisVolumes, DeblaiRules.AmbiguiteBenne,
                DeblaiRules.PasDeReemploi, DeblaiRules.LargeurRetenue,
                DeblaiRules.PrixEtReserve, DeblaiRules.LesJours,
                DeblaiRules.DivergenceBoisage, DeblaiRules.HorsControle,
                DeblaiRules.PourquoiAucunDessin
            };
            foreach (string x in textes)
            {
                if (x == null) continue;
                int maxi = 0;
                foreach (char c in x) if (c > maxi) maxi = c;
                Banc.Verifie("aucun caractere au-dela de U+00FF ("
                             + x.Substring(0, Math.Min(22, x.Length)) + ")",
                             maxi <= 0xFF, true);
            }

            Banc.Verifie("le verdict calcule n'a pas d'explication a donner",
                         DeblaiRules.Explication(VerdictDeblai.Calcule), null);
        }

        private static void LesTotaux()
        {
            Banc.Groupe("Deblai : les totaux");

            string t = DeblaiRules.Total(112.0, 100.0);
            Banc.Verifie("le total donne le terrasse",
                         t.Contains("112.00 m3 terrasses en place"), true);
            Banc.Verifie("le foisonne avec son coefficient",
                         t.Contains("156.80 m3 foisonnes (x 1.4)"), true);
            Banc.Verifie("les bennes avec leur contenance",
                         t.Contains("27 bennes de 6 m3"), true);
            Banc.Verifie("la quantite du devis avec sa majoration",
                         t.Contains("123.00 m3 (terrasse x 1.1, arrondi)"), true);
            Banc.Verifie("le cout indicatif",
                         t.Contains("13530.00 EUR indicatifs a 110 EUR/m3"), true);
            Banc.Verifie("et les jours avec leur cadence",
                         t.Contains("33.33 jours a 3 m/jour"), true);

            // Les bennes du total se comptent bien sur le FOISONNE.
            Banc.Verifie("les bennes du total viennent du foisonne",
                         DeblaiRules.Bennes(DeblaiRules.FoisonneM3(112.0)), 27);

            string sansLongueur = DeblaiRules.Total(112.0, double.NaN);
            Banc.Verifie("longueur inconnue : pas de jours annonces",
                         sansLongueur.Contains("jours"), false);
            Banc.Verifie("mais les volumes restent",
                         sansLongueur.Contains("112.00 m3 terrasses"), true);

            Banc.Verifie("rien a evacuer -> null", DeblaiRules.Total(0.0, 100.0), null);
            Banc.Verifie("terrasse inconnu -> null",
                         DeblaiRules.Total(double.NaN, 100.0), null);
        }

        private static void CeQuiEstDit()
        {
            Banc.Groupe("Deblai : ce qui est dit, et les deux corrections");

            // Les trois volumes et leurs natures.
            Banc.Verifie("trois volumes pour trois questions",
                         DeblaiRules.TroisVolumes.Contains("TROIS VOLUMES"), true);
            Banc.Verifie("le 1,4 est dit PHYSIQUE",
                         DeblaiRules.TroisVolumes.Contains("PHYSIQUE"), true);
            Banc.Verifie("le 1,1 est dit COMMERCIAL",
                         DeblaiRules.TroisVolumes.Contains("COMMERCIALE"), true);
            Banc.Verifie("et le cout d'une confusion est chiffre",
                         DeblaiRules.TroisVolumes.Contains("27 %"), true);

            // L'ambiguite de la source : signalee, tranchee, et motivee.
            Banc.Verifie("l'ambiguite est annoncee",
                         DeblaiRules.AmbiguiteBenne.Contains("AMBIGUITE DE LA SOURCE"),
                         true);
            Banc.Verifie("elle est tranchee en faveur du foisonne",
                         DeblaiRules.AmbiguiteBenne.Contains("que le FOISONNE"), true);
            Banc.Verifie("avec la raison physique",
                         DeblaiRules.AmbiguiteBenne.Contains("terre remuee"), true);
            Banc.Verifie("et le classeur est renvoye a verification",
                         DeblaiRules.AmbiguiteBenne.Contains("FORMULE CASSEE"), true);

            // CORRECTION 1 : le reemploi. La prescription se tait, le devis tranche.
            Banc.Verifie("le reemploi : la prescription se tait",
                         DeblaiRules.PasDeReemploi.Contains("ne dit pas"), true);
            Banc.Verifie("mais le devis AROD tranche",
                         DeblaiRules.PasDeReemploi.Contains("AUCUN REEMPLOI"), true);
            Banc.Verifie("et REMblai est nomme comme le passage corrige",
                         DeblaiRules.PasDeReemploi.Contains("COTATION REMblai"), true);
            Banc.Verifie("le statut de cette reponse est dit : chiffrage, pas regle de l'art",
                         DeblaiRules.PasDeReemploi.Contains("pas une regle de l'art"), true);

            // CORRECTION 2 : les jours. COMpactage disait qu'aucune geometrie ne les donne.
            Banc.Verifie("les jours se deduisent",
                         DeblaiRules.LesJours.Contains("SE DEDUISENT"), true);
            Banc.Verifie("et COMpactage est nomme comme le passage corrige",
                         DeblaiRules.LesJours.Contains("COTATION COMpactage"), true);
            Banc.Verifie("la correction est assumee",
                         DeblaiRules.LesJours.Contains("C'etait trop fort"), true);
            Banc.Verifie("et ce qui reste hors sources est precise",
                         DeblaiRules.LesJours.Contains("loue sur cette meme duree"), true);

            // La largeur : le referentiel arbitre contre son propre classeur.
            Banc.Verifie("la largeur est celle du Tableau 11",
                         DeblaiRules.LargeurRetenue.Contains("TABLEAU 11"), true);
            Banc.Verifie("le 0,5 m du classeur est nomme",
                         DeblaiRules.LargeurRetenue.Contains("0,5 m"), true);
            Banc.Verifie("et c'est le referentiel qui arbitre, pas moi",
                         DeblaiRules.LargeurRetenue.Contains("RECALER IMPERATIVEMENT"),
                         true);
            Banc.Verifie("le volume est annonce plus grand que celui du classeur",
                         DeblaiRules.LargeurRetenue.Contains("PLUS GRAND"), true);

            // Le prix, et la reserve que le referentiel y attache lui-meme.
            Banc.Verifie("le prix est utilisable",
                         DeblaiRules.PrixEtReserve.Contains("UN PRIX, ENFIN"), true);
            Banc.Verifie("la ligne source est citee",
                         DeblaiRules.PrixEtReserve.Contains("Gravat (raboni)"), true);
            Banc.Verifie("la reserve du referentiel est reprise",
                         DeblaiRules.PrixEtReserve.Contains("Estimation seulement"), true);
            Banc.Verifie("et la ligne benne a 300 EUR est ecartee avec sa raison",
                         DeblaiRules.PrixEtReserve.Contains("n'est PAS employee"), true);
            Banc.Verifie("les trois refus precedents sont rappeles",
                         DeblaiRules.PrixEtReserve.Contains("trois refus de chiffrer"),
                         true);
            // Complete depuis : le statut de ce prix -- un cout de REVIENT -- et le renvoi
            // au passage qui donne la chaine jusqu'au prix de devis.
            Banc.Verifie("le prix est dit cout de revient",
                         DeblaiRules.PrixEtReserve.Contains("COUT DE REVIENT"), true);
            Banc.Verifie("et renvoie au passage qui donne la chaine",
                         DeblaiRules.PrixEtReserve.Contains("COTATION ESSais"), true);

            // La divergence trouvee en chemin, hors champ mais signalee.
            Banc.Verifie("la divergence de boisage est signalee",
                         DeblaiRules.DivergenceBoisage.Contains("1,4 m"), true);
            Banc.Verifie("contre les 1,30 m du decret",
                         DeblaiRules.DivergenceBoisage.Contains("1,30 m"), true);
            Banc.Verifie("le decret est dit primer",
                         DeblaiRules.DivergenceBoisage.Contains("Le decret prime"), true);
            Banc.Verifie("et Tranchee est dit rester sur 1,30 m",
                         DeblaiRules.DivergenceBoisage.Contains(
                             "COTATION Tranchee reste sur 1,30 m"), true);
            // Et le seuil du decret n'a pas bouge dans le code qui l'applique.
            Banc.Verifie("TrancheeRules applique bien 1,30 m",
                         TrancheeRules.ProfondeurBlindageM, 1.30);

            Banc.Verifie("la nature du sol evacue est dite hors sources",
                         DeblaiRules.HorsControle.Contains("NATURE du sol evacue"), true);
            Banc.Verifie("ce passage dit combien sort, pas ou cela va",
                         DeblaiRules.HorsControle.Contains("COMBIEN sort"), true);
            Banc.Verifie("le passage dit qu'il ne dessine rien",
                         DeblaiRules.PourquoiAucunDessin.Contains("ne DESSINE rien"), true);
        }

        private static void Bilans()
        {
            Banc.Groupe("Deblai : bilans");

            Banc.Verifie("bilan nul -> null", DeblaiRules.Bilan(null), null);

            BilanDeblai vide = new BilanDeblai();
            Banc.Verifie("rien d'examine : le bilan le dit",
                         DeblaiRules.Bilan(vide).Contains("aucune canalisation"), true);
            vide.Examinees = 4;
            Banc.Verifie("examine mais rien a dire -> rien a signaler",
                         DeblaiRules.Bilan(vide), "Rien a signaler.");

            BilanDeblai b = new BilanDeblai
            {
                Relevees = 3, Indeterminees = 1, SansObjet = 2, Examinees = 6
            };
            string s = DeblaiRules.Bilan(b);
            Banc.Verifie("le pluriel des releves", s.Contains("3 deblais releves"), true);
            Banc.Verifie("les incalculables", s.Contains("1 incalculable"), true);
            Banc.Verifie("et les elevations", s.Contains("2 en elevation"), true);

            BilanDeblai un = new BilanDeblai { Relevees = 1, Examinees = 1 };
            Banc.Verifie("un seul releve : singulier",
                         DeblaiRules.Bilan(un), "1 deblai releve");

            Banc.Verifie("des releves : pas d'explication a donner",
                         DeblaiRules.Explication(3, 6, 4), null);
            Banc.Verifie("rien d'examine : le reseau est en cause",
                         DeblaiRules.Explication(0, 0, 0).Contains("raccordement"), true);
            Banc.Verifie("tout en elevation : pas de deblai",
                         DeblaiRules.Explication(0, 5, 0).Contains("pas de deblai"), true);
            Banc.Verifie("sinon : diametres ou profondeurs",
                         DeblaiRules.Explication(0, 5, 5).Contains("FILEAU"), true);
        }
    }
}
