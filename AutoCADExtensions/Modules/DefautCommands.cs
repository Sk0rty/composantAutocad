using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using System;
using System.Collections.Generic;
using System.Globalization;
using AutoCADExtensions.Modules.Assainissement;
using AutoCADExtensions.Modules.Canalisations;

namespace AutoCADExtensions.Modules
{
    /// <summary>
    /// Commande DEFAUT : annote un défaut sur le plan, avec une ligne de repère.
    ///
    /// **Pourquoi une ligne de repère et pas un texte posé.** Relevé dans le gabarit :
    /// le calque `A700-OBSERVATIONS` porte **34 MULTILEADER** contre une poignée de MTEXT
    /// isolés. C'est la convention du plan, et elle a une raison — la flèche désigne le
    /// défaut sur la canalisation, le texte va où il reste de la place.
    ///
    /// **Deux façons de désigner le défaut**, parce qu'une inspection en utilise deux :
    ///
    ///   • au CLIC, quand on sait où c'est sur le plan ;
    ///   • au MÉTRAGE, en sélectionnant la canalisation et en donnant la distance depuis
    ///     son amont — c'est ainsi que le relevé d'inspection note les défauts, et
    ///     reporter ce métrage à la main sur le plan est exactement le travail qu'on veut
    ///     éviter.
    ///
    /// **Plusieurs défauts d'un coup** : la saisie boucle, un défaut par ligne dans
    /// l'étiquette.
    /// </summary>
    public class DefautCommands
    {
        [CommandMethod("DEFAUT")]
        public void PoserDefaut()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            if (doc == null) return;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            // ── Où est le défaut ? ───────────────────────────────────────────────
            Point3d ptDefaut;
            ObjectId troncon;
            if (!DemandePosition(ed, db, out ptDefaut, out troncon)) return;

            // ── Lesquels ? ───────────────────────────────────────────────────────
            List<string> defauts = DemandeDefauts(ed);
            if (defauts.Count == 0)
            {
                ed.WriteMessage("\nAucun défaut choisi, rien n'est écrit.");
                return;
            }

            int severite = DemandeSeverite(ed);
            string famille = DemandeFamille(ed);

            string etiquette = DefautRules.Etiquette(defauts, severite, famille);
            if (etiquette == null)
            {
                ed.WriteMessage("\nRien à écrire.");
                return;
            }

            // ── Où mettre le texte ? ─────────────────────────────────────────────
            PromptPointOptions txtOpts = new PromptPointOptions(
                "\nPoint du texte (la flèche partira de là vers le défaut)")
            {
                UseBasePoint = true,
                BasePoint = ptDefaut,
                UseDashedLine = true
            };
            PromptPointResult txtRes = ed.GetPoint(txtOpts);
            if (txtRes.Status != PromptStatus.OK) return;

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    AssainissementDrawLayer(tr, db, CalquesArod.Observations);

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    Entity porteuse;
                    string pose = PoserLigneDeRepere(tr, db, btr, ptDefaut, txtRes.Value, etiquette,
                                                     CalquesArod.Observations, out porteuse);

                    // Le MARQUAGE : l'annotation porte le handle de son troncon, pour que
                    // COTATION ITV sache etablir la couverture de l'inspection. Sans lui,
                    // il faudrait deviner par proximite geometrique -- ce qui n'est pas un
                    // critere quand deux traces se croisent.
                    string handle = null;
                    if (!troncon.IsNull)
                    {
                        Entity canal = tr.GetObject(troncon, OpenMode.ForRead) as Entity;
                        if (canal != null)
                        {
                            handle = canal.Handle.ToString();
                            AssainissementDraw.Marquer(tr, db, porteuse,
                                AssainissementDraw.XDataAppObservation, handle);
                        }
                    }

                    tr.Commit();
                    ed.WriteMessage($"\n✓ {pose} sur « {CalquesArod.Observations} » · "
                        + etiquette.Replace("\\P", " / "));
                    if (handle != null)
                    {
                        ed.WriteMessage("\n  Marquee sur la canalisation " + handle
                            + " : COTATION ITV comptera ce troncon comme inspecte.");
                    }
                    else
                    {
                        ed.WriteMessage("\n  ⚠ Non marquee, faute de canalisation designee :"
                            + " COTATION ITV ne pourra pas rattacher cette observation a un"
                            + " troncon.");
                    }
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        // ═════════════════════════════════════════════════════════════════════════
        // Saisie
        // ═════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Au clic, ou au métrage le long d'une canalisation sélectionnée.
        /// </summary>
        private static bool DemandePosition(Editor ed, Database db, out Point3d pt,
                                            out ObjectId troncon)
        {
            pt = Point3d.Origin;
            troncon = ObjectId.Null;

            PromptKeywordOptions mode = new PromptKeywordOptions("\nPosition du défaut");
            mode.Keywords.Add("Point");
            mode.Keywords.Add("Metrage");
            mode.Keywords.Default = "Point";
            mode.AllowNone = true;
            PromptResult mr = ed.GetKeywords(mode);
            if (mr.Status != PromptStatus.OK && mr.Status != PromptStatus.None) return false;

            bool parMetrage = mr.Status == PromptStatus.OK
                && string.Equals(mr.StringResult, "Metrage", StringComparison.OrdinalIgnoreCase);

            if (!parMetrage)
            {
                PromptPointResult pr = ed.GetPoint(new PromptPointOptions("\nPoint du défaut"));
                if (pr.Status != PromptStatus.OK) return false;
                pt = pr.Value;

                // Au clic, le tronçon n'est pas connu : il est DEMANDÉ, et Entrée passe.
                // Un relevé rapide reste rapide — une touche —, mais l'annotation peut
                // être marquée, ce qui rend la couverture d'inspection contrôlable.
                troncon = DemandeTroncon(ed, db,
                    "\nCanalisation concernée [Entrée = ne pas marquer]", false);
                return true;
            }

            // Le tronçon est déjà désigné ici : au métrage, le marquage est GRATUIT.
            // Il suffisait de ne plus jeter la sélection.
            ObjectId choisi = DemandeTroncon(ed, db,
                "\nSélectionne la canalisation sur laquelle relever le métrage", true);
            if (choisi.IsNull) return false;
            troncon = choisi;

            List<double> axe = new List<double>();
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                Polyline pl = tr.GetObject(choisi, OpenMode.ForRead) as Polyline;
                if (pl == null) { tr.Commit(); return false; }
                for (int i = 0; i < pl.NumberOfVertices; i++)
                {
                    Point2d p = pl.GetPoint2dAt(i);
                    axe.Add(p.X);
                    axe.Add(p.Y);
                }
                tr.Commit();
            }

            double longueur = DefautRules.LongueurPolyligne(axe);
            if (longueur <= 0)
            {
                ed.WriteMessage("\nCette polyligne n'a pas de longueur exploitable.");
                return false;
            }
            ed.WriteMessage($"\n  Longueur du tracé : {longueur.ToString("0.##", CultureInfo.InvariantCulture)} m");

            PromptDoubleOptions dOpts = new PromptDoubleOptions(
                "\nMétrage depuis l'amont [m]")
            {
                AllowNegative = false,
                AllowNone = false
            };
            PromptDoubleResult dRes = ed.GetDouble(dOpts);
            if (dRes.Status != PromptStatus.OK) return false;

            double x, y;
            bool plafonne;
            if (!DefautRules.PointADistance(axe, dRes.Value, out x, out y, out plafonne))
            {
                ed.WriteMessage("\nMétrage impossible sur ce tracé.");
                return false;
            }
            if (plafonne)
            {
                ed.WriteMessage($"\n  ⚠ Métrage hors du tracé ({longueur.ToString("0.##", CultureInfo.InvariantCulture)} m)"
                    + " : le défaut est posé à l'extrémité.");
            }
            pt = new Point3d(x, y, 0);
            return true;
        }

        /// <summary>
        /// Demande une canalisation, et **vérifie que c'en est une**.
        ///
        /// L'invite d'AutoCAD ne sait filtrer que sur la classe : un mur est une polyligne
        /// comme une canalisation. La seule marque fiable est la **donnée** que
        /// <c>CANALMODIF</c> enregistre, et c'est elle qui est lue. Marquer une annotation
        /// du handle d'un mur serait pire que de ne pas la marquer : la couverture
        /// d'inspection compterait un tronçon qui n'existe pas.
        ///
        /// Quand <paramref name="obligatoire"/> est faux, Entrée rend
        /// <see cref="ObjectId.Null"/> sans rien dire — c'est un refus légitime, pas une
        /// erreur.
        /// </summary>
        private static ObjectId DemandeTroncon(Editor ed, Database db, string invite,
                                               bool obligatoire)
        {
            PromptEntityOptions peo = new PromptEntityOptions(invite);
            peo.SetRejectMessage("\nIl faut une polyligne.");
            peo.AddAllowedClass(typeof(Polyline), false);
            peo.AllowNone = !obligatoire;

            PromptEntityResult per = ed.GetEntity(peo);
            if (per.Status != PromptStatus.OK) return ObjectId.Null;

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                Polyline pl = tr.GetObject(per.ObjectId, OpenMode.ForRead) as Polyline;
                if (pl == null) { tr.Commit(); return ObjectId.Null; }

                PipeType t;
                double diametre;
                string materiau;
                Situation sit;
                double pente;
                bool estCanal = PipeCommands.LireXData(pl, out t, out diametre,
                                                       out materiau, out sit, out pente);
                tr.Commit();

                if (!estCanal)
                {
                    ed.WriteMessage("\n  ⚠ Cette polyligne ne porte pas de donnee de"
                        + " canalisation : CANALMODIF ne l'a pas enregistree. L'annotation"
                        + " ne sera pas marquee.");
                    return obligatoire ? per.ObjectId : ObjectId.Null;
                }
            }
            return per.ObjectId;
        }

        /// <summary>
        /// Les défauts, un par un, jusqu'à Entrée. Le catalogue est celui du vocabulaire
        /// contrôlé ; « Autre » laisse saisir un libellé libre, parce qu'un relevé de
        /// terrain sort parfois de la liste — et le gabarit lui-même en contient
        /// (« colerette fissurée », « dégradation totale du revêtement »).
        /// </summary>
        private static List<string> DemandeDefauts(Editor ed)
        {
            List<string> choisis = new List<string>();

            ed.WriteMessage("\nDéfauts du vocabulaire contrôlé :");
            foreach (Defaut d in DefautRules.Catalogue)
            {
                ed.WriteMessage("\n  " + d.MotCle.PadRight(15) + d.Libelle);
            }

            while (true)
            {
                PromptKeywordOptions opts = new PromptKeywordOptions(
                    choisis.Count == 0
                        ? "\nDéfaut"
                        : $"\nAutre défaut ({choisis.Count} déjà choisi(s), Entrée pour terminer)");
                foreach (Defaut d in DefautRules.Catalogue) opts.Keywords.Add(d.MotCle);
                opts.Keywords.Add("Autre");
                opts.AllowNone = true;

                PromptResult res = ed.GetKeywords(opts);
                if (res.Status == PromptStatus.None) break;
                if (res.Status != PromptStatus.OK) break;

                if (string.Equals(res.StringResult, "Autre", StringComparison.OrdinalIgnoreCase))
                {
                    PromptStringOptions libre = new PromptStringOptions("\nLibellé du défaut: ")
                    {
                        AllowSpaces = true
                    };
                    PromptResult lr = ed.GetString(libre);
                    if (lr.Status == PromptStatus.OK && !string.IsNullOrWhiteSpace(lr.StringResult))
                    {
                        choisis.Add(lr.StringResult.Trim());
                        ed.WriteMessage("\n  + " + lr.StringResult.Trim());
                    }
                    continue;
                }

                string libelle = DefautRules.LibelleDe(res.StringResult);
                if (libelle != null)
                {
                    choisis.Add(libelle);
                    ed.WriteMessage("\n  + " + libelle);
                }
            }
            return choisis;
        }

        /// <summary>
        /// Sévérité 1 à 5 (EN 13508-2), facultative. Elle est SAISIE et non déduite : le
        /// catalogue qui associe une note à chaque défaut vit dans l'app et n'est pas
        /// porté ici, donc la deviner serait inventer une donnée.
        /// </summary>
        private static int DemandeSeverite(Editor ed)
        {
            PromptIntegerOptions opts = new PromptIntegerOptions(
                "\nSévérité 1-5 (EN 13508-2), Entrée pour ne pas la noter")
            {
                LowerLimit = 1,
                UpperLimit = 5,
                AllowNone = true
            };
            PromptIntegerResult res = ed.GetInteger(opts);
            return res.Status == PromptStatus.OK ? res.Value : 0;
        }

        /// <summary>
        /// Famille, facultative. Le vocabulaire contrôlé donne les treize défauts ET les
        /// trois familles, mais **pas la correspondance** entre eux : elle est donc
        /// demandée, jamais déduite.
        /// </summary>
        private static string DemandeFamille(Editor ed)
        {
            PromptKeywordOptions opts = new PromptKeywordOptions(
                "\nFamille, Entrée pour ne pas la noter");
            foreach (Defaut f in DefautRules.Familles) opts.Keywords.Add(f.MotCle);
            opts.AllowNone = true;
            PromptResult res = ed.GetKeywords(opts);
            if (res.Status != PromptStatus.OK) return null;
            return DefautRules.LibelleDe(res.StringResult);
        }

        // ═════════════════════════════════════════════════════════════════════════
        // Dessin
        // ═════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Pose un MULTILEADER — la convention du gabarit. Si l'API refuse (style de
        /// ligne de repère absent du dessin, par exemple), repli sur un MTEXT et un trait
        /// de rappel, et on le DIT : une annotation lisible vaut mieux qu'une commande
        /// qui échoue.
        /// </summary>
        internal static string PoserLigneDeRepere(Transaction tr, Database db, BlockTableRecord btr,
                                                 Point3d ptDefaut, Point3d ptTexte, string etiquette,
                                                 string calque)
        {
            Entity ignoree;
            return PoserLigneDeRepere(tr, db, btr, ptDefaut, ptTexte, etiquette, calque,
                                      out ignoree);
        }

        /// <summary>
        /// La même pose, en rendant l'entité qui PORTE le texte — le multileader, ou le
        /// MTEXT du repli.
        ///
        /// Elle sert à l'appelant qui doit MARQUER son annotation : une cote de profondeur
        /// porte le repère de son ouvrage dans ses XData, pour qu'un second passage sache
        /// laquelle est déjà posée. Sans cela il faudrait relire le texte et en deviner le
        /// repère, ce qui tomberait faux au premier commentaire ajouté à la main.
        /// </summary>
        internal static string PoserLigneDeRepere(Transaction tr, Database db, BlockTableRecord btr,
                                                 Point3d ptDefaut, Point3d ptTexte, string etiquette,
                                                 string calque, out Entity porteuse)
        {
            porteuse = null;
            try
            {
                MText mt = new MText();
                mt.SetDatabaseDefaults();
                mt.TextHeight = DefautRules.HauteurTexte;
                mt.Width = 0.0;
                mt.Contents = etiquette;
                mt.Location = ptTexte;
                mt.Attachment = ptTexte.X >= ptDefaut.X ? AttachmentPoint.MiddleLeft : AttachmentPoint.MiddleRight;

                MLeader ml = new MLeader();
                ml.SetDatabaseDefaults();
                ml.ContentType = ContentType.MTextContent;
                ml.MText = mt;
                ml.TextHeight = DefautRules.HauteurTexte;
                ml.Layer = calque;

                int grappe = ml.AddLeaderLine(ptDefaut);
                ml.AddFirstVertex(grappe, ptDefaut);

                btr.AppendEntity(ml);
                tr.AddNewlyCreatedDBObject(ml, true);
                porteuse = ml;
                return "ligne de repère";
            }
            catch (Autodesk.AutoCAD.Runtime.Exception)
            {
                MText mt = new MText();
                mt.SetDatabaseDefaults();
                mt.Layer = calque;
                mt.TextHeight = DefautRules.HauteurTexte;
                mt.Width = 0.0;
                mt.Contents = etiquette;
                mt.Location = ptTexte;
                mt.Attachment = ptTexte.X >= ptDefaut.X ? AttachmentPoint.MiddleLeft : AttachmentPoint.MiddleRight;
                btr.AppendEntity(mt);
                tr.AddNewlyCreatedDBObject(mt, true);
                porteuse = mt;

                Line trait = new Line(ptDefaut, ptTexte);
                trait.Layer = calque;
                btr.AppendEntity(trait);
                tr.AddNewlyCreatedDBObject(trait, true);

                return "texte + trait de rappel (ligne de repère refusée par le dessin)";
            }
        }

        private static void AssainissementDrawLayer(Transaction tr, Database db, string nom)
        {
            Assainissement.AssainissementDraw.EnsureLayer(tr, db, nom);
        }
    }
}
