using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// Les neuf objets que les constats interrogent et dont le gabarit n'a **aucun**
    /// symbole. Chacun ouvre un constat qui, sans lui, restait hors de portée.
    /// </summary>
    public enum ObjetDeConstat
    {
        /// <summary>Hors des neuf.</summary>
        Aucun,
        /// <summary>Séparateur à graisses — `restaurant_graisses`, 12 territoires.</summary>
        SeparateurGraisses,
        /// <summary>
        /// Séparateur à fécules — **CPS seul** le nomme, à l'ARTICLE 32 : « Activité avec
        /// éplucheuses à légumes (séparateur à fécules nécessaire) ? ».
        /// </summary>
        SeparateurFecules,
        /// <summary>
        /// Séparateur à hydrocarbures — `parking_hydrocarbures`, 13 territoires. T5 le
        /// titre « DÉBOURBEUR - SÉPARATEUR À HYDROCARBURES » : les deux compartiments
        /// sont dans le même ouvrage, et le symbole les montre.
        /// </summary>
        SeparateurHydrocarbures,
        /// <summary>Broyeur d'évier — `broyeurs`, sous ce nom chez T2, T4 et T12.</summary>
        BroyeurEvier,
        /// <summary>
        /// Dispositif de broyage de toilettes — le **même** constat, un **autre** objet :
        /// VGP le titre « TOILETTES - DISPOSITIF DE BROYAGE ».
        /// </summary>
        SanibroyeurWc,
        /// <summary>Bassin de natation ou piscine — `vidange_piscine_bassin`, 12.</summary>
        BassinNatation,
        /// <summary>
        /// Cuve de stockage avec sa rétention — `stockage_produits_liquides`, CPS et VGP.
        /// Le symbole porte les **deux** enveloppes, parce que la question porte sur
        /// l'absence de la seconde.
        /// </summary>
        CuveAvecRetention,
        /// <summary>
        /// Clapet anti-refoulement — la famille `Dispositif` de
        /// `anti_refoulement_contrebas`, 12 territoires. **Le seul des neuf qui ait un
        /// prix au classeur.**
        /// </summary>
        ClapetAntiRefoulement,
        /// <summary>Poste de relevage — `Q022`, 12 territoires.</summary>
        PosteDeRelevage,
        /// <summary>
        /// Cuve de stockage **sans** rétention — le **dixième**, ajouté parce que
        /// `COTATION STOckage` avait montré que les neuf premiers ne savaient pas dire
        /// l'absence : le symbole de la cuve portait sa rétention, donc le dessiner
        /// l'affirmait. Celui-ci porte la cuve **seule**.
        /// </summary>
        CuveSansRetention,
        /// <summary>
        /// **Fourreau** — la protection d'un réseau, pour
        /// `reseaux_publics_emprise_privee`. Le nom est celui du classeur de prix, qui le
        /// porte à 2,00 EUR : c'est le **deuxième** des symboles à être tarifé.
        ///
        /// Et ce n'est **pas** « gaine » : dans ce corpus, `GAINE` est un **matériau de
        /// canalisation** du vocabulaire contrôlé (tableau III, avec FONTE, PVC, BÉTON,
        /// ACIER), c'est-à-dire un chemisage. L'employer ici aurait créé un homonyme.
        /// </summary>
        Fourreau,
        /// <summary>
        /// **Puits d'infiltration** — pour `etude_sol_infiltration`, le constat que
        /// **CPS seul** pose, a l'`ARTICLE 42` « ETUDE DE SOL ET TESTS D'INFILTRATION ».
        /// L'etude elle-meme est un document et ne sera jamais au plan ; mais
        /// l'ouvrage qui la RENDE EXIGIBLE, lui, se dessine. Le symbole ne repond pas
        /// a la question : il lui donne son objet.
        /// </summary>
        PuitsInfiltration,
        /// <summary>
        /// **Noue** — l'autre dispositif d'infiltration que les reglements nomment, dans
        /// la meme phrase que le puits. Rattachee a `gestion_ep_parcelle`, que **onze**
        /// territoires posent.
        /// </summary>
        Noue,
        /// <summary>
        /// **Bassin de retention** — le troisieme et dernier objet de la phrase
        /// « bassin, noue, puits d'infiltration ». Avec lui, l'item (4) du hors-controle
        /// de `GrilleAvaloirRules` -- « aucun bloc, aucun calque » -- cesse d'etre vrai.
        ///
        /// Ce n'est **pas** le `BassinNatation` : celui-la est un bassin d'agrement, dont
        /// la VIDANGE est le constat ; celui-ci retient des eaux pluviales.
        /// </summary>
        BassinRetention
    }

    /// <summary>La nature d'un trait du symbole. Trois primitives suffisent.</summary>
    public enum PrimitiveSymbole
    {
        /// <summary>Un segment : `x1, y1, x2, y2`.</summary>
        Segment,
        /// <summary>Un cercle : `cx, cy` et <see cref="TraitDuSymbole.Rayon"/>.</summary>
        Cercle,
        /// <summary>Une polyligne FERMÉE : `x, y, x, y…`, au moins trois sommets.</summary>
        PolyligneFermee
    }

    /// <summary>Un trait du symbole, en coordonnées locales, l'origine au point d'insertion.</summary>
    public sealed class TraitDuSymbole
    {
        public PrimitiveSymbole Type;
        /// <summary>Coordonnées à plat, comme `Reseau.Positions` : `x, y, x, y…`.</summary>
        public double[] Coords;
        /// <summary>Rayon, pour un cercle seulement. NaN sinon.</summary>
        public double Rayon = double.NaN;
    }

    /// <summary>Ce qu'un symbole de constat est, et ce qu'il ouvre.</summary>
    public sealed class SpecSymbole
    {
        /// <summary>Le nom EXACT du bloc, tel qu'il sera créé et relu.</summary>
        public string NomDuBloc;
        /// <summary>Le mot-clé d'invite.</summary>
        public string MotCle;
        /// <summary>Largeur hors tout, en unités dessin.</summary>
        public double LargeurU;
        /// <summary>Hauteur hors tout, en unités dessin.</summary>
        public double HauteurU;
        /// <summary>Le constat que ce symbole ouvre.</summary>
        public string Constat;
        /// <summary>Prix de revient au classeur, ou NaN quand il n'y en a pas.</summary>
        public double PrixEuro = double.NaN;
        /// <summary>Les traits, en coordonnées locales.</summary>
        public ReadOnlyCollection<TraitDuSymbole> Traits;
    }

    /// <summary>
    /// **Les symboles qui manquaient** — la charte étendue de neuf blocs.
    ///
    /// ## Ce que ce fichier est, et ce qu'il n'est pas
    ///
    /// Sept constats de `constat_article_index.json` étaient hors de portée pour une
    /// seule raison : le gabarit n'a **aucun symbole** pour l'objet qu'ils interrogent.
    /// Ses quatorze blocs réutilisables sont des regards, des tés, des siphons, un départ
    /// de chute, un dauphin EP, une colonne, un BPE, une flèche, un marqueur de défaut,
    /// une échelle et un nord — et `FosseRules` avait déjà relevé qu'aucun des **138**
    /// blocs du gabarit ne porte de fosse ni de bassin.
    ///
    /// **Ces onze blocs sont donc une DÉCISION, prise dans cette session sur instruction
    /// explicite, et non un fait du référentiel.** C'est la seule fois où ce code pose une
    /// convention que le corpus n'écrit pas, et elle est rassemblée ici pour qu'elle soit
    /// relisible, discutable et réversible d'un seul fichier. Voir
    /// <see cref="LaDecisionDeCharte"/>.
    ///
    /// **Neuf d'abord, puis deux que les modes ont réclamés.** `COTATION STOckage` a
    /// montré que la cuve avec rétention **affirmait** ce que sa question nie, donc que
    /// l'absence n'était pas représentable : d'où `Cuve sans retention`. `COTATION
    /// EMPrise` a montré qu'un terme de sa question sur trois — « non protégés » — restait
    /// sans objet : d'où `Fourreau`. Les deux corrections sont nées d'un **contrôle**, pas
    /// d'une relecture.
    ///
    /// ## Sur quoi la décision s'appuie
    ///
    /// Rien n'est inventé au-delà du strict nécessaire :
    ///
    /// - **les noms** reprennent les mots du référentiel, pas les miens — « séparateur à
    ///   graisses » (T5, `ART 3.13.1`), « débourbeur - séparateur à hydrocarbures » (T5,
    ///   `ART 3.13.3`), « broyeurs d'éviers » (T2, `ARTICLE 43`), « dispositif de
    ///   broyage » (T10, `ARTICLE 48`), « bassins de natation » (T1, `ARTICLE 3`),
    ///   « stockage avec rétention » (VGP, `ARTICLE 69`), « clapet anti retour PVC »
    ///   (`prix_base.json`) ;
    /// - **le calque** est celui que la charte donne déjà aux éléments ponctuels
    ///   d'assainissement, `A600-ELEMENT ASSAINISSEMENT` — « tés, siphons, départs de
    ///   chute… ». Aucun calque nouveau ;
    /// - **la géométrie** reste dans le registre des blocs existants : segments, cercles
    ///   et polylignes fermées, aucun texte à l'intérieur, et des dimensions entre 0,2 et
    ///   1,2 unité dessin, comme les quatorze autres ;
    /// - **les prix** ne sont PAS inventés. Le classeur n'en porte qu'**un** pour ces neuf
    ///   objets, et c'est celui du clapet. Voir <see cref="AucunPrixAuClasseur"/>.
    ///
    /// ## Pourquoi la géométrie est une donnée
    ///
    /// Les traits sont décrits ici en **coordonnées locales**, pas dessinés. Le code qui
    /// pose les blocs n'est qu'un rendu, et le banc peut vérifier ce qu'aucun banc ne
    /// vérifiait jusqu'ici : qu'un symbole tient dans son encombrement déclaré, qu'il est
    /// centré sur son point d'insertion, et qu'aucune coordonnée n'est absurde.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class SymbolesConstatsRules
    {
        /// <summary>
        /// Le nombre de symboles ajoutés : **quatorze**. Neuf d'abord, puis deux que
        /// les modes eux-mêmes ont réclamés — la cuve **sans** rétention, parce que
        /// `COTATION STOckage` a montré que l'absence n'était pas représentable, et le
        /// fourreau, parce que `COTATION EMPrise` a montré qu'un terme de sa question sur
        /// trois restait sans objet. Puis **trois** d'un coup, le jour où il a fallu
        /// traiter `etude_sol_infiltration` : le puits d'infiltration, la noue et le
        /// bassin de rétention, soit mot pour mot les trois objets que
        /// `GrilleAvaloirRules` déclarait sans bloc et sans calque.
        /// </summary>
        public const int NbSymboles = 14;

        /// <summary>Les quatorze blocs réutilisables que le gabarit porte déjà.</summary>
        public const int BlocsDuGabarit = 14;

        /// <summary>
        /// Le total de blocs relevés dans le gabarit, toutes familles confondues —
        /// mobilier, végétation, grilles comprises. Relevé par `FosseRules`.
        /// </summary>
        public const int BlocsRelevesAuGabarit = 138;

        /// <summary>Le calque de pose : celui des éléments ponctuels, déjà à la charte.</summary>
        public static string Calque() { return CalquesArod.ElementAssainissement; }

        /// <summary>Prix du clapet au classeur : **220,00 EUR**, unité non renseignée.</summary>
        public const double ClapetEuro = 220.0;

        /// <summary>
        /// Prix du fourreau au classeur : **2,00 EUR**, unité non renseignée elle aussi —
        /// `prix_base.json`, rubrique `fourniture`, désignation « Fourreau ». Le même
        /// montant et la même lacune d'unité que le « Grillage avertisseur ».
        /// </summary>
        public const double FourreauEuro = 2.0;

        /// <summary>
        /// La désignation du fourreau au classeur, **verbatim**. Le nom du bloc la reprend
        /// mot pour mot, et le banc le vérifie : un symbole tarifé doit porter le nom sous
        /// lequel il est tarifé, sans quoi le rapprochement se perd.
        /// </summary>
        public const string DesignationDuFourreauAuClasseur = "Fourreau";

        // ─────────────────────────────────────────────────────────────────────────────

        private static TraitDuSymbole Seg(double x1, double y1, double x2, double y2)
        {
            return new TraitDuSymbole
            {
                Type = PrimitiveSymbole.Segment,
                Coords = new[] { x1, y1, x2, y2 }
            };
        }

        private static TraitDuSymbole Cer(double cx, double cy, double r)
        {
            return new TraitDuSymbole
            {
                Type = PrimitiveSymbole.Cercle,
                Coords = new[] { cx, cy },
                Rayon = r
            };
        }

        private static TraitDuSymbole Rect(double demiL, double demiH)
        {
            return new TraitDuSymbole
            {
                Type = PrimitiveSymbole.PolyligneFermee,
                Coords = new[] { -demiL, -demiH, demiL, -demiH, demiL, demiH,
                                 -demiL, demiH }
            };
        }

        private static ReadOnlyCollection<TraitDuSymbole> Traits(
            params TraitDuSymbole[] t)
        {
            return new ReadOnlyCollection<TraitDuSymbole>(
                new List<TraitDuSymbole>(t));
        }

        /// <summary>
        /// Les neuf spécifications. L'ordre est celui de <see cref="ObjetDeConstat"/>.
        /// </summary>
        public static readonly ReadOnlyCollection<SpecSymbole> Specs =
            new ReadOnlyCollection<SpecSymbole>(new List<SpecSymbole>
            {
                // Deux compartiments : le debourbeur puis le separateur. T5 titre son
                // article « DEBOURBEUR / SEPARATEUR A GRAISSES » -- l'ouvrage est double,
                // et le symbole le montre par sa cloison.
                new SpecSymbole
                {
                    NomDuBloc = "Separateur graisses", MotCle = "GRAisses",
                    LargeurU = 0.8, HauteurU = 0.5, Constat = "restaurant_graisses",
                    Traits = Traits(Rect(0.40, 0.25),
                                    Seg(-0.10, -0.25, -0.10, 0.25),
                                    Seg(-0.40, 0.10, -0.10, 0.10),
                                    Seg(-0.10, -0.10, 0.40, -0.10))
                },
                // Plus petit, une seule cloison : CPS ne le demande que pour les
                // eplucheuses a legumes, et rien ne decrit un double compartiment.
                new SpecSymbole
                {
                    NomDuBloc = "Separateur fecules", MotCle = "FECules",
                    LargeurU = 0.6, HauteurU = 0.4, Constat = "restaurant_graisses",
                    Traits = Traits(Rect(0.30, 0.20),
                                    Seg(0.00, -0.20, 0.00, 0.20))
                },
                // Trois compartiments : debourbeur, separateur, obturateur automatique.
                // Le plus long des neuf, comme l'ouvrage reel.
                new SpecSymbole
                {
                    NomDuBloc = "Separateur hydrocarbures", MotCle = "HYDrocarbures",
                    LargeurU = 1.0, HauteurU = 0.5, Constat = "parking_hydrocarbures",
                    Traits = Traits(Rect(0.50, 0.25),
                                    Seg(-0.17, -0.25, -0.17, 0.25),
                                    Seg(0.17, -0.25, 0.17, 0.25),
                                    Cer(0.34, 0.00, 0.08))
                },
                // La lame : un cercle et trois rayons. Petit, comme une piece d'evier.
                new SpecSymbole
                {
                    NomDuBloc = "Broyeur evier", MotCle = "BROyeur",
                    LargeurU = 0.3, HauteurU = 0.3, Constat = "broyeurs",
                    Traits = Traits(Cer(0.00, 0.00, 0.15),
                                    Seg(0.00, 0.00, 0.15, 0.00),
                                    Seg(0.00, 0.00, -0.075, 0.13),
                                    Seg(0.00, 0.00, -0.075, -0.13))
                },
                // LE WC VU EN PLAN, et un CARRE a l'arriere la ou serait le reservoir
                // d'eau : c'est ce qui distingue un sanibroyeur d'un WC ordinaire, et
                // c'est le dessin demande a l'essai. Le gabarit porte bien un bloc
                // « WC », mais il compte 40 arcs pour 4,11 x 2,48 unites : hors du
                // registre de cette charte, qui tient entre 0,2 et 1,2.
                new SpecSymbole
                {
                    NomDuBloc = "wcsanibroyeur", MotCle = "SANibroyeur",
                    LargeurU = 0.25, HauteurU = 0.4, Constat = "broyeurs",
                    Traits = Traits(
                        // La cuvette : arriere droit, avant arrondi en pans coupes.
                        new TraitDuSymbole
                        {
                            Type = PrimitiveSymbole.PolyligneFermee,
                            Coords = new[] { -0.12, 0.06, -0.12, -0.08, -0.08, -0.17,
                                              0.00, -0.20, 0.08, -0.17, 0.12, -0.08,
                                              0.12, 0.06 }
                        },
                        // Le carre arriere, a la place du reservoir.
                        new TraitDuSymbole
                        {
                            Type = PrimitiveSymbole.PolyligneFermee,
                            Coords = new[] { -0.10, 0.06, 0.10, 0.06,
                                              0.10, 0.20, -0.10, 0.20 }
                        })
                },
                // Le plus grand des neuf : une piscine est un ouvrage de surface.
                new SpecSymbole
                {
                    NomDuBloc = "Bassin natation", MotCle = "BASsin",
                    LargeurU = 1.2, HauteurU = 0.6,
                    Constat = "vidange_piscine_bassin",
                    Traits = Traits(Rect(0.60, 0.30),
                                    Seg(-0.45, -0.30, -0.45, 0.30),
                                    Seg(-0.60, 0.00, -0.45, 0.00))
                },
                // DEUX enveloppes : la cuve et sa retention. La question porte sur
                // l'absence de la seconde, donc le symbole la porte explicitement.
                new SpecSymbole
                {
                    NomDuBloc = "Cuve avec retention", MotCle = "CUVe",
                    LargeurU = 0.7, HauteurU = 0.7,
                    Constat = "stockage_produits_liquides",
                    Traits = Traits(Rect(0.35, 0.35),
                                    Cer(0.00, 0.00, 0.22))
                },
                // Le battant, dans son cadre. Le seul des neuf a porter un prix.
                new SpecSymbole
                {
                    NomDuBloc = "Clapet anti-refoulement", MotCle = "CLApet",
                    LargeurU = 0.25, HauteurU = 0.25,
                    Constat = "anti_refoulement_contrebas", PrixEuro = ClapetEuro,
                    Traits = Traits(Rect(0.125, 0.125),
                                    Seg(-0.125, -0.125, 0.125, 0.125),
                                    Seg(0.00, 0.00, 0.09, -0.03))
                },
                // La pompe et le sens de refoulement : deux fleches vers le haut.
                new SpecSymbole
                {
                    NomDuBloc = "Poste de relevage", MotCle = "RELevage",
                    LargeurU = 0.6, HauteurU = 0.6,
                    Constat = "anti_refoulement_contrebas",
                    Traits = Traits(Cer(0.00, 0.00, 0.30),
                                    Seg(0.00, -0.20, 0.00, 0.20),
                                    Seg(-0.09, 0.08, 0.00, 0.20),
                                    Seg(0.09, 0.08, 0.00, 0.20))
                },
                // LA CUVE SEULE, sans son enveloppe de retention. Meme encombrement que
                // la cuve avec retention -- c'est le MEME ouvrage --, mais le cercle de
                // la cuve y est seul : l'absence se voit a ce qui manque. La croix la
                // marque, pour qu'un symbole incomplet ne passe pas pour un dessin
                // inacheve.
                new SpecSymbole
                {
                    NomDuBloc = "Cuve sans retention", MotCle = "SSRetention",
                    LargeurU = 0.7, HauteurU = 0.7,
                    Constat = "stockage_produits_liquides",
                    Traits = Traits(Cer(0.00, 0.00, 0.22),
                                    Seg(-0.35, -0.35, -0.22, -0.22),
                                    Seg(-0.22, -0.35, -0.35, -0.22))
                },
                // Le fourreau : le tuyau protege et son enveloppe, en coupe. Deux cercles
                // concentriques, comme l'ouvrage.
                new SpecSymbole
                {
                    NomDuBloc = DesignationDuFourreauAuClasseur, MotCle = "FOUrreau",
                    LargeurU = 0.4, HauteurU = 0.4,
                    Constat = "reseaux_publics_emprise_privee", PrixEuro = FourreauEuro,
                    Traits = Traits(Cer(0.00, 0.00, 0.20),
                                    Cer(0.00, 0.00, 0.13))
                },
                // Le puits et son sens : une fleche vers le BAS, dans l'ouvrage. Le
                // relevage, lui, pointe vers le haut -- les deux symboles se lisent
                // l'un contre l'autre, et c'est voulu.
                new SpecSymbole
                {
                    NomDuBloc = "Puits infiltration", MotCle = "PUIts",
                    LargeurU = 0.4, HauteurU = 0.4,
                    Constat = "etude_sol_infiltration",
                    Traits = Traits(Cer(0.00, 0.00, 0.20),
                                    Seg(0.00, 0.11, 0.00, -0.11),
                                    Seg(-0.08, -0.03, 0.00, -0.11),
                                    Seg(0.08, -0.03, 0.00, -0.11))
                },
                // La noue : un fosse peu profond, vu en plan -- long, a bouts biseautes,
                // avec son thalweg. Le plus plat des quatorze.
                new SpecSymbole
                {
                    NomDuBloc = "Noue", MotCle = "NOUe",
                    LargeurU = 1.0, HauteurU = 0.25,
                    Constat = "gestion_ep_parcelle",
                    Traits = Traits(
                        new TraitDuSymbole
                        {
                            Type = PrimitiveSymbole.PolyligneFermee,
                            Coords = new[] { -0.50, 0.00, -0.35, 0.12, 0.35, 0.12,
                                             0.50, 0.00, 0.35, -0.12, -0.35, -0.12 }
                        },
                        Seg(-0.35, 0.00, 0.35, 0.00))
                },
                // Le bassin : son emprise, sa ligne d'eau et ses deux talus. Ce n'est
                // PAS le bassin de natation, qui est un autre ouvrage et un autre
                // constat.
                new SpecSymbole
                {
                    NomDuBloc = "Bassin retention", MotCle = "RETention",
                    LargeurU = 0.9, HauteurU = 0.6,
                    Constat = "gestion_ep_parcelle",
                    Traits = Traits(Rect(0.45, 0.30),
                                    Seg(-0.45, 0.10, 0.45, 0.10),
                                    Seg(-0.45, 0.30, -0.30, -0.30),
                                    Seg(0.45, 0.30, 0.30, -0.30))
                }
            });

        // ─────────────────────────────────────────────────────────────────────────────

        /// <summary>La spécification d'un objet, ou null pour <c>Aucun</c>.</summary>
        public static SpecSymbole Spec(ObjetDeConstat o)
        {
            int i = (int)o - 1;
            if (i < 0 || i >= Specs.Count) return null;
            return Specs[i];
        }

        /// <summary>Les neuf objets, dans l'ordre des spécifications.</summary>
        public static ObjetDeConstat[] LesNeuf()
        {
            ObjetDeConstat[] a = new ObjetDeConstat[Specs.Count];
            for (int i = 0; i < Specs.Count; i++) a[i] = (ObjetDeConstat)(i + 1);
            return a;
        }

        /// <summary>Le nom du bloc d'un objet, ou null.</summary>
        public static string NomDuBloc(ObjetDeConstat o)
        {
            SpecSymbole s = Spec(o);
            return s == null ? null : s.NomDuBloc;
        }

        /// <summary>
        /// L'objet d'un nom de bloc. La casse et les espaces de bord sont ignorés ;
        /// un nom inconnu rend <c>Aucun</c> — rien n'est supposé.
        /// </summary>
        public static ObjetDeConstat Objet(string nomBloc)
        {
            string n = (nomBloc ?? string.Empty).Trim();
            if (n.Length == 0) return ObjetDeConstat.Aucun;
            for (int i = 0; i < Specs.Count; i++)
            {
                if (string.Equals(Specs[i].NomDuBloc, n,
                                  StringComparison.OrdinalIgnoreCase))
                    return (ObjetDeConstat)(i + 1);
            }
            return ObjetDeConstat.Aucun;
        }

        /// <summary>Ce nom de bloc est-il l'un des neuf ?</summary>
        public static bool EstSymboleDeConstat(string nomBloc)
        {
            return Objet(nomBloc) != ObjetDeConstat.Aucun;
        }

        /// <summary>L'objet nommé par un mot-clé d'invite. <c>Aucun</c> par défaut.</summary>
        public static ObjetDeConstat ObjetDepuisMotCle(string motCle)
        {
            string m = (motCle ?? string.Empty).Trim();
            if (m.Length == 0) return ObjetDeConstat.Aucun;
            for (int i = 0; i < Specs.Count; i++)
            {
                if (string.Equals(Specs[i].MotCle, m,
                                  StringComparison.OrdinalIgnoreCase))
                    return (ObjetDeConstat)(i + 1);
            }
            return ObjetDeConstat.Aucun;
        }

        /// <summary>Les objets qui ouvrent ce constat.</summary>
        public static ObjetDeConstat[] PourLeConstat(string constat)
        {
            List<ObjetDeConstat> l = new List<ObjetDeConstat>();
            for (int i = 0; i < Specs.Count; i++)
            {
                if (string.Equals(Specs[i].Constat, constat,
                                  StringComparison.OrdinalIgnoreCase))
                    l.Add((ObjetDeConstat)(i + 1));
            }
            return l.ToArray();
        }

        /// <summary>Les constats distincts que les neuf symboles ouvrent.</summary>
        public static string[] ConstatsOuverts()
        {
            List<string> vus = new List<string>();
            foreach (SpecSymbole s in Specs)
            {
                if (!vus.Contains(s.Constat)) vus.Add(s.Constat);
            }
            return vus.ToArray();
        }

        /// <summary>
        /// L'encombrement réel des traits d'un symbole : `largeur, hauteur`. Sert au banc
        /// à confronter la géométrie à l'encombrement **déclaré**.
        /// </summary>
        public static double[] EncombrementReel(ObjetDeConstat o)
        {
            SpecSymbole s = Spec(o);
            if (s == null) return null;
            double minX = double.MaxValue, maxX = double.MinValue;
            double minY = double.MaxValue, maxY = double.MinValue;
            foreach (TraitDuSymbole t in s.Traits)
            {
                if (t.Type == PrimitiveSymbole.Cercle)
                {
                    Borner(t.Coords[0] - t.Rayon, ref minX, ref maxX);
                    Borner(t.Coords[0] + t.Rayon, ref minX, ref maxX);
                    Borner(t.Coords[1] - t.Rayon, ref minY, ref maxY);
                    Borner(t.Coords[1] + t.Rayon, ref minY, ref maxY);
                    continue;
                }
                for (int i = 0; i + 1 < t.Coords.Length; i += 2)
                {
                    Borner(t.Coords[i], ref minX, ref maxX);
                    Borner(t.Coords[i + 1], ref minY, ref maxY);
                }
            }
            return new[] { maxX - minX, maxY - minY };
        }

        private static void Borner(double v, ref double mini, ref double maxi)
        {
            if (v < mini) mini = v;
            if (v > maxi) maxi = v;
        }

        // ─────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// La décision de charte, dite en clair et produite à chaque pose. C'est le seul
        /// endroit de tout ce code où une convention est posée sans source.
        /// </summary>
        public static string LaDecisionDeCharte()
        {
            return "CES " + NbSymboles.ToString(CultureInfo.InvariantCulture)
                 + " SYMBOLES SONT UNE DECISION DE CHARTE, PAS UN FAIT DU REFERENTIEL."
                 + " Le gabarit n'en a aucun : ses " + BlocsDuGabarit
                       .ToString(CultureInfo.InvariantCulture) + " blocs reutilisables"
                 + " sont des regards, des tes, des siphons, un depart de chute, un"
                 + " dauphin EP, une colonne, un BPE, une fleche, un marqueur de defaut,"
                 + " une echelle et un nord, et aucun de ses "
                 + BlocsRelevesAuGabarit.ToString(CultureInfo.InvariantCulture)
                 + " blocs releves ne porte ces objets. Les NOMS reprennent les mots du"
                 + " reglement -- separateur a graisses, debourbeur, dispositif de"
                 + " broyage, bassin de natation, stockage avec retention, puits"
                 + " d'infiltration, noue, bassin de retention --, le CALQUE"
                 + " est celui que la charte donne deja aux elements ponctuels"
                 + " d'assainissement -- aucun calque nouveau pour EUX, le seul ajoute"
                 + " depuis l'est pour le reseau public et vient d'ailleurs --, et la"
                 + " GEOMETRIE reste dans le registre des blocs"
                 + " existants : segments, cercles, polylignes fermees, aucun texte"
                 + " interieur. Rien d'autre n'est pose. Si la charte en decide autrement,"
                 + " un seul fichier est a reprendre.";
        }

        /// <summary>
        /// Les prix : un seul des neuf objets en a un. Produit par les modes qui
        /// chiffrent.
        /// </summary>
        public static string AucunPrixAuClasseur()
        {
            List<string> sans = new List<string>();
            foreach (SpecSymbole s in Specs)
            {
                if (double.IsNaN(s.PrixEuro)) sans.Add(s.NomDuBloc);
            }
            // CORRIGE : ce texte disait « UN SEUL », et c'etait vrai des neuf premiers.
            // Le fourreau est tarife, lui aussi.
            return "DEUX DES " + NbSymboles.ToString(CultureInfo.InvariantCulture)
                 + " OBJETS ONT UN PRIX AU CLASSEUR, PAS PLUS. prix_base.json porte"
                 + " « Clapet anti retour PVC » a "
                 + ClapetEuro.ToString("0.00", CultureInfo.InvariantCulture)
                 + " EUR et « " + DesignationDuFourreauAuClasseur + " » a "
                 + FourreauEuro.ToString("0.00", CultureInfo.InvariantCulture)
                 + " EUR -- tous deux SANS UNITE renseignee, la meme lacune que pour le"
                 + " grillage avertisseur, tarife 2 EUR sans dire s'il s'agit du metre ou"
                 + " du rouleau. Les "
                 + sans.Count.ToString(CultureInfo.InvariantCulture) + " autres -- "
                 + string.Join(", ", sans.ToArray()) + " -- n'y figurent pas, ni au"
                 + " bordereau. Poser le symbole permet de LIRE l'ouvrage au plan ; le"
                 + " CHIFFRER demande un prix, et ce prix est a trancher au classeur."
                 + " Ce passage n'en invente aucun.";
        }

        /// <summary>Ce que les neuf symboles ouvrent, et ce qu'ils n'ouvrent pas.</summary>
        public static string CeQueLesSymbolesOuvrent()
        {
            string[] c = ConstatsOuverts();
            return "LES " + NbSymboles.ToString(CultureInfo.InvariantCulture)
                 + " SYMBOLES OUVRENT " + c.Length
                       .ToString(CultureInfo.InvariantCulture) + " CONSTATS -- "
                 + string.Join(", ", c) + " -- et ils n'en ouvrent pas un de plus. Un"
                 + " symbole rend l'objet LISIBLE au plan : il ne rend lisible ni"
                 + " l'activite qui l'exige (restaurant, garage, station-service), ni"
                 + " l'anciennete du batiment dont depend l'interdiction des broyeurs, ni"
                 + " la conformite de l'ouvrage, ni son entretien. Ces questions restent"
                 + " hors du dessin, et les modes le disent chacun a sa place.";
        }

        /// <summary>Le libellé d'un objet, pour les invites et les bilans.</summary>
        public static string Libelle(ObjetDeConstat o)
        {
            SpecSymbole s = Spec(o);
            if (s == null) return "aucun objet";
            return s.NomDuBloc + " (" + s.LargeurU.ToString("0.0#",
                       CultureInfo.InvariantCulture) + " x "
                 + s.HauteurU.ToString("0.0#", CultureInfo.InvariantCulture) + " u)";
        }
    }
}
