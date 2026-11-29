using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Enregistrement.Disque;

namespace ImpotSource.Presentation.Tests.Enregistrement;

/// <summary>Un dossier temporaire (hors dépôt) partagé par les tests d'une classe, supprimé à la fin.</summary>
public sealed class DossierTemporaireFixture : IDisposable
{
    private readonly DossierTemporaire _dossier = new();

    internal string Dossier => _dossier.Dossier;

    internal StockageLocal Stockage() => _dossier.Stockage();

    public void Dispose() => _dossier.Dispose();
}

/// <summary>
/// Aller-retour sans perte (D28) sur les golden J8 rejoués par les champs du ViewModel : enregistrer sur disque (dossier temporaire hors du dépôt) puis ouvrir dans un
/// ViewModel neuf ; textes de tous les champs et résultat détaillé identiques. Mode 1 pour tous les golden, mode 2 pour quelques-uns (PBKDF2 est lent).
/// </summary>
public class EnregistrementGoldenTests(DossierTemporaireFixture fixture) : IClassFixture<DossierTemporaireFixture>
{
    private static readonly string[] CasMotDePasse = ["B06", "A04", "T24"];

    private static List<string> CasRejouables()
    {
        var cas = new List<string>();
        foreach (var fichier in Directory.EnumerateFiles(GoldenViewModelTests.Dossier, "simulateur-j8-*.json").OrderBy(f => f, StringComparer.Ordinal))
        {
            var nom = Path.GetFileNameWithoutExtension(fichier)["simulateur-j8-".Length..];
            using var document = GoldenViewModelTests.Lire(nom);
            if (GoldenViewModelTests.AAnnees(document.RootElement.GetProperty("Saisie")))
            {
                cas.Add(nom);
            }
        }

        return cas;
    }

    public static TheoryData<string> Rejouables => new(CasRejouables());

    public static TheoryData<string> AvecMotDePasse => new(CasMotDePasse);

    private static string[] Textes(MainViewModel vm) => vm.Formulaire.Champs.Concat(vm.Formulaire.ChampsVariantes).Select(c => c.Code + "=" + c.Texte).ToArray();

    private static MainViewModel Rejouer(string cas)
    {
        using var document = GoldenViewModelTests.Lire(cas);
        Assert.True(document.RootElement.GetProperty("FoyerFictif").GetBoolean());
        return GoldenViewModelTests.Rejouer(document.RootElement.GetProperty("Saisie"));
    }

    private async Task AllerRetour(string cas, ChoixProtection choix, string? motDePasse, ModeProtection modeAttendu)
    {
        Directory.CreateDirectory(Path.Combine(fixture.Dossier, "golden"));
        var chemin = Path.Combine(fixture.Dossier, "golden", $"{cas}-{modeAttendu}.impotsource");
        var compte = new CompteSimule("alice");

        var vm = Rejouer(cas);
        var dialogues = new DialoguesScriptes();
        var document = vm.AttacherDocument(fixture.Stockage(), compte, dialogues);
        dialogues.FichiersAEnregistrer.Enqueue(chemin);
        dialogues.Protections.Enqueue(choix);
        Assert.True(await document.EnregistrerSousAsync(), document.DerniereErreur?.Message);
        Assert.True(File.Exists(chemin));
        Assert.Equal(modeAttendu, document.Mode);

        var neuf = new MainViewModel(Outils.Parametres);
        var dialoguesNeuf = new DialoguesScriptes();
        var documentNeuf = neuf.AttacherDocument(fixture.Stockage(), compte, dialoguesNeuf);
        dialoguesNeuf.FichiersAOuvrir.Enqueue(chemin);
        if (motDePasse is not null)
        {
            dialoguesNeuf.MotsDePasse.Enqueue(motDePasse);
        }

        Assert.True(await documentNeuf.OuvrirAsync(), documentNeuf.DerniereErreur?.Message);

        Assert.Equal(Textes(vm), Textes(neuf));
        Assert.Equal(vm.Etat, neuf.Etat);
        Assert.Equal(vm.MessageEtat, neuf.MessageEtat);
        Assert.Equal(vm.Lignes, neuf.Lignes);
        Assert.Equal(vm.Trace, neuf.Trace);
        Assert.Equal(vm.Erreurs, neuf.Erreurs);
        Assert.Equal(vm.Variantes.Count, neuf.Variantes.Count);
        Assert.Equal(vm.EffetsMarginaux.Count, neuf.EffetsMarginaux.Count);
        Assert.False(documentNeuf.Modifie);
        Assert.Equal(modeAttendu, documentNeuf.Mode);
    }

    [Theory]
    [MemberData(nameof(Rejouables))]
    public async Task Aller_retour_mode_compte_sans_perte_sur_chaque_golden_rejoue(string cas) =>
        await AllerRetour(cas, new ChoixProtection(ModeProtection.CompteWindows, null, null), null, ModeProtection.CompteWindows);

    [Theory]
    [MemberData(nameof(AvecMotDePasse))]
    public async Task Aller_retour_mode_mot_de_passe_sans_perte_sur_quelques_golden(string cas) =>
        await AllerRetour(cas, new ChoixProtection(ModeProtection.MotDePasse, "mot de passe de test", "mot de passe de test"), "mot de passe de test", ModeProtection.MotDePasse);

    [Fact]
    public void Les_golden_rejouables_sont_nombreux()
    {
        // Garde-fou : un théorème sans données ne prouverait rien.
        Assert.True(CasRejouables().Count >= 120);
    }
}
