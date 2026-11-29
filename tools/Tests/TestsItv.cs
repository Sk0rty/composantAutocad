using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// L'inspection televisee (`COTATION ITV`).
    ///
    /// Ici le referentiel est ABONDANT -- l'ITV est le coeur du metier AROD -- mais tout
    /// vit dans le DOSSIER d'inspection, pas dans le dessin. Ce que le dessin porte, ce
    /// sont les observations posees sur A700-OBSERVATIONS par la commande DEFAUT.
    ///
    /// Le temoin central de ce fichier : les treize libelles de DefautRules sont confrontes
    /// UN PAR UN a la liste du vocabulaire controle, recopiee ici depuis
    /// vocabulaire_controle_arod.md S3. L'alignement est PROUVE, pas suppose -- c'est la
    /// condition pour que arod-redaction-rapport lise le plan.
    /// </summary>
    internal static class TestsItv
    {
        /// <summary>
        /// Les treize libelles du vocabulaire controle, recopies depuis
        /// vocabulaire_controle_arod.md S3, dans son ordre. C'est la REFERENCE : si
        /// DefautRules s'en ecarte, c'est DefautRules qui a tort.
        /// </summary>
        private static readonly string[] VocabulaireReference =
        {
            "fissures", "casse", "dépôt dur incrusté", "rétention d'effluents", "flache",
            "corrosion", "corrosion perforante", "té de visite fuyard", "ovalisation",
            "présence de radicelles", "présence de racines", "emboîtement incomplet",
            "absence de regard de limite de propriété"
        };

        /// <summary>Les trois familles, meme source.</summary>
        private static readonly string[] FamillesReference =
        {
            "de type structurel", "de type d'étanchéité", "de fonctionnement hydraulique"
        };

        internal static void Tout()
        {
            LAlignement();
            LesLignes();
            LaSeverite();
            LeVocabulaire();
            LesFautives();
            LaCouverture();
            LePerimetre();
            LesBilans();
            CeQuiEstDit();
        }

        private static void LAlignement()
        {
            Banc.Groupe("ITV : l'alignement du vocabulaire (temoin)");

            // TEMOIN : treize libelles, un par un, dans l'ordre du referentiel.
            Banc.Verifie("treize defauts au catalogue",
                         DefautRules.Catalogue.Count, VocabulaireReference.Length);
            for (int i = 0; i < VocabulaireReference.Length
                            && i < DefautRules.Catalogue.Count; i++)
            {
                Banc.Verifie("libelle " + (i + 1) + " conforme au vocabulaire controle",
                             DefautRules.Catalogue[i].Libelle, VocabulaireReference[i]);
            }

            Banc.Verifie("trois familles",
                         DefautRules.Familles.Count, FamillesReference.Length);
            for (int i = 0; i < FamillesReference.Length
                            && i < DefautRules.Familles.Count; i++)
            {
                Banc.Verifie("famille " + (i + 1) + " conforme au vocabulaire controle",
                             DefautRules.Familles[i].Libelle, FamillesReference[i]);
            }

            // Les mots-cles restent tapables dans une invite AutoCAD : ni espace ni accent.
            int fautifs = 0;
            HashSet<string> vus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Defaut d in DefautRules.Catalogue)
            {
                if (d.MotCle.IndexOf(' ') >= 0) fautifs++;
                foreach (char c in d.MotCle) if (c > 127) fautifs++;
                if (!vus.Add(d.MotCle)) fautifs++;
            }
            foreach (Defaut f in DefautRules.Familles)
            {
                if (f.MotCle.IndexOf(' ') >= 0) fautifs++;
                foreach (char c in f.MotCle) if (c > 127) fautifs++;
                if (!vus.Add(f.MotCle)) fautifs++;
            }
            Banc.Verifie("les seize mots-cles sont tapables et distincts", fautifs, 0);

            // Et les libelles, eux, PORTENT leurs accents : c'est ce qui s'ecrit sur le
            // plan, et le gabarit les admet (tous sous U+00FF).
            int maxi = 0;
            foreach (Defaut d in DefautRules.Catalogue)
                foreach (char c in d.Libelle) if (c > maxi) maxi = c;
            Banc.Verifie("les libelles tiennent sous le plafond U+00FF du gabarit",
                         maxi <= 0xFF, true);
            Banc.Verifie("et ils portent bien des accents",
                         maxi > 127, true);
        }

        private static void LesLignes()
        {
            Banc.Groupe("ITV : decoupe des annotations");

            List<string> l = ItvRules.Lignes("fissures\\Pcasse");
            Banc.Verifie("le separateur MTEXT decoupe", l.Count, 2);
            Banc.Verifie("premiere ligne", l[0], "fissures");
            Banc.Verifie("seconde ligne", l[1], "casse");

            Banc.Verifie("les retours a la ligne aussi",
                         ItvRules.Lignes("fissures\ncasse").Count, 2);
            Banc.Verifie("les retours chariot aussi",
                         ItvRules.Lignes("fissures\r\ncasse").Count, 2);
            Banc.Verifie("les lignes vides sont ecartees",
                         ItvRules.Lignes("fissures\\P\\P  \\Pcasse").Count, 2);
            Banc.Verifie("les espaces sont retires",
                         ItvRules.Lignes("  fissures  ")[0], "fissures");

            Banc.Verifie("texte vide -> aucune ligne", ItvRules.Lignes("").Count, 0);
            Banc.Verifie("texte nul -> aucune ligne", ItvRules.Lignes(null).Count, 0);
            Banc.Verifie("que des espaces -> aucune ligne",
                         ItvRules.Lignes("   \\P  ").Count, 0);
        }

        private static void LaSeverite()
        {
            Banc.Groupe("ITV : la severite, lue et jamais deduite");

            Banc.Verifie("la severite est lue", ItvRules.Severite("fissures (3/5)"), 3);
            Banc.Verifie("et retiree du libelle",
                         ItvRules.SansSeverite("fissures (3/5)"), "fissures");
            for (int n = 1; n <= 5; n++)
            {
                Banc.Verifie("severite " + n + " reconnue",
                             ItvRules.Severite("casse (" + n + "/5)"), n);
            }

            // Hors 1..5, ce n'est pas une severite : DEFAUT ne l'ecrirait pas ainsi.
            Banc.Verifie("zero n'est pas une severite",
                         ItvRules.Severite("casse (0/5)"), 0);
            Banc.Verifie("six non plus", ItvRules.Severite("casse (6/5)"), 0);
            Banc.Verifie("et le texte reste intact",
                         ItvRules.SansSeverite("casse (6/5)"), "casse (6/5)");

            // TOUTE AUTRE PARENTHESE EST LAISSEE EN PLACE : l'effacer masquerait ce que
            // l'analyste a ecrit.
            Banc.Verifie("une parenthese ordinaire est conservee",
                         ItvRules.SansSeverite("casse (amont)"), "casse (amont)");
            Banc.Verifie("et n'est pas prise pour une severite",
                         ItvRules.Severite("casse (amont)"), 0);
            Banc.Verifie("une fraction d'une autre forme est conservee",
                         ItvRules.SansSeverite("casse (3/4)"), "casse (3/4)");
            Banc.Verifie("sans severite : zero",
                         ItvRules.Severite("fissures"), 0);
            Banc.Verifie("et le libelle est rendu tel quel",
                         ItvRules.SansSeverite("fissures"), "fissures");
            Banc.Verifie("ligne nulle : pas de plantage",
                         ItvRules.SansSeverite(null), null);
            Banc.Verifie("et severite nulle", ItvRules.Severite(null), 0);
        }

        private static void LeVocabulaire()
        {
            Banc.Groupe("ITV : le vocabulaire effectivement ecrit");

            // Les treize libelles passent, et les trois familles aussi.
            foreach (Defaut d in DefautRules.Catalogue)
            {
                Banc.Verifie("« " + d.Libelle + " » est au vocabulaire",
                             ItvRules.AuVocabulaire(d.Libelle), true);
            }
            foreach (Defaut f in DefautRules.Familles)
            {
                Banc.Verifie("« " + f.Libelle + " » est au vocabulaire",
                             ItvRules.AuVocabulaire(f.Libelle), true);
                Banc.Verifie("et reconnue comme famille",
                             ItvRules.EstFamille(f.Libelle), true);
            }
            Banc.Verifie("un defaut n'est pas une famille",
                         ItvRules.EstFamille("fissures"), false);

            // Avec severite collee : toujours conforme.
            Banc.Verifie("un libelle avec severite reste conforme",
                         ItvRules.AuVocabulaire("fissures (4/5)"), true);

            // La CASSE est ignoree : un plan ancien peut porter une capitale initiale.
            Banc.Verifie("une capitale initiale passe",
                         ItvRules.AuVocabulaire("Fissures"), true);
            Banc.Verifie("les capitales partout aussi",
                         ItvRules.AuVocabulaire("CASSE"), true);

            // LES ACCENTS, NON : « depot dur incruste » n'est pas le libelle du
            // vocabulaire, et le laisser passer rendrait le controle inutile.
            Banc.Verifie("sans accents : HORS vocabulaire",
                         ItvRules.AuVocabulaire("depot dur incruste"), false);
            Banc.Verifie("le libelle accentue, lui, passe",
                         ItvRules.AuVocabulaire("dépôt dur incrusté"), true);

            // Tout le reste est hors vocabulaire.
            foreach (string x in new[] { "contrepente", "tuyau casse", "fissure",
                                          "RAS", "a voir", "" })
            {
                Banc.Verifie("« " + x + " » est hors vocabulaire",
                             ItvRules.AuVocabulaire(x), false);
            }
            Banc.Verifie("le singulier « fissure » ne passe pas pour « fissures »",
                         ItvRules.AuVocabulaire("fissure"), false);
            Banc.Verifie("ligne nulle : hors vocabulaire",
                         ItvRules.AuVocabulaire(null), false);
            Banc.Verifie("espaces seuls : hors vocabulaire",
                         ItvRules.AuVocabulaire("   "), false);
        }

        private static void LesFautives()
        {
            Banc.Groupe("ITV : les lignes fautives");

            Banc.Verifie("une annotation conforme n'a aucune fautive",
                         ItvRules.HorsVocabulaire("fissures\\Pde type structurel").Count, 0);

            List<string> h = ItvRules.HorsVocabulaire(
                "fissures\\Ptuyau casse\\Pde type structurel\\PRAS");
            Banc.Verifie("deux lignes fautives relevees", h.Count, 2);
            Banc.Verifie("la premiere est nommee", h[0], "tuyau casse");
            Banc.Verifie("la seconde aussi", h[1], "RAS");

            // Une annotation de DEFAUT, telle qu'il l'ecrit, passe entierement.
            string pose = DefautRules.Etiquette(
                new List<string> { "fissures", "corrosion" }, 3, "de type structurel");
            Banc.Verifie("ce que DEFAUT pose est entierement conforme",
                         ItvRules.HorsVocabulaire(pose).Count, 0);
            Banc.Verifie("et compte bien trois lignes",
                         ItvRules.Lignes(pose).Count, 3);
            Banc.Verifie("dont la severite est relue",
                         ItvRules.Severite(ItvRules.Lignes(pose)[0]), 3);

            Banc.Verifie("rien a signaler -> pas de ligne",
                         ItvRules.LigneHorsVocabulaire(0, 5, null), null);

            string l = ItvRules.LigneHorsVocabulaire(2, 7,
                new List<string> { "tuyau casse", "RAS" });
            Banc.Verifie("le compte est donne",
                         l.Contains("2 lignes hors vocabulaire sur 7"), true);
            Banc.Verifie("et les lignes sont citees entre guillemets",
                         l.Contains("« tuyau casse », « RAS »"), true);
            Banc.Verifie("une seule : singulier",
                         ItvRules.LigneHorsVocabulaire(1, 7,
                             new List<string> { "RAS" })
                             .Contains("1 ligne hors vocabulaire"), true);

            // Au-dela de six, le reste est compte : une ligne de console qui deborde ne se
            // lit plus.
            List<string> beaucoup = new List<string>();
            for (int i = 1; i <= 9; i++) beaucoup.Add("obs" + i);
            string longue = ItvRules.LigneHorsVocabulaire(9, 20, beaucoup);
            Banc.Verifie("les six premieres sont citees",
                         longue.Contains("« obs6 »"), true);
            Banc.Verifie("la septieme ne l'est pas", longue.Contains("« obs7 »"), false);
            Banc.Verifie("et le reste est compte", longue.Contains("et 3 autres"), true);
            List<string> six = new List<string>();
            for (int i = 1; i <= 6; i++) six.Add("obs" + i);
            Banc.Verifie("pile six : rien a compter",
                         ItvRules.LigneHorsVocabulaire(6, 20, six).Contains("autre"),
                         false);
            List<string> sept = new List<string>(six) { "obs7" };
            Banc.Verifie("sept : « et 1 autre », au singulier",
                         ItvRules.LigneHorsVocabulaire(7, 20, sept)
                             .Contains("et 1 autre"), true);
        }

        private static void LaCouverture()
        {
            Banc.Groupe("ITV : la couverture, et sa fiabilite");

            // Tout marque : la couverture est fiable.
            BilanItv net = new BilanItv
            {
                Troncons = 7, TronconsAvecObs = 7, Marquees = 9, NonMarquees = 0
            };
            Banc.Verifie("tout marque : couverture fiable",
                         ItvRules.CouvertureFiable(net), true);
            string c = ItvRules.Couverture(net);
            Banc.Verifie("elle donne la proportion", c.Contains("7 troncon(s) sur 7"), true);
            Banc.Verifie("sans troncon muet a signaler",
                         c.Contains("sans observation"), false);
            Banc.Verifie("et sans avertissement",
                         c.Contains("INCOMPLETE"), false);

            // Des troncons muets, mais tout marque : le constat est FIABLE.
            BilanItv muets = new BilanItv
            {
                Troncons = 7, TronconsAvecObs = 5, Marquees = 6, NonMarquees = 0,
                Muets = new List<string> { "R3", "R6" }
            };
            Banc.Verifie("des muets mais tout marque : toujours fiable",
                         ItvRules.CouvertureFiable(muets), true);
            string cm = ItvRules.Couverture(muets);
            Banc.Verifie("les muets sont comptes",
                         cm.Contains("2 troncons sans observation"), true);
            Banc.Verifie("et NOMMES, pas seulement comptes",
                         cm.Contains("(R3, R6)"), true);
            Banc.Verifie("sans avertissement d'incompletude",
                         cm.Contains("INCOMPLETE"), false);

            // UNE SEULE annotation non marquee suffit a rendre le constat incomplet.
            BilanItv heritage = new BilanItv
            {
                Troncons = 7, TronconsAvecObs = 5, Marquees = 6, NonMarquees = 1,
                Muets = new List<string> { "R3", "R6" }
            };
            Banc.Verifie("une seule non marquee : plus fiable",
                         ItvRules.CouvertureFiable(heritage), false);
            string ch = ItvRules.Couverture(heritage);
            Banc.Verifie("l'incompletude est signalee",
                         ch.Contains("ATTENTION, INCOMPLETE"), true);
            Banc.Verifie("au singulier pour une seule",
                         ch.Contains("1 annotation n'est pas marquee"), true);
            Banc.Verifie("le risque est dit : un muet peut en porter une",
                         ch.Contains("peut en porter une"), true);
            Banc.Verifie("le pluriel pour plusieurs",
                         ItvRules.Couverture(new BilanItv
                         { Troncons = 3, TronconsAvecObs = 1, NonMarquees = 4 })
                             .Contains("4 annotations ne sont pas marquees"), true);

            // Au-dela de six muets, le reste est compte.
            List<string> beaucoup = new List<string>();
            for (int i = 1; i <= 9; i++) beaucoup.Add("R" + i);
            string cl = ItvRules.Couverture(new BilanItv
            {
                Troncons = 12, TronconsAvecObs = 3, NonMarquees = 0, Muets = beaucoup
            });
            Banc.Verifie("les six premiers muets sont nommes",
                         cl.Contains("R6"), true);
            Banc.Verifie("le septieme ne l'est pas", cl.Contains("R7"), false);
            Banc.Verifie("et le reste est compte", cl.Contains("et 3 autres"), true);

            // Un muet au singulier.
            Banc.Verifie("un seul muet : singulier",
                         ItvRules.Couverture(new BilanItv
                         {
                             Troncons = 2, TronconsAvecObs = 1, NonMarquees = 0,
                             Muets = new List<string> { "R2" }
                         }).Contains("1 troncon sans observation"), true);

            // Garde-fou : un compte incoherent ne doit pas produire un negatif.
            Banc.Verifie("plus de couverts que de troncons : aucun muet annonce",
                         ItvRules.Couverture(new BilanItv
                         { Troncons = 2, TronconsAvecObs = 5, NonMarquees = 0 })
                             .Contains("sans observation"), false);

            Banc.Verifie("aucun troncon -> null",
                         ItvRules.Couverture(new BilanItv()), null);
            Banc.Verifie("bilan nul -> null", ItvRules.Couverture(null), null);
            Banc.Verifie("bilan nul : pas fiable non plus",
                         ItvRules.CouvertureFiable(null), false);
        }

        private static void LePerimetre()
        {
            Banc.Groupe("ITV : le perimetre");

            BilanItv b = new BilanItv { Troncons = 7, LongueurM = 62.0 };
            string t = ItvRules.Perimetre(b);
            Banc.Verifie("les troncons sont comptes",
                         t.Contains("7 troncons enterres"), true);
            Banc.Verifie("la longueur aussi", t.Contains("62.00 m developpes"), true);
            Banc.Verifie("et le poste du devis est nomme",
                         t.Contains("poste 2.2"), true);

            Banc.Verifie("longueur inconnue : pas de metres inventes",
                         ItvRules.Perimetre(new BilanItv
                         { Troncons = 3, LongueurM = double.NaN })
                             .Contains("developpes"), false);
            Banc.Verifie("un seul troncon : singulier",
                         ItvRules.Perimetre(new BilanItv { Troncons = 1, LongueurM = 8.0 })
                             .Contains("1 troncon enterre"), true);
            Banc.Verifie("aucun troncon -> null",
                         ItvRules.Perimetre(new BilanItv()), null);
            Banc.Verifie("bilan nul -> null", ItvRules.Perimetre(null), null);
        }

        private static void LesBilans()
        {
            Banc.Groupe("ITV : bilans");

            Banc.Verifie("bilan nul -> null", ItvRules.Bilan(null), null);

            string vide = ItvRules.Bilan(new BilanItv());
            Banc.Verifie("aucune observation : le calque est nomme",
                         vide.Contains(CalquesArod.Observations), true);
            Banc.Verifie("et le calque est bien celui du gabarit",
                         CalquesArod.Observations, "A700-OBSERVATIONS");

            BilanItv b = new BilanItv
            {
                Annotations = 5, AuVocabulaire = 9, HorsVocabulaire = 2,
                AvecSeverite = 4, AvecFamille = 3
            };
            string s = ItvRules.Bilan(b);
            Banc.Verifie("les annotations sont comptees",
                         s.Contains("5 annotations"), true);
            Banc.Verifie("les lignes conformes aussi",
                         s.Contains("9 lignes au vocabulaire"), true);
            Banc.Verifie("et les fautives", s.Contains("2 hors vocabulaire"), true);

            BilanItv propre = new BilanItv { Annotations = 2, AuVocabulaire = 3 };
            Banc.Verifie("rien de fautif : pas de mention",
                         ItvRules.Bilan(propre).Contains("hors vocabulaire"), false);

            BilanItv un = new BilanItv { Annotations = 1, AuVocabulaire = 1 };
            Banc.Verifie("une seule : singulier",
                         ItvRules.Bilan(un), "1 annotation · 1 ligne au vocabulaire");

            // Les facultatifs : dits sans etre reproches.
            string f = ItvRules.Facultatifs(b);
            Banc.Verifie("la severite est comptee", f.Contains("4 observation(s)"), true);
            Banc.Verifie("la famille aussi", f.Contains("3 une famille"), true);
            Banc.Verifie("et leur absence n'est pas un defaut",
                         f.Contains("n'est pas un defaut du plan"), true);
            Banc.Verifie("aucune annotation : rien a dire",
                         ItvRules.Facultatifs(new BilanItv()), null);
        }

        private static void CeQuiEstDit()
        {
            Banc.Groupe("ITV : ce qui est dit et ce qui manque");

            // LA reserve capitale.
            string a = ItvRules.AbsenceNestPasConformite;
            Banc.Verifie("la reserve est annoncee comme capitale",
                         a.StartsWith("RESERVE CAPITALE"), true);
            Banc.Verifie("les deux lectures possibles sont dites",
                         a.Contains("soit SAIN, soit NON INSPECTE"), true);
            Banc.Verifie("et que le plan ne sait pas trancher",
                         a.Contains("NE SAIT PAS LEQUEL"), true);
            Banc.Verifie("l'absence n'est pas un constat de conformite",
                         a.Contains("pas un constat de conformite"), true);
            Banc.Verifie("et que le marquage n'y change rien",
                         a.Contains("le marquage n'y change rien"), true);
            Banc.Verifie("portent une observation n'est pas ont ete inspectes",
                         a.Contains("pas lesquels ont ete INSPECTES"), true);
            Banc.Verifie("c'est au dossier de dire ce qui a ete vu",
                         a.Contains("dossier d'inspection"), true);

            // LE MARQUAGE, et les deux cas qui restent non marques.
            string li = ItvRules.MarquageEtHeritage;
            Banc.Verifie("le marquage est annonce comme existant",
                         li.StartsWith("LE MARQUAGE EXISTE DESORMAIS"), true);
            Banc.Verifie("ce qui est inscrit est nomme", li.Contains("HANDLE"), true);
            Banc.Verifie("le metrage est dit gratuit", li.Contains("gratuit"), true);
            Banc.Verifie("le clic est dit demande, Entree passant",
                         li.Contains("Entree passe"), true);
            Banc.Verifie("les deux cas non marques sont nommes",
                         li.Contains("DEUX CAS RESTENT NON MARQUES"), true);
            Banc.Verifie("et dits non fautifs",
                         li.Contains("ne sont pas des erreurs"), true);
            Banc.Verifie("la couverture est dite INCOMPLETE et non fausse",
                         li.Contains("INCOMPLETE et non fausse"), true);
            Banc.Verifie("aucun rattrapage automatique n'est promis",
                         li.Contains("aucun rattrapage automatique"), true);
            Banc.Verifie("et le refus de deviner par proximite est maintenu",
                         li.Contains("n'est pas un critere"), true);

            // L'alignement, et pourquoi il compte.
            Banc.Verifie("l'alignement est annonce",
                         ItvRules.VocabulaireAligne.Contains("VOCABULAIRE ALIGNE"), true);
            Banc.Verifie("la source est citee",
                         ItvRules.VocabulaireAligne.Contains(
                             "vocabulaire_controle_arod.md S3"), true);
            Banc.Verifie("la demande du referentiel est citee",
                         ItvRules.VocabulaireAligne.Contains("aligner ... sur ce lexique"),
                         true);
            Banc.Verifie("et la consequence d'un ecart",
                         ItvRules.VocabulaireAligne.Contains("MUETTE"), true);

            // Les trois manques.
            Banc.Verifie("la correspondance famille est dite absente",
                         ItvRules.CorrespondanceFamilleAbsente.Contains(
                             "N'EST PAS DANS LES SOURCES"), true);
            Banc.Verifie("et la combinaison prevue par le vocabulaire est citee",
                         ItvRules.CorrespondanceFamilleAbsente.Contains("combinaison"),
                         true);
            Banc.Verifie("la severite est dite lue et non deduite",
                         ItvRules.SeveriteJamaisDeduite.Contains("LUE, JAMAIS DEDUITE"),
                         true);
            Banc.Verifie("le catalogue non porte est nomme",
                         ItvRules.SeveriteJamaisDeduite.Contains("obsSev"), true);

            // LE MANQUE NOUVEAU : pas de table vers les codes EN 13508-2.
            string c = ItvRules.CodesEn13508SansTable;
            Banc.Verifie("l'absence de table est annoncee",
                         c.Contains("AUCUNE TABLE"), true);
            Banc.Verifie("la codification existante est citee",
                         c.Contains("canalyse_codes_defauts.json"), true);
            Banc.Verifie("le champ code du modele aussi",
                         c.Contains("champ « code »"), true);
            Banc.Verifie("et ce que le passage ne fait donc pas",
                         c.Contains("verifie le libelle, pas le code"), true);
            Banc.Verifie("avec le cote ou la table doit s'ecrire",
                         c.Contains("du cote du referentiel"), true);

            // La reference cassee, trouvee en chemin.
            string r = ItvRules.ReferenceCassee;
            Banc.Verifie("la reference cassee est signalee",
                         r.Contains("N'EXISTE PAS"), true);
            Banc.Verifie("le skill en cause est nomme",
                         r.Contains("canalyse-entrainement"), true);
            Banc.Verifie("le fichier manquant aussi",
                         r.Contains("lexique_defauts_en13508.md"), true);
            Banc.Verifie("et le lien avec le manque ci-dessus est fait",
                         r.Contains("table de correspondance"), true);

            // La limite de lecture, dite plutot que subie.
            Banc.Verifie("la limite de lecture est dite",
                         ItvRules.LimiteDeLecture.Contains("TEXTE BRUT"), true);
            Banc.Verifie("le faux positif possible est admis",
                         ItvRules.LimiteDeLecture.Contains("signale a tort"), true);
            Banc.Verifie("la casse est dite ignoree",
                         ItvRules.LimiteDeLecture.Contains("ignore la CASSE"), true);
            Banc.Verifie("et les accents non",
                         ItvRules.LimiteDeLecture.Contains("PAS les accents"), true);

            Banc.Verifie("ce qui vit au dossier est dit hors portee",
                         ItvRules.HorsControle.Contains("DOSSIER d'inspection"), true);
            Banc.Verifie("et la limite de fond : dicible, pas juste",
                         ItvRules.HorsControle.Contains("DICIBLE"), true);
            Banc.Verifie("le passage dit qu'il ne dessine rien",
                         ItvRules.PourquoiAucunDessin.Contains("ne DESSINE rien"), true);
            Banc.Verifie("et le partage avec DEFAUT",
                         ItvRules.PourquoiAucunDessin.Contains("est celui-ci"), true);

            // Plafond du gabarit.
            List<string> textes = new List<string>
            {
                ItvRules.AbsenceNestPasConformite, ItvRules.VocabulaireAligne,
                ItvRules.CorrespondanceFamilleAbsente, ItvRules.SeveriteJamaisDeduite,
                ItvRules.CodesEn13508SansTable, ItvRules.ReferenceCassee,
                ItvRules.LimiteDeLecture, ItvRules.MarquageEtHeritage,
                ItvRules.HorsControle,
                ItvRules.Couverture(new BilanItv
                {
                    Troncons = 7, TronconsAvecObs = 5, NonMarquees = 2,
                    Muets = new List<string> { "R3", "R6" }
                }),
                ItvRules.PourquoiAucunDessin,
                ItvRules.Perimetre(new BilanItv { Troncons = 7, LongueurM = 62.0 }),
                ItvRules.Bilan(new BilanItv
                { Annotations = 5, AuVocabulaire = 9, HorsVocabulaire = 2 }),
                ItvRules.Facultatifs(new BilanItv { Annotations = 5 }),
                ItvRules.LigneHorsVocabulaire(1, 3, new List<string> { "RAS" })
            };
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
