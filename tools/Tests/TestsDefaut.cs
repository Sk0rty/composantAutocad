using System;
using AutoCADExtensions.Modules;

namespace ArodTests
{
    /// <summary>
    /// Defauts (observations) : le vocabulaire controle, l'etiquette, et le reperage
    /// par metrage le long d'une canalisation.
    /// </summary>
    internal static class TestsDefaut
    {
        internal static void Tout()
        {
            Vocabulaire();
            Etiquettes();
            Metrage();
        }

        private static void Vocabulaire()
        {
            Banc.Groupe("DefautRules.Catalogue — le vocabulaire controle, pas un invente");

            // Treize libelles, exactement ceux des trames Word de reference.
            Banc.Verifie("13 defauts", DefautRules.Catalogue.Count, 13);
            Banc.Verifie("3 familles", DefautRules.Familles.Count, 3);
            Banc.Verifie("hauteur de texte des observations", DefautRules.HauteurTexte, 0.12);

            // Les libelles s'ecrivent AVEC leurs accents : c'est ce que la chaine de
            // redaction attend.
            Banc.Verifie("fissures",   DefautRules.LibelleDe("Fissures"), "fissures");
            Banc.Verifie("depot dur",  DefautRules.LibelleDe("DepotDur"), "dépôt dur incrusté");
            Banc.Verifie("retention",  DefautRules.LibelleDe("Retention"), "rétention d'effluents");
            Banc.Verifie("te fuyard",  DefautRules.LibelleDe("TeFuyard"), "té de visite fuyard");
            Banc.Verifie("emboitement",DefautRules.LibelleDe("Emboitement"), "emboîtement incomplet");
            Banc.Verifie("absence de regard",
                DefautRules.LibelleDe("AbsenceRegard"), "absence de regard de limite de propriété");
            Banc.Verifie("famille structurelle",
                DefautRules.LibelleDe("Structurel"), "de type structurel");
            Banc.Verifie("insensible a la casse", DefautRules.LibelleDe("fissures"), "fissures");
            Banc.Verifie("hors catalogue -> null", DefautRules.LibelleDe("Bidon"), null);
            Banc.Verifie("null -> null", DefautRules.LibelleDe(null), null);

            // Les mots-cles doivent etre TAPABLES dans une invite AutoCAD : ni espace,
            // ni accent. Un mot-cle avec un espace est refuse par AutoCAD a l'execution,
            // et on ne s'en apercevrait qu'en lancant la commande.
            foreach (Defaut d in DefautRules.Catalogue)
            {
                Banc.Verifie($"« {d.MotCle} » sans espace", d.MotCle.Contains(" "), false);
                bool ascii = true;
                foreach (char c in d.MotCle) if (c > 127) ascii = false;
                Banc.Verifie($"« {d.MotCle} » sans accent", ascii, true);
            }
            // Et distincts entre eux, sinon AutoCAD ne sait pas lequel l'utilisateur veut.
            System.Collections.Generic.HashSet<string> vus =
                new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
            bool tousDistincts = true;
            foreach (Defaut d in DefautRules.Catalogue) if (!vus.Add(d.MotCle)) tousDistincts = false;
            Banc.Verifie("mots-cles tous distincts", tousDistincts, true);
        }

        private static void Etiquettes()
        {
            Banc.Groupe("DefautRules.Etiquette — un defaut par ligne");

            Banc.Verifie("un seul defaut",
                DefautRules.Etiquette(new[] { "fissures" }), "fissures");
            // Plusieurs defauts d'un coup : c'est le cas demande, et ils s'empilent avec
            // le saut de paragraphe MTEXT que le gabarit utilise deja.
            Banc.Verifie("trois defauts",
                DefautRules.Etiquette(new[] { "fissures", "casse", "corrosion" }),
                "fissures\\Pcasse\\Pcorrosion");
            Banc.Verifie("lignes vides ecartees",
                DefautRules.Etiquette(new[] { "fissures", "", "  ", "casse" }), "fissures\\Pcasse");
            Banc.Verifie("espaces rognes",
                DefautRules.Etiquette(new[] { "  fissures  " }), "fissures");

            Banc.Groupe("DefautRules.Etiquette — severite et famille");
            Banc.Verifie("severite 3",
                DefautRules.Etiquette(new[] { "fissures" }, 3), "fissures (3/5)");
            Banc.Verifie("severite sur chaque ligne",
                DefautRules.Etiquette(new[] { "fissures", "casse" }, 4),
                "fissures (4/5)\\Pcasse (4/5)");
            // Hors de 1..5 : ignoree plutot que recopiee fausse.
            Banc.Verifie("severite 0 ignoree",
                DefautRules.Etiquette(new[] { "fissures" }, 0), "fissures");
            Banc.Verifie("severite 6 ignoree",
                DefautRules.Etiquette(new[] { "fissures" }, 6), "fissures");
            Banc.Verifie("severite negative ignoree",
                DefautRules.Etiquette(new[] { "fissures" }, -2), "fissures");
            Banc.Verifie("famille en derniere ligne",
                DefautRules.Etiquette(new[] { "casse" }, 0, "de type structurel"),
                "casse\\Pde type structurel");
            Banc.Verifie("famille vide ignoree",
                DefautRules.Etiquette(new[] { "casse" }, 0, "   "), "casse");

            Banc.Groupe("DefautRules.Etiquette — rien a ecrire");
            Banc.Verifie("liste vide -> null", DefautRules.Etiquette(new string[0]), null);
            Banc.Verifie("null -> null", DefautRules.Etiquette(null), null);
            Banc.Verifie("que du vide -> null", DefautRules.Etiquette(new[] { "", "  " }), null);
        }

        private static void Metrage()
        {
            Banc.Groupe("DefautRules.LongueurPolyligne");
            Banc.Verifie("segment droit", DefautRules.LongueurPolyligne(new double[] { 0, 0, 10, 0 }), 10.0);
            // 3-4-5 : la longueur est DEVELOPPEE, pas a vol d'oiseau.
            Banc.Verifie("coude 3-4-5",
                DefautRules.LongueurPolyligne(new double[] { 0, 0, 3, 0, 3, 4 }), 7.0);
            Banc.Verifie("un seul point", DefautRules.LongueurPolyligne(new double[] { 0, 0 }), 0.0);
            Banc.Verifie("null", DefautRules.LongueurPolyligne(null), 0.0);

            Banc.Groupe("DefautRules.PointADistance — le metrage depuis l'amont");
            double x, y; bool plaf;

            // Un defaut releve a 7 m sur un trace de 10 m.
            Banc.Verifie("7 m sur 10 m droit",
                DefautRules.PointADistance(new double[] { 0, 0, 10, 0 }, 7, out x, out y, out plaf), true);
            Banc.Verifie("  -> position", new double[] { x, y }, new double[] { 7, 0 });
            Banc.Verifie("  -> pas plafonne", plaf, false);

            // Le metrage suit le TRACE : a 5 m d'un coude 3-4-5, on est a 2 m sur la
            // deuxieme branche, pas sur la diagonale.
            DefautRules.PointADistance(new double[] { 0, 0, 3, 0, 3, 4 }, 5, out x, out y, out plaf);
            Banc.Verifie("5 m sur un coude : 2e branche", new double[] { x, y }, new double[] { 3, 2 });

            DefautRules.PointADistance(new double[] { 0, 0, 3, 0, 3, 4 }, 3, out x, out y, out plaf);
            Banc.Verifie("pile au sommet", new double[] { x, y }, new double[] { 3, 0 });

            Banc.Groupe("DefautRules.PointADistance — plafonnement, et il est SIGNALE");
            DefautRules.PointADistance(new double[] { 0, 0, 10, 0 }, 25, out x, out y, out plaf);
            Banc.Verifie("au-dela : ramene au bout", new double[] { x, y }, new double[] { 10, 0 });
            Banc.Verifie("au-dela : plafonne signale", plaf, true);

            DefautRules.PointADistance(new double[] { 0, 0, 10, 0 }, -5, out x, out y, out plaf);
            Banc.Verifie("negatif : ramene au debut", new double[] { x, y }, new double[] { 0, 0 });
            Banc.Verifie("negatif : plafonne signale", plaf, true);

            // Pile a la longueur totale : ce n'est PAS un plafonnement.
            DefautRules.PointADistance(new double[] { 0, 0, 10, 0 }, 10, out x, out y, out plaf);
            Banc.Verifie("pile au bout : pas plafonne", plaf, false);
            DefautRules.PointADistance(new double[] { 0, 0, 10, 0 }, 0, out x, out y, out plaf);
            Banc.Verifie("pile au debut : pas plafonne", plaf, false);

            Banc.Groupe("DefautRules.PointADistance — refus");
            Banc.Verifie("un seul point",
                DefautRules.PointADistance(new double[] { 0, 0 }, 1, out x, out y, out plaf), false);
            Banc.Verifie("polyligne degeneree",
                DefautRules.PointADistance(new double[] { 3, 3, 3, 3 }, 1, out x, out y, out plaf), false);
            Banc.Verifie("null",
                DefautRules.PointADistance(null, 1, out x, out y, out plaf), false);
        }
    }
}
