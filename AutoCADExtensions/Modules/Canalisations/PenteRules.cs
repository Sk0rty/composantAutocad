using System;
using System.Globalization;

namespace AutoCADExtensions.Modules.Canalisations
{
    /// <summary>Ce que vaut une pente, jugée sur le référentiel AROD.</summary>
    public enum VerdictPente
    {
        /// <summary>Aucune pente enregistrée : il n'y a rien à juger.</summary>
        NonDeclaree,
        /// <summary>Le fil d'eau REMONTE : l'écoulement se fait à l'envers.</summary>
        ContrePente,
        /// <summary>Pente nulle : l'écoulement ne se fait pas.</summary>
        Nulle,
        /// <summary>Sous le plancher normatif applicable.</summary>
        SousLeMinimum,
        /// <summary>Au-dessus du plancher, sous la cible de conception AROD.</summary>
        SousLaCible,
        /// <summary>Dans la cible de conception AROD, 2 à 3 %.</summary>
        DansLaCible,
        /// <summary>Au-delà de la cible. Le référentiel ne plafonne pas la pente.</summary>
        AuDelaDeLaCible,
        /// <summary>Réseau non gravitaire : la pente n'a pas d'objet.</summary>
        SansObjet
    }

    /// <summary>Ce qu'un passage de cotation des pentes a trouvé et fait.</summary>
    public sealed class BilanCotePente
    {
        /// <summary>Cotes posées.</summary>
        public int Posees;
        /// <summary>Canalisations qui en portaient déjà une, et qu'on a laissées.</summary>
        public int DejaCotees;
        /// <summary>Anciennes cotes retirées avant d'en reposer une.</summary>
        public int Retirees;
        /// <summary>Canalisations dont la pente n'est pas à coter : non déclarée, ou sans objet.</summary>
        public int SansPente;
        /// <summary>Tracés trop courts pour porter une cote.</summary>
        public int TropCourtes;
    }

    /// <summary>
    /// Juger une pente — la cotation automatique des pentes sur le plan.
    ///
    /// **Pourquoi c'est utile.** La pente est enregistrée dans les XData de chaque portion
    /// de canalisation depuis `CANALISATION` et `CANALMODIF`, et `CanalisationRules`
    /// l'écrit noir sur blanc : « deux portions qui ne diffèrent que par leur pente
    /// portent la MÊME étiquette, puisque **le plan n'affiche pas la pente** ». La donnée
    /// est donc dans le dessin et **invisible** — une contre-pente peut s'y trouver sans
    /// que rien ne le dise.
    ///
    /// **Les seuils, et leurs sources.** Tous relevés dans
    /// `arod-ecosystem/skills/arod-prescriptions/references/` :
    ///
    /// | Seuil | Valeur | Source |
    /// |---|---|---|
    /// | Cible de conception AROD | 2 à 3 % | `regles_conception.md` §1 — « règle métier imposée par AROD », fourchette de BONNE PRATIQUE |
    /// | Minimum en élévation (bâtiment) | 1 % | DTU 60.11 P2 §6.1 (raccordement) et §6.3 (collecteurs), p. 16 |
    /// | Minimum enterré, eaux usées | 0,2 % | CEREMA 2014 p. 15, d'après INT 77-284 |
    /// | Minimum enterré, EP et unitaire | 0,3 % | CEREMA 2014 p. 16, d'après INT 77-284 |
    ///
    /// Le référentiel insiste sur deux choses que ce fichier respecte :
    ///
    /// - la cible AROD est **plus exigeante** que les planchers normatifs, qui sont « des
    ///   planchers, pas des cibles ». Une pente de 1,5 % en bâtiment est donc *conforme*
    ///   et *sous la cible* : ce sont deux énoncés différents, et le libellé les
    ///   distingue ;
    /// - **aucun barème fin Ø → pente** n'existe dans les sources dépouillées
    ///   (`coefficients_rugosite_auto-curage.md` : « non trouvé sous forme de table »). Le
    ///   minimum ne dépend donc PAS du diamètre ici, et en inventer un serait une
    ///   invention sans autorité.
    ///
    /// **Ce qui n'est pas tranché, et qui est donc dit.** Pour une canalisation enterrée,
    /// le référentiel distingue le réseau *public* (minima CEREMA) du *privatif* (où le
    /// DTU 60.11 s'applique), et prévient que le règlement d'assainissement de l'EPT
    /// impose souvent ~3 % à un branchement. Les XData d'une canalisation ne disent pas si
    /// elle est publique ou privative : la commande cite donc le minimum du réseau public
    /// et **signale la réserve**, au lieu de choisir à la place de l'opérateur.
    ///
    /// **Aucun plafond.** Le référentiel ne limite pas la pente d'une canalisation ; il
    /// plafonne la VITESSE à 4 m/s (CEREMA p. 15-16), ce qui n'est pas la même grandeur et
    /// demande un débit pour être évalué. Une pente au-delà de 3 % est donc rapportée comme
    /// hors cible, et **pas** comme un défaut.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class PenteRules
    {
        /// <summary>
        /// Bas de la cible de conception AROD : **2 %**. `regles_conception.md` §1, règle
        /// métier AROD.
        /// </summary>
        public const double CibleMin = 2.0;

        /// <summary>Haut de la cible de conception AROD : **3 %**. Même source.</summary>
        public const double CibleMax = 3.0;

        /// <summary>
        /// Minimum en élévation, donc dans le bâtiment : **1 %**. DTU 60.11 P2, §6.1
        /// (conduites de raccordement) et §6.3 (collecteurs), p. 16 — les deux donnent la
        /// même valeur, d'où une seule constante.
        /// </summary>
        public const double MiniElevation = 1.0;

        /// <summary>
        /// Minimum d'un réseau enterré d'eaux usées : **0,2 %** (2 ‰). CEREMA 2014 p. 15,
        /// d'après INT 77-284.
        /// </summary>
        public const double MiniEnterreEauxUsees = 0.2;

        /// <summary>
        /// Minimum d'un réseau enterré d'eaux pluviales ou unitaire : **0,3 %** (3 ‰).
        /// CEREMA 2014 p. 16, d'après INT 77-284.
        /// </summary>
        public const double MiniEnterreEauxPluviales = 0.3;

        /// <summary>Vrai pour une situation enterrée, supposée comprise.</summary>
        public static bool EstEnterree(Situation situation)
        {
            return situation == Situation.Enterree || situation == Situation.SupposeeEnterree;
        }

        /// <summary>
        /// Le minimum applicable, en % descendants, et la source à citer. NaN quand la
        /// pente n'a pas d'objet — l'eau potable est sous pression, elle ne s'écoule pas
        /// par gravité.
        /// </summary>
        public static double Minimum(PipeType type, Situation situation, out string source)
        {
            source = null;
            if (type == PipeType.EauPotable) return double.NaN;

            if (!EstEnterree(situation))
            {
                source = "DTU 60.11 P2 §6.1 et §6.3";
                return MiniElevation;
            }
            if (type == PipeType.EauxUsees)
            {
                source = "CEREMA 2014 (INT 77-284)";
                return MiniEnterreEauxUsees;
            }
            source = "CEREMA 2014 (INT 77-284)";
            return MiniEnterreEauxPluviales;
        }

        /// <summary>
        /// Le verdict d'une pente, en % descendants (positif = descendant, la convention
        /// des XData comme celle de <c>CoupeRules.PenteReelle</c>).
        ///
        /// L'ordre des cas compte : une contre-pente est une contre-pente avant d'être
        /// « sous le minimum », et une pente nulle n'est pas une pente faible — dans les
        /// deux cas le défaut n'est pas d'être insuffisant, c'est que rien ne coule.
        /// </summary>
        public static VerdictPente Juger(double pente, PipeType type, Situation situation)
        {
            if (double.IsNaN(pente) || double.IsInfinity(pente)) return VerdictPente.NonDeclaree;
            if (type == PipeType.EauPotable) return VerdictPente.SansObjet;

            if (pente < -Eps) return VerdictPente.ContrePente;
            if (Math.Abs(pente) <= Eps) return VerdictPente.Nulle;

            string source;
            double mini = Minimum(type, situation, out source);
            if (!double.IsNaN(mini) && pente < mini - Eps) return VerdictPente.SousLeMinimum;

            if (pente < CibleMin - Eps) return VerdictPente.SousLaCible;
            if (pente > CibleMax + Eps) return VerdictPente.AuDelaDeLaCible;
            return VerdictPente.DansLaCible;
        }

        /// <summary>
        /// Le texte de la cote : `p = 2.0 %`, suivi de ce qui mérite d'être lu sur le plan.
        ///
        /// Le format du nombre est celui de <c>CotationRules.Format</c> — une décimale,
        /// point décimal, culture invariante. Deux façons d'écrire une pente finiraient par
        /// différer, et un banc le vérifie.
        ///
        /// Ce que la cote porte, et pourquoi :
        /// - **dans la cible** → la valeur seule. Rien à ajouter ;
        /// - **hors cible** → la cible rappelée, parce qu'un nombre seul ne dit pas s'il
        ///   est bon ;
        /// - **sous le minimum** → le minimum ET sa source : c'est la seule
        ///   non-conformité normative des sept cas, et elle se défend sur le plan ;
        /// - **nulle** ou **contre-pente** → dit en mots. Un `-0.8 %` passe inaperçu, un
        ///   « CONTRE-PENTE » non ;
        /// - **non déclarée** ou **sans objet** → null, il n'y a rien à coter.
        /// </summary>
        public static string Libelle(double pente, PipeType type, Situation situation)
        {
            VerdictPente v = Juger(pente, type, situation);
            if (v == VerdictPente.NonDeclaree || v == VerdictPente.SansObjet) return null;

            string valeur = "p = " + Nombre(pente) + " %";

            switch (v)
            {
                case VerdictPente.ContrePente:
                    return valeur + " CONTRE-PENTE";
                case VerdictPente.Nulle:
                    return valeur + " PENTE NULLE";
                case VerdictPente.SousLeMinimum:
                    string source;
                    double mini = Minimum(type, situation, out source);
                    return valeur + " (mini " + Nombre(mini) + " % " + source + ")";
                case VerdictPente.SousLaCible:
                case VerdictPente.AuDelaDeLaCible:
                    return valeur + " (cible AROD " + Nombre(CibleMin) + "-"
                         + Nombre(CibleMax) + " %)";
                default:
                    return valeur;
            }
        }

        /// <summary>
        /// La même cote, suivie de la pente RÉELLE quand elle diffère de celle déclarée.
        ///
        /// `CoupeRules.PenteReelle` se décrit elle-même comme un CONTRÔLE : « elle doit
        /// retomber sur la pente saisie, et un écart signale un diamètre qui change ou une
        /// profondeur verrouillée ». Quand les deux divergent, le plan doit montrer les
        /// deux — la déclarée est l'intention, la réelle est ce que les profondeurs calées
        /// donnent. N'en afficher qu'une serait choisir laquelle mentir.
        /// </summary>
        public static string Libelle(double penteDeclaree, double penteReelle,
                                     PipeType type, Situation situation)
        {
            string b = Libelle(penteDeclaree, type, situation);
            if (b == null) return null;

            // Deux conditions, et non une. `EcartVisible` dit si les deux pentes
            // DIFFERENT -- et une pente inconnue differe bien d'une pente declaree, comme
            // dans `CanalisationRules.MemePente`. Mais afficher un second nombre demande
            // de l'avoir : quand le reseau n'a pas de profondeurs a ces deux bouts, il n'y
            // a pas de contradiction a montrer, seulement un calcul qui n'a pas eu lieu.
            if (double.IsNaN(penteReelle) || double.IsInfinity(penteReelle)) return b;
            if (!EcartVisible(penteDeclaree, penteReelle)) return b;
            return b + " \u00b7 reel " + Nombre(penteReelle) + " %";
        }

        /// <summary>
        /// Deux pentes diffèrent VISIBLEMENT quand elles ne s'écrivent pas pareil, c'est-
        /// à-dire une fois arrondies à la décimale du libellé.
        ///
        /// Pas de tolérance inventée, donc : le seuil est celui de l'affichage. Afficher
        /// « p = 2.0 %  ·  reel 2.0 % » serait du bruit, et se taire sur 2,0 contre 2,4
        /// serait cacher l'écart que `PenteReelle` est faite pour révéler.
        ///
        /// Une pente absente des deux côtés ne diffère pas ; une seule des deux, si — même
        /// raisonnement que <c>CanalisationRules.MemePente</c>, et pour la même raison :
        /// toute comparaison avec NaN est fausse.
        /// </summary>
        public static bool EcartVisible(double a, double b)
        {
            bool na = double.IsNaN(a) || double.IsInfinity(a);
            bool nb = double.IsNaN(b) || double.IsInfinity(b);
            if (na && nb) return false;
            if (na || nb) return true;
            return !string.Equals(Nombre(a), Nombre(b), StringComparison.Ordinal);
        }

        /// <summary>
        /// Ce qu'il faut savoir du verdict, en clair, pour la console — et non pour le
        /// plan, qui n'a pas la place. Null quand le verdict se suffit.
        ///
        /// La réserve de l'enterré est ici : les XData ne disent pas si la canalisation est
        /// publique ou privative, et le référentiel n'applique pas les mêmes planchers aux
        /// deux.
        /// </summary>
        public static string Explication(VerdictPente verdict, PipeType type,
                                         Situation situation)
        {
            switch (verdict)
            {
                case VerdictPente.ContrePente:
                    return "Le fil d'eau remonte : l'ecoulement se fait a l'envers."
                         + " C'est la pente qui est en cause, pas la cote.";
                case VerdictPente.Nulle:
                    return "Pente nulle : l'ecoulement ne se fait pas.";
                case VerdictPente.SousLeMinimum:
                    string source;
                    double mini = Minimum(type, situation, out source);
                    string texte = "Sous le minimum de " + Nombre(mini) + " % ("
                                 + source + ").";
                    if (EstEnterree(situation)) texte += " " + ReserveEnterree;
                    return texte;
                case VerdictPente.SousLaCible:
                    string s2;
                    double m2 = Minimum(type, situation, out s2);
                    return "Conforme au plancher de " + Nombre(m2) + " % (" + s2 + ") mais"
                         + " sous la cible AROD de " + Nombre(CibleMin) + " a "
                         + Nombre(CibleMax) + " %, qui est une bonne pratique plus"
                         + " exigeante que les minima normatifs."
                         + (EstEnterree(situation) ? " " + ReserveEnterree : "");
                case VerdictPente.AuDelaDeLaCible:
                    return "Au-dela de la cible AROD. Le referentiel ne PLAFONNE pas la"
                         + " pente : il plafonne la vitesse a 4 m/s (CEREMA 2014), ce qui"
                         + " demande un debit pour etre evalue. Ce n'est donc pas un"
                         + " defaut.";
                case VerdictPente.NonDeclaree:
                    return "Aucune pente enregistree : CANALMODIF en enregistrera une, et"
                         + " FILEAU applique son repli en attendant.";
                case VerdictPente.SansObjet:
                    return "Eau potable : le reseau est sous pression, la pente n'a pas"
                         + " d'objet.";
                default:
                    return null;
            }
        }

        /// <summary>
        /// La réserve de l'enterré, dite une fois pour toutes : le référentiel ne donne pas
        /// les mêmes planchers au réseau public et au privatif, et le dessin ne dit pas
        /// lequel c'est.
        /// </summary>
        public const string ReserveEnterree =
            "Minimum du reseau PUBLIC : une canalisation enterree privative releve du DTU"
            + " 60.11 (1 %), et le reglement d'assainissement de l'EPT impose souvent ~3 %"
            + " a un branchement. Le dessin ne dit pas de quoi il s'agit.";

        /// <summary>
        /// Le bilan en clair. Ne mentionne que ce qui est arrivé : un plan déjà coté ne
        /// doit pas produire une liste de zéros.
        /// </summary>
        public static string Bilan(BilanCotePente b)
        {
            if (b == null) return null;

            System.Collections.Generic.List<string> parts =
                new System.Collections.Generic.List<string>();
            if (b.Posees > 0) parts.Add(Compte(b.Posees, "cote posee", "cotes posees"));
            if (b.Retirees > 0)
                parts.Add(Compte(b.Retirees, "ancienne retiree", "anciennes retirees"));
            if (b.DejaCotees > 0) parts.Add(Compte(b.DejaCotees, "deja cotee", "deja cotees"));
            if (b.SansPente > 0)
                parts.Add(Compte(b.SansPente, "sans pente a coter", "sans pente a coter"));
            if (b.TropCourtes > 0)
                parts.Add(Compte(b.TropCourtes, "trace trop court", "traces trop courts"));

            if (parts.Count == 0) return "Rien a coter : aucune canalisation trouvee.";
            return string.Join(" \u00b7 ", parts.ToArray());
        }

        private static string Compte(int n, string singulier, string pluriel)
        {
            return n.ToString(CultureInfo.InvariantCulture) + " " + (n > 1 ? pluriel : singulier);
        }

        /// <summary>Libellé court d'un verdict, pour un relevé en console.</summary>
        public static string NomVerdict(VerdictPente verdict)
        {
            switch (verdict)
            {
                case VerdictPente.ContrePente: return "contre-pente";
                case VerdictPente.Nulle: return "pente nulle";
                case VerdictPente.SousLeMinimum: return "sous le minimum";
                case VerdictPente.SousLaCible: return "sous la cible AROD";
                case VerdictPente.DansLaCible: return "dans la cible AROD";
                case VerdictPente.AuDelaDeLaCible: return "au-dela de la cible";
                case VerdictPente.NonDeclaree: return "pente non declaree";
                case VerdictPente.SansObjet: return "sans objet";
                default: return null;
            }
        }

        /// <summary>
        /// La marge des comparaisons, en points de pourcentage. `1e-9`, comme partout
        /// ailleurs dans le dépôt : une pente lue dans des XData a pu faire un
        /// aller-retour en flottant.
        /// </summary>
        private const double Eps = 1e-9;

        /// <summary>
        /// Une pente à UNE décimale, point décimal, culture invariante — le format de
        /// `CotationRules.Format`. Un dessin partagé ne doit pas changer de libellé selon
        /// les réglages régionaux de qui l'ouvre.
        ///
        /// **Et le zéro n'a pas de signe.** Une pente de −1e−12 arrondie à la décimale est
        /// nulle, et `(-1e-12).ToString("0.0")` écrit `-0.0` : un moins devant un zéro, qui
        /// se lit comme une contre-pente alors que c'est une pente nulle. Le signe se lit
        /// donc sur la valeur ARRONDIE. Troisième fois que ce piège se présente, après le
        /// dénivelé de `CotationRules.Format` et la profondeur absolue des cotes de
        /// profondeur — et le banc l'a attrapé ici aussi.
        /// </summary>
        private static string Nombre(double pente)
        {
            double arrondie = Math.Round(pente, 1);
            if (arrondie == 0.0) arrondie = 0.0;
            return arrondie.ToString("0.0", CultureInfo.InvariantCulture);
        }
    }
}
