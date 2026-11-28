using System.Text.RegularExpressions;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Regles.Tests;

/// <summary>Valeurs et sources des paramètres 2025 des abattements et déductions (fiche J4 du verificateur-fiscal).</summary>
public class AbattementsDeductionsParametresTests
{
    private static readonly Regex FormatDate = new(@"^\d{4}-\d{2}-\d{2}$", RegexOptions.CultureInvariant);
    private const string Mill = "revenus 2025 / imposition 2026";

    private static void SourceComplete(string nom, ParametreFiscal v, string article)
    {
        Assert.Equal(Mill, v.Source.Millesime);
        Assert.False(string.IsNullOrWhiteSpace(v.Source.Reference), nom);
        Assert.Matches(FormatDate, v.Source.DateVerification);
        Assert.True(DateOnly.TryParseExact(v.Source.DateVerification, "yyyy-MM-dd", out _), nom);
        Assert.Equal("2026-11-28", v.Source.DateVerification);
        Assert.Contains("LEGIARTI", v.Source.Reference, StringComparison.Ordinal);
        Assert.Contains(article, v.Source.Reference, StringComparison.Ordinal);
        Assert.Contains("brochure pratique IR 2026", v.Source.Reference, StringComparison.Ordinal);
        Assert.Contains("p. ", v.Source.Reference, StringComparison.Ordinal);
        Assert.DoesNotContain("BOFiP", v.Source.Reference, StringComparison.Ordinal);
    }

    [Fact]
    public void Valeurs_2025()
    {
        var p = FabriqueParametres.RevenuImposable(2025);
        Assert.Equal(0.10m, p.TauxDeductionSalaires.Valeur);
        Assert.Equal(509m, p.MinimumDeductionSalaires.Valeur);
        Assert.Equal(14_555m, p.PlafondDeductionSalaires.Valeur);
        Assert.Equal(0.10m, p.TauxAbattementPensions.Valeur);
        Assert.Equal(454m, p.MinimumAbattementPensions.Valeur);
        Assert.Equal(4_439m, p.PlafondAbattementPensions.Valeur);
        Assert.Equal(2_822m, p.AbattementSpecialMontant1.Valeur);
        Assert.Equal(17_670m, p.AbattementSpecialSeuil1.Valeur);
        Assert.Equal(1_411m, p.AbattementSpecialMontant2.Valeur);
        Assert.Equal(28_430m, p.AbattementSpecialSeuil2.Valeur);
        Assert.Equal(6_855m, p.PlafondPensionEnfantMajeur.Valeur);
        Assert.Equal(2m, p.CoefficientPlafondEnfantMarieOuChargeDeFamille.Valeur);
    }

    [Fact]
    public void Sources_completes_et_articles()
    {
        var p = FabriqueParametres.RevenuImposable(2025);
        foreach (var (nom, v) in new[] { ("taux", p.TauxDeductionSalaires), ("min", p.MinimumDeductionSalaires), ("plafond", p.PlafondDeductionSalaires) })
        {
            SourceComplete(nom, v, "83 3°");
        }

        foreach (var (nom, v) in new[] { ("taux", p.TauxAbattementPensions), ("min", p.MinimumAbattementPensions), ("plafond", p.PlafondAbattementPensions) })
        {
            SourceComplete(nom, v, "158 5 a");
        }

        foreach (var (nom, v) in new[]
        {
            ("m1", p.AbattementSpecialMontant1), ("s1", p.AbattementSpecialSeuil1),
            ("m2", p.AbattementSpecialMontant2), ("s2", p.AbattementSpecialSeuil2),
        })
        {
            SourceComplete(nom, v, "157 bis");
        }

        SourceComplete("plafondEnfant", p.PlafondPensionEnfantMajeur, "156 II 2°");
        SourceComplete("coefficientEnfant", p.CoefficientPlafondEnfantMarieOuChargeDeFamille, "156 II 2°");
        Assert.Contains("196 B", p.PlafondPensionEnfantMajeur.Source.Reference, StringComparison.Ordinal);
        Assert.Contains("loi n° 2026-103", p.PlafondPensionEnfantMajeur.Source.Reference, StringComparison.Ordinal);
        Assert.Contains("décret n° 2026-562", p.MinimumDeductionSalaires.Source.Reference, StringComparison.Ordinal);
    }

    [Fact]
    public void Arrondi_art_193_source()
    {
        var a = FabriqueParametres.RevenuImposable(2025).Arrondi;
        Assert.Equal(Mill, a.Source.Millesime);
        Assert.Contains("CGI art. 193", a.Source.Reference, StringComparison.Ordinal);
        Assert.Contains("LEGIARTI000051213183", a.Source.Reference, StringComparison.Ordinal);
        Assert.Equal("2026-11-28", a.Source.DateVerification);
    }

    [Fact]
    public void Millesime_sans_parametres_rejete()
        => Assert.Throws<ArgumentOutOfRangeException>(() => FabriqueParametres.RevenuImposable(2019));
}
