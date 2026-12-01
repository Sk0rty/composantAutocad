using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using System.Collections.Generic;

namespace AutoCADExtensions.Modules.Batiment
{
    /// <summary>
    /// Dessin d'un mur : contours des tronçons + patchs de raccord.
    ///
    /// Extrait de <see cref="WallCommands"/> pour que la commande d'offset pose un mur
    /// exactement comme la commande de tracé. Deux chemins de dessin pour le même objet,
    /// c'est deux rendus qui finissent par différer.
    /// </summary>
    internal static class MurDessin
    {
        /// <summary>
        /// Pose les contours et les patchs, et renseigne le nombre d'entités écrites.
        /// </summary>
        internal static void Dessiner(Transaction tr, Database db, BlockTableRecord btr,
                                      IList<MurRules.Troncon> troncons, IList<double[]> patchs,
                                      string layerName, WallType wallType, double hauteur,
                                      out int nbContours, out int nbReplis)
        {
            int remplissages;
            Dessiner(tr, db, btr, troncons, patchs, layerName, wallType, hauteur,
                     out nbContours, out nbReplis, out remplissages);
        }

        /// <summary>
        /// La même pose, en rendant aussi le nombre de REMPLISSAGES posés sur le calque
        /// `AH*` — pour que la commande puisse le dire, et dire quand il n'y en a pas.
        /// </summary>
        internal static void Dessiner(Transaction tr, Database db, BlockTableRecord btr,
                                      IList<MurRules.Troncon> troncons, IList<double[]> patchs,
                                      string layerName, WallType wallType, double hauteur,
                                      out int nbContours, out int nbReplis, out int nbRemplissages)
        {
            Dessiner(tr, db, btr, troncons, patchs, layerName, wallType, hauteur,
                     out nbContours, out nbReplis, out nbRemplissages, null);
        }

        /// <summary>
        /// La même pose, en collectant au passage les identifiants des contours écrits :
        /// c'est ce dont <see cref="MurFusion"/> a besoin pour unir ce qui vient d'être
        /// posé. <paramref name="poses"/> peut être null quand l'appelant n'en veut pas.
        /// </summary>
        internal static void Dessiner(Transaction tr, Database db, BlockTableRecord btr,
                                      IList<MurRules.Troncon> troncons, IList<double[]> patchs,
                                      string layerName, WallType wallType, double hauteur,
                                      out int nbContours, out int nbReplis,
                                      out int nbRemplissages, IList<ObjectId> poses)
        {
            // UN contour par tronçon, et non un rectangle par segment : un
            // rectangle ne se raccorde a rien, et laissait une encoche en V du
            // cote saillant de chaque angle. Le contour suit les deux faces en
            // onglet, donc les angles se ferment d'eux-memes.
            nbContours = 0;
            nbReplis = 0;
            nbRemplissages = 0;

            // Le remplissage va sur le calque de HACHURES du type de mur, jamais sur celui
            // du mur : c'est toute la raison d'être des trois calques `AH*`, qui se gelent
            // indépendamment quand on veut voir ce qui passe dessous.
            RemplissageMur remplissage = WallConfig.Remplissage;
            string calqueHachure = WallConfig.GetHatchLayerName(wallType);
            if (HachureMurRules.Remplit(remplissage))
            {
                Assainissement.AssainissementDraw.EnsureLayer(tr, db, calqueHachure);
            }
            for (int k = 0; k < troncons.Count; k++)
            {
                MurRules.Troncon t = troncons[k];

                // ── MUR FERMÉ : deux anneaux, pas un contour à bouchons ──────────
                // Un mur qui revient à son point de départ n'a pas de bout. Construit
                // comme un tracé ouvert, il recevait deux bouchons droits au sommet de
                // la couture : la pointe émoussée et l'encoche qu'on voyait sur le plan.
                MurRules.AnneauxFermes anneaux =
                    MurRules.ContourFerme(t.AxePlat, t.Bulges, t.Largeur);
                if (anneaux != null)
                {
                    // Le remplissage AVANT les traits, et avec son TROU : sans le trou,
                    // un remplissage solide noierait la pièce que le mur entoure.
                    if (Remplir(tr, btr, anneaux.Exterieur, calqueHachure, remplissage,
                                anneaux.Interieur)) nbRemplissages++;

                    foreach (Chemin bague in new[] { anneaux.Exterieur, anneaux.Interieur })
                    {
                        Polyline plBague = PolyligneFermee(bague);
                        plBague.Layer = layerName;
                        WallCommands.AddWallXData(tr, db, plBague, wallType, t.Largeur,
                                                  hauteur, t.AxePlat, t.Bulges);
                        btr.AppendEntity(plBague);
                        tr.AddNewlyCreatedDBObject(plBague, true);
                        if (poses != null) poses.Add(plBague.ObjectId);
                        nbContours++;
                    }
                    // Les DEUX anneaux partent à la fusion, et c'est elle qui reconnaît
                    // lequel est le trou — à la géométrie, par l'emboîtement. Une
                    // version l'a fait autrement : elle écartait les murs fermés de
                    // l'union, de peur qu'elle ne comble la pièce. C'était vrai, mais
                    // c'était refuser de fusionner la moitié des murs d'un plan.
                    continue;
                }

                // Contour qui gere les ARCS : sur un troncon droit il rend exactement
                // l'ancien contour, bulges nuls.
                Chemin anneau = MurRules.ContourTronconArc(t.AxePlat, t.Bulges, t.Largeur);

                if (anneau != null)
                {
                    // La hachure AVANT le contour : AutoCAD dessine dans l'ordre d'ajout,
                    // donc un remplissage solide posé après masquerait le trait du mur.
                    if (Remplir(tr, btr, anneau, calqueHachure, remplissage)) nbRemplissages++;

                    Polyline pl = PolyligneFermee(anneau);
                    pl.Layer = layerName;
                    WallCommands.AddWallXData(tr, db, pl, wallType, t.Largeur, hauteur, t.AxePlat, t.Bulges);
                    btr.AppendEntity(pl);
                    tr.AddNewlyCreatedDBObject(pl, true);
                    if (poses != null) poses.Add(pl.ObjectId);
                    nbContours++;
                    continue;
                }

                // Repli, comme `segmentRectangles` dans l'app : un rectangle par
                // segment. Moins beau, mais un mur dessine vaut mieux que rien.
                int np = t.AxePlat.Length / 2;
                for (int i = 0; i < np - 1; i++)
                {
                    Point3d p1 = new Point3d(t.AxePlat[2 * i], t.AxePlat[2 * i + 1], 0);
                    Point3d p2 = new Point3d(t.AxePlat[2 * i + 2], t.AxePlat[2 * i + 3], 0);
                    if (p1.DistanceTo(p2) < MurRules.TolerancePoint) continue;

                    double bulge = t.Bulges != null && i < t.Bulges.Length ? t.Bulges[i] : 0;
                    Polyline piece = null;

                    if (System.Math.Abs(bulge) >= MurArc.EpsBulge)
                    {
                        // Segment en arc : son rectangle de corde serait FAUX (il
                        // couperait la courbe). On refait le contour sur ce seul
                        // segment, ce qui donne le bon secteur annulaire.
                        Chemin seul = MurRules.ContourTronconArc(
                            new double[] { p1.X, p1.Y, p2.X, p2.Y },
                            new double[] { bulge }, t.Largeur);
                        if (seul != null) piece = PolyligneFermee(seul);
                    }
                    if (piece == null) piece = RectangleDeSegment(p1, p2, t.Largeur);

                    piece.Layer = layerName;
                    WallCommands.AddWallXData(tr, db, piece, wallType, t.Largeur, hauteur, t.AxePlat, t.Bulges);
                    btr.AppendEntity(piece);
                    tr.AddNewlyCreatedDBObject(piece, true);
                    if (poses != null) poses.Add(piece.ObjectId);
                    nbReplis++;
                }
            }

            foreach (double[] patch in patchs)
            {
                // Le patch fait partie du mur : il se remplit comme lui, sinon
                // l'élargissement laisserait un trou blanc dans l'épaisseur.
                Chemin anneauPatch = new Chemin
                {
                    Pts = patch,
                    Bulges = new double[patch.Length / 2]
                };
                if (Remplir(tr, btr, anneauPatch, calqueHachure, remplissage)) nbRemplissages++;

                Polyline pl = PolyligneFermee(patch);
                pl.Layer = layerName;
                // Le patch porte les XData du mur, lui aussi : sans elles la fusion ne
                // le reconnaitrait pas et le laisserait seul dans l'angle.
                WallCommands.AddWallXData(tr, db, pl, wallType, 0, hauteur, null);
                btr.AppendEntity(pl);
                tr.AddNewlyCreatedDBObject(pl, true);
                if (poses != null) poses.Add(pl.ObjectId);
            }

        }

        /// <summary>
        /// Le même remplissage, à partir d'une polyligne déjà au dessin — c'est ce dont
        /// la FUSION a besoin : son contour n'existe plus sous forme de `Chemin`, il
        /// sort de l'union faite par AutoCAD.
        /// </summary>
        internal static bool RemplirPolyligne(Transaction tr, BlockTableRecord btr,
                                              Polyline pl, string calque,
                                              RemplissageMur remplissage)
        {
            return RemplirPolyligne(tr, btr, pl, null, calque, remplissage);
        }

        /// <summary>
        /// Le même remplissage, avec les TROUS de cette polyligne — ce qu'il faut après
        /// une fusion qui a rendu un mur troué. Sans eux, le remplissage du nu extérieur
        /// noierait la pièce que le mur entoure.
        /// </summary>
        internal static bool RemplirPolyligne(Transaction tr, BlockTableRecord btr,
                                              Polyline pl, IList<Polyline> trous,
                                              string calque, RemplissageMur remplissage)
        {
            Chemin anneau = CheminDe(pl);
            if (anneau == null) return false;

            Chemin trou = null;
            if (trous != null && trous.Count > 0)
            {
                // Un seul trou est transmis au remplissage : c'est le cas d'un mur
                // fermé, qui n'en a qu'un. Les suivants sont dits plutôt que tus.
                trou = CheminDe(trous[0]);
            }
            return Remplir(tr, btr, anneau, calque, remplissage, trou);
        }

        /// <summary>Les sommets et bulges d'une polyligne fermée, ou null.</summary>
        private static Chemin CheminDe(Polyline pl)
        {
            if (pl == null || pl.NumberOfVertices < 3) return null;
            int n = pl.NumberOfVertices;
            Chemin c = new Chemin { Pts = new double[n * 2], Bulges = new double[n] };
            for (int i = 0; i < n; i++)
            {
                Point2d p = pl.GetPoint2dAt(i);
                c.Pts[2 * i] = p.X;
                c.Pts[2 * i + 1] = p.Y;
                c.Bulges[i] = pl.GetBulgeAt(i);
            }
            return c;
        }

        /// <summary>
        /// Pose le remplissage d'un contour sur le calque de hachures.
        ///
        /// Les bulges du contour sont transmis à `AppendLoop`, donc le remplissage suit
        /// les ARCS — sur un mur courbe, un contour hachuré à la corde se verrait.
        ///
        /// Rend faux quand il n'y a rien à poser, ou quand AutoCAD refuse (un contour qui
        /// se recoupe) : un mur sans remplissage vaut mieux qu'une commande qui échoue.
        /// </summary>
        private static bool Remplir(Transaction tr, BlockTableRecord btr, Chemin anneau,
                                    string calque, RemplissageMur remplissage)
        {
            return Remplir(tr, btr, anneau, calque, remplissage, null);
        }

        /// <summary>
        /// Le même remplissage avec un TROU : c'est ce qu'exige un mur fermé, dont
        /// l'anneau intérieur délimite une pièce qui ne doit pas être remplie.
        /// </summary>
        private static bool Remplir(Transaction tr, BlockTableRecord btr, Chemin anneau,
                                    string calque, RemplissageMur remplissage, Chemin trou)
        {
            string motif = HachureMurRules.Motif(remplissage);
            if (motif == null || anneau == null || anneau.NbPoints < 3) return false;

            try
            {
                Hatch h = new Hatch();
                h.SetDatabaseDefaults();
                h.Layer = calque;
                h.SetHatchPattern(HatchPatternType.PreDefined, motif);
                h.PatternScale = HachureMurRules.Echelle(remplissage);
                h.PatternAngle = HachureMurRules.Angle45;
                h.HatchStyle = HatchStyle.Normal;
                h.Associative = false;
                btr.AppendEntity(h);
                tr.AddNewlyCreatedDBObject(h, true);

                Point2dCollection pts = new Point2dCollection();
                DoubleCollection bulges = new DoubleCollection();
                int n = anneau.NbPoints;
                for (int i = 0; i < n; i++)
                {
                    pts.Add(new Point2d(anneau.Pts[2 * i], anneau.Pts[2 * i + 1]));
                    bulges.Add(anneau.Bulges != null && i < anneau.Bulges.Length
                               ? anneau.Bulges[i] : 0.0);
                }
                h.AppendLoop(HatchLoopTypes.Outermost, pts, bulges);

                if (trou != null && trou.NbPoints >= 3)
                {
                    Point2dCollection ptsTrou = new Point2dCollection();
                    DoubleCollection bulgesTrou = new DoubleCollection();
                    int m = trou.NbPoints;
                    for (int i = 0; i < m; i++)
                    {
                        ptsTrou.Add(new Point2d(trou.Pts[2 * i], trou.Pts[2 * i + 1]));
                        bulgesTrou.Add(trou.Bulges != null && i < trou.Bulges.Length
                                       ? trou.Bulges[i] : 0.0);
                    }
                    h.AppendLoop(HatchLoopTypes.Default, ptsTrou, bulgesTrou);
                }

                h.EvaluateHatch(true);
                return true;
            }
            catch (Autodesk.AutoCAD.Runtime.Exception)
            {
                return false;
            }
        }

        /// <summary>
        /// Polyligne FERMÉE à partir d'un anneau en coordonnées plates. Le dernier point
        /// ne répète pas le premier : c'est `Closed` qui ferme, ce qui évite un sommet en
        /// double et les hachures qui s'y perdent.
        /// </summary>
        internal static Polyline PolyligneFermee(double[] anneauPlat)
        {
            return PolyligneFermee(new Chemin
            {
                Pts = anneauPlat,
                Bulges = new double[anneauPlat.Length / 2]
            });
        }

        /// <summary>
        /// Polyligne FERMÉE avec ses arcs : le bulge d'indice `i` est celui du segment
        /// `i → i+1`, le dernier refermant sur le premier — la convention d'AutoCAD, que
        /// <see cref="MurRules.ContourTronconArc"/> respecte déjà.
        ///
        /// Un bulge perdu ici transformerait chaque arc en corde : le mur se dessinerait
        /// droit alors que son axe est courbe.
        /// </summary>
        internal static Polyline PolyligneFermee(Chemin anneau)
        {
            Polyline pl = new Polyline();
            pl.SetDatabaseDefaults();
            int n = anneau.NbPoints;
            for (int i = 0; i < n; i++)
            {
                double b = anneau.Bulges != null && i < anneau.Bulges.Length ? anneau.Bulges[i] : 0;
                pl.AddVertexAt(i, new Point2d(anneau.Pts[2 * i], anneau.Pts[2 * i + 1]), b, 0, 0);
            }
            pl.Closed = true;
            return pl;
        }

        /// <summary>
        /// Rectangle d'un seul segment — le repli quand le contour en onglet échoue.
        /// </summary>
        internal static Polyline RectangleDeSegment(Point3d p1, Point3d p2, double largeur)
        {
            double dx = p2.X - p1.X, dy = p2.Y - p1.Y;
            double len = System.Math.Sqrt(dx * dx + dy * dy);
            double hw = largeur / 2.0;
            double nx = -dy / len * hw, ny = dx / len * hw;

            Polyline pl = new Polyline();
            pl.SetDatabaseDefaults();
            pl.AddVertexAt(0, new Point2d(p1.X + nx, p1.Y + ny), 0, 0, 0);
            pl.AddVertexAt(1, new Point2d(p2.X + nx, p2.Y + ny), 0, 0, 0);
            pl.AddVertexAt(2, new Point2d(p2.X - nx, p2.Y - ny), 0, 0, 0);
            pl.AddVertexAt(3, new Point2d(p1.X - nx, p1.Y - ny), 0, 0, 0);
            pl.Closed = true;
            return pl;
        }
    }
}
