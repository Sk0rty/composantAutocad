using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using AutoCADExtensions.Modules.Batiment;
using AutoCADExtensions.Modules.Canalisations;
using System;
using System.Collections.Generic;

namespace AutoCADExtensions.Modules
{
    /// <summary>
    /// Commande OFFSETAROD : dessine un mur ou une canalisation PARALLÈLE à un existant,
    /// à une distance donnée.
    ///
    /// **Ce que l'OFFSET d'AutoCAD ne fait pas.** La commande native copie la géométrie
    /// sélectionnée, telle quelle, sur son calque. Pour un mur, l'entité dessinée est son
    /// CONTOUR : la copier décalée donne une forme qui n'est le contour de rien — ni la
    /// bonne largeur, ni les bons raccords, ni les XData. Pour une canalisation, elle
    /// copierait le trait mais ni la flèche, ni l'étiquette, ni le matériau.
    ///
    /// Celle-ci décale l'AXE, puis **recrée un vrai élément AROD** : bon calque, bonne
    /// largeur, raccords en onglet et patchs pour un mur ; largeur de charte, flèche et
    /// étiquette pour une canalisation.
    /// </summary>
    public class OffsetCommands
    {
        [CommandMethod("OFFSETAROD")]
        public void OffsetArod()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            if (doc == null) return;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            PromptEntityOptions peo = new PromptEntityOptions(
                "\nSélectionne le mur ou la canalisation à décaler");
            peo.SetRejectMessage("\nIl faut une polyligne.");
            peo.AddAllowedClass(typeof(Polyline), false);
            PromptEntityResult per = ed.GetEntity(peo);
            if (per.Status != PromptStatus.OK) return;

            // Distance : 10 cm par défaut, la valeur que tu cites toujours.
            PromptDistanceOptions pdo = new PromptDistanceOptions("\nDistance de décalage [m]")
            {
                DefaultValue = OffsetRules.DistanceDefaut,
                UseDefaultValue = true,
                AllowNegative = false,
                AllowZero = false
            };
            PromptDoubleResult pdr = ed.GetDistance(pdo);
            if (pdr.Status != PromptStatus.OK) return;
            double distance = pdr.Value;

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Entity ent = tr.GetObject(per.ObjectId, OpenMode.ForRead) as Entity;
                    if (ent == null) { tr.Abort(); return; }

                    // De quoi s'agit-il ? Les XData le disent ; à défaut, on le dit à
                    // l'utilisateur plutôt que de deviner.
                    WallType wallType;
                    double largeurMur, hauteurMur;
                    List<double> axeMur;
                    List<double> bulgesMur;
                    bool estMur = WallCommands.LireXData(ent, out wallType, out largeurMur,
                                                         out hauteurMur, out axeMur, out bulgesMur);

                    // Initialisés avant l'appel : le court-circuit de `!estMur &&` empêche
                    // le compilateur de prouver que les `out` sont renseignés sur tous les
                    // chemins, et il a raison de le refuser.
                    PipeType pipeType = PipeType.EauxUsees;
                    double diametre = 0;
                    string materiau = "";
                    Situation situation = Situation.Enterree;
                    double pente = double.NaN;
                    bool estCana = false;
                    if (!estMur)
                    {
                        estCana = PipeCommands.LireXData(ent, out pipeType, out diametre,
                                                         out materiau, out situation, out pente);
                    }

                    List<double> axe;
                    // Les bulges de l'axe : un par segment, nuls si tout est droit. Sans
                    // eux, décaler un mur ou une canalisation COURBE la redresserait en
                    // cordes — un parallèle qui ne serait plus parallèle.
                    List<double> bulges;
                    // Un mur SANS AXE — donc fusionné — se décale comme une polyligne
                    // quelconque : c'est son contour qu'on suit, faute d'axe. Mieux vaut
                    // décaler le contour que refuser le décalage.
                    if (estMur && axeMur != null && axeMur.Count >= 4)
                    {
                        axe = axeMur;
                        bulges = bulgesMur;
                    }
                    else
                    {
                        // Canalisation, ou polyligne quelconque : l'entité EST l'axe.
                        Polyline pl = ent as Polyline;
                        if (pl == null) { ed.WriteMessage("\nIl faut une polyligne."); tr.Abort(); return; }
                        axe = new List<double>();
                        bulges = new List<double>();
                        for (int i = 0; i < pl.NumberOfVertices; i++)
                        {
                            Point2d p = pl.GetPoint2dAt(i);
                            axe.Add(p.X);
                            axe.Add(p.Y);
                            if (i < pl.NumberOfVertices - 1) bulges.Add(pl.GetBulgeAt(i));
                        }
                        if (pl.Closed && pl.NumberOfVertices >= 2)
                        {
                            // Le segment de fermeture porte le bulge du DERNIER sommet.
                            bulges.Add(pl.GetBulgeAt(pl.NumberOfVertices - 1));
                            axe.Add(axe[0]);
                            axe.Add(axe[1]);
                        }
                    }

                    bool courbe = false;
                    for (int i = 0; i < bulges.Count; i++)
                        if (Math.Abs(bulges[i]) >= MurArc.EpsBulge) { courbe = true; break; }

                    if (axe.Count < 4)
                    {
                        ed.WriteMessage("\nTracé trop court pour être décalé.");
                        tr.Abort();
                        return;
                    }

                    if (!estMur && !estCana)
                    {
                        ed.WriteMessage("\nCette polyligne ne porte pas de données AROD :"
                            + " elle sera décalée telle quelle, sur son propre calque."
                            + "\n(Un mur dessiné avant cette version n'a pas son axe enregistré —"
                            + " le retracer avec MURRDC le rendra décalable comme un mur.)");
                    }

                    // Le côté : un clic suffit, et c'est le segment LE PLUS PROCHE du clic
                    // qui décide — ce qui rend le geste naturel sur un tracé en L.
                    PromptPointResult ppr = ed.GetPoint(
                        new PromptPointOptions("\nClique du côté où dessiner le parallèle"));
                    if (ppr.Status != PromptStatus.OK) { tr.Abort(); return; }

                    CoteDuClic cote = OffsetRules.CoteDuPoint(axe, ppr.Value.X, ppr.Value.Y);
                    if (cote == null)
                    {
                        ed.WriteMessage("\nAucun segment exploitable dans ce tracé.");
                        tr.Abort();
                        return;
                    }

                    // Un tracé courbe passe par l'offset à arcs, qui décale chaque arc
                    // CONCENTRIQUEMENT ; un tracé droit garde le chemin éprouvé.
                    double[] axeDecale;
                    double[] bulgesDecales = null;
                    if (courbe)
                    {
                        Chemin dec = MurArc.Offset(axe, bulges, distance * cote.Cote);
                        if (dec == null)
                        {
                            ed.WriteMessage("\nDécalage impossible : un virage est plus serré"
                                + " que la distance demandée, le parallèle se recouperait.");
                            tr.Abort();
                            return;
                        }
                        axeDecale = dec.Pts;
                        bulgesDecales = dec.Bulges;
                    }
                    else
                    {
                        axeDecale = OffsetRules.DecalerPolyligne(axe, distance, cote.Cote);
                        if (axeDecale == null)
                        {
                            ed.WriteMessage("\nDécalage impossible sur ce tracé.");
                            tr.Abort();
                            return;
                        }
                    }

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    string message;
                    if (estMur)
                    {
                        message = PoserMur(tr, db, btr, axeDecale, bulgesDecales, wallType,
                                           largeurMur, hauteurMur);
                    }
                    else if (estCana)
                    {
                        message = PoserCanalisation(tr, db, btr, axeDecale, bulgesDecales,
                                                    pipeType, diametre, materiau, situation, pente);
                    }
                    else
                    {
                        message = PoserPolyligneSimple(tr, btr, axeDecale, bulgesDecales, ent);
                    }

                    tr.Commit();
                    ed.WriteMessage($"\n✓ {message} · {distance * 100:0.#} cm du côté"
                        + (cote.Cote > 0 ? " gauche" : " droit") + " du segment "
                        + cote.SegIndex.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".");
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Repose un mur complet sur l'axe décalé : contours en onglet et patchs, par le
        /// MÊME code que la commande de tracé (<see cref="MurDessin"/>).
        /// La largeur est reprise du mur d'origine, et la justification est l'AXE —
        /// l'axe décalé est déjà, par construction, l'axe du nouveau mur.
        /// </summary>
        private static string PoserMur(Transaction tr, Database db, BlockTableRecord btr,
                                       double[] axeDecale, double[] bulges, WallType wallType,
                                       double largeur, double hauteur)
        {
            int nseg = axeDecale.Length / 2 - 1;
            double[] largeurs = new double[nseg];
            for (int i = 0; i < nseg; i++) largeurs[i] = largeur;

            List<MurRules.Troncon> troncons = MurRules.DecouperTroncons(
                axeDecale, bulges, largeurs, null, Justification.Axe, false);
            if (troncons == null) return "rien posé (tracé inexploitable)";

            List<double[]> patchs = MurRules.PatchsDeRaccord(troncons);
            string calque = WallConfig.GetLayerName(wallType);
            AssainissementDrawLayer(tr, db, calque);

            int nbContours, nbReplis;
            MurDessin.Dessiner(tr, db, btr, troncons, patchs, calque, wallType, hauteur,
                               out nbContours, out nbReplis);

            return $"{nbContours} contour(s) de mur sur « {calque} »"
                 + (nbReplis > 0 ? $" (+ {nbReplis} rectangle(s) de repli)" : "")
                 + (patchs.Count > 0 ? $" + {patchs.Count} patch(s)" : "");
        }

        /// <summary>
        /// Repose une canalisation sur l'axe décalé : largeur de charte, flèche et
        /// étiquette, par le même code que CANALISATION.
        /// </summary>
        private static string PoserCanalisation(Transaction tr, Database db, BlockTableRecord btr,
                                                double[] axeDecale, double[] bulges,
                                                PipeType pipeType, double diametre,
                                                string materiau, Situation situation, double pente)
        {
            string calque = CanalisationRules.Calque(pipeType, situation);
            AssainissementDrawLayer(tr, db, calque);
            AssainissementDrawLayer(tr, db, CanalisationConfig.CalqueEtiquette);

            Polyline pl = new Polyline();
            pl.SetDatabaseDefaults();
            int np = axeDecale.Length / 2;
            for (int i = 0; i < np; i++)
            {
                // Le bulge conserve les ARCS du tracé d'origine : sans lui, le
                // parallèle d'une canalisation courbe serait une suite de cordes.
                double b = bulges != null && i < bulges.Length ? bulges[i] : 0;
                pl.AddVertexAt(i, new Point2d(axeDecale[2 * i], axeDecale[2 * i + 1]), b, 0, 0);
            }
            pl.Layer = calque;
            pl.ConstantWidth = CanalisationRules.LargeurTrait;
            btr.AppendEntity(pl);
            tr.AddNewlyCreatedDBObject(pl, true);

            // Les XData, qui MANQUAIENT : le parallèle d'une canalisation perdait son
            // diamètre, son matériau et sa situation, donc ni CANALMODIF ni FILEAU ne
            // pouvaient le reprendre. La pente suit aussi — un parallèle longe la même
            // tranchée, il a la même pente jusqu'à preuve du contraire.
            PipeCommands.AddPipeXData(tr, db, pl, pipeType, diametre, materiau, situation, pente);

            List<Point3d> pts = new List<Point3d>();
            for (int i = 0; i < np; i++) pts.Add(new Point3d(axeDecale[2 * i], axeDecale[2 * i + 1], 0));

            // Le handle rattache l'étiquette à SA polyligne : c'est ce qui rendra cette
            // canalisation modifiable après coup par CANALMODIF.
            string fleche = PipeCommands.PoserFleche(tr, db, btr, pts, calque, materiau, diametre,
                                                     pl.Handle.ToString());
            return $"canalisation sur « {calque} » · {fleche}";
        }

        /// <summary>
        /// Repli honnête : une polyligne sans données AROD est décalée telle quelle, sur
        /// le calque de l'originale. Mieux que de refuser, et on l'a dit avant de le faire.
        /// </summary>
        private static string PoserPolyligneSimple(Transaction tr, BlockTableRecord btr,
                                                   double[] axeDecale, double[] bulges,
                                                   Entity origine)
        {
            Polyline src = origine as Polyline;
            Polyline pl = new Polyline();
            pl.SetDatabaseDefaults();
            int np = axeDecale.Length / 2;
            for (int i = 0; i < np; i++)
            {
                // Le bulge conserve les ARCS du tracé d'origine : sans lui, le
                // parallèle d'une canalisation courbe serait une suite de cordes.
                double b = bulges != null && i < bulges.Length ? bulges[i] : 0;
                pl.AddVertexAt(i, new Point2d(axeDecale[2 * i], axeDecale[2 * i + 1]), b, 0, 0);
            }
            pl.Layer = origine.Layer;
            if (src != null)
            {
                pl.ConstantWidth = src.ConstantWidth;
                pl.Closed = src.Closed;
            }
            btr.AppendEntity(pl);
            tr.AddNewlyCreatedDBObject(pl, true);
            return $"polyligne décalée sur « {origine.Layer} », sans données AROD";
        }

        /// <summary>Crée le calque s'il manque, en réutilisant le helper du module.</summary>
        private static void AssainissementDrawLayer(Transaction tr, Database db, string nom)
        {
            Assainissement.AssainissementDraw.EnsureLayer(tr, db, nom);
        }
    }
}
