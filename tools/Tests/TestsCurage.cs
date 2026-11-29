using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules;
using AutoCADExtensions.Modules.Assainissement;
using AutoCADExtensions.Modules.Canalisations;

namespace ArodTests
{
    /// <summary>
    /// Le curage (`COTATION CUrage`).
    ///
    /// Le mot designe TROIS choses que le referentiel distingue : l'AUTO-CURAGE (une
    /// vitesse, calculable ici), le CURAGE PREALABLE a l'ITV (un champ du rapport Canalyse,
    /// hors dessin) et l'HYDROCURAGE comme travaux (localisable depuis les observations
    /// marquees).
    ///
    /// Le temoin central : la vitesse a pleine section se calcule SANS DEBIT --
    /// V = Ks x Rh^(2/3) x i^(1/2) avec Rh = D/4 --, et le coefficient Ks ne depend PAS du
    /// materiau, parce que le biofilm domine la rugosite d'un reseau en service.
    /// </summary>
    internal static class TestsCurage
    {
        internal static void Tout()
        {
            LesConstantes();
            LaVitesse();
            LesSeuils();
            Verdicts();
            LesLignes();
            LHydrocurage();
            LesPrix();
            CeQuiEstDit();
            Bilans();
        }

        private static void LesConstantes()
        {
            Banc.Groupe("Curage : les constantes");

            Banc.Verifie("Ks de calcul : 70", CurageRules.KsDefaut, 70.0);
            Banc.Verifie("borne haute de la plage : 80", CurageRules.KsHaut, 80.0);
            Banc.Verifie("auto-curage EU : 0,70 m/s", CurageRules.VitesseMiniEuMs, 0.70);
            Banc.Verifie("extreme rigueur : 0,50 m/s",
                         CurageRules.VitesseExtremeRigueurMs, 0.50);
            Banc.Verifie("auto-curage EP : 1,00 m/s", CurageRules.VitesseMiniEpMs, 1.00);
            Banc.Verifie("abrasion au-dela de 4 m/s", CurageRules.VitesseMaxMs, 4.00);
            Banc.Verifie("curage sous-traite : 2100 EUR/jour",
                         CurageRules.CurageEuroJour, 2100.0);
            Banc.Verifie("robotique : 80 EUR/unite",
                         CurageRules.RobotiqueEuroUnite, 80.0);

            // Le Ks de calcul est la BORNE BASSE de la plage : valeur prudente.
            Banc.Verifie("le Ks de calcul est la borne basse, donc prudent",
                         CurageRules.KsDefaut < CurageRules.KsHaut, true);
            // Et les seuils s'ordonnent comme le referentiel les pose.
            Banc.Verifie("extreme rigueur sous le seuil EU",
                         CurageRules.VitesseExtremeRigueurMs
                         < CurageRules.VitesseMiniEuMs, true);
            Banc.Verifie("seuil EU sous le seuil EP",
                         CurageRules.VitesseMiniEuMs < CurageRules.VitesseMiniEpMs, true);
            Banc.Verifie("et tous sous le plafond d'abrasion",
                         CurageRules.VitesseMiniEpMs < CurageRules.VitesseMaxMs, true);
        }

        private static void LaVitesse()
        {
            Banc.Groupe("Curage : la vitesse a pleine section (temoin)");

            // TEMOIN : le calcul ne demande AUCUN debit -- seulement Ks, D et la pente.
            // Valeurs verifiees a la main : V = 70 x (D/4000)^(2/3) x sqrt(p/100).
            Banc.Verifie("D200 a 2 % -> 1,34 m/s",
                         Math.Round(CurageRules.VitessePleineSectionMs(200, 2.0), 2), 1.34);
            Banc.Verifie("D125 a 1 % -> 0,69 m/s",
                         Math.Round(CurageRules.VitessePleineSectionMs(125, 1.0), 2), 0.69);
            Banc.Verifie("D315 a 0,5 % -> 0,91 m/s",
                         Math.Round(CurageRules.VitessePleineSectionMs(315, 0.5), 2), 0.91);
            Banc.Verifie("D160 a 3 % -> 1,42 m/s",
                         Math.Round(CurageRules.VitessePleineSectionMs(160, 3.0), 2), 1.42);

            // La formule est bien celle du referentiel, re-ecrite a cote.
            double attendu = CurageRules.KsDefaut
                           * Math.Pow(0.200 / 4.0, 2.0 / 3.0) * Math.Sqrt(0.02);
            Banc.Verifie("la formule est V = Ks x (D/4)^(2/3) x racine(i)",
                         Math.Round(CurageRules.VitessePleineSectionMs(200, 2.0), 9),
                         Math.Round(attendu, 9));

            // La vitesse croit avec le diametre ET avec la pente : les deux sens comptent,
            // parce qu'un petit tuyau a faible pente est le cas qui depose.
            Banc.Verifie("a pente egale, un plus gros diametre va plus vite",
                         CurageRules.VitessePleineSectionMs(315, 1.0)
                         > CurageRules.VitessePleineSectionMs(125, 1.0), true);
            Banc.Verifie("a diametre egal, une plus forte pente va plus vite",
                         CurageRules.VitessePleineSectionMs(200, 3.0)
                         > CurageRules.VitessePleineSectionMs(200, 1.0), true);

            // Quadrupler la pente double la vitesse : la racine carree, verifiee.
            Banc.Verifie("quadrupler la pente double la vitesse",
                         Math.Round(CurageRules.VitessePleineSectionMs(200, 4.0)
                                    / CurageRules.VitessePleineSectionMs(200, 1.0), 6),
                         2.0);

            // Pente nulle ou negative : NaN, pas zero. Manning-Strickler ne decrit pas un
            // ecoulement qui ne descend pas, et zero passerait pour une vitesse mesuree.
            Banc.Verifie("pente nulle -> NaN",
                         double.IsNaN(CurageRules.VitessePleineSectionMs(200, 0.0)), true);
            Banc.Verifie("contre-pente -> NaN",
                         double.IsNaN(CurageRules.VitessePleineSectionMs(200, -2.0)), true);
            Banc.Verifie("diametre nul -> NaN",
                         double.IsNaN(CurageRules.VitessePleineSectionMs(0, 2.0)), true);
            Banc.Verifie("diametre inconnu -> NaN",
                         double.IsNaN(CurageRules.VitessePleineSectionMs(double.NaN, 2.0)),
                         true);
            Banc.Verifie("pente inconnue -> NaN",
                         double.IsNaN(CurageRules.VitessePleineSectionMs(200, double.NaN)),
                         true);
        }

        private static void LesSeuils()
        {
            Banc.Groupe("Curage : les seuils par nature d'effluent");

            Banc.Verifie("eaux usees : 0,70 m/s",
                         CurageRules.SeuilMs(PipeType.EauxUsees), 0.70);
            Banc.Verifie("eaux pluviales : 1,00 m/s",
                         CurageRules.SeuilMs(PipeType.EauxPluviales), 1.00);
            Banc.Verifie("reseau general (unitaire) : le seuil des eaux usees",
                         CurageRules.SeuilMs(PipeType.Reseau),
                         CurageRules.VitesseMiniEuMs);
            // L'eau potable n'est pas un reseau gravitaire : l'auto-curage n'y a pas de sens.
            Banc.Verifie("eau potable : pas de seuil",
                         double.IsNaN(CurageRules.SeuilMs(PipeType.EauPotable)), true);
        }

        private static void Verdicts()
        {
            Banc.Groupe("Curage : verdicts d'auto-curage");

            // Un D200 a 2 % : 1,34 m/s, conforme meme en EP.
            Banc.Verifie("D200 a 2 % en EU : conforme",
                         CurageRules.Juger(200, 2.0, PipeType.EauxUsees),
                         VerdictAutoCurage.Conforme);
            Banc.Verifie("et en EP aussi, car au-dessus de 1 m/s",
                         CurageRules.Juger(200, 2.0, PipeType.EauxPluviales),
                         VerdictAutoCurage.Conforme);

            // Un D315 a 0,5 % : 0,91 m/s -- conforme en EU, SOUS LE SEUIL en EP. C'est
            // exactement le cas ou la nature de l'effluent change le verdict.
            Banc.Verifie("D315 a 0,5 % en EU : conforme",
                         CurageRules.Juger(315, 0.5, PipeType.EauxUsees),
                         VerdictAutoCurage.Conforme);
            Banc.Verifie("le MEME troncon en EP : sous le seuil",
                         CurageRules.Juger(315, 0.5, PipeType.EauxPluviales),
                         VerdictAutoCurage.SousSeuil);

            // Un D125 a 1 % : 0,694 m/s, juste sous les 0,70 des eaux usees.
            Banc.Verifie("D125 a 1 % en EU : sous le seuil, de justesse",
                         CurageRules.Juger(125, 1.0, PipeType.EauxUsees),
                         VerdictAutoCurage.SousSeuil);
            Banc.Verifie("mais au-dessus du plancher d'extreme rigueur",
                         CurageRules.VitessePleineSectionMs(125, 1.0)
                         > CurageRules.VitesseExtremeRigueurMs, true);

            // Plus bas encore : sous le plancher de tolerance.
            Banc.Verifie("D125 a 0,4 % : sous l'extreme rigueur",
                         CurageRules.Juger(125, 0.4, PipeType.EauxUsees),
                         VerdictAutoCurage.SousExtremeRigueur);

            // L'exces inverse.
            Banc.Verifie("D200 a 20 % : abrasion",
                         CurageRules.Juger(200, 20.0, PipeType.EauxUsees),
                         VerdictAutoCurage.Abrasion);

            // Les cas sans calcul.
            Banc.Verifie("pente nulle : pas d'ecoulement",
                         CurageRules.Juger(200, 0.0, PipeType.EauxUsees),
                         VerdictAutoCurage.SansEcoulement);
            Banc.Verifie("contre-pente : pas d'ecoulement non plus",
                         CurageRules.Juger(200, -1.0, PipeType.EauxUsees),
                         VerdictAutoCurage.SansEcoulement);
            Banc.Verifie("diametre inconnu : indeterminee",
                         CurageRules.Juger(double.NaN, 2.0, PipeType.EauxUsees),
                         VerdictAutoCurage.Indeterminee);
            Banc.Verifie("pente inconnue : indeterminee",
                         CurageRules.Juger(200, double.NaN, PipeType.EauxUsees),
                         VerdictAutoCurage.Indeterminee);
            Banc.Verifie("eau potable : sans objet",
                         CurageRules.Juger(200, 2.0, PipeType.EauPotable),
                         VerdictAutoCurage.SansObjet);
            // Et sans objet PRIME sur l'absence de donnees : la question ne se pose pas.
            Banc.Verifie("eau potable sans diametre : toujours sans objet",
                         CurageRules.Juger(double.NaN, double.NaN, PipeType.EauPotable),
                         VerdictAutoCurage.SansObjet);

            // Chaque verdict a un nom et une explication, sauf le conforme.
            foreach (VerdictAutoCurage v in Enum.GetValues(typeof(VerdictAutoCurage)))
            {
                Banc.Verifie("le verdict " + v + " a un nom",
                             CurageRules.NomVerdict(v) != null, true);
            }
            Banc.Verifie("le conforme n'a rien a expliquer",
                         CurageRules.Explication(VerdictAutoCurage.Conforme), null);
            Banc.Verifie("sous le seuil : la cause du curage a repetition est dite",
                         CurageRules.Explication(VerdictAutoCurage.SousSeuil)
                             .Contains("curage a repetition"), true);
            Banc.Verifie("sous l'extreme rigueur : c'est la pente qu'il faut reprendre",
                         CurageRules.Explication(VerdictAutoCurage.SousExtremeRigueur)
                             .Contains("la pente qu'il faut reprendre"), true);
            Banc.Verifie("abrasion : le referentiel renvoie vers fonte ou PEHD",
                         CurageRules.Explication(VerdictAutoCurage.Abrasion)
                             .Contains("FONTE ou le PEHD"), true);
        }

        private static void LesLignes()
        {
            Banc.Groupe("Curage : lignes de releve");

            string l = CurageRules.Ligne("R1", 1.34, 0.70, VerdictAutoCurage.Conforme);
            Banc.Verifie("la ligne nomme le repere", l.StartsWith("R1"), true);
            Banc.Verifie("elle donne la vitesse",
                         l.Contains("1.34 m/s a pleine section"), true);
            Banc.Verifie("et le seuil applique", l.Contains("(seuil 0.7)"), true);
            Banc.Verifie("sans verdict quand c'est conforme",
                         l.Contains("sous le seuil"), false);

            string sous = CurageRules.Ligne("R2", 0.69, 0.70, VerdictAutoCurage.SousSeuil);
            Banc.Verifie("un ecart est nomme",
                         sous.Contains("sous le seuil d'auto-curage"), true);

            Banc.Verifie("sans objet : pas de ligne",
                         CurageRules.Ligne("R3", 1.0, 0.7,
                                           VerdictAutoCurage.SansObjet), null);
            Banc.Verifie("indeterminee : pas de ligne",
                         CurageRules.Ligne("R3", double.NaN, 0.7,
                                           VerdictAutoCurage.Indeterminee), null);
            Banc.Verifie("pas d'ecoulement : pas de ligne non plus",
                         CurageRules.Ligne("R3", double.NaN, 0.7,
                                           VerdictAutoCurage.SansEcoulement), null);

            Banc.Verifie("seuil inconnu : pas de seuil invente",
                         CurageRules.Ligne("R4", 1.0, double.NaN,
                                           VerdictAutoCurage.Conforme)
                             .Contains("seuil"), false);
            Banc.Verifie("repere vide : la ligne commence par la mesure",
                         CurageRules.Ligne("", 1.34, 0.70, VerdictAutoCurage.Conforme)
                             .StartsWith("1.34"), true);
            Banc.Verifie("repere nul : pas de plantage",
                         CurageRules.Ligne(null, 1.34, 0.70, VerdictAutoCurage.Conforme)
                             .StartsWith("1.34"), true);
        }

        private static void LHydrocurage()
        {
            Banc.Groupe("Curage : l'hydrocurage depuis les observations");

            // TEMOIN : la regle est du referentiel -- « troncon a depots / retention » --
            // et les deux libelles sont LUS chez DefautRules, jamais recopies.
            Banc.Verifie("« depot dur incruste » appelle un curage",
                         CurageRules.AppelleCurage(DefautRules.LibelleDe("DepotDur")),
                         true);
            Banc.Verifie("« retention d'effluents » aussi",
                         CurageRules.AppelleCurage(DefautRules.LibelleDe("Retention")),
                         true);
            Banc.Verifie("et ce sont bien les libelles du vocabulaire",
                         DefautRules.LibelleDe("DepotDur"), "dépôt dur incrusté");
            Banc.Verifie("l'autre aussi",
                         DefautRules.LibelleDe("Retention"), "rétention d'effluents");

            // AUCUN AUTRE des treize ne l'appelle : la regle est etroite, et c'est voulu.
            int autres = 0;
            foreach (Defaut d in DefautRules.Catalogue)
            {
                if (string.Equals(d.MotCle, "DepotDur", StringComparison.Ordinal)) continue;
                if (string.Equals(d.MotCle, "Retention", StringComparison.Ordinal)) continue;
                if (CurageRules.AppelleCurage(d.Libelle)) autres++;
            }
            Banc.Verifie("aucun autre libelle du vocabulaire n'appelle de curage",
                         autres, 0);
            // Les familles non plus.
            foreach (Defaut f in DefautRules.Familles)
            {
                Banc.Verifie("la famille « " + f.Libelle + " » n'appelle pas de curage",
                             CurageRules.AppelleCurage(f.Libelle), false);
            }

            // La severite n'empeche pas la reconnaissance.
            Banc.Verifie("avec severite collee : toujours reconnu",
                         CurageRules.AppelleCurage("dépôt dur incrusté (4/5)"), true);
            Banc.Verifie("la casse n'importe pas",
                         CurageRules.AppelleCurage("DÉPÔT DUR INCRUSTÉ"), true);
            // Mais les accents, si -- meme discipline que le controle de vocabulaire.
            Banc.Verifie("sans accents : non reconnu",
                         CurageRules.AppelleCurage("depot dur incruste"), false);
            Banc.Verifie("texte libre : non reconnu",
                         CurageRules.AppelleCurage("beaucoup de depots"), false);
            Banc.Verifie("vide : non reconnu", CurageRules.AppelleCurage(""), false);
            Banc.Verifie("nul : non reconnu", CurageRules.AppelleCurage(null), false);

            // Le releve.
            BilanCurage b = new BilanCurage
            {
                AHydrocurer = new List<string> { "R1", "R4" }, LongueurACurerM = 23.5
            };
            string a = CurageRules.AHydrocurer(b);
            Banc.Verifie("les troncons sont comptes", a.Contains("2 troncons"), true);
            Banc.Verifie("la longueur est donnee", a.Contains("23.50 m developpes"), true);
            Banc.Verifie("et ils sont NOMMES", a.Contains("(R1, R4)"), true);
            Banc.Verifie("sans avertissement quand tout est marque",
                         a.Contains("INCOMPLETE"), false);

            // L'heritage du marquage : la liste peut etre incomplete, et c'est dit.
            BilanCurage h = new BilanCurage
            {
                AHydrocurer = new List<string> { "R1" }, LongueurACurerM = 12.0,
                ObservationsNonMarquees = 3
            };
            Banc.Verifie("des observations non marquees : la liste est dite incomplete",
                         CurageRules.AHydrocurer(h).Contains("ATTENTION, INCOMPLETE"), true);
            Banc.Verifie("avec le risque nomme",
                         CurageRules.AHydrocurer(h).Contains("peut manquer a cette liste"),
                         true);
            Banc.Verifie("un seul troncon : singulier",
                         CurageRules.AHydrocurer(h).Contains("1 troncon"), true);

            // Rien a curer, mais des observations non marquees : on ne conclut PAS.
            BilanCurage rien = new BilanCurage { ObservationsNonMarquees = 2 };
            Banc.Verifie("rien a curer mais tout n'est pas marque : on ne conclut pas",
                         CurageRules.AHydrocurer(rien).Contains("la liste est incomplete"),
                         true);
            Banc.Verifie("rien a curer et tout marque -> null",
                         CurageRules.AHydrocurer(new BilanCurage()), null);
            Banc.Verifie("bilan nul -> null", CurageRules.AHydrocurer(null), null);

            // Au-dela de six, le reste est compte.
            List<string> beaucoup = new List<string>();
            for (int i = 1; i <= 9; i++) beaucoup.Add("R" + i);
            string longue = CurageRules.AHydrocurer(new BilanCurage
            { AHydrocurer = beaucoup, LongueurACurerM = 100.0 });
            Banc.Verifie("les six premiers sont nommes", longue.Contains("R6"), true);
            Banc.Verifie("le septieme ne l'est pas", longue.Contains("R7"), false);
            Banc.Verifie("et le reste est compte", longue.Contains("et 3 autres"), true);
        }

        private static void LesPrix()
        {
            Banc.Groupe("Curage : les prix");

            // TEMOIN : le prix de devis passe par la chaine d'assemblage de ESSais, lue et
            // non recopiee -- 2100 x 1,20 x 1,05 / 0,90, arrondi a la dizaine.
            Banc.Verifie("2100 de revient -> 2940 au devis",
                         CurageRules.PrixDevisJourEuro(), 2940.0);
            Banc.Verifie("et c'est bien la chaine de ESSais",
                         CurageRules.PrixDevisJourEuro(),
                         EssaisRules.PrixDevisEuro(CurageRules.CurageEuroJour));
            Banc.Verifie("soit le facteur 1,40 avant arrondi",
                         Math.Round(CurageRules.CurageEuroJour
                                    * EssaisRules.FacteurChaine(), 6), 2940.0);

            // Le texte des trois unites LIT ses chiffres au lieu de les recopier.
            string u = CurageRules.TroisUnites();
            Banc.Verifie("le prix au jour y est", u.Contains("2100 EUR/jour"), true);
            Banc.Verifie("la robotique aussi", u.Contains("80 EUR/unite"), true);
            Banc.Verifie("le prix de devis aussi", u.Contains("2940 EUR au devis"), true);
            Banc.Verifie("la cadence de terrassement est citee pour contraste",
                         u.Contains("3 m/jour"), true);
            Banc.Verifie("et elle vient bien de DeblaiRules",
                         DeblaiRules.CadenceTerrassementMJour, 3.0);
            Banc.Verifie("les trois unites sont nommees",
                         u.Contains("ML") && u.Contains("JOUR") && u.Contains("FORFAIT"),
                         true);
            Banc.Verifie("et la cadence manquante est dite",
                         u.Contains("CADENCE DE CURAGE"), true);
        }

        private static void CeQuiEstDit()
        {
            Banc.Groupe("Curage : ce qui est dit et ce qui manque");

            // Les trois sens, distingues.
            string t = CurageRules.TroisCurages;
            Banc.Verifie("les trois sens sont annonces",
                         t.Contains("TROIS CHOSES"), true);
            Banc.Verifie("l'auto-curage est dit calculable",
                         t.Contains("calculable ici"), true);
            Banc.Verifie("le curage prealable est dit hors dessin",
                         t.Contains("hors dessin"), true);
            Banc.Verifie("et l'hydrocurage localisable",
                         t.Contains("localisable"), true);

            // Pourquoi c'est calculable sans debit.
            string pc = CurageRules.PourquoiCalculable;
            Banc.Verifie("le calcul sans debit est explique",
                         pc.Contains("SANS DEBIT"), true);
            Banc.Verifie("la formule est donnee",
                         pc.Contains("Rh^(2/3)"), true);
            Banc.Verifie("le biofilm est nomme comme cause",
                         pc.Contains("BIOFILM"), true);
            Banc.Verifie("la plage 70 a 80 est citee", pc.Contains("70 a 80"), true);
            Banc.Verifie("les Ks de laboratoire sont ecartes avec leur raison",
                         pc.Contains("non representatifs"), true);
            Banc.Verifie("et la table par materiau est dite a NE PAS inventer",
                         pc.Contains("a ne pas inventer"), true);

            // Les deux reserves d'autorite.
            string r = CurageRules.DeuxReserves;
            Banc.Verifie("les valeurs sont dites hors corpus AROD",
                         r.Contains("HORS CORPUS AROD"), true);
            Banc.Verifie("le titre du fichier source est cite",
                         r.Contains("complement WEB"), true);
            Banc.Verifie("et ce que le corpus local ne contient pas",
                         r.Contains("ne contient ni coefficient"), true);
            Banc.Verifie("les sources reelles sont nommees",
                         r.Contains("CEREMA 2014") && r.Contains("NF EN 752-4"), true);
            Banc.Verifie("et dites referencees, jamais reproduites",
                         r.Contains("jamais reproduites"), true);
            Banc.Verifie("le diametre exterieur est dit majorant",
                         r.Contains("MAJORE"), true);
            Banc.Verifie("avec l'ordre de grandeur de l'ecart",
                         r.Contains("9 %"), true);
            Banc.Verifie("et la consequence : un echec est une certitude",
                         r.Contains("ECHEC est par consequent une CERTITUDE"), true);
            Banc.Verifie("une reussite n'est pas une preuve",
                         r.Contains("n'est PAS une preuve"), true);

            // L'etat du curage prealable.
            string e = CurageRules.EtatPrealable;
            Banc.Verifie("les trois valeurs du champ sont citees",
                         e.Contains("CORRECT") && e.Contains("INSUFFISANT")
                         && e.Contains("INEXISTANT"), true);
            Banc.Verifie("le defaut du champ est nomme", e.Contains("le defaut"), true);
            Banc.Verifie("le nom du cureur aussi", e.Contains("nom du"), true);
            Banc.Verifie("et ce qu'un curage insuffisant fait a l'inspection",
                         e.Contains("voit le depot, pas la paroi"), true);

            // La regle de decision, et sa source.
            string rh = CurageRules.ReglePourHydrocurage;
            Banc.Verifie("la regle est citee en propres termes",
                         rh.Contains("TRONCON A DEPOTS / RETENTION"), true);
            Banc.Verifie("sa source est nommee",
                         rh.Contains("arod-devis-travaux"), true);
            Banc.Verifie("les libelles sont dits lus et non recopies",
                         rh.Contains("jamais recopies"), true);
            Banc.Verifie("et le marquage est nomme comme ce qui rend la chose possible",
                         rh.Contains("DEFAUT marque"), true);

            Banc.Verifie("la vitesse au debit reel est dite hors portee",
                         CurageRules.HorsControle.Contains("DEBIT REEL"), true);
            Banc.Verifie("ce que le passage dit et ne dit pas",
                         CurageRules.HorsControle.Contains("combien de jours de cureuse"),
                         true);
            // Complete depuis : la frequence reste absente, mais l'ORDRE se deduit.
            Banc.Verifie("la frequence est dite absente des sources",
                         CurageRules.HorsControle.Contains("FREQUENCE"), true);
            Banc.Verifie("et le passage qui en tire l'ordre est nomme",
                         CurageRules.HorsControle.Contains("COTATION ENTretien"), true);
            Banc.Verifie("le passage dit qu'il ne dessine rien",
                         CurageRules.PourquoiAucunDessin.Contains("ne DESSINE rien"), true);
            Banc.Verifie("et renvoie a COTATION Pentes",
                         CurageRules.PourquoiAucunDessin.Contains("COTATION Pentes"), true);
            Banc.Verifie("en disant ce qu'il ajoute : ce que la pente PRODUIT",
                         CurageRules.PourquoiAucunDessin.Contains("PRODUIT"), true);

            // Plafond du gabarit.
            List<string> textes = new List<string>
            {
                CurageRules.TroisCurages, CurageRules.PourquoiCalculable,
                CurageRules.DeuxReserves, CurageRules.EtatPrealable,
                CurageRules.ReglePourHydrocurage, CurageRules.TroisUnites(),
                CurageRules.HorsControle, CurageRules.PourquoiAucunDessin,
                CurageRules.Ligne("R1", 1.34, 0.70, VerdictAutoCurage.Conforme),
                CurageRules.AHydrocurer(new BilanCurage
                {
                    AHydrocurer = new List<string> { "R1" }, LongueurACurerM = 12.0,
                    ObservationsNonMarquees = 1
                }),
                CurageRules.Bilan(new BilanCurage { Examinees = 5, Jugees = 4 })
            };
            foreach (VerdictAutoCurage v in Enum.GetValues(typeof(VerdictAutoCurage)))
            {
                textes.Add(CurageRules.NomVerdict(v));
                textes.Add(CurageRules.Explication(v));
            }
            foreach (string x in textes)
            {
                if (x == null) continue;
                int maxi = 0;
                foreach (char c in x) if (c > maxi) maxi = c;
                Banc.Verifie("aucun caractere au-dela de U+00FF ("
                             + x.Substring(0, Math.Min(22, x.Length)) + ")",
                             maxi <= 0xFF, true);
            }
        }

        private static void Bilans()
        {
            Banc.Groupe("Curage : bilans");

            Banc.Verifie("bilan nul -> null", CurageRules.Bilan(null), null);
            Banc.Verifie("rien d'examine : le bilan le dit",
                         CurageRules.Bilan(new BilanCurage())
                             .Contains("aucune canalisation"), true);
            Banc.Verifie("rien de jugeable : la cause est dite",
                         CurageRules.Bilan(new BilanCurage { Examinees = 5 })
                             .Contains("Aucune vitesse calculable"), true);

            BilanCurage bon = new BilanCurage { Examinees = 5, Jugees = 4 };
            Banc.Verifie("tout au-dessus du seuil : le bilan le dit",
                         bon.Jugees > 0 && CurageRules.Bilan(bon)
                             .Contains("tous au-dessus du seuil"), true);

            BilanCurage mauvais = new BilanCurage { Examinees = 5, Jugees = 4 };
            mauvais.Verdicts[VerdictAutoCurage.SousSeuil] = 2;
            mauvais.Verdicts[VerdictAutoCurage.SousExtremeRigueur] = 1;
            string s = CurageRules.Bilan(mauvais);
            Banc.Verifie("les deux niveaux d'echec sont additionnes",
                         s.Contains("3 troncons sous le seuil"), true);
            Banc.Verifie("et rapportes au nombre juge", s.Contains("sur 4 juge(s)"), true);

            BilanCurage un = new BilanCurage { Examinees = 2, Jugees = 2 };
            un.Verdicts[VerdictAutoCurage.SousSeuil] = 1;
            Banc.Verifie("un seul : singulier",
                         CurageRules.Bilan(un).Contains("1 troncon sous le seuil"), true);

            // L'abrasion n'est PAS un echec de curage : elle ne compte pas dans ce total.
            BilanCurage abrasif = new BilanCurage { Examinees = 3, Jugees = 3 };
            abrasif.Verdicts[VerdictAutoCurage.Abrasion] = 2;
            Banc.Verifie("l'abrasion ne compte pas comme sous le seuil",
                         CurageRules.Bilan(abrasif).Contains("tous au-dessus du seuil"),
                         true);
        }
    }
}
