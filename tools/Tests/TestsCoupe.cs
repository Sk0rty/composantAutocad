using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// Profil en long (« coupe verticale ») : cheminement dans le reseau, metrages
    /// cumules, cotes et graduation. Port de `arod-coupe-verticale.js`.
    /// </summary>
    internal static class TestsCoupe
    {
        internal static void Tout()
        {
            Cheminement();
            LimiteProp();
            Cotes();
            Graduation();
            Construction();
            PentesReelles();
        }

        private static OuvrageFilEau Ouv(string id) { return new OuvrageFilEau { Id = id }; }

        private static CanalFilEau Can(string id, string a, string b, double L)
        {
            return new CanalFilEau { Id = id, AmontId = a, AvalId = b, Longueur = L };
        }

        private static void Cheminement()
        {
            Banc.Groupe("FilEauRules.CheminEntre — l'ordre vient du RESEAU");

            // R1 -> R2 -> R3 -> R4, et une branche laterale R9 -> R2.
            List<OuvrageFilEau> o = new List<OuvrageFilEau>
                { Ouv("R1"), Ouv("R2"), Ouv("R3"), Ouv("R4"), Ouv("R9") };
            List<CanalFilEau> c = new List<CanalFilEau>
            {
                Can("a", "R1", "R2", 10),
                Can("b", "R2", "R3", 20),
                Can("c", "R3", "R4", 30),
                Can("lat", "R9", "R2", 15)
            };

            List<FilEauRules.Etape> ch = FilEauRules.CheminEntre(o, c, "R1", "R4");
            Banc.Verifie("R1 -> R4 : quatre etapes", ch.Count, 4);
            Banc.Verifie("  etape 1", ch[0].OuvrageId, "R1");
            Banc.Verifie("  etape 2", ch[1].OuvrageId, "R2");
            Banc.Verifie("  etape 3", ch[2].OuvrageId, "R3");
            Banc.Verifie("  etape 4", ch[3].OuvrageId, "R4");
            Banc.Verifie("  la derniere ne va nulle part", ch[3].Vers, null);
            Banc.Verifie("  le 1er troncon est le bon", ch[0].Vers.Id, "a");
            Banc.Verifie("  longueur du 2e troncon", ch[1].Vers.Longueur, 20.0);

            // Depuis la branche laterale : le chemin passe par R2.
            List<FilEauRules.Etape> lat = FilEauRules.CheminEntre(o, c, "R9", "R3");
            Banc.Verifie("R9 -> R3 : trois etapes", lat.Count, 3);
            Banc.Verifie("  par R2", lat[1].OuvrageId, "R2");

            // Un seul ouvrage : le chemin existe et ne contient que lui.
            Banc.Verifie("R1 -> R1 : une etape",
                FilEauRules.CheminEntre(o, c, "R1", "R1").Count, 1);

            // A CONTRE-COURANT : il n'y a pas de chemin. Le sens des canalisations
            // compte, et c'est une information utile.
            Banc.Verifie("R4 -> R1 : aucun chemin",
                FilEauRules.CheminEntre(o, c, "R4", "R1"), null);
            // Deux branches qui ne se rejoignent pas en aval.
            Banc.Verifie("R1 -> R9 : aucun chemin",
                FilEauRules.CheminEntre(o, c, "R1", "R9"), null);

            // Ouvrage inconnu.
            Banc.Verifie("amont inconnu -> null",
                FilEauRules.CheminEntre(o, c, "R99", "R4"), null);
            Banc.Verifie("aval inconnu -> null",
                FilEauRules.CheminEntre(o, c, "R1", "R99"), null);
            Banc.Verifie("casse ignoree",
                FilEauRules.CheminEntre(o, c, "r1", "r4").Count, 4);

            Banc.Verifie("ouvrages null -> null", FilEauRules.CheminEntre(null, c, "R1", "R4"), null);
            Banc.Verifie("repere vide -> null", FilEauRules.CheminEntre(o, c, "", "R4"), null);

            // Le parcours en largeur rend le chemin du MOINS de troncons : avec un
            // raccourci R1 -> R4, c'est lui qui gagne.
            List<CanalFilEau> avecRaccourci = new List<CanalFilEau>(c)
                { Can("court", "R1", "R4", 100) };
            List<FilEauRules.Etape> r = FilEauRules.CheminEntre(o, avecRaccourci, "R1", "R4");
            Banc.Verifie("raccourci : deux etapes", r.Count, 2);
            Banc.Verifie("  et c'est le raccourci", r[0].Vers.Id, "court");
        }

        private static void LimiteProp()
        {
            Banc.Groupe("CoupeRules.EstLimiteProp — le regard de limite de propriete");

            // Prescrit par le fascicule 70 : le profil doit le signaler a part, parce
            // qu'il marque la limite de responsabilite.
            Banc.Verifie("type RLP", CoupeRules.EstLimiteProp("RLP", "R3"), true);
            Banc.Verifie("type BPE", CoupeRules.EstLimiteProp("bpe", "R3"), true);
            Banc.Verifie("type limiteProp", CoupeRules.EstLimiteProp("limiteProp", "R3"), true);
            Banc.Verifie("type regard-lp", CoupeRules.EstLimiteProp("regard-lp", "R3"), true);

            Banc.Verifie("nom « limite de propriete »",
                CoupeRules.EstLimiteProp(null, "Regard limite de propriete"), true);
            Banc.Verifie("nom accentue",
                CoupeRules.EstLimiteProp(null, "regard limite de propriété"), true);
            Banc.Verifie("nom commencant par BPE", CoupeRules.EstLimiteProp(null, "BPE 1"), true);

            Banc.Verifie("un regard ordinaire", CoupeRules.EstLimiteProp("regard", "R3"), false);
            Banc.Verifie("BPE au milieu du nom ne compte pas",
                CoupeRules.EstLimiteProp(null, "R3 pres du BPE"), false);
            Banc.Verifie("tout vide", CoupeRules.EstLimiteProp(null, null), false);
        }

        private static void Cotes()
        {
            Banc.Groupe("CoupeRules — cotes et libelles");

            // Le trait d'union, pas le vrai signe moins U+2212 de l'app : le gabarit ne
            // contient aucun caractere au-dessus de U+00FF.
            Banc.Verifie("cote de profondeur", CoupeRules.CoteProfondeur(2.5), "-2.50 m");
            Banc.Verifie("deux decimales", CoupeRules.CoteProfondeur(1.2), "-1.20 m");
            Banc.Verifie("profondeur nulle : rien a coter", CoupeRules.CoteProfondeur(0), null);
            Banc.Verifie("profondeur inconnue : rien",
                CoupeRules.CoteProfondeur(double.NaN), null);

            string cote = CoupeRules.CoteProfondeur(2.5);
            int hors = 0;
            foreach (char ch in cote) if (ch > 0xFF) hors++;
            Banc.Verifie("aucun caractere au-dessus de U+00FF", hors, 0);

            Banc.Verifie("libelle du sol", CoupeRules.LibelleSol(0), "sol (+0.00 m)");
            Banc.Verifie("sol en altitude", CoupeRules.LibelleSol(3), "sol (+3.00 m)");
            Banc.Verifie("sol en negatif", CoupeRules.LibelleSol(-2.5), "sol (-2.50 m)");

            Banc.Verifie("exageration par defaut", CoupeRules.ExagerationDefaut, 2.0);

            // Le calque du profil : la charte n'en a pas de dedie, et A002-LEGENDE est le
            // seul qui porte des diagrammes encadres (releve : 26 lignes, 29 polylignes,
            // 162 MTEXT). Il doit bien faire partie des 27 du gabarit.
            Banc.Verifie("le calque du profil est du gabarit",
                AutoCADExtensions.Modules.CalquesArod.Existe(
                    AutoCADExtensions.Modules.CalquesArod.Legende), true);
            Banc.Verifie("et c'est bien A002-LEGENDE",
                AutoCADExtensions.Modules.CalquesArod.Legende, "A002-LEGENDE");
        }

        private static void Graduation()
        {
            Banc.Groupe("CoupeRules.PasEchelle — entre 4 et 10 graduations");

            // L'app gradue tous les 10 m en dur : une branche de 12 m n'aurait que deux
            // graduations, une de 400 m en aurait quarante.
            Banc.Verifie("12 m -> pas de 2", CoupeRules.PasEchelle(12), 2.0);
            Banc.Verifie("60 m -> pas de 10", CoupeRules.PasEchelle(60), 10.0);
            Banc.Verifie("400 m -> pas de 50", CoupeRules.PasEchelle(400), 50.0);
            Banc.Verifie("4 m -> pas de 0,5", CoupeRules.PasEchelle(4), 0.5);
            Banc.Verifie("3000 m -> pas de 500", CoupeRules.PasEchelle(3000), 500.0);

            // L'invariant : jamais plus de dix graduations.
            double[] essais = { 1, 3, 7, 12, 25, 48, 95, 180, 350, 900, 2500 };
            for (int i = 0; i < essais.Length; i++)
            {
                double pas = CoupeRules.PasEchelle(essais[i]);
                Banc.Verifie($"{essais[i]} m : au plus dix graduations",
                    essais[i] / pas <= 10.0 + 1e-9, true);
            }

            Banc.Verifie("longueur nulle -> pas de 1", CoupeRules.PasEchelle(0), 1.0);
            Banc.Verifie("longueur negative -> pas de 1", CoupeRules.PasEchelle(-5), 1.0);
        }

        private static void Construction()
        {
            Banc.Groupe("CoupeRules.Construire — metrages cumules");

            // R1 (0,80) --10 m--> R2 (1,00) --20 m--> R3 (1,40)
            List<PointCoupe> pts = new List<PointCoupe>
            {
                new PointCoupe { Repere = "R1", Profondeur = 0.80 },
                new PointCoupe { Repere = "R2", Profondeur = 1.00 },
                new PointCoupe { Repere = "R3", Profondeur = 1.40, LimiteProp = true }
            };
            List<SegmentCoupe> segs = new List<SegmentCoupe>
            {
                new SegmentCoupe { Etiquette = "PVCØ125", Longueur = 10 },
                new SegmentCoupe { Etiquette = "PVCØ160", Longueur = 20 }
            };

            Coupe c = CoupeRules.Construire(pts, segs);
            Banc.Verifie("trois points", c.Points.Count, 3);
            Banc.Verifie("deux troncons", c.Segments.Count, 2);
            Banc.Verifie("R1 au metrage 0", c.Points[0].Chainage, 0.0);
            Banc.Verifie("R2 au metrage 10", c.Points[1].Chainage, 10.0);
            Banc.Verifie("R3 au metrage 30", c.Points[2].Chainage, 30.0);
            Banc.Verifie("longueur totale", c.Longueur, 30.0);
            Banc.Verifie("profondeur maximale", c.ProfondeurMax, 1.40);
            Banc.Verifie("la limite de propriete est conservee", c.Points[2].LimiteProp, true);
            Banc.Verifie("etiquette du 1er troncon", c.Segments[0].Etiquette, "PVCØ125");
            Banc.Verifie("indices du 2e troncon",
                c.Segments[1].IndexAmont + "-" + c.Segments[1].IndexAval, "1-2");

            // Une profondeur inconnue ne compte pas dans le maximum.
            List<PointCoupe> partiel = new List<PointCoupe>
            {
                new PointCoupe { Repere = "R1", Profondeur = 0.80 },
                new PointCoupe { Repere = "R2" }
            };
            Coupe cp = CoupeRules.Construire(partiel,
                new List<SegmentCoupe> { new SegmentCoupe { Longueur = 10 } });
            Banc.Verifie("profondeur inconnue ignoree dans le max", cp.ProfondeurMax, 0.80);
            Banc.Verifie("et elle reste inconnue", double.IsNaN(cp.Points[1].Profondeur), true);

            // Un profil d'un seul point n'existe pas.
            Banc.Verifie("un seul point -> null",
                CoupeRules.Construire(new List<PointCoupe> { pts[0] }, segs), null);
            Banc.Verifie("aucun point -> null",
                CoupeRules.Construire(new List<PointCoupe>(), segs), null);
            Banc.Verifie("points null -> null", CoupeRules.Construire(null, segs), null);
        }

        private static void PentesReelles()
        {
            Banc.Groupe("CoupeRules.PenteReelle — le controle du profil");

            // La pente REELLEMENT obtenue : 0,80 -> 1,00 sur 10 m = 2 %.
            Banc.Verifie("2 % sur 10 m", CoupeRules.PenteReelle(0.80, 1.00, 10), 2.0);
            Banc.Verifie("1 % sur 20 m", CoupeRules.PenteReelle(1.00, 1.20, 20), 1.0);
            Banc.Verifie("a plat", CoupeRules.PenteReelle(1.00, 1.00, 10), 0.0);

            // Elle peut etre NEGATIVE : un fil d'eau qui remonte, ce qui arrive quand le
            // diametre se reduit (couronnes alignees) ou qu'une profondeur est verrouillee.
            // C'est tout l'interet de la calculer : le profil le MONTRE.
            Banc.Verifie("fil d'eau qui remonte", CoupeRules.PenteReelle(1.00, 0.90, 10), -1.0);

            Banc.Verifie("profondeur manquante -> NaN",
                double.IsNaN(CoupeRules.PenteReelle(double.NaN, 1.0, 10)), true);
            Banc.Verifie("longueur nulle -> NaN",
                double.IsNaN(CoupeRules.PenteReelle(0.8, 1.0, 0)), true);

            // Et le controle qui compte : sur un reseau cale par FILEAU a diametre
            // CONSTANT, la pente reelle doit retomber sur la pente saisie.
            List<OuvrageFilEau> o = new List<OuvrageFilEau>
                { new OuvrageFilEau { Id = "R1" }, new OuvrageFilEau { Id = "R2" } };
            List<CanalFilEau> can = new List<CanalFilEau>
            {
                new CanalFilEau { Id = "c", AmontId = "R1", AvalId = "R2",
                                  Longueur = 25, Pente = 1.5, DiamAmont = 200, DiamAval = 200 }
            };
            ResultatFilEau r = FilEauRules.Calculer(o, can);
            Banc.Verifie("la pente reelle retombe sur la pente saisie",
                CoupeRules.PenteReelle(r.Profondeurs["R1"].Valeur,
                                       r.Profondeurs["R2"].Valeur, 25), 1.5);
        }
    }
}
