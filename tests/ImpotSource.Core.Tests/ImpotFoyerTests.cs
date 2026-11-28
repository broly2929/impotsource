using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>Impôt du foyer de bout en bout : barème, PFU, CEHR, CDHR, crédit 2CK, RFR et prélèvements sociaux (J5).</summary>
public class ImpotFoyerTests
{
    private static readonly ParametresFoyer P = FabriqueParametres.Foyer(2025);

    private static Foyer F(
        decimal salaires = 0m, RevenusCapitaux? c = null, PlusValuesMobilieres? pv = null, RevenusFonciers? f = null,
        SituationFoyer? situation = null)
        => new(situation ?? new SituationFoyer(SituationFamiliale.Celibataire), new RevenusPersonne(salaires), capitaux: c, plusValues: pv, fonciers: f);

    [Fact]
    public void Simulateur_V25_pfu_ajoute_a_l_impot_sans_decote_et_credit_2CK()
    {
        var r = ImpotFoyer.Calculer(F(30_000m, new RevenusCapitaux(Case2DC: 10_000m, Case2BH: 10_000m, Case2CK: 1_280m)), P);
        Assert.Equal(1_564m, r.Impot.ImpotApresDecote);
        Assert.Equal(1_280m, r.Pfu.Montant);
        Assert.Equal(37_000m, r.Rfr.Valeur);
        Assert.Equal(2_844m, r.ImpotAvantCredits);
        Assert.Equal(1_280m, r.Credit2Ck);
        Assert.Equal(1_564m, r.ImpotNet);
        Assert.Equal(0m, r.PrelevementsSociaux.Total);
    }

    [Fact]
    public void Simulateur_V32b_credit_2CK_restituable()
    {
        var r = ImpotFoyer.Calculer(F(0m, new RevenusCapitaux(Case2TR: 1_000m, Case2BH: 1_000m, Case2CK: 128m, OptionBareme: true)), P);
        Assert.Equal(932m, r.Rfr.Valeur);
        Assert.Equal(0m, r.ImpotAvantCredits);
        Assert.Equal(-128m, r.ImpotNet);
    }

    [Fact]
    public void Simulateur_V39a_cehr_et_cdhr_sur_le_rfr_calcule()
    {
        var r = ImpotFoyer.Calculer(F(0m, new RevenusCapitaux(Case2DC: 310_000m, Case2BH: 310_000m)), P);
        Assert.Equal(310_000m, r.RfrRetenu);
        Assert.Equal(39_680m, r.Pfu.Montant);
        Assert.Equal(1_800m, r.Cehr.Contribution);
        Assert.Equal(310_000m, r.RevenuCdhr);
        Assert.Equal(8_020m, r.Cdhr.Contribution);
        Assert.Equal(49_500m, r.ImpotAvantCredits);
    }

    [Fact]
    public void Simulateur_V40b_V40c_residence_alternee_et_enfant_exclusif_comptent_chacun_1500()
    {
        var alternee = ImpotFoyer.Calculer(F(0m, new RevenusCapitaux(Case2DC: 310_000m, Case2BH: 310_000m), situation: new SituationFoyer(SituationFamiliale.Celibataire, enfantsResidenceAlternee: 1)), P);
        var exclusif = ImpotFoyer.Calculer(F(0m, new RevenusCapitaux(Case2DC: 310_000m, Case2BH: 310_000m), situation: new SituationFoyer(SituationFamiliale.Celibataire, enfantsExclusifs: 1)), P);
        Assert.Equal(6_520m, alternee.Cdhr.Contribution);
        Assert.Equal(6_520m, exclusif.Cdhr.Contribution);
        Assert.Equal(48_000m, alternee.ImpotAvantCredits);
        Assert.Equal(48_000m, exclusif.ImpotAvantCredits);
    }

    [Fact]
    public void Simulateur_V41b_cdhr_a_arrondi_avant_la_difference()
    {
        var r = ImpotFoyer.Calculer(F(0m, new RevenusCapitaux(Case2DC: 331_117m, Case2BH: 331_117m), situation: new SituationFoyer(SituationFamiliale.Celibataire, enfantsResidenceAlternee: 1)), P);
        Assert.Equal(42_383m, r.Pfu.Montant);
        Assert.Equal(2_434m, r.Cehr.Contribution);
        Assert.Equal(19_906m, r.Cdhr.Contribution);
        Assert.Equal(64_723m, r.ImpotAvantCredits);
    }

    [Fact]
    public void Simulateur_V38_cehr_et_cdhr_non_redevable()
    {
        var r = ImpotFoyer.Calculer(F(333_340m), P);
        Assert.Equal(318_785m, r.Rfr.Valeur);
        Assert.Equal(119_977m, r.Impot.ImpotApresDecote);
        Assert.Equal(2_064m, r.Cehr.Contribution);
        Assert.Equal(0m, r.Cdhr.Contribution);
        Assert.Equal(122_041m, r.ImpotNet);
    }

    [Fact]
    public void Simulateur_V43_ps_sans_seuil_de_61_euros()
    {
        var r = ImpotFoyer.Calculer(F(30_000m, pv: new PlusValuesMobilieres(Case3VG: 300m)), P);
        Assert.Equal(38m, r.Pfu.Montant);
        Assert.Equal(56m, r.PrelevementsSociaux.Total);
        Assert.Equal(1_602m, r.ImpotAvantCredits);
    }

    [Fact]
    public void RFR_fourni_remplace_le_rfr_calcule_pour_cehr_et_cdhr()
    {
        var calcule = ImpotFoyer.Calculer(F(30_000m), P);
        var fourni = ImpotFoyer.Calculer(F(30_000m), P, rfr: 318_785m);
        Assert.Equal(27_000m, calcule.Rfr.Valeur);
        Assert.Equal(27_000m, fourni.Rfr.Valeur);
        Assert.Equal(318_785m, fourni.RfrRetenu);
        Assert.Equal(2_064m, fourni.Cehr.Contribution);
        Assert.Equal(0m, calcule.Cehr.Contribution);
        Assert.Throws<ArgumentOutOfRangeException>(() => ImpotFoyer.Calculer(F(30_000m), P, rfr: -1m));
    }

    [Fact]
    public void NON_SOURCE_cdhr_retire_l_abattement_de_40_pour_cent_du_revenu_r_avec_option()
    {
        var r = ImpotFoyer.Calculer(F(0m, new RevenusCapitaux(Case2DC: 400_000m, OptionBareme: true)), P);
        Assert.Equal(160_000m, r.Rfr.Abattements);
        Assert.Equal(r.RfrRetenu - 160_000m, r.RevenuCdhr);
    }

    [Fact]
    public void Foyer_sans_categories_equivaut_a_l_impot_brut()
    {
        var foyer = F(60_000m);
        var attendu = ImpotBrut.Calculer(foyer, P.Impot, P.RevenuImposable);
        var r = ImpotFoyer.Calculer(foyer, P);
        Assert.Equal(attendu.Impot.ImpotApresDecote, r.ImpotNet);
        Assert.Equal(0m, r.Pfu.Montant);
        Assert.Equal(0m, r.PrelevementsSociaux.Total);
        Assert.Equal(attendu.RevenuImposable.RevenuImposable, r.RevenuImposable.RevenuImposable);
    }

    [Fact]
    public void Trace_concatenee_avec_references_et_total()
    {
        var r = ImpotFoyer.Calculer(F(30_000m, new RevenusCapitaux(Case2DC: 10_000m, Case2CK: 1_280m), new PlusValuesMobilieres(Case3VG: 1_000m), new RevenusFonciers(Case4BE: 5_000m)), P);
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
        Assert.Equal(r.RevenuImposable.Trace[0], r.Trace[0]);
        Assert.Contains(r.Trace, l => l.Libelle.StartsWith("PFU", StringComparison.Ordinal));
        Assert.Contains(r.Trace, l => l.Libelle.StartsWith("RFR", StringComparison.Ordinal));
        Assert.Contains(r.Trace, l => l.Libelle.StartsWith("Prélèvements sociaux", StringComparison.Ordinal));
        Assert.Contains(r.Trace, l => l.Libelle.Contains("Crédit d'impôt 2CK", StringComparison.Ordinal) && l.Montant == 1_280m);
        Assert.Contains("Impôt net", r.Trace[^1].Libelle, StringComparison.Ordinal);
        Assert.Equal(r.ImpotNet, r.Trace[^1].Montant);
    }

    [Fact]
    public void Arguments_nuls_rejetes()
    {
        Assert.Throws<ArgumentNullException>(() => ImpotFoyer.Calculer(null!, P));
        Assert.Throws<ArgumentNullException>(() => ImpotFoyer.Calculer(F(), null!));
    }
}
