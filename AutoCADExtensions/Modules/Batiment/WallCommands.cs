using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using System;
using System.Collections.Generic;

namespace AutoCADExtensions.Modules.Batiment
{
    /// <summary>
    /// Commandes pour la création de murs
    /// </summary>
    public class WallCommands
    {
        [CommandMethod("MURSOUSOL")]
        public void CreateBasementWall()
        {
            CreateWall(WallType.Basement);
        }

        [CommandMethod("MURRDC")]
        public void CreateGroundFloorWall()
        {
            CreateWall(WallType.GroundFloor);
        }

        [CommandMethod("CLOISON")]
        public void CreatePartition()
        {
            CreateWall(WallType.Partition);
        }

        [CommandMethod("MURCONFIG")]
        public void ConfigureWall()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Editor ed = doc.Editor;

            ed.WriteMessage("\n╔════════════════════════════════════════════╗");
            ed.WriteMessage("\n║  CONFIGURATION DES MURS                    ║");
            ed.WriteMessage("\n╚════════════════════════════════════════════╝");

            // Configuration de la largeur
            PromptDoubleOptions widthOpt = new PromptDoubleOptions("\nLargeur par défaut du mur [cm]: ")
            {
                DefaultValue = WallConfig.DefaultWidth * 100,
                AllowNegative = false,
                AllowZero = false
            };
            PromptDoubleResult widthRes = ed.GetDouble(widthOpt);
            if (widthRes.Status == PromptStatus.OK)
            {
                WallConfig.DefaultWidth = widthRes.Value / 100.0;
            }

            // Configuration de la hauteur
            PromptDoubleOptions heightOpt = new PromptDoubleOptions("\nHauteur par défaut du mur [m]: ")
            {
                DefaultValue = WallConfig.DefaultHeight,
                AllowNegative = false,
                AllowZero = false
            };
            PromptDoubleResult heightRes = ed.GetDouble(heightOpt);
            if (heightRes.Status == PromptStatus.OK)
            {
                WallConfig.DefaultHeight = heightRes.Value;
            }

            ed.WriteMessage("\n✓ Configuration enregistrée:");
            ed.WriteMessage($"\n  Largeur: {WallConfig.DefaultWidth * 100} cm");
            ed.WriteMessage($"\n  Hauteur: {WallConfig.DefaultHeight} m\n");
        }

        private void CreateWall(WallType wallType)
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            // Obtenir les propriétés du mur selon le type
            double width = WallConfig.GetWidth(wallType);
            double height = WallConfig.GetHeight(wallType);
            string layerName = WallConfig.GetLayerName(wallType);

            ed.WriteMessage($"\n=== Création de {WallConfig.GetDisplayName(wallType)} ===");
            ed.WriteMessage($"\nLargeur: {width * 100} cm | Hauteur: {height} m");
            ed.WriteMessage("\nCliquez pour définir les points du mur (Entrée pour fermer automatiquement):");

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
                {
                    // Option de fermeture automatique
                    PromptKeywordOptions kwo = new PromptKeywordOptions("\nFermer automatiquement? [Oui/Non]: ", "Oui Non");
                    kwo.AllowNone = true;
                    PromptResult kr = ed.GetKeywords(kwo);

                    if (kr.Status == PromptStatus.OK && kr.StringResult == "Oui")
                    {
                        // Fermer en ajoutant le premier point
                        if (!points[0].IsEqualTo(points[points.Count - 1]))
                        {
                            points.Add(points[0]);
                        }
                    }
                    break;
                }

                if (ppr.Status != PromptStatus.OK)
                    return;

                points.Add(ppr.Value);
            }

            if (points.Count < 2)
            {
                ed.WriteMessage("\nAu moins 2 points sont nécessaires.");
                return;
            }

            // Créer les murs
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    // Créer ou obtenir le calque
                    LayerTable lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
                    if (!lt.Has(layerName))
                    {
                        lt.UpgradeOpen();
                        LayerTableRecord ltr = new LayerTableRecord
                        {
                            Name = layerName,
                            Color = WallConfig.GetColor(wallType)
                        };
                        lt.Add(ltr);
                        tr.AddNewlyCreatedDBObject(ltr, true);
                    }

                    int wallCount = 0;

                    // Créer une polyligne pour chaque segment de mur
                    for (int i = 0; i < points.Count - 1; i++)
                    {
                        Point3d p1 = points[i];
                        Point3d p2 = points[i + 1];

                        // Créer une polyligne épaisse pour représenter le mur
                        Polyline pline = CreateWallPolyline(p1, p2, width);
                        pline.Layer = layerName;

                        // Ajouter des données étendues pour stocker les propriétés
                        AddWallXData(pline, wallType, width, height);

                        btr.AppendEntity(pline);
                        tr.AddNewlyCreatedDBObject(pline, true);

                        wallCount++;
                    }

                    tr.Commit();
                    ed.WriteMessage($"\n✓ {wallCount} mur(s) créé(s) avec succès!");
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        private Polyline CreateWallPolyline(Point3d p1, Point3d p2, double width)
        {
            // Créer une polyligne représentant le mur avec son épaisseur
            Vector3d direction = (p2 - p1).GetNormal();
            Vector3d perpendicular = new Vector3d(-direction.Y, direction.X, 0) * (width / 2);

            Point3d[] corners = new Point3d[]
            {
                p1 + perpendicular,
                p1 - perpendicular,
                p2 - perpendicular,
                p2 + perpendicular
            };

            Polyline pline = new Polyline();
            pline.SetDatabaseDefaults();

            for (int i = 0; i < corners.Length; i++)
            {
                pline.AddVertexAt(i, new Point2d(corners[i].X, corners[i].Y), 0, 0, 0);
            }

            pline.Closed = true;
            return pline;
        }

        private void AddWallXData(Polyline pline, WallType wallType, double width, double height)
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                RegAppTable rat = (RegAppTable)tr.GetObject(db.RegAppTableId, OpenMode.ForRead);

                if (!rat.Has("AUTOCADEXT_WALL"))
                {
                    rat.UpgradeOpen();
                    RegAppTableRecord ratr = new RegAppTableRecord
                    {
                        Name = "AUTOCADEXT_WALL"
                    };
                    rat.Add(ratr);
                    tr.AddNewlyCreatedDBObject(ratr, true);
                }

                ResultBuffer rb = new ResultBuffer(
                    new TypedValue((int)DxfCode.ExtendedDataRegAppName, "AUTOCADEXT_WALL"),
                    new TypedValue((int)DxfCode.ExtendedDataAsciiString, wallType.ToString()),
                    new TypedValue((int)DxfCode.ExtendedDataReal, width),
                    new TypedValue((int)DxfCode.ExtendedDataReal, height)
                );

                pline.XData = rb;
                rb.Dispose();

                tr.Commit();
            }
        }
    }
}
