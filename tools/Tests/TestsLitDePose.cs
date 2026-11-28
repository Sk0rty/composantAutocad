using System;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// Le lit de pose et la profondeur de fouille qu'il implique (`COTATION Lit`).
    ///
    /// F70-I §5.1.2.2.2 p.72, cite par regles_conception.md §5 : lit de pose >= 0,10 m sur
    /// sol normal, >= 0,15 m sur sol dur ou rocheux, SOUS LA GENERATRICE INFERIEURE. Lit
    /// dresse a la pente du projet ; niches au droit des collets/emboitures.
    ///
    /// L'epaisseur POSEE n'est pas dans le dessin : ce n'est pas un defaut du plan, c'est
    /// une grandeur de mise en oeuvre. Ce que le plan determine, c'est la profondeur de
    /// FOUILLE que le lit impose.
    /// </summary>
    internal static class TestsLitDePose
    {
        internal static void Tout()
        {
            LesEpaisseurs();
            LaFouille();
            Verdicts();
            Textes();
            Explications();
            Bilans();
        }

        private static void LesEpaisseurs()
        {
            Banc.Groupe("LitDePoseRules : les epaisseurs");

            Banc.Verifie("sol normal", LitDePoseRules.LitNormalM, 0.10);
            Banc.Verifie("sol dur ou rocheux", LitDePoseRules.LitDurM, 0.15);
            Banc.Verifie("le sol dur demande plus",
                         LitDePoseRules.LitDurM > LitDePoseRules.LitNormalM, true);

            Banc.Verifie("Epaisseur(Normal)", LitDePoseRules.Epaisseur(NatureSol.Normal), 0.10);
            Banc.Verifie("Epaisseur(Dur)", LitDePoseRules.Epaisseur(NatureSol.Dur), 0.15);

            // Le 0,15 du lit sur sol dur est le MEME nombre que le remblai initial de la
            // couverture, et ce n'est pas la meme grandeur : l'un est sous la generatrice
            // inferieure, l'autre au-dessus de la superieure. Les deux viennent de la meme
            // page du F70-I, et les confondre serait facile.
            Banc.Verifie("meme valeur que le remblai initial",
                         LitDePoseRules.LitDurM, CouvertureRules.RemblaiInitialM);
            // Et elles ne se mesurent pas au meme endroit : le lit descend SOUS le fil
            // d'eau, le remblai initial monte AU-DESSUS de la generatrice superieure.
            // Un meme fil d'eau donne donc une fouille plus profonde que le fil d'eau et
            // une couverture plus faible que lui : les deux calculs vont en sens opposes.
            Banc.Verifie("le lit APPROFONDIT la fouille",
                         LitDePoseRules.Fouille(1.00, NatureSol.Dur) > 1.00, true);
            Banc.Verifie("quand la couverture, elle, REDUIT la profondeur",
                         CouvertureRules.Couverture(1.00, 200) < 1.00, true);

            // Les noms et mots-cles, tels que le referentiel nomme les deux sols.
            Banc.Verifie("nom du sol normal", LitDePoseRules.NomSol(NatureSol.Normal),
                         "sol normal");
            Banc.Verifie("nom du sol dur", LitDePoseRules.NomSol(NatureSol.Dur),
                         "sol dur ou rocheux");
            Banc.Verifie("mot-cle normal", LitDePoseRules.MotCle(NatureSol.Normal), "Normal");
            Banc.Verifie("mot-cle dur", LitDePoseRules.MotCle(NatureSol.Dur), "Dur");

            // La lecture d'un mot-cle. Tout ce qui n'est pas reconnu rend le sol NORMAL :
            // c'est le lit le plus mince, donc la fouille la moins profonde, celle qui ne
            // surestime rien.
            Banc.Verifie("Dur", LitDePoseRules.SolDepuisMotCle("Dur"), NatureSol.Dur);
            Banc.Verifie("casse ignoree", LitDePoseRules.SolDepuisMotCle("dur"), NatureSol.Dur);
            Banc.Verifie("Normal", LitDePoseRules.SolDepuisMotCle("Normal"),
                         NatureSol.Normal);
            Banc.Verifie("inconnu -> normal par prudence",
                         LitDePoseRules.SolDepuisMotCle("Rocheux"), NatureSol.Normal);
            Banc.Verifie("vide -> normal", LitDePoseRules.SolDepuisMotCle(""),
                         NatureSol.Normal);
            Banc.Verifie("null -> normal", LitDePoseRules.SolDepuisMotCle(null),
                         NatureSol.Normal);
        }

        private static void LaFouille()
        {
            Banc.Groupe("LitDePoseRules.Fouille");

            // Un fil d'eau a 1,35 m sur sol normal : la fouille descend au moins a 1,45 m.
            Banc.Verifie("1,35 m sur sol normal",
                         LitDePoseRules.Fouille(1.35, NatureSol.Normal), 1.45);
            Banc.Verifie("et 1,50 m sur sol dur",
                         LitDePoseRules.Fouille(1.35, NatureSol.Dur), 1.50);
            Banc.Verifie("l'ecart entre les deux sols est de 5 cm",
                         LitDePoseRules.Fouille(1.35, NatureSol.Dur)
                             - LitDePoseRules.Fouille(1.35, NatureSol.Normal), 0.05);

            // Un fil d'eau nul donne une fouille egale au lit : c'est coherent, et ce
            // n'est pas un cas a ecarter -- un fil d'eau au niveau du sol existe (le
            // controle de couverture l'appelle « conduite a nu »).
            Banc.Verifie("fil d'eau nul", LitDePoseRules.Fouille(0.0, NatureSol.Normal), 0.10);

            Banc.Verifie("profondeur inconnue",
                         double.IsNaN(LitDePoseRules.Fouille(double.NaN, NatureSol.Normal)),
                         true);
            Banc.Verifie("profondeur infinie",
                         double.IsNaN(LitDePoseRules.Fouille(double.PositiveInfinity,
                                                              NatureSol.Dur)), true);

            // La fouille est TOUJOURS plus profonde que le fil d'eau : c'est ce que le lit
            // ajoute, et c'est le sens du controle.
            foreach (double fe in new double[] { 0.5, 0.8, 1.2, 3.0 })
            {
                Banc.Verifie("la fouille depasse le fil d'eau (" + fe + ")",
                             LitDePoseRules.Fouille(fe, NatureSol.Normal) > fe, true);
            }

            // Et le MINORANT est annonce : la paroi du tuyau manque au calcul.
            Banc.Verifie("la reserve dit le minorant",
                         LitDePoseRules.Reserve.Contains("MINORANT"), true);
            Banc.Verifie("et nomme la paroi omise",
                         LitDePoseRules.Reserve.Contains("epaisseur de paroi"), true);
            Banc.Verifie("et dit que les deux ecarts ne se cumulent pas",
                         LitDePoseRules.Reserve.Contains("pas du meme cote"), true);
        }

        private static void Verdicts()
        {
            Banc.Groupe("LitDePoseRules.Juger");

            // En elevation, il n'y a pas de fouille -- quelle que soit la valeur.
            Banc.Verifie("en elevation", LitDePoseRules.Juger(1.45, false, 2.0),
                         VerdictLit.SansObjet);
            Banc.Verifie("en elevation, sans pente",
                         LitDePoseRules.Juger(1.45, false, double.NaN),
                         VerdictLit.SansObjet);

            Banc.Verifie("fouille incalculable",
                         LitDePoseRules.Juger(double.NaN, true, 2.0),
                         VerdictLit.Indeterminee);

            Banc.Verifie("le cas normal", LitDePoseRules.Juger(1.45, true, 2.0),
                         VerdictLit.Calculee);

            // LE verdict sourcé : le lit se dresse A LA PENTE DU PROJET. Sans pente
            // enregistree, il n'y a pas de pente a dresser.
            Banc.Verifie("sans pente enregistree",
                         LitDePoseRules.Juger(1.45, true, double.NaN),
                         VerdictLit.SansPenteADresser);
            Banc.Verifie("pente infinie : pareil",
                         LitDePoseRules.Juger(1.45, true, double.PositiveInfinity),
                         VerdictLit.SansPenteADresser);

            // Une contre-pente reste « calculee » ici : elle est deja signalee par
            // COTATION Pentes, et la redire serait du bruit.
            Banc.Verifie("une contre-pente n'est pas redite ici",
                         LitDePoseRules.Juger(1.45, true, -1.0), VerdictLit.Calculee);
            Banc.Verifie("une pente nulle non plus",
                         LitDePoseRules.Juger(1.45, true, 0.0), VerdictLit.Calculee);

            foreach (VerdictLit v in (VerdictLit[])Enum.GetValues(typeof(VerdictLit)))
            {
                Banc.Verifie("le verdict " + v + " a un nom",
                             !string.IsNullOrEmpty(LitDePoseRules.NomVerdict(v)), true);
            }
            Banc.Verifie("le cas normal n'a rien a expliquer",
                         LitDePoseRules.Explication(VerdictLit.Calculee), null);
        }

        private static void Textes()
        {
            Banc.Groupe("LitDePoseRules.Texte");

            Banc.Verifie("sol normal",
                         LitDePoseRules.Texte("R5", 1.45, VerdictLit.Calculee,
                                               NatureSol.Normal),
                         "R5 · fouille 1.45 m mini · lit 0.1 m sur sol normal");
            Banc.Verifie("sol dur",
                         LitDePoseRules.Texte("R5", 1.50, VerdictLit.Calculee,
                                               NatureSol.Dur),
                         "R5 · fouille 1.50 m mini · lit 0.15 m sur sol dur ou rocheux");

            // « mini » n'est pas une precaution de style : la paroi du tuyau manque au
            // calcul, donc le nombre ecrit est un plancher.
            Banc.Verifie("le mini est ecrit",
                         LitDePoseRules.Texte("R5", 1.45, VerdictLit.Calculee,
                                               NatureSol.Normal).Contains("mini"), true);

            // L'epaisseur retenue et le sol sont ecrits : sans eux, le nombre ne serait
            // pas reproductible, et c'est l'operateur qui a choisi le sol.
            Banc.Verifie("l'epaisseur est ecrite",
                         LitDePoseRules.Texte("R5", 1.45, VerdictLit.Calculee,
                                               NatureSol.Normal).Contains("lit 0.1 m"), true);

            // Le verdict sourcé s'ajoute au libelle.
            Banc.Verifie("sans pente a dresser",
                         LitDePoseRules.Texte("R5", 1.45, VerdictLit.SansPenteADresser,
                                               NatureSol.Normal),
                         "R5 · fouille 1.45 m mini · lit 0.1 m sur sol normal"
                         + " · pas de pente a dresser");

            // Rien a coter.
            Banc.Verifie("en elevation -> null",
                         LitDePoseRules.Texte("R5", 1.45, VerdictLit.SansObjet,
                                               NatureSol.Normal), null);
            Banc.Verifie("incalculable -> null",
                         LitDePoseRules.Texte("R5", double.NaN, VerdictLit.Indeterminee,
                                               NatureSol.Normal), null);
            Banc.Verifie("sans repere",
                         LitDePoseRules.Texte("", 1.45, VerdictLit.Calculee,
                                               NatureSol.Normal),
                         "fouille 1.45 m mini · lit 0.1 m sur sol normal");

            // Une MESURE va au centimetre, un SEUIL s'ecrit en nombre rond : « 0.1 m » et
            // non « 0.10 m ». Meme distinction que pour les 80 m de l'espacement et les
            // 0,8 m de la couverture.
            string t = LitDePoseRules.Texte("R5", 1.45, VerdictLit.Calculee,
                                             NatureSol.Normal);
            Banc.Verifie("la mesure est au centimetre", t.Contains("1.45 m"), true);
            Banc.Verifie("le seuil est un nombre rond", t.Contains("0.1 m"), true);
            Banc.Verifie("et non 0.10 m", t.Contains("0.10 m"), false);

            // Le zero n'a pas de signe -- meme garde-fou qu'ailleurs.
            Banc.Verifie("le zero n'a pas de signe",
                         LitDePoseRules.Texte("R5", -1e-12, VerdictLit.Calculee,
                                               NatureSol.Normal)
                             .Contains("fouille 0.00 m"), true);

            // Le plafond U+00FF du gabarit, sur tous les libelles.
            foreach (VerdictLit v in (VerdictLit[])Enum.GetValues(typeof(VerdictLit)))
            {
                foreach (NatureSol sol in new NatureSol[] { NatureSol.Normal, NatureSol.Dur })
                {
                    string x = LitDePoseRules.Texte("R1", 1.45, v, sol);
                    if (x == null) continue;
                    int maxi = 0;
                    foreach (char c in x) if (c > maxi) maxi = c;
                    Banc.Verifie("aucun caractere au-dela de U+00FF (" + v + ")",
                                 maxi <= 0xFF, true);
                }
            }
        }

        private static void Explications()
        {
            Banc.Groupe("LitDePoseRules : ce qui est dit");

            // Le verdict sourcé cite la prescription, et renvoie la contre-pente a son
            // propre mode plutot que de la redire.
            string sp = LitDePoseRules.Explication(VerdictLit.SansPenteADresser);
            Banc.Verifie("la prescription est citee",
                         sp.Contains("DRESSE A LA PENTE DU PROJET"), true);
            Banc.Verifie("CANALMODIF est nomme", sp.Contains("CANALMODIF"), true);
            Banc.Verifie("et la contre-pente est renvoyee a son mode",
                         sp.Contains("COTATION Pentes"), true);

            Banc.Verifie("incalculable renvoie a FILEAU",
                         LitDePoseRules.Explication(VerdictLit.Indeterminee)
                             .Contains("FILEAU"), true);
            Banc.Verifie("en elevation : pas de fouille",
                         LitDePoseRules.Explication(VerdictLit.SansObjet)
                             .Contains("pas de fouille"), true);

            // CE QUI N'EST PAS CONTROLE est dit, et la liste est longue : l'epaisseur
            // posee, les niches, l'assise, le remblai lateral.
            Banc.Verifie("l'epaisseur posee n'est pas jugee",
                         LitDePoseRules.HorsControle.Contains("EPAISSEUR POSEE"), true);
            Banc.Verifie("et ce n'est pas presente comme un defaut du plan",
                         LitDePoseRules.HorsControle.Contains("pas un defaut du plan"), true);
            Banc.Verifie("les niches sont nommees",
                         LitDePoseRules.HorsControle.Contains("NICHES"), true);
            Banc.Verifie("l'assise et le remblai lateral aussi",
                         LitDePoseRules.HorsControle.Contains("assise")
                         && LitDePoseRules.HorsControle.Contains("remblai lateral"), true);

            // L'AVAL est justifie, et la symetrie avec la couverture est dite.
            Banc.Verifie("l'aval est justifie",
                         LitDePoseRules.PourquoiAval.Contains("AVAL"), true);
            Banc.Verifie("le blindage est la raison",
                         LitDePoseRules.PourquoiAval.Contains("blindage"), true);
            Banc.Verifie("et le choix inverse de la couverture est rappele",
                         LitDePoseRules.PourquoiAval.Contains("COTATION Couverture"), true);
        }

        private static void Bilans()
        {
            Banc.Groupe("LitDePoseRules.Bilan");

            Banc.Verifie("null", LitDePoseRules.Bilan(null), null);
            Banc.Verifie("aucune canalisation", LitDePoseRules.Bilan(new BilanLit()),
                         "Rien a coter : aucune canalisation du reseau.");
            Banc.Verifie("des canalisations, mais rien a dire",
                         LitDePoseRules.Bilan(new BilanLit { Examinees = 2 }),
                         "Rien a signaler.");

            BilanLit b = new BilanLit { Posees = 1, Examinees = 1 };
            Banc.Verifie("une seule", LitDePoseRules.Bilan(b), "1 cote posee");
            b.Posees = 9;
            Banc.Verifie("le pluriel s'accorde", LitDePoseRules.Bilan(b), "9 cotes posees");

            b = new BilanLit
            { Posees = 5, SansPente = 2, Indeterminees = 1, SansObjet = 2, Examinees = 8 };
            Banc.Verifie("plusieurs comptes", LitDePoseRules.Bilan(b),
                         "5 cotes posees · 2 sans pente a dresser · 1 incalculable"
                         + " · 2 en elevation");

            Banc.Groupe("LitDePoseRules : pourquoi rien de cote");

            Banc.Verifie("des cotes -> rien a expliquer",
                         LitDePoseRules.Explication(3, 5, 5), null);

            string a = LitDePoseRules.Explication(0, 0, 0);
            string e = LitDePoseRules.Explication(0, 4, 0);
            string f = LitDePoseRules.Explication(0, 4, 4);
            Banc.Verifie("aucune canalisation du reseau",
                         a.Contains("raccordee a deux ouvrages"), true);
            Banc.Verifie("toutes en elevation", e.Contains("en elevation"), true);
            Banc.Verifie("aucune profondeur connue", f.Contains("FILEAU"), true);
            Banc.Verifie("les trois diagnostics sont distincts",
                         a != e && e != f && a != f, true);
        }
    }
}
