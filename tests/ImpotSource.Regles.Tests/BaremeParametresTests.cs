using System.Text.RegularExpressions;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Regles.Tests;

public class BaremeParametresTests
{
    private static readonly Regex FormatDate = new(@"^\d{4}-\d{2}-\d{2}$", RegexOptions.CultureInvariant);

    private static IEnumerable<SourceFiscale> Sources(ParametresBareme p)
        => p.Tranches.Select(t => t.Source).Append(p.Arrondi.Source);

    [Fact]
    public void Chaque_entree_porte_millesime_reference_et_date_de_verification()
    {
        var p = FabriqueParametres.Bareme(2025);
        Assert.NotEmpty(p.Tranches);
        foreach (var s in Sources(p))
        {
            Assert.False(string.IsNullOrWhiteSpace(s.Millesime));
            Assert.False(string.IsNullOrWhiteSpace(s.Reference));
            Assert.Matches(FormatDate, s.DateVerification ?? "");
            Assert.True(DateOnly.TryParseExact(s.DateVerification, "yyyy-MM-dd", out _));
        }
    }

    [Fact]
    public void Valeurs_du_bareme_2025_conformes_a_la_fiche()
    {
        var p = FabriqueParametres.Bareme(2025);
        var attendu = new (decimal Seuil, decimal Taux)[]
        {
            (0m, 0m), (11_600m, 0.11m), (29_579m, 0.30m), (84_577m, 0.41m), (181_917m, 0.45m),
        };
        Assert.Equal(attendu.Length, p.Tranches.Count);
        for (var i = 0; i < attendu.Length; i++)
        {
            Assert.Equal(attendu[i].Seuil, p.Tranches[i].SeuilBas);
            Assert.Equal(attendu[i].Taux, p.Tranches[i].Taux);
            Assert.Equal("revenus 2025 / imposition 2026", p.Tranches[i].Source.Millesime);
            Assert.Contains("CGI art. 197 I-1", p.Tranches[i].Source.Reference, StringComparison.Ordinal);
            Assert.Contains("LEGIARTI000053542636", p.Tranches[i].Source.Reference, StringComparison.Ordinal);
            Assert.Equal("2026-11-28", p.Tranches[i].Source.DateVerification);
        }
        Assert.Contains("CGI art. 1657, 1", p.Arrondi.Source.Reference, StringComparison.Ordinal);
        Assert.Equal("2026-11-28", p.Arrondi.Source.DateVerification);
    }

    [Fact]
    public void Millesime_inconnu_rejete()
        => Assert.Throws<ArgumentOutOfRangeException>(() => FabriqueParametres.Bareme(1999));
}
