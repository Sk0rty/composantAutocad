using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using AutoCADExtensions.Modules;
using AutoCADExtensions.Modules.Canalisations;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// La pièce que le référentiel attend au pied d'une descente, **selon sa nature**.
    /// `regles_conception.md` §6.1 en prescrit deux, différentes.
    /// </summary>
    public enum PieceDePied
    {
        /// <summary>Nature non lue : rien n'est attendu, et rien n'est deviné.</summary>
        Indeterminee,
        /// <summary>Colonne de chute EU/EV → **té de visite** (Q035, Art. 34/49).</summary>
        TeDeVisite,
        /// <summary>Descente EP → **siphon de parcours** (siphon disconnecteur).</summary>
        SiphonDeParcours
    }

    /// <summary>Ce qu'un pied de descente a montré.</summary>
    public enum VerdictPied
    {
        /// <summary>Nature de la descente non lue : pas d'attendu, donc pas de verdict.</summary>
        NonControlable,
        /// <summary>La pièce attendue est là.</summary>
        Trouvee,
        /// <summary>Aucune pièce assez proche, ou aucune dans le dessin.</summary>
        Absente,
        /// <summary>Une pièce est là, mais pas de la famille attendue.</summary>
        MauvaiseFamille
    }

    /// <summary>Une descente relevée sur le plan : colonne de chute ou dauphin.</summary>
    public sealed class Descente
    {
        /// <summary>Nom du bloc, tel que lu.</summary>
        public string NomBloc;
        /// <summary>Position en plan.</summary>
        public double X;
        /// <summary>Position en plan.</summary>
        public double Y;
        /// <summary>Nature de l'effluent, quand elle a pu être lue.</summary>
        public PipeType Nature;
        /// <summary>La nature a-t-elle été lue, et non supposée ?</summary>
        public bool NatureLue;
        /// <summary>D'où vient la nature : « bloc », « etiquette », ou null.</summary>
        public string OrigineNature;
    }

    /// <summary>Une pièce de pied relevée sur le plan : té ou siphon.</summary>
    public sealed class Piece
    {
        /// <summary>Nom du bloc, tel que lu.</summary>
        public string NomBloc;
        /// <summary>Repère, quand il a été lu.</summary>
        public string Repere;
        /// <summary>Position en plan.</summary>
        public double X;
        /// <summary>Position en plan.</summary>
        public double Y;
        /// <summary>Un té de visite (y compris le siphon té).</summary>
        public bool EstTe;
        /// <summary>Un siphon de parcours (y compris le siphon té).</summary>
        public bool EstSiphon;
        /// <summary>Nature lue sur le CALQUE du té. Non lisible pour un siphon.</summary>
        public PipeType Nature;
        /// <summary>La nature a-t-elle été lue ?</summary>
        public bool NatureLue;
    }

    /// <summary>Le rapprochement d'une descente et de la pièce la plus proche.</summary>
    public sealed class Appariement
    {
        /// <summary>La descente examinée.</summary>
        public Descente Descente;
        /// <summary>La pièce la plus proche, ou null s'il n'y en a aucune.</summary>
        public Piece Proche;
        /// <summary>Distance en plan à cette pièce. NaN s'il n'y en a aucune.</summary>
        public double DistanceM = double.NaN;
        /// <summary>Ce que le référentiel attend là.</summary>
        public PieceDePied Attendue;
        /// <summary>Le verdict.</summary>
        public VerdictPied Verdict;
    }

    /// <summary>Ce qu'un passage de contrôle du té de visite a trouvé.</summary>
    public sealed class BilanTe
    {
        /// <summary>Descentes relevées.</summary>
        public List<Descente> Descentes = new List<Descente>();
        /// <summary>Pièces de pied relevées.</summary>
        public List<Piece> Pieces = new List<Piece>();
        /// <summary>Les rapprochements.</summary>
        public List<Appariement> Appariements = new List<Appariement>();
        /// <summary>Observations « té de visite fuyard » relevées au plan.</summary>
        public int FuyardsReleves;
        /// <summary>Tolérance retenue (m), ou NaN si aucune n'a été donnée.</summary>
        public double ToleranceM = double.NaN;
    }

    /// <summary>
    /// Le TÉ DE VISITE.
    ///
    /// **Le référentiel refuse lui-même d'en dire la forme, et il l'écrit.**
    /// `regles_conception.md` tient une liste intitulée « Points à compléter / confirmer
    /// (**ne pas combler en inventant**) », et son point 2 est exactement celui-ci :
    /// « **Té de visite** et siphon de parcours : **forme, garde d'eau, obligation exacte**
    /// → règlement EPT + DTU 60 ». C'est la source elle-même qui interdit de deviner ; ce
    /// passage s'y tient. Il ne contrôle donc **ni** la forme, **ni** la garde d'eau, **ni**
    /// le caractère obligatoire au-delà de ce qui est écrit.
    ///
    /// Ce qui est écrit, et qui se contrôle :
    ///
    /// ### 1. Deux pièces, deux natures — et c'est une dichotomie, pas un détail
    ///
    /// `regles_conception.md` §6.1 prescrit **deux** pièces de pied, différentes :
    ///
    /// | Au pied d'une | Pièce prescrite |
    /// |---|---|
    /// | colonne de chute **EU/EV** | **té (ou tampon) de visite/curage**, pour l'accès au curage |
    /// | descente **EP** | **siphon de parcours** (siphon disconnecteur), avant raccordement |
    ///
    /// Le gabarit porte un bloc qui satisfait les deux : **`Siphon Té`**, que la légende
    /// nomme « siphon de parcours **avec té de visite** ». Un té au pied d'une descente EP
    /// n'est donc pas la pièce prescrite — c'est un siphon qui l'est —, et le passage le
    /// dit sans le condamner : voir <see cref="MauvaiseFamilleNestPasFaute"/>.
    ///
    /// ### 2. La présence, et un défaut de questionnaire qui en dit long
    ///
    /// **Q035 : « Absence de té de visite en pied de chute des colonnes ? »**, article
    /// T1 34/49, que le classeur T3/T5 fait correspondre à l'**ART. 49 — Colonnes de chute
    /// d'eaux usées**. Son **défaut est « Oui »** : le questionnaire de la maison
    /// **présume le té absent**. C'est l'inverse de presque tous les autres défauts, et ce
    /// n'est pas rien — voir <see cref="LeDefautEstOui"/>.
    ///
    /// Q035 n'a **ni parent ni exclusivité** : contrairement à la famille du regard de
    /// limite, elle est active sans condition.
    ///
    /// ### 3. L'étanchéité, sur DEUX registres
    ///
    /// Le té est le seul ouvrage à porter une observation dans les deux registres du
    /// vocabulaire :
    ///
    /// - au **tronçon**, « **té de visite fuyard** » — l'un des treize libellés contrôlés,
    ///   et le seul des treize qui nomme une pièce ;
    /// - au **regard**, le code **`OB05` « absence té de visite étanche »**, famille `OB`
    ///   (obstruction) de l'attribut `OBS`.
    ///
    /// Mais `OB05` appartient au bloc **`AROD_REGARD` du LISP**, qui n'est pas dans le
    /// gabarit : sur un plan tracé avec le gabarit, il est **inatteignable**. Le passage
    /// compte donc les « té de visite fuyard » et **dit** pourquoi il ne peut pas compter
    /// les `OB05`.
    ///
    /// Et la question canonique correspondante, **Q037 « Joint, té ou regard non
    /// étanche ? »**, a elle aussi « Oui » pour défaut.
    ///
    /// ### 4. Le rapprochement géométrique, et son honnêteté
    ///
    /// « En pied de » n'est pas une distance : le corpus n'en donne aucune. Une colonne est
    /// verticale, donc en plan elle et sa pièce de pied sont au **même endroit**. Le
    /// passage mesure la distance à la pièce **la plus proche** et la **rapporte** ; la
    /// tolérance, elle, est **demandée** et sans défaut. Sans tolérance, aucune absence
    /// n'est déclarée — seule la distance est dite.
    ///
    /// ### 5. Une asymétrie de lecture, déjà documentée dans le dépôt
    ///
    /// Le té est posé sur le calque de la **canalisation** (`TeConfig`, calque null : « un
    /// té de visite suit la canalisation à laquelle il appartient ») : sa nature est donc
    /// **lisible sur son calque**. Le siphon, lui, est sur le calque des ouvrages
    /// (`SiphonConfig` : « contrairement au té… ») : sa nature **ne se lit pas**. Et la
    /// colonne ne porte **aucune XData** : sa nature n'est que dans le **texte** de son
    /// étiquette — sauf le **dauphin** (`C04`), qui est une descente EP par construction.
    ///
    /// ### 6. Le prix, et trois fontes pour un seul code
    ///
    /// `prix_base.md` tarife le té **par matériau et par diamètre**, sur six familles. Mais
    /// le plan n'écrit qu'un code matériau, et **`F` vaut pour trois familles de fonte** —
    /// SMU, SMU+ et SME —, dont les prix diffèrent du simple au double. Le passage rend
    /// donc **les trois**, et n'en choisit aucun : voir <see cref="TroisFontesUnSeulCode"/>.
    ///
    /// **Ce passage ne dessine rien**, quinzième de suite.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class TeVisiteRules
    {
        /// <summary>
        /// Le bloc du siphon de parcours « nu », relevé dans le gabarit mais **posé par
        /// aucune commande** — le README du module le range parmi les « autres blocs du
        /// gabarit sans commande », avec `EP Dauphin` et `Départ de chute`. Il est lu ici,
        /// puisque c'est lui que le §6.1 prescrit au pied d'une descente EP.
        /// </summary>
        public const string BlocSiphonParcours = BlocsPiecesNoms.SiphonParcours;

        /// <summary>Le code d'observation de regard de l'étanchéité du té.</summary>
        public const string CodeObservationRegard = "OB05";

        /// <summary>Le mot-clé du libellé de tronçon, au catalogue de `DEFAUT`.</summary>
        public const string MotCleFuyard = "TeFuyard";

        private const double Eps = 1e-9;

        /// <summary>
        /// Les six familles de matériau que `prix_base.md` tarife, dans son ordre.
        /// </summary>
        public static readonly ReadOnlyCollection<string> FamillesTarifees =
            new ReadOnlyCollection<string>(new List<string>
            {
                "SMU (fonte)", "SMU+ (fonte)", "SME (fonte)",
                "PVC CR8", "POLO / KAL XS", "PP CR10"
            });

        /// <summary>
        /// Vrai si ce nom de bloc est un **té de visite** : le té de visite, le té pied de
        /// chute, ou le siphon té — que la légende du gabarit nomme « siphon de parcours
        /// **avec té de visite** », et qui compte donc comme les deux.
        ///
        /// Les noms sont lus chez <see cref="BlocsPiecesNoms"/> :
        /// aucune chaîne n'est retapée ici.
        /// </summary>
        public static bool EstTe(string nomBloc)
        {
            string n = (nomBloc ?? string.Empty).Trim();
            if (n.Length == 0) return false;
            return Egal(n, BlocsPiecesNoms.TeVisite)
                || Egal(n, BlocsPiecesNoms.TePiedDeChute)
                || Egal(n, BlocsPiecesNoms.SiphonTe);
        }

        /// <summary>
        /// Vrai si ce nom de bloc est un **siphon de parcours** : le siphon té, ou le
        /// `sphParcours` nu. Le **siphon de sol** n'en est pas un — c'est un ouvrage de
        /// collecte, pas une pièce de pied de descente.
        /// </summary>
        public static bool EstSiphonDeParcours(string nomBloc)
        {
            string n = (nomBloc ?? string.Empty).Trim();
            if (n.Length == 0) return false;
            return Egal(n, BlocsPiecesNoms.SiphonTe) || Egal(n, BlocSiphonParcours);
        }

        /// <summary>
        /// Vrai si ce nom de bloc est une **colonne de chute** : le préfixe `C03` du
        /// catalogue de colonnes, dont le suffixe varie d'un gabarit à l'autre.
        /// </summary>
        public static bool EstColonne(string nomBloc)
        {
            return CommencePar(nomBloc, ColonneConfig.BlockPrefix[ElementColonne.Colonne]);
        }

        /// <summary>
        /// Vrai si ce nom de bloc est un **dauphin** : le préfixe `C04`, ou le bloc
        /// `EP Dauphin` du gabarit. Un dauphin est une descente **EP** par construction —
        /// c'est la seule descente dont la nature se lise sans étiquette.
        /// </summary>
        public static bool EstDauphin(string nomBloc)
        {
            return CommencePar(nomBloc, ColonneConfig.BlockPrefix[ElementColonne.Dau])
                || Egal((nomBloc ?? string.Empty).Trim(), BlocsPiecesNoms.EpDauphin);
        }

        /// <summary>Vrai si ce bloc est une descente : colonne de chute ou dauphin.</summary>
        public static bool EstDescente(string nomBloc)
        {
            return EstColonne(nomBloc) || EstDauphin(nomBloc);
        }

        /// <summary>
        /// La pièce que le §6.1 attend au pied d'une descente de cette nature.
        ///
        /// Une colonne **unitaire** rend <see cref="PieceDePied.Indeterminee"/> : le §6.1
        /// nomme EU/EV et EP, pas l'unitaire, et aucune des deux pièces n'est donc
        /// prescrite pour elle par les sources dépouillées.
        /// </summary>
        public static PieceDePied Attendue(PipeType nature)
        {
            switch (nature)
            {
                case PipeType.EauxUsees: return PieceDePied.TeDeVisite;
                case PipeType.EauxPluviales: return PieceDePied.SiphonDeParcours;
                default: return PieceDePied.Indeterminee;
            }
        }

        /// <summary>Le nom d'une pièce de pied.</summary>
        public static string NomPiece(PieceDePied piece)
        {
            switch (piece)
            {
                case PieceDePied.TeDeVisite: return "te (ou tampon) de visite/curage";
                case PieceDePied.SiphonDeParcours:
                    return "siphon de parcours (siphon disconnecteur)";
                case PieceDePied.Indeterminee: return "aucune piece prescrite aux sources";
                default: return null;
            }
        }

        /// <summary>
        /// La nature lue sur un **calque** de canalisation AROD, ou false si ce calque n'en
        /// est pas un. Les noms viennent de <see cref="CalquesArod"/>.
        ///
        /// Les deux calques « supposé » ne disent pas la nature : ils disent que le tracé
        /// est supposé. Ils rendent donc false, et non une nature devinée.
        /// </summary>
        public static bool NatureDuCalque(string calque, out PipeType nature)
        {
            nature = PipeType.Reseau;
            string c = (calque ?? string.Empty).Trim();
            if (c.Length == 0) return false;
            if (Egal(c, CalquesArod.CanaEuEnt) || Egal(c, CalquesArod.CanaEuElev))
            {
                nature = PipeType.EauxUsees; return true;
            }
            if (Egal(c, CalquesArod.CanaEpEnt) || Egal(c, CalquesArod.CanaEpElev))
            {
                nature = PipeType.EauxPluviales; return true;
            }
            if (Egal(c, CalquesArod.CanaUnitaireEnt)
                || Egal(c, CalquesArod.CanaUnitaireElev))
            {
                nature = PipeType.Reseau; return true;
            }
            return false;
        }

        /// <summary>
        /// La nature lue dans le **texte** d'une étiquette de colonne, dont le gabarit fait
        /// `EU\PFØ100`. Les préfixes viennent de `ColonneConfig.Effluents`.
        ///
        /// **`EPM` compte comme EP** : le pont `arod-unified` le pose explicitement
        /// (« EPM2 doit matcher EP »), et le vocabulaire des légendes porte « Té de visite
        /// EP » et « Té de visite EPM » côte à côte. Rien n'est deviné ici : c'est écrit.
        ///
        /// Le test est fait sur le préfixe le plus long d'abord, sans quoi `EPM` serait lu
        /// comme `EP` suivi d'un `M` — ce qui donne la même nature, mais pour la mauvaise
        /// raison.
        /// </summary>
        public static bool NatureDeLEtiquette(string texte, out PipeType nature)
        {
            nature = PipeType.Reseau;
            string t = (texte ?? string.Empty).TrimStart();
            if (t.Length == 0) return false;
            if (Demarre(t, "EPM") || Demarre(t, "EP"))
            {
                nature = PipeType.EauxPluviales; return true;
            }
            if (Demarre(t, "EU"))
            {
                nature = PipeType.EauxUsees; return true;
            }
            return false;
        }

        /// <summary>Distance en plan entre deux points.</summary>
        public static double Distance(double x1, double y1, double x2, double y2)
        {
            double dx = x2 - x1, dy = y2 - y1;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>
        /// Rapproche une descente de la pièce la plus proche, et juge.
        ///
        /// **Sans tolérance (NaN), aucune absence n'est déclarée** : le verdict est
        /// `Trouvee` dès qu'une pièce de la bonne famille existe, et la DISTANCE est
        /// rapportée pour que l'opérateur juge. C'est voulu : « en pied de » n'est pas une
        /// distance, et le corpus n'en donne aucune.
        ///
        /// Avec une tolérance, une pièce au-delà vaut absence.
        /// </summary>
        public static Appariement Apparier(Descente descente, IList<Piece> pieces,
                                           double toleranceM)
        {
            Appariement a = new Appariement();
            a.Descente = descente;
            if (descente == null) { a.Verdict = VerdictPied.NonControlable; return a; }

            a.Attendue = descente.NatureLue
                ? Attendue(descente.Nature) : PieceDePied.Indeterminee;

            // La plus proche, toutes familles confondues : on veut pouvoir dire « il y a
            // bien une piece, mais pas celle-la ».
            Piece proche = null;
            double meilleure = double.NaN;
            Piece procheBonne = null;
            double meilleureBonne = double.NaN;
            if (pieces != null)
            {
                foreach (Piece p in pieces)
                {
                    if (p == null) continue;
                    double d = Distance(descente.X, descente.Y, p.X, p.Y);
                    if (double.IsNaN(d)) continue;
                    if (proche == null || d < meilleure) { proche = p; meilleure = d; }
                    if (!EstDeLaFamille(p, a.Attendue)) continue;
                    if (procheBonne == null || d < meilleureBonne)
                    {
                        procheBonne = p; meilleureBonne = d;
                    }
                }
            }

            if (a.Attendue == PieceDePied.Indeterminee)
            {
                a.Proche = proche;
                a.DistanceM = meilleure;
                a.Verdict = VerdictPied.NonControlable;
                return a;
            }

            bool borne = !double.IsNaN(toleranceM) && !double.IsInfinity(toleranceM)
                      && toleranceM >= 0;

            if (procheBonne != null
                && (!borne || meilleureBonne <= toleranceM + Eps))
            {
                a.Proche = procheBonne;
                a.DistanceM = meilleureBonne;
                a.Verdict = VerdictPied.Trouvee;
                return a;
            }

            // Pas de piece de la bonne famille assez pres. Une autre l'est peut-etre.
            if (proche != null && (!borne || meilleure <= toleranceM + Eps))
            {
                a.Proche = proche;
                a.DistanceM = meilleure;
                a.Verdict = VerdictPied.MauvaiseFamille;
                return a;
            }

            a.Proche = proche;
            a.DistanceM = meilleure;
            a.Verdict = VerdictPied.Absente;
            return a;
        }

        /// <summary>Cette pièce appartient-elle à la famille attendue ?</summary>
        public static bool EstDeLaFamille(Piece piece, PieceDePied attendue)
        {
            if (piece == null) return false;
            switch (attendue)
            {
                case PieceDePied.TeDeVisite: return piece.EstTe;
                case PieceDePied.SiphonDeParcours: return piece.EstSiphon;
                default: return false;
            }
        }

        /// <summary>Le nom d'un verdict de pied.</summary>
        public static string NomVerdict(VerdictPied v)
        {
            switch (v)
            {
                case VerdictPied.Trouvee: return "piece de pied trouvee";
                case VerdictPied.Absente: return "piece de pied ABSENTE";
                case VerdictPied.MauvaiseFamille:
                    return "une piece est la, mais pas de la famille prescrite";
                case VerdictPied.NonControlable:
                    return "nature de la descente non lue : pas d'attendu";
                default: return null;
            }
        }

        /// <summary>
        /// Le libellé d'un appariement : `C03Colonne EU : te a 0.04 m (T3)`. Null si
        /// l'appariement est vide.
        /// </summary>
        public static string Libelle(Appariement a)
        {
            if (a == null || a.Descente == null) return null;
            string s = (a.Descente.NomBloc ?? "?");
            if (a.Descente.NatureLue)
                s += " " + CanalisationRules.EffluentDe(a.Descente.Nature);
            s += " : " + NomVerdict(a.Verdict);
            if (a.Proche != null && !double.IsNaN(a.DistanceM))
            {
                s += ", la plus proche a "
                   + a.DistanceM.ToString("0.###", CultureInfo.InvariantCulture) + " m";
                if (!string.IsNullOrWhiteSpace(a.Proche.Repere))
                    s += " (" + a.Proche.Repere.Trim() + ")";
                else if (!string.IsNullOrWhiteSpace(a.Proche.NomBloc))
                    s += " (" + a.Proche.NomBloc.Trim() + ")";
            }
            return s + ".";
        }

        /// <summary>
        /// Le prix de revient d'un té, par **famille** de `prix_base.md` et par diamètre
        /// (mm). NaN quand la cellule du classeur est **vide** — et elle l'est souvent.
        /// Rien n'est interpolé entre deux diamètres.
        /// </summary>
        public static double PrixTeEuro(string famille, double diametreMm)
        {
            string f = (famille ?? string.Empty).Trim();
            double d = Math.Round(diametreMm, 2);
            if (Egal(f, "SMU (fonte)"))
            {
                if (Pres(d, 100)) return 81.356;
                if (Pres(d, 125)) return 110.396;
                if (Pres(d, 150)) return 152.79;
                if (Pres(d, 200)) return 259.072;
                if (Pres(d, 250)) return 354.09;
                if (Pres(d, 300)) return 445.467;
                return double.NaN;
            }
            if (Egal(f, "SMU+ (fonte)"))
            {
                if (Pres(d, 100)) return 118.47;
                if (Pres(d, 125)) return 194.612;
                if (Pres(d, 150)) return 253.363;
                if (Pres(d, 200)) return 416.68;
                if (Pres(d, 250)) return 630.234;
                if (Pres(d, 300)) return 717.178;
                return double.NaN;
            }
            if (Egal(f, "SME (fonte)"))
            {
                if (Pres(d, 75)) return 66.616;
                if (Pres(d, 100)) return 72.798;
                if (Pres(d, 125)) return 113.399;
                if (Pres(d, 150)) return 172.172;
                return double.NaN;
            }
            if (Egal(f, "PVC CR8"))
            {
                // 160, 200, 250 et 315 : cellules VIDES au classeur.
                if (Pres(d, 110)) return 20.816;
                if (Pres(d, 125)) return 22.515;
                return double.NaN;
            }
            if (Egal(f, "POLO / KAL XS"))
            {
                // La ligne 200 est entierement vide au classeur.
                if (Pres(d, 110)) return 25.753;
                if (Pres(d, 125)) return 54.446;
                if (Pres(d, 160)) return 83.687;
                return double.NaN;
            }
            if (Egal(f, "PP CR10"))
            {
                if (Pres(d, 110)) return 25.3;
                if (Pres(d, 125)) return 52.8;
                if (Pres(d, 160)) return 81.4;
                if (Pres(d, 200)) return 527.802;
                if (Pres(d, 250)) return 776.424;
                if (Pres(d, 315)) return 890.032;
                return double.NaN;
            }
            return double.NaN;
        }

        /// <summary>
        /// Les familles tarifées que peut désigner un **code matériau de plan**. Zéro, une,
        /// ou **trois** : le code `F` vaut pour les trois fontes de bâtiment du classeur,
        /// et le plan n'en dit pas plus.
        ///
        /// `POLO / KAL XS` n'est atteignable par **aucun** code de plan : il n'y a pas de
        /// code POLO dans `CanalisationRules.Materiaux`.
        /// </summary>
        public static List<string> FamillesDuCode(string codeMateriau)
        {
            List<string> l = new List<string>();
            string c = (codeMateriau ?? string.Empty).Trim();
            if (c.Length == 0) return l;
            if (Egal(c, "F"))
            {
                l.Add("SMU (fonte)"); l.Add("SMU+ (fonte)"); l.Add("SME (fonte)");
            }
            else if (Egal(c, "PVC")) l.Add("PVC CR8");
            else if (Egal(c, "PP")) l.Add("PP CR10");
            return l;
        }

        /// <summary>
        /// Le prix de devis d'un té : la chaîne de **fourniture** du classeur, déléguée à
        /// <see cref="RegardBranchementRules.PrixDevisEuro"/> — un té est une **pièce**, au
        /// même titre qu'un regard, donc la même chaîne et le même arrondi.
        /// </summary>
        public static double PrixDevisEuro(double revientEuro)
        {
            return RegardBranchementRules.PrixDevisEuro(revientEuro);
        }

        /// <summary>
        /// Le bilan en une ligne.
        /// </summary>
        public static string Bilan(BilanTe bilan)
        {
            if (bilan == null) return null;
            string s = bilan.Descentes.Count.ToString(CultureInfo.InvariantCulture)
                     + " descente(s), "
                     + bilan.Pieces.Count.ToString(CultureInfo.InvariantCulture)
                     + " piece(s) de pied";
            int tes = 0, siphons = 0;
            foreach (Piece p in bilan.Pieces)
            {
                if (p == null) continue;
                if (p.EstTe) tes++;
                if (p.EstSiphon) siphons++;
            }
            s += " dont " + tes.ToString(CultureInfo.InvariantCulture) + " te(s) et "
               + siphons.ToString(CultureInfo.InvariantCulture) + " siphon(s) de parcours";
            if (bilan.FuyardsReleves > 0)
                s += ", " + bilan.FuyardsReleves.ToString(CultureInfo.InvariantCulture)
                   + " « te de visite fuyard » releve(s)";
            return s + ".";
        }

        /// <summary>Combien de pieds portent chaque verdict.</summary>
        public static Dictionary<VerdictPied, int> Comptes(BilanTe bilan)
        {
            Dictionary<VerdictPied, int> d = new Dictionary<VerdictPied, int>();
            foreach (VerdictPied v in Enum.GetValues(typeof(VerdictPied))) d[v] = 0;
            if (bilan == null) return d;
            foreach (Appariement a in bilan.Appariements)
            {
                if (a == null) continue;
                d[a.Verdict] = d[a.Verdict] + 1;
            }
            return d;
        }

        // ── Comparaisons ─────────────────────────────────────────────────────────

        private static bool Egal(string a, string b)
        {
            return string.Equals((a ?? string.Empty).Trim(), (b ?? string.Empty).Trim(),
                                 StringComparison.OrdinalIgnoreCase);
        }

        private static bool Demarre(string texte, string prefixe)
        {
            return (texte ?? string.Empty).StartsWith(prefixe,
                StringComparison.OrdinalIgnoreCase);
        }

        private static bool CommencePar(string nomBloc, string prefixe)
        {
            string n = (nomBloc ?? string.Empty).Trim();
            return n.Length > 0 && Demarre(n, prefixe);
        }

        private static bool Pres(double a, double b)
        {
            return Math.Abs(a - b) < 1e-6;
        }

        // ── Les textes ───────────────────────────────────────────────────────────

        /// <summary>
        /// Le refus, et il vient de la source elle-même.
        /// </summary>
        public const string LaSourceInterditDeDeviner =
            "LA SOURCE REFUSE ELLE-MEME D'EN DIRE LA FORME. regles_conception.md tient une"
            + " liste intitulee « Points a completer / confirmer (NE PAS COMBLER EN"
            + " INVENTANT) », et son point 2 est exactement celui-ci : « Te de visite et"
            + " siphon de parcours : FORME, GARDE D'EAU, OBLIGATION EXACTE -> reglement EPT"
            + " + DTU 60 ». Ce passage s'y tient : il ne controle NI la forme, NI la garde"
            + " d'eau, NI le caractere obligatoire au-dela de ce qui est ecrit. La"
            + " bibliotheque de pieces donne bien une plage de fabrication -- « tes de"
            + " visite (DN 40-300) » -- mais une plage de catalogue n'est pas une"
            + " prescription, et elle n'est pas prise pour telle.";

        /// <summary>
        /// La dichotomie des deux pièces.
        /// </summary>
        public const string DeuxPiecesDeuxNatures =
            "DEUX PIECES, DEUX NATURES. regles_conception.md S6.1 en prescrit DEUX,"
            + " differentes : au pied de chaque colonne de chute EU/EV, un « te (ou"
            + " tampon) de visite/curage » pour l'acces au curage ; au pied de chaque"
            + " descente EP, un « SIPHON DE PARCOURS » (siphon disconnecteur) avant"
            + " raccordement. Le gabarit porte un bloc qui satisfait les deux, « Siphon"
            + " Te », que sa legende nomme « siphon de parcours AVEC te de visite ». Une"
            + " colonne UNITAIRE n'est nommee par aucune des deux prescriptions : rien ne"
            + " lui est donc attendu ici, et rien ne lui est invente.";

        /// <summary>
        /// Le défaut « Oui » de Q035, et ce qu'il dit.
        /// </summary>
        public const string LeDefautEstOui =
            "LE DEFAUT DU QUESTIONNAIRE EST « OUI », ET CE N'EST PAS RIEN. Q035 --"
            + " « Absence de te de visite en pied de chute des colonnes ? », article T1"
            + " 34/49, que le classeur T3/T5 fait correspondre a l'ART. 49 « Colonnes de"
            + " chute d'eaux usees » -- a pour valeur par defaut OUI : le questionnaire de"
            + " la maison PRESUME LE TE ABSENT. C'est l'inverse de presque tous les autres"
            + " defauts, « Non ». Q037, « Joint, te ou regard non etanche ? », a le meme"
            + " defaut « Oui ». Ces defauts ne sont pas des constats et ne sont pas pris"
            + " pour tels ici -- mais ils disent ou se portent les attentes de la maison,"
            + " et un pied sans piece n'est donc pas une surprise.";

        /// <summary>
        /// Q035 n'a pas de parent — contrairement à la famille du RLP.
        /// </summary>
        public const string Q035SansParent =
            "Q035 N'A NI PARENT NI EXCLUSIVITE. Contrairement aux cinq questions du regard"
            + " de limite, dont COTATION BPE a montre qu'elles dependent de Q004=Oui, celle"
            + " du te est active SANS CONDITION : elle est en section IV du questionnaire,"
            + " dont la table n'a meme pas de colonne de parent. CORRIGE PAR COTATION PIed :"
            + " ce passage avait signale comme un decalage que cette section s'intitule"
            + " « Reseau en elevation / eaux pluviales » alors que l'article de Q035 parle"
            + " des colonnes d'eaux usees. IL N'Y A PAS DE DECALAGE -- le constat-type"
            + " te_visite_pied_chute couvre ONZE territoires et tous les onze posent la"
            + " question sur les colonnes EP. La section est coherente ; c'etait ma lecture"
            + " qui ne l'etait pas.";

        /// <summary>
        /// L'étanchéité sur deux registres, dont un inatteignable.
        /// </summary>
        public const string DeuxRegistresDEtancheite =
            "L'ETANCHEITE EST SUR DEUX REGISTRES, ET LE TE EST LE SEUL OUVRAGE DANS CE CAS."
            + " Au TRONCON, « te de visite fuyard » est l'un des treize libelles du"
            + " vocabulaire controle -- et le SEUL des treize qui nomme une piece. Au"
            + " REGARD, le code OB05 « absence te de visite etanche », famille OB"
            + " (obstruction) de l'attribut OBS. Mais OBS appartient au bloc AROD_REGARD du"
            + " LISP, qui n'est PAS dans le gabarit : sur un plan trace avec le gabarit,"
            + " OB05 est INATTEIGNABLE. Ce passage compte donc les « te de visite fuyard »"
            + " et dit pourquoi il ne peut pas compter les OB05. Le corpus ne donne"
            + " d'ailleurs la famille OB qu'une seule fois, sans liste complete.";

        /// <summary>
        /// Pourquoi la tolérance est demandée et non fixée.
        /// </summary>
        public const string EnPiedDeNestPasUneDistance =
            "« EN PIED DE » N'EST PAS UNE DISTANCE, et le corpus n'en donne aucune. Le"
            + " « 80 m » de regles_conception.md S6.2 est l'espacement de deux REGARDS DE"
            + " VISITE, pas un rayon de pied de colonne -- COTATION ENTretien avait deja eu"
            + " a desamorcer ce chiffre. Une colonne est verticale : en plan, elle et sa"
            + " piece de pied sont au MEME endroit. Ce passage mesure donc la distance a la"
            + " piece la plus proche et la RAPPORTE ; la tolerance est DEMANDEE, sans"
            + " defaut. Sans tolerance, AUCUNE absence n'est declaree : seule la distance"
            + " est dite, et c'est l'operateur qui juge.";

        /// <summary>
        /// Une pièce de la mauvaise famille n'est pas condamnée.
        /// </summary>
        public const string MauvaiseFamilleNestPasFaute =
            "UNE PIECE DE LA MAUVAISE FAMILLE EST SIGNALEE, PAS CONDAMNEE. Un te au pied"
            + " d'une descente EP n'est pas la piece que le S6.1 prescrit la -- c'est un"
            + " siphon de parcours qui l'est, et le constat-type « Siphon de parcours / de"
            + " cour / de sol » de constat_article_index.md porte « absence de siphon » et"
            + " « siphon de descente EP » parmi ses declencheurs, avec ses articles par"
            + " territoire (T2 art. 40, T4 art. 46, T10 art. 46, CPS art. 63, VGP art. 36)."
            + " Mais le S6.1 dit « te OU TAMPON de visite/curage » pour l'EU, et laisse la"
            + " forme au reglement : juger l'inverse demanderait le texte du territoire."
            + " A noter : le te a une question canonique (Q035) et un constat-type, le"
            + " siphon de parcours a un constat-type mais AUCUNE question.";

        /// <summary>
        /// L'asymétrie de lecture des natures.
        /// </summary>
        public const string AsymetrieDeLecture =
            "UNE ASYMETRIE DE LECTURE, DEJA DOCUMENTEE DANS LE DEPOT. Le TE est pose sur le"
            + " calque de la CANALISATION -- TeConfig porte un calque null, « un te de"
            + " visite suit la canalisation a laquelle il appartient » -- donc sa nature se"
            + " lit sur son CALQUE. Le SIPHON, lui, est sur le calque des ouvrages"
            + " (SiphonConfig : « contrairement au te... ») : sa nature NE SE LIT PAS. Et la"
            + " COLONNE ne porte AUCUNE XData : sa nature n'est que dans le TEXTE de son"
            + " etiquette, que le gabarit ecrit « EU\\PFØ100 ». Seule exception, le DAUPHIN"
            + " (bloc C04, ou « EP Dauphin ») : c'est une descente EP par construction, et"
            + " la seule dont la nature se lise sans etiquette. Trois ouvrages, trois"
            + " facons de savoir -- ou de ne pas savoir.";

        /// <summary>
        /// Le siphon de parcours nu n'est posé par aucune commande.
        /// </summary>
        public const string SiphonSansCommande =
            "LA MOITIE EP DE LA PRESCRIPTION N'EST POSEE PAR AUCUNE COMMANDE. Le bloc"
            + " « sphParcours » est bien dans le gabarit, mais le README du module le range"
            + " parmi les « autres blocs du gabarit sans commande », avec « EP Dauphin » et"
            + " « Depart de chute ». SIPHON pose « Siphon de sol » et « Siphon Te », pas le"
            + " siphon de parcours nu. Il est LU ici, puisque c'est lui que le S6.1"
            + " prescrit au pied d'une descente EP -- mais un plan trace avec l'extension"
            + " ne peut aujourd'hui satisfaire cette moitie de la prescription qu'avec le"
            + " « Siphon Te ». C'est dit plutot que corrige en passant : ajouter une"
            + " variante a SIPHON sort de ce qui etait demande.";

        /// <summary>
        /// Trois fontes pour un seul code de plan.
        /// </summary>
        public const string TroisFontesUnSeulCode =
            "TROIS FONTES POUR UN SEUL CODE DE PLAN. prix_base.md tarife le te par matiere"
            + " et par diametre sur SIX familles, dont TROIS fontes de batiment -- SMU,"
            + " SMU+ et SME. Mais le plan n'ecrit qu'un code matiere, et « F » vaut pour les"
            + " trois : un te « FØ100 » coute 72,798 EUR en SME, 81,356 en SMU et 118,47 en"
            + " SMU+, soit un ecart de 63 %. Ce passage rend donc LES TROIS et n'en choisit"
            + " AUCUN. Et « POLO / KAL XS » n'est atteignable par aucun code de plan : il"
            + " n'y a pas de code POLO dans CanalisationRules.Materiaux.";

        /// <summary>
        /// Les cellules vides du tarif, et la règle de plausibilité de la maison.
        /// </summary>
        public const string CellulesVidesEtPlausibilite =
            "DES CELLULES SONT VIDES, ET RIEN N'EST INTERPOLE. En PVC CR8, le te n'est"
            + " tarife qu'en 110 et 125 : les cellules 160, 200, 250 et 315 sont VIDES au"
            + " classeur -- et 160 est justement le diametre de branchement. En POLO / KAL"
            + " XS, la ligne 200 est vide en entier. En SME, le tarif s'arrete a 150, alors"
            + " que la bibliotheque annonce des tes jusqu'au DN 300. Une cellule vide rend"
            + " NaN, jamais une moyenne entre voisins. A l'inverse, la regle de"
            + " plausibilite que guide_etude_base.md pose pour ces colonnes -- « AUCUNE"
            + " INVERSION : le prix croit avec le Ø » -- est VERIFIEE sur les six colonnes"
            + " de te, et le banc la rejoue. Un pas detonne sans etre une inversion : en PP"
            + " CR10, le te passe de 81,4 EUR en 160 a 527,802 en 200, soit x6,5 quand ses"
            + " voisins font x2. C'est note, pas conclu.";

        /// <summary>
        /// Ce qui reste hors contrôle.
        /// </summary>
        public const string HorsControle =
            "HORS CONTROLE, ET DIT PLUTOT QUE COMBLE. (1) La FORME et la GARDE D'EAU : la"
            + " source les range elle-meme dans « ne pas combler en inventant ». (2)"
            + " L'ETANCHEITE du te ne se lit pas sur un plan : elle se constate a l'ITV"
            + " (« te de visite fuyard ») ou a l'essai, et COTATION ESSais a dit que le"
            + " protocole NF EN 1610 n'est pas dans les sources. (3) Le code OB05 est"
            + " inatteignable sur un plan du gabarit. (4) La VENTILATION de colonne, que le"
            + " constat-type « Colonnes de chute EU / ventilation » nomme, n'a ni bloc ni"
            + " calque. (5) Le DIAMETRE de la colonne est dans son etiquette, mais les"
            + " tableaux de diametres du DTU 60.11 P2 ne sont pas dans les sources -- ils"
            + " sont en IMAGES dans le PDF, et regles_conception.md le dit. (6) Quelle des"
            + " trois fontes est posee.";

        /// <summary>Pourquoi ce passage ne dessine rien.</summary>
        public const string PourquoiAucunDessin =
            "CE PASSAGE NE DESSINE RIEN, quinzieme de suite. Le te est deja dessine -- c'est"
            + " la commande TE qui le pose, avec son repere T --, et la colonne par COLONNE."
            + " Ce qui manquait n'etait pas un trait, c'etait le RAPPROCHEMENT : chaque"
            + " descente face a la piece que sa nature appelle. La non-conformite que ce"
            + " passage peut poser est un LIBELLE du vocabulaire, « te de visite fuyard » :"
            + " c'est le travail de DEFAUT.";
    }
}
