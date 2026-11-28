using System;
using System.Collections.Generic;
using System.Globalization;

namespace AutoCADExtensions.Modules.Canalisations
{
    /// <summary>Ce qu'un passage d'étiquetage a trouvé et fait.</summary>
    public sealed class BilanEtiquetage
    {
        /// <summary>Étiquettes posées.</summary>
        public int Posees;
        /// <summary>Canalisations qui en portaient déjà une, et qu'on a laissées.</summary>
        public int DejaEtiquetees;
        /// <summary>Anciennes étiquettes retirées avant d'en reposer une.</summary>
        public int Retirees;
        /// <summary>Polylignes sans données de canalisation : rien à écrire dessus.</summary>
        public int SansDonnees;
        /// <summary>Tracés trop courts pour porter une flèche.</summary>
        public int TropCourtes;
    }

    /// <summary>
    /// L'étiquetage automatique des diamètres sur le plan.
    ///
    /// **Pourquoi c'est utile.** Une canalisation tracée par `CANALISATION` reçoit sa
    /// flèche et son étiquette `PVCØ125` au moment du tracé. Mais un plan réel en perd en
    /// route : une étiquette effacée à la main, une canalisation copiée par `OFFSETAROD`
    /// ou par un `COPIER` d'AutoCAD, un Ø modifié par une édition directe des XData. Le
    /// plan porte alors des canalisations muettes, et rien ne le dit.
    ///
    /// Ce passage les retrouve toutes et les étiquette — par le MÊME code que
    /// `CANALISATION` (`PoserFleche`), pour que les étiquettes posées après coup soient
    /// identiques à celles posées au tracé.
    ///
    /// **Le lien étiquette ↔ canalisation existe déjà** : chaque étiquette porte le
    /// *handle* de sa polyligne dans ses XData (`AUTOCADEXT_FLECHE`), ce qui a été fait
    /// pour que `CANALMODIF` retrouve la bonne. C'est ce même lien qui permet ici de
    /// savoir, sans ambiguïté, quelle canalisation est déjà étiquetée — là où chercher
    /// « un bloc près du milieu » tomberait faux dès que deux canalisations se croisent.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class EtiquetageRules
    {
        /// <summary>
        /// Les canalisations à étiqueter, dans l'ordre où elles ont été lues.
        ///
        /// En mode normal, celles qui n'ont pas déjà une étiquette. En mode
        /// <paramref name="toutRefaire"/>, toutes — ce qui sert quand un Ø a changé sans
        /// que l'étiquette suive, cas qu'on ne peut pas détecter autrement : l'étiquette
        /// ne porte que le handle de sa canalisation, pas le diamètre qu'elle affichait.
        ///
        /// Les doublons de la liste d'entrée sont écartés : une même polyligne lue deux
        /// fois ne doit pas recevoir deux étiquettes.
        /// </summary>
        public static List<string> AEtiqueter(IList<string> canalisations,
                                              ICollection<string> dejaEtiquetees,
                                              bool toutRefaire)
        {
            List<string> sortie = new List<string>();
            if (canalisations == null) return sortie;

            HashSet<string> vus = new HashSet<string>(StringComparer.Ordinal);
            foreach (string h in canalisations)
            {
                if (string.IsNullOrWhiteSpace(h)) continue;
                string k = h.Trim();
                if (!vus.Add(k)) continue;
                if (!toutRefaire && dejaEtiquetees != null && dejaEtiquetees.Contains(k))
                    continue;
                sortie.Add(k);
            }
            return sortie;
        }

        /// <summary>
        /// Combien de canalisations portaient déjà une étiquette, parmi celles lues.
        /// Compté sur les handles DÉDOUBLONNÉS, pour que le bilan et la liste à étiqueter
        /// parlent du même ensemble.
        /// </summary>
        public static int DejaEtiquetees(IList<string> canalisations,
                                         ICollection<string> dejaEtiquetees)
        {
            if (canalisations == null || dejaEtiquetees == null) return 0;
            HashSet<string> vus = new HashSet<string>(StringComparer.Ordinal);
            int n = 0;
            foreach (string h in canalisations)
            {
                if (string.IsNullOrWhiteSpace(h)) continue;
                string k = h.Trim();
                if (!vus.Add(k)) continue;
                if (dejaEtiquetees.Contains(k)) n++;
            }
            return n;
        }

        /// <summary>
        /// Le bilan en clair. Ne mentionne que ce qui est arrivé : un plan déjà en ordre
        /// ne doit pas produire une liste de zéros.
        ///
        /// Rend un message même quand rien n'a été fait — « rien à étiqueter » est une
        /// réponse, et c'est souvent la bonne.
        /// </summary>
        public static string Bilan(BilanEtiquetage b)
        {
            if (b == null) return null;

            List<string> parts = new List<string>();
            if (b.Posees > 0) parts.Add(Compte(b.Posees, "étiquette posée", "étiquettes posées"));
            if (b.Retirees > 0) parts.Add(Compte(b.Retirees, "ancienne retirée", "anciennes retirées"));
            if (b.DejaEtiquetees > 0)
                parts.Add(Compte(b.DejaEtiquetees, "déjà étiquetée", "déjà étiquetées"));
            if (b.TropCourtes > 0)
                parts.Add(Compte(b.TropCourtes, "tracé trop court", "tracés trop courts"));
            if (b.SansDonnees > 0)
                parts.Add(Compte(b.SansDonnees, "polyligne sans données",
                                 "polylignes sans données"));

            if (parts.Count == 0) return "Rien à étiqueter : aucune canalisation trouvée.";
            return string.Join(" · ", parts.ToArray());
        }

        /// <summary>
        /// Ce que les polylignes sans données veulent dire, quand il y en a. Null sinon.
        ///
        /// Ce n'est pas une anomalie en soi : un plan contient des polylignes qui ne sont
        /// pas des canalisations. Mais s'il n'y a QUE cela, c'est que le plan n'a pas été
        /// tracé par l'extension, et le dire évite de chercher longtemps pourquoi rien ne
        /// s'étiquette.
        /// </summary>
        public static string Explication(BilanEtiquetage b)
        {
            if (b == null || b.SansDonnees == 0) return null;

            bool aucuneCanalisation = b.Posees == 0 && b.DejaEtiquetees == 0
                                   && b.TropCourtes == 0;
            if (aucuneCanalisation)
            {
                return "Aucune polyligne ne porte de données de canalisation : ce plan n'a"
                     + " pas été tracé par CANALISATION. Un Ø ne peut pas être deviné d'un"
                     + " simple trait — il n'y a rien à étiqueter.";
            }
            return "Les polylignes sans données sont laissées telles quelles : toutes les"
                 + " polylignes d'un plan ne sont pas des canalisations.";
        }

        private static string Compte(int n, string singulier, string pluriel)
        {
            return n.ToString(CultureInfo.InvariantCulture) + " " + (n > 1 ? pluriel : singulier);
        }
    }
}
