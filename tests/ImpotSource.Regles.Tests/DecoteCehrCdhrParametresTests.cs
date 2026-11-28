using System.Text.RegularExpressions;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Regles.Tests;

/// <summary>Valeurs et sources des paramètres 2025 de la décote, de la CEHR et de la CDHR (fiche J3 du verificateur-fiscal).</summary>
public class DecoteCehrCdhrParametresTests
{
    private static readonly Regex FormatDate = new(@"^\d{4}-\d{2}-\d{2}$", RegexOptions.CultureInvariant);
    private const string Mill = "revenus 2025 / imposition 2026";

    private static void SourceComplete(string nom, ParametreFiscal v)
    {
        Assert.Equal(Mill, v.Source.Millesime);
        Assert.False(string.IsNullOrWhiteSpace(v.Source.Reference), nom);
        Assert.Matches(FormatDate, v.Source.DateVerification);
        Assert.True(DateOnly.TryParseExact(v.Source.DateVerification, "yyyy-MM-dd", out _), nom);
        Assert.Equal("2026-11-28", v.Source.DateVerification);
        Assert.Contains("LEGIARTI", v.Source.Reference, StringComparison.Ordinal);
        Assert.Contains("brochure pratique IR 2026", v.Source.Reference, StringComparison.Ordinal);
        Assert.Contains("p. ", v.Source.Reference, StringComparison.Ordinal);
        Assert.DoesNotContain("BOFiP", v.Source.Reference, StringComparison.Ordinal);
    }

    [Fact]
    public void Decote_valeurs_et_sources()
    {
        var p = FabriqueParametres.Decote(2025);
        Assert.Equal(897m, p.ForfaitPersonneSeule.Valeur);
        Assert.Equal(1_483m, p.ForfaitImpositionCommune.Valeur);
        Assert.Equal(0.4525m, p.Coefficient.Valeur);
        foreach (var (nom, v) in new[] { ("forfaitSeul", p.ForfaitPersonneSeule), ("forfaitCommun", p.ForfaitImpositionCommune), ("coefficient", p.Coefficient) })
        {
            SourceComplete(nom, v);
            Assert.Contains("197 I-4 a", v.Source.Reference, StringComparison.Ordinal);
        }

        Assert.Contains("loi n° 2026-103", p.ForfaitPersonneSeule.Source.Reference, StringComparison.Ordinal);
        Assert.Contains("loi n° 2026-103", p.ForfaitImpositionCommune.Source.Reference, StringComparison.Ordinal);
        Assert.Contains("art. 1657", p.Arrondi.Source.Reference, StringComparison.Ordinal);
    }

    [Fact]
    public void Decote_seuils_de_la_brochure_coherents_avec_les_forfaits()
    {
        // Brochure IR 2026 p. 371 : pas de décote à partir de 1 983 € (seul) et 3 278 € (couple) : seuils déduits de forfait / coefficient.
        var p = FabriqueParametres.Decote(2025);
        Assert.Equal(1_982m, Math.Floor(p.ForfaitPersonneSeule.Valeur / p.Coefficient.Valeur));
        Assert.Equal(3_277m, Math.Floor(p.ForfaitImpositionCommune.Valeur / p.Coefficient.Valeur));
    }

    [Fact]
    public void Cehr_valeurs_et_sources()
    {
        var p = FabriqueParametres.Cehr(2025);
        Assert.Equal(250_000m, p.SeuilTranche1PersonneSeule.Valeur);
        Assert.Equal(500_000m, p.SeuilTranche2PersonneSeule.Valeur);
        Assert.Equal(500_000m, p.SeuilTranche1ImpositionCommune.Valeur);
        Assert.Equal(1_000_000m, p.SeuilTranche2ImpositionCommune.Valeur);
        Assert.Equal(0.03m, p.TauxTranche1.Valeur);
        Assert.Equal(0.04m, p.TauxTranche2.Valeur);
        Assert.Equal(1.5m, p.CoefficientLissage.Valeur);
        foreach (var (nom, v) in new[]
        {
            (nameof(p.SeuilTranche1PersonneSeule), p.SeuilTranche1PersonneSeule), (nameof(p.SeuilTranche2PersonneSeule), p.SeuilTranche2PersonneSeule),
            (nameof(p.SeuilTranche1ImpositionCommune), p.SeuilTranche1ImpositionCommune), (nameof(p.SeuilTranche2ImpositionCommune), p.SeuilTranche2ImpositionCommune),
            (nameof(p.TauxTranche1), p.TauxTranche1), (nameof(p.TauxTranche2), p.TauxTranche2), (nameof(p.CoefficientLissage), p.CoefficientLissage),
        })
        {
            SourceComplete(nom, v);
            Assert.Contains("223 sexies", v.Source.Reference, StringComparison.Ordinal);
            Assert.Contains("LEGIARTI000036427364", v.Source.Reference, StringComparison.Ordinal);
            Assert.Contains("p. 326", v.Source.Reference, StringComparison.Ordinal);
        }

        Assert.Contains("II-1", p.CoefficientLissage.Source.Reference, StringComparison.Ordinal);
    }

    [Fact]
    public void Cdhr_valeurs_et_sources()
    {
        var p = FabriqueParametres.Cdhr(2025);
        Assert.Equal(250_000m, p.SeuilPersonneSeule.Valeur);
        Assert.Equal(500_000m, p.SeuilImpositionCommune.Valeur);
        Assert.Equal(0.20m, p.TauxMinimal.Valeur);
        Assert.Equal(1_500m, p.MajorationPersonneACharge.Valeur);
        Assert.Equal(12_500m, p.MajorationImpositionCommune.Valeur);
        Assert.Equal(330_000m, p.PlafondDecotePersonneSeule.Valeur);
        Assert.Equal(660_000m, p.PlafondDecoteImpositionCommune.Valeur);
        Assert.Equal(0.825m, p.CoefficientDecote.Valeur);
        foreach (var (nom, v) in new[]
        {
            (nameof(p.SeuilPersonneSeule), p.SeuilPersonneSeule), (nameof(p.SeuilImpositionCommune), p.SeuilImpositionCommune),
            (nameof(p.TauxMinimal), p.TauxMinimal), (nameof(p.MajorationPersonneACharge), p.MajorationPersonneACharge),
            (nameof(p.MajorationImpositionCommune), p.MajorationImpositionCommune), (nameof(p.PlafondDecotePersonneSeule), p.PlafondDecotePersonneSeule),
            (nameof(p.PlafondDecoteImpositionCommune), p.PlafondDecoteImpositionCommune), (nameof(p.CoefficientDecote), p.CoefficientDecote),
        })
        {
            SourceComplete(nom, v);
            Assert.Contains("art. 224", v.Source.Reference, StringComparison.Ordinal);
            Assert.Contains("LEGIARTI000051200465", v.Source.Reference, StringComparison.Ordinal);
            Assert.Contains("loi n° 2025-127", v.Source.Reference, StringComparison.Ordinal);
            Assert.Contains("IV A", v.Source.Reference, StringComparison.Ordinal);
        }

        Assert.Contains("III 1°", p.TauxMinimal.Source.Reference, StringComparison.Ordinal);
        Assert.Contains("III 2°", p.MajorationPersonneACharge.Source.Reference, StringComparison.Ordinal);
        Assert.Contains("V", p.CoefficientDecote.Source.Reference, StringComparison.Ordinal);
    }

    [Fact]
    public void Impot_agrege_quotient_familial_et_decote()
    {
        var p = FabriqueParametres.Impot(2025);
        Assert.Equal(1_807m, p.QuotientFamilial.PlafondDemiPart.Valeur);
        Assert.Equal(897m, p.Decote.ForfaitPersonneSeule.Valeur);
        // Le même barème (et le même arrondi) sert au quotient familial et à la décote.
        Assert.Equal(p.QuotientFamilial.Bareme.Arrondi, p.Decote.Arrondi);
    }

    [Fact]
    public void Millesime_sans_parametres_rejete()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FabriqueParametres.Decote(2019));
        Assert.Throws<ArgumentOutOfRangeException>(() => FabriqueParametres.Cehr(2019));
        Assert.Throws<ArgumentOutOfRangeException>(() => FabriqueParametres.Cdhr(2019));
        Assert.Throws<ArgumentOutOfRangeException>(() => FabriqueParametres.Impot(2019));
    }
}
