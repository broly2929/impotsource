using System.Globalization;
using System.Text;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Ir;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Presentation.Tests.Enregistrement;
using ImpotSource.Presentation.Tests.Import.Lecture;

namespace ImpotSource.Presentation.Tests.Import.Relecture;

/// <summary>Banc d'essai de l'import d'un avis d'impôt sur le revenu (J39, passe B) : coquille neuve, document attaché, dialogues scriptés ; le PDF fictif est lu en mémoire.</summary>
internal sealed class ImportAvisImpotRevenuBanc
{
    private const string CheminPdf = "/memoire/Telechargements/avis.pdf";

    public ImportAvisImpotRevenuBanc()
    {
        Vm = new MainViewModel(Outils.Parametres);
        Coquille = new Coquille(Vm);
        Ir = Coquille.Modules.OfType<ModuleIr>().Single();
        Tf = Coquille.Modules.OfType<ModuleTaxeFonciere>().Single();
        Lmnp = Coquille.Modules.OfType<ModuleLmnp>().Single();
        Document = Coquille.AttacherDocument(Stockage, new CompteSimule("alice"), Dialogues);
    }

    public MainViewModel Vm { get; }

    public Coquille Coquille { get; }

    public ModuleIr Ir { get; }

    public ModuleTaxeFonciere Tf { get; }

    public ModuleLmnp Lmnp { get; }

    public StockageMemoire Stockage { get; } = new();

    public DialoguesScriptes Dialogues { get; } = new();

    public DocumentFoyer Document { get; }

    public ImportAvisImpotRevenuBanc Preparer(byte[] pdf, Action<RelectureImport>? geste = null, bool appliquer = true)
    {
        Stockage.Fichiers[CheminPdf] = pdf;
        Dialogues.FichiersPdf.Enqueue(CheminPdf);
        Dialogues.Relectures.Enqueue(appliquer);
        Dialogues.ActionRelecture = geste;
        return this;
    }

    public Task<bool> Importer() => Ir.ImporterAvisAsync();

    public RelectureImport Relecture => Assert.Single(Dialogues.RelecturesRecues);

    public string Serialise() => Convert.ToHexString(ContenuFoyer.Serialiser(Vm.Formulaire, Vm.SectionsFichier));

    public string Texte() => Encoding.UTF8.GetString(ContenuFoyer.Serialiser(Vm.Formulaire, Vm.SectionsFichier));

    /// <summary>Avis des revenus 2024 fictif : déficits de 2015 à 2024 (100 × rang), plafonds 10 000 et 7 000, revenu fiscal de référence 45 678.</summary>
    public static AvisImpotRevenuFictif Avis2024()
    {
        var avis = new AvisImpotRevenuFictif { Annee = 2024 };
        avis.Deficits.Clear();
        for (var an = 2015; an <= 2024; an++)
        {
            avis.Deficits.Add((an, (100 * (an - 2014)).ToString(CultureInfo.InvariantCulture)));
        }

        return avis;
    }
}
