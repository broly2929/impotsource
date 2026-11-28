using System.Text.RegularExpressions;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Regles.Tests;

/// <summary>Valeurs et sources des paramètres 2025 des revenus catégoriels J5 (RCM, plus-values, foncier, prélèvements sociaux, RFR) : fiche J5 du verificateur-fiscal.</summary>
public class CategoriesParametresTests
{
    private static readonly Regex FormatDate = new(@"^\d{4}-\d{2}-\d{2}$", RegexOptions.CultureInvariant);
    private const string Mill = "revenus 2025 / imposition 2026";

    private static void SourceComplete(string nom, ParametreFiscal v, params string[] fragments)
    {
        Assert.Equal(Mill, v.Source.Millesime);
        Assert.False(string.IsNullOrWhiteSpace(v.Source.Reference), nom);
        Assert.Matches(FormatDate, v.Source.DateVerification);
        Assert.True(DateOnly.TryParseExact(v.Source.DateVerification, "yyyy-MM-dd", out _), nom);
        Assert.Equal("2026-11-28", v.Source.DateVerification);
        Assert.Contains("brochure pratique IR 2026", v.Source.Reference, StringComparison.Ordinal);
        Assert.Contains("p. ", v.Source.Reference, StringComparison.Ordinal);
        Assert.DoesNotContain("BOFiP", v.Source.Reference, StringComparison.Ordinal);
        foreach (var f in fragments)
        {
            Assert.Contains(f, v.Source.Reference, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Rcm_valeurs_et_sources()
    {
        var p = FabriqueParametres.Rcm(2025);
        Assert.Equal(0.128m, p.TauxPfu.Valeur);
        Assert.Equal(0.40m, p.TauxAbattementDividendes.Valeur);
        SourceComplete("pfu", p.TauxPfu, "CGI art. 200 A 1 B 1°", "LEGIARTI000042909847");
        SourceComplete("abattement", p.TauxAbattementDividendes, "CGI art. 158 3 2°", "LEGIARTI000053542725");
    }

    [Fact]
    public void PlusValues_valeurs_et_sources()
    {
        var p = FabriqueParametres.PlusValues(2025);
        Assert.Equal(0m, p.TauxAbattementAuPfu.Valeur);
        SourceComplete("abattementPfu", p.TauxAbattementAuPfu, "CGI art. 200 A 1 A 2°", "150-0 D 1 ter");
    }

    [Fact]
    public void Foncier_valeurs_et_sources()
    {
        var p = FabriqueParametres.Foncier(2025);
        Assert.Equal(15_000m, p.SeuilMicro.Valeur);
        Assert.Equal(0.30m, p.TauxAbattementMicro.Valeur);
        Assert.Equal(21_400m, p.PlafondDeficitRevenuGlobal.Valeur);
        SourceComplete("seuil", p.SeuilMicro, "CGI art. 32 1");
        SourceComplete("abattement", p.TauxAbattementMicro, "CGI art. 32 1");
        SourceComplete("plafond", p.PlafondDeficitRevenuGlobal, "CGI art. 156 I 3°", "LEGIARTI000051765216");
    }

    [Fact]
    public void PrelevementsSociaux_valeurs_et_sources()
    {
        var p = FabriqueParametres.PrelevementsSociaux(2025);
        Assert.Equal(0.106m, p.TauxCsgPatrimoine.Valeur);
        Assert.Equal(0.092m, p.TauxCsgRevenusFonciers.Valeur);
        Assert.Equal(0.005m, p.TauxCrds.Valeur);
        Assert.Equal(0.075m, p.TauxSolidarite.Valeur);
        Assert.Equal(0.068m, p.TauxCsgDeductible.Valeur);
        SourceComplete("csgPatrimoine", p.TauxCsgPatrimoine, "CSS art. L136-8 I 2°", "LEGIARTI000053278668", "loi n° 2025-1403");
        SourceComplete("csgFoncier", p.TauxCsgRevenusFonciers, "CSS art. L136-8 IV 1°");
        SourceComplete("crds", p.TauxCrds, "ordonnance n° 96-50", "valeur vérifiée dans la brochure", "cas V29, V42, V50, V54", "cité pour mémoire, la vérification portant sur la brochure et le simulateur");
        SourceComplete("solidarite", p.TauxSolidarite, "CGI art. 235 ter", "valeur vérifiée dans la brochure", "cas V29, V42, V50, V54", "cité pour mémoire, la vérification portant sur la brochure et le simulateur");
        SourceComplete("csgDeductible", p.TauxCsgDeductible, "CGI art. 154 quinquies II", "LEGIARTI000047288608");
    }

    [Fact]
    public void Aucune_reference_ne_pretend_un_texte_non_relu_comme_source_unique()
    {
        var p = FabriqueParametres.PrelevementsSociaux(2025);
        Assert.DoesNotContain("non relu sur Légifrance", p.TauxCrds.Source.Reference, StringComparison.Ordinal);
        Assert.DoesNotContain("non relu sur Légifrance", p.TauxSolidarite.Source.Reference, StringComparison.Ordinal);
    }

    [Fact]
    public void Rfr_valeur_et_source()
    {
        var p = FabriqueParametres.Rfr(2025);
        Assert.Equal(1m, p.CoefficientReintegrationAbattements.Valeur);
        SourceComplete("rfr", p.CoefficientReintegrationAbattements, "CGI art. 1417 IV 1°", "LEGIARTI000053544248");
    }

    [Fact]
    public void Agregats_charges_pour_le_millesime()
    {
        var c = FabriqueParametres.Categories(2025);
        Assert.Equal(0.128m, c.Rcm.TauxPfu.Valeur);
        Assert.Equal(0.075m, c.PrelevementsSociaux.TauxSolidarite.Valeur);
        var f = FabriqueParametres.Foyer(2025);
        Assert.Equal(c.Foncier.SeuilMicro.Valeur, f.Categories.Foncier.SeuilMicro.Valeur);
        Assert.Equal(897m, f.Impot.Decote.ForfaitPersonneSeule.Valeur);
        Assert.Equal(250_000m, f.Cehr.SeuilTranche1PersonneSeule.Valeur);
        Assert.Equal(0.2m, f.Cdhr.TauxMinimal.Valeur);
        Assert.Equal(509m, f.RevenuImposable.MinimumDeductionSalaires.Valeur);
    }

    [Fact]
    public void Millesime_sans_parametres_rejete()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FabriqueParametres.Rcm(2019));
        Assert.Throws<ArgumentOutOfRangeException>(() => FabriqueParametres.PlusValues(2019));
        Assert.Throws<ArgumentOutOfRangeException>(() => FabriqueParametres.Foncier(2019));
        Assert.Throws<ArgumentOutOfRangeException>(() => FabriqueParametres.PrelevementsSociaux(2019));
        Assert.Throws<ArgumentOutOfRangeException>(() => FabriqueParametres.Rfr(2019));
        Assert.Throws<ArgumentOutOfRangeException>(() => FabriqueParametres.Foyer(2019));
    }
}
