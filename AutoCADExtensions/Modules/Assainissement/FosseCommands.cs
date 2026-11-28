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

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// `FOSSE` — relever une ancienne fosse ou un bassin existant.
    ///
    /// **Le relevé a changé la question.** Ce poste était noté bloqué « faute de bloc au
    /// gabarit et de code repère ». Les deux manques sont réels, mais ce n'est pas le
    /// sujet : l'index des constats du règlement porte une famille entière nommée
    /// `ancienne_fosse`, déclinée sur les 13 territoires, dont les titres sont
    /// « SUPPRESSION DES ANCIENNES INSTALLATIONS (FOSSES…) ».
    ///
    /// Donc une fosse n'est pas un ouvrage à dessiner : c'est un **constat à relever**,
    /// dont l'issue est la suppression. Le détail est dans <see cref="FosseRules"/>.
    ///
    /// Ce que la commande pose : l'**emprise relevée** sur
    /// `A600-ELEMENT ASSAINISSEMENT`, et le **constat** en ligne de repère sur
    /// `A700-OBSERVATIONS`, avec son article quand le territoire est connu.
    /// </summary>
    public class FosseCommands
    {
        [CommandMethod("FOSSE")]
        public void PoserFosse()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            NatureFosse nature;
            if (!DemandeNature(ed, out nature)) return;

            ConstatFosse constat = null;
            if (nature == NatureFosse.Fosse)
            {
                if (!DemandeTerritoire(ed, out constat)) return;
            }
            else
            {
                ed.WriteMessage("\n  " + FosseRules.RefusDimensionnement());
                ed.WriteMessage("\n  Et le vocabulaire contrôlé AROD n'a AUCUN constat pour"
                    + " un bassin : l'étiquette ne portera donc pas d'article.");
            }

            // ── les côtes INTÉRIEURES : celles qui disent le volume de l'ouvrage
            FormeFosse forme;
            double a, b;
            if (!DemandeInterieur(ed, out forme, out a, out b)) return;

            // ── les plaques, facultatives, et toujours rectangulaires : une dalle de
            // couverture se mesure en longueur et largeur, même sur une fosse ronde.
            double plaqueA = 0, plaqueB = 0, decalLong = 0, decalTrans = 0, rotPlaques = 0;
            int nbPlaques = 1;
            if (!DemandePlaques(ed, out plaqueA, out plaqueB, out nbPlaques,
                                out decalLong, out decalTrans, out rotPlaques)) return;
            bool avecPlaques = FosseRules.AvecPlaques(plaqueA, plaqueB);

            string etiquette = FosseRules.Etiquette(nature, constat, forme, a, b,
                                                    plaqueA, plaqueB, nbPlaques);
            if (etiquette == null)
            {
                ed.WriteMessage("\nEmprise intérieure inexploitable.");
                return;
            }

            // ── le positionnement
            double cx, cy, rotation;
            if (!DemandePosition(ed, forme, a, b, out cx, out cy, out rotation)) return;

            // Un cercle n'a pas de direction : s'il porte PLUSIEURS plaques, il faut bien
            // savoir le long de quoi les ranger. On la demande plutôt que de choisir
            // l'axe X en silence.
            if (forme == FormeFosse.Rond && avecPlaques && nbPlaques > 1)
            {
                PromptAngleOptions pad = new PromptAngleOptions(
                    "\nDirection de la rangée de plaques")
                {
                    UseBasePoint = true,
                    BasePoint = new Point3d(cx, cy, 0),
                    UseDashedLine = true
                };
                PromptDoubleResult rd = ed.GetAngle(pad);
                if (rd.Status != PromptStatus.OK) return;
                rotation = rd.Value;
            }
            Point3d centre = new Point3d(cx, cy, 0);

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    AssainissementDraw.EnsureLayer(tr, db, CalquesArod.ElementAssainissement);
                    AssainissementDraw.EnsureLayer(tr, db, CalquesArod.Observations);

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    // ── la dimension RÉELLE de l'ouvrage, en TRAIT CACHÉ : elle est
                    // enterrée, on ne la voit pas depuis la surface. C'est la convention
                    // du dessin, et `CACHE` est le motif tireté du gabarit.
                    bool cacheApplique;
                    if (forme == FormeFosse.Rond)
                    {
                        Circle c = new Circle();
                        c.SetDatabaseDefaults();
                        c.Center = centre;
                        c.Radius = a / 2.0;
                        c.Normal = Vector3d.ZAxis;
                        c.Layer = CalquesArod.ElementAssainissement;
                        cacheApplique = TypesDeLigne.Appliquer(tr, db, c, TypesDeLigne.Cache,
                            TypesDeLigne.LongueurCache, Math.PI * a, 12);
                        btr.AppendEntity(c);
                        tr.AddNewlyCreatedDBObject(c, true);
                    }
                    else
                    {
                        Polyline pl = Rectangle(
                            FosseRules.Coins(cx, cy, a, b, rotation));
                        pl.Layer = CalquesArod.ElementAssainissement;
                        cacheApplique = TypesDeLigne.Appliquer(tr, db, pl, TypesDeLigne.Cache,
                            TypesDeLigne.LongueurCache, 2 * (a + b), 12);
                        btr.AppendEntity(pl);
                        tr.AddNewlyCreatedDBObject(pl, true);
                    }

                    // ── les plaques, en TRAIT PLEIN : elles sont visibles au sol.
                    // Concentriques à l'ouvrage, à défaut d'une mesure de leur décalage —
                    // et c'est dit, plutôt que supposé en silence.
                    int posees = 0;
                    if (avecPlaques)
                    {
                        // Les plaques sont réparties le long du grand côté : la longueur
                        // est divisée en autant de parts, chaque plaque centrée dans la
                        // sienne. La rangée est donc symétrique par rapport à l'ouvrage.
                        // `a` est la longueur pour un rectangle et le diamètre pour un
                        // rond : dans les deux cas, c'est la portée sur laquelle la
                        // rangée se répartit.
                        double[] abs = FosseRules.AbscissesPlaques(nbPlaques, a);
                        if (abs == null)
                        {
                            tr.Abort();
                            ed.WriteMessage("\nRépartition des plaques impossible.");
                            return;
                        }
                        foreach (double x in abs)
                        {
                            double px, py;
                            // Le décalage longitudinal glisse la rangée sans changer
                            // l'entraxe ; le transversal la pousse perpendiculairement.
                            FosseRules.CentrePlaque(cx, cy, rotation, x + decalLong,
                                                    out px, out py, decalTrans);
                            // La rotation des plaques s'ajoute à celle de l'ouvrage : elle
                            // est RELATIVE, donc 0 veut dire « alignée ». Seul le
                            // rectangle tourne ; sa POSITION reste celle que la
                            // répartition et les décalages lui donnent, le long de l'axe
                            // de l'ouvrage.
                            Polyline pp = Rectangle(
                                FosseRules.Coins(px, py, plaqueA, plaqueB,
                                                 rotation + rotPlaques));
                            pp.Layer = CalquesArod.ElementAssainissement;
                            pp.Linetype = "ByLayer";
                            pp.LinetypeScale = 1.0;
                            btr.AppendEntity(pp);
                            tr.AddNewlyCreatedDBObject(pp, true);
                            posees++;
                        }
                    }

                    PromptPointOptions po = new PromptPointOptions("\nPosition du texte")
                    {
                        BasePoint = centre,
                        UseBasePoint = true,
                        UseDashedLine = true
                    };
                    PromptPointResult ptTexte = ed.GetPoint(po);
                    if (ptTexte.Status != PromptStatus.OK) { tr.Abort(); return; }

                    string pose = DefautCommands.PoserLigneDeRepere(tr, db, btr,
                        centre, ptTexte.Value, etiquette, CalquesArod.Observations);

                    tr.Commit();

                    double surface = FosseRules.Surface(forme, a, b);
                    ed.WriteMessage($"\n✓ {FosseRules.LibelleNature(nature)}"
                        + $" · intérieur {FosseRules.TexteEmprise(forme, a, b)}"
                        + (double.IsNaN(surface) ? ""
                           : $" ({surface.ToString("0.##", CultureInfo.InvariantCulture)} m²)")
                        + (avecPlaques
                           ? $" · {posees} plaque(s)"
                             + $" {FosseRules.TexteEmprise(FormeFosse.Rectangle, plaqueA, plaqueB)}"
                           : " · sans plaque relevée")
                        + $" sur « {CalquesArod.ElementAssainissement} »");

                    ed.WriteMessage("\n  L'ouvrage est en trait CACHÉ (il est enterré)"
                        + (avecPlaques ? ", les plaques en trait plein (elles sont au sol)." : "."));
                    if (!cacheApplique)
                    {
                        ed.WriteMessage($"\n  ⚠ Ce dessin ne porte pas le motif"
                            + $" « {TypesDeLigne.Cache} » : l'ouvrage reste en trait continu,"
                            + " donc indistinguable des plaques. Mieux vaut un trait plein"
                            + " qu'une commande qui échoue.");
                    }
                    if (avecPlaques)
                    {
                        bool decalee = Math.Abs(decalLong) > 1e-9 || Math.Abs(decalTrans) > 1e-9;
                        ed.WriteMessage(decalee
                            ? $"\n  Décalage relevé :"
                              + $" {decalLong.ToString("+0.###;-0.###;0", CultureInfo.InvariantCulture)} m"
                              + " dans l'axe,"
                              + $" {decalTrans.ToString("+0.###;-0.###;0", CultureInfo.InvariantCulture)} m"
                              + " en travers."
                            : "\n  Plaque(s) centrée(s) sur l'ouvrage : aucun décalage relevé.");

                        if (Math.Abs(rotPlaques) > 1e-9)
                        {
                            double dansAxe = FosseRules.EtendueDansAxe(plaqueA, plaqueB, rotPlaques);
                            ed.WriteMessage($"\n  Plaques tournées de"
                                + $" {(rotPlaques * 180.0 / Math.PI).ToString("0.#", CultureInfo.InvariantCulture)}°"
                                + " par rapport à l'ouvrage · étendue dans l'axe"
                                + $" {dansAxe.ToString("0.###", CultureInfo.InvariantCulture)} m"
                                + $" (au lieu de {plaqueA.ToString("0.##", CultureInfo.InvariantCulture)} m"
                                + " alignées).");
                        }

                        double dd, df, dl;
                        if (FosseRules.Debordements(posees, a,
                                forme == FormeFosse.Rond ? a : b,
                                plaqueA, plaqueB, decalLong, decalTrans,
                                out dd, out df, out dl, rotPlaques))
                        {
                            Deborde(ed, "avant le début du grand côté", dd);
                            Deborde(ed, "après la fin du grand côté", df);
                            Deborde(ed, "latéralement", dl);
                        }
                    }
                    if (avecPlaques && posees > 1)
                    {
                        double entraxe = FosseRules.EntraxePlaques(posees, a);
                        double jour = FosseRules.JourEntrePlaques(posees, a, plaqueA,
                                                                  plaqueB, rotPlaques);
                        ed.WriteMessage($"\n  Rangée symétrique le long du grand côté ·"
                            + $" entraxe {entraxe.ToString("0.###", CultureInfo.InvariantCulture)} m"
                            + (double.IsNaN(jour) ? ""
                               : $" · jour {jour.ToString("0.###", CultureInfo.InvariantCulture)} m"));
                        if (!double.IsNaN(jour) && jour < 0)
                        {
                            ed.WriteMessage($"\n  ⚠ Les plaques SE CHEVAUCHENT de"
                                + $" {(-jour).ToString("0.###", CultureInfo.InvariantCulture)} m :"
                                + " les deux mesures ne sont pas compatibles."
                                + $" {posees} × {FosseRules.EtendueDansAxe(plaqueA, plaqueB, rotPlaques).ToString("0.###", CultureInfo.InvariantCulture)} m"
                                + $" ne tient pas dans {a.ToString("0.##", CultureInfo.InvariantCulture)} m."
                                + " Dessiné quand même, mais c'est le relevé qu'il faut revoir.");
                        }
                    }

                    ed.WriteMessage($"\n  {pose} sur « {CalquesArod.Observations} »");
                    if (constat != null)
                    {
                        ed.WriteMessage($"\n  Constat « {FosseRules.Famille} » du territoire"
                            + $" {constat.Territoire} : {constat.Article}");
                        ed.WriteMessage("\n  L'issue réglementaire de ce constat est la"
                            + " SUPPRESSION de la fosse.");
                    }
                    else if (nature == NatureFosse.Fosse)
                    {
                        ed.WriteMessage("\n  Territoire non précisé : l'étiquette ne porte"
                            + " pas d'article. Un article faux serait pire qu'un article"
                            + " absent.");
                    }
                    ed.WriteMessage("\n  " + FosseRules.PasDeRepere());
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        /// <summary>Polyligne fermée sur quatre coins plats.</summary>
        private static Polyline Rectangle(double[] coins)
        {
            Polyline pl = new Polyline();
            pl.SetDatabaseDefaults();
            for (int i = 0; i < 4; i++)
            {
                pl.AddVertexAt(i, new Point2d(coins[2 * i], coins[2 * i + 1]), 0, 0, 0);
            }
            pl.Closed = true;
            return pl;
        }

        /// <summary>
        /// Le positionnement.
        ///
        /// Pour un rectangle : par un **COIN**, puis la direction de son grand côté, puis
        /// le côté où le corps se développe. C'est le geste réel d'un relevé — on accroche
        /// un coin qui existe déjà, l'angle d'un mur ou un coin de dalle, et l'ouvrage part
        /// de là. Les côtes restent SAISIES : le second point ne donne que la DIRECTION,
        /// jamais la longueur, sinon un clic approximatif deviendrait une mesure.
        ///
        /// Pour un cercle : par son centre. Un cercle n'a pas de coin.
        /// </summary>
        private static bool DemandePosition(Editor ed, FormeFosse forme,
                                            double longueur, double largeur,
                                            out double cx, out double cy, out double rotation)
        {
            cx = 0; cy = 0; rotation = 0;

            if (forme == FormeFosse.Rond)
            {
                PromptPointResult c = ed.GetPoint("\nCentre de la fosse");
                if (c.Status != PromptStatus.OK) return false;
                cx = c.Value.X;
                cy = c.Value.Y;
                return true;
            }

            PromptPointResult coin = ed.GetPoint(
                "\nCoin de l'ouvrage (accroche un coin existant)");
            if (coin.Status != PromptStatus.OK) return false;

            PromptAngleOptions pao = new PromptAngleOptions(
                "\nDirection du grand côté depuis ce coin")
            {
                UseBasePoint = true,
                BasePoint = coin.Value,
                UseDashedLine = true
            };
            PromptDoubleResult pa = ed.GetAngle(pao);
            if (pa.Status != PromptStatus.OK) return false;
            rotation = pa.Value;

            PromptKeywordOptions pko = new PromptKeywordOptions(
                "\nDe quel côté de cette direction est l'ouvrage [Gauche/Droite] <Gauche>: ");
            pko.Keywords.Add("Gauche");
            pko.Keywords.Add("Droite");
            pko.Keywords.Default = "Gauche";
            pko.AllowNone = true;
            PromptResult pr = ed.GetKeywords(pko);
            if (pr.Status != PromptStatus.OK && pr.Status != PromptStatus.None) return false;
            int cote = (pr.Status == PromptStatus.OK && pr.StringResult == "Droite") ? -1 : 1;

            if (!FosseRules.CentreDepuisCoin(coin.Value.X, coin.Value.Y, rotation,
                                             longueur, largeur, cote, out cx, out cy))
            {
                ed.WriteMessage("\nCôtes inexploitables.");
                return false;
            }
            ed.WriteMessage($"\n  Coin accroché · direction"
                + $" {(rotation * 180.0 / Math.PI).ToString("0.#", CultureInfo.InvariantCulture)}°"
                + $" · ouvrage à {(cote > 0 ? "gauche" : "droite")}"
                + " · les côtes saisies font loi, pas les clics.");
            return true;
        }

        private static bool DemandeNature(Editor ed, out NatureFosse nature)
        {
            nature = NatureFosse.Fosse;
            PromptKeywordOptions pko = new PromptKeywordOptions(
                "\nNature [Fosse/Bassin] <Fosse>: ");
            pko.Keywords.Add("Fosse");
            pko.Keywords.Add("Bassin");
            pko.Keywords.Default = "Fosse";
            pko.AllowNone = true;
            PromptResult r = ed.GetKeywords(pko);
            if (r.Status != PromptStatus.OK && r.Status != PromptStatus.None) return false;
            if (r.Status == PromptStatus.OK && r.StringResult == "Bassin")
                nature = NatureFosse.Bassin;
            return true;
        }

        /// <summary>
        /// Le territoire, pour que l'étiquette porte le bon article. Facultatif : sans
        /// lui, l'étiquette ne porte pas d'article du tout, et c'est dit. Il n'y a pas de
        /// territoire par défaut — en choisir un donnerait un article faux.
        /// </summary>
        private static bool DemandeTerritoire(Editor ed, out ConstatFosse constat)
        {
            constat = null;
            List<string> codes = FosseRules.Territoires();
            ed.WriteMessage($"\nLe constat « {FosseRules.Famille} » et son article varient"
                + $" selon le territoire ({codes.Count} au classeur maître) :");
            foreach (ConstatFosse c in FosseRules.Constats)
            {
                ed.WriteMessage($"\n  {c.Territoire,-4} {c.Article,-12} {c.Question}");
            }

            PromptStringOptions pso = new PromptStringOptions(
                "\nTerritoire, Entrée = sans article: ") { AllowSpaces = false };
            PromptResult r = ed.GetString(pso);
            if (r.Status != PromptStatus.OK) return false;

            string t = (r.StringResult ?? string.Empty).Trim();
            if (t.Length == 0) return true;

            constat = FosseRules.Constat(t);
            if (constat == null)
            {
                ed.WriteMessage($"\n« {t} » n'est pas un territoire du classeur :"
                    + " l'étiquette ira sans article.");
            }
            return true;
        }

        /// <summary>
        /// Les côtes INTÉRIEURES de l'ouvrage. Aucune valeur par défaut proposée : le
        /// gabarit n'a pas de bloc de fosse, donc aucune dimension à suggérer. Une fosse
        /// mesurée est une donnée ; une fosse standard serait une invention.
        /// </summary>
        private static bool DemandeInterieur(Editor ed, out FormeFosse forme,
                                             out double a, out double b)
        {
            forme = FormeFosse.Rectangle;
            a = 0; b = 0;

            PromptKeywordOptions pko = new PromptKeywordOptions(
                "\nForme de l'ouvrage [Rectangle/Rond] <Rectangle>: ");
            pko.Keywords.Add("Rectangle");
            pko.Keywords.Add("Rond");
            pko.Keywords.Default = "Rectangle";
            pko.AllowNone = true;
            PromptResult r = ed.GetKeywords(pko);
            if (r.Status != PromptStatus.OK && r.Status != PromptStatus.None) return false;
            if (r.Status == PromptStatus.OK && r.StringResult == "Rond") forme = FormeFosse.Rond;

            if (forme == FormeFosse.Rond)
            {
                return Mesure(ed, "Diamètre INTÉRIEUR relevé [m]", true, out a);
            }
            if (!Mesure(ed, "Longueur INTÉRIEURE relevée [m]", true, out a)) return false;
            return Mesure(ed, "Largeur INTÉRIEURE relevée [m]", true, out b);
        }

        /// <summary>
        /// Les plaques de couverture, FACULTATIVES : une fosse dont on n'a pas mesuré la
        /// dalle se relève quand même. Entrée les saute.
        /// </summary>
        private static bool DemandePlaques(Editor ed, out double a, out double b,
                                           out int nombre, out double decalLong,
                                           out double decalTrans, out double rotation)
        {
            a = 0; b = 0; nombre = 1; decalLong = 0; decalTrans = 0; rotation = 0;
            if (!Mesure(ed, "Longueur des plaques [m], Entrée = aucune", false, out a))
                return false;
            if (a <= 0) return true;
            if (!Mesure(ed, "Largeur des plaques [m]", true, out b)) return false;

            PromptIntegerOptions pio = new PromptIntegerOptions("\nNombre de plaques")
            {
                DefaultValue = 1,
                UseDefaultValue = true,
                LowerLimit = 1,
                UpperLimit = FosseRules.MaxPlaques,
                AllowNegative = false,
                AllowZero = false
            };
            PromptIntegerResult r = ed.GetInteger(pio);
            if (r.Status != PromptStatus.OK) return false;
            nombre = r.Value;

            // Le décalage relevé de la rangée par rapport à l'ouvrage. Zéro par défaut :
            // sans mesure, centré est la seule position qu'on puisse justifier.
            if (!Decalage(ed, "Décalage dans l'axe du grand côté [m], Entrée = 0",
                          out decalLong)) return false;
            if (!Decalage(ed, "Décalage en travers [m], Entrée = 0", out decalTrans))
                return false;

            // La rotation des plaques, RELATIVE à l'ouvrage : 0 = alignées. Une dalle
            // posée de travers se relève comme elle est, pas comme elle devrait être.
            PromptAngleOptions pao = new PromptAngleOptions(
                "\nRotation des plaques PAR RAPPORT à l'ouvrage, Entrée = alignées")
            {
                DefaultValue = 0.0,
                UseDefaultValue = true
            };
            PromptDoubleResult ra = ed.GetAngle(pao);
            if (ra.Status == PromptStatus.None) return true;
            if (ra.Status != PromptStatus.OK) return false;
            rotation = ra.Value;
            return true;
        }

        /// <summary>
        /// Un décalage signé, zéro par défaut. Le signe suit la direction donnée au
        /// positionnement : positif = vers la direction, et vers son côté gauche en
        /// travers.
        /// </summary>
        private static bool Decalage(Editor ed, string invite, out double v)
        {
            v = 0;
            PromptDoubleOptions pdo = new PromptDoubleOptions("\n" + invite)
            {
                DefaultValue = 0.0,
                UseDefaultValue = true,
                AllowNegative = true,
                AllowZero = true,
                AllowNone = true
            };
            PromptDoubleResult r = ed.GetDouble(pdo);
            if (r.Status == PromptStatus.None) return true;
            if (r.Status != PromptStatus.OK) return false;
            v = r.Value;
            return true;
        }

        /// <summary>
        /// Dit un débordement quand il y en a. Ce n'est PAS une erreur — une dalle déborde
        /// souvent de la fosse qu'elle couvre — mais c'est le genre de chose qu'on veut
        /// voir écrite quand on a tapé un chiffre de travers.
        /// </summary>
        private static void Deborde(Editor ed, string ou, double combien)
        {
            if (combien <= 1e-9) return;
            ed.WriteMessage($"\n  Les plaques débordent de"
                + $" {combien.ToString("0.###", CultureInfo.InvariantCulture)} m {ou}."
                + " Une dalle déborde souvent — mais vérifie la saisie.");
        }

        private static bool Mesure(Editor ed, string invite, bool obligatoire, out double v)
        {
            v = 0;
            PromptDoubleOptions pdo = new PromptDoubleOptions("\n" + invite)
            {
                AllowNegative = false,
                AllowZero = false,
                AllowNone = !obligatoire
            };
            if (!obligatoire)
            {
                pdo.DefaultValue = 0.0;
                pdo.UseDefaultValue = false;
            }
            PromptDoubleResult r = ed.GetDouble(pdo);
            if (r.Status == PromptStatus.None && !obligatoire) return true;
            if (r.Status != PromptStatus.OK) return false;
            v = r.Value;
            return true;
        }
    }
}
