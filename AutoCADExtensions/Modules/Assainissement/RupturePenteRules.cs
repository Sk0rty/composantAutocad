using AutoCADExtensions.Modules.Canalisations;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// Une canalisation réduite à ce que le contrôle des ruptures de pente demande : ses
    /// deux bouts et sa pente.
    /// </summary>
    public sealed class BoutCanal
    {
        /// <summary>Handle de la polyligne — l'identité dans le dessin.</summary>
        public string Handle;
        /// <summary>Premier point du tracé, donc l'AMONT (convention de la flèche de sens).</summary>
        public double XAmont;
        /// <summary>Premier point du tracé, donc l'AMONT.</summary>
        public double YAmont;
        /// <summary>Dernier point du tracé, donc l'AVAL.</summary>
        public double XAval;
        /// <summary>Dernier point du tracé, donc l'AVAL.</summary>
        public double YAval;
        /// <summary>Pente déclarée (% descendants), ou NaN si elle n'est pas renseignée.</summary>
        public double Pente = double.NaN;
    }

    /// <summary>Ce qu'on trouve, ou non, au point où la pente change.</summary>
    public enum VerdictRupture
    {
        /// <summary>Un regard de visite est au point : la règle est tenue.</summary>
        AvecRegard,
        /// <summary>Un ouvrage est là, mais ce n'est pas un regard de visite.</summary>
        OuvrageNonRegard,
        /// <summary>Aucun ouvrage au point.</summary>
        SansOuvrage,
        /// <summary>Une des deux pentes n'est pas déclarée : la rupture ne se juge pas.</summary>
        PenteNonDeclaree
    }

    /// <summary>Une rupture de pente relevée entre deux canalisations qui se suivent.</summary>
    public sealed class Rupture
    {
        /// <summary>Handle de la canalisation AMONT.</summary>
        public string HandleAmont;
        /// <summary>Handle de la canalisation AVAL.</summary>
        public string HandleAval;
        /// <summary>Le point de jonction — l'aval de l'une, l'amont de l'autre.</summary>
        public double X;
        /// <summary>Le point de jonction.</summary>
        public double Y;
        /// <summary>Pente de la canalisation amont (%).</summary>
        public double PenteAmont = double.NaN;
        /// <summary>Pente de la canalisation aval (%).</summary>
        public double PenteAval = double.NaN;
        /// <summary>Vrai quand une des deux pentes n'est pas déclarée.</summary>
        public bool Indeterminee;
    }

    /// <summary>Ce qu'un contrôle des ruptures de pente a trouvé et fait.</summary>
    public sealed class BilanRupture
    {
        /// <summary>Annotations posées.</summary>
        public int Posees;
        /// <summary>Ruptures qui en portaient déjà une, et qu'on a laissées.</summary>
        public int DejaSignalees;
        /// <summary>Anciennes annotations retirées avant d'en reposer une.</summary>
        public int Retirees;
        /// <summary>Ruptures conformes : un regard est au point, rien à signaler.</summary>
        public int Conformes;
        /// <summary>Jonctions où une des deux pentes n'est pas déclarée.</summary>
        public int Indeterminees;
        /// <summary>Jonctions relevées en tout, ruptures comme indéterminées.</summary>
        public int Relevees;
    }

    /// <summary>
    /// Le contrôle des ruptures de pente sans regard.
    ///
    /// **La règle.** CEREMA 2014 p. 15-16, la moitié de phrase que `COTATION Direction`
    /// avait laissée : « regard de visite tous les 80 m maxi (standard 50 m), regard à
    /// chaque **changement de pente**/direction ».
    ///
    /// **Pourquoi ce contrôle existe, alors que je l'avais dit structurel.** J'ai soutenu
    /// deux fois qu'un changement de pente était forcément une frontière entre deux
    /// polylignes, et qu'une frontière sans ouvrage était déjà rapportée par
    /// `ReseauLecture` comme « canalisation non raccordée ». C'était **incomplet**, de deux
    /// façons :
    ///
    /// 1. **une jonction peut porter un ouvrage qui n'est pas un regard de visite.** Les
    ///    deux canalisations sont alors parfaitement raccordées au sens de
    ///    `ReseauLecture` — qui ne dit rien — et la pente change pourtant sur une grille
    ///    ou un té, par lequel on n'entre pas. Ce cas échappait à tout ;
    /// 2. **« non raccordée » n'est pas un diagnostic de pente.** Quand la jonction ne
    ///    porte rien, `ReseauLecture` **écarte les deux canalisations du réseau** : elles
    ///    disparaissent de `FILEAU`, de `COUPE` et de tous les autres passages. Le signalement
    ///    existe, mais il dit « ton tracé est douteux », pas « la pente change ici sans
    ///    regard ». Ce ne sont pas les mêmes mots, ni la même action à prendre.
    ///
    /// Ce passage lit donc les canalisations **directement dans l'espace objet**, sans
    /// passer par la reconstitution du réseau, et appaire les bouts lui-même. C'est ce qui
    /// lui permet de voir ce que le réseau jette.
    ///
    /// **Ce qu'est une jonction, ici.** L'AVAL de l'une sur l'AMONT de l'autre : la
    /// continuité de l'écoulement. Une confluence (deux avals au même point) ou une
    /// bifurcation (deux amonts) n'est pas un changement de pente le long d'un parcours,
    /// c'est un nœud de réseau — et un nœud sans ouvrage reste signalé par
    /// `ReseauLecture`.
    ///
    /// **Et la comparaison des pentes est celle du découpage.**
    /// `CanalisationRules.MemePente` décide déjà, dans `CANALMODIF`, si deux portions
    /// diffèrent par leur pente : c'est elle qui décide ici aussi. Deux définitions de
    /// « la même pente » finiraient par se contredire, et un plan découpé par l'une serait
    /// jugé par l'autre.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class RupturePenteRules
    {
        /// <summary>
        /// Les ruptures de pente, et les jonctions qu'on ne peut pas juger.
        ///
        /// Appaire l'AVAL de chaque canalisation à l'AMONT de chaque autre, dans la
        /// tolérance donnée. Le coût est quadratique en nombre de canalisations, et c'est
        /// assumé : il s'agit d'arithmétique sur une liste **déjà en mémoire**, pas d'un
        /// tour de l'espace objet par canalisation — c'est ce dernier qui coûte, et c'est
        /// lui qu'on évite ailleurs.
        ///
        /// Une canalisation ne se raccorde pas à elle-même : une boucle dont l'aval
        /// rejoint son propre amont n'est pas une rupture de pente, c'est un tracé fermé.
        /// </summary>
        public static List<Rupture> Ruptures(IList<BoutCanal> canaux, double tolerance)
        {
            List<Rupture> sortie = new List<Rupture>();
            if (canaux == null) return sortie;

            double tol = double.IsNaN(tolerance) || tolerance <= 0
                ? FilEauRules.ToleranceRaccord : tolerance;
            double tol2 = tol * tol;

            for (int i = 0; i < canaux.Count; i++)
            {
                BoutCanal amont = canaux[i];
                if (amont == null) continue;

                for (int j = 0; j < canaux.Count; j++)
                {
                    if (i == j) continue;
                    BoutCanal aval = canaux[j];
                    if (aval == null) continue;

                    // Une canalisation ne se raccorde pas a elle-meme.
                    if (MemeHandle(amont.Handle, aval.Handle)) continue;

                    double dx = aval.XAmont - amont.XAval;
                    double dy = aval.YAmont - amont.YAval;
                    if (dx * dx + dy * dy > tol2) continue;

                    bool na = double.IsNaN(amont.Pente) || double.IsInfinity(amont.Pente);
                    bool nb = double.IsNaN(aval.Pente) || double.IsInfinity(aval.Pente);

                    // Les deux absentes : rien ne change, au sens de MemePente.
                    if (na && nb) continue;

                    bool indeterminee = na || nb;
                    if (!indeterminee
                        && CanalisationRules.MemePente(amont.Pente, aval.Pente)) continue;

                    sortie.Add(new Rupture
                    {
                        HandleAmont = amont.Handle,
                        HandleAval = aval.Handle,
                        // Le point de la jonction est l'aval de l'amont : c'est celui que
                        // le trace amont affirme, et le trace aval n'en differe que de la
                        // tolerance.
                        X = amont.XAval,
                        Y = amont.YAval,
                        PenteAmont = amont.Pente,
                        PenteAval = aval.Pente,
                        Indeterminee = indeterminee
                    });
                }
            }
            return sortie;
        }

        /// <summary>
        /// Le verdict d'une rupture, selon ce qui se trouve au point de jonction.
        ///
        /// L'ordre compte : une jonction dont une pente manque ne se juge pas, quel que
        /// soit l'ouvrage présent — affirmer une rupture qu'on ne peut pas établir serait
        /// pire que de se taire.
        /// </summary>
        public static VerdictRupture Juger(Rupture r, bool ouvragePresent, bool estRegard)
        {
            if (r == null) return VerdictRupture.PenteNonDeclaree;
            if (r.Indeterminee) return VerdictRupture.PenteNonDeclaree;
            if (!ouvragePresent) return VerdictRupture.SansOuvrage;
            return estRegard ? VerdictRupture.AvecRegard : VerdictRupture.OuvrageNonRegard;
        }

        /// <summary>
        /// Le texte de l'annotation, ou **null** quand il n'y a rien à signaler sur le
        /// plan.
        ///
        /// Comme pour les coudes, une rupture conforme ne reçoit **aucune** annotation :
        /// c'est un contrôle, et un plan couvert de mentions « conforme » ne se lit plus.
        /// Une jonction dont une pente manque n'en reçoit pas davantage — ce n'est pas une
        /// non-conformité, c'est une donnée absente, et elle se dit en console avec la
        /// commande qui la comble.
        ///
        /// Les deux pentes sont écrites **dans l'ordre de l'écoulement**, et au format de
        /// `CotationRules.Format` : une décimale, point décimal.
        /// </summary>
        public static string Texte(Rupture r, VerdictRupture verdict, string ouvrage)
        {
            if (r == null) return null;
            if (verdict == VerdictRupture.AvecRegard
                || verdict == VerdictRupture.PenteNonDeclaree) return null;

            // La DONNÉE a le dernier mot, pas le verdict qu'on nous passe : une jonction
            // dont une pente manque ne s'écrit pas, même si l'appelant a jugé autrement.
            // Sans cette garde, un « rupture de pente : ? % puis 3.0 % » serait possible.
            if (r.Indeterminee) return null;

            string t = "rupture de pente : " + Nombre(r.PenteAmont) + " % puis "
                     + Nombre(r.PenteAval) + " %";

            if (verdict == VerdictRupture.SansOuvrage)
                return t + " " + Separateur + " aucun regard (CEREMA 2014)";

            string nom = (ouvrage ?? string.Empty).Trim();
            return t + " " + Separateur + " "
                 + (nom.Length == 0 ? "ouvrage" : nom)
                 + " n'est pas un regard de visite";
        }

        /// <summary>
        /// Ce que le verdict signifie, en clair, pour la console. Null quand il n'y a rien
        /// à dire.
        /// </summary>
        public static string Explication(VerdictRupture verdict)
        {
            switch (verdict)
            {
                case VerdictRupture.SansOuvrage:
                    return "CEREMA 2014 p.15-16 demande un regard a CHAQUE changement de"
                         + " pente. Sans ouvrage au point, les deux canalisations sont en"
                         + " outre ECARTEES du reseau par ReseauLecture : elles"
                         + " disparaissent de FILEAU, de COUPE et des autres passages.";
                case VerdictRupture.OuvrageNonRegard:
                    return "Un ouvrage est bien au point, mais ce n'est pas un regard de"
                         + " VISITE : la pente change sur une grille, un caniveau, un te ou"
                         + " un siphon, par lequel on n'entre pas. Le reseau, lui, est"
                         + " correctement raccorde -- c'est pourquoi ce cas echappait a"
                         + " tout controle avant celui-ci.";
                case VerdictRupture.PenteNonDeclaree:
                    return "Une des deux pentes n'est pas enregistree : la rupture ne peut"
                         + " pas etre etablie. CANALMODIF enregistrera la pente manquante,"
                         + " et ce passage saura alors trancher.";
                default:
                    return null;
            }
        }

        /// <summary>
        /// Ce que ce passage ne contrôle pas, dit plutôt que laissé croire.
        /// </summary>
        public const string HorsControle =
            "Une CONFLUENCE (deux avals au meme point) ou une BIFURCATION (deux amonts)"
            + " n'est pas un changement de pente le long d'un parcours : c'est un noeud de"
            + " reseau, et un noeud sans ouvrage reste signale par ReseauLecture comme"
            + " canalisation non raccordee. Seule la continuite aval-amont est examinee"
            + " ici.";

        /// <summary>Libellé court d'un verdict, pour un relevé en console.</summary>
        public static string NomVerdict(VerdictRupture verdict)
        {
            switch (verdict)
            {
                case VerdictRupture.AvecRegard: return "rupture(s) avec regard";
                case VerdictRupture.OuvrageNonRegard:
                    return "rupture(s) sur un ouvrage qui n'est pas un regard";
                case VerdictRupture.SansOuvrage: return "rupture(s) SANS regard";
                case VerdictRupture.PenteNonDeclaree:
                    return "jonction(s) dont une pente n'est pas declaree";
                default: return null;
            }
        }

        /// <summary>
        /// La clé d'une rupture : les handles des deux canalisations, dans l'ordre de
        /// l'écoulement.
        ///
        /// Les handles et non le point : un point se déplace, les deux canalisations
        /// restent les mêmes. Et l'ordre compte, parce que `1A>1B` et `1B>1A` décrivent
        /// deux jonctions différentes — sur un tracé en boucle, les deux peuvent exister.
        /// </summary>
        public static string Cle(Rupture r)
        {
            if (r == null) return null;
            if (string.IsNullOrWhiteSpace(r.HandleAmont)
                || string.IsNullOrWhiteSpace(r.HandleAval)) return null;
            return r.HandleAmont.Trim() + ">" + r.HandleAval.Trim();
        }

        /// <summary>
        /// Le bilan en clair. Ne mentionne que ce qui est arrivé.
        /// </summary>
        public static string Bilan(BilanRupture b)
        {
            if (b == null) return null;

            List<string> parts = new List<string>();
            if (b.Posees > 0)
                parts.Add(Compte(b.Posees, "rupture signalee", "ruptures signalees"));
            if (b.Retirees > 0)
                parts.Add(Compte(b.Retirees, "ancienne retiree", "anciennes retirees"));
            if (b.DejaSignalees > 0)
                parts.Add(Compte(b.DejaSignalees, "deja signalee", "deja signalees"));
            if (b.Conformes > 0)
                parts.Add(Compte(b.Conformes, "rupture avec regard", "ruptures avec regard"));
            if (b.Indeterminees > 0)
                parts.Add(Compte(b.Indeterminees, "pente non declaree", "pentes non declarees"));

            if (parts.Count == 0)
            {
                return b.Relevees == 0
                    ? "Aucune rupture de pente : la pente ne change nulle part d'une"
                      + " canalisation a la suivante."
                    : "Rien a signaler.";
            }
            return string.Join(" " + Separateur + " ", parts.ToArray());
        }

        /// <summary>
        /// Pourquoi aucune rupture n'a été relevée, quand c'est le cas. Null sinon.
        ///
        /// Trois situations qui se ressemblent et ne sont pas la même : un plan sans
        /// canalisation tracée par l'extension, un plan dont aucune canalisation ne porte
        /// de pente, et un plan dont la pente est partout la même. Les confondre ferait
        /// chercher longtemps.
        /// </summary>
        public static string Explication(int relevees, int canalisations, int avecPente)
        {
            if (relevees > 0) return null;
            if (canalisations == 0)
            {
                return "Aucune polyligne ne porte de donnees de canalisation : ce plan n'a"
                     + " pas ete trace par CANALISATION, il n'y a aucune pente a comparer.";
            }
            if (avecPente == 0)
            {
                return "Aucune canalisation n'enregistre sa pente : il n'y a rien a"
                     + " comparer. CANALMODIF les enregistrera, et FILEAU applique son repli"
                     + " en attendant.";
            }
            return "La pente ne change nulle part d'une canalisation a la suivante, ou les"
                 + " canalisations ne se touchent pas bout a bout.";
        }

        private static bool MemeHandle(string a, string b)
        {
            if (string.IsNullOrWhiteSpace(a) || string.IsNullOrWhiteSpace(b)) return false;
            return string.Equals(a.Trim(), b.Trim(), StringComparison.Ordinal);
        }

        /// <summary>Le séparateur des cotes du plan : le point médian du gabarit.</summary>
        private const string Separateur = "·";

        /// <summary>
        /// Une pente à UNE décimale, point décimal, culture invariante — le format de
        /// `CotationRules.Format` et de `PenteRules`. Le zéro n'a pas de signe, pour la
        /// même raison qu'ailleurs : un `-0.0 %` se lit comme une contre-pente.
        /// </summary>
        private static string Nombre(double pente)
        {
            if (double.IsNaN(pente) || double.IsInfinity(pente)) return "?";
            double arrondie = Math.Round(pente, 1);
            if (arrondie == 0.0) arrondie = 0.0;
            return arrondie.ToString("0.0", CultureInfo.InvariantCulture);
        }

        private static string Compte(int n, string singulier, string pluriel)
        {
            return n.ToString(CultureInfo.InvariantCulture) + " " + (n > 1 ? pluriel : singulier);
        }
    }
}
