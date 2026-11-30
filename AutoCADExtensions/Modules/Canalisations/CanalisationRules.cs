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
        /// l'étiquette de plan (`FØ125`, `GØ150`) — on ne les invente pas ici.
        /// Un code absent de cette liste reste saisissable à la main.
        ///
        /// **Référence corrigée.** Ce commentaire citait `data/diametres_canalisations.md`.
        /// Ce fichier **n'existe pas** dans le dépôt de l'app : vérifié, aucun fichier de
        /// ce nom, et aucun autre ne s'y réfère. Le référentiel réel est
        /// `skills/arod-pieces/references/bibliotheque_produits.json`, qui porte les codes,
        /// les normes, les séries de DN et leurs sources — voir
        /// <see cref="DiametresRules"/>.
        ///
        /// **Trois citations corrigées d'après elle**, et deux mises à nu :
        /// le PP est sous `NF EN 1852-1`, pas `NF EN 1451-1` ; le cuivre et l'acier n'ont
        /// aucune norme à citer dans le référentiel, et le dire vaut mieux que d'en
        /// nommer une qu'il ne porte pas.
        /// </summary>
        public static readonly IList<KeyValuePair<string, string>> Materiaux =
            new List<KeyValuePair<string, string>>
            {
                new KeyValuePair<string, string>("F",   "fonte de bâtiment (NF EN 877)"),
                new KeyValuePair<string, string>("FD",  "fonte ductile réseau (NF EN 598)"),
                new KeyValuePair<string, string>("PVC", "PVC évacuation (NF EN 1329-1)"),
                new KeyValuePair<string, string>("G",   "grès vitrifié (NF EN 295-1)"),
                // La bibliothèque de pièces porte le cuivre avec « norme : — » et pour
                // seule source la légende du gabarit. `NF EN 1057` existe bel et bien,
                // mais le référentiel de la maison ne la cite pas pour ce matériau : on
                // ne lui en attribue donc pas une.
                new KeyValuePair<string, string>("Cu",  "cuivre (norme non citée au référentiel)"),
                new KeyValuePair<string, string>("Pb",  "plomb (sans série en vigueur)"),
                new KeyValuePair<string, string>("Zn",  "zinc, descente EP (NF EN 612)"),
                // L'acier ne figure PAS parmi les 17 codes matériau de la bibliothèque.
                // Il reste proposé — on en rencontre — mais sans norme inventée.
                new KeyValuePair<string, string>("A",   "acier (hors référentiel AROD)"),
                // `NF EN 1852-1` et non `NF EN 1451-1` : c'est la norme que la
                // bibliothèque cite, avec sa série de DN et sa source (PP MASTER). Elle
                // note aussi le PP comme le « matériau imposé AROD » pour l'enterré
                // gravitaire.
                new KeyValuePair<string, string>("PP",  "polypropylène enterré (NF EN 1852-1)")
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

        // ═════════════════════════════════════════════════════════════════════════
        // Changement de diamètre ou de matériau EN COURS DE ROUTE
        //
        // Le modèle de l'app : une canalisation porte des « assocs », une par portion
        // homogène, chacune avec son matériau et son diamètre (`arod-cana-assocs.js`).
        // Changer en cours de route, c'est ouvrir une assoc de plus.
        //
        // Ici chaque portion devient une POLYLIGNE à part, avec ses propres XData, sa
        // flèche et son étiquette — c'est ainsi que le changement se lit sur le plan :
        // par deux étiquettes qui diffèrent. Le gabarit ne contient AUCUNE annotation de
        // changement ; voir `Changements` pour ce qu'on en fait.
        // ═════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Un changement demandé en cours de tracé, qui prend effet à partir du segment
        /// <see cref="SegIndex"/> et vaut pour tous les suivants.
        /// </summary>
        public sealed class ChangementCana
        {
            /// <summary>Premier segment concerné (0 = le premier du tracé).</summary>
            public int SegIndex;
            /// <summary>Nouveau diamètre en mm ; 0 ou négatif = inchangé.</summary>
            public double DiametreMm;
            /// <summary>Nouveau code matériau ; null ou vide = inchangé.</summary>
            public string Materiau;
            /// <summary>Nouvelle pente (% descendants) ; NaN = inchangée.</summary>
            public double Pente = double.NaN;
            /// <summary>
            /// Nouvelle situation — enterrée, en élévation, supposée — ou **null** quand
            /// le tracé la garde. Elle ne change pas une étiquette : elle change le
            /// CALQUE, donc elle coupe forcément la portion, comme un diamètre.
            /// </summary>
            public Situation? NouvelleSituation;
        }

        /// <summary>
        /// Un changement de SITUATION prend-il effet à ce segment ? C'est une frontière
        /// de portion au même titre qu'un diamètre : le calque en dépend.
        /// </summary>
        public static bool ChangeDeSituation(IList<ChangementCana> changements, int seg)
        {
            if (changements == null) return false;
            foreach (ChangementCana c in changements)
            {
                if (c != null && c.NouvelleSituation != null && c.SegIndex == seg)
                    return true;
            }
            return false;
        }

        /// <summary>Une portion homogène : un diamètre, un matériau, une étiquette.</summary>
        public sealed class TronconCana
        {
            /// <summary>Sommets en coordonnées plates (x, y, x, y…).</summary>
            public double[] Pts;
            /// <summary>Un bulge par segment, ou null si tout est droit.</summary>
            public double[] Bulges;
            public double DiametreMm;
            public string Materiau;
            /// <summary>
            /// Pente de la portion (% descendants), ou NaN si elle n'est pas renseignée —
            /// `FILEAU` applique alors son défaut, en le disant.
            /// </summary>
            public double Pente = double.NaN;
            /// <summary>
            /// La situation de la portion : c'est elle qui choisit le calque. Une
            /// portion est homogène en situation par construction — un changement de
            /// situation ouvre une portion neuve.
            /// </summary>
            public Situation Situation;
            /// <summary>Premier segment du tracé couvert.</summary>
            public int SegDebut;
            /// <summary>Premier segment NON couvert (borne exclue).</summary>
            public int SegFin;
        }

        /// <summary>
        /// Découpe le tracé en portions homogènes. Les changements sont CUMULATIFS, comme
        /// la largeur d'un mur : chacun ne touche que ce qu'il nomme, et vaut jusqu'au
        /// suivant. On peut donc changer le matériau seul, le diamètre seul, ou les deux.
        ///
        /// Un changement qui redonne les valeurs courantes n'ouvre PAS de portion : sinon
        /// on couperait la canalisation en deux pour rien, avec deux étiquettes identiques
        /// à l'arrivée.
        ///
        /// Le point de frontière appartient aux DEUX portions, donc le trait reste continu.
        /// Rend null si le tracé est inexploitable.
        /// </summary>
        public static List<TronconCana> DecouperTroncons(IList<double> tracePlat,
                                                        IList<double> bulges,
                                                        IList<ChangementCana> changements,
                                                        double diametreInitial,
                                                        string materiauInitial)
        {
            return DecouperTroncons(tracePlat, bulges, changements, diametreInitial,
                                    materiauInitial, double.NaN);
        }

        /// <summary>
        /// Le même découpage, en partant d'une SITUATION connue. Un changement de
        /// situation en cours de tracé coupe la portion comme le ferait un changement de
        /// diamètre : le calque n'est pas une étiquette, une entité n'en porte qu'un.
        /// </summary>
        public static List<TronconCana> DecouperTroncons(IList<double> tracePlat,
                                                        IList<double> bulges,
                                                        IList<ChangementCana> changements,
                                                        double diametreInitial,
                                                        string materiauInitial,
                                                        double penteInitiale,
                                                        Situation situationInitiale)
        {
            List<TronconCana> troncons = DecouperTroncons(tracePlat, bulges, changements,
                                                          diametreInitial, materiauInitial,
                                                          penteInitiale);
            if (troncons == null) return null;
            // La situation de chaque portion : celle qui court au premier segment
            // qu'elle couvre.
            foreach (TronconCana t in troncons)
            {
                Situation sit = situationInitiale;
                if (changements != null)
                {
                    foreach (ChangementCana c in changements)
                    {
                        if (c == null || c.NouvelleSituation == null) continue;
                        if (c.SegIndex <= t.SegDebut) sit = c.NouvelleSituation.Value;
                    }
                }
                t.Situation = sit;
            }
            return troncons;
        }

        /// <summary>
        /// Deux pentes sont la MÊME quand elles sont toutes deux renseignées et égales, ou
        /// toutes deux absentes.
        ///
        /// Une comparaison naïve se tromperait : `Math.Abs(NaN − 2) > 1e-9` vaut **faux**,
        /// parce que toute comparaison avec NaN est fausse. Une pente qui passe de
        /// « non renseignée » à 2 % n'ouvrirait donc aucune frontière, et la portion
        /// porterait silencieusement la mauvaise valeur.
        /// </summary>
        public static bool MemePente(double a, double b)
        {
            bool na = double.IsNaN(a), nb = double.IsNaN(b);
            if (na && nb) return true;
            if (na || nb) return false;
            return Math.Abs(a - b) <= 1e-9;
        }

        /// <summary>
        /// Même découpage, en portant aussi la PENTE. Un changement de pente ouvre une
        /// portion comme un changement de diamètre : c'est ce qui lui donne un sens — une
        /// polyligne est une canalisation pour `FILEAU`, et une canalisation a UNE pente.
        ///
        /// Conséquence assumée : deux portions qui ne diffèrent que par leur pente portent
        /// la MÊME étiquette, puisque le plan n'affiche pas la pente. C'est voulu — la
        /// donnée diffère même si le dessin n'en montre rien — alors qu'un changement de
        /// diamètre ou de matériau qui redonnerait la valeur courante est refusé, lui,
        /// parce qu'il donnerait deux étiquettes identiques sans rien changer du tout.
        /// </summary>
        public static List<TronconCana> DecouperTroncons(IList<double> tracePlat,
                                                        IList<double> bulges,
                                                        IList<ChangementCana> changements,
                                                        double diametreInitial,
                                                        string materiauInitial,
                                                        double penteInitiale)
        {
            if (tracePlat == null) return null;
            int np = tracePlat.Count / 2;
            int nseg = np - 1;
            if (nseg < 1) return null;

            double[] diams = new double[nseg];
            string[] mats = new string[nseg];
            double[] pentes = new double[nseg];
            double d = diametreInitial;
            string m = materiauInitial == null ? "" : materiauInitial.Trim();
            double pe = penteInitiale;

            for (int seg = 0; seg < nseg; seg++)
            {
                if (changements != null)
                {
                    for (int i = 0; i < changements.Count; i++)
                    {
                        ChangementCana c = changements[i];
                        if (c == null || c.SegIndex != seg) continue;
                        if (c.DiametreMm > 0) d = c.DiametreMm;
                        if (!string.IsNullOrWhiteSpace(c.Materiau)) m = c.Materiau.Trim();
                        if (!double.IsNaN(c.Pente)) pe = c.Pente;
                    }
                }
                diams[seg] = d;
                mats[seg] = m;
                pentes[seg] = pe;
            }

            List<TronconCana> troncons = new List<TronconCana>();
            int debut = 0;
            for (int seg = 1; seg <= nseg; seg++)
            {
                bool frontiere = seg == nseg
                              || Math.Abs(diams[seg] - diams[seg - 1]) > 1e-9
                              || !string.Equals(mats[seg], mats[seg - 1], StringComparison.Ordinal)
                              || !MemePente(pentes[seg], pentes[seg - 1])
                              || ChangeDeSituation(changements, seg);
                if (!frontiere) continue;

                int nptsT = seg - debut + 1;
                double[] sous = new double[nptsT * 2];
                for (int i = 0; i < nptsT; i++)
                {
                    sous[2 * i] = tracePlat[2 * (debut + i)];
                    sous[2 * i + 1] = tracePlat[2 * (debut + i) + 1];
                }

                double[] sousBulges = null;
                if (bulges != null)
                {
                    for (int i = 0; i < nptsT - 1; i++)
                    {
                        int idx = debut + i;
                        double b = idx < bulges.Count ? bulges[idx] : 0;
                        if (Math.Abs(b) < 1e-9) continue;
                        if (sousBulges == null) sousBulges = new double[nptsT - 1];
                        sousBulges[i] = b;
                    }
                }

                troncons.Add(new TronconCana
                {
                    Pts = sous,
                    Bulges = sousBulges,
                    DiametreMm = diams[debut],
                    Materiau = mats[debut],
                    Pente = pentes[debut],
                    SegDebut = debut,
                    SegFin = seg
                });
                debut = seg;
            }
            return troncons;
        }

        /// <summary>Un tracé avec un sommet inséré en cours de route.</summary>
        public sealed class Insertion
        {
            /// <summary>Le tracé, sommet inséré compris.</summary>
            public double[] Pts;
            /// <summary>Les bulges adaptés — un arc coupé en deux en donne deux.</summary>
            public double[] Bulges;
            /// <summary>Index du sommet inséré, donc aussi du premier segment APRÈS lui.</summary>
            public int IndexNouveau;
        }

        /// <summary>
        /// Longueur DÉVELOPPÉE d'un tracé : un arc compte pour son arc, pas pour sa corde.
        /// C'est la longueur que mesure un métrage d'inspection.
        /// </summary>
        public static double LongueurDeveloppee(IList<double> pts, IList<double> bulges)
        {
            return Modules.Batiment.MurArc.LongueurChemin(pts, bulges);
        }

        /// <summary>
        /// Insère un sommet à <paramref name="distance"/> mètres de l'amont, le long de la
        /// longueur DÉVELOPPÉE — c'est ainsi que se lit un métrage d'inspection : « à 12 m,
        /// le Ø passe à 125 ».
        ///
        /// Un arc coupé en deux donne DEUX arcs du même cercle : le bulge valant
        /// `tan(balayage / 4)`, les moitiés valent `tan(balayage·f / 4)` et
        /// `tan(balayage·(1−f) / 4)`. Prendre la corde à la place déplacerait le trait.
        ///
        /// Rend **null** si la distance tombe sur une extrémité ou au-delà : il n'y a alors
        /// rien à couper, et couper dans le vide donnerait un sommet double.
        /// </summary>
        public static Insertion InsererAuMetrage(IList<double> pts, IList<double> bulges,
                                                 double distance)
        {
            if (pts == null) return null;
            int np = pts.Count / 2;
            if (np < 2) return null;

            double total = LongueurDeveloppee(pts, bulges);
            if (!(total > 0)) return null;
            // Les extrémités ne coupent rien.
            if (distance <= 1e-9 || distance >= total - 1e-9) return null;

            double reste = distance;
            for (int i = 0; i + 1 < np; i++)
            {
                double ax = pts[2 * i], ay = pts[2 * i + 1];
                double bx = pts[2 * i + 2], by = pts[2 * i + 3];
                double b = bulges != null && i < bulges.Count ? bulges[i] : 0;
                double L = Modules.Batiment.MurArc.LongueurSegment(ax, ay, bx, by, b);
                if (L <= 1e-12) continue;

                if (reste > L - 1e-9) { reste -= L; continue; }

                if (reste <= 1e-9)
                {
                    // Le métrage tombe PILE sur un sommet existant : il suffit de le
                    // désigner. Insérer ici donnerait un sommet double, donc un segment
                    // de longueur nulle, que tout le reste du module refuse à juste titre.
                    double[] copie = new double[np * 2];
                    for (int k = 0; k < np * 2; k++) copie[k] = pts[k];
                    double[] copieB = new double[np - 1];
                    for (int k = 0; k < np - 1; k++)
                        copieB[k] = bulges != null && k < bulges.Count ? bulges[k] : 0;
                    return new Insertion { Pts = copie, Bulges = copieB, IndexNouveau = i };
                }

                double f = reste / L;
                double nx, ny, b1, b2;

                if (Math.Abs(b) < 1e-9)
                {
                    nx = ax + (bx - ax) * f;
                    ny = ay + (by - ay) * f;
                    b1 = 0; b2 = 0;
                }
                else
                {
                    double cx, cy, r, a0, sweep;
                    Modules.Batiment.MurArc.DonneesArc(ax, ay, bx, by, b,
                                                       out cx, out cy, out r, out a0, out sweep);
                    double ang = a0 + sweep * f;
                    nx = cx + r * Math.Cos(ang);
                    ny = cy + r * Math.Sin(ang);
                    b1 = Math.Tan(sweep * f / 4.0);
                    b2 = Math.Tan(sweep * (1 - f) / 4.0);
                }

                // Reconstruction : le sommet s'insère juste après le segment coupé.
                int nouveauIndex = i + 1;
                double[] sortiePts = new double[(np + 1) * 2];
                double[] sortieBulges = new double[np];      // np segments après insertion
                for (int k = 0; k <= i; k++)
                {
                    sortiePts[2 * k] = pts[2 * k];
                    sortiePts[2 * k + 1] = pts[2 * k + 1];
                    sortieBulges[k] = bulges != null && k < bulges.Count ? bulges[k] : 0;
                }
                sortiePts[2 * nouveauIndex] = nx;
                sortiePts[2 * nouveauIndex + 1] = ny;
                sortieBulges[i] = b1;
                sortieBulges[nouveauIndex] = b2;
                for (int k = i + 1; k < np; k++)
                {
                    sortiePts[2 * (k + 1)] = pts[2 * k];
                    sortiePts[2 * (k + 1) + 1] = pts[2 * k + 1];
                    if (k + 1 < np)
                        sortieBulges[k + 1] = bulges != null && k < bulges.Count ? bulges[k] : 0;
                }

                return new Insertion
                {
                    Pts = sortiePts,
                    Bulges = sortieBulges,
                    IndexNouveau = nouveauIndex
                };
            }
            return null;
        }

        /// <summary>
        /// Code d'un changement de section : `AUG` si elle augmente, `RED` si elle
        /// diminue, null s'il n'y a pas de changement mesurable.
        ///
        /// Codes de l'app (`_obsFromPair` dans `arod-cana-assocs.js`). **Ils ne figurent
        /// PAS dans le vocabulaire contrôlé AROD** — contrairement aux treize libellés de
        /// défaut, qui en viennent. Ils sont donc repris de l'app telle quelle, et c'est
        /// la seule autorité dont on dispose pour eux.
        /// </summary>
        public static string CodeChangementSection(double avant, double apres)
        {
            if (!(avant > 0) || !(apres > 0)) return null;
            if (Math.Abs(apres - avant) < 1e-9) return null;
            return apres > avant ? "AUG" : "RED";
        }

        /// <summary>
        /// Texte d'un changement de section, ou null s'il n'y en a pas.
        ///
        /// L'app écrit « Réduction de section Ø160 → Ø125 ». Le `→` est U+2192, et le
        /// gabarit ne contient AUCUN caractère au-dessus de U+00FF — accents, `Ø` et `°`
        /// seulement. Avec une police SHX, qui ne couvre souvent que sa page de codes, il
        /// s'afficherait en `?`. D'où « de Ø160 à Ø125 », qui dit la même chose et reste
        /// dans le répertoire du gabarit.
        /// </summary>
        public static string TexteChangementSection(double avant, double apres)
        {
            string code = CodeChangementSection(avant, apres);
            if (code == null) return null;
            string libelle = code == "AUG" ? "Augmentation de section" : "Réduction de section";
            string d = Modules.Assainissement.ColonneRules.Diam;
            return libelle + " de " + d + FormatDiametre(avant) + " à " + d + FormatDiametre(apres);
        }

        /// <summary>
        /// Texte d'un changement de matériau, ou null s'il n'y en a pas.
        ///
        /// L'app passe le matériau précédent en minuscules, pour l'enchâsser dans sa
        /// phrase : ses noms sont des mots (« fonte », « béton »). Ici ce sont les CODES
        /// de la charte, ceux-là mêmes que portent les étiquettes du plan (`FØ125`), et
        /// `F` ou `PVC` en minuscules serait faux. On ne les abaisse donc pas.
        /// </summary>
        public static string TexteChangementMateriau(string avant, string apres)
        {
            string a = avant == null ? "" : avant.Trim();
            string b = apres == null ? "" : apres.Trim();
            if (a.Length == 0 || b.Length == 0) return null;
            if (string.Equals(a, b, StringComparison.Ordinal)) return null;
            return "Changement de matériau : de " + a + " à " + b;
        }

        /// <summary>
        /// Les textes d'une frontière entre deux portions, dans l'ordre de l'app : la
        /// section d'abord, le matériau ensuite. Liste vide s'il n'y a rien à dire.
        ///
        /// **Le gabarit n'annote aucun changement** — ni « réduction », ni « augmentation »,
        /// ni « changement de matériau » n'y apparaissent. Le changement s'y lit par les
        /// deux étiquettes qui diffèrent. L'app, elle, en fait des observations pour son
        /// rapport. La commande PROPOSE donc de les écrire sur `A700-OBSERVATIONS`, où le
        /// mécanisme (ligne de repère, hauteur 0,12) est lui bien vérifié dans le gabarit —
        /// mais elle ne les impose pas.
        /// </summary>
        public static List<string> Changements(double diamAvant, string matAvant,
                                               double diamApres, string matApres)
        {
            List<string> textes = new List<string>();
            string s = TexteChangementSection(diamAvant, diamApres);
            if (s != null) textes.Add(s);
            string m = TexteChangementMateriau(matAvant, matApres);
            if (m != null) textes.Add(m);
            return textes;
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
