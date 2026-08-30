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
    }

    /// <summary>
    /// Pose d'un ouvrage CARRÉ du gabarit — regard de visite ou grille avaloir : ce sont
    /// le même geste et les mêmes règles, seuls changent les noms de blocs et le préfixe
    /// de repère. Deux commandes minces (<see cref="RegardCommands"/>, <see cref="GrilleCommands"/>)
    /// appellent ce corps commun plutôt que de le dupliquer.
    ///
    /// Deux chemins, selon ce que le dessin contient :
    ///   • gabarit AROD chargé → bloc DYNAMIQUE (`R01Carre` / `G01grille`, état de
    ///     visibilité = côté en cm) + bloc d'étiquette `txtRegard` à trois attributs ;
    ///   • sinon → repli sur le bloc par dimension (`Regard 60x60`, `Grille 40x40`) et une
    ///     étiquette MTEXT de même contenu.
    /// Rien n'est supposé : les deux blocs sont cherchés dans la table du dessin.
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

            if (blocsParTaille.Count == 0 && !geometrieDynamique)
            {
                ed.WriteMessage("\nNi « " + spec.BlocGeometrie + " » ni « "
                    + spec.BlocPrefix + " NxN » dans ce dessin. Ouvre le gabarit AROD,"
                    + " ou insère un regard une première fois.");
                return;
            }

            double coteCm;
            if (!PromptCote(ed, spec, blocsParTaille, out coteCm)) return;

            // Sans liste de tailles (dessin qui n'a que le bloc dynamique), la cote arrondie
            // au cm supérieur sert d'état candidat : on essaie plutôt que de refuser.
            int? tailleTrouvee = RegardRules.TailleRegard(coteCm, blocsParTaille.Keys);
            int? taille = tailleTrouvee.HasValue
                ? tailleTrouvee
                : (int?)(int)Math.Ceiling(coteCm);

            string nomBloc = tailleTrouvee.HasValue ? blocsParTaille[tailleTrouvee.Value] : null;

            if (RegardRules.EstPlafonne(coteCm, blocsParTaille.Keys))
            {
                ed.WriteMessage("\nCote " + coteCm.ToString("0.#", CultureInfo.InvariantCulture)
                    + " cm supérieure au plus grand bloc du dessin (" + nomBloc
                    + ") : le symbole est plafonné.");
            }

            string repere;
            if (!PromptRepere(ed, db, spec.PrefixeRepere, out repere)) return;

            string filEau;
            if (!PromptFilEau(ed, spec.Memoire, out filEau)) return;

            PromptPointResult symRes = ed.GetPoint(
                new PromptPointOptions("\nPoint d'insertion " + spec.LibelleGenitif + ": "));
            if (symRes.Status != PromptStatus.OK) return;

            PromptPointOptions txtOpts = new PromptPointOptions(
                "\nPoint de l'étiquette: ")
            {
                UseBasePoint = true,
                BasePoint = symRes.Value,
                UseDashedLine = true
            };
            PromptPointResult txtRes = ed.GetPoint(txtOpts);
            if (txtRes.Status != PromptStatus.OK) return;

            JustifEtiquette justif = ColonneRules.Justification(symRes.Value.X, txtRes.Value.X);
            string etiquette = RegardRules.Etiquette(repere, coteCm, filEau);

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    AssainissementDraw.EnsureLayer(tr, db, ColonneConfig.LayerName);

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord espace = (BlockTableRecord)tr.GetObject(
                        db.CurrentSpaceId, OpenMode.ForWrite);

                    // ── le symbole : bloc DYNAMIQUE du gabarit si présent ────────
                    string symbolePose;
                    if (bt.Has(spec.BlocGeometrie))
                    {
                        BlockReference bref = new BlockReference(symRes.Value, bt[spec.BlocGeometrie]);
                        bref.Layer = ColonneConfig.LayerName;
                        espace.AppendEntity(bref);
                        tr.AddNewlyCreatedDBObject(bref, true);

                        string etatRetenu = AssainissementDraw.SetVisibiliteState(
                            bref, RegardRules.EtatsVisibiliteCandidats(taille.Value));
                        symbolePose = spec.BlocGeometrie
                            + (etatRetenu != null ? " (" + etatRetenu + ")" : "");
                        if (etatRetenu == null)
                        {
                            ed.WriteMessage("\nAucun état de visibilité ne correspond à "
                                + taille.Value.ToString(CultureInfo.InvariantCulture)
                                + " dans « " + spec.BlocGeometrie
                                + " » : le bloc est posé tel quel, à régler à la main.");
                        }
                    }
                    else if (nomBloc != null && bt.Has(nomBloc))
                    {
                        // Repli : gabarit sans le bloc dynamique → bloc par dimension.
                        BlockReference bref = new BlockReference(symRes.Value, bt[nomBloc]);
                        bref.Layer = ColonneConfig.LayerName;
                        espace.AppendEntity(bref);
                        tr.AddNewlyCreatedDBObject(bref, true);
                        symbolePose = nomBloc;
                    }
                    else
                    {
                        ed.WriteMessage("\nNi « " + spec.BlocGeometrie + " » ni « "
                            + (nomBloc ?? spec.BlocPrefix + " NxN") + " » dans ce dessin.");
                        tr.Abort();
                        return;
                    }

                    // ── l'étiquette : bloc à attributs du gabarit, sinon MTEXT ───
                    string etiquettePosee;
                    if (bt.Has(RegardConfig.BlockEtiquette))
                    {
                        AssainissementDraw.InsererBlocAvecAttributs(
                            tr, espace, bt[RegardConfig.BlockEtiquette], txtRes.Value,
                            ColonneConfig.LayerName,
                            RegardRules.ValeursEtiquette(
                                repere, coteCm, filEau,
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

                    ed.WriteMessage("\n" + symbolePose + " + " + etiquettePosee + " « "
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
        /// Propose le repère suivant (lu dans le dessin) et laisse le remplacer : une
        /// numérotation par zone ou avec des trous reste possible.
        /// </summary>
        internal static bool PromptRepere(Editor ed, Database db, string prefixeRepere, out string repere)
        {
            string propose = RegardRules.RepereSuivant(ReperesExistants(db), prefixeRepere);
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
        /// Repères déjà posés : contenu des MTEXT et TEXT du calque des ouvrages. Sert
        /// uniquement à proposer le suivant — un texte qui n'est pas un repère est ignoré
        /// par <see cref="RegardRules.RepereSuivant"/>.
        /// </summary>
        internal static List<string> ReperesExistants(Database db)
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
                    if (!string.Equals(ent.Layer, ColonneConfig.LayerName, StringComparison.OrdinalIgnoreCase)) continue;

                    MText mt = ent as MText;
                    if (mt != null) { textes.Add(mt.Contents); continue; }

                    DBText dt = ent as DBText;
                    if (dt != null) textes.Add(dt.TextString);
                }
                tr.Commit();
            }
            return textes;
        }
    }
}
