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

namespace AutoCADExtensions.Modules.Canalisations
{
    /// <summary>
    /// `CULOTTE` (alias `BRANCHEMENT`) — relever un branchement sur une canalisation.
    ///
    /// **Commande REFONDÉE.** Celle d'avant posait un bloc inventé de deux traits de 50 et
    /// 100 unités — 50 et 100 m dans un plan au mètre — avec un texte de 2,5 m de haut, et
    /// n'avait aucun rapport avec la canalisation. Elle était inutilisable, et le dépôt le
    /// disait.
    ///
    /// Le relevé qui l'a refondée est dans <see cref="BranchementRules"/> : **une culotte
    /// n'est pas un symbole dans AROD**. Le gabarit n'en a aucun bloc, la bibliothèque de
    /// pièces la déclare sans `blocs_plan`, et le vocabulaire d'observation la nomme deux
    /// fois (`BRCHT_RAC`, `BRCHT_RAC_DBL`). Ce qui se dessine, c'est le **branchement**
    /// qu'elle raccorde : un code `BRCHT` à un métrage, avec son orientation horaire.
    ///
    /// D'où cette commande, qui suit le wizard `WIZ_BRANCHE` de l'app : numéro, type de
    /// raccordement, orientation, qualificatifs, métrage — et une culotte DOUBLE produit
    /// deux branchements à lettres consécutives, au même métrage.
    /// </summary>
    public class BranchementCommands
    {
        /// <summary>
        /// Longueur du trait d'arrivée, dérivée de la hauteur de texte des observations
        /// (0,12 m) comme `COUPE` dérive ses cercles de la sienne. Le gabarit ne déclare
        /// aucune longueur pour ce trait — il n'a pas de symbole de branchement — donc on
        /// la prend dans la même famille d'échelle que l'annotation qu'elle accompagne,
        /// plutôt que de poser un nombre sans origine.
        /// </summary>
        private const double LongueurTrait = 3 * DefautRules.HauteurTexte;

        [CommandMethod("CULOTTE")]
        [CommandMethod("BRANCHEMENT")]
        public void PoserBranchement()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            // ── la canalisation : un branchement est TOUJOURS sur une canalisation.
            // Pas de mode « point libre » comme DEFAUT : sans axe, l'orientation horaire
            // n'a aucun sens, et c'est elle qui porte l'information du relevé.
            PromptEntityOptions peo = new PromptEntityOptions(
                "\nCanalisation sur laquelle relever le branchement");
            peo.SetRejectMessage("\nIl faut une polyligne.");
            peo.AddAllowedClass(typeof(Polyline), false);
            PromptEntityResult per = ed.GetEntity(peo);
            if (per.Status != PromptStatus.OK) return;

            List<double> axe = new List<double>();
            List<double> bulges = new List<double>();
            double diametre = 0, penteCana = double.NaN;
            string materiau = null;
            bool estCana = false;

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                Polyline pl = tr.GetObject(per.ObjectId, OpenMode.ForRead) as Polyline;
                if (pl == null || pl.NumberOfVertices < 2)
                {
                    tr.Abort();
                    ed.WriteMessage("\nPolyligne inexploitable.");
                    return;
                }
                for (int i = 0; i < pl.NumberOfVertices; i++)
                {
                    Point2d p = pl.GetPoint2dAt(i);
                    axe.Add(p.X);
                    axe.Add(p.Y);
                    if (i < pl.NumberOfVertices - 1) bulges.Add(pl.GetBulgeAt(i));
                }
                PipeType pt;
                Situation sit;
                estCana = PipeCommands.LireXData(pl, out pt, out diametre, out materiau,
                                                 out sit, out penteCana);
                tr.Commit();
            }

            double longueur = MurArc.LongueurChemin(axe, bulges);
            if (!(longueur > 0))
            {
                ed.WriteMessage("\nCette polyligne n'a pas de longueur exploitable.");
                return;
            }
            ed.WriteMessage($"\nTracé de {longueur.ToString("0.##", CultureInfo.InvariantCulture)} m"
                + (estCana ? $" · {CanalisationRules.Etiquette(materiau, diametre)}"
                           : " · sans données de canalisation"));
            if (!estCana)
            {
                ed.WriteMessage("\n  Cette polyligne n'a pas été tracée par CANALISATION :"
                    + " le branchement se pose quand même, mais le relevé ne pourra pas"
                    + " dire sur quel Ø ni quel matériau il arrive.");
            }

            // ── où : le MÊME code que CANALMODIF (métrage ou point projeté)
            double metrage;
            if (!CanalModifCommands.DemandeMetrage(ed, axe, bulges, longueur,
                    "Position du branchement sur le tronçon", out metrage)) return;

            double x, y;
            bool plafonne;
            if (!MurArc.PointSurChemin(axe, bulges, metrage, out x, out y, out plafonne))
            {
                ed.WriteMessage("\nMétrage impossible sur ce tracé.");
                return;
            }
            if (plafonne)
            {
                ed.WriteMessage($"\n  ⚠ Métrage hors du tracé : le branchement est posé à"
                    + " l'extrémité.");
            }
            Point3d ptBranche = new Point3d(x, y, 0);

            double angleEcoulement;
            if (!MurArc.TangenteAuMetrage(axe, bulges, metrage, out angleEcoulement))
            {
                ed.WriteMessage("\nDirection d'écoulement indéterminable à ce métrage.");
                return;
            }

            // ── le numéro, proposé d'après ce que le dessin porte déjà
            List<string> dejaPoses = Assainissement.OuvrageCarre.ReperesExistants(
                db, CalquesArod.Observations);
            int proposeNum = BranchementRules.NumeroSuivant(dejaPoses);

            PromptIntegerOptions pio = new PromptIntegerOptions("\nNuméro du branchement")
            {
                DefaultValue = proposeNum,
                UseDefaultValue = true,
                LowerLimit = 1,
                AllowNegative = false,
                AllowZero = false
            };
            PromptIntegerResult rNum = ed.GetInteger(pio);
            if (rNum.Status != PromptStatus.OK) return;
            int numero = rNum.Value;

            // ── le type de raccordement
            string type = DemandeType(ed);
            if (type == null) return;
            bool dbl = BranchementRules.EstDouble(type);

            if (dbl)
            {
                ed.WriteMessage($"\n  Culotte double : DEUX branchements,"
                    + $" n°{BranchementRules.Numero(numero, 0)} et"
                    + $" n°{BranchementRules.Numero(numero, 1)}, au même métrage.");
            }

            // ── orientation et qualificatifs, une fois par branchement
            string ori1 = DemandeOrientation(ed, dbl ? "premier branchement" : null);
            if (ori1 == null && !dbl) { /* orientation facultative : null = aucune */ }
            List<string> qual1 = DemandeQualificatifs(ed, dbl ? "premier branchement" : null);

            string ori2 = null;
            List<string> qual2 = null;
            if (dbl)
            {
                ori2 = DemandeOrientation(ed, "second branchement");
                qual2 = DemandeQualificatifs(ed, "second branchement");
            }

            List<string> libelles = BranchementRules.Libelles(numero, type,
                ori1, qual1, ori2, qual2);
            if (libelles == null)
            {
                ed.WriteMessage("\nNuméro de branchement inutilisable.");
                return;
            }

            // ── la pose
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Assainissement.AssainissementDraw.EnsureLayer(tr, db, CalquesArod.Observations);

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    int traits = 0;
                    for (int k = 0; k < libelles.Count; k++)
                    {
                        string ori = k == 0 ? ori1 : ori2;
                        ed.WriteMessage($"\n  {libelles[k]}");

                        PromptPointOptions po = new PromptPointOptions(
                            libelles.Count > 1
                                ? $"\nPosition du texte ({k + 1}/{libelles.Count})"
                                : "\nPosition du texte")
                        {
                            BasePoint = ptBranche,
                            UseBasePoint = true,
                            UseDashedLine = true
                        };
                        PromptPointResult rt = ed.GetPoint(po);
                        if (rt.Status != PromptStatus.OK) { tr.Abort(); return; }

                        DefautCommands.PoserLigneDeRepere(tr, db, btr, ptBranche, rt.Value,
                            libelles[k], CalquesArod.Observations);

                        if (PoserTraitArrivee(tr, btr, ptBranche, angleEcoulement, ori)) traits++;
                    }

                    tr.Commit();

                    ed.WriteMessage($"\n✓ {libelles.Count} branchement(s) sur"
                        + $" « {CalquesArod.Observations} » au métrage"
                        + $" {metrage.ToString("0.##", CultureInfo.InvariantCulture)} m");

                    string code = BranchementRules.CodeAROD(type);
                    if (code != null) ed.WriteMessage($"\n  Code AROD : {code}");

                    Expliquer(ed, libelles.Count, traits, ori1, ori2, dbl);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Le trait d'arrivée, du côté que l'horaire donne. Rend faux quand il n'y a rien à
        /// dessiner — pas d'orientation, ou une arrivée en voûte (12h) ou en radier (6h),
        /// qui est VERTICALE et n'a donc aucune direction en plan.
        /// </summary>
        private static bool PoserTraitArrivee(Transaction tr, BlockTableRecord btr,
                                              Point3d pt, double angleEcoulement, string orientation)
        {
            int cote = BranchementRules.CoteEnPlan(orientation);
            if (cote == 0) return false;

            // L'horaire d'une inspection se lit en regardant vers l'AVAL : la droite du
            // regard est l'écoulement tourné de -90 degres.
            double a = angleEcoulement - cote * Math.PI / 2.0;
            Point3d bout = new Point3d(pt.X + LongueurTrait * Math.Cos(a),
                                       pt.Y + LongueurTrait * Math.Sin(a), 0);

            Line trait = new Line(pt, bout);
            trait.SetDatabaseDefaults();
            trait.Layer = CalquesArod.Observations;
            btr.AppendEntity(trait);
            tr.AddNewlyCreatedDBObject(trait, true);
            return true;
        }

        /// <summary>
        /// Dit ce qui a été posé et ce qui ne l'a pas été. Un trait manquant n'est pas une
        /// panne : c'est le relevé qui ne dit pas de quel côté.
        /// </summary>
        private static void Expliquer(Editor ed, int nb, int traits,
                                      string ori1, string ori2, bool dbl)
        {
            if (traits == nb) return;

            if (string.IsNullOrEmpty(ori1) && (!dbl || string.IsNullOrEmpty(ori2)))
            {
                ed.WriteMessage("\n  Aucune orientation donnée : pas de trait d'arrivée."
                    + " L'orientation est facultative dans l'app aussi.");
                return;
            }
            ed.WriteMessage("\n  Arrivée en voûte (12h) ou en radier (6h) : VERTICALE, donc"
                + " aucune direction en plan. Le trait serait une invention ; l'heure reste"
                + " au libellé.");
        }

        private static string DemandeType(Editor ed)
        {
            ed.WriteMessage("\nTypes de raccordement :");
            for (int i = 0; i < BranchementRules.TypesRaccordement.Count; i++)
            {
                ed.WriteMessage($"\n  {i + 1,2}  {BranchementRules.TypesRaccordement[i]}");
            }

            // Défaut = la culotte, parce que la commande s'appelle CULOTTE. L'app, elle,
            // propose « piquage direct » (BRANCH_TYPES[0]) : son outil n'est pas nommé
            // d'après un type. Le vocabulaire est le même, seul le défaut diffère.
            int parDefaut = BranchementRules.TypesRaccordement.IndexOf(
                BranchementRules.TypeCulotte) + 1;

            PromptIntegerOptions pio = new PromptIntegerOptions("\nType")
            {
                DefaultValue = parDefaut,
                UseDefaultValue = true,
                LowerLimit = 1,
                UpperLimit = BranchementRules.TypesRaccordement.Count
            };
            PromptIntegerResult r = ed.GetInteger(pio);
            if (r.Status != PromptStatus.OK) return null;
            return BranchementRules.TypesRaccordement[r.Value - 1];
        }

        /// <summary>
        /// L'orientation horaire, facultative comme dans l'app. Demandée en HEURE et non
        /// par mot-clé : « 3h » commence par un chiffre, ce qui ne fait pas un mot-clé
        /// AutoCAD utilisable.
        /// </summary>
        private static string DemandeOrientation(Editor ed, string quoi)
        {
            PromptIntegerOptions pio = new PromptIntegerOptions(
                "\nOrientation horaire [1-12]" + (quoi == null ? "" : " du " + quoi)
                + ", 0 = aucune")
            {
                DefaultValue = 0,
                UseDefaultValue = true,
                LowerLimit = 0,
                UpperLimit = 12
            };
            PromptIntegerResult r = ed.GetInteger(pio);
            if (r.Status != PromptStatus.OK || r.Value == 0) return null;
            return BranchementRules.OrientationDepuisHeure(r.Value);
        }

        /// <summary>
        /// Les qualificatifs, un par un jusqu'à Entrée — le même geste que les défauts de
        /// `DEFAUT`. Les cinq groupes du vocabulaire sont affichés avec leur libellé, pour
        /// que le choix se fasse dans le même ordre que l'app le présente.
        /// </summary>
        private static List<string> DemandeQualificatifs(Editor ed, string quoi)
        {
            List<string> tous = BranchementRules.TousQualificatifs();
            List<string> choisis = new List<string>();

            ed.WriteMessage("\nQualificatifs" + (quoi == null ? "" : " du " + quoi) + " :");
            int n = 0;
            foreach (GroupeQualificatifs g in BranchementRules.GroupesQualificatifs)
            {
                ed.WriteMessage($"\n  — {g.Libelle} —");
                foreach (string item in g.Items)
                {
                    n++;
                    ed.WriteMessage($"\n  {n,2}  {item}");
                }
            }

            while (true)
            {
                PromptIntegerOptions pio = new PromptIntegerOptions(
                    $"\nQualificatif [1-{tous.Count}], 0 = terminer"
                    + (choisis.Count > 0 ? $" ({choisis.Count} retenu(s))" : ""))
                {
                    DefaultValue = 0,
                    UseDefaultValue = true,
                    LowerLimit = 0,
                    UpperLimit = tous.Count
                };
                PromptIntegerResult r = ed.GetInteger(pio);
                if (r.Status != PromptStatus.OK || r.Value == 0) break;

                string item = tous[r.Value - 1];
                if (choisis.Contains(item))
                {
                    choisis.Remove(item);
                    ed.WriteMessage($"\n  retiré : {item}");
                }
                else
                {
                    choisis.Add(item);
                    ed.WriteMessage($"\n  + {item}");
                }
            }
            return choisis;
        }
    }
}
