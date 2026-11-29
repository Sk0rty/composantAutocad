using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodTests
{
    /// <summary>
    /// Le banc du TAMPON (`COTATION TAMpon`).
    ///
    /// Le constat central est une ABSENCE : le referentiel fait du tampon l'origine de
    /// toute profondeur et dit que sa cote se lit dans l'etiquette des regards, alors
    /// qu'aucun des douze attributs connus -- trois au gabarit, neuf au LISP -- ne la
    /// porte. Le banc le prouve ATTRIBUT PAR ATTRIBUT plutot que de le croire.
    /// </summary>
    internal static class TestsTampon
    {
        internal static void Tout()
        {
            AucunAttribut();
            Cotes();
            Prix();
            Bilans();
            Textes();
            Plafond();
        }

        // ─────────────────────────────────────────────────────────────────────────

        private static void AucunAttribut()
        {
            Banc.Groupe("Tampon : aucun attribut ne porte sa cote");

            Banc.Verifie("l'etiquette du gabarit a TROIS attributs",
                         TamponRules.AttributsDuGabarit.Count, 3);
            Banc.Verifie("le bloc du LISP en a NEUF",
                         TamponRules.AttributsDuLisp.Count, 9);

            // Le coeur du constat : aucun des douze n'est un tampon, prouve un par un.
            foreach (string t in TamponRules.AttributsDuGabarit)
            {
                Banc.Verifie("« " + t + " » du gabarit n'est pas un tampon",
                             TamponRules.EstAttributDeTampon(t), false);
            }
            foreach (string t in TamponRules.AttributsDuLisp)
            {
                Banc.Verifie("« " + t + " » du LISP n'est pas un tampon",
                             TamponRules.EstAttributDeTampon(t), false);
            }

            // Et le reconnaisseur n'est pas aveugle : il verrait un tampon s'il y en
            // avait un. Large a dessein, pour que l'ajout d'un attribut soit vu.
            Banc.Verifie("« TAMPON » serait reconnu",
                         TamponRules.EstAttributDeTampon("TAMPON"), true);
            Banc.Verifie("« COTETAMPON » aussi",
                         TamponRules.EstAttributDeTampon("COTETAMPON"), true);
            Banc.Verifie("« CTAMPON » aussi",
                         TamponRules.EstAttributDeTampon("CTAMPON"), true);
            Banc.Verifie("« TAMPONREGARD » aussi",
                         TamponRules.EstAttributDeTampon("TAMPONREGARD"), true);
            Banc.Verifie("la casse est ignoree",
                         TamponRules.EstAttributDeTampon("tampon"), true);
            Banc.Verifie("les espaces aussi",
                         TamponRules.EstAttributDeTampon("  Tampon  "), true);
            Banc.Verifie("« TN » -- terrain naturel -- serait reconnu",
                         TamponRules.EstAttributDeTampon("TN"), true);
            Banc.Verifie("« CT » aussi", TamponRules.EstAttributDeTampon("CT"), true);
            // Mais pas n'importe quoi.
            Banc.Verifie("« FE » n'en est pas un",
                         TamponRules.EstAttributDeTampon("FE"), false);
            Banc.Verifie("« PROF » non plus",
                         TamponRules.EstAttributDeTampon("PROF"), false);
            Banc.Verifie("un tag vide non plus",
                         TamponRules.EstAttributDeTampon(""), false);
            Banc.Verifie("un tag null non plus",
                         TamponRules.EstAttributDeTampon(null), false);

            // Les trois attributs sont LUS dans le fichier pur, et ce sont bien ceux du
            // gabarit : RegardConfig les relit, donc aucun n'est retape. (RegardConfig
            // lui-meme n'entre pas au banc : il construit un OuvrageCarreSpec, qui est
            // un type du dialogue AutoCAD. C'est la raison d'etre de BlocsPiecesNoms.)
            Banc.Verifie("le tag du repere est celui du fichier pur",
                         TamponRules.AttributsDuGabarit[0],
                         BlocsPiecesNoms.RegardTagNom);
            Banc.Verifie("celui des dimensions aussi",
                         TamponRules.AttributsDuGabarit[1],
                         BlocsPiecesNoms.RegardTagDimension);
            Banc.Verifie("celui du fil d'eau aussi",
                         TamponRules.AttributsDuGabarit[2],
                         BlocsPiecesNoms.RegardTagFilEau);
            Banc.Verifie("et le « - » du gabarit vaut bien « - »",
                         BlocsPiecesNoms.RegardFilEauInconnu, "-");
            // Le LISP porte FE et PROF, le gabarit ne porte que le fil d'eau : c'est la
            // moitie du probleme.
            Banc.Verifie("le LISP porte FE",
                         TamponRules.AttributsDuLisp.Contains("FE"), true);
            Banc.Verifie("et PROF", TamponRules.AttributsDuLisp.Contains("PROF"), true);
            Banc.Verifie("le gabarit ne porte ni l'un ni l'autre",
                         TamponRules.AttributsDuGabarit.Contains("FE")
                         || TamponRules.AttributsDuGabarit.Contains("PROF"), false);
        }

        private static void Cotes()
        {
            Banc.Groupe("Tampon : ce que l'etiquette porte comme cote");

            Banc.Verifie("une cote ecrite est lue comme telle",
                         TamponRules.Lire("0.85", true), CoteLue.FilEauEcrit);
            // Le « - » du gabarit compte comme INCONNU, pas comme une valeur.
            Banc.Verifie("le « - » du gabarit vaut inconnu",
                         TamponRules.Lire(BlocsPiecesNoms.RegardFilEauInconnu, true),
                         CoteLue.FilEauInconnu);
            Banc.Verifie("une valeur vide aussi",
                         TamponRules.Lire("", true), CoteLue.FilEauInconnu);
            Banc.Verifie("des espaces seuls aussi",
                         TamponRules.Lire("   ", true), CoteLue.FilEauInconnu);
            Banc.Verifie("une valeur nulle aussi",
                         TamponRules.Lire(null, true), CoteLue.FilEauInconnu);
            // Sans etiquette, c'est un autre cas, et il est distingue.
            Banc.Verifie("sans etiquette, c'est un cas distinct",
                         TamponRules.Lire("0.85", false), CoteLue.SansEtiquette);
            Banc.Verifie("et il l'emporte sur la valeur",
                         TamponRules.Lire(BlocsPiecesNoms.RegardFilEauInconnu, false),
                         CoteLue.SansEtiquette);
            // Une cote a la virgule francaise est une VALEUR ECRITE : la conversion est
            // le travail de RegardCoteRules, pas de ce passage.
            Banc.Verifie("« 0,44 » est une cote ecrite",
                         TamponRules.Lire("0,44", true), CoteLue.FilEauEcrit);

            foreach (CoteLue c in Enum.GetValues(typeof(CoteLue)))
            {
                Banc.Verifie("l'etat " + c + " a un nom",
                             TamponRules.NomCote(c) != null, true);
            }

            // La virgule est deja traitee en amont : le banc le rejoue plutot que
            // d'ajouter une seconde conversion.
            double a, b;
            Banc.Verifie("RegardCoteRules lit « 25,5x25,5 » comme 25,5 et non 2550",
                         RegardCoteRules.Dimensions("25,5x25,5", out a, out b)
                         && Math.Abs(a - 25.5) < 1e-9, true);
        }

        private static void Prix()
        {
            Banc.Groupe("Tampon : deux variantes au bordereau, un seul prix");

            Banc.Verifie("deux variantes de fermeture au bordereau",
                         TamponRules.VariantesDuBordereau.Count, 2);
            Banc.Verifie("la fonte y est",
                         TamponRules.VariantesDuBordereau[0].Contains("TAMPON FONTE"),
                         true);
            Banc.Verifie("et le « a carreler » aussi",
                         TamponRules.VariantesDuBordereau[1].Contains("A CARRELER"),
                         true);

            // Le prix est DELEGUE a RegardBranchementRules : une seule declaration.
            Banc.Verifie("le tampon a sceller vaut 73,17 EUR",
                         TamponRules.TamponEuro(), 73.17);
            Banc.Verifie("et c'est bien celui du regard de branchement",
                         TamponRules.TamponEuro(),
                         RegardBranchementRules.TamponAScellerEuro);
            // Un seul prix pour deux variantes : le banc tient le compte.
            Banc.Verifie("deux variantes, un seul prix tarife",
                         TamponRules.VariantesDuBordereau.Count > 1, true);
        }

        private static void Bilans()
        {
            Banc.Groupe("Tampon : le bilan");

            BilanTampon b = new BilanTampon();
            b.Regards = 10;
            b.AvecFilEau = 7;
            b.FilEauInconnu = 2;
            b.SansEtiquette = 1;
            b.ReperesSansCote.Add("R8");

            string s = TamponRules.Bilan(b);
            Banc.Verifie("les regards sont comptes", s.Contains("10 regard(s)"), true);
            Banc.Verifie("ceux avec une cote aussi",
                         s.Contains("7 avec un fil d'eau"), true);
            Banc.Verifie("ceux au « - » aussi", s.Contains("2 au « - »"), true);
            Banc.Verifie("ceux sans etiquette aussi",
                         s.Contains("1 sans etiquette"), true);
            Banc.Verifie("la part est calculee", s.Contains("70 %"), true);
            // Et le bilan DIT le constat central, a chaque fois.
            Banc.Verifie("le bilan dit qu'aucun ne porte de cote de tampon",
                         s.Contains("AUCUN ne porte de cote de TAMPON"), true);

            Banc.Verifie("la part de 7 sur 10 fait 70 %",
                         TamponRules.PartAvecCotePct(b), 70.0);

            BilanTampon vide = new BilanTampon();
            string sv = TamponRules.Bilan(vide);
            Banc.Verifie("un bilan vide se dit quand meme",
                         sv.Contains("0 regard(s)"), true);
            Banc.Verifie("sans parler du « - »", sv.Contains("au « - »"), false);
            Banc.Verifie("ni d'etiquette manquante",
                         sv.Contains("sans etiquette"), false);
            // Aucun regard : la part est NaN, pas zero -- un zero passerait pour un
            // constat.
            Banc.Verifie("sans regard, la part est NaN et non zero",
                         double.IsNaN(TamponRules.PartAvecCotePct(vide)), true);
            Banc.Verifie("et sans part, aucun pourcentage n'est ecrit",
                         sv.Contains("%"), false);
            Banc.Verifie("mais le constat central est dit quand meme",
                         sv.Contains("AUCUN ne porte"), true);
            Banc.Verifie("un bilan nul ne plante pas", TamponRules.Bilan(null), null);
            Banc.Verifie("et sa part aussi",
                         double.IsNaN(TamponRules.PartAvecCotePct(null)), true);
        }

        private static void Textes()
        {
            Banc.Groupe("Tampon : ce qui est dit, et ses sources");

            string c = TamponRules.LaCoteQuiNestNullePart;
            Banc.Verifie("le tampon est dit origine du modele",
                         c.Contains("L'ORIGINE DU MODELE DE PROFONDEUR"), true);
            Banc.Verifie("la formule du S1 est citee",
                         c.Contains("PROFONDEUR MINI EN CHAQUE POINT"), true);
            Banc.Verifie("la phrase sur les etiquettes aussi",
                         c.Contains("SE LISENT DANS LES ETIQUETTES DES REGARDS"), true);
            Banc.Verifie("et sa reprise dans le SKILL",
                         c.Contains("arod-prescriptions/SKILL.md"), true);
            Banc.Verifie("les trois attributs du gabarit sont nommes",
                         c.Contains("DIMENSIONREGARD"), true);
            Banc.Verifie("les neuf du LISP aussi", c.Contains("lINT"), true);
            Banc.Verifie("le verdict est net",
                         c.Contains("NI L'UN NI L'AUTRE"), true);
            Banc.Verifie("et la methode est dite",
                         c.Contains("attribut par attribut"), true);

            string u = TamponRules.UneDonneeDeuxLimites;
            Banc.Verifie("les deux passages bornes sont nommes",
                         u.Contains("COTATION SOL") && u.Contains("COTATION CANiveau"),
                         true);
            Banc.Verifie("le critere de T2 est rappele",
                         u.Contains("NIVEAU DE LA CHAUSSEE"), true);
            Banc.Verifie("les douze territoires aussi",
                         u.Contains("douze territoires"), true);
            Banc.Verifie("la panne du caniveau aussi",
                         u.Contains("conclusions_style.md"), true);
            Banc.Verifie("la cause est nommee", u.Contains("La cause"), true);
            Banc.Verifie("et le remede est du cote du gabarit",
                         u.Contains("UN ATTRIBUT DE PLUS"), true);

            string r = TamponRules.LeReferentielDependDuChantier;
            Banc.Verifie("le referentiel est dit dependre du chantier",
                         r.Contains("DEPEND DU CHANTIER"), true);
            Banc.Verifie("FE et PROF sont dits exclusifs",
                         r.Contains("EXCLUSIFS DANS"), true);
            Banc.Verifie("le tampon est dit deux fois en cause",
                         r.Contains("deux fois en"), true);
            Banc.Verifie("et la moitie lisible est annoncee",
                         r.Contains("moitie lisible"), true);

            string t = TamponRules.TroisRegistresUnDesaccord;
            Banc.Verifie("les trois registres sont annonces",
                         t.Contains("TROIS REGISTRES"), true);
            Banc.Verifie("le non-defaut des conventions est cite",
                         t.Contains("A NE PAS COMPTER COMME ANOMALIES"), true);
            Banc.Verifie("l'absence de libelle aux treize aussi",
                         t.Contains("AUCUN libelle de tampon"), true);
            Banc.Verifie("le TC01 aussi", t.Contains("TC01 ABSENT"), true);
            Banc.Verifie("la calibration est citee",
                         t.Contains("calibration_rapports_reels.md"), true);
            Banc.Verifie("avec le fait que le reel ne le reporte pas",
                         t.Contains("le reel ne reporte PAS"), true);
            Banc.Verifie("et la decision est rendue a la maison",
                         t.Contains("appartient a la maison"), true);

            string d = TamponRules.DeuxVariantesUnSeulPrix();
            Banc.Verifie("le passage precedent est nomme",
                         d.Contains("COTATION BPE"), true);
            Banc.Verifie("le tampon hermetique agree est rappele",
                         d.Contains("TAMPON HERMETIQUE"), true);
            Banc.Verifie("les deux variantes sont dites",
                         d.Contains("A CARRELER"), true);
            Banc.Verifie("le prix est recalcule depuis la constante",
                         d.Contains("73.17") || d.Contains("73,17"), true);
            Banc.Verifie("la plaque de trottoir est nommee",
                         d.Contains("Plq trot"), true);
            Banc.Verifie("et le prix est etiquete pour ce qu'il est",
                         d.Contains("etiquete pour ce qu'il est"), true);

            string v = TamponRules.LaVirguleEstDejaTraitee;
            Banc.Verifie("l'avertissement du corpus est cite",
                         v.Contains("NE JAMAIS LIRE 25,5 COMME 2550"), true);
            Banc.Verifie("la consequence est chiffree",
                         v.Contains("44 m"), true);
            Banc.Verifie("les deux classes qui le traitent sont nommees",
                         v.Contains("RegardCoteRules") && v.Contains("RegardRules"),
                         true);
            Banc.Verifie("et la raison de ne pas en ajouter une seconde est dite",
                         v.Contains("finissent par"), true);

            string h = TamponRules.HorsControle;
            Banc.Verifie("le hors controle va jusqu'a six",
                         h.Contains("(6)"), true);
            Banc.Verifie("la classe du tampon y est",
                         h.Contains("D400"), true);
            Banc.Verifie("le renvoi au caniveau aussi",
                         h.Contains("grille de caniveau"), true);
            Banc.Verifie("et le DV03 du regard enterre",
                         h.Contains("DV03"), true);

            string n = TamponRules.PourquoiAucunDessin;
            Banc.Verifie("vingt-et-unieme passage sans dessin",
                         n.Contains("vingt-et-unieme"), true);
            Banc.Verifie("la raison est dite particuliere",
                         n.Contains("quelque chose a LIRE"), true);
            Banc.Verifie("le tampon est dit sans bloc ni calque ni attribut",
                         n.Contains("ni bloc, ni calque, ni attribut"), true);
            Banc.Verifie("et l'apport est dit etre un diagnostic",
                         n.Contains("DIAGNOSTIC"), true);
        }

        private static void Plafond()
        {
            Banc.Groupe("Tampon : le plafond U+00FF");

            List<string> textes = new List<string>
            {
                TamponRules.LaCoteQuiNestNullePart,
                TamponRules.UneDonneeDeuxLimites,
                TamponRules.LeReferentielDependDuChantier,
                TamponRules.TroisRegistresUnDesaccord,
                TamponRules.DeuxVariantesUnSeulPrix(),
                TamponRules.LaVirguleEstDejaTraitee,
                TamponRules.HorsControle,
                TamponRules.PourquoiAucunDessin,
                TamponRules.Bilan(new BilanTampon()),
            };
            foreach (CoteLue c in Enum.GetValues(typeof(CoteLue)))
                textes.Add(TamponRules.NomCote(c));
            foreach (string e in TamponRules.VariantesDuBordereau) textes.Add(e);
            foreach (string e in TamponRules.AttributsDuGabarit) textes.Add(e);
            foreach (string e in TamponRules.AttributsDuLisp) textes.Add(e);
            BilanTampon b = new BilanTampon
            {
                Regards = 10, AvecFilEau = 7, FilEauInconnu = 2, SansEtiquette = 1
            };
            textes.Add(TamponRules.Bilan(b));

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
