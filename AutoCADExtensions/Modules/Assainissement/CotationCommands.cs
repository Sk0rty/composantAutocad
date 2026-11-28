using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using AutoCADExtensions.Modules;
using System;
using System.Collections.Generic;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// `COTATION` — coter, dans les deux sens du mot.
    ///
    /// <code>
    /// COTATION [Points/Canalisation/Branche]
    /// </code>
    ///
    /// - `Points` pose une **vraie cote AutoCAD** (`AlignedDimension`) entre deux points,
    ///   sur `A610-COTES OUVRAGES`. Associative : elle se recalcule quand la géométrie
    ///   bouge. `[V]aleur` force le texte, ce qui couvre le mode « schéma » de l'app ;
    /// - `Canalisation` cote une canalisation désignée : sa longueur **développée**, le
    ///   dénivelé de son fil d'eau et sa pente réelle ;
    /// - `Branche` cote le chemin entre deux ouvrages, par le réseau.
    ///
    /// Les deux derniers posent le triplet de `arod-cotation.js` —
    /// `L = 12.50 m   dH = -0.45 m   p = 2.0 %` — qu'AutoCAD ne sait pas produire, parce
    /// que c'est une mesure de métier et non une mesure géométrique.
    /// </summary>
    public class CotationCommands
    {
        [CommandMethod("COTATION")]
        public void Coter()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            PromptKeywordOptions pko = new PromptKeywordOptions(
                "\nCoter [Points/Canalisation/Branche] <Points>: ");
            pko.Keywords.Add("Points");
            pko.Keywords.Add("Canalisation");
            pko.Keywords.Add("Branche");
            pko.Keywords.Default = "Points";
            pko.AllowNone = true;

            PromptResult pr = ed.GetKeywords(pko);
            if (pr.Status != PromptStatus.OK && pr.Status != PromptStatus.None) return;
            string mode = pr.Status == PromptStatus.None ? "Points" : pr.StringResult;

            if (mode == "Points") CoterPoints(doc, db, ed);
            else if (mode == "Canalisation") CoterCanalisation(doc, db, ed);
            else CoterBranche(doc, db, ed);
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  Points : une vraie cote AutoCAD
        // ─────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Une `AlignedDimension` — et non un trait plus un texte.
        ///
        /// C'est le point de la décision : l'app dessine ses cotes à la main parce qu'un
        /// canevas SVG n'a rien d'autre. AutoCAD a un objet de cote **associatif**, qui se
        /// recalcule quand les points bougent. Un trait et un texte dessinés à la main
        /// mentiraient dès le premier déplacement, et une cote qui ment est pire qu'une
        /// cote absente.
        ///
        /// Le style de cote est celui **courant dans le dessin** (`db.Dimstyle`) : celui du
        /// gabarit quand on travaille dedans. En inventer un serait imposer une hauteur de
        /// texte et un format de flèche que la charte n'a jamais déclarés.
        /// </summary>
        private static void CoterPoints(Document doc, Database db, Editor ed)
        {
            PromptPointResult p1 = ed.GetPoint("\nPremier point de la cote");
            if (p1.Status != PromptStatus.OK) return;

            PromptPointOptions po2 = new PromptPointOptions("\nSecond point")
            {
                BasePoint = p1.Value,
                UseBasePoint = true,
                UseDashedLine = true
            };
            PromptPointResult p2 = ed.GetPoint(po2);
            if (p2.Status != PromptStatus.OK) return;

            double d = p1.Value.DistanceTo(p2.Value);
            if (d < 1e-9)
            {
                ed.WriteMessage("\nLes deux points sont confondus : il n'y a rien à coter.");
                return;
            }

            PromptPointOptions po3 = new PromptPointOptions(
                "\nPosition de la ligne de cote")
            {
                BasePoint = p2.Value,
                UseBasePoint = true,
                UseDashedLine = true
            };
            PromptPointResult p3 = ed.GetPoint(po3);
            if (p3.Status != PromptStatus.OK) return;

            // Mode « schéma » de l'app : un texte imposé, pour un plan schématique dont la
            // géométrie n'est pas à l'échelle. Entrée laisse AutoCAD mesurer.
            PromptStringOptions pso = new PromptStringOptions(
                $"\nTexte de la cote, Entrée = mesure ({CotationRules.Portee2D(d)}): ")
            { AllowSpaces = true };
            PromptResult rt = ed.GetString(pso);
            if (rt.Status != PromptStatus.OK) return;
            string texte = (rt.StringResult ?? string.Empty).Trim();

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    CreerCalqueCotes(tr, db);

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    AlignedDimension dim = new AlignedDimension(
                        p1.Value, p2.Value, p3.Value, texte, db.Dimstyle);
                    dim.SetDatabaseDefaults();
                    dim.Layer = CalquesArod.CotesOuvrages;
                    dim.DimensionStyle = db.Dimstyle;

                    btr.AppendEntity(dim);
                    tr.AddNewlyCreatedDBObject(dim, true);
                    tr.Commit();

                    ed.WriteMessage($"\n✓ Cote de {CotationRules.Portee2D(d)} sur"
                        + $" « {CalquesArod.CotesOuvrages} »"
                        + (texte.Length > 0 ? $" · texte imposé « {texte} »"
                                            : " · mesure associative"));
                    if (texte.Length > 0)
                    {
                        ed.WriteMessage("\n  Le texte imposé ne suivra PAS la géométrie :"
                            + " c'est le mode « schéma », pour un plan qui n'est pas à"
                            + " l'échelle.");
                    }
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  Canalisation : le triplet sur un tronçon
        // ─────────────────────────────────────────────────────────────────────────

        private static void CoterCanalisation(Document doc, Database db, Editor ed)
        {
            PromptEntityOptions peo = new PromptEntityOptions(
                "\nCanalisation à coter");
            peo.SetRejectMessage("\nCe doit être une canalisation de l'extension.");
            peo.AddAllowedClass(typeof(Polyline), true);
            PromptEntityResult per = ed.GetEntity(peo);
            if (per.Status != PromptStatus.OK) return;

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    int idx = res.CanauxIds.IndexOf(per.ObjectId);
                    if (idx < 0)
                    {
                        tr.Abort();
                        ed.WriteMessage("\nCette polyligne n'est pas une canalisation"
                            + " raccordée à deux ouvrages repérés.");
                        ed.WriteMessage("\n  Sans ses deux bouts, il n'y a pas de fil d'eau"
                            + " à coter — COTATION Points donne sa longueur à vol d'oiseau,"
                            + " et REGARD repère ses extrémités.");
                        return;
                    }

                    CanalFilEau canal = res.Canaux[idx];
                    int verrous;
                    List<OuvrageFilEau> ouvrages = res.Ouvrages(tr, out verrous);
                    double profAmont = Profondeur(ouvrages, canal.AmontId);
                    double profAval = Profondeur(ouvrages, canal.AvalId);

                    MetriquesCotation m = CotationRules.AuDeveloppe(
                        canal.Longueur, profAmont, profAval);
                    if (m == null)
                    {
                        tr.Abort();
                        ed.WriteMessage("\nCanalisation incotable (longueur inexploitable).");
                        return;
                    }

                    string etiquette = $"{canal.AmontId} - {canal.AvalId}\\P"
                                     + CotationRules.Format(m, true);

                    if (!Poser(tr, db, ed, etiquette, out string pose)) { tr.Abort(); return; }
                    tr.Commit();

                    ed.WriteMessage($"\n✓ {canal.AmontId} - {canal.AvalId} · {pose} sur"
                        + $" « {CalquesArod.CotesOuvrages} »");
                    ed.WriteMessage("\n  " + CotationRules.Format(m, true));
                    Commentaire(ed, m, profAmont, profAval, canal.AmontId, canal.AvalId);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  Branche : le triplet le long du réseau
        // ─────────────────────────────────────────────────────────────────────────

        private static void CoterBranche(Document doc, Database db, Editor ed)
        {
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (res.Reperes.Count < 2)
                    {
                        tr.Abort();
                        ed.WriteMessage("\nIl faut au moins deux ouvrages repérés.");
                        FilEauCommands.Avertit(ed, res);
                        return;
                    }

                    string amont, aval;
                    if (!DemandeOuvrage(ed, res, "Ouvrage de DÉPART", out amont)
                        || !DemandeOuvrage(ed, res, "Ouvrage d'ARRIVÉE", out aval))
                    { tr.Abort(); return; }

                    if (string.Equals(amont, aval, StringComparison.OrdinalIgnoreCase))
                    {
                        tr.Abort();
                        ed.WriteMessage("\nLe même ouvrage aux deux bouts : rien à coter.");
                        return;
                    }

                    int verrous;
                    List<OuvrageFilEau> ouvrages = res.Ouvrages(tr, out verrous);

                    // Le MÊME cheminement que COUPE : une cote qui suivrait un autre
                    // chemin que le profil du même réseau serait une contradiction.
                    List<FilEauRules.Etape> chemin = FilEauRules.CheminEntre(
                        ouvrages, res.Canaux, amont, aval);
                    if (chemin == null || chemin.Count == 0)
                    {
                        tr.Abort();
                        ed.WriteMessage($"\nAucun chemin de {amont} à {aval} en suivant le"
                            + " sens des canalisations.");
                        ed.WriteMessage("\n  Sur un réseau bien tracé deux ouvrages d'une"
                            + " même branche sont joignables : c'est un sens de tracé à"
                            + " revoir, ou les deux bouts à inverser.");
                        return;
                    }

                    double longueur = 0;
                    int tronconsSansLongueur = 0;
                    foreach (FilEauRules.Etape e in chemin)
                    {
                        if (e.Vers == null) continue;
                        if (double.IsNaN(e.Vers.Longueur)) { tronconsSansLongueur++; continue; }
                        longueur += e.Vers.Longueur;
                    }

                    double profAmont = Profondeur(ouvrages, amont);
                    double profAval = Profondeur(ouvrages, aval);

                    MetriquesCotation m = CotationRules.AuDeveloppe(longueur, profAmont, profAval);
                    if (m == null)
                    {
                        tr.Abort();
                        ed.WriteMessage("\nBranche incotable.");
                        return;
                    }

                    int nbTroncons = 0;
                    foreach (FilEauRules.Etape e in chemin) if (e.Vers != null) nbTroncons++;

                    string etiquette = $"{amont} - {aval}  ({nbTroncons} troncon"
                                     + (nbTroncons > 1 ? "s)" : ")") + "\\P"
                                     + CotationRules.Format(m, true);

                    if (!Poser(tr, db, ed, etiquette, out string pose)) { tr.Abort(); return; }
                    tr.Commit();

                    ed.WriteMessage($"\n✓ {amont} - {aval} · {nbTroncons} tronçon(s) ·"
                        + $" {pose} sur « {CalquesArod.CotesOuvrages} »");
                    ed.WriteMessage("\n  " + CotationRules.Format(m, true));
                    if (tronconsSansLongueur > 0)
                    {
                        ed.WriteMessage($"\n  ⚠ {tronconsSansLongueur} tronçon(s) sans"
                            + " longueur exploitable : la portée est SOUS-ESTIMÉE, donc la"
                            + " pente SURESTIMÉE.");
                    }
                    Commentaire(ed, m, profAmont, profAval, amont, aval);
                    FilEauCommands.Avertit(ed, res);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  Commun
        // ─────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Dit ce que la mesure signifie, quand elle signifie quelque chose d'anormal. Une
        /// cote qui se contente d'afficher trois nombres laisse passer un fil d'eau qui
        /// remonte ; la commande le nomme.
        /// </summary>
        private static void Commentaire(Editor ed, MetriquesCotation m,
                                        double profAmont, double profAval,
                                        string amont, string aval)
        {
            if (double.IsNaN(profAmont) || double.IsNaN(profAval))
            {
                ed.WriteMessage("\n  ⚠ Profondeur manquante à "
                    + (double.IsNaN(profAmont) ? amont : "")
                    + (double.IsNaN(profAmont) && double.IsNaN(profAval) ? " et " : "")
                    + (double.IsNaN(profAval) ? aval : "")
                    + " : pas de dénivelé ni de pente. Lance FILEAU pour les caler.");
                return;
            }
            if (double.IsNaN(m.PentePct)) return;
            if (m.PentePct < -1e-9)
            {
                ed.WriteMessage("\n  ⚠ Le fil d'eau REMONTE de " + amont + " vers " + aval
                    + " : c'est la pente qui est en cause, pas la cote.");
            }
            else if (Math.Abs(m.PentePct) < 1e-9)
            {
                ed.WriteMessage("\n  ⚠ Pente nulle : l'écoulement ne se fait pas.");
            }
        }

        private static double Profondeur(List<OuvrageFilEau> ouvrages, string repere)
        {
            foreach (OuvrageFilEau o in ouvrages)
            {
                if (string.Equals(o.Id, repere, StringComparison.OrdinalIgnoreCase))
                    return o.Profondeur;
            }
            return double.NaN;
        }

        /// <summary>
        /// Pose l'étiquette en ligne de repère, par le MÊME code que `DEFAUT` et que les
        /// changements de section — trois façons d'écrire une annotation finiraient par
        /// différer.
        /// </summary>
        private static bool Poser(Transaction tr, Database db, Editor ed,
                                  string etiquette, out string pose)
        {
            pose = null;
            PromptPointResult ptCote = ed.GetPoint("\nPoint à coter (sur l'ouvrage)");
            if (ptCote.Status != PromptStatus.OK) return false;

            PromptPointOptions po = new PromptPointOptions("\nPosition du texte")
            {
                BasePoint = ptCote.Value,
                UseBasePoint = true,
                UseDashedLine = true
            };
            PromptPointResult ptTexte = ed.GetPoint(po);
            if (ptTexte.Status != PromptStatus.OK) return false;

            CreerCalqueCotes(tr, db);

            BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
            BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

            pose = DefautCommands.PoserLigneDeRepere(tr, db, btr, ptCote.Value,
                ptTexte.Value, etiquette, CalquesArod.CotesOuvrages);
            return true;
        }

        /// <summary>
        /// Crée `A610-COTES OUVRAGES` s'il manque, avec la couleur que le design system
        /// déclare (ACI 5). C'est le seul calque de l'extension absent du gabarit, et la
        /// raison est documentée sur <see cref="CalquesArod.CotesOuvrages"/>.
        /// </summary>
        private static void CreerCalqueCotes(Transaction tr, Database db)
        {
            LayerTable lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
            if (lt.Has(CalquesArod.CotesOuvrages)) return;

            lt.UpgradeOpen();
            LayerTableRecord ltr = new LayerTableRecord();
            ltr.Name = CalquesArod.CotesOuvrages;
            ltr.Color = Autodesk.AutoCAD.Colors.Color.FromColorIndex(
                Autodesk.AutoCAD.Colors.ColorMethod.ByAci, CalquesArod.CotesOuvragesAci);
            lt.Add(ltr);
            tr.AddNewlyCreatedDBObject(ltr, true);
        }

        /// <summary>
        /// Demande un repère d'ouvrage, en listant ceux du plan. La même invite que
        /// `COUPE` : un repère se tape, il ne se devine pas.
        /// </summary>
        private static bool DemandeOuvrage(Editor ed, Reseau res, string quoi,
                                           out string repere)
        {
            repere = null;
            ed.WriteMessage($"\n{res.Reperes.Count} ouvrage(s) : "
                + string.Join(", ", res.Reperes.ToArray()));
            PromptStringOptions pso = new PromptStringOptions($"\n{quoi}: ")
            { AllowSpaces = false };
            PromptResult pr = ed.GetString(pso);
            if (pr.Status != PromptStatus.OK) return false;

            string t = (pr.StringResult ?? string.Empty).Trim();
            foreach (string r in res.Reperes)
            {
                if (string.Equals(r, t, StringComparison.OrdinalIgnoreCase))
                {
                    repere = r;
                    return true;
                }
            }
            ed.WriteMessage($"\n« {t} » n'est pas un ouvrage de ce plan.");
            return false;
        }
    }
}
