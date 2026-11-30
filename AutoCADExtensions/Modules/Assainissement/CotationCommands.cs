using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.EditorInput;
using Autodesk.AutoCAD.Geometry;
using Autodesk.AutoCAD.Runtime;
using AutoCADExtensions.Modules;
using AutoCADExtensions.Modules.Batiment;
using AutoCADExtensions.Modules.Canalisations;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// `COTATION` — coter, dans les deux sens du mot.
    ///
    /// <code>
    /// COTATION [Points/Canalisation/Branche/Diametres/Profondeurs/Pentes/Regards/
    ///          Espacement/Direction/Rupture/Couverture/Lit/Grillage/Tranchee/ENrobage/
    ///          REMblai/COMpactage/DEblai/REFection/CHantier/REColement/ESSais/
    ///          ITV/CUrage/ENTretien/LIMite/BPE/TE/SIPhon/SOL/AValoir/CANiveau/VISite/TAMpon/PIed]
    /// </code>
    ///
    /// - `Points` pose une **vraie cote AutoCAD** (`AlignedDimension`) entre deux points,
    ///   sur `A610-COTES OUVRAGES`. Associative : elle se recalcule quand la géométrie
    ///   bouge. `[V]aleur` force le texte, ce qui couvre le mode « schéma » de l'app ;
    /// - `Canalisation` cote une canalisation désignée : sa longueur **développée**, le
    ///   dénivelé de son fil d'eau et sa pente réelle ;
    /// - `Branche` cote le chemin entre deux ouvrages, par le réseau ;
    /// - `Diametres` étiquette automatiquement tout le plan, par le code de
    ///   `CANALISATION` ;
    /// - `Profondeurs` cote automatiquement la profondeur de chaque ouvrage repéré, par
    ///   le même calcul que `COUPE` ;
    /// - `Pentes` cote automatiquement la pente de chaque canalisation, avec son verdict
    ///   sur le référentiel AROD — la seule donnée du dessin que le plan n'affichait
    ///   nulle part ;
    /// - `Regards` cote automatiquement la dimension de chaque ouvrage, avec ce qu'elle
    ///   dit de son accès (NF EN 476) ;
    /// - `Espacement` contrôle la distance entre regards de visite consécutifs — 80 m
    ///   maxi, 50 m standard — et la cote ;
    /// - `Direction` contrôle les changements de direction et signale ceux qui n'ont pas
    ///   de regard au sommet ;
    /// - `Rupture` fait de même pour les changements de PENTE, l'autre moitié de la règle
    ///   CEREMA ;
    /// - `Couverture` contrôle la hauteur de terre au-dessus de la génératrice supérieure
    ///   — qui n'est pas la profondeur du fil d'eau, et c'est tout le point ;
    /// - `Lit` cote la profondeur de fouille que le lit de pose impose, sous la
    ///   génératrice inférieure ;
    /// - `Grillage` RELÈVE le grillage avertisseur — profondeur de pose et longueur — sans
    ///   rien dessiner, parce que la seule non-conformité à dessiner l'est déjà par
    ///   `Couverture` ;
    /// - `Tranchee` donne la largeur de tranchée par le Tableau 11 du fascicule 70-I, et
    ///   signale les blindages obligatoires.
    ///
    /// Les deux derniers posent le triplet de `arod-cotation.js` —
    /// `L = 12.50 m   dH = -0.45 m   p = 2.0 %` — qu'AutoCAD ne sait pas produire, parce
    /// que c'est une mesure de métier et non une mesure géométrique.
    /// </summary>
    public class CotationCommands
    {
        [CommandMethod("COTATION")]
        public void Coter()
        {
            Document doc = Application.DocumentManager.MdiActiveDocument;
            Database db = doc.Database;
            Editor ed = doc.Editor;

            PromptKeywordOptions pko = new PromptKeywordOptions(
                "\nCoter [Points/Canalisation/Branche/Diametres/Profondeurs/Pentes/Regards/"
                + "Espacement/Direction/Rupture/Couverture/Lit/Grillage/Tranchee/"
                + "ENrobage/REMblai/COMpactage/DEblai/REFection/CHantier/"
                + "REColement/ESSais/ITV/CUrage/ENTretien/LIMite/BPE/TE/SIPhon/SOL/"
                + "AValoir/CANiveau/VISite/TAMpon/PIed/BOIte/DISpositif/MATerialisation/"
                + "RECTiligne/EQUipement/MODification/DEFauts/ETUde/"
                + "CONtrebas/ANTirefoulement/NOMbre/CLAndestin/EMPrise/"
                + "SYMbole/PREtraitement/BROyeur/PIScine/"
                + "STOckage/PUBlic/AEP/REJets/"
                + "EUNd/MISe/MINi/INFiltration/REParation]"
                + " <Points>: ");
            pko.Keywords.Add("Points");
            pko.Keywords.Add("Canalisation");
            pko.Keywords.Add("Branche");
            pko.Keywords.Add("Diametres");
            pko.Keywords.Add("Profondeurs");
            pko.Keywords.Add("Pentes");
            pko.Keywords.Add("Regards");
            pko.Keywords.Add("Espacement");
            pko.Keywords.Add("Direction");
            pko.Keywords.Add("Rupture");
            pko.Keywords.Add("Couverture");
            pko.Keywords.Add("Lit");
            pko.Keywords.Add("Grillage");
            pko.Keywords.Add("Tranchee");
            pko.Keywords.Add("ENrobage");
            pko.Keywords.Add("REMblai");
            pko.Keywords.Add("COMpactage");
            pko.Keywords.Add("DEblai");
            pko.Keywords.Add("REFection");
            pko.Keywords.Add("CHantier");
            pko.Keywords.Add("REColement");
            pko.Keywords.Add("ESSais");
            pko.Keywords.Add("ITV");
            pko.Keywords.Add("CUrage");
            pko.Keywords.Add("ENTretien");
            pko.Keywords.Add("LIMite");
            pko.Keywords.Add("BPE");
            pko.Keywords.Add("TE");
            pko.Keywords.Add("SIPhon");
            pko.Keywords.Add("SOL");
            pko.Keywords.Add("AValoir");
            pko.Keywords.Add("CANiveau");
            pko.Keywords.Add("VISite");
            pko.Keywords.Add("TAMpon");
            pko.Keywords.Add("PIed");
            pko.Keywords.Add("BOIte");
            pko.Keywords.Add("DISpositif");
            pko.Keywords.Add("MATerialisation");
            // « RECT » et « REC » coexistent : REColement garde son abreviation exacte,
            // et il faut taper RECT en entier pour ce mode. C'est deterministe.
            pko.Keywords.Add("RECTiligne");
            pko.Keywords.Add("EQUipement");
            pko.Keywords.Add("MODification");
            // « DEF » et « DEblai » coexistent : DEblai garde « DE », et il faut taper
            // DEF en entier pour ce mode. Meme situation que RECT contre REC.
            pko.Keywords.Add("DEFauts");
            pko.Keywords.Add("ETUde");
            // « CONtrebas » et non « Contrebas » : l'abreviation CON est distincte
            // de COU (Couverture), COM (COMpactage), CAN (CANiveau), CH (CHantier)
            // et CU (CUrage). Aucune collision dans l'invite.
            pko.Keywords.Add("CONtrebas");
            // « ANTirefoulement » : l'abreviation ANT ne collide avec aucun autre
            // mode -- AValoir est AV, et rien d'autre ne commence par AN.
            pko.Keywords.Add("ANTirefoulement");
            // « NOMbre » : l'abreviation NOM n'est portee par aucun autre mode.
            pko.Keywords.Add("NOMbre");
            // « CLAndestin » : CLA est distinct de CAN (Canalisation, CANiveau),
            // CH (CHantier), COM, CON, COU et CU. Aucune collision.
            pko.Keywords.Add("CLAndestin");
            // « EMPrise » : EMP est distinct de EN (ENrobage), ENT (ENTretien),
            // EQU, ESS, ETU et du E d'Espacement. Aucune collision.
            pko.Keywords.Add("EMPrise");
            // « SYMbole » : SYM est unique. C'est le seul mode de cette serie qui
            // DESSINE -- il pose les neuf symboles que la charte n'avait pas.
            pko.Keywords.Add("SYMbole");
            // « PREtraitement » : PRE est distinct du P de Points, Pentes et
            // Profondeurs, et du PI de PIed. Aucune collision.
            pko.Keywords.Add("PREtraitement");
            // « BROyeur » : BRO est distinct du B de Branche, du BPE et du BOI de
            // BOIte. Aucune collision.
            pko.Keywords.Add("BROyeur");
            // « PIScine » cote « PIed » : PIS contre PI, deterministe comme
            // RECTiligne cote REColement. Note ici pour qu'on ne s'en etonne pas.
            pko.Keywords.Add("PIScine");
            // « STOckage » : STO est unique.
            pko.Keywords.Add("STOckage");
            // « PUBlic » : PUB est distinct du P de Points/Pentes/Profondeurs, du
            // PI de PIed, du PIS de PIScine et du PRE de PREtraitement.
            pko.Keywords.Add("PUBlic");
            // Les quatre derniers constats de l'index. « AEP », « REJ », « EUN » et
            // « MIS » ne collident avec aucune abreviation existante.
            pko.Keywords.Add("AEP");
            pko.Keywords.Add("REJets");
            pko.Keywords.Add("EUNd");
            pko.Keywords.Add("MISe");
            // Le diametre au seuil DU TERRITOIRE. « MIN » ne collide ni avec MATerialisation
            // (MAT), ni avec MODification (MOD), ni avec MISe (MIS).
            pko.Keywords.Add("MINi");
            // Les deux derniers constats de l'index. « INF » et « REP » ne collident
            // avec aucune abreviation existante.
            pko.Keywords.Add("INFiltration");
            pko.Keywords.Add("REParation");
            pko.Keywords.Default = "Points";
            pko.AllowNone = true;

            PromptResult pr = ed.GetKeywords(pko);
            if (pr.Status != PromptStatus.OK && pr.Status != PromptStatus.None) return;
            string mode = pr.Status == PromptStatus.None ? "Points" : pr.StringResult;

            if (mode == "Points") CoterPoints(doc, db, ed);
            else if (mode == "Canalisation") CoterCanalisation(doc, db, ed);
            else if (mode == "Diametres") CoterDiametres(doc, db, ed);
            else if (mode == "Profondeurs") CoterProfondeurs(doc, db, ed);
            else if (mode == "Pentes") CoterPentes(doc, db, ed);
            else if (mode == "Regards") CoterRegards(doc, db, ed);
            else if (mode == "Espacement") CoterEspacement(doc, db, ed);
            else if (mode == "Direction") CoterDirection(doc, db, ed);
            else if (mode == "Rupture") CoterRupture(doc, db, ed);
            else if (mode == "Couverture") CoterCouverture(doc, db, ed);
            else if (mode == "Lit") CoterLit(doc, db, ed);
            else if (mode == "Grillage") CoterGrillage(doc, db, ed);
            else if (mode == "Tranchee") CoterTranchee(doc, db, ed);
            else if (mode == "ENrobage") CoterEnrobage(doc, db, ed);
            else if (mode == "REMblai") CoterRemblai(doc, db, ed);
            else if (mode == "COMpactage") CoterCompactage(doc, db, ed);
            else if (mode == "DEblai") CoterDeblai(doc, db, ed);
            else if (mode == "REFection") CoterRefection(doc, db, ed);
            else if (mode == "CHantier") CoterChantier(doc, db, ed);
            else if (mode == "REColement") CoterRecolement(doc, db, ed);
            else if (mode == "ESSais") CoterEssais(doc, db, ed);
            else if (mode == "ITV") CoterItv(doc, db, ed);
            else if (mode == "CUrage") CoterCurage(doc, db, ed);
            else if (mode == "ENTretien") CoterEntretien(doc, db, ed);
            else if (mode == "LIMite") CoterLimite(doc, db, ed);
            else if (mode == "BPE") CoterBpe(doc, db, ed);
            else if (mode == "TE") CoterTe(doc, db, ed);
            else if (mode == "SIPhon") CoterSiphon(doc, db, ed);
            else if (mode == "SOL") CoterSol(doc, db, ed);
            else if (mode == "AValoir") CoterAvaloir(doc, db, ed);
            else if (mode == "CANiveau") CoterCaniveau(doc, db, ed);
            else if (mode == "VISite") CoterVisite(doc, db, ed);
            else if (mode == "TAMpon") CoterTampon(doc, db, ed);
            else if (mode == "PIed") CoterPiedDeChute(doc, db, ed);
            else if (mode == "BOIte") CoterBoite(doc, db, ed);
            else if (mode == "DISpositif") CoterDispositif(doc, db, ed);
            else if (mode == "MATerialisation") CoterMaterialisation(doc, db, ed);
            else if (mode == "RECTiligne") CoterRectiligne(doc, db, ed);
            else if (mode == "EQUipement") CoterEquipement(doc, db, ed);
            else if (mode == "MODification") CoterModification(doc, db, ed);
            else if (mode == "DEFauts") CoterDefauts(doc, db, ed);
            else if (mode == "ETUde") CoterEtude(doc, db, ed);
            else if (mode == "CONtrebas") CoterContrebas(doc, db, ed);
            else if (mode == "ANTirefoulement") CoterAntiRefoulement(doc, db, ed);
            else if (mode == "NOMbre") CoterNombre(doc, db, ed);
            else if (mode == "CLAndestin") CoterClandestin(doc, db, ed);
            else if (mode == "EMPrise") CoterEmprise(doc, db, ed);
            else if (mode == "SYMbole") PoserSymbole(doc, db, ed);
            else if (mode == "PREtraitement") CoterPretraitement(doc, db, ed);
            else if (mode == "BROyeur") CoterBroyeur(doc, db, ed);
            else if (mode == "PIScine") CoterPiscine(doc, db, ed);
            else if (mode == "STOckage") CoterStockage(doc, db, ed);
            else if (mode == "PUBlic") DeclarerPublic(doc, db, ed);
            else if (mode == "AEP") CoterAep(doc, db, ed);
            else if (mode == "REJets") CoterRejets(doc, db, ed);
            else if (mode == "EUNd") CoterNonDomestique(doc, db, ed);
            else if (mode == "MISe") CoterConformite(doc, db, ed);
            else if (mode == "MINi") CoterDiametreMini(doc, db, ed);
            else if (mode == "INFiltration") CoterInfiltration(doc, db, ed);
            else if (mode == "REParation") CoterReparation(doc, db, ed);
            else CoterBranche(doc, db, ed);
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  Points : une vraie cote AutoCAD
        // ─────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Une `AlignedDimension` — et non un trait plus un texte.
        ///
        /// C'est le point de la décision : l'app dessine ses cotes à la main parce qu'un
        /// canevas SVG n'a rien d'autre. AutoCAD a un objet de cote **associatif**, qui se
        /// recalcule quand les points bougent. Un trait et un texte dessinés à la main
        /// mentiraient dès le premier déplacement, et une cote qui ment est pire qu'une
        /// cote absente.
        ///
        /// Le style de cote est celui **courant dans le dessin** (`db.Dimstyle`) : celui du
        /// gabarit quand on travaille dedans. En inventer un serait imposer une hauteur de
        /// texte et un format de flèche que la charte n'a jamais déclarés.
        /// </summary>
        private static void CoterPoints(Document doc, Database db, Editor ed)
        {
            PromptPointResult p1 = ed.GetPoint("\nPremier point de la cote");
            if (p1.Status != PromptStatus.OK) return;

            PromptPointOptions po2 = new PromptPointOptions("\nSecond point")
            {
                BasePoint = p1.Value,
                UseBasePoint = true,
                UseDashedLine = true
            };
            PromptPointResult p2 = ed.GetPoint(po2);
            if (p2.Status != PromptStatus.OK) return;

            double d = p1.Value.DistanceTo(p2.Value);
            if (d < 1e-9)
            {
                ed.WriteMessage("\nLes deux points sont confondus : il n'y a rien à coter.");
                return;
            }

            PromptPointOptions po3 = new PromptPointOptions(
                "\nPosition de la ligne de cote")
            {
                BasePoint = p2.Value,
                UseBasePoint = true,
                UseDashedLine = true
            };
            PromptPointResult p3 = ed.GetPoint(po3);
            if (p3.Status != PromptStatus.OK) return;

            // Mode « schéma » de l'app : un texte imposé, pour un plan schématique dont la
            // géométrie n'est pas à l'échelle. Entrée laisse AutoCAD mesurer.
            PromptStringOptions pso = new PromptStringOptions(
                $"\nTexte de la cote, Entrée = mesure ({CotationRules.Portee2D(d)}): ")
            { AllowSpaces = true };
            PromptResult rt = ed.GetString(pso);
            if (rt.Status != PromptStatus.OK) return;
            string texte = (rt.StringResult ?? string.Empty).Trim();

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    CreerCalqueCotes(tr, db);

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    AlignedDimension dim = new AlignedDimension(
                        p1.Value, p2.Value, p3.Value, texte, db.Dimstyle);
                    dim.SetDatabaseDefaults();
                    dim.Layer = CalquesArod.CotesOuvrages;
                    dim.DimensionStyle = db.Dimstyle;

                    btr.AppendEntity(dim);
                    tr.AddNewlyCreatedDBObject(dim, true);
                    tr.Commit();

                    ed.WriteMessage($"\n✓ Cote de {CotationRules.Portee2D(d)} sur"
                        + $" « {CalquesArod.CotesOuvrages} »"
                        + (texte.Length > 0 ? $" · texte imposé « {texte} »"
                                            : " · mesure associative"));
                    if (texte.Length > 0)
                    {
                        ed.WriteMessage("\n  Le texte imposé ne suivra PAS la géométrie :"
                            + " c'est le mode « schéma », pour un plan qui n'est pas à"
                            + " l'échelle.");
                    }
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  Canalisation : le triplet sur un tronçon
        // ─────────────────────────────────────────────────────────────────────────

        private static void CoterCanalisation(Document doc, Database db, Editor ed)
        {
            PromptEntityOptions peo = new PromptEntityOptions(
                "\nCanalisation à coter");
            peo.SetRejectMessage("\nCe doit être une canalisation de l'extension.");
            peo.AddAllowedClass(typeof(Polyline), true);
            PromptEntityResult per = ed.GetEntity(peo);
            if (per.Status != PromptStatus.OK) return;

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    int idx = res.CanauxIds.IndexOf(per.ObjectId);
                    if (idx < 0)
                    {
                        tr.Abort();
                        ed.WriteMessage("\nCette polyligne n'est pas une canalisation"
                            + " raccordée à deux ouvrages repérés.");
                        ed.WriteMessage("\n  Sans ses deux bouts, il n'y a pas de fil d'eau"
                            + " à coter — COTATION Points donne sa longueur à vol d'oiseau,"
                            + " et REGARD repère ses extrémités.");
                        return;
                    }

                    CanalFilEau canal = res.Canaux[idx];
                    int verrous;
                    List<OuvrageFilEau> ouvrages = res.Ouvrages(tr, out verrous);
                    double profAmont = Profondeur(ouvrages, canal.AmontId);
                    double profAval = Profondeur(ouvrages, canal.AvalId);

                    MetriquesCotation m = CotationRules.AuDeveloppe(
                        canal.Longueur, profAmont, profAval);
                    if (m == null)
                    {
                        tr.Abort();
                        ed.WriteMessage("\nCanalisation incotable (longueur inexploitable).");
                        return;
                    }

                    string etiquette = $"{canal.AmontId} - {canal.AvalId}\\P"
                                     + CotationRules.Format(m, true);

                    if (!Poser(tr, db, ed, etiquette, out string pose)) { tr.Abort(); return; }
                    tr.Commit();

                    ed.WriteMessage($"\n✓ {canal.AmontId} - {canal.AvalId} · {pose} sur"
                        + $" « {CalquesArod.CotesOuvrages} »");
                    ed.WriteMessage("\n  " + CotationRules.Format(m, true));
                    Commentaire(ed, m, profAmont, profAval, canal.AmontId, canal.AvalId);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  Branche : le triplet le long du réseau
        // ─────────────────────────────────────────────────────────────────────────

        private static void CoterBranche(Document doc, Database db, Editor ed)
        {
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (res.Reperes.Count < 2)
                    {
                        tr.Abort();
                        ed.WriteMessage("\nIl faut au moins deux ouvrages repérés.");
                        FilEauCommands.Avertit(ed, res);
                        return;
                    }

                    string amont, aval;
                    if (!DemandeOuvrage(ed, res, "Ouvrage de DÉPART", out amont)
                        || !DemandeOuvrage(ed, res, "Ouvrage d'ARRIVÉE", out aval))
                    { tr.Abort(); return; }

                    if (string.Equals(amont, aval, StringComparison.OrdinalIgnoreCase))
                    {
                        tr.Abort();
                        ed.WriteMessage("\nLe même ouvrage aux deux bouts : rien à coter.");
                        return;
                    }

                    int verrous;
                    List<OuvrageFilEau> ouvrages = res.Ouvrages(tr, out verrous);

                    // Le MÊME cheminement que COUPE : une cote qui suivrait un autre
                    // chemin que le profil du même réseau serait une contradiction.
                    List<FilEauRules.Etape> chemin = FilEauRules.CheminEntre(
                        ouvrages, res.Canaux, amont, aval);
                    if (chemin == null || chemin.Count == 0)
                    {
                        tr.Abort();
                        ed.WriteMessage($"\nAucun chemin de {amont} à {aval} en suivant le"
                            + " sens des canalisations.");
                        ed.WriteMessage("\n  Sur un réseau bien tracé deux ouvrages d'une"
                            + " même branche sont joignables : c'est un sens de tracé à"
                            + " revoir, ou les deux bouts à inverser.");
                        return;
                    }

                    double longueur = 0;
                    int tronconsSansLongueur = 0;
                    foreach (FilEauRules.Etape e in chemin)
                    {
                        if (e.Vers == null) continue;
                        if (double.IsNaN(e.Vers.Longueur)) { tronconsSansLongueur++; continue; }
                        longueur += e.Vers.Longueur;
                    }

                    double profAmont = Profondeur(ouvrages, amont);
                    double profAval = Profondeur(ouvrages, aval);

                    MetriquesCotation m = CotationRules.AuDeveloppe(longueur, profAmont, profAval);
                    if (m == null)
                    {
                        tr.Abort();
                        ed.WriteMessage("\nBranche incotable.");
                        return;
                    }

                    int nbTroncons = 0;
                    foreach (FilEauRules.Etape e in chemin) if (e.Vers != null) nbTroncons++;

                    string etiquette = $"{amont} - {aval}  ({nbTroncons} troncon"
                                     + (nbTroncons > 1 ? "s)" : ")") + "\\P"
                                     + CotationRules.Format(m, true);

                    if (!Poser(tr, db, ed, etiquette, out string pose)) { tr.Abort(); return; }
                    tr.Commit();

                    ed.WriteMessage($"\n✓ {amont} - {aval} · {nbTroncons} tronçon(s) ·"
                        + $" {pose} sur « {CalquesArod.CotesOuvrages} »");
                    ed.WriteMessage("\n  " + CotationRules.Format(m, true));
                    if (tronconsSansLongueur > 0)
                    {
                        ed.WriteMessage($"\n  ⚠ {tronconsSansLongueur} tronçon(s) sans"
                            + " longueur exploitable : la portée est SOUS-ESTIMÉE, donc la"
                            + " pente SURESTIMÉE.");
                    }
                    Commentaire(ed, m, profAmont, profAval, amont, aval);
                    FilEauCommands.Avertit(ed, res);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  Diametres : l'étiquetage automatique de tout le plan
        // ─────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Parcourt le plan et étiquette toutes les canalisations qui n'en portent pas.
        ///
        /// Un plan réel perd des étiquettes en route : une effacée à la main, une
        /// canalisation copiée par un `COPIER` d'AutoCAD, un Ø modifié sans que
        /// l'étiquette suive. Le plan porte alors des canalisations muettes, et rien ne le
        /// dit.
        ///
        /// Les étiquettes sont posées par le MÊME code que `CANALISATION`
        /// (`PoserFleche`), pour que celles posées après coup soient identiques à celles
        /// posées au tracé — même bloc, même calque, même format.
        /// </summary>
        private static void CoterDiametres(Document doc, Database db, Editor ed)
        {
            bool toutRefaire = DemandeToutRefaire(ed);

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    // Un seul parcours pour savoir qui est déjà étiqueté.
                    HashSet<string> dejaEtiquetees = PipeCommands.HandlesEtiquetes(tr, db);

                    // Un second pour relever les canalisations. On garde les données lues :
                    // y revenir ensuite coûterait un troisième tour.
                    List<string> handles = new List<string>();
                    Dictionary<string, Polyline> parHandle =
                        new Dictionary<string, Polyline>(StringComparer.Ordinal);
                    Dictionary<string, string> materiaux =
                        new Dictionary<string, string>(StringComparer.Ordinal);
                    Dictionary<string, double> diametres =
                        new Dictionary<string, double>(StringComparer.Ordinal);

                    BilanEtiquetage bilan = new BilanEtiquetage();

                    foreach (ObjectId id in btr)
                    {
                        Polyline pl = tr.GetObject(id, OpenMode.ForRead) as Polyline;
                        if (pl == null || pl.NumberOfVertices < 2) continue;

                        PipeType t;
                        double d;
                        string m;
                        Situation sit;
                        double pente;
                        if (!PipeCommands.LireXData(pl, out t, out d, out m, out sit, out pente))
                        {
                            bilan.SansDonnees++;
                            continue;
                        }

                        string h = pl.Handle.ToString();
                        handles.Add(h);
                        parHandle[h] = pl;
                        materiaux[h] = m;
                        diametres[h] = d;
                    }

                    List<string> aFaire = EtiquetageRules.AEtiqueter(
                        handles, dejaEtiquetees, toutRefaire);
                    bilan.DejaEtiquetees = toutRefaire
                        ? 0
                        : EtiquetageRules.DejaEtiquetees(handles, dejaEtiquetees);

                    foreach (string h in aFaire)
                    {
                        Polyline pl = parHandle[h];

                        // En mode « toutes », l'ancienne part d'abord : sinon on
                        // superposerait deux étiquettes au même endroit.
                        if (toutRefaire && dejaEtiquetees.Contains(h))
                        {
                            bilan.Retirees += PipeCommands.EffaceEtiquettes(tr, db, h);
                        }

                        List<Point3d> pts = new List<Point3d>();
                        for (int i = 0; i < pl.NumberOfVertices; i++)
                        {
                            Point2d p = pl.GetPoint2dAt(i);
                            pts.Add(new Point3d(p.X, p.Y, 0));
                        }

                        string pose = PipeCommands.PoserFleche(tr, db, btr, pts, pl.Layer,
                            materiaux[h], diametres[h], h);
                        if (pose != null && pose.StartsWith("aucune", StringComparison.Ordinal))
                        {
                            bilan.TropCourtes++;
                            continue;
                        }
                        bilan.Posees++;
                    }

                    tr.Commit();

                    ed.WriteMessage("\n✓ " + EtiquetageRules.Bilan(bilan));
                    string explication = EtiquetageRules.Explication(bilan);
                    if (explication != null) ed.WriteMessage("\n  " + explication);
                    if (bilan.Posees > 0)
                    {
                        ed.WriteMessage("\n  Même bloc, même calque et même format qu'au"
                            + " tracé : ces étiquettes sont posées par le code de"
                            + " CANALISATION.");
                    }
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Refaire toutes les étiquettes, ou seulement les manquantes.
        ///
        /// « Manquantes » par défaut, parce que c'est le cas sûr. « Toutes » sert quand un
        /// Ø a changé sans que l'étiquette suive — un cas qu'on ne peut PAS détecter :
        /// l'étiquette ne porte que le handle de sa canalisation, pas le diamètre qu'elle
        /// affichait. Faute de pouvoir comparer, on laisse choisir.
        /// </summary>
        private static bool DemandeToutRefaire(Editor ed)
        {
            return DemandeReprise(ed, "\nÉtiqueter [Manquantes/Toutes] <Manquantes>: ",
                "Les anciennes étiquettes seront retirées et reposées au Ø que porte"
                + " chaque canalisation.");
        }

        /// <summary>
        /// L'invite commune aux trois passages automatiques : refaire tout, ou seulement
        /// ce qui manque.
        ///
        /// Mise en commun parce que la QUESTION est la même et que la réponse par défaut
        /// doit l'être aussi : « Manquantes », le cas sûr, qui ne touche pas à ce qui
        /// existe. Trois copies finiraient par ne plus avoir le même défaut.
        /// </summary>
        private static bool DemandeReprise(Editor ed, string invite, string avertissement)
        {
            PromptKeywordOptions pko = new PromptKeywordOptions(invite);
            pko.Keywords.Add("Manquantes");
            pko.Keywords.Add("Toutes");
            pko.Keywords.Default = "Manquantes";
            pko.AllowNone = true;
            PromptResult r = ed.GetKeywords(pko);
            if (r.Status == PromptStatus.OK && r.StringResult == "Toutes")
            {
                ed.WriteMessage("\n  " + avertissement);
                return true;
            }
            return false;
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  Profondeurs : la cotation automatique de tout le plan
        // ─────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Parcourt le plan et cote la profondeur de chaque ouvrage repéré.
        ///
        /// **Ce que le plan ne dit pas déjà.** Le gabarit porte la profondeur dans
        /// l'attribut `FILEAUREGARD` de l'étiquette `txtRegard`, et c'est `FILEAU` qui
        /// l'écrit. Mais un ouvrage **sans étiquette** n'a nulle part où la porter —
        /// `FILEAU` le dit lui-même et s'arrête là — et un `Fe` ne dit pas de quel
        /// PLANCHER il descend, ce qui rend deux `Fe : 0.85` incomparables dès qu'un
        /// ouvrage est au sous-sol.
        ///
        /// **Les profondeurs ne sont pas recalculées ici** : elles viennent de
        /// `FilEauRules.Calculer`, par le même appel que `COUPE` — celles déjà écrites
        /// sont conservées, les manquantes complétées. Une cote du plan ne peut donc pas
        /// contredire le profil en long ni l'étiquette d'à côté.
        /// </summary>
        private static void CoterProfondeurs(Document doc, Database db, Editor ed)
        {
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    // ── l'étage de ces ouvrages, s'il y a un choix à faire
                    Etage etage, reference;
                    if (!DemandeEtage(tr, db, ed, out etage, out reference)) { tr.Abort(); return; }
                    double decalage = etage == null || reference == null
                        ? double.NaN
                        : CoteProfondeurRules.Decalage(etage.AltitudeNGF, reference.AltitudeNGF);

                    bool toutRefaire = DemandeToutRecoter(ed);

                    // ── les profondeurs, par le même calcul que COUPE
                    int verrous;
                    List<OuvrageFilEau> ouvrages = res.Ouvrages(tr, out verrous);
                    ResultatFilEau calcul = FilEauRules.Calculer(ouvrages, res.Canaux);

                    // ── un seul parcours pour savoir qui est déjà coté
                    Dictionary<string, List<ObjectId>> existantes = CotesExistantes(
                        tr, db, AssainissementDraw.XDataAppCoteProfondeur,
                        StringComparer.OrdinalIgnoreCase);
                    List<string> dejaCotees = new List<string>(existantes.Keys);

                    // Les cotes de DIMENSION déjà posées : des obstacles, pas des
                    // doublons. Les deux passages viseraient sinon le même vide.
                    Dictionary<string, List<ObjectId>> dimensions = CotesExistantes(
                        tr, db, AssainissementDraw.XDataAppCoteDimension,
                        StringComparer.OrdinalIgnoreCase);

                    List<string> aFaire = CoteProfondeurRules.ACoter(
                        res.Reperes, dejaCotees, toutRefaire);

                    BilanCoteProfondeur bilan = new BilanCoteProfondeur();
                    bilan.DejaCotees = toutRefaire
                        ? 0
                        : CoteProfondeurRules.DejaCotees(res.Reperes, dejaCotees);

                    CreerCalqueCotes(tr, db);
                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    string pose = null;
                    foreach (string repere in aFaire)
                    {
                        Profondeur p;
                        double prof = calcul.Profondeurs.TryGetValue(repere, out p)
                                      ? p.Valeur : double.NaN;

                        string texte = CoteProfondeurRules.Texte(
                            repere, prof,
                            etage == null ? null : etage.Nom,
                            reference == null ? null : reference.Nom,
                            decalage);
                        // Profondeur inconnue : on ne pose rien, et en mode « toutes » on
                        // n'efface pas non plus l'ancienne cote — effacer un nombre pour
                        // n'en écrire aucun ferait perdre au plan une information qu'il
                        // portait.
                        if (texte == null) { bilan.SansProfondeur++; continue; }

                        double x, y;
                        if (!res.Position(repere, out x, out y)) { bilan.SansPosition++; continue; }

                        // En mode « toutes », l'ancienne part d'abord : sinon on
                        // superposerait deux cotes au même endroit.
                        if (toutRefaire)
                        {
                            List<ObjectId> vieilles;
                            if (existantes.TryGetValue(repere, out vieilles))
                                bilan.Retirees += Effacer(tr, vieilles);
                        }

                        List<ObjectId> obstacles;
                        dimensions.TryGetValue(repere, out obstacles);

                        double angle = CoteProfondeurRules.DirectionLibre(
                            DirectionsOccupees(tr, res, repere, x, y, obstacles));
                        double tx, ty;
                        CoteProfondeurRules.PointTexte(x, y, angle,
                            CoteProfondeurRules.DistanceCote, out tx, out ty);

                        Entity porteuse;
                        pose = DefautCommands.PoserLigneDeRepere(tr, db, btr,
                            new Point3d(x, y, 0), new Point3d(tx, ty, 0), texte,
                            CalquesArod.CotesOuvrages, out porteuse);
                        AssainissementDraw.Marquer(tr, db, porteuse,
                            AssainissementDraw.XDataAppCoteProfondeur, repere);
                        bilan.Posees++;
                    }

                    tr.Commit();

                    ed.WriteMessage("\n✓ " + CoteProfondeurRules.Bilan(bilan));
                    string explication = CoteProfondeurRules.Explication(bilan);
                    if (explication != null) ed.WriteMessage("\n  " + explication);
                    if (bilan.Posees > 0)
                    {
                        ed.WriteMessage($"\n  Sur {CalquesArod.CotesOuvrages}, par « {pose} »"
                            + " — déplaçables à la souris : la cote est posée dans le plus"
                            + " grand vide autour de l'ouvrage, ce qui dégage les"
                            + " canalisations et l'étiquette mais ne connaît pas le reste"
                            + " du plan.");
                    }
                    if (verrous > 0)
                    {
                        ed.WriteMessage($"\n  {verrous} profondeur(s) déjà écrite(s) dans"
                            + " les étiquettes : ce sont celles-là qui sont cotées, pas un"
                            + " nouveau calcul.");
                    }
                    if (etage != null && reference != null && !double.IsNaN(decalage)
                        && Math.Abs(decalage) > 1e-9)
                    {
                        ed.WriteMessage($"\n  Profondeurs rapportées à « {reference.Nom} » :"
                            + " Fe + " + decalage.ToString("0.00", CultureInfo.InvariantCulture)
                            + " m. C'est la règle de profondeurs.py (le Fe d'un ouvrage"
                            + " descend du plancher de SON étage).");
                    }
                    FilEauCommands.Avertit(ed, res);
                    foreach (string a in calcul.Avertissements) ed.WriteMessage("\n  ⚠ " + a);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// L'étage où se trouvent ces ouvrages, et l'étage de référence du dessin.
        ///
        /// **Ne demande rien quand il n'y a rien à demander** : sans étages cotés, ou avec
        /// un seul, la question n'a pas d'objet et les deux sorties valent null — la cote
        /// portera le `Fe` seul, ce qu'elle fait déjà très bien.
        ///
        /// L'étage n'est pas DEVINÉ. `profondeurs.py` fonde sa règle sur « l'emprise des
        /// murs de sous-sol », et un contour de mur n'est pas l'emprise d'un local :
        /// prétendre le déduire serait inventer. L'option `--cote-ssol` du même script
        /// demande d'ailleurs sa cote à l'opérateur.
        ///
        /// Rend faux seulement si l'opérateur abandonne l'invite.
        /// </summary>
        private static bool DemandeEtage(Transaction tr, Database db, Editor ed,
                                         out Etage etage, out Etage reference)
        {
            etage = null;
            reference = null;

            List<Etage> etages = EtageStore.Lire(tr, db);
            if (etages.Count < 2) return true;

            reference = EtageRules.Reference(etages);
            if (reference == null)
            {
                ed.WriteMessage($"\n{etages.Count} étages déclarés, aucun coté en altitude :"
                    + " les profondeurs ne peuvent pas être rapportées entre niveaux."
                    + " ETAGE leur donnera leur altitude NGF.");
                return true;
            }

            List<string> noms = new List<string>();
            foreach (Etage e in EtageRules.Trier(etages))
            {
                noms.Add(EtageRules.Libelle(e));
            }
            ed.WriteMessage("\nÉtages du dessin : " + string.Join(", ", noms.ToArray()));

            PromptStringOptions pso = new PromptStringOptions(
                $"\nÉtage de ces ouvrages, Entrée pour « {reference.Nom} »: ")
            { AllowSpaces = true };
            PromptResult pr = ed.GetString(pso);
            if (pr.Status != PromptStatus.OK && pr.Status != PromptStatus.None) return false;

            string t = (pr.StringResult ?? string.Empty).Trim();
            if (t.Length == 0) { etage = reference; return true; }

            foreach (Etage e in etages)
            {
                if (!string.Equals(e.Nom, t, StringComparison.OrdinalIgnoreCase)) continue;
                etage = e;
                if (double.IsNaN(e.AltitudeNGF))
                {
                    ed.WriteMessage($"\n  « {e.Nom} » n'a pas d'altitude : la cote dira le Fe"
                        + " et l'étage, sans profondeur absolue.");
                }
                return true;
            }

            ed.WriteMessage($"\n« {t} » n'est pas un étage de ce dessin : les profondeurs"
                + " seront cotées telles quelles.");
            return true;
        }

        /// <summary>
        /// Recoter tous les ouvrages, ou seulement ceux qui n'ont pas de cote.
        ///
        /// « Manquantes » par défaut. « Toutes » sert quand une profondeur a changé sans
        /// que la cote suive — un cas qu'on ne peut PAS détecter : la cote ne porte que le
        /// repère de son ouvrage, pas la valeur qu'elle affichait. Même raison que pour
        /// les diamètres, et même choix : faute de pouvoir comparer, on laisse choisir.
        /// </summary>
        private static bool DemandeToutRecoter(Editor ed)
        {
            return DemandeReprise(ed, "\nCoter [Manquantes/Toutes] <Manquantes>: ",
                "Les anciennes cotes seront retirées et reposées à la profondeur"
                + " courante.");
        }

        /// <summary>
        /// Les cotes déjà posées sous un nom d'application donné, par la marque qu'elles
        /// portent — le repère de l'ouvrage pour une cote de profondeur, le handle de la
        /// polyligne pour une cote de pente — en UN SEUL parcours.
        ///
        /// Un seul, et c'est le point : demander « cet ouvrage a-t-il une cote ? » une
        /// fois par ouvrage referait le tour de l'espace objet à chaque coup, soit un coût
        /// au carré sur un plan fourni. Même raison que pour l'étiquetage des diamètres.
        ///
        /// Une liste par marque, et non une seule entité : deux passages d'une version
        /// antérieure peuvent en avoir laissé deux, et « Toutes » doit les retirer toutes.
        ///
        /// Le comparateur est celui de la marque : la casse compte pour un handle, qu'on
        /// ne lit que du dessin, et non pour un repère, qu'un opérateur peut taper.
        /// </summary>
        private static Dictionary<string, List<ObjectId>> CotesExistantes(
            Transaction tr, Database db, string application, StringComparer comparateur)
        {
            Dictionary<string, List<ObjectId>> sortie =
                new Dictionary<string, List<ObjectId>>(comparateur);

            BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
            BlockTableRecord espace = (BlockTableRecord)tr.GetObject(
                bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);

            foreach (ObjectId id in espace)
            {
                Entity ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                if (ent == null) continue;
                string marque = AssainissementDraw.LireMarque(ent, application);
                if (string.IsNullOrWhiteSpace(marque)) continue;

                string k = marque.Trim();
                List<ObjectId> liste;
                if (!sortie.TryGetValue(k, out liste))
                {
                    liste = new List<ObjectId>();
                    sortie[k] = liste;
                }
                liste.Add(id);
            }
            return sortie;
        }

        /// <summary>Efface des entités, et rend combien l'ont été.</summary>
        private static int Effacer(Transaction tr, List<ObjectId> ids)
        {
            int n = 0;
            if (ids == null) return 0;
            foreach (ObjectId id in ids)
            {
                Entity ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                if (ent == null || ent.IsErased) continue;
                ent.UpgradeOpen();
                ent.Erase();
                n++;
            }
            return n;
        }

        /// <summary>
        /// Les directions déjà prises autour d'un ouvrage : celles des canalisations qui
        /// s'y raccordent, et celle de son étiquette.
        ///
        /// Pour une canalisation, c'est la direction de son PREMIER segment quand
        /// l'ouvrage est son amont, et celle de son dernier segment à l'envers quand il en
        /// est l'aval — autrement dit la direction par laquelle elle QUITTE l'ouvrage, qui
        /// est bien celle à éviter.
        /// </summary>
        private static List<double> DirectionsOccupees(Transaction tr, Reseau res,
                                                        string repere, double x, double y)
        {
            return DirectionsOccupees(tr, res, repere, x, y, null);
        }

        /// <summary>
        /// Les mêmes directions, plus celles d'entités à ÉVITER — les cotes automatiques
        /// déjà posées sur le même ouvrage.
        ///
        /// Sans elles, deux passages successifs viseraient le même vide et leurs textes se
        /// superposeraient : une cote illisible ne vaut pas mieux qu'une cote absente. La
        /// direction d'une entité est prise sur le centre de son encombrement, ce qui vaut
        /// pour un multileader comme pour le repli en MTEXT et un trait.
        /// </summary>
        private static List<double> DirectionsOccupees(Transaction tr, Reseau res,
                                                        string repere, double x, double y,
                                                        IList<ObjectId> aEviter)
        {
            List<double> angles = new List<double>();

            if (aEviter != null)
            {
                foreach (ObjectId id in aEviter)
                {
                    Entity ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                    if (ent == null || ent.IsErased) continue;
                    try
                    {
                        Extents3d e = ent.GeometricExtents;
                        double cx = (e.MinPoint.X + e.MaxPoint.X) / 2.0 - x;
                        double cy = (e.MinPoint.Y + e.MaxPoint.Y) / 2.0 - y;
                        if (Math.Abs(cx) > 1e-12 || Math.Abs(cy) > 1e-12)
                            angles.Add(Math.Atan2(cy, cx));
                    }
                    catch (Autodesk.AutoCAD.Runtime.Exception)
                    {
                        // Une entité sans encombrement (texte vide) n'encombre rien.
                    }
                }
            }

            for (int i = 0; i < res.Canaux.Count && i < res.CanauxIds.Count; i++)
            {
                CanalFilEau c = res.Canaux[i];
                bool amont = string.Equals(c.AmontId, repere, StringComparison.OrdinalIgnoreCase);
                bool aval = string.Equals(c.AvalId, repere, StringComparison.OrdinalIgnoreCase);
                if (!amont && !aval) continue;

                Polyline pl = tr.GetObject(res.CanauxIds[i], OpenMode.ForRead) as Polyline;
                if (pl == null || pl.NumberOfVertices < 2) continue;

                Point2d a, b;
                if (amont)
                {
                    a = pl.GetPoint2dAt(0);
                    b = pl.GetPoint2dAt(1);
                }
                else
                {
                    a = pl.GetPoint2dAt(pl.NumberOfVertices - 1);
                    b = pl.GetPoint2dAt(pl.NumberOfVertices - 2);
                }
                double dx = b.X - a.X;
                double dy = b.Y - a.Y;
                if (Math.Abs(dx) < 1e-12 && Math.Abs(dy) < 1e-12) continue;
                angles.Add(Math.Atan2(dy, dx));
            }

            ObjectId etq;
            if (res.Etiquettes.TryGetValue(repere, out etq))
            {
                BlockReference be = tr.GetObject(etq, OpenMode.ForRead) as BlockReference;
                if (be != null)
                {
                    double dx = be.Position.X - x;
                    double dy = be.Position.Y - y;
                    if (Math.Abs(dx) > 1e-12 || Math.Abs(dy) > 1e-12)
                        angles.Add(Math.Atan2(dy, dx));
                }
            }
            return angles;
        }


        // ─────────────────────────────────────────────────────────────────────────
        //  Pentes : la cotation automatique de tout le plan
        // ─────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Parcourt le plan et cote la pente de chaque canalisation, avec son verdict.
        ///
        /// **Ce que le plan ne dit pas déjà.** La pente est dans les XData de chaque
        /// portion depuis `CANALISATION` et `CANALMODIF`, et `CanalisationRules` l'écrit
        /// noir sur blanc : « deux portions qui ne diffèrent que par leur pente portent la
        /// MÊME étiquette, puisque **le plan n'affiche pas la pente** ». La donnée est donc
        /// dans le dessin et invisible — une contre-pente peut s'y trouver sans que rien
        /// ne le dise.
        ///
        /// Les seuils du verdict sont ceux du référentiel AROD, sourcés sur
        /// <see cref="PenteRules"/> : cible de conception 2–3 %, planchers normatifs selon
        /// que la canalisation est enterrée ou en élévation. Aucun n'est inventé, et le
        /// barème fin Ø → pente qui n'existe pas dans les sources n'est pas suppléé.
        ///
        /// **La pente réelle sert de contrôle.** Quand les profondeurs des deux bouts sont
        /// connues, `CoupeRules.PenteReelle` donne la pente que le calage produit
        /// réellement ; elle « doit retomber sur la pente saisie, et un écart signale un
        /// diamètre qui change ou une profondeur verrouillée ». La cote montre alors les
        /// deux.
        /// </summary>
        private static void CoterPentes(Document doc, Database db, Editor ed)
        {
            bool toutRefaire = DemandeReprise(ed,
                "\nCoter [Manquantes/Toutes] <Manquantes>: ",
                "Les anciennes cotes de pente seront retirées et reposées à la pente"
                + " courante.");

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    // ── les pentes RÉELLES, par la même lecture du réseau que COUPE et
                    // FILEAU. Lue d'abord : elle n'écrit rien, et un plan sans ouvrage
                    // n'empêche pas de coter les pentes déclarées.
                    Dictionary<string, double> reelles = PentesReelles(tr, db);

                    // ── un seul parcours pour savoir qui est déjà coté
                    Dictionary<string, List<ObjectId>> existantes = CotesExistantes(
                        tr, db, AssainissementDraw.XDataAppCotePente, StringComparer.Ordinal);
                    List<string> dejaCotees = new List<string>(existantes.Keys);

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    // ── un second pour relever les canalisations, en gardant ce qui a été
                    // lu : y revenir coûterait un troisième tour.
                    List<string> handles = new List<string>();
                    Dictionary<string, Polyline> parHandle =
                        new Dictionary<string, Polyline>(StringComparer.Ordinal);
                    Dictionary<string, PipeType> types =
                        new Dictionary<string, PipeType>(StringComparer.Ordinal);
                    Dictionary<string, Situation> situations =
                        new Dictionary<string, Situation>(StringComparer.Ordinal);
                    Dictionary<string, double> pentes =
                        new Dictionary<string, double>(StringComparer.Ordinal);

                    BilanCotePente bilan = new BilanCotePente();
                    Dictionary<VerdictPente, int> comptes = new Dictionary<VerdictPente, int>();

                    foreach (ObjectId id in btr)
                    {
                        Polyline pl = tr.GetObject(id, OpenMode.ForRead) as Polyline;
                        if (pl == null || pl.NumberOfVertices < 2) continue;

                        PipeType t;
                        double d;
                        string m;
                        Situation sit;
                        double pente;
                        if (!PipeCommands.LireXData(pl, out t, out d, out m, out sit, out pente))
                            continue;

                        string h = pl.Handle.ToString();
                        handles.Add(h);
                        parHandle[h] = pl;
                        types[h] = t;
                        situations[h] = sit;
                        pentes[h] = pente;
                    }

                    List<string> aFaire = EtiquetageRules.AEtiqueter(
                        handles, dejaCotees, toutRefaire);
                    bilan.DejaCotees = toutRefaire
                        ? 0
                        : EtiquetageRules.DejaEtiquetees(handles, dejaCotees);

                    CreerCalqueCotes(tr, db);
                    string pose = null;

                    foreach (string h in aFaire)
                    {
                        double declaree = pentes[h];
                        double reelle;
                        if (!reelles.TryGetValue(h, out reelle)) reelle = double.NaN;

                        VerdictPente verdict = PenteRules.Juger(declaree, types[h], situations[h]);
                        int n;
                        comptes[verdict] = comptes.TryGetValue(verdict, out n) ? n + 1 : 1;

                        string texte = PenteRules.Libelle(declaree, reelle,
                                                          types[h], situations[h]);

                        // Pas de pente à coter : on ne pose rien, et en mode « toutes » on
                        // n'efface pas non plus l'ancienne cote — effacer un nombre pour
                        // n'en écrire aucun ferait perdre au plan ce qu'il portait.
                        if (texte == null) { bilan.SansPente++; continue; }

                        Point3d ancre, texteAu;
                        if (!PointsDeCote(parHandle[h], out ancre, out texteAu))
                        {
                            bilan.TropCourtes++;
                            continue;
                        }

                        if (toutRefaire)
                        {
                            List<ObjectId> vieilles;
                            if (existantes.TryGetValue(h, out vieilles))
                                bilan.Retirees += Effacer(tr, vieilles);
                        }

                        Entity porteuse;
                        pose = DefautCommands.PoserLigneDeRepere(tr, db, btr, ancre, texteAu,
                            texte, CalquesArod.CotesOuvrages, out porteuse);
                        AssainissementDraw.Marquer(tr, db, porteuse,
                            AssainissementDraw.XDataAppCotePente, h);
                        bilan.Posees++;
                    }

                    tr.Commit();

                    ed.WriteMessage("\n✓ " + PenteRules.Bilan(bilan));
                    RelevePentes(ed, comptes, types, situations, handles, pentes);
                    if (bilan.Posees > 0)
                    {
                        ed.WriteMessage($"\n  Sur {CalquesArod.CotesOuvrages}, par"
                            + $" « {pose} » — déplaçables à la souris. Posées à droite du"
                            + " sens d'écoulement, l'étiquette de Ø occupant l'axe.");
                    }
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Les pentes RÉELLES par handle de polyligne, déduites des profondeurs calées.
        ///
        /// Par la même lecture du réseau et le même calcul que `COUPE` — celles déjà
        /// écrites conservées, les manquantes complétées — de sorte qu'une cote du plan ne
        /// puisse pas contredire le profil en long.
        ///
        /// Vide quand le plan n'a pas d'ouvrage repéré : il n'y a alors aucune profondeur,
        /// donc aucune pente réelle, et les pentes DÉCLARÉES se cotent quand même.
        /// </summary>
        private static Dictionary<string, double> PentesReelles(Transaction tr, Database db)
        {
            Dictionary<string, double> sortie =
                new Dictionary<string, double>(StringComparer.Ordinal);

            Reseau res = ReseauLecture.Lire(tr, db);
            if (res.Reperes.Count == 0 || res.Canaux.Count == 0) return sortie;

            int verrous;
            List<OuvrageFilEau> ouvrages = res.Ouvrages(tr, out verrous);
            ResultatFilEau calcul = FilEauRules.Calculer(ouvrages, res.Canaux);

            for (int i = 0; i < res.Canaux.Count && i < res.CanauxIds.Count; i++)
            {
                CanalFilEau c = res.Canaux[i];
                Profondeur amont, aval;
                if (!calcul.Profondeurs.TryGetValue(c.AmontId, out amont)) continue;
                if (!calcul.Profondeurs.TryGetValue(c.AvalId, out aval)) continue;

                double p = CoupeRules.PenteReelle(amont.Valeur, aval.Valeur, c.Longueur);
                if (double.IsNaN(p)) continue;

                Entity ent = tr.GetObject(res.CanauxIds[i], OpenMode.ForRead) as Entity;
                if (ent == null) continue;
                sortie[ent.Handle.ToString()] = p;
            }
            return sortie;
        }

        /// <summary>
        /// Où ancrer la cote d'une canalisation, et où écrire son texte.
        ///
        /// L'ancre est le milieu de la CORDE du plus long segment — exactement là où
        /// `PoserFleche` pose l'étiquette de Ø, par le même
        /// <c>CanalisationRules.SegmentLePlusLong</c>. Les deux annotations d'une même
        /// canalisation partent donc du même point, ce qui se lit comme un ensemble.
        ///
        /// Le texte part **à droite du sens d'écoulement** (perpendiculaire, angle − 90°).
        /// À droite et non à gauche : l'étiquette de Ø occupe l'axe, et son repli en MTEXT
        /// est ancré en bas à gauche, donc s'étend vers la gauche du tracé. La distance est
        /// celle des cotes de profondeur, pour que toutes les cotes automatiques de `A610`
        /// se tiennent au même retrait.
        ///
        /// Faux si le tracé est trop court pour avoir un segment — le même refus que
        /// `PoserFleche`.
        /// </summary>
        private static bool PointsDeCote(Polyline pl, out Point3d ancre, out Point3d texteAu)
        {
            return PointsDeCote(pl, out ancre, out texteAu, false);
        }

        /// <summary>
        /// Le même ancrage, avec le choix du côté : à droite du sens d'écoulement par
        /// défaut, à GAUCHE sur demande.
        ///
        /// Deux cotes automatiques peuvent viser la même canalisation — sa pente et
        /// l'espacement de la portée qui la contient — et les poser du même côté les
        /// superposerait. La pente va à droite, l'espacement à gauche.
        ///
        /// Réserve assumée : le repli en MTEXT de l'étiquette de Ø est ancré en bas à
        /// gauche, donc s'étend aussi vers la gauche. Ce repli n'arrive que lorsque le bloc
        /// de flèche du gabarit manque au dessin — cas déjà signalé par `CANALISATION` — et
        /// les deux textes peuvent alors se chevaucher.
        /// </summary>
        private static bool PointsDeCote(Polyline pl, out Point3d ancre, out Point3d texteAu,
                                          bool aGauche)
        {
            ancre = Point3d.Origin;
            texteAu = Point3d.Origin;
            if (pl == null || pl.NumberOfVertices < 2) return false;

            List<double> longueurs = new List<double>();
            for (int i = 0; i < pl.NumberOfVertices - 1; i++)
            {
                longueurs.Add(pl.GetPoint2dAt(i).GetDistanceTo(pl.GetPoint2dAt(i + 1)));
            }
            int seg = CanalisationRules.SegmentLePlusLong(longueurs);
            if (seg < 0) return false;

            Point2d a = pl.GetPoint2dAt(seg);
            Point2d b = pl.GetPoint2dAt(seg + 1);
            ancre = new Point3d((a.X + b.X) / 2.0, (a.Y + b.Y) / 2.0, 0.0);

            double angle = Math.Atan2(b.Y - a.Y, b.X - a.X)
                         + (aGauche ? Math.PI / 2.0 : -Math.PI / 2.0);
            double tx, ty;
            CoteProfondeurRules.PointTexte(ancre.X, ancre.Y, angle,
                CoteProfondeurRules.DistanceCote, out tx, out ty);
            texteAu = new Point3d(tx, ty, 0.0);
            return true;
        }

        /// <summary>
        /// Le relevé des verdicts, et ce qu'ils signifient — en console, pas sur le plan,
        /// qui n'a pas la place.
        ///
        /// Ne dit **que** ce qui est arrivé, et nomme les canalisations concernées pour les
        /// cas qui demandent une reprise : un « 3 contre-pentes » sans savoir lesquelles
        /// n'avance à rien.
        /// </summary>
        private static void RelevePentes(Editor ed, Dictionary<VerdictPente, int> comptes,
                                          Dictionary<string, PipeType> types,
                                          Dictionary<string, Situation> situations,
                                          List<string> handles,
                                          Dictionary<string, double> pentes)
        {
            VerdictPente[] ordre =
            {
                VerdictPente.ContrePente, VerdictPente.Nulle, VerdictPente.SousLeMinimum,
                VerdictPente.SousLaCible, VerdictPente.DansLaCible,
                VerdictPente.AuDelaDeLaCible, VerdictPente.NonDeclaree,
                VerdictPente.SansObjet
            };

            foreach (VerdictPente v in ordre)
            {
                int n;
                if (!comptes.TryGetValue(v, out n) || n == 0) continue;
                ed.WriteMessage($"\n  {n} {PenteRules.NomVerdict(v)}");

                // L'explication a besoin d'un type et d'une situation : on prend ceux de
                // la PREMIÈRE canalisation de ce verdict, parce que le minimum applicable
                // en dépend et qu'un message générique citerait la mauvaise norme.
                foreach (string h in handles)
                {
                    if (PenteRules.Juger(pentes[h], types[h], situations[h]) != v) continue;
                    string txt = PenteRules.Explication(v, types[h], situations[h]);
                    if (txt != null) ed.WriteMessage("\n      " + txt);
                    break;
                }
            }
        }


        // ─────────────────────────────────────────────────────────────────────────
        //  Regards : la cotation automatique des dimensions d'ouvrage
        // ─────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Parcourt le plan et cote la dimension de chaque ouvrage repéré, avec ce qu'elle
        /// dit de son ACCÈS.
        ///
        /// **Il n'y a pas de « diamètre » à lire.** Le gabarit n'a que des regards carrés —
        /// `Regard 20x20` à `120x120`, sans `90x90` et sans aucun regard rond (relevé dans
        /// `_trame-arod-extrait.dxf`). La dimension est un CÔTÉ, en centimètres ; le barème
        /// normatif, lui, parle de `DN/ID` en millimètres.
        ///
        /// **Et le barème existe.** `regles_conception.md` §6.2 cite NF EN 476 via F70-I
        /// §2.7.3 p. 35 : `DN/ID ≥ 1000` = regards visitables, `800 à 1000` = accès
        /// exceptionnel avec harnais. Les deux seuils tombent entre deux tailles du
        /// gabarit, ce qui rend la qualification immédiatement lisible : `80x80` est le cas
        /// du harnais, `100x100` le premier visitable.
        ///
        /// **Trois sources pour la dimension, dans cet ordre d'autorité :** l'attribut
        /// `DIMENSIONREGARD` de l'étiquette, qui porte la cote MESURÉE ; l'état de
        /// visibilité du bloc dynamique `R01Carre`, que le gabarit nomme par le côté en cm ;
        /// le nom du bloc `Regard NxN`. Les deux dernières sont des tailles de CATALOGUE, et
        /// la cote le dit — `RegardRules.FormatCote` est explicite : « le symbole est un
        /// symbole, l'étiquette est la donnée ».
        /// </summary>
        private static void CoterRegards(Document doc, Database db, Editor ed)
        {
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    bool toutRefaire = DemandeReprise(ed,
                        "\nCoter [Manquantes/Toutes] <Manquantes>: ",
                        "Les anciennes cotes de dimension seront retirées et reposées à la"
                        + " dimension courante.");

                    Dictionary<string, List<ObjectId>> existantes = CotesExistantes(
                        tr, db, AssainissementDraw.XDataAppCoteDimension,
                        StringComparer.OrdinalIgnoreCase);
                    List<string> dejaCotees = new List<string>(existantes.Keys);

                    // Les cotes de PROFONDEUR déjà posées : des obstacles, pas des
                    // doublons. Sans elles, les deux passages viseraient le même vide
                    // autour de l'ouvrage et leurs textes se superposeraient.
                    Dictionary<string, List<ObjectId>> autres = CotesExistantes(
                        tr, db, AssainissementDraw.XDataAppCoteProfondeur,
                        StringComparer.OrdinalIgnoreCase);

                    List<string> aFaire = RegardCoteRules.ACoter(
                        res.Reperes, dejaCotees, toutRefaire);

                    BilanCoteRegard bilan = new BilanCoteRegard();
                    bilan.DejaCotees = toutRefaire
                        ? 0
                        : RegardCoteRules.DejaCotees(res.Reperes, dejaCotees);
                    Dictionary<AccesRegard, int> comptes = new Dictionary<AccesRegard, int>();

                    CreerCalqueCotes(tr, db);
                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    string pose = null;
                    foreach (string repere in aFaire)
                    {
                        bool duSymbole;
                        double a, b;
                        if (!DimensionOuvrage(tr, res, repere, out a, out b, out duSymbole))
                        {
                            bilan.SansDimension++;
                            continue;
                        }

                        bool estRegard = repere.StartsWith(RegardConfig.PrefixeRepere,
                                                           StringComparison.OrdinalIgnoreCase);
                        AccesRegard acces = RegardCoteRules.Acces(a, b, estRegard);
                        int n;
                        comptes[acces] = comptes.TryGetValue(acces, out n) ? n + 1 : 1;

                        string texte = RegardCoteRules.Texte(repere, a, b, estRegard, duSymbole);
                        if (texte == null) { bilan.SansDimension++; continue; }

                        double x, y;
                        if (!res.Position(repere, out x, out y)) { bilan.SansPosition++; continue; }

                        if (toutRefaire)
                        {
                            List<ObjectId> vieilles;
                            if (existantes.TryGetValue(repere, out vieilles))
                                bilan.Retirees += Effacer(tr, vieilles);
                        }

                        List<ObjectId> obstacles;
                        autres.TryGetValue(repere, out obstacles);

                        double angle = CoteProfondeurRules.DirectionLibre(
                            DirectionsOccupees(tr, res, repere, x, y, obstacles));
                        double tx, ty;
                        CoteProfondeurRules.PointTexte(x, y, angle,
                            CoteProfondeurRules.DistanceCote, out tx, out ty);

                        Entity porteuse;
                        pose = DefautCommands.PoserLigneDeRepere(tr, db, btr,
                            new Point3d(x, y, 0), new Point3d(tx, ty, 0), texte,
                            CalquesArod.CotesOuvrages, out porteuse);
                        AssainissementDraw.Marquer(tr, db, porteuse,
                            AssainissementDraw.XDataAppCoteDimension, repere);
                        if (duSymbole) bilan.DepuisLeSymbole++;
                        bilan.Posees++;
                    }

                    tr.Commit();

                    ed.WriteMessage("\n✓ " + RegardCoteRules.Bilan(bilan));

                    AccesRegard[] ordre =
                    {
                        AccesRegard.Visitable, AccesRegard.Harnais, AccesRegard.NonQualifie,
                        AccesRegard.SansObjet, AccesRegard.Inconnu
                    };
                    foreach (AccesRegard acc in ordre)
                    {
                        int n;
                        if (!comptes.TryGetValue(acc, out n) || n == 0) continue;
                        ed.WriteMessage($"\n  {n} {RegardCoteRules.NomAcces(acc)}");
                        string txt = RegardCoteRules.Explication(acc);
                        if (txt != null) ed.WriteMessage("\n      " + txt);
                    }

                    string res1 = RegardCoteRules.ReserveSymbole(bilan);
                    if (res1 != null) ed.WriteMessage("\n  " + res1);
                    string res2 = RegardCoteRules.Explication(bilan);
                    if (res2 != null) ed.WriteMessage("\n  " + res2);
                    if (bilan.Posees > 0)
                    {
                        ed.WriteMessage("\n  " + RegardCoteRules.HypotheseEnterre);
                        ed.WriteMessage($"\n  Sur {CalquesArod.CotesOuvrages}, par"
                            + $" « {pose} » — déplaçables à la souris. Posées dans le plus"
                            + " grand vide autour de l'ouvrage, les cotes de profondeur"
                            + " déjà en place comptant comme obstacles.");
                    }
                    FilEauCommands.Avertit(ed, res);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// La dimension d'un ouvrage, cherchée dans l'ordre d'autorité : l'étiquette, puis
        /// l'état de visibilité du bloc dynamique, puis le nom du bloc.
        ///
        /// <paramref name="duSymbole"/> dit que la valeur ne vient PAS de l'étiquette. Ce
        /// n'est pas un détail : l'étiquette porte la cote mesurée, le symbole une taille de
        /// catalogue, et le gabarit n'en offre que neuf. Confondre les deux ferait passer un
        /// choix de symbole pour un relevé.
        ///
        /// L'état de visibilité avant le nom du bloc, parce que c'est l'ordre de
        /// l'information : sur un plan tracé avec le gabarit, `REGARD` pose `R01Carre`, dont
        /// le NOM ne dit rien et dont l'état vaut le côté en cm.
        /// </summary>
        private static bool DimensionOuvrage(Transaction tr, Reseau res, string repere,
                                             out double aCm, out double bCm, out bool duSymbole)
        {
            aCm = double.NaN;
            bCm = double.NaN;
            duSymbole = false;

            ObjectId etq;
            if (res.Etiquettes.TryGetValue(repere, out etq))
            {
                BlockReference be = tr.GetObject(etq, OpenMode.ForRead) as BlockReference;
                string dim = ReseauLecture.LireAttribut(tr, be, RegardConfig.TagDimension);
                if (RegardCoteRules.Dimensions(dim, out aCm, out bCm)) return true;
            }

            ObjectId symb;
            if (!res.Symboles.TryGetValue(repere, out symb)) return false;
            BlockReference bs = tr.GetObject(symb, OpenMode.ForRead) as BlockReference;
            if (bs == null) return false;

            duSymbole = true;

            // L'état de visibilité du gabarit vaut le CÔTÉ EN CM (« 50 ») : un seul nombre,
            // donc un carré.
            string etat = AssainissementDraw.EtatVisibilite(bs);
            double cote;
            if (!string.IsNullOrWhiteSpace(etat)
                && double.TryParse(etat.Trim().Replace(',', '.'), NumberStyles.Float,
                                   CultureInfo.InvariantCulture, out cote)
                && cote > 0)
            {
                aCm = cote;
                bCm = cote;
                return true;
            }

            if (RegardCoteRules.Dimensions(ReseauLecture.NomBloc(tr, bs), out aCm, out bCm))
                return true;

            duSymbole = false;
            return false;
        }


        // ─────────────────────────────────────────────────────────────────────────
        //  Espacement : le contrôle de la distance entre regards de visite
        // ─────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Contrôle la distance entre regards de visite consécutifs, et la cote.
        ///
        /// **Deux textes, un maximum et un standard.** CEREMA 2014 p. 15-16 : « regard de
        /// visite tous les 80 m maxi (standard 50 m) ». F70-I §2.7.3 p. 35 fixe le même
        /// maximum au CCTP pour les regards `DN/ID ≥ 1000`. Le maximum s'applique donc
        /// sans condition de dimension — c'est la règle CEREMA — et la citation de F70-I
        /// s'ajoute quand les deux regards de la portée sont visitables, ce que le passage
        /// sait juger par <see cref="RegardCoteRules"/>.
        ///
        /// **La distance se mesure le long du réseau**, en longueur développée cumulée, et
        /// **une grille ne coupe pas une portée** : la règle parle de regards de VISITE.
        /// Un collecteur `R1 → G1 → R2` de 120 m est une portée de 120 m, pas deux de 60.
        ///
        /// Tout le parcours et le verdict sont dans <see cref="EspacementRegardsRules"/>,
        /// pur et testé.
        /// </summary>
        private static void CoterEspacement(Document doc, Database db, Editor ed)
        {
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    bool toutRefaire = DemandeReprise(ed,
                        "\nCoter [Manquantes/Toutes] <Manquantes>: ",
                        "Les anciennes cotes d'espacement seront retirées et reposées aux"
                        + " longueurs courantes.");

                    // Les regards de VISITE : ceux dont le repère porte le préfixe des
                    // regards. Une grille, un caniveau, un té ou un siphon ont les leurs,
                    // et ne sont pas des regards de visite.
                    List<string> regards = new List<string>();
                    foreach (string r in res.Reperes)
                    {
                        if (r != null && r.StartsWith(RegardConfig.PrefixeRepere,
                                                      StringComparison.OrdinalIgnoreCase))
                            regards.Add(r);
                    }

                    List<PorteeEntreRegards> portees = EspacementRegardsRules.Portees(
                        res.Reperes, res.Canaux, regards);

                    Dictionary<string, List<ObjectId>> existantes = CotesExistantes(
                        tr, db, AssainissementDraw.XDataAppCoteEspacement,
                        StringComparer.OrdinalIgnoreCase);

                    // Les portées à coter, par leur clé — le chemin, pas une entité.
                    List<string> cles = new List<string>();
                    Dictionary<string, PorteeEntreRegards> parCle =
                        new Dictionary<string, PorteeEntreRegards>(StringComparer.OrdinalIgnoreCase);
                    Dictionary<VerdictEspacement, int> comptes =
                        new Dictionary<VerdictEspacement, int>();

                    foreach (PorteeEntreRegards p in portees)
                    {
                        VerdictEspacement v = EspacementRegardsRules.Juger(p);
                        int n;
                        comptes[v] = comptes.TryGetValue(v, out n) ? n + 1 : 1;

                        string cle = EspacementRegardsRules.Cle(p);
                        if (cle == null) continue;
                        if (parCle.ContainsKey(cle)) continue;
                        parCle[cle] = p;
                        cles.Add(cle);
                    }

                    List<string> dejaCotees = new List<string>(existantes.Keys);
                    List<string> aFaire = CoteProfondeurRules.ACoter(cles, dejaCotees,
                                                                     toutRefaire);

                    BilanEspacement bilan = new BilanEspacement();
                    bilan.DejaCotees = toutRefaire
                        ? 0
                        : CoteProfondeurRules.DejaCotees(cles, dejaCotees);

                    CreerCalqueCotes(tr, db);
                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    string pose = null;
                    bool deuxVisitables = false;
                    foreach (string cle in aFaire)
                    {
                        PorteeEntreRegards p = parCle[cle];
                        string texte = EspacementRegardsRules.Texte(p);
                        if (texte == null)
                        {
                            if (double.IsNaN(p.Longueur)) bilan.SansLongueur++;
                            continue;
                        }

                        Polyline pl = PolyligneLaPlusLongue(tr, res, p);
                        Point3d ancre, texteAu;
                        if (pl == null || !PointsDeCote(pl, out ancre, out texteAu, true))
                        {
                            bilan.SansPosition++;
                            continue;
                        }

                        if (toutRefaire)
                        {
                            List<ObjectId> vieilles;
                            if (existantes.TryGetValue(cle, out vieilles))
                                bilan.Retirees += Effacer(tr, vieilles);
                        }

                        Entity porteuse;
                        pose = DefautCommands.PoserLigneDeRepere(tr, db, btr, ancre, texteAu,
                            texte, CalquesArod.CotesOuvrages, out porteuse);
                        AssainissementDraw.Marquer(tr, db, porteuse,
                            AssainissementDraw.XDataAppCoteEspacement, cle);
                        bilan.Posees++;

                        if (EstVisitable(tr, res, p.Amont) && EstVisitable(tr, res, p.Aval))
                            deuxVisitables = true;
                    }

                    tr.Commit();

                    ed.WriteMessage("\n✓ " + EspacementRegardsRules.Bilan(bilan));

                    VerdictEspacement[] ordre =
                    {
                        VerdictEspacement.AuDelaDuMaximum, VerdictEspacement.AuDelaDuStandard,
                        VerdictEspacement.DansLeStandard, VerdictEspacement.SansAval,
                        VerdictEspacement.Indeterminee
                    };
                    foreach (VerdictEspacement v in ordre)
                    {
                        int n;
                        if (!comptes.TryGetValue(v, out n) || n == 0) continue;
                        ed.WriteMessage($"\n  {n} portee(s) {EspacementRegardsRules.NomVerdict(v)}");
                        string txt = EspacementRegardsRules.Explication(v, deuxVisitables);
                        if (txt != null) ed.WriteMessage("\n      " + txt);
                    }

                    string expl = EspacementRegardsRules.Explication(
                        portees.Count, res.Reperes.Count, regards.Count);
                    if (expl != null) ed.WriteMessage("\n  " + expl);

                    if (portees.Count >= EspacementRegardsRules.MaxPortees)
                    {
                        ed.WriteMessage($"\n  ⚠ {EspacementRegardsRules.MaxPortees} portées :"
                            + " le parcours a été borné. Un réseau qui en produit autant a"
                            + " des embranchements en cascade — le relevé est partiel.");
                    }
                    ed.WriteMessage("\n  " + EspacementRegardsRules.HorsControle);
                    if (bilan.Posees > 0)
                    {
                        ed.WriteMessage($"\n  Sur {CalquesArod.CotesOuvrages}, par"
                            + $" « {pose} » — à GAUCHE du sens d'écoulement, l'opposé de la"
                            + " cote de pente, sur la plus longue canalisation de la"
                            + " portée.");
                    }
                    FilEauCommands.Avertit(ed, res);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// La plus longue canalisation d'une portée : c'est là que la cote est ancrée.
        ///
        /// La plus longue, et non la première : sur une portée qui enchaîne un tronçon de
        /// 2 m et un de 90 m, c'est le second qui porte la portée et qu'on regarde. Null
        /// si aucune n'est exploitable.
        /// </summary>
        private static Polyline PolyligneLaPlusLongue(Transaction tr, Reseau res,
                                                       PorteeEntreRegards p)
        {
            Polyline meilleure = null;
            double max = double.NegativeInfinity;

            foreach (int rang in p.Canaux)
            {
                if (rang < 0 || rang >= res.CanauxIds.Count) continue;
                Polyline pl = tr.GetObject(res.CanauxIds[rang], OpenMode.ForRead) as Polyline;
                if (pl == null || pl.NumberOfVertices < 2) continue;

                double l = res.Canaux[rang].Longueur;
                if (double.IsNaN(l) || double.IsInfinity(l)) l = 0;
                if (l > max) { max = l; meilleure = pl; }
            }
            return meilleure;
        }

        /// <summary>
        /// Vrai si cet ouvrage est un regard VISITABLE au sens de NF EN 476 — la condition
        /// sous laquelle F70-I §2.7.3 attache le maximum de 80 m. La citer à tort serait
        /// aussi faux que l'omettre.
        /// </summary>
        private static bool EstVisitable(Transaction tr, Reseau res, string repere)
        {
            if (string.IsNullOrWhiteSpace(repere)) return false;

            bool duSymbole;
            double a, b;
            if (!DimensionOuvrage(tr, res, repere, out a, out b, out duSymbole)) return false;

            bool estRegard = repere.StartsWith(RegardConfig.PrefixeRepere,
                                               StringComparison.OrdinalIgnoreCase);
            return RegardCoteRules.Acces(a, b, estRegard) == AccesRegard.Visitable;
        }


        // ─────────────────────────────────────────────────────────────────────────
        //  Direction : le contrôle des changements de direction sans regard
        // ─────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Contrôle les changements de direction du plan et signale ceux qui n'ont pas de
        /// regard au sommet.
        ///
        /// **La règle est sourcée, le seuil ne l'est pas.** CEREMA 2014 p. 15-16, dans la
        /// phrase même qui donne les 80 m : « regard de visite tous les 80 m maxi
        /// (standard 50 m), regard à chaque changement de pente/direction ». Mais aucun
        /// texte dépouillé ne dit à partir de quel angle il y a changement de direction —
        /// un collecteur courbe en change continûment sans qu'aucun coude existe. Le seuil
        /// est donc **demandé**, et son défaut de 15° est le plus petit coude du catalogue
        /// AROD, pas une norme. Voir <see cref="ChangementDirectionRules"/>.
        ///
        /// **Pas de garde sur les ouvrages.** Contrairement aux autres passages, celui-ci
        /// ne s'arrête pas quand le plan n'a aucun ouvrage repéré : c'est au contraire le
        /// cas où tous les coudes sont sans regard, donc celui qu'il faut rapporter.
        ///
        /// **Un coude conforme ne reçoit aucune annotation.** C'est un contrôle : un plan
        /// couvert de mentions « conforme » ne se lit plus. Le compte des conformes va en
        /// console.
        /// </summary>
        private static void CoterDirection(Document doc, Database db, Editor ed)
        {
            double seuil = DemandeSeuilCoude(ed);
            if (double.IsNaN(seuil)) return;

            bool toutRefaire = DemandeReprise(ed,
                "\nSignaler [Manquantes/Toutes] <Manquantes>: ",
                "Les anciennes annotations de coude seront retirées et reposées.");

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    // Lu, mais SANS garde : un plan sans ouvrage repéré est précisément le
                    // cas où tous les coudes sont sans regard.
                    Reseau res = ReseauLecture.Lire(tr, db);

                    Dictionary<string, List<ObjectId>> existantes = CotesExistantes(
                        tr, db, AssainissementDraw.XDataAppCoteCoude, StringComparer.Ordinal);

                    CreerCalqueCotes(tr, db);
                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    BilanCoude bilan = new BilanCoude();
                    Dictionary<VerdictCoude, int> comptes = new Dictionary<VerdictCoude, int>();
                    int canalisations = 0;
                    string pose = null;

                    foreach (ObjectId id in btr)
                    {
                        Polyline pl = tr.GetObject(id, OpenMode.ForRead) as Polyline;
                        if (pl == null || pl.NumberOfVertices < 3) continue;

                        PipeType t;
                        double d;
                        string m;
                        Situation sit;
                        double pente;
                        if (!PipeCommands.LireXData(pl, out t, out d, out m, out sit, out pente))
                            continue;
                        canalisations++;

                        List<double> pts = new List<double>();
                        List<double> bulges = new List<double>();
                        for (int i = 0; i < pl.NumberOfVertices; i++)
                        {
                            Point2d p = pl.GetPoint2dAt(i);
                            pts.Add(p.X);
                            pts.Add(p.Y);
                            if (i < pl.NumberOfVertices - 1) bulges.Add(pl.GetBulgeAt(i));
                        }

                        int indeterminees;
                        List<Coude> coudes = ChangementDirectionRules.Coudes(
                            pts, bulges, seuil, out indeterminees);
                        bilan.Indeterminees += indeterminees;
                        bilan.Releves += coudes.Count;

                        string handle = pl.Handle.ToString();

                        foreach (Coude c in coudes)
                        {
                            string ouvrage;
                            VerdictCoude v = Verdict(res, c, out ouvrage);
                            int n;
                            comptes[v] = comptes.TryGetValue(v, out n) ? n + 1 : 1;

                            string texte = ChangementDirectionRules.Texte(c, v, ouvrage);
                            if (texte == null) { bilan.Conformes++; continue; }

                            string cle = ChangementDirectionRules.Cle(handle, c.Sommet);
                            if (cle == null) continue;

                            bool deja = existantes.ContainsKey(cle);
                            if (deja && !toutRefaire) { bilan.DejaSignales++; continue; }
                            if (deja)
                            {
                                bilan.Retirees += Effacer(tr, existantes[cle]);
                            }

                            double angle = CoteProfondeurRules.DirectionLibre(
                                TangentesDuCoude(pts, bulges, c.Sommet));
                            double tx, ty;
                            CoteProfondeurRules.PointTexte(c.X, c.Y, angle,
                                CoteProfondeurRules.DistanceCote, out tx, out ty);

                            Entity porteuse;
                            pose = DefautCommands.PoserLigneDeRepere(tr, db, btr,
                                new Point3d(c.X, c.Y, 0), new Point3d(tx, ty, 0), texte,
                                CalquesArod.CotesOuvrages, out porteuse);
                            AssainissementDraw.Marquer(tr, db, porteuse,
                                AssainissementDraw.XDataAppCoteCoude, cle);
                            bilan.Posees++;
                        }
                    }

                    tr.Commit();

                    ed.WriteMessage("\n✓ " + ChangementDirectionRules.Bilan(bilan));

                    VerdictCoude[] ordre =
                    {
                        VerdictCoude.SansOuvrage, VerdictCoude.OuvrageNonRegard,
                        VerdictCoude.AvecRegard
                    };
                    foreach (VerdictCoude v in ordre)
                    {
                        int n;
                        if (!comptes.TryGetValue(v, out n) || n == 0) continue;
                        ed.WriteMessage($"\n  {n} {ChangementDirectionRules.NomVerdict(v)}");
                        string txt = ChangementDirectionRules.Explication(v);
                        if (txt != null) ed.WriteMessage("\n      " + txt);
                    }

                    string expl = ChangementDirectionRules.Explication(
                        bilan.Releves, canalisations, seuil);
                    if (expl != null) ed.WriteMessage("\n  " + expl);

                    ed.WriteMessage("\n  " + ChangementDirectionRules.OrigineSeuil(seuil));
                    ed.WriteMessage("\n  " + ChangementDirectionRules.HorsControle);
                    if (res.Reperes.Count == 0 && bilan.Releves > 0)
                    {
                        ed.WriteMessage("\n  ⚠ Aucun ouvrage repéré sur ce plan : TOUS les"
                            + " coudes sont donc sans regard. Si des regards existent mais"
                            + " ont été posés avant cette version, les reposer avec REGARD"
                            + " les rendra reconnaissables.");
                    }
                    if (bilan.Posees > 0)
                    {
                        ed.WriteMessage($"\n  Sur {CalquesArod.CotesOuvrages}, par"
                            + $" « {pose} » — posées vers l'EXTÉRIEUR du coude, dans le plus"
                            + " grand vide entre ses deux branches.");
                    }
                    FilEauCommands.Avertit(ed, res);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Ce qu'on trouve au sommet d'un coude : un regard de visite, un autre ouvrage, ou
        /// rien.
        ///
        /// La proximité est jugée par <c>FilEauRules.OuvrageLePlusProche</c> et sa
        /// tolérance de raccordement — la même qui décide qu'un bout de canalisation arrive
        /// SUR un ouvrage. Deux tolérances différentes pour la même question finiraient par
        /// se contredire.
        /// </summary>
        private static VerdictCoude Verdict(Reseau res, Coude c, out string ouvrage)
        {
            ouvrage = null;
            int i = FilEauRules.OuvrageLePlusProche(res.Positions, c.X, c.Y,
                                                    FilEauRules.ToleranceRaccord);
            if (i < 0 || i >= res.Reperes.Count) return VerdictCoude.SansOuvrage;

            ouvrage = res.Reperes[i];
            return ouvrage != null
                && ouvrage.StartsWith(RegardConfig.PrefixeRepere,
                                      StringComparison.OrdinalIgnoreCase)
                ? VerdictCoude.AvecRegard
                : VerdictCoude.OuvrageNonRegard;
        }

        /// <summary>
        /// Les deux directions occupées par les branches d'un coude : la tangente par
        /// laquelle le tracé ARRIVE, et celle par laquelle il repart.
        ///
        /// Données à <c>DirectionLibre</c>, elles placent l'annotation dans le plus grand
        /// vide entre les deux — c'est-à-dire à l'EXTÉRIEUR du coude, du côté où il reste
        /// de la place. Sur un coude à 90°, l'extérieur fait 270° de vide : c'est bien là
        /// qu'on écrit.
        ///
        /// La tangente d'arrivée est retournée (+π) parce que ce qui encombre le voisinage
        /// du sommet, c'est la branche d'où l'on vient, pas la direction du mouvement.
        /// </summary>
        private static List<double> TangentesDuCoude(IList<double> pts, IList<double> bulges,
                                                      int sommet)
        {
            List<double> angles = new List<double>();
            if (pts == null || sommet < 1 || 2 * (sommet + 1) + 1 >= pts.Count) return angles;

            double ax = pts[2 * (sommet - 1)], ay = pts[2 * (sommet - 1) + 1];
            double bx = pts[2 * sommet], by = pts[2 * sommet + 1];
            double cx = pts[2 * (sommet + 1)], cy = pts[2 * (sommet + 1) + 1];

            double bAvant = bulges != null && sommet - 1 < bulges.Count ? bulges[sommet - 1] : 0;
            double bApres = bulges != null && sommet < bulges.Count ? bulges[sommet] : 0;
            if (double.IsNaN(bAvant) || double.IsInfinity(bAvant)) bAvant = 0;
            if (double.IsNaN(bApres) || double.IsInfinity(bApres)) bApres = 0;

            angles.Add(MurArc.TangenteFin(ax, ay, bx, by, bAvant) + Math.PI);
            angles.Add(MurArc.TangenteDebut(bx, by, cx, cy, bApres));
            return angles;
        }

        /// <summary>
        /// Le seuil de déviation, en degrés. Demandé et non imposé, parce que la règle est
        /// sourcée mais pas le seuil : aucun texte dépouillé ne dit à partir de quel angle
        /// il y a changement de direction.
        ///
        /// Le défaut est le plus petit coude du catalogue AROD — 15° — et l'invite le dit,
        /// pour qu'un opérateur qui accepte le défaut sache ce qu'il accepte.
        /// </summary>
        private static double DemandeSeuilCoude(Editor ed)
        {
            ed.WriteMessage("\nLa regle vient de CEREMA 2014 p.15-16 : « regard a chaque"
                + " changement de direction ». Le SEUIL, lui, n'est dans aucune source.");
            PromptDoubleOptions opts = new PromptDoubleOptions(
                "\nDeviation minimale comptee comme coude [deg, defaut = plus petit coude"
                + " du catalogue AROD]: ")
            {
                DefaultValue = ChangementDirectionRules.SeuilDefautDeg,
                UseDefaultValue = true,
                AllowNegative = false,
                AllowZero = false
            };
            PromptDoubleResult r = ed.GetDouble(opts);
            if (r.Status != PromptStatus.OK) return double.NaN;
            return ChangementDirectionRules.SeuilValide(r.Value);
        }


        // ─────────────────────────────────────────────────────────────────────────
        //  Rupture : le contrôle des changements de pente sans regard
        // ─────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Contrôle les ruptures de pente du plan et signale celles qui n'ont pas de
        /// regard au point de jonction.
        ///
        /// **La moitié de phrase que `Direction` avait laissée.** CEREMA 2014 p. 15-16 :
        /// « regard de visite tous les 80 m maxi (standard 50 m), regard à chaque
        /// changement de **pente**/direction ».
        ///
        /// **Et ce n'était pas déjà couvert, contrairement à ce que j'ai soutenu deux
        /// fois.** Deux cas y échappaient : une jonction qui porte un ouvrage *qui n'est
        /// pas un regard de visite* — le réseau est alors correctement raccordé et rien ne
        /// le dit — et une jonction nue, que `ReseauLecture` signale bien mais comme
        /// « canalisation non raccordée », en ÉCARTANT les deux canalisations du réseau.
        /// Ce n'est pas le même diagnostic, ni la même action à prendre.
        ///
        /// Ce passage lit donc les canalisations **directement dans l'espace objet**, sans
        /// passer par la reconstitution du réseau, et appaire les bouts lui-même : c'est ce
        /// qui lui permet de voir ce que le réseau jette. Tout le raisonnement est dans
        /// <see cref="RupturePenteRules"/>, pur et testé.
        /// </summary>
        private static void CoterRupture(Document doc, Database db, Editor ed)
        {
            bool toutRefaire = DemandeReprise(ed,
                "\nSignaler [Manquantes/Toutes] <Manquantes>: ",
                "Les anciennes annotations de rupture seront retirées et reposées.");

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    // Lu, mais SANS garde : un plan sans ouvrage repéré est précisément le
                    // cas où toutes les ruptures sont sans regard.
                    Reseau res = ReseauLecture.Lire(tr, db);

                    Dictionary<string, List<ObjectId>> existantes = CotesExistantes(
                        tr, db, AssainissementDraw.XDataAppCoteRupture, StringComparer.Ordinal);

                    CreerCalqueCotes(tr, db);
                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    // Les canalisations, réduites à leurs deux bouts et à leur pente.
                    List<BoutCanal> canaux = new List<BoutCanal>();
                    Dictionary<string, Polyline> parHandle =
                        new Dictionary<string, Polyline>(StringComparer.Ordinal);
                    int avecPente = 0;

                    foreach (ObjectId id in btr)
                    {
                        Polyline pl = tr.GetObject(id, OpenMode.ForRead) as Polyline;
                        if (pl == null || pl.NumberOfVertices < 2) continue;

                        PipeType t;
                        double d;
                        string m;
                        Situation sit;
                        double pente;
                        if (!PipeCommands.LireXData(pl, out t, out d, out m, out sit, out pente))
                            continue;

                        Point2d a = pl.GetPoint2dAt(0);
                        Point2d b = pl.GetPoint2dAt(pl.NumberOfVertices - 1);
                        string h = pl.Handle.ToString();

                        canaux.Add(new BoutCanal
                        {
                            Handle = h,
                            XAmont = a.X, YAmont = a.Y,
                            XAval = b.X, YAval = b.Y,
                            Pente = pente
                        });
                        parHandle[h] = pl;
                        if (!double.IsNaN(pente)) avecPente++;
                    }

                    List<Rupture> ruptures = RupturePenteRules.Ruptures(
                        canaux, FilEauRules.ToleranceRaccord);

                    BilanRupture bilan = new BilanRupture();
                    bilan.Relevees = ruptures.Count;
                    Dictionary<VerdictRupture, int> comptes =
                        new Dictionary<VerdictRupture, int>();
                    string pose = null;

                    foreach (Rupture r in ruptures)
                    {
                        string ouvrage;
                        bool present, estRegard;
                        Ouvrage(res, r.X, r.Y, out present, out estRegard, out ouvrage);

                        VerdictRupture v = RupturePenteRules.Juger(r, present, estRegard);
                        int n;
                        comptes[v] = comptes.TryGetValue(v, out n) ? n + 1 : 1;

                        string texte = RupturePenteRules.Texte(r, v, ouvrage);
                        if (texte == null)
                        {
                            if (v == VerdictRupture.PenteNonDeclaree) bilan.Indeterminees++;
                            else bilan.Conformes++;
                            continue;
                        }

                        string cle = RupturePenteRules.Cle(r);
                        if (cle == null) continue;

                        bool deja = existantes.ContainsKey(cle);
                        if (deja && !toutRefaire) { bilan.DejaSignalees++; continue; }
                        if (deja) bilan.Retirees += Effacer(tr, existantes[cle]);

                        double angle = CoteProfondeurRules.DirectionLibre(
                            TangentesDeJonction(parHandle, r));
                        double tx, ty;
                        CoteProfondeurRules.PointTexte(r.X, r.Y, angle,
                            CoteProfondeurRules.DistanceCote, out tx, out ty);

                        Entity porteuse;
                        pose = DefautCommands.PoserLigneDeRepere(tr, db, btr,
                            new Point3d(r.X, r.Y, 0), new Point3d(tx, ty, 0), texte,
                            CalquesArod.CotesOuvrages, out porteuse);
                        AssainissementDraw.Marquer(tr, db, porteuse,
                            AssainissementDraw.XDataAppCoteRupture, cle);
                        bilan.Posees++;
                    }

                    tr.Commit();

                    ed.WriteMessage("\n✓ " + RupturePenteRules.Bilan(bilan));

                    VerdictRupture[] ordre =
                    {
                        VerdictRupture.SansOuvrage, VerdictRupture.OuvrageNonRegard,
                        VerdictRupture.PenteNonDeclaree, VerdictRupture.AvecRegard
                    };
                    foreach (VerdictRupture v in ordre)
                    {
                        int n;
                        if (!comptes.TryGetValue(v, out n) || n == 0) continue;
                        ed.WriteMessage($"\n  {n} {RupturePenteRules.NomVerdict(v)}");
                        string txt = RupturePenteRules.Explication(v);
                        if (txt != null) ed.WriteMessage("\n      " + txt);
                    }

                    string expl = RupturePenteRules.Explication(
                        ruptures.Count, canaux.Count, avecPente);
                    if (expl != null) ed.WriteMessage("\n  " + expl);

                    ed.WriteMessage("\n  " + RupturePenteRules.HorsControle);
                    if (bilan.Posees > 0)
                    {
                        ed.WriteMessage($"\n  Sur {CalquesArod.CotesOuvrages}, par"
                            + $" « {pose} » — dans le plus grand vide entre les deux"
                            + " canalisations de la jonction.");
                    }
                    FilEauCommands.Avertit(ed, res);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Ce qu'on trouve à un point : un ouvrage, et si c'en est un, s'il s'agit d'un
        /// regard de visite.
        ///
        /// La proximité est jugée par <c>FilEauRules.OuvrageLePlusProche</c> et sa
        /// tolérance de raccordement — la même qui décide qu'un bout de canalisation arrive
        /// SUR un ouvrage, et la même que pour les coudes. Trois tolérances pour la même
        /// question finiraient par se contredire.
        /// </summary>
        private static void Ouvrage(Reseau res, double x, double y,
                                    out bool present, out bool estRegard, out string repere)
        {
            present = false;
            estRegard = false;
            repere = null;

            int i = FilEauRules.OuvrageLePlusProche(res.Positions, x, y,
                                                    FilEauRules.ToleranceRaccord);
            if (i < 0 || i >= res.Reperes.Count) return;

            present = true;
            repere = res.Reperes[i];
            estRegard = repere != null
                     && repere.StartsWith(RegardConfig.PrefixeRepere,
                                          StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Les deux directions occupées au point d'une rupture : celle par laquelle la
        /// canalisation amont ARRIVE, et celle par laquelle l'aval repart.
        ///
        /// Mêmes tangentes que pour les coudes (<c>MurArc</c>), donc exactes sur un arc :
        /// une canalisation qui arrive en courbe n'occupe pas la direction de sa corde. La
        /// tangente d'arrivée est retournée, parce que ce qui encombre le voisinage du
        /// point, c'est la branche d'où l'on vient.
        ///
        /// Liste vide si l'une des deux polylignes manque — <c>DirectionLibre</c> retombe
        /// alors sur sa direction par défaut, ce qui vaut mieux que de ne rien poser.
        /// </summary>
        private static List<double> TangentesDeJonction(
            Dictionary<string, Polyline> parHandle, Rupture r)
        {
            List<double> angles = new List<double>();
            if (r == null) return angles;

            Polyline amont, aval;
            if (parHandle.TryGetValue(r.HandleAmont ?? string.Empty, out amont)
                && amont != null && amont.NumberOfVertices >= 2)
            {
                int n = amont.NumberOfVertices;
                Point2d p = amont.GetPoint2dAt(n - 2);
                Point2d q = amont.GetPoint2dAt(n - 1);
                angles.Add(MurArc.TangenteFin(p.X, p.Y, q.X, q.Y,
                                               amont.GetBulgeAt(n - 2)) + Math.PI);
            }
            if (parHandle.TryGetValue(r.HandleAval ?? string.Empty, out aval)
                && aval != null && aval.NumberOfVertices >= 2)
            {
                Point2d p = aval.GetPoint2dAt(0);
                Point2d q = aval.GetPoint2dAt(1);
                angles.Add(MurArc.TangenteDebut(p.X, p.Y, q.X, q.Y, aval.GetBulgeAt(0)));
            }
            return angles;
        }


        // ─────────────────────────────────────────────────────────────────────────
        //  Couverture : le contrôle de la hauteur de couverture
        // ─────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Contrôle la hauteur de couverture de chaque canalisation enterrée du réseau, et
        /// la cote.
        ///
        /// **Couverture n'est pas profondeur.** Le `Fe` du plan est la distance du sol au
        /// RADIER ; la couverture est la hauteur de terre au-dessus de la génératrice
        /// SUPÉRIEURE. Entre les deux, tout le diamètre extérieur. Confondre les deux
        /// ferait passer pour conforme un collecteur de 500 posé à 0,90 m de fil d'eau,
        /// dont la couverture réelle est de 0,40 m.
        ///
        /// Les seuils et leurs sources sont sur <see cref="CouvertureRules"/> : 0,80 m sous
        /// chaussée (F70-I p. 70), 0,60 m sous trottoir ou cour (fascicule 70), 0,30 m pour
        /// le grillage avertisseur (F70-I §6.8.3.3), 0,15 m de remblai initial (F70-I
        /// p. 72).
        ///
        /// **Le point contrôlé est l'AMONT** de chaque canalisation : le fil d'eau y est le
        /// plus haut, donc la couverture la plus faible.
        ///
        /// **Et la couverture calculée est un MAJORANT**, pour deux raisons que le passage
        /// énonce. Un passage sous le seuil est donc une certitude ; un dépassement n'est
        /// pas une preuve de conformité.
        /// </summary>
        private static void CoterCouverture(Document doc, Database db, Editor ed)
        {
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    bool toutRefaire = DemandeReprise(ed,
                        "\nCoter [Manquantes/Toutes] <Manquantes>: ",
                        "Les anciennes cotes de couverture seront retirées et reposées.");

                    int verrous;
                    List<OuvrageFilEau> ouvrages = res.Ouvrages(tr, out verrous);
                    ResultatFilEau calcul = FilEauRules.Calculer(ouvrages, res.Canaux);

                    Dictionary<string, List<ObjectId>> existantes = CotesExistantes(
                        tr, db, AssainissementDraw.XDataAppCoteCouverture,
                        StringComparer.Ordinal);

                    CreerCalqueCotes(tr, db);
                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    BilanCouverture bilan = new BilanCouverture();
                    Dictionary<VerdictCouverture, int> comptes =
                        new Dictionary<VerdictCouverture, int>();
                    int enterrees = 0;
                    string pose = null;

                    for (int i = 0; i < res.Canaux.Count && i < res.CanauxIds.Count; i++)
                    {
                        CanalFilEau c = res.Canaux[i];
                        Polyline pl = tr.GetObject(res.CanauxIds[i], OpenMode.ForRead) as Polyline;
                        if (pl == null || pl.NumberOfVertices < 2) continue;

                        PipeType t;
                        double diametre;
                        string materiau;
                        Situation sit;
                        double pente;
                        if (!PipeCommands.LireXData(pl, out t, out diametre, out materiau,
                                                    out sit, out pente)) continue;
                        bilan.Examinees++;

                        bool enterree = PenteRules.EstEnterree(sit);
                        if (enterree) enterrees++;

                        // Le diametre EXTERIEUR : exact quand la serie est en DN/OD,
                        // majorant quand elle est en DN interieur -- l'epaisseur de paroi
                        // n'est pas au referentiel.
                        SerieDiametres serie = DiametresRules.Serie(materiau, enterree);
                        bool majorant = CouvertureRules.EstMajorant(serie);

                        Profondeur p;
                        double prof = calcul.Profondeurs.TryGetValue(c.AmontId, out p)
                                      ? p.Valeur : double.NaN;
                        double couverture = CouvertureRules.Couverture(prof, diametre);

                        VerdictCouverture v = CouvertureRules.Juger(couverture, enterree);
                        int n;
                        comptes[v] = comptes.TryGetValue(v, out n) ? n + 1 : 1;

                        string texte = CouvertureRules.Texte(c.AmontId, couverture, v,
                                                              majorant);
                        if (texte == null)
                        {
                            if (v == VerdictCouverture.SansObjet) bilan.SansObjet++;
                            else bilan.Indeterminees++;
                            continue;
                        }

                        string cle = pl.Handle.ToString();
                        bool deja = existantes.ContainsKey(cle);
                        if (deja && !toutRefaire) { bilan.DejaCotees++; continue; }
                        if (deja) bilan.Retirees += Effacer(tr, existantes[cle]);

                        Point3d ancre, texteAu;
                        if (!PointsDeCoteAmont(pl, out ancre, out texteAu)) continue;

                        Entity porteuse;
                        pose = DefautCommands.PoserLigneDeRepere(tr, db, btr, ancre, texteAu,
                            texte, CalquesArod.CotesOuvrages, out porteuse);
                        AssainissementDraw.Marquer(tr, db, porteuse,
                            AssainissementDraw.XDataAppCoteCouverture, cle);
                        bilan.Posees++;
                        if (majorant) bilan.Majorants++;
                    }

                    tr.Commit();

                    ed.WriteMessage("\n✓ " + CouvertureRules.Bilan(bilan));

                    VerdictCouverture[] ordre =
                    {
                        VerdictCouverture.Decouverte, VerdictCouverture.SousRemblaiInitial,
                        VerdictCouverture.SansGrillage, VerdictCouverture.ConditionsSpeciales,
                        VerdictCouverture.SousChaussee, VerdictCouverture.Conforme,
                        VerdictCouverture.Indeterminee, VerdictCouverture.SansObjet
                    };
                    foreach (VerdictCouverture v in ordre)
                    {
                        int n;
                        if (!comptes.TryGetValue(v, out n) || n == 0) continue;
                        ed.WriteMessage($"\n  {n} {CouvertureRules.NomVerdict(v)}");
                        string txt = CouvertureRules.Explication(v);
                        if (txt != null) ed.WriteMessage("\n      " + txt);
                    }

                    string expl = CouvertureRules.Explication(
                        bilan.Posees, bilan.Examinees, enterrees, bilan.Indeterminees);
                    if (expl != null) ed.WriteMessage("\n  " + expl);

                    ed.WriteMessage("\n  " + CouvertureRules.Reserve);
                    ed.WriteMessage("\n  " + CouvertureRules.HorsControle);
                    if (bilan.Posees > 0)
                    {
                        ed.WriteMessage($"\n  Sur {CalquesArod.CotesOuvrages}, par"
                            + $" « {pose} » — au PREMIER segment, à droite du sens"
                            + " d'écoulement et au second retrait : les cotes automatiques"
                            + " d'une même canalisation s'empilent ainsi radialement, la"
                            + " pente au premier retrait, la couverture au second.");
                    }
                    FilEauCommands.Avertit(ed, res);
                    foreach (string a in calcul.Avertissements) ed.WriteMessage("\n  ⚠ " + a);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Où ancrer une cote qui parle de l'AMONT d'une canalisation : au milieu de la
        /// corde de son PREMIER segment, texte à droite du sens d'écoulement et au SECOND
        /// retrait.
        ///
        /// Trois différences voulues avec <see cref="PointsDeCote(Polyline, out Point3d,
        /// out Point3d)"/>, qui sert à la pente : le premier segment plutôt que le plus
        /// long, parce que la couverture contrôlée est celle de l'amont ; et le double de
        /// la distance, pour que les deux cotes d'une même canalisation s'empilent
        /// radialement au lieu de se superposer. Sur une canalisation d'un seul segment,
        /// les deux partent donc du même point mais écrivent à deux retraits différents.
        ///
        /// L'ancre n'est pas posée SUR l'ouvrage amont, et c'est voulu aussi : son
        /// voisinage porte déjà les cotes de profondeur et de dimension.
        /// </summary>
        private static bool PointsDeCoteAmont(Polyline pl, out Point3d ancre,
                                               out Point3d texteAu)
        {
            ancre = Point3d.Origin;
            texteAu = Point3d.Origin;
            if (pl == null || pl.NumberOfVertices < 2) return false;

            Point2d a = pl.GetPoint2dAt(0);
            Point2d b = pl.GetPoint2dAt(1);
            if (a.GetDistanceTo(b) < 1e-9) return false;

            ancre = new Point3d((a.X + b.X) / 2.0, (a.Y + b.Y) / 2.0, 0.0);
            double angle = Math.Atan2(b.Y - a.Y, b.X - a.X) - Math.PI / 2.0;
            double tx, ty;
            CoteProfondeurRules.PointTexte(ancre.X, ancre.Y, angle,
                2.0 * CoteProfondeurRules.DistanceCote, out tx, out ty);
            texteAu = new Point3d(tx, ty, 0.0);
            return true;
        }


        // ─────────────────────────────────────────────────────────────────────────
        //  Lit : le lit de pose et la profondeur de fouille qu'il implique
        // ─────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Cote la profondeur de fouille que le lit de pose impose, à l'aval de chaque
        /// canalisation enterrée.
        ///
        /// **Ce qui se contrôle, et ce qui ne se contrôle pas.** L'épaisseur de lit posée
        /// sur le chantier n'est pas dans le dessin : c'est une grandeur de mise en œuvre,
        /// et prétendre la juger serait inventer. Ce que le plan détermine, c'est la
        /// **profondeur de fouille** que le lit impose — un nombre qu'il n'a nulle part et
        /// qu'un terrassier lit.
        ///
        /// Les valeurs viennent de F70-I §5.1.2.2.2 p. 72 : **0,10 m** sur sol normal,
        /// **0,15 m** sur sol dur ou rocheux, sous la génératrice inférieure. Le dessin ne
        /// dit pas la nature du sol : elle est **demandée**.
        ///
        /// **Le point coté est l'AVAL**, où la fouille est la plus profonde — l'inverse du
        /// contrôle de couverture, qui regarde l'amont. Chaque contrôle regarde là où il
        /// peut être mis en défaut.
        ///
        /// Tout le raisonnement est dans <see cref="LitDePoseRules"/>, pur et testé.
        /// </summary>
        private static void CoterLit(Document doc, Database db, Editor ed)
        {
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    NatureSol sol = DemandeNatureSol(ed);

                    bool toutRefaire = DemandeReprise(ed,
                        "\nCoter [Manquantes/Toutes] <Manquantes>: ",
                        "Les anciennes cotes de fouille seront retirées et reposées.");

                    int verrous;
                    List<OuvrageFilEau> ouvrages = res.Ouvrages(tr, out verrous);
                    ResultatFilEau calcul = FilEauRules.Calculer(ouvrages, res.Canaux);

                    Dictionary<string, List<ObjectId>> existantes = CotesExistantes(
                        tr, db, AssainissementDraw.XDataAppCoteLit, StringComparer.Ordinal);

                    CreerCalqueCotes(tr, db);
                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    BilanLit bilan = new BilanLit();
                    Dictionary<VerdictLit, int> comptes = new Dictionary<VerdictLit, int>();
                    int enterrees = 0;
                    string pose = null;

                    for (int i = 0; i < res.Canaux.Count && i < res.CanauxIds.Count; i++)
                    {
                        CanalFilEau c = res.Canaux[i];
                        Polyline pl = tr.GetObject(res.CanauxIds[i], OpenMode.ForRead) as Polyline;
                        if (pl == null || pl.NumberOfVertices < 2) continue;

                        PipeType t;
                        double diametre;
                        string materiau;
                        Situation sit;
                        double pente;
                        if (!PipeCommands.LireXData(pl, out t, out diametre, out materiau,
                                                    out sit, out pente)) continue;
                        bilan.Examinees++;

                        bool enterree = PenteRules.EstEnterree(sit);
                        if (enterree) enterrees++;

                        // L'AVAL : c'est là que la fouille est la plus profonde.
                        Profondeur p;
                        double prof = calcul.Profondeurs.TryGetValue(c.AvalId, out p)
                                      ? p.Valeur : double.NaN;
                        double fouille = LitDePoseRules.Fouille(prof, sol);

                        VerdictLit v = LitDePoseRules.Juger(fouille, enterree, pente);
                        int n;
                        comptes[v] = comptes.TryGetValue(v, out n) ? n + 1 : 1;

                        string texte = LitDePoseRules.Texte(c.AvalId, fouille, v, sol);
                        if (texte == null)
                        {
                            if (v == VerdictLit.SansObjet) bilan.SansObjet++;
                            else bilan.Indeterminees++;
                            continue;
                        }

                        string cle = pl.Handle.ToString();
                        bool deja = existantes.ContainsKey(cle);
                        if (deja && !toutRefaire) { bilan.DejaCotees++; continue; }
                        if (deja) bilan.Retirees += Effacer(tr, existantes[cle]);

                        Point3d ancre, texteAu;
                        if (!PointsDeCoteAval(pl, out ancre, out texteAu)) continue;

                        Entity porteuse;
                        pose = DefautCommands.PoserLigneDeRepere(tr, db, btr, ancre, texteAu,
                            texte, CalquesArod.CotesOuvrages, out porteuse);
                        AssainissementDraw.Marquer(tr, db, porteuse,
                            AssainissementDraw.XDataAppCoteLit, cle);
                        bilan.Posees++;
                        if (v == VerdictLit.SansPenteADresser) bilan.SansPente++;
                    }

                    tr.Commit();

                    ed.WriteMessage("\n✓ " + LitDePoseRules.Bilan(bilan));

                    VerdictLit[] ordre =
                    {
                        VerdictLit.SansPenteADresser, VerdictLit.Calculee,
                        VerdictLit.Indeterminee, VerdictLit.SansObjet
                    };
                    foreach (VerdictLit v in ordre)
                    {
                        int n;
                        if (!comptes.TryGetValue(v, out n) || n == 0) continue;
                        ed.WriteMessage($"\n  {n} {LitDePoseRules.NomVerdict(v)}");
                        string txt = LitDePoseRules.Explication(v);
                        if (txt != null) ed.WriteMessage("\n      " + txt);
                    }

                    string expl = LitDePoseRules.Explication(
                        bilan.Posees, bilan.Examinees, enterrees);
                    if (expl != null) ed.WriteMessage("\n  " + expl);

                    ed.WriteMessage("\n  " + LitDePoseRules.Reserve);
                    ed.WriteMessage("\n  " + LitDePoseRules.PourquoiAval);
                    ed.WriteMessage("\n  " + LitDePoseRules.HorsControle);
                    if (bilan.Posees > 0)
                    {
                        ed.WriteMessage($"\n  Sur {CalquesArod.CotesOuvrages}, par"
                            + $" « {pose} » — au DERNIER segment, à gauche du sens"
                            + " d'écoulement et au second retrait : l'amont porte la"
                            + " couverture, l'aval porte la fouille.");
                    }
                    FilEauCommands.Avertit(ed, res);
                    foreach (string a in calcul.Avertissements) ed.WriteMessage("\n  ⚠ " + a);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// La nature du sol, qui fixe l'épaisseur du lit de pose. **Demandée**, parce que
        /// le dessin ne la porte pas et que le référentiel donne deux valeurs — 0,10 m sur
        /// sol normal, 0,15 m sur sol dur ou rocheux (F70-I §5.1.2.2.2 p. 72).
        ///
        /// Le défaut est le **sol normal**, qui est le cas le plus fréquent et donne le lit
        /// le plus mince : la fouille cotée est alors la moins profonde, donc celle qui ne
        /// surestime rien. Abandonner l'invite retient ce même défaut, puisqu'il n'y a pas
        /// de réponse « aucune » à cette question.
        /// </summary>
        private static NatureSol DemandeNatureSol(Editor ed)
        {
            ed.WriteMessage("\nLit de pose, F70-I S5.1.2.2.2 p.72 : "
                + LitDePoseRules.NomSol(NatureSol.Normal) + " "
                + LitDePoseRules.Epaisseur(NatureSol.Normal).ToString("0.##",
                    System.Globalization.CultureInfo.InvariantCulture)
                + " m, " + LitDePoseRules.NomSol(NatureSol.Dur) + " "
                + LitDePoseRules.Epaisseur(NatureSol.Dur).ToString("0.##",
                    System.Globalization.CultureInfo.InvariantCulture) + " m.");

            PromptKeywordOptions pko = new PromptKeywordOptions(
                "\nNature du sol [Normal/Dur] <Normal>: ");
            pko.Keywords.Add(LitDePoseRules.MotCle(NatureSol.Normal));
            pko.Keywords.Add(LitDePoseRules.MotCle(NatureSol.Dur));
            pko.Keywords.Default = LitDePoseRules.MotCle(NatureSol.Normal);
            pko.AllowNone = true;

            PromptResult r = ed.GetKeywords(pko);
            if (r.Status != PromptStatus.OK) return NatureSol.Normal;
            return LitDePoseRules.SolDepuisMotCle(r.StringResult);
        }

        /// <summary>
        /// Où ancrer une cote qui parle de l'AVAL d'une canalisation : au milieu de la
        /// corde de son DERNIER segment, texte à gauche du sens d'écoulement et au second
        /// retrait.
        ///
        /// Le pendant de <see cref="PointsDeCoteAmont"/>, et le choix des côtés est
        /// délibéré : les cotes de l'amont — pente, couverture — vont à droite, celles de
        /// l'aval à gauche. Une canalisation peut ainsi porter ses quatre cotes
        /// automatiques sans qu'aucune en recouvre une autre.
        /// </summary>
        private static bool PointsDeCoteAval(Polyline pl, out Point3d ancre,
                                              out Point3d texteAu)
        {
            ancre = Point3d.Origin;
            texteAu = Point3d.Origin;
            if (pl == null || pl.NumberOfVertices < 2) return false;

            int n = pl.NumberOfVertices;
            Point2d a = pl.GetPoint2dAt(n - 2);
            Point2d b = pl.GetPoint2dAt(n - 1);
            if (a.GetDistanceTo(b) < 1e-9) return false;

            ancre = new Point3d((a.X + b.X) / 2.0, (a.Y + b.Y) / 2.0, 0.0);
            double angle = Math.Atan2(b.Y - a.Y, b.X - a.X) + Math.PI / 2.0;
            double tx, ty;
            CoteProfondeurRules.PointTexte(ancre.X, ancre.Y, angle,
                2.0 * CoteProfondeurRules.DistanceCote, out tx, out ty);
            texteAu = new Point3d(tx, ty, 0.0);
            return true;
        }


        // ─────────────────────────────────────────────────────────────────────────
        //  Grillage : le relevé du grillage avertisseur
        // ─────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Relève le grillage avertisseur : à quelle profondeur il se pose, et combien il
        /// en faut.
        ///
        /// F70-I §6.8.3.3 p. 133 : grillage « posé à 0,30 m au-dessus de la génératrice
        /// supérieure, conforme NF P 98-332 ». La profondeur de pose vaut donc la
        /// couverture moins 0,30 m, et la longueur à poser est la longueur **développée**
        /// des canalisations enterrées.
        ///
        /// **Ce passage ne DESSINE rien, et c'est voulu.** La seule non-conformité qu'il
        /// pourrait poser — le grillage n'a pas sa place — est **déjà posée** par
        /// `COTATION Couverture`, dont le verdict `sous 0,30 m (pas de grillage)` dit
        /// exactement cela en lisant la même constante. Et la profondeur de pose est la
        /// couverture moins une constante : une étiquette de plus pour un nombre obtenu en
        /// soustrayant 0,30 m n'apprendrait rien. C'est donc un relevé en console — comme
        /// `FILEAU` le fait de ses profondeurs — et non une cotation.
        ///
        /// D'où l'absence d'invite `[Manquantes/Toutes]` : il n'y a rien à reposer.
        /// </summary>
        private static void CoterGrillage(Document doc, Database db, Editor ed)
        {
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    int verrous;
                    List<OuvrageFilEau> ouvrages = res.Ouvrages(tr, out verrous);
                    ResultatFilEau calcul = FilEauRules.Calculer(ouvrages, res.Canaux);

                    BilanGrillage bilan = new BilanGrillage();
                    Dictionary<VerdictGrillage, int> comptes =
                        new Dictionary<VerdictGrillage, int>();
                    List<string> lignes = new List<string>();
                    int enterrees = 0;

                    for (int i = 0; i < res.Canaux.Count && i < res.CanauxIds.Count; i++)
                    {
                        CanalFilEau c = res.Canaux[i];
                        Polyline pl = tr.GetObject(res.CanauxIds[i], OpenMode.ForRead) as Polyline;
                        if (pl == null || pl.NumberOfVertices < 2) continue;

                        PipeType t;
                        double diametre;
                        string materiau;
                        Situation sit;
                        double pente;
                        if (!PipeCommands.LireXData(pl, out t, out diametre, out materiau,
                                                    out sit, out pente)) continue;
                        bilan.Examinees++;

                        bool enterree = PenteRules.EstEnterree(sit);
                        if (enterree) enterrees++;

                        SerieDiametres serie = DiametresRules.Serie(materiau, enterree);
                        bool majorant = CouvertureRules.EstMajorant(serie);

                        // La couverture de l'AMONT, le point le plus defavorable : c'est
                        // la que le grillage risque de ne plus avoir sa place.
                        Profondeur p;
                        double prof = calcul.Profondeurs.TryGetValue(c.AmontId, out p)
                                      ? p.Valeur : double.NaN;
                        double couverture = CouvertureRules.Couverture(prof, diametre);

                        VerdictGrillage v = GrillageRules.Juger(couverture, enterree);
                        int n;
                        comptes[v] = comptes.TryGetValue(v, out n) ? n + 1 : 1;

                        string ligne = GrillageRules.Ligne(c.AmontId, couverture, v, majorant);
                        if (ligne == null)
                        {
                            if (v == VerdictGrillage.SansObjet) bilan.SansObjet++;
                            else bilan.Indeterminees++;
                            continue;
                        }
                        lignes.Add(ligne);

                        if (v == VerdictGrillage.PasDePlace) bilan.SansPlace++;
                        else
                        {
                            bilan.Relevees++;
                            // La longueur DEVELOPPEE : un collecteur courbe demande plus de
                            // grillage que sa corde.
                            if (!double.IsNaN(c.Longueur) && !double.IsInfinity(c.Longueur)
                                && c.Longueur > 0)
                                bilan.LongueurM += c.Longueur;
                        }
                    }

                    // Rien n'est ecrit dans le dessin : la transaction n'a rien a valider,
                    // mais on la referme proprement.
                    tr.Commit();

                    ed.WriteMessage("\n✓ " + GrillageRules.Bilan(bilan));

                    VerdictGrillage[] ordre =
                    {
                        VerdictGrillage.PasDePlace, VerdictGrillage.Pose,
                        VerdictGrillage.Indeterminee, VerdictGrillage.SansObjet
                    };
                    foreach (VerdictGrillage v in ordre)
                    {
                        int n;
                        if (!comptes.TryGetValue(v, out n) || n == 0) continue;
                        ed.WriteMessage($"\n  {n} {GrillageRules.NomVerdict(v)}");
                        string txt = GrillageRules.Explication(v);
                        if (txt != null) ed.WriteMessage("\n      " + txt);
                    }

                    if (lignes.Count > 0)
                    {
                        ed.WriteMessage("\n  ── profondeurs de pose ──");
                        foreach (string l in lignes) ed.WriteMessage("\n      " + l);
                    }

                    string metre = GrillageRules.Metre(bilan.LongueurM);
                    if (metre != null) ed.WriteMessage("\n  " + metre);

                    string expl = GrillageRules.Explication(
                        bilan.Relevees, bilan.Examinees, enterrees);
                    if (expl != null) ed.WriteMessage("\n  " + expl);

                    ed.WriteMessage("\n  " + GrillageRules.PourquoiAucunDessin);
                    ed.WriteMessage("\n  " + GrillageRules.HorsControle);
                    ed.WriteMessage("\n  " + CouvertureRules.Reserve);
                    FilEauCommands.Avertit(ed, res);
                    foreach (string a in calcul.Avertissements) ed.WriteMessage("\n  ⚠ " + a);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }


        // ─────────────────────────────────────────────────────────────────────────
        //  Tranchee : la largeur de tranchée, Tableau 11 du fascicule 70-I
        // ─────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Contrôle la largeur de tranchée de chaque canalisation enterrée, par le
        /// **Tableau 11 du fascicule 70-I p. 127**, et signale les blindages obligatoires.
        ///
        /// La largeur dépend du diamètre EXTÉRIEUR et de la **profondeur de tranchée** —
        /// celle du lit de pose, donc la nature du sol est **demandée**, comme pour
        /// `COTATION Lit`.
        ///
        /// **Deux choses seulement sont dessinées** : le **blindage obligatoire** (décret
        /// du 8/1/1965 art. 66), qui change la méthode de chantier et le prix, et le
        /// **hors tableau**, qui dit qu'aucune largeur n'est fondée. Une largeur ordinaire
        /// est une quantité de métré : elle va en console, comme la longueur de grillage.
        ///
        /// La largeur de fouille des **ouvrages** est relevée au passage — dimension
        /// extérieure plus 0,50 m de part et d'autre, F70 simplifié p. 38 : c'est la même
        /// question, et un métré a besoin des deux.
        /// </summary>
        private static void CoterTranchee(Document doc, Database db, Editor ed)
        {
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    NatureSol sol = DemandeNatureSol(ed);

                    bool toutRefaire = DemandeReprise(ed,
                        "\nSignaler [Manquantes/Toutes] <Manquantes>: ",
                        "Les anciennes annotations de tranchée seront retirées et"
                        + " reposées.");

                    int verrous;
                    List<OuvrageFilEau> ouvrages = res.Ouvrages(tr, out verrous);
                    ResultatFilEau calcul = FilEauRules.Calculer(ouvrages, res.Canaux);

                    Dictionary<string, List<ObjectId>> existantes = CotesExistantes(
                        tr, db, AssainissementDraw.XDataAppCoteTranchee,
                        StringComparer.Ordinal);

                    CreerCalqueCotes(tr, db);
                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

                    BilanTranchee bilan = new BilanTranchee();
                    Dictionary<VerdictTranchee, int> comptes =
                        new Dictionary<VerdictTranchee, int>();
                    List<string> lignes = new List<string>();
                    int enterrees = 0;
                    string pose = null;

                    for (int i = 0; i < res.Canaux.Count && i < res.CanauxIds.Count; i++)
                    {
                        CanalFilEau c = res.Canaux[i];
                        Polyline pl = tr.GetObject(res.CanauxIds[i], OpenMode.ForRead) as Polyline;
                        if (pl == null || pl.NumberOfVertices < 2) continue;

                        PipeType t;
                        double diametre;
                        string materiau;
                        Situation sit;
                        double pente;
                        if (!PipeCommands.LireXData(pl, out t, out diametre, out materiau,
                                                    out sit, out pente)) continue;
                        bilan.Examinees++;

                        bool enterree = PenteRules.EstEnterree(sit);
                        if (enterree) enterrees++;

                        SerieDiametres serie = DiametresRules.Serie(materiau, enterree);
                        bool majorant = CouvertureRules.EstMajorant(serie);

                        // L'AVAL : la tranchee y est la plus profonde, donc c'est la que
                        // la tranche de profondeur du Tableau 11 est la plus haute et que
                        // le decret a le plus de chances de s'appliquer.
                        Profondeur p;
                        double prof = calcul.Profondeurs.TryGetValue(c.AvalId, out p)
                                      ? p.Valeur : double.NaN;
                        double profondeur = LitDePoseRules.Fouille(prof, sol);

                        double largeur;
                        VerdictTranchee v = TrancheeRules.Juger(diametre, profondeur,
                                                                 enterree, out largeur);
                        int n;
                        comptes[v] = comptes.TryGetValue(v, out n) ? n + 1 : 1;

                        string ligne = TrancheeRules.Ligne(c.AvalId, largeur, profondeur, v,
                                                            majorant);
                        if (ligne == null)
                        {
                            if (v == VerdictTranchee.SansObjet) bilan.SansObjet++;
                            else bilan.Indeterminees++;
                            continue;
                        }
                        lignes.Add(ligne);
                        if (v == VerdictTranchee.HorsTableau) bilan.HorsTableau++;
                        else bilan.Relevees++;
                        if (v == VerdictTranchee.BlindageObligatoire) bilan.Blindages++;

                        string texte = TrancheeRules.Texte(c.AvalId, largeur, profondeur, v,
                                                            majorant);
                        if (texte == null) continue;

                        string cle = pl.Handle.ToString();
                        bool deja = existantes.ContainsKey(cle);
                        if (deja && !toutRefaire) { bilan.DejaSignalees++; continue; }
                        if (deja) bilan.Retirees += Effacer(tr, existantes[cle]);

                        Point3d ancre, texteAu;
                        if (!PointsDeCoteAval(pl, out ancre, out texteAu)) continue;
                        // Au TROISIEME retrait : l'aval porte deja l'espacement au premier
                        // et la fouille au second.
                        texteAu = TroisiemeRetrait(ancre, texteAu);

                        Entity porteuse;
                        pose = DefautCommands.PoserLigneDeRepere(tr, db, btr, ancre, texteAu,
                            texte, CalquesArod.CotesOuvrages, out porteuse);
                        AssainissementDraw.Marquer(tr, db, porteuse,
                            AssainissementDraw.XDataAppCoteTranchee, cle);
                        bilan.Posees++;
                    }

                    // Les fouilles d'OUVRAGE : meme question, autre source.
                    List<string> fouilles = FouillesOuvrages(tr, res);

                    tr.Commit();

                    ed.WriteMessage("\n✓ " + TrancheeRules.Bilan(bilan));

                    VerdictTranchee[] ordre =
                    {
                        VerdictTranchee.BlindageObligatoire, VerdictTranchee.HorsTableau,
                        VerdictTranchee.NonBlinde, VerdictTranchee.Indeterminee,
                        VerdictTranchee.SansObjet
                    };
                    foreach (VerdictTranchee v in ordre)
                    {
                        int n;
                        if (!comptes.TryGetValue(v, out n) || n == 0) continue;
                        ed.WriteMessage($"\n  {n} {TrancheeRules.NomVerdict(v)}");
                        string txt = TrancheeRules.Explication(v);
                        if (txt != null) ed.WriteMessage("\n      " + txt);
                    }

                    if (lignes.Count > 0)
                    {
                        ed.WriteMessage("\n  ── largeurs de tranchée (Tableau 11) ──");
                        foreach (string l in lignes) ed.WriteMessage("\n      " + l);
                    }
                    if (fouilles.Count > 0)
                    {
                        ed.WriteMessage("\n  ── fouilles d'ouvrage (F70 simpl. p.38) ──");
                        foreach (string l in fouilles) ed.WriteMessage("\n      " + l);
                    }

                    string expl = TrancheeRules.Explication(
                        bilan.Relevees, bilan.Examinees, enterrees);
                    if (expl != null) ed.WriteMessage("\n  " + expl);

                    ed.WriteMessage("\n  " + TrancheeRules.PourquoiPasLeRepere);
                    ed.WriteMessage("\n  " + TrancheeRules.HorsControle);
                    if (bilan.Posees > 0)
                    {
                        ed.WriteMessage($"\n  Sur {CalquesArod.CotesOuvrages}, par"
                            + $" « {pose} » — à l'aval, à gauche, au troisième retrait."
                            + " Seuls le blindage obligatoire et le hors-tableau sont"
                            + " dessinés : une largeur ordinaire est une quantité de"
                            + " métré, et elle est en console.");
                    }
                    FilEauCommands.Avertit(ed, res);
                    foreach (string a in calcul.Avertissements) ed.WriteMessage("\n  ⚠ " + a);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Les largeurs de fouille des OUVRAGES repérés : leur dimension plus 0,50 m de
        /// part et d'autre (F70 simplifié p. 38).
        ///
        /// La dimension est celle que lit `COTATION Regards` — étiquette d'abord, symbole à
        /// défaut — et c'est une dimension INTÉRIEURE : la largeur de fouille en découle
        /// donc sans l'épaisseur des parois de l'ouvrage, que le référentiel ne donne pas.
        /// Un minorant, comme la fouille du lit de pose, et c'est dit.
        /// </summary>
        private static List<string> FouillesOuvrages(Transaction tr, Reseau res)
        {
            List<string> sortie = new List<string>();
            HashSet<string> vus = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (string repere in res.Reperes)
            {
                if (string.IsNullOrWhiteSpace(repere)) continue;
                if (!vus.Add(repere.Trim())) continue;

                bool duSymbole;
                double a, b;
                if (!DimensionOuvrage(tr, res, repere, out a, out b, out duSymbole)) continue;

                double cote = RegardCoteRules.CoteGouvernanteCm(a, b);
                double largeur = TrancheeRules.FouilleOuvrageM(cote);
                if (double.IsNaN(largeur)) continue;

                sortie.Add(repere + " · fouille "
                    + largeur.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)
                    + " m mini" + (duSymbole ? " (symbole)" : ""));
            }
            return sortie;
        }

        /// <summary>
        /// Le point de texte repoussé au TROISIÈME retrait, depuis un point déjà calculé au
        /// second.
        ///
        /// La pile radiale est désormais à trois niveaux du côté de l'aval : espacement au
        /// premier retrait, fouille au second, tranchée au troisième. Repousser plutôt que
        /// recalculer garde la direction exacte du point donné, arc compris.
        /// </summary>
        private static Point3d TroisiemeRetrait(Point3d ancre, Point3d texteAuSecond)
        {
            double dx = texteAuSecond.X - ancre.X;
            double dy = texteAuSecond.Y - ancre.Y;
            // Le point du second retrait est a 2 x DistanceCote : le porter a 3 x revient
            // a le multiplier par 1,5.
            return new Point3d(ancre.X + dx * 1.5, ancre.Y + dy * 1.5, 0.0);
        }


        // ─────────────────────────────────────────────────────────────────────────
        //  Enrobage : la zone d'enrobage, sa hauteur et son volume
        // ─────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Relève la zone d'enrobage de chaque canalisation enterrée : sa hauteur, et le
        /// volume de matériau qu'elle demande.
        ///
        /// F70-I §5.1.2.2.2 et F70 simplifié p. 56 : « lit de pose → assise → remblai
        /// latéral → remblai initial = **zone d'enrobage** ». Le référentiel ne chiffre que
        /// le lit et le remblai initial — mais l'assise et le remblai latéral entourent le
        /// tuyau, donc leur épaisseur verticale **vaut le diamètre**. La hauteur totale est
        /// ainsi connue même si sa répartition ne l'est pas.
        ///
        /// Le volume suit, avec la largeur du Tableau 11 : la section de la tranchée sur
        /// cette hauteur, **moins celle du tuyau**, sur la longueur développée.
        ///
        /// **Ce passage ne dessine rien**, comme `COTATION Grillage` : la seule
        /// non-conformité qu'il pourrait poser est déjà posée par `COTATION Couverture`.
        /// </summary>
        private static void CoterEnrobage(Document doc, Database db, Editor ed)
        {
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    NatureSol sol = DemandeNatureSol(ed);

                    int verrous;
                    List<OuvrageFilEau> ouvrages = res.Ouvrages(tr, out verrous);
                    ResultatFilEau calcul = FilEauRules.Calculer(ouvrages, res.Canaux);

                    BilanEnrobage bilan = new BilanEnrobage();
                    Dictionary<VerdictEnrobage, int> comptes =
                        new Dictionary<VerdictEnrobage, int>();
                    List<string> lignes = new List<string>();
                    int enterrees = 0;

                    for (int i = 0; i < res.Canaux.Count && i < res.CanauxIds.Count; i++)
                    {
                        CanalFilEau c = res.Canaux[i];
                        Polyline pl = tr.GetObject(res.CanauxIds[i], OpenMode.ForRead) as Polyline;
                        if (pl == null || pl.NumberOfVertices < 2) continue;

                        PipeType t;
                        double diametre;
                        string materiau;
                        Situation sit;
                        double pente;
                        if (!PipeCommands.LireXData(pl, out t, out diametre, out materiau,
                                                    out sit, out pente)) continue;
                        bilan.Examinees++;

                        bool enterree = PenteRules.EstEnterree(sit);
                        if (enterree) enterrees++;

                        SerieDiametres serie = DiametresRules.Serie(materiau, enterree);
                        bool majorant = CouvertureRules.EstMajorant(serie);

                        // La couverture de l'AMONT : c'est la que le remblai initial risque
                        // de ne plus tenir. La largeur, elle, se prend sur la profondeur de
                        // l'AVAL, la plus defavorable pour le Tableau 11.
                        Profondeur pAmont, pAval;
                        double profAmont = calcul.Profondeurs.TryGetValue(c.AmontId, out pAmont)
                                           ? pAmont.Valeur : double.NaN;
                        double profAval = calcul.Profondeurs.TryGetValue(c.AvalId, out pAval)
                                          ? pAval.Valeur : double.NaN;

                        double couverture = CouvertureRules.Couverture(profAmont, diametre);
                        double hauteur = EnrobageRules.HauteurM(sol, diametre);

                        double profondeurTranchee = LitDePoseRules.Fouille(profAval, sol);
                        double largeur;
                        TrancheeRules.Juger(diametre, profondeurTranchee, enterree, out largeur);
                        double volume = EnrobageRules.VolumeM3(largeur, hauteur, diametre,
                                                                c.Longueur);

                        VerdictEnrobage v = EnrobageRules.Juger(hauteur, couverture, enterree);
                        int n;
                        comptes[v] = comptes.TryGetValue(v, out n) ? n + 1 : 1;

                        string ligne = EnrobageRules.Ligne(c.AmontId, hauteur, volume, v,
                                                            majorant);
                        if (ligne == null)
                        {
                            if (v == VerdictEnrobage.SansObjet) bilan.SansObjet++;
                            else bilan.Indeterminees++;
                            continue;
                        }
                        lignes.Add(ligne);

                        if (v == VerdictEnrobage.RemblaiInsuffisant) bilan.RemblaiInsuffisant++;
                        else bilan.Relevees++;
                        if (!double.IsNaN(volume) && volume > 0) bilan.VolumeM3 += volume;
                    }

                    // Rien n'est ecrit dans le dessin.
                    tr.Commit();

                    ed.WriteMessage("\n✓ " + EnrobageRules.Bilan(bilan));

                    VerdictEnrobage[] ordre =
                    {
                        VerdictEnrobage.RemblaiInsuffisant, VerdictEnrobage.Calcule,
                        VerdictEnrobage.Indeterminee, VerdictEnrobage.SansObjet
                    };
                    foreach (VerdictEnrobage v in ordre)
                    {
                        int n;
                        if (!comptes.TryGetValue(v, out n) || n == 0) continue;
                        ed.WriteMessage($"\n  {n} {EnrobageRules.NomVerdict(v)}");
                        string txt = EnrobageRules.Explication(v);
                        if (txt != null) ed.WriteMessage("\n      " + txt);
                    }

                    if (lignes.Count > 0)
                    {
                        ed.WriteMessage("\n  ── zones d'enrobage ──");
                        foreach (string l in lignes) ed.WriteMessage("\n      " + l);
                    }

                    string total = EnrobageRules.Total(bilan.VolumeM3);
                    if (total != null) ed.WriteMessage("\n  " + total);

                    string expl = EnrobageRules.Explication(
                        bilan.Relevees, bilan.Examinees, enterrees);
                    if (expl != null) ed.WriteMessage("\n  " + expl);

                    ed.WriteMessage("\n  " + EnrobageRules.Repartition);
                    ed.WriteMessage("\n  " + EnrobageRules.HorsControle);
                    ed.WriteMessage("\n  " + EnrobageRules.PourquoiAucunDessin);
                    ed.WriteMessage("\n  " + CouvertureRules.Reserve);
                    FilEauCommands.Avertit(ed, res);
                    foreach (string a in calcul.Avertissements) ed.WriteMessage("\n  ⚠ " + a);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }


        /// <summary>
        /// Relève le remblai proprement dit : sa hauteur, son volume, et le déblai total
        /// de la fouille. Ne dessine rien — voir
        /// <see cref="RemblaiRules.PourquoiAucunDessin"/>.
        ///
        /// Deux choix de mesure, tous deux dictés par la géométrie plutôt que par la
        /// commodité. Les **volumes** se prennent sur la **moyenne** des deux bouts : le
        /// terrain est plat, le fil d'eau est en pente, la hauteur varie donc linéairement
        /// et sa moyenne est exacte, pas approchée. Le **verdict** et le test du grillage
        /// se prennent au contraire sur le **point le plus mince**, parce que c'est là que
        /// le remblai manque d'abord. La **largeur**, elle, reste celle de la profondeur
        /// aval, comme dans <c>COTATION Tranchee</c> et <c>COTATION ENrobage</c> : une
        /// largeur de Tableau 11 est un palier, et on prend le plus défavorable.
        /// </summary>
        private static void CoterRemblai(Document doc, Database db, Editor ed)
        {
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    NatureSol sol = DemandeNatureSol(ed);

                    int verrous;
                    List<OuvrageFilEau> ouvrages = res.Ouvrages(tr, out verrous);
                    ResultatFilEau calcul = FilEauRules.Calculer(ouvrages, res.Canaux);

                    BilanRemblai bilan = new BilanRemblai();
                    Dictionary<VerdictRemblai, int> comptes =
                        new Dictionary<VerdictRemblai, int>();
                    List<string> lignes = new List<string>();
                    int enterrees = 0;

                    for (int i = 0; i < res.Canaux.Count && i < res.CanauxIds.Count; i++)
                    {
                        CanalFilEau c = res.Canaux[i];
                        Polyline pl = tr.GetObject(res.CanauxIds[i], OpenMode.ForRead) as Polyline;
                        if (pl == null || pl.NumberOfVertices < 2) continue;

                        PipeType t;
                        double diametre;
                        string materiau;
                        Situation sit;
                        double pente;
                        if (!PipeCommands.LireXData(pl, out t, out diametre, out materiau,
                                                    out sit, out pente)) continue;
                        bilan.Examinees++;

                        bool enterree = PenteRules.EstEnterree(sit);
                        if (enterree) enterrees++;

                        Profondeur pAmont, pAval;
                        double profAmont = calcul.Profondeurs.TryGetValue(c.AmontId, out pAmont)
                                           ? pAmont.Valeur : double.NaN;
                        double profAval = calcul.Profondeurs.TryGetValue(c.AvalId, out pAval)
                                          ? pAval.Valeur : double.NaN;

                        double couvAmont = CouvertureRules.Couverture(profAmont, diametre);
                        double couvAval = CouvertureRules.Couverture(profAval, diametre);

                        // La mesure : la moyenne, exacte pour un prisme a fond incline.
                        double hauteurMoy = RemblaiRules.HauteurMoyenneM(couvAmont, couvAval);
                        // Le verdict : le point le plus mince. Math.Min propage le NaN,
                        // ce qui est le comportement voulu -- un bout inconnu rend le
                        // minimum inconnu.
                        double hauteurMini = Math.Min(RemblaiRules.HauteurM(couvAmont),
                                                      RemblaiRules.HauteurM(couvAval));

                        // La largeur se prend sur l'aval, comme COTATION Tranchee.
                        double profondeurTranchee = LitDePoseRules.Fouille(profAval, sol);
                        double largeur;
                        TrancheeRules.Juger(diametre, profondeurTranchee, enterree, out largeur);

                        double volume = RemblaiRules.VolumeM3(largeur, hauteurMoy, c.Longueur);
                        double fouilleMoy = RemblaiRules.Moyenne(
                            LitDePoseRules.Fouille(profAmont, sol),
                            LitDePoseRules.Fouille(profAval, sol));
                        double deblai = RemblaiRules.DeblaiM3(largeur, fouilleMoy, c.Longueur);

                        VerdictRemblai v = RemblaiRules.Juger(hauteurMini, enterree);
                        int n;
                        comptes[v] = comptes.TryGetValue(v, out n) ? n + 1 : 1;

                        string ligne = RemblaiRules.Ligne(c.AmontId, hauteurMoy, hauteurMini,
                                                           volume, v);
                        if (ligne == null)
                        {
                            if (v == VerdictRemblai.SansObjet) bilan.SansObjet++;
                            else bilan.Indeterminees++;
                            continue;
                        }
                        lignes.Add(ligne);

                        if (v == VerdictRemblai.PasDeRemblai) bilan.SansRemblai++;
                        else
                        {
                            bilan.Relevees++;
                            if (!RemblaiRules.GrillageDedans(hauteurMini)) bilan.SansGrillage++;
                        }
                        if (!double.IsNaN(volume) && volume > 0) bilan.VolumeM3 += volume;
                        if (!double.IsNaN(deblai) && deblai > 0) bilan.DeblaiM3 += deblai;
                    }

                    // Rien n'est ecrit dans le dessin.
                    tr.Commit();

                    ed.WriteMessage("\n✓ " + RemblaiRules.Bilan(bilan));

                    VerdictRemblai[] ordre =
                    {
                        VerdictRemblai.PasDeRemblai, VerdictRemblai.Calcule,
                        VerdictRemblai.Indeterminee, VerdictRemblai.SansObjet
                    };
                    foreach (VerdictRemblai v in ordre)
                    {
                        int n;
                        if (!comptes.TryGetValue(v, out n) || n == 0) continue;
                        ed.WriteMessage($"\n  {n} {RemblaiRules.NomVerdict(v)}");
                        string txt = RemblaiRules.Explication(v);
                        if (txt != null) ed.WriteMessage("\n      " + txt);
                    }

                    if (lignes.Count > 0)
                    {
                        ed.WriteMessage("\n  ── remblais ──");
                        foreach (string l in lignes) ed.WriteMessage("\n      " + l);
                    }

                    string total = RemblaiRules.Total(bilan.VolumeM3, bilan.DeblaiM3);
                    if (total != null) ed.WriteMessage("\n  " + total);

                    string expl = RemblaiRules.Explication(
                        bilan.Relevees, bilan.Examinees, enterrees);
                    if (expl != null) ed.WriteMessage("\n  " + expl);

                    ed.WriteMessage("\n  " + RemblaiRules.Partition);
                    ed.WriteMessage("\n  " + RemblaiRules.PlaceDuGrillage());
                    ed.WriteMessage("\n  " + RemblaiRules.Compactage);
                    ed.WriteMessage("\n  " + RemblaiRules.HorsControle);
                    ed.WriteMessage("\n  " + RemblaiRules.PourquoiAucunDessin);
                    ed.WriteMessage("\n  " + CouvertureRules.Reserve);
                    ed.WriteMessage("\n  " + LitDePoseRules.Reserve);
                    FilEauCommands.Avertit(ed, res);
                    foreach (string a in calcul.Avertissements) ed.WriteMessage("\n  ⚠ " + a);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }


        /// <summary>
        /// Relève le compactage : combien de couches par zone, où la méthode doit changer,
        /// et combien de retraits de blindage cela représente. Ne dessine rien — voir
        /// <see cref="CompactageRules.PourquoiAucunDessin"/>.
        ///
        /// Les hauteurs ne sont pas remesurées ici : elles viennent de
        /// <see cref="EnrobageRules.HauteurM"/> et <see cref="RemblaiRules.HauteurM"/>, et
        /// le verdict est **déduit** de <see cref="CouvertureRules.Juger"/>. Un seul
        /// arbitre par grandeur, comme partout dans ce module.
        ///
        /// La largeur de tranchée est lue elle aussi, et pas pour un volume : le
        /// référentiel en fait la **condition de faisabilité** du compactage (F70-I
        /// §6.7.4 p. 126), et c'est elle qui dit si le blindage est obligatoire, donc si
        /// les couches de remblai s'accompagnent d'un retrait.
        /// </summary>
        private static void CoterCompactage(Document doc, Database db, Editor ed)
        {
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    NatureSol sol = DemandeNatureSol(ed);

                    int verrous;
                    List<OuvrageFilEau> ouvrages = res.Ouvrages(tr, out verrous);
                    ResultatFilEau calcul = FilEauRules.Calculer(ouvrages, res.Canaux);

                    BilanCompactage bilan = new BilanCompactage();
                    Dictionary<VerdictCompactage, int> comptes =
                        new Dictionary<VerdictCompactage, int>();
                    List<string> lignes = new List<string>();
                    int enterrees = 0;

                    for (int i = 0; i < res.Canaux.Count && i < res.CanauxIds.Count; i++)
                    {
                        CanalFilEau c = res.Canaux[i];
                        Polyline pl = tr.GetObject(res.CanauxIds[i], OpenMode.ForRead) as Polyline;
                        if (pl == null || pl.NumberOfVertices < 2) continue;

                        PipeType t;
                        double diametre;
                        string materiau;
                        Situation sit;
                        double pente;
                        if (!PipeCommands.LireXData(pl, out t, out diametre, out materiau,
                                                    out sit, out pente)) continue;
                        bilan.Examinees++;

                        bool enterree = PenteRules.EstEnterree(sit);
                        if (enterree) enterrees++;

                        Profondeur pAmont, pAval;
                        double profAmont = calcul.Profondeurs.TryGetValue(c.AmontId, out pAmont)
                                           ? pAmont.Valeur : double.NaN;
                        double profAval = calcul.Profondeurs.TryGetValue(c.AvalId, out pAval)
                                          ? pAval.Valeur : double.NaN;

                        // Le verdict se prend la ou la couverture est la plus faible : si
                        // la methode doit changer quelque part sur le troncon, elle doit
                        // etre precisee au marche pour le troncon.
                        double couvAmont = CouvertureRules.Couverture(profAmont, diametre);
                        double couvAval = CouvertureRules.Couverture(profAval, diametre);
                        double couvMini = Math.Min(couvAmont, couvAval);
                        VerdictCouverture vCouv = CouvertureRules.Juger(couvMini, enterree);
                        VerdictCompactage v = CompactageRules.Juger(vCouv, enterree);

                        // Les hauteurs viennent des deux autres passages, jamais d'une
                        // mesure refaite ici. Le remblai se compte sur sa MOYENNE, comme
                        // son volume : c'est la hauteur qu'on remblaie reellement.
                        double hEnrobage = EnrobageRules.HauteurM(sol, diametre);
                        double hRemblai = RemblaiRules.HauteurMoyenneM(couvAmont, couvAval);
                        int couchesE = CompactageRules.Couches(hEnrobage);
                        int couchesR = CompactageRules.Couches(hRemblai);
                        double derniere = couchesR > 0
                            ? CompactageRules.DerniereCoucheM(hRemblai)
                            : CompactageRules.DerniereCoucheM(hEnrobage);

                        // La largeur dit si le blindage est obligatoire -- donc si chaque
                        // couche de remblai suit un retrait.
                        double profondeurTranchee = LitDePoseRules.Fouille(profAval, sol);
                        double largeur;
                        VerdictTranchee vTr = TrancheeRules.Juger(diametre, profondeurTranchee,
                                                                   enterree, out largeur);
                        bool blindage = vTr == VerdictTranchee.BlindageObligatoire;

                        int n;
                        comptes[v] = comptes.TryGetValue(v, out n) ? n + 1 : 1;

                        string ligne = CompactageRules.Ligne(c.AmontId, couchesE, couchesR,
                                                              derniere, v, blindage);
                        if (ligne == null)
                        {
                            if (v == VerdictCompactage.SansObjet) bilan.SansObjet++;
                            else bilan.Indeterminees++;
                            continue;
                        }
                        lignes.Add(ligne);

                        bilan.Relevees++;
                        if (v == VerdictCompactage.MethodeAdaptee) bilan.MethodeAdaptee++;
                        bilan.Couches += couchesE + couchesR;
                        if (blindage)
                        {
                            bilan.Blindees++;
                            bilan.CouchesBlindees += couchesR;
                        }
                    }

                    // Rien n'est ecrit dans le dessin.
                    tr.Commit();

                    ed.WriteMessage("\n✓ " + CompactageRules.Bilan(bilan));

                    VerdictCompactage[] ordre =
                    {
                        VerdictCompactage.MethodeAdaptee, VerdictCompactage.Courant,
                        VerdictCompactage.Indeterminee, VerdictCompactage.SansObjet
                    };
                    foreach (VerdictCompactage v in ordre)
                    {
                        int n;
                        if (!comptes.TryGetValue(v, out n) || n == 0) continue;
                        ed.WriteMessage($"\n  {n} {CompactageRules.NomVerdict(v)}");
                        string txt = CompactageRules.Explication(v);
                        if (txt != null) ed.WriteMessage("\n      " + txt);
                    }

                    if (lignes.Count > 0)
                    {
                        ed.WriteMessage("\n  ── couches a compacter ──");
                        foreach (string l in lignes) ed.WriteMessage("\n      " + l);
                    }

                    string total = CompactageRules.Total(bilan.Couches, bilan.CouchesBlindees);
                    if (total != null) ed.WriteMessage("\n  " + total);

                    string expl = CompactageRules.Explication(
                        bilan.Relevees, bilan.Examinees, enterrees);
                    if (expl != null) ed.WriteMessage("\n  " + expl);

                    ed.WriteMessage("\n  " + CompactageRules.SourceEpaisseur);
                    ed.WriteMessage("\n  " + CompactageRules.DeuxZones);
                    ed.WriteMessage("\n  " + CompactageRules.LargeurEtCompactage);
                    ed.WriteMessage("\n  " + CompactageRules.RetraitBlindage);
                    ed.WriteMessage("\n  " + CompactageRules.Objectif);
                    ed.WriteMessage("\n  " + CompactageRules.Materiel);
                    ed.WriteMessage("\n  " + CompactageRules.Reserve);
                    ed.WriteMessage("\n  " + CompactageRules.HorsControle);
                    ed.WriteMessage("\n  " + CompactageRules.PourquoiAucunDessin);
                    FilEauCommands.Avertit(ed, res);
                    foreach (string a in calcul.Avertissements) ed.WriteMessage("\n  ⚠ " + a);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }


        /// <summary>
        /// Relève l'évacuation des déblais : volume en place, volume foisonné, bennes,
        /// quantité du devis, coût indicatif et jours de terrassement. Ne dessine rien —
        /// voir <see cref="DeblaiRules.PourquoiAucunDessin"/>.
        ///
        /// La largeur vient du **Tableau 11**, pas du 0,5 m typique du classeur : c'est le
        /// référentiel lui-même qui demande de recaler son repère de pré-métré sur le
        /// tableau. La profondeur de fouille vient de <see cref="LitDePoseRules.Fouille"/>,
        /// prise sur sa **moyenne** entre les deux bouts comme pour le remblai — un volume
        /// se calcule sur la hauteur moyenne, qui est exacte pour une variation linéaire.
        /// </summary>
        private static void CoterDeblai(Document doc, Database db, Editor ed)
        {
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    NatureSol sol = DemandeNatureSol(ed);

                    int verrous;
                    List<OuvrageFilEau> ouvrages = res.Ouvrages(tr, out verrous);
                    ResultatFilEau calcul = FilEauRules.Calculer(ouvrages, res.Canaux);

                    BilanDeblai bilan = new BilanDeblai();
                    Dictionary<VerdictDeblai, int> comptes =
                        new Dictionary<VerdictDeblai, int>();
                    List<string> lignes = new List<string>();
                    int enterrees = 0;

                    for (int i = 0; i < res.Canaux.Count && i < res.CanauxIds.Count; i++)
                    {
                        CanalFilEau c = res.Canaux[i];
                        Polyline pl = tr.GetObject(res.CanauxIds[i], OpenMode.ForRead) as Polyline;
                        if (pl == null || pl.NumberOfVertices < 2) continue;

                        PipeType t;
                        double diametre;
                        string materiau;
                        Situation sit;
                        double pente;
                        if (!PipeCommands.LireXData(pl, out t, out diametre, out materiau,
                                                    out sit, out pente)) continue;
                        bilan.Examinees++;

                        bool enterree = PenteRules.EstEnterree(sit);
                        if (enterree) enterrees++;

                        Profondeur pAmont, pAval;
                        double profAmont = calcul.Profondeurs.TryGetValue(c.AmontId, out pAmont)
                                           ? pAmont.Valeur : double.NaN;
                        double profAval = calcul.Profondeurs.TryGetValue(c.AvalId, out pAval)
                                          ? pAval.Valeur : double.NaN;

                        // La largeur se prend sur la profondeur AVALE, le palier le plus
                        // defavorable du Tableau 11 -- comme Tranchee, ENrobage et REMblai.
                        double fouilleAval = LitDePoseRules.Fouille(profAval, sol);
                        double largeur;
                        TrancheeRules.Juger(diametre, fouilleAval, enterree, out largeur);

                        // Le VOLUME, lui, se prend sur la profondeur moyenne : exacte pour
                        // une variation lineaire, comme la hauteur de remblai.
                        double fouilleMoy = RemblaiRules.Moyenne(
                            LitDePoseRules.Fouille(profAmont, sol), fouilleAval);
                        double terrasse = DeblaiRules.TerrasseM3(largeur, fouilleMoy,
                                                                  c.Longueur);
                        double foisonne = DeblaiRules.FoisonneM3(terrasse);
                        int bennes = DeblaiRules.Bennes(foisonne);

                        VerdictDeblai v = DeblaiRules.Juger(terrasse, enterree);
                        int n;
                        comptes[v] = comptes.TryGetValue(v, out n) ? n + 1 : 1;

                        string ligne = DeblaiRules.Ligne(c.AmontId, terrasse, foisonne,
                                                          bennes, v);
                        if (ligne == null)
                        {
                            if (v == VerdictDeblai.SansObjet) bilan.SansObjet++;
                            else bilan.Indeterminees++;
                            continue;
                        }
                        lignes.Add(ligne);

                        bilan.Relevees++;
                        bilan.TerrasseM3 += terrasse;
                        if (!double.IsNaN(c.Longueur) && c.Longueur > 0)
                            bilan.LongueurM += c.Longueur;
                    }

                    // Rien n'est ecrit dans le dessin.
                    tr.Commit();

                    ed.WriteMessage("\n✓ " + DeblaiRules.Bilan(bilan));

                    VerdictDeblai[] ordre =
                    {
                        VerdictDeblai.Calcule, VerdictDeblai.Indeterminee,
                        VerdictDeblai.SansObjet
                    };
                    foreach (VerdictDeblai v in ordre)
                    {
                        int n;
                        if (!comptes.TryGetValue(v, out n) || n == 0) continue;
                        ed.WriteMessage($"\n  {n} {DeblaiRules.NomVerdict(v)}");
                        string txt = DeblaiRules.Explication(v);
                        if (txt != null) ed.WriteMessage("\n      " + txt);
                    }

                    if (lignes.Count > 0)
                    {
                        ed.WriteMessage("\n  ── deblais a evacuer ──");
                        foreach (string l in lignes) ed.WriteMessage("\n      " + l);
                    }

                    // Le total recompte les bennes sur le TOTAL foisonne, et non comme la
                    // somme des bennes par troncon : une benne se partage entre troncons,
                    // et arrondir chacun au-dessus en gonflerait le compte.
                    string total = DeblaiRules.Total(bilan.TerrasseM3, bilan.LongueurM);
                    if (total != null) ed.WriteMessage("\n  " + total);

                    string expl = DeblaiRules.Explication(
                        bilan.Relevees, bilan.Examinees, enterrees);
                    if (expl != null) ed.WriteMessage("\n  " + expl);

                    ed.WriteMessage("\n  " + DeblaiRules.TroisVolumes);
                    ed.WriteMessage("\n  " + DeblaiRules.AmbiguiteBenne);
                    ed.WriteMessage("\n  " + DeblaiRules.LargeurRetenue);
                    ed.WriteMessage("\n  " + DeblaiRules.PasDeReemploi);
                    ed.WriteMessage("\n  " + DeblaiRules.PrixEtReserve);
                    ed.WriteMessage("\n  " + DeblaiRules.LesJours);
                    ed.WriteMessage("\n  " + DeblaiRules.DivergenceBoisage);
                    ed.WriteMessage("\n  " + DeblaiRules.HorsControle);
                    ed.WriteMessage("\n  " + DeblaiRules.PourquoiAucunDessin);
                    ed.WriteMessage("\n  " + LitDePoseRules.Reserve);
                    FilEauCommands.Avertit(ed, res);
                    foreach (string a in calcul.Avertissements) ed.WriteMessage("\n  ⚠ " + a);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }


        /// <summary>
        /// Relève la réfection de surface : la surface de tranchée à rouvrir puis à
        /// refermer, le nombre de fois qu'elle passe au devis, le volume de béton et le
        /// coût de la finition quand les sources le permettent. Ne dessine rien — voir
        /// <see cref="RefectionRules.PourquoiAucunDessin"/>.
        ///
        /// Deux choses sont **demandées**, parce que le plan ne les porte pas : la
        /// **nature** de la surface existante, qui est une observation de terrain, et
        /// l'**épaisseur de dalle**, qui est une saisie du classeur sans valeur de
        /// référentiel. Ni l'une ni l'autre n'a de défaut inventé : sans la nature, la
        /// surface est quand même relevée ; sans l'épaisseur, le volume de béton est
        /// simplement tu.
        /// </summary>
        private static void CoterRefection(Document doc, Database db, Editor ed)
        {
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    NatureSol sol = DemandeNatureSol(ed);
                    Finition finition = DemandeFinition(ed);
                    double epaisseur = (finition == Finition.DalleBeton
                                        || finition == Finition.Carrelage)
                        ? DemandeEpaisseurDalle(ed) : double.NaN;

                    int verrous;
                    List<OuvrageFilEau> ouvrages = res.Ouvrages(tr, out verrous);
                    ResultatFilEau calcul = FilEauRules.Calculer(ouvrages, res.Canaux);

                    BilanRefection bilan = new BilanRefection();
                    Dictionary<VerdictRefection, int> comptes =
                        new Dictionary<VerdictRefection, int>();
                    List<string> lignes = new List<string>();
                    int enterrees = 0;

                    for (int i = 0; i < res.Canaux.Count && i < res.CanauxIds.Count; i++)
                    {
                        CanalFilEau c = res.Canaux[i];
                        Polyline pl = tr.GetObject(res.CanauxIds[i], OpenMode.ForRead) as Polyline;
                        if (pl == null || pl.NumberOfVertices < 2) continue;

                        PipeType t;
                        double diametre;
                        string materiau;
                        Situation sit;
                        double pente;
                        if (!PipeCommands.LireXData(pl, out t, out diametre, out materiau,
                                                    out sit, out pente)) continue;
                        bilan.Examinees++;

                        bool enterree = PenteRules.EstEnterree(sit);
                        if (enterree) enterrees++;

                        Profondeur pAval;
                        double profAval = calcul.Profondeurs.TryGetValue(c.AvalId, out pAval)
                                          ? pAval.Valeur : double.NaN;

                        // La largeur se prend sur l'aval, le palier le plus defavorable du
                        // Tableau 11 -- comme Tranchee, ENrobage, REMblai et DEblai.
                        double largeur;
                        TrancheeRules.Juger(diametre, LitDePoseRules.Fouille(profAval, sol),
                                             enterree, out largeur);

                        double surface = RefectionRules.SurfaceM2(largeur, c.Longueur);

                        VerdictRefection v = RefectionRules.Juger(surface, enterree);
                        int n;
                        comptes[v] = comptes.TryGetValue(v, out n) ? n + 1 : 1;

                        string ligne = RefectionRules.Ligne(c.AmontId, surface, v);
                        if (ligne == null)
                        {
                            if (v == VerdictRefection.SansObjet) bilan.SansObjet++;
                            else bilan.Indeterminees++;
                            continue;
                        }
                        lignes.Add(ligne);

                        bilan.Relevees++;
                        bilan.SurfaceM2 += surface;
                    }

                    // Rien n'est ecrit dans le dessin.
                    tr.Commit();

                    ed.WriteMessage("\n✓ " + RefectionRules.Bilan(bilan));

                    VerdictRefection[] ordre =
                    {
                        VerdictRefection.SurfaceRelevee, VerdictRefection.Indeterminee,
                        VerdictRefection.SansObjet
                    };
                    foreach (VerdictRefection v in ordre)
                    {
                        int n;
                        if (!comptes.TryGetValue(v, out n) || n == 0) continue;
                        ed.WriteMessage($"\n  {n} {RefectionRules.NomVerdict(v)}");
                        string txt = RefectionRules.Explication(v);
                        if (txt != null) ed.WriteMessage("\n      " + txt);
                    }

                    if (lignes.Count > 0)
                    {
                        ed.WriteMessage("\n  ── surfaces a refaire ──");
                        foreach (string l in lignes) ed.WriteMessage("\n      " + l);
                    }

                    // L'arrondi AU-DESSUS s'applique au TOTAL et non troncon par troncon :
                    // arrondir chaque troncon au-dessus gonflerait la somme.
                    string total = RefectionRules.Total(bilan.SurfaceM2, finition, epaisseur);
                    if (total != null) ed.WriteMessage("\n  " + total);

                    string expl = RefectionRules.Explication(
                        bilan.Relevees, bilan.Examinees, enterrees);
                    if (expl != null) ed.WriteMessage("\n  " + expl);

                    string chaine = RefectionRules.ChaineDuDevis(finition);
                    if (chaine != null) ed.WriteMessage("\n  " + chaine);
                    string tarif = RefectionRules.Tarif(finition);
                    if (tarif != null) ed.WriteMessage("\n  " + tarif);

                    ed.WriteMessage("\n  " + RefectionRules.PasDeSurlargeur);
                    ed.WriteMessage("\n  " + RefectionRules.LargeurRetenue);
                    ed.WriteMessage("\n  " + RefectionRules.EpaisseurEstUneSaisie);
                    ed.WriteMessage("\n  " + RefectionRules.Asphalte);
                    ed.WriteMessage("\n  " + RefectionRules.HorsControle);
                    ed.WriteMessage("\n  " + RefectionRules.PourquoiAucunDessin);
                    FilEauCommands.Avertit(ed, res);
                    foreach (string a in calcul.Avertissements) ed.WriteMessage("\n  ⚠ " + a);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Demande la nature de la surface à refaire. Le plan ne la porte pas : c'est une
        /// observation de terrain.
        ///
        /// Le défaut est **« non renseignée »**, et non la dalle béton : supposer une
        /// dalle ferait apparaître deux lignes de devis et un volume de béton que rien ne
        /// justifie. L'asphalte n'est pas proposé — son prix existe sans unité, voir
        /// <see cref="RefectionRules.Asphalte"/>.
        /// </summary>
        private static Finition DemandeFinition(Editor ed)
        {
            ed.WriteMessage("\nSurface existante a refaire -- paves "
                + RefectionRules.PrixEuroM2(Finition.Paves).ToString("0.##",
                    System.Globalization.CultureInfo.InvariantCulture)
                + " EUR/m2 (fourniture + pose), enrobe "
                + RefectionRules.PrixEuroM2(Finition.Enrobe).ToString("0.##",
                    System.Globalization.CultureInfo.InvariantCulture)
                + " EUR/m2 ; dalle, carrelage et grave-ciment sans prix aux sources.");

            PromptKeywordOptions pko = new PromptKeywordOptions(
                "\nFinition [Dalle/Carrelage/Paves/Enrobe/GraveCiment/Aucune]"
                + " <non renseignee>: ");
            pko.Keywords.Add(RefectionRules.MotCle(Finition.DalleBeton));
            pko.Keywords.Add(RefectionRules.MotCle(Finition.Carrelage));
            pko.Keywords.Add(RefectionRules.MotCle(Finition.Paves));
            pko.Keywords.Add(RefectionRules.MotCle(Finition.Enrobe));
            pko.Keywords.Add(RefectionRules.MotCle(Finition.GraveCiment));
            pko.Keywords.Add(RefectionRules.MotCle(Finition.Aucune));
            pko.AllowNone = true;

            PromptResult r = ed.GetKeywords(pko);
            if (r.Status != PromptStatus.OK) return Finition.Inconnue;
            return RefectionRules.FinitionDepuisMotCle(r.StringResult);
        }

        /// <summary>
        /// Demande l'épaisseur de dalle. Aucun défaut n'est proposé : c'est une saisie du
        /// classeur (`C17`), sans valeur de référentiel, et un défaut passerait pour une
        /// prescription. Un refus ou un zéro rend NaN, et le volume de béton est alors tu.
        /// </summary>
        private static double DemandeEpaisseurDalle(Editor ed)
        {
            PromptDoubleOptions opts = new PromptDoubleOptions(
                "\nEpaisseur de dalle [m, Entree = non renseignee, aucune valeur au"
                + " referentiel]: ")
            {
                DefaultValue = 0.0,
                UseDefaultValue = true,
                AllowNegative = false,
                AllowZero = true
            };
            PromptDoubleResult r = ed.GetDouble(opts);
            if (r.Status != PromptStatus.OK || r.Value <= 0) return double.NaN;
            return r.Value;
        }


        /// <summary>
        /// Relève l'installation de chantier : les **habilitations** que ce plan exige, la
        /// durée de terrassement et le stationnement qu'elle représente, et la place du
        /// forfait de Poste 0 dans la fourchette observée. Ne dessine rien — voir
        /// <see cref="ChantierRules.PourquoiAucunDessin"/>.
        ///
        /// **Ce passage commence par un refus**, affiché avant tout résultat : la
        /// signalisation de chantier proprement dite n'est dans aucune source dépouillée,
        /// et rien ici n'en tient lieu.
        ///
        /// Les trois habilitations du nota du bordereau sont rattachées à la géométrie du
        /// plan sans qu'aucun seuil ne soit redéfini : l'accès humain passe par
        /// <see cref="RegardCoteRules.Acces"/>, donc par la NF EN 476 que
        /// <c>COTATION Regards</c> applique déjà, et le fibrociment par le code matériau
        /// que <c>CANALMODIF</c> enregistre.
        /// </summary>
        private static void CoterChantier(Document doc, Database db, Editor ed)
        {
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    // Le refus d'abord : avant tout chiffre, ce que les sources ne donnent
                    // pas. Le mettre apres les resultats laisserait croire a un oubli.
                    ed.WriteMessage("\n⚠ " + ChantierRules.SignalisationAbsente);

                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    double forfait = DemandeForfaitPosteZero(ed);

                    BilanChantier bilan = new BilanChantier();
                    List<string> amiantees = new List<string>();
                    List<string> descentes = new List<string>();

                    for (int i = 0; i < res.Canaux.Count && i < res.CanauxIds.Count; i++)
                    {
                        CanalFilEau c = res.Canaux[i];
                        Polyline pl = tr.GetObject(res.CanauxIds[i], OpenMode.ForRead) as Polyline;
                        if (pl == null || pl.NumberOfVertices < 2) continue;

                        PipeType t;
                        double diametre;
                        string materiau;
                        Situation sit;
                        double pente;
                        if (!PipeCommands.LireXData(pl, out t, out diametre, out materiau,
                                                    out sit, out pente)) continue;
                        bilan.Examinees++;

                        if (PenteRules.EstEnterree(sit))
                        {
                            bilan.Enterrees++;
                            if (!double.IsNaN(c.Longueur) && c.Longueur > 0)
                                bilan.LongueurM += c.Longueur;
                        }

                        // SS4 : le fibrociment, quelle que soit la situation. Une
                        // canalisation amiantee en elevation se depose aussi.
                        if (ChantierRules.EstAmiante(materiau))
                        {
                            bilan.Amiante++;
                            amiantees.Add(c.AmontId);
                        }
                    }

                    // CATEC : les ouvrages ou un agent descend. Le bareme est celui de
                    // COTATION Regards, pas un second.
                    foreach (string repere in res.Reperes)
                    {
                        bool duSymbole;
                        double a, b;
                        if (!DimensionOuvrage(tr, res, repere, out a, out b, out duSymbole))
                            continue;
                        bilan.Ouvrages++;

                        bool estRegard = repere.StartsWith(RegardConfig.PrefixeRepere,
                                                           StringComparison.OrdinalIgnoreCase);
                        if (ChantierRules.AccesHumain(
                                RegardCoteRules.Acces(a, b, estRegard)))
                        {
                            bilan.AccesHumain++;
                            descentes.Add(repere);
                        }
                    }

                    // Rien n'est ecrit dans le dessin.
                    tr.Commit();

                    ed.WriteMessage("\n✓ " + ChantierRules.Bilan(bilan));

                    List<Habilitation> habilitations = ChantierRules.Habilitations(
                        bilan.Enterrees, bilan.AccesHumain, bilan.Amiante);
                    if (habilitations.Count > 0)
                    {
                        ed.WriteMessage("\n  ── habilitations exigees ──");
                        foreach (Habilitation h in habilitations)
                        {
                            int compte = h == Habilitation.AIPR ? bilan.Enterrees
                                       : h == Habilitation.CATEC ? bilan.AccesHumain
                                       : bilan.Amiante;
                            ed.WriteMessage("\n      " + ChantierRules.NomHabilitation(h));
                            ed.WriteMessage("\n        "
                                + ChantierRules.PourquoiHabilitation(h, compte));
                        }
                    }

                    if (descentes.Count > 0)
                    {
                        ed.WriteMessage("\n  CATEC -- ouvrages concernes : "
                            + string.Join(", ", descentes.ToArray()));
                    }
                    if (amiantees.Count > 0)
                    {
                        ed.WriteMessage("\n  SS4 -- canalisations concernees : "
                            + string.Join(", ", amiantees.ToArray()));
                    }

                    string total = ChantierRules.Total(bilan.LongueurM, forfait);
                    if (total != null) ed.WriteMessage("\n  " + total);

                    string expl = ChantierRules.Explication(bilan.Enterrees,
                                                             bilan.Examinees);
                    if (expl != null) ed.WriteMessage("\n  " + expl);

                    ed.WriteMessage("\n  " + ChantierRules.PosteZero);
                    ed.WriteMessage("\n  " + ChantierRules.Cantonnement);
                    ed.WriteMessage("\n  " + ChantierRules.AnomalieStationnement);
                    ed.WriteMessage("\n  " + ChantierRules.HorsControle);
                    ed.WriteMessage("\n  " + ChantierRules.PourquoiAucunDessin);
                    FilEauCommands.Avertit(ed, res);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Demande le forfait de Poste 0 annoncé au devis, pour le situer dans la
        /// fourchette observée.
        ///
        /// Aucun défaut n'est proposé : le référentiel dit « métré : aucun », et une
        /// valeur par défaut ferait passer une observation pour un barème. Entrée ou refus
        /// rend NaN, et le forfait n'est alors simplement pas commenté.
        /// </summary>
        private static double DemandeForfaitPosteZero(Editor ed)
        {
            PromptDoubleOptions opts = new PromptDoubleOptions(
                "\nForfait de Poste 0 annonce au devis [EUR, Entree = ne pas situer ;"
                + " fourchette observee "
                + ChantierRules.ForfaitMiniEuro.ToString("0.##",
                    System.Globalization.CultureInfo.InvariantCulture)
                + " a "
                + ChantierRules.ForfaitMaxiEuro.ToString("0.##",
                    System.Globalization.CultureInfo.InvariantCulture) + "]: ")
            {
                DefaultValue = 0.0,
                UseDefaultValue = true,
                AllowNegative = false,
                AllowZero = true
            };
            PromptDoubleResult r = ed.GetDouble(opts);
            if (r.Status != PromptStatus.OK || r.Value <= 0) return double.NaN;
            return r.Value;
        }


        /// <summary>
        /// Contrôle que le plan porte les données qu'un récolement demande, et nomme la
        /// commande qui comble chaque manque. Ne dessine rien — voir
        /// <see cref="RecolementRules.PourquoiAucunDessin"/>.
        ///
        /// **Le contenu d'un dossier de récolement n'est pas spécifié dans les sources** :
        /// ce qui est contrôlé, ce sont les données du tracé que
        /// `logique_metier_plan_arod.md` §2.2 à §2.4 exige d'un plan AROD. Le constat est
        /// affiché avant les résultats.
        ///
        /// Ce passage est le seul qui **n'écarte pas** les polylignes sans XData : pour
        /// tous les autres, une canalisation sans donnée est hors sujet ; ici, elle est
        /// précisément le constat.
        /// </summary>
        private static void CoterRecolement(Document doc, Database db, Editor ed)
        {
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    // Le constat d'abord : ce que les sources ne specifient pas.
                    ed.WriteMessage("\n⚠ " + RecolementRules.ContenuNonSpecifie);

                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    int verrous;
                    List<OuvrageFilEau> ouvrages = res.Ouvrages(tr, out verrous);
                    ResultatFilEau calcul = FilEauRules.Calculer(ouvrages, res.Canaux);
                    HashSet<string> etiquetes = PipeCommands.HandlesEtiquetes(tr, db);

                    BilanRecolement bilan = new BilanRecolement();
                    bilan.Canaux = res.Canaux.Count + res.CanauxNonRaccordes;
                    bilan.Ouvrages = res.Reperes.Count;

                    // Le raccordement : les non raccordees ne sont pas dans res.Canaux,
                    // c'est ReseauLecture qui les compte. Elles ne peuvent donc pas etre
                    // controlees sur les autres points -- et c'est logique : un trace qui
                    // ne joint rien n'a pas encore de place dans le reseau.
                    for (int i = 0; i < res.CanauxNonRaccordes; i++)
                    {
                        string detail = i < res.DetailsNonRaccordes.Count
                            ? res.DetailsNonRaccordes[i] : string.Empty;
                        bilan.Manque(PieceRecolement.Raccordement, detail);
                    }

                    for (int i = 0; i < res.Canaux.Count && i < res.CanauxIds.Count; i++)
                    {
                        CanalFilEau c = res.Canaux[i];
                        Polyline pl = tr.GetObject(res.CanauxIds[i], OpenMode.ForRead) as Polyline;
                        if (pl == null || pl.NumberOfVertices < 2) continue;

                        PipeType t;
                        double diametre;
                        string materiau;
                        Situation sit;
                        double pente;
                        if (!PipeCommands.LireXData(pl, out t, out diametre, out materiau,
                                                    out sit, out pente))
                        {
                            // Aucune donnee enregistree : les quatre pieces manquent d'un
                            // coup. Les enums n'ont pas de valeur « inconnue », donc c'est
                            // le SEUL cas ou la nature et la position peuvent manquer.
                            bilan.Manque(PieceRecolement.NatureEffluent, c.AmontId);
                            bilan.Manque(PieceRecolement.Position, c.AmontId);
                            bilan.Manque(PieceRecolement.Materiau, c.AmontId);
                            bilan.Manque(PieceRecolement.Diametre, c.AmontId);
                            continue;
                        }

                        if (string.IsNullOrWhiteSpace(materiau))
                            bilan.Manque(PieceRecolement.Materiau, c.AmontId);
                        if (double.IsNaN(diametre) || diametre <= 0)
                            bilan.Manque(PieceRecolement.Diametre, c.AmontId);

                        // Le seul controle vraiment nouveau : la situation enregistree et
                        // le type de ligne porte peuvent se contredire.
                        if (!RecolementRules.TypeDeLigneAccorde(sit, pl.Linetype))
                            bilan.Manque(PieceRecolement.TypeDeLigne, c.AmontId);

                        // La donnee enregistree et l'etiquette DESSINEE sont deux choses
                        // differentes : un plan se lit a l'oeil.
                        if (!etiquetes.Contains(pl.Handle.ToString()))
                            bilan.Manque(PieceRecolement.Etiquette, c.AmontId);
                    }

                    foreach (string repere in res.Reperes)
                    {
                        Profondeur p;
                        if (!calcul.Profondeurs.TryGetValue(repere, out p)
                            || double.IsNaN(p.Valeur))
                        {
                            bilan.Manque(PieceRecolement.FilEau, repere);
                        }
                    }

                    // Rien n'est ecrit dans le dessin.
                    tr.Commit();

                    ed.WriteMessage("\n✓ " + RecolementRules.Bilan(bilan));

                    foreach (PieceRecolement piece in RecolementRules.Ordre())
                    {
                        int manques;
                        if (!bilan.Manques.TryGetValue(piece, out manques) || manques <= 0)
                            continue;

                        // Le total depend de la piece : le raccordement se compte sur
                        // TOUTES les canalisations, le fil d'eau sur les ouvrages, le
                        // reste sur les seules canalisations raccordees.
                        int total = piece == PieceRecolement.Raccordement ? bilan.Canaux
                                  : piece == PieceRecolement.FilEau ? bilan.Ouvrages
                                  : res.Canaux.Count;

                        List<string> reperes;
                        bilan.Reperes.TryGetValue(piece, out reperes);

                        ed.WriteMessage("\n  ── "
                            + RecolementRules.Ligne(piece, manques, total, reperes));
                        ed.WriteMessage("\n      " + RecolementRules.Pourquoi(piece));
                        string remede = RecolementRules.Remede(piece);
                        if (remede != null) ed.WriteMessage("\n      > " + remede);
                    }

                    string conclusion = RecolementRules.Conclusion(bilan);
                    if (conclusion != null) ed.WriteMessage("\n  " + conclusion);

                    ed.WriteMessage("\n  " + RecolementRules.FlecheNonControlee);
                    ed.WriteMessage("\n  " + RecolementRules.HorsControle);
                    ed.WriteMessage("\n  " + RecolementRules.PourquoiAucunDessin);
                    FilEauCommands.Avertit(ed, res);
                    foreach (string a in calcul.Avertissements) ed.WriteMessage("\n  ⚠ " + a);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }


        /// <summary>
        /// Relève le périmètre des essais de réception et le prix de devis des deux essais
        /// que le référentiel tarife. Ne dessine rien — voir
        /// <see cref="EssaisRules.PourquoiAucunDessin"/>.
        ///
        /// **Le protocole n'est pas dans les sources** — NF EN 1610, nommée et jamais
        /// développée, norme payante non reproduite —, et le constat est affiché avant tout
        /// résultat. Conséquence dite en entier : le plan ne peut même pas **compter** les
        /// essais, puisque c'est le protocole qui fixe l'unité d'épreuve. Il donne donc le
        /// **périmètre**, et rien de plus.
        ///
        /// La descente humaine est empruntée à <see cref="ChantierRules.AccesHumain"/>,
        /// donc au barème NF EN 476 de `COTATION Regards` : éprouver un ouvrage où un agent
        /// descend demande l'habilitation que `COTATION CHantier` nomme.
        /// </summary>
        private static void CoterEssais(Document doc, Database db, Editor ed)
        {
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    // Le constat d'abord : sans protocole, pas de compte d'essais.
                    ed.WriteMessage("\n⚠ " + EssaisRules.ProtocoleNonSpecifie);

                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    BilanEssais bilan = new BilanEssais();
                    bilan.Regards = res.Reperes.Count;

                    for (int i = 0; i < res.Canaux.Count && i < res.CanauxIds.Count; i++)
                    {
                        CanalFilEau c = res.Canaux[i];
                        Polyline pl = tr.GetObject(res.CanauxIds[i], OpenMode.ForRead) as Polyline;
                        if (pl == null || pl.NumberOfVertices < 2) continue;

                        PipeType t;
                        double diametre;
                        string materiau;
                        Situation sit;
                        double pente;
                        if (!PipeCommands.LireXData(pl, out t, out diametre, out materiau,
                                                    out sit, out pente)) continue;
                        bilan.Examinees++;

                        if (!PenteRules.EstEnterree(sit)) continue;
                        bilan.Troncons++;
                        if (!double.IsNaN(c.Longueur) && c.Longueur > 0)
                            bilan.LongueurM += c.Longueur;
                    }

                    // La descente humaine : meme bareme que COTATION Regards, emprunte et
                    // non redefini.
                    foreach (string repere in res.Reperes)
                    {
                        bool duSymbole;
                        double a, b;
                        if (!DimensionOuvrage(tr, res, repere, out a, out b, out duSymbole))
                            continue;
                        bool estRegard = repere.StartsWith(RegardConfig.PrefixeRepere,
                                                           StringComparison.OrdinalIgnoreCase);
                        if (ChantierRules.AccesHumain(
                                RegardCoteRules.Acces(a, b, estRegard)))
                            bilan.AccesHumain++;
                    }

                    // Rien n'est ecrit dans le dessin.
                    tr.Commit();

                    ed.WriteMessage("\n✓ " + EssaisRules.Bilan(bilan));

                    string perimetre = EssaisRules.Perimetre(bilan);
                    if (perimetre != null) ed.WriteMessage("\n  " + perimetre);

                    ed.WriteMessage("\n  ── essais tarifes au referentiel ──");
                    foreach (EssaiSousTraite e in new[] { EssaiSousTraite.Penetrometre,
                                                          EssaiSousTraite.Carottage })
                    {
                        string ligne = EssaisRules.Ligne(e);
                        if (ligne != null) ed.WriteMessage("\n      " + ligne);
                    }

                    ed.WriteMessage("\n  " + EssaisRules.DeuxEssaisTarifes);
                    ed.WriteMessage("\n  " + EssaisRules.ChaineAssemblage);
                    ed.WriteMessage("\n  " + EssaisRules.LectureDesCouts);
                    ed.WriteMessage("\n  " + EssaisRules.SequenceITVChemisage);
                    ed.WriteMessage("\n  " + EssaisRules.MeteoTronquee);
                    ed.WriteMessage("\n  " + EssaisRules.HorsControle);
                    ed.WriteMessage("\n  " + EssaisRules.PourquoiAucunDessin);
                    FilEauCommands.Avertit(ed, res);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }


        /// <summary>
        /// Contrôle les observations d'ITV portées au plan : leur vocabulaire, et le
        /// périmètre à inspecter. Ne dessine rien — voir
        /// <see cref="ItvRules.PourquoiAucunDessin"/>.
        ///
        /// Lit les textes du calque <see cref="CalquesArod.Observations"/> et confronte
        /// chaque ligne au vocabulaire contrôlé. Une ligne qui n'y est pas sera sur le plan
        /// et **absente du rapport** : c'est tout l'objet du contrôle.
        ///
        /// La **couverture par tronçon** est établie depuis le **marquage** que `DEFAUT`
        /// inscrit dans chaque annotation — le handle de la canalisation concernée. Elle
        /// n'est **fiable que si tout est marqué** : une annotation héritée d'avant le
        /// marquage ferait compter son tronçon comme muet. Le passage le signale à chaque
        /// fois — voir <see cref="ItvRules.MarquageEtHeritage"/>.
        /// </summary>
        private static void CoterItv(Document doc, Database db, Editor ed)
        {
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    BilanItv bilan = new BilanItv();

                    // Les observations : tout texte du calque du gabarit. On lit le texte
                    // BRUT d'un MTEXT -- codes de mise en forme exclus, voir
                    // ItvRules.LimiteDeLecture.
                    HashSet<string> marques = new HashSet<string>(StringComparer.Ordinal);

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);

                    foreach (ObjectId id in btr)
                    {
                        Entity ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                        if (ent == null) continue;
                        if (!string.Equals(ent.Layer, CalquesArod.Observations,
                                           StringComparison.OrdinalIgnoreCase)) continue;

                        string texte = null;
                        MText mt = ent as MText;
                        if (mt != null) texte = mt.Text;
                        else
                        {
                            DBText dt = ent as DBText;
                            if (dt != null) texte = dt.TextString;
                            else
                            {
                                MLeader ml = ent as MLeader;
                                if (ml != null && ml.MText != null) texte = ml.MText.Text;
                            }
                        }
                        if (string.IsNullOrWhiteSpace(texte)) continue;

                        bilan.Annotations++;
                        bool severite = false, famille = false;
                        foreach (string ligne in ItvRules.Lignes(texte))
                        {
                            if (ItvRules.AuVocabulaire(ligne))
                            {
                                bilan.AuVocabulaire++;
                                if (ItvRules.EstFamille(ligne)) famille = true;
                                else if (ItvRules.Severite(ligne) > 0) severite = true;
                            }
                            else
                            {
                                bilan.HorsVocabulaire++;
                                if (bilan.Fautives.Count < 12
                                    && !bilan.Fautives.Contains(ligne))
                                    bilan.Fautives.Add(ligne);
                            }
                        }
                        if (severite) bilan.AvecSeverite++;
                        if (famille) bilan.AvecFamille++;

                        // LE MARQUAGE que DEFAUT pose desormais : le handle du troncon.
                        string marque = AssainissementDraw.LireMarque(
                            ent, AssainissementDraw.XDataAppObservation);
                        if (string.IsNullOrWhiteSpace(marque)) bilan.NonMarquees++;
                        else
                        {
                            bilan.Marquees++;
                            marques.Add(marque.Trim());
                        }
                    }

                    // La couverture : un troncon est couvert si son handle est marque par
                    // au moins une annotation. Les troncons muets sont LISTES, pas comptes,
                    // pour que l'analyste confirme qu'ils ont ete vus.
                    for (int i = 0; i < res.Canaux.Count && i < res.CanauxIds.Count; i++)
                    {
                        CanalFilEau c = res.Canaux[i];
                        Polyline pl = tr.GetObject(res.CanauxIds[i], OpenMode.ForRead) as Polyline;
                        if (pl == null || pl.NumberOfVertices < 2) continue;

                        PipeType t;
                        double diametre;
                        string materiau;
                        Situation sit;
                        double pente;
                        if (!PipeCommands.LireXData(pl, out t, out diametre, out materiau,
                                                    out sit, out pente)) continue;
                        if (!PenteRules.EstEnterree(sit)) continue;

                        bilan.Troncons++;
                        if (!double.IsNaN(c.Longueur) && c.Longueur > 0)
                            bilan.LongueurM += c.Longueur;

                        if (marques.Contains(pl.Handle.ToString())) bilan.TronconsAvecObs++;
                        else if (bilan.Muets.Count < 12) bilan.Muets.Add(c.AmontId);
                    }

                    // Rien n'est ecrit dans le dessin.
                    tr.Commit();

                    ed.WriteMessage("\n✓ " + ItvRules.Bilan(bilan));

                    string hors = ItvRules.LigneHorsVocabulaire(
                        bilan.HorsVocabulaire,
                        bilan.AuVocabulaire + bilan.HorsVocabulaire, bilan.Fautives);
                    if (hors != null)
                    {
                        ed.WriteMessage("\n  ── hors vocabulaire controle ──");
                        ed.WriteMessage("\n      " + hors);
                    }

                    string facultatifs = ItvRules.Facultatifs(bilan);
                    if (facultatifs != null) ed.WriteMessage("\n  " + facultatifs);

                    string couverture = ItvRules.Couverture(bilan);
                    if (couverture != null)
                    {
                        ed.WriteMessage((ItvRules.CouvertureFiable(bilan)
                                         ? "\n  " : "\n  ⚠ ") + couverture);
                    }

                    string perimetre = ItvRules.Perimetre(bilan);
                    if (perimetre != null) ed.WriteMessage("\n  " + perimetre);

                    ed.WriteMessage("\n  " + ItvRules.VocabulaireAligne);
                    ed.WriteMessage("\n  ⚠ " + ItvRules.AbsenceNestPasConformite);
                    ed.WriteMessage("\n  " + ItvRules.MarquageEtHeritage);
                    ed.WriteMessage("\n  " + ItvRules.CorrespondanceFamilleAbsente);
                    ed.WriteMessage("\n  " + ItvRules.SeveriteJamaisDeduite);
                    ed.WriteMessage("\n  " + ItvRules.CodesEn13508SansTable);
                    ed.WriteMessage("\n  " + ItvRules.ReferenceCassee);
                    ed.WriteMessage("\n  " + ItvRules.LimiteDeLecture);
                    ed.WriteMessage("\n  " + ItvRules.HorsControle);
                    ed.WriteMessage("\n  " + ItvRules.PourquoiAucunDessin);
                    FilEauCommands.Avertit(ed, res);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }


        /// <summary>
        /// Contrôle le curage dans ses trois sens : l'**auto-curage** calculé par
        /// Manning-Strickler, l'**hydrocurage** localisé depuis les observations marquées,
        /// et l'**état du curage préalable** — nommé, car il vit au rapport. Ne dessine
        /// rien — voir <see cref="CurageRules.PourquoiAucunDessin"/>.
        ///
        /// La pente employée est la pente **réelle**, celle que les fils d'eau donnent, et
        /// non la pente déclarée : c'est la géométrie qui fait couler l'eau. Faute de fil
        /// d'eau calé, la déclarée sert de repli — et le passage le dit.
        /// </summary>
        private static void CoterCurage(Document doc, Database db, Editor ed)
        {
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    Dictionary<string, double> reelles = PentesReelles(tr, db);

                    // Les observations qui appellent un curage, et leur troncon.
                    HashSet<string> aCurer = new HashSet<string>(StringComparer.Ordinal);
                    int nonMarquees = 0;

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);

                    foreach (ObjectId id in btr)
                    {
                        Entity ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                        if (ent == null) continue;
                        if (!string.Equals(ent.Layer, CalquesArod.Observations,
                                           StringComparison.OrdinalIgnoreCase)) continue;

                        string texte = null;
                        MText mt = ent as MText;
                        if (mt != null) texte = mt.Text;
                        else
                        {
                            DBText dt = ent as DBText;
                            if (dt != null) texte = dt.TextString;
                            else
                            {
                                MLeader ml = ent as MLeader;
                                if (ml != null && ml.MText != null) texte = ml.MText.Text;
                            }
                        }
                        if (string.IsNullOrWhiteSpace(texte)) continue;

                        bool appelle = false;
                        foreach (string ligne in ItvRules.Lignes(texte))
                        {
                            if (CurageRules.AppelleCurage(ligne)) { appelle = true; break; }
                        }
                        if (!appelle) continue;

                        string marque = AssainissementDraw.LireMarque(
                            ent, AssainissementDraw.XDataAppObservation);
                        if (string.IsNullOrWhiteSpace(marque)) nonMarquees++;
                        else aCurer.Add(marque.Trim());
                    }

                    BilanCurage bilan = new BilanCurage();
                    bilan.ObservationsNonMarquees = nonMarquees;
                    List<string> lignes = new List<string>();

                    for (int i = 0; i < res.Canaux.Count && i < res.CanauxIds.Count; i++)
                    {
                        CanalFilEau c = res.Canaux[i];
                        Polyline pl = tr.GetObject(res.CanauxIds[i], OpenMode.ForRead) as Polyline;
                        if (pl == null || pl.NumberOfVertices < 2) continue;

                        PipeType t;
                        double diametre;
                        string materiau;
                        Situation sit;
                        double penteDeclaree;
                        if (!PipeCommands.LireXData(pl, out t, out diametre, out materiau,
                                                    out sit, out penteDeclaree)) continue;
                        bilan.Examinees++;

                        string handle = pl.Handle.ToString();

                        // La pente REELLE d'abord : c'est la geometrie qui fait couler
                        // l'eau. La declaree n'est qu'un repli.
                        double pente;
                        if (!reelles.TryGetValue(handle, out pente)) pente = penteDeclaree;

                        VerdictAutoCurage v = CurageRules.Juger(diametre, pente, t);
                        int n;
                        bilan.Verdicts[v] = bilan.Verdicts.TryGetValue(v, out n) ? n + 1 : 1;

                        if (v != VerdictAutoCurage.SansObjet
                            && v != VerdictAutoCurage.Indeterminee) bilan.Jugees++;

                        string ligne = CurageRules.Ligne(c.AmontId,
                            CurageRules.VitessePleineSectionMs(diametre, pente),
                            CurageRules.SeuilMs(t), v);
                        if (ligne != null) lignes.Add(ligne);

                        if (aCurer.Contains(handle))
                        {
                            if (bilan.AHydrocurer.Count < 12)
                                bilan.AHydrocurer.Add(c.AmontId);
                            if (!double.IsNaN(c.Longueur) && c.Longueur > 0)
                                bilan.LongueurACurerM += c.Longueur;
                        }
                    }

                    // Rien n'est ecrit dans le dessin.
                    tr.Commit();

                    ed.WriteMessage("\n✓ " + CurageRules.Bilan(bilan));

                    VerdictAutoCurage[] ordre =
                    {
                        VerdictAutoCurage.SousExtremeRigueur, VerdictAutoCurage.SousSeuil,
                        VerdictAutoCurage.Abrasion, VerdictAutoCurage.Conforme,
                        VerdictAutoCurage.SansEcoulement, VerdictAutoCurage.Indeterminee,
                        VerdictAutoCurage.SansObjet
                    };
                    foreach (VerdictAutoCurage v in ordre)
                    {
                        int n;
                        if (!bilan.Verdicts.TryGetValue(v, out n) || n == 0) continue;
                        ed.WriteMessage($"\n  {n} {CurageRules.NomVerdict(v)}");
                        string txt = CurageRules.Explication(v);
                        if (txt != null) ed.WriteMessage("\n      " + txt);
                    }

                    if (lignes.Count > 0)
                    {
                        ed.WriteMessage("\n  ── vitesses a pleine section ──");
                        foreach (string l in lignes) ed.WriteMessage("\n      " + l);
                    }

                    string hydro = CurageRules.AHydrocurer(bilan);
                    if (hydro != null) ed.WriteMessage("\n  " + hydro);

                    ed.WriteMessage("\n  " + CurageRules.TroisCurages);
                    ed.WriteMessage("\n  " + CurageRules.PourquoiCalculable);
                    ed.WriteMessage("\n  ⚠ " + CurageRules.DeuxReserves);
                    ed.WriteMessage("\n  " + CurageRules.ReglePourHydrocurage);
                    ed.WriteMessage("\n  " + CurageRules.EtatPrealable);
                    ed.WriteMessage("\n  " + CurageRules.TroisUnites());
                    ed.WriteMessage("\n  " + CurageRules.HorsControle);
                    ed.WriteMessage("\n  " + CurageRules.PourquoiAucunDessin);
                    FilEauCommands.Avertit(ed, res);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }


        /// <summary>
        /// Classe les tronçons par besoin d'entretien. Ne dessine rien — voir
        /// <see cref="EntretienRules.PourquoiAucunDessin"/>.
        ///
        /// **La fréquence n'est pas dans les sources** et le passage l'annonce avant tout
        /// résultat. Ce qu'il donne est un **ordre** : le classement est dérivé de
        /// <see cref="CurageRules.Juger"/> — un tronçon qui ne s'auto-cure pas redéposera
        /// après chaque curage — et des dépôts **constatés** à l'ITV, lus par le marquage
        /// que `DEFAUT` pose.
        /// </summary>
        private static void CoterEntretien(Document doc, Database db, Editor ed)
        {
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    // Le refus d'abord : avant tout classement, ce que les sources ne
                    // donnent pas.
                    ed.WriteMessage("\n⚠ " + EntretienRules.FrequenceNonSpecifiee);

                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    Dictionary<string, double> reelles = PentesReelles(tr, db);

                    // Les depots CONSTATES, et leur troncon. Meme lecture que COTATION
                    // CUrage : la regle de decision et le marquage sont partages.
                    HashSet<string> depots = new HashSet<string>(StringComparer.Ordinal);
                    int nonMarquees = 0;

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);

                    foreach (ObjectId id in btr)
                    {
                        Entity ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                        if (ent == null) continue;
                        if (!string.Equals(ent.Layer, CalquesArod.Observations,
                                           StringComparison.OrdinalIgnoreCase)) continue;

                        string texte = null;
                        MText mt = ent as MText;
                        if (mt != null) texte = mt.Text;
                        else
                        {
                            DBText dt = ent as DBText;
                            if (dt != null) texte = dt.TextString;
                            else
                            {
                                MLeader ml = ent as MLeader;
                                if (ml != null && ml.MText != null) texte = ml.MText.Text;
                            }
                        }
                        if (string.IsNullOrWhiteSpace(texte)) continue;

                        bool depot = false;
                        foreach (string ligne in ItvRules.Lignes(texte))
                        {
                            if (CurageRules.AppelleCurage(ligne)) { depot = true; break; }
                        }
                        if (!depot) continue;

                        string marque = AssainissementDraw.LireMarque(
                            ent, AssainissementDraw.XDataAppObservation);
                        if (string.IsNullOrWhiteSpace(marque)) nonMarquees++;
                        else depots.Add(marque.Trim());
                    }

                    BilanEntretien bilan = new BilanEntretien();
                    bilan.ObservationsNonMarquees = nonMarquees;
                    List<string> lignes = new List<string>();

                    for (int i = 0; i < res.Canaux.Count && i < res.CanauxIds.Count; i++)
                    {
                        CanalFilEau c = res.Canaux[i];
                        Polyline pl = tr.GetObject(res.CanauxIds[i], OpenMode.ForRead) as Polyline;
                        if (pl == null || pl.NumberOfVertices < 2) continue;

                        PipeType t;
                        double diametre;
                        string materiau;
                        Situation sit;
                        double penteDeclaree;
                        if (!PipeCommands.LireXData(pl, out t, out diametre, out materiau,
                                                    out sit, out penteDeclaree)) continue;
                        bilan.Examinees++;

                        string handle = pl.Handle.ToString();
                        double pente;
                        if (!reelles.TryGetValue(handle, out pente)) pente = penteDeclaree;

                        bool depot = depots.Contains(handle);
                        VerdictAutoCurage auto = CurageRules.Juger(diametre, pente, t);
                        PrioriteEntretien p = EntretienRules.Priorite(auto, depot);

                        int n;
                        bilan.Priorites[p] = bilan.Priorites.TryGetValue(p, out n)
                            ? n + 1 : 1;
                        if (p != PrioriteEntretien.Indeterminee) bilan.Classees++;

                        if (p == PrioriteEntretien.Soutenue
                            && bilan.Soutenus.Count < 12) bilan.Soutenus.Add(c.AmontId);
                        else if (p == PrioriteEntretien.Renforcee
                                 && bilan.Renforces.Count < 12)
                            bilan.Renforces.Add(c.AmontId);

                        string ligne = EntretienRules.Ligne(c.AmontId, p,
                            CurageRules.VitessePleineSectionMs(diametre, pente), depot);
                        if (ligne != null) lignes.Add(ligne);
                    }

                    // Rien n'est ecrit dans le dessin.
                    tr.Commit();

                    ed.WriteMessage("\n✓ " + EntretienRules.Bilan(bilan));

                    PrioriteEntretien[] ordre =
                    {
                        PrioriteEntretien.Soutenue, PrioriteEntretien.Renforcee,
                        PrioriteEntretien.Courante, PrioriteEntretien.Indeterminee
                    };
                    foreach (PrioriteEntretien p in ordre)
                    {
                        int n;
                        if (!bilan.Priorites.TryGetValue(p, out n) || n == 0) continue;
                        ed.WriteMessage($"\n  {n} {EntretienRules.NomPriorite(p)}");
                        string txt = EntretienRules.Explication(p);
                        if (txt != null) ed.WriteMessage("\n      " + txt);
                    }

                    if (lignes.Count > 0)
                    {
                        ed.WriteMessage("\n  ── au-dela de l'entretien courant ──");
                        foreach (string l in lignes) ed.WriteMessage("\n      " + l);
                    }

                    string classement = EntretienRules.Classement(bilan);
                    if (classement != null) ed.WriteMessage("\n  " + classement);

                    ed.WriteMessage("\n  " + EntretienRules.LOrdrePasLaPeriode);
                    ed.WriteMessage("\n  " + EntretienRules.ObligationParTerritoire);
                    ed.WriteMessage("\n  " + EntretienRules.PretraitementAbsentDuPlan);
                    ed.WriteMessage("\n  " + EntretienRules.Concordance());
                    ed.WriteMessage("\n  " + EntretienRules.HorsControle);
                    ed.WriteMessage("\n  " + EntretienRules.PourquoiAucunDessin);
                    FilEauCommands.Avertit(ed, res);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }


        /// <summary>
        /// Contrôle le regard de limite de propriété : sa **présence**, son **unicité**, et
        /// **ce qui se trouve en aval** de lui. Ne dessine rien — voir
        /// <see cref="LimiteProprieteRules.PourquoiAucunDessin"/>.
        ///
        /// **La limite elle-même n'est pas dessinée** — le gabarit n'a ni calque ni bloc
        /// pour elle — et le passage l'annonce avant tout résultat : « en limite, au plus
        /// près » n'est pas mesurable, et aucune limite n'est devinée depuis une clôture.
        ///
        /// L'absence relevée à l'ITV est rapprochée de ce que le plan porte : les deux
        /// peuvent se contredire, et c'est alors à lever.
        /// </summary>
        private static void CoterLimite(Document doc, Database db, Editor ed)
        {
            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    // Le refus d'abord : ce que le gabarit ne porte pas.
                    ed.WriteMessage("\n⚠ " + LimiteProprieteRules.LimiteNonDessinee);

                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    BilanLimite bilan = new BilanLimite();
                    bilan.Ouvrages = res.Reperes.Count;

                    // Les RLP : par le repere ou par le nom de bloc, les deux voies de
                    // reconnaissance etant essayees.
                    foreach (string repere in res.Reperes)
                    {
                        string nomBloc = null;
                        ObjectId id;
                        if (res.Symboles.TryGetValue(repere, out id))
                        {
                            BlockReference bref = tr.GetObject(id, OpenMode.ForRead)
                                as BlockReference;
                            if (bref != null) nomBloc = ReseauLecture.NomBloc(tr, bref);
                        }
                        if (LimiteProprieteRules.EstLimite(repere, nomBloc))
                            bilan.Rlp.Add(repere);
                    }

                    // Ce qui se trouve en aval de chaque RLP, d'apres les liaisons lues.
                    List<string> amonts = new List<string>();
                    List<string> avals = new List<string>();
                    foreach (CanalFilEau c in res.Canaux)
                    {
                        amonts.Add(c.AmontId);
                        avals.Add(c.AvalId);
                    }
                    foreach (string rlp in bilan.Rlp)
                    {
                        foreach (string a in LimiteProprieteRules.EnAval(rlp, amonts, avals))
                        {
                            if (!bilan.EnAval.Contains(a)) bilan.EnAval.Add(a);
                        }
                    }

                    // L'absence relevee a l'ITV : le libelle du vocabulaire controle.
                    string libelleAbsence = DefautRules.LibelleDe("AbsenceRegard");
                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);

                    foreach (ObjectId id in btr)
                    {
                        Entity ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                        if (ent == null) continue;
                        if (!string.Equals(ent.Layer, CalquesArod.Observations,
                                           StringComparison.OrdinalIgnoreCase)) continue;

                        string texte = null;
                        MText mt = ent as MText;
                        if (mt != null) texte = mt.Text;
                        else
                        {
                            DBText dt = ent as DBText;
                            if (dt != null) texte = dt.TextString;
                            else
                            {
                                MLeader ml = ent as MLeader;
                                if (ml != null && ml.MText != null) texte = ml.MText.Text;
                            }
                        }
                        if (string.IsNullOrWhiteSpace(texte)) continue;

                        foreach (string ligne in ItvRules.Lignes(texte))
                        {
                            if (string.Equals(ItvRules.SansSeverite(ligne).Trim(),
                                              libelleAbsence,
                                              StringComparison.OrdinalIgnoreCase))
                            {
                                bilan.AbsencesRelevees++;
                                break;
                            }
                        }
                    }

                    // Rien n'est ecrit dans le dessin.
                    tr.Commit();

                    ed.WriteMessage("\n✓ " + LimiteProprieteRules.Bilan(bilan));

                    VerdictLimite v = LimiteProprieteRules.Juger(bilan.Rlp.Count);
                    string expl = LimiteProprieteRules.Explication(v);
                    if (expl != null) ed.WriteMessage("\n  " + expl);

                    string aval = LimiteProprieteRules.Aval(bilan);
                    if (aval != null) ed.WriteMessage("\n  ⚠ " + aval);

                    string rapprochement = LimiteProprieteRules.Rapprochement(bilan);
                    if (rapprochement != null)
                        ed.WriteMessage("\n  " + rapprochement);

                    ed.WriteMessage("\n  " + LimiteProprieteRules.TroisPointsControlables);
                    ed.WriteMessage("\n  "
                        + LimiteProprieteRules.LocaliserNestPasQualifier);
                    ed.WriteMessage("\n  " + LimiteProprieteRules.TamponEtModele);
                    ed.WriteMessage("\n  " + LimiteProprieteRules.CeQuiRendraitMesurable);
                    ed.WriteMessage("\n  " + LimiteProprieteRules.HorsControle);
                    ed.WriteMessage("\n  " + LimiteProprieteRules.PourquoiAucunDessin);
                    FilEauCommands.Avertit(ed, res);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }


        /// <summary>
        /// Demande le type du branchement. C'est une donnée du **dossier**, pas du plan, et
        /// elle commande la suite : les cinq questions du regard de limite (Q015 à Q019)
        /// ont pour parent `Q004=Oui`, le branchement **ouvert**.
        ///
        /// Aucun défaut n'est proposé. Le questionnaire T1, lui, en a un — `Q005=Oui`,
        /// branchement fermé — mais c'est le défaut d'un **formulaire à corriger**, pas un
        /// constat ; le prendre pour tel désactiverait la famille du RLP sans que personne
        /// ne l'ait dit.
        /// </summary>
        private static TypeBranchement DemandeTypeBranchement(Editor ed)
        {
            ed.WriteMessage("\nType du branchement -- donnee du DOSSIER (Art. 4.2.1 /"
                + " 4.2.2 / 4.2.3), exclusifs : le regard de limite ne se controle que sous"
                + " un branchement OUVERT.");

            PromptKeywordOptions pko = new PromptKeywordOptions(
                "\nBranchement [Ouvert/Ferme/Canalise] <non renseigne>: ");
            pko.Keywords.Add(RegardBranchementRules.MotCle(TypeBranchement.Ouvert));
            pko.Keywords.Add(RegardBranchementRules.MotCle(TypeBranchement.Ferme));
            pko.Keywords.Add(RegardBranchementRules.MotCle(TypeBranchement.Canalise));
            pko.AllowNone = true;

            PromptResult r = ed.GetKeywords(pko);
            if (r.Status != PromptStatus.OK) return TypeBranchement.Inconnu;
            return RegardBranchementRules.TypeDepuisMotCle(r.StringResult);
        }

        /// <summary>
        /// Demande le type du réseau **public**. Lui aussi hors du plan :
        /// `regles_conception.md` §7 écrit qu'il « dépend du territoire » et renvoie au
        /// règlement de l'EPT. C'est lui qui fixe le nombre de regards attendus — un en
        /// unitaire, deux en séparatif — et jusqu'où la séparativité est due.
        ///
        /// **Trois choix, et non deux.** L'invite n'offrait que l'unitaire et le
        /// séparatif : sur un plan de **T2**, qui pose « Réseau pseudo-séparatif ? » comme
        /// troisième question exclusive de son ARTICLE 5.1, l'opérateur devait **mal
        /// déclarer** le réseau ou le laisser non renseigné. Le troisième mot-clé est
        /// désormais là, et il n'apporte **aucun attendu** : voir
        /// <see cref="RegardBranchementRules.PourquoiPasDAttendu"/>.
        /// </summary>
        private static ReseauPublic DemandeReseauPublic(Editor ed)
        {
            ed.WriteMessage("\nReseau PUBLIC -- donnee du territoire (reglement de l'EPT) :"
                + " il fixe l'attendu, " + RegardBranchementRules.QuantiteUnitaire
                + " regard en unitaire et " + RegardBranchementRules.QuantiteSeparatif
                + " en separatif.");
            ed.WriteMessage("\n  PSeudo = pseudo-separatif, la 3e question de "
                + RegardBranchementRules.TerritoirePseudoSeparatif
                + " (ARTICLE 5.1) : « " + RegardBranchementRules.DefinitionPseudoSeparatif
                + " ». Le corpus n'y chiffre AUCUN attendu -- le compte sera dit, pas"
                + " juge.");

            PromptKeywordOptions pko = new PromptKeywordOptions(
                "\nReseau public [Unitaire/Separatif/PSeudo] <non renseigne>: ");
            pko.Keywords.Add(RegardBranchementRules.MotCle(ReseauPublic.Unitaire));
            pko.Keywords.Add(RegardBranchementRules.MotCle(ReseauPublic.Separatif));
            pko.Keywords.Add(
                RegardBranchementRules.MotCle(ReseauPublic.PseudoSeparatif));
            pko.AllowNone = true;

            PromptResult r = ed.GetKeywords(pko);
            if (r.Status != PromptStatus.OK) return ReseauPublic.Inconnu;
            return RegardBranchementRules.ReseauDepuisMotCle(r.StringResult);
        }

        /// <summary>
        /// Contrôle le **regard de branchement** — le même ouvrage que le regard de limite
        /// de propriété, sous le nom que le gabarit emploie : le bloc `BPE`. Ne dessine
        /// rien, voir <see cref="RegardBranchementRules.PourquoiAucunDessin"/>.
        ///
        /// Ce passage n'est pas un doublon de `COTATION LIMite` : il pose la précondition
        /// que LIMite ne posait pas (`Q004=Oui`), **corrige** l'unicité que LIMite
        /// affirmait, et ajoute le contrôle qui se calcule vraiment depuis le plan — la
        /// **séparativité au regard**, lue dans la nature de chaque canal qui y arrive.
        /// </summary>
        private static void CoterBpe(Document doc, Database db, Editor ed)
        {
            // Les quatre noms d'abord : c'est ce qui justifie de ne pas reecrire la
            // reconnaissance.
            ed.WriteMessage("\n" + RegardBranchementRules.QuatreNomsUnOuvrage);

            TypeBranchement type = DemandeTypeBranchement(ed);
            ReseauPublic reseau = DemandeReseauPublic(ed);

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    BilanRegardBranchement bilan = new BilanRegardBranchement();
                    bilan.Ouvrages = res.Reperes.Count;

                    // Les regards de branchement : reconnaissance DELEGUEE a LIMite, qui
                    // delegue a COUPE. Les deux voies -- repere et nom de bloc -- sont
                    // essayees, pour la raison dite dans LimiteProprieteRules.EstLimite.
                    foreach (string repere in res.Reperes)
                    {
                        string nomBloc = null;
                        ObjectId id;
                        if (res.Symboles.TryGetValue(repere, out id))
                        {
                            BlockReference bref = tr.GetObject(id, OpenMode.ForRead)
                                as BlockReference;
                            if (bref != null) nomBloc = ReseauLecture.NomBloc(tr, bref);
                        }
                        if (LimiteProprieteRules.EstLimite(repere, nomBloc))
                            bilan.Bpe.Add(repere);
                    }

                    // Les canaux qui ARRIVENT a un regard de branchement, avec leur nature
                    // et leur diametre. C'est la que le controle devient calculable : la
                    // nature est dans les XData de la polyligne.
                    Dictionary<string, List<PipeType>> naturesParRegard =
                        new Dictionary<string, List<PipeType>>(
                            StringComparer.OrdinalIgnoreCase);
                    foreach (string b in bilan.Bpe)
                        naturesParRegard[b] = new List<PipeType>();

                    for (int i = 0; i < res.Canaux.Count; i++)
                    {
                        CanalFilEau c = res.Canaux[i];
                        string cible = null;
                        if (naturesParRegard.ContainsKey(c.AvalId ?? string.Empty))
                            cible = c.AvalId;
                        else if (naturesParRegard.ContainsKey(c.AmontId ?? string.Empty))
                            cible = c.AmontId;
                        if (cible == null) continue;

                        PipeType t = PipeType.EauxUsees;
                        double diam = double.NaN;
                        bool lue = false;
                        if (i < res.CanauxIds.Count)
                        {
                            Entity ent = tr.GetObject(res.CanauxIds[i], OpenMode.ForRead)
                                as Entity;
                            string mat; Situation sit;
                            double d;
                            if (ent != null
                                && PipeCommands.LireXData(ent, out t, out d, out mat,
                                                          out sit))
                            {
                                lue = true;
                                diam = d > 0 ? d : double.NaN;
                            }
                        }
                        // A defaut de XData, le diametre amont du reseau reste lisible ;
                        // la nature, non -- et elle n'est donc pas devinee.
                        if (double.IsNaN(diam) && c.DiamAmont > 0) diam = c.DiamAmont;

                        if (lue) naturesParRegard[cible].Add(t);
                        else bilan.CanauxSansNature++;

                        bilan.Canaux.Add(new CanalDuBranchement
                        {
                            Repere = cible,
                            Nature = t,
                            DiametreMm = diam,
                            NatureLue = lue
                        });
                    }

                    // Le melange EU/EP, regard par regard.
                    foreach (string b in bilan.Bpe)
                    {
                        if (RegardBranchementRules.Separativite(naturesParRegard[b])
                            == VerdictSeparativite.Melange)
                            bilan.Melanges.Add(b);
                    }

                    // La dimension du premier regard de branchement lisible : c'est ce qui
                    // ouvre le prix de fourniture.
                    foreach (string b in bilan.Bpe)
                    {
                        double aCm, bCm; bool duSymbole;
                        if (!DimensionOuvrage(tr, res, b, out aCm, out bCm, out duSymbole))
                            continue;
                        bilan.CoteCm = aCm;
                        break;
                    }

                    // Rien n'est ecrit dans le dessin.
                    tr.Commit();

                    ed.WriteMessage("\n✓ " + RegardBranchementRules.Bilan(bilan));

                    // 1. La precondition.
                    ed.WriteMessage("\n  " + RegardBranchementRules.LaPreconditionOubliee);
                    ed.WriteMessage("\n  " + RegardBranchementRules.NomType(type)
                        + (RegardBranchementRules.ArticleDuType(type) != null
                            ? " (" + RegardBranchementRules.ArticleDuType(type) + ")" : ""));
                    string place = RegardBranchementRules.ALaPlace(type);
                    if (place != null) ed.WriteMessage("\n  ⚠ " + place);

                    // 2. Le compte, face a l'attendu du reseau public.
                    VerdictQuantite vq = RegardBranchementRules.JugerQuantite(
                        bilan.Bpe.Count, reseau);
                    ed.WriteMessage("\n  " + RegardBranchementRules.NomReseau(reseau)
                        + " : " + RegardBranchementRules.NomVerdictQuantite(vq));
                    string eq = RegardBranchementRules.ExplicationQuantite(vq, reseau);
                    if (eq != null) ed.WriteMessage("\n      " + eq);
                    if (vq == VerdictQuantite.Absent
                        && RegardBranchementRules.FamilleRlpActive(type))
                    {
                        string lib = DefautRules.LibelleDe("AbsenceRegard");
                        if (lib != null)
                            ed.WriteMessage("\n      ⚠ Le libelle du vocabulaire a poser"
                                + " avec DEFAUT : « " + lib + " ».");
                    }
                    ed.WriteMessage("\n  " + RegardBranchementRules.UniciteCorrigee);
                    ed.WriteMessage("\n  "
                        + RegardBranchementRules.OuSArreteLaSeparativite);
                    ed.WriteMessage("\n  " + RegardBranchementRules.TensionQ038);

                    // 3. La separativite au regard -- le controle vraiment nouveau.
                    if (bilan.Melanges.Count > 0)
                    {
                        foreach (string b in bilan.Melanges)
                        {
                            ed.WriteMessage("\n  ⚠ " + b + " : "
                                + RegardBranchementRules.ExplicationMelange(
                                    VerdictSeparativite.Melange, reseau));
                        }
                    }
                    else if (bilan.Bpe.Count > 0)
                    {
                        string jusqua = RegardBranchementRules.SeparativiteJusquA(reseau);
                        ed.WriteMessage("\n  Aucun melange EU/EP a un regard de"
                            + " branchement"
                            + (jusqua != null ? ", separativite due " + jusqua : "")
                            + ". Une absence de melange LU n'est pas une preuve : "
                            + bilan.CanauxSansNature.ToString(
                                System.Globalization.CultureInfo.InvariantCulture)
                            + " canal(aux) sans nature lisible.");
                    }

                    // 4. Les diametres -- mais SEULEMENT si Q009/Q010 sont actives.
                    // Leur parent est Q001=Oui, reseau separatif : corrige par
                    // COTATION EQUipement, qui a trouve la precondition manquante.
                    string pourquoiPas = RegardBranchementRules.PourquoiPasDeDiametre(
                        reseau);
                    if (pourquoiPas != null)
                    {
                        ed.WriteMessage("\n  " + pourquoiPas);
                    }
                    else
                    {
                        int ecarts = 0;
                        foreach (CanalDuBranchement c in bilan.Canaux)
                        {
                            string l = RegardBranchementRules.LibelleSousLeMini(c);
                            if (l == null) continue;
                            ecarts++;
                            ed.WriteMessage("\n  ⚠ " + l + " (Q00"
                                + (c.Nature == PipeType.EauxUsees ? "9" : "10")
                                + ", Art. 4.1)");
                        }
                        if (ecarts > 0)
                            ed.WriteMessage("\n  "
                                + RegardBranchementRules.DesaccordDiametreEp);
                        // Ces seuils sont ceux de T1, et ce mode cite son article. Huit
                        // territoires en ecrivent cinq valeurs differentes.
                        ed.WriteMessage("\n  Seuils de T1 (Art. 4.1). "
                            + DiametreTerritoireRules.NbQuiPosent
                            + " territoires posent ce constat et "
                            + DiametreTerritoireRules.QuiEcriventUnDiametre().Length
                            + " ecrivent un diametre, en "
                            + DiametreTerritoireRules.ValeursDistinctes().Length
                            + " valeurs distinctes : COTATION MINi juge au seuil du"
                            + " territoire.");
                    }

                    // 5. Le prix, et ce qui n'est pas tarife.
                    double fourniture = RegardBranchementRules.FournitureEuro(bilan.CoteCm);
                    if (!double.IsNaN(fourniture))
                    {
                        double devis = RegardBranchementRules.PrixDevisEuro(fourniture);
                        ed.WriteMessage("\n  Fourniture d'un regard de "
                            + bilan.CoteCm.ToString("0.##",
                                System.Globalization.CultureInfo.InvariantCulture)
                            + " cm de cote, tampon a sceller compris : "
                            + fourniture.ToString("0.##",
                                System.Globalization.CultureInfo.InvariantCulture)
                            + " EUR de revient, soit "
                            + devis.ToString("0",
                                System.Globalization.CultureInfo.InvariantCulture)
                            + " EUR au devis.");
                        ed.WriteMessage("\n      "
                            + RegardBranchementRules.ChaineDeFourniture());
                    }
                    else if (!double.IsNaN(bilan.CoteCm))
                    {
                        ed.WriteMessage("\n  ⚠ Un regard de "
                            + bilan.CoteCm.ToString("0.##",
                                System.Globalization.CultureInfo.InvariantCulture)
                            + " cm de cote n'a PAS de prix aux sources, et rien n'est"
                            + " interpole.");
                    }
                    ed.WriteMessage("\n  " + RegardBranchementRules.ReferenceDePrixCassee);
                    ed.WriteMessage("\n  " + RegardBranchementRules.CinqTaillesSansPrix);
                    ed.WriteMessage("\n  "
                        + RegardBranchementRules.TamponHermetiqueNonTarife);

                    ed.WriteMessage("\n  " + RegardBranchementRules.HorsControle);
                    ed.WriteMessage("\n  " + RegardBranchementRules.PourquoiAucunDessin);
                    FilEauCommands.Avertit(ed, res);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }


        /// <summary>
        /// Demande la tolérance de rapprochement, en mètres. **Aucun défaut n'est proposé**,
        /// et c'est le point : « en pied de » n'est pas une distance, et le corpus n'en
        /// donne aucune. Un refus ou un zéro rend NaN, et aucune absence n'est alors
        /// déclarée — seules les distances sont rapportées.
        /// </summary>
        private static double DemandeToleranceM(Editor ed)
        {
            ed.WriteMessage("\n" + TeVisiteRules.EnPiedDeNestPasUneDistance);

            PromptDoubleOptions pdo = new PromptDoubleOptions(
                "\nTolerance de rapprochement (m) <aucune>: ");
            pdo.AllowNone = true;
            pdo.AllowNegative = false;
            pdo.AllowZero = true;

            PromptDoubleResult r = ed.GetDouble(pdo);
            if (r.Status != PromptStatus.OK) return double.NaN;
            return r.Value > 0 ? r.Value : double.NaN;
        }

        /// <summary>
        /// Contrôle le **té de visite** : la pièce que le référentiel attend au pied de
        /// chaque descente. Ne dessine rien, voir
        /// <see cref="TeVisiteRules.PourquoiAucunDessin"/>.
        ///
        /// Le refus vient de la source : `regles_conception.md` range la **forme** et la
        /// **garde d'eau** du té dans sa liste « ne pas combler en inventant ». Ce qui reste
        /// se contrôle — et c'est une **dichotomie** : un té au pied d'une colonne EU/EV, un
        /// **siphon de parcours** au pied d'une descente EP.
        /// </summary>
        private static void CoterTe(Document doc, Database db, Editor ed)
        {
            // Le refus d'abord, et il est cite mot pour mot.
            ed.WriteMessage("\n⚠ " + TeVisiteRules.LaSourceInterditDeDeviner);
            ed.WriteMessage("\n  " + TeVisiteRules.DeuxPiecesDeuxNatures);

            double tolerance = DemandeToleranceM(ed);

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    BilanTe bilan = new BilanTe();
                    bilan.ToleranceM = tolerance;

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId,
                                                             OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);

                    // Les etiquettes de colonne, pour y lire la nature : la colonne ne
                    // porte AUCUNE XData, et son effluent n'est que dans son texte.
                    List<Point3d> posTextes = new List<Point3d>();
                    List<string> textes = new List<string>();

                    List<BlockReference> descentes = new List<BlockReference>();
                    string libelleFuyard = DefautRules.LibelleDe(
                        TeVisiteRules.MotCleFuyard);

                    foreach (ObjectId id in btr)
                    {
                        Entity ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                        if (ent == null) continue;

                        BlockReference bref = ent as BlockReference;
                        if (bref != null)
                        {
                            string nom = ReseauLecture.NomBloc(tr, bref);
                            if (TeVisiteRules.EstDescente(nom))
                            {
                                descentes.Add(bref);
                                continue;
                            }
                            bool estTe = TeVisiteRules.EstTe(nom);
                            bool estSiphon = TeVisiteRules.EstSiphonDeParcours(nom);
                            if (!estTe && !estSiphon) continue;

                            Piece p = new Piece();
                            p.NomBloc = nom;
                            p.X = bref.Position.X;
                            p.Y = bref.Position.Y;
                            p.EstTe = estTe;
                            p.EstSiphon = estSiphon;
                            // La nature du TE se lit sur son calque -- pas celle du
                            // siphon, qui est sur le calque des ouvrages.
                            PipeType nat;
                            if (TeVisiteRules.NatureDuCalque(bref.Layer, out nat))
                            {
                                p.Nature = nat;
                                p.NatureLue = true;
                            }
                            bilan.Pieces.Add(p);
                            continue;
                        }

                        // Les textes : etiquettes de colonne, et observations de defaut.
                        string texte = null;
                        Point3d pos = Point3d.Origin;
                        MText mt = ent as MText;
                        if (mt != null) { texte = mt.Text; pos = mt.Location; }
                        else
                        {
                            DBText dt = ent as DBText;
                            if (dt != null) { texte = dt.TextString; pos = dt.Position; }
                            else
                            {
                                MLeader ml = ent as MLeader;
                                if (ml != null && ml.MText != null)
                                {
                                    texte = ml.MText.Text;
                                    pos = ml.MText.Location;
                                }
                            }
                        }
                        if (string.IsNullOrWhiteSpace(texte)) continue;

                        // Les « te de visite fuyard » du vocabulaire controle.
                        if (libelleFuyard != null
                            && string.Equals(ent.Layer, CalquesArod.Observations,
                                             StringComparison.OrdinalIgnoreCase))
                        {
                            foreach (string ligne in ItvRules.Lignes(texte))
                            {
                                if (string.Equals(ItvRules.SansSeverite(ligne).Trim(),
                                                  libelleFuyard,
                                                  StringComparison.OrdinalIgnoreCase))
                                {
                                    bilan.FuyardsReleves++;
                                    break;
                                }
                            }
                            continue;
                        }

                        posTextes.Add(pos);
                        textes.Add(texte);
                    }

                    // Chaque descente, avec sa nature : du BLOC pour un dauphin, du TEXTE
                    // de l'etiquette la plus proche sinon. Rien n'est devine.
                    foreach (BlockReference bref in descentes)
                    {
                        string nom = ReseauLecture.NomBloc(tr, bref);
                        Descente d = new Descente();
                        d.NomBloc = nom;
                        d.X = bref.Position.X;
                        d.Y = bref.Position.Y;

                        if (TeVisiteRules.EstDauphin(nom))
                        {
                            d.Nature = PipeType.EauxPluviales;
                            d.NatureLue = true;
                            d.OrigineNature = "bloc";
                        }
                        else
                        {
                            int meilleur = -1;
                            double meilleure = double.MaxValue;
                            for (int i = 0; i < textes.Count; i++)
                            {
                                PipeType nat;
                                if (!TeVisiteRules.NatureDeLEtiquette(textes[i], out nat))
                                    continue;
                                double dist = TeVisiteRules.Distance(
                                    d.X, d.Y, posTextes[i].X, posTextes[i].Y);
                                if (dist >= meilleure) continue;
                                meilleure = dist;
                                meilleur = i;
                            }
                            if (meilleur >= 0)
                            {
                                PipeType nat;
                                TeVisiteRules.NatureDeLEtiquette(textes[meilleur],
                                                                 out nat);
                                d.Nature = nat;
                                d.NatureLue = true;
                                d.OrigineNature = "etiquette";
                            }
                        }
                        bilan.Descentes.Add(d);
                    }

                    foreach (Descente d in bilan.Descentes)
                    {
                        bilan.Appariements.Add(
                            TeVisiteRules.Apparier(d, bilan.Pieces, tolerance));
                    }

                    // Rien n'est ecrit dans le dessin.
                    tr.Commit();

                    ed.WriteMessage("\n✓ " + TeVisiteRules.Bilan(bilan));
                    if (double.IsNaN(tolerance))
                        ed.WriteMessage("\n  Aucune tolerance donnee : les distances sont"
                            + " dites, aucune absence n'est declaree sur la distance.");
                    else
                        ed.WriteMessage("\n  Tolerance retenue : "
                            + tolerance.ToString("0.###",
                                System.Globalization.CultureInfo.InvariantCulture)
                            + " m -- saisie de l'operateur, non prescrite.");

                    // Pied par pied.
                    foreach (Appariement a in bilan.Appariements)
                    {
                        string l = TeVisiteRules.Libelle(a);
                        if (l == null) continue;
                        string marque = a.Verdict == VerdictPied.Trouvee ? "  " : "  ⚠ ";
                        ed.WriteMessage("\n" + marque + l);
                        if (a.Descente != null && a.Descente.NatureLue
                            && a.Descente.OrigineNature != null)
                            ed.WriteMessage("\n      nature lue sur le "
                                + a.Descente.OrigineNature + ", piece attendue : "
                                + TeVisiteRules.NomPiece(a.Attendue));
                    }

                    Dictionary<VerdictPied, int> comptes = TeVisiteRules.Comptes(bilan);
                    foreach (VerdictPied v in Enum.GetValues(typeof(VerdictPied)))
                    {
                        int n;
                        if (!comptes.TryGetValue(v, out n) || n == 0) continue;
                        ed.WriteMessage("\n  " + n + " "
                            + TeVisiteRules.NomVerdict(v));
                    }

                    if (comptes[VerdictPied.MauvaiseFamille] > 0)
                        ed.WriteMessage("\n  "
                            + TeVisiteRules.MauvaiseFamilleNestPasFaute);

                    // L'etancheite, sur ses deux registres.
                    if (bilan.FuyardsReleves > 0 && libelleFuyard != null)
                        ed.WriteMessage("\n  ⚠ " + bilan.FuyardsReleves
                            + " observation(s) « " + libelleFuyard + " » relevee(s).");
                    ed.WriteMessage("\n  " + TeVisiteRules.DeuxRegistresDEtancheite);

                    ed.WriteMessage("\n  " + TeVisiteRules.LeDefautEstOui);
                    ed.WriteMessage("\n  " + TeVisiteRules.Q035SansParent);
                    ed.WriteMessage("\n  " + TeVisiteRules.AsymetrieDeLecture);
                    ed.WriteMessage("\n  " + TeVisiteRules.SiphonSansCommande);
                    ed.WriteMessage("\n  " + TeVisiteRules.TroisFontesUnSeulCode);
                    ed.WriteMessage("\n  "
                        + TeVisiteRules.CellulesVidesEtPlausibilite);
                    ed.WriteMessage("\n  " + TeVisiteRules.HorsControle);
                    ed.WriteMessage("\n  " + TeVisiteRules.PourquoiAucunDessin);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }


        /// <summary>
        /// Demande la surface de toiture raccordée, pour le Tableau 3. **Aucun défaut** :
        /// elle n'est pas sur le plan d'assainissement, et un défaut passerait pour un
        /// relevé. Un refus ou un zéro rend NaN, et le débit n'est alors pas annoncé.
        /// </summary>
        private static double DemandeSurfaceToitureM2(Editor ed)
        {
            ed.WriteMessage("\nSurface de toiture raccordee (m2) -- hors du plan"
                + " d'assainissement. Donnee, elle ouvre le Tableau 3 du DTU 60.11 P3 :"
                + " Q = " + SiphonParcoursRules.IntensiteMetropoleLsM2.ToString("0.###",
                    System.Globalization.CultureInfo.InvariantCulture)
                + " x S en metropole.");

            PromptDoubleOptions pdo = new PromptDoubleOptions(
                "\nSurface de toiture (m2) <non renseignee>: ");
            pdo.AllowNone = true;
            pdo.AllowNegative = false;
            pdo.AllowZero = true;

            PromptDoubleResult r = ed.GetDouble(pdo);
            if (r.Status != PromptStatus.OK) return double.NaN;
            return r.Value > 0 ? r.Value : double.NaN;
        }

        /// <summary>
        /// Contrôle le **siphon de parcours** : la pièce que le §6.1 attend au pied de
        /// chaque descente EP. Ne dessine rien, voir
        /// <see cref="SiphonParcoursRules.PourquoiAucunDessin"/>.
        ///
        /// C'est la **moitié EP** de la dichotomie de `COTATION TE`, et le rapprochement
        /// géométrique n'est pas réécrit : il est délégué à <see cref="TeVisiteRules"/>.
        /// Ce qui s'ajoute vient du DTU 60.11 P3 — la **non-réduction** du diamètre au
        /// pied, et le **débit admissible** là où le plan écrit un diamètre intérieur.
        /// </summary>
        private static void CoterSiphon(Document doc, Database db, Editor ed)
        {
            // Le refus d'abord, et il est circulaire.
            ed.WriteMessage("\n⚠ " + SiphonParcoursRules.LaCircularite);
            ed.WriteMessage("\n  " + SiphonParcoursRules.CeQueLeDtuCouvre);

            double tolerance = DemandeToleranceM(ed);
            double surfaceM2 = DemandeSurfaceToitureM2(ed);

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    BilanSiphon bilan = new BilanSiphon();
                    bilan.ToleranceM = tolerance;

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId,
                                                             OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);

                    List<Point3d> posTextes = new List<Point3d>();
                    List<string> textes = new List<string>();
                    List<BlockReference> descentes = new List<BlockReference>();

                    // Les canalisations EP, pour le diametre a l'aval du pied.
                    List<Point3d> posCanaux = new List<Point3d>();
                    List<double> diamCanaux = new List<double>();

                    foreach (ObjectId id in btr)
                    {
                        Entity ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                        if (ent == null) continue;

                        BlockReference bref = ent as BlockReference;
                        if (bref != null)
                        {
                            string nom = ReseauLecture.NomBloc(tr, bref);
                            if (TeVisiteRules.EstDescente(nom))
                            {
                                descentes.Add(bref);
                                continue;
                            }
                            if (!TeVisiteRules.EstSiphonDeParcours(nom)) continue;

                            Piece p = new Piece();
                            p.NomBloc = nom;
                            p.X = bref.Position.X;
                            p.Y = bref.Position.Y;
                            p.EstTe = TeVisiteRules.EstTe(nom);
                            p.EstSiphon = true;
                            bilan.Siphons.Add(p);
                            continue;
                        }

                        Polyline pl = ent as Polyline;
                        if (pl != null)
                        {
                            PipeType t; double diam; string mat; Situation sit;
                            if (!PipeCommands.LireXData(pl, out t, out diam, out mat,
                                                        out sit)) continue;
                            if (t != PipeType.EauxPluviales || diam <= 0) continue;
                            // Les deux bouts : le pied d'une descente tombe sur l'un ou
                            // l'autre.
                            posCanaux.Add(pl.StartPoint);
                            diamCanaux.Add(diam);
                            posCanaux.Add(pl.EndPoint);
                            diamCanaux.Add(diam);
                            continue;
                        }

                        string texte = null;
                        Point3d pos = Point3d.Origin;
                        MText mt = ent as MText;
                        if (mt != null) { texte = mt.Text; pos = mt.Location; }
                        else
                        {
                            DBText dt = ent as DBText;
                            if (dt != null) { texte = dt.TextString; pos = dt.Position; }
                            else
                            {
                                MLeader ml = ent as MLeader;
                                if (ml != null && ml.MText != null)
                                {
                                    texte = ml.MText.Text;
                                    pos = ml.MText.Location;
                                }
                            }
                        }
                        if (string.IsNullOrWhiteSpace(texte)) continue;
                        if (string.Equals(ent.Layer, CalquesArod.Observations,
                                          StringComparison.OrdinalIgnoreCase)) continue;
                        posTextes.Add(pos);
                        textes.Add(texte);
                    }

                    // Les descentes EP, et elles seules : le S6.1 ne prescrit le siphon
                    // qu'au pied d'une descente EP.
                    foreach (BlockReference bref in descentes)
                    {
                        string nom = ReseauLecture.NomBloc(tr, bref);
                        Descente d = new Descente();
                        d.NomBloc = nom;
                        d.X = bref.Position.X;
                        d.Y = bref.Position.Y;

                        string etiquette = null;
                        if (TeVisiteRules.EstDauphin(nom))
                        {
                            d.Nature = PipeType.EauxPluviales;
                            d.NatureLue = true;
                            d.OrigineNature = "bloc";
                        }

                        // L'etiquette la plus proche, pour la nature quand le bloc ne la
                        // dit pas, et pour le materiau et le diametre dans tous les cas.
                        int meilleur = -1;
                        double meilleure = double.MaxValue;
                        for (int i = 0; i < textes.Count; i++)
                        {
                            double dist = TeVisiteRules.Distance(
                                d.X, d.Y, posTextes[i].X, posTextes[i].Y);
                            if (dist >= meilleure) continue;
                            meilleure = dist;
                            meilleur = i;
                        }
                        if (meilleur >= 0) etiquette = textes[meilleur];

                        if (!d.NatureLue && etiquette != null)
                        {
                            PipeType nat;
                            if (TeVisiteRules.NatureDeLEtiquette(etiquette, out nat))
                            {
                                d.Nature = nat;
                                d.NatureLue = true;
                                d.OrigineNature = "etiquette";
                            }
                        }

                        if (!d.NatureLue) { bilan.DescentesSansNature++; continue; }
                        if (d.Nature != PipeType.EauxPluviales) continue;

                        bilan.DescentesEp.Add(d);
                        bilan.Appariements.Add(
                            TeVisiteRules.Apparier(d, bilan.Siphons, tolerance));

                        // La non-reduction au pied : le diametre de la descente contre
                        // celui de la canalisation EP la plus proche de son pied.
                        string code; double diamDescente;
                        if (etiquette == null
                            || !SiphonParcoursRules.MateriauEtDiametre(
                                   etiquette, out code, out diamDescente))
                            continue;

                        int plusProche = -1;
                        double meilleurePl = double.MaxValue;
                        for (int i = 0; i < posCanaux.Count; i++)
                        {
                            double dist = TeVisiteRules.Distance(
                                d.X, d.Y, posCanaux[i].X, posCanaux[i].Y);
                            if (dist >= meilleurePl) continue;
                            meilleurePl = dist;
                            plusProche = i;
                        }
                        if (plusProche < 0) continue;

                        string lib = SiphonParcoursRules.LibelleReduction(
                            d.NomBloc, diamDescente, diamCanaux[plusProche]);
                        if (lib != null) bilan.Reductions.Add(lib);
                    }

                    // Rien n'est ecrit dans le dessin.
                    tr.Commit();

                    ed.WriteMessage("\n✓ " + SiphonParcoursRules.Bilan(bilan));
                    if (double.IsNaN(tolerance))
                        ed.WriteMessage("\n  Aucune tolerance donnee : les distances sont"
                            + " dites, aucune absence n'est declaree sur la distance.");

                    foreach (Appariement a in bilan.Appariements)
                    {
                        string l = TeVisiteRules.Libelle(a);
                        if (l == null) continue;
                        ed.WriteMessage("\n"
                            + (a.Verdict == VerdictPied.Trouvee ? "  " : "  ⚠ ") + l);
                    }

                    if (bilan.Reductions.Count > 0)
                    {
                        ed.WriteMessage("\n  ⚠ "
                            + SiphonParcoursRules.NomVerdict(VerdictFil.Reduction)
                            + " (DTU 60.11 P3 S4.2 et S5.7) :");
                        foreach (string l in bilan.Reductions)
                            ed.WriteMessage("\n      " + l);
                    }
                    else if (bilan.DescentesEp.Count > 0)
                    {
                        ed.WriteMessage("\n  "
                            + SiphonParcoursRules.NomVerdict(VerdictFil.Conforme)
                            + " sur les pieds lisibles.");
                    }

                    // Le Tableau 3, si la surface a ete donnee.
                    double debit = SiphonParcoursRules.DebitPluvialLs(surfaceM2);
                    if (!double.IsNaN(debit))
                    {
                        double requis = SiphonParcoursRules.DiRequisMm(debit);
                        ed.WriteMessage("\n  "
                            + surfaceM2.ToString("0.##",
                                System.Globalization.CultureInfo.InvariantCulture)
                            + " m2 de toiture -> "
                            + debit.ToString("0.##",
                                System.Globalization.CultureInfo.InvariantCulture)
                            + " l/s en metropole.");
                        if (double.IsNaN(requis))
                            ed.WriteMessage("\n      ⚠ Ce debit DEPASSE le Tableau 3, qui"
                                + " s'arrete au di 300 mm. Rien n'est extrapole.");
                        else
                            ed.WriteMessage("\n      Le Tableau 3 demande un di d'au moins "
                                + requis.ToString("0",
                                    System.Globalization.CultureInfo.InvariantCulture)
                                + " mm (remplissage "
                                + SiphonParcoursRules.RemplissageTableau3.ToString("0.00",
                                    System.Globalization.CultureInfo.InvariantCulture)
                                + ").");
                        ed.WriteMessage("\n      " + SiphonParcoursRules.DnOuDi);
                    }

                    ed.WriteMessage("\n  "
                        + SiphonParcoursRules.UnSeulBlocALaBibliotheque);
                    ed.WriteMessage("\n  "
                        + SiphonParcoursRules.PasDeRepereALaBibliotheque);
                    ed.WriteMessage("\n  "
                        + SiphonParcoursRules.AucuneQuestionCanonique);
                    ed.WriteMessage("\n  "
                        + SiphonParcoursRules.LePosteNeChiffrePasLeSiphon);
                    ed.WriteMessage("\n  " + SiphonParcoursRules.LeTarifEtSesVides);
                    ed.WriteMessage("\n  "
                        + SiphonParcoursRules.TroisSiphonsMaisPasCeluiLa);
                    ed.WriteMessage("\n  " + SiphonParcoursRules.HorsControle);
                    ed.WriteMessage("\n  " + SiphonParcoursRules.PourquoiAucunDessin);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }


        /// <summary>
        /// Demande le rayon de rattachement d'une canalisation à un ouvrage de sol, en
        /// mètres. **Aucun défaut** : comme pour `COTATION TE`, le corpus ne donne aucune
        /// distance. Un refus ou un zéro rend NaN, et seules les canalisations dont un
        /// bout tombe exactement sur l'ouvrage sont alors retenues.
        /// </summary>
        private static double DemandeRayonM(Editor ed)
        {
            ed.WriteMessage("\nRayon de rattachement d'une canalisation a un ouvrage de"
                + " sol (m) -- saisie de l'operateur, aucune distance n'etant donnee par"
                + " le corpus. Sans rayon, seul un bout EXACTEMENT sur l'ouvrage compte.");

            PromptDoubleOptions pdo = new PromptDoubleOptions(
                "\nRayon (m) <aucun>: ");
            pdo.AllowNone = true;
            pdo.AllowNegative = false;
            pdo.AllowZero = true;

            PromptDoubleResult r = ed.GetDouble(pdo);
            if (r.Status != PromptStatus.OK) return double.NaN;
            return r.Value > 0 ? r.Value : double.NaN;
        }

        /// <summary>
        /// Contrôle le **siphon de sol** — et la **grille avaloir**, que l'article VGP met
        /// sous le même titre. Ne dessine rien, voir
        /// <see cref="SiphonSolRules.PourquoiAucunDessin"/>.
        ///
        /// Le point de départ est un silence : `regles_conception.md` §6.1 nomme **trois**
        /// ouvrages prescrits et le siphon de sol n'y est pas. Tout ce qui s'applique vient
        /// des **règlements de territoire**, et sur les cinq questions qu'ils posent,
        /// **deux** se calculent depuis le plan : la **nature du raccordement** et le
        /// **raccordement multiple**.
        /// </summary>
        private static void CoterSol(Document doc, Database db, Editor ed)
        {
            // Le silence d'abord : c'est lui qui cadre tout le reste.
            ed.WriteMessage("\n⚠ " + SiphonSolRules.AucunePrescriptionDeLaMaison);
            ed.WriteMessage("\n  " + SiphonSolRules.CinqQuestionsTroisConstats);

            double rayon = DemandeRayonM(ed);

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    BilanSiphonSol bilan = new BilanSiphonSol();
                    bilan.RayonM = rayon;

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId,
                                                             OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);

                    // Les bouts de canalisation, avec leur nature : c'est ce qui permet de
                    // dire sur quel reseau un ouvrage de sol est raccorde.
                    List<Point3d> bouts = new List<Point3d>();
                    List<PipeType> naturesBouts = new List<PipeType>();

                    foreach (ObjectId id in btr)
                    {
                        Entity ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                        if (ent == null) continue;

                        BlockReference bref = ent as BlockReference;
                        if (bref != null)
                        {
                            string nom = ReseauLecture.NomBloc(tr, bref);
                            if (!SiphonSolRules.EstOuvrageDeSol(nom)) continue;

                            OuvrageDeSol o = new OuvrageDeSol();
                            o.NomBloc = nom;
                            o.X = bref.Position.X;
                            o.Y = bref.Position.Y;
                            o.EstSiphonDeSol = SiphonSolRules.EstSiphonDeSol(nom);
                            o.EstGrille = SiphonSolRules.EstGrille(nom);
                            o.Repere = ReseauLecture.LireAttribut(tr, bref,
                                RegardConfig.TagNom);
                            bilan.Ouvrages.Add(o);
                            continue;
                        }

                        Polyline pl = ent as Polyline;
                        if (pl == null) continue;
                        PipeType t; double diam; string mat; Situation sit;
                        if (!PipeCommands.LireXData(pl, out t, out diam, out mat,
                                                    out sit)) continue;
                        bouts.Add(pl.StartPoint); naturesBouts.Add(t);
                        bouts.Add(pl.EndPoint); naturesBouts.Add(t);
                    }

                    // Les canalisations rattachees a chaque ouvrage de sol.
                    double seuil = double.IsNaN(rayon) ? 1e-6 : rayon;
                    foreach (OuvrageDeSol o in bilan.Ouvrages)
                    {
                        for (int i = 0; i < bouts.Count; i++)
                        {
                            double d = TeVisiteRules.Distance(
                                o.X, o.Y, bouts[i].X, bouts[i].Y);
                            if (double.IsNaN(d) || d > seuil + 1e-9) continue;
                            o.Natures.Add(naturesBouts[i]);
                        }
                    }

                    // Rien n'est ecrit dans le dessin.
                    tr.Commit();

                    ed.WriteMessage("\n✓ " + SiphonSolRules.Bilan(bilan));
                    if (double.IsNaN(rayon))
                        ed.WriteMessage("\n  Aucun rayon donne : seuls les bouts de"
                            + " canalisation EXACTEMENT sur l'ouvrage ont ete retenus.");

                    // Ouvrage par ouvrage, les deux questions calculables.
                    foreach (OuvrageDeSol o in bilan.Ouvrages)
                    {
                        string l = SiphonSolRules.Libelle(o);
                        if (l == null) continue;
                        VerdictRaccordement vr =
                            SiphonSolRules.Raccordement(o.Natures);
                        VerdictMultiple vm =
                            SiphonSolRules.JugerMultiple(o.Natures.Count);
                        bool rien = vr == VerdictRaccordement.EauxUsees
                                 && vm == VerdictMultiple.Unique;
                        ed.WriteMessage("\n" + (rien ? "  " : "  ⚠ ") + l);

                        string lr = SiphonSolRules.LectureRaccordement(vr);
                        if (lr != null) ed.WriteMessage("\n      " + lr);
                        string lm = SiphonSolRules.LectureMultiple(vm, o.Natures.Count);
                        if (lm != null) ed.WriteMessage("\n      " + lm);
                    }

                    // Les articles, territoire par territoire : c'est ce que le redacteur
                    // reprend.
                    ed.WriteMessage("\n  ── le raccordement au reseau EU, par territoire ──");
                    foreach (string e in SiphonSolRules.TerritoiresRaccordementEu)
                        ed.WriteMessage("\n      " + e);
                    ed.WriteMessage("\n  "
                        + SiphonSolRules.InterieurNonDistingue);
                    ed.WriteMessage("\n  " + SiphonSolRules.UnArticleDeuxBlocs);

                    ed.WriteMessage("\n  ── le raccordement multiple, par territoire ──");
                    foreach (string e in
                             SiphonSolRules.TerritoiresRaccordementMultiple)
                        ed.WriteMessage("\n      " + e);

                    ed.WriteMessage("\n  ── le sous-sol et l'anti-refoulement, par"
                        + " territoire ──");
                    foreach (string e in SiphonSolRules.TerritoiresSousSol)
                        ed.WriteMessage("\n      " + e);
                    ed.WriteMessage("\n  ⚠ "
                        + SiphonSolRules.ProfondeurNestPasAltitude);
                    ed.WriteMessage("\n  " + SiphonSolRules.LeRemedeEstChiffre);

                    // Le prix, pour le poste du bordereau.
                    double revient = SiphonSolRules.AvecClapetEuro(
                        SiphonSolRules.PanierBasEuro);
                    ed.WriteMessage("\n      Un « siphon de sol equipe de clapet"
                        + " anti-refoulement », panier bas : "
                        + revient.ToString("0.##",
                            System.Globalization.CultureInfo.InvariantCulture)
                        + " EUR de revient, soit "
                        + SiphonSolRules.PrixDevisEuro(revient).ToString("0",
                            System.Globalization.CultureInfo.InvariantCulture)
                        + " EUR au devis.");

                    ed.WriteMessage("\n  ── le dispositif de retenue, par territoire ──");
                    foreach (string e in
                             SiphonSolRules.TerritoiresDispositifDeRetenue)
                        ed.WriteMessage("\n      " + e);
                    ed.WriteMessage("\n  "
                        + SiphonSolRules.TroisSiphonsEtLePanier);

                    ed.WriteMessage("\n  " + SiphonSolRules.HorsControle);
                    ed.WriteMessage("\n  " + SiphonSolRules.PourquoiAucunDessin);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }


        /// <summary>
        /// Contrôle la **grille avaloir** : sa fonction de collecte EP, ce qui s'y raccorde,
        /// et le silence du référentiel à son sujet. Ne dessine rien, voir
        /// <see cref="GrilleAvaloirRules.PourquoiAucunDessin"/>.
        ///
        /// Presque tout y est **délégué** : la reconnaissance et le verdict de raccordement
        /// à <see cref="SiphonSolRules"/>, la fouille à <see cref="TrancheeRules"/>, le
        /// barème d'accès à <see cref="RegardCoteRules"/>, et le côté public à
        /// <see cref="LimiteProprieteRules"/>. Ce qui s'ajoute, c'est le dépouillement.
        /// </summary>
        private static void CoterAvaloir(Document doc, Database db, Editor ed)
        {
            // Le silence d'abord : ni prescription, ni prix.
            ed.WriteMessage("\n⚠ " + GrilleAvaloirRules.AucunPrixAucunPoste);
            ed.WriteMessage("\n  " + GrilleAvaloirRules.LaFonctionEstEcrite);

            double rayon = DemandeRayonM(ed);

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    BilanAvaloir bilan = new BilanAvaloir();
                    bilan.RayonM = rayon;

                    // Le reseau, pour les RLP et ce qui est en aval d'eux.
                    Reseau res = ReseauLecture.Lire(tr, db);
                    List<string> amonts = new List<string>();
                    List<string> avals = new List<string>();
                    foreach (CanalFilEau c in res.Canaux)
                    {
                        amonts.Add(c.AmontId);
                        avals.Add(c.AvalId);
                    }
                    List<string> cotePublique = new List<string>();
                    foreach (string repere in res.Reperes)
                    {
                        string nomBloc = null;
                        ObjectId sid;
                        if (res.Symboles.TryGetValue(repere, out sid))
                        {
                            BlockReference bs = tr.GetObject(sid, OpenMode.ForRead)
                                as BlockReference;
                            if (bs != null) nomBloc = ReseauLecture.NomBloc(tr, bs);
                        }
                        if (!LimiteProprieteRules.EstLimite(repere, nomBloc)) continue;
                        bilan.RlpTrouve = true;
                        foreach (string a in LimiteProprieteRules.EnAval(
                                     repere, amonts, avals))
                        {
                            if (!cotePublique.Contains(a)) cotePublique.Add(a);
                        }
                    }

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId,
                                                             OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);

                    // Les bouts de canalisation et les descentes, en un passage.
                    List<Point3d> bouts = new List<Point3d>();
                    List<PipeType> naturesBouts = new List<PipeType>();
                    List<Point3d> posDescentes = new List<Point3d>();
                    List<string> nomsDescentes = new List<string>();

                    foreach (ObjectId id in btr)
                    {
                        Entity ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                        if (ent == null) continue;

                        BlockReference bref = ent as BlockReference;
                        if (bref != null)
                        {
                            string nom = ReseauLecture.NomBloc(tr, bref);
                            if (TeVisiteRules.EstDescente(nom))
                            {
                                posDescentes.Add(bref.Position);
                                nomsDescentes.Add(nom);
                                continue;
                            }
                            if (!GrilleAvaloirRules.EstAvaloir(nom)) continue;

                            Avaloir a = new Avaloir();
                            a.NomBloc = nom;
                            a.X = bref.Position.X;
                            a.Y = bref.Position.Y;
                            a.Repere = ReseauLecture.LireAttribut(tr, bref,
                                RegardConfig.TagNom);

                            // La cote : dans le nom du bloc cote, sinon dans l'etat de
                            // visibilite du bloc dynamique.
                            int? taille = RegardRules.TailleDepuisNomBloc(
                                nom, GrilleConfig.BlockPrefix);
                            if (taille.HasValue) a.CoteCm = taille.Value;
                            else
                            {
                                string etat = AssainissementDraw.EtatVisibilite(bref);
                                double cote;
                                if (!string.IsNullOrWhiteSpace(etat)
                                    && double.TryParse(etat.Trim(),
                                           System.Globalization.NumberStyles.Float,
                                           System.Globalization.CultureInfo
                                               .InvariantCulture, out cote)
                                    && cote > 0)
                                    a.CoteCm = cote;
                            }

                            if (!string.IsNullOrWhiteSpace(a.Repere)
                                && cotePublique.Contains(a.Repere.Trim()))
                                a.EnAvalDuRlp = true;

                            bilan.Avaloirs.Add(a);
                            continue;
                        }

                        Polyline pl = ent as Polyline;
                        if (pl == null) continue;
                        PipeType t; double diam; string mat; Situation sit;
                        if (!PipeCommands.LireXData(pl, out t, out diam, out mat,
                                                    out sit)) continue;
                        bouts.Add(pl.StartPoint); naturesBouts.Add(t);
                        bouts.Add(pl.EndPoint); naturesBouts.Add(t);
                    }

                    // Ce qui arrive sur chaque grille, et ce qui tombe dessus.
                    double seuil = double.IsNaN(rayon) ? 1e-6 : rayon;
                    foreach (Avaloir a in bilan.Avaloirs)
                    {
                        for (int i = 0; i < bouts.Count; i++)
                        {
                            double d = TeVisiteRules.Distance(
                                a.X, a.Y, bouts[i].X, bouts[i].Y);
                            if (double.IsNaN(d) || d > seuil + 1e-9) continue;
                            a.Natures.Add(naturesBouts[i]);
                        }
                        for (int i = 0; i < posDescentes.Count; i++)
                        {
                            double d = TeVisiteRules.Distance(
                                a.X, a.Y, posDescentes[i].X, posDescentes[i].Y);
                            if (double.IsNaN(d) || d > seuil + 1e-9) continue;
                            a.Descentes.Add(nomsDescentes[i]);
                        }
                    }

                    // Rien n'est ecrit dans le dessin.
                    tr.Commit();

                    ed.WriteMessage("\n✓ " + GrilleAvaloirRules.Bilan(bilan));
                    if (double.IsNaN(rayon))
                        ed.WriteMessage("\n  Aucun rayon donne : seuls les bouts et les"
                            + " descentes EXACTEMENT sur la grille ont ete retenus.");
                    if (!bilan.RlpTrouve)
                        ed.WriteMessage("\n  ⚠ Aucun regard de limite de propriete sur ce"
                            + " plan : le cote PUBLIC n'a donc pu etre deduit pour aucune"
                            + " grille, et la lecture de VGP art. 93 reste entiere.");

                    foreach (Avaloir a in bilan.Avaloirs)
                    {
                        string l = GrilleAvaloirRules.Libelle(a);
                        if (l == null) continue;
                        VerdictRaccordement vr = SiphonSolRules.Raccordement(a.Natures);
                        bool rien = vr == VerdictRaccordement.EauxPluviales
                                 && a.Descentes.Count == 0;
                        ed.WriteMessage("\n" + (rien ? "  " : "  ⚠ ") + l);

                        string lf = GrilleAvaloirRules.LectureFonction(vr);
                        if (lf != null) ed.WriteMessage("\n      " + lf);
                        string ld = GrilleAvaloirRules.LectureDescente(
                            a.Descentes.Count, a.EnAvalDuRlp);
                        if (ld != null) ed.WriteMessage("\n      " + ld);

                        if (!double.IsNaN(a.CoteCm))
                        {
                            if (!GrilleAvaloirRules.TailleDuGabarit(a.CoteCm))
                                ed.WriteMessage("\n      ⚠ "
                                    + a.CoteCm.ToString("0.##",
                                        System.Globalization.CultureInfo.InvariantCulture)
                                    + " cm n'est pas une des QUATRE tailles du gabarit"
                                    + " (30, 40, 50, 60).");
                            double fouille = GrilleAvaloirRules.FouilleM(a.CoteCm);
                            if (!double.IsNaN(fouille))
                                ed.WriteMessage("\n      Fouille mini "
                                    + fouille.ToString("0.00",
                                        System.Globalization.CultureInfo.InvariantCulture)
                                    + " m (minorant : l'epaisseur des parois n'est pas au"
                                    + " referentiel). Acces : "
                                    + RegardCoteRules.NomAcces(
                                        GrilleAvaloirRules.Acces(a.CoteCm)) + ".");
                        }
                    }

                    ed.WriteMessage("\n  ── le raccordement sur avaloir, par territoire ──");
                    foreach (string e in
                             GrilleAvaloirRules.TerritoiresRaccordementInterdit)
                        ed.WriteMessage("\n      " + e);
                    ed.WriteMessage("\n  "
                        + GrilleAvaloirRules.DeuxReglementsDeuxNuances);
                    ed.WriteMessage("\n  "
                        + GrilleAvaloirRules.LeDomainePublicSeDeduitDuRlp);

                    ed.WriteMessage("\n  ── la gestion des EP a la parcelle, par"
                        + " territoire ──");
                    foreach (string e in GrilleAvaloirRules.TerritoiresGestionEp)
                        ed.WriteMessage("\n      " + e);
                    ed.WriteMessage("\n  "
                        + GrilleAvaloirRules.LaTensionAvecLaGestionALaParcelle);

                    ed.WriteMessage("\n  "
                        + GrilleAvaloirRules.LeBaremeDAccesNeLaVisePas);
                    ed.WriteMessage("\n  " + GrilleAvaloirRules.HorsControle);
                    ed.WriteMessage("\n  " + GrilleAvaloirRules.PourquoiAucunDessin);
                    FilEauCommands.Avertit(ed, res);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }


        /// <summary>
        /// Contrôle la **grille caniveau** : la longueur posée — le seul métré au mètre de
        /// toute la série —, et le **refoulement** que `conclusions_style.md` décrit. Ne
        /// dessine rien, voir <see cref="CaniveauRules.PourquoiAucunDessin"/>.
        ///
        /// C'est l'ouvrage le moins couvert par le référentiel : absent des trois
        /// inventaires de blocs, sans prescription ni famille de pièces. Il a en revanche
        /// **un prix au mètre**, et un bloc de **longueur fixe** — donc une quantité qui se
        /// compte.
        /// </summary>
        private static void CoterCaniveau(Document doc, Database db, Editor ed)
        {
            // Le silence d'abord, puis ce qu'il laisse quand meme calculer.
            ed.WriteMessage("\n⚠ " + CaniveauRules.AbsentDesTroisInventaires);
            ed.WriteMessage("\n  " + CaniveauRules.LeSeulMetreAuMetre());

            double rayon = DemandeRayonM(ed);

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    BilanCaniveau bilan = new BilanCaniveau();
                    bilan.RayonM = rayon;

                    Reseau res = ReseauLecture.Lire(tr, db);
                    int verrous;
                    List<OuvrageFilEau> ouvrages = res.Ouvrages(tr, out verrous);

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId,
                                                             OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);

                    foreach (ObjectId id in btr)
                    {
                        BlockReference bref = tr.GetObject(id, OpenMode.ForRead)
                            as BlockReference;
                        if (bref == null) continue;
                        if (!CaniveauRules.EstCaniveau(
                                ReseauLecture.NomBloc(tr, bref))) continue;

                        Caniveau c = new Caniveau();
                        c.X = bref.Position.X;
                        c.Y = bref.Position.Y;
                        c.EchelleX = bref.ScaleFactors.X;
                        c.Rotation = bref.Rotation;
                        c.Repere = ReseauLecture.LireAttribut(tr, bref,
                            RegardConfig.TagNom);
                        c.RepereAmbigu = CaniveauRules.RepereAmbigu(c.Repere);
                        bilan.Caniveaux.Add(c);
                    }

                    // Le regard qui recoit chaque caniveau, puis les canalisations qui y
                    // ARRIVENT : c'est la que la phrase du corpus se verifie.
                    double seuil = double.IsNaN(rayon) ? 1e-6 : rayon;
                    List<string> recepteurs = new List<string>();
                    foreach (Caniveau c in bilan.Caniveaux)
                    {
                        string proche = null;
                        double meilleure = double.MaxValue;
                        foreach (string repere in res.Reperes)
                        {
                            double x, y;
                            if (!res.Position(repere, out x, out y)) continue;
                            double d = TeVisiteRules.Distance(c.X, c.Y, x, y);
                            if (double.IsNaN(d) || d >= meilleure) continue;
                            meilleure = d;
                            proche = repere;
                        }
                        if (proche == null) continue;
                        if (!double.IsNaN(rayon) && meilleure > seuil + 1e-9) continue;
                        if (!recepteurs.Contains(proche)) recepteurs.Add(proche);
                    }

                    foreach (string recepteur in recepteurs)
                    {
                        foreach (CanalFilEau canal in res.Canaux)
                        {
                            if (!string.Equals(canal.AvalId, recepteur,
                                               StringComparison.OrdinalIgnoreCase))
                                continue;
                            string lib = CaniveauRules.LibelleRefoulement(
                                canal.AmontId, canal.AvalId,
                                Profondeur(ouvrages, canal.AmontId),
                                Profondeur(ouvrages, canal.AvalId),
                                canal.Longueur);
                            if (lib != null) bilan.Refoulements.Add(lib);
                        }
                    }

                    // Rien n'est ecrit dans le dessin.
                    tr.Commit();

                    ed.WriteMessage("\n✓ " + CaniveauRules.Bilan(bilan));
                    if (double.IsNaN(rayon))
                        ed.WriteMessage("\n  Aucun rayon donne : le regard le plus proche"
                            + " de chaque caniveau a ete retenu sans borne de distance.");

                    foreach (Caniveau c in bilan.Caniveaux)
                    {
                        string l = CaniveauRules.Libelle(c);
                        if (l == null) continue;
                        bool rien = !CaniveauRules.EchelleSuspecte(c.EchelleX)
                                 && !c.RepereAmbigu;
                        ed.WriteMessage("\n" + (rien ? "  " : "  ⚠ ") + l);
                    }

                    // Le metre et son prix : le seul de toute la serie a se compter au
                    // metre.
                    List<double> echelles = new List<double>();
                    foreach (Caniveau c in bilan.Caniveaux) echelles.Add(c.EchelleX);
                    int ignorees;
                    double totalM = CaniveauRules.LongueurTotaleM(echelles,
                                                                  out ignorees);
                    if (totalM > 0)
                    {
                        double revient = CaniveauRules.RevientEuro(totalM);
                        ed.WriteMessage("\n  "
                            + totalM.ToString("0.##",
                                System.Globalization.CultureInfo.InvariantCulture)
                            + " ml a "
                            + CaniveauRules.PrixEuroMl.ToString("0.##",
                                System.Globalization.CultureInfo.InvariantCulture)
                            + " EUR/ml : "
                            + revient.ToString("0.##",
                                System.Globalization.CultureInfo.InvariantCulture)
                            + " EUR de revient, soit "
                            + CaniveauRules.PrixDevisEuro(revient).ToString("0",
                                System.Globalization.CultureInfo.InvariantCulture)
                            + " EUR au devis.");
                    }
                    ed.WriteMessage("\n  "
                        + CaniveauRules.EchelleSignaleePasCorrigee);

                    // Le refoulement.
                    ed.WriteMessage("\n  " + CaniveauRules.LaPanneDecriteParLaMaison);
                    if (bilan.Refoulements.Count > 0)
                    {
                        ed.WriteMessage("\n  ⚠ "
                            + CaniveauRules.NomVerdict(VerdictRefoulement.Refoulement)
                            + " :");
                        foreach (string l in bilan.Refoulements)
                            ed.WriteMessage("\n      " + l);
                    }
                    else if (recepteurs.Count > 0)
                    {
                        ed.WriteMessage("\n  "
                            + CaniveauRules.NomVerdict(VerdictRefoulement.Descend)
                            + ", sur les canalisations lisibles arrivant aux "
                            + recepteurs.Count + " regard(s) recevant un caniveau.");
                    }
                    else if (bilan.Caniveaux.Count > 0)
                    {
                        ed.WriteMessage("\n  ⚠ Aucun regard rattache a un caniveau : le"
                            + " refoulement n'a donc pu etre examine nulle part.");
                    }
                    ed.WriteMessage("\n  " + CaniveauRules.ProfondeurEtNonAltitude);

                    ed.WriteMessage("\n  " + CaniveauRules.LeCAmbigu);
                    ed.WriteMessage("\n  " + CaniveauRules.DeuxTramesDeuxLegendes);
                    foreach (string e in CaniveauRules.LegendesParTrame)
                        ed.WriteMessage("\n      " + e);

                    ed.WriteMessage("\n  "
                        + CaniveauRules.LesMemesQuestionsQueLAvaloir);
                    foreach (string e in
                             GrilleAvaloirRules.TerritoiresRaccordementInterdit)
                        ed.WriteMessage("\n      " + e);

                    ed.WriteMessage("\n  " + CaniveauRules.HorsControle);
                    ed.WriteMessage("\n  " + CaniveauRules.PourquoiAucunDessin);
                    FilEauCommands.Avertit(ed, res);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }


        /// <summary>
        /// Contrôle le **regard de visite** : la **cunette** — la troisième règle du §6.2,
        /// que rien ne lisait —, et le **rôle** de chaque regard dans le réseau. Ne dessine
        /// rien, voir <see cref="RegardVisiteRules.PourquoiAucunDessin"/>.
        ///
        /// C'est l'ouvrage le mieux couvert du référentiel, et le passage **commence par
        /// dire ce qu'il ne refait pas** : les dimensions et l'accès (`COTATION Regards`),
        /// les 80 m (`COTATION Espacement`), la profondeur et le fil d'eau
        /// (`COTATION Profondeurs`, `FILEAU`), les pentes (`COTATION Pentes`), le RLP
        /// (`COTATION LIMite`, `COTATION BPE`) et le prix (`RegardBranchementRules`).
        /// </summary>
        private static void CoterVisite(Document doc, Database db, Editor ed)
        {
            ed.WriteMessage("\n" + RegardVisiteRules.CeQuiEstDejaControle);

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    BilanRegardVisite bilan = new BilanRegardVisite();
                    bilan.Ouvrages = res.Reperes.Count;

                    // Les diametres par canal, lus dans les XData : c'est eux qui bornent
                    // la cunette. A defaut, le diametre amont du reseau reste lisible.
                    List<double> diamCanaux = new List<double>();
                    for (int i = 0; i < res.Canaux.Count; i++)
                    {
                        double d = double.NaN;
                        if (i < res.CanauxIds.Count)
                        {
                            Entity ent = tr.GetObject(res.CanauxIds[i], OpenMode.ForRead)
                                as Entity;
                            PipeType t; double dx; string mat; Situation sit;
                            if (ent != null
                                && PipeCommands.LireXData(ent, out t, out dx, out mat,
                                                          out sit) && dx > 0)
                                d = dx;
                        }
                        if (double.IsNaN(d) && res.Canaux[i].DiamAval > 0)
                            d = res.Canaux[i].DiamAval;
                        diamCanaux.Add(d);
                    }

                    foreach (string repere in res.Reperes)
                    {
                        string nomBloc = null;
                        ObjectId sid;
                        if (res.Symboles.TryGetValue(repere, out sid))
                        {
                            BlockReference bs = tr.GetObject(sid, OpenMode.ForRead)
                                as BlockReference;
                            if (bs != null) nomBloc = ReseauLecture.NomBloc(tr, bs);
                        }
                        // Les grilles, siphons et caniveaux ont leurs propres passages :
                        // ce mode ne traite que les REGARDS.
                        if (SiphonSolRules.EstOuvrageDeSol(nomBloc)
                            || TeVisiteRules.EstSiphonDeParcours(nomBloc)
                            || CaniveauRules.EstCaniveau(nomBloc)) continue;

                        RegardDeVisite r = new RegardDeVisite();
                        r.Repere = repere;
                        r.EstRlp = LimiteProprieteRules.EstLimite(repere, nomBloc);

                        double aCm, bCm; bool duSymbole;
                        if (DimensionOuvrage(tr, res, repere, out aCm, out bCm,
                                             out duSymbole))
                            r.CoteCm = aCm;

                        for (int i = 0; i < res.Canaux.Count; i++)
                        {
                            CanalFilEau c = res.Canaux[i];
                            if (string.Equals(c.AvalId, repere,
                                              StringComparison.OrdinalIgnoreCase))
                                r.DiametresArrivee.Add(diamCanaux[i]);
                            else if (string.Equals(c.AmontId, repere,
                                                   StringComparison.OrdinalIgnoreCase))
                                r.DiametresDepart.Add(diamCanaux[i]);
                        }

                        bilan.Regards.Add(r);
                    }

                    // Rien n'est ecrit dans le dessin.
                    tr.Commit();

                    ed.WriteMessage("\n✓ " + RegardVisiteRules.Bilan(bilan));

                    // 1. La cunette, regard par regard.
                    ed.WriteMessage("\n  " + RegardVisiteRules.LaCunetteEtSaBorne);
                    foreach (RegardDeVisite r in bilan.Regards)
                    {
                        string l = RegardVisiteRules.Libelle(r);
                        if (l == null) continue;
                        RoleRegard role = RegardVisiteRules.Role(
                            r.DiametresArrivee.Count, r.DiametresDepart.Count);
                        bool rien = role == RoleRegard.Intermediaire
                                 || role == RoleRegard.Tete
                                 || (role == RoleRegard.Terminus && r.EstRlp);
                        ed.WriteMessage("\n" + (rien ? "  " : "  ⚠ ") + l);

                        VerdictCunette vc = RegardVisiteRules.JugerCunette(
                            r.DiametresDepart);
                        if (vc == VerdictCunette.BorneLaPlusContraignante)
                            ed.WriteMessage("\n      "
                                + RegardVisiteRules.NomVerdictCunette(vc));

                        string expl = RegardVisiteRules.Explication(role, r.EstRlp);
                        if (expl != null) ed.WriteMessage("\n      " + expl);
                    }

                    // 2. Les roles, comptes.
                    Dictionary<RoleRegard, int> comptes =
                        RegardVisiteRules.Comptes(bilan);
                    ed.WriteMessage("\n  ── les roles ──");
                    foreach (RoleRegard role in Enum.GetValues(typeof(RoleRegard)))
                    {
                        int n;
                        if (!comptes.TryGetValue(role, out n) || n == 0) continue;
                        ed.WriteMessage("\n      " + n + " "
                            + RegardVisiteRules.NomRole(role));
                    }
                    ed.WriteMessage("\n  " + RegardVisiteRules.ArriveesEtDeparts);

                    // 3. Les defauts du schema, et les dix familles.
                    ed.WriteMessage("\n  " + RegardVisiteRules.LesTroisDefautsDuSchema);
                    ed.WriteMessage("\n  ── les dix familles de desordres de regard ──");
                    foreach (string f in RegardVisiteRules.FamillesDesordres)
                    {
                        string code = RegardVisiteRules.CodeDeFamille(f);
                        ed.WriteMessage("\n      " + f
                            + (code == null ? " : AUCUN code aux sources"
                                            : " : " + code));
                    }
                    ed.WriteMessage("\n  " + RegardVisiteRules.DixFamillesHuitCodes);

                    ed.WriteMessage("\n  " + RegardVisiteRules.LaFormeEstCarree);
                    ed.WriteMessage("\n  " + RegardVisiteRules.HorsControle);
                    ed.WriteMessage("\n  " + RegardVisiteRules.PourquoiAucunDessin);
                    FilEauCommands.Avertit(ed, res);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }


        /// <summary>
        /// Contrôle le **tampon**. Ne dessine rien, voir
        /// <see cref="TamponRules.PourquoiAucunDessin"/>.
        ///
        /// Le constat central est une **absence** : le référentiel fait du tampon l'origine
        /// de toute profondeur et dit que sa cote se lit dans l'étiquette des regards,
        /// alors qu'**aucun des douze attributs connus** — trois au gabarit, neuf au
        /// LISP — ne la porte. Et c'est la cause des deux limites que `COTATION SOL` et
        /// `COTATION CANiveau` ont rencontrées.
        ///
        /// Ce qui se compte, c'est la moitié lisible de la question : combien de regards
        /// portent une cote écrite, et combien portent le « - » du gabarit.
        /// </summary>
        private static void CoterTampon(Document doc, Database db, Editor ed)
        {
            ed.WriteMessage("\n⚠ " + TamponRules.LaCoteQuiNestNullePart);

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    BilanTampon bilan = new BilanTampon();

                    foreach (string repere in res.Reperes)
                    {
                        // Les grilles, siphons et caniveaux ont leurs propres passages.
                        string nomBloc = null;
                        ObjectId sid;
                        if (res.Symboles.TryGetValue(repere, out sid))
                        {
                            BlockReference bs = tr.GetObject(sid, OpenMode.ForRead)
                                as BlockReference;
                            if (bs != null) nomBloc = ReseauLecture.NomBloc(tr, bs);
                        }
                        if (SiphonSolRules.EstOuvrageDeSol(nomBloc)
                            || TeVisiteRules.EstSiphonDeParcours(nomBloc)
                            || CaniveauRules.EstCaniveau(nomBloc)) continue;

                        bilan.Regards++;

                        ObjectId etq;
                        bool trouvee = res.Etiquettes.TryGetValue(repere, out etq);
                        string valeur = null;
                        if (trouvee)
                        {
                            BlockReference be = tr.GetObject(etq, OpenMode.ForRead)
                                as BlockReference;
                            valeur = ReseauLecture.LireAttribut(tr, be,
                                RegardConfig.TagFilEau);
                        }

                        switch (TamponRules.Lire(valeur, trouvee))
                        {
                            case CoteLue.FilEauEcrit:
                                bilan.AvecFilEau++;
                                break;
                            case CoteLue.FilEauInconnu:
                                bilan.FilEauInconnu++;
                                bilan.ReperesSansCote.Add(repere);
                                break;
                            default:
                                bilan.SansEtiquette++;
                                bilan.ReperesSansCote.Add(repere);
                                break;
                        }
                    }

                    // Rien n'est ecrit dans le dessin.
                    tr.Commit();

                    ed.WriteMessage("\n✓ " + TamponRules.Bilan(bilan));

                    // Les douze attributs, passes au crible : c'est la preuve du constat.
                    ed.WriteMessage("\n  ── les attributs cherches, et ce qu'ils portent ──");
                    ed.WriteMessage("\n      etiquette du gabarit (txtRegard) : "
                        + string.Join(", ", new List<string>(
                            TamponRules.AttributsDuGabarit).ToArray()));
                    ed.WriteMessage("\n      bloc AROD_REGARD du LISP : "
                        + string.Join(", ", new List<string>(
                            TamponRules.AttributsDuLisp).ToArray()));
                    int tampons = 0;
                    foreach (string t in TamponRules.AttributsDuGabarit)
                        if (TamponRules.EstAttributDeTampon(t)) tampons++;
                    foreach (string t in TamponRules.AttributsDuLisp)
                        if (TamponRules.EstAttributDeTampon(t)) tampons++;
                    ed.WriteMessage("\n      attribut(s) de tampon trouve(s) : " + tampons
                        + " sur " + (TamponRules.AttributsDuGabarit.Count
                                     + TamponRules.AttributsDuLisp.Count) + ".");

                    if (bilan.ReperesSansCote.Count > 0)
                    {
                        ed.WriteMessage("\n  ⚠ Sans cote de fil d'eau : "
                            + string.Join(", ", bilan.ReperesSansCote.ToArray()));
                        ed.WriteMessage("\n      Lance FILEAU pour les caler.");
                    }

                    ed.WriteMessage("\n  " + TamponRules.UneDonneeDeuxLimites);
                    ed.WriteMessage("\n  "
                        + TamponRules.LeReferentielDependDuChantier);
                    ed.WriteMessage("\n  " + TamponRules.TroisRegistresUnDesaccord);

                    ed.WriteMessage("\n  ── les deux variantes du bordereau ──");
                    foreach (string e in TamponRules.VariantesDuBordereau)
                        ed.WriteMessage("\n      " + e);
                    ed.WriteMessage("\n  " + TamponRules.DeuxVariantesUnSeulPrix());
                    double devis = RegardBranchementRules.PrixDevisEuro(
                        TamponRules.TamponEuro());
                    if (!double.IsNaN(devis))
                        ed.WriteMessage("\n      Un tampon a sceller seul : "
                            + TamponRules.TamponEuro().ToString("0.##",
                                System.Globalization.CultureInfo.InvariantCulture)
                            + " EUR de revient, soit "
                            + devis.ToString("0",
                                System.Globalization.CultureInfo.InvariantCulture)
                            + " EUR au devis.");

                    ed.WriteMessage("\n  " + TamponRules.LaVirguleEstDejaTraitee);
                    ed.WriteMessage("\n  " + TamponRules.HorsControle);
                    ed.WriteMessage("\n  " + TamponRules.PourquoiAucunDessin);
                    FilEauCommands.Avertit(ed, res);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }


        /// <summary>
        /// Contrôle le **té de visite en pied de chute**. Ne dessine rien, voir
        /// <see cref="PiedDeChuteRules.PourquoiAucunDessin"/>.
        ///
        /// Ce passage **corrige** `COTATION TE` : le « décalage » que celui-là signalait
        /// n'existe pas — **onze** territoires posent la question sur les colonnes **EP**.
        /// Et il ajoute un contrôle **complet**, le DN mini de 100 mm de la colonne, que
        /// deux autorités indépendantes chiffrent et que l'étiquette porte.
        /// </summary>
        /// <summary>
        /// Demande le **code du territoire**, parce que c'est lui qui donne le MOT. Aucun
        /// défaut : le territoire n'est pas sur le plan, et en inventer un ferait écrire
        /// le vocabulaire d'un autre règlement.
        /// </summary>
        private static string DemandeTerritoire(Editor ed)
        {
            ed.WriteMessage("\nTERRITOIRE -- c'est lui qui donne le MOT de cet ouvrage."
                + " Les " + BoiteBranchementRules.NbDansLIndex() + " territoires de"
                + " l'index en emploient quatre, et « boite de branchement » est celui de "
                + string.Join(", ", BoiteBranchementRules.QuiDisent(
                      MotDuTerritoire.BoiteBranchement).ToArray()) + ".");

            PromptStringOptions pso = new PromptStringOptions(
                "\nCode du territoire (T1..T12, CPS, VGP) <non renseigne>: ");
            pso.AllowSpaces = false;
            PromptResult r = ed.GetString(pso);
            if (r.Status != PromptStatus.OK) return null;
            string c = (r.StringResult ?? string.Empty).Trim();
            return c.Length == 0 ? null : c;
        }

        /// <summary>
        /// Demande une des quatre réponses de la grille. Trois états, pas deux : Oui, Non,
        /// et **rien** — et « rien » n'est pas « Non », c'est « non renseigne ».
        /// </summary>
        private static bool DemandeOuiNon(Editor ed, string question)
        {
            PromptKeywordOptions pko = new PromptKeywordOptions(
                "\n" + question + " [Oui/Non] <Non>: ");
            pko.Keywords.Add("Oui");
            pko.Keywords.Add("Non");
            pko.Keywords.Default = "Non";
            pko.AllowNone = true;
            PromptResult r = ed.GetKeywords(pko);
            if (r.Status != PromptStatus.OK) return false;
            return string.Equals(r.StringResult, "Oui", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Contrôle la **boîte de branchement** — le mot de T7 et T12 pour l'ouvrage que
        /// `COTATION LIMite` et `COTATION BPE` traitent déjà. Ne dessine rien, voir
        /// <see cref="BoiteBranchementRules.PourquoiAucunDessin"/>.
        ///
        /// Ce passage ne refait aucun contrôle de `LIMite` ni de `BPE` : il apporte **le
        /// mot du territoire**, la **cohérence des quatre réponses** sous les deux échelles
        /// d'exclusivité du référentiel, et ce que l'absence de boîte fait à **l'essai à
        /// l'eau**. Sa trace durable est ailleurs : il a élargi le recogniseur partagé aux
        /// six noms qui lui échappaient.
        /// </summary>
        private static void CoterBoite(Document doc, Database db, Editor ed)
        {
            // Le fond d'abord : ce n'est pas un ouvrage de plus, et le recogniseur vient
            // d'etre corrige.
            ed.WriteMessage("\n" + BoiteBranchementRules.SeptNomsUnOuvrage());
            ed.WriteMessage("\n  " + BoiteBranchementRules.LeRecogniseurEnIgnoraitSix());

            string territoire = DemandeTerritoire(ed);
            TerritoireBoite t = BoiteBranchementRules.Trouver(territoire);

            if (t == null)
            {
                if (!string.IsNullOrEmpty(territoire))
                {
                    ed.WriteMessage("\n« " + territoire + " » n'est pas dans l'index des"
                        + " constats.");
                    ed.WriteMessage("\n  " + BoiteBranchementRules.T3EstDansUnBrouillon());
                }
                else
                {
                    ed.WriteMessage("\nTerritoire non renseigne : le MOT ne peut pas etre"
                        + " confronte, et c'est le seul controle que ce mode ajoute.");
                }
            }
            else
            {
                ed.WriteMessage("\n" + t.Code + " -- " + t.Ept);
                ed.WriteMessage("\n  Le mot de ce reglement : « "
                    + BoiteBranchementRules.NomDuMot(t.Mot) + " ».");
                ed.WriteMessage("\n  L'ouvrage apparie : « " + t.MotDuDispositif + " ».");
                ed.WriteMessage("\n  " + t.Article + " -- " + t.Titre);
                ed.WriteMessage("\n  " + t.NbQuestions + " question(s) dans ce constat ;"
                    + " echelle d'exclusivite : "
                    + BoiteBranchementRules.EchelleDuTerritoire(t.Code) + ".");
            }

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    BilanBoite bilan = new BilanBoite();
                    bilan.Ouvrages = res.Reperes.Count;
                    bilan.Territoire = territoire;

                    // La reconnaissance est celle de LIMite -- desormais elargie aux sept
                    // noms. Les deux voies, repere et nom de bloc, comme dans CoterBpe.
                    foreach (string repere in res.Reperes)
                    {
                        string nomBloc = null;
                        ObjectId id;
                        if (res.Symboles.TryGetValue(repere, out id))
                        {
                            BlockReference bref = tr.GetObject(id, OpenMode.ForRead)
                                as BlockReference;
                            if (bref != null) nomBloc = ReseauLecture.NomBloc(tr, bref);
                        }
                        if (LimiteProprieteRules.EstLimite(repere, nomBloc))
                            bilan.Boites.Add(repere);
                    }

                    ed.WriteMessage("\n" + BoiteBranchementRules.Bilan(bilan));

                    // Le MOT, confronte a celui du territoire -- sur le repere et sur le
                    // nom de bloc de chaque boite lue.
                    if (t != null && bilan.Boites.Count > 0)
                    {
                        foreach (string b in bilan.Boites)
                        {
                            VerdictMot v = BoiteBranchementRules.JugerMot(t.Code, b);
                            if (v == VerdictMot.MauvaisMot)
                            {
                                ed.WriteMessage("\n  « " + b + " » emploie le mot d'un"
                                    + " AUTRE reglement : "
                                    + t.Code + " dit « "
                                    + BoiteBranchementRules.NomDuMot(t.Mot) + " ».");
                            }
                        }
                    }

                    // La grille : quatre questions, et l'echelle du territoire.
                    ed.WriteMessage("\n" + BoiteBranchementRules.LaGrilleEstAsymetrique);
                    ed.WriteMessage("\n  " + BoiteBranchementRules.CorrigeParDispositif);
                    string mot = t == null ? "l'ouvrage"
                                           : BoiteBranchementRules.NomDuMot(t.Mot);
                    // Les libelles EXACTS, un par territoire : le nom du dispositif change
                    // de longueur selon la question. Corrige par COTATION DISpositif.
                    string dispAbs =
                        DispositifRaccordementRules.NomPourLAbsence(territoire)
                        ?? "le dispositif apparie";
                    string dispFuite =
                        DispositifRaccordementRules.NomPourLaFuite(territoire);

                    bool absO = DemandeOuiNon(ed, "Absence de " + mot + " ?");
                    bool absD = DemandeOuiNon(ed, "Absence de " + dispAbs + " ?");

                    // T10 ne pose AUCUNE question d'etancheite dans ce constat : on ne la
                    // pose pas a vide. Hors index, on les pose -- rien ne dit de ne pas.
                    bool etancheiteDemandee = t == null
                        || DispositifRaccordementRules.DemandeUneEtancheite(territoire);
                    bool fuitO = false, fuitD = false;
                    if (etancheiteDemandee)
                    {
                        fuitO = DemandeOuiNon(ed, mot + " non etanche ?");
                        fuitD = DemandeOuiNon(ed,
                            (dispFuite ?? dispAbs) + " non etanche ?");
                    }
                    else
                    {
                        ed.WriteMessage("\n  " + t.Code + " ne pose AUCUNE question"
                            + " d'etancheite dans ce constat : les deux sont sautees."
                            + " COTATION DISpositif dit ce qu'il pose a la place.");
                    }

                    EchelleExclusivite echelle =
                        BoiteBranchementRules.EchelleDuTerritoire(territoire);
                    VerdictGrille vg = BoiteBranchementRules.JugerGrille(
                        absO, absD, fuitO, fuitD, echelle);
                    ed.WriteMessage("\nGrille : "
                        + BoiteBranchementRules.NomVerdictGrille(vg));
                    ed.WriteMessage("\n  "
                        + BoiteBranchementRules.Explication(vg, echelle));

                    // L'essai a l'eau : ce que l'absence de boite lui fait.
                    bool accesConnu = DemandeOuiNon(ed,
                        "L'acces a la boite est-il renseigne ?");
                    bool accessible = accesConnu
                        && DemandeOuiNon(ed, "La boite est-elle accessible ?");
                    FaisabiliteEssai fe = BoiteBranchementRules.Faisabilite(
                        absO ? 0 : bilan.Boites.Count, accesConnu, accessible);
                    ed.WriteMessage("\nEssai a l'eau : "
                        + BoiteBranchementRules.NomFaisabilite(fe));
                    if (fe == FaisabiliteEssai.NonRealisableFauteDOuvrage)
                    {
                        ed.WriteMessage("\n  Motif a ecrire : "
                            + BoiteBranchementRules.MotifNonRealisable);
                    }
                    ed.WriteMessage("\n  " + BoiteBranchementRules.LEssaiSansSeuil);

                    // Les trois constats de fond, et la frontiere avec les autres modes.
                    ed.WriteMessage("\n" + BoiteBranchementRules.PourquoiPasEgout);
                    ed.WriteMessage("\n" + BoiteBranchementRules.CinqSymbolesUneGeometrie);
                    ed.WriteMessage("\n"
                        + BoiteBranchementRules.LaPartieBasseExigeUneCote);
                    ed.WriteMessage("\n" + BoiteBranchementRules.HorsControle);
                    ed.WriteMessage("\n" + BoiteBranchementRules.PourquoiAucunDessin);

                    tr.Commit();
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage("\nErreur : " + ex.Message);
                    tr.Abort();
                }
            }
        }

        /// <summary>
        /// Contrôle le **dispositif de raccordement au réseau public** — l'ouvrage apparié
        /// de la boîte de branchement. Ne dessine rien, voir
        /// <see cref="DispositifRaccordementRules.PourquoiAucunDessin"/>.
        ///
        /// Ce passage établit que le dispositif **n'est pas un ouvrage contrôlable** : son
        /// absence est la seule question que les treize territoires posent tous, et rien
        /// dans le référentiel ne dit ce qu'il est. Il nomme les cinq conséquences de ce
        /// vide et juge le seul recoupement que l'échelle autorise — chez T1 seul.
        /// </summary>
        private static void CoterDispositif(Document doc, Database db, Editor ed)
        {
            // Le depouillement d'abord : c'est lui qui surprend.
            ed.WriteMessage("\n" + DispositifRaccordementRules.LeSeulControleUniversel());
            ed.WriteMessage("\n  " + DispositifRaccordementRules.RienNeDefinitCeQueCEst());
            ed.WriteMessage("\n  "
                + DispositifRaccordementRules.UnMotDansUneListeDeroulante());

            string territoire = DemandeTerritoire(ed);
            TerritoireDispositif t = DispositifRaccordementRules.Trouver(territoire);

            if (t == null)
            {
                if (!string.IsNullOrEmpty(territoire))
                {
                    ed.WriteMessage("\n« " + territoire + " » n'est pas dans l'index des"
                        + " constats.");
                    ed.WriteMessage("\n  " + BoiteBranchementRules.T3EstDansUnBrouillon());
                }
                else
                {
                    ed.WriteMessage("\nTerritoire non renseigne : ni le libelle exact des"
                        + " questions, ni l'echelle ne peuvent etre confrontes.");
                }
            }
            else
            {
                ed.WriteMessage("\n" + t.Code + " demande l'absence sous « "
                    + t.NomPourLAbsence + " ».");
                if (string.IsNullOrEmpty(t.NomPourLaFuite))
                {
                    ed.WriteMessage("\n  "
                        + DispositifRaccordementRules.T10NeDemandePasLEtancheite());
                }
                else
                {
                    ed.WriteMessage("\n  Et la non-etancheite sous « " + t.NomPourLaFuite
                        + " » -- noter la longueur, qui n'est pas la meme.");
                }
                ed.WriteMessage("\n  "
                    + DispositifRaccordementRules.LaMaterialisationEstPropreAT1());
            }

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    BilanDispositif bilan = new BilanDispositif();
                    bilan.Ouvrages = res.Reperes.Count;
                    bilan.Territoire = territoire;

                    // Le compte des BOITES, par le recogniseur elargi de COTATION BOIte :
                    // c'est le seul barreau de l'echelle que le plan porte.
                    foreach (string repere in res.Reperes)
                    {
                        string nomBloc = null;
                        ObjectId id;
                        if (res.Symboles.TryGetValue(repere, out id))
                        {
                            BlockReference bref = tr.GetObject(id, OpenMode.ForRead)
                                as BlockReference;
                            if (bref != null) nomBloc = ReseauLecture.NomBloc(tr, bref);
                        }
                        if (LimiteProprieteRules.EstLimite(repere, nomBloc)) bilan.Boites++;
                    }

                    // L'ouvrage, lui, est LU sur le plan ; le dispositif ne peut qu'etre
                    // DEMANDE, puisqu'il n'a ni bloc ni forme.
                    bool ouvragePresent = bilan.Boites > 0;
                    ed.WriteMessage("\nOuvrage lu sur le plan : "
                        + (ouvragePresent ? "oui, " + bilan.Boites + " boite(s)"
                                          : "aucune boite reconnue"));

                    bool dispositifPresent = DemandeOuiNon(ed,
                        "Un " + (t == null ? "dispositif"
                                           : t.NomPourLAbsence) + " est-il present ?");

                    bool matDemandee = t != null
                        && DispositifRaccordementRules.DemandeLaMaterialisation(t.Code);
                    bool matPresente = false;
                    if (matDemandee)
                    {
                        matPresente = DemandeOuiNon(ed,
                            "La limite privee/publique est-elle materialisee ?");
                    }

                    bilan.Degre = DispositifRaccordementRules.DegreAtteint(
                        ouvragePresent, dispositifPresent, matPresente);
                    ed.WriteMessage("\n" + DispositifRaccordementRules.Bilan(bilan));

                    VerdictEchelle ve = DispositifRaccordementRules.JugerEchelle(
                        ouvragePresent, dispositifPresent, matDemandee, matPresente);
                    ed.WriteMessage("\nEchelle : "
                        + DispositifRaccordementRules.NomVerdictEchelle(ve));
                    ed.WriteMessage("\n  " + DispositifRaccordementRules.Explication(ve));
                    if (ve == VerdictEchelle.ContradictionNonInterdite)
                    {
                        ed.WriteMessage("\n  "
                            + DispositifRaccordementRules.LaContradictionNestPasInterdite);
                    }

                    // Les consequences du vide, et la frontiere avec les autres modes.
                    ed.WriteMessage("\n" + DispositifRaccordementRules.LeDefautNaPasDeNom);
                    ed.WriteMessage("\n"
                        + DispositifRaccordementRules.LeDevisEscaladeAuRegard);
                    ed.WriteMessage("\n"
                        + DispositifRaccordementRules.LaTaxonomieLeRangeSansLeNommer);
                    ed.WriteMessage("\n"
                        + DispositifRaccordementRules.DeuxLongueursPourUnNom);
                    ed.WriteMessage("\n" + DispositifRaccordementRules.HorsControle);
                    ed.WriteMessage("\n"
                        + DispositifRaccordementRules.PourquoiAucunDessin);

                    tr.Commit();
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage("\nErreur : " + ex.Message);
                    tr.Abort();
                }
            }
        }

        /// <summary>
        /// Contrôle la **matérialisation de la limite public/privé** — le troisième barreau
        /// de l'échelle, que T1 seul demande. Ne dessine rien, voir
        /// <see cref="MaterialisationRules.PourquoiAucunDessin"/>.
        ///
        /// Ce passage **corrige** `COTATION LIMite` : le gabarit a bien un calque de fond
        /// cadastral, `A002-CADASTRE`, qui était déjà dans `CalquesArod.Tous` sans
        /// constante pour le lire. Il le lit donc, et sépare les trois sens du mot
        /// « matérialisation » — dont le plan n'atteint qu'un.
        /// </summary>
        private static void CoterMaterialisation(Document doc, Database db, Editor ed)
        {
            // Les trois sens d'abord : c'est la confusion qu'il faut lever.
            ed.WriteMessage("\n" + MaterialisationRules.TroisSensUnSeulAtteint());
            // Puis la correction, qui est l'apport de code.
            ed.WriteMessage("\n  " + MaterialisationRules.LeCalqueExistePourtant());
            ed.WriteMessage("\n  "
                + MaterialisationRules.LaConclusionTientLaRaisonChange);

            string territoire = DemandeTerritoire(ed);

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    BilanMaterialisation bilan = new BilanMaterialisation();
                    bilan.Ouvrages = res.Reperes.Count;
                    bilan.Territoire = territoire;

                    // Les boites, par le recogniseur elargi de COTATION BOIte.
                    foreach (string repere in res.Reperes)
                    {
                        string nomBloc = null;
                        ObjectId id;
                        if (res.Symboles.TryGetValue(repere, out id))
                        {
                            BlockReference bref = tr.GetObject(id, OpenMode.ForRead)
                                as BlockReference;
                            if (bref != null) nomBloc = ReseauLecture.NomBloc(tr, bref);
                        }
                        if (LimiteProprieteRules.EstLimite(repere, nomBloc)) bilan.Boites++;
                    }

                    // LE CONTROLE NEUF : le calque de fond cadastral est-il la, et que
                    // porte-t-il ? C'est le seul des trois sens que le dessin atteigne.
                    LayerTable lt = (LayerTable)tr.GetObject(db.LayerTableId,
                                                             OpenMode.ForRead);
                    bilan.CalqueCadastrePresent = lt.Has(CalquesArod.Cadastre);

                    if (bilan.CalqueCadastrePresent)
                    {
                        BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId,
                                                                 OpenMode.ForRead);
                        BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                            bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);
                        foreach (ObjectId id in btr)
                        {
                            Entity ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                            if (ent == null) continue;
                            if (string.Equals(ent.Layer, CalquesArod.Cadastre,
                                              StringComparison.OrdinalIgnoreCase))
                            {
                                bilan.EntitesSurLeCadastre++;
                            }
                        }
                    }

                    ed.WriteMessage("\n" + MaterialisationRules.Bilan(bilan));

                    VerdictFondCadastral vf = MaterialisationRules.JugerFond(
                        bilan.CalqueCadastrePresent, bilan.EntitesSurLeCadastre);
                    ed.WriteMessage("\n  " + MaterialisationRules.Explication(vf));

                    // Puis Q019, qui est de TERRAIN -- et le dire est tout l'objet.
                    VerdictQ019 vq = MaterialisationRules.JugerQ019(territoire,
                                                                    bilan.Boites);
                    ed.WriteMessage("\nQ019 : "
                        + MaterialisationRules.NomVerdictQ019(vq));
                    ed.WriteMessage("\n  " + MaterialisationRules.ExplicationQ019(vq));

                    // Et le chemin de donnees qui existe deja du cote de l'app.
                    ed.WriteMessage("\n"
                        + MaterialisationRules.LAppSaitDejaFaireCeQuiManque());
                    ed.WriteMessage("\n" + MaterialisationRules.HorsControle);
                    ed.WriteMessage("\n" + MaterialisationRules.PourquoiAucunDessin);

                    tr.Commit();
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage("\nErreur : " + ex.Message);
                    tr.Abort();
                }
            }
        }

        /// <summary>
        /// Contrôle le **branchement non rectiligne** — Q014, que T1 seule pose, et dont la
        /// précondition est l'**inverse** de celle de la famille du RLP. Ne dessine rien,
        /// voir <see cref="BranchementRectiligneRules.PourquoiAucunDessin"/>.
        ///
        /// Premier passage de la série dont l'objet se **mesure** : la déviation au sommet
        /// est déléguée à <see cref="ChangementDirectionRules.DeviationDeg"/>, celle que
        /// `COTATION Direction` emploie déjà, et le tracé retenu est celui qui **aboutit à
        /// l'égout** — d'où l'emploi du repère que `COTATION BOIte` avait écarté.
        /// </summary>
        private static void CoterRectiligne(Document doc, Database db, Editor ed)
        {
            // Les deux autorites d'abord : c'est la confusion a eviter.
            ed.WriteMessage("\n" + BranchementRectiligneRules.DeuxAutoritesDeuxObjets);
            ed.WriteMessage("\n  " + BranchementRectiligneRules.UnSeulTerritoireLaPose());
            ed.WriteMessage("\n  "
                + BranchementRectiligneRules.LaPreconditionEstLInverse());

            TypeBranchement type = DemandeTypeBranchement(ed);
            if (!BranchementRectiligneRules.QuestionActive(type))
            {
                ed.WriteMessage("\nQ014 n'est PAS active pour un "
                    + RegardBranchementRules.NomType(type)
                    + " : son parent est Q005=Oui, le branchement FERME. Le controle"
                    + " s'arrete ici, et c'est la precondition qui le veut.");
                ed.WriteMessage("\n  " + RegardBranchementRules.ALaPlace(type));
                return;
            }

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    BilanRectiligne bilan = new BilanRectiligne();
                    bilan.Ouvrages = res.Reperes.Count;
                    bilan.Type = type;

                    // Les reperes d'EGOUT : la fin du parcours, reconnue par ce mode.
                    foreach (string repere in res.Reperes)
                    {
                        string nomBloc = null;
                        ObjectId idSym;
                        if (res.Symboles.TryGetValue(repere, out idSym))
                        {
                            BlockReference bref = tr.GetObject(idSym, OpenMode.ForRead)
                                as BlockReference;
                            if (bref != null) nomBloc = ReseauLecture.NomBloc(tr, bref);
                        }
                        if (BranchementRectiligneRules.EstEgout(repere, nomBloc))
                            bilan.Egouts.Add(repere);
                    }

                    // Les canalisations qui ABOUTISSENT a un egout : c'est le branchement
                    // tel que le plan le donne. Les polylignes sont dans le MEME ordre que
                    // les canaux, ce que Reseau garantit.
                    double tol = BranchementRectiligneRules.ToleranceDeLectureDeg();
                    for (int i = 0; i < res.Canaux.Count; i++)
                    {
                        CanalFilEau canal = res.Canaux[i];
                        if (canal == null) continue;
                        if (!bilan.Egouts.Contains(canal.AvalId)
                            && !bilan.Egouts.Contains(canal.AmontId)) continue;
                        if (i >= res.CanauxIds.Count) continue;

                        Polyline pl = tr.GetObject(res.CanauxIds[i], OpenMode.ForRead)
                            as Polyline;
                        if (pl == null) continue;

                        List<double> pts = new List<double>();
                        List<double> bulges = new List<double>();
                        for (int k = 0; k < pl.NumberOfVertices; k++)
                        {
                            Point2d p = pl.GetPoint2dAt(k);
                            pts.Add(p.X); pts.Add(p.Y);
                            if (k < pl.NumberOfVertices - 1) bulges.Add(pl.GetBulgeAt(k));
                        }

                        int indMax, indTot;
                        TraceMesure t = new TraceMesure
                        {
                            Amont = canal.AmontId,
                            Aval = canal.AvalId,
                            LongueurM = canal.Longueur,
                            DeviationMaxiDeg = BranchementRectiligneRules.DeviationMaxiDeg(
                                pts, bulges, out indMax),
                            DeviationTotaleDeg =
                                BranchementRectiligneRules.DeviationTotaleDeg(
                                    pts, bulges, out indTot),
                            Indeterminees = indMax,
                            Deviations = BranchementRectiligneRules.CompteDesDeviations(
                                pts, bulges, tol),
                            CoudesA90 = BranchementRectiligneRules.CompteDesCoudesA90(
                                pts, bulges)
                        };
                        bilan.Traces.Add(t);
                    }

                    ed.WriteMessage("\n" + BranchementRectiligneRules.Bilan(bilan));

                    if (bilan.Traces.Count == 0)
                    {
                        ed.WriteMessage("\n  Aucune canalisation n'aboutit a un repere"
                            + " d'egout : le branchement n'est pas identifiable sur ce"
                            + " plan, et rien n'est devine. Le repere attendu est"
                            + " « Egout », l'un des "
                            + BranchementRectiligneRules.ReperesDuPlan.Count
                            + " du referentiel.");
                    }

                    foreach (TraceMesure t in bilan.Traces)
                    {
                        ed.WriteMessage("\n  "
                            + BranchementRectiligneRules.LigneTrace(t, tol));

                        int sommets = t.Deviations + t.Indeterminees
                                    + (double.IsNaN(t.DeviationMaxiDeg) ? 0 : 1);
                        VerdictRectiligne v = BranchementRectiligneRules.JugerRectiligne(
                            double.IsNaN(t.DeviationMaxiDeg) ? 0 : t.Deviations,
                            double.IsNaN(t.DeviationMaxiDeg) ? 0 : sommets);
                        ed.WriteMessage("\n    "
                            + BranchementRectiligneRules.NomVerdict(v));
                        ed.WriteMessage("\n    "
                            + BranchementRectiligneRules.Explication(v));
                    }

                    // Les trois seuils du DTU, pour l'AUTRE objet -- dits, jamais
                    // appliques au branchement.
                    ed.WriteMessage("\n"
                        + BranchementRectiligneRules.LeDtuCompteDesCoudesA90);
                    ed.WriteMessage("\n"
                        + BranchementRectiligneRules.LEgoutTrouveSonEmploi());
                    ed.WriteMessage("\n"
                        + BranchementRectiligneRules.LeHomonymeDuBranchement);
                    ed.WriteMessage("\n"
                        + BranchementRectiligneRules.AucunPosteDeDevis);
                    ed.WriteMessage("\n"
                        + BranchementRectiligneRules.UnMotifMortDansLeClassifieur);
                    ed.WriteMessage("\n" + BranchementRectiligneRules.HorsControle);
                    ed.WriteMessage("\n"
                        + BranchementRectiligneRules.PourquoiAucunDessin);

                    tr.Commit();
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage("\nErreur : " + ex.Message);
                    tr.Abort();
                }
            }
        }

        /// <summary>
        /// Contrôle l'**équipement privatif sur le branchement** — Q011, Art. 4.1. Ne
        /// dessine rien, voir
        /// <see cref="EquipementPrivatifRules.PourquoiAucunDessin"/>.
        ///
        /// Ce passage **termine** ce que `COTATION LIMite` avait refusé de faire : il
        /// classe par famille ce que `LimiteProprieteRules.EnAval` ne faisait que lister,
        /// en déléguant chaque reconnaissance à celui qui la porte. Il ne déclare **aucune**
        /// non-conformité : seul le titre de l'article 4.1 est dans les sources.
        /// </summary>
        private static void CoterEquipement(Document doc, Database db, Editor ed)
        {
            // La nature de la question d'abord : c'est ce qui la rend controlable.
            ed.WriteMessage("\n" + EquipementPrivatifRules.UneQuestionDePosition());
            ed.WriteMessage("\n  " + EquipementPrivatifRules.LeMotDeLaFinDeLIMite);
            ed.WriteMessage("\n  "
                + EquipementPrivatifRules.QuatrePreconditionsDansUneSection());
            ed.WriteMessage("\n  "
                + EquipementPrivatifRules.LaPreconditionTrouveeDansLeCode);

            bool autonome = DemandeOuiNon(ed,
                "EU non raccordees (assainissement autonome) ?");
            if (!EquipementPrivatifRules.QuestionActive(TypeBranchement.Inconnu, autonome))
            {
                ed.WriteMessage("\nQ011 est EXCLUE par Q008 : en assainissement autonome,"
                    + " il n'y a pas de branchement sur quoi poser un equipement. C'est sa"
                    + " SEULE exclusivite, et elle n'a aucun parent -- le type de"
                    + " branchement ne la desactive jamais.");
                return;
            }

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    BilanEquipement bilan = new BilanEquipement();
                    bilan.Ouvrages = res.Reperes.Count;

                    // Le nom de bloc de chaque repere, lu une fois pour toutes.
                    Dictionary<string, string> blocs =
                        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    foreach (string repere in res.Reperes)
                    {
                        string nomBloc = null;
                        ObjectId idSym;
                        if (res.Symboles.TryGetValue(repere, out idSym))
                        {
                            BlockReference bref = tr.GetObject(idSym, OpenMode.ForRead)
                                as BlockReference;
                            if (bref != null) nomBloc = ReseauLecture.NomBloc(tr, bref);
                        }
                        blocs[repere] = nomBloc;
                        if (LimiteProprieteRules.EstLimite(repere, nomBloc))
                            bilan.Limites.Add(repere);
                    }

                    // L'aval de CHAQUE regard de limite, par la fonction de LIMite.
                    List<string> amonts = new List<string>();
                    List<string> avals = new List<string>();
                    foreach (CanalFilEau c in res.Canaux)
                    {
                        if (c == null) continue;
                        amonts.Add(c.AmontId);
                        avals.Add(c.AvalId);
                    }

                    List<string> vus = new List<string>();
                    foreach (string limite in bilan.Limites)
                    {
                        foreach (string aval in LimiteProprieteRules.EnAval(
                                     limite, amonts, avals))
                        {
                            if (vus.Contains(aval)) continue;
                            vus.Add(aval);
                            string nomBloc;
                            blocs.TryGetValue(aval, out nomBloc);
                            bilan.Aval.Add(new OuvrageEnAval
                            {
                                Repere = aval,
                                NomBloc = nomBloc,
                                Famille = EquipementPrivatifRules.Famille(aval, nomBloc)
                            });
                        }
                    }

                    ed.WriteMessage("\n" + EquipementPrivatifRules.Bilan(bilan));
                    foreach (string ligne in EquipementPrivatifRules.LignesParFamille(
                                 bilan))
                    {
                        ed.WriteMessage("\n  " + ligne);
                    }

                    VerdictEquipement v = EquipementPrivatifRules.Juger(
                        bilan.Limites.Count, bilan.Aval);
                    ed.WriteMessage("\nQ011 : " + EquipementPrivatifRules.NomVerdict(v));
                    ed.WriteMessage("\n  " + EquipementPrivatifRules.Explication(v));

                    // Le depouillement, et la frontiere avec les autres modes.
                    ed.WriteMessage("\n"
                        + EquipementPrivatifRules.T1SeuleTroisiemeFois());
                    ed.WriteMessage("\n" + EquipementPrivatifRules.HorsControle);
                    ed.WriteMessage("\n"
                        + EquipementPrivatifRules.PourquoiAucunDessin);

                    tr.Commit();
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage("\nErreur : " + ex.Message);
                    tr.Abort();
                }
            }
        }

        /// <summary>
        /// Contrôle la **modification de la partie publique sans autorisation** — Q012,
        /// Art. 4.1 / Art. 10. Ne dessine rien, voir
        /// <see cref="ModificationPubliqueRules.PourquoiAucunDessin"/>.
        ///
        /// Ce passage ne prétend **pas** répondre à Q012 : l'événement est historique et
        /// l'autorisation est administrative. Il relit les étiquettes de branchement que
        /// la commande `BRANCHEMENT` pose sur le calque des observations, et les classe
        /// par **type de raccordement** — les reprises délibérées d'un côté, le piquage
        /// direct de l'autre, parce que celui-là est le **défaut** de l'app.
        /// </summary>
        private static void CoterModification(Document doc, Database db, Editor ed)
        {
            // Le refus d'abord : c'est la premiere chose a dire.
            ed.WriteMessage("\n"
                + ModificationPubliqueRules.UnEvenementEtUnInstantane);
            ed.WriteMessage("\n  "
                + ModificationPubliqueRules.HuitTypesEtLePlusSuspectEstLeDefaut());

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    BilanModification bilan = new BilanModification();

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId,
                                                             OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);

                    foreach (ObjectId id in btr)
                    {
                        Entity ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                        if (ent == null) continue;
                        if (!string.Equals(ent.Layer, CalquesArod.Observations,
                                           StringComparison.OrdinalIgnoreCase)) continue;

                        string texte = null;
                        MText mt = ent as MText;
                        if (mt != null) texte = mt.Text;
                        else
                        {
                            DBText dt = ent as DBText;
                            if (dt != null) texte = dt.TextString;
                            else
                            {
                                MLeader ml = ent as MLeader;
                                if (ml != null && ml.MText != null) texte = ml.MText.Text;
                            }
                        }
                        if (string.IsNullOrWhiteSpace(texte)) continue;
                        bilan.Annotations++;

                        if (!ModificationPubliqueRules.EstLibelleDeBranchement(texte))
                            continue;
                        bilan.Branchements.Add(new BranchementLu
                        {
                            Libelle = texte,
                            Numero = ModificationPubliqueRules.LireNumero(texte),
                            Type = ModificationPubliqueRules.LireRaccordement(texte)
                        });
                    }

                    ed.WriteMessage("\n" + ModificationPubliqueRules.Bilan(bilan));
                    foreach (string ligne in ModificationPubliqueRules.LignesParType(
                                 bilan))
                    {
                        ed.WriteMessage("\n  " + ligne);
                    }

                    VerdictModification v = ModificationPubliqueRules.Juger(
                        bilan.Branchements);
                    ed.WriteMessage("\nQ012 : "
                        + ModificationPubliqueRules.NomVerdict(v));
                    ed.WriteMessage("\n  " + ModificationPubliqueRules.Explication(v));

                    // Le depouillement, et ce que l'article reunit.
                    ed.WriteMessage("\n"
                        + ModificationPubliqueRules.LaCharniereEntreDeuxArticles());
                    ed.WriteMessage("\n"
                        + ModificationPubliqueRules.PourUneFoisLaMajorite());
                    ed.WriteMessage("\n"
                        + ModificationPubliqueRules.DeuxSourcesDeuxLibelles);
                    ed.WriteMessage("\n"
                        + ModificationPubliqueRules.LeBrouillonT3TroisiemeFois());
                    ed.WriteMessage("\n"
                        + ModificationPubliqueRules
                              .ModifierEtSupprimerSontUnSeulArticle);
                    ed.WriteMessage("\n" + ModificationPubliqueRules.HorsControle);
                    ed.WriteMessage("\n"
                        + ModificationPubliqueRules.PourquoiAucunDessin);

                    tr.Commit();
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage("\nErreur : " + ex.Message);
                    tr.Abort();
                }
            }
        }

        /// <summary>
        /// Contrôle les **défauts sur le branchement** — Q013, Art. 10. Ne dessine rien,
        /// voir <see cref="DefautsBranchementRules.PourquoiAucunDessin"/>.
        ///
        /// Ce passage ne **remplace pas** la commande `DEFAUT`, qui pose les annotations :
        /// il les **relit**, en déléguant entièrement la lecture à `ItvRules`, et classe
        /// les treize désordres par **portée** — onze situables, un lié à un ouvrage, et
        /// l'absence qui définit la frontière. Il ne les **situe** pas, et dit pourquoi.
        /// </summary>
        private static void CoterDefauts(Document doc, Database db, Editor ed)
        {
            // Le fond d'abord : ce que l'article 10 decide vraiment.
            ed.WriteMessage("\n"
                + DefautsBranchementRules.LaFrontiereDecideSiCEstChiffrable());
            ed.WriteMessage("\n  "
                + DefautsBranchementRules.OnzeSeLocalisentUnNePeutPas());

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    BilanDefauts bilan = new BilanDefauts();

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId,
                                                             OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);

                    foreach (ObjectId id in btr)
                    {
                        Entity ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                        if (ent == null) continue;
                        if (!string.Equals(ent.Layer, CalquesArod.Observations,
                                           StringComparison.OrdinalIgnoreCase)) continue;

                        string texte = null;
                        MText mt = ent as MText;
                        if (mt != null) texte = mt.Text;
                        else
                        {
                            DBText dt = ent as DBText;
                            if (dt != null) texte = dt.TextString;
                            else
                            {
                                MLeader ml = ent as MLeader;
                                if (ml != null && ml.MText != null) texte = ml.MText.Text;
                            }
                        }
                        if (string.IsNullOrWhiteSpace(texte)) continue;

                        // Les libelles de BRANCHEMENT sont sur le MEME calque : ils ne
                        // sont pas des desordres, et COTATION MODification les traite.
                        if (ModificationPubliqueRules.EstLibelleDeBranchement(texte))
                            continue;

                        bilan.Annotations++;
                        bilan.Lignes.AddRange(
                            DefautsBranchementRules.LireAnnotation(texte));
                    }

                    ed.WriteMessage("\n" + DefautsBranchementRules.Bilan(bilan));
                    foreach (string ligne in DefautsBranchementRules.LignesParPortee(
                                 bilan))
                    {
                        ed.WriteMessage("\n  " + ligne);
                    }

                    VerdictDefauts v = DefautsBranchementRules.Juger(
                        bilan.Annotations, bilan.Lignes);
                    ed.WriteMessage("\nQ013 : " + DefautsBranchementRules.NomVerdict(v));
                    ed.WriteMessage("\n  " + DefautsBranchementRules.Explication(v));

                    // Le cote de la limite reste non determinable, et c'est dit.
                    ed.WriteMessage("\n  " + DefautsBranchementRules.NomCote(
                        CoteDeLaLimite.NonDeterminable));
                    ed.WriteMessage("\n    Ce qui serait chiffrable : "
                        + DefautsBranchementRules.NomCote(CoteDeLaLimite.Privee));
                    ed.WriteMessage("\n    Ce qui ne l'est pas : "
                        + DefautsBranchementRules.NomCote(CoteDeLaLimite.Publique));

                    // Le constat de fond sur les cles, et la frontiere avec les autres.
                    ed.WriteMessage("\n"
                        + DefautsBranchementRules.LesClesNeSontPasPortables);
                    ed.WriteMessage("\n" + DefautsBranchementRules.HorsControle);
                    ed.WriteMessage("\n"
                        + DefautsBranchementRules.PourquoiAucunDessin);

                    tr.Commit();
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage("\nErreur : " + ex.Message);
                    tr.Abort();
                }
            }
        }

        /// <summary>
        /// Contrôle l'**étude jusqu'au branchement** — la question que **trois** territoires
        /// posent et que le modèle canonique T1 ne contient pas. Ne dessine rien, voir
        /// <see cref="EtudeJusquAuBranchementRules.PourquoiAucunDessin"/>.
        ///
        /// Il mesure jusqu'où le **dessin** va, en réutilisant les deux reconnaisseurs déjà
        /// écrits — la boîte par `LimiteProprieteRules`, l'égout par
        /// `BranchementRectiligneRules` — et nomme l'écart : le dessin n'est pas l'étude.
        /// </summary>
        private static void CoterEtude(Document doc, Database db, Editor ed)
        {
            // La nature de la question d'abord, et ce qu'elle prouve.
            ed.WriteMessage("\n"
                + EtudeJusquAuBranchementRules.UneQuestionSurLePerimetre());
            ed.WriteMessage("\n  "
                + EtudeJusquAuBranchementRules.SeptMotsTroisOrthographes());
            ed.WriteMessage("\n  "
                + EtudeJusquAuBranchementRules.LApostropheDeT10DepasseLePlafond);

            string territoire = DemandeTerritoire(ed);
            TerritoireEtude t = EtudeJusquAuBranchementRules.Trouver(territoire);
            if (t == null && !string.IsNullOrEmpty(territoire))
            {
                ed.WriteMessage("\n« " + territoire + " » ne pose pas cette question :"
                    + " seuls " + EtudeJusquAuBranchementRules.CombienLaPosent()
                    + " territoires la posent, et T1 n'en est pas. Le releve suit quand"
                    + " meme, parce que le bord du dessin se mesure de toute facon.");
            }

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    BilanEtude bilan = new BilanEtude();
                    bilan.Ouvrages = res.Reperes.Count;
                    bilan.Territoire = territoire;

                    List<string> egouts = new List<string>();
                    foreach (string repere in res.Reperes)
                    {
                        string nomBloc = null;
                        ObjectId idSym;
                        if (res.Symboles.TryGetValue(repere, out idSym))
                        {
                            BlockReference bref = tr.GetObject(idSym, OpenMode.ForRead)
                                as BlockReference;
                            if (bref != null) nomBloc = ReseauLecture.NomBloc(tr, bref);
                        }
                        if (BranchementRectiligneRules.EstEgout(repere, nomBloc))
                        {
                            bilan.Egouts++;
                            egouts.Add(repere);
                        }
                        else if (LimiteProprieteRules.EstLimite(repere, nomBloc))
                        {
                            bilan.Limites++;
                        }
                    }

                    foreach (CanalFilEau c in res.Canaux)
                    {
                        if (c == null) continue;
                        if (egouts.Contains(c.AvalId) || egouts.Contains(c.AmontId))
                            bilan.CanauxVersEgout++;
                    }

                    ed.WriteMessage("\n" + EtudeJusquAuBranchementRules.Bilan(bilan));

                    ExtensionDuDessin e = EtudeJusquAuBranchementRules.Juger(
                        bilan.Limites, bilan.Egouts, bilan.CanauxVersEgout);
                    ed.WriteMessage("\n  " + EtudeJusquAuBranchementRules.Explication(e));

                    VerdictEtude v = EtudeJusquAuBranchementRules.Juger(territoire, e);
                    ed.WriteMessage("\nLa question : "
                        + EtudeJusquAuBranchementRules.NomVerdict(v));

                    // Les quatre autorites, et l'ecart central.
                    ed.WriteMessage("\n"
                        + EtudeJusquAuBranchementRules
                              .QuatreAutoritesEtDeuxInterdits());
                    ed.WriteMessage("\n"
                        + EtudeJusquAuBranchementRules.LeDessinNestPasLEtude);
                    ed.WriteMessage("\n" + EtudeJusquAuBranchementRules.HorsControle);
                    ed.WriteMessage("\n"
                        + EtudeJusquAuBranchementRules.PourquoiAucunDessin);

                    tr.Commit();
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage("\nErreur : " + ex.Message);
                    tr.Abort();
                }
            }
        }

        /// <summary>
        /// Contrôle l'**EU en contrebas de l'égout** — le constat `eu_contrebas_egout`,
        /// que les **treize** territoires posent, sous **six** intitulés d'article
        /// différents.
        ///
        /// Le mode compare deux **profondeurs** déjà cotées au plan : la plus grande du
        /// côté privé, et celle de la conduite publique. Une profondeur plus grande est
        /// un fil d'eau plus bas, donc un point privé plus profond que l'égout ne peut
        /// pas s'écouler gravitairement. La réserve que cette comparaison impose est
        /// dite à chaque passage, voir
        /// <see cref="ContrebasEgoutRules.LaMesureEstUneDifferenceDeProfondeur"/>.
        ///
        /// **T8 et T9 sont traités à part** : leur libellé dit « en contrebas de la
        /// VOIRIE », qui n'est pas la même mesure, et se juge à l'ÉTAGE.
        ///
        /// Ne dessine rien, voir
        /// <see cref="ContrebasEgoutRules.PourquoiAucunDessin"/>.
        /// </summary>
        private static void CoterContrebas(Document doc, Database db, Editor ed)
        {
            ed.WriteMessage("\n" + ContrebasEgoutRules.UneQuestionSixIntitules());

            string code = DemandeTerritoire(ed);
            TerritoireContrebas t = ContrebasEgoutRules.Territoire(code);
            if (t == null)
            {
                ed.WriteMessage("\n« " + (string.IsNullOrEmpty(code) ? "aucun" : code)
                    + " » n'est pas au releve de ce constat : les "
                    + ContrebasEgoutRules.NbTerritoiresAuTotal
                    + " territoires de l'index le posent tous, et T3 n'y est pas -- son"
                    + " onglet est un brouillon. Le releve suit quand meme : la"
                    + " comparaison des profondeurs se fait de toute facon, c'est"
                    + " l'ARTICLE qui manquera.");
            }
            else
            {
                ed.WriteMessage("\n" + ContrebasEgoutRules.Description(t));
            }

            // La question de T8 et T9 n'est pas celle des onze autres.
            bool voirie = t != null && t.Reference == ReferenceDuContrebas.Voirie;
            if (voirie)
                ed.WriteMessage("\n"
                    + ContrebasEgoutRules.PourquoiLaVoirieEstAutreChose());

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    if (voirie) { JugerParLesEtages(tr, db, ed); }

                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    int verrous;
                    List<OuvrageFilEau> ouvrages = res.Ouvrages(tr, out verrous);

                    // La conduite publique, par la reconnaissance DELEGUEE a RECTiligne.
                    string repereEgout = null;
                    double profEgout = double.NaN;
                    foreach (string repere in res.Reperes)
                    {
                        string nomBloc = null;
                        ObjectId idSym;
                        if (res.Symboles.TryGetValue(repere, out idSym))
                        {
                            BlockReference bref = tr.GetObject(idSym, OpenMode.ForRead)
                                as BlockReference;
                            if (bref != null) nomBloc = ReseauLecture.NomBloc(tr, bref);
                        }
                        if (!ContrebasEgoutRules.EstLaConduitePublique(repere, nomBloc))
                            continue;
                        double p = Profondeur(ouvrages, repere);
                        // Le repere d'egout COTE l'emporte sur un repere sans profondeur.
                        if (repereEgout == null || (double.IsNaN(profEgout)
                                                    && !double.IsNaN(p)))
                        {
                            repereEgout = repere;
                            profEgout = p;
                        }
                    }

                    if (repereEgout == null)
                    {
                        ed.WriteMessage("\nAUCUN REPERE DE CONDUITE PUBLIQUE AU PLAN, DONC"
                            + " AUCUNE REFERENCE. La comparaison demande les DEUX"
                            + " profondeurs ; sans l'egout, il n'y a pas de contrebas a"
                            + " constater -- et ce n'est pas une absence d'egout sur le"
                            + " terrain, c'est une absence au dessin. COTATION ETUde dit"
                            + " jusqu'ou le trait va.");
                        ed.WriteMessage("\n" + ContrebasEgoutRules.LeCorpusNeChiffreRien());
                        tr.Commit();
                        return;
                    }

                    // Le point prive le PLUS PROFOND : s'il passe, tous passent.
                    string repereEu = null;
                    double profEu = double.NaN;
                    foreach (OuvrageFilEau o in ouvrages)
                    {
                        if (o == null || o.Id == null) continue;
                        if (string.Equals(o.Id, repereEgout,
                                          StringComparison.OrdinalIgnoreCase)) continue;
                        if (double.IsNaN(o.Profondeur)) continue;
                        if (double.IsNaN(profEu) || o.Profondeur > profEu)
                        {
                            profEu = o.Profondeur;
                            repereEu = o.Id;
                        }
                    }

                    BilanContrebas bilan = new BilanContrebas
                    {
                        RepereEu = repereEu,
                        RepereReference = repereEgout,
                        ProfondeurEu = profEu,
                        ProfondeurReference = profEgout,
                        Territoire = t
                    };
                    bilan.Verdict = ContrebasEgoutRules.Juger(profEu, profEgout);

                    ed.WriteMessage("\n" + ContrebasEgoutRules.Bilan(bilan));

                    if (bilan.Verdict == VerdictContrebas.NonControlable)
                    {
                        ed.WriteMessage("\n  Profondeur manquante "
                            + (double.IsNaN(profEu) ? "du cote prive" : string.Empty)
                            + (double.IsNaN(profEu) && double.IsNaN(profEgout)
                               ? " et " : string.Empty)
                            + (double.IsNaN(profEgout) ? "a " + repereEgout : string.Empty)
                            + " : une profondeur absente n'est pas un contrebas. Lance"
                            + " FILEAU pour les caler, puis COTATION Profondeurs.");
                    }
                    else
                    {
                        ed.WriteMessage("\n  Le point prive le plus profond est "
                            + repereEu + " : s'il s'ecoule, tous s'ecoulent.");
                        ed.WriteMessage("\n  "
                            + ContrebasEgoutRules.LaMesureEstUneDifferenceDeProfondeur());
                    }

                    if (bilan.Verdict == VerdictContrebas.EnContrebas)
                        ed.WriteMessage("\n" + ContrebasEgoutRules.AucunPrixAuBordereau());

                    ed.WriteMessage("\n" + ContrebasEgoutRules.LeCorpusNeChiffreRien());
                    ed.WriteMessage("\n" + ContrebasEgoutRules.PourquoiAucunDessin());

                    tr.Commit();
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage("\nErreur : " + ex.Message);
                    tr.Abort();
                }
            }
        }

        /// <summary>
        /// La question de T8 et T9, jugée sur les étages **déclarés** du dessin. Le
        /// jugement est délégué à <see cref="ContrebasEgoutRules.JugerParLEtage"/>, qui
        /// lui-même délègue la lecture du niveau à `EtageRules`.
        /// </summary>
        private static void JugerParLesEtages(Transaction tr, Database db, Editor ed)
        {
            List<Etage> etages = EtageStore.Lire(tr, db);
            if (etages.Count == 0)
            {
                ed.WriteMessage("\nAUCUN ETAGE DECLARE, DONC AUCUN NIVEAU A JUGER. La"
                    + " question de ce territoire porte sur le niveau de"
                    + " l'INSTALLATION, et ce niveau se declare par la commande ETAGE --"
                    + " il n'est pas deductible du trace. Le calque A220-MURS SSOL"
                    + " signale bien un sous-sol quand il est rempli, mais un contour de"
                    + " mur n'est pas un niveau d'appareil sanitaire.");
                return;
            }

            int sous = 0;
            foreach (Etage e in EtageRules.Trier(etages))
            {
                VerdictVoirie v = ContrebasEgoutRules.JugerParLEtage(e.Nom);
                if (v == VerdictVoirie.SousLaVoirie) sous++;
                ed.WriteMessage("\n  " + EtageRules.Libelle(e) + " -- "
                    + ContrebasEgoutRules.NomVerdictVoirie(v));
            }
            ed.WriteMessage("\n  " + sous + " niveau(x) sous la voirie sur "
                + etages.Count + " declare(s)"
                + (sous > 0
                   ? " : la question se pose, et c'est la presence d'un dispositif"
                     + " anti-refoulement qui y repond -- le plan ne porte aucun symbole"
                     + " pour ce dispositif, donc le constat se fait sur site."
                   : " : aucun niveau negatif, la question ne se pose pas par l'etage."));
        }

        /// <summary>
        /// Contrôle la **protection contre le reflux** — le constat
        /// `anti_refoulement_contrebas`, que les **treize** territoires posent, en
        /// **cinq** questions distinctes dont aucun ne pose toutes sauf VGP.
        ///
        /// Le mode ne répond pas à la place du règlement : il dresse le **tableau** de ce
        /// que le territoire demande et de ce que le plan peut en dire, famille par
        /// famille. Deux des cinq n'ont aucun symbole au gabarit, une est déjà répondue
        /// par `COTATION SOL`, et les deux autres se lisent sur ce qui est **déjà** posé
        /// — les niveaux par `ETAGE`, les fuites par `DEFAUT`.
        ///
        /// Ne dessine rien, voir
        /// <see cref="AntiRefoulementRules.PourquoiAucunDessin"/>.
        /// </summary>
        private static void CoterAntiRefoulement(Document doc, Database db, Editor ed)
        {
            ed.WriteMessage("\n" + AntiRefoulementRules.OnzeTitresConvergent());

            string code = DemandeTerritoire(ed);
            TerritoireReflux t = AntiRefoulementRules.Territoire(code);
            if (t == null)
            {
                ed.WriteMessage("\n« " + (string.IsNullOrEmpty(code) ? "aucun" : code)
                    + " » n'est pas au releve de ce constat : les "
                    + AntiRefoulementRules.NbTerritoiresAuTotal
                    + " territoires de l'index le posent tous, et T3 n'y est pas -- son"
                    + " onglet est un brouillon. Le releve du dessin suit quand meme,"
                    + " mais SANS dire quelles questions sont posees : elles varient"
                    + " d'un territoire a l'autre, et c'est tout le sujet.");
            }
            else
            {
                ed.WriteMessage("\n" + t.Code + " pose la question sous " + t.Article
                    + " (« " + t.Titre + " ») et y met "
                    + t.Questions.Count + " des 5 questions de la famille.");
                if (!t.Questions.Contains(QuestionDuReflux.Dispositif))
                    ed.WriteMessage("\n"
                        + AntiRefoulementRules.T1NePosePasLaQuestionDeSonTitre());
                if (t.Questions.Contains(QuestionDuReflux.EtancheiteInterieure))
                    ed.WriteMessage("\n"
                        + AntiRefoulementRules.LeConstatVingtSeptEstVide());
            }

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    BilanReflux bilan = new BilanReflux { Territoire = t };

                    // 1. Les niveaux declares : le DECLENCHEUR du dispositif.
                    List<Etage> etages = EtageStore.Lire(tr, db);
                    bilan.NiveauxDeclares = etages.Count;
                    foreach (Etage e in EtageRules.Trier(etages))
                    {
                        if (ContrebasEgoutRules.JugerParLEtage(e.Nom)
                            == VerdictVoirie.SousLaVoirie) bilan.NiveauxSousLaVoirie++;
                    }

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId,
                                                             OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);

                    foreach (ObjectId id in btr)
                    {
                        Entity ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                        if (ent == null) continue;

                        // 2. Les ouvrages de sol, par la reconnaissance de SOL -- et
                        // les dispositifs de refoulement, par la charte etendue.
                        BlockReference bref = ent as BlockReference;
                        if (bref != null)
                        {
                            string nb = ReseauLecture.NomBloc(tr, bref);
                            if (SiphonSolRules.EstOuvrageDeSol(nb))
                                bilan.OuvragesDeSol++;
                            ObjetDeConstat oc = SymbolesConstatsRules.Objet(nb);
                            if (oc == ObjetDeConstat.PosteDeRelevage
                                || oc == ObjetDeConstat.ClapetAntiRefoulement)
                                bilan.DispositifsDeRefoulement++;
                            continue;
                        }

                        // 3. Les annotations de fuite, sur le calque des observations.
                        if (!string.Equals(ent.Layer, CalquesArod.Observations,
                                           StringComparison.OrdinalIgnoreCase)) continue;

                        string texte = null;
                        MText mt = ent as MText;
                        if (mt != null) texte = mt.Text;
                        else
                        {
                            DBText dt = ent as DBText;
                            if (dt != null) texte = dt.TextString;
                            else
                            {
                                MLeader ml = ent as MLeader;
                                if (ml != null && ml.MText != null) texte = ml.MText.Text;
                            }
                        }
                        if (string.IsNullOrWhiteSpace(texte)) continue;
                        if (ModificationPubliqueRules.EstLibelleDeBranchement(texte))
                            continue;
                        if (texte.IndexOf("fuit", StringComparison.OrdinalIgnoreCase) >= 0
                            || texte.IndexOf("etanch", StringComparison.OrdinalIgnoreCase) >= 0
                            || texte.IndexOf("infiltrat", StringComparison.OrdinalIgnoreCase) >= 0)
                            bilan.AnnotationsDeFuite++;
                    }

                    ed.WriteMessage("\n" + AntiRefoulementRules.Bilan(bilan));

                    // Le tableau : une ligne par famille.
                    foreach (QuestionDuReflux q in AntiRefoulementRules.LesCinq())
                    {
                        ReponseDuPlan r = AntiRefoulementRules.Repondre(t, q, bilan);
                        ed.WriteMessage("\n  " + AntiRefoulementRules.NomQuestion(q)
                            + " -- " + AntiRefoulementRules.NomReponse(r)
                            + " [" + AntiRefoulementRules.CombienPosent(q)
                            + "/" + AntiRefoulementRules.NbTerritoiresAuTotal
                            + " territoires]");
                    }

                    if (bilan.NiveauxSousLaVoirie > 0)
                        ed.WriteMessage("\n  " + bilan.NiveauxSousLaVoirie
                            + " niveau(x) sous la voirie : le declencheur de la question"
                            + " du dispositif est LA. Ce qui y repond -- le clapet ou le"
                            + " relevage -- se lit desormais au plan : "
                            + bilan.DispositifsDeRefoulement + " dispositif(s) lu(s).");

                    ed.WriteMessage("\n"
                        + AntiRefoulementRules.LeRelevageEstEntreALaCharte());
                    ed.WriteMessage("\n" + AntiRefoulementRules.UneFamilleHorsDuPlan());
                    ed.WriteMessage("\n"
                        + AntiRefoulementRules.TroisReconnaissancesDeleguees());
                    ed.WriteMessage("\n" + AntiRefoulementRules.PourquoiAucunDessin());

                    tr.Commit();
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage("\nErreur : " + ex.Message);
                    tr.Abort();
                }
            }
        }

        /// <summary>
        /// Contrôle le **nombre de branchements** — le constat `nombre_branchements`,
        /// clé canonique `Q038`, que les **treize** territoires posent en **dix**
        /// libellés et **huit** unités de compte.
        ///
        /// Le mode **demande le territoire avant de compter**, et c'est le point : six
        /// des huit unités ne sont pas au plan, et un compte obtenu sans savoir par quoi
        /// diviser ne répond à aucune question. Quand l'unité est le type d'effluent ou
        /// de réseau, le compte se fait — la nature est dans le calque — et la tension
        /// que `COTATION BPE` avait signalée se dissout.
        ///
        /// Ne dessine rien, voir
        /// <see cref="NombreBranchementsRules.PourquoiAucunDessin"/>.
        /// </summary>
        private static void CoterNombre(Document doc, Database db, Editor ed)
        {
            ed.WriteMessage("\n" + NombreBranchementsRules.HuitUnitesDeuxLisibles());
            ed.WriteMessage("\n"
                + NombreBranchementsRules.TroisFormesEtUnSeulDoubleSens());

            string code = DemandeTerritoire(ed);
            TerritoireNombre t = NombreBranchementsRules.Territoire(code);
            if (t == null)
            {
                ed.WriteMessage("\n« " + (string.IsNullOrEmpty(code) ? "aucun" : code)
                    + " » n'est pas au releve de ce constat : les "
                    + NombreBranchementsRules.NbTerritoiresAuTotal
                    + " territoires de l'index le posent tous, et T3 n'y est pas -- son"
                    + " onglet est un brouillon. Le compte par NATURE suit quand meme,"
                    + " mais rien ne dira s'il repond a la question posee : c'est l'unite"
                    + " qui en decide.");
            }
            else
            {
                ed.WriteMessage("\n" + t.Code + " pose la question sous " + t.Article
                    + " (« " + t.Titre + " ») en " + t.Libelles.Count
                    + " libelle(s), et compte par " +
                    NombreBranchementsRules.NomUnite(t.Unites[0])
                    + (t.Unites.Count > 1 ? " (et " + (t.Unites.Count - 1) + " autre(s))"
                                          : string.Empty) + " :");
                foreach (string l in t.Libelles)
                    ed.WriteMessage("\n  « " + l + " »");
                foreach (UniteDuCompte u in t.Unites)
                {
                    string pourquoi = NombreBranchementsRules.PourquoiHorsDuPlan(u);
                    ed.WriteMessage("\n  " + NombreBranchementsRules.NomUnite(u)
                        + (pourquoi == null ? " -- LISIBLE AU PLAN" : " -- " + pourquoi));
                }
                foreach (FormeDeLaQuestion f in t.Formes)
                    ed.WriteMessage("\n  forme : "
                        + NombreBranchementsRules.NomForme(f));
            }

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    BilanNombre bilan = new BilanNombre { Territoire = t };

                    // Les boites : reconnaissance DELEGUEE a LIMite, comme chez BPE.
                    List<string> boites = new List<string>();
                    foreach (string repere in res.Reperes)
                    {
                        string nomBloc = null;
                        ObjectId id;
                        if (res.Symboles.TryGetValue(repere, out id))
                        {
                            BlockReference bref = tr.GetObject(id, OpenMode.ForRead)
                                as BlockReference;
                            if (bref != null) nomBloc = ReseauLecture.NomBloc(tr, bref);
                        }
                        if (LimiteProprieteRules.EstLimite(repere, nomBloc))
                            boites.Add(repere);
                    }

                    // La NATURE de chaque boite, lue dans les XData des canaux qui y
                    // arrivent -- la meme voie que COTATION BPE.
                    foreach (string b in boites)
                    {
                        bool eu = false, ep = false, lue = false;
                        for (int i = 0; i < res.Canaux.Count; i++)
                        {
                            CanalFilEau c = res.Canaux[i];
                            if (!string.Equals(c.AvalId, b, StringComparison.OrdinalIgnoreCase)
                                && !string.Equals(c.AmontId, b,
                                                  StringComparison.OrdinalIgnoreCase))
                                continue;
                            if (i >= res.CanauxIds.Count) continue;
                            Entity ent = tr.GetObject(res.CanauxIds[i], OpenMode.ForRead)
                                as Entity;
                            if (ent == null) continue;
                            PipeType pt; double d; string mat; Situation sit;
                            if (!PipeCommands.LireXData(ent, out pt, out d, out mat,
                                                        out sit)) continue;
                            lue = true;
                            if (pt == PipeType.EauxUsees) eu = true;
                            else if (pt == PipeType.EauxPluviales) ep = true;
                        }
                        if (!lue) { bilan.NatureNonLue++; continue; }
                        if (eu) bilan.BranchementsEu++;
                        if (ep) bilan.BranchementsEp++;
                    }

                    bilan.Verdict = NombreBranchementsRules.Juger(
                        t, bilan.BranchementsEu, bilan.BranchementsEp);
                    ed.WriteMessage("\n" + NombreBranchementsRules.Bilan(bilan));

                    if (bilan.NatureNonLue > 0)
                        ed.WriteMessage("\n  " + bilan.NatureNonLue
                            + " boite(s) sans nature lisible : la nature est dans les"
                            + " XData du canal, et sans elle le compte par effluent est"
                            + " incomplet. Elle n'est PAS devinee -- COTATION Diametres"
                            + " et RESEAU la posent.");

                    if (bilan.Verdict == VerdictNombre.UniteHorsDuPlan)
                        ed.WriteMessage("\n  Le compte ci-dessus est EXACT, et il ne"
                            + " repond pas a la question de ce territoire : son unite"
                            + " n'est pas au plan. La question se repond au dossier.");

                    ed.WriteMessage("\n" + NombreBranchementsRules.LaTensionQ038SeDissout());
                    ed.WriteMessage("\n" + NombreBranchementsRules.PourquoiAucunDessin());

                    tr.Commit();
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage("\nErreur : " + ex.Message);
                    tr.Abort();
                }
            }
        }

        /// <summary>
        /// Contrôle le **branchement clandestin** — le constat `branchement_clandestin`,
        /// que **deux** territoires seulement posent, CPS et VGP, chacun avec un article
        /// dont le titre porte le mot.
        ///
        /// Le mode ne rend **jamais** un verdict de clandestinité : « clandestin » est
        /// l'absence d'une autorisation, et deux branchements, l'un régulier et l'autre
        /// non, peuvent être le même dessin. Il **désigne des candidats** — un
        /// raccordement qui atteint le réseau public sans boîte à son amont — à vérifier
        /// au dossier. Voir
        /// <see cref="BranchementClandestinRules.ClandestinNEstPasUneGeometrie"/>.
        ///
        /// Ne dessine rien, et ici la raison est de fond : annoter « clandestin » sur un
        /// plan inscrirait au dessin une qualification qu'il ne peut pas établir.
        /// </summary>
        private static void CoterClandestin(Document doc, Database db, Editor ed)
        {
            ed.WriteMessage("\n"
                + BranchementClandestinRules.ClandestinNEstPasUneGeometrie());
            ed.WriteMessage("\n"
                + BranchementClandestinRules.DeuxEchellesDUneMemeAbsence());

            string code = DemandeTerritoire(ed);
            TerritoireClandestin t = BranchementClandestinRules.Territoire(code);
            if (t == null)
                ed.WriteMessage("\n" + BranchementClandestinRules.HorsDesDeux(code));
            else
                ed.WriteMessage("\n" + t.Code + " pose « "
                    + BranchementClandestinRules.LibelleUnique + " » sous " + t.Article
                    + " (« " + t.Titre + " »).");

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    BilanClandestin bilan = new BilanClandestin { Territoire = t };

                    // Les boites et les reperes de reseau public : les DEUX
                    // reconnaissances sont deleguees -- LIMite pour l'une, RECTiligne
                    // pour l'autre, via ContrebasEgoutRules.
                    List<string> boites = new List<string>();
                    List<string> publics = new List<string>();
                    foreach (string repere in res.Reperes)
                    {
                        string nomBloc = null;
                        ObjectId id;
                        if (res.Symboles.TryGetValue(repere, out id))
                        {
                            BlockReference bref = tr.GetObject(id, OpenMode.ForRead)
                                as BlockReference;
                            if (bref != null) nomBloc = ReseauLecture.NomBloc(tr, bref);
                        }
                        if (ContrebasEgoutRules.EstLaConduitePublique(repere, nomBloc))
                            publics.Add(repere);
                        else if (LimiteProprieteRules.EstLimite(repere, nomBloc))
                            boites.Add(repere);
                    }
                    bilan.Boites = boites.Count;

                    // Chaque canalisation qui aboutit au reseau public : la boite est-elle
                    // a son autre bout, ou a defaut quelque part sur le parcours amont ?
                    foreach (CanalFilEau c in res.Canaux)
                    {
                        if (c == null) continue;
                        bool versPublic = publics.Contains(c.AvalId ?? string.Empty)
                                       || publics.Contains(c.AmontId ?? string.Empty);
                        if (!versPublic) continue;
                        bilan.RaccordementsAuPublic++;

                        string autreBout = publics.Contains(c.AvalId ?? string.Empty)
                            ? c.AmontId : c.AvalId;
                        if (!boites.Contains(autreBout ?? string.Empty))
                            bilan.SansBoiteEnAmont++;
                    }

                    bilan.Verdict = BranchementClandestinRules.Juger(
                        bilan.Boites, bilan.RaccordementsAuPublic,
                        bilan.SansBoiteEnAmont);
                    ed.WriteMessage("\n" + BranchementClandestinRules.Bilan(bilan));

                    if (BranchementClandestinRules.DesigneUnCandidat(bilan.Verdict))
                        ed.WriteMessage("\n"
                            + BranchementClandestinRules.PourquoiLaBoiteSertDIndice());
                    else if (bilan.Verdict == VerdictClandestin.AucunRaccordementLu)
                        ed.WriteMessage("\n  Aucun repere de reseau public au plan : il"
                            + " n'y a donc aucun raccordement a qualifier, et ce n'est"
                            + " pas une absence de branchement sur le terrain -- c'est"
                            + " une absence au dessin. COTATION ETUde dit jusqu'ou le"
                            + " trait va.");

                    ed.WriteMessage("\n"
                        + BranchementClandestinRules.PourquoiAucunDessin());

                    tr.Commit();
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage("\nErreur : " + ex.Message);
                    tr.Abort();
                }
            }
        }

        /// <summary>
        /// Contrôle les **réseaux publics sous emprise privée** — le constat
        /// `reseaux_publics_emprise_privee`, le **plus rare de tout l'index** : un seul
        /// territoire, CPS, `ARTICLE 65`.
        ///
        /// La question a trois termes et **un seul se lit** : l'emprise, portée par
        /// `A002-CADASTRE`. Le mode teste donc l'appartenance des repères du réseau
        /// public à cette emprise — la première moitié de la question — et laisse les
        /// deux autres tiers à ce qu'ils sont : hors du dessin. Voir
        /// <see cref="EmprisePriveeRules.TroisTermesUnSeulLisible"/>.
        ///
        /// Ne dessine rien, voir <see cref="EmprisePriveeRules.PourquoiAucunDessin"/>.
        /// </summary>
        private static void CoterEmprise(Document doc, Database db, Editor ed)
        {
            ed.WriteMessage("\n" + EmprisePriveeRules.LePlusRareDeLIndex());
            ed.WriteMessage("\n" + EmprisePriveeRules.LesTroisTermesSeLisent());

            string code = DemandeTerritoire(ed);
            if (!EmprisePriveeRules.Pose(code))
                ed.WriteMessage("\n« " + (string.IsNullOrEmpty(code) ? "aucun" : code)
                    + " » ne pose pas cette question : "
                    + EmprisePriveeRules.TerritoireUnique + " est le seul des "
                    + EmprisePriveeRules.NbTerritoiresAuTotal + ". Le test"
                    + " d'appartenance suit quand meme -- un reseau public sous emprise"
                    + " privee est un fait de plan avant d'etre une question --, mais"
                    + " AUCUN article ne sera cite.");
            else
                ed.WriteMessage("\n" + EmprisePriveeRules.TerritoireUnique + " pose « "
                    + EmprisePriveeRules.LibelleUnique + " » sous "
                    + EmprisePriveeRules.ArticleUnique + " (« "
                    + EmprisePriveeRules.TitreUnique + " »).");

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    BilanEmprise bilan = new BilanEmprise();

                    // L'emprise : les sommets des polylignes du calque cadastral, a plat.
                    // Le calque est celui de MATerialisation, par delegation.
                    List<double> sommets = new List<double>();
                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId,
                                                             OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);
                    foreach (ObjectId id in btr)
                    {
                        Entity ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                        if (ent == null) continue;
                        if (!string.Equals(ent.Layer,
                                           MaterialisationRules.CalqueDuFond(),
                                           StringComparison.OrdinalIgnoreCase)) continue;
                        bilan.FondPresent = true;
                        bilan.EntitesDuFond++;
                        Polyline pl = ent as Polyline;
                        if (pl == null || sommets.Count > 0) continue;
                        // La PREMIERE polyligne fait l'emprise. Plusieurs parcelles
                        // demanderaient de savoir LAQUELLE est celle du dossier, et le
                        // plan ne le dit pas -- COTATION MATerialisation l'a etabli.
                        for (int i = 0; i < pl.NumberOfVertices; i++)
                        {
                            Point2d p = pl.GetPoint2dAt(i);
                            sommets.Add(p.X);
                            sommets.Add(p.Y);
                        }
                    }

                    // Les fourreaux : le symbole qui repond au troisieme terme, entre
                    // a la charte apres que ce mode a signale qu'il manquait.
                    int fourreaux = 0;
                    foreach (ObjectId id in btr)
                    {
                        BlockReference bf = tr.GetObject(id, OpenMode.ForRead)
                            as BlockReference;
                        if (bf == null) continue;
                        if (SymbolesConstatsRules.Objet(ReseauLecture.NomBloc(tr, bf))
                            == ObjetDeConstat.Fourreau) fourreaux++;
                    }

                    // Les TRACES declares publics, par le calque que ce mode a
                    // reclame. C'est la nouveaute : avant, seuls des POINTS -- le repere
                    // Egout, le bloc BPE -- marquaient le public.
                    int tracesPublics = 0, tracesPublicsDansLEmprise = 0;
                    foreach (ObjectId id in btr)
                    {
                        Entity e = tr.GetObject(id, OpenMode.ForRead) as Entity;
                        if (e == null) continue;
                        if (!CalquePublicRules.EstPublic(e.Layer)) continue;
                        tracesPublics++;
                        Polyline pp = e as Polyline;
                        if (pp == null) continue;
                        // Un trace traverse l'emprise des qu'UN de ses sommets y tombe.
                        for (int k = 0; k < pp.NumberOfVertices; k++)
                        {
                            Point2d v = pp.GetPoint2dAt(k);
                            if (EmprisePriveeRules.DansLEmprise(sommets, v.X, v.Y))
                            {
                                tracesPublicsDansLEmprise++;
                                break;
                            }
                        }
                    }
                    if (tracesPublics > 0)
                        ed.WriteMessage("\n  " + tracesPublics + " trace(s) declare(s)"
                            + " public(s) sur " + CalquePublicRules.Calque() + ", dont "
                            + tracesPublicsDansLEmprise + " qui traverse(nt) l'emprise"
                            + " cadastrale. C'est ce qu'aucun plan ne pouvait dire avant"
                            + " ce calque : un TRACE, et non un point.");

                    // Les reperes du reseau public, par la reconnaissance DELEGUEE.
                    Reseau res = ReseauLecture.Lire(tr, db);
                    for (int i = 0; i < res.Reperes.Count; i++)
                    {
                        string repere = res.Reperes[i];
                        string nomBloc = null;
                        ObjectId idSym;
                        if (res.Symboles.TryGetValue(repere, out idSym))
                        {
                            BlockReference bref = tr.GetObject(idSym, OpenMode.ForRead)
                                as BlockReference;
                            if (bref != null) nomBloc = ReseauLecture.NomBloc(tr, bref);
                        }
                        if (!ContrebasEgoutRules.EstLaConduitePublique(repere, nomBloc))
                            continue;
                        bilan.ReperesDuPublic++;
                        if (2 * i + 1 >= res.Positions.Count) continue;
                        if (EmprisePriveeRules.DansLEmprise(
                                sommets, res.Positions[2 * i], res.Positions[2 * i + 1]))
                        {
                            bilan.DansLEmprise++;
                            ed.WriteMessage("\n  " + repere + " tombe DANS l'emprise"
                                + " cadastrale.");
                        }
                    }

                    bilan.Verdict = EmprisePriveeRules.Juger(
                        bilan.FondPresent, bilan.EntitesDuFond, bilan.ReperesDuPublic,
                        bilan.DansLEmprise);
                    ed.WriteMessage("\n" + EmprisePriveeRules.Bilan(bilan));

                    if (bilan.FondPresent && sommets.Count < 6)
                        ed.WriteMessage("\n  Le calque cadastral porte des entites, mais"
                            + " aucune polyligne de trois sommets au moins : il n'y a pas"
                            + " de surface a tester, et le test rend FAUX -- jamais vrai"
                            + " par defaut.");

                    ed.WriteMessage("\n  " + EmprisePriveeRules.QuelleMoitieEstEtablie(
                        bilan.Verdict, fourreaux));

                    ed.WriteMessage("\n"
                        + EmprisePriveeRules.LeTroisiemeTermeAUnCalqueDesormais());
                    ed.WriteMessage("\n" + CalquePublicRules.UnSeulCoteEstMarque());
                    ed.WriteMessage("\n" + CalquePublicRules.CeQueLeCalqueNeDitPas());
                    ed.WriteMessage("\n"
                        + EmprisePriveeRules.LaProtectionAUnSymboleDesormais());
                    ed.WriteMessage("\n" + EmprisePriveeRules.PourquoiAucunDessin());

                    tr.Commit();
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage("\nErreur : " + ex.Message);
                    tr.Abort();
                }
            }
        }

        /// <summary>
        /// Pose l'un des **neuf symboles** que la charte n'avait pas — séparateurs,
        /// broyeurs, bassin, cuve, clapet, poste de relevage.
        ///
        /// **Ce mode DESSINE**, et c'est le premier depuis `FOSSE` : les trente-cinq
        /// derniers contrôles ne dessinaient rien parce que leur objet était déjà au
        /// plan. Ici, il n'y était pas — c'est tout le sujet.
        ///
        /// Le bloc est **créé à la première pose** depuis la géométrie déclarée dans
        /// <see cref="SymbolesConstatsRules"/>, puis réinséré. Les traits sont une donnée
        /// vérifiée au banc ; ce passage n'est qu'un rendu.
        ///
        /// La décision de charte est dite à chaque pose, voir
        /// <see cref="SymbolesConstatsRules.LaDecisionDeCharte"/>.
        /// </summary>
        private static void PoserSymbole(Document doc, Database db, Editor ed)
        {
            ed.WriteMessage("\n" + SymbolesConstatsRules.LaDecisionDeCharte());

            PromptKeywordOptions pko = new PromptKeywordOptions("\nSymbole a poser [");
            List<string> mots = new List<string>();
            foreach (ObjetDeConstat o in SymbolesConstatsRules.LesNeuf())
                mots.Add(SymbolesConstatsRules.Spec(o).MotCle);
            pko.Message = "\nSymbole a poser [" + string.Join("/", mots.ToArray()) + "]: ";
            foreach (string m in mots) pko.Keywords.Add(m);

            PromptResult r = ed.GetKeywords(pko);
            if (r.Status != PromptStatus.OK) return;
            ObjetDeConstat objet = SymbolesConstatsRules.ObjetDepuisMotCle(r.StringResult);
            SpecSymbole spec = SymbolesConstatsRules.Spec(objet);
            if (spec == null) return;

            ed.WriteMessage("\n" + SymbolesConstatsRules.Libelle(objet)
                + " -- ouvre le constat " + spec.Constat
                + (double.IsNaN(spec.PrixEuro)
                   ? ", et il n'a AUCUN prix au classeur."
                   : ", au prix de " + spec.PrixEuro.ToString("0.00",
                         System.Globalization.CultureInfo.InvariantCulture) + " EUR."));

            PromptPointResult ppr = ed.GetPoint("\nPoint d'insertion du symbole: ");
            if (ppr.Status != PromptStatus.OK) return;

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    CreerCalque(tr, db, SymbolesConstatsRules.Calque());
                    ObjectId idBloc = AssurerBlocDeConstat(tr, db, spec);
                    if (idBloc.IsNull)
                    {
                        ed.WriteMessage("\nLe bloc n'a pas pu etre cree.");
                        tr.Abort();
                        return;
                    }

                    BlockTableRecord ms = (BlockTableRecord)tr.GetObject(
                        db.CurrentSpaceId, OpenMode.ForWrite);
                    BlockReference bref = new BlockReference(ppr.Value, idBloc);
                    bref.Layer = SymbolesConstatsRules.Calque();
                    ms.AppendEntity(bref);
                    tr.AddNewlyCreatedDBObject(bref, true);

                    ed.WriteMessage("\n✓ " + spec.NomDuBloc + " pose sur "
                        + SymbolesConstatsRules.Calque() + ".");
                    ed.WriteMessage("\n" + SymbolesConstatsRules.CeQueLesSymbolesOuvrent());

                    tr.Commit();
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage("\nErreur : " + ex.Message);
                    tr.Abort();
                }
            }
        }

        /// <summary>
        /// Rend l'identifiant du bloc, en le **créant** depuis sa géométrie déclarée s'il
        /// n'est pas encore dans le dessin. Un bloc déjà présent n'est jamais redéfini :
        /// un dessin peut l'avoir ajusté, et l'écraser serait perdre ce travail.
        /// </summary>
        /// <summary>
        /// **internal** depuis que CANALISATION pose elle aussi un bloc de charte : deux
        /// facons de creer un bloc finiraient par differer.
        /// </summary>
        internal static ObjectId AssurerBlocDeConstat(Transaction tr, Database db,
                                                      SpecSymbole spec)
        {
            BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
            if (bt.Has(spec.NomDuBloc)) return bt[spec.NomDuBloc];

            bt.UpgradeOpen();
            BlockTableRecord btr = new BlockTableRecord
            {
                Name = spec.NomDuBloc,
                Origin = Point3d.Origin
            };
            bt.Add(btr);
            tr.AddNewlyCreatedDBObject(btr, true);

            foreach (TraitDuSymbole t in spec.Traits)
            {
                Entity ent = null;
                if (t.Type == PrimitiveSymbole.Cercle)
                {
                    ent = new Circle(new Point3d(t.Coords[0], t.Coords[1], 0.0),
                                     Vector3d.ZAxis, t.Rayon);
                }
                else if (t.Type == PrimitiveSymbole.Segment)
                {
                    ent = new Line(new Point3d(t.Coords[0], t.Coords[1], 0.0),
                                   new Point3d(t.Coords[2], t.Coords[3], 0.0));
                }
                else
                {
                    Polyline pl = new Polyline();
                    for (int i = 0; i + 1 < t.Coords.Length; i += 2)
                        pl.AddVertexAt(i / 2, new Point2d(t.Coords[i], t.Coords[i + 1]),
                                       0.0, 0.0, 0.0);
                    pl.Closed = true;
                    ent = pl;
                }
                // Le trait suit le calque du bloc : « ByBlock » n'est pas employe, parce
                // que la charte attache la couleur au CALQUE, et EtageRules dit deja
                // pourquoi inventer une correspondance de couleur serait une invention.
                ent.Layer = "0";
                btr.AppendEntity(ent);
                tr.AddNewlyCreatedDBObject(ent, true);
            }
            return btr.ObjectId;
        }

        /// <summary>
        /// Contrôle le **prétraitement** — trois constats en un mode, parce que **CPS les
        /// range sous un seul article** : `restaurant_graisses`, `parking_hydrocarbures`
        /// et `entretien_pretraitement`.
        ///
        /// La question a deux temps, l'activité puis le dispositif. Le premier reste hors
        /// du plan ; le second se lit depuis les symboles que `COTATION SYMbole` pose.
        ///
        /// Ne dessine rien, voir
        /// <see cref="PreTraitementRules.PourquoiAucunDessin"/>.
        /// </summary>
        private static void CoterPretraitement(Document doc, Database db, Editor ed)
        {
            ed.WriteMessage("\n"
                + PreTraitementRules.CpsRangeQuatreConstatsSousUnArticle());
            ed.WriteMessage("\n" + PreTraitementRules.DeuxTempsUnSeulAuPlan());

            string code = DemandeTerritoire(ed);
            ConstatDePretraitement[] poses = PreTraitementRules.ConstatsDe(code);
            if (poses.Length == 0)
                ed.WriteMessage("\n« " + (string.IsNullOrEmpty(code) ? "aucun" : code)
                    + " » ne pose aucun des trois constats de cette famille, ou n'est pas"
                    + " au releve -- T3 n'y est pas, son onglet est un brouillon. Le"
                    + " comptage des separateurs suit quand meme : un separateur au plan"
                    + " est un fait, et c'est l'ARTICLE qui manquera.");
            else
                foreach (ConstatDePretraitement c in poses)
                {
                    TerritoirePretraitement e = PreTraitementRules.Entree(code, c);
                    ed.WriteMessage("\n  " + PreTraitementRules.NomConstat(c) + " : "
                        + e.Article + " (« " + e.Titre + " »)"
                        + (e.Seuil == null ? ", sans seuil chiffre"
                                           : ", seuil « " + e.Seuil + " »"));
                }

            ed.WriteMessage("\n" + PreTraitementRules.DeuxSeuilsUnFacteurCinq());

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    BilanPretraitement bilan = new BilanPretraitement();
                    if (poses.Length > 0)
                        bilan.Territoire = PreTraitementRules.Entree(code, poses[0]);

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId,
                                                             OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);
                    foreach (ObjectId id in btr)
                    {
                        BlockReference bref = tr.GetObject(id, OpenMode.ForRead)
                            as BlockReference;
                        if (bref == null) continue;
                        switch (SymbolesConstatsRules.Objet(
                                    ReseauLecture.NomBloc(tr, bref)))
                        {
                            case ObjetDeConstat.SeparateurGraisses:
                                bilan.SeparateursGraisses++; break;
                            case ObjetDeConstat.SeparateurFecules:
                                bilan.SeparateursFecules++; break;
                            case ObjetDeConstat.SeparateurHydrocarbures:
                                bilan.SeparateursHydrocarbures++; break;
                        }
                    }

                    ed.WriteMessage("\n" + PreTraitementRules.Bilan(bilan));

                    int total = bilan.SeparateursGraisses + bilan.SeparateursFecules
                              + bilan.SeparateursHydrocarbures;
                    if (total == 0)
                        ed.WriteMessage("\n  AUCUN SEPARATEUR AU PLAN, ET CE N'EST PAS"
                            + " UNE ABSENCE SUR LE TERRAIN. Ces symboles viennent"
                            + " d'entrer a la charte : un plan anterieur n'en porte pas,"
                            + " faute de bloc pour les dessiner. COTATION SYMbole les"
                            + " pose ; ce passage les compte.");
                    else
                        ed.WriteMessage("\n  " + total + " dispositif(s) de"
                            + " pretraitement lu(s) : le SECOND temps de la question est"
                            + " donc renseigne. Le PREMIER -- l'activite -- ne l'est pas,"
                            + " et il ne le sera pas par le dessin.");

                    if (bilan.SeparateursFecules > 0)
                        ed.WriteMessage("\n  Un separateur a FECULES est au plan : seul"
                            + " CPS le demande, a son ARTICLE 32, pour les activites avec"
                            + " eplucheuses a legumes. Les douze autres territoires ne"
                            + " posent pas cette question.");

                    ed.WriteMessage("\n" + PreTraitementRules.CeQueLeSymboleNeDitPas());
                    ed.WriteMessage("\n" + SymbolesConstatsRules.AucunPrixAuClasseur());
                    ed.WriteMessage("\n" + PreTraitementRules.PourquoiAucunDessin());

                    tr.Commit();
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage("\nErreur : " + ex.Message);
                    tr.Abort();
                }
            }
        }

        /// <summary>
        /// Contrôle le **dispositif de broyage** — le constat `broyeurs`, six territoires
        /// sur treize, et **deux objets** sous un seul constat : le broyeur d'évier et le
        /// broyeur sanitaire que VGP range sous « TOILETTES ».
        ///
        /// Sous les quatre territoires qui ne l'interdisent que dans un immeuble
        /// **neuf**, le mode constate la présence et s'arrête là : l'âge du bâtiment
        /// n'est pas au plan. Voir
        /// <see cref="BroyeurRules.LAgeDuBatimentNEstPasAuPlan"/>.
        /// </summary>
        private static void CoterBroyeur(Document doc, Database db, Editor ed)
        {
            ed.WriteMessage("\n" + BroyeurRules.UnConstatDeuxObjets());

            string code = DemandeTerritoire(ed);
            TerritoireBroyage t = BroyeurRules.Territoire(code);
            if (t == null)
                ed.WriteMessage("\n" + BroyeurRules.SeptNePosentPas());
            else
                ed.WriteMessage("\n" + t.Code + " pose « " + t.Libelle + " » sous "
                    + t.Article + " (« " + t.Titre + " »), sur "
                    + BroyeurRules.NomForme(t.Forme) + ".");

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    BilanBroyage bilan = new BilanBroyage { Territoire = t };

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId,
                                                             OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);
                    foreach (ObjectId id in btr)
                    {
                        BlockReference bref = tr.GetObject(id, OpenMode.ForRead)
                            as BlockReference;
                        if (bref == null) continue;
                        switch (SymbolesConstatsRules.Objet(
                                    ReseauLecture.NomBloc(tr, bref)))
                        {
                            case ObjetDeConstat.BroyeurEvier:
                                bilan.BroyeursEvier++; break;
                            case ObjetDeConstat.SanibroyeurWc:
                                bilan.SanibroyeursWc++; break;
                        }
                    }

                    bilan.Verdict = BroyeurRules.Juger(
                        t, bilan.BroyeursEvier, bilan.SanibroyeursWc);
                    ed.WriteMessage("\n" + BroyeurRules.Bilan(bilan));

                    if (bilan.Verdict == VerdictBroyage.PresenceMaisAgeInconnu)
                        ed.WriteMessage("\n"
                            + BroyeurRules.LAgeDuBatimentNEstPasAuPlan());
                    else if (bilan.Verdict == VerdictBroyage.AucunAuPlan)
                        ed.WriteMessage("\n  Aucun broyeur au plan, et ce n'est pas une"
                            + " absence sur le terrain : ces deux symboles viennent"
                            + " d'entrer a la charte, et un plan anterieur n'en porte"
                            + " pas. COTATION SYMbole les pose.");

                    ed.WriteMessage("\n" + BroyeurRules.CinqTitresPourSix());
                    ed.WriteMessage("\n" + BroyeurRules.PourquoiAucunDessin());

                    tr.Commit();
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage("\nErreur : " + ex.Message);
                    tr.Abort();
                }
            }
        }

        /// <summary>
        /// Contrôle la **vidange de piscine ou de bassin** — le constat
        /// `vidange_piscine_bassin`, douze territoires sur treize, sous **cinq**
        /// conditions distinctes qui ne s'impliquent pas.
        ///
        /// Le symbole ouvre la **précondition** — y a-t-il un bassin, et en part-il une
        /// canalisation — sans ouvrir la question : une vidange est un événement, et un
        /// plan montre un état. Voir
        /// <see cref="PiscineRules.UneVidangeEstUnEvenement"/>.
        /// </summary>
        private static void CoterPiscine(Document doc, Database db, Editor ed)
        {
            ed.WriteMessage("\n" + PiscineRules.CinqConditionsPourUneQuestion());

            string code = DemandeTerritoire(ed);
            TerritoireVidange t = PiscineRules.Territoire(code);
            if (t == null)
                ed.WriteMessage("\n« " + (string.IsNullOrEmpty(code) ? "aucun" : code)
                    + " » ne pose pas cette question : "
                    + PiscineRules.NbQuiPosent + " des "
                    + PiscineRules.NbTerritoiresAuTotal
                    + " territoires la posent, et T5 est le seul absent. Le releve du"
                    + " bassin suit quand meme ; aucun article ne sera cite.");
            else
            {
                ed.WriteMessage("\n" + t.Code + " pose sous " + t.Article + " (« "
                    + t.Titre + " ») la vidange " + PiscineRules.NomCondition(t.Condition)
                    + " :");
                foreach (string l in t.Libelles)
                    ed.WriteMessage("\n  « " + l + " »");
                if (t.Condition == ConditionDeVidange.UneClassification)
                    ed.WriteMessage("\n" + PiscineRules.T10ClasseAuLieuDeReprocher());
                if (t.Article == PiscineRules.ArticleDeT10AvecSaCoquille)
                    ed.WriteMessage("\n" + PiscineRules.LaCoquilleDOcrDeT10());
                if (t.Condition == ConditionDeVidange.NonConforme)
                    ed.WriteMessage("\n" + PiscineRules.DeuxFoisLArticleSoixante());
            }

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    BilanVidange bilan = new BilanVidange { Territoire = t };
                    List<Point3d> centres = new List<Point3d>();

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId,
                                                             OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);
                    foreach (ObjectId id in btr)
                    {
                        BlockReference bref = tr.GetObject(id, OpenMode.ForRead)
                            as BlockReference;
                        if (bref == null) continue;
                        if (SymbolesConstatsRules.Objet(ReseauLecture.NomBloc(tr, bref))
                            == ObjetDeConstat.BassinNatation)
                        {
                            bilan.Bassins++;
                            centres.Add(bref.Position);
                        }
                    }

                    // Une canalisation part-elle du bassin ? On la cherche a portee du
                    // symbole, avec la MEME tolerance de raccord que FilEauRules emploie
                    // pour apparier un ouvrage a une polyligne : aucune seconde tolerance
                    // n'est inventee.
                    if (bilan.Bassins > 0)
                    {
                        Reseau res = ReseauLecture.Lire(tr, db);
                        foreach (Point3d c in centres)
                        {
                            int proche = FilEauRules.OuvrageLePlusProche(
                                res.Positions, c.X, c.Y, FilEauRules.ToleranceRaccord);
                            if (proche >= 0) bilan.BassinsAvecCanalisation++;
                        }
                    }

                    bilan.Verdict = PiscineRules.Juger(
                        bilan.Bassins, bilan.BassinsAvecCanalisation);
                    ed.WriteMessage("\n" + PiscineRules.Bilan(bilan));

                    if (bilan.Verdict == VerdictVidange.AucunBassinAuPlan)
                        ed.WriteMessage("\n  Aucun bassin au plan, et ce n'est pas une"
                            + " absence sur le terrain : le symbole vient d'entrer a la"
                            + " charte. COTATION SYMbole le pose, et COTATION FOSSE releve"
                            + " l'emprise d'un bassin de retention existant.");
                    else
                        ed.WriteMessage("\n" + PiscineRules.UneVidangeEstUnEvenement());

                    ed.WriteMessage("\n" + PiscineRules.PourquoiAucunDessin());

                    tr.Commit();
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage("\nErreur : " + ex.Message);
                    tr.Abort();
                }
            }
        }

        /// <summary>
        /// Contrôle le **stockage de produits liquides** — le constat
        /// `stockage_produits_liquides`, deux territoires, un libellé identique.
        ///
        /// Et il constate une **limite de la charte posée dans cette session** : le
        /// symbole de la cuve porte sa rétention, donc le dessiner l'**affirme**, alors
        /// que la question porte sur son absence. La seule voie du défaut est
        /// l'annotation. Voir
        /// <see cref="StockageRules.LeSymboleAffirmeCeQueLaQuestionNie"/>.
        /// </summary>
        private static void CoterStockage(Document doc, Database db, Editor ed)
        {
            ed.WriteMessage("\n" + StockageRules.DeuxTerritoiresDeuxRangements());

            string code = DemandeTerritoire(ed);
            TerritoireStockage t = StockageRules.Territoire(code);
            if (t == null)
                ed.WriteMessage("\n« " + (string.IsNullOrEmpty(code) ? "aucun" : code)
                    + " » ne pose pas cette question : seuls CPS et VGP la posent. Le"
                    + " releve suit quand meme ; aucun article ne sera cite.");
            else
                ed.WriteMessage("\n" + t.Code + " pose « " + StockageRules.LibelleUnique
                    + " » sous " + t.Article + " (« " + t.Titre + " »).");

            ed.WriteMessage("\n" + StockageRules.LaLimiteEstLevee());

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    BilanStockage bilan = new BilanStockage { Territoire = t };

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId,
                                                             OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);
                    foreach (ObjectId id in btr)
                    {
                        Entity ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                        if (ent == null) continue;

                        BlockReference bref = ent as BlockReference;
                        if (bref != null)
                        {
                            ObjetDeConstat oc = SymbolesConstatsRules.Objet(
                                ReseauLecture.NomBloc(tr, bref));
                            if (oc == ObjetDeConstat.CuveAvecRetention) bilan.Cuves++;
                            else if (oc == ObjetDeConstat.CuveSansRetention)
                                bilan.CuvesSansRetention++;
                            continue;
                        }

                        if (!string.Equals(ent.Layer, CalquesArod.Observations,
                                           StringComparison.OrdinalIgnoreCase)) continue;
                        string texte = null;
                        MText mt = ent as MText;
                        if (mt != null) texte = mt.Text;
                        else
                        {
                            DBText dt = ent as DBText;
                            if (dt != null) texte = dt.TextString;
                            else
                            {
                                MLeader ml = ent as MLeader;
                                if (ml != null && ml.MText != null) texte = ml.MText.Text;
                            }
                        }
                        if (string.IsNullOrWhiteSpace(texte)) continue;
                        if (StockageRules.ParleDeRetention(texte))
                            bilan.AnnotationsDAbsence++;
                    }

                    bilan.Verdict = StockageRules.Juger(
                        bilan.Cuves, bilan.CuvesSansRetention,
                        bilan.AnnotationsDAbsence);
                    ed.WriteMessage("\n" + StockageRules.Bilan(bilan));
                    ed.WriteMessage("\n" + StockageRules.LAnnotationResteUneVoie());

                    if (bilan.Verdict == VerdictStockage.CuveAvecRetentionAffirmee)
                        ed.WriteMessage("\n  Une cuve AVEC retention est au plan et rien"
                            + " ne la contredit : le dessin affirme donc la retention. Si"
                            + " elle manque sur site, deux voies l'ecrivent desormais --"
                            + " le symbole « "
                            + SymbolesConstatsRules.NomDuBloc(
                                  ObjetDeConstat.CuveSansRetention)
                            + " », ou une annotation DEFAUT.");
                    else if (bilan.Verdict == VerdictStockage.AbsenceDessinee)
                        ed.WriteMessage("\n  L'absence est DESSINEE : c'est la voie la"
                            + " plus directe, et elle n'existait pas avant que le dixieme"
                            + " symbole entre a la charte.");

                    ed.WriteMessage("\n" + StockageRules.PourquoiAucunDessin());

                    tr.Commit();
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage("\nErreur : " + ex.Message);
                    tr.Abort();
                }
            }
        }

        /// <summary>
        /// Déclare des tracés **publics** — les place sur `A590-CANA PUBLIC`, le calque
        /// que `COTATION EMPrise` avait trouvé manquant.
        ///
        /// **Ce mode dessine**, au sens où il change le calque d'entités existantes : il
        /// ne crée aucun trait. C'est le seul geste qui donne un emploi au calque, et
        /// c'est une **déclaration** de l'opérateur — le plan ne la vérifie pas, voir
        /// <see cref="CalquePublicRules.CeQueLeCalqueNeDitPas"/>.
        /// </summary>
        private static void DeclarerPublic(Document doc, Database db, Editor ed)
        {
            ed.WriteMessage("\n" + CalquePublicRules.LeCritereQuiManquait());
            ed.WriteMessage("\n" + CalquePublicRules.UnSeulCoteEstMarque());
            ed.WriteMessage("\n" + CalquePublicRules.LaCouleurEstUneDecision());
            ed.WriteMessage("\n" + CalquePublicRules.LeReleveNeGagnePasDeCalque());

            PromptSelectionResult psr = ed.GetSelection();
            if (psr.Status != PromptStatus.OK) return;

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    LayerTable lt = (LayerTable)tr.GetObject(db.LayerTableId,
                                                             OpenMode.ForRead);
                    if (!lt.Has(CalquePublicRules.Calque()))
                    {
                        lt.UpgradeOpen();
                        LayerTableRecord ltr = new LayerTableRecord
                        {
                            Name = CalquePublicRules.Calque(),
                            Color = Autodesk.AutoCAD.Colors.Color.FromColorIndex(
                                Autodesk.AutoCAD.Colors.ColorMethod.ByAci,
                                CalquePublicRules.Aci())
                        };
                        lt.Add(ltr);
                        tr.AddNewlyCreatedDBObject(ltr, true);
                        ed.WriteMessage("\n  Calque « " + CalquePublicRules.Calque()
                            + " » cree, ACI " + CalquePublicRules.Aci() + ".");
                    }

                    int deplaces = 0, dejaPublics = 0, nonClasses = 0;
                    foreach (SelectedObject so in psr.Value)
                    {
                        if (so == null) continue;
                        Entity ent = tr.GetObject(so.ObjectId, OpenMode.ForRead)
                            as Entity;
                        if (ent == null) continue;

                        CoteDuTrace cote = CalquePublicRules.Cote(ent.Layer);
                        if (cote == CoteDuTrace.DeclarePublic) { dejaPublics++; continue; }
                        if (cote == CoteDuTrace.NonClasse)
                        {
                            // On ne deplace QUE des canalisations : un texte ou une
                            // hachure sur A590 ne voudrait rien dire, et le calque
                            // perdrait son sens.
                            nonClasses++;
                            ed.WriteMessage("\n  ignore : une entite du calque « "
                                + ent.Layer + " », qui n'est pas une canalisation du"
                                + " gabarit -- " + CalquePublicRules.NomCote(cote) + ".");
                            continue;
                        }

                        ent.UpgradeOpen();
                        ent.Layer = CalquePublicRules.Calque();
                        deplaces++;
                    }

                    ed.WriteMessage("\n✓ " + deplaces + " trace(s) declare(s)"
                        + " public(s)" + (dejaPublics > 0
                            ? ", " + dejaPublics + " l'etait(aient) deja" : string.Empty)
                        + (nonClasses > 0
                            ? ", " + nonClasses + " ignore(s)" : string.Empty) + ".");
                    ed.WriteMessage("\n" + CalquePublicRules.CeQueLeCalqueNeDitPas());

                    tr.Commit();
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage("\nErreur : " + ex.Message);
                    tr.Abort();
                }
            }
        }

        /// <summary>
        /// Contrôle l'**indépendance des réseaux intérieurs** — `aep_eu`, douze
        /// territoires. Une canalisation d'eau potable qui arrive au même ouvrage qu'une
        /// canalisation d'assainissement est l'interconnexion que ces douze interdisent.
        /// </summary>
        private static void CoterAep(Document doc, Database db, Editor ed)
        {
            ed.WriteMessage("\n" + AepRules.CeQueSeparativiteAvaitMisDeCote());

            string code = DemandeTerritoire(ed);
            TerritoireAep t = AepRules.Territoire(code);
            if (t == null)
                ed.WriteMessage("\n« " + (string.IsNullOrEmpty(code) ? "aucun" : code)
                    + " » ne pose pas cette question : " + AepRules.NbQuiPosent
                    + " des " + AepRules.NbTerritoiresAuTotal + " la posent, et CPS est"
                    + " le seul absent. Le releve suit, en comptant TOUTE nature"
                    + " d'assainissement ; aucun article ne sera cite.");
            else
            {
                ed.WriteMessage("\n" + t.Code + " pose « " + t.Libelle + " » sous "
                    + t.Article + " (« " + t.Titre + " »), contre "
                    + AepRules.NomReseau(t.Reseau) + ".");
                if (t.Reseau == ReseauInterdit.EauxPluviales)
                    ed.WriteMessage("\n" + AepRules.T5ViseLePluvial());
            }

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    BilanAep bilan = new BilanAep { Territoire = t };
                    ReseauInterdit vise = t == null ? ReseauInterdit.Aucun : t.Reseau;

                    // Les natures qui arrivent a chaque ouvrage, par la meme voie que
                    // COTATION BPE : les XData de la polyligne.
                    Dictionary<string, List<PipeType>> parOuvrage =
                        new Dictionary<string, List<PipeType>>(
                            StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < res.Canaux.Count; i++)
                    {
                        if (i >= res.CanauxIds.Count) continue;
                        Entity ent = tr.GetObject(res.CanauxIds[i], OpenMode.ForRead)
                            as Entity;
                        if (ent == null) continue;
                        PipeType pt; double d; string mat; Situation sit;
                        if (!PipeCommands.LireXData(ent, out pt, out d, out mat, out sit))
                            continue;
                        if (AepRules.EstEauPotable(pt)) bilan.CanauxAep++;
                        foreach (string bout in new[] { res.Canaux[i].AmontId,
                                                        res.Canaux[i].AvalId })
                        {
                            if (string.IsNullOrEmpty(bout)) continue;
                            if (!parOuvrage.ContainsKey(bout))
                                parOuvrage[bout] = new List<PipeType>();
                            parOuvrage[bout].Add(pt);
                        }
                    }

                    foreach (KeyValuePair<string, List<PipeType>> o in parOuvrage)
                    {
                        if (!AepRules.OuvrageMixte(o.Value, vise)) continue;
                        bilan.OuvragesMixtes++;
                        ed.WriteMessage("\n  " + o.Key + " : de l'eau potable et de"
                            + " l'assainissement y arrivent.");
                    }

                    bilan.Verdict = AepRules.Juger(bilan.CanauxAep, bilan.OuvragesMixtes);
                    ed.WriteMessage("\n" + AepRules.Bilan(bilan));
                    ed.WriteMessage("\n" + AepRules.LAepNaAucunCalque());
                    ed.WriteMessage("\n" + AepRules.PourquoiAucunDessin());

                    tr.Commit();
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage("\nErreur : " + ex.Message);
                    tr.Abort();
                }
            }
        }

        /// <summary>
        /// Contrôle les **déversements interdits** — `rejets_interdits`, les treize
        /// territoires et vingt libellés. Une famille sur quatre laisse une trace
        /// annotable ; les trois autres, rien qu'un plan puisse porter.
        /// </summary>
        private static void CoterRejets(Document doc, Database db, Editor ed)
        {
            ed.WriteMessage("\n" + RejetsInterditsRules.LePlusBavardDeLIndex());
            ed.WriteMessage("\n" + RejetsInterditsRules.LeSeuilLePlusStableDuCorpus());
            ed.WriteMessage("\n"
                + RejetsInterditsRules.UneFamilleSurQuatreLaisseUneTrace());

            string code = DemandeTerritoire(ed);

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    BilanRejets bilan = new BilanRejets { Territoire = code };

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId,
                                                             OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);
                    foreach (ObjectId id in btr)
                    {
                        Entity ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                        if (ent == null) continue;
                        if (!string.Equals(ent.Layer, CalquesArod.Observations,
                                           StringComparison.OrdinalIgnoreCase)) continue;
                        string texte = null;
                        MText mt = ent as MText;
                        if (mt != null) texte = mt.Text;
                        else
                        {
                            DBText dt = ent as DBText;
                            if (dt != null) texte = dt.TextString;
                            else
                            {
                                MLeader ml = ent as MLeader;
                                if (ml != null && ml.MText != null) texte = ml.MText.Text;
                            }
                        }
                        if (string.IsNullOrWhiteSpace(texte)) continue;
                        bilan.Annotations++;
                        if (RejetsInterditsRules.EvoqueUneTrace(texte))
                            bilan.TracesDeMatieresSolides++;
                    }

                    ed.WriteMessage("\n" + RejetsInterditsRules.Bilan(bilan));
                    foreach (FamilleDeRejet f in RejetsInterditsRules.LesQuatre())
                        ed.WriteMessage("\n  " + RejetsInterditsRules.NomFamille(f)
                            + " -- " + RejetsInterditsRules.NomLisibilite(
                                RejetsInterditsRules.Lisibilite(f)));
                    ed.WriteMessage("\n" + RejetsInterditsRules.PourquoiAucunDessin());

                    tr.Commit();
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage("\nErreur : " + ex.Message);
                    tr.Abort();
                }
            }
        }

        /// <summary>
        /// Dit ce que le territoire demande de l'**effluent non domestique** — trois
        /// constats, et aucun ne se lit au plan. Ce mode ne relève **rien** du dessin, et
        /// c'est le seul de la série dans ce cas.
        /// </summary>
        private static void CoterNonDomestique(Document doc, Database db, Editor ed)
        {
            ed.WriteMessage("\n" + EffluentsNonDomestiquesRules.LeReferentielLesRapproche());

            string code = DemandeTerritoire(ed);
            ConstatNonDomestique[] poses = EffluentsNonDomestiquesRules.ConstatsDe(code);
            if (poses.Length == 0)
                ed.WriteMessage("\n« " + (string.IsNullOrEmpty(code) ? "aucun" : code)
                    + " » n'est concerne par aucun des trois, ou n'est pas au releve --"
                    + " T3 n'y est pas, son onglet est un brouillon. Les "
                    + EffluentsNonDomestiquesRules.UnionDesTerritoires().Length
                    + " autres le sont tous.");
            else
                foreach (ConstatNonDomestique c in poses)
                    ed.WriteMessage("\n  " + EffluentsNonDomestiquesRules.NomConstat(c)
                        + " -- la reponse est dans "
                        + EffluentsNonDomestiquesRules.NomReponse(
                            EffluentsNonDomestiquesRules.Reponse(c)));

            ed.WriteMessage("\n" + EffluentsNonDomestiquesRules.TroisRaisonsDeNePasSeLire());
            ed.WriteMessage("\n"
                + EffluentsNonDomestiquesRules.PourquoiJeNeTouchePasAPipeType());
            ed.WriteMessage("\n" + EffluentsNonDomestiquesRules.PourquoiAucunReleve());
        }

        /// <summary>
        /// Contrôle la **mise en conformité** et l'**obligation d'alerte** — le constat le
        /// plus uniforme de l'index, et le seul qui soit une **conclusion**.
        /// </summary>
        private static void CoterConformite(Document doc, Database db, Editor ed)
        {
            ed.WriteMessage("\n" + ControleEtConformiteRules.LeConstatLePlusUniforme());
            ed.WriteMessage("\n"
                + ControleEtConformiteRules.UneConclusionPasUneObservation());

            string code = DemandeTerritoire(ed);
            if (!ControleEtConformiteRules.PoseLaConformite(code))
                ed.WriteMessage("\n« " + (string.IsNullOrEmpty(code) ? "aucun" : code)
                    + " » ne pose pas la mise en conformite : "
                    + ControleEtConformiteRules.NbPourLaConformite + " des "
                    + ControleEtConformiteRules.NbTerritoiresAuTotal + " la posent.");
            if (ControleEtConformiteRules.PoseLAlerte(code))
                ed.WriteMessage("\n"
                    + ControleEtConformiteRules.UneQuestionSurDeuxEstLisible());

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    BilanConformite bilan = new BilanConformite { Territoire = code };

                    Reseau res = ReseauLecture.Lire(tr, db);
                    foreach (string repere in res.Reperes)
                    {
                        string nomBloc = null;
                        ObjectId idSym;
                        if (res.Symboles.TryGetValue(repere, out idSym))
                        {
                            BlockReference bref = tr.GetObject(idSym, OpenMode.ForRead)
                                as BlockReference;
                            if (bref != null) nomBloc = ReseauLecture.NomBloc(tr, bref);
                        }
                        // Un ouvrage qui n'est ni une boite de branchement ni un
                        // repere d'egout est un regard du reseau prive -- c'est par eux
                        // que le reseau est accessible. Le ROLE fin de chacun est
                        // l'affaire de COTATION VISite, qui ne se rejoue pas ici.
                        if (!LimiteProprieteRules.EstLimite(repere, nomBloc)
                            && !ContrebasEgoutRules.EstLaConduitePublique(repere, nomBloc))
                            bilan.RegardsDeVisite++;
                    }

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId,
                                                             OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);
                    foreach (ObjectId id in btr)
                    {
                        Entity ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                        if (ent == null) continue;
                        if (!string.Equals(ent.Layer, CalquesArod.Observations,
                                           StringComparison.OrdinalIgnoreCase)) continue;
                        MText mt = ent as MText;
                        DBText dt = ent as DBText;
                        MLeader ml = ent as MLeader;
                        if (mt != null || dt != null || ml != null)
                            bilan.DefautsAnnotes++;
                    }

                    bilan.Verdict = ControleEtConformiteRules.Juger(
                        code, bilan.DefautsAnnotes);
                    ed.WriteMessage("\n" + ControleEtConformiteRules.Bilan(bilan));
                    ed.WriteMessage("\n" + ControleEtConformiteRules.PourquoiAucunDessin());

                    tr.Commit();
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage("\nErreur : " + ex.Message);
                    tr.Abort();
                }
            }
        }

        private static void CoterPiedDeChute(Document doc, Database db, Editor ed)
        {
            // La correction d'abord : c'est l'apport principal.
            ed.WriteMessage("\n⚠ " + PiedDeChuteRules.LeDecalageNexistePas());
            ed.WriteMessage("\n  " + PiedDeChuteRules.DeuxAutoritesUnSeulBloc);

            double tolerance = DemandeToleranceM(ed);

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    BilanPiedDeChute bilan = new BilanPiedDeChute();
                    bilan.ToleranceM = tolerance;

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId,
                                                             OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);

                    List<Point3d> posTextes = new List<Point3d>();
                    List<string> textes = new List<string>();
                    List<BlockReference> descentes = new List<BlockReference>();
                    List<Point3d> posPieces = new List<Point3d>();
                    List<string> nomsPieces = new List<string>();

                    foreach (ObjectId id in btr)
                    {
                        Entity ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                        if (ent == null) continue;

                        BlockReference bref = ent as BlockReference;
                        if (bref != null)
                        {
                            string nom = ReseauLecture.NomBloc(tr, bref);
                            if (TeVisiteRules.EstDescente(nom))
                            {
                                descentes.Add(bref);
                                continue;
                            }
                            if (!PiedDeChuteRules.EstDispositifDeVisite(nom)) continue;
                            posPieces.Add(bref.Position);
                            nomsPieces.Add(nom);
                            continue;
                        }

                        string texte = null;
                        Point3d pos = Point3d.Origin;
                        MText mt = ent as MText;
                        if (mt != null) { texte = mt.Text; pos = mt.Location; }
                        else
                        {
                            DBText dt = ent as DBText;
                            if (dt != null) { texte = dt.TextString; pos = dt.Position; }
                            else
                            {
                                MLeader ml = ent as MLeader;
                                if (ml != null && ml.MText != null)
                                {
                                    texte = ml.MText.Text;
                                    pos = ml.MText.Location;
                                }
                            }
                        }
                        if (string.IsNullOrWhiteSpace(texte)) continue;
                        if (string.Equals(ent.Layer, CalquesArod.Observations,
                                          StringComparison.OrdinalIgnoreCase)) continue;
                        posTextes.Add(pos);
                        textes.Add(texte);
                    }

                    double seuil = double.IsNaN(tolerance) ? 1e-6 : tolerance;
                    foreach (BlockReference bref in descentes)
                    {
                        string nom = ReseauLecture.NomBloc(tr, bref);
                        ColonneDeChute c = new ColonneDeChute();
                        c.NomBloc = nom;
                        c.X = bref.Position.X;
                        c.Y = bref.Position.Y;

                        if (TeVisiteRules.EstDauphin(nom))
                        {
                            c.Nature = PipeType.EauxPluviales;
                            c.NatureLue = true;
                        }

                        // L'etiquette la plus proche : la nature quand le bloc ne la dit
                        // pas, et dans tous les cas le materiau et le DIAMETRE.
                        int meilleur = -1;
                        double meilleure = double.MaxValue;
                        for (int i = 0; i < textes.Count; i++)
                        {
                            double dist = TeVisiteRules.Distance(
                                c.X, c.Y, posTextes[i].X, posTextes[i].Y);
                            if (dist >= meilleure) continue;
                            meilleure = dist;
                            meilleur = i;
                        }
                        if (meilleur >= 0)
                        {
                            string etq = textes[meilleur];
                            if (!c.NatureLue)
                            {
                                PipeType nat;
                                if (TeVisiteRules.NatureDeLEtiquette(etq, out nat))
                                {
                                    c.Nature = nat;
                                    c.NatureLue = true;
                                }
                            }
                            string code; double diam;
                            if (SiphonParcoursRules.MateriauEtDiametre(etq, out code,
                                                                       out diam))
                            {
                                c.CodeMateriau = code;
                                c.DiametreMm = diam;
                            }
                        }

                        for (int i = 0; i < posPieces.Count; i++)
                        {
                            double dist = TeVisiteRules.Distance(
                                c.X, c.Y, posPieces[i].X, posPieces[i].Y);
                            if (double.IsNaN(dist) || dist > seuil + 1e-9) continue;
                            c.Pieces.Add(nomsPieces[i]);
                        }

                        bilan.Colonnes.Add(c);
                    }

                    // Rien n'est ecrit dans le dessin.
                    tr.Commit();

                    ed.WriteMessage("\n✓ " + PiedDeChuteRules.Bilan(bilan));
                    if (double.IsNaN(tolerance))
                        ed.WriteMessage("\n  Aucune tolerance donnee : seules les pieces"
                            + " EXACTEMENT au pied ont ete retenues.");

                    foreach (ColonneDeChute c in bilan.Colonnes)
                    {
                        string l = PiedDeChuteRules.Libelle(c);
                        if (l == null) continue;
                        VerdictColonne vc = PiedDeChuteRules.JugerColonne(c.DiametreMm);
                        bool rien = c.Pieces.Count > 0
                                 && vc != VerdictColonne.SousLeDnMini;
                        ed.WriteMessage("\n" + (rien ? "  " : "  ⚠ ") + l);

                        string att = PiedDeChuteRules.Attendu(c.Nature, c.NatureLue);
                        if (att != null) ed.WriteMessage("\n      " + att);

                        string ec = PiedDeChuteRules.ExplicationColonne(vc, c.DiametreMm);
                        if (ec != null) ed.WriteMessage("\n      ⚠ " + ec);

                        // Dire laquelle des pieces est le te PIED DE CHUTE proprement dit.
                        foreach (string p in c.Pieces)
                        {
                            ed.WriteMessage("\n      " + p
                                + (PiedDeChuteRules.EstTePiedDeChute(p)
                                    ? " -- le te PIED DE CHUTE proprement dit"
                                    : " -- satisfait la demande, sans porter ce nom"));
                        }
                    }

                    ed.WriteMessage("\n  ── le te de visite, par territoire ──");
                    foreach (string e in PiedDeChuteRules.TerritoiresTeDeVisite)
                        ed.WriteMessage("\n      " + e);
                    ed.WriteMessage("\n  ── le « dispositif » de visite, plus large ──");
                    foreach (string e in PiedDeChuteRules.TerritoiresDispositif)
                        ed.WriteMessage("\n      " + e);
                    ed.WriteMessage("\n  " + PiedDeChuteRules.CinqNomsUnConstat);
                    ed.WriteMessage("\n  " + PiedDeChuteRules.LExceptionT10);

                    ed.WriteMessage("\n  ── la colonne EU elle-meme, par territoire ──");
                    foreach (string e in PiedDeChuteRules.TerritoiresColonneEu)
                        ed.WriteMessage("\n      " + e);
                    ed.WriteMessage("\n  "
                        + PiedDeChuteRules.LeDiametreEstUnControleComplet);

                    ed.WriteMessage("\n  " + PiedDeChuteRules.DeuxBlocsDistingues);
                    ed.WriteMessage("\n  " + PiedDeChuteRules.HorsControle);
                    ed.WriteMessage("\n  " + PiedDeChuteRules.PourquoiAucunDessin);
                }
                catch (Autodesk.AutoCAD.Runtime.Exception ex)
                {
                    tr.Abort();
                    ed.WriteMessage($"\n✗ Erreur: {ex.Message}");
                }
            }
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  Commun
        // ─────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Dit ce que la mesure signifie, quand elle signifie quelque chose d'anormal. Une
        /// cote qui se contente d'afficher trois nombres laisse passer un fil d'eau qui
        /// remonte ; la commande le nomme.
        /// </summary>
        private static void Commentaire(Editor ed, MetriquesCotation m,
                                        double profAmont, double profAval,
                                        string amont, string aval)
        {
            if (double.IsNaN(profAmont) || double.IsNaN(profAval))
            {
                ed.WriteMessage("\n  ⚠ Profondeur manquante à "
                    + (double.IsNaN(profAmont) ? amont : "")
                    + (double.IsNaN(profAmont) && double.IsNaN(profAval) ? " et " : "")
                    + (double.IsNaN(profAval) ? aval : "")
                    + " : pas de dénivelé ni de pente. Lance FILEAU pour les caler.");
                return;
            }
            if (double.IsNaN(m.PentePct)) return;
            if (m.PentePct < -1e-9)
            {
                ed.WriteMessage("\n  ⚠ Le fil d'eau REMONTE de " + amont + " vers " + aval
                    + " : c'est la pente qui est en cause, pas la cote.");
            }
            else if (Math.Abs(m.PentePct) < 1e-9)
            {
                ed.WriteMessage("\n  ⚠ Pente nulle : l'écoulement ne se fait pas.");
            }
        }

        private static double Profondeur(List<OuvrageFilEau> ouvrages, string repere)
        {
            foreach (OuvrageFilEau o in ouvrages)
            {
                if (string.Equals(o.Id, repere, StringComparison.OrdinalIgnoreCase))
                    return o.Profondeur;
            }
            return double.NaN;
        }

        /// <summary>
        /// Pose l'étiquette en ligne de repère, par le MÊME code que `DEFAUT` et que les
        /// changements de section — trois façons d'écrire une annotation finiraient par
        /// différer.
        /// </summary>
        private static bool Poser(Transaction tr, Database db, Editor ed,
                                  string etiquette, out string pose)
        {
            pose = null;
            PromptPointResult ptCote = ed.GetPoint("\nPoint à coter (sur l'ouvrage)");
            if (ptCote.Status != PromptStatus.OK) return false;

            PromptPointOptions po = new PromptPointOptions("\nPosition du texte")
            {
                BasePoint = ptCote.Value,
                UseBasePoint = true,
                UseDashedLine = true
            };
            PromptPointResult ptTexte = ed.GetPoint(po);
            if (ptTexte.Status != PromptStatus.OK) return false;

            CreerCalqueCotes(tr, db);

            BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
            BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);

            pose = DefautCommands.PoserLigneDeRepere(tr, db, btr, ptCote.Value,
                ptTexte.Value, etiquette, CalquesArod.CotesOuvrages);
            return true;
        }

        /// <summary>
        /// Crée `A610-COTES OUVRAGES` s'il manque, avec la couleur que le design system
        /// déclare (ACI 5). C'est le seul calque de l'extension absent du gabarit, et la
        /// raison est documentée sur <see cref="CalquesArod.CotesOuvrages"/>.
        /// </summary>
        /// <summary>
        /// Crée un calque s'il manque, sans couleur imposée. Un calque déjà présent n'est
        /// jamais retouché : sa couleur appartient au dessin.
        /// </summary>
        private static void CreerCalque(Transaction tr, Database db, string nom)
        {
            LayerTable lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
            if (lt.Has(nom)) return;
            lt.UpgradeOpen();
            LayerTableRecord ltr = new LayerTableRecord { Name = nom };
            lt.Add(ltr);
            tr.AddNewlyCreatedDBObject(ltr, true);
        }

        private static void CreerCalqueCotes(Transaction tr, Database db)
        {
            LayerTable lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
            if (lt.Has(CalquesArod.CotesOuvrages)) return;

            lt.UpgradeOpen();
            LayerTableRecord ltr = new LayerTableRecord();
            ltr.Name = CalquesArod.CotesOuvrages;
            ltr.Color = Autodesk.AutoCAD.Colors.Color.FromColorIndex(
                Autodesk.AutoCAD.Colors.ColorMethod.ByAci, CalquesArod.CotesOuvragesAci);
            lt.Add(ltr);
            tr.AddNewlyCreatedDBObject(ltr, true);
        }

        /// <summary>
        /// Demande un repère d'ouvrage, en listant ceux du plan. La même invite que
        /// `COUPE` : un repère se tape, il ne se devine pas.
        /// </summary>
        private static bool DemandeOuvrage(Editor ed, Reseau res, string quoi,
                                           out string repere)
        {
            repere = null;
            ed.WriteMessage($"\n{res.Reperes.Count} ouvrage(s) : "
                + string.Join(", ", res.Reperes.ToArray()));
            PromptStringOptions pso = new PromptStringOptions($"\n{quoi}: ")
            { AllowSpaces = false };
            PromptResult pr = ed.GetString(pso);
            if (pr.Status != PromptStatus.OK) return false;

            string t = (pr.StringResult ?? string.Empty).Trim();
            foreach (string r in res.Reperes)
            {
                if (string.Equals(r, t, StringComparison.OrdinalIgnoreCase))
                {
                    repere = r;
                    return true;
                }
            }
            ed.WriteMessage($"\n« {t} » n'est pas un ouvrage de ce plan.");
            return false;
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  INFiltration : l'etude de sol, dont seul le DECLENCHEUR se dessine
        // ─────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// `etude_sol_infiltration`, le constat que CPS seul pose. L'etude est un
        /// document ; l'ouvrage qui la rend exigible, lui, se dessine depuis que la
        /// charte porte les trois dispositifs de gestion EP.
        /// </summary>
        private static void CoterInfiltration(Document doc, Database db, Editor ed)
        {
            ed.WriteMessage("\n" + EtudeSolRules.LEtudeEstUnDocument());
            ed.WriteMessage("\n" + EtudeSolRules.LeDeclencheurSeDessineDesormais());

            string code = DemandeTerritoire(ed);
            bool cps = string.Equals(code, EtudeSolRules.LeSeulTerritoire,
                                     StringComparison.OrdinalIgnoreCase);
            if (cps)
            {
                ed.WriteMessage("\n" + EtudeSolRules.LeSeulTerritoire + " pose « "
                    + EtudeSolRules.Libelle + " » sous " + EtudeSolRules.Article
                    + " (« " + EtudeSolRules.Titre + " »).");
                ed.WriteMessage("\n" + EtudeSolRules.DeuxArticlesQuiSeSuivent());
            }
            else
            {
                ed.WriteMessage("\n" + EtudeSolRules.UnSeulTerritoireLaPose());
            }

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    int puits = 0, noues = 0, bassins = 0;

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId,
                                                             OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);
                    foreach (ObjectId id in btr)
                    {
                        BlockReference bref = tr.GetObject(id, OpenMode.ForRead)
                            as BlockReference;
                        if (bref == null) continue;
                        ObjetDeConstat oc = SymbolesConstatsRules.Objet(
                            ReseauLecture.NomBloc(tr, bref));
                        if (oc == ObjetDeConstat.PuitsInfiltration) puits++;
                        else if (oc == ObjetDeConstat.Noue) noues++;
                        else if (oc == ObjetDeConstat.BassinRetention) bassins++;
                    }

                    ed.WriteMessage("\nAu plan : " + puits + " puits d'infiltration, "
                        + noues + " noue(s), " + bassins + " bassin(s) de retention.");

                    VerdictEtudeSol v = EtudeSolRules.Juger(puits, noues, bassins);
                    ed.WriteMessage("\n" + EtudeSolRules.NomVerdict(v) + " -- "
                        + EtudeSolRules.Explication(v));
                    if (bassins > 0 && puits + noues == 0)
                        ed.WriteMessage("\n"
                            + EtudeSolRules.LeBassinNInfiltrePasForcement());

                    if (puits + noues + bassins == 0)
                        ed.WriteMessage("\nAucun des trois symboles n'est pose : si le"
                            + " projet infiltre, posez-les par COTATION SYMbole"
                            + " (PUIts, NOUe, RETention) et relancez. Un plan muet"
                            + " n'est pas un plan sans ouvrage.");

                    ed.WriteMessage("\nCe mode ne dessine rien : COTATION SYMbole pose"
                        + " les ouvrages, et l'etude elle-meme n'est pas un trait.");

                    tr.Commit();
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage("\nErreur : " + ex.Message);
                    tr.Abort();
                }
            }
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  REParation : l'obligation d'entretien, et l'article qui manquait
        // ─────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// `entretien_reparation`. Le dessin ne dira jamais si l'entretien a ete fait ;
        /// ce mode cite l'article du territoire -- ce que `EntretienRules` avait
        /// annonce comme hors de sa portee -- et rassemble ce que le plan designe.
        /// </summary>
        private static void CoterReparation(Document doc, Database db, Editor ed)
        {
            ed.WriteMessage("\n" + EntretienReparationRules.UnEtatPasUnActe());
            ed.WriteMessage("\n"
                + EntretienReparationRules.ConclusionContreObligation());

            string code = DemandeTerritoire(ed);
            TerritoireEntretien t = EntretienReparationRules.Territoire(code);
            if (t == null)
                ed.WriteMessage("\n« " + (string.IsNullOrEmpty(code) ? "aucun" : code)
                    + " » ne pose pas cette question : "
                    + EntretienReparationRules.NbQuiPosent + " des "
                    + EntretienReparationRules.NbTerritoiresAuTotal
                    + " la posent, et CPS n'en est pas. Le releve suit ; aucun article"
                    + " ne sera cite.");
            else
            {
                ed.WriteMessage("\n" + EntretienReparationRules.Ligne(code));
                ed.WriteMessage("\n" + EntretienReparationRules.LArticleEtaitLeManque());
                if (EntretienReparationRules.NbArticles(code) >= 3)
                    ed.WriteMessage("\n"
                        + EntretienReparationRules.TroisArticlesPourUneQuestion());
            }

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    int ouvrages = 0, annotations = 0;
                    List<string> poses = new List<string>();

                    BlockTable bt = (BlockTable)tr.GetObject(db.BlockTableId,
                                                             OpenMode.ForRead);
                    BlockTableRecord btr = (BlockTableRecord)tr.GetObject(
                        bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);
                    foreach (ObjectId id in btr)
                    {
                        Entity ent = tr.GetObject(id, OpenMode.ForRead) as Entity;
                        if (ent == null) continue;

                        BlockReference bref = ent as BlockReference;
                        if (bref != null)
                        {
                            // Les installations de pretraitement ont des symboles
                            // depuis COTATION SYMbole : EntretienRules disait le
                            // contraire, et ce n'est plus vrai.
                            ObjetDeConstat oc = SymbolesConstatsRules.Objet(
                                ReseauLecture.NomBloc(tr, bref));
                            if (oc == ObjetDeConstat.SeparateurGraisses
                                || oc == ObjetDeConstat.SeparateurFecules
                                || oc == ObjetDeConstat.SeparateurHydrocarbures)
                            {
                                ouvrages++;
                                string nom = SymbolesConstatsRules.NomDuBloc(oc);
                                if (!poses.Contains(nom)) poses.Add(nom);
                            }
                            continue;
                        }

                        if (!string.Equals(ent.Layer, CalquesArod.Observations,
                                           StringComparison.OrdinalIgnoreCase)) continue;
                        if (ent is MText || ent is DBText || ent is MLeader)
                            annotations++;
                    }

                    if (poses.Count > 0)
                        ed.WriteMessage("\nInstallations de pretraitement au plan : "
                            + string.Join(", ", poses.ToArray())
                            + " -- chacune a son propre article d'entretien dans le"
                            + " reglement du territoire.");

                    VerdictEntretien v = EntretienReparationRules.Juger(code, ouvrages,
                                                                        annotations);
                    ed.WriteMessage("\n" + ouvrages + " ouvrage(s) a entretenir lu(s), "
                        + annotations + " observation(s) sur "
                        + CalquesArod.Observations + " : "
                        + EntretienReparationRules.NomVerdict(v) + ".");

                    ed.WriteMessage("\n" + EntretienRules.FrequenceNonSpecifiee);
                    ed.WriteMessage("\n" + EntretienReparationRules.RienNEstRecalcule());
                    ed.WriteMessage("\nPour l'ORDRE -- lesquels d'abord --, "
                        + "COTATION ENTretien ; pour l'auto-curage, COTATION CUrage ;"
                        + " pour le vocabulaire des observations, COTATION ITV.");

                    tr.Commit();
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage("\nErreur : " + ex.Message);
                    tr.Abort();
                }
            }
        }

        // ─────────────────────────────────────────────────────────────────────────
        //  MINi : le diametre minimal AU SEUIL DU TERRITOIRE
        // ─────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// `branchement_diametre_insuffisant`, juge au seuil du territoire et non a
        /// celui de T1. C'est la correction d'un defaut que la page avait signale :
        /// le nombre etait juste, sa portee ne l'etait pas.
        /// </summary>
        private static void CoterDiametreMini(Document doc, Database db, Editor ed)
        {
            ed.WriteMessage("\n" + DiametreTerritoireRules.LaPorteeEtaitLeDefaut());

            string code = DemandeTerritoire(ed);
            bool pose = DiametreTerritoireRules.Pose(code);
            SeuilDiametre[] seuils = DiametreTerritoireRules.SeuilsDe(code);

            if (!pose)
            {
                ed.WriteMessage("\n« " + (string.IsNullOrEmpty(code) ? "aucun" : code)
                    + " » ne pose pas ce constat : "
                    + DiametreTerritoireRules.NbQuiPosent + " des "
                    + DiametreTerritoireRules.NbTerritoiresAuTotal + " le posent ("
                    + string.Join(", ", new List<string>(
                        DiametreTerritoireRules.QuiPosent).ToArray())
                    + "). Le releve suit, et aucun diametre ne sera juge : un seuil"
                    + " ne se transpose pas d'un reglement a un autre.");
            }
            else if (seuils.Length == 0)
            {
                ed.WriteMessage("\n" + DiametreTerritoireRules.T12NEcritQueLaPente());
            }
            else
            {
                ed.WriteMessage("\n" + code + " ecrit " + seuils.Length
                    + " seuil(s) :");
                foreach (SeuilDiametre sd in seuils)
                {
                    ed.WriteMessage("\n  " + DiametreTerritoireRules.NomObjet(sd.Objet)
                        + " : " + sd.MiniMm.ToString("0.##",
                            System.Globalization.CultureInfo.InvariantCulture)
                        + " mm -- " + sd.Article + " (« " + sd.Titre + " »), « "
                        + sd.Libelle + " »");
                    if (sd.Reserve != null)
                        ed.WriteMessage("\n      reserve : " + sd.Reserve);
                }
            }

            if (DiametreTerritoireRules.EcritLaPente(code))
                ed.WriteMessage("\n" + code + " ecrit aussi un plancher de pente de "
                    + DiametreTerritoireRules.PenteMiniPourcent.ToString("0.##",
                        System.Globalization.CultureInfo.InvariantCulture)
                    + " % dans la MEME question. "
                    + DiametreTerritoireRules.LesTroisAutoritesDeLaPente());

            ed.WriteMessage("\n" + DiametreTerritoireRules.LEndroitDuTuyauDecide());
            ed.WriteMessage("\n"
                + DiametreTerritoireRules.LaLimiteDecideEtElleManqueSouvent());

            using (Transaction tr = db.TransactionManager.StartTransaction())
            {
                try
                {
                    Reseau res = ReseauLecture.Lire(tr, db);
                    if (!FilEauCommands.Annonce(ed, res)) { tr.Abort(); return; }

                    // Les regards de branchement, par la meme voie que COTATION BPE :
                    // ce qui y aboutit est « dans le branchement », le reste ne l'est
                    // pas. Aucune autre definition n'est disponible sans la limite.
                    HashSet<string> bpe = new HashSet<string>(
                        StringComparer.OrdinalIgnoreCase);
                    foreach (string repere in res.Reperes)
                    {
                        string nomBloc = null;
                        ObjectId idOuv;
                        if (res.Symboles.TryGetValue(repere, out idOuv))
                        {
                            BlockReference bref = tr.GetObject(idOuv, OpenMode.ForRead)
                                as BlockReference;
                            if (bref != null) nomBloc = ReseauLecture.NomBloc(tr, bref);
                        }
                        if (LimiteProprieteRules.EstLimite(repere, nomBloc))
                            bpe.Add(repere);
                    }

                    int ecarts = 0, conformes = 0, sansSeuil = 0, illisibles = 0;
                    int sousLaPente = 0;

                    for (int i = 0; i < res.Canaux.Count; i++)
                    {
                        CanalFilEau c = res.Canaux[i];
                        bool dansLeBranchement =
                            bpe.Contains(c.AmontId ?? string.Empty)
                            || bpe.Contains(c.AvalId ?? string.Empty);

                        PipeType nature = PipeType.EauxUsees;
                        Situation situation = Situation.Enterree;
                        double diam = double.NaN;
                        bool lue = false;
                        if (i < res.CanauxIds.Count)
                        {
                            Entity ent = tr.GetObject(res.CanauxIds[i], OpenMode.ForRead)
                                as Entity;
                            string mat; double d;
                            if (ent != null
                                && PipeCommands.LireXData(ent, out nature, out d,
                                                          out mat, out situation))
                            {
                                lue = true;
                                if (d > 0) diam = d;
                            }
                        }
                        if (double.IsNaN(diam) && c.DiamAmont > 0) diam = c.DiamAmont;

                        string repere = (c.AmontId ?? "?") + "-" + (c.AvalId ?? "?");

                        // Sans nature lue, l'objet « branchement » n'est pas etabli :
                        // rien n'est devine, et le canal est compte illisible.
                        ObjetDuDiametre objet = lue
                            ? DiametreTerritoireRules.ObjetDuPlan(nature, situation,
                                                                  dansLeBranchement)
                            : ObjetDuDiametre.Indetermine;

                        VerdictDiametreTerritoire v = objet == ObjetDuDiametre.Indetermine
                            ? VerdictDiametreTerritoire.NonControlable
                            : DiametreTerritoireRules.Juger(code, objet, diam);

                        if (v == VerdictDiametreTerritoire.SousLeMini)
                        {
                            ecarts++;
                            ed.WriteMessage("\n  ⚠ "
                                + DiametreTerritoireRules.LibelleEcart(repere, code,
                                                                       objet, diam));
                        }
                        else if (v == VerdictDiametreTerritoire.Conforme) conformes++;
                        else if (v == VerdictDiametreTerritoire.SeuilNonEcrit)
                            sansSeuil++;
                        else illisibles++;

                        if (DiametreTerritoireRules.SousLaPenteMini(code, c.Pente))
                        {
                            sousLaPente++;
                            ed.WriteMessage("\n  ⚠ " + repere + " pente "
                                + c.Pente.ToString("0.##",
                                    System.Globalization.CultureInfo.InvariantCulture)
                                + " % < "
                                + DiametreTerritoireRules.PenteMiniPourcent.ToString(
                                    "0.##",
                                    System.Globalization.CultureInfo.InvariantCulture)
                                + " % (" + code + ")");
                        }
                    }

                    ed.WriteMessage("\n" + ecarts + " ecart(s) de diametre, "
                        + conformes + " conforme(s), " + sansSeuil
                        + " hors seuil ecrit, " + illisibles + " non controlable(s)"
                        + (DiametreTerritoireRules.EcritLaPente(code)
                           ? ", " + sousLaPente + " sous le plancher de pente" : "")
                        + ".");
                    ed.WriteMessage("\n"
                        + DiametreTerritoireRules.LaColonneDeChuteEstUnAutreConstat());
                    ed.WriteMessage("\nCe mode ne dessine rien : COTATION BPE etiquette"
                        + " deja les ecarts au regard, et COTATION DEFauts annote un"
                        + " desordre quand il est chiffrable.");

                    tr.Commit();
                }
                catch (System.Exception ex)
                {
                    ed.WriteMessage("\nErreur : " + ex.Message);
                    tr.Abort();
                }
            }
        }
    }
}
