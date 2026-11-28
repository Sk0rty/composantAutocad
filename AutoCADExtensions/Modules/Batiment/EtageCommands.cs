using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Runtime;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace AutoCADExtensions.Modules.Batiment
{
    /// <summary>
    /// Les étages, enregistrés DANS LE DESSIN — pas dans la session.
    ///
    /// Une altitude NGF est une donnée du projet : elle doit survivre à la fermeture
    /// d'AutoCAD et voyager avec le fichier. D'où le dictionnaire d'objets nommés, qui est
    /// le mécanisme prévu pour les données à l'échelle du dessin ; une variable statique
    /// aurait disparu au premier redémarrage.
    /// </summary>
    internal static class EtageStore
    {
        /// <summary>Clé du dictionnaire d'objets nommés.</summary>
        internal const string NomDictionnaire = "AUTOCADEXT_ETAGES";

        /// <summary>
        /// Les étages du dessin, triés par altitude croissante. Liste vide si le dessin
        /// n'en porte pas — ce qui est le cas normal d'un plan qui n'en a pas besoin.
        /// </summary>
        internal static List<Etage> Lire(Transaction tr, Database db)
        {
            List<Etage> etages = new List<Etage>();
            DBDictionary nod = (DBDictionary)tr.GetObject(db.NamedObjectsDictionaryId, OpenMode.ForRead);
            if (!nod.Contains(NomDictionnaire)) return etages;

            DBDictionary dict = tr.GetObject(nod.GetAt(NomDictionnaire), OpenMode.ForRead) as DBDictionary;
            if (dict == null) return etages;

            foreach (DBDictionaryEntry entree in dict)
            {
                Xrecord xr = tr.GetObject(entree.Value, OpenMode.ForRead) as Xrecord;
                double alt = double.NaN;
                if (xr != null && xr.Data != null)
                {
                    foreach (TypedValue tv in xr.Data)
                    {
                        if (tv.TypeCode == (short)DxfCode.Real)
                        {
                            alt = Convert.ToDouble(tv.Value);
                            break;
                        }
                    }
                }
                etages.Add(new Etage { Nom = entree.Key, AltitudeNGF = alt });
            }
            return EtageRules.Trier(etages);
        }

        /// <summary>
        /// Écrit (ou remplace) un étage. Une altitude inconnue est enregistrée comme un
        /// enregistrement VIDE : l'étage existe, son altitude n'est pas affirmée.
        /// </summary>
        internal static void Ecrire(Transaction tr, Database db, Etage etage)
        {
            if (etage == null || !EtageRules.NomValide(etage.Nom)) return;

            DBDictionary nod = (DBDictionary)tr.GetObject(db.NamedObjectsDictionaryId, OpenMode.ForWrite);
            DBDictionary dict;
            if (nod.Contains(NomDictionnaire))
            {
                dict = (DBDictionary)tr.GetObject(nod.GetAt(NomDictionnaire), OpenMode.ForWrite);
            }
            else
            {
                dict = new DBDictionary();
                nod.SetAt(NomDictionnaire, dict);
                tr.AddNewlyCreatedDBObject(dict, true);
            }

            string cle = etage.Nom.Trim();
            Xrecord xr = new Xrecord();
            if (!double.IsNaN(etage.AltitudeNGF))
            {
                xr.Data = new ResultBuffer(new TypedValue((int)DxfCode.Real, etage.AltitudeNGF));
            }
            if (dict.Contains(cle)) dict.Remove(cle);
            dict.SetAt(cle, xr);
            tr.AddNewlyCreatedDBObject(xr, true);
        }

        /// <summary>Supprime un étage. Rend faux s'il n'existait pas.</summary>
        internal static bool Supprimer(Transaction tr, Database db, string nom)
        {
            if (string.IsNullOrWhiteSpace(nom)) return false;
            DBDictionary nod = (DBDictionary)tr.GetObject(db.NamedObjectsDictionaryId, OpenMode.ForRead);
            if (!nod.Contains(NomDictionnaire)) return false;

            DBDictionary dict = tr.GetObject(nod.GetAt(NomDictionnaire), OpenMode.ForWrite) as DBDictionary;
            if (dict == null) return false;
            string cle = nom.Trim();
            if (!dict.Contains(cle)) return false;
            dict.Remove(cle);
            return true;
        }
    }

    /// <summary>
    /// `ETAGE` — déclarer les niveaux du bâtiment et leur altitude NGF.
    ///
    /// L'équivalent des **Levels** de Revit. Ce qui en découle dans l'extension : la ligne
    /// de sol du profil en long (`COUPE`) se place à la bonne altitude, et les niveaux
    /// voisins y figurent en référence.
    /// </summary>
    public class EtageCommands
    {
        [CommandMethod("ETAGE")]
        public void GererEtages()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            PromptKeywordOptions pko = new PromptKeywordOptions(
                "\nÉtages [Lister/Ajouter/Modifier/Supprimer/Deduire] <Lister>: ");
            pko.Keywords.Add("Lister");
            pko.Keywords.Add("Ajouter");
            pko.Keywords.Add("Modifier");
            pko.Keywords.Add("Supprimer");
            pko.Keywords.Add("Deduire");
            pko.Keywords.Default = "Lister";
            pko.AllowNone = true;

            PromptResult pr = ed.GetKeywords(pko);
            if (pr.Status != PromptStatus.OK && pr.Status != PromptStatus.None) return;
            string action = pr.Status == PromptStatus.None ? "Lister" : pr.StringResult;

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    List<Etage> etages = EtageStore.Lire(tr, db);

                    if (action == "Lister")
                    {
                        Lister(ed, etages);
                        tr.Abort();
                        return;
                    }

                    if (action == "Ajouter")
                    {
                        if (!Ajouter(ed, tr, db, etages)) { tr.Abort(); return; }
                    }
                    else if (action == "Modifier")
                    {
                        if (!Modifier(ed, tr, db, etages)) { tr.Abort(); return; }
                    }
                    else if (action == "Supprimer")
                    {
                        if (!Supprimer(ed, tr, db, etages)) { tr.Abort(); return; }
                    }
                    else if (action == "Deduire")
                    {
                        if (!Deduire(ed, tr, db, etages)) { tr.Abort(); return; }
                    }

                    tr.Commit();

                    using (Transaction t2 = db.TransactionManager.StartTransaction())
                    {
                        Lister(ed, EtageStore.Lire(t2, db));
                        t2.Abort();
                    }
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        private static void Lister(Editor ed, List<Etage> etages)
        {
            if (etages.Count == 0)
            {
                ed.WriteMessage("\nAucun étage déclaré dans ce dessin."
                    + "\n  ETAGE Ajouter pour en déclarer un. Sans étage, COUPE dessine une"
                    + " seule ligne de sol au niveau zéro, ce qui convient à un plan de"
                    + " plain-pied.");
                return;
            }
            ed.WriteMessage($"\n{etages.Count} étage(s), du plus bas au plus haut :");
            foreach (Etage e in etages)
            {
                ed.WriteMessage("\n  " + EtageRules.Libelle(e));
            }
            int sansAltitude = 0;
            foreach (Etage e in etages) if (double.IsNaN(e.AltitudeNGF)) sansAltitude++;
            if (sansAltitude > 0)
            {
                ed.WriteMessage($"\n  ⚠ {sansAltitude} sans altitude : ils ne figureront pas"
                    + " sur un profil. ETAGE Deduire peut les déduire de leur nom.");
            }
        }

        private static bool Ajouter(Editor ed, Transaction tr, Database db, List<Etage> etages)
        {
            string nom;
            if (!DemandeNom(ed, "Nom de l'étage (RDC, R+1, SS…)", out nom)) return false;
            foreach (Etage e in etages)
            {
                if (string.Equals(e.Nom, nom, StringComparison.OrdinalIgnoreCase))
                {
                    ed.WriteMessage($"\n« {nom} » existe déjà. Utilise ETAGE Modifier.");
                    return false;
                }
            }

            // L'altitude proposée par défaut est DÉDUITE du nom quand il est reconnu :
            // « R+1 » suggère +3,00 m. C'est une proposition, pas une affirmation.
            double proposee = EtageRules.AltitudeDepuisNom(nom, EtageRules.HauteurEtageDefaut);
            double altitude;
            if (!DemandeAltitude(ed, proposee, out altitude)) return false;

            EtageStore.Ecrire(tr, db, new Etage { Nom = nom, AltitudeNGF = altitude });
            ed.WriteMessage($"\n✓ {EtageRules.Libelle(new Etage { Nom = nom, AltitudeNGF = altitude })}");
            return true;
        }

        private static bool Modifier(Editor ed, Transaction tr, Database db, List<Etage> etages)
        {
            Etage e = Choisir(ed, etages, "Étage à modifier");
            if (e == null) return false;
            double altitude;
            if (!DemandeAltitude(ed, e.AltitudeNGF, out altitude)) return false;
            EtageStore.Ecrire(tr, db, new Etage { Nom = e.Nom, AltitudeNGF = altitude });
            return true;
        }

        private static bool Supprimer(Editor ed, Transaction tr, Database db, List<Etage> etages)
        {
            Etage e = Choisir(ed, etages, "Étage à supprimer");
            if (e == null) return false;
            if (!EtageStore.Supprimer(tr, db, e.Nom))
            {
                ed.WriteMessage("\nSuppression impossible.");
                return false;
            }
            ed.WriteMessage($"\n✓ « {e.Nom} » supprimé.");
            return true;
        }

        /// <summary>
        /// Déduit les altitudes manquantes du NOM des étages, pour une hauteur d'étage
        /// donnée. Ne touche pas celles qui sont déjà renseignées : une altitude saisie
        /// est un relevé, une altitude déduite est une estimation.
        /// </summary>
        private static bool Deduire(Editor ed, Transaction tr, Database db, List<Etage> etages)
        {
            if (etages.Count == 0)
            {
                ed.WriteMessage("\nAucun étage à compléter.");
                return false;
            }

            PromptDoubleOptions pdo = new PromptDoubleOptions("\nHauteur d'étage [m]: ")
            {
                DefaultValue = EtageRules.HauteurEtageDefaut,
                UseDefaultValue = true,
                AllowNegative = false,
                AllowZero = false
            };
            PromptDoubleResult rd = ed.GetDouble(pdo);
            if (rd.Status != PromptStatus.OK) return false;

            int remplis = 0, nonReconnus = 0;
            foreach (Etage e in etages)
            {
                if (!double.IsNaN(e.AltitudeNGF)) continue;
                double alt = EtageRules.AltitudeDepuisNom(e.Nom, rd.Value);
                if (double.IsNaN(alt)) { nonReconnus++; continue; }
                EtageStore.Ecrire(tr, db, new Etage { Nom = e.Nom, AltitudeNGF = alt });
                remplis++;
            }

            ed.WriteMessage($"\n✓ {remplis} altitude(s) déduite(s) du nom");
            if (nonReconnus > 0)
            {
                ed.WriteMessage($"\n  {nonReconnus} nom(s) non reconnu(s) (hors RDC, R+n, R-n,"
                    + " SS) : leur altitude reste à saisir, plutôt que devinée");
            }
            return remplis > 0 || nonReconnus > 0;
        }

        private static Etage Choisir(Editor ed, List<Etage> etages, string invite)
        {
            if (etages.Count == 0)
            {
                ed.WriteMessage("\nAucun étage déclaré.");
                return null;
            }
            Lister(ed, etages);
            string nom;
            if (!DemandeNom(ed, invite, out nom)) return null;
            foreach (Etage e in etages)
            {
                if (string.Equals(e.Nom, nom, StringComparison.OrdinalIgnoreCase)) return e;
            }
            ed.WriteMessage($"\n« {nom} » n'est pas un étage de ce dessin.");
            return null;
        }

        private static bool DemandeNom(Editor ed, string invite, out string nom)
        {
            nom = null;
            PromptStringOptions pso = new PromptStringOptions("\n" + invite + ": ")
            {
                AllowSpaces = true
            };
            PromptResult res = ed.GetString(pso);
            if (res.Status != PromptStatus.OK) return false;
            if (!EtageRules.NomValide(res.StringResult))
            {
                ed.WriteMessage("\nNom inutilisable (vide, trop long, ou contenant un"
                    + " caractère interdit dans un nom AutoCAD).");
                return false;
            }
            nom = res.StringResult.Trim();
            return true;
        }

        /// <summary>
        /// Altitude NGF. Entrée seule laisse l'altitude INCONNUE plutôt que de mettre
        /// zéro : zéro est une altitude, pas une absence.
        /// </summary>
        private static bool DemandeAltitude(Editor ed, double proposee, out double altitude)
        {
            altitude = double.NaN;
            string suffixe = double.IsNaN(proposee)
                ? " (Entrée = inconnue)"
                : $" <{proposee.ToString("0.00", CultureInfo.InvariantCulture)}>, Entrée = inconnue";

            PromptStringOptions pso = new PromptStringOptions(
                "\nAltitude NGF [m]" + suffixe + ": ") { AllowSpaces = false };
            PromptResult res = ed.GetString(pso);
            if (res.Status != PromptStatus.OK) return false;

            string t = (res.StringResult ?? string.Empty).Trim().Replace(',', '.');
            if (t.Length == 0)
            {
                // Entrée nue : on retient la proposition s'il y en avait une, sinon on
                // laisse l'altitude inconnue — et c'est dit à la liste.
                altitude = proposee;
                return true;
            }
            double v;
            if (!double.TryParse(t, NumberStyles.Float, CultureInfo.InvariantCulture, out v))
            {
                ed.WriteMessage("\nAltitude illisible.");
                return false;
            }
            altitude = v;
            return true;
        }
    }
}
