using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

public class ParametresBaremeValidationTests
{
    private static SourceFiscale S() => new("revenus 2025 / imposition 2026", "CGI art. 197 I-1", "2026-11-28");
    private static ParametreArrondi A() => new(S());
    private static TrancheBareme T(decimal seuil, decimal taux) => new(seuil, taux, S());

    [Fact]
    public void Parametres_valides_acceptes()
        => Assert.Equal(2, new ParametresBareme(new[] { T(0m, 0m), T(10m, 0.5m) }, A()).Tranches.Count);

    [Fact]
    public void Liste_vide_rejetee()
        => Assert.ThrowsAny<ArgumentException>(() => new ParametresBareme(Array.Empty<TrancheBareme>(), A()));

    [Fact]
    public void Liste_nulle_rejetee()
        => Assert.ThrowsAny<ArgumentException>(() => new ParametresBareme(null!, A()));

    [Fact]
    public void Premiere_tranche_non_nulle_rejetee()
        => Assert.ThrowsAny<ArgumentException>(() => new ParametresBareme(new[] { T(1m, 0m) }, A()));

    [Fact]
    public void Seuils_non_strictement_croissants_rejetes()
    {
        Assert.ThrowsAny<ArgumentException>(() => new ParametresBareme(new[] { T(0m, 0m), T(10m, 0.1m), T(10m, 0.2m) }, A()));
        Assert.ThrowsAny<ArgumentException>(() => new ParametresBareme(new[] { T(0m, 0m), T(10m, 0.1m), T(5m, 0.2m) }, A()));
    }

    [Theory]
    [InlineData("-0.01")]
    [InlineData("1.01")]
    public void Taux_hors_0_1_rejete(string taux)
        => Assert.ThrowsAny<ArgumentException>(() =>
            new ParametresBareme(new[] { T(0m, decimal.Parse(taux, System.Globalization.CultureInfo.InvariantCulture)) }, A()));

    [Fact]
    public void Source_nulle_rejetee()
    {
        Assert.ThrowsAny<ArgumentException>(() => new TrancheBareme(0m, 0m, null!));
        Assert.ThrowsAny<ArgumentException>(() => new ParametreArrondi(null!));
    }

    [Fact]
    public void Tranche_nulle_ou_arrondi_nul_rejetes()
    {
        Assert.ThrowsAny<ArgumentException>(() => new ParametresBareme(new TrancheBareme[] { null! }, A()));
        Assert.ThrowsAny<ArgumentException>(() => new ParametresBareme(new[] { T(0m, 0m) }, null!));
    }

    [Theory]
    [InlineData("84578.50", "84579")]
    [InlineData("1597.30", "1597")]
    [InlineData("1597.50", "1598")]
    public void ArrondirImpot_euro_le_plus_proche_et_trace(string impot, string attendu)
    {
        var r = Bareme.ArrondirImpot(decimal.Parse(impot, System.Globalization.CultureInfo.InvariantCulture), A());
        Assert.Equal(decimal.Parse(attendu, System.Globalization.CultureInfo.InvariantCulture), r.Montant);
        Assert.Equal(decimal.Parse(impot, System.Globalization.CultureInfo.InvariantCulture), r.Ligne.Base);
        Assert.Equal(r.Montant, r.Ligne.Montant);
        Assert.Equal("CGI art. 197 I-1", r.Ligne.Reference); // référence portée par le paramètre fourni
    }
}
