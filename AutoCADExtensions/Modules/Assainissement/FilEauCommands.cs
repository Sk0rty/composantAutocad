using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using AutoCADExtensions.Modules;
using AutoCADExtensions.Modules.Batiment;
using AutoCADExtensions.Modules.Canalisations;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// `FILEAU` — cale automatiquement les profondeurs de tout un réseau gravitaire, et les
    /// écrit dans l'attribut `FILEAUREGARD` des étiquettes d'ouvrage.
    ///
    /// L'équivalent de la pente et des cotes de radier de Revit MEP, mais avec la convention
    /// AROD : raccord couronne contre couronne au passage d'un ouvrage (fascicule 70). Tout
    /// le calcul est dans <see cref="FilEauRules"/>, qui est pur et testé ; cette commande
    /// ne fait que reconstituer le réseau depuis le dessin, puis écrire.
    ///
    /// **Le sens d'écoulement vient du tracé** : le premier point d'une canalisation est son
    /// amont, le dernier son aval. C'est déjà la convention de la flèche de sens, qui
    /// s'oriente sur le tracé — il n'y a donc rien de nouveau à apprendre, et un tronçon
    /// tracé à l'envers se voit sur le plan.
    /// </summary>
    public class FilEauCommands
    {
        [CommandMethod("FILEAU")]
        public void CalerFilEau()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            ed.WriteMessage("\n=== Calage automatique du fil d'eau ===");
            ed.WriteMessage("\nConvention : raccord couronne contre couronne (fascicule 70)."
                + "\n  prof_aval = prof_amont + (Ø_aval − Ø_amont)/1000 + L × pente/100");

            double pente = DemandePente(ed);
            if (double.IsNaN(pente)) return;
            double couverture = DemandeCouverture(ed);
            if (double.IsNaN(couverture)) return;

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    // ── 1. les ouvrages : position depuis le symbole, repère depuis ses XData
                    List<string> reperes = new List<string>();
                    List<double> positions = new List<double>();
                    int symbolesSansRepere = 0;

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord espace = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);

                    // Les étiquettes, indexées par leur repère : c'est là qu'on écrira.
                    Dictionary<string, ObjectId> etiquettes =
                        new Dictionary<string, ObjectId>(StringComparer.OrdinalIgnoreCase);

                    foreach (ObjectId id in espace)
                    {
                        BlockReference bref = tr.GetObject(id, OpenMode.ForRead) as BlockReference;
                        if (bref == null) continue;

                        string nomBloc = NomBloc(tr, bref);

                        if (string.Equals(nomBloc, RegardConfig.BlockEtiquette,
                                          StringComparison.OrdinalIgnoreCase))
                        {
                            string nom = LireAttribut(tr, bref, RegardConfig.TagNom);
                            if (!string.IsNullOrWhiteSpace(nom)) etiquettes[nom.Trim()] = id;
                            continue;
                        }

                        string rep = AssainissementDraw.LireRepere(bref);
                        if (rep == null)
                        {
                            if (EstSymboleOuvrage(nomBloc)) symbolesSansRepere++;
                            continue;
                        }
                        reperes.Add(rep);
                        positions.Add(bref.Position.X);
                        positions.Add(bref.Position.Y);
                    }

                    if (reperes.Count == 0)
                    {
                        ed.WriteMessage("\nAucun ouvrage repéré dans le dessin."
                            + (symbolesSansRepere > 0
                                ? $"\n{symbolesSansRepere} symbole(s) d'ouvrage trouvé(s), mais"
                                  + " aucun ne porte son repère : ils ont été posés avant cette"
                                  + " version. Les reposer avec REGARD / GRILLE / SIPHON /"
                                  + " CANIVEAU les rendra calculables."
                                : "\nPose des regards avec REGARD avant de caler le fil d'eau."));
                        tr.Abort();
                        return;
                    }

                    // ── 2. les canalisations : leurs bouts, leur longueur, leur diamètre
                    List<CanalFilEau> canaux = new List<CanalFilEau>();
                    int canauxSansPente = 0;
                    int canauxNonRaccordes = 0;
                    List<string> detailsNonRaccordes = new List<string>();

                    foreach (ObjectId id in espace)
                    {
                        Polyline pl = tr.GetObject(id, OpenMode.ForRead) as Polyline;
                        if (pl == null || pl.NumberOfVertices < 2) continue;

                        PipeType pipeType;
                        double diametre;
                        string materiau;
                        Situation situation;
                        double pentePortion;
                        if (!PipeCommands.LireXData(pl, out pipeType, out diametre,
                                                    out materiau, out situation,
                                                    out pentePortion)) continue;

                        List<double> pts = new List<double>();
                        List<double> bulges = new List<double>();
                        for (int i = 0; i < pl.NumberOfVertices; i++)
                        {
                            Point2d p = pl.GetPoint2dAt(i);
                            pts.Add(p.X);
                            pts.Add(p.Y);
                            if (i < pl.NumberOfVertices - 1) bulges.Add(pl.GetBulgeAt(i));
                        }

                        int iAmont = FilEauRules.OuvrageLePlusProche(
                            positions, pts[0], pts[1], FilEauRules.ToleranceRaccord);
                        int iAval = FilEauRules.OuvrageLePlusProche(
                            positions, pts[pts.Count - 2], pts[pts.Count - 1],
                            FilEauRules.ToleranceRaccord);

                        if (iAmont < 0 || iAval < 0 || iAmont == iAval)
                        {
                            canauxNonRaccordes++;
                            if (detailsNonRaccordes.Count < 6)
                            {
                                detailsNonRaccordes.Add(
                                    CanalisationRules.Etiquette(materiau, diametre)
                                    + (iAmont < 0 && iAval < 0 ? " (aucun bout raccordé)"
                                       : iAmont < 0 ? " (amont non raccordé)"
                                       : iAval < 0 ? " (aval non raccordé)"
                                       : " (les deux bouts sur le même ouvrage)"));
                            }
                            continue;
                        }

                        canaux.Add(new CanalFilEau
                        {
                            Id = CanalisationRules.Etiquette(materiau, diametre),
                            AmontId = reperes[iAmont],
                            AvalId = reperes[iAval],
                            // La longueur DÉVELOPPÉE : un collecteur en courbe est plus long
                            // que sa corde, et la pente creuse sur sa vraie longueur.
                            Longueur = MurArc.LongueurChemin(pts, bulges),
                            // La pente de CETTE portion, lue dans ses XData. NaN quand la
                            // canalisation n'en porte pas : le défaut s'applique alors, et
                            // le compte rendu dit combien de tronçons sont dans ce cas.
                            Pente = pentePortion,
                            DiamAmont = diametre,
                            DiamAval = diametre
                        });
                        if (double.IsNaN(pentePortion)) canauxSansPente++;
                    }

                    if (canaux.Count == 0)
                    {
                        ed.WriteMessage($"\n{reperes.Count} ouvrage(s) repéré(s), mais aucune"
                            + " canalisation ne les relie : rien à propager.");
                        if (canauxNonRaccordes > 0)
                        {
                            ed.WriteMessage($"\n{canauxNonRaccordes} canalisation(s) non"
                                + $" raccordée(s) à moins de {FilEauRules.ToleranceRaccord:0.##} m"
                                + " d'un ouvrage.");
                        }
                        tr.Abort();
                        return;
                    }

                    // ── 3. les profondeurs déjà écrites deviennent des contraintes
                    List<OuvrageFilEau> ouvrages = new List<OuvrageFilEau>();
                    int verrous = 0;
                    for (int i = 0; i < reperes.Count; i++)
                    {
                        double prof = double.NaN;
                        ObjectId etq;
                        if (etiquettes.TryGetValue(reperes[i], out etq))
                        {
                            BlockReference be = tr.GetObject(etq, OpenMode.ForRead) as BlockReference;
                            prof = LireProfondeur(tr, be);
                        }
                        bool verrou = !double.IsNaN(prof);
                        if (verrou) verrous++;
                        ouvrages.Add(new OuvrageFilEau
                        {
                            Id = reperes[i],
                            Profondeur = prof,
                            Verrouille = verrou
                        });
                    }

                    ResultatFilEau res = FilEauRules.Calculer(ouvrages, canaux, couverture, pente);

                    // ── 4. l'écriture
                    int ecrits = 0, sansEtiquette = 0, inchanges = 0;
                    foreach (KeyValuePair<string, Profondeur> kv in res.Profondeurs)
                    {
                        if (kv.Value.Verrouillee) { inchanges++; continue; }

                        ObjectId etq;
                        if (!etiquettes.TryGetValue(kv.Key, out etq)) { sansEtiquette++; continue; }

                        string texte = FilEauRules.Texte(kv.Value.Valeur);
                        if (texte == null) continue;

                        BlockReference be = tr.GetObject(etq, OpenMode.ForWrite) as BlockReference;
                        if (EcrireAttribut(tr, be, RegardConfig.TagFilEau, texte)) ecrits++;
                        else sansEtiquette++;
                    }

                    tr.Commit();

                    // ── 5. le compte rendu, détaillé parce qu'un calcul silencieux
                    //       n'apprend rien sur un réseau qu'on découvre.
                    ed.WriteMessage($"\n✓ {reperes.Count} ouvrage(s) · {canaux.Count}"
                        + $" canalisation(s) · {ecrits} fil(s) d'eau écrit(s)");
                    if (canauxSansPente > 0)
                    {
                        ed.WriteMessage($"\n  {canauxSansPente} canalisation(s) sans pente"
                            + $" enregistrée : le défaut de {pente:0.##} % leur est appliqué"
                            + " (les retracer avec CANALISATION, ou les reprendre avec"
                            + " CANALMODIF, enregistrera leur pente)");
                    }
                    else
                    {
                        ed.WriteMessage("\n  chaque canalisation porte sa propre pente");
                    }
                    if (verrous > 0)
                    {
                        ed.WriteMessage($"\n  {verrous} profondeur(s) déjà écrite(s) :"
                            + " conservée(s) telle(s) quelle(s), et utilisée(s) comme"
                            + " contrainte pour l'aval");
                    }
                    if (inchanges > 0) ed.WriteMessage($"\n  {inchanges} inchangée(s)");
                    if (sansEtiquette > 0)
                    {
                        ed.WriteMessage($"\n  ⚠ {sansEtiquette} ouvrage(s) sans étiquette"
                            + $" « {RegardConfig.BlockEtiquette} » : leur fil d'eau est calculé"
                            + " mais n'a nulle part à s'écrire");
                    }
                    if (symbolesSansRepere > 0)
                    {
                        ed.WriteMessage($"\n  ⚠ {symbolesSansRepere} symbole(s) sans repère"
                            + " (posé(s) avant cette version) : ignoré(s) par le calcul");
                    }
                    if (canauxNonRaccordes > 0)
                    {
                        ed.WriteMessage($"\n  ⚠ {canauxNonRaccordes} canalisation(s) non"
                            + $" raccordée(s) (tolérance {FilEauRules.ToleranceRaccord:0.##} m) :");
                        foreach (string d in detailsNonRaccordes) ed.WriteMessage("\n      " + d);
                    }
                    foreach (string a in res.Avertissements) ed.WriteMessage("\n  ⚠ " + a);

                    // Les profondeurs, listées : c'est le résultat qu'on vient chercher.
                    ed.WriteMessage("\n  ── profondeurs ──");
                    List<string> cles = new List<string>(res.Profondeurs.Keys);
                    cles.Sort(StringComparer.OrdinalIgnoreCase);
                    foreach (string k in cles)
                    {
                        Profondeur p = res.Profondeurs[k];
                        ed.WriteMessage($"\n      {k.PadRight(8)}"
                            + p.Valeur.ToString("0.00", CultureInfo.InvariantCulture) + " m"
                            + (p.Origine == OrigineProfondeur.Verrouillee ? "  (relevé, conservé)"
                               : p.Origine == OrigineProfondeur.Source ? "  (tête de réseau)"
                               : ""));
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
        /// La pente par défaut. Elle n'est pas stockée par canalisation : la demander une
        /// fois pour tout le réseau est la seule chose honnête tant que `CANALISATION` ne
        /// l'enregistre pas — et c'est dit.
        /// </summary>
        private static double DemandePente(Editor ed)
        {
            PromptDoubleOptions opts = new PromptDoubleOptions(
                "\nPente de REPLI, pour les canalisations qui n'en portent pas"
                + " [% descendants]: ")
            {
                DefaultValue = FilEauRules.PenteDefautPourcent,
                UseDefaultValue = true,
                AllowNegative = false
            };
            PromptDoubleResult res = ed.GetDouble(opts);
            if (res.Status != PromptStatus.OK) return double.NaN;
            ed.WriteMessage("\n  (ce n'est qu'un REPLI : chaque canalisation qui porte sa propre"
                + " pente garde la sienne)");
            return res.Value;
        }

        /// <summary>Couverture minimale d'un regard de tête : 0,80 m au fascicule 70.</summary>
        private static double DemandeCouverture(Editor ed)
        {
            PromptDoubleOptions opts = new PromptDoubleOptions(
                "\nCouverture minimale d'un regard de tête [m]: ")
            {
                DefaultValue = FilEauRules.ProfondeurSourceDefaut,
                UseDefaultValue = true,
                AllowNegative = false,
                AllowZero = false
            };
            PromptDoubleResult res = ed.GetDouble(opts);
            return res.Status == PromptStatus.OK ? res.Value : double.NaN;
        }

        /// <summary>Nom du bloc d'une référence, nom effectif pour un bloc dynamique.</summary>
        private static string NomBloc(Transaction tr, BlockReference bref)
        {
            try
            {
                ObjectId id = bref.IsDynamicBlock ? bref.DynamicBlockTableRecord : bref.BlockTableRecord;
                BlockTableRecord btr = tr.GetObject(id, OpenMode.ForRead) as BlockTableRecord;
                return btr == null ? null : btr.Name;
            }
            catch (Autodesk.AutoCAD.Runtime.Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// Vrai si ce nom de bloc est celui d'un ouvrage où une canalisation peut arriver.
        /// Sert seulement à COMPTER les symboles non repérés, pour pouvoir le dire.
        /// </summary>
        private static bool EstSymboleOuvrage(string nomBloc)
        {
            if (string.IsNullOrWhiteSpace(nomBloc)) return false;
            string n = nomBloc.Trim();
            return n.StartsWith(RegardConfig.BlockPrefix, StringComparison.OrdinalIgnoreCase)
                || n.StartsWith(GrilleConfig.BlockPrefix, StringComparison.OrdinalIgnoreCase)
                || string.Equals(n, RegardConfig.BlockGeometrie, StringComparison.OrdinalIgnoreCase)
                || string.Equals(n, GrilleConfig.BlockGeometrie, StringComparison.OrdinalIgnoreCase)
                || string.Equals(n, CaniveauConfig.BlockCaniveau, StringComparison.OrdinalIgnoreCase)
                || string.Equals(n, SiphonConfig.BlockSol, StringComparison.OrdinalIgnoreCase)
                || string.Equals(n, SiphonConfig.BlockTe, StringComparison.OrdinalIgnoreCase);
        }

        private static string LireAttribut(Transaction tr, BlockReference bref, string tag)
        {
            if (bref == null) return null;
            foreach (ObjectId id in bref.AttributeCollection)
            {
                AttributeReference att = tr.GetObject(id, OpenMode.ForRead) as AttributeReference;
                if (att == null) continue;
                if (string.Equals(att.Tag, tag, StringComparison.OrdinalIgnoreCase))
                    return att.TextString;
            }
            return null;
        }

        /// <summary>
        /// Profondeur déjà écrite dans `FILEAUREGARD`, ou NaN. Le gabarit y met « - » quand
        /// elle n'est pas connue, et le format écrit est « Fe : 0.85 » : on retire le
        /// préfixe avant de lire le nombre.
        /// </summary>
        private static double LireProfondeur(Transaction tr, BlockReference bref)
        {
            string v = LireAttribut(tr, bref, RegardConfig.TagFilEau);
            if (string.IsNullOrWhiteSpace(v)) return double.NaN;
            string t = v.Trim();
            if (t == RegardConfig.FilEauInconnu) return double.NaN;

            int deuxPoints = t.LastIndexOf(':');
            if (deuxPoints >= 0) t = t.Substring(deuxPoints + 1);
            t = t.Trim().Replace(',', '.');

            double d;
            if (!double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out d))
                return double.NaN;
            return d;
        }

        private static bool EcrireAttribut(Transaction tr, BlockReference bref,
                                           string tag, string valeur)
        {
            if (bref == null) return false;
            foreach (ObjectId id in bref.AttributeCollection)
            {
                AttributeReference att = tr.GetObject(id, OpenMode.ForWrite) as AttributeReference;
                if (att == null) continue;
                if (!string.Equals(att.Tag, tag, StringComparison.OrdinalIgnoreCase)) continue;
                att.TextString = valeur;
                return true;
            }
            return false;
        }
    }
}
