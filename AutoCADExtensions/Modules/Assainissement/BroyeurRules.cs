using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;

namespace AutoCADExtensions.Modules.Assainissement
{
    /// <summary>La forme que prend la question du broyage.</summary>
    public enum FormeDuBroyage
    {
        /// <summary>Hors des deux.</summary>
        Aucune,
        /// <summary>« Présence de broyeurs d'éviers ? » — la simple présence.</summary>
        SimplePresence,
        /// <summary>
        /// « Dispositif de broyage **dans un immeuble neuf** ? » — l'interdiction est
        /// conditionnée à l'âge du bâtiment, qui n'est pas au plan.
        /// </summary>
        InterditEnNeuf
    }

    /// <summary>Ce que le plan peut dire du broyage.</summary>
    public enum VerdictBroyage
    {
        /// <summary>Aucun dispositif de broyage lu.</summary>
        AucunAuPlan,
        /// <summary>Un dispositif est là, et la simple présence suffit à la question.</summary>
        PresenceConstatee,
        /// <summary>
        /// Un dispositif est là, mais la question porte sur l'immeuble **neuf** : le
        /// plan ne porte pas l'âge du bâtiment.
        /// </summary>
        PresenceMaisAgeInconnu
    }

    /// <summary>Un territoire qui pose la question du broyage.</summary>
    public sealed class TerritoireBroyage
    {
        public string Code;
        public string Article;
        /// <summary>Le titre, verbatim — singuliers et pluriels compris.</summary>
        public string Titre;
        public string Libelle;
        public FormeDuBroyage Forme;
        /// <summary>L'objet que le titre désigne : l'évier, les WC, ou le générique.</summary>
        public ObjetDeConstat Objet;
    }

    /// <summary>Ce que le mode a compté.</summary>
    public sealed class BilanBroyage
    {
        public int BroyeursEvier;
        public int SanibroyeursWc;
        public TerritoireBroyage Territoire;
        public VerdictBroyage Verdict = VerdictBroyage.AucunAuPlan;
    }

    /// <summary>
    /// **Le dispositif de broyage** — `COTATION BROyeur`.
    ///
    /// Le constat `broyeurs` : **six** territoires sur treize, et sept ne posent pas la
    /// question. Trois résultats.
    ///
    /// **1. Un constat, deux objets.** T2, T4 et T12 écrivent « broyeurs d'éviers » —
    /// l'appareil sous l'évier. **VGP range le sien sous « TOILETTES »** : c'est le
    /// broyeur sanitaire, un autre appareil, un autre local, un autre effluent. T10 et
    /// CPS emploient le générique « dispositif de broyage », qui couvre les deux. Deux
    /// symboles ont donc été posés, pas un.
    ///
    /// **2. L'interdiction est conditionnée à l'âge du bâtiment.** Quatre des six ne
    /// l'interdisent **que** dans un immeuble **neuf** — T4 « (interdit en neuf) », T10
    /// « dans un immeuble neuf ? », CPS et VGP « interdit dans immeuble neuf ? ». T2 et
    /// T12 interrogent la simple présence. Or l'âge d'un bâtiment n'est pas une donnée du
    /// dessin : ni date, ni permis, ni millésime. Voir
    /// <see cref="LAgeDuBatimentNEstPasAuPlan"/>.
    ///
    /// **3. Cinq titres pour six territoires**, au singulier et au pluriel : « BROYEURS
    /// D'ÉVIERS », « BROYEURS D'ÉVIER », « DISPOSITIF DE BROYAGE », « DISPOSITIFS DE
    /// BROYAGE », « TOILETTES - DISPOSITIF DE BROYAGE ».
    ///
    /// Fichier PUR : aucun type AutoCAD.
    /// </summary>
    public static class BroyeurRules
    {
        /// <summary>Six territoires posent la question, sur treize.</summary>
        public const int NbQuiPosent = 6;

        /// <summary>Le total de territoires de l'index.</summary>
        public const int NbTerritoiresAuTotal = 13;

        /// <summary>Les six territoires, relevés verbatim.</summary>
        public static readonly ReadOnlyCollection<TerritoireBroyage> Territoires =
            new ReadOnlyCollection<TerritoireBroyage>(new List<TerritoireBroyage>
            {
                new TerritoireBroyage { Code = "T2", Article = "ARTICLE 43",
                    Titre = "BROYEURS D'EVIERS",
                    Libelle = "Presence de broyeurs d'eviers ?",
                    Forme = FormeDuBroyage.SimplePresence,
                    Objet = ObjetDeConstat.BroyeurEvier },
                new TerritoireBroyage { Code = "T4", Article = "ARTICLE 51",
                    Titre = "BROYEURS D'EVIER",
                    Libelle = "Presence de broyeurs d'evier (interdit en neuf) ?",
                    Forme = FormeDuBroyage.InterditEnNeuf,
                    Objet = ObjetDeConstat.BroyeurEvier },
                new TerritoireBroyage { Code = "T10", Article = "ARTICLE 48",
                    Titre = "DISPOSITIF DE BROYAGE",
                    Libelle = "Dispositif de broyage dans un immeuble neuf ?",
                    Forme = FormeDuBroyage.InterditEnNeuf,
                    Objet = ObjetDeConstat.Aucun },
                new TerritoireBroyage { Code = "T12", Article = "ARTICLE 50",
                    Titre = "DISPOSITIF DE BROYAGE",
                    Libelle = "Presence de broyeurs d'eviers ?",
                    Forme = FormeDuBroyage.SimplePresence,
                    Objet = ObjetDeConstat.BroyeurEvier },
                new TerritoireBroyage { Code = "CPS", Article = "ARTICLE 59",
                    Titre = "DISPOSITIFS DE BROYAGE",
                    Libelle = "Dispositif de broyage interdit dans immeuble neuf ?",
                    Forme = FormeDuBroyage.InterditEnNeuf,
                    Objet = ObjetDeConstat.Aucun },
                new TerritoireBroyage { Code = "VGP", Article = "ARTICLE 33",
                    Titre = "TOILETTES - DISPOSITIF DE BROYAGE",
                    Libelle = "Dispositif de broyage interdit dans immeuble neuf ?",
                    Forme = FormeDuBroyage.InterditEnNeuf,
                    Objet = ObjetDeConstat.SanibroyeurWc }
            });

        /// <summary>Le territoire d'un code, ou null. La casse est ignorée.</summary>
        public static TerritoireBroyage Territoire(string code)
        {
            string c = (code ?? string.Empty).Trim();
            foreach (TerritoireBroyage t in Territoires)
            {
                if (string.Equals(t.Code, c, StringComparison.OrdinalIgnoreCase)) return t;
            }
            return null;
        }

        /// <summary>Ce territoire pose-t-il la question ?</summary>
        public static bool Pose(string code) { return Territoire(code) != null; }

        /// <summary>Les territoires qui posent cette forme de question.</summary>
        public static string[] QuiPose(FormeDuBroyage f)
        {
            List<string> l = new List<string>();
            foreach (TerritoireBroyage t in Territoires)
            {
                if (t.Forme == f) l.Add(t.Code);
            }
            return l.ToArray();
        }

        /// <summary>Le nombre de titres distincts : **cinq** pour six territoires.</summary>
        public static int CombienDeTitresDistincts()
        {
            List<string> vus = new List<string>();
            foreach (TerritoireBroyage t in Territoires)
            {
                if (!vus.Contains(t.Titre)) vus.Add(t.Titre);
            }
            return vus.Count;
        }

        /// <summary>Les objets que les six territoires désignent nommément.</summary>
        public static ObjetDeConstat[] ObjetsNommes()
        {
            List<ObjetDeConstat> l = new List<ObjetDeConstat>();
            foreach (TerritoireBroyage t in Territoires)
            {
                if (t.Objet != ObjetDeConstat.Aucun && !l.Contains(t.Objet))
                    l.Add(t.Objet);
            }
            return l.ToArray();
        }

        /// <summary>Le nom d'une forme. Null hors des trois valeurs.</summary>
        public static string NomForme(FormeDuBroyage f)
        {
            switch (f)
            {
                case FormeDuBroyage.SimplePresence: return "la simple PRESENCE";
                case FormeDuBroyage.InterditEnNeuf:
                    return "l'interdiction en IMMEUBLE NEUF";
                case FormeDuBroyage.Aucune: return "aucune des deux";
                default: return null;
            }
        }

        /// <summary>Le nom d'un verdict. Null hors des trois valeurs.</summary>
        public static string NomVerdict(VerdictBroyage v)
        {
            switch (v)
            {
                case VerdictBroyage.AucunAuPlan:
                    return "aucun dispositif de broyage au plan";
                case VerdictBroyage.PresenceConstatee: return "PRESENCE CONSTATEE";
                case VerdictBroyage.PresenceMaisAgeInconnu:
                    return "PRESENCE CONSTATEE, mais l'age du batiment n'est pas au plan";
                default: return null;
            }
        }

        /// <summary>
        /// Le verdict. Un compte négatif est traité comme zéro. Sous une question
        /// conditionnée au neuf, la présence ne suffit **pas** : le verdict le dit.
        /// </summary>
        public static VerdictBroyage Juger(TerritoireBroyage t, int evier, int wc)
        {
            if (evier < 0) evier = 0;
            if (wc < 0) wc = 0;
            if (evier + wc == 0) return VerdictBroyage.AucunAuPlan;
            if (t != null && t.Forme == FormeDuBroyage.InterditEnNeuf)
                return VerdictBroyage.PresenceMaisAgeInconnu;
            return VerdictBroyage.PresenceConstatee;
        }

        // ─────────────────────────────────────────────────────────────────────────────

        /// <summary>Un constat, deux objets. Texte produit.</summary>
        public static string UnConstatDeuxObjets()
        {
            return "UN CONSTAT, DEUX OBJETS, ET LE RELEVE LE DIT DANS LES TITRES. T2, T4"
                 + " et T12 ecrivent « broyeurs d'eviers » -- l'appareil sous l'evier,"
                 + " qui broie des dechets alimentaires. VGP range le sien sous"
                 + " « TOILETTES - DISPOSITIF DE BROYAGE » : c'est le broyeur sanitaire,"
                 + " un autre appareil, un autre local, un autre effluent. T10 et CPS"
                 + " emploient le generique « dispositif de broyage », qui couvre les"
                 + " deux. Deux symboles ont donc ete poses, pas un -- et un plan qui ne"
                 + " porterait que le premier ne repondrait pas a la question de VGP.";
        }

        /// <summary>L'âge du bâtiment n'est pas au plan. Texte produit.</summary>
        public static string LAgeDuBatimentNEstPasAuPlan()
        {
            string[] neuf = QuiPose(FormeDuBroyage.InterditEnNeuf);
            string[] presence = QuiPose(FormeDuBroyage.SimplePresence);
            return "L'INTERDICTION EST CONDITIONNEE A L'AGE DU BATIMENT, QUI N'EST PAS AU"
                 + " PLAN. " + neuf.Length.ToString(CultureInfo.InvariantCulture)
                 + " des " + NbQuiPosent.ToString(CultureInfo.InvariantCulture)
                 + " territoires -- " + string.Join(", ", neuf) + " -- n'interdisent le"
                 + " broyage QUE dans un immeuble NEUF ; les "
                 + presence.Length.ToString(CultureInfo.InvariantCulture) + " autres -- "
                 + string.Join(" et ", presence) + " -- interrogent la simple presence."
                 + " Or un dessin ne porte ni date de construction, ni numero de permis,"
                 + " ni millesime : le gabarit n'a aucun attribut pour cela, et COTATION"
                 + " TAMpon avait deja montre que meme la cote d'un tampon n'est dans"
                 + " aucun des douze attributs connus. Sous une question conditionnee au"
                 + " neuf, ce mode constate donc la PRESENCE et s'arrete la -- il ne"
                 + " conclut pas a l'interdiction, parce que la moitie du critere lui"
                 + " manque et qu'elle est au dossier.";
        }

        /// <summary>Cinq titres pour six territoires. Texte produit.</summary>
        public static string CinqTitresPourSix()
        {
            return "CINQ TITRES POUR SIX TERRITOIRES, AU SINGULIER ET AU PLURIEL."
                 + " " + CombienDeTitresDistincts().ToString(CultureInfo.InvariantCulture)
                 + " intitules distincts : « BROYEURS D'EVIERS » chez T2, « BROYEURS"
                 + " D'EVIER » au singulier chez T4, « DISPOSITIF DE BROYAGE » chez T10 et"
                 + " T12, « DISPOSITIFS DE BROYAGE » au pluriel chez CPS, et « TOILETTES -"
                 + " DISPOSITIF DE BROYAGE » chez VGP. Seuls T10 et T12 partagent le meme,"
                 + " et ils ne posent pourtant pas la meme question -- T10 conditionne au"
                 + " neuf, T12 non. Le titre ne predit donc pas le libelle.";
        }

        /// <summary>Les sept qui ne posent pas la question.</summary>
        public static string SeptNePosentPas()
        {
            return "SEPT TERRITOIRES SUR "
                 + NbTerritoiresAuTotal.ToString(CultureInfo.InvariantCulture)
                 + " NE POSENT PAS LA QUESTION, et cela ne veut pas dire qu'ils"
                 + " autorisent le broyage. Le constat `broyeurs` ne porte que "
                 + NbQuiPosent.ToString(CultureInfo.InvariantCulture)
                 + " entrees a l'index ; T1, le modele canonique, n'en est pas -- une"
                 + " troisieme fois, apres COTATION ETUde et COTATION ANTirefoulement."
                 + " Transposer depuis T1 ferait donc manquer cette question a six"
                 + " territoires.";
        }

        /// <summary>Le bilan en une ligne. Jamais null.</summary>
        public static string Bilan(BilanBroyage b)
        {
            if (b == null) return "aucun bilan";
            return b.BroyeursEvier.ToString(CultureInfo.InvariantCulture)
                 + " broyeur(s) d'evier - "
                 + b.SanibroyeursWc.ToString(CultureInfo.InvariantCulture)
                 + " sanibroyeur(s) WC -- " + NomVerdict(b.Verdict)
                 + (b.Territoire == null ? string.Empty
                    : " (" + b.Territoire.Code + ", " + b.Territoire.Article + ", "
                      + NomForme(b.Territoire.Forme) + ")");
        }

        /// <summary>Pourquoi ce mode ne dessine rien.</summary>
        public static string PourquoiAucunDessin()
        {
            return "CE PASSAGE NE DESSINE RIEN : COTATION SYMbole pose les deux broyeurs,"
                 + " celui-ci les compte et les confronte au libelle du territoire.";
        }
    }
}
