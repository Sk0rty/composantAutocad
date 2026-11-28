using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules;

namespace ArodTests
{
    /// <summary>
    /// Lignes de guidage : directions candidates, accrochage angulaire, alignements X / Y,
    /// prolongements, et la combinaison direction x alignement.
    ///
    /// Port de `arod-wall-aids.js`, lui-meme port de `WallDrawingAids.cs`. Les attendus
    /// sont calcules a la main sur des figures simples — un carre de 10, une face
    /// horizontale, un point cle isole — et non releves sur la sortie du code.
    /// </summary>
    internal static class TestsGuides
    {
        private const double Deg = Math.PI / 180.0;

        internal static void Tout()
        {
            Angles();
            Tolerances();
            Dedupe();
            Accrochage();
            DirectionSeule();
            AlignementsXY();
            Prolongements();
            Priorites();
            DirectionCroiseeAlignement();
            RecolteFaces();
            TraceEnCours();
            Libelles();
        }

        private static void TraceEnCours()
        {
            Banc.Groupe("GuidesRules.Augmenter — s'aligner sur son PROPRE trace");

            Aides vide = new GuidesRules.Recolte().Terminer();

            // Trace en cours : trois points cliques d'un rectangle, (0,0) -> (10,0) -> (10,6).
            // Deux faces terminees, donc quatre points cles, et une direction nouvelle :
            // aucune, puisque 0 et 90 deg sont deja semees.
            double[] trace = { 0, 0, 10, 0, 10, 6 };
            double[] bul = { 0, 0 };
            Aides a = GuidesRules.Augmenter(vide, trace, bul);

            Banc.Verifie("deux faces terminees", a.NbSegments, 2);
            Banc.Verifie("quatre points cles", a.NbPoints, 4);
            Banc.Verifie("aucune direction nouvelle", a.Directions.Length, 4);

            // Le PREMIER point est un point cle : on peut refermer dessus. C'est le geste
            // le plus courant du trace de murs.
            Banc.Verifie("le 1er point est un point cle (x)", a.PointsCles[0], 0.0);
            Banc.Verifie("le 1er point est un point cle (y)", a.PointsCles[1], 0.0);

            // Le DERNIER point pose n'en est pas un — il n'est le debut d'aucune face
            // terminee. Sinon le curseur resterait colle a lui.
            bool dernierPresent = false;
            for (int i = 0; i + 1 < a.PointsCles.Length; i += 2)
                if (Math.Abs(a.PointsCles[i] - 10) < 1e-12 && Math.Abs(a.PointsCles[i + 1] - 6) < 1e-12)
                    dernierPresent = true;
            Banc.Verifie("le dernier point pose n'est pas un point cle", dernierPresent, false);

            // Le geste complet : depuis (10,6), viser approximativement (0.03, 6.02) pour
            // refermer. La direction accroche l'horizontale (ecart 0.19 deg), ce qui
            // reprojette en y = 6 ; puis l'alignement X sur le premier point ramene x a 0.
            // Le point tombe donc PILE au-dessus du depart.
            Ajustement r = GuidesRules.Appliquer(true, 10, 6, 0.03, 6.02, a, 0.1, false, 2);
            Banc.Verifie("refermeture : x sur le 1er point", r.X, 0.0);
            Banc.Verifie("refermeture : y sur l'horizontale", r.Y, 6.0);
            Banc.Verifie("refermeture : direction + alignement", r.Guides.Count, 2);

            // Un arc du trace en cours n'apporte ni direction ni prolongement.
            Aides avecArc = GuidesRules.Augmenter(vide, trace, new double[] { 0, 0.4 });
            Banc.Verifie("l'arc est saute : une seule face", avecArc.NbSegments, 1);

            // Les aides recoltees sont CONSERVEES, et le drapeau de troncature avec.
            Aides recolte = new Aides
            {
                Directions = GuidesRules.DedupeDirections(new double[] { 30 * Deg }),
                PointsCles = new double[] { 99, 99 },
                Segments = new double[] { 50, 50, 60, 50 },
                Tronque = true
            };
            Aides fus = GuidesRules.Augmenter(recolte, trace, bul);
            Banc.Verifie("fusion : segments cumules", fus.NbSegments, 3);
            Banc.Verifie("fusion : points cumules", fus.NbPoints, 5);
            Banc.Verifie("fusion : la direction a 30 deg survit", fus.Directions.Length, 5);
            Banc.Verifie("fusion : troncature conservee", fus.Tronque, true);

            // Sans trace en cours, Augmenter ne fait que recopier.
            Aides seul = GuidesRules.Augmenter(recolte, new double[] { 1, 1 }, null);
            Banc.Verifie("un seul point clique : rien d'ajoute", seul.NbSegments, 1);
            Banc.Verifie("trace null : rien d'ajoute",
                GuidesRules.Augmenter(recolte, null, null).NbSegments, 1);
            Banc.Verifie("tout null -> les semees seules",
                GuidesRules.Augmenter(null, null, null).Directions.Length, 4);
        }

        private static void Angles()
        {
            Banc.Groupe("GuidesRules — directions non orientees");

            // Une direction est modulo 180 deg : une face parcourue dans un sens ou dans
            // l'autre donne la MEME candidate.
            Banc.Verifie("0 reste 0", GuidesRules.NormDir(0), 0.0);
            Banc.Verifie("180 deg -> 0", GuidesRules.NormDir(Math.PI), 0.0);
            Banc.Verifie("270 deg -> 90 deg", GuidesRules.NormDir(270 * Deg), 90 * Deg);
            Banc.Verifie("-45 deg -> 135 deg", GuidesRules.NormDir(-45 * Deg), 135 * Deg);

            Banc.Verifie("0 et 180 deg : ecart nul", GuidesRules.EcartDir(0, Math.PI), 0.0);
            Banc.Verifie("0 et 90 deg : ecart maximal", GuidesRules.EcartDir(0, 90 * Deg), 90 * Deg);
            // 10 deg et 170 deg sont a 20 deg l'un de l'autre, pas a 160.
            Banc.Verifie("10 et 170 deg -> 20 deg",
                GuidesRules.EcartDir(10 * Deg, 170 * Deg), 20 * Deg);
        }

        private static void Tolerances()
        {
            Banc.Groupe("GuidesRules.Tolerance — 1 % de la hauteur de vue");

            // La tolerance suit le ZOOM : une aide doit rester a distance constante a
            // l'ecran, sinon elle est inutilisable en zoom arriere et insaisissable en
            // zoom avant.
            Banc.Verifie("vue de 100 -> 1", GuidesRules.Tolerance(100), 1.0);
            Banc.Verifie("vue de 2.5 -> 0.025", GuidesRules.Tolerance(2.5), 0.025);
            Banc.Verifie("vue nulle -> 0 (aides desactivees)", GuidesRules.Tolerance(0), 0.0);
            Banc.Verifie("vue negative -> 0", GuidesRules.Tolerance(-5), 0.0);
        }

        private static void Dedupe()
        {
            Banc.Groupe("GuidesRules.DedupeDirections");

            // Dessin vide : les quatre directions semees, et elles suffisent a tracer
            // droit et en diagonale.
            double[] vide = GuidesRules.DedupeDirections(null);
            Banc.Verifie("dessin vide : quatre semees", vide.Length, 4);
            Banc.Verifie("semee 0", vide[0], 0.0);
            Banc.Verifie("semee 45 deg", vide[1], 45 * Deg);
            Banc.Verifie("semee 90 deg", vide[2], 90 * Deg);
            Banc.Verifie("semee 135 deg", vide[3], 135 * Deg);

            // A moins de 0.5 deg d'une semee : absorbee. Sans ce dedoublonnage, un plan
            // fourni proposerait des dizaines de directions a 0.1 deg l'une de l'autre et
            // l'accrochage deviendrait un tirage au sort.
            Banc.Verifie("0.2 deg absorbee par 0",
                GuidesRules.DedupeDirections(new double[] { 0.2 * Deg }).Length, 4);
            Banc.Verifie("90.3 deg absorbee par 90",
                GuidesRules.DedupeDirections(new double[] { 90.3 * Deg }).Length, 4);
            // 179.8 deg vaut -0.2 deg : c'est encore l'horizontale.
            Banc.Verifie("179.8 deg absorbee par 0",
                GuidesRules.DedupeDirections(new double[] { 179.8 * Deg }).Length, 4);

            // Au-dela du seuil : conservee, et inseree dans l'ordre.
            double[] cinq = GuidesRules.DedupeDirections(new double[] { 0.6 * Deg });
            Banc.Verifie("0.6 deg conservee", cinq.Length, 5);
            Banc.Verifie("0.6 deg inseree en 2e", cinq[1], 0.6 * Deg);

            // Deux faces presque paralleles ne donnent qu'une candidate.
            Banc.Verifie("30 et 30.2 deg -> une seule",
                GuidesRules.DedupeDirections(new double[] { 30 * Deg, 30.2 * Deg }).Length, 5);
            Banc.Verifie("30 et 31 deg -> deux",
                GuidesRules.DedupeDirections(new double[] { 30 * Deg, 31 * Deg }).Length, 6);
        }

        private static void Accrochage()
        {
            Banc.Groupe("GuidesRules.AccrocheDirection");

            double[] dirs = GuidesRules.DedupeDirections(null);
            double px, py, angle, dir;

            // Vise 0.57 deg au-dessus de l'horizontale : dans les 2 deg, donc accroche.
            // La distance est CONSERVEE — on corrige l'angle, jamais la longueur, parce
            // que l'utilisateur vise d'abord une longueur a l'ecran.
            bool ok = GuidesRules.AccrocheDirection(0, 0, 10, 0.1, dirs, GuidesRules.AngleDeg,
                                                    out px, out py, out angle, out dir);
            Banc.Verifie("0.57 deg accroche", ok, true);
            Banc.Verifie("  -> y remis a zero", py, 0.0);
            Banc.Verifie("  -> distance conservee", px, Math.Sqrt(10 * 10 + 0.1 * 0.1));
            Banc.Verifie("  -> direction 0", dir, 0.0);
            Banc.Verifie("  -> angle 0", angle, 0.0);

            // 5.7 deg : trop loin de 0 comme de 45, rien n'accroche.
            Banc.Verifie("5.7 deg n'accroche pas",
                GuidesRules.AccrocheDirection(0, 0, 10, 1, dirs, GuidesRules.AngleDeg,
                                              out px, out py, out angle, out dir), false);

            // Vers l'ARRIERE : la candidate 0 n'est pas orientee, elle doit se retourner
            // vers la cible. L'oublier renverrait le point du mauvais cote de l'ancre.
            ok = GuidesRules.AccrocheDirection(0, 0, -10, -0.1, dirs, GuidesRules.AngleDeg,
                                               out px, out py, out angle, out dir);
            Banc.Verifie("vers l'arriere : accroche", ok, true);
            Banc.Verifie("  -> x negatif", px, -Math.Sqrt(10 * 10 + 0.1 * 0.1));
            Banc.Verifie("  -> y remis a zero", py, 0.0);
            // -PI et non +PI : nier uy = 0.0 donne -0.0, et atan2(-0.0, -1) vaut -PI.
            // C'est aussi ce que rend l'app ; les deux valeurs designent le meme rayon, et
            // seul `Libelle` les ramene en degres positifs pour l'affichage.
            Banc.Verifie("  -> angle 180 deg (signe negatif)", angle, -Math.PI);
            Banc.Verifie("  -> et il designe bien la gauche", Math.Cos(angle), -1.0);

            // Une diagonale pile a 45 deg.
            ok = GuidesRules.AccrocheDirection(0, 0, 5, 5, dirs, GuidesRules.AngleDeg,
                                               out px, out py, out angle, out dir);
            Banc.Verifie("45 deg : accroche", ok, true);
            Banc.Verifie("  -> point inchange en x", px, 5.0);
            Banc.Verifie("  -> point inchange en y", py, 5.0);

            // Refus : rien a accrocher.
            Banc.Verifie("distance nulle -> faux",
                GuidesRules.AccrocheDirection(3, 3, 3, 3, dirs, 2, out px, out py, out angle, out dir), false);
            Banc.Verifie("aucune candidate -> faux",
                GuidesRules.AccrocheDirection(0, 0, 10, 0, new double[0], 2,
                                              out px, out py, out angle, out dir), false);
        }

        private static void DirectionSeule()
        {
            Banc.Groupe("GuidesRules.Appliquer — direction seule");

            Aides a = new GuidesRules.Recolte().Terminer();   // aucune face : que les semees

            Ajustement r = GuidesRules.Appliquer(true, 0, 0, 10, 0.1, a, 0, false, GuidesRules.AngleDeg);
            Banc.Verifie("accroche a l'horizontale : y", r.Y, 0.0);
            Banc.Verifie("  -> direction signalee", r.DirectionAccrochee, true);
            Banc.Verifie("  -> une ligne de guidage", r.Guides.Count, 1);
            Banc.Verifie("  -> et c'est une direction", r.Guides[0].Type, TypeGuide.Direction);
            Banc.Verifie("  -> partant de l'ancre", r.Guides[0].Ax, 0.0);
            Banc.Verifie("  -> le point a bouge", r.Change, true);

            // PREMIER point du trace : pas d'ancre, donc pas de direction a accrocher.
            Ajustement p = GuidesRules.Appliquer(false, 0, 0, 10, 0.1, a, 0, false, GuidesRules.AngleDeg);
            Banc.Verifie("sans ancre : point brut en y", p.Y, 0.1);
            Banc.Verifie("sans ancre : rien n'a bouge", p.Change, false);

            // Mode ARC : la tangente impose deja la direction, l'accrocher se battrait
            // avec elle.
            Ajustement arc = GuidesRules.Appliquer(true, 0, 0, 10, 0.1, a, 0, true, GuidesRules.AngleDeg);
            Banc.Verifie("mode arc : point brut en y", arc.Y, 0.1);
            Banc.Verifie("mode arc : aucune direction", arc.DirectionAccrochee, false);
        }

        private static void AlignementsXY()
        {
            Banc.Groupe("GuidesRules.Appliquer — alignements X et Y");

            // Un seul point cle, en (5, 7).
            Aides a = new Aides
            {
                Directions = GuidesRules.DedupeDirections(null),
                PointsCles = new double[] { 5, 7 },
                Segments = new double[0]
            };

            // Curseur a 2 cm en diagonale du point cle, tolerance 5 cm : X ET Y jouent,
            // donc le point tombe pile sur le coin. C'est l'alignement le plus utile —
            // retrouver un angle de mur sans le viser.
            Ajustement coin = GuidesRules.Appliquer(false, 0, 0, 5.02, 6.98, a, 0.05, false, 2);
            Banc.Verifie("coin : x aligne", coin.X, 5.0);
            Banc.Verifie("coin : y aligne", coin.Y, 7.0);
            Banc.Verifie("coin : deux alignements", coin.Alignements.Count, 2);
            Banc.Verifie("coin : X d'abord", coin.Alignements[0], TypeGuide.AlignementX);
            Banc.Verifie("coin : puis Y", coin.Alignements[1], TypeGuide.AlignementY);
            Banc.Verifie("coin : deux lignes de guidage", coin.Guides.Count, 2);
            Banc.Verifie("coin : la ligne part du point cle", coin.Guides[0].Ax, 5.0);

            // Loin en Y : seul X joue, et Y reste le point brut.
            Ajustement x = GuidesRules.Appliquer(false, 0, 0, 5.02, 10, a, 0.05, false, 2);
            Banc.Verifie("X seul : x aligne", x.X, 5.0);
            Banc.Verifie("X seul : y intact", x.Y, 10.0);
            Banc.Verifie("X seul : un alignement", x.Alignements.Count, 1);

            // Hors tolerance : rien.
            Ajustement rien = GuidesRules.Appliquer(false, 0, 0, 5.2, 10, a, 0.05, false, 2);
            Banc.Verifie("hors tolerance : x intact", rien.X, 5.2);
            Banc.Verifie("hors tolerance : rien n'a bouge", rien.Change, false);

            // Tolerance nulle (vue inexploitable) : les alignements sont neutralises.
            Ajustement tol0 = GuidesRules.Appliquer(false, 0, 0, 5.02, 6.98, a, 0, false, 2);
            Banc.Verifie("tolerance nulle : x intact", tol0.X, 5.02);
        }

        private static void Prolongements()
        {
            Banc.Groupe("GuidesRules.Appliquer — prolongement d'une face");

            // Une face horizontale de (0,0) a (10,0), aucun point cle.
            Aides a = new Aides
            {
                Directions = GuidesRules.DedupeDirections(null),
                PointsCles = new double[0],
                Segments = new double[] { 0, 0, 10, 0 }
            };

            // AU-DELA du bout : c'est un prolongement, le point se recale sur la droite
            // support.
            Ajustement pro = GuidesRules.Appliquer(false, 0, 0, 15, 0.02, a, 0.05, false, 2);
            Banc.Verifie("au-dela du bout : y recale", pro.Y, 0.0);
            Banc.Verifie("au-dela du bout : x conserve", pro.X, 15.0);
            Banc.Verifie("au-dela du bout : prolongement", pro.Alignements[0], TypeGuide.Prolongement);
            // La ligne part de l'EXTREMITE prolongee, pas du debut du segment : c'est ce
            // qui la rend lisible a l'ecran.
            Banc.Verifie("la ligne part du bout prolonge", pro.Guides[0].Ax, 10.0);

            // De l'autre cote, avant le debut.
            Ajustement av = GuidesRules.Appliquer(false, 0, 0, -3, 0.02, a, 0.05, false, 2);
            Banc.Verifie("avant le debut : y recale", av.Y, 0.0);
            Banc.Verifie("avant le debut : la ligne part du debut", av.Guides[0].Ax, 0.0);

            // EN FACE du segment : ce n'est pas un prolongement. Sinon toute face longue
            // collerait le curseur a sa droite support sur toute sa longueur.
            Ajustement face = GuidesRules.Appliquer(false, 0, 0, 5, 0.02, a, 0.05, false, 2);
            Banc.Verifie("en face : pas de prolongement", face.Change, false);
            Banc.Verifie("en face : y intact", face.Y, 0.02);

            // Trop loin de la droite support.
            Ajustement loin = GuidesRules.Appliquer(false, 0, 0, 15, 0.5, a, 0.05, false, 2);
            Banc.Verifie("trop loin : rien", loin.Change, false);
        }

        private static void Priorites()
        {
            Banc.Groupe("GuidesRules.Appliquer — le prolongement passe EN DERNIER");

            // Une face horizontale a prolonger, ET un point cle qui donne un X a 1 cm.
            // Les deux sont dans la tolerance ; c'est X qui doit gagner, le prolongement
            // n'etant utilise qu'a defaut de X et de Y.
            Aides a = new Aides
            {
                Directions = GuidesRules.DedupeDirections(null),
                PointsCles = new double[] { 15.01, 50 },
                Segments = new double[] { 0, 0, 10, 0 }
            };

            Ajustement r = GuidesRules.Appliquer(false, 0, 0, 15, 0.02, a, 0.05, false, 2);
            Banc.Verifie("X gagne : x aligne", r.X, 15.01);
            Banc.Verifie("X gagne : y reste brut", r.Y, 0.02);
            Banc.Verifie("X gagne : un seul alignement", r.Alignements.Count, 1);
            Banc.Verifie("X gagne : et c'est X", r.Alignements[0], TypeGuide.AlignementX);
        }

        private static void DirectionCroiseeAlignement()
        {
            Banc.Groupe("GuidesRules.Appliquer — direction CROISEE avec un alignement");

            // Le cas le plus utile de tous : partir d'un point en suivant l'horizontale
            // ET s'arreter pile sous un point cle existant. Le point devient
            // l'INTERSECTION du rayon et de la ligne d'alignement.
            Aides a = new Aides
            {
                Directions = GuidesRules.DedupeDirections(null),
                PointsCles = new double[] { 8, 99 },
                Segments = new double[0]
            };

            // Ancre (0,0), curseur a (10 ; 0.05) : la direction accroche l'horizontale et
            // reprojette en (10.000125 ; 0). Le point cle est en X = 8, a 2.0 du point
            // reprojete : dans une tolerance de 2.5. Le rayon y = 0 coupe la verticale
            // X = 8 en (8, 0), a 2.0 du point reprojete, donc bien en deca de 3 x 2.5.
            Ajustement r = GuidesRules.Appliquer(true, 0, 0, 10, 0.05, a, 2.5, false, 2);
            Banc.Verifie("intersection : x sur l'alignement", r.X, 8.0);
            Banc.Verifie("intersection : y sur la direction", r.Y, 0.0);
            Banc.Verifie("intersection : direction accrochee", r.DirectionAccrochee, true);
            Banc.Verifie("intersection : un alignement", r.Alignements.Count, 1);
            Banc.Verifie("intersection : deux lignes de guidage", r.Guides.Count, 2);
            Banc.Verifie("  -> la direction depuis l'ancre", r.Guides[0].Type, TypeGuide.Direction);
            Banc.Verifie("  -> l'alignement depuis le point cle", r.Guides[1].Ax, 8.0);

            // Le garde-fou des 3 x tolerance. Une face QUASI PARALLELE au rayon : son
            // prolongement passe a 8 cm du point visé — dans la tolerance — mais le rayon
            // ne la coupe qu'a des milliers d'unites de la. Retenir cette intersection
            // enverrait le point a l'autre bout du plan.
            Aides rasante = new Aides
            {
                Directions = GuidesRules.DedupeDirections(null),
                PointsCles = new double[0],
                Segments = new double[] { -5, -0.08, -1, -0.0799 }
            };

            Ajustement garde = GuidesRules.Appliquer(true, 0, 0, 10, 0.1, rasante, 0.1, false, 2);
            Banc.Verifie("garde-fou : la direction seule s'applique", garde.Alignements.Count, 0);
            Banc.Verifie("garde-fou : une seule ligne", garde.Guides.Count, 1);
            Banc.Verifie("garde-fou : x reste raisonnable",
                garde.X, Math.Sqrt(10 * 10 + 0.1 * 0.1));
            Banc.Verifie("garde-fou : y sur la direction", garde.Y, 0.0);

            // La MEME figure avec une tolerance enorme : l'intersection lointaine devient
            // acceptable. C'est ce qui prouve que le prolongement etait bien trouve, et
            // que seul le garde-fou des 3 x tolerance l'avait ecarte.
            Ajustement sansGarde = GuidesRules.Appliquer(true, 0, 0, 10, 0.1, rasante, 10000, false, 2);
            Banc.Verifie("sans garde-fou : l'intersection est retenue",
                sansGarde.Alignements.Count, 1);
            Banc.Verifie("sans garde-fou : et elle est tres loin", sansGarde.X > 1000, true);
        }

        private static void RecolteFaces()
        {
            Banc.Groupe("GuidesRules.Recolte — ce qu'on tire du dessin");

            // Un carre de 10 : quatre faces, deux directions seulement (0 et 90 deg), et
            // toutes deux sont deja des semees — donc aucune candidate ajoutee.
            GuidesRules.Recolte r = new GuidesRules.Recolte();
            Banc.Verifie("face ajoutee", r.Ajoute(0, 0, 10, 0), true);
            r.Ajoute(10, 0, 10, 10);
            r.Ajoute(10, 10, 0, 10);
            r.Ajoute(0, 10, 0, 0);
            Aides a = r.Terminer();

            Banc.Verifie("carre : aucune direction nouvelle", a.Directions.Length, 4);
            Banc.Verifie("carre : quatre segments", a.NbSegments, 4);
            // Deux points cles par face : son DEBUT et son MILIEU. Pas sa fin, qui est le
            // debut de la suivante — sur un contour ferme tous les sommets sont donc
            // couverts, sans doublon.
            Banc.Verifie("carre : huit points cles", a.NbPoints, 8);
            Banc.Verifie("1er point cle = debut de la 1re face (x)", a.PointsCles[0], 0.0);
            Banc.Verifie("2e point cle = milieu de la 1re face (x)", a.PointsCles[2], 5.0);
            Banc.Verifie("2e point cle = milieu de la 1re face (y)", a.PointsCles[3], 0.0);
            Banc.Verifie("carre : non tronque", a.Tronque, false);

            // Une face oblique apporte SA direction.
            GuidesRules.Recolte o = new GuidesRules.Recolte();
            o.Ajoute(0, 0, Math.Cos(30 * Deg), Math.Sin(30 * Deg));
            Banc.Verifie("face a 30 deg : cinq candidates", o.Terminer().Directions.Length, 5);

            // Une face de longueur nulle n'a ni direction ni prolongement : refusee.
            GuidesRules.Recolte z = new GuidesRules.Recolte();
            Banc.Verifie("face de longueur nulle refusee", z.Ajoute(3, 3, 3, 3), false);
            Banc.Verifie("  -> rien recolte", z.Terminer().NbSegments, 0);

            // Plafond : au-dela, la recolte s'arrete et LE DIT. Chaque mouvement de souris
            // parcourt tout ce qui a ete recolte, donc un dessin tres fourni couterait
            // plus que le confort apporte.
            GuidesRules.Recolte p = new GuidesRules.Recolte(2);
            p.Ajoute(0, 0, 1, 0);
            p.Ajoute(0, 1, 1, 1);
            Banc.Verifie("plafond atteint", p.Plein, true);
            Banc.Verifie("face au-dela du plafond refusee", p.Ajoute(0, 2, 1, 2), false);
            Aides pa = p.Terminer();
            Banc.Verifie("plafond : deux segments gardes", pa.NbSegments, 2);
            Banc.Verifie("plafond : signale", pa.Tronque, true);
        }

        private static void Libelles()
        {
            Banc.Groupe("GuidesRules.Libelle — ce qui s'affiche en ligne de commande");

            Aides a = new Aides
            {
                Directions = GuidesRules.DedupeDirections(null),
                PointsCles = new double[] { 5, 7 },
                Segments = new double[0]
            };

            Banc.Verifie("rien accroche -> rien a dire",
                GuidesRules.Libelle(GuidesRules.Appliquer(false, 0, 0, 50, 50, a, 0.05, false, 2)), null);
            Banc.Verifie("null -> null", GuidesRules.Libelle(null), null);

            Ajustement dir = GuidesRules.Appliquer(true, 0, 0, 10, 0.1,
                new GuidesRules.Recolte().Terminer(), 0, false, 2);
            Banc.Verifie("direction horizontale", GuidesRules.Libelle(dir), "direction 0°");

            Ajustement coin = GuidesRules.Appliquer(false, 0, 0, 5.02, 6.98, a, 0.05, false, 2);
            Banc.Verifie("coin", GuidesRules.Libelle(coin), "aligné en X · aligné en Y");

            // Un angle vers l'arriere est annonce en degres positifs : « direction 180° »
            // se lit, « direction -180° » intrigue.
            Ajustement arriere = GuidesRules.Appliquer(true, 0, 0, -10, -0.1,
                new GuidesRules.Recolte().Terminer(), 0, false, 2);
            Banc.Verifie("vers l'arriere", GuidesRules.Libelle(arriere), "direction 180°");
        }
    }
}
