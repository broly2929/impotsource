using System.Text;
using System.Text.Json;
using ImpotSource.OutilPdfFictif;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Pdf;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Tests.Enregistrement;

namespace ImpotSource.Presentation.Tests.Import;

/// <summary>
/// J39, étape 2 : l'import de la déclaration PDF renseigne les CASES de la série 5 du module Impôt sur le revenu (D42, D53 choix 9) et n'écrit JAMAIS dans le module Location meublée (au réel) ; les
/// cases 6PS et 6PT du récapitulatif sont lues par le mécanisme commun. PDF fictifs et foyers fictifs seulement.
/// </summary>
public class ImportDeclarationLocationMeubleeTests
{
    private const string CheminPdf = "/memoire/Telechargements/declaration.pdf";

    private static byte[] Fixture(string nom) =>
        File.ReadAllBytes(Path.Combine(DossierTemporaire.RacineDuDepot(), "tests", "ImpotSource.Presentation.Tests", "Import", "PdfFictifs", nom));

    private static async Task<(Coquille Coquille, MainViewModel Vm, DialoguesScriptes Dialogues)> Importer(byte[] pdf)
    {
        var vm = new MainViewModel(Outils.Parametres);
        var coquille = new Coquille(vm);
        var stockage = new StockageMemoire();
        var dialogues = new DialoguesScriptes();
        var document = coquille.AttacherDocument(stockage, new CompteSimule("alice"), dialogues);
        stockage.Fichiers[CheminPdf] = pdf;
        dialogues.FichiersPdf.Enqueue(CheminPdf);
        dialogues.Revues.Enqueue(true);
        Assert.True(await document.ImporterDeclarationAsync(), document.DerniereErreurImport?.Message);
        return (coquille, vm, dialogues);
    }

    [Fact]
    public async Task L_import_d_une_declaration_avec_5NA_5NM_5NY_5WE_5GH_5GI_n_ecrit_rien_dans_le_module_Location_meublee_au_reel()
    {
        var (coquille, vm, _) = await Importer(Fixture("declaration-2025-location-meublee.pdf"));

        // Les cases sont dans le module IR…
        Assert.Equal("9000", vm.Formulaire["5NA"].Texte);
        Assert.Equal("1500", vm.Formulaire["5GH"].Texte);
        // … et le module Location meublée (au réel) reste vide : aucun bien, aucun déficit antérieur, options par défaut.
        var lmnp = coquille.Modules.OfType<ModuleLmnp>().Single();
        Assert.True(lmnp.EstVide);
        Assert.Empty(lmnp.Biens);
        Assert.All(lmnp.Deficits, d => Assert.Equal(string.Empty, d.Montant.Texte));
    }

    [Fact]
    public async Task Les_cases_6PS_et_6PT_d_un_pdf_fictif_sont_lues_dans_leur_case_a_verifier_sans_rien_ecrire_ailleurs()
    {
        using var saisie = JsonDocument.Parse("""{"Situation":"C","0DA":1980,"1AJ":30000,"6NS":2000,"6PS":12345}""");
        var pdf = GenerateurPdf.Declaration("J39-6PS", 2025, saisie.RootElement);

        var analyse = AnalyseDeclaration.Analyser(ExtracteurPdf.ExtraireMots((byte[])pdf.Clone()), 2025);
        Assert.True(analyse.EstReussi, analyse.Erreur?.Message);
        var ligne = Assert.Single(analyse.Import!.Lignes, l => l.Code == "6PS");
        Assert.Equal("12345", ligne.Valeur);
        Assert.Equal(StatutImport.AVerifier, ligne.Statut);

        var (coquille, vm, _) = await Importer(pdf);
        Assert.Equal("12345", vm.Formulaire["6PS"].Texte);
        Assert.True(vm.Formulaire["6PS"].AVerifier);
        Assert.True(coquille.Modules.OfType<ModuleLmnp>().Single().EstVide);
    }
}
