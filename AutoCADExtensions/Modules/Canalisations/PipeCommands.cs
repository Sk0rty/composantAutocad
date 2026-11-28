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
            CanalisationConfig.DiametreMm = diameter;

            // La SITUATION choisit le calque : enterre, en elevation, ou suppose. Sans
            // elle on dessinait tout au meme endroit, sur un calque inexistant de surcroit.
            Situation situation;
            if (!PromptSituation(ed, out situation)) return;

            // Le MATERIAU : il prefixe l'etiquette (« FØ125 ») et n'existait pas du tout.
            string materiau;
            if (!PromptMateriau(ed, out materiau)) return;

            string layerName = CanalisationRules.Calque(PipeConfig.EffluentDe(pipeType), situation);

            ed.WriteMessage($"\n=== Création de {PipeConfig.GetDisplayName(pipeType)} ===");
            ed.WriteMessage($"\nÉtiquette: {CanalisationRules.Etiquette(materiau, diameter)}"
                + $" · calque: {layerName}");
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

                    // Créer les calques si nécessaire. Celui de l'étiquette compte
                    // autant que celui du trait : une étiquette sur un calque absent
                    // fait echouer la commande entiere (eKeyNotFound).
                    EnsureLayerExists(db, tr, layerName, PipeConfig.GetColor(pipeType));
                    EnsureLayerExists(db, tr, CanalisationConfig.CalqueEtiquette,
                                      Autodesk.AutoCAD.Colors.Color.FromColorIndex(
                                          Autodesk.AutoCAD.Colors.ColorMethod.ByAci, 7));

                    // Créer la polyligne
                    Polyline pline = new Polyline();
                    pline.SetDatabaseDefaults();

                    for (int i = 0; i < points.Count; i++)
                    {
                        pline.AddVertexAt(i, new Point2d(points[i].X, points[i].Y), 0, 0, 0);
                    }

                    pline.Layer = layerName;
                    // Largeur de CHARTE, pas une section : 0,03 dans le gabarit, quel que
                    // soit le diamètre. `diameter / 1000` donnait 0,11 pour un DN 110.
                    pline.ConstantWidth = CanalisationRules.LargeurTrait;

                    btr.AppendEntity(pline);
                    tr.AddNewlyCreatedDBObject(pline, true);

                    // XData dans la MEME transaction : l'ancienne version en ouvrait une
                    // seconde, imbriquee, et posait les XData sur une entite pas encore
                    // dans la base.
                    AddPipeXData(tr, db, pline, pipeType, diameter, materiau, situation);

                    // La flèche de sens d'ecoulement, qui PORTE l'etiquette.
                    string poseFleche = PoserFleche(tr, db, btr, points, layerName, materiau, diameter);

                    tr.Commit();
                    ed.WriteMessage($"\n✓ Canalisation créée · {poseFleche}");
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

                    // Insérer la culotte. Le calque « RACCORDS » etait inventé ET jamais
                    // créé : assigner un calque absent leve eKeyNotFound et faisait
                    // echouer toute la commande. Les symboles d'ouvrage du gabarit vivent
                    // sur A600 — c'est la qu'on pose la culotte, et on cree le calque.
                    EnsureLayerExists(db, tr, CanalisationConfig.CalqueEtiquette,
                                      Autodesk.AutoCAD.Colors.Color.FromColorIndex(
                                          Autodesk.AutoCAD.Colors.ColorMethod.ByAci, 7));

                    BlockReference branchRef = new BlockReference(insertPoint, branchBlockId);
                    branchRef.Rotation = rotation;
                    branchRef.Layer = CanalisationConfig.CalqueEtiquette;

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

            // Ces reglages pilotaient un « raccordement automatique » qui dessinait un
            // cercle a chaque coude, sur un calque inexistant -- la cause du eKeyNotFound.
            // Ce cercle n'existe nulle part dans le gabarit : la fonction a ete retiree,
            // et CANALCONFIG regle desormais ce qui sert vraiment, les defauts de saisie.

            Situation situation;
            if (PromptSituation(ed, out situation)) CanalisationConfig.Situation = situation;

            string materiau;
            if (PromptMateriau(ed, out materiau)) CanalisationConfig.Materiau = materiau;

            PromptDoubleOptions pdo = new PromptDoubleOptions("\nDiamètre par défaut [mm]: ")
            {
                DefaultValue = CanalisationConfig.DiametreMm,
                AllowNegative = false,
                AllowZero = false
            };
            PromptDoubleResult pdr = ed.GetDouble(pdo);
            if (pdr.Status == PromptStatus.OK) CanalisationConfig.DiametreMm = pdr.Value;

            ed.WriteMessage("\n✓ Défauts de saisie enregistrés :");
            ed.WriteMessage($"\n  Situation : {CanalisationConfig.Situation}");
            ed.WriteMessage($"\n  Matériau  : {CanalisationConfig.Materiau}");
            ed.WriteMessage($"\n  Diamètre  : {CanalisationRules.FormatDiametre(CanalisationConfig.DiametreMm)} mm");
            ed.WriteMessage($"\n  Largeur de trait : {CanalisationRules.LargeurTrait} (charte, fixe)\n");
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

        // ═════════════════════════════════════════════════════════════════════
        // Saisie
        // ═════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Situation du tracé — c'est elle qui choisit le calque, donc la question n'est
        /// pas optionnelle. Entrée reconduit la dernière réponse de la session.
        /// </summary>
        private static bool PromptSituation(Editor ed, out Situation situation)
        {
            situation = CanalisationConfig.Situation;

            PromptKeywordOptions opts = new PromptKeywordOptions("\nSituation");
            opts.Keywords.Add("Enterre");
            opts.Keywords.Add("Elevation");
            opts.Keywords.Add("SupposeEnterre");
            opts.Keywords.Add("SupposeElevation");
            opts.Keywords.Default = MotCle(situation);
            opts.AllowNone = true;

            PromptResult res = ed.GetKeywords(opts);
            if (res.Status == PromptStatus.None) return true;
            if (res.Status != PromptStatus.OK) return false;

            switch (res.StringResult)
            {
                case "Enterre":          situation = Situation.Enterree; break;
                case "Elevation":        situation = Situation.Elevation; break;
                case "SupposeEnterre":   situation = Situation.SupposeeEnterree; break;
                case "SupposeElevation": situation = Situation.SupposeeElevation; break;
            }
            CanalisationConfig.Situation = situation;
            return true;
        }

        private static string MotCle(Situation s)
        {
            switch (s)
            {
                case Situation.Elevation:          return "Elevation";
                case Situation.SupposeeEnterree:   return "SupposeEnterre";
                case Situation.SupposeeElevation:  return "SupposeElevation";
                default:                           return "Enterre";
            }
        }

        /// <summary>
        /// Matériau de la canalisation : son code préfixe l'étiquette de plan. Les codes
        /// proposés viennent du référentiel maison (`data/diametres_canalisations.md`) ;
        /// « Autre » laisse saisir un code libre, parce que figer la liste ici reviendrait
        /// à refuser un matériau relevé sur le terrain.
        /// </summary>
        private static bool PromptMateriau(Editor ed, out string materiau)
        {
            materiau = CanalisationConfig.Materiau;

            ed.WriteMessage("\nMatériaux : ");
            foreach (KeyValuePair<string, string> m in CanalisationRules.Materiaux)
            {
                ed.WriteMessage("\n  " + m.Key.PadRight(5) + m.Value);
            }

            PromptKeywordOptions opts = new PromptKeywordOptions("\nMatériau");
            foreach (KeyValuePair<string, string> m in CanalisationRules.Materiaux)
            {
                opts.Keywords.Add(m.Key);
            }
            opts.Keywords.Add("Autre");
            opts.Keywords.Default = materiau;
            opts.AllowNone = true;

            PromptResult res = ed.GetKeywords(opts);
            if (res.Status == PromptStatus.None) return true;
            if (res.Status != PromptStatus.OK) return false;

            if (string.Equals(res.StringResult, "Autre", StringComparison.OrdinalIgnoreCase))
            {
                PromptStringOptions libre = new PromptStringOptions("\nCode matériau: ") { AllowSpaces = false };
                PromptResult rl = ed.GetString(libre);
                if (rl.Status != PromptStatus.OK) return false;
                if (string.IsNullOrWhiteSpace(rl.StringResult)) return false;
                materiau = rl.StringResult.Trim();
            }
            else
            {
                materiau = res.StringResult;
            }

            CanalisationConfig.Materiau = materiau;
            return true;
        }

        // ═════════════════════════════════════════════════════════════════════
        // Dessin
        // ═════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Pose la flèche de sens d'écoulement et son étiquette, au milieu du plus long
        /// segment et orientée selon lui.
        ///
        /// Le bloc « Flèche canalisation » du gabarit PORTE l'étiquette : un ATTDEF `CANA`
        /// dont la valeur par défaut est `F%%C100`. Sa géométrie est sur le calque 0, donc
        /// l'INSERT doit aller sur le calque de la canalisation pour en prendre la couleur.
        /// Bloc absent du dessin ⇒ MTEXT de même contenu, et on le dit.
        /// </summary>
        internal static string PoserFleche(Transaction tr, Database db, BlockTableRecord btr,
                                          IList<Point3d> points, string calque,
                                          string materiau, double diametreMm)
        {
            List<double> longueurs = new List<double>();
            for (int i = 0; i < points.Count - 1; i++)
            {
                longueurs.Add(points[i].DistanceTo(points[i + 1]));
            }

            int seg = CanalisationRules.SegmentLePlusLong(longueurs);
            if (seg < 0) return "aucune flèche (tracé trop court)";

            Point3d a = points[seg];
            Point3d b = points[seg + 1];
            Point3d milieu = new Point3d((a.X + b.X) / 2.0, (a.Y + b.Y) / 2.0, 0.0);
            double angle = Math.Atan2(b.Y - a.Y, b.X - a.X);

            BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);

            if (bt.Has(CanalisationConfig.BlockFleche))
            {
                Dictionary<string, string> valeurs = new Dictionary<string, string>
                {
                    { CanalisationConfig.TagEtiquette,
                      CanalisationRules.EtiquetteAttribut(materiau, diametreMm) }
                };

                BlockReference bref = Modules.Assainissement.AssainissementDraw.InsererBlocAvecAttributs(
                    tr, btr, bt[CanalisationConfig.BlockFleche], milieu, calque, valeurs);
                bref.Rotation = angle;

                return "flèche « " + CanalisationRules.Etiquette(materiau, diametreMm)
                     + " » sur « " + calque + " »";
            }

            MText mtext = new MText();
            mtext.SetDatabaseDefaults();
            mtext.Layer = CanalisationConfig.CalqueEtiquette;
            mtext.TextHeight = CanalisationConfig.HauteurEtiquette;
            mtext.Width = 0.0;
            mtext.Contents = CanalisationRules.Etiquette(materiau, diametreMm);
            mtext.Attachment = AttachmentPoint.BottomLeft;
            mtext.Location = milieu;
            mtext.Rotation = angle;

            TextStyleTable styles = (TextStyleTable)tr.GetObject(db.TextStyleTableId, OpenMode.ForRead);
            if (styles.Has(CanalisationConfig.StyleTexte)) mtext.TextStyleId = styles[CanalisationConfig.StyleTexte];

            btr.AppendEntity(mtext);
            tr.AddNewlyCreatedDBObject(mtext, true);

            return "« " + CanalisationConfig.BlockFleche + " » absent du dessin : étiquette "
                 + "en MTEXT, sans flèche (ouvre le gabarit AROD pour l'avoir)";
        }

        /// <summary>Nom d'application des XData de canalisation.</summary>
        internal const string XDataApp = "AUTOCADEXT_PIPE";

        /// <summary>
        /// Relit les XData d'une canalisation. Rend faux si l'entité n'en porte pas.
        /// L'ordre des valeurs est celui qu'écrit <c>AddPipeXData</c> : type, diamètre,
        /// matériau, situation — les deux chaînes se distinguent par leur rang, donc
        /// changer cet ordre casse la relecture. C'est la raison du commentaire.
        /// </summary>
        internal static bool LireXData(Entity ent, out PipeType type, out double diametre,
                                       out string materiau, out Situation situation)
        {
            type = PipeType.EauxUsees;
            diametre = 0;
            materiau = "";
            situation = Situation.Enterree;
            if (ent == null) return false;

            using (ResultBuffer rb = ent.GetXDataForApplication(XDataApp))
            {
                if (rb == null) return false;
                int chaines = 0;
                foreach (TypedValue tv in rb)
                {
                    if (tv.TypeCode == (short)DxfCode.ExtendedDataAsciiString)
                    {
                        string v = Convert.ToString(tv.Value);
                        if (chaines == 0)
                        {
                            PipeType t;
                            if (Enum.TryParse(v, out t)) type = t;
                        }
                        else if (chaines == 1) materiau = v;
                        else if (chaines == 2)
                        {
                            Situation si;
                            if (Enum.TryParse(v, out si)) situation = si;
                        }
                        chaines++;
                    }
                    else if (tv.TypeCode == (short)DxfCode.ExtendedDataReal && diametre <= 0)
                    {
                        diametre = Convert.ToDouble(tv.Value);
                    }
                }
            }
            return diametre > 0;
        }

        /// <summary>
        /// XData de la canalisation, dans la transaction DÉJÀ ouverte. La version
        /// précédente ouvrait une seconde transaction imbriquée et écrivait sur une entité
        /// qui n'était pas encore dans la base. Le matériau et la situation s'y ajoutent :
        /// ils servent à relire le plan.
        /// </summary>
        private static void AddPipeXData(Transaction tr, Database db, Polyline pline,
                                         PipeType pipeType, double diameter,
                                         string materiau, Situation situation)
        {
            RegAppTable rat = (RegAppTable)tr.GetObject(db.RegAppTableId, OpenMode.ForRead);
            if (!rat.Has(XDataApp))
            {
                rat.UpgradeOpen();
                RegAppTableRecord ratr = new RegAppTableRecord { Name = XDataApp };
                rat.Add(ratr);
                tr.AddNewlyCreatedDBObject(ratr, true);
            }

            using (ResultBuffer rb = new ResultBuffer(
                new TypedValue((int)DxfCode.ExtendedDataRegAppName, XDataApp),
                new TypedValue((int)DxfCode.ExtendedDataAsciiString, pipeType.ToString()),
                new TypedValue((int)DxfCode.ExtendedDataReal, diameter),
                new TypedValue((int)DxfCode.ExtendedDataAsciiString, materiau ?? ""),
                new TypedValue((int)DxfCode.ExtendedDataAsciiString, situation.ToString())))
            {
                pline.XData = rb;
            }
        }

        /// <summary>
        /// ⚠ GEOMETRIE INVENTEE, a refonder. Le gabarit AROD n'a AUCUN bloc de culotte
        /// (ses raccords sont « Té de visite », « Té pied de chute », « Siphon Té »,
        /// « Départ de chute »), et ce bloc-ci est dessiné avec des longueurs de 50 et
        /// 100 UNITES — soit 50 et 100 metres dans un plan ou 1 unite = 1 m.
        /// Il est conserve tel quel pour ne pas casser un dessin existant, mais la
        /// commande CULOTTE doit etre refondee sur un bloc reel avant d'etre utilisee en
        /// production. Voir docs/FONCTIONNALITES.md.
        /// </summary>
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
