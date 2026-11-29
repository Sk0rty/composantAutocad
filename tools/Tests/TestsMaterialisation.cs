using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// Le banc de la MATERIALISATION DE LA LIMITE PUBLIC/PRIVE
    /// (`COTATION MATerialisation`).
    ///
    /// Ce passage atteste une CORRECTION de `COTATION LIMite` -- le gabarit a bien un
    /// calque de fond cadastral, et il etait deja dans la liste d'appartenance sans
    /// constante -- et la separation des TROIS sens du mot, dont le plan n'atteint qu'un.
    /// </summary>
    internal static class TestsMaterialisation
    {
        internal static void Tout()
        {
            LeCalque();
            TroisSens();
            Fond();
            Q019();
            Gabarit();
            Bilans();
            Textes();
            Plafond();
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void LeCalque()
        {
            Banc.Groupe("Materialisation : le calque existait, sans constante pour le lire");

            Banc.Verifie("le calque de fond cadastral est nomme",
                         MaterialisationRules.CalqueDuFond(), "A002-CADASTRE");
            Banc.Verifie("sa couleur ACI est celle de la charte",
                         (int)MaterialisationRules.AciDuFond(), 251);
            Banc.Verifie("il appartient bien au gabarit",
                         MaterialisationRules.LeCalqueEstDansLaCharte(), true);
            Banc.Verifie("CalquesArod le reconnait par la constante",
                         CalquesArod.Existe(CalquesArod.Cadastre), true);
            Banc.Verifie("et par son nom litteral, insensible a la casse",
                         CalquesArod.Existe("a002-cadastre"), true);

            // La liste du gabarit n'a pas change de taille : la constante REMPLACE le
            // litteral, elle ne s'ajoute pas.
            Banc.Verifie("toujours 27 calques au gabarit", CalquesArod.Tous.Count, 27);

            // Il est voisin de la legende, et les deux sont distincts.
            Banc.Verifie("le cadastre n'est pas la legende",
                         CalquesArod.Cadastre == CalquesArod.Legende, false);
            Banc.Verifie("les deux commencent par A002",
                         CalquesArod.Cadastre.StartsWith("A002")
                         && CalquesArod.Legende.StartsWith("A002"), true);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void TroisSens()
        {
            Banc.Groupe("Materialisation : trois sens, le plan n'en atteint qu'un");

            Banc.Verifie("le plan ne voit pas le terrain",
                         MaterialisationRules.LePlanPeutRepondre(
                             SensMaterialisation.SurLeTerrain), false);
            Banc.Verifie("il lit le plan",
                         MaterialisationRules.LePlanPeutRepondre(
                             SensMaterialisation.AuPlan), true);
            Banc.Verifie("il n'a aucune designation a lire",
                         MaterialisationRules.LePlanPeutRepondre(
                             SensMaterialisation.Designee), false);

            // UN sur trois, compte et non affirme.
            int atteints = 0;
            foreach (SensMaterialisation s in new[] { SensMaterialisation.SurLeTerrain,
                                                      SensMaterialisation.AuPlan,
                                                      SensMaterialisation.Designee })
            {
                if (MaterialisationRules.LePlanPeutRepondre(s)) atteints++;
                Banc.Verifie("« " + s + " » a un nom en clair",
                             !string.IsNullOrEmpty(MaterialisationRules.NomSens(s)), true);
            }
            Banc.Verifie("un seul des trois sens est atteint", atteints, 1);
            Banc.Verifie("le texte recompte le meme un",
                         MaterialisationRules.TroisSensUnSeulAtteint().Contains(
                             "N'EN ATTEINT QU'1"), true);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Fond()
        {
            Banc.Groupe("Materialisation : ce que le dessin documente de la frontiere");

            // Les quatre etats, et la distinction calque absent / calque vide.
            Banc.Verifie("calque absent",
                         MaterialisationRules.JugerFond(false, 0),
                         VerdictFondCadastral.CalqueAbsent);
            Banc.Verifie("calque absent, meme avec un compte absurde",
                         MaterialisationRules.JugerFond(false, 900),
                         VerdictFondCadastral.CalqueAbsent);
            Banc.Verifie("calque present et vide",
                         MaterialisationRules.JugerFond(true, 0),
                         VerdictFondCadastral.CalqueVide);
            Banc.Verifie("un compte negatif compte comme vide",
                         MaterialisationRules.JugerFond(true, -3),
                         VerdictFondCadastral.CalqueVide);
            Banc.Verifie("deux entites : trop peu pour un parcellaire",
                         MaterialisationRules.JugerFond(true, 2),
                         VerdictFondCadastral.TropPeuPourUnParcellaire);
            Banc.Verifie("juste sous le seuil : encore trop peu",
                         MaterialisationRules.JugerFond(
                             true, MaterialisationRules.SeuilParcellaire - 1),
                         VerdictFondCadastral.TropPeuPourUnParcellaire);
            Banc.Verifie("pile au seuil : un fond",
                         MaterialisationRules.JugerFond(
                             true, MaterialisationRules.SeuilParcellaire),
                         VerdictFondCadastral.FondPresent);
            Banc.Verifie("largement au-dessus : un fond",
                         MaterialisationRules.JugerFond(true, 4000),
                         VerdictFondCadastral.FondPresent);

            foreach (VerdictFondCadastral v in new[] { VerdictFondCadastral.CalqueAbsent,
                                                       VerdictFondCadastral.CalqueVide,
                                                       VerdictFondCadastral.TropPeuPourUnParcellaire,
                                                       VerdictFondCadastral.FondPresent })
            {
                Banc.Verifie("« " + v + " » a un nom",
                             !string.IsNullOrEmpty(
                                 MaterialisationRules.NomVerdictFond(v)), true);
                Banc.Verifie("« " + v + " » a une explication",
                             MaterialisationRules.Explication(v).Length > 120, true);
            }

            // L'explication du fond PRESENT avertit : ca ne rend pas la limite mesurable.
            Banc.Verifie("un fond pose n'autorise aucune mesure",
                         MaterialisationRules.Explication(
                             VerdictFondCadastral.FondPresent)
                         .Contains("INDIFFERENCIEE"), true);
            Banc.Verifie("et renvoie au refus de LIMite",
                         MaterialisationRules.Explication(
                             VerdictFondCadastral.FondPresent)
                         .Contains("COTATION LIMite"), true);
            // Celle du calque absent ne conclut RIEN sur le terrain.
            Banc.Verifie("un calque absent ne dit rien du terrain",
                         MaterialisationRules.Explication(
                             VerdictFondCadastral.CalqueAbsent)
                         .Contains("ne dit RIEN de ce qui la materialise sur le terrain"),
                         true);
            // Celle du calque vide cite les trois fonds admis.
            Banc.Verifie("les trois fonds admis sont cites",
                         MaterialisationRules.LesTroisFonds.Count, 3);
            Banc.Verifie("dont l'extrait cadastral",
                         MaterialisationRules.LesTroisFonds[2], "extrait cadastral");
            foreach (string f in MaterialisationRules.LesTroisFonds)
            {
                Banc.Verifie("« " + f + " » est dans l'explication du calque vide",
                             MaterialisationRules.Explication(
                                 VerdictFondCadastral.CalqueVide).Contains(f), true);
            }
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Q019()
        {
            Banc.Groupe("Materialisation : Q019 est de TERRAIN, et T1 seul la pose");

            // Le territoire est LU chez DISpositif, pas recopie : les deux doivent
            // s'accorder, et le banc le prouve territoire par territoire.
            Banc.Verifie("T1 pose Q019",
                         MaterialisationRules.EstLeTerritoireDeQ019("T1"), true);
            foreach (string c in new[] { "T2", "T4", "T5", "T6", "T7", "T8", "T9", "T10",
                                         "T11", "T12", "CPS", "VGP", "T3", "", null })
            {
                Banc.Verifie("« " + (c ?? "null") + " » ne la pose pas",
                             MaterialisationRules.EstLeTerritoireDeQ019(c), false);
            }
            Banc.Verifie("le territoire nomme ici est celui de DISpositif",
                         MaterialisationRules.EstLeTerritoireDeQ019(
                             MaterialisationRules.TerritoireDeQ019), true);

            // Les trois verdicts.
            Banc.Verifie("hors T1 : la question n'est pas posee",
                         MaterialisationRules.JugerQ019("T7", 1),
                         VerdictQ019.NonDemandee);
            Banc.Verifie("meme sans boite",
                         MaterialisationRules.JugerQ019("T7", 0),
                         VerdictQ019.NonDemandee);
            Banc.Verifie("T1 avec une boite : le dessin contredit l'absence",
                         MaterialisationRules.JugerQ019("T1", 1),
                         VerdictQ019.ContreditParLeDessin);
            Banc.Verifie("T1 sans boite : la question reste au terrain",
                         MaterialisationRules.JugerQ019("T1", 0),
                         VerdictQ019.ResteAuTerrain);
            Banc.Verifie("un compte negatif ne contredit rien",
                         MaterialisationRules.JugerQ019("T1", -1),
                         VerdictQ019.ResteAuTerrain);

            foreach (VerdictQ019 v in new[] { VerdictQ019.NonDemandee,
                                              VerdictQ019.ContreditParLeDessin,
                                              VerdictQ019.ResteAuTerrain })
            {
                Banc.Verifie("« " + v + " » a un nom",
                             !string.IsNullOrEmpty(
                                 MaterialisationRules.NomVerdictQ019(v)), true);
                Banc.Verifie("« " + v + " » a une explication",
                             MaterialisationRules.ExplicationQ019(v).Length > 120, true);
            }

            // LE POINT DELICAT : l'absence de boite ne repond PAS a Q019.
            Banc.Verifie("l'absence de boite ne tranche pas Q019",
                         MaterialisationRules.ExplicationQ019(VerdictQ019.ResteAuTerrain)
                         .Contains("OBSERVATION DE") , true);
            Banc.Verifie("et les marqueurs non-assainissement sont nommes",
                         MaterialisationRules.ExplicationQ019(VerdictQ019.ResteAuTerrain)
                         .Contains("piquet"), true);
            // La contradiction renvoie a DISpositif, qui la juge.
            Banc.Verifie("la contradiction renvoie a DISpositif",
                         MaterialisationRules.ExplicationQ019(
                             VerdictQ019.ContreditParLeDessin)
                         .Contains("COTATION DISpositif"), true);
            // Et le non-demande recompte 1 sur 13 depuis DISpositif.
            Banc.Verifie("le non-demande recompte 1 sur 13",
                         MaterialisationRules.ExplicationQ019(VerdictQ019.NonDemandee)
                         .Contains("un territoire sur 13"), true);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Gabarit()
        {
            Banc.Groupe("Materialisation : ce que le gabarit porte vraiment");

            Banc.Verifie("deux entites sur le calque, au gabarit",
                         MaterialisationRules.EntitesDuGabarit, 2);
            Banc.Verifie("la polyligne mesure 17,247 m",
                         MaterialisationRules.LongueurDeLaPolyligneM, 17.247);
            Banc.Verifie("la hachure est en ANSI31",
                         MaterialisationRules.MotifDeLaHachure, "ANSI31");

            // Le gabarit lui-meme tombe dans « trop peu pour un parcellaire » : c'est le
            // temoin que le seuil est cale sur un fait, pas sur une intuition.
            Banc.Verifie("le gabarit est « trop peu pour un parcellaire »",
                         MaterialisationRules.JugerFond(
                             true, MaterialisationRules.EntitesDuGabarit),
                         VerdictFondCadastral.TropPeuPourUnParcellaire);
            Banc.Verifie("le seuil est au-dessus du compte du gabarit",
                         MaterialisationRules.SeuilParcellaire
                         > MaterialisationRules.EntitesDuGabarit, true);

            // La chaine cadastrale de l'app : quatre modules, nommes.
            Banc.Verifie("quatre modules de l'app traitent le cadastre",
                         MaterialisationRules.ChaineCadastraleDeLApp.Count, 4);
            foreach (string m in MaterialisationRules.ChaineCadastraleDeLApp)
            {
                Banc.Verifie("chaque module est nomme avec son fichier",
                             m.Contains(".js"), true);
            }
            Banc.Verifie("l'import de parcelles est cite",
                         MaterialisationRules.ChaineCadastraleDeLApp[0].Contains(
                             "parcelles cadastre"), true);
            Banc.Verifie("et l'export L93 aussi",
                         MaterialisationRules.ChaineCadastraleDeLApp[3].Contains(
                             "Lambert 93"), true);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Bilans()
        {
            Banc.Groupe("Materialisation : le bilan");

            Banc.Verifie("bilan nul",
                         MaterialisationRules.Bilan(null), "Aucun bilan.");

            BilanMaterialisation b = new BilanMaterialisation { Ouvrages = 9, Boites = 1 };
            Banc.Verifie("sans le calque, le bilan le dit",
                         MaterialisationRules.Bilan(b).Contains(
                             "n'est pas dans ce dessin"), true);
            Banc.Verifie("et ne montre aucun compte d'entites",
                         MaterialisationRules.Bilan(b).Contains("entite(s)"), false);

            b.CalqueCadastrePresent = true;
            Banc.Verifie("calque present et vide",
                         MaterialisationRules.Bilan(b).Contains(
                             "existe, et ne porte rien"), true);
            Banc.Verifie("le compte d'entites apparait",
                         MaterialisationRules.Bilan(b).Contains("(0 entite(s))"), true);

            b.EntitesSurLeCadastre = 2;
            Banc.Verifie("deux entites : trop peu",
                         MaterialisationRules.Bilan(b).Contains("TROP PEU"), true);

            b.EntitesSurLeCadastre = 4210;
            Banc.Verifie("un vrai fond est annonce",
                         MaterialisationRules.Bilan(b).Contains(
                             "un fond cadastral est pose"), true);
            Banc.Verifie("avec son compte",
                         MaterialisationRules.Bilan(b).Contains("(4210 entite(s))"), true);
            Banc.Verifie("et le compte des boites reste en tete",
                         MaterialisationRules.Bilan(b).StartsWith(
                             "1 boite(s) sur 9 ouvrage(s)"), true);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Textes()
        {
            Banc.Groupe("Materialisation : les textes, et la correction de LIMite");

            string c = MaterialisationRules.LeCalqueExistePourtant();
            Banc.Verifie("la correction s'annonce comme telle",
                         c.StartsWith("CORRECTION DE COTATION LIMite"), true);
            Banc.Verifie("elle cite l'affirmation corrigee",
                         c.Contains("N'A NI CALQUE NI BLOC POUR ELLE"), true);
            Banc.Verifie("elle dit laquelle des deux moities etait fausse",
                         c.Contains("la premiere est FAUSSE"), true);
            Banc.Verifie("elle nomme le calque et sa couleur",
                         c.Contains("A002-CADASTRE") && c.Contains("251"), true);
            Banc.Verifie("elle cite les deux autorites",
                         c.Contains("logique_metier_plan_arod.md")
                         && c.Contains("format_plan_arod.md"), true);
            Banc.Verifie("elle dit qu'il etait deja dans Tous, sans constante",
                         c.Contains("SANS CONSTANTE"), true);
            Banc.Verifie("et maintient ce que LIMite avait de juste",
                         c.Contains("qu'UNE fois"), true);

            string t = MaterialisationRules.LaConclusionTientLaRaisonChange;
            Banc.Verifie("la conclusion de LIMite tient",
                         t.Contains("TIENT"), true);
            Banc.Verifie("la raison, elle, change",
                         t.Contains("RIEN NE LA DESIGNE"), true);
            Banc.Verifie("et ca change la recommandation",
                         t.Contains("change la") && t.Contains("recommandation"), true);

            string a = MaterialisationRules.LAppSaitDejaFaireCeQuiManque();
            Banc.Verifie("les quatre modules sont recomptes",
                         a.Contains("4 modules"), true);
            Banc.Verifie("le « au lieu d'ouvrages » est cite mot pour mot",
                         a.Contains("au lieu d'ouvrages"), true);
            Banc.Verifie("et le maillon manquant est nomme",
                         a.Contains("DESIGNATION"), true);

            foreach (string s in new[] { MaterialisationRules.HorsControle,
                                         MaterialisationRules.PourquoiAucunDessin,
                                         MaterialisationRules.TroisSensUnSeulAtteint() })
            {
                Banc.Verifie("un texte de fond fait au moins 250 signes",
                             s.Length >= 250, true);
            }
            Banc.Verifie("le refus de deviner la limite est MAINTENU",
                         MaterialisationRules.PourquoiAucunDessin.Contains(
                             "maintenu mot pour mot"), true);
            Banc.Verifie("et il nomme les trois fausses pistes",
                         MaterialisationRules.PourquoiAucunDessin.Contains("cloture")
                         && MaterialisationRules.PourquoiAucunDessin.Contains("mur")
                         && MaterialisationRules.PourquoiAucunDessin.Contains(
                             "alignement des regards"), true);

            // La correction, verifiee DEPUIS CE COTE, chez LIMite.
            Banc.Verifie("LIMite porte la correction",
                         LimiteProprieteRules.LimiteNonDessinee.Contains(
                             "CORRECTION APPORTEE PAR COTATION MATerialisation"), true);
            Banc.Verifie("et sa recommandation est corrigee",
                         LimiteProprieteRules.CeQuiRendraitMesurable.Contains(
                             "Le calque EXISTE deja"), true);
            Banc.Verifie("son hors-controle parle de DESIGNATION",
                         LimiteProprieteRules.HorsControle.Contains(
                             "faute de limite DESIGNEE"), true);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Plafond()
        {
            Banc.Groupe("Materialisation : le plafond U+00FF du gabarit");

            List<string> textes = new List<string>
            {
                MaterialisationRules.LeCalqueExistePourtant(),
                MaterialisationRules.LaConclusionTientLaRaisonChange,
                MaterialisationRules.LAppSaitDejaFaireCeQuiManque(),
                MaterialisationRules.TroisSensUnSeulAtteint(),
                MaterialisationRules.HorsControle,
                MaterialisationRules.PourquoiAucunDessin,
                MaterialisationRules.CalqueDuFond(),
                MaterialisationRules.MotifDeLaHachure,
                MaterialisationRules.TerritoireDeQ019
            };
            foreach (SensMaterialisation s in new[] { SensMaterialisation.SurLeTerrain,
                                                      SensMaterialisation.AuPlan,
                                                      SensMaterialisation.Designee })
            {
                textes.Add(MaterialisationRules.NomSens(s));
            }
            foreach (VerdictFondCadastral v in new[] { VerdictFondCadastral.CalqueAbsent,
                                                       VerdictFondCadastral.CalqueVide,
                                                       VerdictFondCadastral.TropPeuPourUnParcellaire,
                                                       VerdictFondCadastral.FondPresent })
            {
                textes.Add(MaterialisationRules.NomVerdictFond(v));
                textes.Add(MaterialisationRules.Explication(v));
            }
            foreach (VerdictQ019 v in new[] { VerdictQ019.NonDemandee,
                                              VerdictQ019.ContreditParLeDessin,
                                              VerdictQ019.ResteAuTerrain })
            {
                textes.Add(MaterialisationRules.NomVerdictQ019(v));
                textes.Add(MaterialisationRules.ExplicationQ019(v));
            }
            foreach (string x in MaterialisationRules.LesTroisFonds) textes.Add(x);
            foreach (string x in MaterialisationRules.ChaineCadastraleDeLApp) textes.Add(x);

            BilanMaterialisation b = new BilanMaterialisation {
                Ouvrages = 9, Boites = 1, CalqueCadastrePresent = true,
                EntitesSurLeCadastre = 2, Territoire = "T1" };
            textes.Add(MaterialisationRules.Bilan(b));

            int maxi = 0;
            foreach (string s in textes)
            {
                if (s == null) continue;
                foreach (char ch in s) { if (ch > maxi) maxi = ch; }
            }
            Banc.Verifie("aucun caractere au-dessus de U+00FF", maxi <= 0xFF, true);
        }
    }
}
