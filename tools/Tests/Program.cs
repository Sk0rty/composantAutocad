using System;

namespace ArodTests
{
    /// <summary>
    /// Banc de test des regles du module AutoCAD AROD.
    ///
    ///     dotnet run --project tools/Tests/Tests.csproj
    ///
    /// Code de sortie 0 si tout passe, 1 des qu'une verification echoue. La CI le lance
    /// a chaque poussee.
    ///
    /// Ce qu'il couvre : les DECISIONS (quel calque, quelle taille de bloc, quelle
    /// etiquette, quel repere suivant). Ce qu'il ne couvre pas, et ne peut pas couvrir :
    /// le dessin lui-meme, qui demande AutoCAD. La frontiere est exactement celle entre
    /// les fichiers *Rules.cs (purs, testes ici) et les *Commands.cs (dialogue et dessin).
    /// </summary>
    internal static class Program
    {
        private static int Main()
        {
            Console.WriteLine("Banc de test — regles du module AutoCAD AROD");

            TestsCalques.Tout();
            TestsCanalisation.Tout();
            TestsCanaChangements.Tout();
            TestsColonne.Tout();
            TestsRegard.Tout();
            TestsRegardForme.Tout();
            TestsPlacementDeuxAxes.Tout();
            TestsFilEau.Tout();
            TestsCoupe.Tout();
            TestsMur.Tout();
            TestsMurFerme.Tout();
            TestsPorteMesuree.Tout();
            TestsMurContact.Tout();
            TestsMurJonction.Tout();
            TestsMurEmboitement.Tout();
            TestsMurArc.Tout();
            TestsOuverture.Tout();
            TestsEtage.Tout();
        TestsCotation.Tout();
        TestsBranchement.Tout();
        TestsRaccord.Tout();
        TestsHachureMur.Tout();
        TestsFosse.Tout();
        TestsDiametres.Tout();
        TestsEtiquetage.Tout();
            TestsCoteProfondeur.Tout();
            TestsPente.Tout();
            TestsRegardCote.Tout();
            TestsEspacementRegards.Tout();
            TestsChangementDirection.Tout();
            TestsRupturePente.Tout();
            TestsCouverture.Tout();
            TestsLitDePose.Tout();
            TestsGrillage.Tout();
            TestsTranchee.Tout();
            TestsEnrobage.Tout();
            TestsRemblai.Tout();
            TestsCompactage.Tout();
            TestsDeblai.Tout();
            TestsRefection.Tout();
            TestsChantier.Tout();
            TestsRecolement.Tout();
            TestsEssais.Tout();
            TestsItv.Tout();
            TestsCurage.Tout();
            TestsEntretien.Tout();
            TestsLimite.Tout();
            TestsRegardBranchement.Tout();
            TestsTeVisite.Tout();
            TestsSiphonParcours.Tout();
            TestsSiphonSol.Tout();
            TestsGrilleAvaloir.Tout();
            TestsCaniveau.Tout();
            TestsRegardVisite.Tout();
            TestsTampon.Tout();
            TestsPiedDeChute.Tout();
            TestsBoiteBranchement.Tout();
            TestsDispositifRaccordement.Tout();
            TestsMaterialisation.Tout();
            TestsRectiligne.Tout();
            TestsEquipement.Tout();
            TestsModification.Tout();
            TestsDefauts.Tout();
            TestsEtude.Tout();
            TestsContrebas.Tout();
            TestsAntiRefoulement.Tout();
            TestsNombreBranchements.Tout();
            TestsClandestin.Tout();
            TestsEmprise.Tout();
            TestsSymbolesConstats.Tout();
            TestsPretraitement.Tout();
            TestsBroyeur.Tout();
            TestsPiscine.Tout();
            TestsStockage.Tout();
            TestsCalquePublic.Tout();
            TestsSeptDerniers.Tout();
            TestsDiametreTerritoire.Tout();
            TestsDeuxDerniers.Tout();
            TestsMurFusion.Tout();
            TestsMurRechainage.Tout();
            TestsTraceAssiste.Tout();
            TestsOffset.Tout();
            TestsDefaut.Tout();
            TestsGuides.Tout();
            TestsAmenagement.Tout();

            return Banc.Bilan();
        }
    }
}
