using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Golden issus du simulateur officiel impots.gouv.fr (URL et date de consultation dans la source).
/// <c>simulateur-qf-*</c> : niveau quotient familial, à partir du revenu imposable affiché par le simulateur.
/// </summary>
public class GoldenSimulateurTests
{
    private static string Dossier => Path.Combine(AppContext.BaseDirectory, "Golden", "2025");

    public static IEnumerable<object[]> FichiersQuotientFamilial()
        => Directory.GetFiles(Dossier, "simulateur-qf-*.json").OrderBy(f => f, StringComparer.Ordinal)
            .Select(f => new object[] { Path.GetFileName(f) });

    [Fact]
    public void Golden_presents() => Assert.NotEmpty(FichiersQuotientFamilial());

    [Theory]
    [MemberData(nameof(FichiersQuotientFamilial))]
    public void Quotient_familial_egal_au_simulateur(string fichier)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(Dossier, fichier)));
        var racine = document.RootElement;
        Assert.True(racine.GetProperty("FoyerFictif").GetBoolean());
        Assert.Equal("revenus 2025 / imposition 2026", racine.GetProperty("Millesime").GetString());
        var source = racine.GetProperty("Source").GetString();
        Assert.Contains("simulateur-ir-ifi.impots.gouv.fr", source, StringComparison.Ordinal);
        Assert.Contains("consulté le", source, StringComparison.Ordinal);

        var s = racine.GetProperty("Situation");
        var situation = new SituationFoyer(
            Enum.Parse<SituationFamiliale>(s.GetProperty("Situation").GetString()!),
            s.GetProperty("EnfantsExclusifs").GetInt32(),
            s.GetProperty("EnfantsResidenceAlternee").GetInt32(),
            s.GetProperty("InvalidesExclusifs").GetInt32(),
            s.GetProperty("InvalidesResidenceAlternee").GetInt32(),
            s.GetProperty("CaseT").GetBoolean(),
            s.GetProperty("CaseL").GetBoolean(),
            Enum.Parse<ConditionPersonnelle>(s.GetProperty("ConditionDeclarant").GetString()!),
            Enum.Parse<ConditionPersonnelle>(s.GetProperty("ConditionConjoint").GetString()!));
        var parametres = FabriqueParametres.Impot(2025);

        var resultat = ImpotBrut.Calculer(racine.GetProperty("RevenuImposable").GetDecimal(), situation, parametres);
        var qf = resultat.QuotientFamilial;

        // Droits simples du simulateur : impôt après plafonnement, avant réduction complémentaire, arrondi à l'euro.
        var droitsSimples = Bareme.ArrondirImpot(
            qf.ImpotAvantArrondi + qf.ReductionComplementaire, parametres.QuotientFamilial.Bareme.Arrondi).Montant;
        Assert.Equal(racine.GetProperty("NombrePartsAttendu").GetDecimal(), qf.NombreParts);
        Assert.Equal(racine.GetProperty("DroitsSimplesAttendu").GetDecimal(), droitsSimples);
        Assert.Equal(racine.GetProperty("ReductionComplementaireAttendue").GetDecimal(), qf.ReductionComplementaire);
        Assert.Equal(racine.GetProperty("ImpotAttendu").GetDecimal(), resultat.ImpotApresDecote);
    }

    public static IEnumerable<object[]> FichiersFoyer()
        => Directory.GetFiles(Dossier, "simulateur-foyer-*.json").OrderBy(f => f, StringComparer.Ordinal)
            .Select(f => new object[] { Path.GetFileName(f) });

    [Fact]
    public void Golden_foyer_presents() => Assert.NotEmpty(FichiersFoyer());

    /// <summary><c>simulateur-foyer-*</c> : de bout en bout depuis la déclaration (cases) jusqu'à l'impôt avant crédits.</summary>
    [Theory]
    [MemberData(nameof(FichiersFoyer))]
    public void Foyer_de_bout_en_bout_egal_au_simulateur(string fichier)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(Dossier, fichier)));
        var racine = document.RootElement;
        Assert.True(racine.GetProperty("FoyerFictif").GetBoolean());
        Assert.Equal("revenus 2025 / imposition 2026", racine.GetProperty("Millesime").GetString());
        var source = racine.GetProperty("Source").GetString();
        Assert.Contains("simulateur-ir-ifi.impots.gouv.fr", source, StringComparison.Ordinal);
        Assert.Contains("consulté le", source, StringComparison.Ordinal);

        var s = racine.GetProperty("Situation");
        var situation = new SituationFoyer(
            Enum.Parse<SituationFamiliale>(s.GetProperty("Situation").GetString()!),
            s.GetProperty("EnfantsExclusifs").GetInt32(),
            s.GetProperty("EnfantsResidenceAlternee").GetInt32(),
            s.GetProperty("InvalidesExclusifs").GetInt32(),
            s.GetProperty("InvalidesResidenceAlternee").GetInt32(),
            s.GetProperty("CaseT").GetBoolean(),
            s.GetProperty("CaseL").GetBoolean(),
            Enum.Parse<ConditionPersonnelle>(s.GetProperty("ConditionDeclarant").GetString()!),
            Enum.Parse<ConditionPersonnelle>(s.GetProperty("ConditionConjoint").GetString()!));
        var d1 = racine.GetProperty("Declarant1");
        var foyer = new Foyer(situation, new RevenusPersonne(Salaires: d1.GetProperty("Salaires").GetDecimal()));
        var parametres = FabriqueParametres.Impot(2025);

        var resultat = ImpotBrut.Calculer(foyer, parametres, FabriqueParametres.RevenuImposable(2025));
        var qf = resultat.Impot.QuotientFamilial;

        Assert.Equal(racine.GetProperty("RevenuBrutGlobalAttendu").GetDecimal(), resultat.RevenuImposable.RevenuBrutGlobal);
        Assert.Equal(racine.GetProperty("RevenuImposableAttendu").GetDecimal(), resultat.RevenuImposable.RevenuImposable);
        var droitsSimples = Bareme.ArrondirImpot(
            qf.ImpotAvantArrondi + qf.ReductionComplementaire, parametres.QuotientFamilial.Bareme.Arrondi).Montant;
        Assert.Equal(racine.GetProperty("NombrePartsAttendu").GetDecimal(), qf.NombreParts);
        Assert.Equal(racine.GetProperty("DroitsSimplesAttendu").GetDecimal(), droitsSimples);
        Assert.Equal(racine.GetProperty("ReductionComplementaireAttendue").GetDecimal(), qf.ReductionComplementaire);
        Assert.Equal(racine.GetProperty("ImpotAttendu").GetDecimal(), resultat.Impot.ImpotApresDecote);
    }
}
