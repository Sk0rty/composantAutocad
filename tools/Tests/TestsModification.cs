using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;
using AutoCADExtensions.Modules.Canalisations;

namespace ArodTests
{
    /// <summary>
    /// Le banc de la MODIFICATION DE LA PARTIE PUBLIQUE (`COTATION MODification`).
    ///
    /// Ce passage atteste que Q012 n'est PAS repondable depuis un plan -- evenement et
    /// autorisation sont hors du dessin --, que la seule trace lisible est le piquage
    /// direct, et la charniere des deux articles. Le relecteur du libelle est eprouve sur
    /// les trois types, la double AVANT la simple.
    /// </summary>
    internal static class TestsModification
    {
        internal static void Tout()
        {
            Articles();
            Libelles();
            Relecture();
            Verdicts();
            Comptes();
            Bilans();
            Textes();
            Plafond();
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Articles()
        {
            Banc.Groupe("Modification : la charniere entre deux articles");

            Banc.Verifie("Q012 porte DEUX articles",
                         ModificationPubliqueRules.CombienDArticles(), 2);
            Banc.Verifie("le premier est l'article 4.1",
                         ModificationPubliqueRules.LesDeuxArticles[0].Contains("Art. 4.1"),
                         true);
            Banc.Verifie("le second est l'article 10",
                         ModificationPubliqueRules.LesDeuxArticles[1].Contains("Art. 10"),
                         true);
            Banc.Verifie("et ils ne disent pas la meme chose",
                         ModificationPubliqueRules.LesDeuxArticles[0]
                         == ModificationPubliqueRules.LesDeuxArticles[1], false);

            // La chaine des trois questions sans parent.
            Banc.Verifie("trois questions dans la chaine",
                         ModificationPubliqueRules.LaChaineDesTroisArticles.Count, 3);
            Banc.Verifie("Q011 ne tient que le 4.1",
                         ModificationPubliqueRules.LaChaineDesTroisArticles[0]
                         .Contains("Art. 10"), false);
            Banc.Verifie("Q012 tient les deux",
                         ModificationPubliqueRules.LaChaineDesTroisArticles[1]
                         .Contains("Art. 4.1 ET Art. 10"), true);
            Banc.Verifie("Q013 ne tient que le 10",
                         ModificationPubliqueRules.LaChaineDesTroisArticles[2]
                         .Contains("Art. 4.1"), false);

            // Le meme nombre de questions sans parent que chez EQUipement : les deux
            // depouillements viennent de la meme section, ils doivent s'accorder.
            Banc.Verifie("autant de questions sans parent que chez EQUipement",
                         ModificationPubliqueRules.LaChaineDesTroisArticles.Count,
                         EquipementPrivatifRules.LesTroisSansParent.Count);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Libelles()
        {
            Banc.Groupe("Modification : onze territoires, et deux libelles pour un");

            Banc.Verifie("onze territoires la posent",
                         ModificationPubliqueRules.CombienLaPosent(), 11);
            Banc.Verifie("T1 n'est pas dans les onze -- il a ses sept questions",
                         ModificationPubliqueRules.LesOnzeQuiLaPosent.Contains("T1"),
                         false);
            Banc.Verifie("T10 non plus -- il a son propre libelle",
                         ModificationPubliqueRules.LesOnzeQuiLaPosent.Contains("T10"),
                         false);
            // Onze + T1 + T10 = les treize de l'index.
            Banc.Verifie("onze plus T1 plus T10 font les treize de l'index",
                         ModificationPubliqueRules.CombienLaPosent() + 2,
                         BoiteBranchementRules.NbDansLIndex());
            // Et chacun des onze est bien dans l'index.
            foreach (string c in ModificationPubliqueRules.LesOnzeQuiLaPosent)
            {
                Banc.Verifie("« " + c + " » est dans l'index des constats",
                             BoiteBranchementRules.Trouver(c) != null, true);
            }

            // LES DEUX LIBELLES, et les deux differences.
            Banc.Verifie("le canonique dit « de la partie publique »",
                         ModificationPubliqueRules.LibelleCanonique.Contains(
                             "de la partie publique"), true);
            Banc.Verifie("l'index dit « sur la partie publique »",
                         ModificationPubliqueRules.LibelleDeLIndex.Contains(
                             "sur la partie publique"), true);
            Banc.Verifie("le canonique dit « sans accord »",
                         ModificationPubliqueRules.LibelleCanonique.Contains(
                             "sans accord"), true);
            Banc.Verifie("l'index dit « sans autorisation »",
                         ModificationPubliqueRules.LibelleDeLIndex.Contains(
                             "sans autorisation"), true);
            Banc.Verifie("les deux libelles sont donc differents",
                         ModificationPubliqueRules.LibelleCanonique
                         == ModificationPubliqueRules.LibelleDeLIndex, false);
            // La coquille de T10, reproduite telle quelle.
            Banc.Verifie("T10 porte sa coquille « a effecteur »",
                         ModificationPubliqueRules.LibelleDeT10.Contains("a effecteur"),
                         true);
            Banc.Verifie("et elle n'est pas corrigee en « a effectuer »",
                         ModificationPubliqueRules.LibelleDeT10.Contains("a effectuer"),
                         false);

            // Le brouillon T3.
            Banc.Verifie("trois cellules G a completer chez T3",
                         ModificationPubliqueRules.CellulesACompleterT3, 3);
            Banc.Verifie("l'article de T3 est l'ARTICLE 18",
                         ModificationPubliqueRules.ArticleDuBrouillonT3.Contains(
                             "ARTICLE 18"), true);
            Banc.Verifie("et son intitule reunit suppression ET modification",
                         ModificationPubliqueRules.ArticleDuBrouillonT3.Contains(
                             "suppression ou de modification"), true);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Relecture()
        {
            Banc.Groupe("Modification : relire le libelle que BRANCHEMENT a pose");

            // Un libelle entier, tel que BranchementRules le compose.
            string simple = BranchementRules.Libelle("1a", "3h",
                                BranchementRules.TypeCulotte, null);
            Banc.Verifie("un libelle de culotte est reconnu comme branchement",
                         ModificationPubliqueRules.EstLibelleDeBranchement(simple), true);
            Banc.Verifie("et son type est lu",
                         ModificationPubliqueRules.LireRaccordement(simple),
                         TypeRaccordement.Culotte);
            Banc.Verifie("et son numero",
                         ModificationPubliqueRules.LireNumero(simple), "1a");

            // LA DOUBLE AVANT LA SIMPLE : « culotte double » contient « culotte ».
            string dbl = BranchementRules.Libelle("2a", "9h",
                             BranchementRules.TypeCulotteDouble, null);
            Banc.Verifie("une culotte DOUBLE n'est pas lue comme simple",
                         ModificationPubliqueRules.LireRaccordement(dbl),
                         TypeRaccordement.CulotteDouble);
            Banc.Verifie("son numero est lu aussi",
                         ModificationPubliqueRules.LireNumero(dbl), "2a");

            // LE PIQUAGE : la trace candidate.
            string piq = BranchementRules.Libelle("3a", "6h",
                             BranchementRules.TypePiquage, null);
            Banc.Verifie("le piquage direct est lu",
                         ModificationPubliqueRules.LireRaccordement(piq),
                         TypeRaccordement.PiquageDirect);
            Banc.Verifie("et c'est le SEUL candidat",
                         ModificationPubliqueRules.EstTraceCandidate(
                             TypeRaccordement.PiquageDirect), true);
            foreach (TypeRaccordement t in new[] { TypeRaccordement.Culotte,
                                                   TypeRaccordement.CulotteDouble,
                                                   TypeRaccordement.Illisible })
            {
                Banc.Verifie("« " + t + " » n'est pas un candidat",
                             ModificationPubliqueRules.EstTraceCandidate(t), false);
                Banc.Verifie("« " + t + " » a un nom en clair",
                             !string.IsNullOrEmpty(
                                 ModificationPubliqueRules.NomType(t)), true);
            }

            // Un libelle avec qualificatifs ne perd pas son type.
            string avecQuals = BranchementRules.Libelle("4a", "12h",
                                   BranchementRules.TypePiquage,
                                   new List<string> { "penetrant" });
            Banc.Verifie("les qualificatifs ne masquent pas le type",
                         ModificationPubliqueRules.LireRaccordement(avecQuals),
                         TypeRaccordement.PiquageDirect);

            // Les accents et la casse ne genent pas.
            Banc.Verifie("en majuscules, le type est lu",
                         ModificationPubliqueRules.LireRaccordement(
                             "RACCORDEMENT PAR PIQUAGE DIRECT"),
                         TypeRaccordement.PiquageDirect);
            Banc.Verifie("un texte sans type est illisible",
                         ModificationPubliqueRules.LireRaccordement(
                             "Branchement n°5a à 3h"),
                         TypeRaccordement.Illisible);
            Banc.Verifie("texte vide", ModificationPubliqueRules.LireRaccordement(""),
                         TypeRaccordement.Illisible);
            Banc.Verifie("texte nul", ModificationPubliqueRules.LireRaccordement(null),
                         TypeRaccordement.Illisible);

            // Ce qui n'est PAS un libelle de branchement.
            foreach (string x in new[] { "Regard R1", "fissures", "", null,
                                         "le branchement est vetuste" })
            {
                Banc.Verifie("« " + (x ?? "null") + " » n'est pas un libelle",
                             ModificationPubliqueRules.EstLibelleDeBranchement(x), false);
            }
            Banc.Verifie("un numero absent rend null",
                         ModificationPubliqueRules.LireNumero("fissures") == null, true);
            Banc.Verifie("un libelle nul aussi",
                         ModificationPubliqueRules.LireNumero(null) == null, true);

            // HUIT types au referentiel, pas trois : c'est le banc qui l'a montre, et
            // les huit doivent etre relus sans retomber sur illisible.
            Banc.Verifie("huit types de raccordement au referentiel",
                         BranchementRules.TypesRaccordement.Count, 8);
            for (int i = 0; i < BranchementRules.TypesRaccordement.Count; i++)
            {
                string libelle = BranchementRules.TypesRaccordement[i];
                Banc.Verifie("« " + libelle + " » est relu",
                             ModificationPubliqueRules.TypeDuRang(i)
                             != TypeRaccordement.Illisible, true);
                Banc.Verifie("« " + libelle + " » a un nom en clair",
                             !string.IsNullOrEmpty(ModificationPubliqueRules.NomType(
                                 ModificationPubliqueRules.TypeDuRang(i))), true);
            }
            // Les huit sont relus en HUIT types DISTINCTS : aucun n'en avale un autre.
            List<TypeRaccordement> vus = new List<TypeRaccordement>();
            for (int i = 0; i < BranchementRules.TypesRaccordement.Count; i++)
            {
                TypeRaccordement t = ModificationPubliqueRules.TypeDuRang(i);
                Banc.Verifie("le rang " + i + " n'est pas un doublon",
                             vus.Contains(t), false);
                vus.Add(t);
            }
            Banc.Verifie("huit types distincts", vus.Count, 8);
            Banc.Verifie("un rang hors bornes rend illisible",
                         ModificationPubliqueRules.TypeDuRang(99),
                         TypeRaccordement.Illisible);
            Banc.Verifie("et un rang negatif aussi",
                         ModificationPubliqueRules.TypeDuRang(-1),
                         TypeRaccordement.Illisible);

            // LE PIEGE QUE LE BANC A ATTRAPE : « carottage avec tulipe » contient
            // « carottage », et le piquage est le DEFAUT de l'app.
            Banc.Verifie("le carottage avec tulipe n'est pas lu comme carottage a joint",
                         ModificationPubliqueRules.LireRaccordement(
                             "raccordement par carottage avec tulipe scell\u00e9e"),
                         TypeRaccordement.CarottageTulipe);
            Banc.Verifie("le carottage a joint est lu pour lui-meme",
                         ModificationPubliqueRules.LireRaccordement(
                             "raccordement par carottage avec joint"),
                         TypeRaccordement.CarottageJoint);
            Banc.Verifie("le piquage direct EST le defaut de l'app",
                         BranchementRules.TypePiquage,
                         BranchementRules.TypesRaccordement[0]);

            // LA FORCE DE LA TRACE : trois niveaux, et le piquage est a part.
            Banc.Verifie("le piquage est une trace FAIBLE",
                         ModificationPubliqueRules.Force(
                             TypeRaccordement.PiquageDirect), ForceDeLaTrace.Faible);
            foreach (TypeRaccordement t in new[] { TypeRaccordement.Clips,
                                                   TypeRaccordement.CarottageJoint,
                                                   TypeRaccordement.CarottageTulipe,
                                                   TypeRaccordement.Selle })
            {
                Banc.Verifie("« " + t + " » est une trace FORTE",
                             ModificationPubliqueRules.Force(t), ForceDeLaTrace.Forte);
                Banc.Verifie("« " + t + " » est une reprise",
                             ModificationPubliqueRules.EstReprise(t), true);
                Banc.Verifie("« " + t + " » n'est pas une piece moulee",
                             ModificationPubliqueRules.EstPieceMoulee(t), false);
            }
            foreach (TypeRaccordement t in new[] { TypeRaccordement.Culotte,
                                                   TypeRaccordement.CulotteDouble,
                                                   TypeRaccordement.RegardNonVisitable,
                                                   TypeRaccordement.Illisible })
            {
                Banc.Verifie("« " + t + " » ne laisse AUCUNE trace",
                             ModificationPubliqueRules.Force(t), ForceDeLaTrace.Aucune);
                Banc.Verifie("« " + t + " » n'est pas une reprise",
                             ModificationPubliqueRules.EstReprise(t), false);
            }
            Banc.Verifie("les deux culottes sont les pieces moulees",
                         ModificationPubliqueRules.EstPieceMoulee(
                             TypeRaccordement.Culotte)
                         && ModificationPubliqueRules.EstPieceMoulee(
                             TypeRaccordement.CulotteDouble), true);
            Banc.Verifie("le regard non visitable n'est ni l'un ni l'autre",
                         ModificationPubliqueRules.EstPieceMoulee(
                             TypeRaccordement.RegardNonVisitable)
                         || ModificationPubliqueRules.EstReprise(
                             TypeRaccordement.RegardNonVisitable), false);

            // CINQ reprises sur les huit, recomptees depuis la liste du referentiel.
            Banc.Verifie("cinq des huit types sont des reprises",
                         ModificationPubliqueRules.CombienDeReprises(), 5);
            // Et le candidat, c'est toute reprise.
            Banc.Verifie("toute reprise est un candidat",
                         ModificationPubliqueRules.EstTraceCandidate(
                             TypeRaccordement.Selle), true);
            Banc.Verifie("une culotte n'en est pas",
                         ModificationPubliqueRules.EstTraceCandidate(
                             TypeRaccordement.Culotte), false);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static BranchementLu B(string num, TypeRaccordement t)
        {
            return new BranchementLu { Numero = num, Type = t };
        }

        private static void Verdicts()
        {
            Banc.Groupe("Modification : le verdict le plus grave est « candidat »");

            Banc.Verifie("aucun branchement : rien a classer",
                         ModificationPubliqueRules.Juger(null),
                         VerdictModification.AucunBranchementLu);
            Banc.Verifie("liste vide : pareil",
                         ModificationPubliqueRules.Juger(new List<BranchementLu>()),
                         VerdictModification.AucunBranchementLu);
            Banc.Verifie("des entrees nulles ne comptent pas",
                         ModificationPubliqueRules.Juger(
                             new List<BranchementLu> { null, null }),
                         VerdictModification.AucunBranchementLu);

            Banc.Verifie("que des culottes : aucune trace",
                         ModificationPubliqueRules.Juger(new List<BranchementLu>
                             { B("1a", TypeRaccordement.Culotte),
                               B("2a", TypeRaccordement.CulotteDouble) }),
                         VerdictModification.AucuneTrace);
            Banc.Verifie("un regard non visitable non plus",
                         ModificationPubliqueRules.Juger(new List<BranchementLu>
                             { B("6a", TypeRaccordement.RegardNonVisitable) }),
                         VerdictModification.AucuneTrace);
            Banc.Verifie("un piquage seul : trace FAIBLE",
                         ModificationPubliqueRules.Juger(new List<BranchementLu>
                             { B("3a", TypeRaccordement.PiquageDirect) }),
                         VerdictModification.TraceFaible);
            Banc.Verifie("un piquage parmi des culottes : faible quand meme",
                         ModificationPubliqueRules.Juger(new List<BranchementLu>
                             { B("1a", TypeRaccordement.Culotte),
                               B("3a", TypeRaccordement.PiquageDirect) }),
                         VerdictModification.TraceFaible);
            // UNE reprise deliberee ecrase le verdict : la forte prime la faible.
            Banc.Verifie("une selle seule : trace FORTE",
                         ModificationPubliqueRules.Juger(new List<BranchementLu>
                             { B("7a", TypeRaccordement.Selle) }),
                         VerdictModification.TraceForte);
            Banc.Verifie("une selle parmi des piquages : la FORTE prime",
                         ModificationPubliqueRules.Juger(new List<BranchementLu>
                             { B("3a", TypeRaccordement.PiquageDirect),
                               B("7a", TypeRaccordement.Selle) }),
                         VerdictModification.TraceForte);
            Banc.Verifie("un carottage parmi des culottes : forte aussi",
                         ModificationPubliqueRules.Juger(new List<BranchementLu>
                             { B("1a", TypeRaccordement.Culotte),
                               B("8a", TypeRaccordement.CarottageTulipe) }),
                         VerdictModification.TraceForte);
            // Un type ILLISIBLE n'est pas une trace : on n'invente pas une reprise.
            Banc.Verifie("un type illisible n'est pas une trace",
                         ModificationPubliqueRules.Juger(new List<BranchementLu>
                             { B("5a", TypeRaccordement.Illisible) }),
                         VerdictModification.AucuneTrace);

            foreach (VerdictModification v in new[] {
                         VerdictModification.AucunBranchementLu,
                         VerdictModification.AucuneTrace,
                         VerdictModification.TraceFaible,
                         VerdictModification.TraceForte })
            {
                Banc.Verifie("« " + v + " » a un nom",
                             !string.IsNullOrEmpty(
                                 ModificationPubliqueRules.NomVerdict(v)), true);
                Banc.Verifie("« " + v + " » a une explication",
                             ModificationPubliqueRules.Explication(v).Length > 150, true);
            }

            // Aucun verdict ne conclut : le plus grave dit qu'il ne repond PAS a Q012.
            Banc.Verifie("le plus grave ne repond PAS a Q012",
                         ModificationPubliqueRules.Explication(
                             VerdictModification.TraceForte)
                         .Contains("PAS une reponse a Q012"), true);
            Banc.Verifie("et nomme les deux inconnues",
                         ModificationPubliqueRules.Explication(
                             VerdictModification.TraceForte)
                         .Contains("hors du dessin"), true);
            Banc.Verifie("il rappelle que la reprise peut etre en partie PRIVEE",
                         ModificationPubliqueRules.Explication(
                             VerdictModification.TraceForte)
                         .Contains("partie PRIVEE"), true);
            // LA TRACE FAIBLE dit POURQUOI elle est faible.
            Banc.Verifie("la trace faible nomme le defaut de l'app",
                         ModificationPubliqueRules.Explication(
                             VerdictModification.TraceFaible)
                         .Contains("BRANCH_TYPES[0]"), true);
            Banc.Verifie("et renvoie au rapport d'ITV",
                         ModificationPubliqueRules.Explication(
                             VerdictModification.TraceFaible)
                         .Contains("rapport d'ITV"), true);
            Banc.Verifie("« aucune trace » met en garde sur la suppression",
                         ModificationPubliqueRules.Explication(
                             VerdictModification.AucuneTrace)
                         .Contains("supprime"), true);
            Banc.Verifie("et sur la modification propre, indiscernable",
                         ModificationPubliqueRules.Explication(
                             VerdictModification.AucuneTrace)
                         .Contains("indiscernable"), true);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Comptes()
        {
            Banc.Groupe("Modification : les comptes par type");

            List<BranchementLu> lus = new List<BranchementLu>
            {
                B("1a", TypeRaccordement.Culotte),
                B("2a", TypeRaccordement.PiquageDirect),
                B("3a", TypeRaccordement.PiquageDirect),
                B("4a", TypeRaccordement.CulotteDouble),
                B("4b", TypeRaccordement.CulotteDouble)
            };
            Banc.Verifie("deux piquages",
                         ModificationPubliqueRules.Combien(
                             lus, TypeRaccordement.PiquageDirect), 2);
            Banc.Verifie("une culotte simple",
                         ModificationPubliqueRules.Combien(
                             lus, TypeRaccordement.Culotte), 1);
            Banc.Verifie("deux culottes doubles -- une par branchement",
                         ModificationPubliqueRules.Combien(
                             lus, TypeRaccordement.CulotteDouble), 2);
            Banc.Verifie("aucun illisible",
                         ModificationPubliqueRules.Combien(
                             lus, TypeRaccordement.Illisible), 0);
            Banc.Verifie("une liste nulle ne compte rien",
                         ModificationPubliqueRules.Combien(
                             null, TypeRaccordement.Culotte), 0);

            List<string> nums = ModificationPubliqueRules.NumerosDe(
                lus, TypeRaccordement.PiquageDirect);
            Banc.Verifie("les numeros des piquages sont nommes", nums.Count, 2);
            Banc.Verifie("le premier est 2a", nums[0], "2a");
            Banc.Verifie("le second est 3a", nums[1], "3a");
            Banc.Verifie("une liste nulle ne nomme rien",
                         ModificationPubliqueRules.NumerosDe(
                             null, TypeRaccordement.Culotte).Count, 0);

            // Un numero en doublon n'est liste qu'une fois.
            lus.Add(B("2a", TypeRaccordement.PiquageDirect));
            Banc.Verifie("un doublon compte trois mais ne se liste que deux",
                         ModificationPubliqueRules.NumerosDe(
                             lus, TypeRaccordement.PiquageDirect).Count, 2);
            Banc.Verifie("alors que le compte en voit trois",
                         ModificationPubliqueRules.Combien(
                             lus, TypeRaccordement.PiquageDirect), 3);
            // Un numero vide n'encombre pas la liste.
            lus.Add(B("", TypeRaccordement.Culotte));
            Banc.Verifie("un numero vide ne se liste pas",
                         ModificationPubliqueRules.NumerosDe(
                             lus, TypeRaccordement.Culotte).Count, 1);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Bilans()
        {
            Banc.Groupe("Modification : le bilan et les lignes par type");

            Banc.Verifie("bilan nul",
                         ModificationPubliqueRules.Bilan(null), "Aucun bilan.");
            Banc.Verifie("lignes d'un bilan nul",
                         ModificationPubliqueRules.LignesParType(null).Count, 0);

            BilanModification b = new BilanModification { Annotations = 42 };
            Banc.Verifie("aucun branchement sur 42 annotations",
                         ModificationPubliqueRules.Bilan(b),
                         "0 branchement(s) lu(s) sur 42 annotation(s)");
            Banc.Verifie("et aucun piquage annonce",
                         ModificationPubliqueRules.Bilan(b).Contains("PIQUAGE"), false);

            b.Branchements.Add(B("1a", TypeRaccordement.Culotte));
            Banc.Verifie("une culotte ne declenche pas l'alerte",
                         ModificationPubliqueRules.Bilan(b).Contains("PIQUAGE"), false);

            b.Branchements.Add(B("2a", TypeRaccordement.PiquageDirect));
            Banc.Verifie("un piquage est annonce en minuscules -- trace faible",
                         ModificationPubliqueRules.Bilan(b).Contains(
                             "1 piquage(s) direct(s)"), true);
            Banc.Verifie("et nomme",
                         ModificationPubliqueRules.Bilan(b).Contains(": 2a"), true);
            Banc.Verifie("aucune reprise deliberee annoncee",
                         ModificationPubliqueRules.Bilan(b).Contains("REPRISE"), false);

            b.Branchements.Add(B("3a", TypeRaccordement.Selle));
            Banc.Verifie("une reprise deliberee est annoncee en CAPITALES",
                         ModificationPubliqueRules.Bilan(b).Contains(
                             "1 REPRISE(S) DELIBEREE(S)"), true);
            Banc.Verifie("et elle est nommee avant le piquage",
                         ModificationPubliqueRules.Bilan(b).IndexOf("REPRISE")
                         < ModificationPubliqueRules.Bilan(b).IndexOf("piquage"), true);

            List<string> lignes = ModificationPubliqueRules.LignesParType(b);
            Banc.Verifie("trois types presents", lignes.Count, 3);
            Banc.Verifie("la selle vient d'abord, CANDIDAT FORT",
                         lignes[0].Contains("(CANDIDAT FORT)"), true);
            Banc.Verifie("le piquage ensuite, candidat faible",
                         lignes[1].Contains("(candidat faible)"), true);
            Banc.Verifie("la culotte en dernier, sans marque",
                         lignes[2].Contains("candidat"), false);
            Banc.Verifie("et chaque ligne porte son compte",
                         lignes[0].StartsWith("1 ") && lignes[2].StartsWith("1 "), true);

            // Au-dela de six numeros, la liste tronque.
            BilanModification gros = new BilanModification { Annotations = 100 };
            for (int i = 1; i <= 9; i++)
                gros.Branchements.Add(B(i + "a", TypeRaccordement.PiquageDirect));
            Banc.Verifie("neuf piquages : six vus, trois annonces",
                         ModificationPubliqueRules.Bilan(gros).Contains("et 3 autre(s)"),
                         true);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Textes()
        {
            Banc.Groupe("Modification : les textes et les renvois");

            string huit = ModificationPubliqueRules.HuitTypesEtLePlusSuspectEstLeDefaut();
            Banc.Verifie("le constat recompte les huit types",
                         huit.Contains("en porte 8,"), true);
            Banc.Verifie("et les cinq reprises", huit.Contains(" 5 "), true);
            Banc.Verifie("il dit que le groupement est une LECTURE",
                         huit.Contains("LE GROUPEMENT EST UNE LECTURE"), true);
            Banc.Verifie("il nomme le defaut de l'app",
                         huit.Contains("BRANCH_TYPES[0]"), true);
            Banc.Verifie("et dit que c'est le banc qui l'a fait surgir",
                         huit.Contains("c'est le banc qui l'a fait surgir"), true);

            Banc.Verifie("le refus central s'annonce",
                         ModificationPubliqueRules.UnEvenementEtUnInstantane.Contains(
                             "UN EVENEMENT ET SUR UNE AUTORISATION"), true);
            Banc.Verifie("il nomme les deux inconnues",
                         ModificationPubliqueRules.UnEvenementEtUnInstantane.Contains(
                             "historique")
                         && ModificationPubliqueRules.UnEvenementEtUnInstantane.Contains(
                             "administrative"), true);
            Banc.Verifie("et dit qu'un candidat n'est pas un constat",
                         ModificationPubliqueRules.UnEvenementEtUnInstantane.Contains(
                             "Un candidat n'est pas un constat"), true);

            string ch = ModificationPubliqueRules.LaCharniereEntreDeuxArticles();
            Banc.Verifie("la charniere recompte les deux articles",
                         ch.Contains("A EN PORTER 2"), true);
            Banc.Verifie("et nomme les trois questions",
                         ch.Contains("Q011") && ch.Contains("Q012")
                         && ch.Contains("Q013"), true);

            string maj = ModificationPubliqueRules.PourUneFoisLaMajorite();
            Banc.Verifie("la majorite est recomptee", maj.Contains("posee par 11"), true);
            Banc.Verifie("les trois questions propres a T1 sont citees",
                         maj.Contains("Q019") && maj.Contains("Q014")
                         && maj.Contains("Q011"), true);
            Banc.Verifie("et les onze codes sont nommes",
                         maj.Contains("T2, T4, T5"), true);

            Banc.Verifie("les deux libelles sont confrontes",
                         ModificationPubliqueRules.DeuxSourcesDeuxLibelles.Contains(
                             "La preposition change"), true);
            Banc.Verifie("et la coquille de T10 est dite reproduite telle quelle",
                         ModificationPubliqueRules.DeuxSourcesDeuxLibelles.Contains(
                             "ne corrige pas sa source"), true);

            string t3 = ModificationPubliqueRules.LeBrouillonT3TroisiemeFois();
            Banc.Verifie("le brouillon est a sa troisieme consequence",
                         t3.Contains("TROISIEME CONSEQUENCE"), true);
            Banc.Verifie("il cite le constat du brouillon mot pour mot",
                         t3.Contains("corps de l'article non recopie verbatim"), true);
            Banc.Verifie("il recompte les trois cellules G", t3.Contains(" 3 "), true);
            Banc.Verifie("et cite la liste des choses a faire",
                         t3.Contains("trancher Q007/Q023/Q012"), true);
            Banc.Verifie("en renvoyant aux deux modes precedents",
                         t3.Contains("COTATION BOIte")
                         && t3.Contains("COTATION EQUipement"), true);

            foreach (string s in new[] {
                         ModificationPubliqueRules.ModifierEtSupprimerSontUnSeulArticle,
                         ModificationPubliqueRules.HorsControle,
                         ModificationPubliqueRules.PourquoiAucunDessin })
            {
                Banc.Verifie("un texte de fond fait au moins 250 signes",
                             s.Length >= 250, true);
            }
            Banc.Verifie("la suppression est dite invisible au plan",
                         ModificationPubliqueRules.ModifierEtSupprimerSontUnSeulArticle
                         .Contains("ne laisse rien"), true);
            Banc.Verifie("le hors-controle renvoie a EQUipement et a ITV",
                         ModificationPubliqueRules.HorsControle.Contains(
                             "COTATION EQUipement")
                         && ModificationPubliqueRules.HorsControle.Contains(
                             "COTATION ITV"), true);
            Banc.Verifie("et le non-dessin dit que BRANCHEMENT a deja ecrit",
                         ModificationPubliqueRules.PourquoiAucunDessin.Contains(
                             "commande BRANCHEMENT"), true);
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void Plafond()
        {
            Banc.Groupe("Modification : le plafond U+00FF du gabarit");

            List<string> textes = new List<string>
            {
                ModificationPubliqueRules.UnEvenementEtUnInstantane,
                ModificationPubliqueRules.LaCharniereEntreDeuxArticles(),
                ModificationPubliqueRules.PourUneFoisLaMajorite(),
                ModificationPubliqueRules.DeuxSourcesDeuxLibelles,
                ModificationPubliqueRules.LeBrouillonT3TroisiemeFois(),
                ModificationPubliqueRules.ModifierEtSupprimerSontUnSeulArticle,
                ModificationPubliqueRules.HorsControle,
                ModificationPubliqueRules.PourquoiAucunDessin,
                ModificationPubliqueRules.LibelleCanonique,
                ModificationPubliqueRules.LibelleDeLIndex,
                ModificationPubliqueRules.LibelleDeT10,
                ModificationPubliqueRules.ArticleDuBrouillonT3
            };
            textes.Add(ModificationPubliqueRules.HuitTypesEtLePlusSuspectEstLeDefaut());
            foreach (TypeRaccordement t in ModificationPubliqueRules.TousLesTypes())
            {
                textes.Add(ModificationPubliqueRules.NomType(t));
            }
            foreach (VerdictModification v in new[] {
                         VerdictModification.AucunBranchementLu,
                         VerdictModification.AucuneTrace,
                         VerdictModification.TraceFaible,
                         VerdictModification.TraceForte })
            {
                textes.Add(ModificationPubliqueRules.NomVerdict(v));
                textes.Add(ModificationPubliqueRules.Explication(v));
            }
            foreach (string x in ModificationPubliqueRules.LesDeuxArticles) textes.Add(x);
            foreach (string x in ModificationPubliqueRules.LesOnzeQuiLaPosent)
                textes.Add(x);
            foreach (string x in ModificationPubliqueRules.LaChaineDesTroisArticles)
                textes.Add(x);

            BilanModification b = new BilanModification { Annotations = 9 };
            b.Branchements.Add(B("2a", TypeRaccordement.PiquageDirect));
            textes.Add(ModificationPubliqueRules.Bilan(b));
            foreach (string l in ModificationPubliqueRules.LignesParType(b))
                textes.Add(l);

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
