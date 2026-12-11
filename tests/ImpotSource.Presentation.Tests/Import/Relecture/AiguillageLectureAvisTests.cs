using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Avis;
using ImpotSource.Presentation.Import.Lecture;
using ImpotSource.Presentation.Import.Pdf;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Tests.Enregistrement;
using ImpotSource.Regles.Documents;
using static ImpotSource.Presentation.Tests.Import.Lecture.DocumentDemo;

namespace ImpotSource.Presentation.Tests.Import.Relecture;

/// <summary>
/// Capture du debugger (J38b étape 2) : cause de l'échec du 2026-12-08 07:37 de <c>ImportDocumentTests.Un_module_sans_cible_d_import_donne_un_refus_a_message_fixe</c> (« Ce PDF n'a pas pu être analysé… » au lieu
/// du message « module »). L'adaptateur de l'avis de taxe foncière (<see cref="LectureAvisTaxeFonciere.Adapter"/>) suppose présents les trois postes de dégrèvement du descripteur de l'avis (<c>EtatDegrevement</c> :
/// <c>First</c>) ; un descripteur aiguillé vers l'adaptateur qui ne les porte pas lève <see cref="InvalidOperationException"/>, que <see cref="DocumentFoyer.ImporterDocumentAsync"/> rend par le message fixe
/// « Ce PDF n'a pas pu être analysé », avant même la recherche de la cible. Le 2026-12-08 à 07:37, l'aiguillage retenait tout descripteur du module Taxe foncière (identifiant non contrôlé) : le descripteur de
/// démonstration du test y passait. Ici, le même mécanisme est rendu déterministe par un descripteur de démonstration renommé « avis-taxe-fonciere-… ».
/// </summary>
public class AiguillageLectureAvisTests
{
    private const string CheminPdf = "/memoire/Telechargements/releve.pdf";

    private static DescripteurDocument DescripteurAvisSansDegrevement() =>
        Descripteur() with { Module = ModuleCible.TaxeFonciere, Id = "avis-taxe-fonciere-demo-sans-degrevement" };

    [Fact]
    public void L_adaptateur_de_l_avis_ne_leve_pas_d_exception_sur_un_descripteur_sans_poste_de_degrevement()
    {
        var descripteur = DescripteurAvisSansDegrevement();
        Assert.True(LectureAvisTaxeFonciere.Concerne([descripteur]));   // contrôle positif : le descripteur passe bien par l'adaptateur
        var mots = ExtracteurPdf.ExtraireMotsDiagnostiques(Pdf(Elements()));

        var exception = Record.Exception(() => LectureAvisTaxeFonciere.LireDocument(mots, [descripteur]));

        Assert.Null(exception);
    }

    [Fact]
    public async Task Un_avis_lu_sans_cible_donne_le_message_du_module_et_non_celui_d_un_pdf_non_analysable()
    {
        var vm = new MainViewModel(Outils.Parametres);
        var coquille = new Coquille(vm);
        var dialogues = new DialoguesScriptes();
        var stockage = new StockageMemoire();
        var document = coquille.AttacherDocument(stockage, new CompteSimule("alice"), dialogues);
        stockage.Fichiers[CheminPdf] = Pdf(Elements());
        dialogues.FichiersPdf.Enqueue(CheminPdf);
        dialogues.Relectures.Enqueue(true);
        document.DefinirCiblesImport([coquille.Modules.OfType<ImpotSource.Presentation.Modules.Ir.ModuleIr>().Single()]);

        Assert.False(await document.ImporterDocumentAsync([DescripteurAvisSansDegrevement()]));

        Assert.Equal(MotifImport.AnalyseImpossible, document.DerniereErreurImport!.Motif);
        Assert.Contains("module", Assert.Single(dialogues.Erreurs), StringComparison.Ordinal);
    }
}
