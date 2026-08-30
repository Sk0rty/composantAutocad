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

            PromptPointOptions symOpts = new PromptPointOptions("\nPoint d'insertion du bloc: ");
            PromptPointResult symRes = ed.GetPoint(symOpts);
            if (symRes.Status != PromptStatus.OK) return;

            PromptPointOptions txtOpts = new PromptPointOptions("\nPoint de l'étiquette (le côté fixe la justification): ")
            {
                UseBasePoint = true,
                BasePoint = symRes.Value,
                UseDashedLine = true
            };
            PromptPointResult txtRes = ed.GetPoint(txtOpts);
            if (txtRes.Status != PromptStatus.OK) return;

            JustifEtiquette justif = ColonneRules.Justification(symRes.Value.X, txtRes.Value.X);

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    EnsureLayer(tr, db, ColonneConfig.LayerName);

                    string prefixe = ColonneConfig.BlockPrefix[element];
                    string nomBloc;
                    ObjectId btrId = ResolveBlockByPrefix(tr, db, prefixe, out nomBloc);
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
                    BlockReference bref = new BlockReference(symRes.Value, btrId);
                    bref.Layer = ColonneConfig.LayerName;
                    espace.AppendEntity(bref);
                    tr.AddNewlyCreatedDBObject(bref, true);

                    if (!SetVisibiliteState(bref, etat))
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

        // ═════════════════════════════════════════════════════════════════════════
        // Dessin
        // ═════════════════════════════════════════════════════════════════════════

        /// <summary>Crée le calque s'il manque (couleur DuBloc par défaut, comme le gabarit).</summary>
        private static void EnsureLayer(Transaction tr, Database db, string nom)
        {
            LayerTable lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
            if (lt.Has(nom)) return;
            lt.UpgradeOpen();
            LayerTableRecord ltr = new LayerTableRecord { Name = nom };
            lt.Add(ltr);
            tr.AddNewlyCreatedDBObject(ltr, true);
        }

        /// <summary>
        /// Trouve la définition de bloc dont le nom commence par <paramref name="prefixe"/>
        /// (C00, C01…). Les noms exacts varient d'un gabarit à l'autre (C00Cote, C00te…) :
        /// on ne suppose donc rien, on cherche. En cas d'homonymes, le nom le plus court
        /// gagne — c'est le bloc de base, les autres sont des variantes.
        /// </summary>
        private static ObjectId ResolveBlockByPrefix(Transaction tr, Database db, string prefixe, out string nomTrouve)
        {
            nomTrouve = null;
            ObjectId trouve = ObjectId.Null;

            BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
            foreach (ObjectId id in bt)
            {
                BlockTableRecord btr = (BlockTableRecord)tr.GetObject(id, OpenMode.ForRead);
                if (btr.IsAnonymous || btr.IsLayout) continue;

                string nom = btr.Name;
                if (!nom.StartsWith(prefixe, StringComparison.OrdinalIgnoreCase)) continue;

                if (nomTrouve == null || nom.Length < nomTrouve.Length)
                {
                    nomTrouve = nom;
                    trouve = id;
                }
            }
            return trouve;
        }

        /// <summary>
        /// Règle l'état de visibilité d'une référence de bloc dynamique.
        /// La propriété de visibilité n'a pas le même NOM selon la langue de l'AutoCAD
        /// qui a créé le bloc : on la cherche d'abord par nom connu, puis — filet de
        /// sécurité — par ses valeurs autorisées (celle qui propose l'état demandé).
        /// Retourne false si le bloc n'est pas dynamique ou si l'état n'existe pas.
        /// </summary>
        private static bool SetVisibiliteState(BlockReference bref, string etat)
        {
            if (!bref.IsDynamicBlock) return false;

            DynamicBlockReferencePropertyCollection props = bref.DynamicBlockReferencePropertyCollection;
            if (props == null) return false;

            DynamicBlockReferenceProperty parNom = null;
            DynamicBlockReferenceProperty parValeur = null;

            foreach (DynamicBlockReferenceProperty prop in props)
            {
                if (prop.ReadOnly) continue;

                bool nomConnu = false;
                foreach (string candidat in ColonneConfig.VisibilityPropertyNames)
                {
                    if (string.Equals(prop.PropertyName, candidat, StringComparison.OrdinalIgnoreCase))
                    {
                        nomConnu = true;
                        break;
                    }
                }

                bool proposeEtat = false;
                object[] valeurs = prop.GetAllowedValues();
                if (valeurs != null)
                {
                    foreach (object v in valeurs)
                    {
                        if (v != null && string.Equals(Convert.ToString(v, CultureInfo.InvariantCulture),
                                                       etat, StringComparison.OrdinalIgnoreCase))
                        {
                            proposeEtat = true;
                            break;
                        }
                    }
                }

                if (nomConnu && proposeEtat) { parNom = prop; break; }
                if (proposeEtat && parValeur == null) parValeur = prop;
            }

            DynamicBlockReferenceProperty cible = parNom ?? parValeur;
            if (cible == null) return false;

            cible.Value = etat;
            return true;
        }
    }
}
