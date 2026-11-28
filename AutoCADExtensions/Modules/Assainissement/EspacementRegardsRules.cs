using System;
using System.Collections.Generic;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Ce que vaut l'espacement de deux regards de visite consécutifs.</summary>
    public enum VerdictEspacement
    {
        /// <summary>Longueur inexploitable : rien à juger.</summary>
        Indeterminee,
        /// <summary>Le chemin n'aboutit à aucun regard de visite à l'aval.</summary>
        SansAval,
        /// <summary>Dans le standard CEREMA de 50 m.</summary>
        DansLeStandard,
        /// <summary>Au-delà du standard de 50 m, sous le maximum de 80 m.</summary>
        AuDelaDuStandard,
        /// <summary>Au-delà du maximum de 80 m.</summary>
        AuDelaDuMaximum
    }

    /// <summary>
    /// Une portée entre deux regards de visite consécutifs, telle que le réseau la donne.
    /// </summary>
    public sealed class PorteeEntreRegards
    {
        /// <summary>Repère du regard de visite amont.</summary>
        public string Amont;
        /// <summary>Repère du regard de visite aval, ou null si le chemin n'y aboutit pas.</summary>
        public string Aval;
        /// <summary>Longueur DÉVELOPPÉE cumulée (m), NaN si un tronçon n'en a pas.</summary>
        public double Longueur = double.NaN;
        /// <summary>
        /// Les ouvrages traversés qui ne sont PAS des regards de visite — grilles,
        /// caniveaux, tés. Ils ne coupent pas la portée, et c'est tout le point.
        /// </summary>
        public List<string> Traverses = new List<string>();
        /// <summary>Le parcours a rebouclé sur lui-même : le réseau se mord la queue.</summary>
        public bool Boucle;
        /// <summary>Les canalisations parcourues, dans l'ordre, par leur rang d'entrée.</summary>
        public List<int> Canaux = new List<int>();
    }

    /// <summary>Ce qu'un contrôle d'espacement a trouvé et fait.</summary>
    public sealed class BilanEspacement
    {
        /// <summary>Cotes posées.</summary>
        public int Posees;
        /// <summary>Portées qui en portaient déjà une, et qu'on a laissées.</summary>
        public int DejaCotees;
        /// <summary>Anciennes cotes retirées avant d'en reposer une.</summary>
        public int Retirees;
        /// <summary>Portées sans longueur exploitable.</summary>
        public int SansLongueur;
        /// <summary>Portées dont l'ancrage n'a pas pu être placé.</summary>
        public int SansPosition;
    }

    /// <summary>
    /// Le contrôle de la distance entre regards de visite.
    ///
    /// **Les seuils, et leurs sources.** Deux textes donnent le même maximum, et l'un
    /// ajoute un standard :
    ///
    /// | Seuil | Valeur | Source |
    /// |---|---|---|
    /// | Maximum | **80 m** | CEREMA 2014 p. 15-16 (« regard de visite tous les 80 m maxi ») ; F70-I §2.7.3 p. 35, fixé au CCTP, pour les regards `DN/ID ≥ 1000` (NF EN 476 / NF EN 752) |
    /// | Standard | **50 m** | CEREMA 2014 p. 15-16 (« standard 50 m ») |
    ///
    /// Le maximum n'a **pas** besoin de la condition de diamètre : la règle CEREMA est
    /// énoncée sans elle, et c'est F70-I qui l'attache aux regards visitables. La
    /// qualification cite donc CEREMA dans tous les cas, et F70-I en plus quand les deux
    /// regards sont visitables — ce que le passage sait déjà juger (voir
    /// <see cref="RegardCoteRules"/>).
    ///
    /// **La distance se mesure LE LONG DU RÉSEAU**, pas à vol d'oiseau : c'est la longueur
    /// développée cumulée des canalisations, celle que `ReseauLecture` relève déjà et que
    /// `COUPE` et `COTATION Canalisation` utilisent. Deux regards à 70 m à vol d'oiseau
    /// peuvent être séparés par 95 m de collecteur courbe, et c'est le collecteur qu'on
    /// cure.
    ///
    /// **Une grille ne coupe pas une portée.** La règle parle de **regards de visite** —
    /// ceux par lesquels un homme ou un furet entre. Une grille, un caniveau, un té de
    /// visite ne sont pas des regards de visite : le parcours les TRAVERSE, et les compte.
    /// Un collecteur `R1 → G1 → R2` de 120 m est donc une portée de 120 m entre deux
    /// regards, et non deux portées de 60 m. C'est la lecture qui rend le contrôle utile ;
    /// la lecture inverse le rendrait complaisant.
    ///
    /// **Ce qui n'est PAS fait ici, et pourquoi.** La même règle CEREMA demande aussi « un
    /// regard à chaque changement de pente/direction ». Ce n'est pas une distance, et les
    /// deux cas butent sur une question que les sources ne tranchent pas : à partir de
    /// quel angle y a-t-il « changement de direction » ? Un collecteur courbe en change
    /// continûment sans qu'aucun coude existe. Le seuil n'étant pas dans les sources
    /// dépouillées, ce contrôle est laissé de côté plutôt que fondé sur un angle inventé.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class EspacementRegardsRules
    {
        /// <summary>
        /// Distance maximale entre deux regards de visite consécutifs : **80 m**.
        /// CEREMA 2014 p. 15-16 ; F70-I §2.7.3 p. 35 (CCTP) pour `DN/ID ≥ 1000`.
        /// </summary>
        public const double MaximumM = 80.0;

        /// <summary>
        /// Espacement standard : **50 m**. CEREMA 2014 p. 15-16. Ce n'est pas un maximum,
        /// c'est l'usage — même distinction qu'entre la cible AROD de pente et le plancher
        /// normatif.
        /// </summary>
        public const double StandardM = 50.0;

        /// <summary>
        /// Garde-fou du parcours : au plus 200 portées rendues.
        ///
        /// Un réseau mal tracé peut présenter des embranchements en cascade, et chaque
        /// embranchement multiplie les chemins. La borne évite qu'un plan douteux fasse
        /// tourner la commande sans fin ; elle est très au-delà de ce qu'un plan réel
        /// produit, et le dépassement est DIT plutôt que silencieux.
        /// </summary>
        public const int MaxPortees = 200;

        /// <summary>
        /// Les portées entre regards de visite consécutifs, en suivant le sens
        /// d'écoulement.
        ///
        /// Part de chaque regard de visite et descend le réseau, en cumulant les longueurs
        /// développées, jusqu'au regard de visite suivant. Les ouvrages qui ne sont pas des
        /// regards de visite sont traversés et relevés.
        ///
        /// <paramref name="regards"/> est l'ensemble des repères qui SONT des regards de
        /// visite — la casse est ignorée, comme partout dans le réseau. Le découpage entre
        /// « regard » et « autre ouvrage » est laissé à l'appelant : c'est une question de
        /// repère, et le préfixe vit dans la configuration, qui n'est pas pure.
        ///
        /// Un embranchement produit une portée par branche. Une boucle est coupée et
        /// signalée : sans cela le parcours tournerait indéfiniment.
        /// </summary>
        public static List<PorteeEntreRegards> Portees(IList<string> ouvrages,
                                                        IList<CanalFilEau> canaux,
                                                        ICollection<string> regards)
        {
            List<PorteeEntreRegards> sortie = new List<PorteeEntreRegards>();
            if (ouvrages == null || canaux == null) return sortie;

            HashSet<string> estRegard = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (regards != null)
            {
                foreach (string r in regards)
                {
                    if (!string.IsNullOrWhiteSpace(r)) estRegard.Add(r.Trim());
                }
            }

            // Les canalisations sortantes de chaque ouvrage, par rang d'entrée — le rang
            // sert à l'appelant pour retrouver la polyligne.
            Dictionary<string, List<int>> sortantes =
                new Dictionary<string, List<int>>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < canaux.Count; i++)
            {
                CanalFilEau c = canaux[i];
                if (c == null || string.IsNullOrWhiteSpace(c.AmontId)) continue;
                string k = c.AmontId.Trim();
                List<int> liste;
                if (!sortantes.TryGetValue(k, out liste))
                {
                    liste = new List<int>();
                    sortantes[k] = liste;
                }
                liste.Add(i);
            }

            HashSet<string> departsVus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (string brut in ouvrages)
            {
                if (string.IsNullOrWhiteSpace(brut)) continue;
                string depart = brut.Trim();
                if (!estRegard.Contains(depart)) continue;
                if (!departsVus.Add(depart)) continue;

                List<int> premiers;
                if (!sortantes.TryGetValue(depart, out premiers)) continue;

                foreach (int premier in premiers)
                {
                    if (sortie.Count >= MaxPortees) return sortie;
                    Descendre(depart, premier, canaux, sortantes, estRegard, sortie);
                }
            }
            return sortie;
        }

        /// <summary>
        /// Descend depuis un regard par une canalisation donnée, jusqu'au regard suivant.
        /// Un embranchement empile les suites ; une boucle est coupée.
        /// </summary>
        private static void Descendre(string depart, int premier, IList<CanalFilEau> canaux,
                                       Dictionary<string, List<int>> sortantes,
                                       HashSet<string> estRegard,
                                       List<PorteeEntreRegards> sortie)
        {
            Stack<PorteeEntreRegards> pile = new Stack<PorteeEntreRegards>();
            pile.Push(Amorce(depart, premier, canaux));

            while (pile.Count > 0)
            {
                if (sortie.Count >= MaxPortees) return;
                PorteeEntreRegards p = pile.Pop();

                string ici = canaux[p.Canaux[p.Canaux.Count - 1]].AvalId;
                ici = ici == null ? string.Empty : ici.Trim();

                // Arrivé sur un regard : la portée est close.
                if (estRegard.Contains(ici))
                {
                    p.Aval = ici;
                    sortie.Add(p);
                    continue;
                }

                // Un ouvrage qui n'est pas un regard de visite ne coupe pas la portée.
                p.Traverses.Add(ici);

                List<int> suites;
                if (!sortantes.TryGetValue(ici, out suites) || suites.Count == 0)
                {
                    // Le chemin s'arrête sans regard aval. Ce n'est pas une portée, mais
                    // c'est une information : on la rend, qualifiée SansAval.
                    sortie.Add(p);
                    continue;
                }

                foreach (int suivant in suites)
                {
                    // Une boucle : le réseau se mord la queue. On coupe et on le dit,
                    // sinon le parcours ne s'arrêterait jamais.
                    if (p.Canaux.Contains(suivant))
                    {
                        PorteeEntreRegards b = Copie(p);
                        b.Boucle = true;
                        sortie.Add(b);
                        continue;
                    }
                    PorteeEntreRegards s = Copie(p);
                    s.Canaux.Add(suivant);
                    s.Longueur = Cumul(s.Longueur, canaux[suivant]);
                    pile.Push(s);
                }
            }
        }

        private static PorteeEntreRegards Amorce(string depart, int premier,
                                                  IList<CanalFilEau> canaux)
        {
            PorteeEntreRegards p = new PorteeEntreRegards { Amont = depart, Longueur = 0.0 };
            p.Canaux.Add(premier);
            p.Longueur = Cumul(p.Longueur, canaux[premier]);
            return p;
        }

        private static PorteeEntreRegards Copie(PorteeEntreRegards p)
        {
            PorteeEntreRegards c = new PorteeEntreRegards
            {
                Amont = p.Amont,
                Aval = p.Aval,
                Longueur = p.Longueur,
                Boucle = p.Boucle
            };
            c.Traverses.AddRange(p.Traverses);
            c.Canaux.AddRange(p.Canaux);
            return c;
        }

        /// <summary>
        /// Cumule une longueur. Un tronçon sans longueur exploitable rend le total NaN, et
        /// c'est la bonne réponse : une portée sous-estimée se dirait conforme à tort.
        /// </summary>
        private static double Cumul(double total, CanalFilEau c)
        {
            if (double.IsNaN(total)) return double.NaN;
            if (c == null) return double.NaN;
            double l = c.Longueur;
            if (double.IsNaN(l) || double.IsInfinity(l) || l < 0) return double.NaN;
            return total + l;
        }

        // ═════════════════════════════════════════════════════════════════════════
        //  Le verdict
        // ═════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Le verdict d'une portée. L'ordre des cas compte : un chemin qui n'aboutit à
        /// aucun regard n'est pas une portée trop longue, c'est une portée qui n'existe
        /// pas — et une longueur inexploitable ne se juge pas du tout.
        /// </summary>
        public static VerdictEspacement Juger(PorteeEntreRegards p)
        {
            if (p == null) return VerdictEspacement.Indeterminee;
            if (double.IsNaN(p.Longueur) || double.IsInfinity(p.Longueur))
                return VerdictEspacement.Indeterminee;
            if (p.Boucle || string.IsNullOrWhiteSpace(p.Aval))
                return VerdictEspacement.SansAval;

            if (p.Longueur > MaximumM + Eps) return VerdictEspacement.AuDelaDuMaximum;
            if (p.Longueur > StandardM + Eps) return VerdictEspacement.AuDelaDuStandard;
            return VerdictEspacement.DansLeStandard;
        }

        /// <summary>
        /// Le texte de la cote : `R1 - R2 · 62.40 m · au-dela du standard de 50 m`.
        ///
        /// Ce qu'elle porte, et pourquoi :
        /// - les **deux repères** et la longueur **développée**, toujours ;
        /// - les ouvrages **traversés** quand il y en a, parce que c'est ce qui explique
        ///   une portée longue : `R1 - R2 (par G1)` ;
        /// - le verdict quand il en est un. Au-delà du maximum, la source est citée : c'est
        ///   la seule non-conformité des cinq cas, et elle se défend sur le plan.
        ///
        /// Null quand il n'y a rien à coter — longueur inexploitable, ou chemin sans regard
        /// aval : ce dernier est une anomalie de tracé, pas une distance, et il se dit en
        /// console.
        /// </summary>
        public static string Texte(PorteeEntreRegards p)
        {
            VerdictEspacement v = Juger(p);
            if (v == VerdictEspacement.Indeterminee || v == VerdictEspacement.SansAval)
                return null;

            string t = p.Amont + " - " + p.Aval;
            if (p.Traverses.Count > 0)
                t += " (par " + string.Join(", ", p.Traverses.ToArray()) + ")";
            t += " " + Separateur + " " + Nombre(p.Longueur) + " m";

            if (v == VerdictEspacement.AuDelaDuMaximum)
            {
                t += " " + Separateur + " au-dela du maximum de " + Seuil(MaximumM)
                   + " m (CEREMA 2014)";
            }
            else if (v == VerdictEspacement.AuDelaDuStandard)
            {
                t += " " + Separateur + " au-dela du standard de " + Seuil(StandardM) + " m";
            }
            return t;
        }

        /// <summary>
        /// Ce que le verdict signifie, en clair, pour la console.
        /// <paramref name="deuxVisitables"/> dit si les DEUX regards de la portée sont
        /// visitables au sens de NF EN 476 : c'est la condition sous laquelle F70-I §2.7.3
        /// attache le maximum, et la citer à tort serait aussi faux que l'omettre.
        /// </summary>
        public static string Explication(VerdictEspacement verdict, bool deuxVisitables)
        {
            switch (verdict)
            {
                case VerdictEspacement.AuDelaDuMaximum:
                    return "Au-dela du maximum de " + Seuil(MaximumM) + " m entre deux"
                         + " regards de visite (CEREMA 2014 p.15-16)."
                         + (deuxVisitables
                            ? " Les deux regards etant visitables (DN/ID >= 1000), F70-I"
                              + " S2.7.3 p.35 le fixe aussi au CCTP."
                            : " F70-I S2.7.3 enonce ce maximum pour les regards DN/ID"
                              + " >= 1000 ; ici c'est la regle CEREMA, enoncee sans"
                              + " condition de dimension, qui s'applique.");
                case VerdictEspacement.AuDelaDuStandard:
                    return "Sous le maximum de " + Seuil(MaximumM) + " m mais au-dela de"
                         + " l'espacement standard de " + Seuil(StandardM) + " m (CEREMA"
                         + " 2014 p.15-16). Le standard n'est pas un maximum : c'est"
                         + " l'usage.";
                case VerdictEspacement.SansAval:
                    return "Chemin qui n'aboutit a aucun regard de visite : un collecteur"
                         + " doit se terminer sur un regard, sans quoi il n'est pas"
                         + " curable. Verifier le sens des traces (il va du premier point"
                         + " vers le dernier) et le raccordement de l'aval.";
                case VerdictEspacement.Indeterminee:
                    return "Longueur inexploitable sur au moins un troncon : la portee"
                         + " n'est pas jugee. Une portee sous-estimee se dirait conforme a"
                         + " tort.";
                default:
                    return null;
            }
        }

        /// <summary>
        /// Ce que le passage ne contrôle PAS, dit une fois plutôt que laissé croire.
        /// </summary>
        public const string HorsControle =
            "La meme regle CEREMA demande aussi un regard a CHAQUE changement de pente ou"
            + " de direction. Ce controle n'est pas fait : les sources depouillees ne"
            + " disent pas a partir de quel angle il y a changement de direction, et un"
            + " collecteur courbe en change continument sans qu'aucun coude existe. Le"
            + " fonder sur un angle invente vaudrait moins que de le dire.";

        /// <summary>Libellé court d'un verdict, pour un relevé en console.</summary>
        public static string NomVerdict(VerdictEspacement verdict)
        {
            switch (verdict)
            {
                case VerdictEspacement.DansLeStandard: return "dans le standard de 50 m";
                case VerdictEspacement.AuDelaDuStandard: return "au-dela du standard de 50 m";
                case VerdictEspacement.AuDelaDuMaximum: return "au-dela du maximum de 80 m";
                case VerdictEspacement.SansAval: return "sans regard aval";
                case VerdictEspacement.Indeterminee: return "longueur inexploitable";
                default: return null;
            }
        }

        /// <summary>
        /// La clé d'une portée, pour la retrouver d'un passage à l'autre : les repères
        /// parcourus, dans l'ordre de l'écoulement — `R1>G1>R2`.
        ///
        /// Les repères et non les handles : une portée n'est pas une entité du dessin,
        /// c'est un chemin. Le `>` rappelle que le sens compte — `R2>R1` serait une autre
        /// portée, et sur un réseau mal tracé les deux peuvent exister.
        ///
        /// Les ouvrages traversés **font partie de la clé**, et non seulement les deux
        /// bouts : deux chemins différents peuvent relier les mêmes regards, et une clé
        /// réduite aux bouts n'en coterait qu'un. Deux canalisations strictement
        /// parallèles entre les mêmes ouvrages donneraient encore la même clé — cas assez
        /// rare pour être accepté, et assez dit pour ne pas surprendre.
        /// </summary>
        public static string Cle(PorteeEntreRegards p)
        {
            if (p == null || string.IsNullOrWhiteSpace(p.Amont)
                || string.IsNullOrWhiteSpace(p.Aval)) return null;

            List<string> bouts = new List<string>();
            bouts.Add(p.Amont.Trim());
            foreach (string t in p.Traverses)
            {
                if (!string.IsNullOrWhiteSpace(t)) bouts.Add(t.Trim());
            }
            bouts.Add(p.Aval.Trim());
            return string.Join(">", bouts.ToArray());
        }

        /// <summary>
        /// Le bilan en clair. Ne mentionne que ce qui est arrivé.
        /// </summary>
        public static string Bilan(BilanEspacement b)
        {
            if (b == null) return null;

            List<string> parts = new List<string>();
            if (b.Posees > 0) parts.Add(Compte(b.Posees, "cote posee", "cotes posees"));
            if (b.Retirees > 0)
                parts.Add(Compte(b.Retirees, "ancienne retiree", "anciennes retirees"));
            if (b.DejaCotees > 0) parts.Add(Compte(b.DejaCotees, "deja cotee", "deja cotees"));
            if (b.SansLongueur > 0)
                parts.Add(Compte(b.SansLongueur, "sans longueur exploitable",
                                 "sans longueur exploitable"));
            if (b.SansPosition > 0)
                parts.Add(Compte(b.SansPosition, "sans ancrage", "sans ancrage"));

            if (parts.Count == 0)
                return "Rien a controler : aucune portee entre deux regards de visite.";
            return string.Join(" " + Separateur + " ", parts.ToArray());
        }

        /// <summary>
        /// Pourquoi il n'y a aucune portée à contrôler, quand c'est le cas. Null sinon.
        ///
        /// Un plan peut avoir des ouvrages et des canalisations sans qu'aucune portée
        /// existe : si aucun ouvrage n'est un REGARD de visite — un plan de grilles et de
        /// caniveaux — le contrôle n'a pas d'objet, et le dire évite de chercher.
        /// </summary>
        public static string Explication(int portees, int ouvrages, int regards)
        {
            if (portees > 0) return null;
            if (ouvrages == 0) return null;
            if (regards == 0)
            {
                return "Aucun ouvrage de repere R sur ce plan : la distance entre regards de"
                     + " VISITE n'a pas d'objet sur un plan de grilles, de caniveaux ou de"
                     + " tes de visite.";
            }
            return "Aucune portee : les regards de visite de ce plan ne sont pas relies"
                 + " entre eux par des canalisations orientees de l'un vers l'autre."
                 + " Verifier le sens des traces.";
        }

        /// <summary>Le séparateur des cotes du plan : le point médian du gabarit.</summary>
        private const string Separateur = "·";

        private const double Eps = 1e-9;

        private static string Nombre(double metres)
        {
            return metres.ToString("0.00", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Un SEUIL, sans décimales inutiles : `80` et non `80.00`.
        ///
        /// Les deux formats ne disent pas la même chose. Une longueur mesurée se donne au
        /// centimètre — `92.40 m` — parce que c'est un relevé ; un seuil de règlement est
        /// un nombre rond, et l'écrire `80.00 m` laisserait croire à une précision que le
        /// texte n'a pas.
        /// </summary>
        private static string Seuil(double metres)
        {
            return metres.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private static string Compte(int n, string singulier, string pluriel)
        {
            return n.ToString(CultureInfo.InvariantCulture) + " " + (n > 1 ? pluriel : singulier);
        }
    }
}
