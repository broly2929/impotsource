using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

public class PensionsAlimentairesTests
{
    private static readonly ParametresRevenuImposable Params = ParametresJ4Tests.Parametres();

    private static ResultatPensionsAlimentaires Calc(decimal autres, params PensionEnfantMajeur[] enfants)
        => PensionsAlimentaires.Calculer(enfants, autres, Params);

    // Valeurs CALCULÉES depuis la fiche J4 (CGI art. 156 II 2°, plafond 6 855 €, doublé 13 710 €) : aucun exemple officiel chiffré.
    [Theory]
    [InlineData(5_000, false, 5_000)]
    [InlineData(6_855, false, 6_855)]
    [InlineData(8_000, false, 6_855)]
    [InlineData(8_000, true, 8_000)]
    [InlineData(13_710, true, 13_710)]
    [InlineData(20_000, true, 13_710)]
    [InlineData(0, false, 0)]
    public void Pension_enfant_majeur_plafonnee_NON_SOURCE(int verse, bool double_, int attendu)
        => Assert.Equal(attendu, Calc(0m, new PensionEnfantMajeur(verse, double_)).Total);

    [Fact]
    public void Plafond_applique_par_enfant_et_autres_pensions_sans_plafond_NON_SOURCE()
    {
        var r = Calc(9_000m, new PensionEnfantMajeur(8_000m), new PensionEnfantMajeur(3_000m), new PensionEnfantMajeur(20_000m, true));
        Assert.Equal(6_855m + 3_000m + 13_710m + 9_000m, r.Total);
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
        Assert.Contains(r.Trace, l => l.Montant == 6_855m && l.Reference.Contains("test plafond enfant", StringComparison.Ordinal));
    }

    [Fact]
    public void Aucune_pension_NON_SOURCE()
        => Assert.Equal(0m, Calc(0m).Total);

    [Fact]
    public void Arguments_nuls_rejetes()
    {
        Assert.Throws<ArgumentNullException>(() => PensionsAlimentaires.Calculer(null!, 0m, Params));
        Assert.Throws<ArgumentNullException>(() => PensionsAlimentaires.Calculer(Array.Empty<PensionEnfantMajeur>(), 0m, null!));
    }

    [Fact]
    public void Plafond_double_cite_aussi_la_reference_du_coefficient_NON_SOURCE()
    {
        var r = Calc(0m, new PensionEnfantMajeur(8_000m, true), new PensionEnfantMajeur(8_000m));
        var coefficient = Params.CoefficientPlafondEnfantMarieOuChargeDeFamille.Source.Reference;
        var double_ = Assert.Single(r.Trace, l => l.Libelle.Contains("doublé", StringComparison.Ordinal));
        Assert.Contains(coefficient, double_.Reference, StringComparison.Ordinal);
        var simple = Assert.Single(r.Trace, l => l.Libelle.Contains("enfant majeur 2", StringComparison.Ordinal));
        Assert.DoesNotContain(coefficient, simple.Reference, StringComparison.Ordinal);
    }
}
