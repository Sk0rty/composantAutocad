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
                    // Les ANNEAUX D'ABORD, la hachure ensuite : elle est construite
                    // depuis ces entités, et renvoyée au fond par l'ordre d'affichage.
                    // Voir RemplirDepuisEntites, qui explique pourquoi la hachure ne se
                    // construit plus à partir de listes de points.
                    List<ObjectId> bagues = new List<ObjectId>();
                    foreach (Chemin bague in new[] { anneaux.Exterieur, anneaux.Interieur })
                    {
                        Polyline plBague = PolyligneFermee(bague);
                        plBague.Layer = layerName;
                        WallCommands.AddWallXData(tr, db, plBague, wallType, t.Largeur,
                                                  hauteur, t.AxePlat, t.Bulges);
                        btr.AppendEntity(plBague);
                        tr.AddNewlyCreatedDBObject(plBague, true);
                        bagues.Add(plBague.ObjectId);
                        if (poses != null) poses.Add(plBague.ObjectId);
                        nbContours++;
                    }

                    // L'anneau intérieur est le TROU : sans lui, un solide noierait la
                    // pièce que le mur entoure.
                    if (RemplirDepuisEntites(tr, db, btr, bagues[0],
                                             new List<ObjectId> { bagues[1] },
                                             calqueHachure, remplissage)) nbRemplissages++;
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
                    Polyline pl = PolyligneFermee(anneau);
                    pl.Layer = layerName;
                    WallCommands.AddWallXData(tr, db, pl, wallType, t.Largeur, hauteur, t.AxePlat, t.Bulges);
                    btr.AppendEntity(pl);
                    tr.AddNewlyCreatedDBObject(pl, true);
                    if (poses != null) poses.Add(pl.ObjectId);
                    nbContours++;

                    if (RemplirDepuisEntites(tr, db, btr, pl.ObjectId, null,
                                             calqueHachure, remplissage)) nbRemplissages++;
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

                    if (RemplirDepuisEntites(tr, db, btr, piece.ObjectId, null,
                                             calqueHachure, remplissage)) nbRemplissages++;
                }
            }

            foreach (double[] patch in patchs)
            {
                Polyline pl = PolyligneFermee(patch);
                pl.Layer = layerName;
                // Le patch porte les XData du mur, lui aussi : sans elles la fusion ne
                // le reconnaitrait pas et le laisserait seul dans l'angle.
                WallCommands.AddWallXData(tr, db, pl, wallType, 0, hauteur, null);
                btr.AppendEntity(pl);
                tr.AddNewlyCreatedDBObject(pl, true);
                if (poses != null) poses.Add(pl.ObjectId);

                // Le patch fait partie du mur : il se remplit comme lui, sinon
                // l'élargissement laisserait un trou blanc dans l'épaisseur.
                if (RemplirDepuisEntites(tr, db, btr, pl.ObjectId, null,
                                         calqueHachure, remplissage)) nbRemplissages++;
            }

        }

        /// <summary>
        /// Le remplissage d'une polyligne déjà au dessin, avec ses TROUS éventuels —
        /// c'est ce dont la FUSION a besoin : ses contours sortent de l'union faite par
        /// AutoCAD, et n'existent que sous forme d'entités.
        /// </summary>
        internal static bool RemplirPolyligne(Transaction tr, BlockTableRecord btr,
                                              Polyline pl, string calque,
                                              RemplissageMur remplissage)
        {
            return RemplirPolyligne(tr, btr, pl, null, calque, remplissage);
        }

        /// <summary>La même, avec les trous de ce contour.</summary>
        internal static bool RemplirPolyligne(Transaction tr, BlockTableRecord btr,
                                              Polyline pl, IList<Polyline> trous,
                                              string calque, RemplissageMur remplissage)
        {
            if (pl == null || pl.IsErased) return false;
            List<ObjectId> ids = null;
            if (trous != null)
            {
                ids = new List<ObjectId>();
                foreach (Polyline p in trous)
                {
                    if (p != null && !p.IsErased) ids.Add(p.ObjectId);
                }
            }
            return RemplirDepuisEntites(tr, pl.Database, btr, pl.ObjectId, ids,
                                        calque, remplissage);
        }

        /// <summary>
        /// **Pose le remplissage d'un mur à partir des CONTOURS EUX-MÊMES.**
        ///
        /// C'était fait autrement, et cela se voyait : la hachure était construite en
        /// lui passant des listes de points et de bulges — le contour, puis le trou.
        /// Sur un motif `SOLID`, AutoCAD en tirait par endroits une frontière croisée,
        /// et le plan portait des coins blancs en triangle au lieu d'une épaisseur
        /// pleine. Construire la hachure depuis les **entités** laisse AutoCAD lire les
        /// courbes et détecter les îlots lui-même, ce qui est son métier.
        ///
        /// Trois points comptent, et chacun a sa raison :
        ///
        ///   • la hachure est posée **après** les contours, parce qu'elle a besoin de
        ///     leurs identifiants — ils doivent donc déjà être dans la base ;
        ///   • elle est aussitôt renvoyée **au fond** par l'ordre d'affichage. Sans
        ///     cela, un solide posé en dernier masquerait le trait du mur, qui est
        ///     justement ce qu'on regarde ;
        ///   • elle n'est **pas associative**. Un mur fusionné voit ses contours
        ///     effacés et remplacés ; une hachure accrochée à un contour disparu est
        ///     une hachure orpheline, et la fusion efface déjà les anciennes.
        ///
        /// Rend faux quand il n'y a rien à poser ou quand AutoCAD refuse — un mur sans
        /// remplissage vaut mieux qu'une commande qui échoue.
        /// </summary>
        internal static bool RemplirDepuisEntites(Transaction tr, Database db,
                                                  BlockTableRecord btr,
                                                  ObjectId contour, IList<ObjectId> trous,
                                                  string calque, RemplissageMur remplissage)
        {
            string motif = HachureMurRules.Motif(remplissage);
            if (motif == null || contour.IsNull) return false;

            // **Un mur TROUÉ passe d'abord par le trou de serrure.** La détection
            // d'îlots d'AutoCAD est la voie normale, et elle a échoué trois fois à
            // l'essai — pièce noyée de solide, coins blancs en triangle. Une bande
            // tracée en UNE SEULE frontière ne lui demande plus rien, et le banc
            // vérifie qu'elle a exactement l'aire de la matière. La voie par îlots
            // reste le repli, parce qu'elle rend une hachure qu'AutoCAD sait
            // réévaluer ; elle n'est simplement plus sur le chemin critique.
            if (trous != null && trous.Count > 0
                && RemplirEnUneBoucle(tr, btr, contour, trous, calque, remplissage))
            {
                return true;
            }

            int attendues = 1 + (trous == null ? 0 : trous.Count);
            Hatch h = null;
            try
            {
                h = new Hatch();
                h.SetDatabaseDefaults();
                h.Layer = calque;
                h.SetHatchPattern(HatchPatternType.PreDefined, motif);
                h.PatternScale = HachureMurRules.Echelle(remplissage);
                h.PatternAngle = HachureMurRules.Angle45;
                h.HatchStyle = HatchStyle.Normal;
                // Associative AVANT les boucles : c'est la recette qui marche quand
                // elles sont données par entités, et c'est aussi ce qui permet à
                // AutoCAD de détecter les îlots lui-même.
                h.Associative = true;
                btr.AppendEntity(h);
                tr.AddNewlyCreatedDBObject(h, true);

                h.AppendLoop(HatchLoopTypes.Outermost,
                             new ObjectIdCollection(new[] { contour }));

                if (trous != null)
                {
                    foreach (ObjectId idTrou in trous)
                    {
                        if (idTrou.IsNull) { attendues--; continue; }
                        h.AppendLoop(HatchLoopTypes.Default,
                                     new ObjectIdCollection(new[] { idTrou }));
                    }
                }

                h.EvaluateHatch(true);

                // **Le contrôle qui manquait.** Si une boucle de TROU n'a pas été prise,
                // la hachure couvre tout le contour extérieur — c'est-à-dire la pièce
                // que le mur entoure. Une pièce noyée de solide est pire que pas de
                // remplissage du tout : on efface et on le dit.
                if (h.NumberOfLoops != attendues)
                {
                    // Le trou de serrure a deja ete tente plus haut quand il y a des
                    // trous : inutile d'y retourner, on n'aurait pas un autre resultat.
                    h.Erase();
                    return false;
                }

                AuFond(tr, btr, h.ObjectId);
                return true;
            }
            catch (System.Exception)
            {
                // Une hachure A MOITIE CONSTRUITE restait dans le dessin : son contour
                // extérieur était déjà posé, son trou non, et elle remplissait la pièce
                // par-dessus tout le reste. Elle s'efface, et le repli prend la main.
                try
                {
                    if (h != null && !h.ObjectId.IsNull && !h.IsErased) h.Erase();
                }
                catch (System.Exception) { }
                return false;
            }
        }

        /// <summary>
        /// **Le repli déterministe : la bande en UNE SEULE boucle.**
        ///
        /// Quand la détection d'îlots d'AutoCAD ne rend pas le compte de boucles
        /// attendu, on cesse de la lui demander : la frontière est tracée en trou de
        /// serrure par <see cref="MurRules.BandeEnUneBoucle"/> — le tour du nu
        /// extérieur, un pont vers le trou, son tour en sens inverse, le retour par le
        /// même pont. Une seule boucle, donc plus rien à détecter.
        ///
        /// Ce chemin-là passe par des POINTS, et c'est voulu : la boucle n'existe dans
        /// aucune entité du dessin, elle est calculée.
        /// </summary>
        private static bool RemplirEnUneBoucle(Transaction tr, BlockTableRecord btr,
                                               ObjectId contour, IList<ObjectId> trous,
                                               string calque, RemplissageMur remplissage)
        {
            string motif = HachureMurRules.Motif(remplissage);
            if (motif == null || contour.IsNull) return false;

            Hatch h = null;
            try
            {
                Chemin dehors = CheminDe(tr.GetObject(contour, OpenMode.ForRead) as Polyline);
                if (dehors == null) return false;

                List<Chemin> dedans = new List<Chemin>();
                if (trous != null)
                {
                    foreach (ObjectId idTrou in trous)
                    {
                        if (idTrou.IsNull) continue;
                        Chemin c = CheminDe(tr.GetObject(idTrou, OpenMode.ForRead) as Polyline);
                        if (c != null) dedans.Add(c);
                    }
                }

                Chemin bande = MurRules.BandeEnUneBoucle(dehors, dedans);
                if (bande == null || bande.NbPoints < 3) return false;

                h = new Hatch();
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
                for (int i = 0; i < bande.NbPoints; i++)
                {
                    pts.Add(new Point2d(bande.Pts[2 * i], bande.Pts[2 * i + 1]));
                    bulges.Add(bande.Bulges != null && i < bande.Bulges.Length
                               ? bande.Bulges[i] : 0.0);
                }
                h.AppendLoop(HatchLoopTypes.Outermost, pts, bulges);
                h.EvaluateHatch(true);
                AuFond(tr, btr, h.ObjectId);
                return true;
            }
            catch (System.Exception)
            {
                try
                {
                    if (h != null && !h.ObjectId.IsNull && !h.IsErased) h.Erase();
                }
                catch (System.Exception) { }
                return false;
            }
        }

        /// <summary>Les sommets et bulges d'une polyligne fermée, ou null.</summary>
        private static Chemin CheminDe(Polyline pl)
        {
            if (pl == null || pl.IsErased || pl.NumberOfVertices < 3) return null;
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
        /// Renvoie une entité au fond de l'ordre d'affichage. C'est ce qui permet de
        /// poser la hachure APRÈS son contour sans que le solide ne masque le trait.
        /// Un échec est sans conséquence : le dessin reste juste, seul l'ordre change.
        /// </summary>
        private static void AuFond(Transaction tr, BlockTableRecord btr, ObjectId id)
        {
            if (id.IsNull) return;
            try
            {
                DrawOrderTable dot =
                    tr.GetObject(btr.DrawOrderTableId, OpenMode.ForWrite) as DrawOrderTable;
                if (dot == null) return;
                dot.MoveToBottom(new ObjectIdCollection(new[] { id }));
            }
            catch (Autodesk.AutoCAD.Runtime.Exception)
            {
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
