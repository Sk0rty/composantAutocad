using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// Le banc des NEUF SYMBOLES AJOUTES A LA CHARTE.
    ///
    /// C'est le premier banc de ce code a verifier une GEOMETRIE, parce que c'est la
    /// premiere fois qu'une convention est posee sans source : les traits sont une donnee,
    /// donc ils se verifient. Il tient quatre choses : que les neuf noms sont distincts et
    /// relisibles, que chaque symbole tient dans son encombrement DECLARE, qu'il est
    /// centre sur son point d'insertion, et que deux des quatorze ont un prix.
    /// </summary>
    internal static class TestsSymbolesConstats
    {
        internal static void Tout()
        {
            LesNeuf();
            LaGeometrie();
            LaReconnaissance();
            LesConstats();
            LesPrix();
            Textes();
            Plafond();
        }

        private static void LesNeuf()
        {
            Banc.Groupe("Symboles : les neuf, et leurs noms");

            // ONZE desormais : les deux derniers ont ete reclames par les modes
            // eux-memes -- STOckage pour la cuve sans retention, EMPrise pour le
            // fourreau. Ce temoin disait neuf, et il avait raison alors.
            Banc.Verifie("quatorze annonces", SymbolesConstatsRules.NbSymboles, 14);
            Banc.Verifie("quatorze specifications", SymbolesConstatsRules.Specs.Count, 14);
            Banc.Verifie("quatorze objets enumeres",
                         SymbolesConstatsRules.LesNeuf().Length, 14);
            // L'enumeration porte les quatorze plus « Aucun ».
            Banc.Verifie("l'enumeration en porte quinze avec Aucun",
                         Enum.GetValues(typeof(ObjetDeConstat)).Length, 15);

            List<string> noms = new List<string>();
            List<string> mots = new List<string>();
            foreach (ObjetDeConstat o in SymbolesConstatsRules.LesNeuf())
            {
                SpecSymbole s = SymbolesConstatsRules.Spec(o);
                Banc.Verifie(o + " a une specification", s != null, true);
                Banc.Verifie(o + " a un nom de bloc",
                             s.NomDuBloc != null && s.NomDuBloc.Length > 0, true);
                Banc.Verifie(o + " a un mot-cle",
                             s.MotCle != null && s.MotCle.Length > 0, true);
                Banc.Verifie(o + " a un constat",
                             s.Constat != null && s.Constat.Length > 0, true);
                Banc.Verifie("le nom de " + o + " n'est pas en double",
                             noms.Contains(s.NomDuBloc), false);
                Banc.Verifie("le mot-cle de " + o + " n'est pas en double",
                             mots.Contains(s.MotCle), false);
                noms.Add(s.NomDuBloc);
                mots.Add(s.MotCle);
                // Aucun nom de bloc du gabarit n'est repris : pas de collision avec
                // « Te de visite », « Siphon de sol », « BPE »...
                Banc.Verifie(o + " ne reprend pas un nom du gabarit",
                             s.NomDuBloc == BlocsPiecesNoms.SiphonSol
                             || s.NomDuBloc == "BPE"
                             || s.NomDuBloc == "COLONNE", false);
            }

            // Les abreviations des neuf mots-cles sont distinctes deux a deux : c'est ce
            // que l'invite exige.
            List<string> abreges = new List<string>();
            foreach (string m in mots)
            {
                string a = string.Empty;
                foreach (char c in m) { if (c >= 'A' && c <= 'Z') a += c; else break; }
                Banc.Verifie("l'abreviation « " + a + " » n'est pas en double",
                             abreges.Contains(a), false);
                Banc.Verifie("et elle fait au moins trois lettres", a.Length >= 3, true);
                abreges.Add(a);
            }

            // Le calque est celui de la charte, pas un calque nouveau.
            Banc.Verifie("le calque de pose est celui des elements ponctuels",
                         SymbolesConstatsRules.Calque(),
                         CalquesArod.ElementAssainissement);
            Banc.Verifie("et il est deja dans la charte",
                         CalquesArod.Tous.Contains(SymbolesConstatsRules.Calque()), true);
            Banc.Verifie("la charte n'a donc pas gagne de calque",
                         CalquesArod.Tous.Count, 27);
        }

        private static void LaGeometrie()
        {
            Banc.Groupe("Symboles : la geometrie tient ce qu'elle declare");

            foreach (ObjetDeConstat o in SymbolesConstatsRules.LesNeuf())
            {
                SpecSymbole s = SymbolesConstatsRules.Spec(o);
                Banc.Verifie(o + " a au moins deux traits", s.Traits.Count >= 2, true);

                foreach (TraitDuSymbole t in s.Traits)
                {
                    Banc.Verifie(o + " : un trait a des coordonnees",
                                 t.Coords != null && t.Coords.Length >= 2, true);
                    foreach (double v in t.Coords)
                    {
                        Banc.Verifie(o + " : aucune coordonnee absurde",
                                     double.IsNaN(v) || double.IsInfinity(v), false);
                    }
                    if (t.Type == PrimitiveSymbole.Cercle)
                    {
                        Banc.Verifie(o + " : un cercle a un rayon positif",
                                     t.Rayon > 0, true);
                        Banc.Verifie(o + " : et deux coordonnees de centre",
                                     t.Coords.Length, 2);
                    }
                    else
                    {
                        Banc.Verifie(o + " : un trait non circulaire n'a pas de rayon",
                                     double.IsNaN(t.Rayon), true);
                        Banc.Verifie(o + " : ses coordonnees vont par paires",
                                     t.Coords.Length % 2, 0);
                    }
                    if (t.Type == PrimitiveSymbole.Segment)
                        Banc.Verifie(o + " : un segment a quatre coordonnees",
                                     t.Coords.Length, 4);
                    if (t.Type == PrimitiveSymbole.PolyligneFermee)
                        Banc.Verifie(o + " : une polyligne fermee a trois sommets au moins",
                                     t.Coords.Length >= 6, true);
                }

                // L'encombrement REEL ne depasse pas l'encombrement DECLARE. C'est le
                // temoin qui attraperait un trait sorti de son cadre.
                double[] reel = SymbolesConstatsRules.EncombrementReel(o);
                Banc.Verifie(o + " : la largeur reelle ne depasse pas la declaree",
                             reel[0] <= s.LargeurU + 1e-9, true);
                Banc.Verifie(o + " : la hauteur reelle ne depasse pas la declaree",
                             reel[1] <= s.HauteurU + 1e-9, true);
                // Et elle n'est pas ridiculement petite non plus : le declare doit
                // DECRIRE le symbole, pas le majorer de loin.
                Banc.Verifie(o + " : la largeur declaree n'est pas surdimensionnee",
                             reel[0] >= s.LargeurU * 0.5, true);

                // Tout symbole reste dans le registre dimensionnel des blocs existants.
                Banc.Verifie(o + " : la largeur est entre 0,2 et 1,2 u",
                             s.LargeurU >= 0.2 && s.LargeurU <= 1.2, true);
                Banc.Verifie(o + " : la hauteur aussi",
                             s.HauteurU >= 0.2 && s.HauteurU <= 1.2, true);
            }

            // Les deux cuves ont le MEME encombrement : c'est le meme ouvrage, et la
            // difference est ce qui MANQUE a la seconde.
            Banc.Verifie("les deux cuves ont la meme largeur",
                         SymbolesConstatsRules.Spec(
                             ObjetDeConstat.CuveSansRetention).LargeurU,
                         SymbolesConstatsRules.Spec(
                             ObjetDeConstat.CuveAvecRetention).LargeurU);
            Banc.Verifie("et la meme hauteur",
                         SymbolesConstatsRules.Spec(
                             ObjetDeConstat.CuveSansRetention).HauteurU,
                         SymbolesConstatsRules.Spec(
                             ObjetDeConstat.CuveAvecRetention).HauteurU);
            // Le fourreau est fait de deux cercles concentriques : meme centre, rayons
            // differents. C'est ce qui le distingue d'un simple regard rond.
            Banc.Verifie("le fourreau est fait de deux cercles",
                         SymbolesConstatsRules.Spec(
                             ObjetDeConstat.Fourreau).Traits.Count, 2);
            Banc.Verifie("concentriques",
                         SymbolesConstatsRules.Spec(ObjetDeConstat.Fourreau).Traits[0]
                             .Coords[0]
                         == SymbolesConstatsRules.Spec(ObjetDeConstat.Fourreau).Traits[1]
                             .Coords[0], true);
            Banc.Verifie("et de rayons differents",
                         SymbolesConstatsRules.Spec(ObjetDeConstat.Fourreau).Traits[0]
                             .Rayon
                         > SymbolesConstatsRules.Spec(ObjetDeConstat.Fourreau).Traits[1]
                             .Rayon, true);

            // Les deux extremes, nommes : le clapet est le plus petit, le bassin le plus
            // grand -- et c'est coherent avec les objets reels.
            Banc.Verifie("le plus petit est le clapet",
                         SymbolesConstatsRules.Spec(
                             ObjetDeConstat.ClapetAntiRefoulement).LargeurU, 0.25);
            Banc.Verifie("le plus grand est le bassin",
                         SymbolesConstatsRules.Spec(
                             ObjetDeConstat.BassinNatation).LargeurU, 1.2);
            // Le separateur a hydrocarbures est plus long que celui a graisses : il a un
            // compartiment de plus.
            Banc.Verifie("l'hydrocarbure est plus long que la graisse",
                         SymbolesConstatsRules.Spec(
                             ObjetDeConstat.SeparateurHydrocarbures).LargeurU
                         > SymbolesConstatsRules.Spec(
                             ObjetDeConstat.SeparateurGraisses).LargeurU, true);
            Banc.Verifie("et il porte un trait de plus",
                         SymbolesConstatsRules.Spec(
                             ObjetDeConstat.SeparateurHydrocarbures).Traits.Count
                         >= SymbolesConstatsRules.Spec(
                             ObjetDeConstat.SeparateurGraisses).Traits.Count, true);
            // La cuve porte DEUX enveloppes, parce que la question porte sur l'absence de
            // la retention.
            Banc.Verifie("la cuve a deux enveloppes",
                         SymbolesConstatsRules.Spec(
                             ObjetDeConstat.CuveAvecRetention).Traits.Count, 2);
        }

        private static void LaReconnaissance()
        {
            Banc.Groupe("Symboles : le nom se relit");

            foreach (ObjetDeConstat o in SymbolesConstatsRules.LesNeuf())
            {
                string nom = SymbolesConstatsRules.NomDuBloc(o);
                Banc.Verifie("le nom de " + o + " se relit",
                             SymbolesConstatsRules.Objet(nom), o);
                Banc.Verifie("la casse est ignoree",
                             SymbolesConstatsRules.Objet(nom.ToUpperInvariant()), o);
                Banc.Verifie("les espaces de bord aussi",
                             SymbolesConstatsRules.Objet("  " + nom + " "), o);
                Banc.Verifie("et c'est bien un symbole de constat",
                             SymbolesConstatsRules.EstSymboleDeConstat(nom), true);
                // Le mot-cle, lui aussi, fait l'aller-retour.
                Banc.Verifie("le mot-cle de " + o + " se relit",
                             SymbolesConstatsRules.ObjetDepuisMotCle(
                                 SymbolesConstatsRules.Spec(o).MotCle), o);
            }

            Banc.Verifie("un nom inconnu ne rend rien",
                         SymbolesConstatsRules.Objet("Te de visite"),
                         ObjetDeConstat.Aucun);
            Banc.Verifie("le BPE non plus",
                         SymbolesConstatsRules.Objet("BPE"), ObjetDeConstat.Aucun);
            Banc.Verifie("un nom vide non plus",
                         SymbolesConstatsRules.Objet(""), ObjetDeConstat.Aucun);
            Banc.Verifie("null non plus",
                         SymbolesConstatsRules.Objet(null), ObjetDeConstat.Aucun);
            Banc.Verifie("et EstSymboleDeConstat suit",
                         SymbolesConstatsRules.EstSymboleDeConstat("BPE"), false);
            Banc.Verifie("Aucun n'a pas de specification",
                         SymbolesConstatsRules.Spec(ObjetDeConstat.Aucun) == null, true);
            Banc.Verifie("ni de nom de bloc",
                         SymbolesConstatsRules.NomDuBloc(ObjetDeConstat.Aucun) == null,
                         true);
            Banc.Verifie("et son libelle le dit",
                         SymbolesConstatsRules.Libelle(ObjetDeConstat.Aucun),
                         "aucun objet");
        }

        private static void LesConstats()
        {
            Banc.Groupe("Symboles : ce qu'ils ouvrent");

            string[] c = SymbolesConstatsRules.ConstatsOuverts();
            // NEUF depuis les trois symboles de gestion EP : le puits d'infiltration
            // ouvre etude_sol_infiltration, la noue et le bassin ouvrent
            // gestion_ep_parcelle. (SEPT depuis le fourreau, SIX a l'origine -- et non
            // cinq : je les avais enumeres juste en dessous sans les recompter.)
            Banc.Verifie("neuf constats ouverts", c.Length, 9);
            Banc.Verifie("l'etude de sol en est",
                         Array.IndexOf(c, "etude_sol_infiltration") >= 0, true);
            Banc.Verifie("la gestion EP a la parcelle aussi",
                         Array.IndexOf(c, "gestion_ep_parcelle") >= 0, true);
            // Et elle recoit DEUX objets : la noue et le bassin.
            Banc.Verifie("la gestion EP recoit deux objets",
                         SymbolesConstatsRules.PourLeConstat(
                             "gestion_ep_parcelle").Length, 2);
            Banc.Verifie("et l'emprise privee en est maintenant",
                         Array.IndexOf(c, "reseaux_publics_emprise_privee") >= 0, true);
            Banc.Verifie("le restaurant en est",
                         Array.IndexOf(c, "restaurant_graisses") >= 0, true);
            Banc.Verifie("le parking aussi",
                         Array.IndexOf(c, "parking_hydrocarbures") >= 0, true);
            Banc.Verifie("les broyeurs aussi",
                         Array.IndexOf(c, "broyeurs") >= 0, true);
            Banc.Verifie("la piscine aussi",
                         Array.IndexOf(c, "vidange_piscine_bassin") >= 0, true);
            Banc.Verifie("le stockage aussi",
                         Array.IndexOf(c, "stockage_produits_liquides") >= 0, true);
            // Le stockage recoit DEUX objets depuis le dixieme symbole : la cuve avec
            // retention et la cuve sans.
            Banc.Verifie("le stockage recoit deux objets",
                         SymbolesConstatsRules.PourLeConstat(
                             "stockage_produits_liquides").Length, 2);
            Banc.Verifie("l'emprise privee en recoit un",
                         SymbolesConstatsRules.PourLeConstat(
                             "reseaux_publics_emprise_privee").Length, 1);
            Banc.Verifie("et le reflux aussi",
                         Array.IndexOf(c, "anti_refoulement_contrebas") >= 0, true);

            // Deux constats recoivent DEUX objets chacun, et c'est le releve qui le veut :
            // le restaurant (graisses et fecules), les broyeurs (evier et WC), le reflux
            // (clapet et relevage).
            Banc.Verifie("le restaurant recoit deux objets",
                         SymbolesConstatsRules.PourLeConstat(
                             "restaurant_graisses").Length, 2);
            Banc.Verifie("les broyeurs aussi",
                         SymbolesConstatsRules.PourLeConstat("broyeurs").Length, 2);
            Banc.Verifie("le reflux aussi",
                         SymbolesConstatsRules.PourLeConstat(
                             "anti_refoulement_contrebas").Length, 2);
            Banc.Verifie("le parking n'en recoit qu'un",
                         SymbolesConstatsRules.PourLeConstat(
                             "parking_hydrocarbures").Length, 1);
            Banc.Verifie("un constat inconnu n'en recoit aucun",
                         SymbolesConstatsRules.PourLeConstat("inconnu").Length, 0);
            // Neuf objets pour cinq constats : la somme doit retomber sur neuf.
            int somme = 0;
            foreach (string k in c) somme += SymbolesConstatsRules.PourLeConstat(k).Length;
            Banc.Verifie("et la somme fait bien neuf", somme,
                         SymbolesConstatsRules.NbSymboles);
        }

        private static void LesPrix()
        {
            Banc.Groupe("Symboles : un seul prix sur neuf");

            int avecPrix = 0;
            foreach (ObjetDeConstat o in SymbolesConstatsRules.LesNeuf())
            {
                if (!double.IsNaN(SymbolesConstatsRules.Spec(o).PrixEuro)) avecPrix++;
            }
            // DEUX depuis le fourreau. Ce temoin disait un, et c'etait exact des neuf.
            Banc.Verifie("deux objets ont un prix", avecPrix, 2);
            Banc.Verifie("le fourreau est tarife",
                         SymbolesConstatsRules.Spec(ObjetDeConstat.Fourreau).PrixEuro,
                         2.0);
            // Et son nom de bloc EST la designation du classeur : sans quoi le
            // rapprochement entre le plan et le prix se perdrait.
            Banc.Verifie("son nom est celui du classeur",
                         SymbolesConstatsRules.NomDuBloc(ObjetDeConstat.Fourreau),
                         SymbolesConstatsRules.DesignationDuFourreauAuClasseur);
            Banc.Verifie("la cuve sans retention, elle, n'a pas de prix",
                         double.IsNaN(SymbolesConstatsRules.Spec(
                             ObjetDeConstat.CuveSansRetention).PrixEuro), true);
            Banc.Verifie("et c'est le clapet",
                         SymbolesConstatsRules.Spec(
                             ObjetDeConstat.ClapetAntiRefoulement).PrixEuro, 220.0);
            Banc.Verifie("le prix est celui du classeur",
                         SymbolesConstatsRules.ClapetEuro, 220.0);
            // Et c'est le MEME que celui que COTATION SOL portait deja : une seule source.
            Banc.Verifie("et celui que SOL portait deja",
                         SiphonSolRules.ClapetAntiRetourEuro,
                         SymbolesConstatsRules.ClapetEuro);
            Banc.Verifie("le separateur a graisses n'a pas de prix",
                         double.IsNaN(SymbolesConstatsRules.Spec(
                             ObjetDeConstat.SeparateurGraisses).PrixEuro), true);
            Banc.Verifie("ni celui a hydrocarbures",
                         double.IsNaN(SymbolesConstatsRules.Spec(
                             ObjetDeConstat.SeparateurHydrocarbures).PrixEuro), true);
            Banc.Verifie("ni le poste de relevage",
                         double.IsNaN(SymbolesConstatsRules.Spec(
                             ObjetDeConstat.PosteDeRelevage).PrixEuro), true);
        }

        private static void Textes()
        {
            Banc.Groupe("Symboles : ce que les textes disent");

            string d = SymbolesConstatsRules.LaDecisionDeCharte();
            Banc.Verifie("c'est dit comme une decision",
                         d.Contains("DECISION DE CHARTE, PAS UN FAIT DU REFERENTIEL"),
                         true);
            Banc.Verifie("les quatorze blocs du gabarit sont cites",
                         d.Contains("14 blocs"), true);
            Banc.Verifie("et la decision annonce bien quatorze symboles",
                         d.Contains("CES 14 SYMBOLES"), true);
            Banc.Verifie("en nommant les trois derniers venus",
                         d.Contains("puits d'infiltration, noue, bassin de retention"),
                         true);
            Banc.Verifie("les 138 releves aussi", d.Contains("138 blocs"), true);
            Banc.Verifie("et un seul fichier est a reprendre",
                         d.Contains("un seul fichier"), true);

            string p = SymbolesConstatsRules.AucunPrixAuClasseur();
            Banc.Verifie("deux prix sur quatorze",
                         p.Contains("DEUX DES 14 OBJETS ONT UN PRIX"), true);
            Banc.Verifie("le clapet est chiffre", p.Contains("220.00 EUR"), true);
            Banc.Verifie("le fourreau aussi", p.Contains("2.00 EUR"), true);
            Banc.Verifie("et la lacune d'unite est rapprochee du grillage",
                         p.Contains("grillage avertisseur"), true);
            Banc.Verifie("tous deux sans unite renseignee",
                         p.Contains("SANS UNITE renseignee"), true);
            Banc.Verifie("les huit autres sont nommes",
                         p.Contains("Separateur graisses")
                         && p.Contains("Poste de relevage"), true);
            Banc.Verifie("et aucun prix n'est invente",
                         p.Contains("n'en invente aucun"), true);

            string c = SymbolesConstatsRules.CeQueLesSymbolesOuvrent();
            Banc.Verifie("les constats ouverts sont comptes",
                         c.Contains("OUVRENT 9 CONSTATS"), true);
            Banc.Verifie("l'activite reste hors du dessin",
                         c.Contains("ni l'activite qui l'exige"), true);
            Banc.Verifie("l'anciennete du batiment aussi",
                         c.Contains("l'anciennete du batiment"), true);
            Banc.Verifie("et l'entretien aussi", c.Contains("son entretien"), true);

            Banc.Verifie("le libelle porte l'encombrement",
                         SymbolesConstatsRules.Libelle(ObjetDeConstat.BassinNatation)
                             .Contains("1.2 x 0.6 u"), true);
        }

        private static void Plafond()
        {
            Banc.Groupe("Symboles : le plafond U+00FF");

            List<string> textes = new List<string>
            {
                SymbolesConstatsRules.LaDecisionDeCharte(),
                SymbolesConstatsRules.AucunPrixAuClasseur(),
                SymbolesConstatsRules.CeQueLesSymbolesOuvrent(),
                SymbolesConstatsRules.Calque(),
                SymbolesConstatsRules.Libelle(ObjetDeConstat.Aucun),
            };
            foreach (ObjetDeConstat o in SymbolesConstatsRules.LesNeuf())
            {
                SpecSymbole s = SymbolesConstatsRules.Spec(o);
                textes.Add(s.NomDuBloc); textes.Add(s.MotCle); textes.Add(s.Constat);
                textes.Add(SymbolesConstatsRules.Libelle(o));
            }

            int maxi = 0;
            foreach (string s in textes)
            {
                if (s == null) continue;
                foreach (char c in s) { if (c > maxi) maxi = c; }
            }
            // Les noms de BLOC sont ecrits dans le dessin : ce plafond leur vaut autant
            // qu'aux etiquettes, et c'est pourquoi ils sont sans accent -- la ou le
            // gabarit ecrit « Te de visite » avec un accent, le sien lui appartient.
            Banc.Verifie("aucun caractere au-dessus de U+00FF", maxi <= 0xFF, true);

            // Et les NOMS DE BLOC, eux, sont en ASCII pur. La prose produite emploie les
            // guillemets francais, qui sont au-dessus de U+007F et que le gabarit admet ;
            // les noms de bloc, non -- ils sont ecrits dans le dessin et tapes a la main.
            // Premiere version de ce temoin : je l'avais applique a la prose, et il
            // tombait sur ses « ». Le banc l'a attrape.
            int maxiNoms = 0;
            foreach (ObjetDeConstat o in SymbolesConstatsRules.LesNeuf())
            {
                SpecSymbole s = SymbolesConstatsRules.Spec(o);
                foreach (char c in s.NomDuBloc) { if (c > maxiNoms) maxiNoms = c; }
                foreach (char c in s.MotCle) { if (c > maxiNoms) maxiNoms = c; }
            }
            Banc.Verifie("les noms de bloc sont en ASCII pur", maxiNoms <= 0x7F, true);
        }
    }
}
