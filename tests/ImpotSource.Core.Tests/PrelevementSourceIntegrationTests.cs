using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

/// <summary>Intégration du prélèvement à la source au résultat de bout en bout (<see cref="ImpotFoyer.Calculer"/>).</summary>
public class PrelevementSourceIntegrationTests
{
    [Fact]
    public void Resultat_expose_taux_acomptes_et_regularisation()
    {
        var foyer = PasOutils.Celibataire(40_000m, fonciers: new RevenusFonciers(Case4BE: 10_000m), pas: new PrelevementSourceFoyer(Case8HV: 3_000m, Case8HW: 800m));
        var r = PasOutils.Impot(foyer);
        var pas = r.PrelevementSource;
        Assert.NotNull(pas);
        Assert.Equal(12.8m, pas.TauxFoyer.Taux);
        Assert.Null(pas.Individualises);
        Assert.Equal(7_000m, pas.Acomptes.Assiette);
        Assert.Equal(12.8m, pas.Acomptes.TauxPourcent);
        Assert.Equal(175m, pas.Acomptes.MontantMensuelDu);
        Assert.Equal(2_204m, pas.Regularisation.Solde);
        Assert.Equal(3_408m, pas.Regularisation.MontantRestantAPayerTotal);
    }

    [Fact]
    public void Couple_expose_les_taux_individualises()
    {
        var r = PasOutils.Impot(PasOutils.EnCouple(80_000m, 20_000m));
        Assert.NotNull(r.PrelevementSource!.Individualises);
        Assert.Equal(16.4m, r.PrelevementSource.Individualises!.TauxDeclarant1);
        Assert.Equal(0.6m, r.PrelevementSource.Individualises.TauxDeclarant2);
    }

    [Fact]
    public void Acomptes_au_taux_du_foyer_et_non_au_taux_individualise_I4()
    {
        var r = PasOutils.Impot(PasOutils.EnCouple(50_000m, 30_000m, fonciers: new RevenusFonciers(Case4BE: 10_000m)));
        Assert.Equal(11.4m, r.PrelevementSource!.Acomptes.TauxPourcent);
        Assert.Equal(167m, r.PrelevementSource.Acomptes.MontantMensuelDu);
    }

    [Fact]
    public void Deficit_foncier_assiette_des_acomptes_comptee_zero_NON_SOURCE()
    {
        var r = PasOutils.Impot(PasOutils.Celibataire(40_000m, fonciers: new RevenusFonciers(Case4BC: 5_000m)));
        Assert.Equal(0m, r.PrelevementSource!.Acomptes.Assiette);
        Assert.Equal(0m, r.PrelevementSource.Acomptes.MontantMensuelDu);
    }

    [Fact]
    public void Taux_nul_204_H_II_acompte_d_impot_nul_NON_SOURCE()
    {
        var foyer = PasOutils.Celibataire(
            25_000m, fonciers: new RevenusFonciers(Case4BE: 1_000m), pas: new PrelevementSourceFoyer(ImpotNulDeuxDernieresAnnees: true));
        var r = PasOutils.Impot(foyer);
        Assert.True(r.PrelevementSource!.TauxFoyer.TauxNul204HII);
        Assert.Equal(0m, r.PrelevementSource.Acomptes.IrMensuel);
        Assert.Equal(10m, r.PrelevementSource.Acomptes.PsMensuel);
    }

    [Fact]
    public void Cas_V85_taux_nul_sur_un_foyer_discriminant_NON_SOURCE()
    {
        var avec = PasOutils.Taux(PasOutils.Celibataire(32_000m, pas: new PrelevementSourceFoyer(ImpotNulDeuxDernieresAnnees: true)));
        var sans = PasOutils.Taux(PasOutils.Celibataire(32_000m));
        Assert.Equal(0m, avec.Taux);
        Assert.Equal(5.8m, sans.Taux);
        var nonDiscriminant = PasOutils.Taux(PasOutils.Celibataire(19_400m, pas: new PrelevementSourceFoyer(ImpotNulDeuxDernieresAnnees: true)));
        Assert.True(nonDiscriminant.TauxNul204HII);
        Assert.True(nonDiscriminant.ImpotNonMisEnRecouvrement);
    }

    [Fact]
    public void Cas_V86_acompte_trimestriel_distinct_de_trois_mensualites_NON_SOURCE()
    {
        var r = PasOutils.Impot(PasOutils.Celibataire(40_000m, fonciers: new RevenusFonciers(Case4BE: 10_021m)));
        Assert.Equal(7_015m, r.PrelevementSource!.Acomptes.Assiette);
        Assert.Equal(176m, r.PrelevementSource.Acomptes.MontantMensuelDu);
        Assert.Equal(224m, r.PrelevementSource.Acomptes.IrTrimestriel);
        Assert.Equal(302m, r.PrelevementSource.Acomptes.PsTrimestriel);
        Assert.Equal(526m, r.PrelevementSource.Acomptes.MontantTrimestrielDu);
    }

    [Fact]
    public void Cas_V87_seuil_de_5_euros_non_applique_comme_le_simulateur()
    {
        var petit = PasOutils.Impot(PasOutils.Celibataire(15_000m, fonciers: new RevenusFonciers(Case4BE: 300m)));
        Assert.Equal(210m, petit.PrelevementSource!.Acomptes.Assiette);
        Assert.Equal(3m, petit.PrelevementSource.Acomptes.TotalMensuel);
        Assert.True(petit.PrelevementSource.Acomptes.MensuelDu);
        Assert.Equal(3m, petit.PrelevementSource.Acomptes.MontantMensuelDu);

        var discriminant = PasOutils.Impot(PasOutils.Celibataire(40_000m, fonciers: new RevenusFonciers(Case4BE: 400m)));
        Assert.Equal(9.9m, discriminant.PrelevementSource!.TauxFoyer.Taux);
        Assert.Equal(2m, discriminant.PrelevementSource.Acomptes.IrMensuel);
        Assert.Equal(4m, discriminant.PrelevementSource.Acomptes.PsMensuel);
        Assert.Equal(6m, discriminant.PrelevementSource.Acomptes.MontantMensuelDu);
    }

    [Fact]
    public void La_trace_du_PAS_est_dans_son_resultat_et_la_trace_de_l_impot_est_inchangee()
    {
        var r = PasOutils.Impot(PasOutils.Celibataire(40_000m, pas: new PrelevementSourceFoyer(Case8HV: 3_600m)));
        var trace = r.PrelevementSource!.Trace;
        Assert.Single(trace, l => l.Code == CodesTrace.PasTaux);
        Assert.Single(trace, l => l.Code == CodesTrace.RegularisationSolde);
        Assert.Single(trace, l => l.Code == CodesTrace.AcomptesAssiette);
        Assert.All(trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
        Assert.All(trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Code)));
        Assert.Contains("Impôt net", r.Trace[^1].Libelle, StringComparison.Ordinal);
        Assert.DoesNotContain(r.Trace, l => l.Code.StartsWith("pas.", StringComparison.Ordinal));
    }

    [Fact]
    public void Sans_parametres_PAS_le_resultat_est_inchange()
    {
        var p = PasOutils.Params;
        var sans = new ParametresFoyer(p.Impot, p.RevenuImposable, p.Cehr, p.Cdhr, p.Categories, p.ReductionsCredits);
        var foyer = PasOutils.Celibataire(40_000m);
        var r = ImpotFoyer.Calculer(foyer, sans);
        Assert.Null(r.PrelevementSource);
        Assert.Equal(3_904m, r.ImpotNet);
        Assert.DoesNotContain(r.Trace, l => l.Code.StartsWith("pas.", StringComparison.Ordinal));
    }

    [Fact]
    public void Le_PAS_ne_modifie_aucun_montant_de_l_impot()
    {
        var foyer = PasOutils.Celibataire(40_000m, fonciers: new RevenusFonciers(Case4BE: 10_000m));
        var p = PasOutils.Params;
        var avec = ImpotFoyer.Calculer(foyer, p);
        var sans = ImpotFoyer.Calculer(foyer, new ParametresFoyer(p.Impot, p.RevenuImposable, p.Cehr, p.Cdhr, p.Categories, p.ReductionsCredits));
        Assert.Equal(sans.ImpotNet, avec.ImpotNet);
        Assert.Equal(sans.SoldeAPayer, avec.SoldeAPayer);
        Assert.Equal(sans.PrelevementsSociaux.Total, avec.PrelevementsSociaux.Total);
    }
}
