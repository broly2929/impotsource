using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

/// <summary>Modulation du prélèvement à la source (CGI art. 204 J) : tous les tests sont NON_SOURCE (service authentifié non simulable, V83).</summary>
public class ModulationPasTests
{
    private static ResultatModulation Moduler(decimal salairesEstimes, decimal tauxJanvierAout, decimal tauxSeptembreDecembre)
        => Modulation.Calculer(PasOutils.Celibataire(salairesEstimes), PasOutils.Params, tauxJanvierAout, tauxSeptembreDecembre);

    [Fact]
    public void Baisse_admise_au_dela_de_5_pour_cent_NON_SOURCE()
    {
        var m = Moduler(38_000m, 9.8m, 9.8m);
        Assert.Equal(8.9m, m.TauxModule);
        Assert.Equal(38_000m, m.AssietteEstimee);
        Assert.Equal(3_382m, m.PrelevementEstime);
        Assert.Equal(3_724m, m.PrelevementSansModulation);
        Assert.Equal(SensModulation.Baisse, m.Sens);
        Assert.True(m.Admise);
        Assert.True(m.EcartRelatif > 0.05m);
    }

    [Fact]
    public void Baisse_refusee_sous_5_pour_cent_NON_SOURCE()
    {
        var m = Moduler(38_000m, 9.0m, 9.0m);
        Assert.Equal(3_420m, m.PrelevementSansModulation);
        Assert.Equal(SensModulation.Baisse, m.Sens);
        Assert.False(m.Admise);
    }

    [Fact]
    public void Ponderation_deux_tiers_un_tiers_NON_SOURCE()
    {
        var m = Moduler(38_000m, 9.8m, 8.9m);
        Assert.Equal(3_610m, m.PrelevementSansModulation);
        Assert.True(m.Admise);
    }

    [Fact]
    public void Ecart_exactement_5_pour_cent_refuse_strictement_NON_SOURCE()
    {
        var egal = Moduler(39_500m, 10m, 10m);
        Assert.Equal(9.5m, egal.TauxModule);
        Assert.Equal(3_752.5m, egal.PrelevementEstime);
        Assert.Equal(3_950m, egal.PrelevementSansModulation);
        Assert.Equal(0.05m, egal.EcartRelatif);
        Assert.False(egal.Admise);

        var au_dela = Moduler(39_500m, 10.1m, 10.1m);
        Assert.True(au_dela.Admise);
    }

    [Fact]
    public void Hausse_toujours_admise_NON_SOURCE()
    {
        var m = Moduler(40_000m, 5m, 5m);
        Assert.Equal(9.8m, m.TauxModule);
        Assert.Equal(SensModulation.Hausse, m.Sens);
        Assert.True(m.Admise);
    }

    [Fact]
    public void Prelevement_identique_admis_NON_SOURCE()
    {
        var m = Moduler(40_000m, 9.8m, 9.8m);
        Assert.Equal(SensModulation.Identique, m.Sens);
        Assert.True(m.Admise);
        Assert.Equal(0m, m.EcartRelatif);
    }

    [Fact]
    public void Taux_modulé_recalcule_par_le_moteur_sur_le_foyer_estime_NON_SOURCE()
    {
        var estime = PasOutils.Celibataire(38_000m);
        var m = Modulation.Calculer(estime, PasOutils.Params, 9.8m, 9.8m);
        Assert.Equal(PasOutils.Taux(estime).Taux, m.TauxEstime.Taux);
        Assert.Equal(m.TauxEstime.Taux, m.TauxModule);
    }

    [Fact]
    public void Trace_avec_codes_et_references()
    {
        var m = Moduler(38_000m, 9.8m, 9.8m);
        foreach (var code in new[]
                 {
                     CodesTrace.ModulationTauxModule, CodesTrace.ModulationPrelevementEstime, CodesTrace.ModulationPrelevementSansModulation,
                     CodesTrace.ModulationEcart, CodesTrace.ModulationDecision,
                 })
        {
            Assert.Single(m.Trace, l => l.Code == code);
        }

        Assert.All(m.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
    }

    [Fact]
    public void Entrees_invalides_rejetees()
    {
        Assert.Throws<ArgumentNullException>(() => Modulation.Calculer(null!, PasOutils.Params, 9m, 9m));
        Assert.Throws<ArgumentNullException>(() => Modulation.Calculer(PasOutils.Celibataire(1m), null!, 9m, 9m));
        Assert.Throws<ArgumentOutOfRangeException>(() => Moduler(38_000m, -1m, 9m));
        Assert.Throws<ArgumentOutOfRangeException>(() => Moduler(38_000m, 9m, 100m));
    }
}
