using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>Intégration des revenus catégoriels (RCM et plus-values au barème, foncier, CSG déductible) dans le revenu imposable (J5).</summary>
public class RevenuImposableCategoriesTests
{
    private static readonly ParametresRevenuImposable Rev = FabriqueParametres.RevenuImposable(2025);
    private static readonly ParametresCategories Cat = FabriqueParametres.Categories(2025);

    private static Foyer F(decimal salaires = 30_000m, RevenusCapitaux? c = null, PlusValuesMobilieres? pv = null, RevenusFonciers? f = null, ChargesDeductibles? charges = null)
        => new(new SituationFoyer(SituationFamiliale.Celibataire), new RevenusPersonne(salaires), charges: charges, capitaux: c, plusValues: pv, fonciers: f);

    private static ResultatRevenuImposable Calc(Foyer foyer) => RevenuImposable.Calculer(foyer, Rev, Cat);

    [Fact]
    public void Simulateur_V25_rcm_au_pfu_hors_revenu_brut_global()
    {
        var r = Calc(F(c: new RevenusCapitaux(Case2DC: 10_000m, Case2BH: 10_000m, Case2CK: 1_280m)));
        Assert.Equal(27_000m, r.RevenuBrutGlobal);
        Assert.Equal(27_000m, r.RevenuImposable);
    }

    [Fact]
    public void Simulateur_V26_option_rcm_au_bareme_csg_deductible_en_charges()
    {
        var r = Calc(F(c: new RevenusCapitaux(Case2DC: 10_000m, Case2BH: 10_000m, OptionBareme: true)));
        Assert.Equal(33_000m, r.RevenuBrutGlobal);
        Assert.Equal(680m, r.CsgDeductibleCalculee);
        Assert.Equal(680m, r.TotalCharges);
        Assert.Equal(32_320m, r.RevenuImposable);
        Assert.Contains(r.Trace, l => l.Libelle.Contains("CSG déductible calculée", StringComparison.Ordinal) && l.Montant == 680m);
    }

    [Fact]
    public void Simulateur_V28_plus_values_au_bareme_apres_3SG()
    {
        var r = Calc(F(c: new RevenusCapitaux(OptionBareme: true), pv: new PlusValuesMobilieres(Case3VG: 20_000m, Case3SG: 10_000m)));
        Assert.Equal(37_000m, r.RevenuBrutGlobal);
        Assert.Equal(37_000m, r.RevenuImposable);
    }

    [Fact]
    public void Simulateur_V29_micro_foncier_net_dans_le_revenu_brut_global()
        => Assert.Equal(37_500m, Calc(F(f: new RevenusFonciers(Case4BE: 15_000m))).RevenuImposable);

    [Fact]
    public void Simulateur_V30_deficit_4BC_impute_sur_le_revenu_global()
    {
        var r = Calc(F(50_000m, f: new RevenusFonciers(Case4BC: 10_700m, Case4BD: 5_000m)));
        Assert.Equal(34_300m, r.RevenuBrutGlobal);
        Assert.Equal(34_300m, r.RevenuImposable);
    }

    [Fact]
    public void Simulateur_V45_toutes_categories_avec_option()
    {
        var r = Calc(F(
            c: new RevenusCapitaux(Case2DC: 8_000m, Case2TR: 2_000m, Case2BH: 10_000m, OptionBareme: true),
            pv: new PlusValuesMobilieres(Case3VG: 5_000m, Case3SG: 2_500m), f: new RevenusFonciers(Case4BA: 3_000m)));
        Assert.Equal(39_300m, r.RevenuBrutGlobal);
        Assert.Equal(38_620m, r.RevenuImposable);
    }

    [Fact]
    public void Simulateur_V44_csg_deductible_arrondie()
    {
        var r = Calc(F(c: new RevenusCapitaux(Case2DC: 10_125m, Case2BH: 10_125m, OptionBareme: true)));
        Assert.Equal(33_075m, r.RevenuBrutGlobal);
        Assert.Equal(32_386m, r.RevenuImposable);
    }

    [Fact]
    public void NON_SOURCE_csg_deductible_calculee_s_ajoute_a_la_case_6DE()
    {
        var r = Calc(F(c: new RevenusCapitaux(Case2DC: 10_000m, Case2BH: 10_000m, OptionBareme: true), charges: new ChargesDeductibles(CsgDeductible: 100m)));
        Assert.Equal(780m, r.TotalCharges);
        Assert.Equal(32_220m, r.RevenuImposable);
    }

    [Fact]
    public void NON_SOURCE_deficit_foncier_ne_cree_pas_de_deficit_global()
    {
        var r = Calc(F(0m, f: new RevenusFonciers(Case4BC: 1_000m)));
        Assert.Equal(0m, r.RevenuBrutGlobal);
        Assert.Equal(0m, r.RevenuImposable);
    }

    [Fact]
    public void Foyer_sans_categories_inchange_avec_ou_sans_parametres_categoriels()
    {
        var foyer = F();
        var sans = RevenuImposable.Calculer(foyer, Rev);
        var avec = Calc(foyer);
        Assert.Equal(sans.RevenuImposable, avec.RevenuImposable);
        Assert.Equal(sans.Trace, avec.Trace);
        Assert.Equal(0m, avec.CsgDeductibleCalculee);
        Assert.Equal(0m, avec.DeductionPer);
    }

    [Fact]
    public void Categories_sans_parametres_categoriels_rejetees()
    {
        Assert.Throws<ArgumentException>(() => RevenuImposable.Calculer(F(f: new RevenusFonciers(Case4BE: 1_000m)), Rev));
        Assert.Throws<ArgumentException>(() => RevenuImposable.Calculer(F(c: new RevenusCapitaux(Case2DC: 1_000m)), Rev));
        Assert.Throws<ArgumentException>(() => RevenuImposable.Calculer(F(pv: new PlusValuesMobilieres(Case3VG: 1_000m)), Rev));
    }

    [Fact]
    public void Deduction_per_exposee_pour_le_rfr()
    {
        var r = Calc(F(50_000m, charges: new ChargesDeductibles(PerDeclarant1: new VersementsPer(1_000m, 5_000m))));
        Assert.Equal(1_000m, r.DeductionPer);
        Assert.Equal(44_000m, r.RevenuImposable);
    }

    [Fact]
    public void Trace_des_categories_avant_le_revenu_brut_global()
    {
        var r = Calc(F(f: new RevenusFonciers(Case4BE: 15_000m)));
        var trace = r.Trace.ToList();
        var iAbattement = trace.FindIndex(l => l.Libelle.Contains("micro-foncier", StringComparison.Ordinal));
        var iBrut = trace.FindIndex(l => l.Libelle.Contains("Revenu brut global (", StringComparison.Ordinal));
        Assert.True(iAbattement >= 0 && iAbattement < iBrut);
    }

    private static ChargesDeductibles Per(decimal cotisations, decimal plafond, decimal csg6de = 0m)
        => new(CsgDeductible: csg6de, PerDeclarant1: new VersementsPer(cotisations, plafond));

    [Fact]
    public void Simulateur_V46_V47_V47b_csg_deductible_et_abattement()
    {
        var v46 = Calc(F(c: new RevenusCapitaux(Case2DC: 1_000m, Case2FU: 1_000m, Case2BH: 1_000m, OptionBareme: true)));
        Assert.Equal(28_200m, v46.RevenuBrutGlobal);
        Assert.Equal(28_132m, v46.RevenuImposable);
        var v47 = Calc(F(c: new RevenusCapitaux(Case2TR: 1_000m, Case2DF: 1_000m)));
        Assert.Equal(0m, v47.CsgDeductibleCalculee);
        Assert.Equal(27_000m, v47.RevenuImposable);
        var v47b = Calc(F(c: new RevenusCapitaux(Case2TR: 1_000m, Case2DF: 1_000m, OptionBareme: true)));
        Assert.Equal(28_000m, v47b.RevenuBrutGlobal);
        Assert.Equal(27_932m, v47b.RevenuImposable);
    }

    [Fact]
    public void Simulateur_V52b_V52_per_limite_au_revenu_brut_global_et_expose_effectif()
    {
        var v52b = Calc(F(10_000m, charges: Per(10_000m, 20_000m)));
        Assert.Equal(9_000m, v52b.RevenuBrutGlobal);
        Assert.Equal(9_000m, v52b.DeductionPer);
        Assert.Equal(0m, v52b.RevenuImposable);
        var v52 = Calc(F(10_000m, f: new RevenusFonciers(Case4BC: 5_000m), charges: Per(10_000m, 20_000m)));
        Assert.Equal(4_000m, v52.RevenuBrutGlobal);
        Assert.Equal(4_000m, v52.DeductionPer);
        Assert.Equal(4_000m, v52.TotalCharges);
        Assert.Equal(0m, v52.RevenuImposable);
        Assert.Contains(v52.Trace, l => l.Libelle.Contains("Déduction PER effective", StringComparison.Ordinal) && l.Montant == 4_000m);
    }

    [Fact]
    public void Simulateur_V53_V53b_csg_imputee_avant_le_per()
    {
        var c = new RevenusCapitaux(Case2DC: 10_000m, Case2BH: 10_000m, OptionBareme: true);
        var v53 = Calc(F(1_000m, c: c, charges: Per(10_000m, 20_000m)));
        Assert.Equal(6_491m, v53.RevenuBrutGlobal);
        Assert.Equal(680m, v53.CsgDeductibleCalculee);
        Assert.Equal(5_811m, v53.DeductionPer);
        Assert.Equal(0m, v53.RevenuImposable);
        var v53b = Calc(F(1_000m, c: c, charges: Per(10_000m, 20_000m, csg6de: 3_000m)));
        Assert.Equal(3_680m, v53b.CsgDeductibleCalculee + 3_000m);
        Assert.Equal(2_811m, v53b.DeductionPer);
        Assert.Equal(0m, v53b.RevenuImposable);
    }

    [Fact]
    public void NON_SOURCE_ordre_csg_puis_pensions_alimentaires_puis_per()
    {
        var charges = new ChargesDeductibles(AutresPensionsAlimentaires: 3_000m, PerDeclarant1: new VersementsPer(10_000m, 20_000m));
        var r = Calc(F(10_000m, charges: charges));
        Assert.Equal(6_000m, r.DeductionPer);
        Assert.Equal(9_000m, r.TotalCharges);
    }
}
