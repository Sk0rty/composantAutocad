using System;
using System.Collections.Generic;
using AutoCADExtensions.Modules.Assainissement;
using AutoCADExtensions.Modules.Canalisations;

namespace ArodTests
{
    /// <summary>
    /// Le banc des SEPT DERNIERS CONSTATS.
    ///
    /// Il tient quatre choses : que aep_eu est MESURABLE -- ce que j'avais nie --, que le
    /// seuil de 30 degres est le chiffre le plus stable du corpus, qu'aucun des trois
    /// constats de l'effluent non domestique ne se lit et que le remede de l'un d'eux est
    /// une decision que ce code NE prend PAS, et que la mise en conformite est la seule
    /// question de l'index qui se DEDUISE au lieu de se mesurer.
    /// </summary>
    internal static class TestsSeptDerniers
    {
        internal static void Tout()
        {
            LAep();
            LesRejets();
            LeNonDomestique();
            LaConformite();
            Plafond();
        }

        // ── aep_eu : le constat que j'avais mal range ─────────────────────────────
        private static void LAep()
        {
            Banc.Groupe("Sept derniers : l'AEP, que j'avais dit hors du plan");

            Banc.Verifie("douze posent la question", AepRules.NbQuiPosent, 12);
            Banc.Verifie("douze releves", AepRules.Territoires.Count, 12);
            Banc.Verifie("CPS n'en est pas", AepRules.Pose("CPS"), false);
            Banc.Verifie("et il est le seul absent",
                         AepRules.NbTerritoiresAuTotal - AepRules.NbQuiPosent, 1);
            Banc.Verifie("la cle canonique", AepRules.CleCanonique, "Q024");
            // SEPT, et non huit : T4, T6, T7, T8, T9, T10 et T12. J'avais compte de
            // tete au lieu de recompter la table. Le banc l'a attrape.
            Banc.Verifie("sept partagent le meme titre",
                         AepRules.CombienPartagentLeTitre(), 7);
            Banc.Verifie("et c'est le titre le plus partage du constat",
                         AepRules.CombienPartagentLeTitre() * 2
                         > AepRules.NbQuiPosent, true);

            // T5 est le SEUL a viser le pluvial.
            Banc.Verifie("onze visent les eaux usees",
                         AepRules.QuiVise(ReseauInterdit.EauxUsees).Length, 11);
            Banc.Verifie("un seul vise les eaux pluviales",
                         AepRules.QuiVise(ReseauInterdit.EauxPluviales).Length, 1);
            Banc.Verifie("et c'est T5",
                         string.Join(",", AepRules.QuiVise(
                             ReseauInterdit.EauxPluviales)), "T5");
            Banc.Verifie("son libelle dit EP",
                         AepRules.Territoire("T5").Libelle.Contains("AEP EP"), true);
            Banc.Verifie("et son titre nomme les eaux pluviales",
                         AepRules.Territoire("T5").Titre.Contains("PLUVIALES"), true);

            // LA machinerie : PipeType porte EauPotable, et Separativite l'ecarte.
            Banc.Verifie("la nature cherchee est l'eau potable",
                         AepRules.NatureCherchee(), PipeType.EauPotable);
            Banc.Verifie("et EstEauPotable la reconnait",
                         AepRules.EstEauPotable(PipeType.EauPotable), true);
            Banc.Verifie("les EU n'en sont pas",
                         AepRules.EstEauPotable(PipeType.EauxUsees), false);
            // Separativite ecarte l'eau potable de ses deux natures : c'est ce que ce
            // mode reprend. Un ouvrage ou SEULE l'eau potable arrive n'est pas un melange.
            Banc.Verifie("Separativite ne voit pas l'eau potable comme un effluent",
                         RegardBranchementRules.Separativite(
                             new[] { PipeType.EauPotable }),
                         VerdictSeparativite.NonControlable);
            Banc.Verifie("ni melangee a une EU, pour ELLE",
                         RegardBranchementRules.Separativite(
                             new[] { PipeType.EauPotable, PipeType.EauxUsees }),
                         VerdictSeparativite.Separe);
            // ... alors que pour CE mode, c'est exactement l'interconnexion interdite.
            Banc.Verifie("mais pour ce mode, c'est l'interconnexion",
                         AepRules.OuvrageMixte(
                             new[] { PipeType.EauPotable, PipeType.EauxUsees },
                             ReseauInterdit.EauxUsees), true);
            Banc.Verifie("l'eau potable seule n'en est pas une",
                         AepRules.OuvrageMixte(new[] { PipeType.EauPotable },
                             ReseauInterdit.EauxUsees), false);
            Banc.Verifie("deux EU non plus",
                         AepRules.OuvrageMixte(
                             new[] { PipeType.EauxUsees, PipeType.EauxUsees },
                             ReseauInterdit.EauxUsees), false);
            // Et sous T5, c'est l'EP qui compte, pas l'EU.
            Banc.Verifie("sous T5, AEP + EP est l'interconnexion",
                         AepRules.OuvrageMixte(
                             new[] { PipeType.EauPotable, PipeType.EauxPluviales },
                             ReseauInterdit.EauxPluviales), true);
            Banc.Verifie("alors que AEP + EU ne l'est pas chez lui",
                         AepRules.OuvrageMixte(
                             new[] { PipeType.EauPotable, PipeType.EauxUsees },
                             ReseauInterdit.EauxPluviales), false);
            // Sans territoire declare, toute nature d'assainissement compte.
            Banc.Verifie("sans territoire, l'EU compte",
                         AepRules.OuvrageMixte(
                             new[] { PipeType.EauPotable, PipeType.EauxUsees },
                             ReseauInterdit.Aucun), true);
            Banc.Verifie("et l'EP aussi",
                         AepRules.OuvrageMixte(
                             new[] { PipeType.EauPotable, PipeType.EauxPluviales },
                             ReseauInterdit.Aucun), true);
            Banc.Verifie("une liste nulle ne rend rien",
                         AepRules.OuvrageMixte(null, ReseauInterdit.EauxUsees), false);

            Banc.Verifie("aucune AEP au plan",
                         AepRules.Juger(0, 0), VerdictAep.AucuneAepAuPlan);
            Banc.Verifie("de l'AEP, aucun ouvrage mixte",
                         AepRules.Juger(2, 0), VerdictAep.IndependanceTenue);
            Banc.Verifie("un ouvrage mixte",
                         AepRules.Juger(2, 1), VerdictAep.InterconnexionLue);
            Banc.Verifie("des comptes negatifs traites comme zero",
                         AepRules.Juger(-1, -1), VerdictAep.AucuneAepAuPlan);

            string c = AepRules.CeQueSeparativiteAvaitMisDeCote();
            Banc.Verifie("le texte dit que j'avais dit le contraire",
                         c.Contains("J'AVAIS DIT LE CONTRAIRE"), true);
            Banc.Verifie("il cite Separativite", c.Contains("Separativite"), true);
            Banc.Verifie("troisieme fois qu'un releve retourne un impossible",
                         c.Contains("Troisieme fois"), true);
            Banc.Verifie("T5 est traite a part",
                         AepRules.T5ViseLePluvial().Contains("NE POSE PAS LA MEME"), true);
            Banc.Verifie("et la reserve du calque est dite",
                         AepRules.LAepNaAucunCalque()
                             .Contains("N'A AUCUN CALQUE"), true);
            Banc.Verifie("une absence de donnee n'est pas une absence d'AEP",
                         AepRules.LAepNaAucunCalque()
                             .Contains("absence de donnee"), true);

            foreach (VerdictAep v in Enum.GetValues(typeof(VerdictAep)))
                Banc.Verifie("le verdict " + v + " a un nom",
                             AepRules.NomVerdict(v) != null, true);
            foreach (ReseauInterdit r in Enum.GetValues(typeof(ReseauInterdit)))
                Banc.Verifie("le reseau " + r + " a un nom",
                             AepRules.NomReseau(r) != null, true);
        }

        // ── rejets_interdits : le plus bavard, et le seuil le plus stable ─────────
        private static void LesRejets()
        {
            Banc.Groupe("Sept derniers : les rejets interdits et les 30 degres");

            Banc.Verifie("les treize posent le constat",
                         RejetsInterditsRules.NbQuiPosent, 13);
            Banc.Verifie("vingt libelles distincts",
                         RejetsInterditsRules.NbLibellesDistincts, 20);
            Banc.Verifie("le seuil est de 30 degres",
                         RejetsInterditsRules.SeuilTemperatureC, 30.0);
            Banc.Verifie("douze territoires l'ecrivent",
                         RejetsInterditsRules.CombienEcriventLeSeuil, 12);
            Banc.Verifie("soit tous sauf un",
                         RejetsInterditsRules.NbQuiPosent
                         - RejetsInterditsRules.CombienEcriventLeSeuil, 1);
            Banc.Verifie("les deux cles canoniques",
                         RejetsInterditsRules.CleRejet + "/"
                         + RejetsInterditsRules.CleTemperature, "Q020/Q021");

            // Le seuil est STABLE la ou tout le reste divergeait : la comparaison se
            // mesure sur les autres modes.
            Banc.Verifie("les seuils de parking, eux, differaient",
                         PreTraitementRules.SeuilDeT1
                         == PreTraitementRules.SeuilDeT2, false);
            Banc.Verifie("et les conditions de vidange etaient cinq",
                         PiscineRules.ConditionsEmployees().Length >= 5, true);

            Banc.Verifie("quatre familles", RejetsInterditsRules.LesQuatre().Length, 4);
            Banc.Verifie("une seule laisse une trace",
                         RejetsInterditsRules.CombienLaissentUneTrace(), 1);
            Banc.Verifie("et c'est celle des matieres solides",
                         RejetsInterditsRules.Lisibilite(
                             FamilleDeRejet.MatieresSolides),
                         LisibiliteDuRejet.UneTracePeutEtreAnnotee);
            Banc.Verifie("les substances dangereuses ne laissent rien",
                         RejetsInterditsRules.Lisibilite(
                             FamilleDeRejet.SubstancesDangereuses),
                         LisibiliteDuRejet.Rien);
            Banc.Verifie("la temperature non plus",
                         RejetsInterditsRules.Lisibilite(FamilleDeRejet.Temperature),
                         LisibiliteDuRejet.Rien);

            // La trace se lit par les mots du vocabulaire controle.
            Banc.Verifie("quatre mots de trace",
                         RejetsInterditsRules.MotsDeLaTrace.Count, 4);
            Banc.Verifie("« depot » est lu",
                         RejetsInterditsRules.EvoqueUneTrace("depot dur incruste"), true);
            // Les accents qui suivent sont VOULUS : c'est une DONNEE D'ENTREE qui
            // prouve le depouillement, jamais un texte produit. Ne pas les corriger.
            Banc.Verifie("l'accent n'y change rien",
                         RejetsInterditsRules.EvoqueUneTrace("dépôt de boue"),
                         true);
            Banc.Verifie("« obstruction » aussi",
                         RejetsInterditsRules.EvoqueUneTrace("OBSTRUCTION"), true);
            Banc.Verifie("un texte sans rapport ne compte pas",
                         RejetsInterditsRules.EvoqueUneTrace("regard fissure"), false);
            Banc.Verifie("un texte vide non plus",
                         RejetsInterditsRules.EvoqueUneTrace(""), false);
            Banc.Verifie("null non plus",
                         RejetsInterditsRules.EvoqueUneTrace(null), false);

            // Le seuil : NaN ne depasse rien.
            Banc.Verifie("31 degres depassent le seuil",
                         RejetsInterditsRules.DepasseLeSeuil(31.0), true);
            Banc.Verifie("30 degres pile, non",
                         RejetsInterditsRules.DepasseLeSeuil(30.0), false);
            Banc.Verifie("NaN ne depasse rien",
                         RejetsInterditsRules.DepasseLeSeuil(double.NaN), false);
            Banc.Verifie("l'infini non plus",
                         RejetsInterditsRules.DepasseLeSeuil(
                             double.PositiveInfinity), false);

            string s = RejetsInterditsRules.LeSeuilLePlusStableDuCorpus();
            Banc.Verifie("le seuil est dit le plus stable",
                         s.Contains("LE PLUS STABLE DU CORPUS"), true);
            Banc.Verifie("le facteur cinq du parking est rappele",
                         s.Contains("FACTEUR CINQ"), true);
            Banc.Verifie("et le mode ne mesure aucune temperature",
                         s.Contains("il la NOMME"), true);
            Banc.Verifie("une famille sur quatre laisse une trace",
                         RejetsInterditsRules.UneFamilleSurQuatreLaisseUneTrace()
                             .Contains("UNE FAMILLE SUR QUATRE"), true);
            Banc.Verifie("un hydrocarbure n'est pas un ouvrage",
                         RejetsInterditsRules.UneFamilleSurQuatreLaisseUneTrace()
                             .Contains("n'est pas un ouvrage"), true);
            Banc.Verifie("T1 n'en pose que deux",
                         RejetsInterditsRules.LePlusBavardDeLIndex()
                             .Contains("que DEUX"), true);
            Banc.Verifie("et les listes de substances ne sont pas reproduites",
                         RejetsInterditsRules.LePlusBavardDeLIndex()
                             .Contains("les figerait"), true);

            foreach (FamilleDeRejet f in Enum.GetValues(typeof(FamilleDeRejet)))
                Banc.Verifie("la famille " + f + " a un nom",
                             RejetsInterditsRules.NomFamille(f) != null, true);
            foreach (LisibiliteDuRejet l in Enum.GetValues(typeof(LisibiliteDuRejet)))
                Banc.Verifie("la lisibilite " + l + " a un nom",
                             RejetsInterditsRules.NomLisibilite(l) != null, true);
        }

        // ── les trois constats de l'effluent non domestique ───────────────────────
        private static void LeNonDomestique()
        {
            Banc.Groupe("Sept derniers : l'effluent non domestique, et le remede refuse");

            Banc.Verifie("trois constats",
                         EffluentsNonDomestiquesRules.LesTrois().Length, 3);
            Banc.Verifie("douze posent euind",
                         EffluentsNonDomestiquesRules.QuiPose(
                             ConstatNonDomestique.EauxNonDomestiques).Length, 12);
            Banc.Verifie("neuf les eaux claires",
                         EffluentsNonDomestiquesRules.QuiPose(
                             ConstatNonDomestique.EauxClaires).Length, 9);
            Banc.Verifie("six les assimilees domestiques",
                         EffluentsNonDomestiquesRules.QuiPose(
                             ConstatNonDomestique.AssimileesDomestiques).Length, 6);
            // L'union fait les treize : aucun territoire n'echappe aux trois.
            Banc.Verifie("l'union fait les treize",
                         EffluentsNonDomestiquesRules.UnionDesTerritoires().Length,
                         EffluentsNonDomestiquesRules.NbTerritoiresAuTotal);
            Banc.Verifie("T1 est concerne",
                         EffluentsNonDomestiquesRules.Concerne("T1"), true);
            // ... mais par les eaux claires SEULES.
            Banc.Verifie("et par les eaux claires seules",
                         EffluentsNonDomestiquesRules.ConstatsDe("T1").Length, 1);
            Banc.Verifie("T4 n'est concerne que par euind",
                         EffluentsNonDomestiquesRules.ConstatsDe("T4").Length, 1);
            Banc.Verifie("T6 l'est par les trois",
                         EffluentsNonDomestiquesRules.ConstatsDe("T6").Length, 3);
            Banc.Verifie("T3, brouillon, par aucun",
                         EffluentsNonDomestiquesRules.Concerne("T3"), false);
            Banc.Verifie("la casse est ignoree",
                         EffluentsNonDomestiquesRules.Concerne("cps"), true);

            // Ou se trouve la reponse : trois lieux, et aucun n'est le plan.
            Banc.Verifie("les eaux claires : un document",
                         EffluentsNonDomestiquesRules.Reponse(
                             ConstatNonDomestique.EauxClaires),
                         OuEstLaReponse.UnDocument);
            Banc.Verifie("euind : une analyse",
                         EffluentsNonDomestiquesRules.Reponse(
                             ConstatNonDomestique.EauxNonDomestiques),
                         OuEstLaReponse.UneAnalyse);
            Banc.Verifie("les assimilees : une activite",
                         EffluentsNonDomestiquesRules.Reponse(
                             ConstatNonDomestique.AssimileesDomestiques),
                         OuEstLaReponse.UneActivite);
            // Et aucune de ces trois valeurs n'est « le plan » : l'enumeration n'en a pas.
            Banc.Verifie("l'enumeration ne porte aucune valeur « le plan »",
                         Enum.GetValues(typeof(OuEstLaReponse)).Length, 3);

            Banc.Verifie("sept parametres chez T2",
                         EffluentsNonDomestiquesRules.LesSeptParametresDeT2.Count, 7);
            Banc.Verifie("quatre valeurs a PipeType",
                         EffluentsNonDomestiquesRules.ValeursDePipeType(), 4);
            // Et aucune n'est l'eau claire : c'est le remede qui manque.
            foreach (PipeType t in Enum.GetValues(typeof(PipeType)))
            {
                Banc.Verifie("PipeType." + t + " n'est pas l'eau claire",
                             t.ToString().IndexOf("Claire",
                                 StringComparison.OrdinalIgnoreCase) >= 0, false);
            }

            string r = EffluentsNonDomestiquesRules.LeReferentielLesRapproche();
            Banc.Verifie("T2 range les eaux claires chez l'EUND",
                         r.Contains("CONDITIONS DE RACCORDEMENT EUND"), true);
            Banc.Verifie("et CPS euind sous les sanctions",
                         r.Contains("LES SANCTIONS"), true);

            string t3 = EffluentsNonDomestiquesRules.TroisRaisonsDeNePasSeLire();
            Banc.Verifie("trois raisons differentes",
                         t3.Contains("TROIS RAISONS"), true);
            Banc.Verifie("les sept parametres sont nommes",
                         t3.Contains("DBO5"), true);
            Banc.Verifie("et le parallele avec PREtraitement est fait",
                         t3.Contains("COTATION PREtraitement"), true);

            string p = EffluentsNonDomestiquesRules.PourquoiJeNeTouchePasAPipeType();
            Banc.Verifie("le remede est nomme et refuse",
                         p.Contains("JE NE LA PRENDS PAS"), true);
            Banc.Verifie("la difference avec un symbole est dite",
                         p.Contains("un symbole s'AJOUTE"), true);
            Banc.Verifie("il faudrait relire les natures existantes",
                         p.Contains("RELIRE toutes les natures"), true);
            Banc.Verifie("et la decision revient a l'utilisateur",
                         p.Contains("elle vous revient"), true);
            Banc.Verifie("ce mode ne releve rien du dessin",
                         EffluentsNonDomestiquesRules.PourquoiAucunReleve()
                             .Contains("NE RELEVE RIEN DU DESSIN"), true);

            foreach (ConstatNonDomestique c in
                     Enum.GetValues(typeof(ConstatNonDomestique)))
                Banc.Verifie("le constat " + c + " a un nom",
                             EffluentsNonDomestiquesRules.NomConstat(c) != null, true);
            foreach (OuEstLaReponse o in Enum.GetValues(typeof(OuEstLaReponse)))
                Banc.Verifie("le lieu " + o + " a un nom",
                             EffluentsNonDomestiquesRules.NomReponse(o) != null, true);
        }

        // ── la mise en conformite : une conclusion, pas une observation ───────────
        private static void LaConformite()
        {
            Banc.Groupe("Sept derniers : la conformite se deduit, elle ne se mesure pas");

            Banc.Verifie("huit posent la mise en conformite",
                         ControleEtConformiteRules.NbPourLaConformite, 8);
            Banc.Verifie("huit releves",
                         ControleEtConformiteRules.TerritoiresDeLaConformite.Count, 8);
            Banc.Verifie("T4 la pose",
                         ControleEtConformiteRules.PoseLaConformite("T4"), true);
            Banc.Verifie("T1 non",
                         ControleEtConformiteRules.PoseLaConformite("T1"), false);
            Banc.Verifie("CPS non plus",
                         ControleEtConformiteRules.PoseLaConformite("CPS"), false);
            Banc.Verifie("la casse est ignoree",
                         ControleEtConformiteRules.PoseLaConformite("t12"), true);
            Banc.Verifie("un code vide ne pose rien",
                         ControleEtConformiteRules.PoseLaConformite(""), false);

            // L'uniformite : UN libelle contre VINGT chez le plus bavard.
            Banc.Verifie("le libelle unique",
                         ControleEtConformiteRules.LibelleUniqueDeLaConformite
                             .StartsWith("Mise en conformite", StringComparison.Ordinal),
                         true);
            Banc.Verifie("vingt libelles chez le plus bavard",
                         ControleEtConformiteRules.LibellesDuPlusBavard,
                         RejetsInterditsRules.NbLibellesDistincts);
            Banc.Verifie("et les deux sont dans ce meme lot",
                         ControleEtConformiteRules.LibellesDuPlusBavard > 1, true);

            // Le verdict se DEDUIT.
            Banc.Verifie("sans defaut annote, rien ne l'appelle",
                         ControleEtConformiteRules.Juger("T6", 0),
                         VerdictConformite.RienNeLAppelle);
            Banc.Verifie("un defaut annote l'appelle",
                         ControleEtConformiteRules.Juger("T6", 1),
                         VerdictConformite.AppeleeParLePlan);
            Banc.Verifie("un territoire qui ne la pose pas rend NonPosee",
                         ControleEtConformiteRules.Juger("T1", 5),
                         VerdictConformite.NonPosee);
            Banc.Verifie("et le compte de defauts n'y change rien",
                         ControleEtConformiteRules.Juger("T1", 0),
                         ControleEtConformiteRules.Juger("T1", 99));
            Banc.Verifie("un compte negatif est traite comme zero",
                         ControleEtConformiteRules.Juger("T6", -3),
                         VerdictConformite.RienNeLAppelle);

            // L'obligation d'alerte : T10 seul, une question sur deux lisible.
            Banc.Verifie("T10 pose l'alerte",
                         ControleEtConformiteRules.PoseLAlerte("T10"), true);
            Banc.Verifie("et il est le seul",
                         ControleEtConformiteRules.PoseLAlerte("T11"), false);
            Banc.Verifie("son article",
                         ControleEtConformiteRules.ArticleDeLAlerte, "ARTICLE 8.1");
            Banc.Verifie("deux questions d'alerte",
                         ControleEtConformiteRules.LesDeuxQuestionsDAlerte().Length, 2);
            Banc.Verifie("l'accessibilite est lisible",
                         ControleEtConformiteRules.EstLisible(
                             QuestionDAlerte.Accessibilite), true);
            Banc.Verifie("la modification du deversement, non",
                         ControleEtConformiteRules.EstLisible(
                             QuestionDAlerte.ModificationDuDeversement), false);
            Banc.Verifie("trois modes jugent deja l'acces",
                         ControleEtConformiteRules.ModesQuiJugentLAcces.Count, 3);

            string u = ControleEtConformiteRules.LeConstatLePlusUniforme();
            Banc.Verifie("le plus uniforme de l'index",
                         u.Contains("LE PLUS UNIFORME"), true);
            Banc.Verifie("et l'autre extreme est nomme",
                         u.Contains("20 libelles"), true);

            string c = ControleEtConformiteRules.UneConclusionPasUneObservation();
            Banc.Verifie("c'est une conclusion",
                         c.Contains("SOIT UNE CONCLUSION"), true);
            Banc.Verifie("les trente-deux autres sont des observations",
                         c.Contains("trente-deux autres"), true);
            Banc.Verifie("et le mode ne rejoue pas les autres controles",
                         c.Contains("ne rejoue pas"), true);

            string a = ControleEtConformiteRules.UneQuestionSurDeuxEstLisible();
            Banc.Verifie("les trois modes de l'acces sont cites",
                         a.Contains("COTATION VISite")
                         && a.Contains("COTATION Espacement")
                         && a.Contains("COTATION Regards"), true);
            Banc.Verifie("l'evenement contre l'etat est nomme",
                         a.Contains("jamais un evenement"), true);
            Banc.Verifie("et les trois questions qui butent dessus sont comptees",
                         a.Contains("Trois questions de ce travail"), true);

            foreach (VerdictConformite v in Enum.GetValues(typeof(VerdictConformite)))
                Banc.Verifie("le verdict " + v + " a un nom",
                             ControleEtConformiteRules.NomVerdict(v) != null, true);
            foreach (QuestionDAlerte q in Enum.GetValues(typeof(QuestionDAlerte)))
                Banc.Verifie("la question " + q + " a un nom",
                             ControleEtConformiteRules.NomQuestionDAlerte(q) != null,
                             true);
        }

        private static void Plafond()
        {
            Banc.Groupe("Sept derniers : le plafond U+00FF");

            List<string> textes = new List<string>
            {
                AepRules.CeQueSeparativiteAvaitMisDeCote(),
                AepRules.T5ViseLePluvial(),
                AepRules.LAepNaAucunCalque(),
                AepRules.PourquoiAucunDessin(),
                AepRules.Bilan(null), AepRules.Bilan(new BilanAep()),
                RejetsInterditsRules.LeSeuilLePlusStableDuCorpus(),
                RejetsInterditsRules.UneFamilleSurQuatreLaisseUneTrace(),
                RejetsInterditsRules.LePlusBavardDeLIndex(),
                RejetsInterditsRules.PourquoiAucunDessin(),
                RejetsInterditsRules.Bilan(null),
                RejetsInterditsRules.Bilan(new BilanRejets()),
                EffluentsNonDomestiquesRules.LeReferentielLesRapproche(),
                EffluentsNonDomestiquesRules.TroisRaisonsDeNePasSeLire(),
                EffluentsNonDomestiquesRules.PourquoiJeNeTouchePasAPipeType(),
                EffluentsNonDomestiquesRules.PourquoiAucunReleve(),
                ControleEtConformiteRules.LeConstatLePlusUniforme(),
                ControleEtConformiteRules.UneConclusionPasUneObservation(),
                ControleEtConformiteRules.UneQuestionSurDeuxEstLisible(),
                ControleEtConformiteRules.PourquoiAucunDessin(),
                ControleEtConformiteRules.Bilan(null),
                ControleEtConformiteRules.Bilan(new BilanConformite()),
                ControleEtConformiteRules.LibelleUniqueDeLaConformite,
            };
            foreach (TerritoireAep t in AepRules.Territoires)
            {
                textes.Add(t.Code); textes.Add(t.Article); textes.Add(t.Titre);
                textes.Add(t.Libelle);
            }
            foreach (FamilleDeRejet f in Enum.GetValues(typeof(FamilleDeRejet)))
                textes.Add(RejetsInterditsRules.NomFamille(f));
            foreach (string m in RejetsInterditsRules.MotsDeLaTrace) textes.Add(m);
            foreach (ConstatNonDomestique c in
                     Enum.GetValues(typeof(ConstatNonDomestique)))
                textes.Add(EffluentsNonDomestiquesRules.NomConstat(c));
            foreach (string s in EffluentsNonDomestiquesRules.LesSeptParametresDeT2)
                textes.Add(s);
            foreach (string s in EffluentsNonDomestiquesRules.ActivitesDeT10)
                textes.Add(s);
            foreach (string s in ControleEtConformiteRules.TerritoiresDeLaConformite)
                textes.Add(s);
            foreach (string s in ControleEtConformiteRules.ModesQuiJugentLAcces)
                textes.Add(s);
            foreach (QuestionDAlerte q in Enum.GetValues(typeof(QuestionDAlerte)))
                textes.Add(ControleEtConformiteRules.NomQuestionDAlerte(q));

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
