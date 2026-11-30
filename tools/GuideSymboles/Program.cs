using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using AutoCADExtensions.Modules.Assainissement;

namespace ArodGuide
{
    /// <summary>
    /// Dessine la planche des onze symboles de constat, en SVG, DEPUIS la charte.
    ///
    /// Le guide HTML ne redecrit donc aucune geometrie : il affiche celle que
    /// l'extension pose dans le dessin. Les onze vignettes partagent une MEME
    /// fenetre, pour que leurs tailles soient comparables a l'oeil -- un clapet
    /// de 0,25 unite doit avoir l'air petit a cote d'un bassin de 1,20.
    ///
    /// Le repere du dessin a son Y vers le HAUT, celui de SVG vers le BAS :
    /// toute ordonnee est donc inversee ici, et nulle part ailleurs.
    /// </summary>
    public static class Program
    {
        private const double MargeRelative = 0.08;
        private const double EpaisseurTrait = 0.013;

        private static string N(double v)
        {
            return v.ToString("0.####", CultureInfo.InvariantCulture);
        }

        private static string Html(string s)
        {
            return (s ?? string.Empty).Replace("&", "&amp;")
                .Replace("<", "&lt;").Replace(">", "&gt;");
        }


        /// <summary>
        /// La transcription d'une seance <c>COTATION SYMbole</c>, avec les textes
        /// que la charte ecrit VRAIMENT : ils sont lus ici, pas recopies. Une
        /// phrase qui change dans les regles change dans le guide.
        /// </summary>
        private static string Transcript()
        {
            ObjetDeConstat o = ObjetDeConstat.ClapetAntiRefoulement;
            SpecSymbole s = SymbolesConstatsRules.Spec(o);

            List<string> mots = new List<string>();
            foreach (ObjetDeConstat x in SymbolesConstatsRules.LesNeuf())
                mots.Add(SymbolesConstatsRules.Spec(x).MotCle);

            StringBuilder t = new StringBuilder();
            t.Append("  <!-- Transcription ENGENDREE par tools/GuideSymboles. ");
            t.Append("Ne pas editer a la main. -->\n");
            t.Append("<pre><code>Commande: <b>COTATION</b>\n");
            t.Append("Coter [Points/Canalisation/.../SYMbole/.../MISe] &lt;Points&gt;: ");
            t.Append("<b>SYMbole</b>\n");
            t.Append(Html(SymbolesConstatsRules.LaDecisionDeCharte()));
            t.Append("\nSymbole a poser [").Append(Html(string.Join("/", mots.ToArray())));
            t.Append("]: <b>CLApet</b>\n");
            t.Append(Html(SymbolesConstatsRules.Libelle(o)));
            t.Append(" -- ouvre le constat ").Append(Html(s.Constat));
            t.Append(double.IsNaN(s.PrixEuro)
                ? ", et il n&#39;a AUCUN prix au classeur."
                : ", au prix de " + s.PrixEuro.ToString("0.00",
                      CultureInfo.InvariantCulture) + " EUR.");
            t.Append("\nPoint d&#39;insertion du symbole: <b>&lt;clic&gt;</b>\n");
            t.Append("\u2713 ").Append(Html(s.NomDuBloc)).Append(" pose sur ");
            t.Append(Html(SymbolesConstatsRules.Calque())).Append(".\n");
            t.Append(Html(SymbolesConstatsRules.CeQueLesSymbolesOuvrent()));
            t.Append("\n</code></pre>\n");
            return t.ToString();
        }


        /// <summary>
        /// Le meme releve, en Markdown : le jumeau de la page HTML ne peut pas
        /// montrer les traits, mais il doit porter les memes chiffres, et les
        /// tenir de la meme source.
        /// </summary>
        private static string Tableau()
        {
            StringBuilder t = new StringBuilder();
            t.Append("<!-- Tableau ENGENDRE par tools/GuideSymboles. ");
            t.Append("Ne pas editer a la main. -->\n\n");
            t.Append("| Symbole | Mot-clé | Encombrement | Traits | Constat ouvert");
            t.Append(" | Prix au classeur |\n");
            t.Append("|---|---|---|---|---|---|\n");
            foreach (ObjetDeConstat o in SymbolesConstatsRules.LesNeuf())
            {
                SpecSymbole s = SymbolesConstatsRules.Spec(o);
                int seg = 0, cer = 0, pol = 0;
                foreach (TraitDuSymbole x in s.Traits)
                {
                    if (x.Type == PrimitiveSymbole.Segment) seg++;
                    else if (x.Type == PrimitiveSymbole.Cercle) cer++;
                    else pol++;
                }
                List<string> p = new List<string>();
                if (pol > 0) p.Add(pol + " polyl. fermee" + (pol > 1 ? "s" : ""));
                if (cer > 0) p.Add(cer + " cercle" + (cer > 1 ? "s" : ""));
                if (seg > 0) p.Add(seg + " segment" + (seg > 1 ? "s" : ""));
                t.Append("| `").Append(s.NomDuBloc).Append("` | `")
                 .Append(s.MotCle).Append("` | ").Append(N(s.LargeurU))
                 .Append(" × ").Append(N(s.HauteurU)).Append(" u | ")
                 .Append(string.Join(", ", p.ToArray())).Append(" | `")
                 .Append(s.Constat).Append("` | ")
                 .Append(double.IsNaN(s.PrixEuro)
                     ? "aucun"
                     : N(s.PrixEuro) + " EUR *(unité non renseignée)*")
                 .Append(" |\n");
            }
            return t.ToString();
        }

        public static int Main(string[] args)
        {
            if (args.Length < 1)
            {
                Console.Error.WriteLine(
                    "usage : GuideSymboles <fichier-fragment.html>");
                return 2;
            }

            // La fenetre commune : l'encombrement DECLARE le plus grand des deux
            // cotes, pris sur les onze, plus une marge.
            double demiL = 0.0, demiH = 0.0;
            foreach (SpecSymbole s in SymbolesConstatsRules.Specs)
            {
                if (s.LargeurU / 2.0 > demiL) demiL = s.LargeurU / 2.0;
                if (s.HauteurU / 2.0 > demiH) demiH = s.HauteurU / 2.0;
            }
            demiL *= 1.0 + MargeRelative;
            demiH *= 1.0 + MargeRelative;

            StringBuilder b = new StringBuilder();
            b.Append("  <!-- Planche ENGENDREE par tools/GuideSymboles ")
             .Append("depuis SymbolesConstatsRules. Ne pas editer a la main. -->\n");
            b.Append("  <div class=\"symgrid\">\n");

            int nb = 0;
            foreach (ObjetDeConstat o in SymbolesConstatsRules.LesNeuf())
            {
                SpecSymbole s = SymbolesConstatsRules.Spec(o);
                double[] reel = SymbolesConstatsRules.EncombrementReel(o);
                nb++;

                b.Append("    <figure class=\"symcard\">\n");
                b.Append("      <svg viewBox=\"")
                 .Append(N(-demiL)).Append(' ').Append(N(-demiH)).Append(' ')
                 .Append(N(2.0 * demiL)).Append(' ').Append(N(2.0 * demiH))
                 .Append("\" preserveAspectRatio=\"xMidYMid meet\" role=\"img\"")
                 .Append(" aria-label=\"Symbole ").Append(Html(s.NomDuBloc))
                 .Append("\">\n");

                // Le point d'insertion : une croix fine a l'origine. Le banc
                // verifie que les onze symboles y sont centres ; la planche le
                // MONTRE, ce qui est plus convaincant qu'une phrase.
                b.Append("        <g class=\"ins\"><line x1=\"-0.05\" y1=\"0\"")
                 .Append(" x2=\"0.05\" y2=\"0\"/><line x1=\"0\" y1=\"-0.05\"")
                 .Append(" x2=\"0\" y2=\"0.05\"/></g>\n");

                b.Append("        <g class=\"trait\" fill=\"none\"")
                 .Append(" stroke-width=\"").Append(N(EpaisseurTrait))
                 .Append("\" stroke-linecap=\"round\"")
                 .Append(" stroke-linejoin=\"round\">\n");

                foreach (TraitDuSymbole t in s.Traits)
                {
                    if (t.Type == PrimitiveSymbole.Cercle)
                    {
                        b.Append("          <circle cx=\"").Append(N(t.Coords[0]))
                         .Append("\" cy=\"").Append(N(-t.Coords[1]))
                         .Append("\" r=\"").Append(N(t.Rayon)).Append("\"/>\n");
                    }
                    else if (t.Type == PrimitiveSymbole.Segment)
                    {
                        b.Append("          <line x1=\"").Append(N(t.Coords[0]))
                         .Append("\" y1=\"").Append(N(-t.Coords[1]))
                         .Append("\" x2=\"").Append(N(t.Coords[2]))
                         .Append("\" y2=\"").Append(N(-t.Coords[3]))
                         .Append("\"/>\n");
                    }
                    else
                    {
                        b.Append("          <polygon points=\"");
                        for (int i = 0; i + 1 < t.Coords.Length; i += 2)
                        {
                            if (i > 0) b.Append(' ');
                            b.Append(N(t.Coords[i])).Append(',')
                             .Append(N(-t.Coords[i + 1]));
                        }
                        b.Append("\"/>\n");
                    }
                }

                b.Append("        </g>\n      </svg>\n");
                b.Append("      <figcaption>\n");
                b.Append("        <b>").Append(Html(s.NomDuBloc)).Append("</b>\n");
                b.Append("        <code>COTATION SYMbole ").Append(Html(s.MotCle))
                 .Append("</code>\n");
                b.Append("        <span>").Append(N(s.LargeurU)).Append(" &#215; ")
                 .Append(N(s.HauteurU)).Append(" u");
                if (reel != null)
                {
                    b.Append(" <i>(trace : ").Append(N(reel[0])).Append(" &#215; ")
                     .Append(N(reel[1])).Append(")</i>");
                }
                b.Append("</span>\n");
                b.Append("        <span class=\"constat\">")
                 .Append(Html(s.Constat)).Append("</span>\n");
                b.Append("        <span class=\"prix\">");
                if (double.IsNaN(s.PrixEuro))
                    b.Append("aucun prix au classeur");
                else
                    b.Append(N(s.PrixEuro))
                     .Append(" EUR <i>(unite non renseignee)</i>");
                b.Append("</span>\n");
                b.Append("      </figcaption>\n    </figure>\n");
            }

            b.Append("  </div>\n");

            if (nb != SymbolesConstatsRules.NbSymboles)
            {
                Console.Error.WriteLine("ANOMALIE : " + nb + " vignettes pour "
                    + SymbolesConstatsRules.NbSymboles + " symboles declares.");
                return 1;
            }

            File.WriteAllText(args[0], b.ToString(), new UTF8Encoding(false));
            Console.WriteLine(nb + " vignettes engendrees dans " + args[0]
                + " (calque de pose : " + SymbolesConstatsRules.Calque() + ").");

            if (args.Length > 1)
            {
                File.WriteAllText(args[1], Transcript(), new UTF8Encoding(false));
                Console.WriteLine("transcription engendree dans " + args[1] + ".");
            }

            if (args.Length > 2)
            {
                File.WriteAllText(args[2], Tableau(), new UTF8Encoding(false));
                Console.WriteLine("tableau Markdown engendre dans " + args[2] + ".");
            }
            return 0;
        }
    }
}
