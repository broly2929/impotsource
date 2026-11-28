using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

public class AbattementPensionsTests
{
    private static readonly ParametresRevenuImposable Params = ParametresJ4Tests.Parametres();

    // Valeurs CALCULÉES depuis les paramètres sourcés de la fiche J4 (CGI art. 158 5 a) : aucun exemple officiel chiffré.
    [Theory]
    [InlineData(2_000, 454)]    // 10 % = 200 < 454 : minimum
    [InlineData(300, 300)]      // minimum limité au montant de la pension
    [InlineData(10_000, 1_000)]
    [InlineData(4_545, 455)]    // 454,50 compté pour 455
    [InlineData(4_544, 454)]    // 454,40 arrondi à 454
    [InlineData(50_000, 5_000)] // l'abattement individuel n'est pas plafonné ici (plafond du FOYER)
    [InlineData(0, 0)]
    public void Abattement_individuel_NON_SOURCE(int pensions, int attendu)
    {
        var r = AbattementPensions.Individuel("Déclarant 1", pensions, Params);
        Assert.Equal(attendu, r.Abattement);
        Assert.Equal(pensions, r.Pensions);
        Assert.StartsWith("Déclarant 1 — ", r.Trace[0].Libelle, StringComparison.Ordinal);
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
    }

    private static ResultatAbattementPensionsFoyer Foyer(params int[] pensions)
        => AbattementPensions.Foyer(
            pensions.Select((p, i) => AbattementPensions.Individuel($"Personne {i + 1}", p, Params)).ToArray(), Params);

    [Fact]
    public void Un_pensionne_sous_le_plafond_foyer_NON_SOURCE()
    {
        var r = Foyer(20_000);
        Assert.Equal(2_000m, r.Abattement);
        Assert.Equal(18_000m, r.PensionsNettes);
    }

    [Fact]
    public void Un_pensionne_au_dela_du_plafond_foyer_NON_SOURCE()
    {
        var r = Foyer(50_000); // 5 000 > 4 439
        Assert.Equal(5_000m, r.SommeAbattementsIndividuels);
        Assert.Equal(4_439m, r.Abattement);
        Assert.Equal(45_561m, r.PensionsNettes);
    }

    [Fact]
    public void Plafond_4439_atteint_a_deux_pensionnes_NON_SOURCE()
    {
        var r = Foyer(30_000, 30_000); // 3 000 + 3 000 = 6 000 > 4 439
        Assert.Equal(60_000m, r.PensionsBrutes);
        Assert.Equal(6_000m, r.SommeAbattementsIndividuels);
        Assert.Equal(4_439m, r.Abattement);
        Assert.Equal(55_561m, r.PensionsNettes);
        Assert.Contains(r.Trace, l => l.Reference.Contains("test plafond", StringComparison.Ordinal) && l.Montant == 4_439m);
    }

    [Fact]
    public void Deux_pensionnes_sous_le_plafond_foyer_NON_SOURCE()
    {
        var r = Foyer(20_000, 10_000);
        Assert.Equal(3_000m, r.Abattement);
        Assert.Equal(27_000m, r.PensionsNettes);
    }

    [Fact]
    public void Aucun_pensionne_NON_SOURCE()
    {
        var r = Foyer(0, 0);
        Assert.Equal(0m, r.Abattement);
        Assert.Equal(0m, r.PensionsNettes);
    }

    [Fact]
    public void Arguments_nuls_rejetes()
    {
        Assert.Throws<ArgumentNullException>(() => AbattementPensions.Individuel("x", 1m, null!));
        Assert.Throws<ArgumentNullException>(() => AbattementPensions.Foyer(null!, Params));
    }

    [Theory]
    [InlineData(44_380, 4_438)] // 10 % = 4 438 < 4 439
    [InlineData(44_390, 4_439)] // 10 % = 4 439 = plafond
    [InlineData(44_400, 4_439)] // 10 % = 4 440 plafonné à 4 439
    public void Bornes_du_plafond_foyer_pour_un_pensionne_NON_SOURCE(int pensions, int attendu)
    {
        var r = Foyer(pensions);
        Assert.Equal(attendu, r.Abattement);
        Assert.Equal(pensions - attendu, r.PensionsNettes);
    }
}
