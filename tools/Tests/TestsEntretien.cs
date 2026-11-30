using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;
using AutoCADExtensions.Modules.Canalisations;

namespace ArodTests
{
    /// <summary>
    /// La frequence d'entretien (`COTATION ENTretien`).
    ///
    /// Le constat qui ouvre ce passage est qu'elle N'EST PAS dans les sources : le corpus
    /// entier ne porte que trois quantites de temps -- 3 mois de validite de devis, 6 mois
    /// de stockage d'un liner, et « tous les 80 m » qui est une DISTANCE.
    ///
    /// Ce que le plan sait dire, c'est l'ORDRE : un troncon sous la vitesse d'auto-curage
    /// deposera, et redeposera apres chaque curage. Le classement est derive de
    /// CurageRules et des depots constates.
    ///
    /// Et le depouillement a confirme TROIS valeurs deja en place depuis le guide CEREMA
    /// 2014, source independante : les temoins de concordance sont ici.
    /// </summary>
    internal static class TestsEntretien
    {
        internal static void Tout()
        {
            LaConcordance();
            LesPriorites();
            LesLignes();
            LeClassement();
            LeBilan();
            CeQuiEstDit();
        }

        private static void LaConcordance()
        {
            Banc.Groupe("Entretien : la concordance CEREMA (temoins)");

            // TEMOIN 1 : l'espacement des regards. Le guide CEREMA 2014 (p.15-16) donne
            // 80 m maxi / 50 m standard -- exactement ce que COTATION Espacement applique,
            // etabli depuis une autre source.
            Banc.Verifie("CEREMA confirme les 80 m maxi",
                         EspacementRegardsRules.MaximumM, 80.0);
            Banc.Verifie("et les 50 m standard",
                         EspacementRegardsRules.StandardM, 50.0);

            // TEMOIN 2 : les pentes minimales enterrees. CEREMA d'apres INT 77-284 :
            // 0,002 m/m en EU (DN 200), 0,003 m/m en EP/unitaire (DN 300).
            Banc.Verifie("CEREMA confirme 0,2 % en eaux usees",
                         PenteRules.MiniEnterreEauxUsees, 0.2);
            Banc.Verifie("et 0,3 % en pluvial/unitaire",
                         PenteRules.MiniEnterreEauxPluviales, 0.3);
            // La conversion m/m -> % est bien celle que le fichier ecrit lui-meme.
            Banc.Verifie("0,002 m/m vaut bien 0,2 %",
                         Math.Round(0.002 * 100, 6), PenteRules.MiniEnterreEauxUsees);
            Banc.Verifie("0,003 m/m vaut bien 0,3 %",
                         Math.Round(0.003 * 100, 6), PenteRules.MiniEnterreEauxPluviales);
            // Et l'ordre des deux seuils est celui du referentiel.
            Banc.Verifie("le pluvial exige plus que l'eaux usees",
                         PenteRules.MiniEnterreEauxPluviales
                         > PenteRules.MiniEnterreEauxUsees, true);

            // TEMOIN 3 : un regard a chaque changement de pente ou de direction -- ce que
            // COTATION Direction et COTATION Rupture controlent. Les deux modules existent
            // et portent bien ce controle.
            Banc.Verifie("le controle des coudes existe",
                         ChangementDirectionRules.SeuilDefautDeg > 0, true);
            Banc.Verifie("et celui des ruptures de pente aussi",
                         RupturePenteRules.HorsControle != null, true);

            // Le texte de concordance LIT ces valeurs au lieu de les recopier.
            string c = EntretienRules.Concordance();
            Banc.Verifie("la source independante est nommee",
                         c.Contains("CEREMA 2014"), true);
            Banc.Verifie("et dite independante", c.Contains("INDEPENDANTE"), true);
            Banc.Verifie("les 80 m y sont", c.Contains("80 m maxi"), true);
            Banc.Verifie("les 50 m aussi", c.Contains("50 m standard"), true);
            Banc.Verifie("les pentes aussi",
                         c.Contains("0.2 %") && c.Contains("0.3 %"), true);
            Banc.Verifie("l'instruction technique de 1977 est citee",
                         c.Contains("INT 77-284"), true);
            Banc.Verifie("les trois passages confirmes sont nommes",
                         c.Contains("COTATION Espacement") && c.Contains("COTATION Pentes")
                         && c.Contains("COTATION Rupture"), true);
            // Et la prudence : une concordance n'est pas une preuve.
            Banc.Verifie("une concordance n'est pas dite preuve",
                         c.Contains("n'est pas une preuve"), true);
            // Ce que le meme fichier dit ne PAS avoir trouve.
            Banc.Verifie("le bareme fin par diametre est dit non trouve",
                         c.Contains("NON TROUVE"), true);
        }

        private static void LesPriorites()
        {
            Banc.Groupe("Entretien : les priorites, derivees de l'auto-curage");

            // La prediction seule.
            Banc.Verifie("conforme -> entretien courant",
                         EntretienRules.Priorite(VerdictAutoCurage.Conforme, false),
                         PrioriteEntretien.Courante);
            Banc.Verifie("sous le seuil -> renforce",
                         EntretienRules.Priorite(VerdictAutoCurage.SousSeuil, false),
                         PrioriteEntretien.Renforcee);
            Banc.Verifie("sous l'extreme rigueur -> soutenu",
                         EntretienRules.Priorite(VerdictAutoCurage.SousExtremeRigueur,
                                                 false),
                         PrioriteEntretien.Soutenue);
            // Une contre-pente retient l'eau en permanence : c'est le pire cas.
            Banc.Verifie("pas d'ecoulement -> soutenu",
                         EntretienRules.Priorite(VerdictAutoCurage.SansEcoulement, false),
                         PrioriteEntretien.Soutenue);
            // L'abrasion n'est pas un probleme d'entretien : l'ecoulement nettoie.
            Banc.Verifie("abrasion -> entretien courant quand meme",
                         EntretienRules.Priorite(VerdictAutoCurage.Abrasion, false),
                         PrioriteEntretien.Courante);
            Banc.Verifie("indeterminee -> non classe",
                         EntretienRules.Priorite(VerdictAutoCurage.Indeterminee, false),
                         PrioriteEntretien.Indeterminee);
            Banc.Verifie("sans objet -> non classe",
                         EntretienRules.Priorite(VerdictAutoCurage.SansObjet, false),
                         PrioriteEntretien.Indeterminee);

            // LE CONSTAT PESE : un depot vu sur un troncon conforme le fait monter a
            // renforce, parce que le depot y est quand meme.
            Banc.Verifie("conforme MAIS depot constate -> renforce",
                         EntretienRules.Priorite(VerdictAutoCurage.Conforme, true),
                         PrioriteEntretien.Renforcee);
            Banc.Verifie("abrasion ET depot constate -> renforce aussi",
                         EntretienRules.Priorite(VerdictAutoCurage.Abrasion, true),
                         PrioriteEntretien.Renforcee);

            // MAIS IL NE FAIT PAS BAISSER : un troncon deja soutenu le reste.
            Banc.Verifie("soutenu avec depot : reste soutenu",
                         EntretienRules.Priorite(VerdictAutoCurage.SousExtremeRigueur,
                                                 true),
                         PrioriteEntretien.Soutenue);
            Banc.Verifie("pas d'ecoulement avec depot : reste soutenu",
                         EntretienRules.Priorite(VerdictAutoCurage.SansEcoulement, true),
                         PrioriteEntretien.Soutenue);
            Banc.Verifie("renforce avec depot : reste renforce",
                         EntretienRules.Priorite(VerdictAutoCurage.SousSeuil, true),
                         PrioriteEntretien.Renforcee);

            // ET IL NE CLASSE PAS CE QUI N'EST PAS CLASSABLE : un depot sur un troncon
            // dont on ignore la geometrie ne fait pas apparaitre une priorite de nulle part.
            Banc.Verifie("indeterminee avec depot -> renforce, car le depot EST un fait",
                         EntretienRules.Priorite(VerdictAutoCurage.Indeterminee, true),
                         PrioriteEntretien.Renforcee);

            // L'ordre des priorites est comparable, et dans le bon sens.
            Banc.Verifie("courant < renforce",
                         PrioriteEntretien.Courante < PrioriteEntretien.Renforcee, true);
            Banc.Verifie("renforce < soutenu",
                         PrioriteEntretien.Renforcee < PrioriteEntretien.Soutenue, true);
            Banc.Verifie("non classe est au plus bas",
                         PrioriteEntretien.Indeterminee < PrioriteEntretien.Courante, true);

            // Chaque priorite a un nom ; seul le courant n'a rien a expliquer.
            foreach (PrioriteEntretien p in Enum.GetValues(typeof(PrioriteEntretien)))
            {
                Banc.Verifie("la priorite " + p + " a un nom",
                             EntretienRules.NomPriorite(p) != null, true);
            }
            Banc.Verifie("le courant n'a rien a expliquer",
                         EntretienRules.Explication(PrioriteEntretien.Courante), null);
            Banc.Verifie("le soutenu renvoie a la pente, pas a l'entretien",
                         EntretienRules.Explication(PrioriteEntretien.Soutenue)
                             .Contains("la pente qu'il faut reprendre"), true);
            Banc.Verifie("et dit que l'entretien porte la charge en attendant",
                         EntretienRules.Explication(PrioriteEntretien.Soutenue)
                             .Contains("porte la charge"), true);
            Banc.Verifie("le renforce dit que la periodicite reste au marche",
                         EntretienRules.Explication(PrioriteEntretien.Renforcee)
                             .Contains("le marche fixera"), true);
        }

        private static void LesLignes()
        {
            Banc.Groupe("Entretien : lignes de classement");

            // Un classement n'a d'interet que pour ce qui sort de l'ordinaire.
            Banc.Verifie("entretien courant : pas de ligne",
                         EntretienRules.Ligne("R1", PrioriteEntretien.Courante, 1.3,
                                              false), null);
            Banc.Verifie("non classe : pas de ligne",
                         EntretienRules.Ligne("R1", PrioriteEntretien.Indeterminee,
                                              double.NaN, false), null);

            string s = EntretienRules.Ligne("R2", PrioriteEntretien.Soutenue, 0.42, false);
            Banc.Verifie("le repere est nomme", s.StartsWith("R2"), true);
            Banc.Verifie("la priorite est dite",
                         s.Contains("entretien soutenu"), true);
            Banc.Verifie("et la vitesse donnee", s.Contains("0.42 m/s"), true);
            Banc.Verifie("sans mention de depot quand il n'y en a pas",
                         s.Contains("CONSTATE"), false);

            string d = EntretienRules.Ligne("R3", PrioriteEntretien.Renforcee, 1.30, true);
            Banc.Verifie("le depot constate est signale",
                         d.Contains("depot CONSTATE a l'ITV"), true);

            Banc.Verifie("vitesse inconnue : pas de vitesse inventee",
                         EntretienRules.Ligne("R4", PrioriteEntretien.Renforcee,
                                              double.NaN, true).Contains("m/s"), false);
            Banc.Verifie("mais le depot reste dit",
                         EntretienRules.Ligne("R4", PrioriteEntretien.Renforcee,
                                              double.NaN, true).Contains("CONSTATE"), true);
            Banc.Verifie("repere vide : la ligne commence par la priorite",
                         EntretienRules.Ligne("", PrioriteEntretien.Soutenue, 0.4, false)
                             .StartsWith("entretien soutenu"), true);
            Banc.Verifie("repere nul : pas de plantage",
                         EntretienRules.Ligne(null, PrioriteEntretien.Soutenue, 0.4, false)
                             .StartsWith("entretien soutenu"), true);
        }

        private static void LeClassement()
        {
            Banc.Groupe("Entretien : le classement");

            Banc.Verifie("bilan nul -> null", EntretienRules.Classement(null), null);
            Banc.Verifie("rien de classe -> null",
                         EntretienRules.Classement(new BilanEntretien()), null);

            // Tout courant : c'est dit, et c'est une bonne nouvelle a dire.
            BilanEntretien bon = new BilanEntretien { Examinees = 5, Classees = 5 };
            bon.Priorites[PrioriteEntretien.Courante] = 5;
            Banc.Verifie("tout courant : le classement le dit",
                         EntretienRules.Classement(bon).Contains("entretien COURANT"), true);
            Banc.Verifie("et dit pourquoi",
                         EntretienRules.Classement(bon).Contains("aucun depot"), true);

            BilanEntretien b = new BilanEntretien { Examinees = 9, Classees = 8 };
            b.Priorites[PrioriteEntretien.Soutenue] = 2;
            b.Priorites[PrioriteEntretien.Renforcee] = 3;
            b.Priorites[PrioriteEntretien.Courante] = 3;
            b.Soutenus.Add("R3"); b.Soutenus.Add("R7");
            b.Renforces.Add("R1"); b.Renforces.Add("R4"); b.Renforces.Add("R9");
            string c = EntretienRules.Classement(b);
            Banc.Verifie("les soutenus sont comptes et NOMMES",
                         c.Contains("2 a entretien SOUTENU (R3, R7)"), true);
            Banc.Verifie("les renforces aussi",
                         c.Contains("3 a entretien RENFORCE (R1, R4, R9)"), true);
            Banc.Verifie("le soutenu vient AVANT le renforce",
                         c.IndexOf("SOUTENU") < c.IndexOf("RENFORCE"), true);
            Banc.Verifie("sans avertissement quand tout est marque",
                         c.Contains("INCOMPLET"), false);

            // L'heritage du marquage : un troncon peut etre classe TROP BAS.
            BilanEntretien h = new BilanEntretien
            { Examinees = 5, Classees = 5, ObservationsNonMarquees = 2 };
            h.Priorites[PrioriteEntretien.Renforcee] = 1;
            h.Renforces.Add("R1");
            string ch = EntretienRules.Classement(h);
            Banc.Verifie("l'incompletude est signalee",
                         ch.Contains("ATTENTION, INCOMPLET"), true);
            Banc.Verifie("et le risque dit dans le bon sens : classe TROP BAS",
                         ch.Contains("classe trop bas"), true);
            Banc.Verifie("au pluriel pour deux",
                         ch.Contains("2 observations de depot ne sont pas marquees"), true);
            BilanEntretien un = new BilanEntretien
            { Examinees = 2, Classees = 2, ObservationsNonMarquees = 1 };
            un.Priorites[PrioriteEntretien.Soutenue] = 1;
            un.Soutenus.Add("R1");
            Banc.Verifie("au singulier pour une",
                         EntretienRules.Classement(un)
                             .Contains("1 observation de depot n'est pas marquee"), true);

            // Au-dela de six, le reste est compte.
            BilanEntretien beaucoup = new BilanEntretien { Examinees = 12, Classees = 12 };
            beaucoup.Priorites[PrioriteEntretien.Renforcee] = 9;
            for (int i = 1; i <= 9; i++) beaucoup.Renforces.Add("R" + i);
            string cb = EntretienRules.Classement(beaucoup);
            Banc.Verifie("les six premiers sont nommes", cb.Contains("R6"), true);
            Banc.Verifie("le septieme ne l'est pas", cb.Contains("R7"), false);
            Banc.Verifie("et le reste est compte", cb.Contains("et 3 autres"), true);
        }

        private static void LeBilan()
        {
            Banc.Groupe("Entretien : bilans");

            Banc.Verifie("bilan nul -> null", EntretienRules.Bilan(null), null);
            Banc.Verifie("rien d'examine : le bilan le dit",
                         EntretienRules.Bilan(new BilanEntretien())
                             .Contains("aucune canalisation"), true);
            Banc.Verifie("rien de classable : la cause est dite",
                         EntretienRules.Bilan(new BilanEntretien { Examinees = 4 })
                             .Contains("Aucun troncon classable"), true);

            BilanEntretien b = new BilanEntretien { Examinees = 9, Classees = 8 };
            b.Priorites[PrioriteEntretien.Soutenue] = 2;
            b.Priorites[PrioriteEntretien.Renforcee] = 3;
            b.Priorites[PrioriteEntretien.Courante] = 3;
            string s = EntretienRules.Bilan(b);
            Banc.Verifie("le nombre classe est donne",
                         s.Contains("8 troncon(s) classe(s)"), true);
            Banc.Verifie("et ceux au-dela du courant",
                         s.Contains("dont 5 au-dela de l'entretien courant"), true);

            BilanEntretien tout = new BilanEntretien { Examinees = 4, Classees = 4 };
            tout.Priorites[PrioriteEntretien.Courante] = 4;
            Banc.Verifie("tout courant : zero au-dela",
                         EntretienRules.Bilan(tout).Contains("dont 0 au-dela"), true);
        }

        private static void CeQuiEstDit()
        {
            Banc.Groupe("Entretien : ce qui est dit et ce qui manque");

            // LE REFUS, et son inventaire de preuve.
            string f = EntretienRules.FrequenceNonSpecifiee;
            Banc.Verifie("le refus ouvre le passage",
                         f.StartsWith("LA FREQUENCE D'ENTRETIEN N'EST PAS DANS LES SOURCES"),
                         true);
            Banc.Verifie("les formes cherchees sont enumerees",
                         f.Contains("« tous les N »"), true);
            Banc.Verifie("les trois quantites de temps trouvees sont dites",
                         f.Contains("3 MOIS") && f.Contains("6 MOIS")
                         && f.Contains("TOUS LES 80 M"), true);
            Banc.Verifie("et chacune est qualifiee",
                         f.Contains("validite d'un devis")
                         && f.Contains("stockage d'un liner"), true);
            Banc.Verifie("le piege est desamorce : une DISTANCE",
                         f.Contains("une DISTANCE et non une frequence"), true);
            Banc.Verifie("aucune periodicite n'est inventee",
                         f.Contains("n'est donc inventee"), true);

            // L'obligation, et pourquoi le plan ne choisit pas l'article.
            string o = EntretienRules.ObligationParTerritoire;
            Banc.Verifie("l'obligation est dite presente",
                         o.Contains("C'EST L'OBLIGATION"), true);
            Banc.Verifie("la source est nommee",
                         o.Contains("constat_article_index.md"), true);
            Banc.Verifie("les treize territoires plus CPS et VGP sont dits",
                         o.Contains("CPS et VGP"), true);
            Banc.Verifie("un titre d'article est cite",
                         o.Contains("SURVEILLANCE, ENTRETIEN, REPARATIONS"), true);
            Banc.Verifie("et le territoire dit donnee du DOSSIER",
                         o.Contains("donnee du DOSSIER"), true);
            Banc.Verifie("le reglement EPT est dit primer",
                         o.Contains("prime localement"), true);

            // Le prétraitement absent du plan, et le faux ami.
            string pa = EntretienRules.PretraitementAbsentDuPlan;
            Banc.Verifie("les deux installations sont nommees",
                         pa.Contains("bac a graisse")
                         && pa.Contains("separateur a hydrocarbures"), true);
            Banc.Verifie("l'absence de symbole est rappelee",
                         pa.Contains("AUCUN SYMBOLE"), true);
            // ... mais au PASSE : la charte a tranche depuis, et le temoin suit.
            Banc.Verifie("et elle est donnee pour revolue",
                         pa.Contains("ce ne l'est plus"), true);
            Banc.Verifie("les trois separateurs sont nommes",
                         pa.Contains("Separateur graisses")
                         && pa.Contains("Separateur fecules")
                         && pa.Contains("Separateur hydrocarbures"), true);
            Banc.Verifie("et imputee au gabarit, pas au code",
                         pa.Contains("pas un oubli de code"), true);
            Banc.Verifie("le faux ami est desamorce",
                         pa.Contains("vaut un TIRET"), true);
            Banc.Verifie("et la lecon tiree",
                         pa.Contains("verifier avant de conclure"), true);

            // Le propos du passage.
            string lo = EntretienRules.LOrdrePasLaPeriode;
            Banc.Verifie("le propos est dit en capitales",
                         lo.Contains("IL DIT LESQUELS D'ABORD"), true);
            Banc.Verifie("la cause mecanique est dite",
                         lo.Contains("redeposera apres chaque curage"), true);
            Banc.Verifie("et les deux sources du classement nommees",
                         lo.Contains("COTATION CUrage")
                         && lo.Contains("depots CONSTATES"), true);

            Banc.Verifie("le cout recurrent est dit hors portee faute de periodicite",
                         EntretienRules.HorsControle.Contains("il faudrait une periodicite"),
                         true);
            Banc.Verifie("qui entretient quoi est renvoye au reglement",
                         EntretienRules.HorsControle.Contains("limite de propriete"), true);
            Banc.Verifie("le passage classe sans planifier",
                         EntretienRules.HorsControle.Contains("il ne planifie rien"), true);
            Banc.Verifie("il ne dessine rien",
                         EntretienRules.PourquoiAucunDessin.Contains("ne DESSINE rien"),
                         true);
            Banc.Verifie("et la raison est plus nette que d'habitude",
                         EntretienRules.PourquoiAucunDessin
                             .Contains("contrat d'exploitation"), true);

            // Plafond du gabarit.
            List<string> textes = new List<string>
            {
                EntretienRules.FrequenceNonSpecifiee,
                EntretienRules.ObligationParTerritoire,
                EntretienRules.PretraitementAbsentDuPlan,
                EntretienRules.LOrdrePasLaPeriode, EntretienRules.Concordance(),
                EntretienRules.HorsControle, EntretienRules.PourquoiAucunDessin,
                EntretienRules.Ligne("R1", PrioriteEntretien.Soutenue, 0.42, true),
                EntretienRules.Bilan(new BilanEntretien { Examinees = 3, Classees = 3 })
            };
            BilanEntretien pour = new BilanEntretien { Examinees = 3, Classees = 3 };
            pour.Priorites[PrioriteEntretien.Soutenue] = 1;
            pour.Soutenus.Add("R1");
            pour.ObservationsNonMarquees = 1;
            textes.Add(EntretienRules.Classement(pour));
            foreach (PrioriteEntretien p in Enum.GetValues(typeof(PrioriteEntretien)))
            {
                textes.Add(EntretienRules.NomPriorite(p));
                textes.Add(EntretienRules.Explication(p));
            }
            foreach (string x in textes)
            {
                if (x == null) continue;
                int maxi = 0;
                foreach (char ch in x) if (ch > maxi) maxi = ch;
                Banc.Verifie("aucun caractere au-dela de U+00FF ("
                             + x.Substring(0, Math.Min(22, x.Length)) + ")",
                             maxi <= 0xFF, true);
            }
        }
    }
}
