using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using System;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// Commande CANIVEAU : pose une grille caniveau (EP) et son étiquette.
    ///
    /// Le caniveau se distingue des autres ouvrages : il est LINÉAIRE. Le bloc du gabarit
    /// `G00caniveau` a une longueur fixe (≈ 2,45 m) et aucune propriété dynamique — ni
    /// état de visibilité, ni étirement (vérifié dans le DXF). La commande demande donc
    /// une DIRECTION plutôt qu'une cote, et n'applique aucune mise à l'échelle : étirer le
    /// bloc déformerait le dessin de la grille.
    ///
    /// Une seule transaction ⇒ un seul Undo.
    /// </summary>
    public class CaniveauCommands
    {
        [CommandMethod("CANIVEAU")]
        public void InsertCaniveau()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            if (doc == null) return;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            if (!OuvrageCarre.BlocPresent(db, CaniveauConfig.BlockCaniveau))
            {
                ed.WriteMessage("\nBloc « " + CaniveauConfig.BlockCaniveau
                    + " » absent de ce dessin. Ouvre le gabarit AROD, ou insère un caniveau"
                    + " une première fois.");
                return;
            }

            string repere;
            if (!OuvrageCarre.PromptRepere(ed, db, CaniveauConfig.PrefixeRepere, out repere)) return;

            string filEau;
            if (!OuvrageCarre.PromptFilEau(ed, CaniveauConfig.Memoire, out filEau)) return;

            PromptPointResult symRes = ed.GetPoint(
                new PromptPointOptions("\nPoint d'insertion du caniveau: "));
            if (symRes.Status != PromptStatus.OK) return;

            // Direction : un caniveau suit un fil d'eau, il doit s'aligner sur lui.
            PromptPointOptions dirOpts = new PromptPointOptions(
                "\nDirection du caniveau (Entrée = horizontal): ")
            {
                UseBasePoint = true,
                BasePoint = symRes.Value,
                UseDashedLine = true,
                AllowNone = true
            };
            PromptPointResult dirRes = ed.GetPoint(dirOpts);
            if (dirRes.Status != PromptStatus.OK && dirRes.Status != PromptStatus.None) return;

            double angle = 0.0;
            if (dirRes.Status == PromptStatus.OK)
            {
                double dx = dirRes.Value.X - symRes.Value.X;
                double dy = dirRes.Value.Y - symRes.Value.Y;
                if (Math.Abs(dx) > 1e-9 || Math.Abs(dy) > 1e-9) angle = Math.Atan2(dy, dx);
            }

            PromptPointOptions txtOpts = new PromptPointOptions("\nPoint de l'étiquette: ")
            {
                UseBasePoint = true,
                BasePoint = symRes.Value,
                UseDashedLine = true
            };
            PromptPointResult txtRes = ed.GetPoint(txtOpts);
            if (txtRes.Status != PromptStatus.OK) return;

            JustifEtiquette justif = ColonneRules.Justification(symRes.Value.X, txtRes.Value.X);

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    AssainissementDraw.EnsureLayer(tr, db, ColonneConfig.LayerName);

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord espace = (BlockTableRecord)tr.GetObject(
                        db.CurrentSpaceId, OpenMode.ForWrite);

                    BlockReference bref = new BlockReference(
                        symRes.Value, bt[CaniveauConfig.BlockCaniveau]);
                    bref.Layer = ColonneConfig.LayerName;
                    bref.Rotation = angle;
                    espace.AppendEntity(bref);
                    tr.AddNewlyCreatedDBObject(bref, true);

                    // Étiquette : le bloc à attributs du gabarit si présent, sinon MTEXT.
                    // La dimension reste VIDE — un caniveau n'a pas de cote NxN, et c'est
                    // la valeur par défaut du gabarit comme de l'instance relevée.
                    string etiquettePosee;
                    if (bt.Has(RegardConfig.BlockEtiquette))
                    {
                        AssainissementDraw.InsererBlocAvecAttributs(
                            tr, espace, bt[RegardConfig.BlockEtiquette], txtRes.Value,
                            ColonneConfig.LayerName,
                            RegardRules.ValeursEtiquette(
                                repere, string.Empty, filEau,
                                RegardConfig.TagNom, RegardConfig.TagDimension,
                                RegardConfig.TagFilEau, RegardConfig.FilEauInconnu));
                        etiquettePosee = RegardConfig.BlockEtiquette;
                    }
                    else
                    {
                        MText mtext = new MText();
                        mtext.SetDatabaseDefaults();
                        mtext.Layer = ColonneConfig.LayerName;
                        mtext.TextHeight = RegardConfig.TextHeight;
                        mtext.Width = 0.0;
                        mtext.Contents = RegardRules.EtiquetteSansCote(repere, filEau);
                        mtext.Attachment = justif == JustifEtiquette.HautGauche
                            ? AttachmentPoint.TopLeft
                            : AttachmentPoint.TopRight;
                        mtext.Location = txtRes.Value;

                        TextStyleTable styles = (TextStyleTable)tr.GetObject(
                            db.TextStyleTableId, OpenMode.ForRead);
                        if (styles.Has(ColonneConfig.TextStyle))
                        {
                            mtext.TextStyleId = styles[ColonneConfig.TextStyle];
                        }

                        espace.AppendEntity(mtext);
                        tr.AddNewlyCreatedDBObject(mtext, true);
                        etiquettePosee = "MTEXT";
                    }

                    tr.Commit();

                    CaniveauConfig.Memoire.FilEau = filEau;

                    ed.WriteMessage("\n" + CaniveauConfig.BlockCaniveau + " à "
                        + (angle * 180.0 / Math.PI).ToString("0.#",
                            System.Globalization.CultureInfo.InvariantCulture)
                        + "° + " + etiquettePosee + " « " + repere + " ».");
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage("\nErreur: " + ex.Message);
                }
            }
        }
    }
}
