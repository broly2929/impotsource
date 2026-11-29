using System.Text.RegularExpressions;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Regles.Tests;

/// <summary>Valeurs et sources des paramètres 2025 des réductions et crédits d'impôt J6 (cahier des charges J6, D20).</summary>
public class ReductionsCreditsParametresTests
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
        Assert.DoesNotContain("BOFiP", v.Source.Reference, StringComparison.Ordinal);
        foreach (var f in fragments)
        {
            Assert.Contains(f, v.Source.Reference, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Dons_valeurs_et_sources()
    {
        var p = FabriqueParametres.ReductionsCredits(2025);
        Assert.Equal(0.66m, p.DonsTauxDroitCommun.Valeur);
        Assert.Equal(0.20m, p.DonsLimiteRevenuImposable.Valeur);
        Assert.Equal(0.75m, p.DonsTauxAidePersonnes.Valeur);
        Assert.Equal(1_000m, p.DonsPlafond7Ud.Valeur);
        Assert.Equal(2_000m, p.DonsPlafond7Uq.Valeur);
        Assert.Equal(5m, p.DonsDureeReport.Valeur);
        SourceComplete("taux", p.DonsTauxDroitCommun, "CGI art. 200-1", "LEGIARTI000051200406", "brochure pratique IR 2026", "p. 244");
        SourceComplete("limite", p.DonsLimiteRevenuImposable, "CGI art. 200-1", "p. 242");
        SourceComplete("taux75", p.DonsTauxAidePersonnes, "CGI art. 200-1 ter");
        SourceComplete("7UD", p.DonsPlafond7Ud, "CGI art. 200-1 ter", "p. 241");
        SourceComplete("7UQ", p.DonsPlafond7Uq, "loi n° 2026-103", "art. 28 II", "LEGIARTI000053543932", "V58");
        SourceComplete("report", p.DonsDureeReport, "CGI art. 200-1 bis", "p. 244");
    }

    [Fact]
    public void SalarieDomicile_valeurs_et_sources()
    {
        var p = FabriqueParametres.ReductionsCredits(2025);
        Assert.Equal(0.50m, p.SalarieDomicileTaux.Valeur);
        Assert.Equal(12_000m, p.SalarieDomicilePlafondBase.Valeur);
        Assert.Equal(1_500m, p.SalarieDomicileMajorationParPersonne.Valeur);
        Assert.Equal(750m, p.SalarieDomicileMajorationResidenceAlternee.Valeur);
        Assert.Equal(15_000m, p.SalarieDomicilePlafondMajoreMaximal.Valeur);
        Assert.Equal(15_000m, p.SalarieDomicilePlafondPremiereAnnee.Valeur);
        Assert.Equal(18_000m, p.SalarieDomicilePlafondMajoreMaximalPremiereAnnee.Valeur);
        Assert.Equal(20_000m, p.SalarieDomicilePlafondInvalidite.Valeur);
        Assert.Equal(65m, p.SalarieDomicileAgeMajoration.Valeur);
        SourceComplete("taux", p.SalarieDomicileTaux, "CGI art. 199 sexdecies 4", "LEGIARTI000051212983");
        SourceComplete("base", p.SalarieDomicilePlafondBase, "CGI art. 199 sexdecies 3", "p. 238-240");
        SourceComplete("age", p.SalarieDomicileAgeMajoration, "SAD-age-1960", "SAD-age-1961");
        Assert.Equal(2025, p.AnneeRevenus);
    }

    [Fact]
    public void Garde_scolarite_syndicats_valeurs_et_sources()
    {
        var p = FabriqueParametres.ReductionsCredits(2025);
        Assert.Equal(0.50m, p.GardeTaux.Valeur);
        Assert.Equal(3_500m, p.GardePlafondEnfant.Valeur);
        Assert.Equal(1_750m, p.GardePlafondResidenceAlternee.Valeur);
        Assert.Equal(61m, p.ScolariteCollege.Valeur);
        Assert.Equal(153m, p.ScolariteLycee.Valeur);
        Assert.Equal(183m, p.ScolariteSuperieur.Valeur);
        Assert.Equal(0.5m, p.ScolariteCoefficientResidenceAlternee.Valeur);
        Assert.Equal(0.66m, p.SyndicatsTaux.Valeur);
        Assert.Equal(0.01m, p.SyndicatsLimite.Valeur);
        SourceComplete("garde", p.GardeTaux, "CGI art. 200 quater B", "LEGIARTI000051213135", "p. 247");
        SourceComplete("gardeRA", p.GardePlafondResidenceAlternee, "G-ra");
        SourceComplete("college", p.ScolariteCollege, "CGI art. 199 quater F", "p. 246-247");
        SourceComplete("coef", p.ScolariteCoefficientResidenceAlternee, "Sco");
        SourceComplete("syndicats", p.SyndicatsTaux, "CGI art. 199 quater C", "LEGIARTI000030949107", "p. 246");
        SourceComplete("limite", p.SyndicatsLimite, "CGI art. 199 quater C");
    }

    [Fact]
    public void Plafonnement_seuil_et_arrondi_sources()
    {
        var p = FabriqueParametres.ReductionsCredits(2025);
        Assert.Equal(10_000m, p.PlafondAvantagesFiscaux.Valeur);
        Assert.Equal(61m, p.SeuilRecouvrement.Valeur);
        SourceComplete("plafonnement", p.PlafondAvantagesFiscaux, "CGI art. 200-0 A", "LEGIARTI000051213369", "p. 319-320", "V63");
        SourceComplete("seuil", p.SeuilRecouvrement, "CGI art. 1657, 1 bis", "LEGIARTI000051219510", "V61c");
        Assert.Contains("8 €", p.SeuilRecouvrement.Source.Reference, StringComparison.Ordinal);
        Assert.Equal(FabriqueParametres.Bareme(2025).Arrondi.Source.Reference, p.Arrondi.Source.Reference);
    }

    [Fact]
    public void Agregat_foyer_porte_les_reductions_et_credits()
    {
        var f = FabriqueParametres.Foyer(2025);
        Assert.Equal(10_000m, f.ReductionsCredits.PlafondAvantagesFiscaux.Valeur);
    }

    [Fact]
    public void Millesime_sans_parametres_rejete()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => FabriqueParametres.ReductionsCredits(2019));
    }
}
