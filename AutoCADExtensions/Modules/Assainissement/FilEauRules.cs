using System;
using System.Collections.Generic;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>D'où vient la profondeur retenue pour un ouvrage.</summary>
    public enum OrigineProfondeur
    {
        /// <summary>Saisie à la main et verrouillée : le calcul ne l'écrase pas.</summary>
        Verrouillee,
        /// <summary>Regard de tête : sa valeur saisie, ou la couverture minimale.</summary>
        Source,
        /// <summary>Calculée depuis l'amont.</summary>
        Calcul
    }

    /// <summary>Un ouvrage du réseau, vu par le calcul de fil d'eau.</summary>
    public sealed class OuvrageFilEau
    {
        /// <summary>Repère : `R1`, `R2`, `G3`… C'est l'identité dans le réseau.</summary>
        public string Id;
        /// <summary>Profondeur saisie (m), ou NaN si rien n'a été saisi.</summary>
        public double Profondeur = double.NaN;
        /// <summary>Verrouillée : une valeur relevée sur le terrain ne se recalcule pas.</summary>
        public bool Verrouille;
    }

    /// <summary>Une canalisation, vue par le calcul : d'où elle part, où elle va.</summary>
    public sealed class CanalFilEau
    {
        public string Id;
        /// <summary>Repère de l'ouvrage AMONT.</summary>
        public string AmontId;
        /// <summary>Repère de l'ouvrage AVAL.</summary>
        public string AvalId;
        /// <summary>Longueur développée (m).</summary>
        public double Longueur = double.NaN;
        /// <summary>Pente descendante (%), ou NaN pour prendre le défaut.</summary>
        public double Pente = double.NaN;
        /// <summary>Diamètre à l'amont (mm).</summary>
        public double DiamAmont;
        /// <summary>Diamètre à l'aval (mm).</summary>
        public double DiamAval;
    }

    /// <summary>La profondeur retenue pour un ouvrage, et d'où elle vient.</summary>
    public sealed class Profondeur
    {
        public double Valeur;
        public bool Verrouillee;
        public OrigineProfondeur Origine;
    }

    /// <summary>Ce que le calcul a produit, et ce qu'il n'a pas pu faire.</summary>
    public sealed class ResultatFilEau
    {
        /// <summary>
        /// Profondeurs par repère. Le comparateur ignore la CASSE, comme l'index des
        /// ouvrages : sans cela `R2` et `r2` deviendraient deux entrées et le calcul se
        /// scinderait en silence.
        /// </summary>
        public Dictionary<string, Profondeur> Profondeurs =
            new Dictionary<string, Profondeur>(StringComparer.OrdinalIgnoreCase);
        /// <summary>Ce qui n'a pas pu être calculé, en clair.</summary>
        public List<string> Avertissements = new List<string>();
    }

    /// <summary>
    /// Calcul automatique du fil d'eau d'un réseau gravitaire — l'équivalent de la pente et
    /// des cotes de radier de Revit MEP, mais avec la convention AROD.
    ///
    /// Port de `arod-fil-eau.js`. Le métier, tel que ce module le documente :
    ///
    ///   « Fil d'eau » = ligne du RADIER (bas intérieur du tuyau). La profondeur d'un
    ///   regard = distance du sol au fil d'eau, c'est-à-dire au radier de la canalisation
    ///   la plus basse qui s'y raccorde.
    ///
    ///   Au passage d'un regard, les tuyaux sont raccordés COURONNE CONTRE COURONNE
    ///   (« alignement par le dessus ») — convention **fascicule 70**, qui évite les remous
    ///   quand le diamètre change. D'où le terme en diamètre :
    ///
    ///       Ø_aval − prof_aval = Ø_amont − prof_amont
    ///
    ///   Et sur la longueur du tronçon, la pente creuse. En tout :
    ///
    ///       prof_aval = prof_amont + (Ø_aval − Ø_amont)/1000 + L × i/100
    ///
    /// Conséquence contre-intuitive qu'il faut garder en tête : **réduire** le diamètre à
    /// l'aval REMONTE le fil d'eau, puisque les couronnes restent alignées.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class FilEauRules
    {
        /// <summary>
        /// Couverture minimale (m) d'un regard de tête sans profondeur saisie.
        /// Fascicule 70 : 0,80 m sous voirie légère, 0,60 m sous trottoir ou cour.
        /// </summary>
        public const double ProfondeurSourceDefaut = 0.80;

        /// <summary>Pente descendante par défaut (%) quand la canalisation n'en porte pas.</summary>
        public const double PenteDefautPourcent = 2.0;

        /// <summary>
        /// Profondeur à l'aval d'une canalisation, depuis celle de l'amont.
        ///
        /// Rend NaN quand ce n'est pas calculable : profondeur amont inconnue, ou longueur
        /// absente ou négative. Une longueur NULLE est acceptée — deux ouvrages accolés
        /// existent, et le terme de pente vaut alors zéro.
        ///
        /// Le résultat est arrondi au MILLIMÈTRE, comme l'app. (Différence assumée : sur un
        /// demi-millimètre exact et une profondeur négative, JavaScript arrondit vers le
        /// haut et nous à l'opposé de zéro. Une profondeur négative n'a pas de sens
        /// physique ici — ce serait un fil d'eau au-dessus du sol.)
        /// </summary>
        public static double ProfondeurAval(double profAmont, double longueur, double pente,
                                            double diamAmont, double diamAval)
        {
            if (double.IsNaN(profAmont) || double.IsInfinity(profAmont)) return double.NaN;
            if (double.IsNaN(longueur) || double.IsInfinity(longueur) || longueur < 0) return double.NaN;

            double i = double.IsNaN(pente) || double.IsInfinity(pente) ? PenteDefautPourcent : pente;
            double da = double.IsNaN(diamAmont) ? 0 : diamAmont;
            double db = double.IsNaN(diamAval) ? 0 : diamAval;

            double v = profAmont + (db - da) / 1000.0 + longueur * i / 100.0;
            if (double.IsNaN(v) || double.IsInfinity(v)) return double.NaN;
            return Math.Round(v * 1000.0, MidpointRounding.AwayFromZero) / 1000.0;
        }

        /// <summary>
        /// Cale les profondeurs de tout un réseau, par parcours en largeur depuis les
        /// regards de TÊTE (ceux où rien n'arrive).
        ///
        /// Trois règles qui font la justesse du résultat :
        ///
        ///   • **plusieurs amonts sur un même aval ⇒ on garde le PIRE** (la profondeur
        ///     maximale). C'est le radier amont le plus bas qui impose le fil d'eau aval ;
        ///     prendre la moyenne ou le premier arrivé donnerait un réseau qui remonte ;
        ///   • une profondeur **verrouillée** est respectée — c'est un relevé de terrain —
        ///     mais elle sert quand même de contrainte à l'aval ;
        ///   • un regard de tête sans profondeur saisie part à la **couverture minimale**.
        ///
        /// Le parcours réinjecte un aval déjà vu, pour que le maximum se propage jusqu'au
        /// bout de la branche. Un garde-fou borne le nombre de passages : un réseau bouclé
        /// par erreur s'arrêterait sinon jamais, et l'arrêt est SIGNALÉ.
        /// </summary>
        public static ResultatFilEau Calculer(IList<OuvrageFilEau> ouvrages,
                                              IList<CanalFilEau> canalisations,
                                              double profondeurSource, double penteDefaut)
        {
            ResultatFilEau res = new ResultatFilEau();
            if (ouvrages == null || canalisations == null) return res;

            if (double.IsNaN(profondeurSource) || profondeurSource < 0)
                profondeurSource = ProfondeurSourceDefaut;
            if (double.IsNaN(penteDefaut)) penteDefaut = PenteDefautPourcent;

            // 1) index des ouvrages, et les profondeurs verrouillées d'emblée
            Dictionary<string, OuvrageFilEau> parId =
                new Dictionary<string, OuvrageFilEau>(StringComparer.OrdinalIgnoreCase);
            foreach (OuvrageFilEau o in ouvrages)
            {
                if (o == null || string.IsNullOrWhiteSpace(o.Id)) continue;
                parId[o.Id] = o;
                if (!double.IsNaN(o.Profondeur) && o.Verrouille)
                {
                    res.Profondeurs[o.Id] = new Profondeur
                    {
                        Valeur = o.Profondeur,
                        Verrouillee = true,
                        Origine = OrigineProfondeur.Verrouillee
                    };
                }
            }

            // 2) le graphe orienté — une canalisation dont un bout n'est pas un ouvrage
            //    connu ne relie rien, et c'est dit.
            Dictionary<string, List<CanalFilEau>> sortantes =
                new Dictionary<string, List<CanalFilEau>>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> aUneEntrante = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (CanalFilEau c in canalisations)
            {
                if (c == null) continue;
                if (string.IsNullOrWhiteSpace(c.AmontId) || string.IsNullOrWhiteSpace(c.AvalId)) continue;
                if (!parId.ContainsKey(c.AmontId) || !parId.ContainsKey(c.AvalId))
                {
                    res.Avertissements.Add($"canalisation {Nom(c.Id)} : un de ses bouts n'est pas"
                        + " un ouvrage connu, elle est ignorée");
                    continue;
                }
                if (!sortantes.ContainsKey(c.AmontId)) sortantes[c.AmontId] = new List<CanalFilEau>();
                sortantes[c.AmontId].Add(c);
                aUneEntrante.Add(c.AvalId);
            }

            // 3) les sources : rien n'y arrive
            List<string> sources = new List<string>();
            foreach (OuvrageFilEau o in ouvrages)
            {
                if (o == null || string.IsNullOrWhiteSpace(o.Id)) continue;
                if (!aUneEntrante.Contains(o.Id)) sources.Add(o.Id);
            }

            foreach (string sId in sources)
            {
                if (res.Profondeurs.ContainsKey(sId)) continue;
                OuvrageFilEau o = parId[sId];
                res.Profondeurs[sId] = new Profondeur
                {
                    Valeur = double.IsNaN(o.Profondeur) ? profondeurSource : o.Profondeur,
                    Verrouillee = false,
                    Origine = OrigineProfondeur.Source
                };
            }

            // AJOUT par rapport à l'app : un réseau raccordé mais sans aucune source n'a
            // pas de regard de tête, ce qui est impossible pour un réseau gravitaire —
            // c'est un bouclage de saisie. L'app rendait silencieusement un résultat vide.
            if (sources.Count == 0 && sortantes.Count > 0)
            {
                res.Avertissements.Add("aucun regard de tête : toutes les branches reçoivent"
                    + " une canalisation. Un réseau gravitaire en a forcément un —"
                    + " vérifie le sens des canalisations (il suit leur tracé).");
            }

            // 4) parcours en largeur
            Queue<string> file = new Queue<string>();
            foreach (string s in sources) file.Enqueue(s);
            int gardeFou = ouvrages.Count * 4 + 16;

            while (file.Count > 0 && gardeFou-- > 0)
            {
                string id = file.Dequeue();
                Profondeur ici;
                if (!res.Profondeurs.TryGetValue(id, out ici)) continue;
                if (double.IsNaN(ici.Valeur)) continue;

                List<CanalFilEau> sorts;
                if (!sortantes.TryGetValue(id, out sorts)) continue;

                foreach (CanalFilEau c in sorts)
                {
                    double calc = ProfondeurAval(ici.Valeur, c.Longueur, c.Pente,
                                                 c.DiamAmont, c.DiamAval);
                    if (double.IsNaN(calc))
                    {
                        res.Avertissements.Add($"canalisation {Nom(c.Id)} : profondeur aval"
                            + " non calculable (longueur absente ou négative)");
                        continue;
                    }

                    // La clé est le repère tel qu'il a été DÉCLARÉ par l'ouvrage, pas
                    // l'orthographe qu'en donne la canalisation : le résultat se relit
                    // ensuite par les repères du dessin.
                    string cleAval = parId[c.AvalId].Id;

                    Profondeur prec;
                    bool existe = res.Profondeurs.TryGetValue(cleAval, out prec);
                    if (!(existe && prec.Verrouillee))
                    {
                        if (!existe || calc > prec.Valeur)
                        {
                            res.Profondeurs[cleAval] = new Profondeur
                            {
                                Valeur = calc,
                                Verrouillee = false,
                                Origine = OrigineProfondeur.Calcul
                            };
                        }
                    }
                    // Réinjecté même s'il est déjà vu : c'est ainsi que le MAXIMUM se
                    // propage jusqu'au bout de la branche.
                    file.Enqueue(cleAval);
                }
            }

            if (gardeFou <= 0)
            {
                res.Avertissements.Add("calcul interrompu : le réseau boucle, ou il est trop"
                    + " ramifié pour le garde-fou. Les profondeurs déjà calculées sont"
                    + " conservées.");
            }

            // 5) les orphelins qui portaient une profondeur saisie la gardent
            foreach (OuvrageFilEau o in ouvrages)
            {
                if (o == null || string.IsNullOrWhiteSpace(o.Id)) continue;
                if (res.Profondeurs.ContainsKey(o.Id)) continue;
                if (double.IsNaN(o.Profondeur)) continue;
                res.Profondeurs[o.Id] = new Profondeur
                {
                    Valeur = o.Profondeur,
                    Verrouillee = false,
                    Origine = OrigineProfondeur.Source
                };
            }

            return res;
        }

        /// <summary>Calcul avec les valeurs par défaut du fascicule 70.</summary>
        public static ResultatFilEau Calculer(IList<OuvrageFilEau> ouvrages,
                                              IList<CanalFilEau> canalisations)
        {
            return Calculer(ouvrages, canalisations, ProfondeurSourceDefaut, PenteDefautPourcent);
        }

        /// <summary>Une étape d'un cheminement : un ouvrage, et la canalisation qui en part.</summary>
        public sealed class Etape
        {
            public string OuvrageId;
            /// <summary>La canalisation vers l'ouvrage suivant, null à la dernière étape.</summary>
            public CanalFilEau Vers;
        }

        /// <summary>
        /// Le cheminement de l'amont vers l'aval dans le réseau, en suivant le SENS des
        /// canalisations. C'est ce qui donne l'ordre et le métrage d'un profil en long :
        /// « profil de R1 à R5 ».
        ///
        /// Parcours en largeur, donc le chemin rendu est celui du MOINS de tronçons. Rend
        /// null s'il n'existe aucun chemin — l'aval n'est pas en aval, ou la branche est
        /// coupée — et c'est une information utile : sur un réseau bien tracé, deux
        /// ouvrages d'une même branche sont toujours joignables.
        /// </summary>
        public static List<Etape> CheminEntre(IList<OuvrageFilEau> ouvrages,
                                              IList<CanalFilEau> canalisations,
                                              string amontId, string avalId)
        {
            if (ouvrages == null || canalisations == null) return null;
            if (string.IsNullOrWhiteSpace(amontId) || string.IsNullOrWhiteSpace(avalId)) return null;

            HashSet<string> connus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (OuvrageFilEau o in ouvrages)
                if (o != null && !string.IsNullOrWhiteSpace(o.Id)) connus.Add(o.Id);
            if (!connus.Contains(amontId) || !connus.Contains(avalId)) return null;

            if (string.Equals(amontId, avalId, StringComparison.OrdinalIgnoreCase))
                return new List<Etape> { new Etape { OuvrageId = amontId, Vers = null } };

            Dictionary<string, List<CanalFilEau>> sortantes =
                new Dictionary<string, List<CanalFilEau>>(StringComparer.OrdinalIgnoreCase);
            foreach (CanalFilEau c in canalisations)
            {
                if (c == null) continue;
                if (string.IsNullOrWhiteSpace(c.AmontId) || string.IsNullOrWhiteSpace(c.AvalId)) continue;
                if (!connus.Contains(c.AmontId) || !connus.Contains(c.AvalId)) continue;
                if (!sortantes.ContainsKey(c.AmontId)) sortantes[c.AmontId] = new List<CanalFilEau>();
                sortantes[c.AmontId].Add(c);
            }

            // Parcours en largeur, avec mémoire du prédécesseur.
            Dictionary<string, CanalFilEau> arrivePar =
                new Dictionary<string, CanalFilEau>(StringComparer.OrdinalIgnoreCase);
            HashSet<string> vus = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { amontId };
            Queue<string> file = new Queue<string>();
            file.Enqueue(amontId);
            bool atteint = false;

            while (file.Count > 0 && !atteint)
            {
                string id = file.Dequeue();
                List<CanalFilEau> sorts;
                if (!sortantes.TryGetValue(id, out sorts)) continue;
                foreach (CanalFilEau c in sorts)
                {
                    if (vus.Contains(c.AvalId)) continue;
                    vus.Add(c.AvalId);
                    arrivePar[c.AvalId] = c;
                    if (string.Equals(c.AvalId, avalId, StringComparison.OrdinalIgnoreCase))
                    {
                        atteint = true;
                        break;
                    }
                    file.Enqueue(c.AvalId);
                }
            }
            if (!atteint) return null;

            // Remontée, puis remise dans l'ordre amont -> aval.
            List<CanalFilEau> rebours = new List<CanalFilEau>();
            string courant = avalId;
            while (!string.Equals(courant, amontId, StringComparison.OrdinalIgnoreCase))
            {
                CanalFilEau c;
                if (!arrivePar.TryGetValue(courant, out c)) return null;
                rebours.Add(c);
                courant = c.AmontId;
            }
            rebours.Reverse();

            List<Etape> chemin = new List<Etape>();
            for (int i = 0; i < rebours.Count; i++)
            {
                chemin.Add(new Etape { OuvrageId = rebours[i].AmontId, Vers = rebours[i] });
            }
            chemin.Add(new Etape { OuvrageId = avalId, Vers = null });
            return chemin;
        }

        /// <summary>
        /// Tolérance par défaut (m) pour reconnaître qu'un bout de canalisation arrive
        /// SUR un ouvrage. Une demi-cote de regard : à 0,60 m on couvre les regards du
        /// gabarit jusqu'au 120x120 dont le bord est à 0,60 m du centre, sans attraper
        /// l'ouvrage voisin d'un réseau dense.
        /// </summary>
        public const double ToleranceRaccord = 0.60;

        /// <summary>
        /// Index de l'ouvrage le plus proche de (x, y) parmi des positions à plat
        /// (x, y, x, y…), ou **−1** si le plus proche est au-delà de la tolérance.
        ///
        /// C'est ainsi que le sens d'écoulement se déduit du dessin : le PREMIER point de
        /// la polyligne est l'amont, le dernier l'aval — c'est déjà la convention de la
        /// flèche de sens, qui s'oriente sur le tracé.
        /// </summary>
        public static int OuvrageLePlusProche(IList<double> positionsPlat, double x, double y,
                                              double tolerance)
        {
            if (positionsPlat == null) return -1;
            if (double.IsNaN(tolerance) || tolerance <= 0) tolerance = ToleranceRaccord;

            int meilleur = -1;
            double d2Min = tolerance * tolerance;
            for (int i = 0; i + 1 < positionsPlat.Count; i += 2)
            {
                double dx = positionsPlat[i] - x, dy = positionsPlat[i + 1] - y;
                double d2 = dx * dx + dy * dy;
                if (d2 <= d2Min)
                {
                    d2Min = d2;
                    meilleur = i / 2;
                }
            }
            return meilleur;
        }

        /// <summary>
        /// Profondeur telle qu'elle s'écrit dans l'attribut `FILEAUREGARD` : c'est
        /// <see cref="RegardRules.FormatFilEau"/> qui met en forme, pour qu'il n'y ait
        /// qu'un seul endroit où le format du gabarit est décidé.
        /// </summary>
        public static string Texte(double profondeur)
        {
            if (double.IsNaN(profondeur) || double.IsInfinity(profondeur)) return null;
            return RegardRules.FormatFilEau(
                profondeur.ToString("0.###", CultureInfo.InvariantCulture));
        }

        private static string Nom(string id)
        {
            return string.IsNullOrWhiteSpace(id) ? "(sans repère)" : id;
        }
    }
}
