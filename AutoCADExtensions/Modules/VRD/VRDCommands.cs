using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using AutoCADExtensions.Modules;
using AutoCADExtensions.Modules.Batiment;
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

            NatureVoie nature;
            if (!DemandeNature(ed, out nature)) return;

            double largeur = VoirieRules.LargeurProposee(nature);
            PromptDoubleOptions pdo = new PromptDoubleOptions("\nLargeur de la voie [m]")
            {
                DefaultValue = largeur,
                UseDefaultValue = true,
                AllowNegative = false,
                AllowZero = false
            };
            PromptDoubleResult pdr = ed.GetDouble(pdo);
            if (pdr.Status != PromptStatus.OK) return;
            largeur = pdr.Value;

            string calque = VoirieRules.Calque(nature);
            ed.WriteMessage($"\n{VoirieRules.Libelle(nature)} de"
                + $" {largeur.ToString("0.##", CultureInfo.InvariantCulture)} m sur « {calque} »");
            ed.WriteMessage("\n  La largeur proposée est un ordre de grandeur, pas une norme :"
                + " l'écosystème AROD n'en déclare aucune.");

            // ── le tracé, avec les mêmes aides que les murs
            List<Point3d> points = new List<Point3d>();
            List<double> largeurs = new List<double>();        // une PAR SEGMENT
            List<double> bulges = new List<double>();          // une PAR SEGMENT, 0 = droit
            List<ChangementLargeur> changements = new List<ChangementLargeur>();
            bool modeArc = false;
            bool ferme = false;
            bool surBord = false;
            bool inverse = false;
            bool guides = SaisiePoint.GuidesActives;

            SaisiePoint.ContexteAides ctx = new SaisiePoint.ContexteAides(guides);
            ctx.Recolter(ed, db);
            ctx.Annoncer(ed);
            Resume(ed, largeur, surBord, inverse, modeArc, guides);

            while (true)
            {
                List<string> mots = new List<string> { "Largeur", "Arc", "Guides", "Bord", "Inverser" };
                if (points.Count >= 3) mots.Add("Fermer");
                if (points.Count >= 1) mots.Add("Undo");

                string invite = points.Count == 0
                    ? (surBord ? "Point de départ (sur le bord)" : "Point de départ (sur l'axe)")
                    : (modeArc ? "Point suivant (arc)" : "Point suivant");

                SaisiePoint.Resultat saisie = SaisiePoint.Demander(
                    ed, invite, mots, points.Count >= 2, points, bulges, ctx, modeArc);

                if (saisie.Quoi == GuidesDessin.Issue.Terminer) break;
                if (saisie.Quoi == GuidesDessin.Issue.Annuler) return;

                if (saisie.Quoi == GuidesDessin.Issue.MotCle)
                {
                    string k = saisie.MotCle;

                    if (k == "Guides")
                    {
                        guides = ctx.Basculer(ed, db);
                        SaisiePoint.GuidesActives = guides;
                        ctx.Annoncer(ed);
                        Resume(ed, largeur, surBord, inverse, modeArc, guides);
                    }
                    else if (k == "Arc")
                    {
                        modeArc = !modeArc;
                        Resume(ed, largeur, surBord, inverse, modeArc, guides);
                    }
                    else if (k == "Bord")
                    {
                        surBord = !surBord;
                        ed.WriteMessage(surBord
                            ? "\n  Le tracé suit un BORD de chaussée, pas l'axe."
                            : "\n  Le tracé suit l'AXE de la chaussée.");
                        Resume(ed, largeur, surBord, inverse, modeArc, guides);
                    }
                    else if (k == "Inverser")
                    {
                        inverse = !inverse;
                        ed.WriteMessage(surBord
                            ? "\n  Chaussée de l'autre côté du tracé."
                            : "\n  Sens inversé (sans effet sur un tracé axial).");
                        Resume(ed, largeur, surBord, inverse, modeArc, guides);
                    }
                    else if (k == "Largeur")
                    {
                        double nouvelle;
                        if (!DemandeLargeur(ed, largeur, out nouvelle)) continue;
                        if (points.Count == 0)
                        {
                            largeur = nouvelle;
                        }
                        else
                        {
                            // Une frontière de largeur ouvre un nouveau tronçon, au
                            // segment qui s'ouvre — la mécanique des murs, telle quelle.
                            // La largeur elle-même vit dans `largeurs`, un élément par
                            // segment ; le changement ne marque que la FRONTIÈRE et la
                            // façon de la raccorder. Sur un traçage axial la chaussée
                            // s'élargit symétriquement ; sur un bord, c'est le bord tracé
                            // qui reste en place et la chaussée qui s'élargit de l'autre
                            // côté — ce qui est le geste réel d'un élargissement de voie.
                            changements.Add(new ChangementLargeur
                            {
                                SegIndex = largeurs.Count,
                                Alignement = surBord ? ModeAlignement.Ext : ModeAlignement.Axe
                            });
                            largeur = nouvelle;
                            ed.WriteMessage($"\n  Élargissement à"
                                + $" {largeur.ToString("0.##", CultureInfo.InvariantCulture)} m"
                                + " à partir d'ici.");
                        }
                        Resume(ed, largeur, surBord, inverse, modeArc, guides);
                    }
                    else if (k == "Fermer")
                    {
                        ferme = true;
                        break;
                    }
                    else if (k == "Undo")
                    {
                        if (points.Count > 0)
                        {
                            points.RemoveAt(points.Count - 1);
                            if (largeurs.Count > 0) largeurs.RemoveAt(largeurs.Count - 1);
                            if (bulges.Count > 0) bulges.RemoveAt(bulges.Count - 1);
                            changements.RemoveAll(c => c.SegIndex >= largeurs.Count);
                            ed.WriteMessage($"\n  Point retiré ({points.Count} restant(s)).");
                        }
                    }
                    continue;
                }

                Point3d p = saisie.Point;

                string ditAides = GuidesRules.Libelle(saisie.Ajust);
                if (ditAides != null) ed.WriteMessage("\n  ↳ " + ditAides);

                if (points.Count > 0
                    && points[points.Count - 1].DistanceTo(p) < MurRules.TolerancePoint)
                {
                    ed.WriteMessage("\n  Point confondu avec le précédent, ignoré.");
                    continue;
                }

                double bulge = 0;
                if (modeArc)
                {
                    string motifArc;
                    if (!SaisiePoint.BulgeModeArc(ed, points, bulges, p, out bulge, out motifArc))
                        continue;
                    if (motifArc != null) ed.WriteMessage("\n  " + motifArc);
                }

                // Un virage plus serré que la demi-largeur : le bord intérieur de la
                // chaussée se recouperait, il n'existe pas de contour. Pour une voie
                // c'est aussi un rayon de giration irréaliste — mais c'est la géométrie
                // qui le dit, pas une norme qu'on n'a pas.
                if (Math.Abs(bulge) >= MurArc.EpsBulge)
                {
                    Point3d prec = points[points.Count - 1];
                    double rayon = MurArc.RayonArc(prec.X, prec.Y, p.X, p.Y, bulge);
                    if (rayon <= largeur / 2.0)
                    {
                        ed.WriteMessage($"\n  Rayon {rayon:0.###} m ≤ demi-largeur"
                            + $" {(largeur / 2.0):0.###} m : le bord intérieur se"
                            + " recouperait. Point refusé.");
                        continue;
                    }
                }

                points.Add(p);
                if (points.Count >= 2)
                {
                    largeurs.Add(largeur);
                    bulges.Add(bulge);
                }
            }

            if (ferme && points.Count >= 3)
            {
                // Le segment de fermeture est toujours droit, comme pour les murs.
                points.Add(points[0]);
                largeurs.Add(largeur);
                bulges.Add(0);
            }

            if (points.Count < 2 || largeurs.Count == 0)
            {
                ed.WriteMessage("\nIl faut au moins deux points.");
                return;
            }

            double[] plat = new double[points.Count * 2];
            for (int i = 0; i < points.Count; i++)
            {
                plat[2 * i] = points[i].X;
                plat[2 * i + 1] = points[i].Y;
            }

            // La justification des murs, avec les mots d'une voie : « sur l'axe » ou
            // « sur un bord ». `Ext` + `Inverser` donne les deux côtés — l'enum des murs
            // dit « extérieur » parce qu'il parle d'un bâtiment ; pour une voie, c'est
            // simplement le bord d'où l'on a tracé.
            Justification justif = surBord ? Justification.Ext : Justification.Axe;

            List<MurRules.Troncon> troncons = MurRules.DecouperTroncons(
                plat, bulges, largeurs, changements, justif, inverse);
            if (troncons == null || troncons.Count == 0)
            {
                ed.WriteMessage("\nTracé inexploitable (segment de longueur nulle).");
                return;
            }

            List<double[]> patchs = MurRules.PatchsDeRaccord(troncons);

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Assainissement.AssainissementDraw.EnsureLayer(tr, db, calque);

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    int contours = 0, replis = 0, chaussees = 0;

                    foreach (MurRules.Troncon t in troncons)
                    {
                        // Le MÊME contour que les murs : il suit les deux bords en onglet,
                        // gère les arcs, et insère un chanfrein quand l'onglet part trop
                        // loin. Les angles se ferment d'eux-mêmes.
                        Chemin anneau = MurRules.ContourTronconArc(t.AxePlat, t.Bulges, t.Largeur);
                        if (anneau != null)
                        {
                            Polyline pl = MurDessin.PolyligneFermee(anneau);
                            pl.Layer = calque;
                            btr.AppendEntity(pl);
                            tr.AddNewlyCreatedDBObject(pl, true);
                            contours++;

                            if (VRDConfig.HachurerChaussee && Chaussee(tr, btr, anneau, calque))
                                chaussees++;
                            continue;
                        }

                        // Repli : un rectangle par segment. Moins beau, mais une voie
                        // dessinée vaut mieux que rien — la même règle que les murs.
                        int np = t.AxePlat.Length / 2;
                        for (int i = 0; i < np - 1; i++)
                        {
                            Point3d a = new Point3d(t.AxePlat[2 * i], t.AxePlat[2 * i + 1], 0);
                            Point3d b = new Point3d(t.AxePlat[2 * i + 2], t.AxePlat[2 * i + 3], 0);
                            if (a.DistanceTo(b) < MurRules.TolerancePoint) continue;
                            Polyline piece = MurDessin.RectangleDeSegment(a, b, t.Largeur);
                            if (piece == null) continue;
                            piece.Layer = calque;
                            btr.AppendEntity(piece);
                            tr.AddNewlyCreatedDBObject(piece, true);
                            replis++;
                        }
                    }

                    // Les patchs qui comblent l'encoche en V à chaque élargissement dans
                    // un angle.
                    foreach (double[] patch in patchs)
                    {
                        Polyline pl = MurDessin.PolyligneFermee(patch);
                        pl.Layer = calque;
                        btr.AppendEntity(pl);
                        tr.AddNewlyCreatedDBObject(pl, true);
                    }

                    // ── l'axe, avec ses arcs
                    Polyline axe = new Polyline();
                    axe.SetDatabaseDefaults();
                    for (int i = 0; i < points.Count; i++)
                    {
                        double b = i < bulges.Count ? bulges[i] : 0;
                        axe.AddVertexAt(i, new Point2d(points[i].X, points[i].Y), b, 0, 0);
                    }
                    axe.Layer = calque;
                    double longueur = axe.Length;
                    bool axePointille = TypesDeLigne.Appliquer(tr, db, axe,
                        TypesDeLigne.Axe, TypesDeLigne.LongueurAxe, longueur, 20);
                    btr.AppendEntity(axe);
                    tr.AddNewlyCreatedDBObject(axe, true);

                    bool marquage = false, marquagePointille = false;
                    if (VRDConfig.MarquageAuSol && VoirieRules.AdmetMarquage(nature))
                    {
                        marquage = Marquage(tr, db, btr, axe, calque, longueur,
                                            out marquagePointille);
                    }

                    tr.Commit();

                    int arcs = 0;
                    foreach (double b in bulges) if (Math.Abs(b) >= MurArc.EpsBulge) arcs++;

                    ed.WriteMessage($"\n✓ {VoirieRules.Libelle(nature)} sur « {calque} » ·"
                        + $" {longueur.ToString("0.##", CultureInfo.InvariantCulture)} m ·"
                        + $" {troncons.Count} tronçon(s)");
                    ed.WriteMessage($"\n  {contours} contour(s)"
                        + (replis > 0 ? $", {replis} rectangle(s) de repli" : "")
                        + (patchs.Count > 0 ? $", {patchs.Count} patch(s) de raccord" : "")
                        + (chaussees > 0 ? $", {chaussees} chaussée(s) hachurée(s)" : "")
                        + (marquage ? ", marquage" : "")
                        + $", axe" + (arcs > 0 ? $" dont {arcs} arc(s)" : ""));

                    if (replis > 0)
                    {
                        ed.WriteMessage("\n  ⚠ Le contour en onglet a échoué sur un tronçon"
                            + " (virage plus serré que la demi-largeur, ou repli sur"
                            + " lui-même) : rectangles segment par segment.");
                    }
                    if (!axePointille)
                    {
                        ed.WriteMessage($"\n  Ce dessin ne porte pas le motif"
                            + $" « {TypesDeLigne.Axe} » : l'axe reste en trait continu.");
                    }
                    if (marquage && !marquagePointille)
                    {
                        ed.WriteMessage($"\n  Ni le motif « {TypesDeLigne.Interrompu} » :"
                            + " le marquage reste en trait continu.");
                    }
                    if (VRDConfig.MarquageAuSol && !VoirieRules.AdmetMarquage(nature))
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

        private static bool DemandeNature(Editor ed, out NatureVoie nature)
        {
            nature = NatureVoie.Rue;
            PromptKeywordOptions pko = new PromptKeywordOptions(
                "\nNature de la voie [Route/Rue/Chemin/Parking] <Rue>: ");
            pko.Keywords.Add("Route");
            pko.Keywords.Add("Rue");
            pko.Keywords.Add("Chemin");
            pko.Keywords.Add("Parking");
            pko.Keywords.Default = "Rue";
            pko.AllowNone = true;
            PromptResult pkr = ed.GetKeywords(pko);
            if (pkr.Status != PromptStatus.OK && pkr.Status != PromptStatus.None) return false;
            if (pkr.Status == PromptStatus.OK)
                VoirieRules.NatureDepuisMotCle(pkr.StringResult, out nature);
            return true;
        }

        private static bool DemandeLargeur(Editor ed, double actuelle, out double largeur)
        {
            largeur = actuelle;
            PromptDoubleOptions pdo = new PromptDoubleOptions("\nNouvelle largeur [m]")
            {
                DefaultValue = actuelle,
                UseDefaultValue = true,
                AllowNegative = false,
                AllowZero = false
            };
            PromptDoubleResult r = ed.GetDouble(pdo);
            if (r.Status != PromptStatus.OK) return false;
            largeur = r.Value;
            return true;
        }

        /// <summary>L'état du tracé, rappelé après chaque réglage.</summary>
        private static void Resume(Editor ed, double largeur, bool surBord, bool inverse,
                                   bool modeArc, bool guides)
        {
            ed.WriteMessage($"\n  [{largeur.ToString("0.##", CultureInfo.InvariantCulture)} m · "
                + (surBord ? (inverse ? "bord, chaussée à gauche" : "bord, chaussée à droite")
                           : "axe")
                + (modeArc ? " · ARC" : "")
                + (guides ? " · guides" : "")
                + "]");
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
        /// La hachure de chaussée, posée sur le CONTOUR du tronçon — bulges compris.
        ///
        /// C'est le gain le plus visible de la réutilisation : `AppendLoop` accepte une
        /// collection de bulges, donc la hachure suit les ARCS au lieu de couper les
        /// virages à la corde. L'ancien code reconstruisait un polygone à partir des seuls
        /// sommets de l'axe, et une voie courbe se retrouvait hachurée de travers.
        ///
        /// Rend faux si AutoCAD la refuse — un contour qui se recoupe, par exemple.
        /// </summary>
        private static bool Chaussee(Transaction tr, BlockTableRecord btr, Chemin anneau,
                                     string calque)
        {
            if (anneau == null || anneau.NbPoints < 3) return false;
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
                DoubleCollection bulges = new DoubleCollection();
                int n = anneau.NbPoints;
                for (int i = 0; i < n; i++)
                {
                    contour.Add(new Point2d(anneau.Pts[2 * i], anneau.Pts[2 * i + 1]));
                    bulges.Add(anneau.Bulges != null && i < anneau.Bulges.Length
                               ? anneau.Bulges[i] : 0.0);
                }

                hachure.AppendLoop(HatchLoopTypes.Outermost, contour, bulges);
                hachure.EvaluateHatch(true);
                return true;
            }
            catch (Autodesk.AutoCAD.Runtime.Exception)
            {
                return false;
            }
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
