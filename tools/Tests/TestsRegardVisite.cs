using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// Le banc du REGARD DE VISITE (`COTATION VISite`).
    ///
    /// C'est l'ouvrage le mieux couvert du referentiel : le banc verifie d'abord que ce
    /// passage ne REFAIT pas ce que RegardCoteRules, EspacementRegardsRules et
    /// RegardBranchementRules tiennent deja. Lui restent la CUNETTE -- la troisieme regle
    /// du S6.2, que rien ne lisait --, le ROLE de chaque regard, et les dix familles de
    /// desordres dont deux sans code.
    /// </summary>
    internal static class TestsRegardVisite
    {
        internal static void Tout()
        {
            PasDeDoublon();
            Cunettes();
            Roles();
            Familles();
            Libelles();
            Bilans();
            Textes();
            Plafond();
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void PasDeDoublon()
        {
            Banc.Groupe("Regard de visite : ce qui est deja tenu ailleurs");

            // Le bareme d'acces reste chez RegardCoteRules : ce passage ne le redit pas.
            Banc.Verifie("l'acces d'un regard de 100 cm reste chez RegardCoteRules",
                         RegardCoteRules.Acces(100.0, 100.0, true),
                         AccesRegard.Visitable);
            Banc.Verifie("et celui de 80 cm aussi",
                         RegardCoteRules.Acces(80.0, 80.0, true), AccesRegard.Harnais);
            // Le 80 m reste chez EspacementRegardsRules.
            Banc.Verifie("le maximum de 80 m reste chez EspacementRegardsRules",
                         EspacementRegardsRules.MaximumM, 80.0);
            // Le prix reste chez RegardBranchementRules.
            Banc.Verifie("le prix d'un 40x40 reste chez RegardBranchementRules",
                         RegardBranchementRules.PrixRegardEuro(40.0), 100.0);
            // Et la reconnaissance du RLP chez LimiteProprieteRules.
            Banc.Verifie("le RLP reste reconnu par LimiteProprieteRules",
                         LimiteProprieteRules.EstLimite("RLP", null), true);
        }

        private static void Cunettes()
        {
            Banc.Groupe("Regard de visite : la cunette et sa borne (S6.2, F70-I p.35)");

            // Un seul depart : la borne est son diametre.
            Banc.Verifie("un depart de 160 borne la cunette a 160 mm",
                         RegardVisiteRules.CunetteMaxiMm(
                             new List<double> { 160.0 }), 160.0);
            Banc.Verifie("et le verdict dit « borne unique »",
                         RegardVisiteRules.JugerCunette(new List<double> { 160.0 }),
                         VerdictCunette.BorneUnique);

            // Plusieurs departs : la PLUS PETITE, la plus contraignante.
            Banc.Verifie("deux departs : la plus petite borne est retenue",
                         RegardVisiteRules.CunetteMaxiMm(
                             new List<double> { 200.0, 160.0 }), 160.0);
            Banc.Verifie("l'ordre ne change rien",
                         RegardVisiteRules.CunetteMaxiMm(
                             new List<double> { 160.0, 200.0 }), 160.0);
            Banc.Verifie("et le verdict le dit",
                         RegardVisiteRules.JugerCunette(
                             new List<double> { 200.0, 160.0 }),
                         VerdictCunette.BorneLaPlusContraignante);
            Banc.Verifie("trois departs aussi",
                         RegardVisiteRules.CunetteMaxiMm(
                             new List<double> { 300.0, 110.0, 200.0 }), 110.0);

            // Aucun depart lisible : aucune borne, et aucune n'est inventee.
            Banc.Verifie("aucun depart -> pas de borne",
                         double.IsNaN(RegardVisiteRules.CunetteMaxiMm(
                             new List<double>())), true);
            Banc.Verifie("et le verdict dit « sans borne »",
                         RegardVisiteRules.JugerCunette(new List<double>()),
                         VerdictCunette.SansBorne);
            Banc.Verifie("une liste nulle ne plante pas",
                         double.IsNaN(RegardVisiteRules.CunetteMaxiMm(null)), true);
            // Les diametres illisibles sont ecartes, pas comptes a zero.
            Banc.Verifie("un NaN est ecarte, pas compte",
                         RegardVisiteRules.CunetteMaxiMm(
                             new List<double> { double.NaN, 160.0 }), 160.0);
            Banc.Verifie("un zero aussi",
                         RegardVisiteRules.CunetteMaxiMm(
                             new List<double> { 0.0, 160.0 }), 160.0);
            Banc.Verifie("un negatif aussi",
                         RegardVisiteRules.CunetteMaxiMm(
                             new List<double> { -200.0, 160.0 }), 160.0);
            Banc.Verifie("que des illisibles -> pas de borne",
                         double.IsNaN(RegardVisiteRules.CunetteMaxiMm(
                             new List<double> { double.NaN, 0.0 })), true);
            // Et le verdict suit : un seul diametre LISIBLE sur deux reste « unique ».
            Banc.Verifie("un seul lisible sur deux reste « borne unique »",
                         RegardVisiteRules.JugerCunette(
                             new List<double> { double.NaN, 160.0 }),
                         VerdictCunette.BorneUnique);

            foreach (VerdictCunette v in Enum.GetValues(typeof(VerdictCunette)))
            {
                Banc.Verifie("le verdict " + v + " a un nom",
                             RegardVisiteRules.NomVerdictCunette(v) != null, true);
            }
        }

        private static void Roles()
        {
            Banc.Groupe("Regard de visite : le role, d'apres arrivees et departs");

            Banc.Verifie("deux arrivees, un depart -> intermediaire",
                         RegardVisiteRules.Role(2, 1), RoleRegard.Intermediaire);
            Banc.Verifie("une arrivee, un depart -> intermediaire aussi",
                         RegardVisiteRules.Role(1, 1), RoleRegard.Intermediaire);
            Banc.Verifie("aucune arrivee, un depart -> tete de reseau",
                         RegardVisiteRules.Role(0, 1), RoleRegard.Tete);
            Banc.Verifie("des arrivees, aucun depart -> terminus",
                         RegardVisiteRules.Role(1, 0), RoleRegard.Terminus);
            Banc.Verifie("ni l'un ni l'autre -> isole",
                         RegardVisiteRules.Role(0, 0), RoleRegard.Isole);
            // Plusieurs departs L'EMPORTE, c'est le cas qui merite d'etre vu.
            Banc.Verifie("deux departs -> plusieurs departs",
                         RegardVisiteRules.Role(1, 2), RoleRegard.PlusieursDeparts);
            Banc.Verifie("et meme sans arrivee",
                         RegardVisiteRules.Role(0, 2), RoleRegard.PlusieursDeparts);
            // Les comptes negatifs ne plantent pas.
            Banc.Verifie("des comptes negatifs sont ramenes a zero",
                         RegardVisiteRules.Role(-3, -2), RoleRegard.Isole);
            Banc.Verifie("un negatif d'un seul cote non plus",
                         RegardVisiteRules.Role(-1, 1), RoleRegard.Tete);

            foreach (RoleRegard r in Enum.GetValues(typeof(RoleRegard)))
            {
                Banc.Verifie("le role " + r + " a un nom",
                             RegardVisiteRules.NomRole(r) != null, true);
            }

            // Les deux cas sans rien a dire.
            Banc.Verifie("l'intermediaire n'a rien a expliquer",
                         RegardVisiteRules.Explication(RoleRegard.Intermediaire, false),
                         null);
            Banc.Verifie("la tete de reseau non plus",
                         RegardVisiteRules.Explication(RoleRegard.Tete, false), null);

            // Le terminus se lit DIFFEREMMENT selon qu'il est un RLP ou non.
            string rlp = RegardVisiteRules.Explication(RoleRegard.Terminus, true);
            Banc.Verifie("un terminus RLP est le cas ATTENDU",
                         rlp.Contains("ATTENDU"), true);
            Banc.Verifie("et le passage qui l'a etabli est nomme",
                         rlp.Contains("COTATION LIMite"), true);
            string pasRlp = RegardVisiteRules.Explication(RoleRegard.Terminus, false);
            Banc.Verifie("un terminus qui n'est pas un RLP est a lever",
                         pasRlp.Contains("A lever"), true);
            Banc.Verifie("les deux lectures du terminus sont differentes",
                         rlp == pasRlp, false);

            string div = RegardVisiteRules.Explication(RoleRegard.PlusieursDeparts,
                                                       false);
            Banc.Verifie("la division dit qu'elle n'est pas ordinaire",
                         div.Contains("n'est pas ordinaire"), true);
            Banc.Verifie("et propose des causes", div.Contains("sens d'ecoulement"),
                         true);
            string iso = RegardVisiteRules.Explication(RoleRegard.Isole, false);
            Banc.Verifie("l'isole propose aussi des causes",
                         iso.Contains("trace manquant"), true);
        }

        private static void Familles()
        {
            Banc.Groupe("Regard de visite : dix familles, huit codes");

            Banc.Verifie("dix familles de desordres",
                         RegardVisiteRules.FamillesDesordres.Count, 10);

            // Huit familles ont un code, deux n'en ont PAS.
            int avecCode = 0, sansCode = 0;
            List<string> orphelines = new List<string>();
            foreach (string f in RegardVisiteRules.FamillesDesordres)
            {
                if (RegardVisiteRules.CodeDeFamille(f) == null)
                {
                    sansCode++; orphelines.Add(f);
                }
                else avecCode++;
            }
            Banc.Verifie("huit ont un code", avecCode, 8);
            Banc.Verifie("deux n'en ont pas", sansCode, 2);
            Banc.Verifie("et ce sont « tv » et « dauphin »",
                         orphelines.Contains("tv") && orphelines.Contains("dauphin"),
                         true);

            // Les huit codes, un par un.
            Banc.Verifie("tampon -> TC", RegardVisiteRules.CodeDeFamille("tampon"),
                         "TC");
            Banc.Verifie("structure -> ST",
                         RegardVisiteRules.CodeDeFamille("structure"), "ST");
            Banc.Verifie("etancheite -> ET",
                         RegardVisiteRules.CodeDeFamille("etancheite"), "ET");
            Banc.Verifie("cunette -> CU", RegardVisiteRules.CodeDeFamille("cunette"),
                         "CU");
            Banc.Verifie("echelons -> EC",
                         RegardVisiteRules.CodeDeFamille("echelons"), "EC");
            Banc.Verifie("obstruction -> OB",
                         RegardVisiteRules.CodeDeFamille("obstruction"), "OB");
            Banc.Verifie("branchements -> BR",
                         RegardVisiteRules.CodeDeFamille("branchements"), "BR");
            Banc.Verifie("divers -> DV", RegardVisiteRules.CodeDeFamille("divers"),
                         "DV");
            Banc.Verifie("la casse est ignoree",
                         RegardVisiteRules.CodeDeFamille("TAMPON"), "TC");
            Banc.Verifie("une famille inconnue n'a pas de code",
                         RegardVisiteRules.CodeDeFamille("cheminee"), null);
            Banc.Verifie("une famille nulle ne plante pas",
                         RegardVisiteRules.CodeDeFamille(null), null);
            // Les huit codes sont tous distincts.
            List<string> codes = new List<string>();
            foreach (string f in RegardVisiteRules.FamillesDesordres)
            {
                string c = RegardVisiteRules.CodeDeFamille(f);
                if (c == null) continue;
                Banc.Verifie("le code " + c + " n'est pas un doublon",
                             codes.Contains(c), false);
                codes.Add(c);
            }
            // Et OB est bien celui que COTATION TE avait rencontre avec OB05.
            Banc.Verifie("OB est la famille de l'OB05 du te de visite",
                         TeVisiteRules.CodeObservationRegard.StartsWith(
                             RegardVisiteRules.CodeDeFamille("obstruction"),
                             StringComparison.Ordinal), true);
        }

        private static void Libelles()
        {
            Banc.Groupe("Regard de visite : les libelles");

            RegardDeVisite r = new RegardDeVisite { Repere = "R3", CoteCm = 60.0 };
            r.DiametresArrivee.Add(160.0);
            r.DiametresArrivee.Add(110.0);
            r.DiametresDepart.Add(200.0);
            string l = RegardVisiteRules.Libelle(r);
            Banc.Verifie("le libelle porte le repere", l.Contains("R3"), true);
            Banc.Verifie("la cote", l.Contains("60 cm"), true);
            Banc.Verifie("le role", l.Contains("intermediaire"), true);
            Banc.Verifie("les comptes", l.Contains("2 arrivee(s) / 1 depart(s)"), true);
            Banc.Verifie("et la borne de cunette", l.Contains("cunette <= 200 mm"),
                         true);
            Banc.Verifie("sans mention de RLP", l.Contains("RLP"), false);

            RegardDeVisite rlp = new RegardDeVisite { Repere = "BPE1", EstRlp = true };
            rlp.DiametresArrivee.Add(160.0);
            string l2 = RegardVisiteRules.Libelle(rlp);
            Banc.Verifie("le RLP est signale", l2.Contains("(RLP)"), true);
            Banc.Verifie("son terminus est dit", l2.Contains("TERMINUS"), true);
            Banc.Verifie("sans cote, rien n'est invente", l2.Contains("cm"), false);
            Banc.Verifie("et sans depart, aucune borne de cunette",
                         l2.Contains("cunette"), false);

            RegardDeVisite muet = new RegardDeVisite();
            Banc.Verifie("sans repere, un « ? » tient la place",
                         RegardVisiteRules.Libelle(muet).Contains("?"), true);
            Banc.Verifie("un regard nul ne plante pas",
                         RegardVisiteRules.Libelle(null), null);
        }

        private static void Bilans()
        {
            Banc.Groupe("Regard de visite : le bilan");

            BilanRegardVisite b = new BilanRegardVisite();
            b.Ouvrages = 14;
            RegardDeVisite r1 = new RegardDeVisite { Repere = "R1" };
            r1.DiametresDepart.Add(160.0);
            RegardDeVisite r2 = new RegardDeVisite { Repere = "R2" };
            r2.DiametresArrivee.Add(160.0);
            r2.DiametresDepart.Add(200.0);
            RegardDeVisite r3 = new RegardDeVisite { Repere = "R3" };
            r3.DiametresArrivee.Add(200.0);
            RegardDeVisite r4 = new RegardDeVisite { Repere = "R4" };
            r4.DiametresArrivee.Add(110.0);
            r4.DiametresDepart.Add(160.0);
            r4.DiametresDepart.Add(160.0);
            RegardDeVisite r5 = new RegardDeVisite { Repere = "R5" };
            b.Regards.Add(r1); b.Regards.Add(r2); b.Regards.Add(r3);
            b.Regards.Add(r4); b.Regards.Add(r5);

            string s = RegardVisiteRules.Bilan(b);
            Banc.Verifie("les regards sont comptes", s.Contains("5 regard(s)"), true);
            Banc.Verifie("sur le total des ouvrages", s.Contains("14 ouvrage(s)"), true);
            Banc.Verifie("le terminus est compte", s.Contains("1 terminus"), true);
            Banc.Verifie("la division aussi",
                         s.Contains("1 a plusieurs departs"), true);
            Banc.Verifie("l'isole aussi", s.Contains("1 isole(s)"), true);
            // R3 (terminus) et R5 (isole) n'ont pas de depart : deux sans borne.
            Banc.Verifie("et les deux sans borne de cunette",
                         s.Contains("2 sans borne de cunette"), true);

            Dictionary<RoleRegard, int> c = RegardVisiteRules.Comptes(b);
            Banc.Verifie("une tete de reseau", c[RoleRegard.Tete], 1);
            Banc.Verifie("un intermediaire", c[RoleRegard.Intermediaire], 1);
            Banc.Verifie("un terminus", c[RoleRegard.Terminus], 1);
            Banc.Verifie("une division", c[RoleRegard.PlusieursDeparts], 1);
            Banc.Verifie("un isole", c[RoleRegard.Isole], 1);
            Banc.Verifie("tous les roles ont une entree",
                         RegardVisiteRules.Comptes(null).Count,
                         Enum.GetValues(typeof(RoleRegard)).Length);

            BilanRegardVisite vide = new BilanRegardVisite();
            string sv = RegardVisiteRules.Bilan(vide);
            Banc.Verifie("un bilan vide se dit quand meme",
                         sv.Contains("0 regard(s)"), true);
            Banc.Verifie("sans parler de terminus", sv.Contains("terminus"), false);
            Banc.Verifie("ni de borne", sv.Contains("borne"), false);
            Banc.Verifie("un bilan nul ne plante pas",
                         RegardVisiteRules.Bilan(null), null);
        }

        private static void Textes()
        {
            Banc.Groupe("Regard de visite : ce qui est dit, et ses sources");

            string d = RegardVisiteRules.CeQuiEstDejaControle;
            Banc.Verifie("le passage commence par dire ce qu'il ne refait pas",
                         d.Contains("NE REFAIT PAS"), true);
            Banc.Verifie("les six modes sont nommes",
                         d.Contains("COTATION Regards")
                         && d.Contains("COTATION Espacement")
                         && d.Contains("FILEAU")
                         && d.Contains("COTATION Pentes")
                         && d.Contains("COTATION LIMite")
                         && d.Contains("RegardBranchementRules"), true);
            Banc.Verifie("et les trois qui restent sont annonces",
                         d.Contains("Reste trois choses"), true);

            string c = RegardVisiteRules.LaCunetteEtSaBorne;
            Banc.Verifie("la regle est citee mot pour mot",
                         c.Contains("LARGEUR DE LA CUNETTE"), true);
            Banc.Verifie("avec sa source",
                         c.Contains("F70-I p. 35"), true);
            Banc.Verifie("les trois regles du S6.2 sont comptees",
                         c.Contains("TROIS regles"), true);
            Banc.Verifie("et la troisieme dite non controlee",
                         c.Contains("ne l'etait PAS"), true);
            Banc.Verifie("la borne est dite etre la moitie du controle",
                         c.Contains("la moitie du controle"), true);
            Banc.Verifie("et le choix de la plus petite est justifie",
                         c.Contains("au singulier"), true);

            string a = RegardVisiteRules.ArriveesEtDeparts;
            Banc.Verifie("le schema de la maison est cite",
                         a.Contains("schema_troncon_regard_analysecana.json"), true);
            Banc.Verifie("les deux champs sont nommes",
                         a.Contains("nombreArrivees") && a.Contains("nombreDeparts"),
                         true);
            Banc.Verifie("les deux cas a voir sont dits",
                         a.Contains("DEUX CAS MERITENT"), true);
            Banc.Verifie("et rien n'est declare non conforme",
                         a.Contains("A LEVER"), true);

            string t = RegardVisiteRules.LesTroisDefautsDuSchema;
            Banc.Verifie("les trois defauts sont dits",
                         t.Contains("presenceCunette") && t.Contains("estEtanche")
                         && t.Contains("dispositifAntiIntrusion"), true);
            Banc.Verifie("avec leurs valeurs",
                         t.Contains("presumee ABSENTE")
                         && t.Contains("presumee ACQUISE"), true);
            Banc.Verifie("le cas reel est cite",
                         t.Contains("R4 SANS CUNETTE"), true);
            Banc.Verifie("avec sa preconisation",
                         t.Contains("rehab R4"), true);
            Banc.Verifie("et le parallele avec Q035 est fait",
                         t.Contains("Q035"), true);

            string f = RegardVisiteRules.DixFamillesHuitCodes;
            Banc.Verifie("dix familles et huit codes sont annonces",
                         f.Contains("DIX FAMILLES") && f.Contains("HUIT"), true);
            Banc.Verifie("les deux orphelines sont nommees",
                         f.Contains("« tv » et") && f.Contains("dauphin"), true);
            Banc.Verifie("le bloc du LISP est nomme",
                         f.Contains("AROD_REGARD"), true);
            Banc.Verifie("le passage qui l'a etabli aussi",
                         f.Contains("OB05"), true);
            Banc.Verifie("et la regle de conduite du pont est citee",
                         f.Contains("JAMAIS CLIQUES EN AVEUGLE"), true);

            string fo = RegardVisiteRules.LaFormeEstCarree;
            Banc.Verifie("les trois formes du schema sont dites",
                         fo.Contains("ROND"), true);
            Banc.Verifie("les neuf carres du gabarit aussi",
                         fo.Contains("neuf regards CARRES"), true);
            Banc.Verifie("l'impossibilite du rond est dite",
                         fo.Contains("NE PEUT DONC PAS"), true);
            Banc.Verifie("le trou du 90x90 est rappele",
                         fo.Contains("90x90"), true);
            Banc.Verifie("et dit deja connu",
                         fo.Contains("pas redecouverts"), true);

            string h = RegardVisiteRules.HorsControle;
            Banc.Verifie("le hors controle va jusqu'a six",
                         h.Contains("(6)"), true);
            Banc.Verifie("le radier contre la chute y est",
                         h.Contains("BRANCHEMENT EN CHUTE"), true);
            Banc.Verifie("avec le renvoi a BranchementRules",
                         h.Contains("BranchementRules"), true);
            Banc.Verifie("la decantation et les paliers aussi",
                         h.Contains("PALIERS"), true);

            string n = RegardVisiteRules.PourquoiAucunDessin;
            Banc.Verifie("vingtieme passage sans dessin",
                         n.Contains("vingtieme"), true);
            Banc.Verifie("la serie est dite boucler ici",
                         n.Contains("la serie"), true);
            Banc.Verifie("les quatre commandes du regard sont nommees",
                         n.Contains("REGARD le pose"), true);
            Banc.Verifie("et ce qui manquait est dit",
                         n.Contains("TROISIEME regle"), true);
        }

        private static void Plafond()
        {
            Banc.Groupe("Regard de visite : le plafond U+00FF");

            List<string> textes = new List<string>
            {
                RegardVisiteRules.CeQuiEstDejaControle,
                RegardVisiteRules.LaCunetteEtSaBorne,
                RegardVisiteRules.ArriveesEtDeparts,
                RegardVisiteRules.LesTroisDefautsDuSchema,
                RegardVisiteRules.DixFamillesHuitCodes,
                RegardVisiteRules.LaFormeEstCarree,
                RegardVisiteRules.HorsControle,
                RegardVisiteRules.PourquoiAucunDessin,
                RegardVisiteRules.Bilan(new BilanRegardVisite()),
            };
            foreach (RoleRegard r in Enum.GetValues(typeof(RoleRegard)))
            {
                textes.Add(RegardVisiteRules.NomRole(r));
                textes.Add(RegardVisiteRules.Explication(r, true));
                textes.Add(RegardVisiteRules.Explication(r, false));
            }
            foreach (VerdictCunette v in Enum.GetValues(typeof(VerdictCunette)))
                textes.Add(RegardVisiteRules.NomVerdictCunette(v));
            foreach (string f in RegardVisiteRules.FamillesDesordres)
            {
                textes.Add(f);
                textes.Add(RegardVisiteRules.CodeDeFamille(f));
            }
            RegardDeVisite r2 = new RegardDeVisite
            {
                Repere = "R3", CoteCm = 60.0, EstRlp = true
            };
            r2.DiametresArrivee.Add(160.0);
            r2.DiametresDepart.Add(200.0);
            textes.Add(RegardVisiteRules.Libelle(r2));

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
