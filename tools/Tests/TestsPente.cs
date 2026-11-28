using System;
using AutoCADExtensions.Modules.Assainissement;
using AutoCADExtensions.Modules.Canalisations;

namespace ArodTests
{
    /// <summary>
    /// La cotation automatique des pentes (`COTATION Pentes`).
    ///
    /// La pente est dans les XData depuis CANALISATION et CANALMODIF, et
    /// CanalisationRules l'ecrit noir sur blanc : « deux portions qui ne different que par
    /// leur pente portent la MEME etiquette, puisque le plan n'affiche pas la pente ». La
    /// donnee est donc dans le dessin et invisible.
    ///
    /// Les seuils viennent tous de arod-ecosystem/skills/arod-prescriptions/references/ :
    /// cible AROD 2-3 % (regles_conception.md §1), mini 1 % en elevation (DTU 60.11 P2
    /// §6.1 et §6.3 p.16), mini 0,2 % EU et 0,3 % EP enterres (CEREMA 2014, INT 77-284).
    /// </summary>
    internal static class TestsPente
    {
        internal static void Tout()
        {
            Minima();
            Verdicts();
            Libelles();
            Ecarts();
            Explications();
            Bilans();
        }

        private static void Minima()
        {
            Banc.Groupe("PenteRules.Minimum");

            string source;

            // En elevation, le DTU 60.11 P2 donne 1 % aux raccordements (§6.1) comme aux
            // collecteurs (§6.3) : une seule valeur, quel que soit l'effluent.
            Banc.Verifie("elevation, EU",
                         PenteRules.Minimum(PipeType.EauxUsees, Situation.Elevation, out source),
                         1.0);
            Banc.Verifie("et la source est le DTU", source, "DTU 60.11 P2 §6.1 et §6.3");
            Banc.Verifie("elevation, EP",
                         PenteRules.Minimum(PipeType.EauxPluviales, Situation.Elevation, out source),
                         1.0);
            Banc.Verifie("elevation supposee : meme regime",
                         PenteRules.Minimum(PipeType.EauxUsees, Situation.SupposeeElevation,
                                            out source),
                         1.0);

            // Enterre, les minima du reseau public, qui sont BIEN PLUS BAS que la cible
            // metier : 2 pour mille en EU, 3 pour mille en EP.
            Banc.Verifie("enterre, EU",
                         PenteRules.Minimum(PipeType.EauxUsees, Situation.Enterree, out source),
                         0.2);
            Banc.Verifie("et la source est le CEREMA", source, "CEREMA 2014 (INT 77-284)");
            Banc.Verifie("enterre, EP",
                         PenteRules.Minimum(PipeType.EauxPluviales, Situation.Enterree, out source),
                         0.3);
            Banc.Verifie("enterre, unitaire : comme l'EP",
                         PenteRules.Minimum(PipeType.Reseau, Situation.Enterree, out source),
                         0.3);
            Banc.Verifie("enterre suppose : meme regime",
                         PenteRules.Minimum(PipeType.EauxUsees, Situation.SupposeeEnterree,
                                            out source),
                         0.2);

            // L'eau potable est sous pression : la pente n'a pas d'objet, et NaN est la
            // bonne reponse, pas zero.
            Banc.Verifie("eau potable -> pas de minimum",
                         double.IsNaN(PenteRules.Minimum(PipeType.EauPotable,
                                                         Situation.Enterree, out source)),
                         true);
            Banc.Verifie("et aucune source a citer", source, null);

            // Le minimum ne depend PAS du diametre : le bareme fin est marque
            // « non trouve » dans les sources (coefficients_rugosite_auto-curage.md), et
            // en inventer un serait sans autorite. La signature le garantit : elle ne
            // prend pas de diametre.
            Banc.Verifie("la cible AROD est plus exigeante que le plancher du batiment",
                         PenteRules.CibleMin > PenteRules.MiniElevation, true);
            Banc.Verifie("et bien plus que celui du reseau enterre",
                         PenteRules.CibleMin > PenteRules.MiniEnterreEauxPluviales, true);
            Banc.Verifie("EP enterre est plus exigeant que EU enterre",
                         PenteRules.MiniEnterreEauxPluviales > PenteRules.MiniEnterreEauxUsees,
                         true);
        }

        private static void Verdicts()
        {
            Banc.Groupe("PenteRules.Juger");

            // Rien d'enregistre : rien a juger. FILEAU applique son repli.
            Banc.Verifie("NaN", PenteRules.Juger(double.NaN, PipeType.EauxUsees,
                                                  Situation.Enterree),
                         VerdictPente.NonDeclaree);
            Banc.Verifie("infini", PenteRules.Juger(double.PositiveInfinity, PipeType.EauxUsees,
                                                     Situation.Enterree),
                         VerdictPente.NonDeclaree);

            // L'ordre des cas : une contre-pente est une contre-pente AVANT d'etre « sous
            // le minimum », et une pente nulle n'est pas une pente faible.
            Banc.Verifie("contre-pente", PenteRules.Juger(-0.8, PipeType.EauxUsees,
                                                           Situation.Enterree),
                         VerdictPente.ContrePente);
            Banc.Verifie("nulle", PenteRules.Juger(0.0, PipeType.EauxUsees, Situation.Enterree),
                         VerdictPente.Nulle);
            Banc.Verifie("un zero flottant reste nul",
                         PenteRules.Juger(-1e-12, PipeType.EauxUsees, Situation.Enterree),
                         VerdictPente.Nulle);

            // En elevation : le plancher est a 1 %.
            Banc.Verifie("0,5 % en elevation -> sous le minimum",
                         PenteRules.Juger(0.5, PipeType.EauxUsees, Situation.Elevation),
                         VerdictPente.SousLeMinimum);
            Banc.Verifie("1 % pile -> conforme, mais sous la cible",
                         PenteRules.Juger(1.0, PipeType.EauxUsees, Situation.Elevation),
                         VerdictPente.SousLaCible);
            Banc.Verifie("1,5 % -> sous la cible",
                         PenteRules.Juger(1.5, PipeType.EauxUsees, Situation.Elevation),
                         VerdictPente.SousLaCible);

            // LA MEME PENTE, enterree, ne dit pas la meme chose : le plancher public est
            // a 0,2 %. C'est tout l'interet de juger sur la situation.
            Banc.Verifie("0,5 % enterre -> au-dessus du plancher public",
                         PenteRules.Juger(0.5, PipeType.EauxUsees, Situation.Enterree),
                         VerdictPente.SousLaCible);
            Banc.Verifie("0,1 % enterre -> sous le plancher, meme public",
                         PenteRules.Juger(0.1, PipeType.EauxUsees, Situation.Enterree),
                         VerdictPente.SousLeMinimum);
            Banc.Verifie("0,25 % enterre en EU -> conforme",
                         PenteRules.Juger(0.25, PipeType.EauxUsees, Situation.Enterree),
                         VerdictPente.SousLaCible);
            Banc.Verifie("0,25 % enterre en EP -> sous le plancher",
                         PenteRules.Juger(0.25, PipeType.EauxPluviales, Situation.Enterree),
                         VerdictPente.SousLeMinimum);

            // La cible AROD, bornes comprises.
            Banc.Verifie("2 % pile", PenteRules.Juger(2.0, PipeType.EauxUsees, Situation.Enterree),
                         VerdictPente.DansLaCible);
            Banc.Verifie("2,5 %", PenteRules.Juger(2.5, PipeType.EauxUsees, Situation.Enterree),
                         VerdictPente.DansLaCible);
            Banc.Verifie("3 % pile", PenteRules.Juger(3.0, PipeType.EauxUsees, Situation.Enterree),
                         VerdictPente.DansLaCible);
            Banc.Verifie("3,1 % -> au-dela",
                         PenteRules.Juger(3.1, PipeType.EauxUsees, Situation.Enterree),
                         VerdictPente.AuDelaDeLaCible);
            Banc.Verifie("20 % reste au-dela, et non un defaut",
                         PenteRules.Juger(20.0, PipeType.EauxUsees, Situation.Enterree),
                         VerdictPente.AuDelaDeLaCible);

            // L'eau potable : aucun verdict, quelle que soit la valeur.
            Banc.Verifie("eau potable, pente positive",
                         PenteRules.Juger(2.0, PipeType.EauPotable, Situation.Enterree),
                         VerdictPente.SansObjet);
            Banc.Verifie("eau potable, contre-pente : toujours sans objet",
                         PenteRules.Juger(-2.0, PipeType.EauPotable, Situation.Enterree),
                         VerdictPente.SansObjet);
            Banc.Verifie("eau potable sans pente reste non declaree",
                         PenteRules.Juger(double.NaN, PipeType.EauPotable, Situation.Enterree),
                         VerdictPente.NonDeclaree);

            // Chaque verdict a un nom, sans quoi le releve en console serait muet.
            foreach (VerdictPente v in (VerdictPente[])Enum.GetValues(typeof(VerdictPente)))
            {
                Banc.Verifie("le verdict " + v + " a un nom",
                             !string.IsNullOrEmpty(PenteRules.NomVerdict(v)), true);
            }
        }

        private static void Libelles()
        {
            Banc.Groupe("PenteRules.Libelle");

            // Dans la cible : la valeur seule, rien a ajouter.
            Banc.Verifie("dans la cible",
                         PenteRules.Libelle(2.0, PipeType.EauxUsees, Situation.Enterree),
                         "p = 2.0 %");

            // Hors cible : la cible rappelee, parce qu'un nombre seul ne dit pas s'il est bon.
            Banc.Verifie("sous la cible",
                         PenteRules.Libelle(1.5, PipeType.EauxUsees, Situation.Elevation),
                         "p = 1.5 % (cible AROD 2.0-3.0 %)");
            Banc.Verifie("au-dela de la cible",
                         PenteRules.Libelle(4.5, PipeType.EauxUsees, Situation.Enterree),
                         "p = 4.5 % (cible AROD 2.0-3.0 %)");

            // Sous le minimum : la seule non-conformite NORMATIVE des sept cas, donc la
            // seule qui porte sa source sur le plan.
            Banc.Verifie("sous le minimum, en elevation",
                         PenteRules.Libelle(0.5, PipeType.EauxUsees, Situation.Elevation),
                         "p = 0.5 % (mini 1.0 % DTU 60.11 P2 §6.1 et §6.3)");
            Banc.Verifie("sous le minimum, enterre",
                         PenteRules.Libelle(0.1, PipeType.EauxPluviales, Situation.Enterree),
                         "p = 0.1 % (mini 0.3 % CEREMA 2014 (INT 77-284))");

            // Dits en mots : un « -0.8 % » passe inapercu, un « CONTRE-PENTE » non.
            Banc.Verifie("contre-pente",
                         PenteRules.Libelle(-0.8, PipeType.EauxUsees, Situation.Enterree),
                         "p = -0.8 % CONTRE-PENTE");
            Banc.Verifie("pente nulle",
                         PenteRules.Libelle(0.0, PipeType.EauxUsees, Situation.Enterree),
                         "p = 0.0 % PENTE NULLE");

            // Rien a coter : null, pas une chaine vide.
            Banc.Verifie("non declaree -> null",
                         PenteRules.Libelle(double.NaN, PipeType.EauxUsees, Situation.Enterree),
                         null);
            Banc.Verifie("eau potable -> null",
                         PenteRules.Libelle(2.0, PipeType.EauPotable, Situation.Enterree), null);

            // Le plafond U+00FF du gabarit : rien au-dela, sur AUCUN libelle.
            foreach (double p in new double[] { -0.8, 0.0, 0.1, 0.5, 1.5, 2.0, 4.5 })
            {
                foreach (Situation sit in new Situation[] { Situation.Enterree, Situation.Elevation })
                {
                    string t = PenteRules.Libelle(p, PipeType.EauxUsees, sit);
                    if (t == null) continue;
                    int maxi = 0;
                    foreach (char c in t) if (c > maxi) maxi = c;
                    Banc.Verifie("aucun caractere au-dela de U+00FF (" + p + ", " + sit + ")",
                                 maxi <= 0xFF, true);
                }
            }

            // Le format du nombre est celui de CotationRules.Format : une decimale, point
            // decimal. Deux facons d'ecrire une pente finiraient par differer, donc le
            // TEMOIN : la cote du triplet et celle du passage automatique s'accordent.
            MetriquesCotation m = new MetriquesCotation
            {
                Portee = 50.0, DProf = 1.0, Dist = 50.0, PentePct = 2.0
            };
            string triplet = CotationRules.Format(m, true);
            Banc.Verifie("le triplet finit par la meme pente",
                         triplet.EndsWith("p = 2.0 %", StringComparison.Ordinal), true);
            Banc.Verifie("et c'est exactement ce que le passage automatique ecrit",
                         PenteRules.Libelle(2.0, PipeType.EauxUsees, Situation.Enterree),
                         "p = 2.0 %");

            Banc.Groupe("PenteRules.Libelle avec la pente reelle");

            // La pente reelle se decrit elle-meme comme un CONTROLE : quand elle retombe
            // sur la declaree, rien a dire.
            Banc.Verifie("les deux s'accordent -> rien de plus",
                         PenteRules.Libelle(2.0, 2.0, PipeType.EauxUsees, Situation.Enterree),
                         "p = 2.0 %");
            Banc.Verifie("pas de pente reelle connue",
                         PenteRules.Libelle(2.0, double.NaN, PipeType.EauxUsees,
                                            Situation.Enterree),
                         "p = 2.0 %");

            // Elles divergent : le plan doit montrer les DEUX. N'en afficher qu'une
            // serait choisir laquelle mentir.
            Banc.Verifie("ecart visible",
                         PenteRules.Libelle(2.0, 1.2, PipeType.EauxUsees, Situation.Enterree),
                         "p = 2.0 % · reel 1.2 %");
            Banc.Verifie("le verdict reste celui de la DECLAREE",
                         PenteRules.Libelle(0.5, 2.0, PipeType.EauxUsees, Situation.Elevation),
                         "p = 0.5 % (mini 1.0 % DTU 60.11 P2 §6.1 et §6.3) · reel 2.0 %");
            Banc.Verifie("rien a coter reste rien a coter",
                         PenteRules.Libelle(double.NaN, 2.0, PipeType.EauxUsees,
                                            Situation.Enterree),
                         null);
        }

        private static void Ecarts()
        {
            Banc.Groupe("PenteRules.EcartVisible");

            // Le seuil est celui de l'AFFICHAGE : pas de tolerance inventee. Deux pentes
            // qui s'ecrivent pareil ne different pas.
            Banc.Verifie("identiques", PenteRules.EcartVisible(2.0, 2.0), false);
            Banc.Verifie("sous la decimale affichee", PenteRules.EcartVisible(2.0, 2.04), false);
            Banc.Verifie("juste au-dessus", PenteRules.EcartVisible(2.0, 2.06), true);
            Banc.Verifie("franchement different", PenteRules.EcartVisible(2.0, 1.2), true);
            Banc.Verifie("de signe oppose", PenteRules.EcartVisible(2.0, -2.0), true);

            // Meme raisonnement que CanalisationRules.MemePente : toute comparaison avec
            // NaN est fausse, donc les absences se traitent a part.
            Banc.Verifie("les deux absentes",
                         PenteRules.EcartVisible(double.NaN, double.NaN), false);
            Banc.Verifie("une seule absente", PenteRules.EcartVisible(2.0, double.NaN), true);
            Banc.Verifie("l'autre seule absente", PenteRules.EcartVisible(double.NaN, 2.0), true);
            Banc.Verifie("l'infini compte comme absent",
                         PenteRules.EcartVisible(double.PositiveInfinity, double.NaN), false);
            Banc.Verifie("temoin : MemePente dit la meme chose des absences",
                         CanalisationRules.MemePente(double.NaN, double.NaN), true);

            // Et le piege du zero signe, attrape par le banc : (-1e-12).ToString("0.0")
            // ecrit « -0.0 », un moins devant un zero, qui se lit comme une contre-pente
            // alors que c'est une pente nulle. Le signe se lit sur la valeur ARRONDIE.
            Banc.Verifie("le zero n'a pas de signe",
                         PenteRules.Libelle(-1e-12, PipeType.EauxUsees, Situation.Enterree),
                         "p = 0.0 % PENTE NULLE");
            Banc.Verifie("et une pente nulle exacte s'ecrit pareil",
                         PenteRules.Libelle(0.0, PipeType.EauxUsees, Situation.Enterree),
                         "p = 0.0 % PENTE NULLE");
            Banc.Verifie("deux ecritures identiques ne different donc pas",
                         PenteRules.EcartVisible(0.0, -1e-12), false);
            Banc.Verifie("temoin : le denivele de CotationRules a le meme garde-fou",
                         CotationRules.Format(new MetriquesCotation
                         {
                             Portee = 50.0, DProf = 0.001, Dist = 50.0, PentePct = double.NaN
                         }, false).Contains("-0.00"), false);
        }

        private static void Explications()
        {
            Banc.Groupe("PenteRules.Explication");

            // La reserve de l'enterre : le referentiel ne donne pas les memes planchers au
            // public et au privatif, et le dessin ne dit pas lequel c'est.
            string sous = PenteRules.Explication(VerdictPente.SousLeMinimum,
                                                  PipeType.EauxUsees, Situation.Enterree);
            Banc.Verifie("enterre : la reserve est dite",
                         sous.Contains("PUBLIC"), true);
            Banc.Verifie("et le DTU est cite comme alternative",
                         sous.Contains("DTU 60.11"), true);

            string sousElev = PenteRules.Explication(VerdictPente.SousLeMinimum,
                                                      PipeType.EauxUsees, Situation.Elevation);
            Banc.Verifie("en elevation : pas de reserve, le regime est certain",
                         sousElev.Contains("PUBLIC"), false);
            Banc.Verifie("et les deux explications different", sous == sousElev, false);

            // Sous la cible : la distinction que le referentiel exige, « des planchers,
            // pas des cibles ».
            string cible = PenteRules.Explication(VerdictPente.SousLaCible,
                                                   PipeType.EauxUsees, Situation.Elevation);
            Banc.Verifie("conforme ET sous la cible : les deux sont dits",
                         cible.Contains("Conforme") && cible.Contains("sous la cible"), true);

            // Au-dela : le referentiel ne plafonne pas la pente, et le dire evite de
            // prendre une pente forte pour un defaut.
            string dela = PenteRules.Explication(VerdictPente.AuDelaDeLaCible,
                                                  PipeType.EauxUsees, Situation.Enterree);
            Banc.Verifie("aucun plafond de pente", dela.Contains("ne PLAFONNE pas"), true);
            Banc.Verifie("mais un plafond de VITESSE", dela.Contains("4 m/s"), true);
            Banc.Verifie("et ce n'est pas un defaut", dela.Contains("pas un"), true);

            Banc.Verifie("contre-pente",
                         PenteRules.Explication(VerdictPente.ContrePente, PipeType.EauxUsees,
                                                 Situation.Enterree).Contains("a l'envers"),
                         true);
            Banc.Verifie("non declaree renvoie a CANALMODIF",
                         PenteRules.Explication(VerdictPente.NonDeclaree, PipeType.EauxUsees,
                                                 Situation.Enterree).Contains("CANALMODIF"),
                         true);
            Banc.Verifie("eau potable : sous pression",
                         PenteRules.Explication(VerdictPente.SansObjet, PipeType.EauPotable,
                                                 Situation.Enterree).Contains("pression"),
                         true);
            Banc.Verifie("dans la cible : rien a expliquer",
                         PenteRules.Explication(VerdictPente.DansLaCible, PipeType.EauxUsees,
                                                 Situation.Enterree),
                         null);
        }

        private static void Bilans()
        {
            Banc.Groupe("PenteRules.Bilan");

            Banc.Verifie("bilan null", PenteRules.Bilan(null), null);
            Banc.Verifie("rien trouve", PenteRules.Bilan(new BilanCotePente()),
                         "Rien a coter : aucune canalisation trouvee.");

            BilanCotePente b = new BilanCotePente { Posees = 1 };
            Banc.Verifie("une seule", PenteRules.Bilan(b), "1 cote posee");
            b.Posees = 7;
            Banc.Verifie("le pluriel s'accorde", PenteRules.Bilan(b), "7 cotes posees");

            b = new BilanCotePente { Posees = 2, Retirees = 2, DejaCotees = 1 };
            Banc.Verifie("plusieurs comptes", PenteRules.Bilan(b),
                         "2 cotes posees · 2 anciennes retirees · 1 deja cotee");

            // « sans pente a coter » est invariable : trois canalisations, pas trois pentes.
            b = new BilanCotePente { Posees = 1, SansPente = 3 };
            Banc.Verifie("sans pente invariable", PenteRules.Bilan(b),
                         "1 cote posee · 3 sans pente a coter");

            b = new BilanCotePente { TropCourtes = 2 };
            Banc.Verifie("traces trop courts", PenteRules.Bilan(b), "2 traces trop courts");
        }
    }
}
