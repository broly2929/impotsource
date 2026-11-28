using System.Globalization;
using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

public class BaremeTests
{
    private const string Source = "revenus 2025 / imposition 2026";
    private const string Ref = "CGI art. 197 I-1 ; LF 2026 art. 4 (LEGIARTI000053542636)";

    private static SourceFiscale S(string reference = Ref) => new(Source, reference, "2026-11-28");

    // Barème de test identique aux valeurs sourcées (revenus 2025), construit à la main pour isoler Core de Regles.
    internal static ParametresBareme Parametres() => new(
        new[]
        {
            new TrancheBareme(0m, 0m, S()),
            new TrancheBareme(11_600m, 0.11m, S()),
            new TrancheBareme(29_579m, 0.30m, S()),
            new TrancheBareme(84_577m, 0.41m, S()),
            new TrancheBareme(181_917m, 0.45m, S()),
        },
        new ParametreArrondi(S("CGI art. 1657, 1")));

    // Valeurs CALCULÉES depuis le barème sourcé (pas des exemples officiels) : brut non arrondi -> arrondi.
    [Theory]
    [InlineData("0", "0", "0")]
    [InlineData("11600", "0.00", "0")]
    [InlineData("11601", "0.11", "0")]
    [InlineData("11610", "1.10", "1")]
    [InlineData("20000", "924.00", "924")]
    // seuil 29 579 inclus dans la tranche inférieure (11 %)
    [InlineData("29579", "1977.69", "1978")]
    [InlineData("29580", "1977.99", "1978")]
    // seuil 84 577 inclus dans la tranche inférieure (30 %)
    [InlineData("84577", "18477.09", "18477")]
    [InlineData("84578", "18477.50", "18478")]
    [InlineData("181917", "58386.49", "58386")]
    [InlineData("181918", "58386.94", "58387")]
    [InlineData("1000000", "426523.84", "426524")]
    public void Calculer_valeurs_calculees_depuis_bareme_source(string revenu, string brut, string arrondi)
    {
        var r = Bareme.Calculer(D(revenu), Parametres());
        Assert.Equal(D(brut), r.ImpotParPart);
        Assert.Equal(D(arrondi), r.ImpotArrondiFoyerUnePart);
    }

    [Fact]
    public void Calculer_revenu_negatif_rejete()
        => Assert.Throws<ArgumentOutOfRangeException>(() => Bareme.Calculer(-1m, Parametres()));

    [Fact]
    public void Trace_une_ligne_par_tranche_atteinte_puis_arrondi()
    {
        var r = Bareme.Calculer(30_000m, Parametres());
        Assert.Equal(4, r.Trace.Count); // 3 tranches atteintes + arrondi
        Assert.Equal(11_600m, r.Trace[0].Base);
        Assert.Equal(0m, r.Trace[0].Taux);
        Assert.Equal(17_979m, r.Trace[1].Base);
        Assert.Equal(0.11m, r.Trace[1].Taux);
        Assert.Equal(1_977.69m, r.Trace[1].Montant);
        Assert.Equal(421m, r.Trace[2].Base);
        Assert.Equal(126.30m, r.Trace[2].Montant);
        Assert.All(r.Trace.Take(3), l => Assert.Contains("CGI art. 197 I-1", l.Reference, StringComparison.Ordinal));
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Libelle)));
        var arr = r.Trace[3];
        Assert.Contains("CGI art. 1657", arr.Reference, StringComparison.Ordinal);
        Assert.Equal(2_104m, arr.Montant);
    }

    [Fact]
    public void Trace_revenu_nul_ne_contient_que_larrondi()
    {
        var r = Bareme.Calculer(0m, Parametres());
        Assert.Single(r.Trace);
        Assert.Contains("CGI art. 1657", r.Trace[0].Reference, StringComparison.Ordinal);
    }

    private static decimal D(string s) => decimal.Parse(s, CultureInfo.InvariantCulture);

    // Calcul exact pour un foyer de plusieurs parts, sans division du revenu : seuils mis à l'échelle du nombre de parts.
    [Theory]
    [InlineData("40450", "3", "621.5")]   // 0,11 × 40 450 − 3 828 : un calcul par division donnerait 621,4999…
    [InlineData("40250", "3", "599.5")]
    [InlineData("100000", "2.5", "12759.975")]
    [InlineData("100000", "3", "9311.97")]
    [InlineData("100000", "1.25", "21379.9875")]
    [InlineData("0", "2", "0")]
    public void Impot_du_foyer_exact_sans_division(string revenu, string parts, string attendu)
    {
        var r = Bareme.CalculerPourParts(decimal.Parse(revenu, CultureInfo.InvariantCulture), decimal.Parse(parts, CultureInfo.InvariantCulture), Parametres());
        Assert.Equal(decimal.Parse(attendu, CultureInfo.InvariantCulture), r.ImpotFoyer);
    }

    [Theory]
    [InlineData("50000")]
    [InlineData("84577")]
    [InlineData("200000")]
    public void Une_part_equivaut_au_bareme_par_part(string revenu)
    {
        var rev = decimal.Parse(revenu, CultureInfo.InvariantCulture);
        Assert.Equal(Bareme.Calculer(rev, Parametres()).ImpotParPart, Bareme.CalculerPourParts(rev, 1m, Parametres()).ImpotFoyer);
    }

    [Fact]
    public void Foyer_trace_par_tranche_sans_ligne_d_arrondi()
    {
        var r = Bareme.CalculerPourParts(40_450m, 3m, Parametres());
        Assert.Equal(2, r.Trace.Count);
        Assert.Equal(34_800m, r.Trace[0].Base);   // tranche à 0 % : 3 × 11 600
        Assert.Equal(5_650m, r.Trace[1].Base);    // 40 450 − 3 × 11 600
        Assert.Equal(621.5m, r.Trace.Sum(l => l.Montant));
        Assert.All(r.Trace, l => Assert.DoesNotContain("Arrondi", l.Libelle, StringComparison.Ordinal));
    }

    [Fact]
    public void Foyer_revenu_negatif_ou_parts_non_positives_rejetes()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Bareme.CalculerPourParts(-1m, 1m, Parametres()));
        Assert.Throws<ArgumentOutOfRangeException>(() => Bareme.CalculerPourParts(1m, 0m, Parametres()));
        Assert.Throws<ArgumentNullException>(() => Bareme.CalculerPourParts(1m, 1m, null!));
    }
}
