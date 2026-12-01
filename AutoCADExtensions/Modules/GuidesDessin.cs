using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.GraphicsInterface;
// `Polyline` existe dans les deux espaces de noms ci-dessus ; ici c'est toujours
// l'entite de la base, jamais la primitive graphique.
using Polyline = Autodesk.AutoCAD.DatabaseServices.Polyline;
using AutoCADExtensions.Modules.Batiment;
using System;
using System.Collections.Generic;

namespace AutoCADExtensions.Modules
{
    /// <summary>
    /// Côté AutoCAD des lignes de guidage : ce qu'on récolte dans le dessin, et le
    /// <see cref="DrawJig"/> qui affiche les guides pendant que la souris bouge.
    ///
    /// Toutes les DÉCISIONS sont dans <see cref="GuidesRules"/>, qui est pur et testé.
    /// Ce fichier ne fait que lire la base, appeler les règles, et dessiner.
    /// </summary>
    internal static class GuidesDessin
    {
        /// <summary>Vert — la couleur du repérage d'AutoCAD, donc celle qu'on attend.</summary>
        private const short CouleurGuide = 3;

        /// <summary>Jaune pour l'aperçu du tracé en cours.</summary>
        private const short CouleurApercu = 2;

        /// <summary>Nombre de cordes de l'aperçu d'un arc (l'aperçu seulement).</summary>
        private const int CordesApercu = 24;

        // ═════════════════════════════════════════════════════════════════════════
        // Récolte
        // ═════════════════════════════════════════════════════════════════════════

        /// <summary>
        /// Récolte les faces droites du dessin : polylignes et lignes de l'espace objet,
        /// sur les calques VISIBLES.
        ///
        /// Deux choix à ne pas « corriger » :
        ///
        ///   • **les calques gelés ou éteints sont ignorés.** S'accrocher à une géométrie
        ///     qu'on ne voit pas est déroutant : le point saute, et rien à l'écran ne dit
        ///     pourquoi ;
        ///   • **les segments en ARC sont ignorés.** L'app devait filtrer les cordes de
        ///     tessellation de ses emprises par une règle de parallélisme ; ici la
        ///     polyligne dessinée porte de VRAIS arcs, donc il suffit de les sauter. Une
        ///     face courbe n'a de toute façon ni direction ni prolongement uniques.
        /// </summary>
        internal static Aides Recolter(Transaction tr, Database db)
        {
            GuidesRules.Recolte r = new GuidesRules.Recolte();
            Dictionary<string, bool> visible = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

            BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
            BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);
            LayerTable lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);

            foreach (ObjectId id in btr)
            {
                if (r.Plein) break;

                Entity ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                if (ent == null) continue;

                bool ok;
                if (!visible.TryGetValue(ent.Layer, out ok))
                {
                    ok = CalqueVisible(tr, lt, ent.Layer);
                    visible[ent.Layer] = ok;
                }
                if (!ok) continue;

                Polyline pl = ent as Polyline;
                if (pl != null) { AjoutePolyligne(r, pl); continue; }

                Line ln = ent as Line;
                if (ln != null)
                {
                    r.Ajoute(ln.StartPoint.X, ln.StartPoint.Y, ln.EndPoint.X, ln.EndPoint.Y);
                }
            }
            return r.Terminer();
        }

        private static bool CalqueVisible(Transaction tr, LayerTable lt, string nom)
        {
            if (string.IsNullOrEmpty(nom) || !lt.Has(nom)) return true;
            LayerTableRecord ltr = tr.GetObject(lt[nom], OpenMode.ForRead) as LayerTableRecord;
            if (ltr == null) return true;
            return !ltr.IsFrozen && !ltr.IsOff;
        }

        private static void AjoutePolyligne(GuidesRules.Recolte r, Polyline pl)
        {
            int n = pl.NumberOfVertices;
            if (n < 2) return;
            int nseg = pl.Closed ? n : n - 1;
            for (int i = 0; i < nseg; i++)
            {
                if (r.Plein) return;
                if (Math.Abs(pl.GetBulgeAt(i)) >= MurArc.EpsBulge) continue;   // arc : sauté
                Point2d a = pl.GetPoint2dAt(i);
                Point2d b = pl.GetPoint2dAt((i + 1) % n);
                r.Ajoute(a.X, a.Y, b.X, b.Y);
            }
        }

        /// <summary>Hauteur de la vue courante, pour la tolérance ; 0 si indisponible.</summary>
        internal static double HauteurVue(Editor ed)
        {
            try
            {
                using (ViewTableRecord vue = ed.GetCurrentView())
                {
                    return vue == null ? 0 : vue.Height;
                }
            }
            catch (Autodesk.AutoCAD.Runtime.Exception)
            {
                return 0;
            }
        }

        // ═════════════════════════════════════════════════════════════════════════
        // Le jig
        // ═════════════════════════════════════════════════════════════════════════

        /// <summary>Ce que la saisie a rendu.</summary>
        internal enum Issue { Point, MotCle, Terminer, Annuler }

        /// <summary>
        /// De quoi dessiner, pendant le tracé, le mur **avec sa largeur** : une largeur
        /// par segment déjà posé, celle du segment en cours, et la justification qui
        /// décale l'axe. Null pour les tracés qui n'ont pas d'épaisseur — une
        /// canalisation, une clôture —, qui gardent l'aperçu en ligne.
        /// </summary>
        internal sealed class ApercuEpaisseur
        {
            /// <summary>Largeur de chaque segment déjà posé (m).</summary>
            internal double[] Largeurs;
            /// <summary>Largeur du segment en cours de tracé (m).</summary>
            internal double LargeurCourante;
            /// <summary>La justification du mur : elle décale l'axe, donc l'aperçu.</summary>
            internal Justification Just;
            /// <summary>Justification inversée.</summary>
            internal bool Inverse;
        }

        /// <summary>
        /// Saisie d'un point avec aperçu dynamique : les guides s'affichent pendant que la
        /// souris bouge, et le point rendu est DÉJÀ ajusté.
        ///
        /// Un jig est la seule façon d'y arriver — une invite `GetPoint` ne rend la main
        /// qu'une fois le clic fait, trop tard pour montrer quoi que ce soit.
        /// </summary>
        internal sealed class JigPoint : DrawJig
        {
            private readonly bool _aAncre;
            private readonly Point3d _ancre;
            private readonly Aides _aides;
            private readonly double _tol;
            private readonly bool _modeArc;
            private readonly string _invite;
            private readonly string[] _mots;
            private readonly bool _permetEntree;

            // Le tracé déjà posé, pour que l'utilisateur voie le mur se former.
            private readonly double[] _tracePlat;
            private readonly double[] _traceBulges;

            // Tangente au bout du tracé, pour l'aperçu de l'arc en mode arc.
            private readonly bool _aTangente;
            private readonly double _tangente;

            /// <summary>
            /// De quoi dessiner le mur AVEC SA LARGEUR pendant le tracé, ou null pour
            /// n'afficher que l'axe. Demandé à l'essai : « je souhaite, lorsque je
            /// dessine, avoir la vision du mur avec sa largeur ».
            /// </summary>
            private readonly ApercuEpaisseur _epaisseur;

            private Point3d _brut;
            private bool _premierPassage = true;

            /// <summary>Le point ajusté, valide quand l'issue est <see cref="Issue.Point"/>.</summary>
            internal Point3d Point;
            /// <summary>Ce que les aides ont fait, pour l'afficher en ligne de commande.</summary>
            internal Ajustement Ajust;
            /// <summary>Le mot-clé saisi, ou null.</summary>
            internal string MotCle;
            /// <summary>Comment la saisie s'est terminée.</summary>
            internal Issue Resultat = Issue.Annuler;

            internal JigPoint(bool aAncre, Point3d ancre, Aides aides, double tol, bool modeArc,
                              string invite, string[] mots, bool permetEntree,
                              double[] tracePlat, double[] traceBulges,
                              bool aTangente, double tangente)
                : this(aAncre, ancre, aides, tol, modeArc, invite, mots,
                       permetEntree, tracePlat, traceBulges, aTangente, tangente, null)
            {
            }

            internal JigPoint(bool aAncre, Point3d ancre, Aides aides, double tol, bool modeArc,
                              string invite, string[] mots, bool permetEntree,
                              double[] tracePlat, double[] traceBulges,
                              bool aTangente, double tangente, ApercuEpaisseur epaisseur)
            {
                _epaisseur = epaisseur;
                _aAncre = aAncre;
                _ancre = ancre;
                _aides = aides;
                _tol = tol;
                _modeArc = modeArc;
                _invite = invite;
                _mots = mots ?? new string[0];
                _permetEntree = permetEntree;
                _tracePlat = tracePlat;
                _traceBulges = traceBulges;
                _aTangente = aTangente;
                _tangente = tangente;
                Point = ancre;
            }

            protected override SamplerStatus Sampler(JigPrompts prompts)
            {
                JigPromptPointOptions opts = new JigPromptPointOptions();
                // **Pas de `AcceptMouseUpAsPoint`**, et c'est le correctif d'un défaut
                // signalé à l'essai : « au départ quand je lance la fonction tu me
                // sélectionnes le premier point alors que je n'ai encore cliqué nulle
                // part, de plus des clics non voulus s'effectuent sans mon accord ».
                //
                // Ce drapeau fait accepter un RELÂCHEMENT de bouton comme un point. Le
                // bouton relâché après le clic qui a lancé la commande — depuis un menu,
                // un ruban, une palette — tombe alors dans le jig et pose un sommet que
                // personne n'a demandé ; et comme le clic suivant est pris à l'ENFONCEMENT
                // par le jig en cours, son relâchement est pris par le jig d'après : un
                // clic donne DEUX sommets. C'est ce qui fabrique les éperons qu'on voit
                // dans les angles.
                //
                // Il n'a de sens que pour un jig de GLISSEMENT (presser, traîner,
                // relâcher). Ici on acquiert un point : seul un vrai clic doit compter.
                opts.UserInputControls = UserInputControls.Accept3dCoordinates
                                       | UserInputControls.GovernedByOrthoMode;
                if (_permetEntree)
                    opts.UserInputControls |= UserInputControls.NullResponseAccepted;
                // **Pas de `SetMessageAndKeywords`.** Cette méthode RELIT la liste
                // entre crochets du message et exige qu'elle corresponde, mot pour mot,
                // à la liste globale ; quand son analyse ne retrouve pas son compte elle
                // lève une `ArgumentException` — « Mismatched number of global and local
                // keywords ». CANALISATION, avec ses dix mots-clés, tombait dessus et la
                // commande mourait avant le premier point.
                //
                // Les mots-clés passent donc par la COLLECTION, comme dans l'invite
                // simple : c'est AutoCAD qui compose les crochets, et il n'y a plus deux
                // listes à faire concorder.
                opts.Message = _invite;
                foreach (string mot in _mots)
                {
                    if (!string.IsNullOrWhiteSpace(mot)) opts.Keywords.Add(mot);
                }
                if (_aAncre)
                {
                    opts.UseBasePoint = true;
                    opts.BasePoint = _ancre;
                }

                PromptPointResult res = prompts.AcquirePoint(opts);

                // Un mot-clé arrête le jig : on le remonte à l'appelant, qui rouvre une
                // saisie après avoir traité l'option. Remonter par un champ plutôt que par
                // le retour de `Drag` évite de dépendre d'un comportement que je ne peux
                // pas essayer ici.
                if (res.Status == PromptStatus.Keyword)
                {
                    MotCle = res.StringResult;
                    Resultat = Issue.MotCle;
                    return SamplerStatus.Cancel;
                }
                if (res.Status == PromptStatus.None)
                {
                    // Entrée : terminer le tracé — à ne pas confondre avec Échap.
                    Resultat = Issue.Terminer;
                    return SamplerStatus.Cancel;
                }
                if (res.Status != PromptStatus.OK)
                {
                    Resultat = Issue.Annuler;
                    return SamplerStatus.Cancel;
                }

                if (!_premierPassage && res.Value.DistanceTo(_brut) < 1e-9)
                    return SamplerStatus.NoChange;
                _premierPassage = false;
                _brut = res.Value;

                Ajust = GuidesRules.Appliquer(_aAncre, _ancre.X, _ancre.Y, _brut.X, _brut.Y,
                                              _aides, _tol, _modeArc, GuidesRules.AngleDeg);
                Point = new Point3d(Ajust.X, Ajust.Y, 0);
                Resultat = Issue.Point;
                return SamplerStatus.OK;
            }

            protected override bool WorldDraw(WorldDraw draw)
            {
                short avant = draw.SubEntityTraits.Color;

                // Le tracé déjà posé, pour voir le mur se former.
                draw.SubEntityTraits.Color = CouleurApercu;
                if (_tracePlat != null)
                {
                    int np = _tracePlat.Length / 2;
                    for (int i = 0; i + 1 < np; i++)
                    {
                        double b = _traceBulges != null && i < _traceBulges.Length ? _traceBulges[i] : 0;
                        DessineSegment(draw,
                            _tracePlat[2 * i], _tracePlat[2 * i + 1],
                            _tracePlat[2 * i + 2], _tracePlat[2 * i + 3], b);
                    }
                }

                // Le segment en cours.
                double bulgeEnCours = 0;
                if (_aAncre && Ajust != null)
                {
                    if (_modeArc && _aTangente)
                    {
                        bulgeEnCours = MurArc.BulgeTangent(_ancre.X, _ancre.Y, _tangente,
                                                           Ajust.X, Ajust.Y);
                    }
                    DessineSegment(draw, _ancre.X, _ancre.Y, Ajust.X, Ajust.Y, bulgeEnCours);
                }

                // ── LE MUR AVEC SA LARGEUR ──────────────────────────────────────
                // Les deux faces, calculées par les MÊMES règles que le mur final :
                // un aperçu qui se dessinerait autrement mentirait, et c'est le genre
                // de mensonge qu'on ne découvre qu'après le clic.
                if (_epaisseur != null && _aAncre && Ajust != null)
                {
                    DessineEpaisseur(draw, bulgeEnCours);
                }

                // Les guides, par-dessus.
                if (Ajust != null && Ajust.Guides.Count > 0)
                {
                    draw.SubEntityTraits.Color = CouleurGuide;
                    for (int i = 0; i < Ajust.Guides.Count; i++)
                    {
                        Guide g = Ajust.Guides[i];
                        draw.Geometry.WorldLine(new Point3d(g.Ax, g.Ay, 0),
                                                new Point3d(g.Bx, g.By, 0));
                        // Un repère au point de référence : sans lui, on voit une ligne
                        // verte sans savoir de quoi elle vient.
                        if (g.Type != TypeGuide.Direction) Croix(draw, g.Ax, g.Ay);
                    }
                }

                draw.SubEntityTraits.Color = avant;
                return true;
            }

            /// <summary>
            /// Les deux faces du mur en cours de tracé, contour par contour.
            ///
            /// Le tracé provisoire est celui déjà posé PLUS le point sous la souris ; il
            /// passe par <see cref="MurRules.DecouperTroncons"/> et les contours, c'est-à-dire
            /// par le chemin exact du dessin final, justification comprise. Un aperçu qui
            /// recalculerait l'épaisseur à sa façon finirait par ne plus montrer le mur
            /// qu'on obtient.
            ///
            /// Tout échec est silencieux : l'aperçu n'est qu'un aperçu, et une largeur
            /// impossible à contourer pendant un mouvement de souris ne doit pas faire
            /// clignoter un message ni arrêter le jig.
            /// </summary>
            private void DessineEpaisseur(WorldDraw draw, double bulgeEnCours)
            {
                try
                {
                    int np = _tracePlat.Length / 2;
                    double[] axe = new double[(np + 1) * 2];
                    Array.Copy(_tracePlat, axe, _tracePlat.Length);
                    axe[2 * np] = Ajust.X;
                    axe[2 * np + 1] = Ajust.Y;

                    int nseg = np;                       // un segment de plus que le posé
                    double[] bulges = new double[nseg];
                    for (int i = 0; i + 1 < nseg; i++)
                    {
                        bulges[i] = _traceBulges != null && i < _traceBulges.Length
                                    ? _traceBulges[i] : 0;
                    }
                    bulges[nseg - 1] = bulgeEnCours;

                    double[] largeurs = new double[nseg];
                    for (int i = 0; i < nseg; i++)
                    {
                        largeurs[i] = _epaisseur.Largeurs != null && i < _epaisseur.Largeurs.Length
                                      ? _epaisseur.Largeurs[i] : _epaisseur.LargeurCourante;
                    }
                    largeurs[nseg - 1] = _epaisseur.LargeurCourante;

                    List<MurRules.Troncon> troncons = MurRules.DecouperTroncons(
                        axe, bulges, largeurs, null, _epaisseur.Just, _epaisseur.Inverse);
                    if (troncons == null) return;

                    foreach (MurRules.Troncon t in troncons)
                    {
                        MurRules.AnneauxFermes fermes =
                            MurRules.ContourFerme(t.AxePlat, t.Bulges, t.Largeur);
                        if (fermes != null)
                        {
                            DessineAnneau(draw, fermes.Exterieur);
                            DessineAnneau(draw, fermes.Interieur);
                            continue;
                        }
                        DessineAnneau(draw, MurRules.ContourTronconArc(
                            t.AxePlat, t.Bulges, t.Largeur));
                    }
                }
                catch (System.Exception)
                {
                    // Un aperçu rate en silence : le tracé, lui, continue.
                }
            }

            /// <summary>Un contour fermé de l'aperçu, bulges compris.</summary>
            private static void DessineAnneau(WorldDraw draw, Chemin anneau)
            {
                if (anneau == null || anneau.NbPoints < 3) return;
                int n = anneau.NbPoints;
                for (int i = 0; i < n; i++)
                {
                    int j = (i + 1) % n;
                    double b = anneau.Bulges != null && i < anneau.Bulges.Length
                               ? anneau.Bulges[i] : 0;
                    DessineSegment(draw, anneau.Pts[2 * i], anneau.Pts[2 * i + 1],
                                   anneau.Pts[2 * j], anneau.Pts[2 * j + 1], b);
                }
            }

            /// <summary>
            /// Un segment de l'aperçu. Un arc y est tessellé en cordes : c'est l'APERÇU
            /// seulement — la polyligne finalement écrite porte de vrais bulges.
            /// </summary>
            private static void DessineSegment(WorldDraw draw, double ax, double ay,
                                               double bx, double by, double bulge)
            {
                if (Math.Abs(bulge) < MurArc.EpsBulge)
                {
                    draw.Geometry.WorldLine(new Point3d(ax, ay, 0), new Point3d(bx, by, 0));
                    return;
                }

                double cx, cy, r, a0, sweep;
                MurArc.DonneesArc(ax, ay, bx, by, bulge, out cx, out cy, out r, out a0, out sweep);
                double px = ax, py = ay;
                for (int k = 1; k <= CordesApercu; k++)
                {
                    double ang = a0 + sweep * k / CordesApercu;
                    double qx = cx + r * Math.Cos(ang), qy = cy + r * Math.Sin(ang);
                    draw.Geometry.WorldLine(new Point3d(px, py, 0), new Point3d(qx, qy, 0));
                    px = qx; py = qy;
                }
            }

            /// <summary>Petite croix dimensionnée sur la tolérance, donc stable au zoom.</summary>
            private void Croix(WorldDraw draw, double x, double y)
            {
                double d = _tol > 0 ? _tol / 3.0 : 0;
                if (d <= 0) return;
                draw.Geometry.WorldLine(new Point3d(x - d, y, 0), new Point3d(x + d, y, 0));
                draw.Geometry.WorldLine(new Point3d(x, y - d, 0), new Point3d(x, y + d, 0));
            }
        }
    }
}
