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

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// `COUPE` — dessine le **profil en long** d'une branche de réseau, la représentation
    /// classique du métier :
    ///
    /// <code>
    ///   sol  ────●─────────────────●──────────  +0.00 m
    ///            │                 │
    ///            │ -2.50 m         │ -2.10 m
    ///            ●─────────────────●            (fil d'eau)
    ///           R1                R2
    /// </code>
    ///
    /// C'est l'équivalent d'une coupe Revit, et c'est ce qui rend lisible le travail de
    /// `FILEAU` : une profondeur écrite dans un attribut se vérifie mal, un fil d'eau qui
    /// remonte se voit du premier coup d'œil.
    ///
    /// Toute la mise en page est dans <see cref="CoupeRules"/>, pur et testé ; le réseau
    /// vient de <see cref="ReseauLecture"/>, la même que `FILEAU` — un profil qui
    /// contredirait les profondeurs du plan serait pire que pas de profil.
    /// </summary>
    public class CoupeCommands
    {
        /// <summary>Hauteur des textes du profil : celle des observations du gabarit.</summary>
        private const double HauteurTexte = 0.12;

        [CommandMethod("COUPE")]
        public void DessinerCoupe()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            ed.WriteMessage("\n=== Profil en long d'une branche ===");

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    // Les deux bouts de la branche à profiler : on les DÉSIGNE sur le plan,
                    // ce qui est le geste naturel — « profil de R1 à R5 ».
                    string amont, aval;
                    if (!DemandeOuvrage(ed, res, "amont (tête du profil)", out amont)) { tr.Abort(); return; }
                    if (!DemandeOuvrage(ed, res, "aval (pied du profil)", out aval)) { tr.Abort(); return; }

                    int verrous;
                    List<OuvrageFilEau> ouvrages = res.Ouvrages(tr, out verrous);

                    List<FilEauRules.Etape> chemin = FilEauRules.CheminEntre(
                        ouvrages, res.Canaux, amont, aval);
                    if (chemin == null)
                    {
                        ed.WriteMessage($"\nAucun chemin de « {amont} » vers « {aval} » en suivant"
                            + " le sens des canalisations."
                            + "\nSur un réseau bien tracé, deux ouvrages d'une même branche sont"
                            + " toujours joignables : vérifie le sens des tracés (il va du"
                            + " premier point vers le dernier), ou inverse les deux bouts.");
                        tr.Abort();
                        return;
                    }
                    if (chemin.Count < 2)
                    {
                        ed.WriteMessage("\nUn profil demande au moins deux ouvrages.");
                        tr.Abort();
                        return;
                    }

                    // Les profondeurs : celles déjà écrites, complétées par le calcul. Le
                    // profil montre donc exactement ce que FILEAU a calé.
                    ResultatFilEau calcul = FilEauRules.Calculer(ouvrages, res.Canaux);

                    List<PointCoupe> pts = new List<PointCoupe>();
                    List<SegmentCoupe> segs = new List<SegmentCoupe>();
                    int sansProfondeur = 0;
                    foreach (FilEauRules.Etape e in chemin)
                    {
                        Profondeur p;
                        double prof = calcul.Profondeurs.TryGetValue(e.OuvrageId, out p)
                                      ? p.Valeur : double.NaN;
                        if (double.IsNaN(prof)) sansProfondeur++;
                        pts.Add(new PointCoupe
                        {
                            Repere = e.OuvrageId,
                            Profondeur = prof,
                            LimiteProp = CoupeRules.EstLimiteProp(null, e.OuvrageId)
                        });
                        if (e.Vers != null)
                        {
                            segs.Add(new SegmentCoupe
                            {
                                Etiquette = e.Vers.Id,
                                Longueur = e.Vers.Longueur
                            });
                        }
                    }

                    Coupe coupe = CoupeRules.Construire(pts, segs);
                    if (coupe == null)
                    {
                        ed.WriteMessage("\nProfil inexploitable.");
                        tr.Abort();
                        return;
                    }

                    double exageration = DemandeExageration(ed);
                    if (double.IsNaN(exageration)) { tr.Abort(); return; }

                    ed.WriteMessage($"\nBranche de {coupe.Points.Count} ouvrage(s) ·"
                        + $" {coupe.Longueur:0.##} m · profondeur maximale"
                        + $" {coupe.ProfondeurMax:0.##} m");

                    // Les étages du dessin : le profil s'y rapporte quand il y en a.
                    List<Etage> etages = EtageStore.Lire(tr, db);
                    double altitudeRef = double.NaN;
                    if (etages.Count > 0)
                    {
                        Etage choisi = DemandeEtageReference(ed, etages);
                        if (choisi != null) altitudeRef = choisi.AltitudeNGF;
                    }

                    PromptPointOptions ppo = new PromptPointOptions(
                        "\nPoint d'insertion du profil (coin bas gauche)");
                    PromptPointResult ppr = ed.GetPoint(ppo);
                    if (ppr.Status != PromptStatus.OK) { tr.Abort(); return; }

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord espace = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    string calque = CalquesArod.Legende;
                    CreerCalque(tr, db, calque);

                    int entites = Dessiner(tr, espace, coupe, ppr.Value, exageration, calque,
                                           etages, altitudeRef);

                    tr.Commit();

                    ed.WriteMessage($"\n✓ Profil en long · {entites} entité(s) sur « {calque} »"
                        + $" · exagération verticale ×{exageration:0.##}");
                    if (!double.IsNaN(altitudeRef))
                    {
                        int cotes = 0;
                        foreach (Etage e in etages) if (!double.IsNaN(e.AltitudeNGF)) cotes++;
                        ed.WriteMessage($"\n  Sol à l'altitude {altitudeRef:0.00} · {cotes}"
                            + $" niveau(x) coté(s) sur {etages.Count}");
                    }
                    ed.WriteMessage("\n  ── fil d'eau ──");
                    for (int i = 0; i < coupe.Points.Count; i++)
                    {
                        PointCoupe p = coupe.Points[i];
                        ed.WriteMessage($"\n      {p.Repere.PadRight(8)}"
                            + $"{p.Chainage,7:0.##} m   "
                            + (double.IsNaN(p.Profondeur) ? "profondeur inconnue"
                               : CoupeRules.CoteProfondeur(p.Profondeur) ?? "au niveau du sol")
                            + (p.LimiteProp ? "   (limite de propriété)" : ""));
                    }
                    for (int i = 0; i < coupe.Segments.Count; i++)
                    {
                        SegmentCoupe sg = coupe.Segments[i];
                        if (double.IsNaN(sg.PenteReelle)) continue;
                        // La pente REELLEMENT obtenue : un fil d'eau qui remonte se voit ici
                        // comme sur le dessin.
                        ed.WriteMessage($"\n      {sg.Etiquette} : {sg.Longueur:0.##} m à"
                            + $" {sg.PenteReelle:0.##} %"
                            + (sg.PenteReelle < -1e-9 ? "  ⚠ le fil d'eau REMONTE" : ""));
                    }
                    if (sansProfondeur > 0)
                    {
                        ed.WriteMessage($"\n  ⚠ {sansProfondeur} ouvrage(s) sans profondeur :"
                            + " dessiné(s) au niveau du sol. Lance FILEAU pour les caler.");
                    }
                    FilEauCommands.Avertit(ed, res);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Dessine le profil. Rend le nombre d'entités posées.
        ///
        /// Le repère du dessin : X = le métrage, Y = la profondeur vers le bas, multipliée
        /// par l'exagération. L'origine est le point d'insertion, au niveau du SOL.
        /// </summary>
        private static int Dessiner(Transaction tr, BlockTableRecord espace, Coupe coupe,
                                    Point3d origine, double exageration, string calque,
                                    IList<Etage> etages, double altitudeRef)
        {
            int n = 0;
            double X(double chainage) { return origine.X + chainage; }
            double Y(double profondeur) { return origine.Y - profondeur * exageration; }

            // ── les niveaux déclarés (ETAGE), en référence
            //
            // Un niveau à +3 m au-dessus de la référence monte de 3 × exagération : la
            // même échelle verticale que les profondeurs, sinon les deux ne se
            // compareraient pas. Celui qui EST la référence n'a pas sa ligne à lui : c'est
            // la ligne de sol, qui porte son nom.
            string nomRef = null;
            if (etages != null && !double.IsNaN(altitudeRef))
            {
                foreach (Etage e in etages)
                {
                    string lib = EtageRules.LibelleCoupe(e, altitudeRef);
                    if (lib == null) continue;
                    double d = e.AltitudeNGF - altitudeRef;
                    if (Math.Abs(d) < 1e-9)
                    {
                        nomRef = string.IsNullOrWhiteSpace(e.Nom) ? null : e.Nom.Trim();
                        continue;
                    }
                    double y = origine.Y + d * exageration;
                    n += LigneNiveau(tr, espace, calque, X(0), y, X(coupe.Longueur), y,
                                     coupe.Longueur);
                    n += Texte(tr, espace, calque, lib,
                               X(coupe.Longueur) + 3 * HauteurTexte, y,
                               TextHorizontalMode.TextLeft, TextVerticalMode.TextVerticalMid);
                }
            }

            // ── la ligne de sol, et son libellé à droite
            //
            // Son altitude est celle de l'étage de référence quand il y en a un ; zéro
            // sinon, ce qui est le profil d'un plan sans étage déclaré.
            double altSol = double.IsNaN(altitudeRef) ? 0.0 : altitudeRef;
            n += Ligne(tr, espace, calque, X(0), Y(0), X(coupe.Longueur), Y(0));
            n += Texte(tr, espace, calque,
                       (nomRef == null ? "" : nomRef + " · ") + CoupeRules.LibelleSol(altSol),
                       X(coupe.Longueur) + 3 * HauteurTexte, Y(0),
                       TextHorizontalMode.TextLeft, TextVerticalMode.TextVerticalMid);

            // ── le fil d'eau, d'ouvrage en ouvrage
            for (int i = 0; i < coupe.Segments.Count; i++)
            {
                SegmentCoupe sg = coupe.Segments[i];
                PointCoupe a = coupe.Points[sg.IndexAmont];
                PointCoupe b = coupe.Points[sg.IndexAval];
                double pa = double.IsNaN(a.Profondeur) ? 0 : a.Profondeur;
                double pb = double.IsNaN(b.Profondeur) ? 0 : b.Profondeur;

                n += Ligne(tr, espace, calque, X(a.Chainage), Y(pa), X(b.Chainage), Y(pb));

                // L'étiquette du tronçon, au milieu et un peu au-dessus du fil d'eau.
                if (!string.IsNullOrWhiteSpace(sg.Etiquette))
                {
                    double mx = (a.Chainage + b.Chainage) / 2.0;
                    double my = (pa + pb) / 2.0;
                    string libelle = sg.Etiquette
                        + (double.IsNaN(sg.PenteReelle) ? ""
                           : " · " + sg.PenteReelle.ToString("0.##", CultureInfo.InvariantCulture) + " %");
                    n += Texte(tr, espace, calque, libelle, X(mx), Y(my) + 1.5 * HauteurTexte,
                               TextHorizontalMode.TextCenter, TextVerticalMode.TextBase);
                }
            }

            // ── les ouvrages : le fût vertical, le repère, la cote
            foreach (PointCoupe p in coupe.Points)
            {
                double prof = double.IsNaN(p.Profondeur) ? 0 : p.Profondeur;
                double x = X(p.Chainage);

                n += Ligne(tr, espace, calque, x, Y(0), x, Y(prof));

                // Le repère, au-dessus du sol.
                n += Texte(tr, espace, calque, p.Repere, x, Y(0) + 2 * HauteurTexte,
                           TextHorizontalMode.TextCenter, TextVerticalMode.TextBase);

                // La cote de profondeur, sous le fil d'eau.
                string cote = CoupeRules.CoteProfondeur(p.Profondeur);
                if (cote != null)
                {
                    n += Texte(tr, espace, calque, cote, x, Y(prof) - 2 * HauteurTexte,
                               TextHorizontalMode.TextCenter, TextVerticalMode.TextTop);
                }

                // Le regard de LIMITE DE PROPRIÉTÉ est signalé : c'est lui qui marque la
                // limite de responsabilité (fascicule 70), donc il ne se confond pas avec
                // un regard ordinaire.
                if (p.LimiteProp)
                {
                    n += Cercle(tr, espace, calque, x, Y(0), 3 * HauteurTexte);
                    n += Texte(tr, espace, calque, "LP", x, Y(0) + 4.5 * HauteurTexte,
                               TextHorizontalMode.TextCenter, TextVerticalMode.TextBase);
                }
                else
                {
                    n += Cercle(tr, espace, calque, x, Y(0), HauteurTexte);
                }
            }

            // ── la graduation horizontale, sous le profil
            double bas = Y(coupe.ProfondeurMax) - 8 * HauteurTexte;
            double pas = CoupeRules.PasEchelle(coupe.Longueur);
            n += Ligne(tr, espace, calque, X(0), bas, X(coupe.Longueur), bas);
            for (double m = 0; m <= coupe.Longueur + 1e-9; m += pas)
            {
                n += Ligne(tr, espace, calque, X(m), bas, X(m), bas + HauteurTexte);
                n += Texte(tr, espace, calque,
                           m.ToString("0.##", CultureInfo.InvariantCulture) + " m",
                           X(m), bas - HauteurTexte,
                           TextHorizontalMode.TextCenter, TextVerticalMode.TextTop);
            }

            return n;
        }

        /// <summary>
        /// Ligne de niveau : tiretée, pour ne pas être lue comme le sol ou le fil d'eau
        /// (l'app les trace en `stroke-dasharray`).
        ///
        /// Le type de ligne est `CACHE`, le seul motif tireté que le gabarit AROD porte
        /// réellement dans sa table — et on ne l'applique QUE s'il est présent dans le
        /// dessin : affecter un type de ligne absent lèverait une exception, et une ligne
        /// continue reste préférable à un profil qui échoue.
        ///
        /// Son motif mesure 9,525 unités de dessin, soit 9,5 m ici : sans échelle, un
        /// profil de 12 m ne montrerait qu'un tiret. On la règle pour une quarantaine de
        /// tirets sur la longueur tracée.
        /// </summary>
        private static int LigneNiveau(Transaction tr, BlockTableRecord espace, string calque,
                                       double x1, double y1, double x2, double y2,
                                       double longueur)
        {
            Line l = new Line(new Point3d(x1, y1, 0), new Point3d(x2, y2, 0));
            l.SetDatabaseDefaults();
            l.Layer = calque;

            const string motif = "CACHE";
            const double longueurMotif = 9.525;
            LinetypeTable ltt = tr.GetObject(l.Database != null
                ? l.Database.LinetypeTableId
                : espace.Database.LinetypeTableId, OpenMode.ForRead) as LinetypeTable;
            if (ltt != null && ltt.Has(motif))
            {
                l.Linetype = motif;
                double voulu = longueur > 1e-9 ? longueur / 40.0 : longueurMotif;
                double echelle = voulu / longueurMotif;
                if (echelle < 0.01) echelle = 0.01;
                if (echelle > 1.0) echelle = 1.0;
                l.LinetypeScale = echelle;
            }

            espace.AppendEntity(l);
            tr.AddNewlyCreatedDBObject(l, true);
            return 1;
        }

        private static int Ligne(Transaction tr, BlockTableRecord espace, string calque,
                                 double x1, double y1, double x2, double y2)
        {
            Line l = new Line(new Point3d(x1, y1, 0), new Point3d(x2, y2, 0));
            l.SetDatabaseDefaults();
            l.Layer = calque;
            espace.AppendEntity(l);
            tr.AddNewlyCreatedDBObject(l, true);
            return 1;
        }

        private static int Cercle(Transaction tr, BlockTableRecord espace, string calque,
                                  double x, double y, double r)
        {
            Circle c = new Circle();
            c.SetDatabaseDefaults();
            c.Center = new Point3d(x, y, 0);
            c.Radius = r;
            c.Normal = Vector3d.ZAxis;
            c.Layer = calque;
            espace.AppendEntity(c);
            tr.AddNewlyCreatedDBObject(c, true);
            return 1;
        }

        private static int Texte(Transaction tr, BlockTableRecord espace, string calque,
                                 string contenu, double x, double y,
                                 TextHorizontalMode h, TextVerticalMode v)
        {
            if (string.IsNullOrWhiteSpace(contenu)) return 0;
            DBText t = new DBText();
            t.SetDatabaseDefaults();
            t.Layer = calque;
            t.Height = HauteurTexte;
            t.TextString = contenu;
            t.Position = new Point3d(x, y, 0);
            t.HorizontalMode = h;
            t.VerticalMode = v;
            t.AlignmentPoint = new Point3d(x, y, 0);
            espace.AppendEntity(t);
            tr.AddNewlyCreatedDBObject(t, true);
            return 1;
        }

        /// <summary>Désigner un ouvrage sur le plan : c'est son symbole qu'on clique.</summary>
        private static bool DemandeOuvrage(Editor ed, Reseau res, string quoi, out string repere)
        {
            repere = null;
            PromptEntityOptions peo = new PromptEntityOptions(
                "\nSélectionne l'ouvrage " + quoi);
            peo.SetRejectMessage("\nIl faut le SYMBOLE d'un ouvrage (regard, grille, siphon…).");
            peo.AddAllowedClass(typeof(BlockReference), false);
            PromptEntityResult per = ed.GetEntity(peo);
            if (per.Status != PromptStatus.OK) return false;

            // On relit le repère sur l'entité elle-même : pas de recherche par proximité.
            using (Transaction t2 = ed.Document.Database.TransactionManager.StartTransaction())
            {
                BlockReference bref = t2.GetObject(per.ObjectId, OpenMode.ForRead) as BlockReference;
                repere = bref == null ? null : AssainissementDraw.LireRepere(bref);
                t2.Abort();
            }
            if (string.IsNullOrWhiteSpace(repere))
            {
                ed.WriteMessage("\nCet objet ne porte pas de repère d'ouvrage."
                    + " Un ouvrage posé avant cette version n'en a pas : le reposer avec"
                    + " REGARD / GRILLE / SIPHON / CANIVEAU le rendra exploitable.");
                return false;
            }
            ed.WriteMessage($"\n  {quoi} : {repere}");
            return true;
        }

        /// <summary>
        /// Exagération verticale. Elle n'est pas un ornement : sur une branche de 60 m
        /// creusée à 1,50 m, un profil à l'échelle 1:1 est illisible. L'app rend 10 px/m à
        /// l'horizontale contre 20 à la verticale, soit ×2.
        /// </summary>
        /// <summary>
        /// À quel niveau se rapporte ce profil : son altitude devient celle de la ligne de
        /// sol. Entrée retient la proposition de <see cref="EtageRules.Reference"/> ; un
        /// tiret trace le profil sans niveaux, comme avant qu'ils existent.
        ///
        /// Saisie libre et non par mots-clés : un nom d'étage peut porter des espaces, ce
        /// qu'un mot-clé AutoCAD n'accepte pas.
        /// </summary>
        private static Etage DemandeEtageReference(Editor ed, IList<Etage> etages)
        {
            Etage defaut = EtageRules.Reference(etages);
            if (defaut == null)
            {
                ed.WriteMessage($"\n{etages.Count} étage(s) déclaré(s), aucun coté : le profil"
                    + " se trace sans niveaux. ETAGE Deduire peut les coter.");
                return null;
            }

            ed.WriteMessage("\nNiveaux déclarés :");
            foreach (Etage e in etages) ed.WriteMessage("\n  " + EtageRules.Libelle(e));

            PromptStringOptions pso = new PromptStringOptions(
                $"\nÉtage du sol de cette branche <{defaut.Nom}>, - = sans niveaux: ")
            { AllowSpaces = true };
            PromptResult pr = ed.GetString(pso);
            if (pr.Status != PromptStatus.OK) return defaut;

            string t = (pr.StringResult ?? string.Empty).Trim();
            if (t.Length == 0) return defaut;
            if (t == "-") return null;
            foreach (Etage e in etages)
            {
                if (string.Equals(e.Nom, t, StringComparison.OrdinalIgnoreCase))
                {
                    if (double.IsNaN(e.AltitudeNGF))
                    {
                        ed.WriteMessage($"\n« {e.Nom} » n'est pas coté — {defaut.Nom} retenu.");
                        return defaut;
                    }
                    return e;
                }
            }
            ed.WriteMessage($"\n« {t} » inconnu — {defaut.Nom} retenu.");
            return defaut;
        }

        private static double DemandeExageration(Editor ed)
        {
            PromptDoubleOptions opts = new PromptDoubleOptions(
                "\nExagération verticale (1 = échelle vraie): ")
            {
                DefaultValue = CoupeRules.ExagerationDefaut,
                UseDefaultValue = true,
                AllowNegative = false,
                AllowZero = false
            };
            PromptDoubleResult res = ed.GetDouble(opts);
            return res.Status == PromptStatus.OK ? res.Value : double.NaN;
        }

        private static void CreerCalque(Transaction tr, Database db, string nom)
        {
            LayerTable lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
            if (lt.Has(nom)) return;
            lt.UpgradeOpen();
            LayerTableRecord ltr = new LayerTableRecord { Name = nom };
            lt.Add(ltr);
            tr.AddNewlyCreatedDBObject(ltr, true);
        }
    }
}
