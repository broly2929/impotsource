using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

/// <summary>Taux de prélèvement à la source du foyer (CGI art. 204 H) : A, B, C, E, F et taux, trace.</summary>
public class TauxPasTests
{
    [Fact]
    public void Salarie_celibataire_A_B_C_E_F_et_taux_V77()
    {
        var t = PasOutils.Taux(PasOutils.Celibataire(40_000m));
        Assert.Equal(3_904m, t.ImpotA);
        Assert.Equal(36_000m, t.RevenusPasB);
        Assert.Equal(36_000m, t.RevenusTotauxC);
        Assert.Equal(0m, t.CreditD);
        Assert.Equal(3_904m, t.NumerateurE);
        Assert.Equal(40_000m, t.DenominateurF);
        Assert.Equal(9.8m, t.Taux);
        Assert.False(t.ImpotNonMisEnRecouvrement);
        Assert.False(t.TauxNul204HII);
    }

    [Fact]
    public void Trace_avec_codes_stables_et_references()
    {
        var t = PasOutils.Taux(PasOutils.Celibataire(40_000m));
        foreach (var code in new[]
                 {
                     CodesTrace.PasImpotA, CodesTrace.PasRevenusB, CodesTrace.PasRevenusC, CodesTrace.PasCreditD, CodesTrace.PasNumerateurE,
                     CodesTrace.PasDenominateurF, CodesTrace.PasTaux,
                 })
        {
            Assert.Single(t.Trace, l => l.Code == code);
        }

        Assert.All(t.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
        Assert.All(t.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Libelle)));
        Assert.Equal(9.8m, t.Trace.Single(l => l.Code == CodesTrace.PasTaux).Montant);
        Assert.Equal(3_904m, t.Trace.Single(l => l.Code == CodesTrace.PasNumerateurE).Montant);
    }

    [Fact]
    public void Rcm_au_bareme_dans_A_et_C_mais_ni_dans_B_ni_dans_F_V78()
    {
        var foyer = PasOutils.Celibataire(40_000m, capitaux: new RevenusCapitaux(Case2DC: 10_000m, OptionBareme: true));
        var t = PasOutils.Taux(foyer);
        Assert.Equal(5_704m, t.ImpotA);
        Assert.Equal(36_000m, t.RevenusPasB);
        Assert.Equal(42_000m, t.RevenusTotauxC);
        Assert.Equal(4_889m, t.NumerateurE);
        Assert.Equal(40_000m, t.DenominateurF);
        Assert.Equal(12.2m, t.Taux);
    }

    [Fact]
    public void Pfu_hors_du_taux_V78_pfu()
    {
        var t = PasOutils.Taux(PasOutils.Celibataire(40_000m, capitaux: new RevenusCapitaux(Case2DC: 10_000m)));
        Assert.Equal(3_904m, t.ImpotA);
        Assert.Equal(36_000m, t.RevenusTotauxC);
        Assert.Equal(9.8m, t.Taux);
    }

    [Theory]
    [InlineData(19_400, 0, 0.0)]
    [InlineData(19_550, 0, 0.0)]
    [InlineData(19_560, 62, 0.3)]
    public void Impot_sous_le_seuil_de_recouvrement_A_nul_V79(decimal salaires, decimal numerateur, decimal taux)
    {
        var t = PasOutils.Taux(PasOutils.Celibataire(salaires));
        Assert.Equal(numerateur, t.NumerateurE);
        Assert.Equal(taux, t.Taux);
        Assert.Equal(numerateur == 0m, t.ImpotNonMisEnRecouvrement);
        Assert.Equal(numerateur == 0m ? 0m : 62m, t.ImpotA);
    }

    [Fact]
    public void Revenus_fonciers_nets_dans_B_C_et_F_V82()
    {
        var t = PasOutils.Taux(PasOutils.Celibataire(40_000m, fonciers: new RevenusFonciers(Case4BE: 10_000m)));
        Assert.Equal(6_004m, t.ImpotA);
        Assert.Equal(43_000m, t.RevenusPasB);
        Assert.Equal(43_000m, t.RevenusTotauxC);
        Assert.Equal(6_004m, t.NumerateurE);
        Assert.Equal(47_000m, t.DenominateurF);
        Assert.Equal(12.8m, t.Taux);
    }

    [Fact]
    public void Frais_reels_dans_B_et_C_pas_dans_F_FR()
    {
        var t = PasOutils.Taux(PasOutils.Celibataire(40_000m, fraisReels: 6_000m));
        Assert.Equal(34_000m, t.RevenusPasB);
        Assert.Equal(40_000m, t.DenominateurF);
        Assert.Equal(8.3m, t.Taux);
    }

    [Fact]
    public void Deficit_foncier_global_exclu_de_B_et_C_et_pesant_sur_A_NON_SOURCE()
    {
        var t = PasOutils.Taux(PasOutils.Celibataire(40_000m, fonciers: new RevenusFonciers(Case4BA: 0m, Case4BC: 5_000m)));
        Assert.Equal(2_404m, t.ImpotA);
        Assert.Equal(36_000m, t.RevenusPasB);
        Assert.Equal(36_000m, t.RevenusTotauxC);
        Assert.Equal(40_000m, t.DenominateurF);
        Assert.Equal(6.0m, t.Taux);
    }

    [Fact]
    public void Aucun_revenu_du_champ_du_pas_taux_nul_sans_division_par_zero_NON_SOURCE()
    {
        var t = PasOutils.Taux(PasOutils.Celibataire(0m, capitaux: new RevenusCapitaux(Case2TR: 50_000m, OptionBareme: true)));
        Assert.Equal(0m, t.DenominateurF);
        Assert.Equal(0m, t.NumerateurE);
        Assert.Equal(0m, t.Taux);
    }

    [Theory]
    [InlineData(12.25, 12.3)]
    [InlineData(12.249, 12.2)]
    [InlineData(12.05, 12.1)]
    [InlineData(9.76, 9.8)]
    [InlineData(0, 0)]
    public void Taux_arrondi_a_la_decimale_la_plus_proche_0_50_compte_pour_un(decimal brut, decimal attendu)
        => Assert.Equal(attendu, TauxPas.ArrondirTaux(brut, PasOutils.Params.Pas!));

    [Fact]
    public void Taux_nul_204_H_II_indicateur_et_RFR_sous_29310_par_part_NON_SOURCE()
    {
        var pas = new PrelevementSourceFoyer(ImpotNulDeuxDernieresAnnees: true);
        var sous = PasOutils.Taux(PasOutils.Celibataire(32_566m, pas: pas));
        Assert.True(sous.TauxNul204HII);
        Assert.Equal(0m, sous.Taux);
        Assert.Single(sous.Trace, l => l.Code == CodesTrace.PasTauxNul);

        var egal = PasOutils.Taux(PasOutils.Celibataire(32_567m, pas: pas));
        Assert.False(egal.TauxNul204HII);
        Assert.True(egal.Taux > 0m);

        var sansIndicateur = PasOutils.Taux(PasOutils.Celibataire(32_566m));
        Assert.False(sansIndicateur.TauxNul204HII);
        Assert.True(sansIndicateur.Taux > 0m);
    }

    [Fact]
    public void Taux_nul_204_H_II_seuil_multiplie_par_les_parts_NON_SOURCE()
    {
        var pas = new PrelevementSourceFoyer(ImpotNulDeuxDernieresAnnees: true);
        Assert.True(PasOutils.Taux(PasOutils.EnCouple(32_000m, 32_000m, pas: pas)).TauxNul204HII);
        Assert.False(PasOutils.Taux(PasOutils.EnCouple(33_000m, 33_000m, pas: pas)).TauxNul204HII);
    }

    [Fact]
    public void Foyer_sans_parametres_PAS_rejete()
    {
        var foyer = PasOutils.Celibataire(40_000m);
        var p = PasOutils.Params;
        var sans = new ParametresFoyer(p.Impot, p.RevenuImposable, p.Cehr, p.Cdhr, p.Categories, p.ReductionsCredits);
        Assert.Throws<ArgumentException>(() => TauxPas.CalculerFoyer(PasOutils.Impot(foyer), foyer, sans));
        Assert.Throws<ArgumentNullException>(() => TauxPas.CalculerFoyer(null!, foyer, p));
        Assert.Throws<ArgumentNullException>(() => TauxPas.CalculerFoyer(PasOutils.Impot(foyer), null!, p));
    }
}
