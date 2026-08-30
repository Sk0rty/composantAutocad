using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// Helpers de dessin PARTAGÉS par les commandes du module Assainissement
    /// (COLONNE, REGARD, et les familles à venir) : création de calque, résolution d'un
    /// bloc par préfixe, réglage d'un état de visibilité dynamique.
    ///
    /// Extraits de ColonneCommands sans être modifiés — un helper dupliqué finit toujours
    /// par diverger de sa copie.
    /// </summary>
    internal static class AssainissementDraw
    {

        /// <summary>Crée le calque s'il manque (couleur DuBloc par défaut, comme le gabarit).</summary>
        internal static void EnsureLayer(Transaction tr, Database db, string nom)
        {
            LayerTable lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
            if (lt.Has(nom)) return;
            lt.UpgradeOpen();
            LayerTableRecord ltr = new LayerTableRecord { Name = nom };
            lt.Add(ltr);
            tr.AddNewlyCreatedDBObject(ltr, true);
        }

        /// <summary>
        /// Trouve la définition de bloc dont le nom commence par <paramref name="prefixe"/>
        /// (C00, C01…). Les noms exacts varient d'un gabarit à l'autre (C00Cote, C00te…) :
        /// on ne suppose donc rien, on cherche. En cas d'homonymes, le nom le plus court
        /// gagne — c'est le bloc de base, les autres sont des variantes.
        /// </summary>
        internal static ObjectId ResolveBlockByPrefix(Transaction tr, Database db, string prefixe, out string nomTrouve)
        {
            nomTrouve = null;
            ObjectId trouve = ObjectId.Null;

            BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
            foreach (ObjectId id in bt)
            {
                BlockTableRecord btr = (BlockTableRecord)tr.GetObject(id, OpenMode.ForRead);
                if (btr.IsAnonymous || btr.IsLayout) continue;

                string nom = btr.Name;
                if (!nom.StartsWith(prefixe, StringComparison.OrdinalIgnoreCase)) continue;

                if (nomTrouve == null || nom.Length < nomTrouve.Length)
                {
                    nomTrouve = nom;
                    trouve = id;
                }
            }
            return trouve;
        }

        /// <summary>
        /// Règle l'état de visibilité d'une référence de bloc dynamique.
        /// La propriété de visibilité n'a pas le même NOM selon la langue de l'AutoCAD
        /// qui a créé le bloc : on la cherche d'abord par nom connu, puis — filet de
        /// sécurité — par ses valeurs autorisées (celle qui propose l'état demandé).
        /// Retourne false si le bloc n'est pas dynamique ou si l'état n'existe pas.
        /// </summary>
        /// <summary>
        /// Essaie plusieurs orthographes d'état de visibilité et retient la première qui
        /// existe. Le gabarit AROD nomme ses états par le CÔTÉ EN CM (« 50 ») alors que
        /// les blocs de colonne les nomment autrement : plutôt que de deviner, on propose
        /// les formes plausibles et on dit laquelle a pris.
        /// </summary>
        internal static string SetVisibiliteState(BlockReference bref, IEnumerable<string> candidats)
        {
            if (candidats == null) return null;
            foreach (string c in candidats)
            {
                if (string.IsNullOrWhiteSpace(c)) continue;
                if (SetVisibiliteState(bref, c)) return c;
            }
            return null;
        }

        /// <summary>
        /// Insère un bloc et renseigne ses ATTRIBUTS depuis une table tag → valeur
        /// (comparaison de tag insensible à la casse). Un tag absent de la table garde la
        /// valeur par défaut de l'ATTDEF — c'est ce qui laisse « - » sur un fil d'eau
        /// inconnu, comme dans le gabarit.
        /// </summary>
        internal static BlockReference InsererBlocAvecAttributs(
            Transaction tr, BlockTableRecord espace, ObjectId btrId, Point3d point,
            string calque, IDictionary<string, string> valeurs)
        {
            BlockReference bref = new BlockReference(point, btrId);
            bref.Layer = calque;
            espace.AppendEntity(bref);
            tr.AddNewlyCreatedDBObject(bref, true);

            BlockTableRecord def = (BlockTableRecord)tr.GetObject(btrId, OpenMode.ForRead);
            if (!def.HasAttributeDefinitions) return bref;

            foreach (ObjectId eid in def)
            {
                AttributeDefinition ad = tr.GetObject(eid, OpenMode.ForRead) as AttributeDefinition;
                if (ad == null || ad.Constant) continue;

                AttributeReference ar = new AttributeReference();
                ar.SetAttributeFromBlock(ad, bref.BlockTransform);

                string valeur = null;
                if (valeurs != null)
                {
                    foreach (KeyValuePair<string, string> kv in valeurs)
                    {
                        if (string.Equals(kv.Key, ad.Tag, StringComparison.OrdinalIgnoreCase))
                        {
                            valeur = kv.Value;
                            break;
                        }
                    }
                }
                if (valeur != null) ar.TextString = valeur;

                bref.AttributeCollection.AppendAttribute(ar);
                tr.AddNewlyCreatedDBObject(ar, true);
            }
            return bref;
        }

        /// <summary>
        /// Les états de visibilité que ce bloc propose RÉELLEMENT, lus sur la référence.
        /// Deviner l'orthographe d'un état est un pis-aller ; quand le bloc est déjà posé,
        /// on peut la LIRE — et le dire à l'utilisateur quand rien ne correspond.
        /// Liste vide si le bloc n'est pas dynamique ou n'a pas de propriété de visibilité.
        /// </summary>
        internal static List<string> EtatsDisponibles(BlockReference bref)
        {
            List<string> res = new List<string>();
            if (bref == null || !bref.IsDynamicBlock) return res;

            DynamicBlockReferencePropertyCollection props = bref.DynamicBlockReferencePropertyCollection;
            if (props == null) return res;

            // On privilégie la propriété au nom connu ; à défaut, la première propriété
            // qui offre une liste de valeurs (c'est la signature d'une visibilité).
            List<string> parNom = null;
            List<string> premiere = null;

            foreach (DynamicBlockReferenceProperty prop in props)
            {
                if (prop.ReadOnly) continue;
                object[] valeurs = prop.GetAllowedValues();
                if (valeurs == null || valeurs.Length == 0) continue;

                List<string> liste = new List<string>();
                foreach (object v in valeurs)
                {
                    if (v != null) liste.Add(Convert.ToString(v, CultureInfo.InvariantCulture));
                }
                if (liste.Count == 0) continue;

                bool nomConnu = false;
                foreach (string candidat in ColonneConfig.VisibilityPropertyNames)
                {
                    if (string.Equals(prop.PropertyName, candidat, StringComparison.OrdinalIgnoreCase))
                    {
                        nomConnu = true;
                        break;
                    }
                }

                if (nomConnu) { parNom = liste; break; }
                if (premiere == null) premiere = liste;
            }

            return parNom ?? premiere ?? res;
        }

        internal static bool SetVisibiliteState(BlockReference bref, string etat)
        {
            if (!bref.IsDynamicBlock) return false;

            DynamicBlockReferencePropertyCollection props = bref.DynamicBlockReferencePropertyCollection;
            if (props == null) return false;

            DynamicBlockReferenceProperty parNom = null;
            DynamicBlockReferenceProperty parValeur = null;

            foreach (DynamicBlockReferenceProperty prop in props)
            {
                if (prop.ReadOnly) continue;

                bool nomConnu = false;
                foreach (string candidat in ColonneConfig.VisibilityPropertyNames)
                {
                    if (string.Equals(prop.PropertyName, candidat, StringComparison.OrdinalIgnoreCase))
                    {
                        nomConnu = true;
                        break;
                    }
                }

                bool proposeEtat = false;
                object[] valeurs = prop.GetAllowedValues();
                if (valeurs != null)
                {
                    foreach (object v in valeurs)
                    {
                        if (v != null && string.Equals(Convert.ToString(v, CultureInfo.InvariantCulture),
                                                       etat, StringComparison.OrdinalIgnoreCase))
                        {
                            proposeEtat = true;
                            break;
                        }
                    }
                }

                if (nomConnu && proposeEtat) { parNom = prop; break; }
                if (proposeEtat && parValeur == null) parValeur = prop;
            }

            DynamicBlockReferenceProperty cible = parNom ?? parValeur;
            if (cible == null) return false;

            cible.Value = etat;
            return true;
        }
    }
}
