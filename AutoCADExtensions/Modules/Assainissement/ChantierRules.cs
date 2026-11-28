using System;
using System.Collections.Generic;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Une habilitation que le nota du bordereau AROD exige du personnel.</summary>
    public enum Habilitation
    {
        /// <summary>Intervention à proximité des réseaux.</summary>
        AIPR,
        /// <summary>Travail en espaces confinés.</summary>
        CATEC,
        /// <summary>Amiante, sous-section 4.</summary>
        SS4
    }

    /// <summary>Ce que le plan permet de dire du forfait de Poste 0.</summary>
    public enum VerdictForfait
    {
        /// <summary>Non renseigné : rien à comparer.</summary>
        NonRenseigne,
        /// <summary>Sous la fourchette observée.</summary>
        SousLaFourchette,
        /// <summary>Dans la fourchette observée.</summary>
        DansLaFourchette,
        /// <summary>Au-dessus de la fourchette observée.</summary>
        AuDessusDeLaFourchette
    }

    /// <summary>Ce qu'un passage de relevé d'installation de chantier a trouvé.</summary>
    public sealed class BilanChantier
    {
        /// <summary>Canalisations enterrées.</summary>
        public int Enterrees;
        /// <summary>Canalisations en fibrociment (amiante-ciment).</summary>
        public int Amiante;
        /// <summary>Ouvrages où un agent doit descendre (visitables ou sur harnais).</summary>
        public int AccesHumain;
        /// <summary>Ouvrages examinés.</summary>
        public int Ouvrages;
        /// <summary>Canalisations examinées.</summary>
        public int Examinees;
        /// <summary>Longueur développée enterrée (m).</summary>
        public double LongueurM;
    }

    /// <summary>
    /// L'installation de chantier : ce que le référentiel en dit, ce qu'il n'en dit pas, et
    /// les trois **habilitations** que le plan permet de déterminer.
    ///
    /// **Ce passage commence par un refus**, et il faut le lire avant le reste. La
    /// **signalisation de chantier** proprement dite — panneaux, balisage, alternat,
    /// distances d'implantation, barrières, cônes — **n'est dans aucune source dépouillée
    /// de cet écosystème**. Pas un panneau, pas une distance, pas un prix unitaire. Le
    /// dépouillement a été complet : la seule occurrence du mot « cône » dans
    /// `prix_base.json` désigne des **cônes de réduction de canalisation**. L'autorité en la
    /// matière est l'instruction interministérielle sur la signalisation routière et les
    /// manuels de chantier qui en découlent ; ils ne sont pas dans le référentiel AROD, et
    /// un schéma de balisage inventé ici serait exactement le genre de valeur fabriquée que
    /// la maison s'interdit. Ce n'est pas une limite du code, c'est l'état des sources.
    ///
    /// **Ce qu'elles portent, en revanche, est substantiel.** Le bordereau AROD a un
    /// « Poste 0 — Amenée et repli de chantier », sept lignes toutes au **forfait, quantité
    /// 1**, dont la demande d'autorisations administratives et de **DICT**, les frais de
    /// stationnement, et la protection et le nettoyage. Son métré est **nul** par
    /// construction — « forfait unique fonction de la taille du chantier, **observé 300 à
    /// 1500 EUR** ». Le plan ne peut donc pas le calculer, mais il peut **le situer** : un
    /// forfait hors de cette fourchette mérite une question.
    ///
    /// **Et le nota du bordereau donne trois habilitations** — « personnel agréé **AIPR,
    /// CATEC, SS4** » —, que le plan sait rattacher à sa propre géométrie :
    ///
    /// | Habilitation | Déclenchée par | Ce que le plan lit |
    /// |---|---|---|
    /// | **AIPR** | intervention à proximité des réseaux | toute canalisation **enterrée** |
    /// | **CATEC** | travail en espaces confinés | tout ouvrage où un agent **descend** : visitable, et *a fortiori* sur harnais |
    /// | **SS4** | amiante | toute canalisation en **fibrociment** (code matériau `FC`) |
    ///
    /// Les trois seuils sont **empruntés et non redéfinis** : l'accès humain vient de
    /// <see cref="RegardCoteRules.Acces"/>, donc des 1000 et 800 mm de la NF EN 476 que
    /// `COTATION Regards` applique déjà ; le fibrociment vient du code `FC` de la
    /// bibliothèque de produits, qui porte en propre la mention « **AMIANTE — diagnostic
    /// obligatoire avant dépose** » (décret 96-1133, interdiction 1997).
    ///
    /// **Le harnais est plus confiné, pas moins.** Entre 800 et 1000 mm, l'accès est
    /// « exceptionnel avec harnais » : c'est précisément une descente en espace confiné, et
    /// le harnais en est l'équipement. CATEC s'applique donc aux deux cas, et l'exclure du
    /// second aurait été lire le barème à l'envers.
    ///
    /// **Ce passage ne dessine rien**, septième de suite : une habilitation n'est pas une
    /// cote.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class ChantierRules
    {
        /// <summary>
        /// Le bas de la fourchette observée du forfait de Poste 0 : **300 EUR**
        /// (`comprehension_devis_travaux.md` : « forfait unique fonction de la taille du
        /// chantier (observé 300 à 1500 EUR) »).
        ///
        /// C'est une **observation**, pas un barème : elle sert à situer, pas à calculer.
        /// </summary>
        public const double ForfaitMiniEuro = 300.0;

        /// <summary>Le haut de la fourchette observée : **1500 EUR**.</summary>
        public const double ForfaitMaxiEuro = 1500.0;

        /// <summary>
        /// Le prix du stationnement : **80 EUR/jour** (`prix_base.md`, « stationnement |
        /// jour | 80 »).
        ///
        /// La ligne figure dans le bloc **Personnel** du fichier, dont la description est
        /// « main-d'oeuvre AROD/intérim, tarif jour » : un stationnement n'y est pas à sa
        /// place, et le classeur le confirme en listant « chef AROD, aide AROD, aide
        /// intérim, **stationnement** » parmi les sous-parties *personnel* de chaque
        /// feuille de coût. L'anomalie est **signalée** et le prix employé tel quel : son
        /// unité, elle, ne fait aucun doute.
        /// </summary>
        public const double StationnementEuroJour = 80.0;

        /// <summary>
        /// Le code matériau du fibrociment : **`FC`**
        /// (`bibliotheque_produits.json`, « Fibrociment (amiante-ciment) »).
        /// </summary>
        public const string MateriauAmiante = "FC";

        /// <summary>
        /// Cette canalisation est-elle en fibrociment, donc susceptible de contenir de
        /// l'amiante ?
        ///
        /// Comparaison sur le **code** et non sur un libellé : c'est `FC` que le plan
        /// enregistre. Insensible à la casse et aux espaces ; faux pour un matériau absent,
        /// parce qu'un matériau inconnu n'est pas une présomption d'amiante — il faudra le
        /// renseigner.
        /// </summary>
        public static bool EstAmiante(string materiau)
        {
            if (string.IsNullOrEmpty(materiau)) return false;
            return string.Equals(materiau.Trim(), MateriauAmiante,
                                 StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Un agent doit-il descendre dans cet ouvrage ?
        ///
        /// Vrai pour un ouvrage **visitable** et pour un accès **sur harnais** : entre 800
        /// et 1000 mm, l'accès est exceptionnel mais c'est bien une descente en espace
        /// confiné, et le harnais en est l'équipement. Le barème lui-même vient de
        /// <see cref="RegardCoteRules.Acces"/> — aucun seuil n'est redéfini ici.
        /// </summary>
        public static bool AccesHumain(AccesRegard acces)
        {
            return acces == AccesRegard.Visitable || acces == AccesRegard.Harnais;
        }

        /// <summary>
        /// Les habilitations que ce plan rend nécessaires, dans l'ordre du nota du
        /// bordereau. Liste vide quand rien ne les déclenche.
        /// </summary>
        public static List<Habilitation> Habilitations(int enterrees, int accesHumain,
                                                        int amiante)
        {
            List<Habilitation> l = new List<Habilitation>();
            if (enterrees > 0) l.Add(Habilitation.AIPR);
            if (accesHumain > 0) l.Add(Habilitation.CATEC);
            if (amiante > 0) l.Add(Habilitation.SS4);
            return l;
        }

        /// <summary>Le sigle d'une habilitation.</summary>
        public static string NomHabilitation(Habilitation h)
        {
            switch (h)
            {
                case Habilitation.AIPR: return "AIPR";
                case Habilitation.CATEC: return "CATEC";
                case Habilitation.SS4: return "SS4";
                default: return null;
            }
        }

        /// <summary>Ce que l'habilitation couvre, et ce qui la déclenche sur ce plan.</summary>
        public static string PourquoiHabilitation(Habilitation h, int compte)
        {
            string n = compte.ToString(CultureInfo.InvariantCulture);
            switch (h)
            {
                case Habilitation.AIPR:
                    return "AIPR -- intervention a proximite des reseaux. Declenchee par "
                         + n + " canalisation" + (compte > 1 ? "s" : "") + " ENTERREE"
                         + (compte > 1 ? "S" : "") + " : des qu'on ouvre une tranchee, on"
                         + " travaille a proximite de reseaux, et c'est le regime de la"
                         + " DICT. Le referentiel nomme l'habilitation, pas le delai de"
                         + " declaration ni les exploitants a prevenir.";
                case Habilitation.CATEC:
                    return "CATEC -- travail en espaces confines. Declenchee par " + n
                         + " ouvrage" + (compte > 1 ? "s" : "") + " ou un agent DESCEND :"
                         + " visitable (>= " + Seuil(RegardCoteRules.VisitableMm) + " mm) ou"
                         + " sur harnais (>= " + Seuil(RegardCoteRules.HarnaisMm) + " mm),"
                         + " bareme NF EN 476 que COTATION Regards applique deja. Le"
                         + " harnais est PLUS confine, pas moins : l'en exclure aurait ete"
                         + " lire le bareme a l'envers.";
                case Habilitation.SS4:
                    return "SS4 -- amiante, sous-section 4. Declenchee par " + n
                         + " canalisation" + (compte > 1 ? "s" : "") + " en FIBROCIMENT"
                         + " (code " + MateriauAmiante + "), dont la bibliotheque de"
                         + " produits porte en propre « AMIANTE -- diagnostic OBLIGATOIRE"
                         + " avant depose » (decret 96-1133, interdiction 1997). Le"
                         + " diagnostic, lui, n'est pas une donnee du plan.";
                default:
                    return null;
            }
        }

        /// <summary>
        /// Le coût de stationnement, en euros : le prix du jour multiplié par les jours de
        /// chantier.
        ///
        /// NaN si les jours sont inconnus. Les jours viennent de
        /// <see cref="DeblaiRules.JoursTerrassement"/>, donc de la cadence de 3 m/jour du
        /// référentiel — c'est la seule durée que la géométrie donne.
        /// </summary>
        public static double CoutStationnementEuro(double jours)
        {
            if (double.IsNaN(jours) || double.IsInfinity(jours) || jours < 0)
                return double.NaN;
            return jours * StationnementEuroJour;
        }

        /// <summary>
        /// Situe un forfait de Poste 0 dans la fourchette observée. Ne **juge** pas la
        /// conformité — il n'y a pas de barème —, il situe.
        /// </summary>
        public static VerdictForfait JugerForfait(double forfaitEuro)
        {
            if (double.IsNaN(forfaitEuro) || double.IsInfinity(forfaitEuro)
                || forfaitEuro <= 0)
                return VerdictForfait.NonRenseigne;
            if (forfaitEuro < ForfaitMiniEuro - Eps) return VerdictForfait.SousLaFourchette;
            if (forfaitEuro > ForfaitMaxiEuro + Eps)
                return VerdictForfait.AuDessusDeLaFourchette;
            return VerdictForfait.DansLaFourchette;
        }

        /// <summary>Ce que ce verdict signifie. Null quand il n'y a rien à dire.</summary>
        public static string Explication(VerdictForfait verdict)
        {
            switch (verdict)
            {
                case VerdictForfait.SousLaFourchette:
                    return "Sous les " + Seuil(ForfaitMiniEuro) + " EUR du plus petit"
                         + " forfait OBSERVE. Ce n'est pas une non-conformite -- il n'y a"
                         + " pas de bareme --, c'est une question : le Poste 0 couvre sept"
                         + " lignes, dont les autorisations, la DICT, le stationnement et la"
                         + " protection.";
                case VerdictForfait.AuDessusDeLaFourchette:
                    return "Au-dessus des " + Seuil(ForfaitMaxiEuro) + " EUR du plus grand"
                         + " forfait OBSERVE. A justifier par la taille du chantier, dont le"
                         + " forfait est fonction.";
                case VerdictForfait.DansLaFourchette:
                    return "Dans la fourchette observee (" + Seuil(ForfaitMiniEuro)
                         + " a " + Seuil(ForfaitMaxiEuro) + " EUR).";
                default:
                    return null;
            }
        }

        /// <summary>
        /// Le refus, dit d'emblée : la signalisation proprement dite n'est pas dans les
        /// sources.
        /// </summary>
        public const string SignalisationAbsente =
            "LA SIGNALISATION DE CHANTIER PROPREMENT DITE N'EST PAS DANS LES SOURCES."
            + " Panneaux, balisage, alternat, distances d'implantation, barrieres, cones :"
            + " rien de tout cela ne figure dans le referentiel depouille -- ni une"
            + " quantite, ni un prix unitaire. Le depouillement a ete complet : la seule"
            + " occurrence du mot « cone » dans prix_base.json designe des CONES DE"
            + " REDUCTION DE CANALISATION. L'autorite en la matiere est l'instruction"
            + " interministerielle sur la signalisation routiere et les manuels de chantier"
            + " qui en decoulent ; ils ne sont pas dans le referentiel AROD, et un schema de"
            + " balisage invente ici serait exactement le genre de valeur fabriquee que la"
            + " maison s'interdit. Ce passage releve donc ce que les sources portent :"
            + " l'INSTALLATION de chantier et les HABILITATIONS.";

        /// <summary>Le Poste 0 du bordereau, tel qu'il est.</summary>
        public const string PosteZero =
            "POSTE 0 -- AMENEE ET REPLI DE CHANTIER, sept lignes toutes au FORFAIT,"
            + " quantite 1 : preparation du chantier ; demande d'autorisations"
            + " administratives et de DICT ; frais de stationnement ; amenee et repli de"
            + " l'equipe et du materiel ; protection et nettoyage ; realisation du"
            + " devoiement des effluents pendant les travaux ; fourniture de dossier de"
            + " recolement sur support informatique. METRE : AUCUN, par construction --"
            + " « forfait unique fonction de la taille du chantier (observe "
            + "300 a 1500 EUR) ». Le plan ne peut donc pas le CALCULER ; il peut le SITUER.";

        /// <summary>Le cantonnement, et sa condition.</summary>
        public const string Cantonnement =
            "POSTE 0bis -- CANTONNEMENT, au forfait : cabane de chantier pour la duree du"
            + " chantier (amenee + repli) et WC chimique (amenee-repli + entretien). Le"
            + " titre du poste precise lui-meme « poste NON FACTURE dans le cas ou la"
            + " copropriete peut le mettre a disposition » : c'est un forfait CONDITIONNEL,"
            + " et la condition est une negociation, pas une donnee du plan.";

        /// <summary>L'anomalie de classement du stationnement, signalée.</summary>
        public const string AnomalieStationnement =
            "ANOMALIE SIGNALEE : la ligne « stationnement | jour | 80 » figure dans le bloc"
            + " PERSONNEL de prix_base.md, dont la description est « main-d'oeuvre"
            + " AROD/interim, tarif jour ». Un stationnement n'y est pas a sa place -- mais"
            + " le classeur le confirme en listant « chef AROD, aide AROD, aide interim,"
            + " STATIONNEMENT » parmi les sous-parties PERSONNEL de chaque feuille de cout."
            + " Le prix est donc employe tel quel : son unite ne fait aucun doute, seul son"
            + " rangement surprend. Et le bordereau, lui, facture le stationnement au"
            + " FORFAIT : l'estimation a la journee est un controle de VRAISEMBLANCE de ce"
            + " forfait, pas son remplacement.";

        /// <summary>Ce que le référentiel ne permet pas de contrôler.</summary>
        public const string HorsControle =
            "Hors de portee. Outre la signalisation elle-meme : le DELAI de la DICT et les"
            + " exploitants a prevenir, le diagnostic amiante (le plan dit ou il est"
            + " OBLIGATOIRE, pas son resultat), la duree reelle du chantier au-dela de la"
            + " cadence de terrassement, l'emprise au sol des installations, et la"
            + " permission de voirie -- le referentiel nomme « autorisations"
            + " administratives » sans les enumerer, et le reglement de l'EPT prime"
            + " localement. Ce passage dit QUELLES habilitations ce plan exige et POURQUOI ;"
            + " il ne dit pas comment baliser.";

        /// <summary>Pourquoi ce passage ne dessine rien.</summary>
        public const string PourquoiAucunDessin =
            "Ce passage ne DESSINE rien, septieme de suite : une habilitation n'est pas une"
            + " cote, et un forfait non plus. Et ce qu'il serait utile de dessiner -- le"
            + " balisage -- est precisement ce que les sources ne donnent pas.";

        /// <summary>
        /// Les totaux, dits en clair. Rend null quand il n'y a rien à fournir.
        /// </summary>
        public static string Total(double longueurM, double forfaitEuro)
        {
            if (double.IsNaN(longueurM) || double.IsInfinity(longueurM)
                || longueurM <= Eps)
                return null;

            double jours = DeblaiRules.JoursTerrassement(longueurM);
            string t = Nombre(longueurM) + " m de reseau enterre, soit "
                     + Nombre(jours) + " jours de terrassement a "
                     + Seuil(DeblaiRules.CadenceTerrassementMJour) + " m/jour.";

            double cout = CoutStationnementEuro(jours);
            if (!double.IsNaN(cout))
            {
                t += " Stationnement : " + Nombre(cout) + " EUR indicatifs a "
                   + Seuil(StationnementEuroJour) + " EUR/jour.";
            }

            VerdictForfait v = JugerForfait(forfaitEuro);
            if (v != VerdictForfait.NonRenseigne)
            {
                t += " Forfait de Poste 0 annonce : " + Nombre(forfaitEuro) + " EUR -- "
                   + Explication(v);
            }
            return t;
        }

        /// <summary>Le bilan en clair. Ne mentionne que ce qui est arrivé.</summary>
        public static string Bilan(BilanChantier b)
        {
            if (b == null) return null;

            List<string> parts = new List<string>();
            if (b.Enterrees > 0)
                parts.Add(Compte(b.Enterrees, "canalisation enterree",
                                 "canalisations enterrees"));
            if (b.AccesHumain > 0)
                parts.Add(Compte(b.AccesHumain, "ouvrage a descente humaine",
                                 "ouvrages a descente humaine"));
            if (b.Amiante > 0)
                parts.Add(Compte(b.Amiante, "canalisation en fibrociment",
                                 "canalisations en fibrociment"));

            if (parts.Count == 0)
            {
                return b.Examinees == 0
                    ? "Rien a relever : aucune canalisation du reseau."
                    : "Aucune habilitation declenchee par ce plan.";
            }
            return string.Join(" " + Separateur + " ", parts.ToArray());
        }

        /// <summary>Pourquoi aucune habilitation n'est déclenchée. Null sinon.</summary>
        public static string Explication(int enterrees, int examinees)
        {
            if (enterrees > 0) return null;
            if (examinees == 0)
            {
                return "Aucune canalisation raccordee a deux ouvrages : les habilitations"
                     + " se deduisent de la situation des canalisations et de la dimension"
                     + " des ouvrages, donc du reseau. Verifier le raccordement des traces.";
            }
            return "Toutes les canalisations de ce plan sont en elevation : pas de"
                 + " tranchee, donc pas d'AIPR declenchee par le terrassement. CATEC et SS4"
                 + " restent possibles -- la descente dans un ouvrage et le fibrociment ne"
                 + " dependent pas de la situation de la canalisation.";
        }

        /// <summary>Le séparateur des cotes du plan : le point médian du gabarit.</summary>
        private const string Separateur = "·";

        private const double Eps = 1e-9;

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
