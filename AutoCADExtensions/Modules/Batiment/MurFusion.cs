using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using System;
using System.Collections.Generic;

namespace AutoCADExtensions.Modules.Batiment
{
    /// <summary>
    /// **L'union des contours de mur.** La décision — qui fusionne avec qui — est dans
    /// <see cref="MurFusionRules"/> ; ici, seulement le geste AutoCAD.
    ///
    /// Le booléen lui-même est fait par AutoCAD (<see cref="Region"/>), parce qu'une
    /// union de polygones écrite à la main se trompe sur les cas tangents, et qu'AutoCAD
    /// la fait exactement. Ce qui revient au code, c'est de RECOLLER ce qu'AutoCAD rend :
    /// un contour éclaté en segments et en arcs, dans un ordre quelconque. Ce
    /// rechaînage est pur et tenu par le banc
    /// (<see cref="MurFusionRules.ChainerBoucles"/>).
    ///
    /// Si quoi que ce soit échoue — une région qui ne se crée pas, une boucle qui ne se
    /// ferme pas —, **rien n'est effacé** : le mur reste tel qu'il a été posé. Une
    /// fusion ratée ne doit jamais coûter le dessin.
    /// </summary>
    internal static class MurFusion
    {
        /// <summary>
        /// Unit les contours fraîchement posés entre eux et avec les murs du MÊME type
        /// déjà au dessin qu'ils touchent.
        /// </summary>
        /// <returns>vrai si l'union a eu lieu et remplacé les contours.</returns>
        internal static bool Fusionner(Transaction tr, Database db, BlockTableRecord btr,
                                       IList<ObjectId> nouveaux, WallType type,
                                       string layerName, double largeur, double hauteur,
                                       string calqueHachure, RemplissageMur remplissage,
                                       out int unis, out int boucles, out string motif)
        {
            unis = 0; boucles = 0; motif = null;
            if (nouveaux == null || nouveaux.Count == 0)
            {
                motif = "aucun contour a unir.";
                return false;
            }

            // 1. Ce qu'on vient de poser : la boîte d'ensemble pour le pré-filtre, et
            //    la GÉOMÉTRIE de chaque contour pour le vrai test de contact.
            List<double> boitePosee = new List<double>();
            List<ObjectId> aUnir = new List<ObjectId>();
            List<double[]> posesPts = new List<double[]>();
            List<double[]> posesBulges = new List<double[]>();
            foreach (ObjectId id in nouveaux)
            {
                Polyline pl = tr.GetObject(id, OpenMode.ForRead) as Polyline;
                if (pl == null || !pl.Closed) continue;
                AjouterSommets(pl, boitePosee);
                double[] pts, bul;
                Geometrie(pl, out pts, out bul);
                posesPts.Add(pts);
                posesBulges.Add(bul);
                aUnir.Add(id);
            }
            if (aUnir.Count == 0) { motif = "aucun contour ferme a unir."; return false; }

            // 2. Les murs DEJA au dessin qui pourraient entrer dans l'union : même
            //    type — lu aux XData, pas au calque — et boîte qui touche.
            List<ObjectId> vivierIds = new List<ObjectId>();
            List<double[]> vivierPts = new List<double[]>();
            List<double[]> vivierBulges = new List<double[]>();
            foreach (ObjectId id in btr)
            {
                if (aUnir.Contains(id)) continue;
                Polyline pl = tr.GetObject(id, OpenMode.ForRead) as Polyline;
                if (pl == null || !pl.Closed || pl.IsErased) continue;

                WallType t; double lg, ht;
                List<double> axe, bulges;
                if (!WallCommands.LireXData(pl, out t, out lg, out ht, out axe, out bulges))
                    continue;
                if (!MurFusionRules.PeutFusionner(type, t)) continue;

                List<double> boite = new List<double>();
                AjouterSommets(pl, boite);
                if (!MurFusionRules.BoitesSeTouchent(boitePosee, boite,
                                                     MurFusionRules.MargeContact))
                    continue;

                // LE VRAI TEST. La boîte dit seulement que ce n'est pas impossible ;
                // elle a longtemps décidé seule, et c'est ce qui unissait une façade à
                // un refend situé dix mètres plus loin. Ce qui tranche, c'est la
                // géométrie : le contour doit toucher l'un des contours qu'on pose.
                double[] candPts, candBulges;
                Geometrie(pl, out candPts, out candBulges);
                bool touche = false;
                for (int i = 0; i < posesPts.Count && !touche; i++)
                {
                    touche = MurFusionRules.ContoursSeTouchent(
                        posesPts[i], posesBulges[i], candPts, candBulges,
                        MurFusionRules.MargeContact);
                }
                if (!touche)
                {
                    // Il ne touche pas -- mais il peut EMBOITER ce qu'on pose, et la
                    // parite de l'emboitement ne vaut que sur la pile entiere.
                    vivierIds.Add(id);
                    vivierPts.Add(candPts);
                    vivierBulges.Add(candBulges);
                    continue;
                }

                aUnir.Add(id);
            }

            // 2 bis. **LA FERMETURE DE LA PILE D'EMBOITEMENT.** Une cloison posee dans
            //        une piece ne touche que le nu INTERIEUR de la piece. Sans le nu
            //        exterieur dans le calcul, elle etait a la profondeur un -- impaire,
            //        donc un trou -- et elle se faisait SOUSTRAIRE : elle disparaissait
            //        en creusant le mur qu'elle touchait. On va donc chercher les
            //        contours qui emboitent ce qu'on tient, et ceux qu'il emboite.
            {
                List<double[]> ensPts = new List<double[]>();
                List<double[]> ensBul = new List<double[]>();
                foreach (ObjectId id in aUnir)
                {
                    Polyline pl = tr.GetObject(id, OpenMode.ForRead) as Polyline;
                    double[] p0, b0;
                    if (pl == null) { p0 = new double[0]; b0 = new double[0]; }
                    else Geometrie(pl, out p0, out b0);
                    ensPts.Add(p0);
                    ensBul.Add(b0);
                }
                List<int> ajouts = MurFusionRules.FermerParEmboitement(
                    ensPts, ensBul, vivierPts, vivierBulges, MurFusionRules.MargeContact);
                foreach (int k in ajouts)
                    if (k >= 0 && k < vivierIds.Count) aUnir.Add(vivierIds[k]);
            }

            if (aUnir.Count < 2)
            {
                motif = "un seul contour : rien a unir.";
                return false;
            }

            // 3. L'EMBOÎTEMENT, avant les régions. Un mur fermé est posé en deux
            //    contours : le nu extérieur et le nu intérieur. Le second est le VIDE
            //    que le premier entoure, et l'unir tel quel comblerait la pièce. Il est
            //    reconnu à la géométrie — profondeur impaire, c'est un trou — puis
            //    SOUSTRAIT de la région de son parent.
            List<double[]> contoursPts = new List<double[]>();
            List<double[]> contoursBulges = new List<double[]>();
            foreach (ObjectId id in aUnir)
            {
                Polyline pl = tr.GetObject(id, OpenMode.ForRead) as Polyline;
                double[] p2, b2;
                if (pl == null) { p2 = new double[0]; b2 = new double[0]; }
                else Geometrie(pl, out p2, out b2);
                contoursPts.Add(p2);
                contoursBulges.Add(b2);
            }
            int[] parents = MurFusionRules.Parents(contoursPts, contoursBulges,
                                                   MurFusionRules.MargeContact);
            int[] profondeurs = MurFusionRules.Profondeurs(parents);

            Region union = null;
            List<Region> autres = new List<Region>();
            try
            {
                for (int i = 0; i < aUnir.Count; i++)
                {
                    if (MurFusionRules.EstUnTrou(profondeurs[i])) continue;   // soustrait plus bas

                    Region pleine = RegionDe(tr, aUnir[i]);
                    if (pleine == null) continue;

                    // Les trous DIRECTS de ce contour s'en retirent.
                    for (int j = 0; j < aUnir.Count; j++)
                    {
                        if (parents[j] != i || !MurFusionRules.EstUnTrou(profondeurs[j])) continue;
                        Region trou = RegionDe(tr, aUnir[j]);
                        if (trou == null) continue;
                        try { pleine.BooleanOperation(BooleanOperationType.BoolSubtract, trou); }
                        catch (Autodesk.AutoCAD.Runtime.Exception) { }
                        trou.Dispose();
                    }

                    if (union == null) union = pleine; else autres.Add(pleine);
                }
                if (union == null) { motif = "aucune region creee."; return false; }

                foreach (Region r in autres)
                {
                    union.BooleanOperation(BooleanOperationType.BoolUnite, r);
                    r.Dispose();
                }
                autres.Clear();

                // 4. Recoller ce que l'union rend.
                List<double[]> aretes = new List<double[]>();
                using (DBObjectCollection morceaux = new DBObjectCollection())
                {
                    union.Explode(morceaux);
                    foreach (DBObject o in morceaux)
                    {
                        double[] a = Arete(o as Entity);
                        if (a != null) aretes.Add(a);
                        o.Dispose();
                    }
                }

                List<List<int>> lesBoucles = MurFusionRules.ChainerBoucles(
                    aretes, MurFusionRules.MargeContact);
                if (lesBoucles.Count == 0)
                {
                    motif = "l'union ne se referme pas : les contours restent separes.";
                    return false;
                }

                // **On n'efface que si le remplacement est prouve COMPLET.** Une chaine
                // qui ne se referme pas est abandonnee, mais les aretes qu'elle a
                // consommees restent prises : elles ne reparaissent dans aucune boucle.
                // Poser ce qu'on a et effacer tous les contours d'origine faisait alors
                // DISPARAITRE des pans entiers -- les murs traverses par un nouveau mur.
                if (!MurFusionRules.RecollageComplet(aretes, lesBoucles))
                {
                    motif = "le recollage de l'union est incomplet ("
                          + MurFusionRules.AretesUtilisees(lesBoucles) + " aretes sur "
                          + aretes.Count + ") : RIEN n'est efface, les murs restent tels"
                          + " qu'ils ont ete poses.";
                    return false;
                }

                // Autant de boucles que de contours : l'union n'a RIEN uni -- elle a
                // recopie ce qu'on lui a donne. Effacer les originaux pour les remplacer
                // a l'identique ferait perdre leurs XData (l'axe, que PORTE et OUVERTURE
                // lisent) sans rien gagner. On s'arrete, et on le dit.
                // L'union a-t-elle vraiment uni quelque chose ? On COMPARE les boucles
                // rendues aux contours donnés, au lieu de les compter : unir un mur en U
                // à une pièce fermée rend trois boucles -- le pourtour et les deux
                // pièces -- pour trois contours donnés, et compter concluait que rien
                // n'avait bougé alors que tout avait changé.
                List<double[]> sorties = new List<double[]>();
                foreach (List<int> b in lesBoucles)
                {
                    List<double> pts2 = new List<double>();
                    foreach (int signe in b)
                    {
                        double x, y;
                        MurFusionRules.DepartOriente(aretes, signe, out x, out y);
                        pts2.Add(x);
                        pts2.Add(y);
                    }
                    sorties.Add(pts2.ToArray());
                }
                if (MurFusionRules.RienNAEteUni(contoursPts, sorties,
                                                MurFusionRules.MargeContact))
                {
                    motif = "les contours ne se recouvrent pas : rien n'est uni, ils"
                          + " restent tels qu'ils ont ete poses.";
                    boucles = 0;
                    return false;
                }

                // 5. Poser les boucles, PUIS seulement effacer les contours d'origine.
                List<ObjectId> poses = new List<ObjectId>();
                foreach (List<int> boucle in lesBoucles)
                {
                    Polyline pl = Polyligne(aretes, boucle);
                    if (pl == null) continue;
                    pl.Layer = layerName;
                    WallCommands.AddWallXData(tr, db, pl, type, largeur, hauteur, null);
                    btr.AppendEntity(pl);
                    tr.AddNewlyCreatedDBObject(pl, true);
                    poses.Add(pl.ObjectId);
                    boucles++;
                }
                // **Et chaque boucle doit etre devenue une polyligne.** En poser une
                // partie puis effacer tous les contours d'origine laissait un trou dans
                // le dessin, exactement comme un recollage incomplet.
                if (poses.Count != lesBoucles.Count)
                {
                    foreach (ObjectId id in poses)
                    {
                        Entity e = tr.GetObject(id, OpenMode.ForWrite) as Entity;
                        if (e != null && !e.IsErased) e.Erase();
                    }
                    boucles = 0;
                    motif = "seules " + poses.Count + " boucles sur " + lesBoucles.Count
                          + " ont pu etre posees : RIEN n'est efface, les murs restent"
                          + " tels qu'ils ont ete poses.";
                    return false;
                }
                if (poses.Count == 0)
                {
                    motif = "aucune boucle exploitable : les contours restent separes.";
                    return false;
                }

                foreach (ObjectId id in aUnir)
                {
                    Entity e = tr.GetObject(id, OpenMode.ForWrite) as Entity;
                    if (e == null || e.IsErased) continue;
                    e.Erase();
                    unis++;
                }

                // 6. La hachure suit le nouveau contour, et les anciennes s'en vont.
                if (HachureMurRules.Remplit(remplissage))
                {
                    // La boîte de TOUT ce qui a été uni, et pas seulement de ce qu'on
                    // venait de poser : les hachures des murs ABSORBÉS débordent de la
                    // boîte du nouveau mur, et elles survivaient à leur contour. On
                    // voyait alors deux remplissages l'un sur l'autre.
                    List<double> boiteUnion = new List<double>();
                    foreach (double[] c in contoursPts)
                    {
                        for (int i = 0; i + 1 < c.Length; i += 2)
                        {
                            boiteUnion.Add(c[i]);
                            boiteUnion.Add(c[i + 1]);
                        }
                    }
                    EffacerHachuresDe(tr, btr, calqueHachure, boiteUnion);

                    // L'union peut rendre un mur TROUÉ : ses boucles sont alors un nu
                    // extérieur et un nu intérieur. Hachurer chacune séparément
                    // remplirait la pièce. On refait donc l'emboîtement sur ce qui vient
                    // d'être posé, et seuls les PLEINS sont hachurés, avec leurs trous.
                    List<double[]> pts = new List<double[]>();
                    List<double[]> bul = new List<double[]>();
                    List<Polyline> plys = new List<Polyline>();
                    foreach (ObjectId id in poses)
                    {
                        Polyline pl = tr.GetObject(id, OpenMode.ForRead) as Polyline;
                        plys.Add(pl);
                        double[] p2, b2;
                        if (pl == null) { p2 = new double[0]; b2 = new double[0]; }
                        else Geometrie(pl, out p2, out b2);
                        pts.Add(p2);
                        bul.Add(b2);
                    }
                    int[] par = MurFusionRules.Parents(pts, bul, MurFusionRules.MargeContact);
                    int[] prof = MurFusionRules.Profondeurs(par);

                    for (int i = 0; i < plys.Count; i++)
                    {
                        if (plys[i] == null || MurFusionRules.EstUnTrou(prof[i])) continue;
                        List<Polyline> trous = new List<Polyline>();
                        for (int j = 0; j < plys.Count; j++)
                        {
                            if (par[j] == i && MurFusionRules.EstUnTrou(prof[j]) && plys[j] != null)
                                trous.Add(plys[j]);
                        }
                        MurDessin.RemplirPolyligne(tr, btr, plys[i], trous,
                                                   calqueHachure, remplissage);
                    }
                }

                motif = unis + " contour(s) unis en " + boucles + " boucle(s).";
                return true;
            }
            finally
            {
                foreach (Region r in autres) r.Dispose();
                if (union != null) union.Dispose();
            }
        }

        /// <summary>
        /// Une région depuis un contour du dessin, ou null si AutoCAD la refuse — un
        /// contour qui se recoupe, par exemple. La polyligne est CLONÉE : la région
        /// consommerait l'originale.
        /// </summary>
        private static Region RegionDe(Transaction tr, ObjectId id)
        {
            Polyline pl = tr.GetObject(id, OpenMode.ForRead) as Polyline;
            if (pl == null) return null;
            try
            {
                using (DBObjectCollection c = new DBObjectCollection())
                {
                    c.Add(pl.Clone() as Entity);
                    using (DBObjectCollection rs = Region.CreateFromCurves(c))
                    {
                        Region garde = null;
                        foreach (DBObject o in rs)
                        {
                            Region r = o as Region;
                            if (r == null) { o.Dispose(); continue; }
                            if (garde == null) garde = r; else r.Dispose();
                        }
                        return garde;
                    }
                }
            }
            catch (Autodesk.AutoCAD.Runtime.Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// La géométrie d'une polyligne fermée : ses sommets à plat et ses bulges. C'est
        /// ce dont <see cref="MurFusionRules.ContoursSeTouchent"/> a besoin pour décider
        /// sur la forme et non sur la boîte.
        /// </summary>
        private static void Geometrie(Polyline pl, out double[] pts, out double[] bulges)
        {
            int n = pl.NumberOfVertices;
            pts = new double[n * 2];
            bulges = new double[n];
            for (int i = 0; i < n; i++)
            {
                Point2d p = pl.GetPoint2dAt(i);
                pts[2 * i] = p.X;
                pts[2 * i + 1] = p.Y;
                bulges[i] = pl.GetBulgeAt(i);
            }
        }

        /// <summary>Les sommets d'une polyligne, ajoutés à plat.</summary>
        private static void AjouterSommets(Polyline pl, List<double> dest)
        {
            for (int i = 0; i < pl.NumberOfVertices; i++)
            {
                Point2d p = pl.GetPoint2dAt(i);
                dest.Add(p.X);
                dest.Add(p.Y);
            }
        }

        /// <summary>
        /// Une entité exploisée rendue comme arête `x1, y1, x2, y2, bulge`. Null pour ce
        /// qui n'est ni un segment ni un arc : une union n'en rend pas d'autre, et on ne
        /// devine pas.
        /// </summary>
        private static double[] Arete(Entity e)
        {
            Line l = e as Line;
            if (l != null)
            {
                return new[] { l.StartPoint.X, l.StartPoint.Y,
                               l.EndPoint.X, l.EndPoint.Y, 0.0 };
            }
            Arc a = e as Arc;
            if (a != null)
            {
                double delta = a.EndAngle - a.StartAngle;
                while (delta < 0) delta += 2 * Math.PI;
                double bulge = Math.Tan(delta / 4.0);
                return new[] { a.StartPoint.X, a.StartPoint.Y,
                               a.EndPoint.X, a.EndPoint.Y, bulge };
            }
            return null;
        }

        /// <summary>Une boucle d'indices signés, rendue en polyligne fermée.</summary>
        private static Polyline Polyligne(IList<double[]> aretes, IList<int> boucle)
        {
            if (boucle == null || boucle.Count < 2) return null;
            Polyline pl = new Polyline();
            int n = 0;
            foreach (int signe in boucle)
            {
                double x, y;
                MurFusionRules.DepartOriente(aretes, signe, out x, out y);
                if (double.IsNaN(x) || double.IsNaN(y)) { pl.Dispose(); return null; }
                pl.AddVertexAt(n, new Point2d(x, y), 0, 0, 0);
                pl.SetBulgeAt(n, MurFusionRules.BulgeOriente(aretes, signe));
                n++;
            }
            if (n < 3) { pl.Dispose(); return null; }
            pl.Closed = true;
            return pl;
        }

        /// <summary>
        /// Efface les hachures de mur contenues dans la boîte de ce qu'on vient d'unir.
        /// Elles appartenaient aux contours qui viennent de disparaître ; les laisser
        /// ferait dépasser l'ancien remplissage du nouveau trait.
        /// </summary>
        private static void EffacerHachuresDe(Transaction tr, BlockTableRecord btr,
                                              string calqueHachure, IList<double> boite)
        {
            double x0, y0, x1, y1;
            if (!MurFusionRules.Boite(boite, out x0, out y0, out x1, out y1)) return;
            double m = MurFusionRules.MargeContact;

            List<ObjectId> aEffacer = new List<ObjectId>();
            foreach (ObjectId id in btr)
            {
                Hatch h = tr.GetObject(id, OpenMode.ForRead) as Hatch;
                if (h == null || h.IsErased) continue;
                if (!string.Equals(h.Layer, calqueHachure,
                                   StringComparison.OrdinalIgnoreCase)) continue;
                Extents3d ext;
                try { ext = h.GeometricExtents; } catch { continue; }
                if (ext.MinPoint.X < x0 - m || ext.MaxPoint.X > x1 + m
                    || ext.MinPoint.Y < y0 - m || ext.MaxPoint.Y > y1 + m) continue;
                aEffacer.Add(id);
            }
            foreach (ObjectId id in aEffacer)
            {
                Entity e = tr.GetObject(id, OpenMode.ForWrite) as Entity;
                if (e != null && !e.IsErased) e.Erase();
            }
        }
    }
}
