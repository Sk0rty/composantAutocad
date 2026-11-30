using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// Le banc du CALQUE PUBLIC/PRIVE.
    ///
    /// Il tient quatre choses : que le RELEVE du gabarit n'a pas bouge -- 27 calques, et ce
    /// calque-ci n'y entre pas --, que le numero suit la regle A5x0 du gabarit alors que la
    /// couleur est une decision, qu'un seul cote est marque et que l'asymetrie est voulue,
    /// et que le temoin de COTATION EMPrise compte desormais UNE occurrence de « public »
    /// la ou il en comptait zero.
    /// </summary>
    internal static class TestsCalquePublic
    {
        internal static void Tout()
        {
            LeReleveNaPasBouge();
            LeNumeroEtLaCouleur();
            LAsymetrie();
            LeTemoinRetourne();
            Textes();
            Plafond();
        }

        private static void LeReleveNaPasBouge()
        {
            Banc.Groupe("Calque public : le releve du gabarit n'a pas bouge");

            // LE point de ce groupe : Tous est un RELEVE, pas une liste de permissions.
            Banc.Verifie("le releve reste a 27 calques", CalquesArod.Tous.Count, 27);
            Banc.Verifie("et CalquePublicRules le dit",
                         CalquePublicRules.CalquesDuGabarit, CalquesArod.Tous.Count);
            Banc.Verifie("le calque public N'EST PAS au releve",
                         CalquesArod.Tous.Contains(CalquesArod.CanaPublic), false);
            // Le precedent : A610-COTES OUVRAGES n'y est pas non plus, et il est cree
            // depuis les premieres cotations.
            Banc.Verifie("le calque des cotes n'y est pas non plus",
                         CalquesArod.Tous.Contains(CalquesArod.CotesOuvrages), false);
            // Les deux sont dans la liste des ajouts, et elle n'a que ceux-la.
            Banc.Verifie("deux ajouts de l'extension",
                         CalquesArod.AjoutsDeLExtension.Count, 2);
            Banc.Verifie("le calque public en est",
                         CalquesArod.AjoutsDeLExtension.Contains(
                             CalquesArod.CanaPublic), true);
            Banc.Verifie("celui des cotes aussi",
                         CalquesArod.AjoutsDeLExtension.Contains(
                             CalquesArod.CotesOuvrages), true);
            // Et les deux listes sont disjointes : aucun calque n'est a la fois releve et
            // ajoute. C'est ce qui donne un sens a la distinction.
            foreach (string c in CalquesArod.AjoutsDeLExtension)
            {
                Banc.Verifie("l'ajout « " + c + " » n'est pas au releve",
                             CalquesArod.Tous.Contains(c), false);
            }
        }

        private static void LeNumeroEtLaCouleur()
        {
            Banc.Groupe("Calque public : le numero suit la regle, la couleur est choisie");

            Banc.Verifie("le nom du calque",
                         CalquePublicRules.Calque(), "A590-CANA PUBLIC");
            // La regle du gabarit : A5x0, x impair = ENT. 9 est impair, donc ENT -- ce qui
            // convient a un reseau enterre sous voirie.
            Banc.Verifie("il est de la serie A5x0",
                         CalquePublicRules.Calque().StartsWith("A5",
                             StringComparison.Ordinal), true);
            Banc.Verifie("son chiffre de dizaine est 9",
                         CalquePublicRules.Calque()[2], '9');
            Banc.Verifie("donc impair, donc ENT par la regle du gabarit",
                         (CalquePublicRules.Calque()[2] - '0') % 2, 1);
            // Et la serie est epuisee : A600 est deja pris.
            Banc.Verifie("A600 est deja l'element d'assainissement",
                         CalquesArod.ElementAssainissement.StartsWith("A600",
                             StringComparison.Ordinal), true);

            // La couleur : 252, voisine du 251 du fond cadastral, et distincte de toutes
            // celles que la charte emploie deja.
            Banc.Verifie("son ACI est 252", CalquePublicRules.Aci(), (short)252);
            Banc.Verifie("celui du fond cadastral est 251",
                         CalquePublicRules.AciDuFondCadastral(), (short)251);
            Banc.Verifie("les deux sont voisins",
                         CalquePublicRules.Aci() - CalquePublicRules.AciDuFondCadastral(),
                         1);
            // Aucune collision avec les couleurs porteuses de sens de la charte.
            short[] prises = { 170, 140, 86, 6, 1, 5, 251 };
            foreach (short a in prises)
            {
                Banc.Verifie("l'ACI " + a + " n'est pas repris",
                             CalquePublicRules.Aci() == a, false);
            }
            Banc.Verifie("et il differe de celui des cotes",
                         CalquePublicRules.Aci() == CalquesArod.CotesOuvragesAci, false);
        }

        private static void LAsymetrie()
        {
            Banc.Groupe("Calque public : un seul cote est marque");

            Banc.Verifie("huit calques de canalisation au gabarit",
                         CalquePublicRules.CalquesDeCanalisation.Count, 8);
            // Les huit sont bien tous au releve : ce sont ceux du gabarit.
            foreach (string c in CalquePublicRules.CalquesDeCanalisation)
            {
                Banc.Verifie("« " + c + " » est au releve",
                             CalquesArod.Tous.Contains(c), true);
                Banc.Verifie("et il est prive par defaut",
                             CalquePublicRules.Cote(c), CoteDuTrace.PriveParDefaut);
            }
            Banc.Verifie("le calque public est declare public",
                         CalquePublicRules.Cote(CalquesArod.CanaPublic),
                         CoteDuTrace.DeclarePublic);
            Banc.Verifie("et EstPublic suit",
                         CalquePublicRules.EstPublic(CalquesArod.CanaPublic), true);
            Banc.Verifie("la casse est ignoree",
                         CalquePublicRules.EstPublic("a590-cana public"), true);
            Banc.Verifie("les espaces de bord aussi",
                         CalquePublicRules.EstPublic("  A590-CANA PUBLIC "), true);

            // Un calque qui n'est NI public NI canalisation n'est pas « prive par
            // defaut » : un texte ou une hachure ne sont pas des canalisations privees.
            Banc.Verifie("le calque des textes n'est pas classe",
                         CalquePublicRules.Cote(CalquesArod.Texte),
                         CoteDuTrace.NonClasse);
            Banc.Verifie("celui des observations non plus",
                         CalquePublicRules.Cote(CalquesArod.Observations),
                         CoteDuTrace.NonClasse);
            Banc.Verifie("le fond cadastral non plus",
                         CalquePublicRules.Cote(CalquesArod.Cadastre),
                         CoteDuTrace.NonClasse);
            Banc.Verifie("un calque inconnu non plus",
                         CalquePublicRules.Cote("TOTO"), CoteDuTrace.NonClasse);
            Banc.Verifie("un nom vide non plus",
                         CalquePublicRules.Cote(""), CoteDuTrace.NonClasse);
            Banc.Verifie("null non plus",
                         CalquePublicRules.Cote(null), CoteDuTrace.NonClasse);
            Banc.Verifie("et EstPublic ne se trompe pas sur l'inconnu",
                         CalquePublicRules.EstPublic("TOTO"), false);

            foreach (CoteDuTrace c in Enum.GetValues(typeof(CoteDuTrace)))
                Banc.Verifie("le cote " + c + " a un nom",
                             CalquePublicRules.NomCote(c) != null, true);
        }

        private static void LeTemoinRetourne()
        {
            Banc.Groupe("Calque public : le temoin d'EMPrise, retourne");

            // COTATION EMPrise comptait ZERO calque portant « public » ou « prive » sur
            // les 27 du releve. C'est TOUJOURS vrai -- le releve n'a pas bouge.
            int surLeReleve = 0;
            foreach (string c in CalquesArod.Tous)
            {
                if (c.IndexOf("PUBLIC", StringComparison.OrdinalIgnoreCase) >= 0
                    || c.IndexOf("PRIVE", StringComparison.OrdinalIgnoreCase) >= 0)
                    surLeReleve++;
            }
            Banc.Verifie("zero calque de propriete AU RELEVE, toujours", surLeReleve, 0);

            // Mais UNE occurrence si l'on compte les ajouts de l'extension : c'est la
            // difference exacte que ce calque introduit.
            int avecLesAjouts = surLeReleve;
            foreach (string c in CalquesArod.AjoutsDeLExtension)
            {
                if (c.IndexOf("PUBLIC", StringComparison.OrdinalIgnoreCase) >= 0
                    || c.IndexOf("PRIVE", StringComparison.OrdinalIgnoreCase) >= 0)
                    avecLesAjouts++;
            }
            Banc.Verifie("une occurrence avec les ajouts", avecLesAjouts, 1);
            Banc.Verifie("la charte classe donc par propriete",
                         CalquePublicRules.LaCharteClasseParPropriete(), true);

            // Et les trois termes d'EMPrise se lisent maintenant.
            Banc.Verifie("les trois termes se lisent",
                         EmprisePriveeRules.CombienDeTermesLisibles(),
                         EmprisePriveeRules.LesTroisTermes.Count);
            foreach (string t in EmprisePriveeRules.LesTroisTermes)
            {
                Banc.Verifie("« " + t + " » se lit",
                             EmprisePriveeRules.TermeLisible(t), true);
            }
            // Les quatre criteres de la charte, et celui qui manquait.
            Banc.Verifie("quatre criteres releves",
                         CalquePublicRules.CriteresDeLaCharte.Count, 4);
        }

        private static void Textes()
        {
            Banc.Groupe("Calque public : ce que les textes disent");

            string u = CalquePublicRules.UnSeulCoteEstMarque();
            Banc.Verifie("un seul calque, et non deux",
                         u.Contains("UN SEUL CALQUE, ET NON DEUX"), true);
            Banc.Verifie("ce n'est pas une economie",
                         u.Contains("pas une economie"), true);
            Banc.Verifie("huit auraient fait seize",
                         u.Contains("8 calques de canalisation en 16"), true);
            Banc.Verifie("un plan anterieur reste juste",
                         u.Contains("reste juste"), true);
            Banc.Verifie("et l'asymetrie est expliquee",
                         u.Contains("ne sont pas symetriques"), true);

            string c = CalquePublicRules.LaCouleurEstUneDecision();
            Banc.Verifie("le numero suit la regle",
                         c.Contains("LE NUMERO SUIT LA REGLE DU GABARIT"), true);
            Banc.Verifie("la regle A5x0 est citee", c.Contains("A5x0"), true);
            Banc.Verifie("la serie est epuisee", c.Contains("EPUISE la serie"), true);
            Banc.Verifie("la couleur est une decision",
                         c.Contains("LA COULEUR EST UNE DECISION"), true);
            Banc.Verifie("et les sept couleurs prises sont citees",
                         c.Contains("EU 170") && c.Contains("cotes 5"), true);

            string r = CalquePublicRules.LeReleveNeGagnePasDeCalque();
            Banc.Verifie("le releve reste a 27",
                         r.Contains("RESTE A 27 CALQUES"), true);
            Banc.Verifie("un releve n'est pas une liste de permissions",
                         r.Contains("pas une liste de permissions"), true);
            Banc.Verifie("l'erreur de LIMite est rappelee",
                         r.Contains("COTATION LIMite"), true);
            Banc.Verifie("et les deux listes sont nommees",
                         r.Contains("AjoutsDeLExtension"), true);

            string n = CalquePublicRules.CeQueLeCalqueNeDitPas();
            Banc.Verifie("le calque dit une DECLARATION",
                         n.Contains("PAS CE QUE LE CADASTRE"), true);
            Banc.Verifie("la domanialite se lit a un acte",
                         n.Contains("se lit a un acte"), true);
            Banc.Verifie("controlable n'est pas vraie",
                         n.Contains("il ne la rend pas VRAIE"), true);

            string q = CalquePublicRules.LeCritereQuiManquait();
            Banc.Verifie("quatre criteres, et la propriete n'en etait pas",
                         q.Contains("LA PROPRIETE N'EN ETAIT PAS"), true);
            Banc.Verifie("EMPrise est cite", q.Contains("COTATION EMPrise"), true);
            Banc.Verifie("et le banc compte desormais une occurrence",
                         q.Contains("UNE occurrence"), true);
        }

        private static void Plafond()
        {
            Banc.Groupe("Calque public : le plafond U+00FF");

            List<string> textes = new List<string>
            {
                CalquePublicRules.UnSeulCoteEstMarque(),
                CalquePublicRules.LaCouleurEstUneDecision(),
                CalquePublicRules.LeReleveNeGagnePasDeCalque(),
                CalquePublicRules.CeQueLeCalqueNeDitPas(),
                CalquePublicRules.LeCritereQuiManquait(),
                CalquePublicRules.Calque(),
            };
            foreach (CoteDuTrace c in Enum.GetValues(typeof(CoteDuTrace)))
                textes.Add(CalquePublicRules.NomCote(c));
            foreach (string k in CalquePublicRules.CalquesDeCanalisation) textes.Add(k);
            foreach (string k in CalquePublicRules.CriteresDeLaCharte) textes.Add(k);

            int maxi = 0;
            foreach (string s in textes)
            {
                if (s == null) continue;
                foreach (char c in s) { if (c > maxi) maxi = c; }
            }
            Banc.Verifie("aucun caractere au-dessus de U+00FF", maxi <= 0xFF, true);
            // Le NOM du calque se tape et s'ecrit dans le dessin : ASCII pur, comme les
            // onze noms de bloc.
            int maxiNom = 0;
            foreach (char c in CalquePublicRules.Calque())
                if (c > maxiNom) maxiNom = c;
            Banc.Verifie("le nom du calque est en ASCII pur", maxiNom <= 0x7F, true);
        }
    }
}
