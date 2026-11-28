using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;
using AutoCADExtensions.Modules.Canalisations;

namespace ArodTests
{
    /// <summary>
    /// Le controle des ruptures de pente (`COTATION Rupture`).
    ///
    /// La moitie de phrase que `Direction` avait laissee : CEREMA 2014 p.15-16, « regard
    /// de visite tous les 80 m maxi (standard 50 m), regard a chaque changement de
    /// PENTE/direction ».
    ///
    /// Et ce n'etait PAS deja couvert, contrairement a ce que j'ai soutenu deux fois : une
    /// jonction qui porte un ouvrage qui n'est pas un regard de visite est correctement
    /// raccordee au sens de ReseauLecture, et rien ne la signalait.
    /// </summary>
    internal static class TestsRupturePente
    {
        internal static void Tout()
        {
            Appairage();
            LesPentes();
            Verdicts();
            Textes();
            Cles();
            Bilans();
        }

        private static BoutCanal C(string h, double xa, double ya, double xb, double yb,
                                    double pente)
        {
            return new BoutCanal
            {
                Handle = h, XAmont = xa, YAmont = ya, XAval = xb, YAval = yb, Pente = pente
            };
        }

        private static List<BoutCanal> L(params BoutCanal[] v)
        {
            return new List<BoutCanal>(v);
        }

        private static void Appairage()
        {
            Banc.Groupe("RupturePenteRules.Ruptures : l'appairage");

            // Le cas qui fonde le controle : deux canalisations bout a bout, la pente
            // change au point de jonction.
            List<Rupture> r = RupturePenteRules.Ruptures(
                L(C("1A", 0, 0, 10, 0, 2.0), C("1B", 10, 0, 20, 0, 3.0)), 0.6);
            Banc.Verifie("une rupture", r.Count, 1);
            Banc.Verifie("  l'amont", r[0].HandleAmont, "1A");
            Banc.Verifie("  l'aval", r[0].HandleAval, "1B");
            Banc.Verifie("  le point x", r[0].X, 10.0);
            Banc.Verifie("  le point y", r[0].Y, 0.0);
            Banc.Verifie("  la pente amont", r[0].PenteAmont, 2.0);
            Banc.Verifie("  la pente aval", r[0].PenteAval, 3.0);
            Banc.Verifie("  et elle est determinee", r[0].Indeterminee, false);

            // Le SENS compte. Deux AMONTS au meme point sont une bifurcation, deux AVALS
            // une confluence : ni l'un ni l'autre n'est un changement de pente le long
            // d'un parcours.
            Banc.Verifie("deux amonts au meme point : pas une rupture",
                         RupturePenteRules.Ruptures(
                             L(C("1A", 10, 0, 0, 0, 2.0), C("1B", 10, 0, 20, 0, 3.0)),
                             0.6).Count, 0);
            Banc.Verifie("deux avals au meme point : pas une rupture",
                         RupturePenteRules.Ruptures(
                             L(C("1A", 0, 0, 10, 0, 2.0), C("1B", 20, 0, 10, 0, 3.0)),
                             0.6).Count, 0);

            // La tolerance : celle du raccordement, et la borne est comprise.
            Banc.Verifie("dans la tolerance",
                         RupturePenteRules.Ruptures(
                             L(C("1A", 0, 0, 10, 0, 2.0), C("1B", 10.5, 0, 20, 0, 3.0)),
                             0.6).Count, 1);
            Banc.Verifie("au-dela de la tolerance",
                         RupturePenteRules.Ruptures(
                             L(C("1A", 0, 0, 10, 0, 2.0), C("1B", 11, 0, 20, 0, 3.0)),
                             0.6).Count, 0);
            Banc.Verifie("tolerance absurde -> celle du raccordement",
                         RupturePenteRules.Ruptures(
                             L(C("1A", 0, 0, 10, 0, 2.0), C("1B", 10.5, 0, 20, 0, 3.0)),
                             double.NaN).Count, 1);

            // Une canalisation ne se raccorde pas a elle-meme : un trace ferme n'est pas
            // une rupture de pente.
            Banc.Verifie("boucle sur soi",
                         RupturePenteRules.Ruptures(
                             L(C("1A", 0, 0, 0, 0, 2.0)), 0.6).Count, 0);

            // Une chaine de trois donne DEUX jonctions.
            r = RupturePenteRules.Ruptures(
                L(C("1A", 0, 0, 10, 0, 2.0), C("1B", 10, 0, 20, 0, 3.0),
                  C("1C", 20, 0, 30, 0, 4.0)), 0.6);
            Banc.Verifie("deux jonctions sur une chaine de trois", r.Count, 2);

            // Les cas vides.
            Banc.Verifie("liste null", RupturePenteRules.Ruptures(null, 0.6).Count, 0);
            Banc.Verifie("une seule canalisation",
                         RupturePenteRules.Ruptures(L(C("1A", 0, 0, 10, 0, 2.0)), 0.6).Count, 0);
            Banc.Verifie("entree nulle ecartee",
                         RupturePenteRules.Ruptures(
                             new List<BoutCanal> { null, C("1A", 0, 0, 10, 0, 2.0) },
                             0.6).Count, 0);
        }

        private static void LesPentes()
        {
            Banc.Groupe("RupturePenteRules.Ruptures : la comparaison des pentes");

            // Pentes egales : aucune rupture. C'est CanalisationRules.MemePente qui
            // decide, la meme qui decoupe les portions dans CANALMODIF -- deux
            // definitions de « la meme pente » finiraient par se contredire.
            Banc.Verifie("pentes egales",
                         RupturePenteRules.Ruptures(
                             L(C("1A", 0, 0, 10, 0, 2.0), C("1B", 10, 0, 20, 0, 2.0)),
                             0.6).Count, 0);
            Banc.Verifie("temoin : MemePente dit la meme chose",
                         CanalisationRules.MemePente(2.0, 2.0), true);
            Banc.Verifie("egales a 1e-9 pres",
                         RupturePenteRules.Ruptures(
                             L(C("1A", 0, 0, 10, 0, 2.0), C("1B", 10, 0, 20, 0, 2.0 + 1e-12)),
                             0.6).Count, 0);

            // Les deux absentes : rien ne change, au sens de MemePente.
            Banc.Verifie("les deux pentes absentes",
                         RupturePenteRules.Ruptures(
                             L(C("1A", 0, 0, 10, 0, double.NaN),
                               C("1B", 10, 0, 20, 0, double.NaN)), 0.6).Count, 0);
            Banc.Verifie("temoin : MemePente aussi",
                         CanalisationRules.MemePente(double.NaN, double.NaN), true);

            // UNE SEULE absente : la rupture ne peut pas etre etablie. Elle est rendue,
            // marquee indeterminee -- l'affirmer serait pire que de se taire.
            List<Rupture> r = RupturePenteRules.Ruptures(
                L(C("1A", 0, 0, 10, 0, 2.0), C("1B", 10, 0, 20, 0, double.NaN)), 0.6);
            Banc.Verifie("une pente absente : la jonction est rendue", r.Count, 1);
            Banc.Verifie("  et marquee indeterminee", r[0].Indeterminee, true);
            Banc.Verifie("  dans l'autre sens aussi",
                         RupturePenteRules.Ruptures(
                             L(C("1A", 0, 0, 10, 0, double.NaN), C("1B", 10, 0, 20, 0, 2.0)),
                             0.6)[0].Indeterminee, true);
            Banc.Verifie("l'infini compte comme absente",
                         RupturePenteRules.Ruptures(
                             L(C("1A", 0, 0, 10, 0, double.PositiveInfinity),
                               C("1B", 10, 0, 20, 0, 2.0)), 0.6)[0].Indeterminee, true);

            // Une contre-pente face a une pente descendante est bien une rupture.
            Banc.Verifie("contre-pente",
                         RupturePenteRules.Ruptures(
                             L(C("1A", 0, 0, 10, 0, 2.0), C("1B", 10, 0, 20, 0, -1.0)),
                             0.6).Count, 1);
        }

        private static void Verdicts()
        {
            Banc.Groupe("RupturePenteRules.Juger");

            Rupture nette = new Rupture
            { HandleAmont = "1A", HandleAval = "1B", PenteAmont = 2, PenteAval = 3 };

            Banc.Verifie("un regard au point",
                         RupturePenteRules.Juger(nette, true, true),
                         VerdictRupture.AvecRegard);
            Banc.Verifie("un ouvrage qui n'est pas un regard",
                         RupturePenteRules.Juger(nette, true, false),
                         VerdictRupture.OuvrageNonRegard);
            Banc.Verifie("rien au point",
                         RupturePenteRules.Juger(nette, false, false),
                         VerdictRupture.SansOuvrage);

            // L'ordre compte : une jonction dont une pente manque ne se juge pas, quel que
            // soit l'ouvrage present.
            Rupture floue = new Rupture
            { HandleAmont = "1A", HandleAval = "1B", PenteAmont = 2, Indeterminee = true };
            Banc.Verifie("indeterminee, sans ouvrage",
                         RupturePenteRules.Juger(floue, false, false),
                         VerdictRupture.PenteNonDeclaree);
            Banc.Verifie("indeterminee, avec regard : toujours pas jugeable",
                         RupturePenteRules.Juger(floue, true, true),
                         VerdictRupture.PenteNonDeclaree);
            Banc.Verifie("null", RupturePenteRules.Juger(null, true, true),
                         VerdictRupture.PenteNonDeclaree);

            // Chaque verdict a un nom ; seuls les trois non-conformes s'expliquent.
            foreach (VerdictRupture v in (VerdictRupture[])Enum.GetValues(typeof(VerdictRupture)))
            {
                Banc.Verifie("le verdict " + v + " a un nom",
                             !string.IsNullOrEmpty(RupturePenteRules.NomVerdict(v)), true);
            }

            // L'explication du cas sans ouvrage dit la CONSEQUENCE, qui est le vrai enjeu :
            // les deux canalisations sont ecartees du reseau.
            Banc.Verifie("sans ouvrage : les canalisations sont ecartees du reseau",
                         RupturePenteRules.Explication(VerdictRupture.SansOuvrage)
                             .Contains("ECARTEES"), true);
            Banc.Verifie("et FILEAU est nomme",
                         RupturePenteRules.Explication(VerdictRupture.SansOuvrage)
                             .Contains("FILEAU"), true);

            // Celle du cas « ouvrage non regard » dit POURQUOI il echappait a tout.
            Banc.Verifie("l'angle mort est nomme",
                         RupturePenteRules.Explication(VerdictRupture.OuvrageNonRegard)
                             .Contains("echappait"), true);
            Banc.Verifie("et le reseau est dit correctement raccorde",
                         RupturePenteRules.Explication(VerdictRupture.OuvrageNonRegard)
                             .Contains("correctement raccorde"), true);

            Banc.Verifie("pente non declaree renvoie a CANALMODIF",
                         RupturePenteRules.Explication(VerdictRupture.PenteNonDeclaree)
                             .Contains("CANALMODIF"), true);
            Banc.Verifie("avec regard : rien a expliquer",
                         RupturePenteRules.Explication(VerdictRupture.AvecRegard), null);

            // La confluence et la bifurcation sont annoncees comme hors controle.
            Banc.Verifie("la confluence est situee",
                         RupturePenteRules.HorsControle.Contains("CONFLUENCE"), true);
            Banc.Verifie("et renvoyee a ReseauLecture",
                         RupturePenteRules.HorsControle.Contains("non raccordee"), true);
        }

        private static void Textes()
        {
            Banc.Groupe("RupturePenteRules.Texte");

            Rupture r = new Rupture
            { HandleAmont = "1A", HandleAval = "1B", PenteAmont = 2.0, PenteAval = 3.0 };

            // Une rupture conforme ne recoit AUCUNE annotation : c'est un controle, et un
            // plan couvert de mentions « conforme » ne se lit plus.
            Banc.Verifie("avec regard -> null",
                         RupturePenteRules.Texte(r, VerdictRupture.AvecRegard, "R1"), null);

            Banc.Verifie("sans ouvrage",
                         RupturePenteRules.Texte(r, VerdictRupture.SansOuvrage, null),
                         "rupture de pente : 2.0 % puis 3.0 % · aucun regard (CEREMA 2014)");
            Banc.Verifie("un ouvrage qui n'est pas un regard",
                         RupturePenteRules.Texte(r, VerdictRupture.OuvrageNonRegard, "G1"),
                         "rupture de pente : 2.0 % puis 3.0 % · G1 n'est pas un regard"
                         + " de visite");
            Banc.Verifie("ouvrage sans nom",
                         RupturePenteRules.Texte(r, VerdictRupture.OuvrageNonRegard, ""),
                         "rupture de pente : 2.0 % puis 3.0 % · ouvrage n'est pas un"
                         + " regard de visite");

            // Les deux pentes sont ecrites DANS L'ORDRE DE L'ECOULEMENT : la cote dit dans
            // quel sens la rupture se produit.
            Banc.Verifie("l'ordre est celui de l'ecoulement",
                         RupturePenteRules.Texte(new Rupture
                         {
                             HandleAmont = "1A", HandleAval = "1B",
                             PenteAmont = 3.0, PenteAval = 2.0
                         }, VerdictRupture.SansOuvrage, null)
                             .Contains("3.0 % puis 2.0 %"), true);

            // La DONNEE a le dernier mot, pas le verdict passe : une jonction indeterminee
            // ne s'ecrit pas, meme si l'appelant a juge autrement. Sans cette garde, un
            // « ? % puis 3.0 % » serait possible.
            Banc.Verifie("indeterminee -> null quel que soit le verdict",
                         RupturePenteRules.Texte(new Rupture
                         {
                             HandleAmont = "1A", HandleAval = "1B",
                             PenteAmont = double.NaN, PenteAval = 3.0, Indeterminee = true
                         }, VerdictRupture.SansOuvrage, null), null);
            Banc.Verifie("et par son verdict propre",
                         RupturePenteRules.Texte(r, VerdictRupture.PenteNonDeclaree, null),
                         null);
            Banc.Verifie("rupture null", RupturePenteRules.Texte(
                             null, VerdictRupture.SansOuvrage, null), null);

            // Le zero n'a pas de signe -- meme garde-fou qu'ailleurs : un « -0.0 % » se
            // lit comme une contre-pente.
            Banc.Verifie("le zero n'a pas de signe",
                         RupturePenteRules.Texte(new Rupture
                         {
                             HandleAmont = "1A", HandleAval = "1B",
                             PenteAmont = -1e-12, PenteAval = 2.0
                         }, VerdictRupture.SansOuvrage, null)
                             .Contains("0.0 % puis 2.0 %"), true);

            // Le plafond U+00FF du gabarit.
            foreach (VerdictRupture v in (VerdictRupture[])Enum.GetValues(typeof(VerdictRupture)))
            {
                string t = RupturePenteRules.Texte(r, v, "G1");
                if (t == null) continue;
                int maxi = 0;
                foreach (char ch in t) if (ch > maxi) maxi = ch;
                Banc.Verifie("aucun caractere au-dela de U+00FF (" + v + ")", maxi <= 0xFF,
                             true);
            }
        }

        private static void Cles()
        {
            Banc.Groupe("RupturePenteRules.Cle");

            Banc.Verifie("les deux handles",
                         RupturePenteRules.Cle(new Rupture
                         { HandleAmont = "1A", HandleAval = "1B" }), "1A>1B");

            // L'ordre compte : sur un trace en boucle, les deux jonctions peuvent exister.
            Banc.Verifie("le sens compte",
                         RupturePenteRules.Cle(new Rupture
                         { HandleAmont = "1B", HandleAval = "1A" }), "1B>1A");

            Banc.Verifie("amont manquant -> null",
                         RupturePenteRules.Cle(new Rupture { HandleAval = "1B" }), null);
            Banc.Verifie("aval manquant -> null",
                         RupturePenteRules.Cle(new Rupture { HandleAmont = "1A" }), null);
            Banc.Verifie("null -> null", RupturePenteRules.Cle(null), null);
        }

        private static void Bilans()
        {
            Banc.Groupe("RupturePenteRules.Bilan");

            Banc.Verifie("null", RupturePenteRules.Bilan(null), null);

            // Aucune rupture relevee et aucune signalee : deux messages differents.
            Banc.Verifie("aucune rupture",
                         RupturePenteRules.Bilan(new BilanRupture()),
                         "Aucune rupture de pente : la pente ne change nulle part d'une"
                         + " canalisation a la suivante.");
            Banc.Verifie("des ruptures relevees, mais rien a signaler",
                         RupturePenteRules.Bilan(new BilanRupture { Relevees = 2 }),
                         "Rien a signaler.");

            BilanRupture b = new BilanRupture { Posees = 1, Relevees = 1 };
            Banc.Verifie("une seule", RupturePenteRules.Bilan(b), "1 rupture signalee");
            b.Posees = 3;
            Banc.Verifie("le pluriel s'accorde", RupturePenteRules.Bilan(b),
                         "3 ruptures signalees");

            b = new BilanRupture { Posees = 2, Conformes = 1, Indeterminees = 2, Relevees = 5 };
            Banc.Verifie("plusieurs comptes", RupturePenteRules.Bilan(b),
                         "2 ruptures signalees · 1 rupture avec regard"
                         + " · 2 pentes non declarees");

            Banc.Groupe("RupturePenteRules : pourquoi aucune rupture");

            Banc.Verifie("des ruptures -> rien a expliquer",
                         RupturePenteRules.Explication(2, 5, 5), null);

            // TROIS situations qui se ressemblent et ne sont pas la meme. Les confondre
            // ferait chercher longtemps.
            string a = RupturePenteRules.Explication(0, 0, 0);
            string c = RupturePenteRules.Explication(0, 4, 0);
            string d = RupturePenteRules.Explication(0, 4, 4);
            Banc.Verifie("aucune canalisation tracee", a.Contains("CANALISATION"), true);
            Banc.Verifie("aucune pente enregistree", c.Contains("CANALMODIF"), true);
            Banc.Verifie("la pente ne change pas", d.Contains("ne change nulle part"), true);
            Banc.Verifie("les trois diagnostics sont distincts",
                         a != c && c != d && a != d, true);
        }
    }
}
