using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

/// <summary>Régularisation après prélèvement à la source : impôt dû − PAS − acomptes (fiche J7, § 6).</summary>
public class RegularisationPasTests
{
    private static ResultatRegularisation Reg(Foyer foyer, PrelevementSourceFoyer saisie) => RegularisationPas.Calculer(PasOutils.Impot(foyer), saisie, PasOutils.Params.ReductionsCredits.SeuilRecouvrement);

    [Theory]
    [InlineData(3_600, 304, 304, 0)]
    [InlineData(4_000, -96, 0, 96)]
    [InlineData(3_909, -5, 0, 5)]
    public void Solde_sans_seuil_de_8_euros_R1_R2_R4(decimal pas, decimal solde, decimal aPayer, decimal rembourse)
    {
        var r = Reg(PasOutils.Celibataire(40_000m), new PrelevementSourceFoyer(Case8HV: pas));
        Assert.Equal(3_904m, r.ImpotDu);
        Assert.Equal(pas, r.PasPreleve);
        Assert.Equal(solde, r.Solde);
        Assert.Equal(aPayer, r.MontantAPayer);
        Assert.Equal(rembourse, r.MontantRembourse);
    }

    [Fact]
    public void Impot_non_mis_en_recouvrement_tout_le_PAS_est_rembourse_R3()
    {
        var r = Reg(PasOutils.Celibataire(19_400m), new PrelevementSourceFoyer(Case8HV: 50m));
        Assert.Equal(0m, r.ImpotDu);
        Assert.Equal(-50m, r.Solde);
        Assert.Equal(50m, r.MontantRembourse);
    }

    [Fact]
    public void Prelevements_sociaux_separes_du_solde_IR_R5()
    {
        var foyer = PasOutils.Celibataire(40_000m, fonciers: new RevenusFonciers(Case4BE: 10_000m));
        var r = Reg(foyer, new PrelevementSourceFoyer(Case8HV: 3_000m, Case8HW: 800m));
        Assert.Equal(6_004m, r.ImpotDu);
        Assert.Equal(3_800m, r.PasPreleve + r.AcomptesVerses);
        Assert.Equal(2_204m, r.Solde);
        Assert.Equal(1_204m, r.PrelevementsSociaux);
        Assert.Equal(1_204m, r.PrelevementsSociauxRestants);
        Assert.Equal(3_408m, r.MontantRestantAPayerTotal);
    }

    [Fact]
    public void Prelevements_sociaux_dus_apres_le_seuil_de_61_euros_J9()
    {
        var dus = Reg(PasOutils.Celibataire(40_000m, fonciers: new RevenusFonciers(Case4BE: 10_000m)), new PrelevementSourceFoyer());
        Assert.Equal(1_204m, dus.PrelevementsSociaux);
        Assert.Equal(1_204m, dus.PrelevementsSociauxDus);

        var sousSeuil = Reg(PasOutils.Celibataire(40_000m, fonciers: new RevenusFonciers(Case4BE: 500m)), new PrelevementSourceFoyer());
        Assert.InRange(sousSeuil.PrelevementsSociaux, 1m, 60m);
        Assert.Equal(0m, sousSeuil.PrelevementsSociauxDus);
    }

    [Fact]
    public void Credits_restitues_impot_negatif_R7()
    {
        var foyer = PasOutils.Celibataire(19_444m, reductions: new ReductionsCreditsFoyer(Case7DB: 1_000m, Case0DA: 1985));
        var r = Reg(foyer, new PrelevementSourceFoyer(Case8HV: 100m));
        Assert.Equal(-454m, r.ImpotDu);
        Assert.Equal(-554m, r.Solde);
        Assert.Equal(554m, r.MontantRembourse);
    }

    [Fact]
    public void Couple_somme_des_cases_du_declarant_1_et_du_declarant_2_NON_SOURCE()
    {
        var foyer = PasOutils.EnCouple(40_000m, 40_000m);
        var r = Reg(foyer, new PrelevementSourceFoyer(Case8HV: 3_000m, Case8IV: 3_000m, Case8HW: 500m, Case8IW: 308m));
        Assert.Equal(7_808m, r.ImpotDu);
        Assert.Equal(6_000m, r.PasPreleve);
        Assert.Equal(808m, r.AcomptesVerses);
        Assert.Equal(1_000m, r.Solde);
    }

    [Fact]
    public void Acomptes_de_prelevements_sociaux_8HX_8IX_deduits_des_PS_NON_SOURCE()
    {
        var foyer = PasOutils.Celibataire(40_000m, fonciers: new RevenusFonciers(Case4BE: 10_000m));
        var r = Reg(foyer, new PrelevementSourceFoyer(Case8HV: 6_000m, Case8HX: 700m));
        Assert.Equal(4m, r.Solde);
        Assert.Equal(700m, r.AcomptesPsVerses);
        Assert.Equal(504m, r.PrelevementsSociauxRestants);
        Assert.Equal(508m, r.MontantRestantAPayerTotal);
    }

    [Fact]
    public void Avance_de_janvier_8EA_comprise_dans_le_solde_NON_SOURCE()
    {
        var foyer = PasOutils.Celibataire(40_000m, reductions: new ReductionsCreditsFoyer(Case8EA: 200m));
        var r = Reg(foyer, new PrelevementSourceFoyer(Case8HV: 3_600m));
        Assert.Equal(3_904m, r.ImpotDu);
        Assert.Equal(504m, r.Solde);
    }

    [Fact]
    public void Sans_saisie_solde_egal_a_l_impot_du()
    {
        var r = Reg(PasOutils.Celibataire(40_000m), new PrelevementSourceFoyer());
        Assert.Equal(3_904m, r.Solde);
        Assert.Equal(3_904m, r.MontantRestantAPayerTotal);
    }

    [Fact]
    public void Trace_avec_codes_et_references()
    {
        var r = Reg(PasOutils.Celibataire(40_000m), new PrelevementSourceFoyer(Case8HV: 3_600m));
        foreach (var code in new[]
                 {
                     CodesTrace.RegularisationImpotDu, CodesTrace.RegularisationPas, CodesTrace.RegularisationAcomptes, CodesTrace.RegularisationSolde,
                     CodesTrace.RegularisationRestantAPayer,
                 })
        {
            Assert.Single(r.Trace, l => l.Code == code);
        }

        Assert.Equal(304m, r.Trace.Single(l => l.Code == CodesTrace.RegularisationSolde).Montant);
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
    }

    [Fact]
    public void Entrees_nulles_rejetees()
    {
        Assert.Throws<ArgumentNullException>(() => RegularisationPas.Calculer(null!, new PrelevementSourceFoyer(), PasOutils.Params.ReductionsCredits.SeuilRecouvrement));
        Assert.Throws<ArgumentNullException>(() => RegularisationPas.Calculer(PasOutils.Impot(PasOutils.Celibataire(1m)), null!, PasOutils.Params.ReductionsCredits.SeuilRecouvrement));
        Assert.Throws<ArgumentNullException>(() => RegularisationPas.Calculer(PasOutils.Impot(PasOutils.Celibataire(1m)), new PrelevementSourceFoyer(), null!));
    }

    [Fact]
    public void Prelevements_sociaux_sous_le_seuil_affiches_mais_non_dus_acomptes_imputes_D6()
    {
        // A03, D6a à D6e (simulateur officiel, campagne J8 ; D22) : PS 36 (< 61) non dus ; 8HX reste imputé.
        var foyer = new Foyer(new SituationFoyer(SituationFamiliale.Celibataire), new RevenusPersonne(15_000m), fonciers: new RevenusFonciers(Case4BE: 300m), reductionsCredits: new ReductionsCreditsFoyer(Case0DA: 1985));
        var sans = Reg(foyer, new PrelevementSourceFoyer());
        Assert.Equal(36m, sans.PrelevementsSociaux);
        Assert.Equal(0m, sans.PrelevementsSociauxRestants);
        Assert.Equal(0m, sans.MontantRestantAPayerTotal);
        var avec = Reg(foyer, new PrelevementSourceFoyer(Case8HX: 10m));
        Assert.Equal(-10m, avec.PrelevementsSociauxRestants);
        Assert.Equal(10m, avec.MontantRembourse);
        // D25 : seuil et « strictement inférieur » fondés par CSS art. L136-6 III ; E1, E3, E6 : simulateur officiel seul.
        var ligne = Assert.Single(avec.Trace, l => l.Code == CodesTrace.RegularisationPsSousSeuil);
        Assert.Contains("CSS art. L136-6 III, 4e al.", ligne.Reference, StringComparison.Ordinal);
        Assert.Contains("ord. 96-50 art. 15 II", ligne.Reference, StringComparison.Ordinal);
        Assert.Contains("E1, E3, E6 : simulateur officiel seul", ligne.Reference, StringComparison.Ordinal);
        Assert.DoesNotContain("aucun texte admis", ligne.Reference, StringComparison.Ordinal);
        Assert.DoesNotContain("aucun texte admis", ligne.Libelle, StringComparison.Ordinal);
    }
}
