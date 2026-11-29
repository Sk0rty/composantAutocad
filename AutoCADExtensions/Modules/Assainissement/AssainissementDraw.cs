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

        /// <summary>Nom d'application des XData qui rattachent un symbole à son repère.</summary>
        internal const string XDataAppOuvrage = "AUTOCADEXT_OUVRAGE";

        /// <summary>
        /// Nom d'application des XData qui rattachent une COTE DE PROFONDEUR au repère de
        /// son ouvrage. Distinct de <see cref="XDataAppOuvrage"/> : une cote n'est pas un
        /// ouvrage, et les confondre ferait passer une annotation pour un regard à la
        /// prochaine lecture du réseau.
        /// </summary>
        internal const string XDataAppCoteProfondeur = "AUTOCADEXT_COTE_PROF";

        /// <summary>
        /// Nom d'application des XData qui rattachent une COTE DE PENTE au handle de sa
        /// canalisation. Le handle et non un repère : une canalisation n'a pas de nom.
        /// Distinct de la cote de profondeur, pour qu'un passage sur les pentes ne touche
        /// pas aux cotes de l'autre.
        /// </summary>
        internal const string XDataAppCotePente = "AUTOCADEXT_COTE_PENTE";

        /// <summary>
        /// Nom d'application des XData qui rattachent une COTE DE DIMENSION au repère de
        /// son ouvrage. Un troisième nom, et non un drapeau dans les deux autres : un
        /// passage sur les dimensions ne doit pas pouvoir retirer une cote de profondeur.
        /// </summary>
        internal const string XDataAppCoteDimension = "AUTOCADEXT_COTE_DIM";

        /// <summary>
        /// Nom d'application des XData qui rattachent une COTE D'ESPACEMENT au chemin
        /// qu'elle mesure — `R1>G1>R2`, et non le handle d'une entité : une portée entre
        /// deux regards n'est pas un objet du dessin, c'est un chemin dans le réseau.
        /// </summary>
        internal const string XDataAppCoteEspacement = "AUTOCADEXT_COTE_ESPACEMENT";

        /// <summary>
        /// Nom d'application des XData qui rattachent une annotation de COUDE au sommet
        /// qu'elle signale — `handle#rang` : le handle de la polyligne et le rang du
        /// sommet, puisqu'une même canalisation peut en porter plusieurs.
        /// </summary>
        internal const string XDataAppCoteCoude = "AUTOCADEXT_COTE_COUDE";

        /// <summary>
        /// Nom d'application des XData qui rattachent une annotation de RUPTURE DE PENTE
        /// aux deux canalisations de sa jonction — `handleAmont>handleAval`. Les handles
        /// et non le point : un point se déplace, les deux canalisations restent les mêmes.
        /// </summary>
        internal const string XDataAppCoteRupture = "AUTOCADEXT_COTE_RUPTURE";

        /// <summary>
        /// Nom d'application des XData qui rattachent une cote de COUVERTURE au handle de
        /// sa canalisation. Une par canalisation : la couverture contrôlée est celle de son
        /// amont, le point le plus défavorable du tronçon.
        /// </summary>
        internal const string XDataAppCoteCouverture = "AUTOCADEXT_COTE_COUVERTURE";

        /// <summary>
        /// Nom d'application des XData qui rattachent une cote de FOUILLE au handle de sa
        /// canalisation. Une par canalisation : la fouille cotée est celle de son aval, le
        /// point le plus profond du tronçon.
        /// </summary>
        internal const string XDataAppCoteLit = "AUTOCADEXT_COTE_LIT";

        /// <summary>
        /// Nom d'application des XData qui rattachent une annotation de TRANCHÉE au handle
        /// de sa canalisation. Seuls le blindage obligatoire et le hors-tableau sont
        /// dessinés : une largeur ordinaire est une quantité de métré.
        /// </summary>
        internal const string XDataAppCoteTranchee = "AUTOCADEXT_COTE_TRANCHEE";

        /// <summary>
        /// Marque d'une **observation** : le handle de la canalisation que l'annotation
        /// concerne.
        ///
        /// Distinct de toutes les marques de cote : une observation n'est pas une mesure,
        /// et ce qu'elle porte n'est pas un repère d'ouvrage mais le **handle** d'un
        /// tronçon — c'est le tronçon qui est inspecté, pas le regard. Posée par
        /// <c>DEFAUT</c>, relue par <c>COTATION ITV</c> pour établir la couverture de
        /// l'inspection.
        /// </summary>
        internal const string XDataAppObservation = "AUTOCADEXT_OBSERVATION";

        /// <summary>
        /// Écrit le REPÈRE de l'ouvrage dans les XData de son symbole.
        ///
        /// Le repère est l'identité d'un ouvrage dans le réseau, mais il n'était porté que
        /// par le bloc d'ÉTIQUETTE, posé à un second point cliqué et sans lien avec le
        /// symbole. Or le calcul du fil d'eau a besoin des deux : la POSITION vient du
        /// symbole — c'est là qu'arrivent les canalisations — et le repère est la clé du
        /// réseau. Les relier par la plus courte distance serait un pari dès que deux
        /// ouvrages sont proches ; ce marquage le rend exact.
        /// </summary>
        internal static void MarquerRepere(Transaction tr, Database db, Entity ent, string repere)
        {
            Marquer(tr, db, ent, XDataAppOuvrage, repere);
        }

        /// <summary>
        /// Écrit une chaîne dans les XData d'une entité, sous le nom d'application donné,
        /// en enregistrant l'application si le dessin ne la connaît pas encore.
        ///
        /// Mis en commun parce que le marquage est le même geste pour le repère d'un
        /// symbole et pour celui d'une cote de profondeur : deux copies finiraient par
        /// différer sur l'enregistrement du RegApp, qui est la partie facile à oublier.
        /// </summary>
        internal static void Marquer(Transaction tr, Database db, Entity ent,
                                     string application, string valeur)
        {
            if (ent == null || string.IsNullOrWhiteSpace(valeur)) return;
            if (string.IsNullOrWhiteSpace(application)) return;

            RegAppTable rat = (RegAppTable)tr.GetObject(db.RegAppTableId, OpenMode.ForRead);
            if (!rat.Has(application))
            {
                rat.UpgradeOpen();
                RegAppTableRecord ratr = new RegAppTableRecord { Name = application };
                rat.Add(ratr);
                tr.AddNewlyCreatedDBObject(ratr, true);
            }

            using (ResultBuffer rb = new ResultBuffer(
                new TypedValue((int)DxfCode.ExtendedDataRegAppName, application),
                new TypedValue((int)DxfCode.ExtendedDataAsciiString, valeur.Trim())))
            {
                ent.XData = rb;
            }
        }

        /// <summary>
        /// Repère marqué sur une entité, ou null. Un ouvrage posé par une version
        /// antérieure n'en porte pas : l'appelant doit le DIRE plutôt que de deviner.
        /// </summary>
        internal static string LireRepere(Entity ent)
        {
            return LireMarque(ent, XDataAppOuvrage);
        }

        /// <summary>
        /// La chaîne marquée sur une entité sous le nom d'application donné, ou null.
        /// </summary>
        internal static string LireMarque(Entity ent, string application)
        {
            if (ent == null || string.IsNullOrWhiteSpace(application)) return null;
            using (ResultBuffer rb = ent.GetXDataForApplication(application))
            {
                if (rb == null) return null;
                foreach (TypedValue tv in rb)
                {
                    if (tv.TypeCode != (short)DxfCode.ExtendedDataAsciiString) continue;
                    string v = System.Convert.ToString(tv.Value);
                    if (!string.IsNullOrWhiteSpace(v)) return v.Trim();
                }
            }
            return null;
        }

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
            DynamicBlockReferenceProperty prop = ProprieteVisibilite(bref);
            if (prop == null) return res;

            object[] valeurs = prop.GetAllowedValues();
            if (valeurs == null) return res;
            foreach (object v in valeurs)
            {
                if (v != null) res.Add(Convert.ToString(v, CultureInfo.InvariantCulture));
            }
            return res;
        }

        /// <summary>
        /// L'état de visibilité COURANT d'une référence de bloc dynamique, ou null.
        ///
        /// C'est le pendant lecteur de <see cref="SetVisibiliteState(BlockReference, string)"/>,
        /// et il compte : le gabarit AROD nomme les états de `R01Carre` par le CÔTÉ EN CM
        /// (« 50 »), donc sur un plan tracé avec le gabarit, la taille d'un regard n'est pas
        /// dans le nom du bloc — elle est **là**. Sans ce lecteur, un regard posé par
        /// `REGARD` et dépourvu d'étiquette n'aurait de dimension nulle part.
        /// </summary>
        internal static string EtatVisibilite(BlockReference bref)
        {
            DynamicBlockReferenceProperty prop = ProprieteVisibilite(bref);
            if (prop == null) return null;
            object v = prop.Value;
            return v == null ? null : Convert.ToString(v, CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// La propriété de visibilité d'un bloc dynamique : celle au nom connu, à défaut la
        /// première qui offre une liste de valeurs — c'est la signature d'une visibilité.
        ///
        /// Mise en commun du choix, et non du parcours : c'est **le choix** qui est subtil
        /// (le nom de la propriété dépend de la langue de l'AutoCAD qui a créé le bloc), et
        /// deux copies finiraient par ne plus désigner la même propriété, donc par lire un
        /// état que l'autre n'écrit pas.
        /// </summary>
        private static DynamicBlockReferenceProperty ProprieteVisibilite(BlockReference bref)
        {
            if (bref == null || !bref.IsDynamicBlock) return null;

            DynamicBlockReferencePropertyCollection props = bref.DynamicBlockReferencePropertyCollection;
            if (props == null) return null;

            DynamicBlockReferenceProperty premiere = null;

            foreach (DynamicBlockReferenceProperty prop in props)
            {
                if (prop.ReadOnly) continue;
                object[] valeurs = prop.GetAllowedValues();
                if (valeurs == null || valeurs.Length == 0) continue;

                foreach (string candidat in ColonneConfig.VisibilityPropertyNames)
                {
                    if (string.Equals(prop.PropertyName, candidat,
                                      StringComparison.OrdinalIgnoreCase))
                        return prop;
                }
                if (premiere == null) premiere = prop;
            }
            return premiere;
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
