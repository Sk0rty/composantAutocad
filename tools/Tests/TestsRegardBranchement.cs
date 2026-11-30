using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;
using AutoCADExtensions.Modules.Canalisations;

namespace ArodTests
{
    /// <summary>
    /// Le banc du REGARD DE BRANCHEMENT.
    ///
    /// Il tient quatre choses que le passage affirme : que les quatre noms designent un
    /// seul ouvrage (donc que la reconnaissance est DELEGUEE), que la famille Q015-Q019 a
    /// pour precondition Q004=Oui, que l'attendu depend du reseau PUBLIC -- ce qui corrige
    /// COTATION LIMite --, et que la separativite au regard se calcule depuis les natures.
    /// </summary>
    internal static class TestsRegardBranchement
    {
        internal static void Tout()
        {
            MemeOuvrage();
            TypesEtExclusivite();
            Precondition();
            Quantites();
            Separativites();
            Diametres();
            Prix();
            Bilans();
            Textes();
            PseudoSeparatif();
            Plafond();
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void MemeOuvrage()
        {
            Banc.Groupe("Regard de branchement : un seul ouvrage, quatre noms");

            // La reconnaissance est celle de LIMite, qui est celle de COUPE. Aucune
            // seconde definition n'est ecrite : le banc le prouve en passant par la voie
            // deleguee et en retrouvant les memes reponses.
            Banc.Verifie("le bloc BPE du gabarit est reconnu",
                         LimiteProprieteRules.EstLimite("Brchmt", "BPE"), true);
            Banc.Verifie("un repere RLP l'est aussi",
                         LimiteProprieteRules.EstLimite("RLP", null), true);
            Banc.Verifie("un nom « regard de limite de propriete » l'est",
                         LimiteProprieteRules.EstLimite("R4",
                             "regard de limite de propriete"), true);
            Banc.Verifie("un regard ordinaire ne l'est pas",
                         LimiteProprieteRules.EstLimite("R4", "Regard 40x40"), false);
        }

        private static void TypesEtExclusivite()
        {
            Banc.Groupe("Regard de branchement : les trois types, exclusifs");

            foreach (TypeBranchement t in Enum.GetValues(typeof(TypeBranchement)))
            {
                Banc.Verifie("le type " + t + " a un mot-cle",
                             RegardBranchementRules.MotCle(t) != null, true);
                Banc.Verifie("le type " + t + " a un nom",
                             RegardBranchementRules.NomType(t) != null, true);
            }

            Banc.Verifie("l'ouvert est l'Art. 4.2.1",
                         RegardBranchementRules.ArticleDuType(TypeBranchement.Ouvert),
                         "Art. 4.2.1");
            Banc.Verifie("le ferme est l'Art. 4.2.2",
                         RegardBranchementRules.ArticleDuType(TypeBranchement.Ferme),
                         "Art. 4.2.2");
            Banc.Verifie("le canalise est l'Art. 4.2.3",
                         RegardBranchementRules.ArticleDuType(TypeBranchement.Canalise),
                         "Art. 4.2.3");
            Banc.Verifie("l'inconnu n'a pas d'article",
                         RegardBranchementRules.ArticleDuType(TypeBranchement.Inconnu),
                         null);

            // La colonne M du questionnaire : Q004, Q005 et Q007 sont exclusifs.
            Banc.Verifie("un seul type coche -> exclusivite tenue",
                         RegardBranchementRules.ExclusiviteRespectee(true, false, false),
                         true);
            Banc.Verifie("deux types coches -> exclusivite rompue",
                         RegardBranchementRules.ExclusiviteRespectee(true, true, false),
                         false);
            Banc.Verifie("les trois coches -> rompue",
                         RegardBranchementRules.ExclusiviteRespectee(true, true, true),
                         false);
            Banc.Verifie("aucun coche -> rompue aussi : il en faut un",
                         RegardBranchementRules.ExclusiviteRespectee(false, false, false),
                         false);

            foreach (ReseauPublic r in Enum.GetValues(typeof(ReseauPublic)))
            {
                Banc.Verifie("le reseau " + r + " a un mot-cle",
                             RegardBranchementRules.MotCle(r) != null, true);
                Banc.Verifie("le reseau " + r + " a un nom",
                             RegardBranchementRules.NomReseau(r) != null, true);
            }
        }

        private static void Precondition()
        {
            Banc.Groupe("Regard de branchement : la precondition Q004=Oui");

            // C'est le point que COTATION LIMite ne posait pas : les cinq questions du
            // RLP n'existent QUE sous un branchement ouvert.
            Banc.Verifie("l'ouvert active la famille du RLP",
                         RegardBranchementRules.FamilleRlpActive(TypeBranchement.Ouvert),
                         true);
            Banc.Verifie("le ferme ne l'active PAS",
                         RegardBranchementRules.FamilleRlpActive(TypeBranchement.Ferme),
                         false);
            Banc.Verifie("le canalise non plus",
                         RegardBranchementRules.FamilleRlpActive(
                             TypeBranchement.Canalise), false);
            Banc.Verifie("et l'inconnu non plus : rien n'est suppose",
                         RegardBranchementRules.FamilleRlpActive(
                             TypeBranchement.Inconnu), false);

            // Et quand elle n'est pas active, ce qui est controle a la place est dit.
            Banc.Verifie("l'ouvert n'a rien « a la place »",
                         RegardBranchementRules.ALaPlace(TypeBranchement.Ouvert), null);

            string f = RegardBranchementRules.ALaPlace(TypeBranchement.Ferme);
            Banc.Verifie("le ferme renvoie a Q014", f.Contains("Q014"), true);
            Banc.Verifie("et a la rectilinearite", f.Contains("rectiligne"), true);
            Banc.Verifie("et dit que le trace public n'est pas au plan",
                         f.Contains("domaine PUBLIC"), true);
            // CORRIGE PAR L'AUDIT : ce texte disait « aucun calque ne le porte », et
            // COTATION PUBlic a cree A590-CANA PUBLIC depuis. Ce qui manque est le
            // releve, pas le calque.
            Banc.Verifie("le calque public est nomme",
                         f.Contains(AutoCADExtensions.Modules.CalquesArod.CanaPublic),
                         true);
            Banc.Verifie("et c'est le releve qui manque, pas le calque",
                         f.Contains("c'est le RELEVE, pas le calque"), true);

            string c = RegardBranchementRules.ALaPlace(TypeBranchement.Canalise);
            Banc.Verifie("le canalise renvoie a l'Art. 4.2.3",
                         c.Contains("4.2.3"), true);
            Banc.Verifie("et dit l'exclusivite", c.Contains("Q007 exclut"), true);

            string i = RegardBranchementRules.ALaPlace(TypeBranchement.Inconnu);
            Banc.Verifie("l'inconnu dit que la conformite n'est pas jugee",
                         i.Contains("CONFORMITE de la presence,"), true);
            Banc.Verifie("et que c'est une donnee du dossier",
                         i.Contains("donnee du DOSSIER"), true);
        }

        private static void Quantites()
        {
            Banc.Groupe("Regard de branchement : l'attendu depend du reseau PUBLIC");

            Banc.Verifie("en unitaire, un regard attendu",
                         RegardBranchementRules.QuantiteAttendue(ReseauPublic.Unitaire),
                         1);
            Banc.Verifie("en separatif, DEUX -- regles_conception.md S7",
                         RegardBranchementRules.QuantiteAttendue(ReseauPublic.Separatif),
                         2);
            Banc.Verifie("sans reseau renseigne, aucun attendu",
                         RegardBranchementRules.QuantiteAttendue(ReseauPublic.Inconnu),
                         0);

            Banc.Verifie("unitaire, un trouve -> conforme",
                         RegardBranchementRules.JugerQuantite(1, ReseauPublic.Unitaire),
                         VerdictQuantite.Conforme);
            Banc.Verifie("unitaire, deux trouves -> excedentaire",
                         RegardBranchementRules.JugerQuantite(2, ReseauPublic.Unitaire),
                         VerdictQuantite.Excedentaire);
            // Le coeur de la correction : DEUX regards en separatif sont CONFORMES.
            Banc.Verifie("separatif, deux trouves -> CONFORME (et non une anomalie)",
                         RegardBranchementRules.JugerQuantite(2, ReseauPublic.Separatif),
                         VerdictQuantite.Conforme);
            Banc.Verifie("separatif, un seul -> insuffisant",
                         RegardBranchementRules.JugerQuantite(1, ReseauPublic.Separatif),
                         VerdictQuantite.Insuffisant);
            Banc.Verifie("separatif, trois -> excedentaire",
                         RegardBranchementRules.JugerQuantite(3, ReseauPublic.Separatif),
                         VerdictQuantite.Excedentaire);
            Banc.Verifie("aucun trouve -> absent, quel que soit le reseau",
                         RegardBranchementRules.JugerQuantite(0, ReseauPublic.Separatif),
                         VerdictQuantite.Absent);
            Banc.Verifie("aucun trouve et reseau inconnu -> absent quand meme",
                         RegardBranchementRules.JugerQuantite(0, ReseauPublic.Inconnu),
                         VerdictQuantite.Absent);
            Banc.Verifie("un trouve, reseau inconnu -> non determinee",
                         RegardBranchementRules.JugerQuantite(1, ReseauPublic.Inconnu),
                         VerdictQuantite.NonDeterminee);
            Banc.Verifie("un compte negatif ne plante pas -> absent",
                         RegardBranchementRules.JugerQuantite(-3, ReseauPublic.Unitaire),
                         VerdictQuantite.Absent);

            foreach (VerdictQuantite v in Enum.GetValues(typeof(VerdictQuantite)))
            {
                Banc.Verifie("le verdict " + v + " a un nom",
                             RegardBranchementRules.NomVerdictQuantite(v) != null, true);
            }
            Banc.Verifie("le conforme n'a rien a expliquer",
                         RegardBranchementRules.ExplicationQuantite(
                             VerdictQuantite.Conforme, ReseauPublic.Unitaire), null);

            string ins = RegardBranchementRules.ExplicationQuantite(
                VerdictQuantite.Insuffisant, ReseauPublic.Separatif);
            Banc.Verifie("l'insuffisant cite le S7", ins.Contains("S7"), true);
            Banc.Verifie("et les deux antennes", ins.Contains("DEUX antennes"), true);

            string exc = RegardBranchementRules.ExplicationQuantite(
                VerdictQuantite.Excedentaire, ReseauPublic.Unitaire);
            Banc.Verifie("l'excedentaire dit que ce n'est pas une anomalie en soi",
                         exc.Contains("PAS en soi une anomalie"), true);
            Banc.Verifie("et nomme l'affirmation corrigee",
                         exc.Contains("COTATION LIMite"), true);

            string nd = RegardBranchementRules.ExplicationQuantite(
                VerdictQuantite.NonDeterminee, ReseauPublic.Inconnu);
            Banc.Verifie("le non determine renvoie au territoire",
                         nd.Contains("depend du territoire"), true);
            Banc.Verifie("et dit le compte sans le juger",
                         nd.Contains("dit mais pas juge"), true);
        }

        private static void Separativites()
        {
            Banc.Groupe("Regard de branchement : la separativite au regard");

            Banc.Verifie("jusqu'au RLP en unitaire",
                         RegardBranchementRules.SeparativiteJusquA(ReseauPublic.Unitaire),
                         "jusqu'au regard de limite de propriete");
            Banc.Verifie("jusqu'a l'egout en separatif",
                         RegardBranchementRules.SeparativiteJusquA(
                             ReseauPublic.Separatif), "jusqu'a l'egout");
            Banc.Verifie("rien a dire sans reseau renseigne",
                         RegardBranchementRules.SeparativiteJusquA(ReseauPublic.Inconnu),
                         null);

            Banc.Verifie("EU seule -> separe",
                         RegardBranchementRules.Separativite(
                             new List<PipeType> { PipeType.EauxUsees }),
                         VerdictSeparativite.Separe);
            Banc.Verifie("EP seule -> separe",
                         RegardBranchementRules.Separativite(
                             new List<PipeType> { PipeType.EauxPluviales }),
                         VerdictSeparativite.Separe);
            Banc.Verifie("deux EU -> separe : c'est la NATURE qui compte, pas le nombre",
                         RegardBranchementRules.Separativite(
                             new List<PipeType> { PipeType.EauxUsees,
                                                  PipeType.EauxUsees }),
                         VerdictSeparativite.Separe);
            Banc.Verifie("EU et EP au meme regard -> MELANGE",
                         RegardBranchementRules.Separativite(
                             new List<PipeType> { PipeType.EauxUsees,
                                                  PipeType.EauxPluviales }),
                         VerdictSeparativite.Melange);
            Banc.Verifie("l'ordre d'arrivee ne change rien",
                         RegardBranchementRules.Separativite(
                             new List<PipeType> { PipeType.EauxPluviales,
                                                  PipeType.EauxUsees }),
                         VerdictSeparativite.Melange);
            // Un reseau general est traite en unitaire, et l'eau potable n'est pas un
            // effluent : ni l'un ni l'autre ne fait un melange EU/EP.
            Banc.Verifie("« Reseau » seul -> non controlable",
                         RegardBranchementRules.Separativite(
                             new List<PipeType> { PipeType.Reseau }),
                         VerdictSeparativite.NonControlable);
            Banc.Verifie("eau potable seule -> non controlable",
                         RegardBranchementRules.Separativite(
                             new List<PipeType> { PipeType.EauPotable }),
                         VerdictSeparativite.NonControlable);
            Banc.Verifie("EU plus un reseau general -> separe, non melange",
                         RegardBranchementRules.Separativite(
                             new List<PipeType> { PipeType.EauxUsees,
                                                  PipeType.Reseau }),
                         VerdictSeparativite.Separe);
            Banc.Verifie("aucune nature -> non controlable",
                         RegardBranchementRules.Separativite(new List<PipeType>()),
                         VerdictSeparativite.NonControlable);
            Banc.Verifie("une liste nulle ne plante pas",
                         RegardBranchementRules.Separativite(null),
                         VerdictSeparativite.NonControlable);

            Banc.Verifie("le separe n'a rien a expliquer",
                         RegardBranchementRules.ExplicationMelange(
                             VerdictSeparativite.Separe, ReseauPublic.Unitaire), null);

            string mu = RegardBranchementRules.ExplicationMelange(
                VerdictSeparativite.Melange, ReseauPublic.Unitaire);
            Banc.Verifie("le melange est une erreur de raccordement",
                         mu.Contains("ERREUR DE"), true);
            Banc.Verifie("et porte la limite due en unitaire",
                         mu.Contains("jusqu'au regard de limite de propriete"), true);

            string ms = RegardBranchementRules.ExplicationMelange(
                VerdictSeparativite.Melange, ReseauPublic.Separatif);
            Banc.Verifie("en separatif, la limite due est l'egout",
                         ms.Contains("jusqu'a l'egout"), true);

            string mi = RegardBranchementRules.ExplicationMelange(
                VerdictSeparativite.Melange, ReseauPublic.Inconnu);
            Banc.Verifie("sans reseau, le melange reste interdit AU MOINS jusqu'au RLP",
                         mi.Contains("au moins jusqu'au regard"), true);
        }

        private static void Diametres()
        {
            Banc.Groupe("Regard de branchement : les diametres du questionnaire");

            Banc.Verifie("le mini EU est 160 mm",
                         RegardBranchementRules.DiametreMiniMm(PipeType.EauxUsees),
                         160.0);
            Banc.Verifie("le mini EP est 200 mm",
                         RegardBranchementRules.DiametreMiniMm(PipeType.EauxPluviales),
                         200.0);
            Banc.Verifie("l'eau potable n'a pas de mini ici",
                         double.IsNaN(RegardBranchementRules.DiametreMiniMm(
                             PipeType.EauPotable)), true);
            Banc.Verifie("un reseau general non plus",
                         double.IsNaN(RegardBranchementRules.DiametreMiniMm(
                             PipeType.Reseau)), true);

            Banc.Verifie("EU 160 -> conforme (pile au seuil)",
                         RegardBranchementRules.JugerDiametre(PipeType.EauxUsees, 160.0),
                         VerdictDiametre.Conforme);
            Banc.Verifie("EU 110 -> sous le mini",
                         RegardBranchementRules.JugerDiametre(PipeType.EauxUsees, 110.0),
                         VerdictDiametre.SousLeMini);
            Banc.Verifie("EP 160 -> sous le mini de Q010",
                         RegardBranchementRules.JugerDiametre(
                             PipeType.EauxPluviales, 160.0),
                         VerdictDiametre.SousLeMini);
            Banc.Verifie("EP 200 -> conforme",
                         RegardBranchementRules.JugerDiametre(
                             PipeType.EauxPluviales, 200.0),
                         VerdictDiametre.Conforme);
            // Un diametre illisible n'est pas un diametre insuffisant.
            Banc.Verifie("un diametre NaN -> non controlable",
                         RegardBranchementRules.JugerDiametre(PipeType.EauxUsees,
                             double.NaN), VerdictDiametre.NonControlable);
            Banc.Verifie("un diametre nul -> non controlable",
                         RegardBranchementRules.JugerDiametre(PipeType.EauxUsees, 0.0),
                         VerdictDiametre.NonControlable);
            Banc.Verifie("un diametre negatif -> non controlable",
                         RegardBranchementRules.JugerDiametre(PipeType.EauxUsees, -160.0),
                         VerdictDiametre.NonControlable);
            Banc.Verifie("une nature hors EU/EP -> non controlable",
                         RegardBranchementRules.JugerDiametre(PipeType.Reseau, 110.0),
                         VerdictDiametre.NonControlable);

            CanalDuBranchement sous = new CanalDuBranchement
            {
                Repere = "R3", Nature = PipeType.EauxUsees,
                DiametreMm = 110.0, NatureLue = true
            };
            string l = RegardBranchementRules.LibelleSousLeMini(sous);
            Banc.Verifie("le libelle porte le repere", l.Contains("R3"), true);
            Banc.Verifie("la nature", l.Contains("EU"), true);
            Banc.Verifie("le diametre lu", l.Contains("110"), true);
            Banc.Verifie("et le seuil", l.Contains("160 mm"), true);

            CanalDuBranchement ok = new CanalDuBranchement
            {
                Repere = "R4", Nature = PipeType.EauxUsees,
                DiametreMm = 200.0, NatureLue = true
            };
            Banc.Verifie("un canal conforme n'a pas de libelle d'ecart",
                         RegardBranchementRules.LibelleSousLeMini(ok), null);
            Banc.Verifie("un canal nul ne plante pas",
                         RegardBranchementRules.LibelleSousLeMini(null), null);
        }

        private static void Prix()
        {
            Banc.Groupe("Regard de branchement : le prix, et ce qui n'est pas tarife");

            Banc.Verifie("quatre cotes sont tarifees",
                         RegardBranchementRules.CotesTarifeesCm.Count, 4);
            Banc.Verifie("le gabarit en porte neuf",
                         RegardBranchementRules.CotesDuGabaritCm.Count, 9);

            Banc.Verifie("un 30x30 vaut 99 EUR",
                         RegardBranchementRules.PrixRegardEuro(30.0), 99.0);
            Banc.Verifie("un 40x40 vaut 100 EUR",
                         RegardBranchementRules.PrixRegardEuro(40.0), 100.0);
            Banc.Verifie("un 60x60 vaut 220 EUR",
                         RegardBranchementRules.PrixRegardEuro(60.0), 220.0);
            Banc.Verifie("un 70x70 vaut 480 EUR",
                         RegardBranchementRules.PrixRegardEuro(70.0), 480.0);

            // Rien n'est interpole : cinq tailles du gabarit n'ont PAS de prix.
            Banc.Verifie("un 20x20 n'a pas de prix",
                         double.IsNaN(RegardBranchementRules.PrixRegardEuro(20.0)), true);
            Banc.Verifie("un 50x50 n'a pas de prix -- et non la moyenne de 40 et 60",
                         double.IsNaN(RegardBranchementRules.PrixRegardEuro(50.0)), true);
            Banc.Verifie("un 80x80 n'a pas de prix",
                         double.IsNaN(RegardBranchementRules.PrixRegardEuro(80.0)), true);
            // Le F1000 est ROND : un 100x100 carre ne prend pas ses 700 EUR.
            Banc.Verifie("un 100x100 n'a pas de prix : le F1000 est rond",
                         double.IsNaN(RegardBranchementRules.PrixRegardEuro(100.0)),
                         true);
            Banc.Verifie("un 120x120 n'a pas de prix",
                         double.IsNaN(RegardBranchementRules.PrixRegardEuro(120.0)),
                         true);
            Banc.Verifie("le F1000 rond est tout de meme declare",
                         RegardBranchementRules.RegardRondF1000Euro, 700.0);
            Banc.Verifie("une cote NaN n'a pas de prix",
                         double.IsNaN(RegardBranchementRules.PrixRegardEuro(
                             double.NaN)), true);

            Banc.Verifie("40x40 est tarifee",
                         RegardBranchementRules.CoteTarifee(40.0), true);
            Banc.Verifie("50x50 ne l'est pas",
                         RegardBranchementRules.CoteTarifee(50.0), false);

            // Toute cote tarifee est une cote du gabarit -- l'inverse est faux.
            foreach (double c in RegardBranchementRules.CotesTarifeesCm)
            {
                Banc.Verifie("la cote tarifee " + c + " est au gabarit",
                             RegardBranchementRules.CotesDuGabaritCm.Contains(c), true);
                Banc.Verifie("et elle a bien un prix",
                             RegardBranchementRules.CoteTarifee(c), true);
            }
            int sansPrix = 0;
            foreach (double c in RegardBranchementRules.CotesDuGabaritCm)
            {
                if (!RegardBranchementRules.CoteTarifee(c)) sansPrix++;
            }
            Banc.Verifie("cinq des neuf tailles n'ont pas de prix", sansPrix, 5);

            Banc.Verifie("le tampon a sceller vaut 73,17 EUR",
                         RegardBranchementRules.TamponAScellerEuro, 73.17);
            Banc.Verifie("la fourniture d'un 40x40 est 100 + 73,17",
                         RegardBranchementRules.FournitureEuro(40.0), 173.17);
            Banc.Verifie("celle d'un 50x50 est inconnue",
                         double.IsNaN(RegardBranchementRules.FournitureEuro(50.0)), true);

            // La chaine d'une FOURNITURE : 1,05 x 1,25 x 1,05 / 0,90 = 1,53125 pile.
            Banc.Verifie("le facteur de fourniture est 1,53125",
                         RegardBranchementRules.FacteurFourniture(), 1.53125);
            Banc.Verifie("il est plus grand que celui d'un sous-traitant",
                         RegardBranchementRules.FacteurFourniture()
                             > EssaisRules.FacteurChaine(), true);
            Banc.Verifie("les aleas sont LUS chez EssaisRules",
                         RegardBranchementRules.FacteurFourniture(),
                         RegardBranchementRules.PetitesFournitures
                         * RegardBranchementRules.FgFournitureMateriel
                         * EssaisRules.Aleas / (1.0 - EssaisRules.Marge));

            // 173,17 x 1,53125 = 265,24... -> ROUNDUP a la dizaine = 270.
            Banc.Verifie("le devis d'un 40x40 tampone est 270 EUR",
                         RegardBranchementRules.PrixDevisEuro(
                             RegardBranchementRules.FournitureEuro(40.0)), 270.0);
            // 99 + 73,17 = 172,17 x 1,53125 = 263,69... -> 270 aussi.
            Banc.Verifie("celui d'un 30x30 tombe sur la meme dizaine",
                         RegardBranchementRules.PrixDevisEuro(
                             RegardBranchementRules.FournitureEuro(30.0)), 270.0);
            // 480 + 73,17 = 553,17 x 1,53125 = 847,17... -> 850.
            Banc.Verifie("celui d'un 70x70 est 850 EUR",
                         RegardBranchementRules.PrixDevisEuro(
                             RegardBranchementRules.FournitureEuro(70.0)), 850.0);
            Banc.Verifie("un revient nul donne un devis nul",
                         RegardBranchementRules.PrixDevisEuro(0.0), 0.0);
            Banc.Verifie("un revient NaN donne NaN",
                         double.IsNaN(RegardBranchementRules.PrixDevisEuro(
                             double.NaN)), true);
            Banc.Verifie("un revient negatif donne NaN",
                         double.IsNaN(RegardBranchementRules.PrixDevisEuro(-10.0)), true);
            // Un prix pile sur la dizaine ne monte pas d'un cran.
            Banc.Verifie("un brut pile sur la dizaine n'est pas majore",
                         RegardBranchementRules.PrixDevisEuro(
                             100.0 / RegardBranchementRules.FacteurFourniture()), 100.0);
        }

        private static void Bilans()
        {
            Banc.Groupe("Regard de branchement : le bilan");

            BilanRegardBranchement b = new BilanRegardBranchement();
            b.Ouvrages = 12;
            b.Bpe.Add("BPE1");
            b.Bpe.Add("BPE2");
            b.Canaux.Add(new CanalDuBranchement
            {
                Repere = "BPE1", Nature = PipeType.EauxUsees,
                DiametreMm = 160.0, NatureLue = true
            });
            b.CanauxSansNature = 1;

            string s = RegardBranchementRules.Bilan(b);
            Banc.Verifie("le bilan compte les regards", s.Contains("2 regard(s)"), true);
            Banc.Verifie("sur le total des ouvrages", s.Contains("12 ouvrage(s)"), true);
            Banc.Verifie("les reperes sont nommes", s.Contains("BPE1, BPE2"), true);
            Banc.Verifie("les canaux sont comptes", s.Contains("1 canal(aux)"), true);
            Banc.Verifie("et ceux sans nature sont dits",
                         s.Contains("1 sans nature lisible"), true);

            BilanRegardBranchement vide = new BilanRegardBranchement();
            string sv = RegardBranchementRules.Bilan(vide);
            Banc.Verifie("un bilan vide se dit quand meme",
                         sv.Contains("0 regard(s)"), true);
            Banc.Verifie("sans enumerer de repere", sv.Contains(" : "), false);
            Banc.Verifie("et sans parler de nature manquante",
                         sv.Contains("sans nature"), false);
            Banc.Verifie("un bilan nul ne plante pas",
                         RegardBranchementRules.Bilan(null), null);
            Banc.Verifie("la cote est NaN par defaut",
                         double.IsNaN(vide.CoteCm), true);
        }

        private static void Textes()
        {
            Banc.Groupe("Regard de branchement : ce qui est dit, et ses sources");

            string q = RegardBranchementRules.QuatreNomsUnOuvrage;
            Banc.Verifie("les synonymes viennent du constat",
                         q.Contains("constat_article_index.md"), true);
            Banc.Verifie("la boite de branchement est citee",
                         q.Contains("boite de branchement"), true);
            Banc.Verifie("le regard de facade aussi",
                         q.Contains("regard de facade"), true);
            Banc.Verifie("le bordereau nomme le regard de branchement",
                         q.Contains("REGARD DE BRANCHEMENT reglementaire"), true);
            Banc.Verifie("le bloc du plan est nomme", q.Contains("bloc BPE"), true);
            Banc.Verifie("et la reconnaissance est dite DELEGUEE",
                         q.Contains("DELEGUEE"), true);
            Banc.Verifie("jusqu'a sa source commune",
                         q.Contains("CoupeRules.EstLimiteProp"), true);

            string p = RegardBranchementRules.LaPreconditionOubliee;
            Banc.Verifie("la precondition nomme les cinq questions",
                         p.Contains("Q015 a Q019"), true);
            Banc.Verifie("et son parent", p.Contains("Q004=Oui"), true);
            Banc.Verifie("elle dit que LIMite ne la posait pas",
                         p.Contains("COTATION LIMite NE POSAIT PAS"), true);
            Banc.Verifie("et que le type est demande",
                         p.Contains("DEMANDE, jamais"), true);

            string u = RegardBranchementRules.UniciteCorrigee;
            Banc.Verifie("la correction s'annonce",
                         u.Contains("CORRECTION D'UNE AFFIRMATION"), true);
            Banc.Verifie("elle dit ce qui etait faux",
                         u.Contains("FAUX EN SEPARATIF"), true);
            Banc.Verifie("remet le « 1 » a sa place",
                         u.Contains("POSTE DE DEVIS"), true);
            Banc.Verifie("cite le S7", u.Contains("regles_conception.md S7"), true);
            Banc.Verifie("et donne l'attendu des deux cas",
                         u.Contains("1 en unitaire et 2 en separatif"), true);

            string o = RegardBranchementRules.OuSArreteLaSeparativite;
            Banc.Verifie("l'arbitrage vient du corpus",
                         o.Contains("conclusions_style.md"), true);
            Banc.Verifie("il porte les deux bornes",
                         o.Contains("JUSQU'A L'EGOUT"), true);
            Banc.Verifie("et conclut que rien ne se contredisait",
                         o.Contains("ne se contredisaient pas"), true);

            string t = RegardBranchementRules.TensionQ038;
            Banc.Verifie("la tension nomme Q038", t.Contains("Q038"), true);
            Banc.Verifie("son article", t.Contains("Art. 5"), true);
            Banc.Verifie("et dit qu'elle n'est pas tranchee",
                         t.Contains("ne tranche pas"), true);
            Banc.Verifie("en doutant de l'unite de compte",
                         t.Contains("unite de compte"), true);

            string d = RegardBranchementRules.DesaccordDiametreEp;
            Banc.Verifie("le desaccord EP est signale",
                         d.Contains("DESACCORD SIGNALE"), true);
            Banc.Verifie("il compte les occurrences du corpus",
                         d.Contains("QUATRE FOIS"), true);
            Banc.Verifie("cite le devis", d.Contains("PP F110/F160"), true);
            Banc.Verifie("dit d'ou viennent les seuils",
                         d.Contains("questionnaire T1"), true);
            Banc.Verifie("et qu'ils ne sont pas dans la prescription",
                         d.Contains("ne sont pas dans regles_conception.md"), true);
            Banc.Verifie("trancher demande le reglement du territoire",
                         d.Contains("reglement du territoire"), true);

            string r = RegardBranchementRules.ReferenceDePrixCassee;
            Banc.Verifie("la reference cassee est dite",
                         r.Contains("N'EXISTE PAS"), true);
            Banc.Verifie("avec les cinq lignes qui existent",
                         r.Contains("30x30 a 99 EUR"), true);
            Banc.Verifie("et le tampon", r.Contains("73,17"), true);

            string cinq = RegardBranchementRules.CinqTaillesSansPrix;
            Banc.Verifie("cinq des neuf sont dites",
                         cinq.Contains("CINQ DES NEUF"), true);
            Banc.Verifie("rien n'est interpole", cinq.Contains("interpole"), true);
            Banc.Verifie("le F1000 rond est distingue du 100x100",
                         cinq.Contains("100x100 n'est pas un F1000"), true);
            Banc.Verifie("et le pas de 1 EUR est note sans conclusion",
                         cinq.Contains("sans en conclure"), true);

            string tam = RegardBranchementRules.TamponHermetiqueNonTarife;
            Banc.Verifie("le tampon hermetique est prescrit",
                         tam.Contains("TAMPON HERMETIQUE"), true);
            Banc.Verifie("le bordereau demande de la fonte",
                         tam.Contains("TAMPON FONTE"), true);
            Banc.Verifie("le tarif ne porte ni l'un ni l'autre",
                         tam.Contains("AUCUN tampon hermetique agree"), true);
            Banc.Verifie("la plaque de trottoir est nommee",
                         tam.Contains("Plq trot"), true);
            Banc.Verifie("et le prix calcule est etiquete pour ce qu'il est",
                         tam.Contains("PAS celui d'un"), true);

            string ch = RegardBranchementRules.ChaineDeFourniture();
            Banc.Verifie("la chaine se dit fourniture", ch.Contains("FOURNITURE"), true);
            Banc.Verifie("elle porte son facteur calcule",
                         ch.Contains("1,53125") || ch.Contains("1.53125"), true);
            Banc.Verifie("et celui des sous-traitants pour comparer",
                         ch.Contains("1.4") || ch.Contains("1,4"), true);
            Banc.Verifie("le 1,25 contre 1,20 est rappele",
                         ch.Contains("LectureDesCouts"), true);
            Banc.Verifie("et le x1,1 des barres est ecarte",
                         ch.Contains("x1,1"), true);

            string h = RegardBranchementRules.HorsControle;
            Banc.Verifie("le hors controle est numerote",
                         h.Contains("(6)"), true);
            Banc.Verifie("l'etancheite renvoie aux essais",
                         h.Contains("NF EN 1610"), true);
            Banc.Verifie("la materialisation au refus de LIMite",
                         h.Contains("Q019"), true);
            Banc.Verifie("et la servitude au cadastre",
                         h.Contains("cadastre"), true);

            string a = RegardBranchementRules.PourquoiAucunDessin;
            Banc.Verifie("quatorzieme passage sans dessin",
                         a.Contains("quatorzieme"), true);
            Banc.Verifie("l'ouvrage est deja dessine",
                         a.Contains("bloc BPE du gabarit"), true);
            Banc.Verifie("et la non-conformite reste a DEFAUT",
                         a.Contains("travail de DEFAUT"), true);
        }

        /// <summary>
        /// Le PSEUDO-SEPARATIF : la troisieme valeur, et les deux zeros qui ne disent pas
        /// la meme chose.
        ///
        /// Le releve des 33 constats a montre que T2 pose « Reseau pseudo-separatif ? »
        /// comme troisieme question exclusive de son ARTICLE 5.1, et que l'extension ne
        /// savait pas la representer : MotCle rendait null, donc l'invite n'offrait pas le
        /// mot et ReseauDepuisMotCle ne pouvait JAMAIS produire la valeur. Ce groupe tient
        /// trois choses : que la valeur est desormais atteignable, que rien n'a ete
        /// INVENTE pour elle (ni attendu, ni diametre, ni portee de separativite), et que
        /// la raison du silence n'est plus celle, fausse, du reseau non renseigne.
        /// </summary>
        private static void PseudoSeparatif()
        {
            Banc.Groupe("Regard de branchement : le pseudo-separatif de T2");

            // ── la valeur est atteignable ──────────────────────────────────────────
            Banc.Verifie("l'enumeration porte quatre valeurs",
                         Enum.GetValues(typeof(ReseauPublic)).Length, 4);
            Banc.Verifie("le mot-cle du pseudo-separatif",
                         RegardBranchementRules.MotCle(
                             ReseauPublic.PseudoSeparatif), "PSeudo");
            Banc.Verifie("l'invite le rend depuis son mot-cle",
                         RegardBranchementRules.ReseauDepuisMotCle("PSeudo"),
                         ReseauPublic.PseudoSeparatif);
            Banc.Verifie("la casse n'y change rien",
                         RegardBranchementRules.ReseauDepuisMotCle("pseudo"),
                         ReseauPublic.PseudoSeparatif);
            // L'abreviation AutoCAD est la tete en MAJUSCULES du mot-cle : U, S, PS.
            Banc.Verifie("les trois abreviations sont distinctes",
                         Abrege(RegardBranchementRules.MotCle(ReseauPublic.Unitaire))
                         + "/" + Abrege(RegardBranchementRules.MotCle(
                             ReseauPublic.Separatif))
                         + "/" + Abrege(RegardBranchementRules.MotCle(
                             ReseauPublic.PseudoSeparatif)),
                         "U/S/PS");
            Banc.Verifie("le territoire qui la pose",
                         RegardBranchementRules.TerritoirePseudoSeparatif, "T2");

            // ── rien n'a ete invente ──────────────────────────────────────────────
            Banc.Verifie("aucun attendu chiffre",
                         RegardBranchementRules.QuantiteAttendue(
                             ReseauPublic.PseudoSeparatif), 0);
            Banc.Verifie("l'attendu n'est pas determinable",
                         RegardBranchementRules.QuantiteDeterminable(
                             ReseauPublic.PseudoSeparatif), false);
            Banc.Verifie("il l'est en unitaire",
                         RegardBranchementRules.QuantiteDeterminable(
                             ReseauPublic.Unitaire), true);
            Banc.Verifie("il l'est en separatif",
                         RegardBranchementRules.QuantiteDeterminable(
                             ReseauPublic.Separatif), true);
            // Les deux temoins qui prouvent qu'aucun des deux types connus n'a ete
            // recopie : UN regard ne devient pas conforme comme en unitaire, DEUX non
            // plus comme en separatif.
            Banc.Verifie("un regard n'est pas dit conforme (unitaire recopie ?)",
                         RegardBranchementRules.JugerQuantite(
                             1, ReseauPublic.PseudoSeparatif),
                         VerdictQuantite.NonDeterminee);
            Banc.Verifie("deux regards non plus (separatif recopie ?)",
                         RegardBranchementRules.JugerQuantite(
                             2, ReseauPublic.PseudoSeparatif),
                         VerdictQuantite.NonDeterminee);
            Banc.Verifie("un regard EST conforme en unitaire",
                         RegardBranchementRules.JugerQuantite(1, ReseauPublic.Unitaire),
                         VerdictQuantite.Conforme);
            Banc.Verifie("deux regards SONT conformes en separatif",
                         RegardBranchementRules.JugerQuantite(2, ReseauPublic.Separatif),
                         VerdictQuantite.Conforme);
            // L'absence, elle, reste constatee : Q017 et Q018 ne dependent pas du compte.
            Banc.Verifie("zero regard reste une ABSENCE",
                         RegardBranchementRules.JugerQuantite(
                             0, ReseauPublic.PseudoSeparatif),
                         VerdictQuantite.Absent);

            // ── les deux zeros ne disent pas la meme chose ────────────────────────
            string ps = RegardBranchementRules.PourquoiPasDAttendu(
                ReseauPublic.PseudoSeparatif);
            string inc = RegardBranchementRules.PourquoiPasDAttendu(
                ReseauPublic.Inconnu);
            Banc.Verifie("le pseudo-separatif a sa raison", ps != null, true);
            Banc.Verifie("le non renseigne a la sienne", inc != null, true);
            Banc.Verifie("et ce ne sont pas les memes", ps == inc, false);
            Banc.Verifie("l'unitaire n'en a aucune",
                         RegardBranchementRules.PourquoiPasDAttendu(
                             ReseauPublic.Unitaire) == null, true);
            Banc.Verifie("le pseudo dit que le reseau EST renseigne",
                         ps.Contains("POURTANT RENSEIGNE"), true);
            Banc.Verifie("il cite la definition relevee",
                         ps.Contains(
                             RegardBranchementRules.DefinitionPseudoSeparatif), true);
            Banc.Verifie("il cite les deux attendus qu'il ne choisit pas",
                         ps.Contains("l'unitaire (1)") && ps.Contains("separatif (2)"),
                         true);
            Banc.Verifie("le non renseigne, lui, dit le contraire",
                         inc.Contains("n'est pas renseigne"), true);

            // ── la raison corrigee ────────────────────────────────────────────────
            // ExplicationQuantite expliquait TOUT compte non juge par « le type du reseau
            // PUBLIC n'est pas sur le plan ». Faux du pseudo-separatif : il est su.
            string expl = RegardBranchementRules.ExplicationQuantite(
                VerdictQuantite.NonDeterminee, ReseauPublic.PseudoSeparatif);
            Banc.Verifie("la raison ne dit plus « pas sur le plan »",
                         expl.Contains("n'est pas sur le plan"), false);
            Banc.Verifie("elle est bien celle du pseudo-separatif", expl, ps);
            Banc.Verifie("celle du non renseigne est restee la sienne",
                         RegardBranchementRules.ExplicationQuantite(
                             VerdictQuantite.NonDeterminee, ReseauPublic.Inconnu),
                         inc);

            // ── le diametre : meme verdict, raison distincte ──────────────────────
            Banc.Verifie("les diametres ne sont pas actifs",
                         RegardBranchementRules.DiametresActifs(
                             ReseauPublic.PseudoSeparatif), false);
            string dps = RegardBranchementRules.PourquoiPasDeDiametre(
                ReseauPublic.PseudoSeparatif);
            Banc.Verifie("la raison du diametre est propre au pseudo",
                         dps != RegardBranchementRules.PourquoiPasDeDiametre(
                             ReseauPublic.Unitaire)
                         && dps != RegardBranchementRules.PourquoiPasDeDiametre(
                             ReseauPublic.Inconnu),
                         true);
            Banc.Verifie("elle dit que le pseudo n'est PAS Q001",
                         dps.Contains("N'EST PAS Q001"), true);
            Banc.Verifie("et qu'aucune cle Qxxx ne lui est attribuee",
                         dps.Contains("aucune cle Qxxx"), true);

            // ── la separativite : le plancher prudent, pas une portee inventee ────
            Banc.Verifie("aucune portee n'est ecrite",
                         RegardBranchementRules.SeparativiteJusquA(
                             ReseauPublic.PseudoSeparatif) == null, true);
            string mel = RegardBranchementRules.ExplicationMelange(
                VerdictSeparativite.Melange, ReseauPublic.PseudoSeparatif);
            Banc.Verifie("le melange retombe sur le plancher",
                         mel.Contains(
                             "au moins jusqu'au regard de limite de propriete"), true);
            Banc.Verifie("et ne parle pas d'egout",
                         mel.Contains("jusqu'a l'egout"), false);

            // ── la definition : relevee, et la faute de frappe non reproduite ─────
            Banc.Verifie("la definition ne reproduit pas « voiries »",
                         RegardBranchementRules.DefinitionPseudoSeparatif
                             .Contains("voiries"), false);
            Banc.Verifie("elle porte bien la voirie",
                         RegardBranchementRules.DefinitionPseudoSeparatif
                             .Contains("issues de la voirie melangees"), true);
        }

        /// <summary>La tete en MAJUSCULES d'un mot-cle : l'abreviation que l'invite accepte.</summary>
        private static string Abrege(string motCle)
        {
            string a = string.Empty;
            foreach (char c in motCle ?? string.Empty)
            {
                if (c >= 'A' && c <= 'Z') a += c; else break;
            }
            return a;
        }

        private static void Plafond()
        {
            Banc.Groupe("Regard de branchement : le plafond U+00FF");

            List<string> textes = new List<string>
            {
                RegardBranchementRules.QuatreNomsUnOuvrage,
                RegardBranchementRules.LaPreconditionOubliee,
                RegardBranchementRules.UniciteCorrigee,
                RegardBranchementRules.OuSArreteLaSeparativite,
                RegardBranchementRules.TensionQ038,
                RegardBranchementRules.DesaccordDiametreEp,
                RegardBranchementRules.ReferenceDePrixCassee,
                RegardBranchementRules.CinqTaillesSansPrix,
                RegardBranchementRules.TamponHermetiqueNonTarife,
                RegardBranchementRules.ChaineDeFourniture(),
                RegardBranchementRules.HorsControle,
                RegardBranchementRules.PourquoiAucunDessin,
                RegardBranchementRules.Bilan(new BilanRegardBranchement()),
            };
            foreach (TypeBranchement t in Enum.GetValues(typeof(TypeBranchement)))
            {
                textes.Add(RegardBranchementRules.NomType(t));
                textes.Add(RegardBranchementRules.MotCle(t));
                textes.Add(RegardBranchementRules.ALaPlace(t));
            }
            foreach (ReseauPublic r in Enum.GetValues(typeof(ReseauPublic)))
            {
                textes.Add(RegardBranchementRules.NomReseau(r));
                textes.Add(RegardBranchementRules.MotCle(r));
                textes.Add(RegardBranchementRules.SeparativiteJusquA(r));
                textes.Add(RegardBranchementRules.PourquoiPasDAttendu(r));
                textes.Add(RegardBranchementRules.PourquoiPasDeDiametre(r));
                foreach (VerdictQuantite v in Enum.GetValues(typeof(VerdictQuantite)))
                {
                    textes.Add(RegardBranchementRules.NomVerdictQuantite(v));
                    textes.Add(RegardBranchementRules.ExplicationQuantite(v, r));
                }
                textes.Add(RegardBranchementRules.ExplicationMelange(
                    VerdictSeparativite.Melange, r));
            }
            textes.Add(RegardBranchementRules.LibelleSousLeMini(
                new CanalDuBranchement
                {
                    Repere = "R3", Nature = PipeType.EauxPluviales,
                    DiametreMm = 160.0, NatureLue = true
                }));

            int maxi = 0;
            foreach (string s in textes)
            {
                if (s == null) continue;
                foreach (char c in s) { if (c > maxi) maxi = c; }
            }
            Banc.Verifie("aucun caractere au-dessus de U+00FF", maxi <= 0xFF, true);
        }
    }
}
