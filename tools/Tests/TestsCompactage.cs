using System;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// Le compactage (`COTATION COMpactage`).
    ///
    /// L'epaisseur de couche -- 0,20 m -- vient du BORDEREAU TYPE AROD (« Remblaiement et
    /// compactage par couches de 20 cm »), pas du F70-I, qui renvoie l'objectif de
    /// densification au CCTP sans chiffrer la couche. Deux autorites differentes : il faut
    /// dire laquelle parle.
    ///
    /// Le temoin central de ce fichier est la DEDUCTION DU SEUIL : la methode adaptee est
    /// deduite du verdict de couverture, jamais remesuree, et la deduction coincide au
    /// centimetre avec les 0,80 m du F70-I p.70 sur tout le balayage.
    /// </summary>
    internal static class TestsCompactage
    {
        internal static void Tout()
        {
            LesCouches();
            LaDerniereCouche();
            LeSeuilDeduit();
            Verdicts();
            Lignes();
            LesDeuxZones();
            CeQuiNestPasDit();
            Bilans();
        }

        private static void LesCouches()
        {
            Banc.Groupe("Compactage : le nombre de couches");

            Banc.Verifie("l'epaisseur de couche est celle du bordereau AROD",
                         CompactageRules.EpaisseurCoucheM, 0.20);

            // Arrondi AU-DESSUS : une hauteur de 0,85 m demande cinq couches, pas quatre.
            Banc.Verifie("0,85 m -> 5 couches", CompactageRules.Couches(0.85), 5);
            Banc.Verifie("0,80 m tombe juste -> 4 couches",
                         CompactageRules.Couches(0.80), 4);
            Banc.Verifie("0,81 m -> 5 couches", CompactageRules.Couches(0.81), 5);
            Banc.Verifie("0,20 m -> 1 couche", CompactageRules.Couches(0.20), 1);
            Banc.Verifie("0,01 m -> 1 couche quand meme",
                         CompactageRules.Couches(0.01), 1);

            // Le multiple exact ne doit PAS donner une couche de trop : c'est le piege
            // classique du ceil sur un flottant, 0,60/0,20 pouvant valoir 3,0000000000004.
            for (int n = 1; n <= 30; n++)
            {
                double h = n * CompactageRules.EpaisseurCoucheM;
                Banc.Verifie("multiple exact " + n + " x 0,20 m -> " + n + " couches",
                             CompactageRules.Couches(h), n);
            }

            // Rien a compacter : zero, et zero ne distingue pas « rien » de « inconnu ».
            Banc.Verifie("hauteur nulle -> 0 couche", CompactageRules.Couches(0.0), 0);
            Banc.Verifie("hauteur negative -> 0 couche",
                         CompactageRules.Couches(-0.05), 0);
            Banc.Verifie("hauteur inconnue -> 0 couche",
                         CompactageRules.Couches(double.NaN), 0);
            Banc.Verifie("hauteur infinie -> 0 couche",
                         CompactageRules.Couches(double.PositiveInfinity), 0);
        }

        private static void LaDerniereCouche()
        {
            Banc.Groupe("Compactage : la derniere couche");

            // 0,85 m = quatre couches pleines + 0,05 m.
            Banc.Verifie("0,85 m : derniere couche de 0,05 m",
                         Math.Round(CompactageRules.DerniereCoucheM(0.85), 6), 0.05);
            // Un multiple exact : la derniere est PLEINE, pas nulle.
            Banc.Verifie("0,80 m : derniere couche pleine",
                         Math.Round(CompactageRules.DerniereCoucheM(0.80), 6), 0.20);
            Banc.Verifie("0,20 m : la seule couche est pleine",
                         Math.Round(CompactageRules.DerniereCoucheM(0.20), 6), 0.20);
            Banc.Verifie("0,01 m : la seule couche fait 0,01 m",
                         Math.Round(CompactageRules.DerniereCoucheM(0.01), 6), 0.01);

            // Les couches pleines plus la derniere refont la hauteur, toujours.
            foreach (double h in new[] { 0.07, 0.20, 0.33, 0.85, 1.42, 2.60 })
            {
                int n = CompactageRules.Couches(h);
                double somme = (n - 1) * CompactageRules.EpaisseurCoucheM
                             + CompactageRules.DerniereCoucheM(h);
                Banc.Verifie("les couches refont la hauteur (" + h + ")",
                             Math.Round(somme, 9), Math.Round(h, 9));
            }

            Banc.Verifie("pas de couche -> NaN",
                         double.IsNaN(CompactageRules.DerniereCoucheM(0.0)), true);
            Banc.Verifie("hauteur inconnue -> NaN",
                         double.IsNaN(CompactageRules.DerniereCoucheM(double.NaN)), true);
        }

        private static void LeSeuilDeduit()
        {
            Banc.Groupe("Compactage : le seuil deduit (temoin)");

            // Le temoin : la methode adaptee est DEDUITE du verdict de couverture, jamais
            // remesuree -- et la deduction coincide exactement avec les 0,80 m du F70-I
            // p.70, sur tout le balayage, au centimetre.
            int cas = 0;
            for (int cm = 0; cm <= 150; cm++)
            {
                double couverture = cm / 100.0;
                VerdictCouverture vc = CouvertureRules.Juger(couverture, true);
                bool attendu = couverture < CouvertureRules.MiniChausseeM - 1e-9;
                if (CompactageRules.MethodeAdaptee(vc) != attendu)
                {
                    Banc.Verifie("deduction fausse a " + couverture + " m ("
                                 + vc + ")", CompactageRules.MethodeAdaptee(vc), attendu);
                }
                else cas++;
            }
            Banc.Verifie("la deduction coincide avec les 0,80 m sur 151 centimetres",
                         cas, 151);

            // Pile au seuil : conforme, donc pas de methode adaptee.
            Banc.Verifie("pile a 0,80 m : compactage courant",
                         CompactageRules.MethodeAdaptee(
                             CouvertureRules.Juger(CouvertureRules.MiniChausseeM, true)),
                         false);
            Banc.Verifie("un centimetre sous : methode adaptee",
                         CompactageRules.MethodeAdaptee(
                             CouvertureRules.Juger(CouvertureRules.MiniChausseeM - 0.01,
                                                   true)), true);

            // Les verdicts qui ne sont pas une mesure ne declenchent rien.
            Banc.Verifie("sans objet ne declenche pas de methode adaptee",
                         CompactageRules.MethodeAdaptee(VerdictCouverture.SansObjet), false);
            Banc.Verifie("indeterminee non plus",
                         CompactageRules.MethodeAdaptee(VerdictCouverture.Indeterminee),
                         false);
        }

        private static void Verdicts()
        {
            Banc.Groupe("Compactage : verdicts");

            Banc.Verifie("en elevation -> sans objet",
                         CompactageRules.Juger(VerdictCouverture.Conforme, false),
                         VerdictCompactage.SansObjet);
            Banc.Verifie("couverture indeterminee -> indeterminee",
                         CompactageRules.Juger(VerdictCouverture.Indeterminee, true),
                         VerdictCompactage.Indeterminee);
            Banc.Verifie("couverture sans objet mais enterree -> indeterminee",
                         CompactageRules.Juger(VerdictCouverture.SansObjet, true),
                         VerdictCompactage.Indeterminee);
            Banc.Verifie("couverture conforme -> courant",
                         CompactageRules.Juger(VerdictCouverture.Conforme, true),
                         VerdictCompactage.Courant);
            Banc.Verifie("sous chaussee -> methode adaptee",
                         CompactageRules.Juger(VerdictCouverture.SousChaussee, true),
                         VerdictCompactage.MethodeAdaptee);
            Banc.Verifie("conditions speciales -> methode adaptee",
                         CompactageRules.Juger(VerdictCouverture.ConditionsSpeciales, true),
                         VerdictCompactage.MethodeAdaptee);
            Banc.Verifie("sans grillage -> methode adaptee",
                         CompactageRules.Juger(VerdictCouverture.SansGrillage, true),
                         VerdictCompactage.MethodeAdaptee);
            Banc.Verifie("decouverte -> methode adaptee",
                         CompactageRules.Juger(VerdictCouverture.Decouverte, true),
                         VerdictCompactage.MethodeAdaptee);
        }

        private static void Lignes()
        {
            Banc.Groupe("Compactage : lignes de releve");

            string l = CompactageRules.Ligne("R1", 3, 5, 0.05,
                                             VerdictCompactage.Courant, false);
            Banc.Verifie("la ligne nomme le repere", l.StartsWith("R1"), true);
            Banc.Verifie("elle donne le total", l.Contains("8 couches de 0.2 m"), true);
            Banc.Verifie("et la repartition des deux zones",
                         l.Contains("(3 enrobage + 5 remblai)"), true);
            Banc.Verifie("et la derniere couche quand elle est partielle",
                         l.Contains("derniere 0.05 m"), true);
            Banc.Verifie("sans retrait de blindage quand il n'y en a pas",
                         l.Contains("blindage"), false);
            Banc.Verifie("sans methode adaptee quand la couverture tient",
                         l.Contains("methode adaptee"), false);

            // Derniere couche pleine : on ne l'ecrit pas, elle n'apprend rien.
            string pleine = CompactageRules.Ligne("R2", 2, 4, 0.20,
                                                  VerdictCompactage.Courant, false);
            Banc.Verifie("derniere couche pleine : pas ecrite",
                         pleine.Contains("derniere"), false);

            // Le couplage : autant de retraits de blindage que de couches de remblai.
            string blinde = CompactageRules.Ligne("R3", 2, 6, 0.10,
                                                  VerdictCompactage.Courant, true);
            Banc.Verifie("blindage : autant de retraits que de couches de remblai",
                         blinde.Contains("6 retraits de blindage"), true);
            string blindeUn = CompactageRules.Ligne("R4", 2, 1, 0.20,
                                                    VerdictCompactage.Courant, true);
            Banc.Verifie("une seule couche de remblai : singulier",
                         blindeUn.Contains("1 retrait de blindage"), true);
            // Blindage mais pas de remblai : rien a retirer par couche de remblai.
            string blindeSansRemblai = CompactageRules.Ligne("R5", 3, 0, 0.20,
                                                             VerdictCompactage.Courant, true);
            Banc.Verifie("blindage sans couche de remblai : aucun retrait annonce",
                         blindeSansRemblai.Contains("retrait"), false);
            Banc.Verifie("et pas de repartition a afficher sur une seule zone",
                         blindeSansRemblai.Contains("enrobage +"), false);

            string adapte = CompactageRules.Ligne("R6", 1, 1, 0.20,
                                                  VerdictCompactage.MethodeAdaptee, false);
            Banc.Verifie("methode adaptee : la ligne le dit",
                         adapte.Contains("methode adaptee a preciser au marche"), true);

            Banc.Verifie("sans objet : pas de ligne",
                         CompactageRules.Ligne("R7", 3, 5, 0.05,
                                               VerdictCompactage.SansObjet, false), null);
            Banc.Verifie("indeterminee : pas de ligne",
                         CompactageRules.Ligne("R7", 0, 0, double.NaN,
                                               VerdictCompactage.Indeterminee, false), null);
            Banc.Verifie("aucune couche : pas de ligne non plus",
                         CompactageRules.Ligne("R7", 0, 0, double.NaN,
                                               VerdictCompactage.Courant, false), null);

            string sansRepere = CompactageRules.Ligne("", 3, 5, 0.05,
                                                      VerdictCompactage.Courant, false);
            Banc.Verifie("repere vide : la ligne commence par le compte",
                         sansRepere.StartsWith("8 couches"), true);
            Banc.Verifie("repere nul : pas de plantage",
                         CompactageRules.Ligne(null, 3, 5, 0.05,
                                               VerdictCompactage.Courant, false)
                             .StartsWith("8 couches"), true);

            string[] textes =
            {
                l, pleine, blinde, blindeUn, blindeSansRemblai, adapte, sansRepere,
                CompactageRules.NomVerdict(VerdictCompactage.Courant),
                CompactageRules.NomVerdict(VerdictCompactage.MethodeAdaptee),
                CompactageRules.NomVerdict(VerdictCompactage.Indeterminee),
                CompactageRules.NomVerdict(VerdictCompactage.SansObjet),
                CompactageRules.Explication(VerdictCompactage.MethodeAdaptee),
                CompactageRules.Explication(VerdictCompactage.Indeterminee),
                CompactageRules.Explication(VerdictCompactage.SansObjet),
                CompactageRules.Total(42, 18),
                CompactageRules.SourceEpaisseur, CompactageRules.DeuxZones,
                CompactageRules.LargeurEtCompactage, CompactageRules.RetraitBlindage,
                CompactageRules.Objectif, CompactageRules.Materiel,
                CompactageRules.Reserve, CompactageRules.HorsControle,
                CompactageRules.PourquoiAucunDessin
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

            Banc.Verifie("le verdict courant n'a pas d'explication a donner",
                         CompactageRules.Explication(VerdictCompactage.Courant), null);
        }

        private static void LesDeuxZones()
        {
            Banc.Groupe("Compactage : les deux zones, sur de vraies hauteurs");

            // Un cas complet : Fe 1,50 m, Dext 200, sol normal.
            double fe = 1.50, dext = 200;
            NatureSol sol = NatureSol.Normal;
            double couverture = CouvertureRules.Couverture(fe, dext);
            double hEnrobage = EnrobageRules.HauteurM(sol, dext);
            double hRemblai = RemblaiRules.HauteurM(couverture);

            int cE = CompactageRules.Couches(hEnrobage);
            int cR = CompactageRules.Couches(hRemblai);
            Banc.Verifie("enrobage 0,45 m -> 3 couches", cE, 3);
            Banc.Verifie("remblai 1,15 m -> 6 couches", cR, 6);

            // Les deux comptes separes peuvent depasser le compte de la fouille entiere :
            // chaque zone arrondit sa propre derniere couche au-dessus. C'est VOULU --
            // on ne compacte pas a cheval sur la generatrice superieure.
            int cFouille = CompactageRules.Couches(
                LitDePoseRules.Fouille(fe, sol));
            Banc.Verifie("deux zones comptees separement >= la fouille d'un bloc",
                         cE + cR >= cFouille, true);
            Banc.Verifie("et la difference ne depasse pas une couche",
                         cE + cR - cFouille <= 1, true);

            // Le compte part des hauteurs des deux autres passages, jamais d'une mesure
            // refaite ici : temoin que les trois lisent la meme geometrie.
            Banc.Verifie("l'enrobage vient de EnrobageRules",
                         Math.Round(hEnrobage, 6),
                         Math.Round(LitDePoseRules.Epaisseur(sol) + dext / 1000.0
                                    + CouvertureRules.RemblaiInitialM, 6));
            Banc.Verifie("le remblai vient de RemblaiRules",
                         Math.Round(hRemblai, 6),
                         Math.Round(couverture - CouvertureRules.RemblaiInitialM, 6));
        }

        private static void CeQuiNestPasDit()
        {
            Banc.Groupe("Compactage : ce qui est dit et ce qui ne l'est pas");

            // La source des 20 cm, et son autorite -- c'est le point delicat.
            Banc.Verifie("les 20 cm viennent du bordereau AROD",
                         CompactageRules.SourceEpaisseur.Contains("BORDEREAU TYPE AROD"),
                         true);
            Banc.Verifie("et PAS du F70-I, dit explicitement",
                         CompactageRules.SourceEpaisseur.Contains("PAS du F70-I"), true);
            Banc.Verifie("l'autorite de la valeur est relativisee",
                         CompactageRules.SourceEpaisseur.Contains("pas l'autorite d'une"
                                                                 + " valeur normative"),
                         true);
            Banc.Verifie("et la correction de REMblai est assumee, pas effacee",
                         CompactageRules.SourceEpaisseur.Contains("c'etait faux"), true);

            // Et REMblai ne porte plus l'affirmation fausse.
            Banc.Verifie("REMblai ne dit plus que l'epaisseur n'est pas chiffree",
                         RemblaiRules.HorsControle.Contains("epaisseur des couches"), false);
            Banc.Verifie("il renvoie desormais au bordereau et au compactage",
                         RemblaiRules.HorsControle.Contains("0,20 m au bordereau type AROD"),
                         true);
            Banc.Verifie("et son rappel de compactage aussi",
                         RemblaiRules.Compactage.Contains("COTATION COMpactage"), true);

            // Les deux zones.
            Banc.Verifie("les deux zones sont distinguees",
                         CompactageRules.DeuxZones.Contains("DEUX ZONES"), true);
            Banc.Verifie("et l'exigence propre a l'enrobage nommee",
                         CompactageRules.DeuxZones.Contains("SANS ENDOMMAGER LE TUYAU"),
                         true);

            // La largeur comme donnee de compactage : la trouvaille du F70-I S6.7.4.
            Banc.Verifie("la largeur est dite donnee de compactage",
                         CompactageRules.LargeurEtCompactage.Contains(
                             "DONNEE DE COMPACTAGE"), true);
            Banc.Verifie("avec sa source S6.7.4 p.126",
                         CompactageRules.LargeurEtCompactage.Contains("S6.7.4"), true);
            Banc.Verifie("et le fait qu'elle depasse les minima NF EN 1610 pour cela",
                         CompactageRules.LargeurEtCompactage.Contains("NF EN 1610"), true);

            // Le couplage blindage / couches.
            Banc.Verifie("le couplage blindage-compactage est dit",
                         CompactageRules.RetraitBlindage.Contains("COUPLES"), true);
            Banc.Verifie("retrait par couche AVANT compactage",
                         CompactageRules.RetraitBlindage.Contains("AVANT compactage"), true);
            Banc.Verifie("et la consequence que ni l'un ni l'autre ne tire seul",
                         CompactageRules.RetraitBlindage.Contains("nombre d'operations de"
                                                                 + " retrait"), true);

            // Renvoye au marche n'est pas absent des sources : la nuance est tenue.
            Banc.Verifie("l'objectif est renvoye au CCTP",
                         CompactageRules.Objectif.Contains("CCTP"), true);
            Banc.Verifie("et la nuance absent / renvoye est tenue",
                         CompactageRules.Objectif.Contains("DESIGNE"), true);

            // Le materiel : prix net, unite nette, quantite manquante.
            Banc.Verifie("la pilonneuse est citee avec son prix",
                         CompactageRules.Materiel.Contains("30 EUR"), true);
            Banc.Verifie("la plaque vibrante aussi",
                         CompactageRules.Materiel.Contains("56 EUR"), true);
            Banc.Verifie("par jour de location",
                         CompactageRules.Materiel.Contains("PAR JOUR DE LOCATION"), true);
            Banc.Verifie("c'est la quantite -- des jours -- qui manque, pas le prix",
                         CompactageRules.Materiel.Contains("un nombre de JOURS -- qui"
                                                           + " manque"), true);
            // CORRECTION assumee : ce passage a d'abord dit qu'aucune geometrie ne donne
            // de jours. Le referentiel donne une cadence de 3 m/jour, dont DEblai tire les
            // jours de terrassement -- seule la duree de location du compacteur reste
            // hors sources.
            Banc.Verifie("la correction sur les jours est assumee dans le texte",
                         CompactageRules.Materiel.Contains("c'etait trop fort"), true);
            Banc.Verifie("et renvoie au passage qui les calcule",
                         CompactageRules.Materiel.Contains("COTATION DEblai"), true);
            Banc.Verifie("en bornant ce qui reste inconnu",
                         CompactageRules.Materiel.Contains("loue sur cette meme duree"),
                         true);
            Banc.Verifie("et le defaut est du cote du plan, pas du referentiel",
                         CompactageRules.Materiel.Contains("du cote du PLAN"), true);
            Banc.Verifie("le forfait du bordereau est dit",
                         CompactageRules.Materiel.Contains("FORFAIT, quantite 1"), true);
            Banc.Verifie("et sa consequence : le chantier, pas le devis",
                         CompactageRules.Materiel.Contains("change le CHANTIER, pas"
                                                          + " le devis"), true);

            // La reserve sur le compte lui-meme.
            Banc.Verifie("le compte est un ordre de passes",
                         CompactageRules.Reserve.Contains("ORDRE DE PASSES"), true);
            Banc.Verifie("et il herite des reserves des hauteurs",
                         CompactageRules.Reserve.Contains("majorante"), true);

            Banc.Verifie("ce qui n'est pas controle est nomme",
                         CompactageRules.HorsControle.Contains("COMBIEN de couches et OU"),
                         true);
            Banc.Verifie("le passage dit qu'il ne dessine rien",
                         CompactageRules.PourquoiAucunDessin.Contains("ne DESSINE rien"),
                         true);
            Banc.Verifie("et nomme les quatre passages de mise en oeuvre",
                         CompactageRules.PourquoiAucunDessin.Contains("quatre passages"),
                         true);

            // Les totaux.
            string t = CompactageRules.Total(42, 18);
            Banc.Verifie("le total donne les couches", t.Contains("42 couches"), true);
            Banc.Verifie("et celles qui suivent un retrait de blindage",
                         t.Contains("dont 18"), true);
            Banc.Verifie("sans blindage : pas de « dont »",
                         CompactageRules.Total(42, 0).Contains("dont"), false);
            Banc.Verifie("aucune couche -> null", CompactageRules.Total(0, 0), null);
            Banc.Verifie("une seule couche : singulier",
                         CompactageRules.Total(1, 0).Contains("1 couche de"), true);
        }

        private static void Bilans()
        {
            Banc.Groupe("Compactage : bilans");

            Banc.Verifie("bilan nul -> null", CompactageRules.Bilan(null), null);

            BilanCompactage vide = new BilanCompactage();
            Banc.Verifie("rien d'examine : le bilan le dit",
                         CompactageRules.Bilan(vide).Contains("aucune canalisation"), true);
            vide.Examinees = 4;
            Banc.Verifie("examine mais rien a dire -> rien a signaler",
                         CompactageRules.Bilan(vide), "Rien a signaler.");

            BilanCompactage b = new BilanCompactage
            {
                Relevees = 3, MethodeAdaptee = 2, Blindees = 1,
                Indeterminees = 1, SansObjet = 2, Examinees = 9
            };
            string s = CompactageRules.Bilan(b);
            Banc.Verifie("le pluriel des tranchees", s.Contains("3 tranchees relevees"),
                         true);
            Banc.Verifie("le pluriel des methodes",
                         s.Contains("2 methodes adaptees a preciser"), true);
            Banc.Verifie("les blindees", s.Contains("1 avec retrait de blindage"), true);
            Banc.Verifie("les incalculables", s.Contains("1 incalculable"), true);
            Banc.Verifie("et les elevations", s.Contains("2 en elevation"), true);

            BilanCompactage un = new BilanCompactage { Relevees = 1, Examinees = 1 };
            Banc.Verifie("une seule : singulier",
                         CompactageRules.Bilan(un), "1 tranchee relevee");

            Banc.Verifie("des releves : pas d'explication a donner",
                         CompactageRules.Explication(3, 9, 7), null);
            Banc.Verifie("rien d'examine : le reseau est en cause",
                         CompactageRules.Explication(0, 0, 0).Contains("raccordement"),
                         true);
            Banc.Verifie("tout en elevation : pas de tranchee",
                         CompactageRules.Explication(0, 5, 0).Contains("pas de tranchee"),
                         true);
            Banc.Verifie("sinon : diametres ou profondeurs",
                         CompactageRules.Explication(0, 5, 5).Contains("FILEAU"), true);
        }
    }
}
