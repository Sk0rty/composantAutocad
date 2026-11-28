using System;
using System.Collections.Generic;
using System.Globalization;

namespace AutoCADExtensions.Modules.Canalisations
{
    /// <summary>Où passe la canalisation : c'est ça qui choisit le calque.</summary>
    public enum Situation
    {
        /// <summary>Enterrée (calques `A5x0 ... ENT`, trait interrompu dans le gabarit).</summary>
        Enterree,
        /// <summary>En élévation (calques `A5x0 ... ELEV`, trait continu).</summary>
        Elevation,
        /// <summary>Tracé supposé, enterré (`A570-CANA ENT SUPPOSE`).</summary>
        SupposeeEnterree,
        /// <summary>Tracé supposé, en élévation (`A580-CANA ELEV SUPPOSE`).</summary>
        SupposeeElevation
    }

    /// <summary>
    /// Nature de l'effluent transporté. Déclaré ici, dans la couche PURE, et non à côté
    /// de la configuration de dessin : c'est une donnée métier, et le banc de test doit
    /// pouvoir la compiler sans les assemblies AutoCAD.
    /// </summary>
    public enum PipeType
    {
        /// <summary>Eaux pluviales (EP).</summary>
        EauxPluviales,
        /// <summary>Eaux usées (EU).</summary>
        EauxUsees,
        /// <summary>Eau potable — pas de calque dédié dans la série assainissement.</summary>
        EauPotable,
        /// <summary>Réseau général, traité en unitaire.</summary>
        Reseau
    }

    /// <summary>
    /// Règles de plan PURES des canalisations — aucun type AutoCAD, donc relisibles et
    /// vérifiables sans ouvrir le logiciel (c'est la convention du dépôt : les décisions
    /// d'un côté, le dialogue et le dessin de l'autre).
    /// </summary>
    public static class CanalisationRules
    {
        /// <summary>
        /// Largeur de trait d'une canalisation sur le plan : **0,03 unité, quel que soit
        /// le diamètre**.
        ///
        /// Relevé dans le gabarit réel (`app/ui-v2/data/_trame-arod-extrait.dxf`) : les
        /// LWPOLYLINE des calques `A510/A520/A540/A560/A580` portent toutes un code 43
        /// (largeur constante) à **0.03**. C'est une largeur de CHARTE, pas une section :
        /// le diamètre, lui, part dans l'étiquette. Le code écrivait `diamètre / 1000`,
        /// soit 0,11 pour un DN 110 — presque quatre fois trop épais.
        /// </summary>
        public const double LargeurTrait = 0.03;

        /// <summary>
        /// Codes matériau proposés, et leur libellé. Ce sont les codes AROD qui préfixent
        /// l'étiquette de plan (`FØ125`, `GØ150`), repris du référentiel maison
        /// `data/diametres_canalisations.md` — on ne les invente pas ici.
        /// Un code absent de cette liste reste saisissable à la main.
        /// </summary>
        public static readonly IList<KeyValuePair<string, string>> Materiaux =
            new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("F",   "fonte de bâtiment (NF EN 877)"),
                new KeyValuePair<string, string>("FD",  "fonte ductile réseau (NF EN 598)"),
                new KeyValuePair<string, string>("PVC", "PVC évacuation (NF EN 1329-1)"),
                new KeyValuePair<string, string>("G",   "grès vitrifié (NF EN 295-1)"),
                new KeyValuePair<string, string>("Cu",  "cuivre (NF EN 1057)"),
                new KeyValuePair<string, string>("Pb",  "plomb (sans série en vigueur)"),
                new KeyValuePair<string, string>("Zn",  "zinc, descente EP (NF EN 612)"),
                new KeyValuePair<string, string>("A",   "acier galvanisé (NF EN 1123)"),
                new KeyValuePair<string, string>("PP",  "polypropylène (NF EN 1451-1)")
            }.AsReadOnly();

        /// <summary>
        /// Calque selon l'effluent et la situation.
        ///
        /// Les huit calques `A5x0` du gabarit vont par paires enterré / élévation, plus
        /// deux calques de tracé SUPPOSÉ qui ne distinguent pas l'effluent — c'est la
        /// raison pour laquelle `effluent` est ignoré dans ce cas, et non un oubli.
        ///
        /// Effluent inconnu ⇒ unitaire, comme le générateur maison
        /// (`skills/arod-plan-genere/scripts/genere_plan.py`, `choisir_calque`) : c'est le
        /// repli qui n'affirme rien de faux sur la séparation des eaux.
        /// </summary>
        public static string Calque(string effluent, Situation situation)
        {
            if (situation == Situation.SupposeeEnterree) return Modules.CalquesArod.CanaEntSuppose;
            if (situation == Situation.SupposeeElevation) return Modules.CalquesArod.CanaElevSuppose;

            bool enterree = situation == Situation.Enterree;
            string e = (effluent ?? "").Trim().ToUpperInvariant();

            if (e.StartsWith("EP", StringComparison.Ordinal) || e.Contains("PLUVIAL"))
                return enterree ? Modules.CalquesArod.CanaEpEnt : Modules.CalquesArod.CanaEpElev;

            if (e.StartsWith("EU", StringComparison.Ordinal) || e.Contains("USEE") || e.Contains("USÉE"))
                return enterree ? Modules.CalquesArod.CanaEuEnt : Modules.CalquesArod.CanaEuElev;

            return enterree ? Modules.CalquesArod.CanaUnitaireEnt : Modules.CalquesArod.CanaUnitaireElev;
        }

        /// <summary>Code d'effluent correspondant à un <see cref="PipeType"/>.</summary>
        public static string EffluentDe(PipeType pipeType)
        {
            switch (pipeType)
            {
                case PipeType.EauxPluviales: return "EP";
                case PipeType.EauxUsees:     return "EU";
                default:                     return "Unitaire";
            }
        }

        /// <summary>Calque pour un <see cref="PipeType"/> et une situation.</summary>
        public static string Calque(PipeType pipeType, Situation situation)
        {
            return Calque(EffluentDe(pipeType), situation);
        }

        /// <summary>
        /// Étiquette de la flèche, au format de l'ATTDEF du gabarit : `F%%C100`.
        ///
        /// `%%C` est le code de contrôle DBText qui rend un Ø — c'est la valeur par défaut
        /// relevée dans l'ATTDEF `CANA` du bloc « Flèche canalisation ». Un attribut est
        /// un DBText : il veut `%%C`, pas `\U+00D8` (qui, lui, est la forme MTEXT).
        /// Confondre les deux affiche le code au lieu du symbole.
        /// </summary>
        public static string EtiquetteAttribut(string codeMateriau, double diametreMm)
        {
            return (codeMateriau ?? "").Trim() + "%%C" + FormatDiametre(diametreMm);
        }

        /// <summary>
        /// Même étiquette pour un MTEXT ou pour un message : `FØ100`, avec le Ø en
        /// CARACTÈRE, pas en échappement.
        ///
        /// Vérifié dans le gabarit : il ne contient AUCUN échappement `\U+00D8` — ses
        /// étiquettes portent le caractère Ø directement, et c'est aussi ce que fait
        /// `ColonneRules.Etiquette`. Une première version d'ici émettait l'échappement :
        /// deux façons d'écrire le même symbole dans le même module, donc une divergence
        /// qui finit par se voir sur un plan. Le banc de test l'a attrapée.
        /// </summary>
        public static string Etiquette(string codeMateriau, double diametreMm)
        {
            return (codeMateriau ?? "").Trim()
                 + Modules.Assainissement.ColonneRules.Diam
                 + FormatDiametre(diametreMm);
        }

        /// <summary>
        /// Diamètre sans décimale inutile : 100 → « 100 », 32,5 → « 32.5 ». Le séparateur
        /// est le point, invariant : une virgule décimale dans un attribut de plan serait
        /// illisible pour la chaîne de relecture.
        /// </summary>
        public static string FormatDiametre(double diametreMm)
        {
            return diametreMm.ToString("0.##", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Où poser la flèche sur un tracé : au MILIEU DU PLUS LONG SEGMENT, et orientée
        /// selon lui. Au milieu d'un segment court, l'étiquette sort du trait et chevauche
        /// les voisins ; le plus long segment est le seul choix qui tienne sans réglage.
        /// Retourne l'index du segment (0 = premier) et la position 0..1 sur ce segment.
        /// Moins de deux points ⇒ -1.
        /// </summary>
        public static int SegmentLePlusLong(IList<double> longueurs)
        {
            if (longueurs == null || longueurs.Count == 0) return -1;
            int best = 0;
            for (int i = 1; i < longueurs.Count; i++)
            {
                if (longueurs[i] > longueurs[best]) best = i;
            }
            return best;
        }
    }
}
