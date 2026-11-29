using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>Assemblage des réductions et crédits J6 (<see cref="ReductionsCredits"/>) et intégration dans <see cref="ImpotFoyer"/>.</summary>
public class ReductionsCreditsTests
{
    private static readonly ParametresFoyer PF = FabriqueParametres.Foyer(2025);

    private static Foyer Seul(decimal salaires, ReductionsCreditsFoyer? c = null, RevenusCapitaux? capitaux = null, SituationFoyer? situation = null)
        => new(situation ?? new SituationFoyer(SituationFamiliale.Celibataire), new RevenusPersonne(salaires), capitaux: capitaux, reductionsCredits: c);

    private static ResultatReductionsCredits Assembler(Foyer foyer, decimal impotApresDecote)
        => ReductionsCredits.Calculer(foyer, RevenuImposable.Calculer(foyer, PF.RevenuImposable, PF.Categories), impotApresDecote, PF.ReductionsCredits);

    private static decimal Montant(IReadOnlyList<LigneTrace> trace, string code) => Assert.Single(trace, l => l.Code == code).Montant;

    [Fact]
    public void Reductions_limitees_a_l_impot_apres_decote_V64()
    {
        var r = Assembler(Seul(22_222m, new ReductionsCreditsFoyer(Case7UF: 1_000m)), 445m);
        Assert.Equal(660m, r.Dons.Reduction);
        Assert.Equal(445m, r.ReductionsImputees);
        Assert.Equal(215m, r.ReductionsPerdues);
        Assert.Equal(0m, r.ImpotApresReductions);
        Assert.Equal(445m, Montant(r.Trace, CodesTrace.ReductionsTotal));
        Assert.Equal(215m, Montant(r.Trace, CodesTrace.ReductionsPerdues));
    }

    [Fact]
    public void Scolarite_imputee_avant_les_dons()
    {
        var foyer = new Foyer(
            new SituationFoyer(SituationFamiliale.Celibataire, 1), new RevenusPersonne(55_556m), reductionsCredits: new ReductionsCreditsFoyer(Case7EA: 1, Case7UF: 1_000m));
        var r = Assembler(foyer, 100m);
        Assert.Equal(61m, r.ReductionScolariteImputee);
        Assert.Equal(39m, r.ReductionDonsImputee);
        Assert.Equal(100m, r.ReductionsImputees);
    }

    [Fact]
    public void Credits_non_limites_par_l_impot_et_plafonnement_sur_garde_et_salarie_a_domicile()
    {
        var foyer = new Foyer(
            new SituationFoyer(SituationFamiliale.Marie, 3), new RevenusPersonne(100_000m), new RevenusPersonne(100_000m),
            reductionsCredits: new ReductionsCreditsFoyer(Case7DQ: true, Case7DB: 20_000m, Case7GA: 4_000m, Case7GB: 4_000m, Case7GC: 4_000m, Case0DA: 1980, Case0DB: 1980));
        var r = Assembler(foyer, 34_173m);
        Assert.Equal(9_000m, r.CreditSalarieDomicile);
        Assert.Equal(5_250m, r.CreditGarde);
        Assert.Equal(0m, r.CreditCotisationsSyndicales);
        Assert.Equal(14_250m, r.TotalCredits);
        Assert.Equal(4_250m, r.ExcedentPlafonnement);
        Assert.Equal(34_173m, r.ImpotApresReductions);
    }

    [Fact]
    public void Cotisations_syndicales_sans_frais_reels_retenus_credit_dû_meme_si_1AK_inferieur_au_forfait_V66()
    {
        var foyer = new Foyer(
            new SituationFoyer(SituationFamiliale.Celibataire), new RevenusPersonne(50_000m, FraisReels: 4_000m), reductionsCredits: new ReductionsCreditsFoyer(Case7AC: 300m));
        Assert.Equal(198m, Assembler(foyer, 6_604m).CreditCotisationsSyndicales);
    }

    [Fact]
    public void Cotisations_syndicales_nulles_si_frais_reels_retenus_V66b()
    {
        var foyer = new Foyer(
            new SituationFoyer(SituationFamiliale.Celibataire), new RevenusPersonne(50_000m, FraisReels: 8_000m), reductionsCredits: new ReductionsCreditsFoyer(Case7AC: 300m));
        Assert.Equal(0m, Assembler(foyer, 5_704m).CreditCotisationsSyndicales);
    }

    [Fact]
    public void Foyer_sans_cases_J6_aucune_reduction_ni_credit_et_trace_sans_ligne_de_montant()
    {
        var r = Assembler(Seul(30_000m), 1_000m);
        Assert.Equal(0m, r.ReductionsImputees);
        Assert.Equal(0m, r.TotalCredits);
        Assert.Equal(1_000m, r.ImpotApresReductions);
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Code)));
    }

    // ---------- ImpotFoyer ----------

    [Fact]
    public void ImpotFoyer_foyer_sans_cases_J6_champs_J6_neutres()
    {
        var r = ImpotFoyer.Calculer(Seul(30_000m), PF);
        Assert.Equal(r.Impot.ImpotApresDecote, r.ImpotAvantCredits);
        Assert.Equal(0m, r.Reductions);
        Assert.Equal(r.ImpotNet, r.MontantMisEnRecouvrement);
        Assert.Equal(0m, r.Restitution);
        Assert.Equal(r.ImpotNet, r.SoldeAPayer);
    }

    [Fact]
    public void ImpotFoyer_V61b_sous_le_seuil_de_61_euros_rien_a_payer()
    {
        var r = ImpotFoyer.Calculer(Seul(19_444m), PF);
        Assert.Equal(46m, r.ImpotAvantCredits);
        Assert.Equal(46m, r.ImpotNet);
        Assert.Equal(0m, r.MontantMisEnRecouvrement);
        Assert.Equal(0m, r.SoldeAPayer);
        Assert.Equal(0m, Montant(r.Trace, CodesTrace.FoyerMontantMisEnRecouvrement));
    }

    [Fact]
    public void ImpotFoyer_impot_avant_credits_superieur_a_61_du_meme_si_le_net_est_inferieur_S61f()
    {
        var r = ImpotFoyer.Calculer(Seul(20_556m, new ReductionsCreditsFoyer(Case7DB: 300m, Case0DA: 1985)), PF);
        Assert.Equal(205m, r.ImpotAvantCredits);
        Assert.Equal(55m, r.ImpotNet);
        Assert.Equal(55m, r.MontantMisEnRecouvrement);
    }

    [Fact]
    public void ImpotFoyer_V61a_restitution_meme_sous_le_seuil()
    {
        var r = ImpotFoyer.Calculer(Seul(19_444m, new ReductionsCreditsFoyer(Case7DB: 1_000m, Case0DA: 1985)), PF);
        Assert.Equal(-454m, r.ImpotNet);
        Assert.Equal(454m, r.Restitution);
        Assert.Equal(0m, r.MontantMisEnRecouvrement);
        Assert.Equal(-454m, r.SoldeAPayer);
        Assert.Equal(454m, Montant(r.Trace, CodesTrace.FoyerRestitution));
    }

    [Fact]
    public void ImpotFoyer_V61c_pas_de_seuil_de_restitution_de_8_euros()
    {
        var r = ImpotFoyer.Calculer(Seul(15_000m, new ReductionsCreditsFoyer(Case7AC: 10m)), PF);
        Assert.Equal(0m, r.ImpotAvantCredits);
        Assert.Equal(-7m, r.ImpotNet);
        Assert.Equal(7m, r.Restitution);
    }

    [Fact]
    public void ImpotFoyer_V67_avance_de_janvier_8EA_ajoutee_au_solde()
    {
        var r = ImpotFoyer.Calculer(Seul(55_556m, new ReductionsCreditsFoyer(Case7DB: 4_000m, Case8EA: 1_200m, Case0DA: 1985)), PF);
        Assert.Equal(6_104m, r.ImpotNet);
        Assert.Equal(1_200m, r.Avance8Ea);
        Assert.Equal(7_304m, r.SoldeAPayer);
        Assert.Equal(7_304m, Montant(r.Trace, CodesTrace.FoyerSolde));
    }

    [Fact]
    public void ImpotFoyer_8EA_avec_restitution_NON_SOURCE()
    {
        // V73 : le solde est impôt net (négatif) + 8EA.
        var r = ImpotFoyer.Calculer(Seul(19_444m, new ReductionsCreditsFoyer(Case7DB: 1_000m, Case8EA: 100m, Case0DA: 1985)), PF);
        Assert.Equal(-454m, r.ImpotNet);
        Assert.Equal(-354m, r.SoldeAPayer);
    }

    [Fact]
    public void ImpotFoyer_8EA_avec_impot_sous_le_seuil_NON_SOURCE()
    {
        // V73 : l'avance reste due même si l'impôt (46 €) n'est pas mis en recouvrement.
        var r = ImpotFoyer.Calculer(Seul(19_444m, new ReductionsCreditsFoyer(Case8EA: 100m)), PF);
        Assert.Equal(0m, r.MontantMisEnRecouvrement);
        Assert.Equal(100m, r.SoldeAPayer);
    }

    [Fact]
    public void ImpotFoyer_V62b_B_de_la_CDHR_apres_les_credits_J6()
    {
        Foyer Construire(ReductionsCreditsFoyer c)
            => new(new SituationFoyer(SituationFamiliale.Celibataire), new RevenusPersonne(111_111m), plusValues: new PlusValuesMobilieres(Case3VG: 1_000_000m), reductionsCredits: c);

        var sans = ImpotFoyer.Calculer(Construire(new ReductionsCreditsFoyer(Case0DA: 1985)), PF);
        var avec = ImpotFoyer.Calculer(Construire(new ReductionsCreditsFoyer(Case7DB: 10_000m, Case0DA: 1985)), PF);
        Assert.Equal(sans.Cdhr.MontantB - 5_000m, avec.Cdhr.MontantB);
        Assert.Equal(sans.Cdhr.Contribution + 5_000m, avec.Cdhr.Contribution);
    }

    [Fact]
    public void ImpotFoyer_2CK_reste_hors_de_B_de_la_CDHR_V39()
    {
        Foyer Construire(decimal ck)
            => new(new SituationFoyer(SituationFamiliale.Celibataire), new RevenusPersonne(0m), capitaux: new RevenusCapitaux(Case2DC: 310_000m, Case2BH: 310_000m, Case2CK: ck));
        Assert.Equal(ImpotFoyer.Calculer(Construire(0m), PF).Cdhr.MontantB, ImpotFoyer.Calculer(Construire(1_000m), PF).Cdhr.MontantB);
    }

    [Fact]
    public void ImpotFoyer_V71_B_de_la_CDHR_retient_la_part_impot_negative()
    {
        // V71 (C, 0DA 1985, 1AJ 20 000, 3VG 1 000 000, 7DB 20 000) : impôt après décote 126 < crédit salarié à domicile 6 000 ; la part « impôt » de B n'est
        // pas plafonnée à 0 (simulateur officiel, campagne J8, cas V71 ; D22) : B = 126 - 6 000 + PFU 128 000 + CEHR 28 220 = 150 346, CDHR = 203 600 - 150 346 = 53 254.
        var foyer = new Foyer(
            new SituationFoyer(SituationFamiliale.Celibataire), new RevenusPersonne(20_000m), plusValues: new PlusValuesMobilieres(Case3VG: 1_000_000m),
            reductionsCredits: new ReductionsCreditsFoyer(Case7DB: 20_000m, Case0DA: 1985));
        var r = ImpotFoyer.Calculer(foyer, PF);
        Assert.Equal(126m, r.Impot.ImpotApresDecote);
        Assert.Equal(6_000m, r.CreditSalarieDomicile);
        Assert.Equal(150_346m, r.Cdhr.MontantB);
        Assert.Equal(53_254m, r.Cdhr.Contribution);
        Assert.Equal(-5_874m, Montant(r.Trace, CodesTrace.FoyerCdhrBCreditsJ6));
    }
}
