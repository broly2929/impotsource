using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

public class AbattementSpecialTests
{
    private static readonly ParametresRevenuImposable Params = ParametresJ4Tests.Parametres();

    // Valeurs CALCULÉES depuis les paramètres sourcés de la fiche J4 (CGI art. 157 bis) : aucun exemple officiel chiffré.
    [Theory]
    [InlineData(0, 1, 0)]          // limité au revenu net global
    [InlineData(2_000, 1, 2_000)]  // limité au revenu net global
    [InlineData(4_000, 2, 4_000)]  // doublement limité au revenu net global
    [InlineData(17_670, 1, 2_822)] // seuil 1 inclus
    [InlineData(17_671, 1, 1_411)]
    [InlineData(28_430, 1, 1_411)] // seuil 2 inclus
    [InlineData(28_431, 1, 0)]
    [InlineData(17_670, 2, 5_644)] // doublement
    [InlineData(20_000, 2, 2_822)]
    [InlineData(28_431, 2, 0)]
    [InlineData(10_000, 0, 0)]     // aucun déclarant éligible
    public void Abattement_special_NON_SOURCE(int revenuNetGlobal, int eligibles, int attendu)
    {
        var r = AbattementSpecial.Calculer(revenuNetGlobal, eligibles, Params);
        Assert.Equal(attendu, r.Abattement);
        Assert.NotEmpty(r.Trace);
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
    }

    [Fact]
    public void Entrees_invalides_rejetees()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => AbattementSpecial.Calculer(1_000m, 3, Params));
        Assert.Throws<ArgumentOutOfRangeException>(() => AbattementSpecial.Calculer(1_000m, -1, Params));
        Assert.Throws<ArgumentOutOfRangeException>(() => AbattementSpecial.Calculer(-1m, 1, Params));
        Assert.Throws<ArgumentNullException>(() => AbattementSpecial.Calculer(1_000m, 1, null!));
    }

    [Fact]
    public void Trace_sans_nombre_de_beneficiaires_dans_la_colonne_taux_NON_SOURCE()
    {
        var r = AbattementSpecial.Calculer(20_000m, 2, Params);
        Assert.All(r.Trace, l => Assert.Equal(0m, l.Taux));
        Assert.Contains(r.Trace, l => l.Libelle.Contains("2 ", StringComparison.Ordinal) && l.Montant == 2_822m);
    }
}
