using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>
    /// L'**unité** par laquelle un territoire compte les branchements. Huit unités
    /// distinctes pour une seule question, et deux seulement se lisent sur un plan.
    /// </summary>
    public enum UniteDuCompte
    {
        /// <summary>Le libellé ne nomme aucune des huit.</summary>
        Indeterminee,
        /// <summary>Par copropriété — T1 et T2. Notion juridique.</summary>
        Copropriete,
        /// <summary>Par immeuble — T2 et T5. Notion de bâti, pas de tracé.</summary>
        Immeuble,
        /// <summary>Par pavillon — T2 seul.</summary>
        Pavillon,
        /// <summary>Par unité foncière — T6 et T7. Notion cadastrale.</summary>
        UniteFonciere,
        /// <summary>Par bâtiment — VGP.</summary>
        Batiment,
        /// <summary>Par propriété — T10, et T9 par la division.</summary>
        Propriete,
        /// <summary>Par type d'effluent — six territoires. **Lisible au plan.**</summary>
        TypeEffluent,
        /// <summary>Par type de réseau — T4 et VGP. **Lisible au plan.**</summary>
        TypeReseau
    }

    /// <summary>
    /// La **forme** de la question : trois, et elles ne demandent pas la même chose.
    /// </summary>
    public enum FormeDeLaQuestion
    {
        /// <summary>Hors des trois formes.</summary>
        Aucune,
        /// <summary>« **Plus d'un** branchement par X ? » — onze territoires.</summary>
        Exces,
        /// <summary>« **Moins d'un** branchement par immeuble ou pavillon » — T2 seul.</summary>
        Deficit,
        /// <summary>« **Division** de propriété et absence de branchement individuel ? »
        /// — T9 et T10. Un événement dans le temps, pas un état au plan.</summary>
        Division
    }

    /// <summary>Le compte des branchements, face à ce que le territoire demande.</summary>
    public enum VerdictNombre
    {
        /// <summary>Rien d'exploitable au plan.</summary>
        NonControlable,
        /// <summary>L'unité du territoire n'est pas au plan : le compte ne se juge pas.</summary>
        UniteHorsDuPlan,
        /// <summary>Un branchement par nature présente : conforme à l'attendu.</summary>
        Conforme,
        /// <summary>Plus d'un branchement pour une même nature.</summary>
        PlusDUnParNature,
        /// <summary>Aucun branchement lu au plan.</summary>
        AucunBranchement
    }

    /// <summary>Un territoire, son article, son unité et la forme de sa question.</summary>
    public sealed class TerritoireNombre
    {
        public string Code;
        public string Article;
        /// <summary>Le titre de l'article, verbatim — coquille de VGP comprise.</summary>
        public string Titre;
        /// <summary>
        /// Les libellés de la question, verbatim. **Pluriel voulu** : T9 en porte
        /// **deux**, et les fusionner en une chaîne inventait un libellé qui n'existe pas
        /// dans la source — le banc l'a attrapé en comptant dix libellés distincts là où
        /// ce fichier en annonçait neuf.
        /// </summary>
        public ReadOnlyCollection<string> Libelles;
        public ReadOnlyCollection<UniteDuCompte> Unites;
        public ReadOnlyCollection<FormeDeLaQuestion> Formes;
    }

    /// <summary>Ce que le mode a compté sur un dessin.</summary>
    public sealed class BilanNombre
    {
        /// <summary>Boîtes de branchement recevant des EU.</summary>
        public int BranchementsEu;
        /// <summary>Boîtes de branchement recevant des EP.</summary>
        public int BranchementsEp;
        /// <summary>Boîtes dont la nature n'a pas pu être lue.</summary>
        public int NatureNonLue;
        public TerritoireNombre Territoire;
        public VerdictNombre Verdict = VerdictNombre.NonControlable;
    }

    /// <summary>
    /// **Le nombre de branchements** — `COTATION NOMbre`.
    ///
    /// Le constat `nombre_branchements`, clé canonique **Q038**. Les **treize**
    /// territoires le posent, en **neuf** libellés distincts, et le relevé donne trois
    /// résultats qu'aucun autre mode n'avait.
    ///
    /// **1. Huit unités, et deux seulement se lisent.** Copropriété, immeuble, pavillon,
    /// unité foncière, bâtiment, propriété, type d'effluent, type de réseau. Les six
    /// premières sont des notions **juridiques ou cadastrales** : un plan d'ouvrages ne
    /// porte ni le règlement de copropriété ni le découpage foncier. Les deux dernières
    /// se lisent, et bien : la nature de chaque canal est dans son calque.
    ///
    /// **2. La question n'est pas de la même forme chez tous.** Onze territoires
    /// cherchent l'**excès** (« plus d'un branchement par X ? »). **T2 est le seul à
    /// chercher aussi le défaut** — « ou moins d'un branchement par immeuble ou
    /// pavillon ». Et T9 et T10 posent une **troisième** question : la division de
    /// propriété sans branchement individuel, qui est un événement dans le temps et pas
    /// un état au plan.
    ///
    /// **3. La tension que `COTATION BPE` avait signalée se dissout.** `BPE` disait, à
    /// juste titre, que Q038 fait de « plus d'un branchement » une anomalie alors que
    /// `regles_conception.md` §7 **prescrit** deux antennes en séparatif, et qu'il ne
    /// tranchait pas. Le relevé tranche : le libellé canonique de Q038 compte **par
    /// copropriété**, et c'est celui de **T1**. Pour les huit territoires qui comptent
    /// par type d'effluent ou de réseau, deux branchements — un EU, un EP — sont
    /// exactement ce que §7 prescrit, et il n'y a **aucune** anomalie. Voir
    /// <see cref="LaTensionQ038SeDissout"/>.
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class NombreBranchementsRules
    {
        /// <summary>Les treize territoires posent le constat.</summary>
        public const int NbTerritoiresAuTotal = 13;

        /// <summary>La clé canonique.</summary>
        public const string CleCanonique = "Q038";

        /// <summary>
        /// Le titre de l'article de VGP, verbatim : « BRANCHEMENT » au **singulier**
        /// alors que le titre compte un nombre. Coquille de la source, relevée telle
        /// quelle et non corrigée — c'est un relevé.
        /// </summary>
        public const string CoquilleDeVgp = "NOMBRE DE BRANCHEMENT PAR BATIMENT";

        /// <summary>Les treize territoires, relevés dans `constat_article_index.json`.</summary>
        public static readonly ReadOnlyCollection<TerritoireNombre> Territoires =
            new ReadOnlyCollection<TerritoireNombre>(new List<TerritoireNombre>
            {
                T("T1", "ARTICLE 5",
                  "MODALITES GENERALES D'ETABLISSEMENT D'UN BRANCHEMENT",
                  new[] { "Plus d'un branchement par copropriete ?" },
                  new[] { UniteDuCompte.Copropriete },
                  new[] { FormeDeLaQuestion.Exces }),
                T("T2", "ARTICLE 22.4", "DEFINITION DES BRANCHEMENTS",
                  new[] { "Plus d'un branchement par copropriete ou moins d'un branchement"
                          + " par immeuble ou pavillon ?" },
                  new[] { UniteDuCompte.Copropriete, UniteDuCompte.Immeuble,
                          UniteDuCompte.Pavillon },
                  new[] { FormeDeLaQuestion.Exces, FormeDeLaQuestion.Deficit }),
                T("T4", "ARTICLE 15", "NOMBRE DE BRANCHEMENTS",
                  new[] { "Plus d'un branchement par type de reseau ?" },
                  new[] { UniteDuCompte.TypeReseau },
                  new[] { FormeDeLaQuestion.Exces }),
                T("T5", "ART 2.7", "NOMBRE DE BRANCHEMENTS PAR IMMEUBLE",
                  new[] { "Plus d'un branchement par immeuble ?" },
                  new[] { UniteDuCompte.Immeuble },
                  new[] { FormeDeLaQuestion.Exces }),
                T("T6", "ARTICLE 33", "OBLIGATION DE POSE D'UN BRANCHEMENT PARTICULIER",
                  new[] { "Plus d'un branchement par unite fonciere par type"
                          + " d'effluent ?" },
                  new[] { UniteDuCompte.UniteFonciere, UniteDuCompte.TypeEffluent },
                  new[] { FormeDeLaQuestion.Exces }),
                T("T7", "ARTICLE 40", "OBLIGATION DE POSE D'UN BRANCHEMENT PARTICULIER",
                  new[] { "Plus d'un branchement par unite fonciere ?" },
                  new[] { UniteDuCompte.UniteFonciere },
                  new[] { FormeDeLaQuestion.Exces }),
                T("T8", "ARTICLE 41", "OBLIGATION DE POSE D'UN BRANCHEMENT PARTICULIER",
                  new[] { "Plus d'un branchement par type d'effluent ?" },
                  new[] { UniteDuCompte.TypeEffluent },
                  new[] { FormeDeLaQuestion.Exces }),
                T("T9", "ARTICLE 38", "OBLIGATION DE POSE D'UN BRANCHEMENT PARTICULIER",
                  // T9 pose DEUX questions, et la seconde est presque celle de T10 -- presque :
                  // « Division de propriete » chez lui, « Division d'une propriete [...]
                  // par propriete » chez T10. Deux libelles distincts, pas un.
                  new[] { "Plus d'un branchement par type d'effluent ?",
                          "Division de propriete et absence de branchement"
                          + " individuel ?" },
                  new[] { UniteDuCompte.TypeEffluent, UniteDuCompte.Propriete },
                  new[] { FormeDeLaQuestion.Exces, FormeDeLaQuestion.Division }),
                T("T10", "ARTICLE 9.3",
                  "CARACTERISTIQUES TECHNIQUES DES RESEAUX PRIVATIFS",
                  new[] { "Division d'une propriete et absence de branchement"
                          + " individuel par propriete ?" },
                  new[] { UniteDuCompte.Propriete },
                  new[] { FormeDeLaQuestion.Division }),
                T("T11", "ARTICLE 22", "NOMBRE DE BRANCHEMENTS",
                  new[] { "Plus d'un branchement par type d'effluent ?" },
                  new[] { UniteDuCompte.TypeEffluent },
                  new[] { FormeDeLaQuestion.Exces }),
                T("T12", "ARTICLE 8",
                  "CARACTERISTIQUES TECHNIQUES DES RESEAUX PRIVATIFS",
                  new[] { "Plus d'un branchement par type d'effluent ?" },
                  new[] { UniteDuCompte.TypeEffluent },
                  new[] { FormeDeLaQuestion.Exces }),
                T("CPS", "ARTICLE 6",
                  "MODALITES GENERALES D'ETABLISSEMENT DU BRANCHEMENT",
                  new[] { "Plus d'un branchement par type d'effluent ?" },
                  new[] { UniteDuCompte.TypeEffluent },
                  new[] { FormeDeLaQuestion.Exces }),
                T("VGP", "ARTICLE 16", CoquilleDeVgp,
                  new[] { "Plus d'un branchement par type de reseau par batiment ?" },
                  new[] { UniteDuCompte.TypeReseau, UniteDuCompte.Batiment },
                  new[] { FormeDeLaQuestion.Exces })
            });

        private static TerritoireNombre T(string code, string article, string titre,
                                          string[] libelles, UniteDuCompte[] unites,
                                          FormeDeLaQuestion[] formes)
        {
            return new TerritoireNombre
            {
                Code = code, Article = article, Titre = titre,
                Libelles = new ReadOnlyCollection<string>(new List<string>(libelles)),
                Unites = new ReadOnlyCollection<UniteDuCompte>(
                    new List<UniteDuCompte>(unites)),
                Formes = new ReadOnlyCollection<FormeDeLaQuestion>(
                    new List<FormeDeLaQuestion>(formes))
            };
        }

        // ─────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Cette unité se lit-elle sur un plan d'ouvrages ? **Deux sur huit** : le type
        /// d'effluent et le type de réseau, qui sont tous deux la **nature** du canal, et
        /// la nature est dans le calque (`A510` EU, `A530` EP, `A550` unitaire).
        /// </summary>
        public static bool EstLisibleAuPlan(UniteDuCompte u)
        {
            return u == UniteDuCompte.TypeEffluent || u == UniteDuCompte.TypeReseau;
        }

        /// <summary>Le nom d'une unité. Null hors des neuf valeurs.</summary>
        public static string NomUnite(UniteDuCompte u)
        {
            switch (u)
            {
                case UniteDuCompte.Copropriete: return "la copropriete";
                case UniteDuCompte.Immeuble: return "l'immeuble";
                case UniteDuCompte.Pavillon: return "le pavillon";
                case UniteDuCompte.UniteFonciere: return "l'unite fonciere";
                case UniteDuCompte.Batiment: return "le batiment";
                case UniteDuCompte.Propriete: return "la propriete";
                case UniteDuCompte.TypeEffluent: return "le type d'effluent";
                case UniteDuCompte.TypeReseau: return "le type de reseau";
                case UniteDuCompte.Indeterminee: return "une unite non nommee";
                default: return null;
            }
        }

        /// <summary>Le nom d'une forme de question. Null hors des quatre valeurs.</summary>
        public static string NomForme(FormeDeLaQuestion f)
        {
            switch (f)
            {
                case FormeDeLaQuestion.Exces: return "l'EXCES (plus d'un)";
                case FormeDeLaQuestion.Deficit: return "le DEFAUT (moins d'un)";
                case FormeDeLaQuestion.Division:
                    return "la DIVISION de propriete sans branchement individuel";
                case FormeDeLaQuestion.Aucune: return "aucune des trois";
                default: return null;
            }
        }

        /// <summary>
        /// Pourquoi une unité ne se lit pas au plan. Null quand elle s'y lit.
        /// </summary>
        public static string PourquoiHorsDuPlan(UniteDuCompte u)
        {
            if (EstLisibleAuPlan(u)) return null;
            switch (u)
            {
                case UniteDuCompte.Copropriete:
                    return "LA COPROPRIETE N'EST PAS AU PLAN. C'est une personne morale et"
                         + " un reglement, pas un trait : un plan d'ouvrages ne dit pas si"
                         + " deux batiments relevent d'une meme copropriete ou de deux.";
                case UniteDuCompte.Immeuble:
                case UniteDuCompte.Batiment:
                    return "LE BATI N'EST PAS DECOUPE AU PLAN. Le gabarit porte des murs"
                         + " (A210-MURS RDC, A220-MURS SSOL) et des cloisons, mais un"
                         + " contour de mur n'est pas la limite d'un immeuble : rien ne"
                         + " dit ou l'un finit et l'autre commence.";
                case UniteDuCompte.Pavillon:
                    return "LE PAVILLON N'EST PAS UNE ENTITE DU PLAN. Comme l'immeuble, il"
                         + " se deduirait du bati, que le gabarit ne decoupe pas.";
                case UniteDuCompte.UniteFonciere:
                case UniteDuCompte.Propriete:
                    return "L'UNITE FONCIERE N'EST PAS LA PARCELLE DESSINEE. Le calque"
                         + " A002-CADASTRE existe -- COTATION MATerialisation l'a etabli --"
                         + " mais une unite fonciere est un ENSEMBLE de parcelles"
                         + " contigues d'un meme proprietaire, et le proprietaire n'est pas"
                         + " une donnee du dessin. Le fond cadastral donne des contours,"
                         + " pas des titres de propriete.";
                default:
                    return "L'UNITE N'EST PAS NOMMEE : sans elle, il n'y a rien a compter.";
            }
        }

        /// <summary>Les unités d'un territoire qui se lisent au plan.</summary>
        public static UniteDuCompte[] UnitesLisibles(TerritoireNombre t)
        {
            List<UniteDuCompte> l = new List<UniteDuCompte>();
            if (t != null)
            {
                foreach (UniteDuCompte u in t.Unites)
                {
                    if (EstLisibleAuPlan(u)) l.Add(u);
                }
            }
            return l.ToArray();
        }

        /// <summary>Les codes des territoires qui emploient cette unité.</summary>
        public static string[] QuiCompteParc(UniteDuCompte u)
        {
            List<string> l = new List<string>();
            foreach (TerritoireNombre t in Territoires)
            {
                if (t.Unites.Contains(u)) l.Add(t.Code);
            }
            return l.ToArray();
        }

        /// <summary>Les codes des territoires qui posent cette forme de question.</summary>
        public static string[] QuiPose(FormeDeLaQuestion f)
        {
            List<string> l = new List<string>();
            foreach (TerritoireNombre t in Territoires)
            {
                if (t.Formes.Contains(f)) l.Add(t.Code);
            }
            return l.ToArray();
        }

        /// <summary>
        /// Les territoires dont **au moins une** unité se lit au plan : ceux pour qui ce
        /// mode peut répondre.
        /// </summary>
        public static string[] CeuxQueLePlanPeutServir()
        {
            List<string> l = new List<string>();
            foreach (TerritoireNombre t in Territoires)
            {
                if (UnitesLisibles(t).Length > 0) l.Add(t.Code);
            }
            return l.ToArray();
        }

        /// <summary>Le territoire d'un code, ou null. La casse est ignorée.</summary>
        public static TerritoireNombre Territoire(string code)
        {
            string c = (code ?? string.Empty).Trim();
            foreach (TerritoireNombre t in Territoires)
            {
                if (string.Equals(t.Code, c, StringComparison.OrdinalIgnoreCase)) return t;
            }
            return null;
        }

        /// <summary>
        /// Le nombre de libellés distincts : **dix** pour treize territoires — et non
        /// neuf, comme ce fichier l'a d'abord écrit. L'erreur venait du modèle : T9 porte
        /// deux questions, et les fusionner en une chaîne créait un libellé inexistant
        /// tout en masquant les deux vrais. **Le banc l'a attrapé.**
        /// </summary>
        public static int CombienDeLibellesDistincts()
        {
            List<string> vus = new List<string>();
            foreach (TerritoireNombre t in Territoires)
            {
                foreach (string l in t.Libelles)
                {
                    if (!vus.Contains(l)) vus.Add(l);
                }
            }
            return vus.Count;
        }

        // ─────────────────────────────────────────────────────────────────────────────

        /// <summary>
        /// Le compte par nature, jugé pour un territoire. Un compte négatif est traité
        /// comme zéro ; aucun branchement lu rend
        /// <see cref="VerdictNombre.AucunBranchement"/>, et une unité hors du plan rend
        /// <see cref="VerdictNombre.UniteHorsDuPlan"/> — jamais un verdict de conformité.
        /// </summary>
        public static VerdictNombre Juger(TerritoireNombre t, int eu, int ep)
        {
            if (eu < 0) eu = 0;
            if (ep < 0) ep = 0;
            if (t != null && UnitesLisibles(t).Length == 0)
                return VerdictNombre.UniteHorsDuPlan;
            if (eu == 0 && ep == 0) return VerdictNombre.AucunBranchement;
            if (eu > 1 || ep > 1) return VerdictNombre.PlusDUnParNature;
            return VerdictNombre.Conforme;
        }

        /// <summary>Le nom d'un verdict. Null hors des cinq valeurs.</summary>
        public static string NomVerdict(VerdictNombre v)
        {
            switch (v)
            {
                case VerdictNombre.NonControlable: return "non controlable";
                case VerdictNombre.UniteHorsDuPlan:
                    return "UNITE HORS DU PLAN -- le compte n'est pas juge";
                case VerdictNombre.Conforme: return "un branchement par nature";
                case VerdictNombre.PlusDUnParNature:
                    return "PLUS D'UN BRANCHEMENT POUR UNE MEME NATURE";
                case VerdictNombre.AucunBranchement: return "aucun branchement lu";
                default: return null;
            }
        }

        /// <summary>
        /// La tension que `COTATION BPE` avait signalée, et ce que le relevé en fait.
        /// </summary>
        public static string LaTensionQ038SeDissout()
        {
            string[] lisibles = CeuxQueLePlanPeutServir();
            return "LA TENSION QUE COTATION BPE AVAIT SIGNALEE SE DISSOUT, ET LE RELEVE"
                 + " DIT COMMENT. BPE ecrivait que " + CleCanonique + " fait de « plus"
                 + " d'un branchement » une anomalie alors que regles_conception.md S7"
                 + " PRESCRIT deux antennes en separatif, et qu'il ne tranchait pas. Le"
                 + " libelle canonique de " + CleCanonique + " compte PAR COPROPRIETE, et"
                 + " c'est celui de T1 : sous cette unite, deux branchements sont bien une"
                 + " anomalie. Mais " + lisibles.Length
                       .ToString(CultureInfo.InvariantCulture) + " territoires -- "
                 + string.Join(", ", lisibles) + " -- comptent par type d'effluent ou de"
                 + " reseau, et sous CETTE unite deux branchements, un EU et un EP, sont"
                 + " exactement ce que S7 prescrit : il n'y a aucune anomalie. Les deux"
                 + " autorites ne se contredisaient pas, elles ne comptaient pas la meme"
                 + " chose. L'unite est donc la premiere donnee a etablir, et elle n'est"
                 + " pas sur le plan : elle est au reglement du territoire.";
        }

        /// <summary>Trois formes de question, et T2 seul en pose deux.</summary>
        public static string TroisFormesEtUnSeulDoubleSens()
        {
            string[] exces = QuiPose(FormeDeLaQuestion.Exces);
            string[] deficit = QuiPose(FormeDeLaQuestion.Deficit);
            string[] division = QuiPose(FormeDeLaQuestion.Division);
            return "TROIS FORMES DE QUESTION, ET ELLES NE DEMANDENT PAS LA MEME CHOSE."
                 + " " + exces.Length.ToString(CultureInfo.InvariantCulture)
                 + " territoires cherchent l'EXCES (« plus d'un branchement par X ? »)."
                 + " " + deficit.Length.ToString(CultureInfo.InvariantCulture)
                 + " cherche aussi le DEFAUT -- " + string.Join(", ", deficit)
                 + ", le seul des treize a ecrire « ou MOINS d'un branchement par immeuble"
                 + " ou pavillon » : chez tous les autres, un branchement manquant ne"
                 + " declenche pas cette question. Et " + division.Length
                       .ToString(CultureInfo.InvariantCulture) + " -- "
                 + string.Join(" et ", division) + " -- posent une TROISIEME question, la"
                 + " division de propriete sans branchement individuel. Celle-la est un"
                 + " EVENEMENT dans le temps, pas un etat au plan : un dessin montre l'etat"
                 + " du jour, jamais qu'une parcelle a ete divisee. Elle se repond au"
                 + " dossier, pas au trace.";
        }

        /// <summary>Huit unités, deux lisibles. Texte produit.</summary>
        public static string HuitUnitesDeuxLisibles()
        {
            return "HUIT UNITES POUR UNE QUESTION, ET DEUX SEULEMENT SE LISENT."
                 + " Copropriete, immeuble, pavillon, unite fonciere, batiment, propriete,"
                 + " type d'effluent, type de reseau -- en "
                 + CombienDeLibellesDistincts().ToString(CultureInfo.InvariantCulture)
                 + " libelles distincts, T9 en portant deux a lui seul. Les six premieres sont des notions JURIDIQUES ou"
                 + " CADASTRALES : un plan d'ouvrages ne porte ni reglement de"
                 + " copropriete, ni decoupage foncier, ni titre de propriete. Les deux"
                 + " dernieres se lisent, et bien : la nature de chaque canal est dans son"
                 + " calque -- A510 pour les EU, A530 pour les EP, A550 pour l'unitaire --"
                 + " et COTATION BPE compte deja les boites par nature. C'est pourquoi ce"
                 + " passage DEMANDE le territoire avant de compter : sans lui, on ne sait"
                 + " pas si le compte obtenu repond a la question posee.";
        }

        /// <summary>Le bilan en une ligne. Jamais null.</summary>
        public static string Bilan(BilanNombre b)
        {
            if (b == null) return "aucun bilan";
            return b.BranchementsEu.ToString(CultureInfo.InvariantCulture)
                 + " branchement(s) EU - "
                 + b.BranchementsEp.ToString(CultureInfo.InvariantCulture)
                 + " EP - " + b.NatureNonLue.ToString(CultureInfo.InvariantCulture)
                 + " de nature non lue -- " + NomVerdict(b.Verdict)
                 + (b.Territoire == null ? string.Empty
                    : " (" + b.Territoire.Code + ", " + b.Territoire.Article
                      + ", par " + NomUnite(b.Territoire.Unites[0]) + ")");
        }

        /// <summary>Pourquoi ce mode ne dessine rien.</summary>
        public static string PourquoiAucunDessin()
        {
            return "CE PASSAGE NE DESSINE RIEN. Les boites qu'il compte sont deja posees,"
                 + " et COTATION BPE les cote deja. Son seul resultat propre est un"
                 + " COMPTE rapporte a l'unite du territoire, et une unite ne se dessine"
                 + " pas : six des huit ne sont meme pas des objets du plan.";
        }
    }
}
