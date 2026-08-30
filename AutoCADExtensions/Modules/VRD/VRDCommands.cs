using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using System;
using System.Collections.Generic;

namespace AutoCADExtensions.Modules.VRD
{
    /// <summary>
    /// Commandes pour les outils VRD (Voirie et Réseaux Divers)
    /// </summary>
    public class VRDCommands
    {
        [CommandMethod("VOIRIE")]
        public void CreateRoad()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            ed.WriteMessage("\n=== Création de voirie ===");

            // Demander le type de voie
            PromptKeywordOptions pko = new PromptKeywordOptions("\nType de voie [Route/Rue/Chemin/Parking]: ",
                "Route Rue Chemin Parking");
            pko.AllowNone = true;
            PromptResult pkr = ed.GetKeywords(pko);

            RoadType roadType = RoadType.Rue; // Par défaut
            if (pkr.Status == PromptStatus.OK)
            {
                switch (pkr.StringResult)
                {
                    case "Route":
                        roadType = RoadType.Route;
                        break;
                    case "Rue":
                        roadType = RoadType.Rue;
                        break;
                    case "Chemin":
                        roadType = RoadType.Chemin;
                        break;
                    case "Parking":
                        roadType = RoadType.Parking;
                        break;
                }
            }

            // Obtenir la largeur de la voie
            double width = VRDConfig.GetDefaultWidth(roadType);
            PromptDoubleOptions pdo = new PromptDoubleOptions($"\nLargeur de la voie [m]: ")
            {
                DefaultValue = width,
                AllowNegative = false,
                AllowZero = false
            };
            PromptDoubleResult pdr = ed.GetDouble(pdo);
            if (pdr.Status == PromptStatus.OK)
            {
                width = pdr.Value;
            }

            ed.WriteMessage($"\nCréation de {VRDConfig.GetDisplayName(roadType)} - Largeur: {width} m");
            ed.WriteMessage("\nCliquez pour définir l'axe de la voie:");

            List<Point3d> axisPoints = new List<Point3d>();

            while (true)
            {
                PromptPointOptions ppo = new PromptPointOptions(
                    axisPoints.Count == 0
                        ? "\nPoint de départ de l'axe: "
                        : "\nPoint suivant (Entrée pour terminer): "
                );

                if (axisPoints.Count > 0)
                {
                    ppo.UseBasePoint = true;
                    ppo.BasePoint = axisPoints[axisPoints.Count - 1];
                    ppo.UseDashedLine = true;
                    ppo.AllowNone = true;
                }

                PromptPointResult ppr = ed.GetPoint(ppo);

                if (ppr.Status == PromptStatus.None && axisPoints.Count >= 2)
                    break;

                if (ppr.Status != PromptStatus.OK)
                    return;

                axisPoints.Add(ppr.Value);
            }

            if (axisPoints.Count < 2)
            {
                ed.WriteMessage("\nAu moins 2 points sont nécessaires.");
                return;
            }

            // Créer la voirie
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    // Créer les calques nécessaires
                    string layerName = VRDConfig.GetLayerName(roadType);
                    EnsureLayerExists(db, tr, layerName, VRDConfig.GetColor(roadType));
                    EnsureLayerExists(db, tr, "AXES_VOIRIE", Autodesk.AutoCAD.Colors.Color.FromColorIndex(
                        Autodesk.AutoCAD.Colors.ColorMethod.ByAci, 8));

                    // Créer l'axe (ligne centrale)
                    Polyline axis = new Polyline();
                    axis.SetDatabaseDefaults();

                    for (int i = 0; i < axisPoints.Count; i++)
                    {
                        axis.AddVertexAt(i, new Point2d(axisPoints[i].X, axisPoints[i].Y), 0, 0, 0);
                    }

                    axis.Layer = "AXES_VOIRIE";
                    axis.Linetype = "CENTER"; // Type de ligne axe

                    btr.AppendEntity(axis);
                    tr.AddNewlyCreatedDBObject(axis, true);

                    // Créer les bords de la voirie (offset de l'axe)
                    DBObjectCollection leftOffsets = axis.GetOffsetCurves(width / 2);
                    DBObjectCollection rightOffsets = axis.GetOffsetCurves(-width / 2);

                    foreach (Entity ent in leftOffsets)
                    {
                        if (ent is Polyline pline)
                        {
                            pline.Layer = layerName;
                            btr.AppendEntity(pline);
                            tr.AddNewlyCreatedDBObject(pline, true);
                        }
                    }

                    foreach (Entity ent in rightOffsets)
                    {
                        if (ent is Polyline pline)
                        {
                            pline.Layer = layerName;
                            btr.AppendEntity(pline);
                            tr.AddNewlyCreatedDBObject(pline, true);
                        }
                    }

                    // Ajouter la chaussée (hachures optionnelles)
                    if (VRDConfig.AddRoadSurface)
                    {
                        CreateRoadSurface(db, tr, btr, axisPoints, width, layerName);
                    }

                    // Ajouter le marquage au sol si nécessaire
                    if (VRDConfig.AddRoadMarking && (roadType == RoadType.Route || roadType == RoadType.Rue))
                    {
                        CreateRoadMarking(db, tr, btr, axis);
                    }

                    tr.Commit();
                    ed.WriteMessage($"\n✓ Voirie créée avec succès!");
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        [CommandMethod("RESEAU")]
        public void CreateNetwork()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            ed.WriteMessage("\n=== Création de réseau ===");

            // Demander le type de réseau
            PromptKeywordOptions pko = new PromptKeywordOptions("\nType de réseau [Electrique/Gaz/Telecom/EclairagePublic]: ",
                "Electrique Gaz Telecom EclairagePublic");
            pko.AllowNone = true;
            PromptResult pkr = ed.GetKeywords(pko);

            NetworkType networkType = NetworkType.Electrique; // Par défaut
            if (pkr.Status == PromptStatus.OK)
            {
                switch (pkr.StringResult)
                {
                    case "Electrique":
                        networkType = NetworkType.Electrique;
                        break;
                    case "Gaz":
                        networkType = NetworkType.Gaz;
                        break;
                    case "Telecom":
                        networkType = NetworkType.Telecom;
                        break;
                    case "EclairagePublic":
                        networkType = NetworkType.EclairagePublic;
                        break;
                }
            }

            ed.WriteMessage($"\nCréation de {VRDConfig.GetNetworkDisplayName(networkType)}");
            ed.WriteMessage("\nCliquez pour définir le tracé du réseau:");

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

            // Créer le réseau
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    // Créer le calque
                    string layerName = VRDConfig.GetNetworkLayerName(networkType);
                    EnsureLayerExists(db, tr, layerName, VRDConfig.GetNetworkColor(networkType));

                    // Créer la polyligne du réseau
                    Polyline network = new Polyline();
                    network.SetDatabaseDefaults();

                    for (int i = 0; i < points.Count; i++)
                    {
                        network.AddVertexAt(i, new Point2d(points[i].X, points[i].Y), 0, 0, 0);
                    }

                    network.Layer = layerName;
                    network.Linetype = VRDConfig.GetNetworkLineType(networkType);

                    btr.AppendEntity(network);
                    tr.AddNewlyCreatedDBObject(network, true);

                    // Ajouter des symboles aux nœuds si activé
                    if (VRDConfig.AddNetworkSymbols)
                    {
                        CreateNetworkSymbols(db, tr, btr, points, networkType);
                    }

                    tr.Commit();
                    ed.WriteMessage($"\n✓ Réseau créé avec succès!");
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        [CommandMethod("VRDCONFIG")]
        public void ConfigureVRD()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Editor ed = doc.Editor;

            ed.WriteMessage("\n╔════════════════════════════════════════════╗");
            ed.WriteMessage("\n║  CONFIGURATION VRD                         ║");
            ed.WriteMessage("\n╚════════════════════════════════════════════╝");

            // Ajouter surface de chaussée
            PromptKeywordOptions pko1 = new PromptKeywordOptions(
                $"\nAjouter surface de chaussée [{(VRDConfig.AddRoadSurface ? "Oui" : "Non")}]: ",
                "Oui Non"
            );
            PromptResult pkr1 = ed.GetKeywords(pko1);
            if (pkr1.Status == PromptStatus.OK)
            {
                VRDConfig.AddRoadSurface = pkr1.StringResult == "Oui";
            }

            // Ajouter marquage au sol
            PromptKeywordOptions pko2 = new PromptKeywordOptions(
                $"\nAjouter marquage au sol [{(VRDConfig.AddRoadMarking ? "Oui" : "Non")}]: ",
                "Oui Non"
            );
            PromptResult pkr2 = ed.GetKeywords(pko2);
            if (pkr2.Status == PromptStatus.OK)
            {
                VRDConfig.AddRoadMarking = pkr2.StringResult == "Oui";
            }

            // Ajouter symboles de réseau
            PromptKeywordOptions pko3 = new PromptKeywordOptions(
                $"\nAjouter symboles réseau [{(VRDConfig.AddNetworkSymbols ? "Oui" : "Non")}]: ",
                "Oui Non"
            );
            PromptResult pkr3 = ed.GetKeywords(pko3);
            if (pkr3.Status == PromptStatus.OK)
            {
                VRDConfig.AddNetworkSymbols = pkr3.StringResult == "Oui";
            }

            ed.WriteMessage("\n✓ Configuration enregistrée:");
            ed.WriteMessage($"\n  Surface chaussée: {(VRDConfig.AddRoadSurface ? "Oui" : "Non")}");
            ed.WriteMessage($"\n  Marquage au sol: {(VRDConfig.AddRoadMarking ? "Oui" : "Non")}");
            ed.WriteMessage($"\n  Symboles réseau: {(VRDConfig.AddNetworkSymbols ? "Oui" : "Non")}\n");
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

        private void CreateRoadSurface(Database db, Transaction tr, BlockTableRecord btr, List<Point3d> axisPoints, double width, string layerName)
        {
            // Créer une hachure pour représenter la surface de la chaussée
            try
            {
                Hatch hatch = new Hatch();
                hatch.SetDatabaseDefaults();
                hatch.Layer = layerName;
                hatch.SetHatchPattern(HatchPatternType.PreDefined, "SOLID");
                hatch.Associative = false;

                btr.AppendEntity(hatch);
                tr.AddNewlyCreatedDBObject(hatch, true);

                // Créer le contour de la hachure
                Point2dCollection boundary = new Point2dCollection();

                // Côté gauche
                for (int i = 0; i < axisPoints.Count; i++)
                {
                    Vector3d perpendicular = GetPerpendicular(axisPoints, i, width / 2);
                    Point3d pt = axisPoints[i] + perpendicular;
                    boundary.Add(new Point2d(pt.X, pt.Y));
                }

                // Côté droit (en sens inverse)
                for (int i = axisPoints.Count - 1; i >= 0; i--)
                {
                    Vector3d perpendicular = GetPerpendicular(axisPoints, i, -width / 2);
                    Point3d pt = axisPoints[i] + perpendicular;
                    boundary.Add(new Point2d(pt.X, pt.Y));
                }

                // AppendLoop n'accepte pas un contour de points seul : il lui faut la
                // collection de bulges associee (un bulge par sommet). Contour
                // polygonal => que des segments droits, donc des bulges nuls.
                DoubleCollection bulges = new DoubleCollection();
                for (int i = 0; i < boundary.Count; i++) bulges.Add(0.0);

                hatch.AppendLoop(HatchLoopTypes.Outermost, boundary, bulges);
                hatch.EvaluateHatch(true);
            }
            catch
            {
                // En cas d'erreur, on ignore la hachure
            }
        }

        private Vector3d GetPerpendicular(List<Point3d> points, int index, double offset)
        {
            Vector3d direction;

            if (index == 0)
            {
                direction = (points[1] - points[0]).GetNormal();
            }
            else if (index == points.Count - 1)
            {
                direction = (points[index] - points[index - 1]).GetNormal();
            }
            else
            {
                Vector3d dir1 = (points[index] - points[index - 1]).GetNormal();
                Vector3d dir2 = (points[index + 1] - points[index]).GetNormal();
                direction = ((dir1 + dir2) / 2).GetNormal();
            }

            return new Vector3d(-direction.Y, direction.X, 0) * offset;
        }

        private void CreateRoadMarking(Database db, Transaction tr, BlockTableRecord btr, Polyline axis)
        {
            // Créer une ligne pointillée centrale pour le marquage au sol
            try
            {
                Polyline marking = (Polyline)axis.Clone();
                marking.Layer = "MARQUAGE_SOL";
                marking.Linetype = "DASHED";
                marking.LinetypeScale = 2.0;

                EnsureLayerExists(db, tr, "MARQUAGE_SOL", Autodesk.AutoCAD.Colors.Color.FromColorIndex(
                    Autodesk.AutoCAD.Colors.ColorMethod.ByAci, 7)); // Blanc

                btr.AppendEntity(marking);
                tr.AddNewlyCreatedDBObject(marking, true);
            }
            catch
            {
                // Ignorer en cas d'erreur
            }
        }

        private void CreateNetworkSymbols(Database db, Transaction tr, BlockTableRecord btr, List<Point3d> points, NetworkType networkType)
        {
            // Créer des cercles aux points de connexion
            foreach (Point3d pt in points)
            {
                Circle symbol = new Circle(pt, Vector3d.ZAxis, 0.25);
                symbol.Layer = VRDConfig.GetNetworkLayerName(networkType);

                btr.AppendEntity(symbol);
                tr.AddNewlyCreatedDBObject(symbol, true);
            }
        }
    }
}
