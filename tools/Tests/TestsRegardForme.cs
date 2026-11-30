using System;
using AutoCADExtensions.Modules;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// Le regard carre ou rectangulaire et sa chambre interieure. Ce qui est verifie ici,
    /// c'est d'abord que le GABARIT porte deja les deux chambres -- « Regard NxN » la
    /// dessine ronde, « R02Rectangle » la dessine carree -- et ensuite pourquoi aucun des
    /// deux ne repond a la demande : leurs chambres sont en trait plein, et le trait cache
    /// a ete demande.
    /// </summary>
    internal static class TestsRegardForme
    {
        internal static void Tout()
        {
            Routes();
            Cotes();
            NomsDeBlocs();
            Chambres();
            Temoins();
            Accents();
        }

        private static void Routes()
        {
            Banc.Groupe("RegardFormeRules.Route — quel chemin pour quelle combinaison");

            // Le geste d'AVANT, que la touche Entree doit retrouver : carre, pas de
            // chambre demandee, bloc du gabarit present -> le bloc, tel quel.
            Banc.Verifie("carre + gabarit, bloc present",
                RegardFormeRules.Route(FormeRegard.Carre, FormeChambre.Gabarit, true),
                RouteDuRegard.BlocDuGabarit);

            // Des qu'une chambre est demandee, elle est tracee : le bloc ne sait pas la
            // dessiner en trait cache.
            Banc.Verifie("carre + ronde : trace",
                RegardFormeRules.Route(FormeRegard.Carre, FormeChambre.Circulaire, true),
                RouteDuRegard.Dessin);
            Banc.Verifie("carre + rectangulaire : trace",
                RegardFormeRules.Route(FormeRegard.Carre, FormeChambre.Rectangulaire, true),
                RouteDuRegard.Dessin);

            // Aucun des 138 blocs du gabarit ne porte deux cotes distinctes.
            Banc.Verifie("rectangle + ronde : trace",
                RegardFormeRules.Route(FormeRegard.Rectangle, FormeChambre.Circulaire, true),
                RouteDuRegard.Dessin);
            Banc.Verifie("rectangle + gabarit : trace quand meme",
                RegardFormeRules.Route(FormeRegard.Rectangle, FormeChambre.Gabarit, true),
                RouteDuRegard.Dessin);

            // Un plan ouvert sans le gabarit reste exploitable.
            Banc.Verifie("carre + gabarit, bloc absent : trace",
                RegardFormeRules.Route(FormeRegard.Carre, FormeChambre.Gabarit, false),
                RouteDuRegard.Dessin);

            Banc.Groupe("RegardFormeRules.ChambreTracee — ce qui part en trait cache");
            Banc.Verifie("ronde", RegardFormeRules.ChambreTracee(FormeChambre.Circulaire), true);
            Banc.Verifie("rectangulaire",
                RegardFormeRules.ChambreTracee(FormeChambre.Rectangulaire), true);
            Banc.Verifie("gabarit : rien n'est trace",
                RegardFormeRules.ChambreTracee(FormeChambre.Gabarit), false);

            Banc.Groupe("RegardFormeRules — le calque et le type de ligne demandes");
            Banc.Verifie("la chambre est sur A600",
                RegardFormeRules.CalqueChambre(), CalquesArod.ElementAssainissement);
            Banc.Verifie("A600 est bien ce nom-la",
                RegardFormeRules.CalqueChambre(), "A600-ELEMENT ASSAINISSEMENT");
            Banc.Verifie("la chambre est en trait cache",
                RegardFormeRules.TypeDeLigneChambre(), "CACHE");
            Banc.Verifie("le motif a sa longueur du gabarit",
                RegardFormeRules.LongueurMotifChambre(), 9.525);
            Banc.Verifie("le cadre trace est sur le meme calque",
                RegardFormeRules.CalqueCadre(), RegardFormeRules.CalqueChambre());
            // Le calque doit appartenir a la charte, sinon le plan sort du gabarit.
            Banc.Verifie("le calque est bien de la charte",
                CalquesArod.Tous.Contains(RegardFormeRules.CalqueChambre()), true);
            Banc.Verifie("douze tirets sur le tour, comme une fosse",
                RegardFormeRules.RepetitionsMotif, 12.0);

            Banc.Groupe("RegardFormeRules.ChambreParDefaut — ne pas proposer l'impossible");
            Banc.Verifie("carre : le geste d'avant",
                RegardFormeRules.ChambreParDefaut(FormeRegard.Carre), FormeChambre.Gabarit);
            Banc.Verifie("rectangle : aucun bloc, donc la ronde",
                RegardFormeRules.ChambreParDefaut(FormeRegard.Rectangle), FormeChambre.Circulaire);
        }

        private static void Cotes()
        {
            Banc.Groupe("RegardFormeRules.EstRectangulaire — un carre reste un carre");
            Banc.Verifie("60 et 60", RegardFormeRules.EstRectangulaire(60, 60), false);
            Banc.Verifie("60 et 60,0001", RegardFormeRules.EstRectangulaire(60, 60.0001), false);
            Banc.Verifie("60 et 40", RegardFormeRules.EstRectangulaire(60, 40), true);
            Banc.Verifie("40 et 60 (l'ordre ne compte pas)",
                RegardFormeRules.EstRectangulaire(40, 60), true);
            Banc.Verifie("NaN n'est pas un rectangle",
                RegardFormeRules.EstRectangulaire(double.NaN, 60), false);

            Banc.Groupe("RegardFormeRules.FormatCote — ce que lit profondeurs.py");
            Banc.Verifie("carre", RegardFormeRules.FormatCote(60, 60), "60x60");
            Banc.Verifie("rectangle", RegardFormeRules.FormatCote(60, 40), "60x40");
            Banc.Verifie("longueur d'abord", RegardFormeRules.FormatCote(40, 60), "40x60");
            Banc.Verifie("au dixieme", RegardFormeRules.FormatCote(62.5, 40), "62.5x40");
            Banc.Verifie("arrondi au dixieme", RegardFormeRules.FormatCote(62.44, 40), "62.4x40");
            Banc.Verifie("NaN se voit", RegardFormeRules.FormatCote(double.NaN, 40), "NaNx40");
            // La forme carree doit coincider avec celle de RegardRules, sinon deux
            // etiquettes de regard s'ecriraient differemment dans le meme plan.
            Banc.Verifie("meme ecriture que RegardRules.FormatCote",
                RegardFormeRules.FormatCote(60, 60), RegardRules.FormatCote(60));
            Banc.Verifie("meme ecriture au dixieme",
                RegardFormeRules.FormatCote(62.5, 62.5), RegardRules.FormatCote(62.5));

            Banc.Groupe("RegardFormeRules.CotesEnMetres — un seul endroit divise par cent");
            double[] m = RegardFormeRules.CotesEnMetres(60, 40, 38, 25);
            Banc.Verifie("longueur", m[0], 0.6);
            Banc.Verifie("largeur", m[1], 0.4);
            Banc.Verifie("chambre a", m[2], 0.38);
            Banc.Verifie("chambre b", m[3], 0.25);
            // Le gabarit dessine au metre : un « Regard 60x60 » mesure 0,60 de cote
            // (demi-cote 0,30 releve dans le DXF). C'est ce facteur-la, pas un autre.
            Banc.Verifie("le demi-cote vaut celui du bloc releve", m[0] / 2.0, 0.3);
        }

        private static void NomsDeBlocs()
        {
            Banc.Groupe("RegardFormeRules.NomBlocTrace — lu par le reseau, distinct du gabarit");

            Banc.Verifie("chambre ronde",
                RegardFormeRules.NomBlocTrace(60, 40, FormeChambre.Circulaire, 38, 0),
                "Regard 60x40 chambre D38");
            Banc.Verifie("chambre rectangulaire",
                RegardFormeRules.NomBlocTrace(60, 40, FormeChambre.Rectangulaire, 55, 35),
                "Regard 60x40 chambre 55x35");
            Banc.Verifie("cadre seul",
                RegardFormeRules.NomBlocTrace(60, 40, FormeChambre.Gabarit, 0, 0),
                "Regard 60x40 cadre");

            // Le prefixe : sans lui, le regard serait invisible au calcul de fil d'eau.
            foreach (FormeChambre ch in new[] { FormeChambre.Circulaire,
                                                FormeChambre.Rectangulaire,
                                                FormeChambre.Gabarit })
            {
                string n = RegardFormeRules.NomBlocTrace(60, 40, ch, 38, 25);
                Banc.Verifie("le reseau y voit un ouvrage (" + ch + ")",
                    n.StartsWith(RegardFormeRules.PrefixeBlocTrace), true);
                // « Regard » en clair : RegardConfig n'entre pas au banc (il tient la
                // memoire de session, donc des types AutoCAD). C'est le prefixe du
                // gabarit, et le banc le fige ici pour qu'un renommage se voie.
                Banc.Verifie("le prefixe est celui du gabarit (" + ch + ")",
                    n.StartsWith("Regard"), true);
                // ... et surtout : il ne doit PAS passer pour une taille du gabarit.
                Banc.Verifie("pas pris pour une taille du gabarit (" + ch + ")",
                    RegardRules.TailleDepuisNomBloc(n), null);
            }

            // Le piege : un carre sans chambre s'appellerait « Regard 60x60 », c'est-a-dire
            // le nom d'un bloc du gabarit, avec un dessin qui n'est pas le sien.
            string carre = RegardFormeRules.NomBlocTrace(60, 60, FormeChambre.Gabarit, 0, 0);
            Banc.Verifie("un carre trace ne s'appelle pas « Regard 60x60 »",
                carre != RegardRules.NomBloc(60), true);
            Banc.Verifie("il porte le suffixe", carre, "Regard 60x60 cadre");
            Banc.Verifie("et n'est pas lu comme la taille 60",
                RegardRules.TailleDepuisNomBloc(carre), null);

            // Deux geometries differentes ne peuvent pas partager un nom : le second
            // ecraserait le premier dans la table des blocs.
            Banc.Verifie("ronde et rectangulaire ne se confondent pas",
                RegardFormeRules.NomBlocTrace(60, 40, FormeChambre.Circulaire, 40, 0)
                != RegardFormeRules.NomBlocTrace(60, 40, FormeChambre.Rectangulaire, 40, 40), true);
            Banc.Verifie("deux diametres de chambre font deux blocs",
                RegardFormeRules.NomBlocTrace(60, 40, FormeChambre.Circulaire, 40, 0)
                != RegardFormeRules.NomBlocTrace(60, 40, FormeChambre.Circulaire, 30, 0), true);
            Banc.Verifie("les memes cotes font un seul bloc, reutilise",
                RegardFormeRules.NomBlocTrace(60, 40, FormeChambre.Circulaire, 40, 0),
                RegardFormeRules.NomBlocTrace(60, 40, FormeChambre.Circulaire, 40, 99));

            // Un nom de bloc AutoCAD n'accepte pas ces caracteres.
            char[] interdits = { '<', '>', '/', '\\', '"', ':', ';', '?', '*', '|', ',', '=' };
            string[] noms =
            {
                RegardFormeRules.NomBlocTrace(62.5, 40, FormeChambre.Circulaire, 38.4, 0),
                RegardFormeRules.NomBlocTrace(62.5, 40.5, FormeChambre.Rectangulaire, 55, 35),
                RegardFormeRules.NomBlocTrace(60, 60, FormeChambre.Gabarit, 0, 0)
            };
            foreach (string n in noms)
            {
                bool propre = n.IndexOfAny(interdits) < 0 && n.Trim() == n;
                Banc.Verifie("nom de bloc valide : " + n, propre, true);
            }
            // Une cote decimale s'ecrit au POINT : la virgule est interdite dans un nom.
            Banc.Verifie("cote decimale au point",
                RegardFormeRules.NomBlocTrace(62.5, 40, FormeChambre.Circulaire, 38.4, 0),
                "Regard 62.5x40 chambre D38.4");
        }

        private static void Chambres()
        {
            Banc.Groupe("RegardFormeRules.DiametreChambreParDefautCm — le petit cote");
            Banc.Verifie("60 x 40", RegardFormeRules.DiametreChambreParDefautCm(60, 40), 40.0);
            Banc.Verifie("40 x 60", RegardFormeRules.DiametreChambreParDefautCm(40, 60), 40.0);
            Banc.Verifie("carre 60", RegardFormeRules.DiametreChambreParDefautCm(60, 60), 60.0);
            Banc.Verifie("NaN se propage",
                double.IsNaN(RegardFormeRules.DiametreChambreParDefautCm(double.NaN, 60)), true);

            Banc.Groupe("RegardFormeRules.ChambreDeborde — une faute de frappe se dit");
            Banc.Verifie("ronde a l'aplomb",
                RegardFormeRules.ChambreDeborde(FormeChambre.Circulaire, 60, 60, 60, 0), false);
            Banc.Verifie("ronde trop grande",
                RegardFormeRules.ChambreDeborde(FormeChambre.Circulaire, 60, 60, 61, 0), true);
            Banc.Verifie("ronde dans un rectangle, limitee par le petit cote",
                RegardFormeRules.ChambreDeborde(FormeChambre.Circulaire, 60, 40, 50, 0), true);
            Banc.Verifie("carree a l'aplomb",
                RegardFormeRules.ChambreDeborde(FormeChambre.Rectangulaire, 60, 40, 60, 40), false);
            Banc.Verifie("carree trop large",
                RegardFormeRules.ChambreDeborde(FormeChambre.Rectangulaire, 60, 40, 60, 41), true);
            Banc.Verifie("carree trop longue",
                RegardFormeRules.ChambreDeborde(FormeChambre.Rectangulaire, 60, 40, 61, 40), true);
            Banc.Verifie("pas de chambre tracee, rien ne deborde",
                RegardFormeRules.ChambreDeborde(FormeChambre.Gabarit, 60, 40, 999, 999), false);

            Banc.Groupe("RegardFormeRules.LongueurTraceeChambre — l'echelle du motif");
            Banc.Verifie("perimetre du rectangle (0,6 x 0,4)",
                RegardFormeRules.LongueurTraceeChambre(FormeChambre.Rectangulaire, 0.6, 0.4), 2.0);
            Banc.Verifie("circonference (D = 0,6)",
                Math.Round(RegardFormeRules.LongueurTraceeChambre(
                    FormeChambre.Circulaire, 0.6, 0.0), 6),
                Math.Round(Math.PI * 0.6, 6));
            Banc.Verifie("sans chambre tracee, aucune longueur",
                RegardFormeRules.LongueurTraceeChambre(FormeChambre.Gabarit, 0.6, 0.4), 0.0);
        }

        private static void Temoins()
        {
            Banc.Groupe("RegardFormeRules — ce que le releve etablit");

            Banc.Verifie("le bloc a chambre rectangulaire du gabarit est nomme",
                RegardFormeRules.BlocChambreRectangulaire, "R02Rectangle");
            Banc.Verifie("le temoin cite les deux blocs",
                RegardFormeRules.CeQueLeGabaritPorte().Contains("R02Rectangle")
                && RegardFormeRules.CeQueLeGabaritPorte().Contains("Regard NxN"), true);
            Banc.Verifie("le temoin dit que l'extension n'en exploitait qu'un",
                RegardFormeRules.CeQueLeGabaritPorte().Contains("n'en exploitait qu'un"), true);

            // Les trois raisons de ne pas poser R02Rectangle, chacune verifiable au DXF.
            string r02 = RegardFormeRules.PourquoiPasR02Rectangle();
            Banc.Verifie("raison 1 : le trait plein", r02.Contains("trait PLEIN"), true);
            Banc.Verifie("raison 2 : il est carre", r02.Contains("CARRE malgre son nom"), true);
            Banc.Verifie("raison 3 : le MTEXT fige", r02.Contains("MTEXT fige"), true);
            Banc.Verifie("et le calque de remplacement est nomme",
                r02.Contains("A600-ELEMENT ASSAINISSEMENT"), true);

            // Les quatre rapports releves : la preuve qu'aucune paroi ne se deduit.
            Banc.Verifie("quatre rapports releves", RegardFormeRules.RapportsReleves.Count, 4);
            Banc.Verifie("autant de tailles", RegardFormeRules.TaillesRelevees.Count,
                RegardFormeRules.RapportsReleves.Count);
            Banc.Verifie("ils ne sont pas tous egaux",
                RegardFormeRules.RapportsReleves[0] != RegardFormeRules.RapportsReleves[3], true);
            Banc.Verifie("le 20x20 est le plus serre, a 0,90",
                RegardFormeRules.RapportsReleves[0], 0.90);
            Banc.Verifie("le 120x120 reprend les cercles du 100x100, d'ou 0,67",
                Math.Round(RegardFormeRules.RapportsReleves[3], 2), 0.67);
            Banc.Verifie("les tailles relevees sont des tailles du gabarit",
                RegardRules.TailleRegard(RegardFormeRules.TaillesRelevees[1],
                    new[] { 20, 30, 40, 50, 60, 70, 80, 100, 120 }), 60);
            Banc.Verifie("le temoin dit que la chambre est saisie",
                RegardFormeRules.AucuneEpaisseurDeParoiNeSeDeduit().Contains("SAISIE"), true);

            Banc.Verifie("le temoin du bloc explique le prefixe",
                RegardFormeRules.PourquoiUnBlocEtPasDesTraits().Contains("ReseauLecture"), true);
            Banc.Verifie("et dit ce qu'un trait libre couterait",
                RegardFormeRules.PourquoiUnBlocEtPasDesTraits().Contains("invisible"), true);

            Banc.Groupe("RegardFormeRules.Libelle — le compte rendu");
            Banc.Verifie("carre et ronde",
                RegardFormeRules.Libelle(FormeRegard.Carre, FormeChambre.Circulaire),
                "regard carre, chambre circulaire en trait cache");
            Banc.Verifie("rectangle et carree",
                RegardFormeRules.Libelle(FormeRegard.Rectangle, FormeChambre.Rectangulaire),
                "regard rectangulaire, chambre rectangulaire en trait cache");
            Banc.Verifie("le symbole du gabarit",
                RegardFormeRules.Libelle(FormeRegard.Carre, FormeChambre.Gabarit),
                "regard carre, symbole du gabarit, sans chambre tracee");

            Banc.Groupe("RegardFormeRules — les mots des invites");
            Banc.Verifie("deux formes", RegardFormeRules.MotsForme().Count, 2);
            Banc.Verifie("la premiere est le carre : c'est le defaut d'avant",
                RegardFormeRules.MotsForme()[0], "Carre");
            Banc.Verifie("trois chambres", RegardFormeRules.MotsChambre().Count, 3);
            Banc.Verifie("la ronde d'abord", RegardFormeRules.MotsChambre()[0], "Circulaire");
            Banc.Verifie("le gabarit en dernier, parce qu'il est le defaut",
                RegardFormeRules.MotsChambre()[2], "Gabarit");
            // Les initiales doivent differer, sinon le raccourci clavier est ambigu.
            Banc.Verifie("C, R, G : trois initiales distinctes",
                RegardFormeRules.MotsChambre()[0][0] != RegardFormeRules.MotsChambre()[1][0]
                && RegardFormeRules.MotsChambre()[1][0] != RegardFormeRules.MotsChambre()[2][0]
                && RegardFormeRules.MotsChambre()[0][0] != RegardFormeRules.MotsChambre()[2][0], true);
            Banc.Verifie("Carre et Rectangle aussi",
                RegardFormeRules.MotsForme()[0][0] != RegardFormeRules.MotsForme()[1][0], true);
        }

        private static void Accents()
        {
            Banc.Groupe("RegardFormeRules — plafond U+00FF du gabarit");
            string[] produits =
            {
                RegardFormeRules.CeQueLeGabaritPorte(),
                RegardFormeRules.PourquoiPasR02Rectangle(),
                RegardFormeRules.AucuneEpaisseurDeParoiNeSeDeduit(),
                RegardFormeRules.PourquoiUnBlocEtPasDesTraits(),
                RegardFormeRules.Libelle(FormeRegard.Carre, FormeChambre.Circulaire),
                RegardFormeRules.Libelle(FormeRegard.Rectangle, FormeChambre.Rectangulaire),
                RegardFormeRules.Libelle(FormeRegard.Carre, FormeChambre.Gabarit),
                RegardFormeRules.FormatCote(60, 40),
                RegardFormeRules.NomBlocTrace(62.5, 40, FormeChambre.Circulaire, 38.4, 0),
                RegardFormeRules.NomBlocTrace(60, 40, FormeChambre.Rectangulaire, 55, 35),
                RegardFormeRules.NomBlocTrace(60, 60, FormeChambre.Gabarit, 0, 0),
                RegardFormeRules.BlocChambreRectangulaire,
                RegardFormeRules.PrefixeBlocTrace,
                RegardFormeRules.CalqueChambre(),
                RegardFormeRules.CalqueCadre(),
                RegardFormeRules.TypeDeLigneChambre(),
                RegardFormeRules.MotsForme()[0],
                RegardFormeRules.MotsForme()[1],
                RegardFormeRules.MotsChambre()[0],
                RegardFormeRules.MotsChambre()[1],
                RegardFormeRules.MotsChambre()[2]
            };
            int maxi = 0;
            foreach (string s in produits)
            {
                foreach (char c in s ?? string.Empty)
                {
                    if (c > maxi) maxi = c;
                }
            }
            Banc.Verifie("aucun caractere au-dela de U+00FF", maxi <= 0xFF, true);
        }
    }
}
