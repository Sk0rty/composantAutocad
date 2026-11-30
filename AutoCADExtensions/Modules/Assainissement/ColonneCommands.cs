using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// Commande COLONNE : insère un élément de colonne de chute (C00…C04) à la taille
    /// correspondant au diamètre, puis son étiquette « FØ125 » / « EPM\PGØ150 ».
    ///
    /// Toute la DÉCISION (taille du bloc, texte, justification) est dans
    /// <see cref="ColonneRules"/>, sans dépendance AutoCAD ; ce fichier ne fait que
    /// dialoguer et dessiner. Une seule transaction ⇒ un seul Undo.
    /// </summary>
    public class ColonneCommands
    {
        [CommandMethod("COLONNE")]
        public void InsertColonne()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            if (doc == null) return;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            ElementColonne element;
            if (!PromptElement(ed, out element)) return;

            double diametre;
            if (!PromptDiametre(ed, out diametre)) return;

            string materiau;
            if (!PromptMateriau(ed, out materiau)) return;

            bool plein;
            if (!PromptPlein(ed, out plein)) return;

            string effluent;
            if (!PromptEffluent(ed, out effluent)) return;

            int taille = ColonneRules.TailleBloc(diametre);
            string etat = ColonneRules.EtatVisibilite(taille, plein);
            string etiquette = ColonneRules.Etiquette(materiau, diametre, effluent);

            if (ColonneRules.EstPlafonne(diametre))
            {
                ed.WriteMessage("\nØ " + ColonneRules.FormatDiametre(diametre)
                    + " > 150 : le symbole est plafonné au bloc 150, l'étiquette porte le diamètre réel.");
            }

            Point3d centre;
            if (!PromptPointCentral(ed, db, out centre)) return;

            PromptPointOptions txtOpts = new PromptPointOptions("\nPoint de l'étiquette (le côté fixe la justification): ")
            {
                UseBasePoint = true,
                BasePoint = centre,
                UseDashedLine = true
            };
            PromptPointResult txtRes = ed.GetPoint(txtOpts);
            if (txtRes.Status != PromptStatus.OK) return;

            JustifEtiquette justif = ColonneRules.Justification(centre.X, txtRes.Value.X);

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    AssainissementDraw.EnsureLayer(tr, db, ColonneConfig.LayerName);

                    string prefixe = ColonneConfig.BlockPrefix[element];
                    string nomBloc;
                    ObjectId btrId = AssainissementDraw.ResolveBlockByPrefix(tr, db, prefixe, out nomBloc);
                    if (btrId.IsNull)
                    {
                        ed.WriteMessage("\nAucun bloc dont le nom commence par « " + prefixe
                            + " » dans ce dessin. Ouvre le gabarit AROD, ou insère le bloc une première fois.");
                        tr.Abort();
                        return;
                    }

                    BlockTableRecord espace = (BlockTableRecord)tr.GetObject(
                        db.CurrentSpaceId, OpenMode.ForWrite);

                    // ── le symbole ──────────────────────────────────────────────
                    BlockReference bref = new BlockReference(centre, btrId);
                    bref.Layer = ColonneConfig.LayerName;
                    espace.AppendEntity(bref);
                    tr.AddNewlyCreatedDBObject(bref, true);

                    if (!AssainissementDraw.SetVisibiliteState(bref, etat))
                    {
                        ed.WriteMessage("\nÉtat de visibilité « " + etat + " » introuvable dans « "
                            + nomBloc + " » : le bloc est inséré tel quel, à régler à la main.");
                    }

                    // ── l'étiquette ─────────────────────────────────────────────
                    MText mtext = new MText();
                    mtext.SetDatabaseDefaults();
                    mtext.Layer = ColonneConfig.LayerName;
                    mtext.TextHeight = ColonneConfig.TextHeight;
                    mtext.Width = 0.0;                       // largeur automatique
                    mtext.Contents = etiquette;
                    mtext.Attachment = justif == JustifEtiquette.HautGauche
                        ? AttachmentPoint.TopLeft
                        : AttachmentPoint.TopRight;
                    mtext.Location = txtRes.Value;           // après Attachment : c'est lui qui ancre

                    TextStyleTable styles = (TextStyleTable)tr.GetObject(db.TextStyleTableId, OpenMode.ForRead);
                    if (styles.Has(ColonneConfig.TextStyle))
                    {
                        mtext.TextStyleId = styles[ColonneConfig.TextStyle];
                    }

                    espace.AppendEntity(mtext);
                    tr.AddNewlyCreatedDBObject(mtext, true);

                    tr.Commit();

                    ColonneConfig.DernierElement = element;
                    ColonneConfig.DernierDiametre = diametre;
                    ColonneConfig.DernierMateriau = materiau;
                    ColonneConfig.DernierPlein = plein;
                    ColonneConfig.DernierEffluent = effluent;

                    ed.WriteMessage("\n" + nomBloc + " (" + etat + ") + étiquette « "
                        + etiquette.Replace("\\P", " / ") + " » "
                        + (justif == JustifEtiquette.HautGauche ? "calée à gauche." : "calée à droite."));
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage("\nErreur: " + ex.Message);
                }
            }
        }

        // ═════════════════════════════════════════════════════════════════════════
        // Saisie
        // ═════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Le point central du bloc : cliqué, ou **calculé par deux axes décalés** si tu
        /// réponds `O`. Le mot-clé ne remplace pas le clic, il s'ajoute : un relevé où les
        /// murs ne sont pas encore tracés garde le geste direct.
        ///
        /// En cas d'échec du calcul — deux axes parallèles, par exemple — l'invite
        /// revient : l'échec est dit, et rien n'est posé au hasard.
        /// </summary>
        private static bool PromptPointCentral(Editor ed, Database db, out Point3d centre)
        {
            centre = Point3d.Origin;
            while (true)
            {
                PromptPointOptions opts = new PromptPointOptions(
                    "\nPoint d'insertion du bloc [Offset]: ");
                opts.Keywords.Add("Offset");
                PromptPointResult res = ed.GetPoint(opts);

                if (res.Status == PromptStatus.Keyword)
                {
                    Point3d trouve;
                    bool abandon;
                    if (PlacerParDeuxAxes(ed, db, out trouve, out abandon))
                    {
                        centre = trouve;
                        return true;
                    }
                    // Echap abandonne la COMMANDE ; un echec de calcul ramene a l'invite.
                    if (abandon) return false;
                    continue;
                }
                if (res.Status != PromptStatus.OK) return false;
                centre = res.Value;
                return true;
            }
        }

        /// <summary>
        /// **Le placement par deux axes décalés** — demandé à l'essai. Tu désignes deux
        /// objets du dessin (mur, cloison, canalisation), le côté et la distance de
        /// chacun, et le centre tombe à l'intersection des deux parallèles. Le croisement
        /// n'a pas besoin d'exister dans le dessin : les deux supports ne sont pas bornés,
        /// et c'est voulu — voir
        /// <see cref="ColonneOffsetRules.PourquoiLeSupportEtPasLeSegment"/>.
        ///
        /// Toute la géométrie est dans <see cref="ColonneOffsetRules"/>, au banc ; ici on
        /// ne fait que lire le dessin et dialoguer.
        /// </summary>
        private static bool PlacerParDeuxAxes(Editor ed, Database db, out Point3d centre,
                                              out bool abandon)
        {
            centre = Point3d.Origin;
            abandon = false;
            ed.WriteMessage("\n" + ColonneOffsetRules.DeuxAxesPasDeuxPoints());

            SupportDecale a;
            double c1x, c1y;
            if (!DesignerAxe(ed, db, "Premier", out a, out c1x, out c1y, out abandon))
                return false;

            SupportDecale b;
            double c2x, c2y;
            if (!DesignerAxe(ed, db, "Second", out b, out c2x, out c2y, out abandon))
                return false;

            double repX, repY;
            ColonneOffsetRules.RepereDuChoix(c1x, c1y, c2x, c2y, out repX, out repY);

            double x, y;
            int nb;
            if (!ColonneOffsetRules.PointCentral(a, b, repX, repY, out x, out y, out nb))
            {
                ed.WriteMessage("\n  Les deux axes décalés ne se croisent pas : "
                    + (!a.EstCercle && !b.EstCercle
                        ? "ils sont parallèles."
                        : "aucune intersection entre ces deux supports.")
                    + " Rien n'est posé — reprends la désignation, ou clique le point.");
                return false;
            }

            if (nb > 1)
            {
                ed.WriteMessage("\n  " + nb.ToString(CultureInfo.InvariantCulture)
                    + " intersections (un arc en donne deux) : la plus proche du milieu de"
                    + " tes deux clics de côté a été retenue.");
            }

            centre = new Point3d(x, y, 0);

            // Le contrôle, affiché : la distance du point trouvé à chaque support DOIT
            // valoir celle qui a été demandée. Un écart serait une erreur de calcul, et
            // il vaut mieux qu'il se voie que qu'il se taise.
            double ecartA = ColonneOffsetRules.DistanceAuSupport(a, x, y);
            double ecartB = ColonneOffsetRules.DistanceAuSupport(b, x, y);
            ed.WriteMessage("\n  Centre à " + ColonneOffsetRules.Libelle(a)
                + " et à " + ColonneOffsetRules.Libelle(b) + ".");
            if (ecartA > 1e-6 || ecartB > 1e-6)
            {
                ed.WriteMessage("\n  ATTENTION : le point trouvé n'est pas exactement sur"
                    + " les deux parallèles (écarts "
                    + ecartA.ToString("0.######", CultureInfo.InvariantCulture) + " et "
                    + ecartB.ToString("0.######", CultureInfo.InvariantCulture)
                    + " m). À vérifier.");
            }
            return true;
        }

        /// <summary>
        /// Désigne un axe à décaler : l'objet, le côté (au clic), la distance. Le côté se
        /// lit comme partout ailleurs dans l'extension, par
        /// <see cref="OffsetRules.CoteDuPoint"/>, qui prend le segment le plus proche du
        /// clic — ce qui rend le choix du segment aussi naturel que celui du côté.
        ///
        /// La distance se saisit en mètres, avec la même invite qu'`OFFSETAROD` : elle
        /// accepte donc aussi **deux points** pour la mesurer dans le dessin.
        /// </summary>
        private static bool DesignerAxe(Editor ed, Database db, string rang,
                                        out SupportDecale support,
                                        out double clicX, out double clicY,
                                        out bool abandon)
        {
            support = null;
            clicX = 0;
            clicY = 0;
            abandon = false;

            PromptEntityOptions peo = new PromptEntityOptions(
                "\n" + rang + " objet à décaler (mur, cloison ou canalisation): ");
            peo.SetRejectMessage("\n  Désignez une polyligne.");
            peo.AddAllowedClass(typeof(Polyline), false);
            PromptEntityResult per = ed.GetEntity(peo);
            if (per.Status != PromptStatus.OK)
            {
                abandon = per.Status == PromptStatus.Cancel;
                return false;
            }

            PromptPointResult ppr = ed.GetPoint(
                "\n  Côté du décalage : cliquez du côté où est la colonne: ");
            if (ppr.Status != PromptStatus.OK)
            {
                abandon = ppr.Status == PromptStatus.Cancel;
                return false;
            }
            clicX = ppr.Value.X;
            clicY = ppr.Value.Y;

            PromptDistanceOptions pdo = new PromptDistanceOptions(
                "\n  Distance à cet objet [m]")
            {
                DefaultValue = ColonneConfig.DerniereDistanceOffset,
                UseDefaultValue = true,
                AllowNegative = false,
                AllowZero = true
            };
            PromptDoubleResult pdr = ed.GetDistance(pdo);
            if (pdr.Status != PromptStatus.OK)
            {
                abandon = pdr.Status == PromptStatus.Cancel;
                return false;
            }
            double distance = pdr.Value;

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                Polyline pl = tr.GetObject(per.ObjectId, OpenMode.ForRead) as Polyline;
                if (pl == null || pl.NumberOfVertices < 2)
                {
                    ed.WriteMessage("\n  Objet inexploitable.");
                    tr.Abort();
                    return false;
                }

                List<double> axe = new List<double>();
                List<double> bulges = new List<double>();
                for (int i = 0; i < pl.NumberOfVertices; i++)
                {
                    Point2d pt = pl.GetPoint2dAt(i);
                    axe.Add(pt.X);
                    axe.Add(pt.Y);
                    bulges.Add(pl.GetBulgeAt(i));
                }
                tr.Commit();

                CoteDuClic cote = OffsetRules.CoteDuPoint(axe, clicX, clicY);
                if (cote == null)
                {
                    ed.WriteMessage("\n  Aucun segment exploitable sur cet objet.");
                    return false;
                }

                support = ColonneOffsetRules.Support(axe, bulges, cote.SegIndex,
                                                     distance, cote.Cote);
                if (support == null)
                {
                    ed.WriteMessage("\n  Ce segment ne se décale pas de "
                        + distance.ToString("0.###", CultureInfo.InvariantCulture)
                        + " m : segment dégénéré, ou arc dont le rayon est plus petit que"
                        + " le décalage. Reprends.");
                    return false;
                }

                ColonneConfig.DerniereDistanceOffset = distance;
                return true;
            }
        }

        private static bool PromptElement(Editor ed, out ElementColonne element)
        {
            element = ColonneConfig.DernierElement;
            PromptKeywordOptions opts = new PromptKeywordOptions(
                "\nÉlément [COte/Raccord/Depart/COLonne/DAu] <" + Libelle(element) + ">: ");
            opts.Keywords.Add("COte");
            opts.Keywords.Add("Raccord");
            opts.Keywords.Add("Depart");
            opts.Keywords.Add("COLonne");
            opts.Keywords.Add("DAu");
            opts.Keywords.Default = Libelle(element);
            opts.AllowNone = true;

            PromptResult res = ed.GetKeywords(opts);
            if (res.Status == PromptStatus.None) return true;      // valeur mémorisée
            if (res.Status != PromptStatus.OK) return false;

            switch (res.StringResult)
            {
                case "COte": element = ElementColonne.Cote; break;
                case "Raccord": element = ElementColonne.Raccord; break;
                case "Depart": element = ElementColonne.Depart; break;
                case "COLonne": element = ElementColonne.Colonne; break;
                case "DAu": element = ElementColonne.Dau; break;
            }
            return true;
        }

        private static string Libelle(ElementColonne e)
        {
            switch (e)
            {
                case ElementColonne.Cote: return "COte";
                case ElementColonne.Raccord: return "Raccord";
                case ElementColonne.Depart: return "Depart";
                case ElementColonne.Dau: return "DAu";
                default: return "COLonne";
            }
        }

        private static bool PromptDiametre(Editor ed, out double diametre)
        {
            diametre = ColonneConfig.DernierDiametre;
            PromptDoubleOptions opts = new PromptDoubleOptions("\nDiamètre [mm]: ")
            {
                DefaultValue = ColonneConfig.DernierDiametre,
                UseDefaultValue = true,
                AllowNegative = false,
                AllowZero = false
            };
            PromptDoubleResult res = ed.GetDouble(opts);
            if (res.Status != PromptStatus.OK) return false;
            diametre = res.Value;
            return true;
        }

        private static bool PromptMateriau(Editor ed, out string materiau)
        {
            materiau = ColonneConfig.DernierMateriau;
            PromptKeywordOptions opts = new PromptKeywordOptions("\nMatériau: ");
            foreach (string m in ColonneConfig.Materiaux) opts.Keywords.Add(m);
            opts.Keywords.Default = ColonneConfig.DernierMateriau;
            opts.AllowNone = true;

            PromptResult res = ed.GetKeywords(opts);
            if (res.Status == PromptStatus.None) return true;
            if (res.Status != PromptStatus.OK) return false;
            materiau = res.StringResult;
            return true;
        }

        private static bool PromptPlein(Editor ed, out bool plein)
        {
            plein = ColonneConfig.DernierPlein;
            PromptKeywordOptions opts = new PromptKeywordOptions(
                "\nVariante hachurée (P) [Oui/Non] <" + (plein ? "Oui" : "Non") + ">: ", "Oui Non");
            opts.Keywords.Default = plein ? "Oui" : "Non";
            opts.AllowNone = true;

            PromptResult res = ed.GetKeywords(opts);
            if (res.Status == PromptStatus.None) return true;
            if (res.Status != PromptStatus.OK) return false;
            plein = res.StringResult == "Oui";
            return true;
        }

        private static bool PromptEffluent(Editor ed, out string effluent)
        {
            effluent = ColonneConfig.DernierEffluent;
            string defaut = string.IsNullOrEmpty(effluent) ? "Aucun" : effluent;
            PromptKeywordOptions opts = new PromptKeywordOptions(
                "\nEffluent [Aucun/EU/EP/EPM] <" + defaut + ">: ", "Aucun EU EP EPM");
            opts.Keywords.Default = defaut;
            opts.AllowNone = true;

            PromptResult res = ed.GetKeywords(opts);
            if (res.Status == PromptStatus.None) return true;
            if (res.Status != PromptStatus.OK) return false;
            effluent = res.StringResult == "Aucun" ? string.Empty : res.StringResult;
            return true;
        }
    }
}
