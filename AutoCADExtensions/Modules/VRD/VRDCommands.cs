using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using AutoCADExtensions.Modules;
using System;
using System.Collections.Generic;
using System.Globalization;
using Polyline = Autodesk.AutoCAD.DatabaseServices.Polyline;

namespace AutoCADExtensions.Modules.VRD
{
    /// <summary>
    /// `VOIRIE` — tracer une voie, et `VRDCONFIG` pour ses options.
    ///
    /// **Ce qui a changé, et pourquoi.** Ce module écrivait sur six calques inventés
    /// (`ROUTES`, `RUES`, `CHEMINS`, `PARKINGS`, `AXES_VOIRIE`, `MARQUAGE_SOL`) et posait
    /// des types de ligne absents du gabarit (`CENTER`, `DASHED`) — ce qui faisait
    /// **échouer** `VOIRIE` dans un dessin issu du gabarit AROD, puisque affecter un type
    /// de ligne absent lève une exception. Tout part maintenant sur
    /// `A800-AMENAGEMENT EXTERIEUR`, par le précédent de `BORDURE` ; voir
    /// <see cref="VoirieRules"/>.
    ///
    /// **`RESEAU` a été SUPPRIMÉE.** Elle dessinait des réseaux secs (gaz, télécom,
    /// électricité, éclairage) sur quatre calques inventés de plus. Or la charte AROD est
    /// une charte d'ASSAINISSEMENT : ni les 27 calques du gabarit, ni les 26 du design
    /// system ne nomment un réseau sec, et le skill `arod-plan-cad` note lui-même, pour les
    /// calques de fond, « à définir ». Un outil qui ne peut pas nommer son calque sans
    /// l'inventer n'a pas sa place ici — et l'extension est un sous-ensemble volontaire.
    /// Décision prise avec l'utilisateur, pas à sa place.
    /// </summary>
    public class VRDCommands
    {
        [CommandMethod("VOIRIE")]
        public void TracerVoirie()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            ed.WriteMessage("\n=== Tracé d'une voie ===");

            PromptKeywordOptions pko = new PromptKeywordOptions(
                "\nNature de la voie [Route/Rue/Chemin/Parking] <Rue>: ");
            pko.Keywords.Add("Route");
            pko.Keywords.Add("Rue");
            pko.Keywords.Add("Chemin");
            pko.Keywords.Add("Parking");
            pko.Keywords.Default = "Rue";
            pko.AllowNone = true;
            PromptResult pkr = ed.GetKeywords(pko);
            if (pkr.Status != PromptStatus.OK && pkr.Status != PromptStatus.None) return;

            NatureVoie nature;
            if (pkr.Status != PromptStatus.OK
                || !VoirieRules.NatureDepuisMotCle(pkr.StringResult, out nature))
            {
                nature = NatureVoie.Rue;
            }

            PromptDoubleOptions pdo = new PromptDoubleOptions("\nLargeur de la voie [m]")
            {
                DefaultValue = VoirieRules.LargeurProposee(nature),
                UseDefaultValue = true,
                AllowNegative = false,
                AllowZero = false
            };
            PromptDoubleResult pdr = ed.GetDouble(pdo);
            if (pdr.Status != PromptStatus.OK) return;
            double largeur = pdr.Value;

            ed.WriteMessage($"\n{VoirieRules.Libelle(nature)} de {largeur.ToString("0.##", CultureInfo.InvariantCulture)} m"
                + $" sur « {VoirieRules.Calque(nature)} »");
            ed.WriteMessage("\n  La largeur proposée est un ordre de grandeur, pas une norme :"
                + " l'écosystème AROD n'en déclare aucune.");

            List<Point3d> pointsAxe = new List<Point3d>();
            while (true)
            {
                PromptPointOptions ppo = new PromptPointOptions(
                    pointsAxe.Count == 0
                        ? "\nPoint de départ de l'axe"
                        : "\nPoint suivant (Entrée pour terminer)");
                if (pointsAxe.Count > 0)
                {
                    ppo.UseBasePoint = true;
                    ppo.BasePoint = pointsAxe[pointsAxe.Count - 1];
                    ppo.UseDashedLine = true;
                    ppo.AllowNone = true;
                }
                PromptPointResult ppr = ed.GetPoint(ppo);
                if (ppr.Status == PromptStatus.None && pointsAxe.Count >= 2) break;
                if (ppr.Status != PromptStatus.OK) return;
                pointsAxe.Add(ppr.Value);
            }

            if (pointsAxe.Count < 2)
            {
                ed.WriteMessage("\nIl faut au moins deux points.");
                return;
            }

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    string calque = VoirieRules.Calque(nature);
                    Assainissement.AssainissementDraw.EnsureLayer(tr, db, calque);

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    Polyline axe = new Polyline();
                    axe.SetDatabaseDefaults();
                    for (int i = 0; i < pointsAxe.Count; i++)
                    {
                        axe.AddVertexAt(i, new Point2d(pointsAxe[i].X, pointsAxe[i].Y), 0, 0, 0);
                    }
                    axe.Layer = calque;

                    double longueur = axe.Length;

                    // Le motif d'AXE du gabarit, et seulement s'il y est. L'ancien code
                    // posait « CENTER », absent de la table : la commande echouait la.
                    bool axePointille = TypesDeLigne.Appliquer(tr, db, axe,
                        TypesDeLigne.Axe, TypesDeLigne.LongueurAxe, longueur, 20);

                    btr.AppendEntity(axe);
                    tr.AddNewlyCreatedDBObject(axe, true);

                    int bords = 0;
                    foreach (double d in new[] { largeur / 2, -largeur / 2 })
                    {
                        DBObjectCollection cotes = axe.GetOffsetCurves(d);
                        foreach (DBObject o in cotes)
                        {
                            Polyline pl = o as Polyline;
                            if (pl == null) continue;
                            pl.Layer = calque;
                            // Le bord est un trait plein : l'axe seul est pointille.
                            pl.Linetype = "ByLayer";
                            pl.LinetypeScale = 1.0;
                            btr.AppendEntity(pl);
                            tr.AddNewlyCreatedDBObject(pl, true);
                            bords++;
                        }
                    }

                    bool surface = false;
                    if (VRDConfig.HachurerChaussee)
                    {
                        surface = Chaussee(tr, btr, pointsAxe, largeur, calque);
                    }

                    bool marquage = false;
                    bool marquagePointille = false;
                    if (VRDConfig.MarquageAuSol && VoirieRules.AdmetMarquage(nature))
                    {
                        marquage = Marquage(tr, db, btr, axe, calque, longueur,
                                            out marquagePointille);
                    }

                    tr.Commit();

                    ed.WriteMessage($"\n✓ {VoirieRules.Libelle(nature)} tracée sur"
                        + $" « {calque} » · {longueur.ToString("0.##", CultureInfo.InvariantCulture)} m"
                        + $" · axe + {bords} bord(s)"
                        + (surface ? " + chaussée" : "")
                        + (marquage ? " + marquage" : ""));

                    if (!axePointille)
                    {
                        ed.WriteMessage($"\n  Ce dessin ne porte pas le motif"
                            + $" « {TypesDeLigne.Axe} » : l'axe reste en trait continu."
                            + " Mieux vaut un trait plein qu'une commande qui échoue.");
                    }
                    if (marquage && !marquagePointille)
                    {
                        ed.WriteMessage($"\n  Ni le motif « {TypesDeLigne.Interrompu} » :"
                            + " le marquage reste en trait continu.");
                    }
                    if (!VoirieRules.AdmetMarquage(nature) && VRDConfig.MarquageAuSol)
                    {
                        ed.WriteMessage($"\n  Pas de marquage sur un"
                            + $" {VoirieRules.Libelle(nature).ToLowerInvariant()}.");
                    }
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        [CommandMethod("VRDCONFIG")]
        public void ConfigurerVRD()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Editor ed = doc.Editor;

            ed.WriteMessage("\n=== Configuration VRD ===");

            VRDConfig.HachurerChaussee = DemandeOuiNon(ed, "Hachurer la chaussée",
                                                       VRDConfig.HachurerChaussee);
            VRDConfig.MarquageAuSol = DemandeOuiNon(ed, "Marquage au sol",
                                                    VRDConfig.MarquageAuSol);

            ed.WriteMessage("\n✓ Configuration :");
            ed.WriteMessage($"\n  Chaussée hachurée : {(VRDConfig.HachurerChaussee ? "oui" : "non")}");
            ed.WriteMessage($"\n  Marquage au sol   : {(VRDConfig.MarquageAuSol ? "oui" : "non")}");
            ed.WriteMessage($"\n  Calque            : {CalquesArod.AmenagementExterieur}");
        }

        private static bool DemandeOuiNon(Editor ed, string quoi, bool actuel)
        {
            PromptKeywordOptions pko = new PromptKeywordOptions(
                $"\n{quoi} [Oui/Non] <{(actuel ? "Oui" : "Non")}>: ");
            pko.Keywords.Add("Oui");
            pko.Keywords.Add("Non");
            pko.Keywords.Default = actuel ? "Oui" : "Non";
            pko.AllowNone = true;
            PromptResult r = ed.GetKeywords(pko);
            if (r.Status != PromptStatus.OK) return actuel;
            return r.StringResult == "Oui";
        }

        /// <summary>
        /// La hachure de chaussée. Rend faux si AutoCAD la refuse — un contour qui se
        /// recoupe, par exemple, ce qu'un axe à angle vif produit facilement.
        /// </summary>
        private static bool Chaussee(Transaction tr, BlockTableRecord btr,
                                     List<Point3d> pointsAxe, double largeur, string calque)
        {
            try
            {
                Hatch hachure = new Hatch();
                hachure.SetDatabaseDefaults();
                hachure.Layer = calque;
                hachure.SetHatchPattern(HatchPatternType.PreDefined, "SOLID");
                hachure.HatchStyle = HatchStyle.Normal;
                hachure.Associative = false;
                btr.AppendEntity(hachure);
                tr.AddNewlyCreatedDBObject(hachure, true);

                Point2dCollection contour = new Point2dCollection();
                for (int i = 0; i < pointsAxe.Count; i++)
                {
                    Vector3d n = Perpendiculaire(pointsAxe, i, largeur / 2);
                    Point3d p = pointsAxe[i] + n;
                    contour.Add(new Point2d(p.X, p.Y));
                }
                for (int i = pointsAxe.Count - 1; i >= 0; i--)
                {
                    Vector3d n = Perpendiculaire(pointsAxe, i, -largeur / 2);
                    Point3d p = pointsAxe[i] + n;
                    contour.Add(new Point2d(p.X, p.Y));
                }

                // AppendLoop exige un bulge par sommet : contour polygonal, donc tous nuls.
                DoubleCollection bulges = new DoubleCollection();
                for (int i = 0; i < contour.Count; i++) bulges.Add(0.0);

                hachure.AppendLoop(HatchLoopTypes.Outermost, contour, bulges);
                hachure.EvaluateHatch(true);
                return true;
            }
            catch (Autodesk.AutoCAD.Runtime.Exception)
            {
                return false;
            }
        }

        private static Vector3d Perpendiculaire(List<Point3d> pts, int i, double decalage)
        {
            Vector3d dir;
            if (i == 0) dir = (pts[1] - pts[0]).GetNormal();
            else if (i == pts.Count - 1) dir = (pts[i] - pts[i - 1]).GetNormal();
            else
            {
                Vector3d d1 = (pts[i] - pts[i - 1]).GetNormal();
                Vector3d d2 = (pts[i + 1] - pts[i]).GetNormal();
                dir = ((d1 + d2) / 2).GetNormal();
            }
            return new Vector3d(-dir.Y, dir.X, 0) * decalage;
        }

        /// <summary>
        /// Le marquage axial, en tirets longs du gabarit. Ce n'est PAS la reproduction d'un
        /// marquage réglementaire — l'écosystème AROD n'en déclare aucun — mais un trait
        /// discontinu lisible à l'échelle de la voie.
        /// </summary>
        private static bool Marquage(Transaction tr, Database db, BlockTableRecord btr,
                                     Polyline axe, string calque, double longueur,
                                     out bool pointille)
        {
            pointille = false;
            try
            {
                Polyline marque = (Polyline)axe.Clone();
                marque.Layer = calque;
                marque.Linetype = "ByLayer";
                marque.LinetypeScale = 1.0;
                pointille = TypesDeLigne.Appliquer(tr, db, marque, TypesDeLigne.Interrompu,
                    TypesDeLigne.LongueurInterrompu, longueur, Math.Max(1, longueur / 13.0));
                btr.AppendEntity(marque);
                tr.AddNewlyCreatedDBObject(marque, true);
                return true;
            }
            catch (Autodesk.AutoCAD.Runtime.Exception)
            {
                return false;
            }
        }
    }
}
