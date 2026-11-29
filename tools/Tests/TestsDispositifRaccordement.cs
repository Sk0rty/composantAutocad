using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// Le banc du DISPOSITIF DE RACCORDEMENT AU RESEAU PUBLIC (`COTATION DISpositif`).
    ///
    /// Ce passage atteste un depouillement contre-intuitif -- l'absence du dispositif est
    /// la SEULE question que les treize territoires posent tous -- et deux corrections
    /// apportees a `COTATION BOIte` : les libelles exacts, et les deux questions
    /// d'etancheite que T10 ne pose pas.
    /// </summary>
    internal static class TestsDispositifRaccordement
    {
        internal static void Tout()
        {
            Depouillement();
            Libelles();
            T10();
            Echelle();
            Degres();
            Prix();
            Bilans();
            Textes();
            Plafond();
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Depouillement()
        {
            Banc.Groupe("Dispositif : l'absence est la seule question universelle");

            Banc.Verifie("les treize territoires demandent l'ABSENCE",
                         DispositifRaccordementRules.CombienDemandentLAbsence(), 13);
            Banc.Verifie("douze seulement demandent la NON-ETANCHEITE",
                         DispositifRaccordementRules.CombienDemandentLaFuite(), 12);
            Banc.Verifie("un seul demande la MATERIALISATION",
                         DispositifRaccordementRules.CombienDemandentLaMaterialisation(), 1);

            // L'absence est donc STRICTEMENT plus universelle que les deux autres.
            Banc.Verifie("l'absence est plus demandee que la non-etancheite",
                         DispositifRaccordementRules.CombienDemandentLAbsence()
                         > DispositifRaccordementRules.CombienDemandentLaFuite(), true);
            Banc.Verifie("et que la materialisation",
                         DispositifRaccordementRules.CombienDemandentLAbsence()
                         > DispositifRaccordementRules.CombienDemandentLaMaterialisation(),
                         true);

            // Autant d'entrees que de territoires de l'index de COTATION BOIte : les deux
            // depouillements viennent du MEME constat, donc ils doivent s'accorder.
            Banc.Verifie("meme nombre de territoires que chez BoiteBranchementRules",
                         DispositifRaccordementRules.Territoires.Count,
                         BoiteBranchementRules.NbDansLIndex());
            foreach (TerritoireBoite tb in BoiteBranchementRules.Territoires)
            {
                Banc.Verifie("« " + tb.Code + " » est dans les deux depouillements",
                             DispositifRaccordementRules.Trouver(tb.Code) != null, true);
            }
            Banc.Verifie("T3 est hors index ici aussi",
                         DispositifRaccordementRules.Trouver("T3") == null, true);
            Banc.Verifie("code vide", DispositifRaccordementRules.Trouver("") == null, true);
            Banc.Verifie("code nul", DispositifRaccordementRules.Trouver(null) == null, true);
            Banc.Verifie("la casse est ignoree",
                         DispositifRaccordementRules.Trouver("cps") != null, true);

            // Chaque territoire porte un libelle d'absence : aucun trou.
            foreach (TerritoireDispositif t in DispositifRaccordementRules.Territoires)
            {
                Banc.Verifie("« " + t.Code + " » porte un libelle d'absence",
                             !string.IsNullOrEmpty(t.NomPourLAbsence), true);
            }
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Libelles()
        {
            Banc.Groupe("Dispositif : deux noms, et deux longueurs du meme nom");

            // 3 + 10 = 13, recomptes depuis la liste.
            List<string> lp = DispositifRaccordementRules.QuiDisent(
                "dispositif de limite de propriete");
            List<string> rp = DispositifRaccordementRules.QuiDisent(
                "dispositif de raccordement au reseau public");
            Banc.Verifie("trois disent « dispositif de limite de propriete »", lp.Count, 3);
            Banc.Verifie("dix disent « ... de raccordement au reseau public »",
                         rp.Count, 10);
            Banc.Verifie("les deux comptes font les treize", lp.Count + rp.Count,
                         DispositifRaccordementRules.CombienDemandentLAbsence());
            Banc.Verifie("les trois sont T1, T2, T10",
                         string.Join(",", lp.ToArray()), "T1,T2,T10");
            Banc.Verifie("les dix commencent par T4",
                         rp[0], "T4");
            Banc.Verifie("et finissent par VGP", rp[rp.Count - 1], "VGP");
            Banc.Verifie("un libelle inconnu ne trouve personne",
                         DispositifRaccordementRules.QuiDisent("dispositif").Count, 0);
            Banc.Verifie("un libelle nul non plus",
                         DispositifRaccordementRules.QuiDisent(null).Count, 0);

            // LA DEUX-LONGUEURS : l'absence dit « au reseau public », la fuite non.
            Banc.Verifie("T7 : absence sous le nom LONG",
                         DispositifRaccordementRules.NomPourLAbsence("T7"),
                         "dispositif de raccordement au reseau public");
            Banc.Verifie("T7 : fuite sous le nom COURT",
                         DispositifRaccordementRules.NomPourLaFuite("T7"),
                         "dispositif de raccordement");
            Banc.Verifie("les deux libelles de T7 sont differents",
                         DispositifRaccordementRules.NomPourLAbsence("T7")
                         == DispositifRaccordementRules.NomPourLaFuite("T7"), false);

            // Chez T1 et T2, les deux libelles sont IDENTIQUES : la divergence est propre
            // aux dix territoires du « raccordement ».
            foreach (string c in new[] { "T1", "T2" })
            {
                Banc.Verifie("« " + c + " » : les deux libelles sont les memes",
                             DispositifRaccordementRules.NomPourLAbsence(c),
                             DispositifRaccordementRules.NomPourLaFuite(c));
            }
            foreach (string c in rp)
            {
                Banc.Verifie("« " + c + " » : le nom raccourcit pour la fuite",
                             DispositifRaccordementRules.NomPourLaFuite(c),
                             "dispositif de raccordement");
            }

            Banc.Verifie("hors index : aucun libelle d'absence",
                         DispositifRaccordementRules.NomPourLAbsence("T3") == null, true);
            Banc.Verifie("hors index : aucun libelle de fuite",
                         DispositifRaccordementRules.NomPourLaFuite("T3") == null, true);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void T10()
        {
            Banc.Groupe("Dispositif : T10 ne pose AUCUNE question d'etancheite");

            Banc.Verifie("T10 demande bien l'absence",
                         DispositifRaccordementRules.NomPourLAbsence("T10"),
                         "dispositif de limite de propriete");
            Banc.Verifie("mais pas la non-etancheite",
                         DispositifRaccordementRules.NomPourLaFuite("T10") == null, true);
            Banc.Verifie("le predicat le dit",
                         DispositifRaccordementRules.DemandeLaFuite("T10"), false);
            Banc.Verifie("et le predicat partage aussi",
                         DispositifRaccordementRules.DemandeUneEtancheite("T10"), false);

            // T10 est le SEUL : les douze autres la demandent.
            int sansFuite = 0;
            foreach (TerritoireDispositif t in DispositifRaccordementRules.Territoires)
            {
                if (!DispositifRaccordementRules.DemandeLaFuite(t.Code)) sansFuite++;
            }
            Banc.Verifie("un seul territoire sans question d'etancheite", sansFuite, 1);

            // Les quatre questions que T10 pose A LA PLACE.
            Banc.Verifie("T10 pose quatre questions de fonctionnement",
                         DispositifRaccordementRules.LesQuatreDeT10.Count, 4);
            Banc.Verifie("l'une porte sur la separation EU/EP dans le RLP",
                         DispositifRaccordementRules.LesQuatreDeT10[0].Contains(
                             "separation EU/EP"), true);
            Banc.Verifie("une autre sur la partie basse",
                         DispositifRaccordementRules.LesQuatreDeT10[3].Contains(
                             "hors partie basse"), true);
            Banc.Verifie("une autre sur l'entretien",
                         DispositifRaccordementRules.LesQuatreDeT10[2].Contains(
                             "entretenu"), true);

            // Hors index : le predicat ne pretend rien.
            Banc.Verifie("hors index : pas d'etancheite affirmee",
                         DispositifRaccordementRules.DemandeUneEtancheite("T3"), false);
            Banc.Verifie("hors index : pas de materialisation affirmee",
                         DispositifRaccordementRules.DemandeLaMaterialisation("T3"), false);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Echelle()
        {
            Banc.Groupe("Dispositif : l'echelle ne se recoupe que chez T1");

            Banc.Verifie("T1 demande la materialisation",
                         DispositifRaccordementRules.DemandeLaMaterialisation("T1"), true);
            foreach (string c in new[] { "T2", "T4", "T5", "T6", "T7", "T8", "T9", "T10",
                                         "T11", "T12", "CPS", "VGP" })
            {
                Banc.Verifie("« " + c + " » ne la demande pas",
                             DispositifRaccordementRules.DemandeLaMaterialisation(c), false);
            }

            // Sans la question, il n'y a RIEN a recouper -- et le verdict le dit.
            Banc.Verifie("materialisation non demandee : non controlable",
                         DispositifRaccordementRules.JugerEchelle(true, false, false, false),
                         VerdictEchelle.NonControlable);
            Banc.Verifie("meme avec tout present",
                         DispositifRaccordementRules.JugerEchelle(true, true, false, true),
                         VerdictEchelle.NonControlable);

            // Chez T1 : la contradiction, signalee et non refusee.
            Banc.Verifie("regard present, materialisation absente : contradiction",
                         DispositifRaccordementRules.JugerEchelle(true, false, true, false),
                         VerdictEchelle.ContradictionNonInterdite);
            Banc.Verifie("dispositif present, materialisation absente : contradiction",
                         DispositifRaccordementRules.JugerEchelle(false, true, true, false),
                         VerdictEchelle.ContradictionNonInterdite);
            Banc.Verifie("les deux presents, materialisation absente : contradiction",
                         DispositifRaccordementRules.JugerEchelle(true, true, true, false),
                         VerdictEchelle.ContradictionNonInterdite);

            // Et ce qui ne l'est pas.
            Banc.Verifie("rien du tout : coherent, c'est le cas le plus grave",
                         DispositifRaccordementRules.JugerEchelle(false, false, true, false),
                         VerdictEchelle.Coherent);
            Banc.Verifie("materialisation presente, rien d'autre : coherent",
                         DispositifRaccordementRules.JugerEchelle(false, false, true, true),
                         VerdictEchelle.Coherent);
            Banc.Verifie("regard present ET materialisation presente : coherent",
                         DispositifRaccordementRules.JugerEchelle(true, false, true, true),
                         VerdictEchelle.Coherent);

            // L'ouvrage et le dispositif sont des ALTERNATIVES : aucune combinaison des
            // deux ne produit un verdict a elle seule.
            foreach (bool o in new[] { true, false })
            {
                foreach (bool d in new[] { true, false })
                {
                    Banc.Verifie("ouvrage=" + o + " dispositif=" + d
                                 + " ne juge rien sans la materialisation",
                                 DispositifRaccordementRules.JugerEchelle(o, d, false, false),
                                 VerdictEchelle.NonControlable);
                }
            }

            foreach (VerdictEchelle v in new[] { VerdictEchelle.NonControlable,
                                                 VerdictEchelle.Coherent,
                                                 VerdictEchelle.ContradictionNonInterdite })
            {
                Banc.Verifie("« " + v + " » a un nom",
                             !string.IsNullOrEmpty(
                                 DispositifRaccordementRules.NomVerdictEchelle(v)), true);
                Banc.Verifie("« " + v + " » a une explication",
                             DispositifRaccordementRules.Explication(v).Length > 100, true);
            }
            Banc.Verifie("l'explication de la coherence AVERTIT sur les alternatives",
                         DispositifRaccordementRules.Explication(VerdictEchelle.Coherent)
                         .Contains("ALTERNATIVES"), true);
            Banc.Verifie("celle du non-controlable recompte 1 sur 13",
                         DispositifRaccordementRules.Explication(
                             VerdictEchelle.NonControlable).Contains("1 sur 13"), true);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Degres()
        {
            Banc.Groupe("Dispositif : les barreaux de l'echelle");

            Banc.Verifie("l'ouvrage prime tout",
                         DispositifRaccordementRules.DegreAtteint(true, true, true),
                         DegreMaterialisation.Ouvrage);
            Banc.Verifie("l'ouvrage prime meme seul",
                         DispositifRaccordementRules.DegreAtteint(true, false, false),
                         DegreMaterialisation.Ouvrage);
            Banc.Verifie("le dispositif prime la materialisation",
                         DispositifRaccordementRules.DegreAtteint(false, true, true),
                         DegreMaterialisation.Dispositif);
            Banc.Verifie("la materialisation seule",
                         DispositifRaccordementRules.DegreAtteint(false, false, true),
                         DegreMaterialisation.Materialisation);
            Banc.Verifie("rien du tout",
                         DispositifRaccordementRules.DegreAtteint(false, false, false),
                         DegreMaterialisation.Rien);

            foreach (DegreMaterialisation d in new[] { DegreMaterialisation.NonControlable,
                                                       DegreMaterialisation.Rien,
                                                       DegreMaterialisation.Materialisation,
                                                       DegreMaterialisation.Dispositif,
                                                       DegreMaterialisation.Ouvrage })
            {
                Banc.Verifie("« " + d + " » a un nom",
                             !string.IsNullOrEmpty(
                                 DispositifRaccordementRules.NomDegre(d)), true);
            }
            Banc.Verifie("« Rien » le dit en capitales",
                         DispositifRaccordementRules.NomDegre(DegreMaterialisation.Rien)
                         .Contains("RIEN"), true);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Prix()
        {
            Banc.Groupe("Dispositif : le devis escalade au regard");

            // La delegation EST le constat : aucun poste de dispositif n'existe.
            foreach (double r in new[] { 100.0, 700.0, 480.0 })
            {
                Banc.Verifie("revient " + r + " : le prix du REGARD",
                             DispositifRaccordementRules.PrixDevisEuro(r),
                             RegardBranchementRules.PrixDevisEuro(r));
            }
            Banc.Verifie("et le meme que celui de la boite",
                         DispositifRaccordementRules.PrixDevisEuro(220.0),
                         BoiteBranchementRules.PrixDevisEuro(220.0));
            Banc.Verifie("NaN reste NaN",
                         double.IsNaN(
                             DispositifRaccordementRules.PrixDevisEuro(double.NaN)), true);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Bilans()
        {
            Banc.Groupe("Dispositif : le bilan");

            Banc.Verifie("bilan nul",
                         DispositifRaccordementRules.Bilan(null), "Aucun bilan.");

            BilanDispositif b = new BilanDispositif { Ouvrages = 9, Boites = 1 };
            Banc.Verifie("sans territoire, le bilan s'arrete au compte",
                         DispositifRaccordementRules.Bilan(b),
                         "1 boite(s) de branchement sur 9 ouvrage(s)");

            b.Territoire = "T7";
            Banc.Verifie("T7 : le libelle long est nomme",
                         DispositifRaccordementRules.Bilan(b).Contains(
                             "dispositif de raccordement au reseau public"), true);
            Banc.Verifie("et le libelle court pour la fuite",
                         DispositifRaccordementRules.Bilan(b).Contains(
                             "sous « dispositif de raccordement »"), true);

            b.Territoire = "T10";
            Banc.Verifie("T10 : la non-etancheite est dite NON demandee",
                         DispositifRaccordementRules.Bilan(b).Contains(
                             "non-etancheite NON demandee"), true);

            b.Degre = DegreMaterialisation.Rien;
            Banc.Verifie("le degre atteint est annonce",
                         DispositifRaccordementRules.Bilan(b).Contains(
                             "degre atteint : RIEN"), true);

            BilanDispositif vide = new BilanDispositif { Ouvrages = 0, Boites = 0,
                                                         Territoire = "T3" };
            Banc.Verifie("territoire hors index : rien n'est invente",
                         DispositifRaccordementRules.Bilan(vide),
                         "0 boite(s) de branchement sur 0 ouvrage(s)");
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Textes()
        {
            Banc.Groupe("Dispositif : les textes et ce qu'ils recomptent");

            string u = DispositifRaccordementRules.LeSeulControleUniversel();
            Banc.Verifie("le texte universel recompte les treize", u.Contains("13"), true);
            Banc.Verifie("il recompte les douze", u.Contains("12"), true);
            Banc.Verifie("il nomme les trois du « limite de propriete »",
                         u.Contains("T1, T2, T10"), true);

            string r = DispositifRaccordementRules.RienNeDefinitCeQueCEst();
            Banc.Verifie("il dit COMBIEN de fichiers ont ete cherches",
                         r.Contains("5 fichiers de arod-prescriptions"), true);
            Banc.Verifie("il nomme regles_conception.md",
                         r.Contains("regles_conception.md"), true);
            Banc.Verifie("il met en garde contre l'homonyme du dispositif de descente",
                         r.Contains("DISPOSITIF DE DESCENTE"), true);

            string l = DispositifRaccordementRules.UnMotDansUneListeDeroulante();
            Banc.Verifie("la liste deroulante est citee en entier",
                         l.Contains("« regard » / « dispositif »"), true);
            Banc.Verifie("et le choix de BOIte est explique",
                         l.Contains("HORS du recogniseur"), true);

            string t10 = DispositifRaccordementRules.T10NeDemandePasLEtancheite();
            Banc.Verifie("T10 : les quatre questions sont recomptees",
                         t10.Contains("4 questions de FONCTIONNEMENT"), true);
            Banc.Verifie("et deux sont renvoyees a BPE et PIed",
                         t10.Contains("COTATION BPE") && t10.Contains("COTATION PIed"),
                         true);

            string mat = DispositifRaccordementRules.LaMaterialisationEstPropreAT1();
            Banc.Verifie("le troisieme barreau recompte 1 sur 13",
                         mat.Contains("1 territoire sur 13"), true);

            foreach (string s in new[] {
                         DispositifRaccordementRules.LeDefautNaPasDeNom,
                         DispositifRaccordementRules.LeDevisEscaladeAuRegard,
                         DispositifRaccordementRules.DeuxLongueursPourUnNom,
                         DispositifRaccordementRules.LaContradictionNestPasInterdite,
                         DispositifRaccordementRules.LaTaxonomieLeRangeSansLeNommer,
                         DispositifRaccordementRules.HorsControle,
                         DispositifRaccordementRules.PourquoiAucunDessin })
            {
                Banc.Verifie("un texte de fond fait au moins 250 signes",
                             s.Length >= 250, true);
            }

            // Les liens etablis sont NOMMES, pour qu'un retrait fasse rougir le banc.
            Banc.Verifie("le defaut sans nom cite les treize defauts standardises",
                         DispositifRaccordementRules.LeDefautNaPasDeNom.Contains(
                             "TREIZE defauts standardises"), true);
            Banc.Verifie("le devis cite la reference de prix morte",
                         DispositifRaccordementRules.LeDevisEscaladeAuRegard.Contains(
                             "N'EXISTE PAS"), true);
            Banc.Verifie("et les cinq regards tarifes",
                         DispositifRaccordementRules.LeDevisEscaladeAuRegard.Contains(
                             "30x30, 40x40, 60x60, 70x70 et F1000"), true);
            Banc.Verifie("la taxonomie : huit motifs contre sept synonymes",
                         DispositifRaccordementRules.LaTaxonomieLeRangeSansLeNommer
                         .Contains("HUIT motifs")
                         && DispositifRaccordementRules.LaTaxonomieLeRangeSansLeNommer
                            .Contains("SEPT"), true);

            // La correction apportee a BOIte, verifiee DEPUIS CE COTE.
            Banc.Verifie("BOIte porte la correction des deux longueurs",
                         BoiteBranchementRules.CorrigeParDispositif.Contains(
                             "AU RESEAU PUBLIC"), true);
            Banc.Verifie("et celle des questions sautees chez T10",
                         BoiteBranchementRules.CorrigeParDispositif.Contains("T10"), true);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Plafond()
        {
            Banc.Groupe("Dispositif : le plafond U+00FF du gabarit");

            List<string> textes = new List<string>
            {
                DispositifRaccordementRules.LeSeulControleUniversel(),
                DispositifRaccordementRules.RienNeDefinitCeQueCEst(),
                DispositifRaccordementRules.UnMotDansUneListeDeroulante(),
                DispositifRaccordementRules.T10NeDemandePasLEtancheite(),
                DispositifRaccordementRules.LaMaterialisationEstPropreAT1(),
                DispositifRaccordementRules.LeDefautNaPasDeNom,
                DispositifRaccordementRules.LeDevisEscaladeAuRegard,
                DispositifRaccordementRules.DeuxLongueursPourUnNom,
                DispositifRaccordementRules.LaContradictionNestPasInterdite,
                DispositifRaccordementRules.LaTaxonomieLeRangeSansLeNommer,
                DispositifRaccordementRules.HorsControle,
                DispositifRaccordementRules.PourquoiAucunDessin,
                BoiteBranchementRules.CorrigeParDispositif
            };
            foreach (DegreMaterialisation d in new[] { DegreMaterialisation.NonControlable,
                                                       DegreMaterialisation.Rien,
                                                       DegreMaterialisation.Materialisation,
                                                       DegreMaterialisation.Dispositif,
                                                       DegreMaterialisation.Ouvrage })
            {
                textes.Add(DispositifRaccordementRules.NomDegre(d));
            }
            foreach (VerdictEchelle v in new[] { VerdictEchelle.NonControlable,
                                                 VerdictEchelle.Coherent,
                                                 VerdictEchelle.ContradictionNonInterdite })
            {
                textes.Add(DispositifRaccordementRules.NomVerdictEchelle(v));
                textes.Add(DispositifRaccordementRules.Explication(v));
            }
            foreach (TerritoireDispositif t in DispositifRaccordementRules.Territoires)
            {
                textes.Add(t.Code);
                textes.Add(t.NomPourLAbsence);
                textes.Add(t.NomPourLaFuite);
            }
            foreach (string x in DispositifRaccordementRules.ListeDerouanteT10) textes.Add(x);
            foreach (string x in DispositifRaccordementRules.PrescriptionsSansLeMot) textes.Add(x);
            foreach (string x in DispositifRaccordementRules.LesQuatreDeT10) textes.Add(x);

            BilanDispositif b = new BilanDispositif { Ouvrages = 4, Boites = 1,
                                                      Territoire = "T1",
                                                      Degre = DegreMaterialisation.Ouvrage };
            textes.Add(DispositifRaccordementRules.Bilan(b));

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
