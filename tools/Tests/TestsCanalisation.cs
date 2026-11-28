using AutoCADExtensions.Modules.Canalisations;

namespace ArodTests
{
    /// <summary>
    /// Les regles de canalisation. Ce sont celles qui avaient le plus de defauts :
    /// calques inventes, largeur de trait prise pour une section, etiquette absente.
    /// </summary>
    internal static class TestsCanalisation
    {
        internal static void Tout()
        {
            Calques();
            Etiquettes();
            Divers();
        }

        private static void Calques()
        {
            Banc.Groupe("CanalisationRules.Calque — les 8 calques A5x0 du gabarit");

            Banc.Verifie("EU enterre",   CanalisationRules.Calque("EU", Situation.Enterree),  "A510-CANA EU ENT");
            Banc.Verifie("EU elevation", CanalisationRules.Calque("EU", Situation.Elevation), "A520-CANA EU ELEV");
            Banc.Verifie("EP enterre",   CanalisationRules.Calque("EP", Situation.Enterree),  "A530-CANA EP ENT");
            Banc.Verifie("EP elevation", CanalisationRules.Calque("EP", Situation.Elevation), "A540-CANA EP ELEV");
            Banc.Verifie("unitaire enterre",   CanalisationRules.Calque("Unitaire", Situation.Enterree),  "A550-CANA UNITAIRE ENT");
            Banc.Verifie("unitaire elevation", CanalisationRules.Calque("Unitaire", Situation.Elevation), "A560-CANA UNITAIRE ELEV");

            // Le trace suppose n'a pas de calque par effluent : les deux calques A570/A580
            // sont generiques. L'effluent doit donc etre IGNORE, et c'est le piege a tenir.
            Banc.Verifie("suppose enterre, effluent ignore",
                CanalisationRules.Calque("EP", Situation.SupposeeEnterree), "A570-CANA ENT SUPPOSE");
            Banc.Verifie("suppose elevation, effluent ignore",
                CanalisationRules.Calque("EU", Situation.SupposeeElevation), "A580-CANA ELEV SUPPOSE");

            Banc.Groupe("CanalisationRules.Calque — formes longues et repli");
            Banc.Verifie("eaux pluviales",  CanalisationRules.Calque("eaux pluviales", Situation.Enterree),  "A530-CANA EP ENT");
            Banc.Verifie("eaux usees",      CanalisationRules.Calque("eaux usees", Situation.Elevation),     "A520-CANA EU ELEV");
            Banc.Verifie("eaux usées (accent)", CanalisationRules.Calque("eaux usées", Situation.Enterree),  "A510-CANA EU ENT");
            Banc.Verifie("inconnu -> unitaire", CanalisationRules.Calque("", Situation.Enterree),            "A550-CANA UNITAIRE ENT");
            Banc.Verifie("null -> unitaire",    CanalisationRules.Calque(null, Situation.Elevation),         "A560-CANA UNITAIRE ELEV");

            Banc.Groupe("CanalisationRules.Calque(PipeType) — plus aucun calque invente");
            Banc.Verifie("EauxUsees enterre",
                CanalisationRules.Calque(PipeType.EauxUsees, Situation.Enterree), "A510-CANA EU ENT");
            Banc.Verifie("EauxPluviales elevation",
                CanalisationRules.Calque(PipeType.EauxPluviales, Situation.Elevation), "A540-CANA EP ELEV");
            // L'eau potable n'a pas de calque dans la serie assainissement : repli unitaire.
            Banc.Verifie("EauPotable -> unitaire",
                CanalisationRules.Calque(PipeType.EauPotable, Situation.Enterree), "A550-CANA UNITAIRE ENT");
            Banc.Verifie("Reseau -> unitaire",
                CanalisationRules.Calque(PipeType.Reseau, Situation.Elevation), "A560-CANA UNITAIRE ELEV");
            Banc.Verifie("EffluentDe(EauxUsees)", CanalisationRules.EffluentDe(PipeType.EauxUsees), "EU");
            Banc.Verifie("EffluentDe(EauPotable) -> unitaire",
                CanalisationRules.EffluentDe(PipeType.EauPotable), "Unitaire");
        }

        private static void Etiquettes()
        {
            Banc.Groupe("CanalisationRules — etiquette de la fleche (DBText, %%C)");

            // La valeur par defaut de l'ATTDEF du gabarit est « F%%C100 » : c'est le
            // format a reproduire exactement. %%C est le code DBText du Ø.
            Banc.Verifie("fonte 100",  CanalisationRules.EtiquetteAttribut("F", 100),    "F%%C100");
            Banc.Verifie("PVC 125",    CanalisationRules.EtiquetteAttribut("PVC", 125),  "PVC%%C125");
            Banc.Verifie("gres 150",   CanalisationRules.EtiquetteAttribut("G", 150),    "G%%C150");
            Banc.Verifie("cuivre 32,5",CanalisationRules.EtiquetteAttribut("Cu", 32.5),  "Cu%%C32.5");
            Banc.Verifie("code espace", CanalisationRules.EtiquetteAttribut("  F  ", 75),"F%%C75");

            Banc.Groupe("CanalisationRules.Etiquette — MTEXT et messages, Ø LITTERAL");
            // Le gabarit ne contient AUCUN « \U+00D8 » : ses etiquettes portent le
            // caractere Ø. Une seule etiquette texte, donc, pour le MTEXT et l'ecran.
            Banc.Verifie("fonte 100", CanalisationRules.Etiquette("F", 100),   "F\u00d8100");
            Banc.Verifie("PVC 315",   CanalisationRules.Etiquette("PVC", 315), "PVC\u00d8315");
            Banc.Verifie("pas d'echappement",
                CanalisationRules.Etiquette("F", 100).Contains("U+00D8"), false);
            // Et la MEME convention que COLONNE, qui annote les memes plans.
            Banc.Verifie("meme Ø que ColonneRules",
                CanalisationRules.Etiquette("F", 125),
                AutoCADExtensions.Modules.Assainissement.ColonneRules.Etiquette("F", 125, null));

            Banc.Groupe("CanalisationRules.FormatDiametre");
            Banc.Verifie("entier",        CanalisationRules.FormatDiametre(100),   "100");
            Banc.Verifie("une decimale",  CanalisationRules.FormatDiametre(32.5),  "32.5");
            Banc.Verifie("deux decimales",CanalisationRules.FormatDiametre(63.25),  "63.25");
            // Separateur INVARIANT : une virgule rendrait l'etiquette illisible pour la
            // chaine de relecture (profondeurs.py lit des points).
            Banc.Verifie("pas de virgule decimale",
                CanalisationRules.FormatDiametre(110.5).Contains(","), false);
        }

        private static void Divers()
        {
            Banc.Groupe("CanalisationRules — largeur de trait");
            // 0,03 releve sur TOUTES les LWPOLYLINE des calques A5x0 du gabarit. Le code
            // ecrivait diametre/1000, soit 0,11 pour un DN 110 : presque 4x trop epais.
            Banc.Verifie("largeur de charte", CanalisationRules.LargeurTrait, 0.03);
            Banc.Verifie("independante du diametre",
                CanalisationRules.LargeurTrait == 110 / 1000.0, false);

            Banc.Groupe("CanalisationRules.SegmentLePlusLong — ou poser la fleche");
            Banc.Verifie("un seul segment", CanalisationRules.SegmentLePlusLong(new double[] { 5 }), 0);
            Banc.Verifie("le dernier",      CanalisationRules.SegmentLePlusLong(new double[] { 1, 2, 9 }), 2);
            Banc.Verifie("le premier",      CanalisationRules.SegmentLePlusLong(new double[] { 9, 2, 1 }), 0);
            Banc.Verifie("au milieu",       CanalisationRules.SegmentLePlusLong(new double[] { 1, 9, 2 }), 1);
            // Ex aequo : le premier gagne, pour que la fleche ne saute pas d'un segment a
            // l'autre entre deux executions sur le meme trace.
            Banc.Verifie("ex aequo -> le premier", CanalisationRules.SegmentLePlusLong(new double[] { 4, 4 }), 0);
            Banc.Verifie("liste vide",  CanalisationRules.SegmentLePlusLong(new double[0]), -1);
            Banc.Verifie("null",        CanalisationRules.SegmentLePlusLong(null), -1);

            Banc.Groupe("CanalisationRules.Materiaux — codes du referentiel maison");
            Banc.Verifie("nombre de codes proposes", CanalisationRules.Materiaux.Count, 9);
            Banc.Verifie("le premier est la fonte",  CanalisationRules.Materiaux[0].Key, "F");
        }
    }
}
