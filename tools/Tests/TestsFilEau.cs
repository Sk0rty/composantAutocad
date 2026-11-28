using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// Calcul automatique du fil d'eau. Port de `arod-fil-eau.js`.
    ///
    /// Les profondeurs attendues ici sont calculees a la main sur la formule du
    /// fascicule 70 que le module documente :
    ///   prof_aval = prof_amont + (O_aval - O_amont)/1000 + L x i/100
    /// </summary>
    internal static class TestsFilEau
    {
        internal static void Tout()
        {
            Constantes();
            Formule();
            Chaine();
            Diametres();
            PlusieursAmonts();
            Verrouillage();
            Reseaux();
            Refus();
            Format();
            Raccords();
        }

        private static void Raccords()
        {
            Banc.Groupe("FilEauRules.OuvrageLePlusProche — le sens vient du DESSIN");

            // Trois ouvrages : en (0,0), (10,0) et (20,0).
            double[] pos = { 0, 0, 10, 0, 20, 0 };

            Banc.Verifie("pile dessus", FilEauRules.OuvrageLePlusProche(pos, 10, 0, 0.6), 1);
            Banc.Verifie("a 20 cm : encore dedans",
                FilEauRules.OuvrageLePlusProche(pos, 10.2, 0, 0.6), 1);
            Banc.Verifie("a 59 cm : dedans",
                FilEauRules.OuvrageLePlusProche(pos, 10, 0.59, 0.6), 1);
            Banc.Verifie("a 61 cm : dehors",
                FilEauRules.OuvrageLePlusProche(pos, 10, 0.61, 0.6), -1);
            Banc.Verifie("entre deux, mais trop loin des deux",
                FilEauRules.OuvrageLePlusProche(pos, 5, 0, 0.6), -1);

            // Le PLUS proche gagne, meme si deux sont dans la tolerance.
            double[] serres = { 0, 0, 0.5, 0 };
            Banc.Verifie("deux dans la tolerance : le plus proche",
                FilEauRules.OuvrageLePlusProche(serres, 0.4, 0, 0.6), 1);
            Banc.Verifie("et de l'autre cote",
                FilEauRules.OuvrageLePlusProche(serres, 0.1, 0, 0.6), 0);

            // La tolerance par defaut couvre le plus grand regard du gabarit : un
            // 120x120 a son bord a 0,60 m du centre.
            Banc.Verifie("tolerance par defaut", FilEauRules.ToleranceRaccord, 0.60);
            Banc.Verifie("tolerance nulle -> defaut",
                FilEauRules.OuvrageLePlusProche(pos, 10, 0.5, 0), 1);
            Banc.Verifie("tolerance negative -> defaut",
                FilEauRules.OuvrageLePlusProche(pos, 10, 0.5, -1), 1);

            Banc.Verifie("aucune position -> -1",
                FilEauRules.OuvrageLePlusProche(new double[0], 0, 0, 0.6), -1);
            Banc.Verifie("positions null -> -1",
                FilEauRules.OuvrageLePlusProche(null, 0, 0, 0.6), -1);
        }

        private static OuvrageFilEau Ouv(string id, double prof = double.NaN, bool verrou = false)
        {
            return new OuvrageFilEau { Id = id, Profondeur = prof, Verrouille = verrou };
        }

        private static CanalFilEau Can(string id, string amont, string aval, double L,
                                       double pente = double.NaN, double dA = 0, double dB = 0)
        {
            return new CanalFilEau
            {
                Id = id, AmontId = amont, AvalId = aval,
                Longueur = L, Pente = pente, DiamAmont = dA, DiamAval = dB
            };
        }

        private static void Constantes()
        {
            Banc.Groupe("FilEauRules — constantes du fascicule 70");

            // 0,80 m sous voirie legere ; 0,60 sous trottoir ou cour.
            Banc.Verifie("couverture minimale d'un regard de tete",
                FilEauRules.ProfondeurSourceDefaut, 0.80);
            Banc.Verifie("pente par defaut", FilEauRules.PenteDefautPourcent, 2.0);
        }

        private static void Formule()
        {
            Banc.Groupe("FilEauRules.ProfondeurAval — la formule");

            // 20 m a 2 % creusent 40 cm. Diametre constant : pas de terme de couronne.
            Banc.Verifie("20 m a 2 %, meme diametre",
                FilEauRules.ProfondeurAval(0.80, 20, 2, 200, 200), 1.20);

            // La pente seule.
            Banc.Verifie("10 m a 1 %", FilEauRules.ProfondeurAval(1.00, 10, 1, 0, 0), 1.10);
            Banc.Verifie("50 m a 0,5 %", FilEauRules.ProfondeurAval(1.00, 50, 0.5, 0, 0), 1.25);
            Banc.Verifie("pente nulle : rien ne creuse",
                FilEauRules.ProfondeurAval(1.00, 30, 0, 200, 200), 1.00);

            // Longueur nulle : deux ouvrages accoles existent.
            Banc.Verifie("longueur nulle acceptee",
                FilEauRules.ProfondeurAval(1.00, 0, 2, 200, 200), 1.00);

            // Pente absente : le defaut s'applique.
            Banc.Verifie("pente absente -> 2 %",
                FilEauRules.ProfondeurAval(0.80, 10, double.NaN, 0, 0), 1.00);

            // L'arrondi au millimetre.
            Banc.Verifie("arrondi au millimetre",
                FilEauRules.ProfondeurAval(0.80, 3.3333, 2, 0, 0), 0.867);
        }

        private static void Diametres()
        {
            Banc.Groupe("FilEauRules — le raccord COURONNE CONTRE COURONNE");

            // Agrandir a l'aval ENFONCE le fil d'eau : les couronnes restent alignees,
            // donc le radier descend de la difference de diametre.
            Banc.Verifie("O 200 -> O 300 : +10 cm",
                FilEauRules.ProfondeurAval(0.80, 10, 2, 200, 300), 1.10);

            // Et reduire le REMONTE. C'est la consequence contre-intuitive de la
            // convention : prendre la formule a l'envers remonterait le reseau.
            Banc.Verifie("O 300 -> O 200 : -10 cm",
                FilEauRules.ProfondeurAval(0.80, 10, 2, 300, 200), 0.90);

            // Le terme de diametre seul, sans pente.
            Banc.Verifie("O 160 -> O 250, pente nulle",
                FilEauRules.ProfondeurAval(1.00, 10, 0, 160, 250), 1.09);
        }

        private static void Chaine()
        {
            Banc.Groupe("FilEauRules.Calculer — une branche simple");

            // R1 -> R2 -> R3, 20 m a 2 % chacun, O 200 partout.
            // R1 = 0,80 (couverture mini) ; R2 = 1,20 ; R3 = 1,60.
            List<OuvrageFilEau> o = new List<OuvrageFilEau> { Ouv("R1"), Ouv("R2"), Ouv("R3") };
            List<CanalFilEau> c = new List<CanalFilEau>
            {
                Can("c1", "R1", "R2", 20, 2, 200, 200),
                Can("c2", "R2", "R3", 20, 2, 200, 200)
            };
            ResultatFilEau r = FilEauRules.Calculer(o, c);

            Banc.Verifie("trois profondeurs", r.Profondeurs.Count, 3);
            Banc.Verifie("R1 : couverture minimale", r.Profondeurs["R1"].Valeur, 0.80);
            Banc.Verifie("R1 : c'est une source", r.Profondeurs["R1"].Origine, OrigineProfondeur.Source);
            Banc.Verifie("R2 : 1,20", r.Profondeurs["R2"].Valeur, 1.20);
            Banc.Verifie("R2 : calculee", r.Profondeurs["R2"].Origine, OrigineProfondeur.Calcul);
            Banc.Verifie("R3 : 1,60", r.Profondeurs["R3"].Valeur, 1.60);
            Banc.Verifie("aucun avertissement", r.Avertissements.Count, 0);

            // Une source avec sa profondeur SAISIE part de la, pas du defaut.
            List<OuvrageFilEau> o2 = new List<OuvrageFilEau> { Ouv("R1", 1.50), Ouv("R2") };
            ResultatFilEau r2 = FilEauRules.Calculer(o2,
                new List<CanalFilEau> { Can("c1", "R1", "R2", 20, 2, 200, 200) });
            Banc.Verifie("source saisie : respectee", r2.Profondeurs["R1"].Valeur, 1.50);
            Banc.Verifie("et propagee", r2.Profondeurs["R2"].Valeur, 1.90);
        }

        private static void PlusieursAmonts()
        {
            Banc.Groupe("FilEauRules.Calculer — plusieurs amonts : le PIRE gagne");

            // R1 et R2 arrivent tous deux sur R3. La branche longue creuse plus :
            //   par R1 : 0,80 + 10 x 2/100 = 1,00
            //   par R2 : 0,80 + 50 x 2/100 = 1,80
            // C'est le radier le plus BAS qui impose le fil d'eau : R3 = 1,80.
            List<OuvrageFilEau> o = new List<OuvrageFilEau> { Ouv("R1"), Ouv("R2"), Ouv("R3") };
            List<CanalFilEau> c = new List<CanalFilEau>
            {
                Can("court", "R1", "R3", 10, 2, 200, 200),
                Can("long",  "R2", "R3", 50, 2, 200, 200)
            };
            ResultatFilEau r = FilEauRules.Calculer(o, c);
            Banc.Verifie("R3 prend la branche la plus profonde", r.Profondeurs["R3"].Valeur, 1.80);

            // L'ordre de declaration ne doit RIEN changer : si le premier arrive gagnait,
            // le reseau remonterait.
            List<CanalFilEau> cInverse = new List<CanalFilEau>
            {
                Can("long",  "R2", "R3", 50, 2, 200, 200),
                Can("court", "R1", "R3", 10, 2, 200, 200)
            };
            Banc.Verifie("ordre inverse : meme resultat",
                FilEauRules.Calculer(o, cInverse).Profondeurs["R3"].Valeur, 1.80);

            // Et le maximum se PROPAGE au-dela : R4 derriere R3.
            List<OuvrageFilEau> o4 = new List<OuvrageFilEau>
                { Ouv("R1"), Ouv("R2"), Ouv("R3"), Ouv("R4") };
            List<CanalFilEau> c4 = new List<CanalFilEau>
            {
                Can("court", "R1", "R3", 10, 2, 200, 200),
                Can("long",  "R2", "R3", 50, 2, 200, 200),
                Can("suite", "R3", "R4", 10, 2, 200, 200)
            };
            Banc.Verifie("le maximum se propage a l'aval",
                FilEauRules.Calculer(o4, c4).Profondeurs["R4"].Valeur, 2.00);
        }

        private static void Verrouillage()
        {
            Banc.Groupe("FilEauRules.Calculer — une profondeur RELEVEE ne se recalcule pas");

            // R2 verrouille a 2,50 (releve terrain) : le calcul ne l'ecrase pas, mais
            // elle contraint l'aval.
            List<OuvrageFilEau> o = new List<OuvrageFilEau>
                { Ouv("R1"), Ouv("R2", 2.50, true), Ouv("R3") };
            List<CanalFilEau> c = new List<CanalFilEau>
            {
                Can("c1", "R1", "R2", 20, 2, 200, 200),
                Can("c2", "R2", "R3", 20, 2, 200, 200)
            };
            ResultatFilEau r = FilEauRules.Calculer(o, c);

            Banc.Verifie("R2 : la valeur relevee est gardee", r.Profondeurs["R2"].Valeur, 2.50);
            Banc.Verifie("R2 : signalee verrouillee", r.Profondeurs["R2"].Verrouillee, true);
            Banc.Verifie("R2 : origine", r.Profondeurs["R2"].Origine, OrigineProfondeur.Verrouillee);
            // R3 part de 2,50, pas de 1,20 : le verrou CONTRAINT l'aval.
            Banc.Verifie("R3 part du verrou", r.Profondeurs["R3"].Valeur, 2.90);

            // Un verrou SANS profondeur saisie ne verrouille rien.
            List<OuvrageFilEau> ov = new List<OuvrageFilEau>
                { Ouv("R1"), Ouv("R2", double.NaN, true) };
            ResultatFilEau rv = FilEauRules.Calculer(ov,
                new List<CanalFilEau> { Can("c1", "R1", "R2", 20, 2, 200, 200) });
            Banc.Verifie("verrou sans valeur : calcule quand meme",
                rv.Profondeurs["R2"].Valeur, 1.20);
        }

        private static void Reseaux()
        {
            Banc.Groupe("FilEauRules.Calculer — formes de reseau");

            // Un seul ouvrage, aucune canalisation : il est sa propre source.
            ResultatFilEau seul = FilEauRules.Calculer(
                new List<OuvrageFilEau> { Ouv("R1") }, new List<CanalFilEau>());
            Banc.Verifie("ouvrage isole : couverture minimale", seul.Profondeurs["R1"].Valeur, 0.80);
            Banc.Verifie("ouvrage isole : aucun avertissement", seul.Avertissements.Count, 0);

            // Un ouvrage orphelin qui portait une profondeur la garde.
            ResultatFilEau orph = FilEauRules.Calculer(
                new List<OuvrageFilEau> { Ouv("R1"), Ouv("R2"), Ouv("R9", 3.33) },
                new List<CanalFilEau> { Can("c1", "R1", "R2", 10, 2, 200, 200) });
            Banc.Verifie("orphelin : sa saisie est gardee", orph.Profondeurs["R9"].Valeur, 3.33);

            // Un reseau BOUCLE n'a aucun regard de tete : c'est impossible pour du
            // gravitaire, et c'est signale (ajout par rapport a l'app, qui se taisait).
            ResultatFilEau boucle = FilEauRules.Calculer(
                new List<OuvrageFilEau> { Ouv("R1"), Ouv("R2") },
                new List<CanalFilEau>
                {
                    Can("c1", "R1", "R2", 10, 2, 200, 200),
                    Can("c2", "R2", "R1", 10, 2, 200, 200)
                });
            Banc.Verifie("boucle : aucune profondeur calculee", boucle.Profondeurs.Count, 0);
            Banc.Verifie("boucle : signalee", boucle.Avertissements.Count, 1);

            // Une canalisation vers un ouvrage inconnu est ignoree, et c'est dit.
            ResultatFilEau inconnu = FilEauRules.Calculer(
                new List<OuvrageFilEau> { Ouv("R1"), Ouv("R2") },
                new List<CanalFilEau>
                {
                    Can("c1", "R1", "R2", 10, 2, 200, 200),
                    Can("c2", "R2", "R99", 10, 2, 200, 200)
                });
            Banc.Verifie("bout inconnu : le reste est calcule",
                inconnu.Profondeurs["R2"].Valeur, 1.00);
            Banc.Verifie("bout inconnu : signale", inconnu.Avertissements.Count, 1);
            Banc.Verifie("bout inconnu : R99 absent",
                inconnu.Profondeurs.ContainsKey("R99"), false);

            // Une longueur negative n'est pas calculable, et c'est dit.
            ResultatFilEau neg = FilEauRules.Calculer(
                new List<OuvrageFilEau> { Ouv("R1"), Ouv("R2") },
                new List<CanalFilEau> { Can("c1", "R1", "R2", -5, 2, 200, 200) });
            Banc.Verifie("longueur negative : R2 non calculee",
                neg.Profondeurs.ContainsKey("R2"), false);
            Banc.Verifie("longueur negative : signalee", neg.Avertissements.Count, 1);

            // Le repere est insensible a la casse : « r1 » et « R1 » sont le meme regard.
            ResultatFilEau casse = FilEauRules.Calculer(
                new List<OuvrageFilEau> { Ouv("R1"), Ouv("R2") },
                new List<CanalFilEau> { Can("c1", "r1", "r2", 10, 2, 200, 200) });
            Banc.Verifie("casse du repere ignoree", casse.Profondeurs["R2"].Valeur, 1.00);
        }

        private static void Refus()
        {
            Banc.Groupe("FilEauRules — refus");

            Banc.Verifie("profondeur amont inconnue -> NaN",
                double.IsNaN(FilEauRules.ProfondeurAval(double.NaN, 10, 2, 0, 0)), true);
            Banc.Verifie("longueur absente -> NaN",
                double.IsNaN(FilEauRules.ProfondeurAval(1, double.NaN, 2, 0, 0)), true);
            Banc.Verifie("longueur negative -> NaN",
                double.IsNaN(FilEauRules.ProfondeurAval(1, -1, 2, 0, 0)), true);

            Banc.Verifie("ouvrages null -> vide",
                FilEauRules.Calculer(null, new List<CanalFilEau>()).Profondeurs.Count, 0);
            Banc.Verifie("canalisations null -> vide",
                FilEauRules.Calculer(new List<OuvrageFilEau>(), null).Profondeurs.Count, 0);
            Banc.Verifie("tout vide -> vide",
                FilEauRules.Calculer(new List<OuvrageFilEau>(), new List<CanalFilEau>())
                    .Profondeurs.Count, 0);

            // Un ouvrage sans repere n'a pas d'identite dans le reseau.
            Banc.Verifie("ouvrage sans repere ignore",
                FilEauRules.Calculer(new List<OuvrageFilEau> { Ouv("") },
                                     new List<CanalFilEau>()).Profondeurs.Count, 0);
        }

        private static void Format()
        {
            Banc.Groupe("FilEauRules.Texte — ce qui s'ecrit dans FILEAUREGARD");

            // Le MEME format que le reste du depot : « Fe : 0.85 », deux decimales, point
            // decimal. Un seul endroit decide du format du gabarit.
            Banc.Verifie("0,85 -> Fe : 0.85", FilEauRules.Texte(0.85), "Fe : 0.85");
            Banc.Verifie("1,2 -> deux decimales", FilEauRules.Texte(1.2), "Fe : 1.20");
            Banc.Verifie("1,205 arrondi", FilEauRules.Texte(1.205), "Fe : 1.21");
            Banc.Verifie("entier", FilEauRules.Texte(2), "Fe : 2.00");
            Banc.Verifie("NaN -> rien", FilEauRules.Texte(double.NaN), null);

            // Et c'est bien la forme que relit la chaine `profondeurs.py`.
            Banc.Verifie("meme format que RegardRules",
                FilEauRules.Texte(0.85), RegardRules.FormatFilEau("0.85"));
        }
    }
}
