using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

/// <summary>Invariants des paramètres des revenus catégoriels J5, construits à la main (Core isolé de Regles).</summary>
public class ParametresJ5Tests
{
    private static ParametreFiscal P(decimal v) => new(v, new SourceFiscale("revenus 2025 / imposition 2026", "test J5", "2026-11-28"));

    [Fact]
    public void Parametres_valides_acceptes()
    {
        Assert.Equal(0.128m, new ParametresRcm(P(0.128m), P(0.4m)).TauxPfu.Valeur);
        Assert.Equal(0m, new ParametresPlusValues(P(0m)).TauxAbattementAuPfu.Valeur);
        Assert.Equal(15_000m, new ParametresFoncier(P(15_000m), P(0.3m), P(21_400m)).SeuilMicro.Valeur);
        Assert.Equal(0.068m, new ParametresPrelevementsSociaux(P(0.106m), P(0.092m), P(0.005m), P(0.075m), P(0.068m)).TauxCsgDeductible.Valeur);
        Assert.Equal(1m, new ParametresRfr(P(1m)).CoefficientReintegrationAbattements.Valeur);
    }

    [Fact]
    public void Parametres_incoherents_rejetes()
    {
        Assert.ThrowsAny<ArgumentException>(() => new ParametresRcm(P(0m), P(0.4m)));
        Assert.ThrowsAny<ArgumentException>(() => new ParametresRcm(P(0.128m), P(1m)));
        Assert.ThrowsAny<ArgumentException>(() => new ParametresPlusValues(P(0.1m)));
        Assert.ThrowsAny<ArgumentException>(() => new ParametresFoncier(P(0m), P(0.3m), P(21_400m)));
        Assert.ThrowsAny<ArgumentException>(() => new ParametresFoncier(P(15_000m), P(1m), P(21_400m)));
        Assert.ThrowsAny<ArgumentException>(() => new ParametresFoncier(P(15_000m), P(0.3m), P(0m)));
        Assert.ThrowsAny<ArgumentException>(() => new ParametresPrelevementsSociaux(P(0.106m), P(0.092m), P(0.005m), P(0.075m), P(0.1m)));
        Assert.ThrowsAny<ArgumentException>(() => new ParametresPrelevementsSociaux(P(0.106m), P(0.05m), P(0.005m), P(0.075m), P(0.068m)));
        Assert.ThrowsAny<ArgumentException>(() => new ParametresRfr(P(0m)));
        Assert.ThrowsAny<ArgumentException>(() => new ParametresRfr(P(1.1m)));
    }

    [Fact]
    public void Parametre_nul_rejete()
    {
        Assert.Throws<ArgumentNullException>(() => new ParametresRcm(null!, P(0.4m)));
        Assert.Throws<ArgumentNullException>(() => new ParametresPlusValues(null!));
        Assert.Throws<ArgumentNullException>(() => new ParametresRfr(null!));
        Assert.Throws<ArgumentNullException>(() => new ParametresCategories(null!, null!, null!, null!, null!));
    }
}
