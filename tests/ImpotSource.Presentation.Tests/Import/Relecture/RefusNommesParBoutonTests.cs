using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Bilan;
using ImpotSource.Presentation.Import.Pdf;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Ir;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Presentation.Tests.Enregistrement;
using ImpotSource.Presentation.Tests.Import.Lecture;

namespace ImpotSource.Presentation.Tests.Import.Relecture;

/// <summary>
/// Refus nommés des trois boutons d'import (J54 étape 1, D73) : un PDF d'un autre type connu (déclaration, avis d'impôt, avis de taxe foncière, liasse 2033, bilan de cabinet) est refusé en disant ce que c'est,
/// dans quel module et par quel bouton l'importer ; un PDF inconnu garde le message propre au bouton. Matrice bouton × type de document, une ligne par case de refus.
/// </summary>
public class RefusNommesParBoutonTests
{
    private const string CheminPdf = "/memoire/Telechargements/document.pdf";
    private const string BoutonIr = "Importer une déclaration ou un avis d'impôt (PDF)…";
    private const string BoutonTf = "Importer un avis de taxe foncière (PDF)…";
    private const string BoutonLmnp = "Importer une liasse ou un bilan (PDF)…";

    public enum Bouton { Ir, LocationMeublee, TaxeFonciere }

    public enum Document { Declaration, AvisIr, AvisIrAnneePrecedente, AvisTf, Liasse, Bilan }

    private static byte[] Pdf(Document document) => document switch
    {
        Document.Declaration => File.ReadAllBytes(Path.Combine(DossierTemporaire.RacineDuDepot(), "tests", "ImpotSource.Presentation.Tests", "Import", "PdfFictifs", "declaration-2025-principale.pdf")),
        Document.AvisIr => new AvisImpotRevenuFictif().Pdf(),
        Document.AvisIrAnneePrecedente => ImportAvisImpotRevenuBanc.Avis2024().Pdf(),
        Document.AvisTf => new AvisTaxeFonciereFictif().Pdf(),
        Document.Liasse => new LiasseFictive().Pdf(),
        Document.Bilan => new BilanCabinetFictif().Pdf(),
        _ => new BilanCabinetFictif().Pdf(),
    };

    private static string Message(Document document) => document switch
    {
        Document.Declaration => $"Ce document est la déclaration de revenus : importez-la dans le module Impôt sur le revenu, par « {BoutonIr} ».",
        Document.AvisIr or Document.AvisIrAnneePrecedente => $"Ce document est un avis d'impôt sur le revenu : importez-le dans le module Impôt sur le revenu, par « {BoutonIr} ».",
        Document.AvisTf => $"Ce document est un avis de taxe foncière : importez-le dans le module Taxe foncière, par « {BoutonTf} ».",
        Document.Liasse => $"Ce document est une liasse fiscale 2033 : importez-la dans le module Location meublée, par « {BoutonLmnp} ».",
        Document.Bilan => $"Ce document est un bilan de cabinet : importez-le dans le module Location meublée, par « {BoutonLmnp} ».",
        _ => throw new ArgumentOutOfRangeException(nameof(document)),
    };

    public static TheoryData<Bouton, Document> Refus => new()
    {
        { Bouton.Ir, Document.AvisTf },
        { Bouton.Ir, Document.Liasse },
        { Bouton.Ir, Document.Bilan },
        { Bouton.LocationMeublee, Document.Declaration },
        { Bouton.LocationMeublee, Document.AvisIr },
        { Bouton.LocationMeublee, Document.AvisIrAnneePrecedente },
        { Bouton.LocationMeublee, Document.AvisTf },
        { Bouton.TaxeFonciere, Document.Declaration },
        { Bouton.TaxeFonciere, Document.AvisIr },
        { Bouton.TaxeFonciere, Document.AvisIrAnneePrecedente },
        { Bouton.TaxeFonciere, Document.Liasse },
        { Bouton.TaxeFonciere, Document.Bilan },
    };

    private sealed class Banc
    {
        public Banc(byte[] pdf)
        {
            var vm = new MainViewModel(Outils.Parametres);
            Coquille = new Coquille(vm);
            Document = Coquille.AttacherDocument(Stockage, new CompteSimule("alice"), Dialogues);
            Stockage.Fichiers[CheminPdf] = pdf;
            Dialogues.FichiersPdf.Enqueue(CheminPdf);
        }

        public Coquille Coquille { get; }

        public StockageMemoire Stockage { get; } = new();

        public DialoguesScriptes Dialogues { get; } = new();

        public DocumentFoyer Document { get; }

        public Task<bool> Cliquer(Bouton bouton) => bouton switch
        {
            Bouton.Ir => Coquille.Modules.OfType<ModuleIr>().Single().ImporterAvisAsync(),
            Bouton.LocationMeublee => Coquille.Modules.OfType<ModuleLmnp>().Single().ImporterLiasseAsync(),
            _ => Coquille.Modules.OfType<ModuleTaxeFonciere>().Single().ImporterAvisAsync(),
        };
    }

    [Theory]
    [MemberData(nameof(Refus))]
    public async Task Un_document_d_un_autre_type_connu_est_refuse_en_disant_ce_que_c_est_et_ou_l_importer(Bouton bouton, Document document)
    {
        var b = new Banc(Pdf(document));

        Assert.False(await b.Cliquer(bouton));

        Assert.Equal([Message(document)], b.Dialogues.Erreurs);
        Assert.Equal(Message(document), b.Document.DerniereErreurImport!.Message);
        Assert.DoesNotContain("aucun nombre n'a été lu", b.Document.DerniereErreurImport.Message, StringComparison.Ordinal);
        Assert.Empty(b.Dialogues.RevuesRecues);
        Assert.Empty(b.Dialogues.RelecturesRecues);
    }

    [Fact]
    public void Le_refus_d_un_avis_par_l_analyse_de_la_declaration_cite_le_bouton_unique()
    {
        var mots = ExtracteurPdf.ExtraireMots(PdfDeTest.Creer(["AVIS D'IMPOT 2025", "Revenus 2024"]));

        var refus = AnalyseDeclaration.Analyser(mots, 2025).Erreur!;

        Assert.Equal(
            $"Ce document est un avis d'impôt, et non la déclaration de revenus : importez-le par « {BoutonIr} » du module Impôt sur le revenu, ou importez la déclaration de revenus (formulaire 2042).",
            refus.Message);
    }
}
