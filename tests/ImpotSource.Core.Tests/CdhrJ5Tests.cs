using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>CDHR au jalon J5 : A arrondi avant A − B, PFU dans B (résultats du simulateur officiel, cas V39 à V41).</summary>
public class CdhrJ5Tests
{
    private static readonly ParametresCdhr Params = FabriqueParametres.Cdhr(2025);

    private static EntreeCdhr E(decimal revenu, decimal ir, decimal pfu, decimal cehr, int charges = 0, bool commune = false)
        => new(revenu, commune, charges, ir, cehr, 0m, pfu);

    [Fact]
    public void Simulateur_V39a_decote_cdhr_pfu_et_cehr_dans_b()
    {
        var r = Cdhr.Calculer(E(310_000m, 0m, 39_680m, 1_800m), Params);
        Assert.Equal(62_000m, r.ImpotMinimum);
        Assert.Equal(49_500m, r.MontantA);
        Assert.Equal(41_480m, r.MontantB);
        Assert.Equal(8_020m, r.Contribution);
    }

    [Fact]
    public void Simulateur_V39b_b_avant_imputation_du_credit_2CK()
    {
        var r = Cdhr.Calculer(E(300_000m, 0m, 38_400m, 1_500m), Params);
        Assert.Equal(41_250m, r.MontantA);
        Assert.Equal(39_900m, r.MontantB);
        Assert.Equal(1_350m, r.Contribution);
    }

    [Fact]
    public void Simulateur_V40b_V40c_une_personne_a_charge_1500()
        => Assert.Equal(6_520m, Cdhr.Calculer(E(310_000m, 0m, 39_680m, 1_800m, charges: 1), Params).Contribution);

    [Fact]
    public void Simulateur_V41a_a_decote_arrondi_avant_la_difference()
    {
        var r = Cdhr.Calculer(E(310_007m, 0m, 39_681m, 1_800m, charges: 1), Params);
        Assert.Equal(62_001.4m, r.ImpotMinimum);
        Assert.Equal(49_506m, r.MontantA);
        Assert.Equal(42_981m, r.MontantB);
        Assert.Equal(6_525m, r.Contribution);
    }

    [Fact]
    public void Simulateur_V41b_arrondi_de_a_avant_la_difference_donne_19906_et_non_19907()
    {
        var r = Cdhr.Calculer(E(331_117m, 0m, 42_383m, 2_434m, charges: 1), Params);
        Assert.False(r.DecoteCdhrApplicable);
        Assert.Equal(66_223.4m, r.ImpotMinimum);
        Assert.Equal(66_223m, r.MontantA);
        Assert.Equal(46_317m, r.MontantB);
        Assert.Equal(19_906m, r.Contribution);
    }

    [Fact]
    public void Simulateur_V38_non_redevable_quand_b_depasse_a()
    {
        var r = Cdhr.Calculer(E(318_785m, 119_977m, 0m, 2_064m), Params);
        Assert.Equal(56_748m, r.MontantA);
        Assert.Equal(0m, r.Contribution);
    }

    [Fact]
    public void Pfu_en_trace_et_valeur_negative_rejetee()
    {
        var r = Cdhr.Calculer(E(310_000m, 0m, 39_680m, 1_800m), Params);
        Assert.Contains(r.Trace, l => l.Libelle.Contains("prélèvement forfaitaire unique", StringComparison.Ordinal) && l.Montant == 39_680m);
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
        Assert.Throws<ArgumentOutOfRangeException>(() => Cdhr.Calculer(E(310_000m, 0m, -1m, 0m), Params));
    }
}
