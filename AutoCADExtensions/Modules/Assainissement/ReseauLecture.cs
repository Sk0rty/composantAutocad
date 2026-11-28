using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using AutoCADExtensions.Modules.Batiment;
using AutoCADExtensions.Modules.Canalisations;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>Le réseau tel qu'il a été reconstitué depuis le dessin.</summary>
    internal sealed class Reseau
    {
        /// <summary>Repères des ouvrages, dans l'ordre de `Positions`.</summary>
        internal List<string> Reperes = new List<string>();
        /// <summary>Positions des symboles, à plat (x, y, x, y…).</summary>
        internal List<double> Positions = new List<double>();
        /// <summary>Étiquettes `txtRegard` par repère : c'est là qu'on écrit.</summary>
        internal Dictionary<string, ObjectId> Etiquettes =
            new Dictionary<string, ObjectId>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// SYMBOLES d'ouvrage par repère. Les positions suffisaient tant qu'on ne voulait
        /// que placer ; lire la DIMENSION demande le bloc lui-même — son état de
        /// visibilité, que le gabarit nomme par le côté en cm, ou son nom à défaut.
        ///
        /// Deux symboles portant le même repère : le dernier lu gagne. Le réseau est de
        /// toute façon indexé par repère, et `COTATION` dédoublonne avant de coter.
        /// </summary>
        internal Dictionary<string, ObjectId> Symboles =
            new Dictionary<string, ObjectId>(StringComparer.OrdinalIgnoreCase);
        /// <summary>Les canalisations raccordées à deux ouvrages distincts.</summary>
        internal List<CanalFilEau> Canaux = new List<CanalFilEau>();

        /// <summary>
        /// Les polylignes d'où viennent les canalisations, dans le MÊME ordre que
        /// <see cref="Canaux"/> — ce qui permet de retrouver la canalisation du réseau
        /// correspondant à une polyligne désignée (`COTATION Canalisation`).
        ///
        /// Elle est ici et non dans `CanalFilEau` parce que `FilEauRules` est un fichier
        /// PUR : y mettre un `ObjectId` y ferait entrer un type Autodesk.
        /// </summary>
        internal List<ObjectId> CanauxIds = new List<ObjectId>();

        internal int SymbolesSansRepere;
        internal int CanauxSansPente;
        internal int CanauxNonRaccordes;
        /// <summary>Les premières canalisations non raccordées, dites en clair.</summary>
        internal List<string> DetailsNonRaccordes = new List<string>();

        /// <summary>Position d'un ouvrage par son repère ; false s'il est inconnu.</summary>
        internal bool Position(string repere, out double x, out double y)
        {
            x = 0; y = 0;
            for (int i = 0; i < Reperes.Count; i++)
            {
                if (!string.Equals(Reperes[i], repere, StringComparison.OrdinalIgnoreCase)) continue;
                x = Positions[2 * i];
                y = Positions[2 * i + 1];
                return true;
            }
            return false;
        }

        /// <summary>Les ouvrages, prêts pour le calcul de fil d'eau.</summary>
        internal List<OuvrageFilEau> Ouvrages(Transaction tr, out int verrous)
        {
            verrous = 0;
            List<OuvrageFilEau> liste = new List<OuvrageFilEau>();
            for (int i = 0; i < Reperes.Count; i++)
            {
                double prof = double.NaN;
                ObjectId etq;
                if (Etiquettes.TryGetValue(Reperes[i], out etq))
                {
                    BlockReference be = tr.GetObject(etq, OpenMode.ForRead) as BlockReference;
                    prof = ReseauLecture.LireProfondeur(tr, be);
                }
                bool verrou = !double.IsNaN(prof);
                if (verrou) verrous++;
                liste.Add(new OuvrageFilEau { Id = Reperes[i], Profondeur = prof, Verrouille = verrou });
            }
            return liste;
        }
    }

    /// <summary>
    /// Reconstitue le réseau d'assainissement depuis le dessin : ouvrages repérés,
    /// canalisations, et le raccordement des unes aux autres.
    ///
    /// **Une seule lecture pour tout le monde** — `FILEAU` et `COUPE` doivent voir le même
    /// réseau. Deux lectures séparées finiraient par ne plus s'accorder, et un profil en
    /// long qui contredit les profondeurs du plan serait pire que pas de profil.
    ///
    /// Le sens d'écoulement vient du TRACÉ : premier point d'une canalisation = amont,
    /// dernier = aval. C'est déjà la convention de la flèche de sens.
    /// </summary>
    internal static class ReseauLecture
    {
        internal static Reseau Lire(Transaction tr, Database db)
        {
            Reseau r = new Reseau();

            BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
            BlockTableRecord espace = (BlockTableRecord)tr.GetObject(
                bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);

            // ── les ouvrages
            foreach (ObjectId id in espace)
            {
                BlockReference bref = tr.GetObject(id, OpenMode.ForRead) as BlockReference;
                if (bref == null) continue;

                string nomBloc = NomBloc(tr, bref);

                if (string.Equals(nomBloc, RegardConfig.BlockEtiquette,
                                  StringComparison.OrdinalIgnoreCase))
                {
                    string nom = LireAttribut(tr, bref, RegardConfig.TagNom);
                    if (!string.IsNullOrWhiteSpace(nom)) r.Etiquettes[nom.Trim()] = id;
                    continue;
                }

                string rep = AssainissementDraw.LireRepere(bref);
                if (rep == null)
                {
                    if (EstSymboleOuvrage(nomBloc)) r.SymbolesSansRepere++;
                    continue;
                }
                r.Reperes.Add(rep);
                r.Positions.Add(bref.Position.X);
                r.Positions.Add(bref.Position.Y);
                r.Symboles[rep] = id;
            }

            if (r.Reperes.Count == 0) return r;

            // ── les canalisations
            foreach (ObjectId id in espace)
            {
                Polyline pl = tr.GetObject(id, OpenMode.ForRead) as Polyline;
                if (pl == null || pl.NumberOfVertices < 2) continue;

                PipeType pipeType;
                double diametre;
                string materiau;
                Situation situation;
                double pente;
                if (!PipeCommands.LireXData(pl, out pipeType, out diametre,
                                            out materiau, out situation, out pente)) continue;

                List<double> pts = new List<double>();
                List<double> bulges = new List<double>();
                for (int i = 0; i < pl.NumberOfVertices; i++)
                {
                    Point2d p = pl.GetPoint2dAt(i);
                    pts.Add(p.X);
                    pts.Add(p.Y);
                    if (i < pl.NumberOfVertices - 1) bulges.Add(pl.GetBulgeAt(i));
                }

                int iAmont = FilEauRules.OuvrageLePlusProche(
                    r.Positions, pts[0], pts[1], FilEauRules.ToleranceRaccord);
                int iAval = FilEauRules.OuvrageLePlusProche(
                    r.Positions, pts[pts.Count - 2], pts[pts.Count - 1],
                    FilEauRules.ToleranceRaccord);

                if (iAmont < 0 || iAval < 0 || iAmont == iAval)
                {
                    r.CanauxNonRaccordes++;
                    if (r.DetailsNonRaccordes.Count < 6)
                    {
                        r.DetailsNonRaccordes.Add(
                            CanalisationRules.Etiquette(materiau, diametre)
                            + (iAmont < 0 && iAval < 0 ? " (aucun bout raccordé)"
                               : iAmont < 0 ? " (amont non raccordé)"
                               : iAval < 0 ? " (aval non raccordé)"
                               : " (les deux bouts sur le même ouvrage)"));
                    }
                    continue;
                }

                r.Canaux.Add(new CanalFilEau
                {
                    Id = CanalisationRules.Etiquette(materiau, diametre),
                    AmontId = r.Reperes[iAmont],
                    AvalId = r.Reperes[iAval],
                    // Longueur DÉVELOPPÉE : un collecteur en courbe est plus long que sa
                    // corde, et la pente creuse sur sa vraie longueur.
                    Longueur = MurArc.LongueurChemin(pts, bulges),
                    Pente = pente,
                    DiamAmont = diametre,
                    DiamAval = diametre
                });
                r.CanauxIds.Add(id);
                if (double.IsNaN(pente)) r.CanauxSansPente++;
            }

            return r;
        }

        /// <summary>Nom du bloc, nom effectif pour un bloc dynamique.</summary>
        internal static string NomBloc(Transaction tr, BlockReference bref)
        {
            try
            {
                ObjectId id = bref.IsDynamicBlock ? bref.DynamicBlockTableRecord : bref.BlockTableRecord;
                BlockTableRecord btr = tr.GetObject(id, OpenMode.ForRead) as BlockTableRecord;
                return btr == null ? null : btr.Name;
            }
            catch (Autodesk.AutoCAD.Runtime.Exception)
            {
                return null;
            }
        }

        /// <summary>
        /// Vrai si ce nom de bloc est celui d'un ouvrage où une canalisation peut arriver.
        /// Sert à COMPTER les symboles non repérés, pour pouvoir le dire.
        /// </summary>
        internal static bool EstSymboleOuvrage(string nomBloc)
        {
            if (string.IsNullOrWhiteSpace(nomBloc)) return false;
            string n = nomBloc.Trim();
            return n.StartsWith(RegardConfig.BlockPrefix, StringComparison.OrdinalIgnoreCase)
                || n.StartsWith(GrilleConfig.BlockPrefix, StringComparison.OrdinalIgnoreCase)
                || string.Equals(n, RegardConfig.BlockGeometrie, StringComparison.OrdinalIgnoreCase)
                || string.Equals(n, GrilleConfig.BlockGeometrie, StringComparison.OrdinalIgnoreCase)
                || string.Equals(n, CaniveauConfig.BlockCaniveau, StringComparison.OrdinalIgnoreCase)
                || string.Equals(n, SiphonConfig.BlockSol, StringComparison.OrdinalIgnoreCase)
                || string.Equals(n, SiphonConfig.BlockTe, StringComparison.OrdinalIgnoreCase);
        }

        internal static string LireAttribut(Transaction tr, BlockReference bref, string tag)
        {
            if (bref == null) return null;
            foreach (ObjectId id in bref.AttributeCollection)
            {
                AttributeReference att = tr.GetObject(id, OpenMode.ForRead) as AttributeReference;
                if (att == null) continue;
                if (string.Equals(att.Tag, tag, StringComparison.OrdinalIgnoreCase))
                    return att.TextString;
            }
            return null;
        }

        /// <summary>
        /// Profondeur déjà écrite dans `FILEAUREGARD`, ou NaN. Le gabarit y met « - » quand
        /// elle n'est pas connue, et le format écrit est « Fe : 0.85 ».
        /// </summary>
        internal static double LireProfondeur(Transaction tr, BlockReference bref)
        {
            string v = LireAttribut(tr, bref, RegardConfig.TagFilEau);
            if (string.IsNullOrWhiteSpace(v)) return double.NaN;
            string t = v.Trim();
            if (t == RegardConfig.FilEauInconnu) return double.NaN;

            int deuxPoints = t.LastIndexOf(':');
            if (deuxPoints >= 0) t = t.Substring(deuxPoints + 1);
            t = t.Trim().Replace(',', '.');

            double d;
            if (!double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out d))
                return double.NaN;
            return d;
        }

        internal static bool EcrireAttribut(Transaction tr, BlockReference bref,
                                            string tag, string valeur)
        {
            if (bref == null) return false;
            foreach (ObjectId id in bref.AttributeCollection)
            {
                AttributeReference att = tr.GetObject(id, OpenMode.ForWrite) as AttributeReference;
                if (att == null) continue;
                if (!string.Equals(att.Tag, tag, StringComparison.OrdinalIgnoreCase)) continue;
                att.TextString = valeur;
                return true;
            }
            return false;
        }
    }
}
