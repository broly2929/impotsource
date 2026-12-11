using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Tests.Enregistrement;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Tests.Import.Relecture;

/// <summary>Contrôle préalable de l'import (J37b) : le paramètre reste disponible pour un module qui en a besoin ; le module Location meublée n'en utilise plus depuis J40 (le logement se crée depuis la relecture, voir <c>CreationLogementImportTests</c>).</summary>
public class ImportAvantPdfTests
{
    private static (ModuleLmnp Lmnp, DocumentFoyer Document, DialoguesScriptes Dialogues) Banc()
    {
        var coquille = new Coquille(new MainViewModel(Outils.Parametres));
        var dialogues = new DialoguesScriptes();
        var document = coquille.AttacherDocument(new StockageMemoire(), new CompteSimule("alice"), dialogues);
        return (coquille.Modules.OfType<ModuleLmnp>().Single(), document, dialogues);
    }

    [Fact]
    public async Task Avec_un_bien_le_flux_normal_est_inchange_le_selecteur_de_PDF_s_ouvre_sans_message()
    {
        var (lmnp, _, dialogues) = Banc();
        lmnp.AjouterBien();
        dialogues.FichiersPdf.Enqueue(null);

        Assert.False(await lmnp.ImporterLiasseAsync());

        Assert.Empty(dialogues.Erreurs);
        Assert.Equal(["pdf"], dialogues.Journal);
    }

    [Fact]
    public async Task Un_controle_prealable_qui_donne_un_message_l_affiche_et_n_appelle_pas_le_selecteur()
    {
        var (_, document, dialogues) = Banc();
        dialogues.FichiersPdf.Enqueue("/memoire/x.pdf");

        Assert.False(await document.ImporterDocumentAsync([], () => "Message préalable."));

        Assert.Equal("Message préalable.", Assert.Single(dialogues.Erreurs));
        Assert.DoesNotContain("pdf", dialogues.Journal);
        Assert.Single(dialogues.FichiersPdf);
    }

    [Fact]
    public async Task Un_controle_prealable_sans_message_laisse_le_flux_normal()
    {
        var (_, document, dialogues) = Banc();
        dialogues.FichiersPdf.Enqueue(null);

        Assert.False(await document.ImporterDocumentAsync([], () => null));

        Assert.Empty(dialogues.Erreurs);
        Assert.Equal(["pdf"], dialogues.Journal);
    }
}
