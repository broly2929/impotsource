using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

/// <summary>Construction des paramètres de test (valeurs de la fiche J2, revenus 2025) et validation de leurs invariants.</summary>
public class ParametresQuotientFamilialTests
{
    private static SourceFiscale S() => new("revenus 2025 / imposition 2026", "CGI art. 194 (test)", "2026-11-28");

    private static ParametreFiscal P(decimal v) => new(v, S());

    internal static ParametresQuotientFamilial Parametres(
        decimal plafondDemiPart = 1_807m, decimal coefficientRa = 0.5m, decimal partsSeul = 1m)
        => new(
            BaremeTests.Parametres(),
            P(partsSeul), P(2m), P(0.5m), P(1m), P(coefficientRa), P(0.5m), P(1m), P(0.5m), P(0.25m), new ParametreFiscal(0.5m, new SourceFiscale("revenus 2025 / imposition 2026", "CGI art. 195 (test)", "2026-11-28")),
            P(plafondDemiPart), P(4_262m), P(1_079m), P(1_801m), P(2_011m));

    [Fact]
    public void Parametres_valides_acceptes()
        => Assert.Equal(1_807m, Parametres().PlafondDemiPart.Valeur);

    [Fact]
    public void Bareme_nul_rejete()
        => Assert.Throws<ArgumentNullException>(() => new ParametresQuotientFamilial(
            null!, P(1m), P(2m), P(0.5m), P(1m), P(0.5m), P(0.5m), P(1m), P(0.5m), P(0.25m), P(0.5m),
            P(1_807m), P(4_262m), P(1_079m), P(1_801m), P(2_011m)));

    [Fact]
    public void Parametre_nul_rejete()
        => Assert.Throws<ArgumentNullException>(() => new ParametresQuotientFamilial(
            BaremeTests.Parametres(), P(1m), P(2m), P(0.5m), P(1m), P(0.5m), P(0.5m), P(1m), P(0.5m), P(0.25m), P(0.5m),
            P(1_807m), P(4_262m), null!, P(1_801m), P(2_011m)));

    [Fact]
    public void Plafond_negatif_rejete()
        => Assert.ThrowsAny<ArgumentException>(() => Parametres(plafondDemiPart: -1m));

    [Theory]
    [InlineData(0)]
    [InlineData(1.5)]
    [InlineData(-0.5)]
    public void Coefficient_residence_alternee_hors_zero_un_rejete(double valeur)
        => Assert.ThrowsAny<ArgumentException>(() => Parametres(coefficientRa: (decimal)valeur));

    [Fact]
    public void Parts_de_base_nulles_rejetees()
        => Assert.ThrowsAny<ArgumentException>(() => Parametres(partsSeul: 0m));
}
