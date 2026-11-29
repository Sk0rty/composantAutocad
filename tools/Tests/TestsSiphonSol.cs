using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;
using AutoCADExtensions.Modules.Canalisations;

namespace ArodTests
{
    /// <summary>
    /// Le banc du SIPHON DE SOL (`COTATION SOL`).
    ///
    /// Le point de depart est un silence : regles_conception.md S6.1 nomme TROIS ouvrages
    /// prescrits et le siphon de sol n'y est pas. Tout vient des reglements de territoire,
    /// et le banc tient les cinq questions trouvees, les deux qui se calculent, et les
    /// trois qui ne se calculent pas.
    /// </summary>
    internal static class TestsSiphonSol
    {
        internal static void Tout()
        {
            Reconnaissance();
            Raccordements();
            Multiples();
            Territoires();
            Prix();
            Libelles();
            Bilans();
            Textes();
            Plafond();
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Reconnaissance()
        {
            Banc.Groupe("Siphon de sol : reconnaissance, et la grille que VGP y met");

            Banc.Verifie("le bloc du gabarit est reconnu",
                         SiphonSolRules.EstSiphonDeSol(BlocsPiecesNoms.SiphonSol), true);
            Banc.Verifie("la casse et les espaces sont ignores",
                         SiphonSolRules.EstSiphonDeSol(
                             "  " + BlocsPiecesNoms.SiphonSol.ToUpperInvariant() + " "),
                         true);
            // Le siphon TE n'est pas un siphon de sol : c'est le siphon de parcours.
            Banc.Verifie("le siphon te n'est pas un siphon de sol",
                         SiphonSolRules.EstSiphonDeSol(BlocsPiecesNoms.SiphonTe), false);
            Banc.Verifie("et le sphParcours non plus",
                         SiphonSolRules.EstSiphonDeSol(
                             BlocsPiecesNoms.SiphonParcours), false);
            Banc.Verifie("un te de visite non plus",
                         SiphonSolRules.EstSiphonDeSol(BlocsPiecesNoms.TeVisite), false);
            Banc.Verifie("un nom vide ne plante pas",
                         SiphonSolRules.EstSiphonDeSol(""), false);
            Banc.Verifie("un nom null non plus",
                         SiphonSolRules.EstSiphonDeSol(null), false);

            // Les grilles : reconnues parce que VGP art. 40 les met sous le meme article.
            Banc.Verifie("Grille 30x30 est une grille",
                         SiphonSolRules.EstGrille("Grille 30x30"), true);
            Banc.Verifie("Grille 60x60 aussi",
                         SiphonSolRules.EstGrille("Grille 60x60"), true);
            Banc.Verifie("le bloc dynamique G01grille aussi",
                         SiphonSolRules.EstGrille(BlocsPiecesNoms.GrilleGeometrie), true);
            Banc.Verifie("un siphon de sol n'est pas une grille",
                         SiphonSolRules.EstGrille(BlocsPiecesNoms.SiphonSol), false);
            Banc.Verifie("un regard carre non plus",
                         SiphonSolRules.EstGrille("Regard 40x40"), false);
            Banc.Verifie("un nom vide non plus",
                         SiphonSolRules.EstGrille(""), false);

            // Les deux familles sont des ouvrages de sol, et rien d'autre ne l'est.
            Banc.Verifie("le siphon de sol est un ouvrage de sol",
                         SiphonSolRules.EstOuvrageDeSol(BlocsPiecesNoms.SiphonSol), true);
            Banc.Verifie("la grille aussi",
                         SiphonSolRules.EstOuvrageDeSol("Grille 40x40"), true);
            Banc.Verifie("le siphon de parcours NON : il a son propre passage",
                         SiphonSolRules.EstOuvrageDeSol(BlocsPiecesNoms.SiphonTe), false);
            Banc.Verifie("et le prefixe de repere de la grille est bien G",
                         BlocsPiecesNoms.GrillePrefixeRepere, "G");
            Banc.Verifie("celui du siphon est SPH",
                         BlocsPiecesNoms.SiphonPrefixeRepere, "SPH");
        }

        private static void Raccordements()
        {
            Banc.Groupe("Siphon de sol : la nature du raccordement (CPS 55, VGP 40)");

            Banc.Verifie("une EU seule -> EU",
                         SiphonSolRules.Raccordement(
                             new List<PipeType> { PipeType.EauxUsees }),
                         VerdictRaccordement.EauxUsees);
            Banc.Verifie("deux EU -> EU aussi",
                         SiphonSolRules.Raccordement(
                             new List<PipeType> { PipeType.EauxUsees,
                                                  PipeType.EauxUsees }),
                         VerdictRaccordement.EauxUsees);
            Banc.Verifie("une EP seule -> EP",
                         SiphonSolRules.Raccordement(
                             new List<PipeType> { PipeType.EauxPluviales }),
                         VerdictRaccordement.EauxPluviales);
            // Un melange n'est PAS lu comme l'une des deux natures.
            Banc.Verifie("EU et EP -> Autre, et non « EU »",
                         SiphonSolRules.Raccordement(
                             new List<PipeType> { PipeType.EauxUsees,
                                                  PipeType.EauxPluviales }),
                         VerdictRaccordement.Autre);
            Banc.Verifie("un reseau unitaire -> Autre",
                         SiphonSolRules.Raccordement(
                             new List<PipeType> { PipeType.Reseau }),
                         VerdictRaccordement.Autre);
            Banc.Verifie("de l'EU plus un unitaire -> Autre",
                         SiphonSolRules.Raccordement(
                             new List<PipeType> { PipeType.EauxUsees,
                                                  PipeType.Reseau }),
                         VerdictRaccordement.Autre);
            Banc.Verifie("l'eau potable -> Autre",
                         SiphonSolRules.Raccordement(
                             new List<PipeType> { PipeType.EauPotable }),
                         VerdictRaccordement.Autre);
            Banc.Verifie("aucune nature -> non controlable",
                         SiphonSolRules.Raccordement(new List<PipeType>()),
                         VerdictRaccordement.NonControlable);
            Banc.Verifie("une liste nulle ne plante pas",
                         SiphonSolRules.Raccordement(null),
                         VerdictRaccordement.NonControlable);

            foreach (VerdictRaccordement v in
                     Enum.GetValues(typeof(VerdictRaccordement)))
            {
                Banc.Verifie("le verdict " + v + " a un nom",
                             SiphonSolRules.NomRaccordement(v) != null, true);
            }

            // La lecture reglementaire : l'EP n'est PAS declaree non conforme.
            string ep = SiphonSolRules.LectureRaccordement(
                VerdictRaccordement.EauxPluviales);
            Banc.Verifie("l'EP est dite sous condition",
                         ep.Contains("SI cet ouvrage est INTERIEUR"), true);
            Banc.Verifie("les deux articles sont cites",
                         ep.Contains("CPS art. 55") && ep.Contains("VGP art. 40"), true);
            Banc.Verifie("le siphon de cour est rappele",
                         ep.Contains("siphon de COUR"), true);
            Banc.Verifie("et rien n'est declare non conforme",
                         ep.Contains("rien n'est declare non conforme"), true);

            string eu = SiphonSolRules.LectureRaccordement(VerdictRaccordement.EauxUsees);
            Banc.Verifie("l'EU est dite conforme a la regle",
                         eu.Contains("Rien a signaler"), true);
            Banc.Verifie("le melange renvoie au type de reseau du territoire",
                         SiphonSolRules.LectureRaccordement(VerdictRaccordement.Autre)
                             .Contains("territoire"), true);
            Banc.Verifie("l'absence de canalisation n'a rien a lire",
                         SiphonSolRules.LectureRaccordement(
                             VerdictRaccordement.NonControlable), null);
        }

        private static void Multiples()
        {
            Banc.Groupe("Siphon de sol : le raccordement multiple (T2, T4, VGP)");

            Banc.Verifie("une seule canalisation -> unique",
                         SiphonSolRules.JugerMultiple(1), VerdictMultiple.Unique);
            Banc.Verifie("deux -> multiple",
                         SiphonSolRules.JugerMultiple(2), VerdictMultiple.Multiple);
            Banc.Verifie("cinq -> multiple",
                         SiphonSolRules.JugerMultiple(5), VerdictMultiple.Multiple);
            Banc.Verifie("zero -> non controlable",
                         SiphonSolRules.JugerMultiple(0), VerdictMultiple.NonControlable);
            Banc.Verifie("un compte negatif ne plante pas",
                         SiphonSolRules.JugerMultiple(-2),
                         VerdictMultiple.NonControlable);

            foreach (VerdictMultiple v in Enum.GetValues(typeof(VerdictMultiple)))
            {
                Banc.Verifie("le verdict " + v + " a un nom",
                             SiphonSolRules.NomMultiple(v) != null, true);
            }

            Banc.Verifie("l'unique n'a rien a lire",
                         SiphonSolRules.LectureMultiple(VerdictMultiple.Unique, 1), null);
            string m = SiphonSolRules.LectureMultiple(VerdictMultiple.Multiple, 3);
            Banc.Verifie("le multiple compte", m.Contains("3 canalisations"), true);
            Banc.Verifie("cite les trois reglements", m.Contains("TROIS"), true);
            Banc.Verifie("avec leurs articles", m.Contains("T4 art. 46"), true);
            Banc.Verifie("et ne tranche pas",
                         m.Contains("il ne tranche pas"), true);
        }

        private static void Territoires()
        {
            Banc.Groupe("Siphon de sol : les territoires, comptes");

            // Les comptes sont le coeur du depouillement : ils sont tenus au banc.
            Banc.Verifie("DEUX territoires demandent le raccordement EU",
                         SiphonSolRules.TerritoiresRaccordementEu.Count, 2);
            Banc.Verifie("DOUZE interrogent le sous-sol",
                         SiphonSolRules.TerritoiresSousSol.Count, 12);
            Banc.Verifie("TROIS interrogent le raccordement multiple",
                         SiphonSolRules.TerritoiresRaccordementMultiple.Count, 3);
            Banc.Verifie("DEUX interrogent le dispositif de retenue",
                         SiphonSolRules.TerritoiresDispositifDeRetenue.Count, 2);

            // Chaque entree porte son article : une liste de territoires sans article ne
            // servirait a rien au redacteur.
            foreach (List<string> liste in new List<List<string>>
            {
                new List<string>(SiphonSolRules.TerritoiresRaccordementEu),
                new List<string>(SiphonSolRules.TerritoiresSousSol),
                new List<string>(SiphonSolRules.TerritoiresRaccordementMultiple),
                new List<string>(SiphonSolRules.TerritoiresDispositifDeRetenue),
            })
            {
                foreach (string e in liste)
                {
                    Banc.Verifie("« " + e + " » porte un separateur et un article",
                                 e.Contains(" : ")
                                 && (e.Contains("ARTICLE") || e.Contains("ART ")), true);
                }
            }

            // VGP est le seul territoire present dans les QUATRE listes : c'est lui qui
            // porte le plus de questions sur cet ouvrage.
            int listesAvecVgp = 0;
            foreach (List<string> liste in new List<List<string>>
            {
                new List<string>(SiphonSolRules.TerritoiresRaccordementEu),
                new List<string>(SiphonSolRules.TerritoiresSousSol),
                new List<string>(SiphonSolRules.TerritoiresRaccordementMultiple),
                new List<string>(SiphonSolRules.TerritoiresDispositifDeRetenue),
            })
            {
                foreach (string e in liste)
                {
                    if (e.StartsWith("VGP", StringComparison.Ordinal))
                    {
                        listesAvecVgp++;
                        break;
                    }
                }
            }
            Banc.Verifie("VGP est dans les QUATRE listes", listesAvecVgp, 4);
            // CPS est dans deux : le raccordement EU et le dispositif de retenue.
            Banc.Verifie("l'article VGP du raccordement nomme les grilles",
                         SiphonSolRules.TerritoiresRaccordementEu[1]
                             .Contains("GRILLES"), true);
        }

        private static void Prix()
        {
            Banc.Groupe("Siphon de sol : les trois siphons tarifes, et le clapet");

            Banc.Verifie("le siphon junior « cave » vaut 245,45 EUR",
                         SiphonSolRules.SiphonJuniorCaveEuro, 245.45);
            Banc.Verifie("le panier haut vaut 289 EUR",
                         SiphonSolRules.PanierHautEuro, 289.0);
            Banc.Verifie("le panier bas vaut 188 EUR",
                         SiphonSolRules.PanierBasEuro, 188.0);
            Banc.Verifie("le clapet anti retour PVC vaut 220 EUR",
                         SiphonSolRules.ClapetAntiRetourEuro, 220.0);
            // Le panier HAUT est plus cher que le BAS : un fait, pas une regle.
            Banc.Verifie("le panier haut coute plus que le bas",
                         SiphonSolRules.PanierHautEuro > SiphonSolRules.PanierBasEuro,
                         true);

            Banc.Verifie("le panier bas avec son clapet fait 408 EUR de revient",
                         SiphonSolRules.AvecClapetEuro(SiphonSolRules.PanierBasEuro),
                         408.0);
            Banc.Verifie("le panier haut avec clapet fait 509 EUR",
                         SiphonSolRules.AvecClapetEuro(SiphonSolRules.PanierHautEuro),
                         509.0);
            Banc.Verifie("un siphon inconnu reste inconnu avec clapet",
                         double.IsNaN(SiphonSolRules.AvecClapetEuro(double.NaN)), true);
            Banc.Verifie("un prix negatif rend NaN",
                         double.IsNaN(SiphonSolRules.AvecClapetEuro(-1.0)), true);
            Banc.Verifie("un prix nul donne le clapet seul",
                         SiphonSolRules.AvecClapetEuro(0.0), 220.0);

            // Le devis est DELEGUE, et le banc le prouve identique a celui du te.
            Banc.Verifie("le devis delegue a la chaine de fourniture",
                         SiphonSolRules.PrixDevisEuro(408.0),
                         TeVisiteRules.PrixDevisEuro(408.0));
            Banc.Verifie("qui est celle du regard",
                         SiphonSolRules.PrixDevisEuro(408.0),
                         RegardBranchementRules.PrixDevisEuro(408.0));
            // 408 x 1,53125 = 624,75 -> ROUNDUP a la dizaine = 630.
            Banc.Verifie("un panier bas avec clapet fait 630 EUR au devis",
                         SiphonSolRules.PrixDevisEuro(
                             SiphonSolRules.AvecClapetEuro(
                                 SiphonSolRules.PanierBasEuro)), 630.0);
            Banc.Verifie("un revient NaN reste NaN au devis",
                         double.IsNaN(SiphonSolRules.PrixDevisEuro(double.NaN)), true);
        }

        private static void Libelles()
        {
            Banc.Groupe("Siphon de sol : les libelles");

            OuvrageDeSol o = new OuvrageDeSol
            {
                NomBloc = BlocsPiecesNoms.SiphonSol, Repere = "SPH2",
                EstSiphonDeSol = true
            };
            o.Natures.Add(PipeType.EauxPluviales);
            string l = SiphonSolRules.Libelle(o);
            Banc.Verifie("le libelle porte le repere", l.Contains("SPH2"), true);
            Banc.Verifie("le nom de bloc", l.Contains(BlocsPiecesNoms.SiphonSol), true);
            Banc.Verifie("la nature du raccordement", l.Contains("EP"), true);
            Banc.Verifie("et la multiplicite", l.Contains("une seule"), true);

            OuvrageDeSol sansRepere = new OuvrageDeSol
            {
                NomBloc = "Grille 40x40", EstGrille = true
            };
            sansRepere.Natures.Add(PipeType.EauxUsees);
            sansRepere.Natures.Add(PipeType.EauxUsees);
            string l2 = SiphonSolRules.Libelle(sansRepere);
            Banc.Verifie("sans repere, le nom de bloc suffit",
                         l2.Contains("Grille 40x40"), true);
            Banc.Verifie("et le multiple est dit",
                         l2.Contains("PLUSIEURS"), true);

            OuvrageDeSol muet = new OuvrageDeSol
            {
                NomBloc = BlocsPiecesNoms.SiphonSol, EstSiphonDeSol = true
            };
            Banc.Verifie("sans canalisation, le libelle le dit",
                         SiphonSolRules.Libelle(muet).Contains("aucune canalisation"),
                         true);
            Banc.Verifie("un ouvrage nul ne plante pas",
                         SiphonSolRules.Libelle(null), null);
        }

        private static void Bilans()
        {
            Banc.Groupe("Siphon de sol : le bilan");

            BilanSiphonSol b = new BilanSiphonSol();
            OuvrageDeSol s1 = new OuvrageDeSol
            {
                NomBloc = BlocsPiecesNoms.SiphonSol, Repere = "SPH1",
                EstSiphonDeSol = true
            };
            s1.Natures.Add(PipeType.EauxPluviales);
            OuvrageDeSol s2 = new OuvrageDeSol
            {
                NomBloc = BlocsPiecesNoms.SiphonSol, Repere = "SPH2",
                EstSiphonDeSol = true
            };
            s2.Natures.Add(PipeType.EauxUsees);
            s2.Natures.Add(PipeType.EauxUsees);
            OuvrageDeSol g = new OuvrageDeSol
            {
                NomBloc = "Grille 30x30", Repere = "G1", EstGrille = true
            };
            b.Ouvrages.Add(s1); b.Ouvrages.Add(s2); b.Ouvrages.Add(g);

            string s = SiphonSolRules.Bilan(b);
            Banc.Verifie("les siphons sont comptes",
                         s.Contains("2 siphon(s) de sol"), true);
            Banc.Verifie("les grilles a part", s.Contains("1 grille(s)"), true);
            Banc.Verifie("ceux sur de l'EP sont comptes", s.Contains("1 sur de l'EP"),
                         true);
            Banc.Verifie("les raccordements multiples aussi",
                         s.Contains("1 a raccordement multiple"), true);
            Banc.Verifie("et ceux sans canalisation",
                         s.Contains("1 sans canalisation lue"), true);

            BilanSiphonSol vide = new BilanSiphonSol();
            string sv = SiphonSolRules.Bilan(vide);
            Banc.Verifie("un bilan vide se dit quand meme",
                         sv.Contains("0 siphon(s) de sol"), true);
            Banc.Verifie("sans parler de multiple",
                         sv.Contains("multiple"), false);
            Banc.Verifie("ni de canalisation manquante",
                         sv.Contains("sans canalisation"), false);
            Banc.Verifie("le rayon est NaN par defaut",
                         double.IsNaN(vide.RayonM), true);
            Banc.Verifie("un bilan nul ne plante pas",
                         SiphonSolRules.Bilan(null), null);
        }

        private static void Textes()
        {
            Banc.Groupe("Siphon de sol : ce qui est dit, et ses sources");

            string a = SiphonSolRules.AucunePrescriptionDeLaMaison;
            Banc.Verifie("le silence de la maison est annonce",
                         a.Contains("AUCUNE PRESCRIPTION DE LA MAISON"), true);
            Banc.Verifie("les trois ouvrages prescrits sont nommes",
                         a.Contains("siphon de parcours"), true);
            Banc.Verifie("et le siphon de sol dit absent",
                         a.Contains("N'Y EST PAS"), true);
            Banc.Verifie("il n'est pas non plus « a confirmer »",
                         a.Contains("points a completer"), true);
            Banc.Verifie("les deux silences precedents sont distingues",
                         a.Contains("circulaires"), true);
            Banc.Verifie("et la source de ce qui s'applique est nommee",
                         a.Contains("constat_article_index"), true);

            string c = SiphonSolRules.CinqQuestionsTroisConstats;
            Banc.Verifie("les trois constats sont nommes",
                         c.Contains("anti_refoulement_contrebas"), true);
            Banc.Verifie("les cinq questions annoncees",
                         c.Contains("CINQ QUESTIONS"), true);
            Banc.Verifie("le compte des douze est dit",
                         c.Contains("DOUZE"), true);
            Banc.Verifie("la plus repandue est signalee",
                         c.Contains("la plus repandue"), true);
            Banc.Verifie("et deux sont dites calculables",
                         c.Contains("se calculent depuis le plan"), true);

            string i = SiphonSolRules.InterieurNonDistingue;
            Banc.Verifie("l'interieur non distingue est dit",
                         i.Contains("NE DISTINGUE PAS"), true);
            Banc.Verifie("le calque unique est la raison",
                         i.Contains("A600-ELEMENT ASSAINISSEMENT"), true);
            Banc.Verifie("les calques de murs sont nommes",
                         i.Contains("A210"), true);
            Banc.Verifie("et le faux-verdict evite est chiffre",
                         i.Contains("une fois sur deux"), true);

            string u = SiphonSolRules.UnArticleDeuxBlocs;
            Banc.Verifie("l'article VGP est cite dans son titre",
                         u.Contains("SIPHONS DE SOL OU GRILLES"), true);
            Banc.Verifie("la taille du bloc est donnee",
                         u.Contains("0,3 x 0,3"), true);
            Banc.Verifie("les deux reperes sont dits",
                         u.Contains("repere SPH") && u.Contains("repere G"), true);
            Banc.Verifie("et la raison d'inclure la grille est posee",
                         u.Contains("un reglement les juge ensemble"), true);

            string p = SiphonSolRules.ProfondeurNestPasAltitude;
            Banc.Verifie("le critere de T2 est cite mot pour mot",
                         p.Contains("INFERIEUR AU NIVEAU DE LA CHAUSSEE"), true);
            Banc.Verifie("la limite de l'extension est dite",
                         p.Contains("travaille en PROFONDEUR"), true);
            Banc.Verifie("la classe qui la porte est nommee",
                         p.Contains("OuvrageFilEau"), true);
            Banc.Verifie("le « sol (+0.00 m) » de la coupe est cite",
                         p.Contains("sol (+0.00 m)"), true);
            Banc.Verifie("et ce qui rendrait la mesure possible est dit",
                         p.Contains("cote de terrain absolue"), true);

            string r = SiphonSolRules.LeRemedeEstChiffre;
            Banc.Verifie("le poste du bordereau est cite",
                         r.Contains("EQUIPE DE CLAPET ANTI-REFOULEMENT"), true);
            Banc.Verifie("le prix du clapet aussi", r.Contains("220 EUR"), true);
            Banc.Verifie("la ligne de metre est citee",
                         r.Contains("nb de siphons (en dur)"), true);
            Banc.Verifie("et le passage dit faire ce comptage",
                         r.Contains("ce que ce"), true);

            string t = SiphonSolRules.TroisSiphonsEtLePanier;
            Banc.Verifie("les trois siphons sont dits",
                         t.Contains("TROIS SIPHONS DE SOL SONT TARIFES"), true);
            Banc.Verifie("avec leurs prix", t.Contains("245,45"), true);
            Banc.Verifie("le panier est relie au dispositif de retenue",
                         t.Contains("SANS DISPOSITIF DE RETENUE"), true);
            Banc.Verifie("les deux articles sont cites",
                         t.Contains("CPS art. 63"), true);
            Banc.Verifie("et le panier dit non dessine",
                         t.Contains("ne se DESSINE pas"), true);

            string h = SiphonSolRules.HorsControle;
            Banc.Verifie("le hors controle va jusqu'a six",
                         h.Contains("(6)"), true);
            Banc.Verifie("la garde d'eau introuvable est rappelee",
                         h.Contains("COTATION SIPhon"), true);
            Banc.Verifie("les appareils sanitaires y sont",
                         h.Contains("APPAREILS SANITAIRES"), true);

            string n = SiphonSolRules.PourquoiAucunDessin;
            Banc.Verifie("dix-septieme passage sans dessin",
                         n.Contains("dix-septieme"), true);
            Banc.Verifie("la divergence de repere est rappelee",
                         n.Contains("le seul des deux variantes"), true);
            Banc.Verifie("et ce qui manquait est dit",
                         n.Contains("cinq questions de reglement"), true);
        }

        private static void Plafond()
        {
            Banc.Groupe("Siphon de sol : le plafond U+00FF");

            List<string> textes = new List<string>
            {
                SiphonSolRules.AucunePrescriptionDeLaMaison,
                SiphonSolRules.CinqQuestionsTroisConstats,
                SiphonSolRules.InterieurNonDistingue,
                SiphonSolRules.UnArticleDeuxBlocs,
                SiphonSolRules.ProfondeurNestPasAltitude,
                SiphonSolRules.LeRemedeEstChiffre,
                SiphonSolRules.TroisSiphonsEtLePanier,
                SiphonSolRules.HorsControle,
                SiphonSolRules.PourquoiAucunDessin,
                SiphonSolRules.Bilan(new BilanSiphonSol()),
                SiphonSolRules.LectureMultiple(VerdictMultiple.Multiple, 3),
            };
            foreach (VerdictRaccordement v in
                     Enum.GetValues(typeof(VerdictRaccordement)))
            {
                textes.Add(SiphonSolRules.NomRaccordement(v));
                textes.Add(SiphonSolRules.LectureRaccordement(v));
            }
            foreach (VerdictMultiple v in Enum.GetValues(typeof(VerdictMultiple)))
                textes.Add(SiphonSolRules.NomMultiple(v));
            foreach (string e in SiphonSolRules.TerritoiresRaccordementEu) textes.Add(e);
            foreach (string e in SiphonSolRules.TerritoiresSousSol) textes.Add(e);
            foreach (string e in SiphonSolRules.TerritoiresRaccordementMultiple)
                textes.Add(e);
            foreach (string e in SiphonSolRules.TerritoiresDispositifDeRetenue)
                textes.Add(e);
            OuvrageDeSol o = new OuvrageDeSol
            {
                NomBloc = BlocsPiecesNoms.SiphonSol, Repere = "SPH1",
                EstSiphonDeSol = true
            };
            o.Natures.Add(PipeType.EauxUsees);
            textes.Add(SiphonSolRules.Libelle(o));

            int maxi = 0;
            foreach (string s in textes)
            {
                if (s == null) continue;
                foreach (char ch in s) { if (ch > maxi) maxi = ch; }
            }
            Banc.Verifie("aucun caractere au-dessus de U+00FF", maxi <= 0xFF, true);
        }
    }
}
