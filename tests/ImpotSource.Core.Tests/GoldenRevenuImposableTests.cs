using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>Golden officiels des déductions (brochure pratique IR 2026) : PER (exemple E1, BR-CHG p. 233-234) et arrondi du revenu imposable (E4, BR-CALC p. 372).</summary>
public class GoldenRevenuImposableTests
{
    private static string Dossier => Path.Combine(AppContext.BaseDirectory, "Golden", "2025");

    private static IEnumerable<object[]> Liste(string motif)
        => Directory.GetFiles(Dossier, motif).OrderBy(f => f, StringComparer.Ordinal)
            .Select(f => new object[] { Path.GetFileName(f) });

    public static IEnumerable<object[]> FichiersPer() => Liste("per-*.json");

    public static IEnumerable<object[]> FichiersArrondi() => Liste("arrondi-193-*.json");

    [Fact]
    public void Golden_presents()
    {
        Assert.Equal(2, FichiersPer().Count());
        Assert.Single(FichiersArrondi());
    }

    private static JsonElement Lire(string fichier, out JsonDocument document)
    {
        document = JsonDocument.Parse(File.ReadAllText(Path.Combine(Dossier, fichier)));
        var racine = document.RootElement;
        Assert.True(racine.GetProperty("FoyerFictif").GetBoolean());
        Assert.Equal("revenus 2025 / imposition 2026", racine.GetProperty("Millesime").GetString());
        var source = racine.GetProperty("Source").GetString();
        Assert.Contains("brochure pratique IR 2026", source, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("p. ", source, StringComparison.Ordinal);
        Assert.Contains("https://www.impots.gouv.fr/", source, StringComparison.Ordinal);
        Assert.Contains("consultée le 2026-11-28", source, StringComparison.Ordinal);
        return racine;
    }

    private static VersementsPer Versements(JsonElement e)
        => new(
            e.GetProperty("Cotisations").GetDecimal(), e.GetProperty("PlafondAnnee").GetDecimal(), e.GetProperty("NonUtilisesN1").GetDecimal(),
            e.GetProperty("NonUtilisesN2").GetDecimal(), e.GetProperty("NonUtilisesN3").GetDecimal());

    [Theory]
    [MemberData(nameof(FichiersPer))]
    public void Per_egal_au_golden(string fichier)
    {
        var racine = Lire(fichier, out var document);
        using (document)
        {
            var mutualisation = racine.GetProperty("Mutualisation").GetBoolean();
            var r = EpargneRetraite.Calculer(Versements(racine.GetProperty("Declarant1")), Versements(racine.GetProperty("Declarant2")), mutualisation);
            Assert.Equal(racine.GetProperty("DeductionTotaleAttendue").GetDecimal(), r.Total);
            if (mutualisation)
            {
                Assert.Null(r.DeductionDeclarant1);
                Assert.Null(r.DeductionDeclarant2);
            }
            else
            {
                Assert.Equal(racine.GetProperty("DeductionDeclarant1Attendue").GetDecimal(), r.DeductionDeclarant1);
                Assert.Equal(racine.GetProperty("DeductionDeclarant2Attendue").GetDecimal(), r.DeductionDeclarant2);
            }
        }
    }

    [Theory]
    [MemberData(nameof(FichiersArrondi))]
    public void Arrondi_du_revenu_imposable_egal_au_golden(string fichier)
    {
        var racine = Lire(fichier, out var document);
        using (document)
        {
            var parametres = FabriqueParametres.RevenuImposable(2025);
            var cas = racine.GetProperty("Cas");
            Assert.Equal(3, cas.GetArrayLength());
            foreach (var c in cas.EnumerateArray())
            {
                Assert.Equal(c.GetProperty("Attendu").GetDecimal(), RevenuImposable.Arrondir(c.GetProperty("Entree").GetDecimal(), parametres).Montant);
            }
        }
    }
}
