using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// La limite de propriete (`COTATION LIMite`).
    ///
    /// Il faut commencer par ce que le plan NE PORTE PAS : le gabarit n'a ni calque ni bloc
    /// pour la limite, donc « en limite, au plus pres » n'est pas mesurable. Restent trois
    /// points controlables -- la presence du RLP, son compte (« 0 ou 1 » au bordereau) et
    /// ce qui se trouve en aval de lui.
    ///
    /// La reconnaissance du RLP n'est PAS reecrite : elle delegue a
    /// CoupeRules.EstLimiteProp, qui sert deja au profil en long. Les temoins de ce fichier
    /// le verifient.
    /// </summary>
    internal static class TestsLimite
    {
        internal static void Tout()
        {
            LaReconnaissance();
            Verdicts();
            LAval();
            LeRapprochement();
            LeBilan();
            CeQuiEstDit();
        }

        private static void LaReconnaissance()
        {
            Banc.Groupe("Limite : la reconnaissance, deleguee (temoin)");

            // TEMOIN : une seule definition, celle du profil en long. Les deux chaines sont
            // essayees, parce que le repere porte parfois l'indication et le bloc parfois
            // seul.
            Banc.Verifie("un repere « RLP » est reconnu",
                         LimiteProprieteRules.EstLimite("RLP", null), true);
            Banc.Verifie("un repere « BPE » aussi",
                         LimiteProprieteRules.EstLimite("BPE", null), true);
            Banc.Verifie("un nom de bloc « BPE » aussi",
                         LimiteProprieteRules.EstLimite("R3", "BPE"), true);
            Banc.Verifie("un nom qui le dit en clair",
                         LimiteProprieteRules.EstLimite("R3",
                             "Regard limite de propriete"), true);
            Banc.Verifie("avec accents",
                         LimiteProprieteRules.EstLimite(null,
                             "regard limite de propriété"), true);

            // Et la delegation est bien celle de CoupeRules, chaque chaine passee comme
            // TYPE et comme NOM -- le recogniseur traite les deux differemment.
            foreach (string x in new[] { "RLP", "bpe", "limiteProp", "regard-lp",
                                          "regardLimiteProp" })
            {
                Banc.Verifie("« " + x + " » : meme reponse que CoupeRules sur le type",
                             LimiteProprieteRules.EstLimite(x, null),
                             CoupeRules.EstLimiteProp(x, x));
            }

            // LA DIVERGENCE TROUVEE AU BANC, et signalee : un repere nomme « RLP » n'est
            // reconnu que par la voie du TYPE. COUPE ne passe que des NOMS, donc il
            // laisserait filer ce cas -- ce passage-ci essaie les deux voies.
            Banc.Verifie("« RLP » n'est PAS reconnu comme un nom",
                         CoupeRules.EstLimiteProp(null, "RLP"), false);
            Banc.Verifie("mais il l'est comme un type",
                         CoupeRules.EstLimiteProp("RLP", null), true);
            Banc.Verifie("et ce passage-ci le reconnait donc",
                         LimiteProprieteRules.EstLimite("RLP", null), true);
            // Le bloc BPE, lui, passe par les deux voies.
            Banc.Verifie("« BPE » est reconnu comme nom",
                         CoupeRules.EstLimiteProp(null, "BPE"), true);
            Banc.Verifie("et comme type",
                         CoupeRules.EstLimiteProp("BPE", null), true);

            // Ce qui n'est pas un RLP ne l'est pas.
            foreach (string x in new[] { "R1", "R12", "Regard", "T1", "S1", "" })
            {
                Banc.Verifie("« " + x + " » n'est pas un RLP",
                             LimiteProprieteRules.EstLimite(x, null), false);
            }
            Banc.Verifie("deux nuls : pas un RLP",
                         LimiteProprieteRules.EstLimite(null, null), false);
            // Un nom qui CONTIENT BPE sans commencer par lui n'en est pas un : le
            // recogniseur ancre sur le debut.
            Banc.Verifie("« SOUSBPE » n'est pas reconnu",
                         LimiteProprieteRules.EstLimite(null, "SOUSBPE"), false);
        }

        private static void Verdicts()
        {
            Banc.Groupe("Limite : presence et compte");

            Banc.Verifie("la quantite attendue maxi est 1",
                         LimiteProprieteRules.QuantiteAttendueMaxi, 1);

            Banc.Verifie("aucun -> absent",
                         LimiteProprieteRules.Juger(0), VerdictLimite.Absent);
            Banc.Verifie("un -> unique",
                         LimiteProprieteRules.Juger(1), VerdictLimite.Unique);
            Banc.Verifie("deux -> multiple",
                         LimiteProprieteRules.Juger(2), VerdictLimite.Multiple);
            Banc.Verifie("un compte negatif -> absent, sans planter",
                         LimiteProprieteRules.Juger(-1), VerdictLimite.Absent);

            foreach (VerdictLimite v in Enum.GetValues(typeof(VerdictLimite)))
            {
                Banc.Verifie("le verdict " + v + " a un nom",
                             LimiteProprieteRules.NomVerdict(v) != null, true);
            }
            Banc.Verifie("l'unique n'a rien a expliquer",
                         LimiteProprieteRules.Explication(VerdictLimite.Unique), null);

            // L'absence : prescription reglementaire ET libelle du vocabulaire -- mais le
            // plan peut mentir par omission, et c'est dit.
            string a = LimiteProprieteRules.Explication(VerdictLimite.Absent);
            Banc.Verifie("l'absence est dite prescription reglementaire",
                         a.Contains("PRESCRIPTION REGLEMENTAIRE"), true);
            Banc.Verifie("l'article de l'EPT T1 est cite", a.Contains("art. 4-5"), true);
            Banc.Verifie("le libelle du vocabulaire est cite",
                         a.Contains("TREIZE libelles"), true);
            Banc.Verifie("et la double lecture de l'absence est dite",
                         a.Contains("ou parce qu'il n'est pas dessine"), true);
            Banc.Verifie("seul le releve tranche",
                         a.Contains("releve sur site"), true);

            // Le multiple : CORRIGE. Ce passage disait « il n'y a qu'une limite, donc
            // plusieurs RLP sont une anomalie » ; regles_conception.md S7 prescrit
            // l'inverse en separatif. Le banc tient la correction.
            string m = LimiteProprieteRules.Explication(VerdictLimite.Multiple);
            Banc.Verifie("le multiple s'annonce comme une correction",
                         m.Contains("CORRECTION"), true);
            Banc.Verifie("et dit que l'affirmation etait fausse en separatif",
                         m.Contains("FAUX EN SEPARATIF"), true);
            Banc.Verifie("le « 0 ou 1 » est remis a sa place : le poste de devis",
                         m.Contains("POSTE DE DEVIS"), true);
            Banc.Verifie("les deux antennes du S7 sont citees",
                         m.Contains("regards de branchement DISTINCTS"), true);
            Banc.Verifie("plusieurs regards sont a lever, non a condamner",
                         m.Contains("a LEVER, non a condamner"), true);
            Banc.Verifie("et le passage qui tranche est nomme",
                         m.Contains("COTATION BPE"), true);
            Banc.Verifie("la quantite du bordereau reste citee",
                         m.Contains("0 ou 1"), true);
        }

        private static void LAval()
        {
            Banc.Groupe("Limite : ce qui se trouve en aval");

            List<string> amonts = new List<string> { "R1", "R2", "RLP", "RLP", "R4" };
            List<string> avals = new List<string> { "R2", "RLP", "Egout", "R4", "R5" };

            List<string> enAval = LimiteProprieteRules.EnAval("RLP", amonts, avals);
            Banc.Verifie("les deux avals du RLP sont trouves", enAval.Count, 2);
            Banc.Verifie("l'egout y est", enAval.Contains("Egout"), true);
            Banc.Verifie("et le regard aussi", enAval.Contains("R4"), true);

            // Le cas ATTENDU : le RLP est le terminus, rien en aval.
            Banc.Verifie("un RLP terminus n'a rien en aval",
                         LimiteProprieteRules.EnAval("RLP",
                             new List<string> { "R1", "R2" },
                             new List<string> { "R2", "RLP" }).Count, 0);

            // La casse n'importe pas, comme partout pour les reperes.
            Banc.Verifie("la casse du repere n'importe pas",
                         LimiteProprieteRules.EnAval("rlp", amonts, avals).Count, 2);
            Banc.Verifie("les espaces non plus",
                         LimiteProprieteRules.EnAval(" RLP ", amonts, avals).Count, 2);

            // Pas de doublon si deux canaux vont au meme aval.
            Banc.Verifie("un meme aval deux fois ne compte qu'une",
                         LimiteProprieteRules.EnAval("RLP",
                             new List<string> { "RLP", "RLP" },
                             new List<string> { "Egout", "Egout" }).Count, 1);

            // Les cas degeneres.
            Banc.Verifie("repere nul -> liste vide",
                         LimiteProprieteRules.EnAval(null, amonts, avals).Count, 0);
            Banc.Verifie("repere vide -> liste vide",
                         LimiteProprieteRules.EnAval("", amonts, avals).Count, 0);
            Banc.Verifie("listes nulles -> liste vide",
                         LimiteProprieteRules.EnAval("RLP", null, null).Count, 0);
            // Des listes de longueurs differentes ne font pas planter.
            Banc.Verifie("listes desequilibrees : on s'arrete a la plus courte",
                         LimiteProprieteRules.EnAval("RLP",
                             new List<string> { "RLP", "RLP" },
                             new List<string> { "Egout" }).Count, 1);
            // Un aval vide n'entre pas dans la liste.
            Banc.Verifie("un aval vide n'est pas retenu",
                         LimiteProprieteRules.EnAval("RLP",
                             new List<string> { "RLP" },
                             new List<string> { "  " }).Count, 0);

            // Le releve.
            BilanLimite b = new BilanLimite
            { Ouvrages = 6, EnAval = new List<string> { "Egout", "R4" } };
            string t = LimiteProprieteRules.Aval(b);
            Banc.Verifie("les avals sont comptes", t.Contains("2 ouvrages"), true);
            Banc.Verifie("et nommes", t.Contains("(Egout, R4)"), true);
            Banc.Verifie("l'interdiction est rappelee",
                         t.Contains("equipement prive en partie publique est interdit"),
                         true);
            Banc.Verifie("et l'exception aussi",
                         t.Contains("un branchement et l'egout ne sont pas"), true);
            Banc.Verifie("rien en aval -> null",
                         LimiteProprieteRules.Aval(new BilanLimite { Ouvrages = 3 }), null);
            Banc.Verifie("bilan nul -> null", LimiteProprieteRules.Aval(null), null);

            // Au-dela de six, le reste est compte.
            List<string> beaucoup = new List<string>();
            for (int i = 1; i <= 9; i++) beaucoup.Add("R" + i);
            string longue = LimiteProprieteRules.Aval(new BilanLimite
            { Ouvrages = 12, EnAval = beaucoup });
            Banc.Verifie("les six premiers sont nommes", longue.Contains("R6"), true);
            Banc.Verifie("le septieme ne l'est pas", longue.Contains("R7"), false);
            Banc.Verifie("et le reste est compte", longue.Contains("et 3 autres"), true);
        }

        private static void LeRapprochement()
        {
            Banc.Groupe("Limite : le rapprochement plan / ITV");

            // ACCORD : rien au plan, absence relevee.
            BilanLimite accord = new BilanLimite { Ouvrages = 5, AbsencesRelevees = 1 };
            Banc.Verifie("accord : le constat est coherent",
                         LimiteProprieteRules.Rapprochement(accord).Contains("ACCORD"),
                         true);
            Banc.Verifie("et le poste du bordereau qui suit est nomme",
                         LimiteProprieteRules.Rapprochement(accord)
                             .Contains("creation de regard"), true);

            // CONTRADICTION : un RLP au plan ET une absence relevee.
            BilanLimite contra = new BilanLimite { Ouvrages = 5, AbsencesRelevees = 1 };
            contra.Rlp.Add("RLP");
            string c = LimiteProprieteRules.Rapprochement(contra);
            Banc.Verifie("la contradiction est signalee",
                         c.Contains("CONTRADICTION A LEVER"), true);
            Banc.Verifie("les causes possibles sont proposees",
                         c.Contains("repere mal nomme"), true);
            Banc.Verifie("et le passage ne tranche pas",
                         c.Contains("il signale"), true);

            // Silence des deux cotes : la double lecture est dite.
            BilanLimite muet = new BilanLimite { Ouvrages = 5 };
            Banc.Verifie("silence des deux cotes : a lever au releve",
                         LimiteProprieteRules.Rapprochement(muet)
                             .Contains("A lever au releve"), true);

            // Un RLP et aucune absence relevee : rien a rapprocher.
            BilanLimite bon = new BilanLimite { Ouvrages = 5 };
            bon.Rlp.Add("RLP");
            Banc.Verifie("un RLP et pas d'absence : rien a dire",
                         LimiteProprieteRules.Rapprochement(bon), null);
            Banc.Verifie("bilan nul -> null",
                         LimiteProprieteRules.Rapprochement(null), null);
        }

        private static void LeBilan()
        {
            Banc.Groupe("Limite : bilans");

            Banc.Verifie("bilan nul -> null", LimiteProprieteRules.Bilan(null), null);
            Banc.Verifie("aucun ouvrage : le bilan le dit",
                         LimiteProprieteRules.Bilan(new BilanLimite())
                             .Contains("aucun ouvrage"), true);

            BilanLimite absent = new BilanLimite { Ouvrages = 5 };
            Banc.Verifie("aucun RLP : le bilan le dit",
                         LimiteProprieteRules.Bilan(absent)
                             .Contains("aucun regard de limite"), true);

            BilanLimite un = new BilanLimite { Ouvrages = 5 };
            un.Rlp.Add("RLP");
            Banc.Verifie("un RLP : il est nomme",
                         LimiteProprieteRules.Bilan(un).Contains("(RLP)"), true);

            BilanLimite deux = new BilanLimite { Ouvrages = 7 };
            deux.Rlp.Add("RLP"); deux.Rlp.Add("BPE");
            string d = LimiteProprieteRules.Bilan(deux);
            Banc.Verifie("deux RLP : le pluriel est dit",
                         d.Contains("plusieurs regards"), true);
            Banc.Verifie("et les deux sont nommes", d.Contains("(RLP, BPE)"), true);

            BilanLimite itv = new BilanLimite { Ouvrages = 5, AbsencesRelevees = 2 };
            Banc.Verifie("les absences relevees sont comptees",
                         LimiteProprieteRules.Bilan(itv)
                             .Contains("2 absences relevees a l'ITV"), true);
            BilanLimite itv1 = new BilanLimite { Ouvrages = 5, AbsencesRelevees = 1 };
            Banc.Verifie("au singulier pour une",
                         LimiteProprieteRules.Bilan(itv1)
                             .Contains("1 absence relevee a l'ITV"), true);
        }

        private static void CeQuiEstDit()
        {
            Banc.Groupe("Limite : ce qui est dit et ce qui manque");

            // LE REFUS CENTRAL.
            string l = LimiteProprieteRules.LimiteNonDessinee;
            // CORRIGE PAR COTATION MATerialisation : le refus portait sur le DESSIN,
            // il porte maintenant sur la DESIGNATION -- le calque, lui, existe.
            Banc.Verifie("le refus porte sur la DESIGNATION, pas sur le dessin",
                         l.StartsWith("LA LIMITE DE PROPRIETE N'EST PAS DESIGNEE"), true);
            Banc.Verifie("l'absence de calque PORTANT SON NOM est dite",
                         l.Contains("Aucun calque ni bloc ne porte son NOM"), true);
            Banc.Verifie("la correction est portee dans le texte",
                         l.Contains("CORRECTION APPORTEE PAR COTATION MATerialisation"),
                         true);
            Banc.Verifie("elle nomme le calque qui existe pourtant",
                         l.Contains("A002-CADASTRE"), true);
            Banc.Verifie("et dit que la premiere moitie etait FAUSSE",
                         l.Contains("FAUSSE"), true);
            Banc.Verifie("le refus lui-meme tient entier",
                         l.Contains("tient donc entier"), true);
            Banc.Verifie("la preuve du depouillement est donnee",
                         l.Contains("une seule fois"), true);
            Banc.Verifie("la prescription non mesurable est citee",
                         l.Contains("LE PLUS PRES POSSIBLE DE CELLE-CI"), true);
            Banc.Verifie("et dite non mesurable",
                         l.Contains("PAS MESURABLE"), true);
            // LE POINT DELICAT : ne pas deviner la limite depuis une cloture.
            Banc.Verifie("aucune limite n'est devinee depuis une cloture",
                         l.Contains("cloture"), true);
            Banc.Verifie("et la raison est donnee",
                         l.Contains("donnee fonciere"), true);

            // La recommandation, precise et actionnable.
            string r = LimiteProprieteRules.CeQuiRendraitMesurable;
            Banc.Verifie("le calque manquant est nomme",
                         r.Contains("CALQUE DE LIMITE DE PROPRIETE"), true);
            Banc.Verifie("le gain est dit", r.Contains("deviendrait calculable"), true);
            Banc.Verifie("le parallele avec le marquage de DEFAUT est fait",
                         r.Contains("marquage des annotations de DEFAUT"), true);
            Banc.Verifie("et la balle est mise dans le camp du dessin",
                         r.Contains("cote du DESSIN, pas du code"), true);
            // Le remede a change : ce n'est pas un calque de plus, c'est une entite.
            Banc.Verifie("la recommandation est corrigee",
                         r.Contains("CORRIGE PAR COTATION MATerialisation"), true);
            Banc.Verifie("elle dit que le calque existe deja",
                         r.Contains("Le calque EXISTE deja"), true);
            Banc.Verifie("et nomme le vrai maillon manquant",
                         r.Contains("DESIGNATION"), true);
            Banc.Verifie("en citant le chemin de donnees de l'app",
                         r.Contains("EPSG:2154"), true);

            // Les trois points controlables.
            string t = LimiteProprieteRules.TroisPointsControlables;
            Banc.Verifie("les trois points sont annonces",
                         t.Contains("TROIS POINTS"), true);
            Banc.Verifie("la presence", t.Contains("LA PRESENCE"), true);
            Banc.Verifie("le compte avec sa source", t.Contains("0 ou 1"), true);
            Banc.Verifie("et l'attendu renvoye au reseau public",
                         t.Contains("1 en unitaire et 2 en separatif"), true);
            Banc.Verifie("l'aval avec la regle d'interdiction",
                         t.Contains("INTERDIT L'EQUIPEMENT PRIVE EN PARTIE PUBLIQUE"), true);
            Banc.Verifie("et la question canonique est citee",
                         t.Contains("Q011"), true);

            // LA LIMITE DE CE QUE LE PASSAGE AFFIRME.
            string lo = LimiteProprieteRules.LocaliserNestPasQualifier;
            Banc.Verifie("le partage des roles est dit",
                         lo.Contains("LOCALISE, LE REGLEMENT QUALIFIE"), true);
            Banc.Verifie("l'exception legitime est nommee",
                         lo.Contains("l'egout lui-meme le sont"), true);
            Banc.Verifie("l'index par territoire est nomme",
                         lo.Contains("constat_article_index.md"), true);
            Banc.Verifie("et rien n'est declare non conforme",
                         lo.Contains("Rien n'est donc declare non conforme"), true);

            // Le tampon et le modele agree.
            string ta = LimiteProprieteRules.TamponEtModele;
            Banc.Verifie("le tampon hermetique est cite",
                         ta.Contains("TAMPON HERMETIQUE"), true);
            Banc.Verifie("le modele agree par le service aussi",
                         ta.Contains("AGREE PAR LE SERVICE"), true);
            Banc.Verifie("« de visite ET de curage » est cite",
                         ta.Contains("ET DE CURAGE"), true);
            Banc.Verifie("et le skill a consulter est nomme",
                         ta.Contains("arod-formulaire-reglement"), true);

            Banc.Verifie("la distance est dite hors portee faute de DESIGNATION",
                         LimiteProprieteRules.HorsControle
                             .Contains("faute de limite DESIGNEE"), true);
            Banc.Verifie("le plan n'est pas un document cadastral",
                         LimiteProprieteRules.HorsControle.Contains("cadastral"), true);
            Banc.Verifie("et le lien avec l'entretien est fait",
                         LimiteProprieteRules.HorsControle
                             .Contains("COTATION ENTretien"), true);
            Banc.Verifie("il ne dessine rien",
                         LimiteProprieteRules.PourquoiAucunDessin
                             .Contains("ne DESSINE rien"), true);
            Banc.Verifie("et surtout pas la limite",
                         LimiteProprieteRules.PourquoiAucunDessin
                             .Contains("ne va surtout pas dessiner"), true);
            Banc.Verifie("l'absence du regard est renvoyee a DEFAUT",
                         LimiteProprieteRules.PourquoiAucunDessin
                             .Contains("travail de DEFAUT"), true);

            // Plafond du gabarit.
            BilanLimite pour = new BilanLimite
            { Ouvrages = 6, AbsencesRelevees = 1, EnAval = new List<string> { "Egout" } };
            pour.Rlp.Add("RLP");
            List<string> textes = new List<string>
            {
                LimiteProprieteRules.LimiteNonDessinee,
                LimiteProprieteRules.CeQuiRendraitMesurable,
                LimiteProprieteRules.TroisPointsControlables,
                LimiteProprieteRules.LocaliserNestPasQualifier,
                LimiteProprieteRules.TamponEtModele,
                LimiteProprieteRules.HorsControle,
                LimiteProprieteRules.PourquoiAucunDessin,
                LimiteProprieteRules.Bilan(pour),
                LimiteProprieteRules.Aval(pour),
                LimiteProprieteRules.Rapprochement(pour)
            };
            foreach (VerdictLimite v in Enum.GetValues(typeof(VerdictLimite)))
            {
                textes.Add(LimiteProprieteRules.NomVerdict(v));
                textes.Add(LimiteProprieteRules.Explication(v));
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
    }
}
