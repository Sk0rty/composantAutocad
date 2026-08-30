using Autodesk.AutoCAD.DatabaseServices;
using System;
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
