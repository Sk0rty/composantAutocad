using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using AutoCADExtensions.Modules.Batiment;
using System;
using System.Collections.Generic;

namespace AutoCADExtensions.Modules
{
    /// <summary>
    /// Saisie d'un point de tracé, partagée par **toutes** les commandes qui tracent :
    /// murs, murets, clôtures, bordures et canalisations.
    ///
    /// Trois commandes avaient besoin du même enchaînement — aperçu dynamique avec guides,
    /// repli sur l'invite simple, mode arc tangent au segment précédent — et une copie par
    /// commande aurait fini par divergir. Ce qui reste PROPRE à chaque commande, ce sont
    /// ses mots-clés et ce qu'elle en fait : la boucle elle-même ne se partage pas, parce
    /// qu'un mur porte une largeur et une justification dont une clôture n'a aucun usage.
    /// </summary>
    internal static class SaisiePoint
    {
        /// <summary>
        /// Aides de tracé actives, pour toutes les commandes qui tracent. Actives par
        /// défaut : elles aident plus qu'elles ne gênent, et la touche `G` les coupe en un
        /// geste.
        ///
        /// Le réglage vivait dans `WallConfig`, ce qui n'avait plus de sens dès que trois
        /// commandes le partageaient ; `WallConfig.Guides` y délègue désormais, pour que
        /// `MURCONFIG` continue de le régler.
        /// </summary>
        internal static bool GuidesActives = true;

        /// <summary>Ce qu'une saisie a rendu.</summary>
        internal struct Resultat
        {
            internal GuidesDessin.Issue Quoi;
            internal Point3d Point;
            internal string MotCle;
            /// <summary>Ce que les aides ont accroché, ou null.</summary>
            internal Ajustement Ajust;
        }

        /// <summary>
        /// L'état des aides de tracé pour une commande : récolté UNE FOIS, parce qu'un
        /// mouvement de souris doit coûter un parcours de la récolte, pas un parcours du
        /// dessin.
        /// </summary>
        internal sealed class ContexteAides
        {
            internal bool Actives;
            internal Aides Aides;
            internal double Tolerance;

            internal ContexteAides(bool actives) { Actives = actives; }

            /// <summary>Récolte (ou re-récolte) les aides et la tolérance de la vue.</summary>
            internal void Recolter(Editor ed, Database db)
            {
                Aides = null;
                Tolerance = 0;
                if (!Actives) return;

                using (Transaction tr = db.TransactionManager.StartTransaction())
                {
                    try { Aides = GuidesDessin.Recolter(tr, db); }
                    catch (Autodesk.AutoCAD.Runtime.Exception) { Aides = null; }
                    tr.Abort();                      // lecture seule
                }
                Tolerance = GuidesRules.Tolerance(GuidesDessin.HauteurVue(ed));
            }

            /// <summary>Bascule les aides et récolte si on les rallume. Rend le nouvel état.</summary>
            internal bool Basculer(Editor ed, Database db)
            {
                Actives = !Actives;
                if (Actives) Recolter(ed, db);
                else { Aides = null; Tolerance = 0; }
                return Actives;
            }

            /// <summary>Dit ce que la récolte a trouvé, et le dit quand elle n'a rien trouvé.</summary>
            internal void Annoncer(Editor ed)
            {
                if (!Actives)
                {
                    ed.WriteMessage("\n  Aides de tracé DÉSACTIVÉES.");
                    return;
                }
                if (Aides == null)
                {
                    ed.WriteMessage("\n  Aides de tracé : récolte impossible, elles resteront inertes.");
                    return;
                }
                ed.WriteMessage($"\n  Aides de tracé : {Aides.Directions.Length} direction(s),"
                    + $" {Aides.NbPoints} point(s) clé(s), {Aides.NbSegments} face(s)"
                    + (Tolerance > 0 ? $" · tolérance {Tolerance:0.###} m"
                                     : " · vue inconnue, alignements inertes"));
                if (Aides.Tronque)
                {
                    ed.WriteMessage($"\n  (dessin très fourni : récolte écourtée à"
                        + $" {GuidesRules.MaxSegments} faces)");
                }
            }
        }

        /// <summary>
        /// Saisit un point, avec l'aperçu dynamique si les aides sont actives.
        ///
        /// Deux chemins, et c'est voulu : avec les aides on passe par un
        /// <see cref="GuidesDessin.JigPoint"/>, seul moyen de MONTRER les guides pendant que
        /// la souris bouge ; sans elles on garde l'invite `GetPoint`, qui est éprouvée. Si
        /// le jig échoue, on retombe sur l'invite plutôt que de perdre le tracé en cours.
        /// </summary>
        internal static Resultat Demander(Editor ed, string invite, IList<string> mots,
                                          bool permetEntree, IList<Point3d> points,
                                          IList<double> bulges, ContexteAides ctx, bool modeArc)
        {
            return Demander(ed, invite, mots, permetEntree, points, bulges, ctx, modeArc, null);
        }

        /// <summary>
        /// La même saisie, en montrant le tracé **avec son épaisseur** quand l'appelant
        /// en a une. C'est ce que demandait l'essai pour les murs ; une canalisation ou
        /// une clôture passent null et gardent l'aperçu en ligne.
        /// </summary>
        internal static Resultat Demander(Editor ed, string invite, IList<string> mots,
                                          bool permetEntree, IList<Point3d> points,
                                          IList<double> bulges, ContexteAides ctx, bool modeArc,
                                          GuidesDessin.ApercuEpaisseur epaisseur)
        {
            Resultat res = new Resultat { Quoi = GuidesDessin.Issue.Annuler };

            bool aAncre = points.Count > 0;
            Point3d ancre = aAncre ? points[points.Count - 1] : Point3d.Origin;
            bool avecAides = ctx != null && ctx.Actives && ctx.Aides != null;

            if (!avecAides)
            {
                PromptPointOptions ppo = new PromptPointOptions("\n" + invite);
                for (int i = 0; i < mots.Count; i++) ppo.Keywords.Add(mots[i]);
                ppo.AllowNone = permetEntree;
                if (aAncre)
                {
                    ppo.UseBasePoint = true;
                    ppo.BasePoint = ancre;
                    ppo.UseDashedLine = true;
                }

                PromptPointResult ppr = ed.GetPoint(ppo);
                if (ppr.Status == PromptStatus.None) res.Quoi = GuidesDessin.Issue.Terminer;
                else if (ppr.Status == PromptStatus.Keyword)
                {
                    res.Quoi = GuidesDessin.Issue.MotCle;
                    res.MotCle = ppr.StringResult;
                }
                else if (ppr.Status == PromptStatus.OK)
                {
                    res.Quoi = GuidesDessin.Issue.Point;
                    res.Point = ppr.Value;
                }
                return res;
            }

            double[] plat = new double[points.Count * 2];
            for (int i = 0; i < points.Count; i++)
            {
                plat[2 * i] = points[i].X;
                plat[2 * i + 1] = points[i].Y;
            }

            // La tangente au bout du tracé, pour l'aperçu de l'arc.
            bool aTangente = false;
            double tangente = 0;
            if (points.Count >= 2)
            {
                Point3d av = points[points.Count - 2];
                double bPrec = bulges.Count >= 1 ? bulges[bulges.Count - 1] : 0;
                tangente = MurArc.TangenteFin(av.X, av.Y, ancre.X, ancre.Y, bPrec);
                aTangente = true;
            }

            // Les aides, plus les faces du tracé EN COURS : c'est ce qui permet de
            // refermer sur l'alignement de son premier point.
            double[] bulgesPlat = new double[bulges.Count];
            for (int i = 0; i < bulges.Count; i++) bulgesPlat[i] = bulges[i];
            Aides vives = GuidesRules.Augmenter(ctx.Aides, plat, bulgesPlat);

            string[] tab = new string[mots.Count];
            for (int i = 0; i < mots.Count; i++) tab[i] = mots[i];

            GuidesDessin.JigPoint jig = new GuidesDessin.JigPoint(
                aAncre, ancre, vives, ctx.Tolerance, modeArc, "\n" + invite, tab,
                permetEntree, plat, bulgesPlat, aTangente, tangente, epaisseur);

            PromptResult drag;
            // Le filet est LARGE, et il le faut : ce qui a tué CANALISATION n'était pas
            // une exception d'AutoCAD mais une `ArgumentException` de .NET, qui passait
            // donc à travers un `catch` d'exception Autodesk et emportait la commande.
            // Un aperçu qui échoue doit faire retomber sur l'invite simple, jamais
            // arrêter le tracé.
            try { drag = ed.Drag(jig); }
            catch (System.Exception ex)
            {
                ed.WriteMessage("\n  Aperçu dynamique indisponible (" + ex.Message
                    + "), saisie simple.");
                ContexteAides sans = new ContexteAides(false);
                return Demander(ed, invite, mots, permetEntree, points, bulges, sans,
                                modeArc, epaisseur);
            }

            res.Quoi = jig.Resultat;
            res.MotCle = jig.MotCle;

            // Le champ `Resultat` du jig vaut `Point` dès que la SOURIS A BOUGÉ : le
            // `Sampler` le pose à chaque échantillon. Il ne dit donc pas qu'un clic a eu
            // lieu, seulement qu'un point a été calculé. Ce qui dit le clic, c'est le
            // statut que `Drag` rend, et c'est lui qui tranche : un point qui n'a pas été
            // confirmé par un clic n'en est pas un, et le tracé n'en veut pas.
            if (jig.Resultat == GuidesDessin.Issue.Point)
            {
                if (drag.Status == PromptStatus.OK)
                {
                    res.Point = jig.Point;
                    res.Ajust = jig.Ajust;
                }
                else
                {
                    res.Quoi = drag.Status == PromptStatus.None
                        ? GuidesDessin.Issue.Terminer
                        : GuidesDessin.Issue.Annuler;
                }
            }
            return res;
        }

        /// <summary>
        /// Bulge du segment qui s'ouvre quand le mode arc est actif.
        ///
        /// Deux cas : s'il y a déjà un segment, l'arc part **tangent** à lui, donc les
        /// courbes s'enchaînent sans cassure et un seul clic suffit ; pour le PREMIER
        /// segment il n'y a aucune tangente à hériter, alors on demande un point
        /// intermédiaire et l'arc passe par les trois points.
        ///
        /// Rend 0 et renseigne <paramref name="message"/> quand il n'y a pas d'arc
        /// possible — l'appelant trace alors droit, en le disant. Rend false seulement si
        /// l'utilisateur a abandonné la saisie du point intermédiaire.
        /// </summary>
        internal static bool BulgeModeArc(Editor ed, IList<Point3d> points, IList<double> bulges,
                                          Point3d p, out double bulge, out string message)
        {
            bulge = 0;
            message = null;
            if (points.Count < 1) return true;

            Point3d prec = points[points.Count - 1];

            if (points.Count >= 2)
            {
                Point3d avant = points[points.Count - 2];
                double bPrec = bulges.Count >= 1 ? bulges[bulges.Count - 1] : 0;
                double tangente = MurArc.TangenteFin(avant.X, avant.Y, prec.X, prec.Y, bPrec);
                bulge = MurArc.BulgeTangent(prec.X, prec.Y, tangente, p.X, p.Y);
                if (Math.Abs(bulge) < MurArc.EpsBulge)
                {
                    message = "Point à plus de 165° de la tangente : l'arc se replierait en"
                            + " boucle, le segment est tracé droit.";
                }
                return true;
            }

            PromptPointOptions pmo = new PromptPointOptions("\nPoint intermédiaire sur l'arc")
            {
                UseBasePoint = true,
                BasePoint = prec,
                UseDashedLine = true
            };
            PromptPointResult pmr = ed.GetPoint(pmo);
            if (pmr.Status != PromptStatus.OK) return false;

            bulge = MurArc.BulgeTroisPoints(prec.X, prec.Y, pmr.Value.X, pmr.Value.Y, p.X, p.Y);
            if (Math.Abs(bulge) < MurArc.EpsBulge)
            {
                message = "Les trois points sont alignés : segment tracé droit.";
            }
            return true;
        }
    }
}
