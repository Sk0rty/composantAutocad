using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Runtime;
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
    /// le calcul est dans <see cref="FilEauRules"/>, qui est pur et testé ; la reconstitution
    /// du réseau est dans <see cref="ReseauLecture"/>, partagée avec `COUPE`.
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

            double penteRepli = DemandePenteRepli(ed);
            if (double.IsNaN(penteRepli)) return;
            double couverture = DemandeCouverture(ed);
            if (double.IsNaN(couverture)) return;

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);

                    if (!Annonce(ed, res)) { tr.Abort(); return; }

                    int verrous;
                    List<OuvrageFilEau> ouvrages = res.Ouvrages(tr, out verrous);
                    ResultatFilEau calcul = FilEauRules.Calculer(
                        ouvrages, res.Canaux, couverture, penteRepli);

                    int ecrits = 0, sansEtiquette = 0, inchanges = 0;
                    foreach (KeyValuePair<string, Profondeur> kv in calcul.Profondeurs)
                    {
                        if (kv.Value.Verrouillee) { inchanges++; continue; }

                        ObjectId etq;
                        if (!res.Etiquettes.TryGetValue(kv.Key, out etq)) { sansEtiquette++; continue; }

                        string texte = FilEauRules.Texte(kv.Value.Valeur);
                        if (texte == null) continue;

                        BlockReference be = tr.GetObject(etq, OpenMode.ForWrite) as BlockReference;
                        if (ReseauLecture.EcrireAttribut(tr, be, RegardConfig.TagFilEau, texte)) ecrits++;
                        else sansEtiquette++;
                    }

                    tr.Commit();

                    ed.WriteMessage($"\n✓ {res.Reperes.Count} ouvrage(s) · {res.Canaux.Count}"
                        + $" canalisation(s) · {ecrits} fil(s) d'eau écrit(s)");
                    if (res.CanauxSansPente > 0)
                    {
                        ed.WriteMessage($"\n  {res.CanauxSansPente} canalisation(s) sans pente"
                            + $" enregistrée : le repli de {penteRepli:0.##} % leur est appliqué"
                            + " (les reprendre avec CANALMODIF enregistrera leur pente)");
                    }
                    else
                    {
                        ed.WriteMessage("\n  chaque canalisation porte sa propre pente");
                    }
                    if (verrous > 0)
                    {
                        ed.WriteMessage($"\n  {verrous} profondeur(s) déjà écrite(s) :"
                            + " conservée(s), et utilisée(s) comme contrainte pour l'aval");
                    }
                    if (inchanges > 0) ed.WriteMessage($"\n  {inchanges} inchangée(s)");
                    if (sansEtiquette > 0)
                    {
                        ed.WriteMessage($"\n  ⚠ {sansEtiquette} ouvrage(s) sans étiquette"
                            + $" « {RegardConfig.BlockEtiquette} » : leur fil d'eau est calculé"
                            + " mais n'a nulle part à s'écrire");
                    }
                    Avertit(ed, res);
                    foreach (string a in calcul.Avertissements) ed.WriteMessage("\n  ⚠ " + a);

                    ed.WriteMessage("\n  ── profondeurs ──");
                    List<string> cles = new List<string>(calcul.Profondeurs.Keys);
                    cles.Sort(StringComparer.OrdinalIgnoreCase);
                    foreach (string k in cles)
                    {
                        Profondeur p = calcul.Profondeurs[k];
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
        /// Dit ce que la lecture a trouvé, et rend faux quand il n'y a rien à faire —
        /// en expliquant pourquoi, parce qu'un « rien trouvé » muet n'apprend rien.
        /// Partagé avec `COUPE`.
        /// </summary>
        internal static bool Annonce(Editor ed, Reseau res)
        {
            if (res.Reperes.Count == 0)
            {
                ed.WriteMessage("\nAucun ouvrage repéré dans le dessin."
                    + (res.SymbolesSansRepere > 0
                        ? $"\n{res.SymbolesSansRepere} symbole(s) d'ouvrage trouvé(s), mais aucun"
                          + " ne porte son repère : ils ont été posés avant cette version."
                          + " Les reposer avec REGARD / GRILLE / SIPHON / CANIVEAU les rendra"
                          + " exploitables."
                        : "\nPose des regards avec REGARD d'abord."));
                return false;
            }
            if (res.Canaux.Count == 0)
            {
                ed.WriteMessage($"\n{res.Reperes.Count} ouvrage(s) repéré(s), mais aucune"
                    + " canalisation ne les relie.");
                Avertit(ed, res);
                return false;
            }
            return true;
        }

        /// <summary>Les réserves de la lecture, dites en clair. Partagé avec `COUPE`.</summary>
        internal static void Avertit(Editor ed, Reseau res)
        {
            if (res.SymbolesSansRepere > 0)
            {
                ed.WriteMessage($"\n  ⚠ {res.SymbolesSansRepere} symbole(s) sans repère"
                    + " (posé(s) avant cette version) : ignoré(s)");
            }
            if (res.CanauxNonRaccordes > 0)
            {
                ed.WriteMessage($"\n  ⚠ {res.CanauxNonRaccordes} canalisation(s) non raccordée(s)"
                    + $" (tolérance {FilEauRules.ToleranceRaccord:0.##} m) :");
                foreach (string d in res.DetailsNonRaccordes) ed.WriteMessage("\n      " + d);
            }
        }

        /// <summary>
        /// La pente de REPLI : elle ne sert qu'aux canalisations qui n'enregistrent pas la
        /// leur. Celles qui la portent gardent la leur.
        /// </summary>
        private static double DemandePenteRepli(Editor ed)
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
            return res.Status == PromptStatus.OK ? res.Value : double.NaN;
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
    }
}
