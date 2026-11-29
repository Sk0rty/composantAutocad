using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// Le banc du PRETRAITEMENT.
    ///
    /// Il tient quatre choses : que le groupement des trois constats est celui du
    /// REFERENTIEL -- CPS en range quatre sous un seul article --, que la question a deux
    /// temps dont le premier ne se dessine pas, que DEUX seuils seulement sont chiffres et
    /// qu'ils different d'un facteur cinq, et que le symbole lu est bien celui que
    /// COTATION SYMbole pose.
    /// </summary>
    internal static class TestsPretraitement
    {
        internal static void Tout()
        {
            LeReleve();
            LeGroupement();
            LesDeuxTemps();
            LesSeuils();
            LeSymbole();
            Textes();
            Plafond();
        }

        private static void LeReleve()
        {
            Banc.Groupe("Pretraitement : les trois constats");

            Banc.Verifie("douze posent les graisses",
                         PreTraitementRules.QuiPose(
                             ConstatDePretraitement.Graisses).Length, 12);
            Banc.Verifie("et T10 n'en est pas",
                         Array.IndexOf(PreTraitementRules.QuiPose(
                             ConstatDePretraitement.Graisses), "T10"), -1);
            Banc.Verifie("les treize posent les hydrocarbures",
                         PreTraitementRules.QuiPose(
                             ConstatDePretraitement.Hydrocarbures).Length, 13);
            Banc.Verifie("trois seulement posent l'entretien",
                         PreTraitementRules.QuiPose(
                             ConstatDePretraitement.Entretien).Length, 3);
            Banc.Verifie("et ce sont T10, CPS et VGP",
                         string.Join(",", PreTraitementRules.QuiPose(
                             ConstatDePretraitement.Entretien)), "T10,CPS,VGP");

            // Chaque entree a son article et son titre.
            foreach (TerritoirePretraitement t in PreTraitementRules.Territoires)
            {
                Banc.Verifie(t.Code + "/" + t.Constat + " a un article",
                             t.Article != null && t.Article.Length > 0, true);
                Banc.Verifie(t.Code + "/" + t.Constat + " a un titre",
                             t.Titre != null && t.Titre.Length > 0, true);
            }
            // Aucune entree en double (meme code, meme constat).
            List<string> vues = new List<string>();
            foreach (TerritoirePretraitement t in PreTraitementRules.Territoires)
            {
                string cle = t.Code + "|" + t.Constat;
                Banc.Verifie("l'entree " + cle + " n'est pas en double",
                             vues.Contains(cle), false);
                vues.Add(cle);
            }

            // VGP pose les trois ; T10 n'en pose que deux ; T5 n'en pose que deux aussi.
            Banc.Verifie("VGP pose les trois",
                         PreTraitementRules.ConstatsDe("VGP").Length, 3);
            Banc.Verifie("CPS aussi", PreTraitementRules.ConstatsDe("CPS").Length, 3);
            Banc.Verifie("T10 n'en pose que deux",
                         PreTraitementRules.ConstatsDe("T10").Length, 2);
            Banc.Verifie("et T1 un seul de plus que le minimum",
                         PreTraitementRules.ConstatsDe("T1").Length, 2);
            Banc.Verifie("T3, brouillon, n'en pose aucun",
                         PreTraitementRules.ConstatsDe("T3").Length, 0);
            Banc.Verifie("la casse du code est ignoree",
                         PreTraitementRules.Entree("cps",
                             ConstatDePretraitement.Graisses) != null, true);
            Banc.Verifie("un code inconnu rend null",
                         PreTraitementRules.Entree("T99",
                             ConstatDePretraitement.Graisses) == null, true);

            foreach (ConstatDePretraitement c in
                     Enum.GetValues(typeof(ConstatDePretraitement)))
            {
                Banc.Verifie("le constat " + c + " a un nom",
                             PreTraitementRules.NomConstat(c) != null, true);
            }
        }

        private static void LeGroupement()
        {
            Banc.Groupe("Pretraitement : le groupement est celui du referentiel");

            Banc.Verifie("CPS range quatre constats sous un article",
                         PreTraitementRules.QuatreConstatsDeCps.Count, 4);
            Banc.Verifie("et c'est l'ARTICLE 32",
                         PreTraitementRules.ArticleFourreToutDeCps, "ARTICLE 32");
            // Les trois entrees CPS de ce fichier portent bien ce meme article.
            foreach (ConstatDePretraitement c in PreTraitementRules.ConstatsDe("CPS"))
            {
                Banc.Verifie("l'entree CPS/" + c + " est sous l'ARTICLE 32",
                             PreTraitementRules.Entree("CPS", c).Article,
                             PreTraitementRules.ArticleFourreToutDeCps);
            }
            // Mais avec des TITRES differents : c'est ce qui prouve que ce sont bien
            // quatre constats et non un seul.
            Banc.Verifie("sous trois titres differents ici",
                         PreTraitementRules.Entree("CPS",
                             ConstatDePretraitement.Graisses).Titre
                         != PreTraitementRules.Entree("CPS",
                             ConstatDePretraitement.Hydrocarbures).Titre, true);
            Banc.Verifie("et le troisieme encore different",
                         PreTraitementRules.Entree("CPS",
                             ConstatDePretraitement.Entretien).Titre,
                         "OBLIGATION D'ENTRETIEN PRETRAITEMENTS");
            // VGP groupe autrement : hydrocarbures et entretien sous ARTICLE 68.
            Banc.Verifie("VGP groupe l'hydrocarbure et l'entretien",
                         PreTraitementRules.Entree("VGP",
                             ConstatDePretraitement.Hydrocarbures).Article,
                         PreTraitementRules.Entree("VGP",
                             ConstatDePretraitement.Entretien).Article);
            Banc.Verifie("sous l'ARTICLE 68",
                         PreTraitementRules.Entree("VGP",
                             ConstatDePretraitement.Entretien).Article, "ARTICLE 68");
            Banc.Verifie("mais pas les graisses, qui sont a l'ARTICLE 62",
                         PreTraitementRules.Entree("VGP",
                             ConstatDePretraitement.Graisses).Article, "ARTICLE 62");
            // Le stockage figure dans la liste des quatre de CPS, et il reste traite
            // ailleurs : le texte le dit.
            Banc.Verifie("le stockage est dans les quatre de CPS",
                         PreTraitementRules.QuatreConstatsDeCps
                             .Contains("stockage_produits_liquides"), true);
        }

        private static void LesDeuxTemps()
        {
            Banc.Groupe("Pretraitement : deux temps, un seul au plan");

            Banc.Verifie("l'activite est hors du plan",
                         PreTraitementRules.Portee(TempsDeLaQuestion.LActivite),
                         PorteeDuPlan.HorsDuPlan);
            Banc.Verifie("le dispositif se lit depuis le symbole",
                         PreTraitementRules.Portee(
                             TempsDeLaQuestion.LeDispositifAssocie),
                         PorteeDuPlan.LisibleDepuisLeSymbole);
            Banc.Verifie("et « aucun » est hors du plan aussi",
                         PreTraitementRules.Portee(TempsDeLaQuestion.Aucun),
                         PorteeDuPlan.HorsDuPlan);
            Banc.Verifie("la forme laconique est relevee",
                         PreTraitementRules.FormeLaconique, "Associe a");

            foreach (TempsDeLaQuestion t in Enum.GetValues(typeof(TempsDeLaQuestion)))
                Banc.Verifie("le temps " + t + " a un nom",
                             PreTraitementRules.NomTemps(t) != null, true);
            foreach (PorteeDuPlan p in Enum.GetValues(typeof(PorteeDuPlan)))
                Banc.Verifie("la portee " + p + " a un nom",
                             PreTraitementRules.NomPortee(p) != null, true);
        }

        private static void LesSeuils()
        {
            Banc.Groupe("Pretraitement : deux seuils, un facteur cinq");

            string[] chiffres = PreTraitementRules.QuiChiffreUnSeuil();
            Banc.Verifie("deux territoires chiffrent un seuil", chiffres.Length, 2);
            Banc.Verifie("et ce sont T1 et T2", string.Join(",", chiffres), "T1,T2");
            Banc.Verifie("le seuil de T1", PreTraitementRules.SeuilDeT1, "+100 places");
            Banc.Verifie("celui de T2",
                         PreTraitementRules.SeuilDeT2,
                         "+20 places VL ou +10 places PL");
            Banc.Verifie("et ils ne sont pas les memes",
                         PreTraitementRules.SeuilDeT1 == PreTraitementRules.SeuilDeT2,
                         false);
            // Les onze autres n'ecrivent aucun chiffre : le temoin le compte.
            int sansChiffre = 0;
            foreach (TerritoirePretraitement t in PreTraitementRules.Territoires)
            {
                if (t.Constat == ConstatDePretraitement.Hydrocarbures && t.Seuil == null)
                    sansChiffre++;
            }
            Banc.Verifie("onze n'ecrivent aucun chiffre", sansChiffre, 11);
            Banc.Verifie("onze plus deux font les treize", sansChiffre + 2, 13);
            // L'entree de T1 porte bien son seuil, celle de T4 non.
            Banc.Verifie("l'entree de T1 porte son seuil",
                         PreTraitementRules.Entree("T1",
                             ConstatDePretraitement.Hydrocarbures).Seuil,
                         PreTraitementRules.SeuilDeT1);
            Banc.Verifie("celle de T4 n'en porte pas",
                         PreTraitementRules.Entree("T4",
                             ConstatDePretraitement.Hydrocarbures).Seuil == null, true);
            // Les quatre cles canoniques de la famille.
            Banc.Verifie("la cle du restaurant",
                         PreTraitementRules.CleRestaurant, "Q027");
            Banc.Verifie("celle du separateur a graisses",
                         PreTraitementRules.CleSeparateurGraisses, "Q028");
            Banc.Verifie("celle du parking", PreTraitementRules.CleParking, "Q029");
            Banc.Verifie("celle du separateur a hydrocarbures",
                         PreTraitementRules.CleSeparateurHydrocarbures, "Q030");
        }

        private static void LeSymbole()
        {
            Banc.Groupe("Pretraitement : le symbole lu est celui que SYMbole pose");

            Banc.Verifie("les graisses lisent le separateur a graisses",
                         PreTraitementRules.SymboleDe(ConstatDePretraitement.Graisses),
                         ObjetDeConstat.SeparateurGraisses);
            Banc.Verifie("les hydrocarbures le leur",
                         PreTraitementRules.SymboleDe(
                             ConstatDePretraitement.Hydrocarbures),
                         ObjetDeConstat.SeparateurHydrocarbures);
            Banc.Verifie("l'entretien n'a pas d'objet propre",
                         PreTraitementRules.SymboleDe(ConstatDePretraitement.Entretien),
                         ObjetDeConstat.Aucun);

            // La delegation : le symbole nomme ici ouvre bien le constat nomme ici.
            foreach (ConstatDePretraitement c in new[] {
                ConstatDePretraitement.Graisses, ConstatDePretraitement.Hydrocarbures })
            {
                ObjetDeConstat o = PreTraitementRules.SymboleDe(c);
                Banc.Verifie("le symbole de " + c + " ouvre son constat",
                             SymbolesConstatsRules.Spec(o).Constat,
                             PreTraitementRules.NomConstat(c));
                Banc.Verifie("et il est bien a la charte etendue",
                             SymbolesConstatsRules.EstSymboleDeConstat(
                                 SymbolesConstatsRules.NomDuBloc(o)), true);
            }
            // Le separateur a fecules appartient au meme constat que celui a graisses,
            // et c'est CPS seul qui le demande.
            Banc.Verifie("le separateur a fecules est du constat des graisses",
                         SymbolesConstatsRules.Spec(
                             ObjetDeConstat.SeparateurFecules).Constat,
                         PreTraitementRules.NomConstat(
                             ConstatDePretraitement.Graisses));
        }

        private static void Textes()
        {
            Banc.Groupe("Pretraitement : ce que les textes disent");

            string g = PreTraitementRules.CpsRangeQuatreConstatsSousUnArticle();
            Banc.Verifie("quatre constats sous un article",
                         g.Contains("QUATRE CONSTATS SOUS UN SEUL ARTICLE"), true);
            Banc.Verifie("le groupement n'est pas un confort",
                         g.Contains("pas un confort"), true);
            Banc.Verifie("et le stockage reste a part",
                         g.Contains("ARTICLE 69"), true);

            string d = PreTraitementRules.DeuxTempsUnSeulAuPlan();
            Banc.Verifie("le premier temps ne se dessine pas",
                         d.Contains("LE PREMIER NE SE DESSINE PAS"), true);
            Banc.Verifie("une activite n'est pas une entite de dessin",
                         d.Contains("pas une entite de dessin"), true);
            Banc.Verifie("et SYMbole est nomme", d.Contains("COTATION SYMbole"), true);
            Banc.Verifie("c'est la moitie de la question, pas la question",
                         d.Contains("pas la question"), true);

            string s = PreTraitementRules.DeuxSeuilsUnFacteurCinq();
            Banc.Verifie("le facteur cinq est dit",
                         s.Contains("FACTEUR CINQ"), true);
            Banc.Verifie("la consequence de la transposition est dite",
                         s.Contains("cinq fois trop haut"), true);
            Banc.Verifie("le compte de places n'est pas au plan",
                         s.Contains("n'est de toute facon pas au plan"), true);
            Banc.Verifie("et le mode ne juge aucun seuil",
                         s.Contains("il les nomme"), true);

            string n = PreTraitementRules.CeQueLeSymboleNeDitPas();
            Banc.Verifie("le symbole ne dit pas la conformite",
                         n.Contains("PAS QU'IL CONVIENT"), true);
            Banc.Verifie("les deux libelles de conformite sont cites",
                         n.Contains("ET CONFORME") && n.Contains("NON CONFORME"), true);
            Banc.Verifie("un obstacle sur quatre a ete leve",
                         n.Contains("UN obstacle sur quatre"), true);

            Banc.Verifie("un bilan nul se dit",
                         PreTraitementRules.Bilan(null), "aucun bilan");
            BilanPretraitement b = new BilanPretraitement
            {
                SeparateursGraisses = 1, SeparateursFecules = 0,
                SeparateursHydrocarbures = 2,
                Territoire = PreTraitementRules.Entree("T2",
                    ConstatDePretraitement.Hydrocarbures)
            };
            Banc.Verifie("un bilan plein nomme l'article",
                         PreTraitementRules.Bilan(b).Contains("T2, ARTICLE 20"), true);
            Banc.Verifie("le passage ne dessine rien",
                         PreTraitementRules.PourquoiAucunDessin()
                             .Contains("un controle creerait"), true);
        }

        private static void Plafond()
        {
            Banc.Groupe("Pretraitement : le plafond U+00FF");

            List<string> textes = new List<string>
            {
                PreTraitementRules.CpsRangeQuatreConstatsSousUnArticle(),
                PreTraitementRules.DeuxTempsUnSeulAuPlan(),
                PreTraitementRules.DeuxSeuilsUnFacteurCinq(),
                PreTraitementRules.CeQueLeSymboleNeDitPas(),
                PreTraitementRules.PourquoiAucunDessin(),
                PreTraitementRules.Bilan(null),
                PreTraitementRules.Bilan(new BilanPretraitement()),
                PreTraitementRules.SeuilDeT1, PreTraitementRules.SeuilDeT2,
                PreTraitementRules.FormeLaconique,
            };
            foreach (TerritoirePretraitement t in PreTraitementRules.Territoires)
            {
                textes.Add(t.Code); textes.Add(t.Article); textes.Add(t.Titre);
                textes.Add(t.Seuil);
            }
            foreach (ConstatDePretraitement c in
                     Enum.GetValues(typeof(ConstatDePretraitement)))
                textes.Add(PreTraitementRules.NomConstat(c));
            foreach (TempsDeLaQuestion t in Enum.GetValues(typeof(TempsDeLaQuestion)))
                textes.Add(PreTraitementRules.NomTemps(t));
            foreach (PorteeDuPlan p in Enum.GetValues(typeof(PorteeDuPlan)))
                textes.Add(PreTraitementRules.NomPortee(p));

            int maxi = 0;
            foreach (string s in textes)
            {
                if (s == null) continue;
                foreach (char c in s) { if (c > maxi) maxi = c; }
            }
            Banc.Verifie("aucun caractere au-dessus de U+00FF", maxi <= 0xFF, true);
        }
    }
}
