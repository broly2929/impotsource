using System.Globalization;
using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

public class GoldenBaremeTests
{
    public static IEnumerable<object[]> Fichiers()
    {
        var dossier = Path.Combine(AppContext.BaseDirectory, "Golden", "2025");
        return Directory.GetFiles(dossier, "bareme-*.json").OrderBy(f => f, StringComparer.Ordinal)
            .Select(f => new object[] { Path.GetFileName(f) });
    }

    [Fact]
    public void Golden_presents()
        => Assert.True(Fichiers().Count() >= 7);

    [Theory]
    [MemberData(nameof(Fichiers))]
    public void Impot_brut_egal_au_golden(string fichier)
    {
        var json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Golden", "2025", fichier));
        using var doc = JsonDocument.Parse(json);
        var racine = doc.RootElement;
        Assert.True(racine.GetProperty("FoyerFictif").GetBoolean());
        Assert.Equal(1, racine.GetProperty("NombreParts").GetDecimal());
        Assert.False(string.IsNullOrWhiteSpace(racine.GetProperty("Source").GetString()));
        var revenu = racine.GetProperty("RevenuImposable").GetDecimal();
        var attendu = racine.GetProperty("ImpotBrutAttendu").GetDecimal();

        var parametres = FabriqueParametres.Bareme(2025);
        var resultat = Bareme.Calculer(revenu, parametres);

        Assert.Equal(attendu, resultat.ImpotArrondiFoyerUnePart);
    }
}
