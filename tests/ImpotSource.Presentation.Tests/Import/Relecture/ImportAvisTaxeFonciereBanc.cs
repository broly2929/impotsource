using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Presentation.Tests.Enregistrement;

namespace ImpotSource.Presentation.Tests.Import.Relecture;

/// <summary>Banc d'essai de l'import d'un avis (J38) : coquille neuve, document attaché, dialogues scriptés ; le PDF fictif est lu en mémoire.</summary>
internal sealed class ImportAvisTaxeFonciereBanc
{
    private const string CheminPdf = "/memoire/Telechargements/avis.pdf";

    public ImportAvisTaxeFonciereBanc()
    {
        Vm = new MainViewModel(Outils.Parametres);
        Coquille = new Coquille(Vm);
        Tf = Coquille.Modules.OfType<ModuleTaxeFonciere>().Single();
        Document = Coquille.AttacherDocument(Stockage, new CompteSimule("alice"), Dialogues);
    }

    public MainViewModel Vm { get; }

    public Coquille Coquille { get; }

    public ModuleTaxeFonciere Tf { get; }

    public StockageMemoire Stockage { get; } = new();

    public DialoguesScriptes Dialogues { get; } = new();

    public DocumentFoyer Document { get; }

    /// <summary>Importe le PDF (réponse « Appliquer » à la relecture) par la commande du module ; vrai si au moins une valeur a été écrite.</summary>
    public Task<bool> ImporterAsync(byte[] pdf, bool appliquer = true)
    {
        Stockage.Fichiers[CheminPdf] = pdf;
        Dialogues.FichiersPdf.Enqueue(CheminPdf);
        Dialogues.Relectures.Enqueue(appliquer);
        return Tf.ImporterAvisAsync();
    }
}
