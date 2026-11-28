using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Golden officiels de la décote (brochure pratique IR 2026). D1 et D16 : décote seule, à partir de l'impôt avant décote donné ;
/// les autres : de bout en bout (barème, quotient familial, décote) à partir du revenu imposable.
/// </summary>
public class GoldenDecoteTests
{
    private static string Dossier => Path.Combine(AppContext.BaseDirectory, "Golden", "2025");

    public static IEnumerable<object[]> Fichiers()
        => Directory.GetFiles(Dossier, "decote-*.json").OrderBy(f => f, StringComparer.Ordinal)
            .Select(f => new object[] { Path.GetFileName(f) });

    [Fact]
    public void Golden_presents()
        => Assert.Equal(16, Fichiers().Count());

    private static SituationFoyer Situation(JsonElement s)
        => new(
            Enum.Parse<SituationFamiliale>(s.GetProperty("Situation").GetString()!),
            s.GetProperty("EnfantsExclusifs").GetInt32(),
            s.GetProperty("EnfantsResidenceAlternee").GetInt32(),
            s.GetProperty("InvalidesExclusifs").GetInt32(),
            s.GetProperty("InvalidesResidenceAlternee").GetInt32(),
            s.GetProperty("CaseT").GetBoolean(),
            s.GetProperty("CaseL").GetBoolean(),
            Enum.Parse<ConditionPersonnelle>(s.GetProperty("ConditionDeclarant").GetString()!),
            Enum.Parse<ConditionPersonnelle>(s.GetProperty("ConditionConjoint").GetString()!));

    [Theory]
    [MemberData(nameof(Fichiers))]
    public void Impot_apres_decote_egal_au_golden(string fichier)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(Dossier, fichier)));
        var racine = document.RootElement;
        Assert.True(racine.GetProperty("FoyerFictif").GetBoolean());
        Assert.Equal("revenus 2025 / imposition 2026", racine.GetProperty("Millesime").GetString());
        Assert.False(string.IsNullOrWhiteSpace(racine.GetProperty("Source").GetString()));

        var situation = Situation(racine.GetProperty("Situation"));
        var avant = racine.GetProperty("ImpotAvantDecoteAttendu").GetDecimal();
        var parametres = FabriqueParametres.Impot(2025);

        ResultatDecote decote;
        if (racine.TryGetProperty("RevenuImposable", out var revenu))
        {
            var bout = ImpotBrut.Calculer(revenu.GetDecimal(), situation, parametres);
            Assert.Equal(avant, bout.ImpotAvantDecote);
            Assert.Equal(racine.GetProperty("ImpotApresDecoteAttendu").GetDecimal(), bout.ImpotApresDecote);
            decote = bout.Decote;
        }
        else
        {
            decote = Decote.Calculer(avant, situation, parametres.Decote);
            Assert.Equal(racine.GetProperty("ImpotApresDecoteAttendu").GetDecimal(), decote.ImpotApresDecote);
        }

        Assert.Equal(avant, decote.ImpotAvantDecote);
        // Les golden figés portent la décote brute (non arrondie) de la brochure ; le moteur arrondit la décote à l'euro avant
        // soustraction (V08, CGI art. 1657 1) : on compare donc la décote arrondie (0,50 compté pour 1) du golden.
        var decoteAttendue = Math.Round(racine.GetProperty("DecoteAttendue").GetDecimal(), 0, MidpointRounding.AwayFromZero);
        Assert.Equal(decoteAttendue, decote.Decote);
        Assert.Equal(racine.GetProperty("ImpotApresDecoteAttendu").GetDecimal(), decote.ImpotApresDecote);
    }
}
