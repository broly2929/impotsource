using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Enregistrement.Disque;

namespace ImpotSource.Presentation.Tests.Enregistrement;

/// <summary>Aucune donnée utilisateur ne doit pouvoir atterrir dans le dépôt (CLAUDE.md, règle 2 ; D28).</summary>
public class AucunFichierDansLeDepotTests
{
    private static string Depot => DossierTemporaire.RacineDuDepot();

    private static IEnumerable<string> FichiersImpotsourceDansLeDepot() =>
        Directory.EnumerateFiles(Depot, "*.impotsource*", SearchOption.AllDirectories);

    private static (MainViewModel Vm, DocumentFoyer Document, DialoguesScriptes Dialogues) Document(StockageLocal stockage)
    {
        var vm = Outils.Remplir(new MainViewModel(Outils.Parametres), ("0DA", "1980"), ("1AJ", "40000"));
        var dialogues = new DialoguesScriptes();
        return (vm, vm.AttacherDocument(stockage, new CompteSimule("alice"), dialogues), dialogues);
    }

    [Fact]
    public async Task Enregistrer_sous_dans_le_depot_est_refuse_par_le_stockage_dont_la_racine_est_ailleurs()
    {
        using var t = new DossierTemporaire();
        var (_, document, dialogues) = Document(t.Stockage());
        foreach (var chemin in new[]
        {
            Path.Combine(Depot, "foyer.impotsource"),
            Path.Combine(Depot, "tests", "foyer.impotsource"),
            Path.Combine(Depot, "ImpotSource", "foyer.impotsource"),
            Path.Combine(t.Chemin, "autre", "foyer.impotsource"),
            Path.Combine(t.Dossier, "..", "foyer.impotsource"),
        })
        {
            dialogues.FichiersAEnregistrer.Enqueue(chemin);
            Assert.False(await document.EnregistrerSousAsync(), chemin);
            Assert.Equal(MotifErreur.EmplacementRefuse, document.DerniereErreur!.Motif);
        }

        Assert.Equal(5, dialogues.Erreurs.Count);
        Assert.DoesNotContain("protection", dialogues.Journal);
        Assert.Empty(FichiersImpotsourceDansLeDepot());
        Assert.False(Directory.Exists(t.Racine));
    }

    [Fact]
    public async Task Enregistrer_sous_est_refuse_meme_si_la_racine_injectee_est_la_racine_du_depot()
    {
        var existait = Directory.Exists(Path.Combine(Depot, "ImpotSource"));
        var (_, document, dialogues) = Document(new StockageLocal(Depot));
        dialogues.FichiersAEnregistrer.Enqueue(Path.Combine(Depot, "ImpotSource", "foyer.impotsource"));

        Assert.False(await document.EnregistrerSousAsync());

        Assert.Equal(MotifErreur.EmplacementRefuse, document.DerniereErreur!.Motif);
        Assert.Contains(".git", document.DerniereErreur.Message, StringComparison.Ordinal);
        Assert.Equal(existait, Directory.Exists(Path.Combine(Depot, "ImpotSource")));
        Assert.Empty(FichiersImpotsourceDansLeDepot());
    }

    [Fact]
    public async Task Enregistrer_dans_le_dossier_ImpotSource_temporaire_reussit_et_ne_laisse_aucun_fichier_dans_le_depot()
    {
        using var t = new DossierTemporaire();
        var (_, document, dialogues) = Document(t.Stockage());
        var chemin = Path.Combine(t.Dossier, "famille", "foyer.impotsource");
        dialogues.FichiersAEnregistrer.Enqueue(chemin);
        dialogues.Protections.Enqueue(new ChoixProtection(ModeProtection.CompteWindows, null, null));

        Assert.True(await document.EnregistrerSousAsync());

        Assert.True(File.Exists(chemin));
        Assert.Equal([chemin], Directory.EnumerateFiles(t.Chemin, "*", SearchOption.AllDirectories));
        Assert.Empty(FichiersImpotsourceDansLeDepot());
    }
}
