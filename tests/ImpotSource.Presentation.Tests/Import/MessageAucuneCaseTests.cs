using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Pdf;

namespace ImpotSource.Presentation.Tests.Import;

/// <summary>
/// Message « aucune case reconnue » (D34) : contrôle du texte exact par le chemin d'analyse existant (extraction d'un PDF puis analyse). La lettre accentuée est construite par son point de code
/// (U+00E0), de sorte que le test ne dépende pas de l'encodage du fichier source.
/// </summary>
public class MessageAucuneCaseTests
{
    private static readonly string Attendu = "Aucune case reconnue dans ce PDF : rien " + char.ConvertFromUtf32(0x00E0) + " importer.";

    [Fact]
    public void Le_message_exact_est_celui_de_D34_avec_la_lettre_a_accent_grave_et_le_point_final()
    {
        var resultat = AnalyseDeclaration.Analyser(ExtracteurPdf.ExtraireMots(PdfDeTest.Declaration(2025, "Traitements et salaires ..... 1AJ ........ 1BJ")), 2025);

        Assert.Equal(MotifImport.AucuneCaseReconnue, resultat.Erreur!.Motif);
        Assert.Equal(Attendu, resultat.Erreur.Message);
        Assert.Equal(0xE0, Attendu[Attendu.IndexOf("rien ", StringComparison.Ordinal) + "rien ".Length]);
        Assert.DoesNotContain(char.ConvertFromUtf32(0x00E2), resultat.Erreur.Message, StringComparison.Ordinal);
        Assert.DoesNotContain(char.ConvertFromUtf32(0xFFFD), resultat.Erreur.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Le_message_remonte_tel_quel_par_l_orchestration_de_l_import()
    {
        var stockage = new Enregistrement.StockageMemoire();
        var dialogues = new Enregistrement.DialoguesScriptes();
        var document = new MainViewModel(Outils.Parametres).AttacherDocument(stockage, new Enregistrement.CompteSimule("alice"), dialogues);
        stockage.Fichiers["/memoire/d.pdf"] = PdfDeTest.Declaration(2025, "Traitements et salaires ..... 1AJ ........ 1BJ");
        dialogues.FichiersPdf.Enqueue("/memoire/d.pdf");

        Assert.False(await document.ImporterDeclarationAsync());

        Assert.Equal(Attendu, Assert.Single(dialogues.Erreurs));
    }
}
