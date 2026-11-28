using System;
using AutoCADExtensions.Modules.Assainissement;
using AutoCADExtensions.Modules.Canalisations;

namespace ArodTests
{
    /// <summary>
    /// Le controle de la hauteur de couverture (`COTATION Couverture`).
    ///
    /// COUVERTURE N'EST PAS PROFONDEUR. Le Fe du plan est la distance du sol au RADIER ;
    /// la couverture est la hauteur de terre au-dessus de la generatrice SUPERIEURE. Entre
    /// les deux, tout le diametre exterieur.
    ///
    /// Seuils, tous sources : 0,80 m sous chaussee (regles_conception.md §5, F70-I p.70,
    /// domaine du calcul mecanique), 0,60 m sous trottoir ou cour (fascicule 70), 0,30 m
    /// pour le grillage avertisseur (F70-I §6.8.3.3 p.133, NF P 98-332), 0,15 m de remblai
    /// initial (F70-I p.72).
    /// </summary>
    internal static class TestsCouverture
    {
        internal static void Tout()
        {
            LeCalcul();
            LesMajorants();
            Verdicts();
            Textes();
            Explications();
            Bilans();
        }

        private static void LeCalcul()
        {
            Banc.Groupe("CouvertureRules.Couverture");

            // Le cas qui fonde le controle : un collecteur de 500 pose a 0,90 m de fil
            // d'eau n'a que 0,40 m de couverture. Confondre les deux le ferait passer pour
            // conforme.
            Banc.Verifie("500 a 0,90 m de fil d'eau",
                         CouvertureRules.Couverture(0.90, 500), 0.40);
            Banc.Verifie("  et il n'est PAS conforme",
                         CouvertureRules.Juger(CouvertureRules.Couverture(0.90, 500), true),
                         VerdictCouverture.ConditionsSpeciales);
            Banc.Verifie("  alors que sa PROFONDEUR depasse 0,80",
                         0.90 > CouvertureRules.MiniChausseeM, true);

            // Un petit diametre change peu : 110 a 0,90 m donne 0,79 m, juste sous le
            // seuil de la chaussee. Le centimetre compte.
            Banc.Verifie("110 a 0,90 m", CouvertureRules.Couverture(0.90, 110), 0.79);
            Banc.Verifie("  et cela tombe sous 0,80",
                         CouvertureRules.Juger(0.79, true), VerdictCouverture.SousChaussee);

            // Les cas ou le calcul n'a pas lieu : NaN, pas zero.
            Banc.Verifie("profondeur inconnue",
                         double.IsNaN(CouvertureRules.Couverture(double.NaN, 200)), true);
            Banc.Verifie("diametre inconnu",
                         double.IsNaN(CouvertureRules.Couverture(0.90, double.NaN)), true);
            Banc.Verifie("diametre nul",
                         double.IsNaN(CouvertureRules.Couverture(0.90, 0)), true);
            Banc.Verifie("diametre negatif",
                         double.IsNaN(CouvertureRules.Couverture(0.90, -200)), true);
            Banc.Verifie("profondeur infinie",
                         double.IsNaN(CouvertureRules.Couverture(double.PositiveInfinity, 200)),
                         true);

            // Une couverture negative est rendue telle quelle : c'est au verdict de dire
            // ce qu'elle signifie, pas au calcul de la cacher.
            Banc.Verifie("un 300 a 0,20 m de fil d'eau sort negatif",
                         CouvertureRules.Couverture(0.20, 300), -0.10);

            // Les seuils, et leur ordre.
            Banc.Verifie("sous chaussee", CouvertureRules.MiniChausseeM, 0.80);
            Banc.Verifie("sous trottoir", CouvertureRules.MiniTrottoirM, 0.60);
            Banc.Verifie("grillage", CouvertureRules.GrillageM, 0.30);
            Banc.Verifie("remblai initial", CouvertureRules.RemblaiInitialM, 0.15);
            Banc.Verifie("les quatre seuils sont ordonnes",
                         CouvertureRules.RemblaiInitialM < CouvertureRules.GrillageM
                         && CouvertureRules.GrillageM < CouvertureRules.MiniTrottoirM
                         && CouvertureRules.MiniTrottoirM < CouvertureRules.MiniChausseeM,
                         true);

            // Le 0,60 est bien celui que FilEauRules cite deja comme couverture mini d'un
            // regard de tete sous trottoir -- mais le DEFAUT de FilEauRules est le 0,80 de
            // la voirie legere. Les deux valeurs du fascicule 70 sont donc coherentes
            // entre les deux fichiers.
            Banc.Verifie("temoin : le defaut de FilEauRules est le 0,80 de la voirie",
                         FilEauRules.ProfondeurSourceDefaut,
                         CouvertureRules.MiniChausseeM);
        }

        private static void LesMajorants()
        {
            Banc.Groupe("CouvertureRules.EstMajorant");

            // Les series en DN/OD donnent le diametre EXTERIEUR : la soustraction est
            // exacte. C'est le cas du PP, materiau impose AROD pour l'enterre.
            Banc.Verifie("PP enterre (DN/OD) : exact",
                         CouvertureRules.EstMajorant(DiametresRules.PpEnterre), false);
            Banc.Verifie("PVC enterre (DN/OD) : exact",
                         CouvertureRules.EstMajorant(DiametresRules.PvcEnterre), false);
            Banc.Verifie("evacuation batiment (DN/OD) : exact",
                         CouvertureRules.EstMajorant(DiametresRules.EvacuationBatiment), false);

            // Les series en DN interieur : l'exterieur vaut l'interieur plus deux
            // epaisseurs de paroi, que le referentiel ne donne pas. La couverture
            // calculee SURESTIME donc la vraie.
            Banc.Verifie("fonte de batiment (DN int.) : majorant",
                         CouvertureRules.EstMajorant(DiametresRules.FonteBatiment), true);
            Banc.Verifie("fonte ductile : majorant",
                         CouvertureRules.EstMajorant(DiametresRules.FonteDuctile), true);
            Banc.Verifie("gres : majorant",
                         CouvertureRules.EstMajorant(DiametresRules.Gres), true);
            Banc.Verifie("beton : majorant",
                         CouvertureRules.EstMajorant(DiametresRules.Beton), true);
            Banc.Verifie("fonte du gabarit : majorant",
                         CouvertureRules.EstMajorant(DiametresRules.FonteGabarit), true);

            // Une serie inconnue est traitee comme un majorant : c'est le sens prudent,
            // celui qui ne laisse pas croire a une exactitude qu'on n'a pas.
            Banc.Verifie("serie inconnue : majorant par prudence",
                         CouvertureRules.EstMajorant(null), true);

            // Et la reserve est formulee EXACTEMENT : un passage sous le seuil est une
            // certitude, un depassement n'est pas une preuve.
            Banc.Verifie("la reserve dit la certitude",
                         CouvertureRules.Reserve.Contains("une certitude"), true);
            Banc.Verifie("et la non-preuve",
                         CouvertureRules.Reserve.Contains("PAS une preuve"), true);
            Banc.Verifie("les deux causes sont nommees",
                         CouvertureRules.Reserve.Contains("DN interieur")
                         && CouvertureRules.Reserve.Contains("plus BAS"), true);
        }

        private static void Verdicts()
        {
            Banc.Groupe("CouvertureRules.Juger");

            // En elevation, la question n'a pas d'objet -- quelle que soit la valeur.
            Banc.Verifie("en elevation", CouvertureRules.Juger(1.5, false),
                         VerdictCouverture.SansObjet);
            Banc.Verifie("en elevation, valeur absurde",
                         CouvertureRules.Juger(double.NaN, false),
                         VerdictCouverture.SansObjet);

            Banc.Verifie("incalculable", CouvertureRules.Juger(double.NaN, true),
                         VerdictCouverture.Indeterminee);

            // Les cinq tranches, aux bornes exactes.
            Banc.Verifie("1,20 m", CouvertureRules.Juger(1.20, true),
                         VerdictCouverture.Conforme);
            Banc.Verifie("0,80 m pile : conforme", CouvertureRules.Juger(0.80, true),
                         VerdictCouverture.Conforme);
            Banc.Verifie("0,79 m", CouvertureRules.Juger(0.79, true),
                         VerdictCouverture.SousChaussee);
            Banc.Verifie("0,60 m pile : tient sous trottoir",
                         CouvertureRules.Juger(0.60, true), VerdictCouverture.SousChaussee);
            Banc.Verifie("0,59 m", CouvertureRules.Juger(0.59, true),
                         VerdictCouverture.ConditionsSpeciales);
            Banc.Verifie("0,30 m pile : le grillage tient encore",
                         CouvertureRules.Juger(0.30, true),
                         VerdictCouverture.ConditionsSpeciales);
            Banc.Verifie("0,29 m", CouvertureRules.Juger(0.29, true),
                         VerdictCouverture.SansGrillage);
            Banc.Verifie("0,15 m pile : le remblai initial tient encore",
                         CouvertureRules.Juger(0.15, true), VerdictCouverture.SansGrillage);
            Banc.Verifie("0,14 m", CouvertureRules.Juger(0.14, true),
                         VerdictCouverture.SousRemblaiInitial);

            // Une conduite a nu n'est pas une couverture insuffisante : c'est autre chose,
            // et l'ordre des cas le respecte.
            Banc.Verifie("zero", CouvertureRules.Juger(0.0, true),
                         VerdictCouverture.Decouverte);
            Banc.Verifie("negatif", CouvertureRules.Juger(-0.10, true),
                         VerdictCouverture.Decouverte);

            // Chaque verdict a un nom et, sauf le conforme, une explication.
            foreach (VerdictCouverture v in
                     (VerdictCouverture[])Enum.GetValues(typeof(VerdictCouverture)))
            {
                Banc.Verifie("le verdict " + v + " a un nom",
                             !string.IsNullOrEmpty(CouvertureRules.NomVerdict(v)), true);
            }
            Banc.Verifie("conforme : rien a expliquer",
                         CouvertureRules.Explication(VerdictCouverture.Conforme), null);
        }

        private static void Textes()
        {
            Banc.Groupe("CouvertureRules.Texte");

            // Une couverture CONFORME est cotee aussi, a la difference des coudes et des
            // ruptures : c'est un nombre que le plan n'a nulle part et qu'un terrassier
            // lit, pas seulement un verdict.
            Banc.Verifie("conforme",
                         CouvertureRules.Texte("R1", 1.20, VerdictCouverture.Conforme, false),
                         "R1 · couv. 1.20 m");

            Banc.Verifie("sous chaussee",
                         CouvertureRules.Texte("R2", 0.65, VerdictCouverture.SousChaussee,
                                                false),
                         "R2 · couv. 0.65 m · sous 0.8 m : pas sous chaussee (F70-I)");
            Banc.Verifie("conditions speciales",
                         CouvertureRules.Texte("R3", 0.45,
                                                VerdictCouverture.ConditionsSpeciales, false),
                         "R3 · couv. 0.45 m · sous 0.6 m : conditions speciales (F70-I)");
            Banc.Verifie("pas de grillage",
                         CouvertureRules.Texte("R4", 0.25, VerdictCouverture.SansGrillage,
                                                false),
                         "R4 · couv. 0.25 m · pas de place pour le grillage avertisseur"
                         + " a 0.3 m (F70-I)");
            Banc.Verifie("sous le remblai initial",
                         CouvertureRules.Texte("R5", 0.10,
                                                VerdictCouverture.SousRemblaiInitial, false),
                         "R5 · couv. 0.10 m · sous le remblai initial de 0.15 m (F70-I)");
            Banc.Verifie("conduite a nu",
                         CouvertureRules.Texte("R6", -0.05, VerdictCouverture.Decouverte,
                                                false),
                         "R6 · couv. -0.05 m · CONDUITE A NU");

            // Le majorant est DIT sur la cote : sans cela, un 0,85 m de fonte passerait
            // pour une mesure.
            Banc.Verifie("majorant",
                         CouvertureRules.Texte("R7", 0.85, VerdictCouverture.Conforme, true),
                         "R7 · couv. 0.85 m (majorant)");
            Banc.Verifie("majorant et hors seuil",
                         CouvertureRules.Texte("R8", 0.70, VerdictCouverture.SousChaussee,
                                                true)
                             .Contains("(majorant) · sous"), true);

            // Rien a coter.
            Banc.Verifie("en elevation -> null",
                         CouvertureRules.Texte("R9", 1.0, VerdictCouverture.SansObjet, false),
                         null);
            Banc.Verifie("incalculable -> null",
                         CouvertureRules.Texte("R9", double.NaN,
                                                VerdictCouverture.Indeterminee, false),
                         null);
            Banc.Verifie("sans repere",
                         CouvertureRules.Texte("", 1.20, VerdictCouverture.Conforme, false),
                         "couv. 1.20 m");

            // Une MESURE va au centimetre, un SEUIL s'ecrit en nombre rond : « 0.8 m » et
            // non « 0.80 m », qui laisserait croire a une precision que le texte n'a pas.
            // Meme distinction que pour les 80 m de l'espacement.
            string t = CouvertureRules.Texte("R2", 0.65, VerdictCouverture.SousChaussee,
                                              false);
            Banc.Verifie("la mesure est au centimetre", t.Contains("0.65 m"), true);
            Banc.Verifie("le seuil est un nombre rond", t.Contains("0.8 m"), true);
            Banc.Verifie("et non 0.80 m", t.Contains("0.80 m"), false);

            // Le zero n'a pas de signe -- meme garde-fou qu'ailleurs.
            Banc.Verifie("le zero n'a pas de signe",
                         CouvertureRules.Texte("R1", -1e-12, VerdictCouverture.Decouverte,
                                                false),
                         "R1 · couv. 0.00 m · CONDUITE A NU");

            // Le plafond U+00FF du gabarit, sur tous les libelles.
            foreach (VerdictCouverture v in
                     (VerdictCouverture[])Enum.GetValues(typeof(VerdictCouverture)))
            {
                foreach (bool maj in new bool[] { true, false })
                {
                    string x = CouvertureRules.Texte("R1", 0.42, v, maj);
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
            Banc.Groupe("CouvertureRules.Explication");

            // Le referentiel n'INTERDIT pas : il demande des conditions speciales. Le dire
            // autrement serait plus fort que la source.
            string cs = CouvertureRules.Explication(VerdictCouverture.ConditionsSpeciales);
            Banc.Verifie("ce n'est pas une interdiction",
                         cs.Contains("ne l'INTERDIT pas"), true);
            Banc.Verifie("et le marche est nomme", cs.Contains("marche"), true);

            // Le cas 0,60-0,80 dit que le dessin ne sait pas sous quoi passe la
            // canalisation : c'est a l'operateur de trancher.
            string sc = CouvertureRules.Explication(VerdictCouverture.SousChaussee);
            Banc.Verifie("les deux usages sont distingues",
                         sc.Contains("trottoir") && sc.Contains("chaussee"), true);
            Banc.Verifie("et l'ignorance du dessin est dite",
                         sc.Contains("ne dit pas sous quoi"), true);

            Banc.Verifie("le grillage cite sa norme",
                         CouvertureRules.Explication(VerdictCouverture.SansGrillage)
                             .Contains("NF P 98-332"), true);
            Banc.Verifie("le remblai initial cite sa page",
                         CouvertureRules.Explication(VerdictCouverture.SousRemblaiInitial)
                             .Contains("p.72"), true);
            Banc.Verifie("la conduite a nu renvoie aux donnees",
                         CouvertureRules.Explication(VerdictCouverture.Decouverte)
                             .Contains("diametre"), true);
            Banc.Verifie("l'incalculable nomme FILEAU et CANALMODIF",
                         CouvertureRules.Explication(VerdictCouverture.Indeterminee)
                             .Contains("FILEAU")
                         && CouvertureRules.Explication(VerdictCouverture.Indeterminee)
                             .Contains("CANALMODIF"), true);

            // Le point controle est l'amont, et la limite de ce choix est dite.
            Banc.Verifie("l'amont est justifie",
                         CouvertureRules.HorsControle.Contains("AMONT"), true);
            Banc.Verifie("et sa limite est dite",
                         CouvertureRules.HorsControle.Contains("profil du terrain"), true);
        }

        private static void Bilans()
        {
            Banc.Groupe("CouvertureRules.Bilan");

            Banc.Verifie("null", CouvertureRules.Bilan(null), null);
            Banc.Verifie("aucune canalisation",
                         CouvertureRules.Bilan(new BilanCouverture()),
                         "Rien a controler : aucune canalisation du reseau.");
            Banc.Verifie("des canalisations, mais rien a dire",
                         CouvertureRules.Bilan(new BilanCouverture { Examinees = 3 }),
                         "Rien a signaler.");

            BilanCouverture b = new BilanCouverture { Posees = 1, Examinees = 1 };
            Banc.Verifie("une seule", CouvertureRules.Bilan(b), "1 cote posee");
            b.Posees = 6;
            Banc.Verifie("le pluriel s'accorde", CouvertureRules.Bilan(b), "6 cotes posees");

            b = new BilanCouverture
            { Posees = 4, Majorants = 2, Indeterminees = 1, SansObjet = 3, Examinees = 8 };
            Banc.Verifie("plusieurs comptes", CouvertureRules.Bilan(b),
                         "4 cotes posees · 2 majorants · 1 incalculable"
                         + " · 3 en elevation");

            Banc.Groupe("CouvertureRules : pourquoi rien de cote");

            Banc.Verifie("des cotes -> rien a expliquer",
                         CouvertureRules.Explication(2, 5, 5, 0), null);

            // TROIS situations distinctes, et une quatrieme ou il n'y a rien a dire.
            string a = CouvertureRules.Explication(0, 0, 0, 0);
            string e = CouvertureRules.Explication(0, 4, 0, 0);
            string i = CouvertureRules.Explication(0, 4, 4, 4);
            Banc.Verifie("aucune canalisation du reseau",
                         a.Contains("raccordee a deux ouvrages"), true);
            Banc.Verifie("toutes en elevation", e.Contains("en elevation"), true);
            Banc.Verifie("aucune calculable", i.Contains("FILEAU"), true);
            Banc.Verifie("les trois diagnostics sont distincts",
                         a != e && e != i && a != i, true);
            Banc.Verifie("et rien a dire quand il n'y a rien a dire",
                         CouvertureRules.Explication(0, 4, 4, 0), null);
        }
    }
}
