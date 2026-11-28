using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>PFU, prélèvements sociaux et revenu fiscal de référence (D18 ; cas V25 à V54 du simulateur officiel).</summary>
public class PrelevementsPfuRfrTests
{
    private static readonly ParametresCategories P = FabriqueParametres.Categories(2025);

    private static ResultatPfu Pfu_(RevenusCapitaux c, PlusValuesMobilieres pv)
        => Pfu.Calculer(CalculRcm.Calculer(c, P), CalculPlusValues.Calculer(pv, c.OptionBareme, P), P);

    // ---------- PFU ----------

    [Theory]
    [InlineData(10_000, 0, 1_280)]
    [InlineData(1_234, 0, 158)]
    [InlineData(0, 20_000, 2_560)]
    [InlineData(0, 300, 38)]
    [InlineData(0, 1_005, 129)]
    [InlineData(310_000, 0, 39_680)]
    [InlineData(331_117, 0, 42_383)]
    [InlineData(310_007, 0, 39_681)]
    public void Pfu_Simulateur_12_8_pour_cent_arrondi_a_l_euro(int rcm, int plusValues, int attendu)
        => Assert.Equal(attendu, Pfu_(new RevenusCapitaux(Case2DC: rcm), new PlusValuesMobilieres(Case3VG: plusValues)).Montant);

    [Fact]
    public void Pfu_Simulateur_V34_valeur_avant_arrondi_conservee()
        => Assert.Equal(157.952m, Pfu_(new RevenusCapitaux(Case2TR: 1_234m), new PlusValuesMobilieres()).MontantAvantArrondi);

    [Fact]
    public void Pfu_NON_SOURCE_somme_rcm_et_plus_values_avant_arrondi_unique()
    {
        // 0,128 + 0,384 = 0,512 -> 1 ; arrondis séparés : 0 + 0.
        Assert.Equal(1m, Pfu_(new RevenusCapitaux(Case2DC: 1m), new PlusValuesMobilieres(Case3VG: 3m)).Montant);
    }

    [Fact]
    public void Pfu_nul_avec_option_pour_le_bareme_et_trace()
    {
        Assert.Equal(0m, Pfu_(new RevenusCapitaux(Case2DC: 10_000m, OptionBareme: true), new PlusValuesMobilieres(Case3VG: 20_000m)).Montant);
        var r = Pfu_(new RevenusCapitaux(Case2DC: 10_000m), new PlusValuesMobilieres(Case3VG: 20_000m));
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
        Assert.Contains(r.Trace, l => l.Montant == 3_840m && l.Taux == 0.128m && l.Reference.Contains("200 A 1 B 1°", StringComparison.Ordinal));
        Assert.Empty(Pfu_(new RevenusCapitaux(), new PlusValuesMobilieres()).Trace);
    }

    // ---------- Prélèvements sociaux ----------

    [Theory]
    [InlineData(0, 20_000, 0, 2_220, 1_500, 3_720)]       // V27
    [InlineData(0, 0, 10_500, 1_019, 788, 1_807)]          // V29 : 1 018,50 -> 1 019 ; 787,50 -> 788
    [InlineData(0, 0, 5_000, 485, 375, 860)]               // V31
    [InlineData(10_000, 0, 0, 1_110, 750, 1_860)]          // V35
    [InlineData(0, 1_005, 7_003, 791, 601, 1_392)]         // V42 : 679 + 112 = 791 ; solidarité 8 008 -> 601
    [InlineData(0, 300, 0, 33, 23, 56)]                    // V43 : pas de seuil de 61 €
    [InlineData(0, 5_000, 3_000, 846, 600, 1_446)]         // V45 : 555 + 291
    public void Ps_Simulateur_un_arrondi_par_taux_et_un_pour_la_solidarite(int rcm, int pv, int foncier, int csgCrds, int solidarite, int total)
    {
        var r = PrelevementsSociaux.Calculer(rcm, pv, foncier, P.PrelevementsSociaux);
        Assert.Equal(csgCrds, r.MontantCsgCrds1110 + r.MontantCsgCrds970);
        Assert.Equal(solidarite, r.MontantSolidarite);
        Assert.Equal(total, r.Total);
    }

    [Fact]
    public void Ps_Simulateur_V42_arrondi_par_groupe_de_taux()
    {
        var r = PrelevementsSociaux.Calculer(0m, 1_005m, 7_003m, P.PrelevementsSociaux);
        Assert.Equal(1_005m, r.BaseCsgCrds1110);
        Assert.Equal(112m, r.MontantCsgCrds1110);
        Assert.Equal(7_003m, r.BaseCsgCrds970);
        Assert.Equal(679m, r.MontantCsgCrds970);
        Assert.Equal(8_008m, r.BaseSolidarite);
    }

    [Fact]
    public void Ps_NON_SOURCE_rcm_et_plus_values_forment_un_seul_groupe_a_11_10()
    {
        // 1 + 1 = 2 -> 0,222 -> 0 ; arrondis séparés : 0,111 -> 0 + 0,111 -> 0 ; contre-exemple : 5 + 5 = 10 -> 1,11 -> 1 ; séparés 0,555 -> 1 + 1 = 2.
        Assert.Equal(1m, PrelevementsSociaux.Calculer(5m, 5m, 0m, P.PrelevementsSociaux).MontantCsgCrds1110);
    }

    [Fact]
    public void Ps_trace_avec_references_et_vide_si_aucune_base()
    {
        var r = PrelevementsSociaux.Calculer(0m, 20_000m, 0m, P.PrelevementsSociaux);
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
        Assert.Contains(r.Trace, l => l.Montant == 2_220m && l.Taux == 0.111m && l.Reference.Contains("L136-8", StringComparison.Ordinal));
        Assert.Contains(r.Trace, l => l.Montant == 1_500m && l.Taux == 0.075m && l.Reference.Contains("235 ter", StringComparison.Ordinal));
        Assert.Empty(PrelevementsSociaux.Calculer(0m, 0m, 0m, P.PrelevementsSociaux).Trace);
        Assert.Throws<ArgumentOutOfRangeException>(() => PrelevementsSociaux.Calculer(-1m, 0m, 0m, P.PrelevementsSociaux));
    }

    // ---------- RFR ----------

    private static ResultatRfr Rfr_(decimal rni, RevenusCapitaux c, PlusValuesMobilieres pv, decimal per = 0m)
        => Rfr.Calculer(rni, CalculRcm.Calculer(c, P), CalculPlusValues.Calculer(pv, c.OptionBareme, P), per, P);

    [Fact]
    public void Rfr_Simulateur_V25_revenus_au_pfu_bruts_reintegres()
        => Assert.Equal(37_000m, Rfr_(27_000m, new RevenusCapitaux(Case2DC: 10_000m, Case2BH: 10_000m), new PlusValuesMobilieres()).Valeur);

    [Fact]
    public void Rfr_Simulateur_V26_option_abattement_40_reintegre_csg_deductible_non()
        => Assert.Equal(36_320m, Rfr_(32_320m, new RevenusCapitaux(Case2DC: 10_000m, Case2BH: 10_000m, OptionBareme: true), new PlusValuesMobilieres()).Valeur);

    [Fact]
    public void Rfr_Simulateur_V27_plus_values_au_pfu_et_V28_3SG_reintegre()
    {
        Assert.Equal(47_000m, Rfr_(27_000m, new RevenusCapitaux(), new PlusValuesMobilieres(Case3VG: 20_000m)).Valeur);
        Assert.Equal(47_000m, Rfr_(37_000m, new RevenusCapitaux(OptionBareme: true), new PlusValuesMobilieres(Case3VG: 20_000m, Case3SG: 10_000m)).Valeur);
    }

    [Fact]
    public void Rfr_Simulateur_V33_deduction_per_reintegree()
        => Assert.Equal(45_000m, Rfr_(44_000m, new RevenusCapitaux(), new PlusValuesMobilieres(), per: 1_000m).Valeur);

    [Fact]
    public void Rfr_Simulateur_V45_tous_les_ajouts()
    {
        var r = Rfr_(38_620m, new RevenusCapitaux(Case2DC: 8_000m, Case2TR: 2_000m, Case2BH: 10_000m, OptionBareme: true), new PlusValuesMobilieres(Case3VG: 5_000m, Case3SG: 2_500m));
        Assert.Equal(44_320m, r.Valeur);
        Assert.Equal(5_700m, r.Abattements);
    }

    [Fact]
    public void Rfr_Simulateur_V46_abattement_reintegre_sur_2DC_et_2FU()
    {
        var r = Rfr_(28_132m, new RevenusCapitaux(Case2DC: 1_000m, Case2FU: 1_000m, Case2BH: 1_000m, OptionBareme: true), new PlusValuesMobilieres());
        Assert.Equal(28_932m, r.Valeur);
        Assert.Equal(800m, r.Abattements);
    }

    [Fact]
    public void Rfr_Simulateur_V32a_sans_autre_revenu_et_trace()
    {
        var r = Rfr_(0m, new RevenusCapitaux(Case2TR: 1_000m, Case2BH: 1_000m, Case2CK: 128m), new PlusValuesMobilieres());
        Assert.Equal(1_000m, r.Valeur);
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
        Assert.Contains(r.Trace, l => l.Libelle.Contains("Revenu fiscal de référence", StringComparison.Ordinal) && l.Montant == 1_000m && l.Reference.Contains("1417 IV 1°", StringComparison.Ordinal));
        Assert.Throws<ArgumentOutOfRangeException>(() => Rfr_(-1m, new RevenusCapitaux(), new PlusValuesMobilieres()));
    }
}
