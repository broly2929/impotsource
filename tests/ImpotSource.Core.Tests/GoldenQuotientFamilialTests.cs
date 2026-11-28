using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>Golden officiels du quotient familial (brochure pratique IR 2026) : impôt avant décote et nombre de parts.</summary>
public class GoldenQuotientFamilialTests
{
    private static string Dossier => Path.Combine(AppContext.BaseDirectory, "Golden", "2025");

    private static IEnumerable<object[]> Liste(string motif)
        => Directory.GetFiles(Dossier, motif).OrderBy(f => f, StringComparer.Ordinal)
            .Select(f => new object[] { Path.GetFileName(f) });

    public static IEnumerable<object[]> FichiersImpot() => Liste("qf-*.json");

    public static IEnumerable<object[]> FichiersParts() => Liste("parts-*.json");

    [Fact]
    public void Golden_presents()
    {
        Assert.Equal(18, FichiersImpot().Count());
        Assert.Equal(3, FichiersParts().Count());
    }

    private static JsonElement Lire(string fichier, JsonDocument[] garde)
    {
        garde[0] = JsonDocument.Parse(File.ReadAllText(Path.Combine(Dossier, fichier)));
        var racine = garde[0].RootElement;
        Assert.True(racine.GetProperty("FoyerFictif").GetBoolean());
        Assert.Equal("revenus 2025 / imposition 2026", racine.GetProperty("Millesime").GetString());
        Assert.False(string.IsNullOrWhiteSpace(racine.GetProperty("Source").GetString()));
        return racine;
    }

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
    [MemberData(nameof(FichiersImpot))]
    public void Impot_avant_decote_egal_au_golden(string fichier)
    {
        var garde = new JsonDocument[1];
        try
        {
            var racine = Lire(fichier, garde);
            var situation = Situation(racine.GetProperty("Situation"));
            var resultat = QuotientFamilial.Calculer(
                racine.GetProperty("RevenuImposable").GetDecimal(), situation, FabriqueParametres.QuotientFamilial(2025));

            Assert.Equal(racine.GetProperty("ImpotAvantDecoteAttendu").GetDecimal(), resultat.ImpotBrut);
            Assert.Equal(racine.GetProperty("NombrePartsAttendu").GetDecimal(), resultat.NombreParts);
            Assert.Equal(racine.GetProperty("Plafonne").GetBoolean(), resultat.Plafonne);

            // Valeurs intermédiaires non arrondies de la fiche (facultatives : absentes quand l'exemple officiel ne les donne pas).
            if (racine.TryGetProperty("ImpotAvecPartsAttendu", out var i))
            {
                Assert.Equal(i.GetDecimal(), resultat.ImpotAvecParts);
            }

            if (racine.TryGetProperty("ImpotReferenceAttendu", out var a))
            {
                Assert.Equal(a.GetDecimal(), resultat.ImpotReference);
            }

            if (racine.TryGetProperty("PlafondAttendu", out var b))
            {
                Assert.Equal(b.GetDecimal(), resultat.Plafond);
            }
        }
        finally
        {
            garde[0]?.Dispose();
        }
    }

    [Theory]
    [MemberData(nameof(FichiersParts))]
    public void Nombre_de_parts_egal_au_golden(string fichier)
    {
        var garde = new JsonDocument[1];
        try
        {
            var racine = Lire(fichier, garde);
            var resultat = Parts.Calculer(Situation(racine.GetProperty("Situation")), FabriqueParametres.QuotientFamilial(2025));
            Assert.Equal(racine.GetProperty("NombrePartsAttendu").GetDecimal(), resultat.NombreParts);
        }
        finally
        {
            garde[0]?.Dispose();
        }
    }
}
