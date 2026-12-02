using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using System;
using System.Collections.Generic;

namespace AutoCADExtensions.Modules.Batiment
{
    /// <summary>
    /// **Reprendre le remplissage de TOUS les murs d'un plan déjà dessiné.**
    ///
    /// Demandé par l'usage, pas par confort : un plan tracé avec une version antérieure
    /// porte les hachures qu'elle posait, justes ou non, et elles survivent à la
    /// correction du code. Redessiner les murs pour les corriger serait absurde.
    ///
    /// Elle sert aussi à **changer d'avis** : passer tout un plan de `Solide` à
    /// `Hachures` pour voir ce qui passe sous les murs, puis revenir.
    ///
    /// Ce qu'elle fait, dans l'ordre :
    ///
    ///   1. efface **toutes** les hachures des trois calques `AH*`. Ces calques
    ///      n'existent que pour le remplissage des murs — la charte le dit —, donc rien
    ///      d'autre n'y vit ;
    ///   2. relit les contours de mur, **par type** : un mur de sous-sol et une cloison
    ///      n'ont ni le même calque de hachure ni le même emboîtement ;
    ///   3. refait l'emboîtement de chaque famille et ne remplit que les contours
    ///      **pleins**, chacun avec ses trous.
    ///
    /// Une seule transaction ⇒ un seul Undo.
    /// </summary>
    internal static class MurRehachure
    {
        /// <summary>Ce que la reprise a fait, pour le dire.</summary>
        internal sealed class Bilan
        {
            internal int Effacees;
            internal int Posees;
            internal int MursVus;
            internal int SansRemplissage;
        }

        /// <summary>
        /// Refait le remplissage de tous les murs du dessin avec le réglage courant.
        /// </summary>
        internal static Bilan Refaire(Transaction tr, Database db, BlockTableRecord btr,
                                      RemplissageMur remplissage)
        {
            Bilan bilan = new Bilan();

            // ── 1. les anciennes hachures de mur s'en vont, toutes ──────────────
            List<ObjectId> aEffacer = new List<ObjectId>();
            foreach (ObjectId id in btr)
            {
                Hatch h = tr.GetObject(id, OpenMode.ForRead) as Hatch;
                if (h == null || h.IsErased) continue;
                if (!EstCalqueDeHachureDeMur(h.Layer)) continue;
                aEffacer.Add(id);
            }
            foreach (ObjectId id in aEffacer)
            {
                Entity e = tr.GetObject(id, OpenMode.ForWrite) as Entity;
                if (e == null || e.IsErased) continue;
                e.Erase();
                bilan.Effacees++;
            }

            if (!HachureMurRules.Remplit(remplissage)) return bilan;

            // ── 2. les contours de mur, rangés PAR TYPE ─────────────────────────
            Dictionary<WallType, List<ObjectId>> parType =
                new Dictionary<WallType, List<ObjectId>>();
            foreach (ObjectId id in btr)
            {
                Polyline pl = tr.GetObject(id, OpenMode.ForRead) as Polyline;
                if (pl == null || pl.IsErased || !pl.Closed) continue;

                WallType t; double lg, ht;
                List<double> axe, bulges;
                if (!WallCommands.LireXData(pl, out t, out lg, out ht, out axe, out bulges))
                    continue;

                List<ObjectId> liste;
                if (!parType.TryGetValue(t, out liste))
                {
                    liste = new List<ObjectId>();
                    parType[t] = liste;
                }
                liste.Add(id);
                bilan.MursVus++;
            }

            // ── 3. l'emboîtement, famille par famille ───────────────────────────
            foreach (KeyValuePair<WallType, List<ObjectId>> fam in parType)
            {
                string calque = WallConfig.GetHatchLayerName(fam.Key);
                Assainissement.AssainissementDraw.EnsureLayer(tr, db, calque);

                List<ObjectId> ids = fam.Value;
                List<double[]> pts = new List<double[]>();
                List<double[]> bul = new List<double[]>();
                foreach (ObjectId id in ids)
                {
                    Polyline pl = tr.GetObject(id, OpenMode.ForRead) as Polyline;
                    double[] p2 = new double[0], b2 = new double[0];
                    if (pl != null)
                    {
                        int n = pl.NumberOfVertices;
                        p2 = new double[n * 2];
                        b2 = new double[n];
                        for (int i = 0; i < n; i++)
                        {
                            Point2d p = pl.GetPoint2dAt(i);
                            p2[2 * i] = p.X;
                            p2[2 * i + 1] = p.Y;
                            b2[i] = pl.GetBulgeAt(i);
                        }
                    }
                    pts.Add(p2);
                    bul.Add(b2);
                }

                int[] par = MurFusionRules.Parents(pts, bul, MurFusionRules.MargeContact);
                int[] prof = MurFusionRules.Profondeurs(par);

                for (int i = 0; i < ids.Count; i++)
                {
                    if (MurFusionRules.EstUnTrou(prof[i])) continue;

                    List<ObjectId> trous = new List<ObjectId>();
                    for (int j = 0; j < ids.Count; j++)
                    {
                        if (par[j] == i && MurFusionRules.EstUnTrou(prof[j])) trous.Add(ids[j]);
                    }

                    if (MurDessin.RemplirDepuisEntites(tr, db, btr, ids[i], trous,
                                                       calque, remplissage))
                        bilan.Posees++;
                    else
                        bilan.SansRemplissage++;
                }
            }
            return bilan;
        }

        /// <summary>
        /// Ce calque est-il l'un des trois calques de hachure de mur ? La charte les
        /// réserve à cela, et c'est ce qui autorise à tout y effacer.
        /// </summary>
        internal static bool EstCalqueDeHachureDeMur(string calque)
        {
            if (string.IsNullOrEmpty(calque)) return false;
            foreach (WallType t in (WallType[])Enum.GetValues(typeof(WallType)))
            {
                if (string.Equals(calque, WallConfig.GetHatchLayerName(t),
                                  StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }
    }
}
