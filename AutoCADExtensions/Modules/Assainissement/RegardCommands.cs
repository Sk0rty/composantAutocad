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
    /// <summary>
    /// Commande REGARD : pose un regard de visite à la taille du gabarit correspondant à
    /// la cote demandée, puis son étiquette (repère, dimensions, fil d'eau).
    ///
    /// Deux chemins, selon ce que le dessin contient :
    ///   • gabarit AROD chargé → bloc DYNAMIQUE `R01Carre` (état de visibilité = côté en cm)
    ///     + bloc d'étiquette `txtRegard` à trois attributs ;
    ///   • sinon → repli sur le bloc `Regard NxN` et une étiquette MTEXT de même contenu.
    /// Rien n'est supposé : les deux blocs sont cherchés dans la table du dessin.
    ///
    /// Les décisions sont dans <see cref="RegardRules"/> (sans dépendance AutoCAD) ; la
    /// justification de l'étiquette réutilise <see cref="ColonneRules.Justification"/> —
    /// c'est la même règle de plan. Une seule transaction ⇒ un seul Undo.
    /// </summary>
    public class RegardCommands
    {
        [CommandMethod("REGARD")]
        public void InsertRegard()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            if (doc == null) return;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            // Les tailles ne sont pas figées dans le code : on lit ce que le DESSIN offre.
            // (Le bloc dynamique du gabarit imbrique les « Regard NxN » : les poser dans le
            // dessin suffit à les faire apparaître dans la table des blocs.)
            Dictionary<int, string> blocsParTaille = TaillesDisponibles(db);
            bool geometrieDynamique = BlocPresent(db, RegardConfig.BlockGeometrie);

            if (blocsParTaille.Count == 0 && !geometrieDynamique)
            {
                ed.WriteMessage("\nNi « " + RegardConfig.BlockGeometrie + " » ni « "
                    + RegardConfig.BlockPrefix + " NxN » dans ce dessin. Ouvre le gabarit AROD,"
                    + " ou insère un regard une première fois.");
                return;
            }

            double coteCm;
            if (!PromptCote(ed, blocsParTaille, out coteCm)) return;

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
            if (!PromptRepere(ed, db, out repere)) return;

            string filEau;
            if (!PromptFilEau(ed, out filEau)) return;

            PromptPointResult symRes = ed.GetPoint(
                new PromptPointOptions("\nPoint d'insertion du regard: "));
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
                    if (bt.Has(RegardConfig.BlockGeometrie))
                    {
                        BlockReference bref = new BlockReference(symRes.Value, bt[RegardConfig.BlockGeometrie]);
                        bref.Layer = ColonneConfig.LayerName;
                        espace.AppendEntity(bref);
                        tr.AddNewlyCreatedDBObject(bref, true);

                        string etatRetenu = AssainissementDraw.SetVisibiliteState(
                            bref, RegardRules.EtatsVisibiliteCandidats(taille.Value));
                        symbolePose = RegardConfig.BlockGeometrie
                            + (etatRetenu != null ? " (" + etatRetenu + ")" : "");
                        if (etatRetenu == null)
                        {
                            ed.WriteMessage("\nAucun état de visibilité ne correspond à "
                                + taille.Value.ToString(CultureInfo.InvariantCulture)
                                + " dans « " + RegardConfig.BlockGeometrie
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
                        ed.WriteMessage("\nNi « " + RegardConfig.BlockGeometrie + " » ni « "
                            + (nomBloc ?? RegardConfig.BlockPrefix + " NxN") + " » dans ce dessin.");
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

                    RegardConfig.DerniereCoteCm = coteCm;
                    RegardConfig.DernierFilEau = filEau;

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

        private static bool PromptCote(Editor ed, Dictionary<int, string> blocsParTaille, out double coteCm)
        {
            coteCm = RegardConfig.DerniereCoteCm;

            List<int> tailles = new List<int>(blocsParTaille.Keys);
            tailles.Sort();
            if (tailles.Count > 0)
            {
                ed.WriteMessage("\nTailles présentes dans ce dessin (cm) : "
                    + string.Join(" / ", tailles.ConvertAll(
                        t => t.ToString(CultureInfo.InvariantCulture))));
            }

            PromptDoubleOptions opts = new PromptDoubleOptions("\nCote intérieure du regard [cm]: ")
            {
                DefaultValue = RegardConfig.DerniereCoteCm,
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
        private static bool PromptRepere(Editor ed, Database db, out string repere)
        {
            string propose = RegardRules.RepereSuivant(ReperesExistants(db), RegardConfig.PrefixeRepere);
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
        private static bool PromptFilEau(Editor ed, out string filEau)
        {
            filEau = RegardConfig.DernierFilEau;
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
        private static bool BlocPresent(Database db, string nom)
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
        private static Dictionary<int, string> TaillesDisponibles(Database db)
        {
            Dictionary<int, string> res = new Dictionary<int, string>();
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                foreach (ObjectId id in bt)
                {
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(id, OpenMode.ForRead);
                    if (btr.IsAnonymous || btr.IsLayout) continue;

                    int? taille = RegardRules.TailleDepuisNomBloc(btr.Name);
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
        private static List<string> ReperesExistants(Database db)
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
