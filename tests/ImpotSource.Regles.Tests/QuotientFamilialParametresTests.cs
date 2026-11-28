using System.Text.RegularExpressions;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Regles.Tests;

public class QuotientFamilialParametresTests
{
    private static readonly Regex FormatDate = new(@"^\d{4}-\d{2}-\d{2}$", RegexOptions.CultureInvariant);
    private const string Mill = "revenus 2025 / imposition 2026";

    private static IEnumerable<(string Nom, ParametreFiscal P)> Tous(ParametresQuotientFamilial p) => new[]
    {
        (nameof(p.PartsCelibataireDivorceVeuf), p.PartsCelibataireDivorceVeuf),
        (nameof(p.PartsMarieOuPacse), p.PartsMarieOuPacse),
        (nameof(p.MajorationEnfantRang1Et2), p.MajorationEnfantRang1Et2),
        (nameof(p.MajorationEnfantRang3EtPlus), p.MajorationEnfantRang3EtPlus),
        (nameof(p.CoefficientResidenceAlternee), p.CoefficientResidenceAlternee),
        (nameof(p.DemiPartEnfantInvalide), p.DemiPartEnfantInvalide),
        (nameof(p.PartSupplementaireVeuf), p.PartSupplementaireVeuf),
        (nameof(p.MajorationCaseT), p.MajorationCaseT),
        (nameof(p.MajorationCaseTResidenceAlterneeSeule), p.MajorationCaseTResidenceAlterneeSeule),
        (nameof(p.DemiPartArticle195), p.DemiPartArticle195),
        (nameof(p.PlafondDemiPart), p.PlafondDemiPart),
        (nameof(p.PlafondParentIsolePremierePart), p.PlafondParentIsolePremierePart),
        (nameof(p.PlafondCaseL), p.PlafondCaseL),
        (nameof(p.ReductionDemiPartInvaliditeAncienCombattant), p.ReductionDemiPartInvaliditeAncienCombattant),
        (nameof(p.ReductionVeufAvecEnfants), p.ReductionVeufAvecEnfants),
    };

    [Fact]
    public void Chaque_parametre_porte_millesime_reference_et_date_de_verification()
    {
        var p = FabriqueParametres.QuotientFamilial(2025);
        Assert.Equal(15, Tous(p).Count());
        foreach (var (nom, v) in Tous(p))
        {
            Assert.Equal(Mill, v.Source.Millesime);
            Assert.False(string.IsNullOrWhiteSpace(v.Source.Reference), nom);
            Assert.Matches(FormatDate, v.Source.DateVerification);
            Assert.True(DateOnly.TryParseExact(v.Source.DateVerification, "yyyy-MM-dd", out _), nom);
            Assert.Equal("2026-11-28", v.Source.DateVerification);
            Assert.DoesNotContain("BOFiP", v.Source.Reference, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Valeurs_2025_conformes_a_la_fiche()
    {
        var p = FabriqueParametres.QuotientFamilial(2025);
        Assert.Equal(1m, p.PartsCelibataireDivorceVeuf.Valeur);
        Assert.Equal(2m, p.PartsMarieOuPacse.Valeur);
        Assert.Equal(0.5m, p.MajorationEnfantRang1Et2.Valeur);
        Assert.Equal(1m, p.MajorationEnfantRang3EtPlus.Valeur);
        Assert.Equal(0.5m, p.CoefficientResidenceAlternee.Valeur);
        Assert.Equal(0.5m, p.DemiPartEnfantInvalide.Valeur);
        Assert.Equal(1m, p.PartSupplementaireVeuf.Valeur);
        Assert.Equal(0.5m, p.MajorationCaseT.Valeur);
        Assert.Equal(0.25m, p.MajorationCaseTResidenceAlterneeSeule.Valeur);
        Assert.Equal(0.5m, p.DemiPartArticle195.Valeur);
        Assert.Equal(1_807m, p.PlafondDemiPart.Valeur);
        Assert.Equal(4_262m, p.PlafondParentIsolePremierePart.Valeur);
        Assert.Equal(1_079m, p.PlafondCaseL.Valeur);
        Assert.Equal(1_801m, p.ReductionDemiPartInvaliditeAncienCombattant.Valeur);
        Assert.Equal(2_011m, p.ReductionVeufAvecEnfants.Valeur);
    }

    [Fact]
    public void References_citent_article_et_identifiant_legifrance()
    {
        var p = FabriqueParametres.QuotientFamilial(2025);
        foreach (var v in new[] { p.PartsCelibataireDivorceVeuf, p.PartsMarieOuPacse, p.MajorationEnfantRang1Et2, p.MajorationEnfantRang3EtPlus,
                     p.CoefficientResidenceAlternee, p.PartSupplementaireVeuf, p.MajorationCaseT, p.MajorationCaseTResidenceAlterneeSeule })
        {
            Assert.Contains("CGI art. 194", v.Source.Reference, StringComparison.Ordinal);
            Assert.Contains("LEGIARTI000033817781", v.Source.Reference, StringComparison.Ordinal);
        }

        foreach (var v in new[] { p.DemiPartEnfantInvalide, p.DemiPartArticle195 })
        {
            Assert.Contains("CGI art. 195", v.Source.Reference, StringComparison.Ordinal);
            Assert.Contains("LEGIARTI000046860994", v.Source.Reference, StringComparison.Ordinal);
        }

        foreach (var v in new[] { p.PlafondDemiPart, p.PlafondParentIsolePremierePart, p.PlafondCaseL,
                     p.ReductionDemiPartInvaliditeAncienCombattant, p.ReductionVeufAvecEnfants })
        {
            Assert.Contains("CGI art. 197 I-2", v.Source.Reference, StringComparison.Ordinal);
            Assert.Contains("LEGIARTI000053542636", v.Source.Reference, StringComparison.Ordinal);
            Assert.Contains("loi n° 2026-103", v.Source.Reference, StringComparison.Ordinal);
            Assert.Contains("brochure pratique IR 2026", v.Source.Reference, StringComparison.Ordinal);
        }

        Assert.Contains("art. 4 I.B.2° a", p.PlafondDemiPart.Source.Reference, StringComparison.Ordinal);
        Assert.Contains("art. 4 I.B.2° b", p.PlafondParentIsolePremierePart.Source.Reference, StringComparison.Ordinal);
        Assert.Contains("art. 4 I.B.2° c", p.PlafondCaseL.Source.Reference, StringComparison.Ordinal);
        Assert.Contains("art. 4 I.B.2° d", p.ReductionDemiPartInvaliditeAncienCombattant.Source.Reference, StringComparison.Ordinal);
        Assert.Contains("art. 4 I.B.2° e", p.ReductionVeufAvecEnfants.Source.Reference, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_bareme_associe_est_celui_du_millesime()
    {
        var p = FabriqueParametres.QuotientFamilial(2025);
        Assert.Equal(FabriqueParametres.Bareme(2025).Tranches.Count, p.Bareme.Tranches.Count);
        Assert.Equal(11_600m, p.Bareme.Tranches[1].SeuilBas);
    }

    [Fact]
    public void Millesime_inconnu_rejete()
        => Assert.Throws<ArgumentOutOfRangeException>(() => FabriqueParametres.QuotientFamilial(1999));
}
