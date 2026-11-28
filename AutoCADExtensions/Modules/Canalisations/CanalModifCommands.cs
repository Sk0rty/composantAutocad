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
    /// `CANALMODIF` — change le diamètre ou le matériau d'une canalisation **déjà
    /// dessinée**, à partir d'un métrage ou d'un point.
    ///
    /// C'est l'autre moitié du « changement en cours de route ». `CANALISATION` le fait
    /// PENDANT le tracé, donc il faut le savoir d'avance ; ici on reprend un tracé
    /// existant, ce qui est le cas réel quand on reporte un rapport d'inspection : « à
    /// 12 m, le Ø passe à 125 ».
    ///
    /// La commande ne modifie pas la polyligne en place : elle la **remplace** par deux
    /// portions, chacune avec ses propres XData, sa flèche et son étiquette — exactement ce
    /// que produit `CANALISATION` quand on change en cours de tracé. Les deux chemins
    /// aboutissent donc au même dessin.
    /// </summary>
    public class CanalModifCommands
    {
        [CommandMethod("CANALMODIF")]
        public void ModifierCanalisation()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            ed.WriteMessage("\n=== Modification d'une canalisation existante ===");

            PromptEntityOptions peo = new PromptEntityOptions(
                "\nSélectionne la canalisation à modifier");
            peo.SetRejectMessage("\nIl faut une polyligne de canalisation.");
            peo.AddAllowedClass(typeof(Polyline), true);
            PromptEntityResult per = ed.GetEntity(peo);
            if (per.Status != PromptStatus.OK) return;

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Polyline pl = tr.GetObject(per.ObjectId, OpenMode.ForRead) as Polyline;
                    if (pl == null) { tr.Abort(); return; }

                    PipeType pipeType;
                    double diametre;
                    string materiau;
                    Situation situation;
                    double pente;
                    if (!PipeCommands.LireXData(pl, out pipeType, out diametre,
                                                out materiau, out situation, out pente))
                    {
                        ed.WriteMessage("\nCette polyligne ne porte pas de données de canalisation."
                            + "\n(Une canalisation tracée avant cette version n'en a pas —"
                            + " la retracer avec CANALISATION la rendra modifiable.)");
                        tr.Abort();
                        return;
                    }

                    // L'axe et ses arcs, lus sur la polyligne elle-même.
                    List<double> axe = new List<double>();
                    List<double> bulges = new List<double>();
                    for (int i = 0; i < pl.NumberOfVertices; i++)
                    {
                        Point2d p = pl.GetPoint2dAt(i);
                        axe.Add(p.X);
                        axe.Add(p.Y);
                        if (i < pl.NumberOfVertices - 1) bulges.Add(pl.GetBulgeAt(i));
                    }
                    if (axe.Count < 4)
                    {
                        ed.WriteMessage("\nTracé trop court.");
                        tr.Abort();
                        return;
                    }

                    double longueur = CanalisationRules.LongueurDeveloppee(axe, bulges);
                    ed.WriteMessage($"\nCanalisation {CanalisationRules.Etiquette(materiau, diametre)}"
                        + $" · {PipeConfig.GetDisplayName(pipeType)}"
                        + (double.IsNaN(pente) ? " · pente non renseignée"
                                               : $" · pente {pente:0.##} %")
                        + $" · longueur développée {longueur:0.##} m");

                    // Où le changement prend effet.
                    double metrage;
                    if (!DemandeMetrage(ed, axe, bulges, longueur, out metrage)) { tr.Abort(); return; }

                    CanalisationRules.Insertion ins =
                        CanalisationRules.InsererAuMetrage(axe, bulges, metrage);
                    if (ins == null)
                    {
                        ed.WriteMessage("\nCe métrage tombe sur une extrémité : il n'y a rien"
                            + " à couper. Pour changer TOUTE la canalisation, retrace-la.");
                        tr.Abort();
                        return;
                    }

                    // Le nouveau diamètre et/ou matériau.
                    double nouveauDiam = diametre;
                    string nouveauMat = materiau;
                    double nouvellePente = pente;
                    if (!DemandeChangement(ed, ref nouveauDiam, ref nouveauMat, ref nouvellePente))
                    {
                        tr.Abort();
                        return;
                    }
                    if (Math.Abs(nouveauDiam - diametre) < 1e-9
                        && string.Equals(nouveauMat, materiau, StringComparison.Ordinal)
                        && CanalisationRules.MemePente(nouvellePente, pente))
                    {
                        ed.WriteMessage("\nRien ne change : la canalisation est laissée telle quelle.");
                        tr.Abort();
                        return;
                    }

                    // Le découpage passe par le MÊME code que la commande de tracé.
                    List<CanalisationRules.ChangementCana> changements =
                        new List<CanalisationRules.ChangementCana>
                        {
                            new CanalisationRules.ChangementCana
                            {
                                SegIndex = ins.IndexNouveau,
                                DiametreMm = nouveauDiam,
                                Materiau = nouveauMat,
                                Pente = nouvellePente
                            }
                        };
                    List<CanalisationRules.TronconCana> troncons = CanalisationRules.DecouperTroncons(
                        ins.Pts, ins.Bulges, changements, diametre, materiau, pente);
                    if (troncons == null || troncons.Count < 2)
                    {
                        ed.WriteMessage("\nDécoupage impossible sur ce tracé.");
                        tr.Abort();
                        return;
                    }

                    // L'annotation du changement, proposée comme dans CANALISATION.
                    List<string> textes = CanalisationRules.Changements(
                        diametre, materiau, nouveauDiam, nouveauMat);
                    string etiquetteChg = textes.Count > 0 ? DefautRules.Etiquette(textes) : null;
                    Point3d ptChg = new Point3d(ins.Pts[2 * ins.IndexNouveau],
                                                ins.Pts[2 * ins.IndexNouveau + 1], 0);
                    bool annoter = etiquetteChg != null && DemandeAnnotation(ed);

                    string calque = pl.Layer;
                    string handle = pl.Handle.ToString();

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    // On retire l'ancienne étiquette AVANT de poser les nouvelles, sinon le
                    // plan porterait deux diamètres pour la même canalisation. Seules les
                    // étiquettes MARQUÉES de ce handle sont touchées.
                    int effacees = PipeCommands.EffaceEtiquettes(tr, db, handle);

                    pl.UpgradeOpen();
                    pl.Erase();

                    List<string> poses = new List<string>();
                    for (int k = 0; k < troncons.Count; k++)
                    {
                        CanalisationRules.TronconCana t = troncons[k];
                        int npt = t.Pts.Length / 2;

                        Polyline neuve = new Polyline();
                        neuve.SetDatabaseDefaults();
                        for (int i = 0; i < npt; i++)
                        {
                            double b = t.Bulges != null && i < t.Bulges.Length ? t.Bulges[i] : 0;
                            neuve.AddVertexAt(i, new Point2d(t.Pts[2 * i], t.Pts[2 * i + 1]), b, 0, 0);
                        }
                        neuve.Layer = calque;
                        neuve.ConstantWidth = CanalisationRules.LargeurTrait;
                        btr.AppendEntity(neuve);
                        tr.AddNewlyCreatedDBObject(neuve, true);

                        PipeCommands.AddPipeXData(tr, db, neuve, pipeType, t.DiametreMm,
                                                 t.Materiau, situation, t.Pente);

                        List<Point3d> ptsT = new List<Point3d>();
                        for (int i = 0; i < npt; i++)
                            ptsT.Add(new Point3d(t.Pts[2 * i], t.Pts[2 * i + 1], 0));
                        poses.Add(PipeCommands.PoserFleche(tr, db, btr, ptsT, calque,
                                                           t.Materiau, t.DiametreMm,
                                                           neuve.Handle.ToString()));
                    }

                    if (annoter)
                    {
                        AssainissementDrawLayer(tr, db, CalquesArod.Observations);
                        Point3d ptTexte = PositionTexte(ed, ptChg, etiquetteChg, ins.Pts);
                        DefautCommands.PoserLigneDeRepere(tr, db, btr, ptChg, ptTexte,
                            etiquetteChg, CalquesArod.Observations);
                    }

                    tr.Commit();

                    ed.WriteMessage($"\n✓ Canalisation remplacée par {troncons.Count} portion(s)"
                        + $" au métrage {metrage:0.##} m");
                    for (int k = 0; k < troncons.Count; k++)
                    {
                        ed.WriteMessage($"\n  {k + 1}. "
                            + CanalisationRules.Etiquette(troncons[k].Materiau, troncons[k].DiametreMm)
                            + (double.IsNaN(troncons[k].Pente) ? ""
                               : $" · pente {troncons[k].Pente:0.##} %")
                            + " · " + poses[k]);
                    }
                    if (effacees == 0)
                    {
                        ed.WriteMessage("\n  ⚠ Aucune ancienne étiquette marquée n'a été trouvée :"
                            + " celle d'origine est peut-être restée en place. Les flèches posées"
                            + " avant cette version ne portent pas leur rattachement.");
                    }
                    else
                    {
                        ed.WriteMessage($"\n  {effacees} ancienne(s) étiquette(s) retirée(s)");
                    }
                    if (annoter)
                    {
                        ed.WriteMessage($"\n  annotation du changement sur « {CalquesArod.Observations} »");
                    }
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Où le changement prend effet : un métrage depuis l'amont, ou un point cliqué
        /// qu'on projette sur le tracé.
        ///
        /// Le métrage est le mode qui compte : c'est ainsi que le relevé d'inspection note
        /// les choses, et le reporter à la main sur le plan est exactement le travail qu'on
        /// veut éviter. Il suit le TRACÉ, arcs développés compris, pas le vol d'oiseau.
        /// </summary>
        internal static bool DemandeMetrage(Editor ed, IList<double> axe, IList<double> bulges,
                                           double longueur, out double metrage)
        {
            return DemandeMetrage(ed, axe, bulges, longueur,
                                  "Où le changement prend-il effet", out metrage);
        }

        /// <summary>
        /// La même acquisition, avec son invite — partagée avec `CULOTTE`. Deux façons de
        /// demander « où sur cette canalisation » finiraient par ne plus projeter
        /// pareil.
        /// </summary>
        internal static bool DemandeMetrage(Editor ed, IList<double> axe, IList<double> bulges,
                                           double longueur, string invite, out double metrage)
        {
            metrage = 0;

            PromptKeywordOptions mode = new PromptKeywordOptions(
                "\n" + invite + " [Metrage/Point] <Metrage>: ");
            mode.Keywords.Add("Metrage");
            mode.Keywords.Add("Point");
            mode.Keywords.Default = "Metrage";
            mode.AllowNone = true;
            PromptResult rm = ed.GetKeywords(mode);
            if (rm.Status != PromptStatus.OK && rm.Status != PromptStatus.None) return false;
            bool parPoint = rm.Status == PromptStatus.OK && rm.StringResult == "Point";

            if (!parPoint)
            {
                PromptDoubleOptions pdo = new PromptDoubleOptions(
                    $"\nMétrage depuis l'amont [m] (0 à {longueur:0.##}): ")
                {
                    AllowNegative = false,
                    AllowZero = false
                };
                PromptDoubleResult rd = ed.GetDouble(pdo);
                if (rd.Status != PromptStatus.OK) return false;
                metrage = rd.Value;
                if (metrage >= longueur)
                {
                    ed.WriteMessage($"\n  {metrage:0.##} m dépasse la longueur développée"
                        + $" ({longueur:0.##} m).");
                    return false;
                }
                return true;
            }

            PromptPointOptions ppo = new PromptPointOptions("\nPoint du changement sur la canalisation");
            PromptPointResult ppr = ed.GetPoint(ppo);
            if (ppr.Status != PromptStatus.OK) return false;

            // Projection sur le tracé, puis métrage correspondant. La projection se fait
            // sur les CORDES : pour un arc elle est approchée, et c'est pourquoi le
            // métrage reste le mode à préférer sur une canalisation courbe.
            if (!MetrageDuPoint(axe, bulges, ppr.Value.X, ppr.Value.Y, out metrage))
            {
                ed.WriteMessage("\n  Impossible de projeter ce point sur le tracé.");
                return false;
            }
            ed.WriteMessage($"\n  Métrage retenu : {metrage:0.##} m");
            return true;
        }

        /// <summary>
        /// Métrage du point du tracé le plus proche de (x, y) : segment le plus proche,
        /// projection bornée, puis cumul des longueurs développées en amont.
        /// </summary>
        private static bool MetrageDuPoint(IList<double> axe, IList<double> bulges,
                                           double x, double y, out double metrage)
        {
            metrage = 0;
            int np = axe.Count / 2;
            double meilleur = double.MaxValue;
            double amont = 0;
            bool trouve = false;

            for (int i = 0; i + 1 < np; i++)
            {
                double ax = axe[2 * i], ay = axe[2 * i + 1];
                double bx = axe[2 * i + 2], by = axe[2 * i + 3];
                double b = bulges != null && i < bulges.Count ? bulges[i] : 0;
                double dev = Modules.Batiment.MurArc.LongueurSegment(ax, ay, bx, by, b);

                double dx = bx - ax, dy = by - ay;
                double len2 = dx * dx + dy * dy;
                if (len2 > 1e-18)
                {
                    double t = ((x - ax) * dx + (y - ay) * dy) / len2;
                    if (t < 0) t = 0;
                    if (t > 1) t = 1;
                    double qx = ax + t * dx, qy = ay + t * dy;
                    double d = Math.Sqrt((x - qx) * (x - qx) + (y - qy) * (y - qy));
                    if (d < meilleur)
                    {
                        meilleur = d;
                        metrage = amont + dev * t;
                        trouve = true;
                    }
                }
                amont += dev;
            }
            return trouve;
        }

        /// <summary>Le nouveau diamètre et/ou matériau, l'un ou l'autre pouvant rester.</summary>
        private static bool DemandeChangement(Editor ed, ref double diametre, ref string materiau,
                                              ref double pente)
        {
            PromptDoubleOptions pdo = new PromptDoubleOptions("\nNouveau diamètre [mm]: ")
            {
                DefaultValue = diametre,
                UseDefaultValue = true,
                AllowNegative = false,
                AllowZero = false
            };
            PromptDoubleResult rd = ed.GetDouble(pdo);
            if (rd.Status != PromptStatus.OK) return false;
            diametre = rd.Value;

            string m;
            string avant = CanalisationConfig.Materiau;
            CanalisationConfig.Materiau = materiau;            // défaut de l'invite
            bool ok = PipeCommands.PromptMateriau(ed, out m);
            CanalisationConfig.Materiau = avant;
            if (!ok) return false;
            materiau = m;

            double p;
            if (!PipeCommands.PromptPente(ed, double.IsNaN(pente)
                    ? CanalisationConfig.PentePourcent : pente, out p)) return false;
            pente = p;
            return true;
        }

        /// <summary>
        /// Même question que dans `CANALISATION`, et pour la même raison : le gabarit
        /// n'annote aucun changement, l'app en fait systématiquement une observation.
        /// </summary>
        private static bool DemandeAnnotation(Editor ed)
        {
            PromptKeywordOptions opts = new PromptKeywordOptions(
                $"\nAnnoter le changement sur « {CalquesArod.Observations} » [Oui/Non] <Oui>: ");
            opts.Keywords.Add("Oui");
            opts.Keywords.Add("Non");
            opts.Keywords.Default = "Oui";
            opts.AllowNone = true;
            PromptResult res = ed.GetKeywords(opts);
            if (res.Status == PromptStatus.None) return true;
            return res.Status == PromptStatus.OK && res.StringResult == "Oui";
        }

        /// <summary>
        /// Position du texte : cliquée, ou décalée de huit hauteurs de texte
        /// perpendiculairement au tracé. Ce décalage n'est pas une valeur de charte — le
        /// gabarit n'annote aucun changement, il n'y avait rien à relever.
        /// </summary>
        private static Point3d PositionTexte(Editor ed, Point3d ptChg, string etiquette,
                                             IList<double> trace)
        {
            string apercu = etiquette.Replace("\\P", " / ");
            PromptPointOptions opts = new PromptPointOptions(
                $"\nPosition du texte « {apercu} » (Entrée = automatique)")
            {
                UseBasePoint = true,
                BasePoint = ptChg,
                UseDashedLine = true,
                AllowNone = true
            };
            PromptPointResult res = ed.GetPoint(opts);
            if (res.Status == PromptStatus.OK) return res.Value;

            double dx = 1, dy = 0;
            int np = trace.Count / 2;
            for (int i = 0; i + 1 < np; i++)
            {
                double bx = trace[2 * i + 2], by = trace[2 * i + 3];
                if (Math.Abs(bx - ptChg.X) > 1e-9 || Math.Abs(by - ptChg.Y) > 1e-9) continue;
                double vx = bx - trace[2 * i], vy = by - trace[2 * i + 1];
                double L = Math.Sqrt(vx * vx + vy * vy);
                if (L > 1e-9) { dx = vx / L; dy = vy / L; }
                break;
            }
            double ecart = 8 * DefautRules.HauteurTexte;
            return new Point3d(ptChg.X - dy * ecart, ptChg.Y + dx * ecart, 0);
        }

        /// <summary>Crée le calque s'il manque — une entité sur un calque absent fait échouer tout.</summary>
        private static void AssainissementDrawLayer(Transaction tr, Database db, string nom)
        {
            LayerTable lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
            if (lt.Has(nom)) return;
            lt.UpgradeOpen();
            LayerTableRecord ltr = new LayerTableRecord { Name = nom };
            lt.Add(ltr);
            tr.AddNewlyCreatedDBObject(ltr, true);
        }
    }
}
