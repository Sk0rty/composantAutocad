using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using AutoCADExtensions.Modules;
using System.Collections.Generic;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// **Le dialogue du placement par deux axes décalés**, partagé par les cinq familles
    /// d'ouvrages ponctuels : `COLONNE` l'appelle directement, `REGARD` et `GRILLE` par
    /// <see cref="OuvrageCarre"/>, `TE` et `SIPHON` par <see cref="OuvragePonctuel"/>.
    ///
    /// Il était d'abord écrit dans `ColonneCommands`, pour la colonne seule. L'élargir
    /// aux quatre autres en recopiant le dialogue aurait donné cinq invites qui auraient
    /// fini par ne plus proposer la même chose — le mot-clé, l'ordre des questions, la
    /// distance par défaut. Il est donc ici, et les commandes l'appellent.
    ///
    /// Toute la GÉOMÉTRIE est dans <see cref="PlacementDeuxAxesRules"/>, au banc ; ce
    /// fichier ne fait que lire le dessin et dialoguer.
    /// </summary>
    internal static class PlacementDeuxAxes
    {
        /// <summary>
        /// Dernière distance saisie, mémorisée pour la session et **commune aux cinq
        /// familles** : un relevé enchaîne les ouvrages à la même distance du même mur,
        /// et la colonne puis le regard d'un même angle se mesurent ensemble. Proposée,
        /// jamais imposée — c'est une mesure, et elle se saisit.
        /// </summary>
        internal static double DerniereDistance = PlacementDeuxAxesRules.DistanceDefaut;

        /// <summary>
        /// Le point d'insertion d'un ouvrage : cliqué, ou **calculé par deux axes
        /// décalés** si tu réponds `O`. Le mot-clé ne remplace pas le clic, il s'ajoute :
        /// un relevé où les murs ne sont pas encore tracés garde le geste direct.
        ///
        /// <paramref name="invite"/> est le texte de l'invite SANS son crochet ni ses deux
        /// points : « \nPoint d'insertion du regard ». Chaque famille garde donc son
        /// vocabulaire, et le mot-clé est le même partout.
        ///
        /// En cas d'échec du calcul — deux axes parallèles, par exemple — l'invite
        /// revient : l'échec est dit, et rien n'est posé au hasard.
        /// </summary>
        internal static bool PromptPoint(Editor ed, Database db, string invite,
                                         out Point3d centre)
        {
            centre = Point3d.Origin;
            while (true)
            {
                PromptPointOptions opts = new PromptPointOptions(
                    invite + " [" + PlacementDeuxAxesRules.MotCle + "]: ");
                opts.Keywords.Add(PlacementDeuxAxesRules.MotCle);
                PromptPointResult res = ed.GetPoint(opts);

                if (res.Status == PromptStatus.Keyword)
                {
                    Point3d trouve;
                    bool abandon;
                    if (Placer(ed, db, out trouve, out abandon))
                    {
                        centre = trouve;
                        return true;
                    }
                    // Echap abandonne la COMMANDE ; un echec de calcul ramene a l'invite.
                    if (abandon) return false;
                    continue;
                }
                if (res.Status != PromptStatus.OK) return false;
                centre = res.Value;
                return true;
            }
        }

        /// <summary>
        /// **Le placement par deux axes décalés** — demandé à l'essai, d'abord pour les
        /// colonnes puis élargi aux regards, grilles, tés et siphons. Tu désignes deux
        /// objets du dessin (mur, cloison, canalisation), le côté et la distance de
        /// chacun, et le centre tombe à l'intersection des deux parallèles. Le croisement
        /// n'a pas besoin d'exister dans le dessin : les deux supports ne sont pas bornés,
        /// et c'est voulu — voir
        /// <see cref="PlacementDeuxAxesRules.PourquoiLeSupportEtPasLeSegment"/>.
        ///
        /// Toute la géométrie est dans <see cref="PlacementDeuxAxesRules"/>, au banc ; ici on
        /// ne fait que lire le dessin et dialoguer.
        /// </summary>
        internal static bool Placer(Editor ed, Database db, out Point3d centre,
                                    out bool abandon)
        {
            centre = Point3d.Origin;
            abandon = false;
            ed.WriteMessage("\n" + PlacementDeuxAxesRules.DeuxAxesPasDeuxPoints());

            SupportDecale a;
            double c1x, c1y;
            if (!DesignerAxe(ed, db, "Premier", out a, out c1x, out c1y, out abandon))
                return false;

            SupportDecale b;
            double c2x, c2y;
            if (!DesignerAxe(ed, db, "Second", out b, out c2x, out c2y, out abandon))
                return false;

            double repX, repY;
            PlacementDeuxAxesRules.RepereDuChoix(c1x, c1y, c2x, c2y, out repX, out repY);

            double x, y;
            int nb;
            if (!PlacementDeuxAxesRules.PointCentral(a, b, repX, repY, out x, out y, out nb))
            {
                ed.WriteMessage("\n  Les deux axes décalés ne se croisent pas : "
                    + (!a.EstCercle && !b.EstCercle
                        ? "ils sont parallèles."
                        : "aucune intersection entre ces deux supports.")
                    + " Rien n'est posé — reprends la désignation, ou clique le point.");
                return false;
            }

            if (nb > 1)
            {
                ed.WriteMessage("\n  " + nb.ToString(CultureInfo.InvariantCulture)
                    + " intersections (un arc en donne deux) : la plus proche du milieu de"
                    + " tes deux clics de côté a été retenue.");
            }

            centre = new Point3d(x, y, 0);

            // Le contrôle, affiché : la distance du point trouvé à chaque support DOIT
            // valoir celle qui a été demandée. Un écart serait une erreur de calcul, et
            // il vaut mieux qu'il se voie que qu'il se taise.
            double ecartA = PlacementDeuxAxesRules.DistanceAuSupport(a, x, y);
            double ecartB = PlacementDeuxAxesRules.DistanceAuSupport(b, x, y);
            ed.WriteMessage("\n  Centre à " + PlacementDeuxAxesRules.Libelle(a)
                + " et à " + PlacementDeuxAxesRules.Libelle(b) + ".");
            if (ecartA > 1e-6 || ecartB > 1e-6)
            {
                ed.WriteMessage("\n  ATTENTION : le point trouvé n'est pas exactement sur"
                    + " les deux parallèles (écarts "
                    + ecartA.ToString("0.######", CultureInfo.InvariantCulture) + " et "
                    + ecartB.ToString("0.######", CultureInfo.InvariantCulture)
                    + " m). À vérifier.");
            }
            return true;
        }

        /// <summary>
        /// Désigne un axe à décaler : l'objet, le côté (au clic), la distance. Le côté se
        /// lit comme partout ailleurs dans l'extension, par
        /// <see cref="OffsetRules.CoteDuPoint"/>, qui prend le segment le plus proche du
        /// clic — ce qui rend le choix du segment aussi naturel que celui du côté.
        ///
        /// La distance se saisit en mètres, avec la même invite qu'`OFFSETAROD` : elle
        /// accepte donc aussi **deux points** pour la mesurer dans le dessin.
        /// </summary>
        private static bool DesignerAxe(Editor ed, Database db, string rang,
                                        out SupportDecale support,
                                        out double clicX, out double clicY,
                                        out bool abandon)
        {
            support = null;
            clicX = 0;
            clicY = 0;
            abandon = false;

            PromptEntityOptions peo = new PromptEntityOptions(
                "\n" + rang + " objet à décaler (mur, cloison ou canalisation): ");
            peo.SetRejectMessage("\n  Désignez une polyligne.");
            peo.AddAllowedClass(typeof(Polyline), false);
            PromptEntityResult per = ed.GetEntity(peo);
            if (per.Status != PromptStatus.OK)
            {
                abandon = per.Status == PromptStatus.Cancel;
                return false;
            }

            PromptPointResult ppr = ed.GetPoint(
                "\n  Côté du décalage : cliquez du côté où est l'ouvrage: ");
            if (ppr.Status != PromptStatus.OK)
            {
                abandon = ppr.Status == PromptStatus.Cancel;
                return false;
            }
            clicX = ppr.Value.X;
            clicY = ppr.Value.Y;

            PromptDistanceOptions pdo = new PromptDistanceOptions(
                "\n  Distance à cet objet [m]")
            {
                DefaultValue = DerniereDistance,
                UseDefaultValue = true,
                AllowNegative = false,
                AllowZero = true
            };
            PromptDoubleResult pdr = ed.GetDistance(pdo);
            if (pdr.Status != PromptStatus.OK)
            {
                abandon = pdr.Status == PromptStatus.Cancel;
                return false;
            }
            double distance = pdr.Value;

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                Polyline pl = tr.GetObject(per.ObjectId, OpenMode.ForRead) as Polyline;
                if (pl == null || pl.NumberOfVertices < 2)
                {
                    ed.WriteMessage("\n  Objet inexploitable.");
                    tr.Abort();
                    return false;
                }

                List<double> axe = new List<double>();
                List<double> bulges = new List<double>();
                for (int i = 0; i < pl.NumberOfVertices; i++)
                {
                    Point2d pt = pl.GetPoint2dAt(i);
                    axe.Add(pt.X);
                    axe.Add(pt.Y);
                    bulges.Add(pl.GetBulgeAt(i));
                }
                tr.Commit();

                CoteDuClic cote = OffsetRules.CoteDuPoint(axe, clicX, clicY);
                if (cote == null)
                {
                    ed.WriteMessage("\n  Aucun segment exploitable sur cet objet.");
                    return false;
                }

                support = PlacementDeuxAxesRules.Support(axe, bulges, cote.SegIndex,
                                                     distance, cote.Cote);
                if (support == null)
                {
                    ed.WriteMessage("\n  Ce segment ne se décale pas de "
                        + distance.ToString("0.###", CultureInfo.InvariantCulture)
                        + " m : segment dégénéré, ou arc dont le rayon est plus petit que"
                        + " le décalage. Reprends.");
                    return false;
                }

                    DerniereDistance = distance;
                return true;
            }
        }
    }
}
