using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoCADExtensions.Modules;
using System.Collections.Generic;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Ce qu'a produit un tracé de regard, pour que la commande puisse le dire.</summary>
    internal sealed class BilanRegardTrace
    {
        /// <summary>Nom du bloc posé — créé ou réutilisé.</summary>
        internal string NomBloc;
        /// <summary>Vrai si la définition existait déjà dans le dessin.</summary>
        internal bool BlocDejaPresent;
        /// <summary>Vrai si le motif tireté a pu être appliqué à la chambre.</summary>
        internal bool MotifApplique;
        /// <summary>Vrai si une chambre a été tracée.</summary>
        internal bool ChambreTracee;
    }

    /// <summary>
    /// **Le tracé d'un regard** quand aucun bloc du gabarit ne porte ce que le relevé
    /// demande : un cadre rectangulaire, ou une chambre intérieure en trait caché.
    /// Les décisions sont dans <see cref="RegardFormeRules"/> ; ici on dessine.
    ///
    /// **Pourquoi un bloc et non des traits libres.** `ReseauLecture` ne retient que des
    /// `BlockReference` et reconnaît un ouvrage à son préfixe de nom : un regard posé en
    /// polylignes nues serait invisible au calcul de fil d'eau, aux coupes et à
    /// `COTATION`. La géométrie est donc enfermée dans une définition de bloc, nommée par
    /// ses cotes — voir <see cref="RegardFormeRules.NomBlocTrace"/>, qui explique aussi
    /// pourquoi ce nom ne peut pas être « Regard 60x60 » tout court.
    ///
    /// **Les calques sont portés par les traits, pas par le bloc.** C'est la pratique du
    /// gabarit lui-même — ses `Regard NxN` écrivent `A600-REGARDS` sur chaque entité — et
    /// c'est ce qui rend vraie la demande « la chambre dans le calque A600 » : qui
    /// ouvre le bloc y lit A600, et non le calque 0.
    /// </summary>
    internal static class RegardDessin
    {
        /// <summary>
        /// Rend l'identifiant du bloc de ces cotes, en le **créant** s'il manque. Un bloc
        /// déjà présent n'est jamais redéfini : le dessin peut l'avoir ajusté, et
        /// l'écraser serait perdre ce travail — même règle que les blocs de constat.
        ///
        /// Cotes en CENTIMÈTRES, comme tout le dialogue de la commande ; la conversion au
        /// mètre du dessin est faite en un seul endroit,
        /// <see cref="RegardFormeRules.CotesEnMetres"/>.
        /// </summary>
        internal static ObjectId AssurerBloc(Transaction tr, Database db,
                                             double longueurCm, double largeurCm,
                                             FormeChambre chambre, double aCm, double bCm,
                                             BilanRegardTrace bilan)
        {
            string nom = RegardFormeRules.NomBlocTrace(longueurCm, largeurCm, chambre, aCm, bCm);
            bilan.NomBloc = nom;
            bilan.ChambreTracee = RegardFormeRules.ChambreTracee(chambre);

            BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
            if (bt.Has(nom))
            {
                bilan.BlocDejaPresent = true;
                // Le motif est dans la définition existante : on ne sait pas ici s'il y
                // est, et on ne le réaffirme pas. Rien n'est promis qui n'ait été fait.
                bilan.MotifApplique = false;
                return bt[nom];
            }

            AssainissementDraw.EnsureLayer(tr, db, RegardFormeRules.CalqueCadre());
            AssainissementDraw.EnsureLayer(tr, db, RegardFormeRules.CalqueChambre());

            double[] m = RegardFormeRules.CotesEnMetres(longueurCm, largeurCm, aCm, bCm);
            double lm = m[0], wm = m[1], am = m[2], bm = m[3];

            bt.UpgradeOpen();
            BlockTableRecord btr = new BlockTableRecord
            {
                Name = nom,
                Origin = Point3d.Origin
            };
            bt.Add(btr);
            tr.AddNewlyCreatedDBObject(btr, true);

            // ── le CADRE, en trait plein : il se voit depuis la surface.
            // Les quatre coins viennent de FosseRules.Coins, qui sert déjà à l'emprise
            // d'une fosse : deux façons de poser un rectangle finiraient par différer sur
            // le sens de parcours.
            Polyline cadre = Rectangle(FosseRules.Coins(0.0, 0.0, lm, wm, 0.0));
            cadre.Layer = RegardFormeRules.CalqueCadre();
            btr.AppendEntity(cadre);
            tr.AddNewlyCreatedDBObject(cadre, true);

            // ── la CHAMBRE, en TRAIT CACHÉ : elle est sous le tampon, on ne la voit pas.
            // Même convention que l'emprise enterrée d'une fosse, douze tirets sur le tour.
            if (chambre == FormeChambre.Circulaire)
            {
                Circle c = new Circle(Point3d.Origin, Vector3d.ZAxis, am / 2.0);
                c.Layer = RegardFormeRules.CalqueChambre();
                bilan.MotifApplique = TypesDeLigne.Appliquer(
                    tr, db, c, RegardFormeRules.TypeDeLigneChambre(),
                    RegardFormeRules.LongueurMotifChambre(),
                    RegardFormeRules.LongueurTraceeChambre(chambre, am, bm),
                    RegardFormeRules.RepetitionsMotif);
                btr.AppendEntity(c);
                tr.AddNewlyCreatedDBObject(c, true);
            }
            else if (chambre == FormeChambre.Rectangulaire)
            {
                Polyline ch = Rectangle(FosseRules.Coins(0.0, 0.0, am, bm, 0.0));
                ch.Layer = RegardFormeRules.CalqueChambre();
                bilan.MotifApplique = TypesDeLigne.Appliquer(
                    tr, db, ch, RegardFormeRules.TypeDeLigneChambre(),
                    RegardFormeRules.LongueurMotifChambre(),
                    RegardFormeRules.LongueurTraceeChambre(chambre, am, bm),
                    RegardFormeRules.RepetitionsMotif);
                btr.AppendEntity(ch);
                tr.AddNewlyCreatedDBObject(ch, true);
            }

            return btr.ObjectId;
        }

        /// <summary>
        /// Pose le regard tracé : le bloc de ces cotes, à ce point, orienté de cet angle,
        /// et marqué de son repère pour que le réseau le reconnaisse. Rend la référence
        /// posée, et renseigne le bilan.
        /// </summary>
        internal static BlockReference Poser(Transaction tr, Database db,
                                             BlockTableRecord espace,
                                             Point3d point, double angle,
                                             double longueurCm, double largeurCm,
                                             FormeChambre chambre, double aCm, double bCm,
                                             string repere, string calqueDuBloc,
                                             BilanRegardTrace bilan)
        {
            ObjectId idBloc = AssurerBloc(tr, db, longueurCm, largeurCm,
                                          chambre, aCm, bCm, bilan);

            BlockReference bref = new BlockReference(point, idBloc);
            bref.Rotation = angle;
            bref.Layer = calqueDuBloc;
            espace.AppendEntity(bref);
            tr.AddNewlyCreatedDBObject(bref, true);

            // Le repère sur le SYMBOLE : c'est ce qui rend le réseau reconstituable pour
            // le calcul du fil d'eau — exactement comme pour un bloc du gabarit.
            AssainissementDraw.MarquerRepere(tr, db, bref, repere);
            return bref;
        }

        /// <summary>Un rectangle fermé depuis ses quatre coins, à plat (x, y, x, y…).</summary>
        private static Polyline Rectangle(IList<double> coins)
        {
            Polyline pl = new Polyline();
            pl.SetDatabaseDefaults();
            for (int i = 0; i < 4; i++)
            {
                pl.AddVertexAt(i, new Point2d(coins[2 * i], coins[2 * i + 1]), 0.0, 0.0, 0.0);
            }
            pl.Closed = true;
            return pl;
        }
    }
}
