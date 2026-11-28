using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Calcul par catégorie (RCM, plus-values, foncier). Les tests nommés « Simulateur_Vxx » reprennent un résultat du simulateur officiel
/// (docs/decisions.md D18 ; docs/fiscal/a-verifier-simulateur.md V25 à V54) ; les autres sont calculés (NON_SOURCE).
/// </summary>
public class CategoriesCalculTests
{
    private static readonly ParametresCategories P = FabriqueParametres.Categories(2025);

    // ---------- RCM ----------

    [Fact]
    public void Rcm_Simulateur_V25_pfu_sans_option_assiette_brute_et_base_ps_nulle()
    {
        var r = CalculRcm.Calculer(new RevenusCapitaux(Case2DC: 10_000m, Case2BH: 10_000m, Case2CK: 1_280m), P);
        Assert.Equal(10_000m, r.AssiettePfu);
        Assert.Equal(0m, r.AuBareme);
        Assert.Equal(0m, r.Abattement);
        Assert.Equal(0m, r.BasePs);
        Assert.Equal(0m, r.CsgDeductible);
        Assert.Equal(0m, r.AbattementReintegreRfr);
    }

    [Fact]
    public void Rcm_Simulateur_V35_2FU_sans_option_base_ps_integrale()
    {
        var r = CalculRcm.Calculer(new RevenusCapitaux(Case2FU: 10_000m), P);
        Assert.Equal(10_000m, r.AssiettePfu);
        Assert.Equal(10_000m, r.BasePs);
    }

    [Fact]
    public void Rcm_Simulateur_V36_option_abattement_40_puis_frais_2CA()
    {
        var r = CalculRcm.Calculer(new RevenusCapitaux(Case2DC: 10_000m, Case2BH: 10_000m, Case2CA: 500m, OptionBareme: true), P);
        Assert.Equal(0m, r.AssiettePfu);
        Assert.Equal(4_000m, r.Abattement);
        Assert.Equal(500m, r.Frais);
        Assert.Equal(5_500m, r.AuBareme);
        Assert.Equal(680m, r.CsgDeductible);
        Assert.Equal(0m, r.BasePs);
        Assert.Equal(4_000m, r.AbattementReintegreRfr);
    }

    [Fact]
    public void Rcm_Simulateur_V44_csg_deductible_arrondie_0_50_compte_pour_1()
    {
        var r = CalculRcm.Calculer(new RevenusCapitaux(Case2DC: 10_125m, Case2BH: 10_125m, OptionBareme: true), P);
        Assert.Equal(4_050m, r.Abattement);
        Assert.Equal(6_075m, r.AuBareme);
        Assert.Equal(689m, r.CsgDeductible);
    }

    [Fact]
    public void Rcm_Simulateur_V45_dividendes_et_interets_avec_option()
    {
        var r = CalculRcm.Calculer(new RevenusCapitaux(Case2DC: 8_000m, Case2TR: 2_000m, Case2BH: 10_000m, OptionBareme: true), P);
        Assert.Equal(3_200m, r.Abattement);
        Assert.Equal(6_800m, r.AuBareme);
        Assert.Equal(680m, r.CsgDeductible);
        Assert.Equal(0m, r.BasePs);
    }

    [Fact]
    public void Rcm_Simulateur_V46_abattement_40_sur_2DC_et_2FU()
    {
        var r = CalculRcm.Calculer(new RevenusCapitaux(Case2DC: 1_000m, Case2FU: 1_000m, Case2BH: 1_000m, OptionBareme: true), P);
        Assert.Equal(800m, r.Abattement);
        Assert.Equal(800m, r.AbattementReintegreRfr);
        Assert.Equal(1_200m, r.AuBareme);
        Assert.Equal(68m, r.CsgDeductible);
        Assert.Equal(1_000m, r.BasePs);
    }

    [Fact]
    public void Rcm_NON_SOURCE_frais_2CA_superieurs_au_revenu_apres_abattement()
    {
        Assert.Equal(0m, CalculRcm.Calculer(new RevenusCapitaux(Case2DC: 1_000m, Case2CA: 900m, OptionBareme: true), P).AuBareme);
        var sans = CalculRcm.Calculer(new RevenusCapitaux(Case2DC: 1_000m, Case2CA: 900m), P);
        Assert.Equal(1_000m, sans.AssiettePfu);
        Assert.Equal(0m, sans.Frais);
    }

    [Fact]
    public void Rcm_Simulateur_V47_V47b_csg_deductible_de_2DF_seulement_avec_option()
    {
        var sans = CalculRcm.Calculer(new RevenusCapitaux(Case2TR: 1_000m, Case2DF: 1_000m), P);
        Assert.Equal(0m, sans.CsgDeductible);
        Assert.Equal(1_000m, sans.AssiettePfu);
        var avec = CalculRcm.Calculer(new RevenusCapitaux(Case2TR: 1_000m, Case2DF: 1_000m, OptionBareme: true), P);
        Assert.Equal(68m, avec.CsgDeductible);
        Assert.Equal(1_000m, avec.AuBareme);
        Assert.Equal(0m, avec.BasePs);
    }

    [Fact]
    public void Rcm_Simulateur_V49a_V49b_frais_2CA_sans_deficit_et_ignores_sans_option()
    {
        var avec = CalculRcm.Calculer(new RevenusCapitaux(Case2TR: 1_000m, Case2BH: 1_000m, Case2CA: 1_500m, OptionBareme: true), P);
        Assert.Equal(0m, avec.AuBareme);
        Assert.Equal(68m, avec.CsgDeductible);
        var sans = CalculRcm.Calculer(new RevenusCapitaux(Case2TR: 1_000m, Case2BH: 1_000m, Case2CA: 500m), P);
        Assert.Equal(1_000m, sans.AssiettePfu);
        Assert.Equal(0m, sans.Frais);
        Assert.Equal(0m, sans.CsgDeductible);
    }

    [Fact]
    public void Rcm_NON_SOURCE_base_ps_deduit_2BH_2CG_2DF()
        => Assert.Equal(4_000m, CalculRcm.Calculer(new RevenusCapitaux(Case2DC: 10_000m, Case2BH: 3_000m, Case2CG: 2_000m, Case2DF: 1_000m), P).BasePs);

    [Fact]
    public void Rcm_trace_avec_references()
    {
        var r = CalculRcm.Calculer(new RevenusCapitaux(Case2DC: 10_000m, Case2BH: 10_000m, Case2CA: 500m, OptionBareme: true), P);
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
        Assert.Contains(r.Trace, l => l.Libelle.Contains("Abattement de 40 %", StringComparison.Ordinal) && l.Montant == 4_000m && l.Reference.Contains("158 3 2°", StringComparison.Ordinal));
        Assert.Contains(r.Trace, l => l.Libelle.Contains("CSG déductible", StringComparison.Ordinal) && l.Montant == 680m && l.Reference.Contains("154 quinquies", StringComparison.Ordinal));
        Assert.Empty(CalculRcm.Calculer(new RevenusCapitaux(), P).Trace);
    }

    // ---------- Plus-values ----------

    [Fact]
    public void PlusValues_Simulateur_V27_sans_option_pfu_sur_assiette_brute()
    {
        var r = CalculPlusValues.Calculer(new PlusValuesMobilieres(Case3VG: 20_000m), false, P);
        Assert.Equal(20_000m, r.AssiettePfu);
        Assert.Equal(0m, r.AuBareme);
        Assert.Equal(20_000m, r.BasePs);
        Assert.Equal(0m, r.AbattementReintegreRfr);
    }

    [Fact]
    public void PlusValues_Simulateur_V28_option_3SG_deduit_au_bareme_base_ps_avant_abattement()
    {
        var r = CalculPlusValues.Calculer(new PlusValuesMobilieres(Case3VG: 20_000m, Case3SG: 10_000m), true, P);
        Assert.Equal(0m, r.AssiettePfu);
        Assert.Equal(10_000m, r.AuBareme);
        Assert.Equal(20_000m, r.BasePs);
        Assert.Equal(10_000m, r.AbattementReintegreRfr);
    }

    [Fact]
    public void PlusValues_Simulateur_V48_3SG_superieur_a_3VG_refuse_et_3VH_sans_effet()
    {
        var ex = Assert.Throws<ArgumentException>(() => new PlusValuesMobilieres(Case3VG: 2_000m, Case3SG: 3_000m));
        Assert.Contains("3SG", ex.Message, StringComparison.Ordinal);
        var r = CalculPlusValues.Calculer(new PlusValuesMobilieres(Case3VG: 1_000m, Case3SG: 1_000m, Case3VH: 9_000m), true, P);
        Assert.Equal(0m, r.AuBareme);
        Assert.Equal(1_000m, r.AbattementReintegreRfr);
        Assert.Equal(1_000m, r.BasePs);
    }

    [Fact]
    public void PlusValues_trace_et_vide_si_aucune_plus_value()
    {
        var r = CalculPlusValues.Calculer(new PlusValuesMobilieres(Case3VG: 20_000m, Case3SG: 10_000m), true, P);
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
        Assert.Contains(r.Trace, l => l.Montant == 10_000m && l.Reference.Contains("150-0 D", StringComparison.Ordinal));
        Assert.Empty(CalculPlusValues.Calculer(new PlusValuesMobilieres(), false, P).Trace);
    }

    // ---------- Foncier ----------

    [Fact]
    public void Foncier_Simulateur_V29_micro_au_seuil()
    {
        var r = CalculFoncier.Calculer(new RevenusFonciers(Case4BE: 15_000m), P);
        Assert.Equal(4_500m, r.AbattementMicro);
        Assert.Equal(10_500m, r.RevenuNet);
        Assert.Equal(10_500m, r.BasePs);
    }

    [Fact]
    public void Foncier_Simulateur_V42_abattement_micro_arrondi_0_50_compte_pour_1()
    {
        var r = CalculFoncier.Calculer(new RevenusFonciers(Case4BE: 10_005m), P);
        Assert.Equal(3_002m, r.AbattementMicro);
        Assert.Equal(7_003m, r.RevenuNet);
    }

    [Fact]
    public void Foncier_Simulateur_V30_deficit_4BC_imputable_et_4BD_sans_effet()
    {
        var r = CalculFoncier.Calculer(new RevenusFonciers(Case4BC: 10_700m, Case4BD: 5_000m), P);
        Assert.Equal(-10_700m, r.RevenuNet);
        Assert.Equal(0m, r.BasePs);
    }

    [Fact]
    public void Foncier_Simulateur_V31_reel_benefice_moins_deficits_anterieurs()
    {
        var r = CalculFoncier.Calculer(new RevenusFonciers(Case4BA: 8_000m, Case4BD: 3_000m), P);
        Assert.Equal(5_000m, r.RevenuNet);
        Assert.Equal(5_000m, r.BasePs);
        Assert.Equal(0m, r.AbattementMicro);
    }

    [Fact]
    public void Foncier_Simulateur_V37_micro_au_dela_de_15000_refuse()
    {
        Assert.Equal(10_500m, CalculFoncier.Calculer(new RevenusFonciers(Case4BE: 15_000m), P).RevenuNet);
        var ex = Assert.Throws<ArgumentException>(() => CalculFoncier.Calculer(new RevenusFonciers(Case4BE: 15_001m), P));
        Assert.Contains("4BE", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Foncier_NON_SOURCE_4BC_plafonne_a_21400_4BB_sans_effet_4BD_superieur_au_benefice_et_micro_ignore_4BD()
    {
        Assert.Equal(-21_400m, CalculFoncier.Calculer(new RevenusFonciers(Case4BC: 21_400m), P).RevenuNet);
        Assert.Throws<ArgumentException>(() => CalculFoncier.Calculer(new RevenusFonciers(Case4BC: 21_401m), P));
        Assert.Equal(0m, CalculFoncier.Calculer(new RevenusFonciers(Case4BB: 9_000m), P).RevenuNet);
        Assert.Equal(0m, CalculFoncier.Calculer(new RevenusFonciers(Case4BA: 1_000m, Case4BD: 3_000m), P).RevenuNet);
        Assert.Equal(7_000m, CalculFoncier.Calculer(new RevenusFonciers(Case4BE: 10_000m, Case4BD: 3_000m), P).RevenuNet);
    }

    [Fact]
    public void Foncier_trace_avec_references()
    {
        var r = CalculFoncier.Calculer(new RevenusFonciers(Case4BE: 15_000m), P);
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
        Assert.Contains(r.Trace, l => l.Montant == 4_500m && l.Reference.Contains("CGI art. 32 1", StringComparison.Ordinal));
        Assert.Empty(CalculFoncier.Calculer(new RevenusFonciers(), P).Trace);
    }

    // ---------- Validation en entrée et références d'arrondi ----------

    [Fact]
    public void Calculs_revalident_une_instance_incoherente_obtenue_par_with()
    {
        var capitaux = new RevenusCapitaux(Case2DC: 10_000m, Case2BH: 5_000m) with { Case2DC = 1_000m };
        Assert.Throws<ArgumentException>(() => CalculRcm.Calculer(capitaux, P));
        var plusValues = new PlusValuesMobilieres(Case3VG: 5_000m, Case3SG: 3_000m) with { Case3VG = 2_000m };
        Assert.Throws<ArgumentException>(() => CalculPlusValues.Calculer(plusValues, true, P));
        var fonciers = new RevenusFonciers(Case4BE: 10_000m) with { Case4BA = 5m };
        Assert.Throws<ArgumentException>(() => CalculFoncier.Calculer(fonciers, P));
    }

    [Fact]
    public void Lignes_d_arrondi_citent_l_art_1657_et_le_cas_du_simulateur()
    {
        var csg = CalculRcm.Calculer(new RevenusCapitaux(Case2DC: 10_125m, Case2BH: 10_125m, OptionBareme: true), P);
        Assert.Contains(csg.Trace, l => l.Libelle.Contains("CSG déductible", StringComparison.Ordinal) && l.Reference.Contains("CGI art. 1657 1", StringComparison.Ordinal) && l.Reference.Contains("V44", StringComparison.Ordinal));
        Assert.Contains(csg.Trace, l => l.Libelle.Contains("Abattement de 40 %", StringComparison.Ordinal) && l.Reference.Contains("CGI art. 1657 1", StringComparison.Ordinal));
        var micro = CalculFoncier.Calculer(new RevenusFonciers(Case4BE: 10_005m), P);
        Assert.Contains(micro.Trace, l => l.Libelle.Contains("micro-foncier", StringComparison.Ordinal) && l.Reference.Contains("CGI art. 1657 1", StringComparison.Ordinal) && l.Reference.Contains("V42", StringComparison.Ordinal));
        var pfu = Pfu.Calculer(CalculRcm.Calculer(new RevenusCapitaux(Case2TR: 1_003m, Case2BH: 1_003m), P), CalculPlusValues.Calculer(new PlusValuesMobilieres(Case3VG: 1_003m), false, P), P);
        var ligne = Assert.Single(pfu.Trace, l => l.Libelle.Contains("Arrondi", StringComparison.Ordinal));
        Assert.StartsWith("arrondi à l'euro le plus proche (CGI art. 1657 1, inférence)", ligne.Reference, StringComparison.Ordinal);
        Assert.Contains("V54", ligne.Reference, StringComparison.Ordinal);
        var ps = PrelevementsSociaux.Calculer(0m, 1_005m, 7_003m, P.PrelevementsSociaux);
        Assert.All(ps.Trace.Where(l => l.Libelle.Contains("arrondie", StringComparison.Ordinal)), l => Assert.Contains("CGI art. 1657 1", l.Reference, StringComparison.Ordinal));
        var cdhr = Cdhr.Calculer(new EntreeCdhr(331_117m, false, 1, 0m, 2_434m, 0m, 42_383m), FabriqueParametres.Cdhr(2025));
        Assert.Contains(cdhr.Trace, l => l.Libelle.StartsWith("A : Arrondi", StringComparison.Ordinal) && l.Reference.Contains("CGI art. 1657 1", StringComparison.Ordinal) && l.Reference.Contains("V41b", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(-1, 0, 0, "baseRcm")]
    [InlineData(0, -1, 0, "basePlusValues")]
    [InlineData(0, 0, -1, "baseFonciere")]
    public void Ps_base_negative_nomme_le_parametre_fautif(int rcm, int pv, int foncier, string nom)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => PrelevementsSociaux.Calculer(rcm, pv, foncier, P.PrelevementsSociaux));
        Assert.Equal(nom, ex.ParamName);
    }
}
