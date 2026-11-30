using System;
using System.Collections.Generic;
using System.Globalization;
using AutoCADExtensions.Modules.Canalisations;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// À quel point un tronçon demandera de l'entretien — un **classement**, pas une
    /// périodicité.
    /// </summary>
    public enum PrioriteEntretien
    {
        /// <summary>Rien à classer : données manquantes ou hors réseau gravitaire.</summary>
        Indeterminee = 0,
        /// <summary>Entretien courant : l'écoulement s'auto-cure.</summary>
        Courante = 1,
        /// <summary>Entretien renforcé : le dépôt se formera, ou s'est déjà formé.</summary>
        Renforcee = 2,
        /// <summary>Entretien soutenu : le dépôt est à peu près assuré.</summary>
        Soutenue = 3
    }

    /// <summary>Ce qu'un passage de contrôle d'entretien a trouvé.</summary>
    public sealed class BilanEntretien
    {
        /// <summary>Canalisations examinées.</summary>
        public int Examinees;
        /// <summary>Canalisations classées.</summary>
        public int Classees;
        /// <summary>Comptes par priorité.</summary>
        public Dictionary<PrioriteEntretien, int> Priorites =
            new Dictionary<PrioriteEntretien, int>();
        /// <summary>Les tronçons à entretien soutenu, par leur repère amont.</summary>
        public List<string> Soutenus = new List<string>();
        /// <summary>Les tronçons à entretien renforcé, par leur repère amont.</summary>
        public List<string> Renforces = new List<string>();
        /// <summary>Observations de dépôt non marquées : le classement est alors incomplet.</summary>
        public int ObservationsNonMarquees;
    }

    /// <summary>
    /// La fréquence d'entretien — et le constat qui ouvre ce passage est qu'**elle n'est
    /// pas dans les sources**.
    ///
    /// **Le dépouillement a été exhaustif, et il est négatif.** Cherchées : « tous les N »,
    /// « N fois par an », « N mois », « annuellement », « périodique ». Le référentiel
    /// entier ne porte que **trois** quantités de temps, et aucune n'est une période
    /// d'entretien :
    ///
    /// | Quantité trouvée | Ce que c'est |
    /// |---|---|
    /// | **3 mois** | la validité d'un devis |
    /// | **6 mois** | la durée de stockage d'un liner de chemisage, sous 25 °C |
    /// | « **tous les 80 m** » | l'espacement des regards — une **distance**, pas une fréquence |
    ///
    /// La troisième est le piège : c'est le seul « tous les » du corpus, et il ne parle pas
    /// de temps. Aucune périodicité d'entretien n'est donc inventée ici.
    ///
    /// **Ce qui est là, en revanche, c'est l'obligation.** Et elle est documentée avec
    /// soin : `constat_article_index.md` donne l'article d'entretien **territoire par
    /// territoire** — treize territoires plus CPS et VGP —, avec son titre. Mais l'article
    /// dépend de la **commune**, donc du territoire, qui est une donnée du **dossier** et
    /// non du dessin : ce passage nomme l'obligation et dit où trouver l'article, il ne le
    /// choisit pas.
    ///
    /// **Les installations les plus concernées ne sont pas sur le plan.** Le bac à graisse
    /// et le séparateur à hydrocarbures ont leur propre article d'entretien dans chaque
    /// règlement — et **aucun symbole dans le gabarit**. L'extension ne peut donc pas les
    /// détecter. Le dépouillement a d'ailleurs réservé un faux ami de plus :
    /// `BranchementRules.Separateur` est un **tiret**, le séparateur d'un libellé.
    ///
    /// **Alors ce que le plan sait dire, c'est l'ordre, pas la période.** Un tronçon sous
    /// la vitesse d'auto-curage déposera, et redéposera après chaque curage : son entretien
    /// sera plus fréquent, quelle que soit la périodicité que le marché finira par fixer.
    /// Le classement est donc **dérivé** de <see cref="CurageRules.Juger"/> et des dépôts
    /// **constatés** — et c'est tout le propos : **le plan ne dit pas tous les combien, il
    /// dit lesquels d'abord.**
    ///
    /// **Et le dépouillement a confirmé trois valeurs déjà en place.** Le fichier
    /// d'auto-curage restitue le guide CEREMA 2014, source **indépendante** de celles qui
    /// ont servi aux passages précédents, et il donne les mêmes nombres :
    ///
    /// | Valeur | Déjà implémentée dans | CEREMA 2014 |
    /// |---|---|---|
    /// | regards tous les **80 m** maxi, **50 m** standard | <see cref="EspacementRegardsRules"/> | p. 15-16 |
    /// | pente mini **0,2 %** en EU, **0,3 %** en EP/unitaire | <see cref="PenteRules"/> | p. 15 et 16, d'après INT 77-284 |
    /// | un regard à **chaque changement de pente ou de direction** | <see cref="ChangementDirectionRules"/>, <see cref="RupturePenteRules"/> | p. 15-16 |
    ///
    /// Une concordance n'est pas une preuve, mais deux sources qui ne se sont pas copiées
    /// et qui tombent sur les mêmes nombres, cela se dit. Le banc en fait des témoins.
    ///
    /// **Ce passage ne dessine rien**, douzième de suite.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class EntretienRules
    {
        /// <summary>
        /// La priorité d'entretien d'un tronçon, dérivée de son auto-curage et des dépôts
        /// constatés.
        ///
        /// Le **constat** l'emporte sur la **prédiction** quand il est plus grave : un
        /// dépôt relevé à l'ITV est un fait, la vitesse calculée n'est qu'une attente. Mais
        /// un tronçon conforme **où un dépôt a été vu** reste renforcé, car le dépôt y est
        /// quand même — c'est alors un apport extérieur, pas un défaut de pente.
        /// </summary>
        public static PrioriteEntretien Priorite(VerdictAutoCurage auto, bool depotConstate)
        {
            PrioriteEntretien predite;
            switch (auto)
            {
                case VerdictAutoCurage.SousExtremeRigueur:
                case VerdictAutoCurage.SansEcoulement:
                    predite = PrioriteEntretien.Soutenue;
                    break;
                case VerdictAutoCurage.SousSeuil:
                    predite = PrioriteEntretien.Renforcee;
                    break;
                case VerdictAutoCurage.Conforme:
                case VerdictAutoCurage.Abrasion:
                    predite = PrioriteEntretien.Courante;
                    break;
                default:
                    predite = PrioriteEntretien.Indeterminee;
                    break;
            }

            if (!depotConstate) return predite;
            return predite > PrioriteEntretien.Renforcee
                ? predite : PrioriteEntretien.Renforcee;
        }

        /// <summary>Libellé d'une priorité.</summary>
        public static string NomPriorite(PrioriteEntretien p)
        {
            switch (p)
            {
                case PrioriteEntretien.Soutenue: return "entretien soutenu";
                case PrioriteEntretien.Renforcee: return "entretien renforce";
                case PrioriteEntretien.Courante: return "entretien courant";
                case PrioriteEntretien.Indeterminee: return "non classe";
                default: return null;
            }
        }

        /// <summary>Ce que la priorité signifie. Null quand elle se suffit.</summary>
        public static string Explication(PrioriteEntretien p)
        {
            switch (p)
            {
                case PrioriteEntretien.Soutenue:
                    return "Pente nulle, contre-pente, ou vitesse sous le plancher de "
                         + Seuil(CurageRules.VitesseExtremeRigueurMs) + " m/s : le depot"
                         + " est a peu pres assure et redeposera apres chaque curage. C'est"
                         + " la pente qu'il faut reprendre, pas l'entretien qu'il faut"
                         + " multiplier -- et tant qu'elle n'est pas reprise, l'entretien"
                         + " porte la charge.";
                case PrioriteEntretien.Renforcee:
                    return "Vitesse sous le seuil d'auto-curage, ou depot deja constate :"
                         + " le depot se formera, ou se forme deja. L'entretien y sera plus"
                         + " frequent qu'ailleurs, quelle que soit la periodicite que le"
                         + " marche fixera.";
                case PrioriteEntretien.Courante:
                    return null;
                case PrioriteEntretien.Indeterminee:
                    return "Diametre, pente ou nature d'effluent manquants : le classement"
                         + " ne se fait pas. CANALMODIF enregistre les donnees, FILEAU cale"
                         + " les fils d'eau.";
                default:
                    return null;
            }
        }

        /// <summary>
        /// Une ligne de classement. Rend null pour un entretien courant ou non classé :
        /// un classement n'a d'intérêt que pour ce qui sort de l'ordinaire.
        /// </summary>
        public static string Ligne(string repere, PrioriteEntretien p, double vitesseMs,
                                   bool depotConstate)
        {
            if (p != PrioriteEntretien.Soutenue && p != PrioriteEntretien.Renforcee)
                return null;

            string r = (repere ?? string.Empty).Trim();
            string t = (r.Length == 0 ? "" : r + " " + Separateur + " ") + NomPriorite(p);

            if (!double.IsNaN(vitesseMs))
                t += " " + Separateur + " " + Nombre(vitesseMs) + " m/s";
            if (depotConstate)
                t += " " + Separateur + " depot CONSTATE a l'ITV";
            return t;
        }

        /// <summary>
        /// Le refus, dit d'emblée : la fréquence n'est pas dans les sources, et voici ce
        /// que le dépouillement a trouvé à la place.
        /// </summary>
        public const string FrequenceNonSpecifiee =
            "LA FREQUENCE D'ENTRETIEN N'EST PAS DANS LES SOURCES, et le depouillement a ete"
            + " exhaustif : « tous les N », « N fois par an », « N mois »,"
            + " « annuellement », « periodique ». Le referentiel entier ne porte que TROIS"
            + " quantites de temps, et aucune n'est une periode d'entretien -- 3 MOIS, la"
            + " validite d'un devis ; 6 MOIS, la duree de stockage d'un liner de chemisage ;"
            + " et « TOUS LES 80 M », l'espacement des regards, qui est une DISTANCE et non"
            + " une frequence. Cette derniere est le piege : c'est le seul « tous les » du"
            + " corpus, et il ne parle pas de temps. Aucune periodicite n'est donc inventee"
            + " ici.";

        /// <summary>L'obligation d'entretien, et pourquoi le plan ne choisit pas l'article.</summary>
        public const string ObligationParTerritoire =
            "CE QUI EST LA, C'EST L'OBLIGATION, et elle est documentee avec soin :"
            + " constat_article_index.md donne l'article d'entretien TERRITOIRE PAR"
            + " TERRITOIRE -- treize territoires plus CPS et VGP --, avec son titre"
            + " (« SURVEILLANCE, ENTRETIEN, REPARATIONS », « OBLIGATION D'ENTRETIEN DES"
            + " OUVRAGES TECHNIQUES »...). Mais l'article depend de la COMMUNE, donc du"
            + " territoire, qui est une donnee du DOSSIER et non du dessin. Ce passage nomme"
            + " l'obligation et dit ou trouver l'article ; il ne le choisit pas. Le"
            + " reglement de l'EPT prime localement, comme partout dans ce module.";

        /// <summary>
        /// Les installations les plus concernées n'ont pas de symbole — et le faux ami du
        /// dépouillement.
        /// </summary>
        public const string PretraitementAbsentDuPlan =
            "LES INSTALLATIONS LES PLUS CONCERNEES N'ETAIENT PAS SUR LE PLAN, ET ELLES Y"
            + " SONT DEPUIS. Le bac a graisse et le separateur a hydrocarbures ont leur"
            + " propre article d'entretien dans chaque reglement, et ce passage disait"
            + " qu'ils n'avaient AUCUN SYMBOLE dans le gabarit -- c'etait vrai, et ce ne"
            + " l'est plus : COTATION SYMbole pose « Separateur graisses »,"
            + " « Separateur fecules » et « Separateur hydrocarbures » sur"
            + " A600-ELEMENT ASSAINISSEMENT. Ce n'etait donc pas un oubli de code, c'etait"
            + " le gabarit qui n'en portait pas, et la charte a tranche. Un faux ami de"
            + " plus, au passage, et celui-la n'a pas bouge : la seule occurrence de"
            + " « Separateur » dans l'extension est BranchementRules.Separateur, qui vaut un"
            + " TIRET -- c'est le separateur d'un libelle. Il fallait le verifier avant de"
            + " conclure.";

        /// <summary>Ce que le plan sait dire à la place : l'ordre.</summary>
        public const string LOrdrePasLaPeriode =
            "ALORS CE QUE LE PLAN SAIT DIRE, C'EST L'ORDRE, PAS LA PERIODE. Un troncon sous"
            + " la vitesse d'auto-curage deposera, et redeposera apres chaque curage : son"
            + " entretien sera plus frequent, quelle que soit la periodicite que le marche"
            + " finira par fixer. Le classement est donc DERIVE de COTATION CUrage et des"
            + " depots CONSTATES a l'ITV, et c'est tout le propos : LE PLAN NE DIT PAS TOUS"
            + " LES COMBIEN, IL DIT LESQUELS D'ABORD.";

        /// <summary>
        /// Les trois valeurs que le dépouillement a confirmées depuis une source
        /// indépendante.
        /// </summary>
        public static string Concordance()
        {
            return "CONCORDANCE : le fichier d'auto-curage restitue le guide CEREMA 2014,"
                 + " source INDEPENDANTE de celles qui ont servi aux passages precedents, et"
                 + " il donne les MEMES nombres. Regards tous les "
                 + Seuil(EspacementRegardsRules.MaximumM) + " m maxi, "
                 + Seuil(EspacementRegardsRules.StandardM) + " m standard (p.15-16) : ce que"
                 + " COTATION Espacement applique deja. Pente mini "
                 + Seuil(PenteRules.MiniEnterreEauxUsees) + " % en eaux usees et "
                 + Seuil(PenteRules.MiniEnterreEauxPluviales) + " % en pluvial/unitaire"
                 + " (d'apres INT 77-284) : ce que COTATION Pentes applique deja. Et un"
                 + " regard a CHAQUE changement de pente ou de direction : ce que COTATION"
                 + " Direction et COTATION Rupture controlent deja. Une concordance n'est"
                 + " pas une preuve, mais deux sources qui ne se sont pas copiees et qui"
                 + " tombent sur les memes nombres, cela se dit. Le meme fichier note en"
                 + " revanche « pente mini par diametre : NON TROUVE » sous forme de table"
                 + " -- il n'y a donc pas de bareme fin a esperer.";
        }

        /// <summary>Ce que ce passage ne dit pas.</summary>
        public const string HorsControle =
            "Hors de portee. La periodicite elle-meme, bien sur. Mais aussi : le cout d'un"
            + " entretien recurrent (il faudrait une periodicite pour le multiplier), le"
            + " contrat d'exploitation, qui entretient quoi entre le proprietaire et le"
            + " territoire -- la limite de propriete le decide et le reglement l'ecrit --,"
            + " et l'etat actuel du reseau au-dela des observations portees au plan. Ce"
            + " passage classe les troncons par besoin d'entretien ; il ne planifie rien.";

        /// <summary>Pourquoi ce passage ne dessine rien.</summary>
        public const string PourquoiAucunDessin =
            "Ce passage ne DESSINE rien, douzieme de suite, et pour une raison plus nette"
            + " que d'habitude : un classement d'entretien n'est pas une donnee du plan de"
            + " recolement. Il vit dans le rapport et dans le contrat d'exploitation. Les"
            + " causes qu'il invoque, elles, sont deja dessinees -- la pente par COTATION"
            + " Pentes, les depots par DEFAUT.";

        /// <summary>
        /// Le classement, dit en clair. Null quand il n'y a rien à classer.
        /// </summary>
        public static string Classement(BilanEntretien b)
        {
            if (b == null || b.Classees == 0) return null;

            int soutenus = Compte(b.Priorites, PrioriteEntretien.Soutenue);
            int renforces = Compte(b.Priorites, PrioriteEntretien.Renforcee);
            if (soutenus == 0 && renforces == 0)
            {
                return "Tous les troncons classes relevent de l'entretien COURANT : aucun"
                     + " n'est sous la vitesse d'auto-curage, et aucun depot n'est"
                     + " constate.";
            }

            List<string> parts = new List<string>();
            if (soutenus > 0)
            {
                parts.Add(Compte(soutenus, "a entretien SOUTENU", "a entretien SOUTENU")
                          + Noms(b.Soutenus));
            }
            if (renforces > 0)
            {
                parts.Add(Compte(renforces, "a entretien RENFORCE", "a entretien RENFORCE")
                          + Noms(b.Renforces));
            }

            string t = "A ENTRETENIR D'ABORD : " + string.Join(" ; ", parts.ToArray()) + ".";

            if (b.ObservationsNonMarquees > 0)
            {
                t += " ATTENTION, INCOMPLET : "
                   + Compte(b.ObservationsNonMarquees,
                            "observation de depot n'est pas marquee",
                            "observations de depot ne sont pas marquees")
                   + ", donc un troncon peut etre classe trop bas.";
            }
            return t;
        }

        /// <summary>Le bilan en clair.</summary>
        public static string Bilan(BilanEntretien b)
        {
            if (b == null) return null;
            if (b.Examinees == 0)
                return "Rien a classer : aucune canalisation du reseau.";
            if (b.Classees == 0)
            {
                return "Aucun troncon classable : il manque les diametres, les pentes, ou"
                     + " les deux.";
            }
            int hors = Compte(b.Priorites, PrioriteEntretien.Soutenue)
                     + Compte(b.Priorites, PrioriteEntretien.Renforcee);
            return b.Classees.ToString(CultureInfo.InvariantCulture)
                 + " troncon(s) classe(s), dont "
                 + hors.ToString(CultureInfo.InvariantCulture)
                 + " au-dela de l'entretien courant.";
        }

        /// <summary>Le séparateur des cotes du plan : le point médian du gabarit.</summary>
        private const string Separateur = "·";

        /// <summary>Combien de tronçons sont nommés avant de compter le reste.</summary>
        private const int MaxVus = 6;

        private static string Noms(IList<string> reperes)
        {
            if (reperes == null || reperes.Count == 0) return "";
            int montre = reperes.Count > MaxVus ? MaxVus : reperes.Count;
            List<string> cites = new List<string>();
            for (int i = 0; i < montre; i++) cites.Add(reperes[i]);
            string t = " (" + string.Join(", ", cites.ToArray());
            if (reperes.Count > montre)
            {
                t += " et " + (reperes.Count - montre).ToString(CultureInfo.InvariantCulture)
                   + " autre" + (reperes.Count - montre > 1 ? "s" : "");
            }
            return t + ")";
        }

        private static int Compte(Dictionary<PrioriteEntretien, int> d, PrioriteEntretien p)
        {
            int n;
            return d != null && d.TryGetValue(p, out n) ? n : 0;
        }

        private static string Nombre(double v)
        {
            double a = Math.Round(v, 2);
            if (a == 0.0) a = 0.0;
            return a.ToString("0.00", CultureInfo.InvariantCulture);
        }

        private static string Seuil(double v)
        {
            return v.ToString("0.##", CultureInfo.InvariantCulture);
        }

        private static string Compte(int n, string singulier, string pluriel)
        {
            return n.ToString(CultureInfo.InvariantCulture) + " " + (n > 1 ? pluriel : singulier);
        }
    }
}
