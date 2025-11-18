using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using System;
using System.Collections.Generic;

namespace AutoCADExtensions.Modules.Canalisations
{
    /// <summary>
    /// Commandes pour la création de canalisations
    /// </summary>
    public class PipeCommands
    {
        [CommandMethod("CANALISATION")]
        public void CreatePipe()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            // Demander le type de canalisation
            PromptKeywordOptions pko = new PromptKeywordOptions("\nType de canalisation [EauxPluviales/EauxUsees/EauPotable/Reseau]: ",
                "EauxPluviales EauxUsees EauPotable Reseau");
            pko.AllowNone = true;
            PromptResult pkr = ed.GetKeywords(pko);

            PipeType pipeType = PipeType.EauxUsees; // Par défaut
            if (pkr.Status == PromptStatus.OK)
            {
                switch (pkr.StringResult)
                {
                    case "EauxPluviales":
                        pipeType = PipeType.EauxPluviales;
                        break;
                    case "EauxUsees":
                        pipeType = PipeType.EauxUsees;
                        break;
                    case "EauPotable":
                        pipeType = PipeType.EauPotable;
                        break;
                    case "Reseau":
                        pipeType = PipeType.Reseau;
                        break;
                }
            }

            // Demander le diamètre
            PromptDoubleOptions pdo = new PromptDoubleOptions("\nDiamètre de la canalisation [mm]: ")
            {
                DefaultValue = PipeConfig.GetDefaultDiameter(pipeType),
                AllowNegative = false,
                AllowZero = false
            };
            PromptDoubleResult pdr = ed.GetDouble(pdo);
            double diameter = pdr.Status == PromptStatus.OK ? pdr.Value : PipeConfig.GetDefaultDiameter(pipeType);

            ed.WriteMessage($"\n=== Création de {PipeConfig.GetDisplayName(pipeType)} ===");
            ed.WriteMessage($"\nDiamètre: {diameter} mm");
            ed.WriteMessage("\nCliquez pour définir les points de la canalisation:");

            List<Point3d> points = new List<Point3d>();

            while (true)
            {
                PromptPointOptions ppo = new PromptPointOptions(
                    points.Count == 0
                        ? "\nPoint de départ: "
                        : "\nPoint suivant (Entrée pour terminer): "
                );

                if (points.Count > 0)
                {
                    ppo.UseBasePoint = true;
                    ppo.BasePoint = points[points.Count - 1];
                    ppo.UseDashedLine = true;
                    ppo.AllowNone = true;
                }

                PromptPointResult ppr = ed.GetPoint(ppo);

                if (ppr.Status == PromptStatus.None && points.Count >= 2)
                    break;

                if (ppr.Status != PromptStatus.OK)
                    return;

                points.Add(ppr.Value);
            }

            if (points.Count < 2)
            {
                ed.WriteMessage("\nAu moins 2 points sont nécessaires.");
                return;
            }

            // Créer la canalisation
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    // Créer le calque si nécessaire
                    string layerName = PipeConfig.GetLayerName(pipeType);
                    EnsureLayerExists(db, tr, layerName, PipeConfig.GetColor(pipeType));

                    // Créer la polyligne
                    Polyline pline = new Polyline();
                    pline.SetDatabaseDefaults();

                    for (int i = 0; i < points.Count; i++)
                    {
                        pline.AddVertexAt(i, new Point2d(points[i].X, points[i].Y), 0, 0, 0);
                    }

                    pline.Layer = layerName;
                    pline.ConstantWidth = diameter / 1000.0; // Convertir mm en m

                    // Ajouter des données étendues
                    AddPipeXData(pline, pipeType, diameter);

                    btr.AppendEntity(pline);
                    tr.AddNewlyCreatedDBObject(pline, true);

                    // Détecter et créer des raccords automatiques si option activée
                    if (PipeConfig.AutoConnectEnabled)
                    {
                        DetectAndCreateFittings(db, tr, btr, pline, pipeType, diameter);
                    }

                    tr.Commit();
                    ed.WriteMessage($"\n✓ Canalisation créée avec succès!");
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        [CommandMethod("CULOTTE")]
        public void PlaceBranch()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            ed.WriteMessage("\n=== Placement d'une culotte de branchement ===");

            // Demander l'angle de la culotte
            PromptDoubleOptions pdo = new PromptDoubleOptions("\nAngle de la culotte [degrés]: ")
            {
                DefaultValue = 45.0,
                AllowNegative = false
            };
            PromptDoubleResult pdr = ed.GetDouble(pdo);
            double angle = pdr.Status == PromptStatus.OK ? pdr.Value : 45.0;

            // Demander le point d'insertion
            PromptPointOptions ppo = new PromptPointOptions("\nPoint d'insertion de la culotte: ");
            PromptPointResult ppr = ed.GetPoint(ppo);

            if (ppr.Status != PromptStatus.OK)
                return;

            Point3d insertPoint = ppr.Value;

            // Demander l'orientation
            PromptAngleOptions pao = new PromptAngleOptions("\nOrientation de la culotte: ")
            {
                UseBasePoint = true,
                BasePoint = insertPoint
            };
            PromptDoubleResult par = ed.GetAngle(pao);
            double rotation = par.Status == PromptStatus.OK ? par.Value : 0.0;

            // Créer la culotte
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    // Créer ou obtenir le bloc de culotte
                    ObjectId branchBlockId = CreateOrGetBranchBlock(db, tr, angle);

                    // Insérer la culotte
                    BlockReference branchRef = new BlockReference(insertPoint, branchBlockId);
                    branchRef.Rotation = rotation;
                    branchRef.Layer = "RACCORDS";

                    btr.AppendEntity(branchRef);
                    tr.AddNewlyCreatedDBObject(branchRef, true);

                    // Ajouter des attributs
                    AddBranchAttributes(branchRef, tr, angle);

                    tr.Commit();
                    ed.WriteMessage($"\n✓ Culotte de {angle}° placée avec succès!");
                    ed.WriteMessage("\nUtilisez la commande RACCORDER pour connecter les canalisations.");
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        [CommandMethod("RACCORDER")]
        public void ConnectPipes()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            ed.WriteMessage("\n=== Raccordement automatique de canalisations ===");
            ed.WriteMessage("\nSélectionnez la première canalisation:");

            // Sélectionner la première canalisation
            PromptEntityOptions peo1 = new PromptEntityOptions("\nSélectionnez la première canalisation: ");
            peo1.SetRejectMessage("\nDoit être une polyligne.");
            peo1.AddAllowedClass(typeof(Polyline), true);
            PromptEntityResult per1 = ed.GetEntity(peo1);

            if (per1.Status != PromptStatus.OK)
                return;

            // Sélectionner la seconde canalisation
            PromptEntityOptions peo2 = new PromptEntityOptions("\nSélectionnez la seconde canalisation: ");
            peo2.SetRejectMessage("\nDoit être une polyligne.");
            peo2.AddAllowedClass(typeof(Polyline), true);
            PromptEntityResult per2 = ed.GetEntity(peo2);

            if (per2.Status != PromptStatus.OK)
                return;

            // Connecter les canalisations
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Polyline pipe1 = (Polyline)tr.GetObject(per1.ObjectId, OpenMode.ForWrite);
                    Polyline pipe2 = (Polyline)tr.GetObject(per2.ObjectId, OpenMode.ForRead);

                    // Trouver les extrémités les plus proches
                    Point3d end1 = pipe1.GetPoint3dAt(pipe1.NumberOfVertices - 1);
                    Point3d start2 = pipe2.GetPoint3dAt(0);

                    // Ajouter le point de connexion
                    pipe1.AddVertexAt(pipe1.NumberOfVertices, new Point2d(start2.X, start2.Y), 0, 0, 0);

                    // Copier les autres points de pipe2
                    for (int i = 1; i < pipe2.NumberOfVertices; i++)
                    {
                        Point3d pt = pipe2.GetPoint3dAt(i);
                        pipe1.AddVertexAt(pipe1.NumberOfVertices, new Point2d(pt.X, pt.Y), 0, 0, 0);
                    }

                    // Supprimer pipe2
                    pipe2.UpgradeOpen();
                    pipe2.Erase();

                    tr.Commit();
                    ed.WriteMessage("\n✓ Canalisations raccordées avec succès!");
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        [CommandMethod("CANALCONFIG")]
        public void ConfigurePipes()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Editor ed = doc.Editor;

            ed.WriteMessage("\n╔════════════════════════════════════════════╗");
            ed.WriteMessage("\n║  CONFIGURATION CANALISATIONS               ║");
            ed.WriteMessage("\n╚════════════════════════════════════════════╝");

            // Configuration du raccordement automatique
            PromptKeywordOptions pko = new PromptKeywordOptions(
                $"\nRaccordement automatique [{(PipeConfig.AutoConnectEnabled ? "Oui" : "Non")}]: ",
                "Oui Non"
            );
            PromptResult pkr = ed.GetKeywords(pko);
            if (pkr.Status == PromptStatus.OK)
            {
                PipeConfig.AutoConnectEnabled = pkr.StringResult == "Oui";
            }

            // Configuration de la distance de détection
            PromptDoubleOptions pdo = new PromptDoubleOptions("\nDistance de détection [m]: ")
            {
                DefaultValue = PipeConfig.AutoConnectTolerance,
                AllowNegative = false,
                AllowZero = false
            };
            PromptDoubleResult pdr = ed.GetDouble(pdo);
            if (pdr.Status == PromptStatus.OK)
            {
                PipeConfig.AutoConnectTolerance = pdr.Value;
            }

            ed.WriteMessage("\n✓ Configuration enregistrée:");
            ed.WriteMessage($"\n  Raccordement auto: {(PipeConfig.AutoConnectEnabled ? "Activé" : "Désactivé")}");
            ed.WriteMessage($"\n  Distance détection: {PipeConfig.AutoConnectTolerance} m\n");
        }

        private void EnsureLayerExists(Database db, Transaction tr, string layerName, Autodesk.AutoCAD.Colors.Color color)
        {
            LayerTable lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
            if (!lt.Has(layerName))
            {
                lt.UpgradeOpen();
                LayerTableRecord ltr = new LayerTableRecord
                {
                    Name = layerName,
                    Color = color
                };
                lt.Add(ltr);
                tr.AddNewlyCreatedDBObject(ltr, true);
            }
        }

        private void AddPipeXData(Polyline pline, PipeType pipeType, double diameter)
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                RegAppTable rat = (RegAppTable)tr.GetObject(db.RegAppTableId, OpenMode.ForRead);

                if (!rat.Has("AUTOCADEXT_PIPE"))
                {
                    rat.UpgradeOpen();
                    RegAppTableRecord ratr = new RegAppTableRecord
                    {
                        Name = "AUTOCADEXT_PIPE"
                    };
                    rat.Add(ratr);
                    tr.AddNewlyCreatedDBObject(ratr, true);
                }

                ResultBuffer rb = new ResultBuffer(
                    new TypedValue((int)DxfCode.ExtendedDataRegAppName, "AUTOCADEXT_PIPE"),
                    new TypedValue((int)DxfCode.ExtendedDataAsciiString, pipeType.ToString()),
                    new TypedValue((int)DxfCode.ExtendedDataReal, diameter)
                );

                pline.XData = rb;
                rb.Dispose();

                tr.Commit();
            }
        }

        private void DetectAndCreateFittings(Database db, Transaction tr, BlockTableRecord btr, Polyline pline, PipeType pipeType, double diameter)
        {
            // Détection simple : créer des raccords aux angles
            for (int i = 1; i < pline.NumberOfVertices - 1; i++)
            {
                Point3d prevPt = pline.GetPoint3dAt(i - 1);
                Point3d currPt = pline.GetPoint3dAt(i);
                Point3d nextPt = pline.GetPoint3dAt(i + 1);

                Vector3d v1 = (currPt - prevPt).GetNormal();
                Vector3d v2 = (nextPt - currPt).GetNormal();

                double angle = Math.Acos(v1.DotProduct(v2)) * (180.0 / Math.PI);

                // Si l'angle est significatif, créer un raccord
                if (Math.Abs(angle) > 5.0)
                {
                    Circle fitting = new Circle(currPt, Vector3d.ZAxis, diameter / 500.0);
                    fitting.Layer = "RACCORDS";
                    btr.AppendEntity(fitting);
                    tr.AddNewlyCreatedDBObject(fitting, true);
                }
            }
        }

        private ObjectId CreateOrGetBranchBlock(Database db, Transaction tr, double angle)
        {
            string blockName = $"CULOTTE_{angle}";

            BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
            if (bt.Has(blockName))
            {
                return bt[blockName];
            }

            // Créer le bloc
            bt.UpgradeOpen();
            BlockTableRecord btr = new BlockTableRecord();
            btr.Name = blockName;
            ObjectId blockId = bt.Add(btr);
            tr.AddNewlyCreatedDBObject(btr, true);

            // Créer la géométrie de la culotte (simplifié)
            double radAngle = angle * Math.PI / 180.0;

            // Ligne principale
            Line mainLine = new Line(Point3d.Origin, new Point3d(100, 0, 0));
            btr.AppendEntity(mainLine);
            tr.AddNewlyCreatedDBObject(mainLine, true);

            // Ligne de branchement
            Line branchLine = new Line(
                new Point3d(50, 0, 0),
                new Point3d(50 + 50 * Math.Cos(radAngle), 50 * Math.Sin(radAngle), 0)
            );
            btr.AppendEntity(branchLine);
            tr.AddNewlyCreatedDBObject(branchLine, true);

            return blockId;
        }

        private void AddBranchAttributes(BlockReference branchRef, Transaction tr, double angle)
        {
            // Ajouter un texte avec l'angle
            DBText text = new DBText();
            text.Position = branchRef.Position;
            text.Height = 2.5;
            text.TextString = $"{angle}°";

            BlockTableRecord btr = (BlockTableRecord)tr.GetObject(branchRef.BlockTableRecord, OpenMode.ForWrite);
            btr.AppendEntity(text);
            tr.AddNewlyCreatedDBObject(text, true);
        }
    }
}
