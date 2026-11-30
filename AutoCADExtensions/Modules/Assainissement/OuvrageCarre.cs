using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Mémoire de session d'une famille d'ouvrage (cote, fil d'eau).</summary>
    internal sealed class MemoireOuvrage
    {
        internal double CoteCm = 60.0;
        internal string FilEau = "";
    }

    /// <summary>
    /// Ce qui distingue une famille d'ouvrage carré d'une autre : rien que des noms.
    /// </summary>
    internal sealed class OuvrageCarreSpec
    {
        /// <summary>« du regard », « de la grille » — pour les invites.</summary>
        internal string LibelleGenitif;
        /// <summary>Préfixe des blocs par dimension : « Regard », « Grille ».</summary>
        internal string BlocPrefix;
        /// <summary>Bloc dynamique du gabarit : « R01Carre », « G01grille ».</summary>
        internal string BlocGeometrie;
        /// <summary>Préfixe de repère : « R », « G » (vocabulaire contrôlé AROD).</summary>
        internal string PrefixeRepere;
        /// <summary>Mémoire de session propre à la famille.</summary>
        internal MemoireOuvrage Memoire;
        /// <summary>
        /// Vrai si la famille offre le choix de la FORME du cadre et de la CHAMBRE
        /// intérieure — vrai pour le regard, faux pour la grille avaloir, qui n'a ni
        /// chambre ni version rectangulaire au gabarit. Faux ⇒ le geste est exactement
        /// celui d'avant ce choix, invite pour invite.
        /// </summary>
        internal bool FormeAuChoix;
    }

    /// <summary>
    /// Pose d'un ouvrage CARRÉ du gabarit — regard de visite ou grille avaloir : ce sont
    /// le même geste et les mêmes règles, seuls changent les noms de blocs et le préfixe
    /// de repère. Deux commandes minces (<see cref="RegardCommands"/>, <see cref="GrilleCommands"/>)
    /// appellent ce corps commun plutôt que de le dupliquer.
    ///
    /// Deux chemins, dans cet ordre — et l'ordre compte :
    ///   • bloc PAR DIMENSION (`Regard 60x60`, `Grille 40x40`) : géométrie SEULE (un carré
    ///     et trois cercles pour le regard), donc notre étiquette est la seule du dessin.
    ///     C'est le chemin normal ;
    ///   • à défaut, bloc DYNAMIQUE (`R01Carre` / `G01grille` / `R02Rectangle`). Attention :
    ///     **chaque état de ces blocs embarque son propre MTEXT** figé (« R1 / 20x20 /
    ///     Fe : 0.00 », hauteur 0,2, relevé dans le gabarit). Ce texte appartient à la
    ///     DÉFINITION : il n'est pas modifiable par instance. On ne pose donc PAS d'étiquette
    ///     par-dessus — sinon le plan en porte deux, dont une fausse.
    /// Rien n'est supposé : les blocs sont cherchés dans la table du dessin.
    ///
    /// Les décisions sont dans <see cref="RegardRules"/> (sans dépendance AutoCAD) ; la
    /// justification de l'étiquette réutilise <see cref="ColonneRules.Justification"/> —
    /// c'est la même règle de plan. Une seule transaction ⇒ un seul Undo.
    /// </summary>
    internal static class OuvrageCarre
    {
        /// <summary>Pose un ouvrage carré (regard, grille avaloir) et son étiquette.</summary>
        internal static void Poser(OuvrageCarreSpec spec)
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            if (doc == null) return;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            // Les tailles ne sont pas figées dans le code : on lit ce que le DESSIN offre.
            // (Le bloc dynamique du gabarit imbrique les « Regard NxN » : les poser dans le
            // dessin suffit à les faire apparaître dans la table des blocs.)
            Dictionary<int, string> blocsParTaille = TaillesDisponibles(db, spec.BlocPrefix);
            bool geometrieDynamique = BlocPresent(db, spec.BlocGeometrie);
            bool blocDuGabaritDisponible = blocsParTaille.Count > 0 || geometrieDynamique;

            // Une famille SANS choix de forme (la grille) ne sait rien tracer : sans bloc,
            // elle n'a rien à poser, et elle le dit comme avant. Le regard, lui, trace.
            if (!blocDuGabaritDisponible && !spec.FormeAuChoix)
            {
                ed.WriteMessage("\nNi « " + spec.BlocGeometrie + " » ni « "
                    + spec.BlocPrefix + " NxN » dans ce dessin. Ouvre le gabarit AROD,"
                    + " ou insère un regard une première fois.");
                return;
            }

            // ── la forme du CADRE, puis ses cotes ───────────────────────────────
            FormeRegard forme = FormeRegard.Carre;
            if (spec.FormeAuChoix && !PromptForme(ed, out forme)) return;

            double coteCm;
            if (!PromptCote(ed, spec, blocsParTaille, out coteCm)) return;

            double longueurCm = coteCm, largeurCm = coteCm;
            if (forme == FormeRegard.Rectangle)
            {
                if (!PromptLargeur(ed, out largeurCm)) return;
                if (!RegardFormeRules.EstRectangulaire(longueurCm, largeurCm))
                {
                    // Deux cotes égales, c'est un carré : le dire, plutôt que de créer un
                    // bloc « rectangle » qui n'en est pas un.
                    forme = FormeRegard.Carre;
                    largeurCm = longueurCm;
                    ed.WriteMessage("\nLes deux cotes sont égales : c'est un carré.");
                }
            }

            // ── la CHAMBRE intérieure ───────────────────────────────────────────
            FormeChambre chambre = RegardFormeRules.ChambreParDefaut(forme);
            double chambreA = 0.0, chambreB = 0.0;
            if (spec.FormeAuChoix)
            {
                if (!PromptChambre(ed, forme, out chambre)) return;
                if (RegardFormeRules.ChambreTracee(chambre)
                    && !PromptCotesChambre(ed, chambre, longueurCm, largeurCm,
                                           out chambreA, out chambreB)) return;
                if (RegardFormeRules.ChambreDeborde(chambre, longueurCm, largeurCm,
                                                    chambreA, chambreB))
                {
                    // Presque toujours une faute de frappe. Elle est dite, et la saisie
                    // est respectée : corriger une mesure en silence serait pire.
                    ed.WriteMessage("\nLa chambre saisie SORT du cadre ("
                        + RegardFormeRules.FormatCote(longueurCm, largeurCm)
                        + " cm) : elle est tracée telle quelle, à vérifier.");
                }
            }

            RouteDuRegard route = spec.FormeAuChoix
                ? RegardFormeRules.Route(forme, chambre, blocDuGabaritDisponible)
                : RouteDuRegard.BlocDuGabarit;

            if (route == RouteDuRegard.Dessin)
            {
                ed.WriteMessage("\n" + RegardFormeRules.Libelle(forme, chambre) + " : "
                    + (blocDuGabaritDisponible
                        ? "aucun bloc du gabarit ne porte cette combinaison"
                        : "ni « " + spec.BlocGeometrie + " » ni « " + spec.BlocPrefix
                          + " NxN » dans ce dessin")
                    + ", le regard est TRACÉ — cadre en trait plein, chambre en « "
                    + RegardFormeRules.TypeDeLigneChambre() + " », sur "
                    + RegardFormeRules.CalqueChambre() + ".");
            }

            // Sans liste de tailles (dessin qui n'a que le bloc dynamique), la cote arrondie
            // au cm supérieur sert d'état candidat : on essaie plutôt que de refuser.
            // Sur la route du TRACÉ, rien de tout cela n'a de sens : la cote est tracée
            // telle quelle, donc aucun plafond à annoncer.
            int? tailleTrouvee = RegardRules.TailleRegard(coteCm, blocsParTaille.Keys);
            int? taille = tailleTrouvee.HasValue
                ? tailleTrouvee
                : (int?)(int)Math.Ceiling(coteCm);

            string nomBloc = tailleTrouvee.HasValue ? blocsParTaille[tailleTrouvee.Value] : null;

            if (route == RouteDuRegard.BlocDuGabarit
                && RegardRules.EstPlafonne(coteCm, blocsParTaille.Keys))
            {
                ed.WriteMessage("\nCote " + coteCm.ToString("0.#", CultureInfo.InvariantCulture)
                    + " cm supérieure au plus grand bloc du dessin (" + nomBloc
                    + ") : le symbole est plafonné.");
            }

            string repere;
            if (!PromptRepere(ed, db, spec.PrefixeRepere, out repere, ColonneConfig.LayerName)) return;

            string filEau;
            if (!PromptFilEau(ed, spec.Memoire, out filEau)) return;

            // Le point d'insertion : cliqué, ou calculé par DEUX AXES DÉCALÉS. Le
            // dialogue est partagé avec COLONNE, TE et SIPHON — cinq copies auraient fini
            // par ne plus proposer la même chose.
            Point3d centre;
            if (!PlacementDeuxAxes.PromptPoint(
                    ed, db, "\nPoint d'insertion " + spec.LibelleGenitif, out centre)) return;

            // L'orientation n'est demandée que pour un RECTANGLE : c'est le seul cas où
            // elle change le dessin. Un carré posé par le gabarit l'est à zéro, et le
            // rester évite une invite de plus dans le geste courant.
            double angleTrace = 0.0;
            if (route == RouteDuRegard.Dessin && forme == FormeRegard.Rectangle)
            {
                PromptAngleOptions pao = new PromptAngleOptions(
                    "\nDirection du grand côté <0>: ")
                {
                    UseBasePoint = true,
                    BasePoint = centre,
                    UseDashedLine = true,
                    DefaultValue = 0.0,
                    UseDefaultValue = true
                };
                PromptDoubleResult ra = ed.GetAngle(pao);
                if (ra.Status == PromptStatus.Cancel) return;
                if (ra.Status == PromptStatus.OK) angleTrace = ra.Value;
            }

            PromptPointOptions txtOpts = new PromptPointOptions(
                "\nPoint de l'étiquette: ")
            {
                UseBasePoint = true,
                BasePoint = centre,
                UseDashedLine = true
            };
            PromptPointResult txtRes = ed.GetPoint(txtOpts);
            if (txtRes.Status != PromptStatus.OK) return;

            JustifEtiquette justif = ColonneRules.Justification(centre.X, txtRes.Value.X);
            // La dimension écrite est celle qui a été MESURÉE, à deux cotes s'il y en a
            // deux (« 60x40 ») : `profondeurs.py` lit bien les deux formes, c'est vérifié.
            string dimension = RegardFormeRules.FormatCote(longueurCm, largeurCm);
            string etiquette = RegardRules.Etiquette(repere, dimension, filEau);

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    AssainissementDraw.EnsureLayer(tr, db, ColonneConfig.LayerName);

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord espace = (BlockTableRecord)tr.GetObject(
                        db.CurrentSpaceId, OpenMode.ForWrite);

                    // ── le symbole ──────────────────────────────────────────────
                    // D'abord le bloc PAR DIMENSION : il ne porte que la géométrie, donc
                    // notre étiquette sera la seule. Le bloc dynamique n'est qu'un repli,
                    // parce qu'il embarque un texte figé qu'on ne peut pas corriger.
                    string symbolePose;
                    bool etiquetteDejaDansLeBloc = false;

                    if (route == RouteDuRegard.Dessin)
                    {
                        BilanRegardTrace bilan = new BilanRegardTrace();
                        RegardDessin.Poser(tr, db, espace, centre, angleTrace,
                                           longueurCm, largeurCm, chambre,
                                           chambreA, chambreB, repere,
                                           ColonneConfig.LayerName, bilan);
                        symbolePose = "« " + bilan.NomBloc + " » "
                            + (bilan.BlocDejaPresent
                                ? "(définition déjà dans le dessin, réutilisée)"
                                : "(définition créée)");

                        // Le motif tireté n'existe pas dans tous les dessins. Quand il
                        // manque, la chambre est quand même tracée — mais en trait plein,
                        // et c'est dit plutôt que tu.
                        if (bilan.ChambreTracee && !bilan.BlocDejaPresent
                            && !bilan.MotifApplique)
                        {
                            ed.WriteMessage("\nCe dessin ne porte pas le type de ligne « "
                                + RegardFormeRules.TypeDeLigneChambre() + " » : la chambre"
                                + " est tracée en trait plein. Charge-le (Format, Type de"
                                + " ligne) ou ouvre le gabarit AROD, qui le porte.");
                        }
                        // Un bloc tracé n'embarque AUCUN texte : l'étiquette qui suit est
                        // donc juste, et c'est tout l'intérêt par rapport au bloc dynamique.
                    }
                    else if (nomBloc != null && bt.Has(nomBloc))
                    {
                        BlockReference bref = new BlockReference(centre, bt[nomBloc]);
                        bref.Layer = ColonneConfig.LayerName;
                        espace.AppendEntity(bref);
                        tr.AddNewlyCreatedDBObject(bref, true);
                        // Le repère sur le SYMBOLE : c'est ce qui rend le réseau
                        // reconstituable pour le calcul du fil d'eau.
                        AssainissementDraw.MarquerRepere(tr, db, bref, repere);
                        symbolePose = nomBloc;
                    }
                    else if (bt.Has(spec.BlocGeometrie))
                    {
                        BlockReference bref = new BlockReference(centre, bt[spec.BlocGeometrie]);
                        bref.Layer = ColonneConfig.LayerName;
                        espace.AppendEntity(bref);
                        tr.AddNewlyCreatedDBObject(bref, true);
                        AssainissementDraw.MarquerRepere(tr, db, bref, repere);

                        string etatRetenu = AssainissementDraw.SetVisibiliteState(
                            bref, RegardRules.EtatsVisibiliteCandidats(taille.Value));
                        symbolePose = spec.BlocGeometrie
                            + (etatRetenu != null ? " (" + etatRetenu + ")" : "");
                        if (etatRetenu == null)
                        {
                            List<string> offerts = AssainissementDraw.EtatsDisponibles(bref);
                            ed.WriteMessage("\nAucun état de visibilité ne correspond à "
                                + taille.Value.ToString(CultureInfo.InvariantCulture)
                                + " dans « " + spec.BlocGeometrie + " »"
                                + (offerts.Count > 0
                                    ? " ; ce bloc propose : " + string.Join(" / ", offerts.ToArray()) + "."
                                    : " : le bloc est posé tel quel, à régler à la main."));
                        }

                        // Chaque état de ces blocs affiche son propre MTEXT figé.
                        etiquetteDejaDansLeBloc = true;
                        ed.WriteMessage("\n« " + spec.BlocGeometrie + " » porte sa propre"
                            + " étiquette, figée dans sa définition (« R1 / NxN / Fe : 0.00 ») :"
                            + " aucune étiquette n'est ajoutée par-dessus, ce serait un doublon."
                            + " Pour une étiquette juste, insère « " + spec.BlocPrefix
                            + " NxN » dans le dessin et relance.");
                    }
                    else
                    {
                        ed.WriteMessage("\nNi « " + (nomBloc ?? spec.BlocPrefix + " NxN")
                            + " » ni « " + spec.BlocGeometrie + " » dans ce dessin.");
                        tr.Abort();
                        return;
                    }

                    // ── l'étiquette : bloc à attributs du gabarit, sinon MTEXT ───
                    string etiquettePosee;
                    if (etiquetteDejaDansLeBloc)
                    {
                        etiquettePosee = "aucune (portée par le bloc)";
                    }
                    else if (bt.Has(RegardConfig.BlockEtiquette))
                    {
                        AssainissementDraw.InsererBlocAvecAttributs(
                            tr, espace, bt[RegardConfig.BlockEtiquette], txtRes.Value,
                            ColonneConfig.LayerName,
                            RegardRules.ValeursEtiquette(
                                repere, dimension, filEau,
                                RegardConfig.TagNom, RegardConfig.TagDimension,
                                RegardConfig.TagFilEau, RegardConfig.FilEauInconnu));
                        etiquettePosee = RegardConfig.BlockEtiquette;
                    }
                    else
                    {
                        MText mtext = new MText();
                        mtext.SetDatabaseDefaults();
                        mtext.Layer = ColonneConfig.LayerName;
                        mtext.TextHeight = RegardConfig.TextHeight;   // 0,2 — cf. gabarit, pas 0,17
                        mtext.Width = 0.0;
                        mtext.Contents = etiquette;
                        mtext.Attachment = justif == JustifEtiquette.HautGauche
                            ? AttachmentPoint.TopLeft
                            : AttachmentPoint.TopRight;
                        mtext.Location = txtRes.Value;

                        TextStyleTable styles = (TextStyleTable)tr.GetObject(db.TextStyleTableId, OpenMode.ForRead);
                        if (styles.Has(ColonneConfig.TextStyle))
                        {
                            mtext.TextStyleId = styles[ColonneConfig.TextStyle];
                        }

                        espace.AppendEntity(mtext);
                        tr.AddNewlyCreatedDBObject(mtext, true);
                        etiquettePosee = "MTEXT";
                    }

                    tr.Commit();

                    spec.Memoire.CoteCm = coteCm;
                    spec.Memoire.FilEau = filEau;

                    ed.WriteMessage(etiquetteDejaDansLeBloc
                        ? "\n" + symbolePose + " posé, sans étiquette ajoutée."
                        : "\n" + symbolePose + " + " + etiquettePosee + " « "
                          + etiquette.Replace("\\P", " ") + " »"
                          + (etiquettePosee == "MTEXT"
                              ? (justif == JustifEtiquette.HautGauche ? ", calé à gauche." : ", calé à droite.")
                              : "."));
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage("\nErreur: " + ex.Message);
                }
            }
        }

        // ═════════════════════════════════════════════════════════════════════════
        // Saisie
        // ═════════════════════════════════════════════════════════════════════════

        private static bool PromptCote(Editor ed, OuvrageCarreSpec spec, Dictionary<int, string> blocsParTaille, out double coteCm)
        {
            coteCm = spec.Memoire.CoteCm;

            List<int> tailles = new List<int>(blocsParTaille.Keys);
            tailles.Sort();
            if (tailles.Count > 0)
            {
                ed.WriteMessage("\nTailles présentes dans ce dessin (cm) : "
                    + string.Join(" / ", tailles.ConvertAll(
                        t => t.ToString(CultureInfo.InvariantCulture))));
            }

            PromptDoubleOptions opts = new PromptDoubleOptions("\nCote intérieure " + spec.LibelleGenitif + " [cm]: ")
            {
                DefaultValue = spec.Memoire.CoteCm,
                UseDefaultValue = true,
                AllowNegative = false,
                AllowZero = false
            };
            PromptDoubleResult res = ed.GetDouble(opts);
            if (res.Status != PromptStatus.OK) return false;
            coteCm = res.Value;
            return true;
        }

        /// <summary>
        /// Forme du CADRE : carré (une cote) ou rectangle (deux). Le carré est le défaut,
        /// parce que c'est ce que la commande posait avant ce choix et ce que le gabarit
        /// porte en blocs. Les mots viennent de <see cref="RegardFormeRules.MotsForme"/> :
        /// une seule source, sinon l'invite et la règle finissent par ne plus s'accorder.
        /// </summary>
        private static bool PromptForme(Editor ed, out FormeRegard forme)
        {
            forme = FormeRegard.Carre;

            PromptKeywordOptions opts = new PromptKeywordOptions(
                "\nForme du cadre [Carre/Rectangle] <Carre>: ");
            foreach (string mot in RegardFormeRules.MotsForme()) opts.Keywords.Add(mot);
            opts.Keywords.Default = RegardFormeRules.MotsForme()[0];
            opts.AllowNone = true;

            PromptResult res = ed.GetKeywords(opts);
            if (res.Status == PromptStatus.None) return true;
            if (res.Status != PromptStatus.OK) return false;
            if (res.StringResult == "Rectangle") forme = FormeRegard.Rectangle;
            return true;
        }

        /// <summary>
        /// Seconde cote d'un cadre rectangulaire. Sans mémoire de session : la largeur
        /// d'un regard rectangulaire n'a pas de valeur courante, et en proposer une
        /// inviterait à la valider sans la mesurer.
        /// </summary>
        private static bool PromptLargeur(Editor ed, out double largeurCm)
        {
            largeurCm = 0.0;
            PromptDoubleOptions opts = new PromptDoubleOptions(
                "\nLargeur intérieure [cm]: ")
            {
                AllowNegative = false,
                AllowZero = false,
                AllowNone = false
            };
            PromptDoubleResult res = ed.GetDouble(opts);
            if (res.Status != PromptStatus.OK) return false;
            largeurCm = res.Value;
            return true;
        }

        /// <summary>
        /// Forme de la CHAMBRE intérieure. Trois réponses, dont la troisième est le geste
        /// d'avant : `Gabarit` pose le bloc tel quel, avec la chambre ronde en trait plein
        /// qu'il dessine lui-même. Elle est le défaut sur un carré — une touche Entrée ne
        /// doit pas changer un plan déjà commencé — et elle n'est pas offerte sur un
        /// rectangle, qui n'a aucun bloc au gabarit.
        /// </summary>
        private static bool PromptChambre(Editor ed, FormeRegard forme, out FormeChambre chambre)
        {
            chambre = RegardFormeRules.ChambreParDefaut(forme);
            bool gabaritPossible = forme == FormeRegard.Carre;

            string defaut = chambre == FormeChambre.Gabarit ? "Gabarit" : "Circulaire";
            PromptKeywordOptions opts = new PromptKeywordOptions(
                "\nChambre intérieure ["
                + (gabaritPossible ? "Circulaire/Rectangulaire/Gabarit" : "Circulaire/Rectangulaire")
                + "] <" + defaut + ">: ");
            foreach (string mot in RegardFormeRules.MotsChambre())
            {
                if (mot == "Gabarit" && !gabaritPossible) continue;
                opts.Keywords.Add(mot);
            }
            opts.Keywords.Default = defaut;
            opts.AllowNone = true;

            PromptResult res = ed.GetKeywords(opts);
            if (res.Status == PromptStatus.None) return true;
            if (res.Status != PromptStatus.OK) return false;
            if (res.StringResult == "Circulaire") chambre = FormeChambre.Circulaire;
            else if (res.StringResult == "Rectangulaire") chambre = FormeChambre.Rectangulaire;
            else chambre = FormeChambre.Gabarit;
            return true;
        }

        /// <summary>
        /// Cotes de la chambre, en centimètres. Proposées À L'APLOMB du cadre, jamais en
        /// retrait : aucune épaisseur de paroi ne se déduit du gabarit, dont les blocs
        /// dessinent quatre rapports différents pour quatre tailles — voir
        /// <see cref="RegardFormeRules.AucuneEpaisseurDeParoiNeSeDeduit"/>. Une proposition
        /// à l'aplomb se voit et se corrige ; un retrait inventé ne se verrait pas.
        /// </summary>
        private static bool PromptCotesChambre(Editor ed, FormeChambre chambre,
                                               double longueurCm, double largeurCm,
                                               out double aCm, out double bCm)
        {
            aCm = 0.0;
            bCm = 0.0;

            if (chambre == FormeChambre.Circulaire)
            {
                double propose = RegardFormeRules.DiametreChambreParDefautCm(longueurCm, largeurCm);
                PromptDoubleOptions opts = new PromptDoubleOptions(
                    "\nDiamètre de la chambre [cm]: ")
                {
                    DefaultValue = propose,
                    UseDefaultValue = true,
                    AllowNegative = false,
                    AllowZero = false
                };
                PromptDoubleResult res = ed.GetDouble(opts);
                if (res.Status != PromptStatus.OK) return false;
                aCm = res.Value;
                return true;
            }

            PromptDoubleOptions oL = new PromptDoubleOptions(
                "\nLongueur de la chambre [cm]: ")
            {
                DefaultValue = longueurCm,
                UseDefaultValue = true,
                AllowNegative = false,
                AllowZero = false
            };
            PromptDoubleResult rL = ed.GetDouble(oL);
            if (rL.Status != PromptStatus.OK) return false;
            aCm = rL.Value;

            PromptDoubleOptions ol = new PromptDoubleOptions(
                "\nLargeur de la chambre [cm]: ")
            {
                DefaultValue = largeurCm,
                UseDefaultValue = true,
                AllowNegative = false,
                AllowZero = false
            };
            PromptDoubleResult rl = ed.GetDouble(ol);
            if (rl.Status != PromptStatus.OK) return false;
            bCm = rl.Value;
            return true;
        }

        /// <summary>
        /// Propose le repère suivant (lu dans le dessin) et laisse le remplacer : une
        /// numérotation par zone ou avec des trous reste possible.
        /// </summary>
        internal static bool PromptRepere(Editor ed, Database db, string prefixeRepere, out string repere, params string[] calques)
        {
            string propose = RegardRules.RepereSuivant(ReperesExistants(db, calques), prefixeRepere);
            repere = propose;

            PromptStringOptions opts = new PromptStringOptions(
                "\nRepère <" + propose + ">: ")
            {
                AllowSpaces = false
            };
            PromptResult res = ed.GetString(opts);
            if (res.Status == PromptStatus.None) return true;          // Entrée = valeur proposée
            if (res.Status != PromptStatus.OK) return false;
            if (!string.IsNullOrWhiteSpace(res.StringResult)) repere = res.StringResult.Trim();
            return true;
        }

        /// <summary>
        /// Fil d'eau (m), facultatif : Entrée le laisse vide et l'étiquette n'aura que deux
        /// lignes. La virgule est acceptée.
        /// </summary>
        internal static bool PromptFilEau(Editor ed, MemoireOuvrage memoire, out string filEau)
        {
            filEau = memoire.FilEau;
            string defaut = string.IsNullOrEmpty(filEau) ? "aucun" : filEau;
            PromptStringOptions opts = new PromptStringOptions(
                "\nFil d'eau [m] <" + defaut + ">: ")
            {
                AllowSpaces = false
            };
            PromptResult res = ed.GetString(opts);
            if (res.Status == PromptStatus.None) return true;
            if (res.Status != PromptStatus.OK) return false;
            if (!string.IsNullOrWhiteSpace(res.StringResult)) filEau = res.StringResult.Trim();
            return true;
        }

        // ═════════════════════════════════════════════════════════════════════════
        // Lecture du dessin
        // ═════════════════════════════════════════════════════════════════════════

        /// <summary>Vrai si une définition de bloc de ce nom existe dans le dessin.</summary>
        internal static bool BlocPresent(Database db, string nom)
        {
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                bool present = bt.Has(nom);
                tr.Commit();
                return present;
            }
        }

        /// <summary>
        /// Tailles de regard réellement disponibles → nom EXACT du bloc correspondant.
        /// On lit la table des blocs plutôt que de figer une série : l'orthographe et les
        /// tailles du gabarit ne sont pas vérifiables depuis le code.
        /// </summary>
        private static Dictionary<int, string> TaillesDisponibles(Database db, string prefixeBloc)
        {
            Dictionary<int, string> res = new Dictionary<int, string>();
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                foreach (ObjectId id in bt)
                {
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(id, OpenMode.ForRead);
                    if (btr.IsAnonymous || btr.IsLayout) continue;

                    int? taille = RegardRules.TailleDepuisNomBloc(btr.Name, prefixeBloc);
                    if (taille.HasValue && !res.ContainsKey(taille.Value))
                    {
                        res[taille.Value] = btr.Name;
                    }
                }
                tr.Commit();
            }
            return res;
        }

        /// <summary>
        /// Repères déjà posés, pour proposer le suivant. Trois sources, parce qu'un plan
        /// AROD réel utilise les trois :
        ///   • les MTEXT et TEXT des calques donnés — les étiquettes écrites directement ;
        ///   • les ATTRIBUTS des blocs (`txtRegard` et consorts), quel que soit leur calque :
        ///     un attribut porte souvent le calque 0 et hérite de celui de l'INSERT ;
        ///   • rien d'autre — un texte qui n'est pas un repère est écarté par
        ///     <see cref="RegardRules.RepereSuivant"/>, qui exige le préfixe en début de ligne.
        /// Sans calque fourni, on lit tout l'espace objet.
        /// </summary>
        internal static List<string> ReperesExistants(Database db, params string[] calques)
        {
            List<string> textes = new List<string>();
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                BlockTableRecord ms = (BlockTableRecord)tr.GetObject(
                    bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);

                foreach (ObjectId id in ms)
                {
                    Entity ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                    if (ent == null) continue;

                    // Les attributs d'abord : ils portent le repère sans être sur le calque
                    // de l'ouvrage, donc un filtre par calque les manquerait.
                    BlockReference bref = ent as BlockReference;
                    if (bref != null)
                    {
                        foreach (ObjectId aid in bref.AttributeCollection)
                        {
                            AttributeReference ar = tr.GetObject(aid, OpenMode.ForRead) as AttributeReference;
                            if (ar != null && !string.IsNullOrEmpty(ar.TextString)) textes.Add(ar.TextString);
                        }
                        continue;
                    }

                    if (!CalqueRetenu(ent.Layer, calques)) continue;

                    // Le contenu d'une LIGNE DE REPÈRE n'est pas une entité de l'espace
                    // objet : c'est le MText porté par le MLeader. Sans cette branche, un
                    // libellé posé par DEFAUT ou CULOTTE serait invisible au relevé.
                    MLeader ml = ent as MLeader;
                    if (ml != null)
                    {
                        if (ml.ContentType == ContentType.MTextContent)
                        {
                            MText porte = ml.MText;
                            if (porte != null && !string.IsNullOrEmpty(porte.Contents))
                                textes.Add(porte.Contents);
                        }
                        continue;
                    }

                    MText mt = ent as MText;
                    if (mt != null) { textes.Add(mt.Contents); continue; }

                    DBText dt = ent as DBText;
                    if (dt != null) textes.Add(dt.TextString);
                }
                tr.Commit();
            }
            return textes;
        }

        private static bool CalqueRetenu(string calque, string[] calques)
        {
            if (calques == null || calques.Length == 0) return true;
            foreach (string c in calques)
            {
                if (string.Equals(calque, c, StringComparison.OrdinalIgnoreCase)) return true;
            }
            return false;
        }
    }
}
