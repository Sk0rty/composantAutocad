using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using System;
using System.Collections.Generic;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// Ce qui distingue une famille d'ouvrage PONCTUEL d'une autre : des noms, une ou
    /// plusieurs variantes de bloc, et le calque où poser le symbole.
    /// </summary>
    internal sealed class OuvragePonctuelSpec
    {
        /// <summary>« du té de visite », « du siphon » — pour les invites.</summary>
        internal string LibelleGenitif;

        /// <summary>
        /// Variantes proposées, dans l'ordre : libellé court (ce que l'utilisateur tape)
        /// → nom EXACT du bloc du gabarit. « Visite » → « Té de visite ».
        /// </summary>
        internal List<KeyValuePair<string, string>> Variantes;

        /// <summary>Préfixe de repère : « T », « SPH » (vocabulaire contrôlé AROD).</summary>
        internal string PrefixeRepere;

        /// <summary>
        /// Calque du SYMBOLE. Null ⇒ la commande demande le réseau et en déduit le calque
        /// de canalisation (cas du té de visite, qui suit sa canalisation).
        /// </summary>
        internal string CalqueSymbole;

        /// <summary>Dernière variante choisie, pour la proposer à nouveau.</summary>
        internal string DerniereVariante;
    }

    /// <summary>
    /// Pose d'un ouvrage PONCTUEL du gabarit — té de visite, té pied de chute, siphon de
    /// sol, siphon té. Ces blocs sont STATIQUES : aucune propriété dynamique, aucune taille
    /// à choisir, et surtout **aucun texte à l'intérieur** (relevé dans le gabarit :
    /// « Té de visite » = 2 LWPOLYLINE, « Siphon de sol » = 2 CIRCLE + 4 LINE). Notre
    /// étiquette est donc la seule du dessin — contrairement aux blocs dynamiques des
    /// ouvrages carrés, qui embarquent la leur.
    ///
    /// Le geste est plus court que celui d'un regard : variante, repère, point du symbole,
    /// point de l'étiquette. Une seule transaction ⇒ un seul Undo.
    /// </summary>
    internal static class OuvragePonctuel
    {
        internal static void Poser(OuvragePonctuelSpec spec)
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            if (doc == null) return;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            // Quelles variantes ce dessin contient-il vraiment ?
            List<KeyValuePair<string, string>> presentes = new List<KeyValuePair<string, string>>();
            foreach (KeyValuePair<string, string> v in spec.Variantes)
            {
                if (OuvrageCarre.BlocPresent(db, v.Value)) presentes.Add(v);
            }

            if (presentes.Count == 0)
            {
                List<string> noms = new List<string>();
                foreach (KeyValuePair<string, string> v in spec.Variantes) noms.Add("« " + v.Value + " »");
                ed.WriteMessage("\nAucun bloc " + spec.LibelleGenitif + " dans ce dessin ("
                    + string.Join(", ", noms.ToArray())
                    + "). Ouvre le gabarit AROD, ou insère-en un une première fois.");
                return;
            }

            string nomBloc;
            if (!PromptVariante(ed, spec, presentes, out nomBloc)) return;

            string calque = spec.CalqueSymbole;
            if (calque == null && !PromptCalqueReseau(ed, out calque)) return;

            string repere;
            if (!OuvrageCarre.PromptRepere(ed, db, spec.PrefixeRepere, out repere,
                                           calque, EtiquetteConfig.Calque, ColonneConfig.LayerName)) return;

            // Même point d'insertion partagé que REGARD, GRILLE et COLONNE : cliqué, ou
            // calculé par deux axes décalés.
            Point3d centre;
            if (!PlacementDeuxAxes.PromptPoint(
                    ed, db, "\nPoint d'insertion " + spec.LibelleGenitif, out centre)) return;

            PromptPointOptions txtOpts = new PromptPointOptions("\nPoint de l'étiquette: ")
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
                    AssainissementDraw.EnsureLayer(tr, db, calque);
                    AssainissementDraw.EnsureLayer(tr, db, EtiquetteConfig.Calque);

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord espace = (BlockTableRecord)tr.GetObject(
                        db.CurrentSpaceId, OpenMode.ForWrite);

                    if (!bt.Has(nomBloc))
                    {
                        ed.WriteMessage("\n« " + nomBloc + " » a disparu de ce dessin.");
                        tr.Abort();
                        return;
                    }

                    BlockReference bref = new BlockReference(centre, bt[nomBloc]);
                    bref.Layer = calque;
                    espace.AppendEntity(bref);
                    tr.AddNewlyCreatedDBObject(bref, true);
                    // Le repère sur le symbole, comme pour les ouvrages carrés : un siphon
                    // ou un caniveau est un nœud du réseau comme un autre.
                    AssainissementDraw.MarquerRepere(tr, db, bref, repere);

                    MText mtext = new MText();
                    mtext.SetDatabaseDefaults();
                    mtext.Layer = EtiquetteConfig.Calque;
                    mtext.TextHeight = EtiquetteConfig.Hauteur;
                    mtext.Width = 0.0;
                    mtext.Contents = repere;
                    mtext.Attachment = justif == JustifEtiquette.HautGauche
                        ? AttachmentPoint.TopLeft
                        : AttachmentPoint.TopRight;
                    mtext.Location = txtRes.Value;

                    TextStyleTable styles = (TextStyleTable)tr.GetObject(db.TextStyleTableId, OpenMode.ForRead);
                    if (styles.Has(ColonneConfig.TextStyle)) mtext.TextStyleId = styles[ColonneConfig.TextStyle];

                    espace.AppendEntity(mtext);
                    tr.AddNewlyCreatedDBObject(mtext, true);

                    tr.Commit();

                    spec.DerniereVariante = nomBloc;

                    ed.WriteMessage("\n" + nomBloc + " sur « " + calque + " » + étiquette « "
                        + repere + " » (h " + EtiquetteConfig.Hauteur.ToString("0.00",
                            System.Globalization.CultureInfo.InvariantCulture)
                        + " sur « " + EtiquetteConfig.Calque + " »)"
                        + (justif == JustifEtiquette.HautGauche ? ", calée à gauche." : ", calée à droite."));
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
        /// Choix de la variante. Une seule présente ⇒ aucune question : le geste le plus
        /// court reste le meilleur.
        /// </summary>
        private static bool PromptVariante(Editor ed, OuvragePonctuelSpec spec,
                                           List<KeyValuePair<string, string>> presentes, out string nomBloc)
        {
            nomBloc = presentes[0].Value;
            if (presentes.Count == 1) return true;

            // Le mot-clé par défaut est la dernière variante posée dans cette session.
            int defaut = 0;
            for (int i = 0; i < presentes.Count; i++)
            {
                if (string.Equals(presentes[i].Value, spec.DerniereVariante, StringComparison.OrdinalIgnoreCase))
                {
                    defaut = i;
                    break;
                }
            }

            PromptKeywordOptions opts = new PromptKeywordOptions("\nVariante");
            foreach (KeyValuePair<string, string> v in presentes) opts.Keywords.Add(v.Key);
            opts.Keywords.Default = presentes[defaut].Key;
            opts.AllowNone = true;

            PromptResult res = ed.GetKeywords(opts);
            if (res.Status == PromptStatus.None) { nomBloc = presentes[defaut].Value; return true; }
            if (res.Status != PromptStatus.OK) return false;

            foreach (KeyValuePair<string, string> v in presentes)
            {
                if (string.Equals(v.Key, res.StringResult, StringComparison.OrdinalIgnoreCase))
                {
                    nomBloc = v.Value;
                    return true;
                }
            }
            return true;
        }

        /// <summary>
        /// Réseau puis situation → calque de canalisation. Le té de visite ne vit pas sur
        /// le calque des ouvrages : relevé dans le gabarit, il suit la canalisation à
        /// laquelle il appartient (`A520-CANA EU ELEV` sur l'instance réelle de l'extrait).
        /// </summary>
        private static bool PromptCalqueReseau(Editor ed, out string calque)
        {
            calque = null;

            PromptKeywordOptions reseauOpts = new PromptKeywordOptions("\nRéseau");
            reseauOpts.Keywords.Add("EU");
            reseauOpts.Keywords.Add("EP");
            reseauOpts.Keywords.Add("Unitaire");
            reseauOpts.Keywords.Default = "EU";
            reseauOpts.AllowNone = true;
            PromptResult reseau = ed.GetKeywords(reseauOpts);
            if (reseau.Status != PromptStatus.OK && reseau.Status != PromptStatus.None) return false;
            string r = reseau.Status == PromptStatus.None ? "EU" : reseau.StringResult;

            PromptKeywordOptions situOpts = new PromptKeywordOptions("\nSituation");
            situOpts.Keywords.Add("Enterre");
            situOpts.Keywords.Add("Elevation");
            situOpts.Keywords.Default = "Enterre";
            situOpts.AllowNone = true;
            PromptResult situ = ed.GetKeywords(situOpts);
            if (situ.Status != PromptStatus.OK && situ.Status != PromptStatus.None) return false;
            bool enterre = situ.Status == PromptStatus.None
                || string.Equals(situ.StringResult, "Enterre", StringComparison.OrdinalIgnoreCase);

            calque = AssainissementRules.CalqueCanalisation(r, enterre);
            return true;
        }
    }
}
