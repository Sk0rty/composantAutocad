using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;
using AutoCADExtensions.Modules.Canalisations;

namespace ArodTests
{
    /// <summary>
    /// Le banc du TE DE VISITE EN PIED DE CHUTE (`COTATION PIed`).
    ///
    /// Ce passage CORRIGE COTATION TE : le « decalage » que celui-la signalait n'existe
    /// pas, onze territoires posant la question sur les colonnes EP. Le banc tient les
    /// comptes du depouillement, la non-exclusivite des deux autorites, la distinction des
    /// deux blocs, et le DN mini de 100 mm -- le seul controle COMPLET de la serie des
    /// pieces de pied.
    /// </summary>
    internal static class TestsPiedDeChute
    {
        internal static void Tout()
        {
            Territoires();
            Blocs();
            Diametres();
            Attendus();
            Libelles();
            Bilans();
            Textes();
            Plafond();
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Territoires()
        {
            Banc.Groupe("Pied de chute : onze territoires, et tous sur l'EP");

            Banc.Verifie("six territoires disent « te de visite »",
                         PiedDeChuteRules.TerritoiresTeDeVisite.Count, 6);
            Banc.Verifie("cinq disent « dispositif de visite »",
                         PiedDeChuteRules.TerritoiresDispositif.Count, 5);
            Banc.Verifie("soit ONZE en tout",
                         PiedDeChuteRules.TerritoiresEnTout(), 11);
            Banc.Verifie("trois interrogent la colonne EU elle-meme",
                         PiedDeChuteRules.TerritoiresColonneEu.Count, 3);
            Banc.Verifie("et le constat declare CINQ synonymes",
                         PiedDeChuteRules.SynonymesDuConstat.Count, 5);

            // Chaque entree porte son article : sans lui, la liste ne sert a rien.
            foreach (List<string> liste in new List<List<string>>
            {
                new List<string>(PiedDeChuteRules.TerritoiresTeDeVisite),
                new List<string>(PiedDeChuteRules.TerritoiresDispositif),
                new List<string>(PiedDeChuteRules.TerritoiresColonneEu),
            })
            {
                foreach (string e in liste)
                {
                    Banc.Verifie("« " + e.Substring(0, 8) + "... » porte un article",
                                 e.Contains("ARTICLE") || e.Contains("ART "), true);
                }
            }

            // Cinq des onze articles s'intitulent « descentes de gouttieres » : des
            // gouttieres, donc de l'EP. C'est la preuve que la section EP est coherente.
            int gouttieres = 0;
            foreach (string e in PiedDeChuteRules.TerritoiresTeDeVisite)
                if (e.Contains("GOUTTIERES")) gouttieres++;
            foreach (string e in PiedDeChuteRules.TerritoiresDispositif)
                if (e.Contains("GOUTTIERES")) gouttieres++;
            Banc.Verifie("cinq articles s'intitulent « descentes de gouttieres »",
                         gouttieres, 5);

            // Les synonymes : le degorgement en est un, donc un MOT et non une piece.
            Banc.Verifie("le te de degorgement est un synonyme du constat",
                         PiedDeChuteRules.SynonymesDuConstat.Contains(
                             "te de degorgement"), true);
            Banc.Verifie("et le « dispositif » aussi",
                         PiedDeChuteRules.SynonymesDuConstat.Contains(
                             "dispositif de visite en pied de chute"), true);

            // T10 est dans la liste des « te de visite » : c'est lui qui pose EN PLUS la
            // question EU du degorgement.
            bool t10 = false;
            foreach (string e in PiedDeChuteRules.TerritoiresTeDeVisite)
                if (e.StartsWith("T10", StringComparison.Ordinal)) t10 = true;
            Banc.Verifie("T10 est parmi ceux qui demandent un te de visite", t10, true);
        }

        private static void Blocs()
        {
            Banc.Groupe("Pied de chute : les deux blocs, distingues");

            // Le te PIED DE CHUTE, celui qui porte le nom de la prescription.
            Banc.Verifie("« Te pied de chute » est reconnu comme tel",
                         PiedDeChuteRules.EstTePiedDeChute(
                             BlocsPiecesNoms.TePiedDeChute), true);
            Banc.Verifie("le te de visite simple ne l'est PAS",
                         PiedDeChuteRules.EstTePiedDeChute(BlocsPiecesNoms.TeVisite),
                         false);
            Banc.Verifie("le siphon te non plus",
                         PiedDeChuteRules.EstTePiedDeChute(BlocsPiecesNoms.SiphonTe),
                         false);
            Banc.Verifie("la casse est ignoree",
                         PiedDeChuteRules.EstTePiedDeChute(
                             BlocsPiecesNoms.TePiedDeChute.ToUpperInvariant()), true);
            Banc.Verifie("un nom null ne plante pas",
                         PiedDeChuteRules.EstTePiedDeChute(null), false);

            // Mais pour la PRESENCE d'un dispositif, les trois satisfont -- et c'est
            // delegue a TeVisiteRules, que le banc prouve identique.
            foreach (string nom in new[] { BlocsPiecesNoms.TeVisite,
                                           BlocsPiecesNoms.TePiedDeChute,
                                           BlocsPiecesNoms.SiphonTe })
            {
                Banc.Verifie("« " + nom + " » satisfait la demande des onze",
                             PiedDeChuteRules.EstDispositifDeVisite(nom), true);
                Banc.Verifie("et c'est le verdict de TeVisiteRules",
                             PiedDeChuteRules.EstDispositifDeVisite(nom),
                             TeVisiteRules.EstTe(nom));
            }
            Banc.Verifie("le sphParcours nu ne satisfait PAS la demande d'un te",
                         PiedDeChuteRules.EstDispositifDeVisite(
                             BlocsPiecesNoms.SiphonParcours), false);
            Banc.Verifie("ni un siphon de sol",
                         PiedDeChuteRules.EstDispositifDeVisite(
                             BlocsPiecesNoms.SiphonSol), false);
            // Les deux blocs de te sont bien DEUX blocs distincts.
            Banc.Verifie("les deux noms de te sont differents",
                         BlocsPiecesNoms.TeVisite == BlocsPiecesNoms.TePiedDeChute,
                         false);
        }

        private static void Diametres()
        {
            Banc.Groupe("Pied de chute : le DN mini de la colonne, 100 mm");

            Banc.Verifie("le DN mini est 100 mm",
                         PiedDeChuteRules.DnMiniColonneMm, 100.0);

            Banc.Verifie("un Ø100 est conforme -- pile au seuil",
                         PiedDeChuteRules.JugerColonne(100.0), VerdictColonne.Conforme);
            Banc.Verifie("un Ø125 aussi",
                         PiedDeChuteRules.JugerColonne(125.0), VerdictColonne.Conforme);
            Banc.Verifie("un Ø90 est sous le DN mini",
                         PiedDeChuteRules.JugerColonne(90.0),
                         VerdictColonne.SousLeDnMini);
            Banc.Verifie("un Ø75 aussi",
                         PiedDeChuteRules.JugerColonne(75.0),
                         VerdictColonne.SousLeDnMini);
            // Un diametre illisible n'est JAMAIS un defaut.
            Banc.Verifie("un NaN -> non controlable",
                         PiedDeChuteRules.JugerColonne(double.NaN),
                         VerdictColonne.NonControlable);
            Banc.Verifie("un zero -> non controlable",
                         PiedDeChuteRules.JugerColonne(0.0),
                         VerdictColonne.NonControlable);
            Banc.Verifie("un negatif -> non controlable",
                         PiedDeChuteRules.JugerColonne(-100.0),
                         VerdictColonne.NonControlable);

            foreach (VerdictColonne v in Enum.GetValues(typeof(VerdictColonne)))
            {
                Banc.Verifie("le verdict " + v + " a un nom",
                             PiedDeChuteRules.NomVerdictColonne(v) != null, true);
            }
            Banc.Verifie("le conforme n'a rien a expliquer",
                         PiedDeChuteRules.ExplicationColonne(
                             VerdictColonne.Conforme, 100.0), null);

            string e = PiedDeChuteRules.ExplicationColonne(
                VerdictColonne.SousLeDnMini, 90.0);
            Banc.Verifie("l'ecart porte le diametre lu", e.Contains("90"), true);
            Banc.Verifie("et le seuil", e.Contains("100 mm"), true);
            Banc.Verifie("les DEUX autorites sont citees",
                         e.Contains("DEUX autorites"), true);
            Banc.Verifie("le DTU est nomme", e.Contains("DTU 60.11 P2"), true);
            Banc.Verifie("et les articles de territoire aussi",
                         e.Contains("CPS art. 57/58") && e.Contains("VGP art. 35"),
                         true);

            // Le diametre vient de l'etiquette, et c'est SiphonParcoursRules qui la lit.
            string code; double d;
            Banc.Verifie("une etiquette de colonne EP se relit",
                         SiphonParcoursRules.MateriauEtDiametre(
                             ColonneRules.Etiquette("F", 100.0, "EP"), out code, out d)
                         && d == 100.0, true);
            Banc.Verifie("et son diametre est juge conforme",
                         PiedDeChuteRules.JugerColonne(d), VerdictColonne.Conforme);
            Banc.Verifie("un Ø75 lu dans une etiquette est juge sous le mini",
                         SiphonParcoursRules.MateriauEtDiametre(
                             ColonneRules.Etiquette("PVC", 75.0, "EU"), out code, out d)
                         && PiedDeChuteRules.JugerColonne(d)
                            == VerdictColonne.SousLeDnMini, true);
        }

        private static void Attendus()
        {
            Banc.Groupe("Pied de chute : ce qui est attendu, par nature");

            string ep = PiedDeChuteRules.Attendu(PipeType.EauxPluviales, true);
            Banc.Verifie("l'EP appelle DEUX pieces",
                         ep.Contains("DEUX pieces"), true);
            Banc.Verifie("et elles ne s'excluent pas",
                         ep.Contains("ne s'excluent pas"), true);
            Banc.Verifie("le siphon de parcours y est",
                         ep.Contains("SIPHON DE PARCOURS"), true);
            Banc.Verifie("le te ou dispositif aussi",
                         ep.Contains("TE OU DISPOSITIF DE VISITE"), true);
            Banc.Verifie("les onze reglements sont cites",
                         ep.Contains("ONZE reglements"), true);
            Banc.Verifie("et le bloc qui satisfait les deux est nomme",
                         ep.Contains("Siphon"), true);

            string eu = PiedDeChuteRules.Attendu(PipeType.EauxUsees, true);
            Banc.Verifie("l'EU renvoie au S6.1", eu.Contains("S6.1"), true);
            Banc.Verifie("avec le « te ou tampon »",
                         eu.Contains("tampon"), true);
            Banc.Verifie("et dit que T10 seul ajoute une question EU",
                         eu.Contains("seul T10"), true);
            Banc.Verifie("en nommant le degorgement",
                         eu.Contains("DEGORGEMENT"), true);
            // Les deux lectures sont differentes : le banc le tient.
            Banc.Verifie("les lectures EP et EU different", ep == eu, false);

            Banc.Verifie("un reseau unitaire n'a rien d'attendu ici",
                         PiedDeChuteRules.Attendu(PipeType.Reseau, true)
                             .Contains("rien ne lui est donc attendu"), true);
            // Sans nature lue, RIEN n'est attendu et rien n'est devine.
            Banc.Verifie("sans nature lue, aucun attendu",
                         PiedDeChuteRules.Attendu(PipeType.EauxPluviales, false), null);
        }

        private static void Libelles()
        {
            Banc.Groupe("Pied de chute : les libelles");

            ColonneDeChute c = new ColonneDeChute
            {
                NomBloc = "C03Colonne", Nature = PipeType.EauxPluviales,
                NatureLue = true, CodeMateriau = "F", DiametreMm = 100.0
            };
            c.Pieces.Add(BlocsPiecesNoms.TePiedDeChute);
            string l = PiedDeChuteRules.Libelle(c);
            Banc.Verifie("le libelle porte le bloc", l.Contains("C03Colonne"), true);
            Banc.Verifie("la nature", l.Contains("EP"), true);
            Banc.Verifie("le materiau et le diametre", l.Contains("FØ100"), true);
            Banc.Verifie("les pieces comptees", l.Contains("1 piece(s)"), true);
            Banc.Verifie("et le verdict de diametre", l.Contains("DN mini"), true);

            ColonneDeChute nue = new ColonneDeChute
            {
                NomBloc = "C04DAU", Nature = PipeType.EauxPluviales, NatureLue = true
            };
            string l2 = PiedDeChuteRules.Libelle(nue);
            Banc.Verifie("sans piece, zero est dit", l2.Contains("0 piece(s)"), true);
            Banc.Verifie("sans diametre, aucun verdict n'est pose",
                         l2.Contains("DN mini"), false);
            Banc.Verifie("et sans materiau, rien n'est invente",
                         l2.Contains("Ø"), false);

            Banc.Verifie("une colonne nulle ne plante pas",
                         PiedDeChuteRules.Libelle(null), null);
        }

        private static void Bilans()
        {
            Banc.Groupe("Pied de chute : le bilan");

            BilanPiedDeChute b = new BilanPiedDeChute();
            ColonneDeChute c1 = new ColonneDeChute
            {
                NomBloc = "C03Colonne", Nature = PipeType.EauxPluviales,
                NatureLue = true, DiametreMm = 100.0
            };
            c1.Pieces.Add(BlocsPiecesNoms.TePiedDeChute);
            ColonneDeChute c2 = new ColonneDeChute
            {
                NomBloc = "C03Colonne", Nature = PipeType.EauxUsees,
                NatureLue = true, DiametreMm = 75.0
            };
            c2.Pieces.Add(BlocsPiecesNoms.TeVisite);
            ColonneDeChute c3 = new ColonneDeChute
            {
                NomBloc = "C04DAU", Nature = PipeType.EauxPluviales, NatureLue = true
            };
            ColonneDeChute c4 = new ColonneDeChute { NomBloc = "C03Colonne" };
            b.Colonnes.Add(c1); b.Colonnes.Add(c2);
            b.Colonnes.Add(c3); b.Colonnes.Add(c4);

            string s = PiedDeChuteRules.Bilan(b);
            Banc.Verifie("les colonnes sont comptees", s.Contains("4 colonne(s)"), true);
            Banc.Verifie("celles sans piece aussi",
                         s.Contains("2 sans piece au pied"), true);
            // UN SEUL te « pied de chute » proprement dit : c'est la distinction.
            Banc.Verifie("un seul te PIED DE CHUTE proprement dit",
                         s.Contains("1 te(s) PIED DE CHUTE"), true);
            Banc.Verifie("celle sous le DN mini aussi",
                         s.Contains("1 sous le DN mini"), true);
            Banc.Verifie("et celle sans nature aussi",
                         s.Contains("1 sans nature lisible"), true);

            BilanPiedDeChute vide = new BilanPiedDeChute();
            string sv = PiedDeChuteRules.Bilan(vide);
            Banc.Verifie("un bilan vide se dit quand meme",
                         sv.Contains("0 colonne(s)"), true);
            Banc.Verifie("sans parler de piece", sv.Contains("piece"), false);
            Banc.Verifie("ni de DN mini", sv.Contains("DN mini"), false);
            Banc.Verifie("la tolerance est NaN par defaut",
                         double.IsNaN(vide.ToleranceM), true);
            Banc.Verifie("un bilan nul ne plante pas",
                         PiedDeChuteRules.Bilan(null), null);
        }

        private static void Textes()
        {
            Banc.Groupe("Pied de chute : ce qui est dit, et ses sources");

            string d = PiedDeChuteRules.LeDecalageNexistePas();
            Banc.Verifie("la correction s'annonce",
                         d.Contains("CORRECTION DE COTATION TE"), true);
            Banc.Verifie("le pretendu decalage est cite",
                         d.Contains("decalage est dit, pas corrige"), true);
            Banc.Verifie("l'erreur est nommee sans detour",
                         d.Contains("ERREUR DE LECTURE"), true);
            Banc.Verifie("le compte des onze est recalcule depuis les listes",
                         d.Contains("11 territoires"), true);
            Banc.Verifie("les deux formulations sont comptees",
                         d.Contains("6 avec") && d.Contains("5 avec"), true);
            Banc.Verifie("les gouttieres sont l'argument",
                         d.Contains("DESCENTES DE GOUTTIERES"), true);
            Banc.Verifie("et la conclusion est assumee",
                         d.Contains("c'est ma lecture qui ne"), true);

            string a = PiedDeChuteRules.DeuxAutoritesUnSeulBloc;
            Banc.Verifie("les deux autorites sont dites non exclusives",
                         a.Contains("NE S'EXCLUENT PAS"), true);
            Banc.Verifie("la dichotomie de TE est dite fidele au S6.1",
                         a.Contains("decrivait fidelement le S6.1"), true);
            Banc.Verifie("mais le S6.1 dit non seule autorite",
                         a.Contains("n'est pas la seule autorite"), true);
            Banc.Verifie("le siphon te est explique",
                         a.Contains("POURQUOI il existe"), true);
            Banc.Verifie("et les deux passages qui l'avaient releve sont nommes",
                         a.Contains("COTATION SIPhon"), true);

            string c = PiedDeChuteRules.CinqNomsUnConstat;
            Banc.Verifie("les cinq noms sont dits",
                         c.Contains("CINQ NOMS"), true);
            Banc.Verifie("le degorgement est dit un MOT et non une piece",
                         c.Contains("un autre MOT"), true);
            Banc.Verifie("le « dispositif » est relie au « te ou tampon » du S6.1",
                         c.Contains("te OU TAMPON"), true);
            Banc.Verifie("et le compte des cinq territoires est dit",
                         c.Contains("cinq territoires sur onze"), true);

            string t = PiedDeChuteRules.LExceptionT10;
            Banc.Verifie("T10 est dit le seul",
                         t.Contains("SEUL A POSER UNE SECONDE"), true);
            Banc.Verifie("l'accessibilite est relevee",
                         t.Contains("ACCESSIBLE"), true);
            Banc.Verifie("la condition reglementaire est citee",
                         t.Contains("ferme hermetiquement"), true);
            Banc.Verifie("avec sa reserve du bien ancien",
                         t.Contains("bien ancien"), true);
            Banc.Verifie("et l'absence de bloc est dite",
                         t.Contains("AUCUN bloc de degorgement"), true);

            string b = PiedDeChuteRules.DeuxBlocsDistingues;
            Banc.Verifie("les deux blocs sont decrits par leur geometrie",
                         b.Contains("LWPOLYLINE") && b.Contains("CIRCLE"), true);
            Banc.Verifie("la confusion de TE est dite juste pour la presence",
                         b.Contains("c'est juste"), true);
            Banc.Verifie("et insuffisante pour le rendu",
                         b.Contains("c'est le RENDU qui distingue"), true);

            string dn = PiedDeChuteRules.LeDiametreEstUnControleComplet;
            Banc.Verifie("le controle est dit complet",
                         dn.Contains("CELUI-LA COMPLET"), true);
            Banc.Verifie("les deux autorites sont citees",
                         dn.Contains("DN MINI 100 MM")
                         && dn.Contains("DIAMETRE < 100 MM"), true);
            Banc.Verifie("le lecteur d'etiquette est nomme",
                         dn.Contains("SiphonParcoursRules.MateriauEtDiametre"), true);
            Banc.Verifie("et la comparaison avec la cunette est faite",
                         dn.Contains("borne de cunette"), true);

            string h = PiedDeChuteRules.HorsControle;
            Banc.Verifie("le hors controle va jusqu'a six",
                         h.Contains("(6)"), true);
            Banc.Verifie("la verticalite y est", h.Contains("VERTICALITE"), true);
            Banc.Verifie("le di constant aussi", h.Contains("CONSTANT"), true);
            Banc.Verifie("et le nombre d'appareils au-dela de onze",
                         h.Contains("au-dela de onze"), true);

            string n = PiedDeChuteRules.PourquoiAucunDessin;
            Banc.Verifie("vingt-deuxieme passage sans dessin",
                         n.Contains("vingt-deuxieme"), true);
            Banc.Verifie("les trois delegations sont nommees",
                         n.Contains("TeVisiteRules")
                         && n.Contains("SiphonParcoursRules"), true);
            Banc.Verifie("et les trois apports sont dits",
                         n.Contains("UNE CORRECTION")
                         && n.Contains("une EXPLICATION")
                         && n.Contains("UN CONTROLE COMPLET"), true);

            // Et la correction est bien en place CHEZ TeVisiteRules aussi.
            Banc.Verifie("TeVisiteRules porte desormais la correction",
                         TeVisiteRules.Q035SansParent.Contains(
                             "IL N'Y A PAS DE DECALAGE"), true);
        }

        private static void Plafond()
        {
            Banc.Groupe("Pied de chute : le plafond U+00FF");

            List<string> textes = new List<string>
            {
                PiedDeChuteRules.LeDecalageNexistePas(),
                PiedDeChuteRules.DeuxAutoritesUnSeulBloc,
                PiedDeChuteRules.CinqNomsUnConstat,
                PiedDeChuteRules.LExceptionT10,
                PiedDeChuteRules.DeuxBlocsDistingues,
                PiedDeChuteRules.LeDiametreEstUnControleComplet,
                PiedDeChuteRules.HorsControle,
                PiedDeChuteRules.PourquoiAucunDessin,
                PiedDeChuteRules.Bilan(new BilanPiedDeChute()),
                PiedDeChuteRules.ExplicationColonne(
                    VerdictColonne.SousLeDnMini, 90.0),
            };
            foreach (VerdictColonne v in Enum.GetValues(typeof(VerdictColonne)))
                textes.Add(PiedDeChuteRules.NomVerdictColonne(v));
            foreach (PipeType t in Enum.GetValues(typeof(PipeType)))
            {
                textes.Add(PiedDeChuteRules.Attendu(t, true));
                textes.Add(PiedDeChuteRules.Attendu(t, false));
            }
            foreach (string e in PiedDeChuteRules.TerritoiresTeDeVisite) textes.Add(e);
            foreach (string e in PiedDeChuteRules.TerritoiresDispositif) textes.Add(e);
            foreach (string e in PiedDeChuteRules.TerritoiresColonneEu) textes.Add(e);
            foreach (string e in PiedDeChuteRules.SynonymesDuConstat) textes.Add(e);
            ColonneDeChute c = new ColonneDeChute
            {
                NomBloc = "C03Colonne", Nature = PipeType.EauxPluviales,
                NatureLue = true, CodeMateriau = "F", DiametreMm = 100.0
            };
            c.Pieces.Add(BlocsPiecesNoms.TePiedDeChute);
            textes.Add(PiedDeChuteRules.Libelle(c));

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
