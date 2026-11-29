using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>Dispositifs J6 isolés : dons, salarié à domicile, garde, scolarité, cotisations syndicales, plafonnement global. Valeurs du cahier des charges J6 (simulateur officiel) sauf suffixe _NON_SOURCE.</summary>
public class DispositifsJ6Tests
{
    private static readonly ParametresReductionsCredits P = FabriqueParametres.ReductionsCredits(2025);

    private static decimal Montant(IReadOnlyList<LigneTrace> trace, string code) => Assert.Single(trace, l => l.Code == code).Montant;

    private static Foyer FoyerAvec(ReductionsCreditsFoyer c, SituationFoyer? situation = null, RevenusPersonne? d1 = null, RevenusPersonne? d2 = null)
        => new(situation ?? new SituationFoyer(SituationFamiliale.Celibataire), d1 ?? new RevenusPersonne(55_556m), d2, reductionsCredits: c);

    // ---------- Dons ----------

    [Fact]
    public void Dons_V58_7UD_et_7UQ_avec_bascule_de_l_excedent_a_66()
    {
        var r = Dons.Calculer(new ReductionsCreditsFoyer(Case7UD: 1_500m, Case7UQ: 800m), 50_000m, P);
        Assert.Equal(1_800m, r.Base75);
        Assert.Equal(500m, r.ExcedentVers66);
        Assert.Equal(500m, r.Base66Retenue);
        Assert.Equal(1_680m, r.Reduction);
        Assert.Equal(1_800m, Montant(r.Trace, CodesTrace.DonsBase75));
        Assert.Equal(1_680m, Montant(r.Trace, CodesTrace.DonsReduction));
    }

    [Fact]
    public void Dons_plafond_de_2000_pour_7UD_et_7UQ_cumules()
    {
        var r = Dons.Calculer(new ReductionsCreditsFoyer(Case7UD: 1_000m, Case7UQ: 1_500m), 50_000m, P);
        Assert.Equal(2_000m, r.Base75);
        Assert.Equal(500m, r.ExcedentVers66);
        var seul = Dons.Calculer(new ReductionsCreditsFoyer(Case7UQ: 2_500m), 50_000m, P);
        Assert.Equal(2_000m, seul.Base75);
        Assert.Equal(500m, seul.ExcedentVers66);
    }

    [Fact]
    public void Dons_V59_reports_et_7UF_limites_a_20_pour_cent()
    {
        var r = Dons.Calculer(new ReductionsCreditsFoyer(Case7XS: 3_000m, Case7XY: 2_000m, Case7UF: 7_000m), 50_000m, P);
        Assert.Equal(12_000m, r.Base66Brute);
        Assert.Equal(10_000m, r.Limite);
        Assert.Equal(10_000m, r.Base66Retenue);
        Assert.Equal(6_600m, r.Reduction);
        Assert.Equal(2_000m, r.ReportGenere);
        Assert.Equal(0m, r.ReportPerdu);
    }

    [Fact]
    public void Dons_sans_don_saisi_renseigne_la_limite_de_20_pour_cent_J9()
    {
        var r = Dons.Calculer(new ReductionsCreditsFoyer(), 50_000m, P);
        Assert.Equal(10_000m, r.Limite);
        Assert.Equal(0m, r.Base75);
        Assert.Equal(0m, r.ExcedentVers66);
        Assert.Equal(0m, r.Base66Brute);
        Assert.Equal(0m, r.Base66Retenue);
        Assert.Equal(0m, r.ReportGenere);
        Assert.Equal(0m, r.ReportPerdu);
        Assert.Equal(0m, r.Reduction);
        Assert.Empty(r.Trace);
    }

    [Fact]
    public void Dons_V60a_arrondi_de_16_50_a_17()
        => Assert.Equal(17m, Dons.Calculer(new ReductionsCreditsFoyer(Case7UF: 25m), 50_000m, P).Reduction);

    [Fact]
    public void Dons_D20b_7UF_seul_au_dela_de_la_limite()
        => Assert.Equal(6_600m, Dons.Calculer(new ReductionsCreditsFoyer(Case7UF: 12_000m), 50_000m, P).Reduction);

    [Fact]
    public void Dons_D20c_les_dons_a_75_ne_sont_pas_soumis_a_la_limite()
        => Assert.Equal(7_350m, Dons.Calculer(new ReductionsCreditsFoyer(Case7UD: 1_500m, Case7UF: 10_000m), 50_000m, P).Reduction);

    [Fact]
    public void Dons_D20d_report_7XS_puis_7UF_et_7UD()
        => Assert.Equal(6_975m, Dons.Calculer(new ReductionsCreditsFoyer(Case7XS: 9_000m, Case7UF: 3_000m, Case7UD: 500m), 50_000m, P).Reduction);

    [Fact]
    public void Dons_D_report_cinq_reports_en_cascade()
    {
        var r = Dons.Calculer(new ReductionsCreditsFoyer(Case7XS: 3_000m, Case7XT: 2_000m, Case7XU: 2_000m, Case7XW: 2_000m, Case7XY: 2_000m), 50_000m, P);
        Assert.Equal(6_600m, r.Reduction);
        Assert.Equal(1_000m, r.ReportGenere);
    }

    [Fact]
    public void Dons_sans_revenu_imposable_seuls_les_75_pour_cent_subsistent()
    {
        var r = Dons.Calculer(new ReductionsCreditsFoyer(Case7UD: 400m, Case7UF: 1_000m), 0m, P);
        Assert.Equal(300m, r.Reduction);
        Assert.Equal(0m, r.Base66Retenue);
    }

    [Fact]
    public void Dons_sans_don_reduction_nulle_et_trace_vide_de_montant()
    {
        var r = Dons.Calculer(new ReductionsCreditsFoyer(), 50_000m, P);
        Assert.Equal(0m, r.Reduction);
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
    }

    [Fact]
    public void Dons_V68_un_arrondi_par_taux_simulateur_1_plus_1_egale_2()
    {
        // V68 (simulateur officiel, campagne J8 ; D22) : arrondi(75 % x 1) + arrondi(66 % x 1) = 1 + 1 = 2, et non arrondi(1,41) = 1.
        var r = Dons.Calculer(new ReductionsCreditsFoyer(Case7UD: 1m, Case7UF: 1m), 50_000m, P);
        Assert.Equal(2m, r.Reduction);
        Assert.Equal(0.75m, Montant(r.Trace, CodesTrace.DonsReductionBrute75));
        Assert.Equal(0.66m, Montant(r.Trace, CodesTrace.DonsReductionBrute66));
        Assert.Contains(r.Trace, l => l.Code == CodesTrace.DonsArrondi75);
        Assert.Contains(r.Trace, l => l.Code == CodesTrace.DonsArrondi66);
    }

    [Fact]
    public void Dons_report_perdu_7XS_non_utilise_NON_SOURCE()
    {
        // V70 : le report le plus ancien (7XS) non imputé est perdu, les suivants sont reportables.
        var r = Dons.Calculer(new ReductionsCreditsFoyer(Case7XS: 12_000m, Case7XT: 1_000m), 50_000m, P);
        Assert.Equal(2_000m, r.ReportPerdu);
        Assert.Equal(1_000m, r.ReportGenere);
        Assert.Equal(2_000m, Montant(r.Trace, CodesTrace.DonsReportPerdu));
    }

    // ---------- Salarié à domicile ----------

    [Fact]
    public void SalarieDomicile_V60b_credit_501_pour_1001_de_depenses()
    {
        var r = SalarieDomicile.Calculer(FoyerAvec(new ReductionsCreditsFoyer(Case7DB: 1_001m, Case0DA: 1985)), P);
        Assert.Equal(501m, r.Credit);
        Assert.Equal(12_000m, r.Plafond);
    }

    [Theory]
    [InlineData(14_000, 0, 6_000)] // SAD-14000
    [InlineData(14_000, 1_000, 6_000)] // SAD-aides
    [InlineData(14_000, 3_000, 5_500)] // SAD-aides2 : aides déduites avant le plafond
    [InlineData(4_000, 0, 2_000)] // V67
    public void SalarieDomicile_plafond_de_base_et_aides(int depenses, int aides, int attendu)
    {
        var r = SalarieDomicile.Calculer(FoyerAvec(new ReductionsCreditsFoyer(Case7DB: depenses, Case7DR: aides, Case0DA: 1985)), P);
        Assert.Equal(attendu, r.Credit);
    }

    [Theory]
    [InlineData(1960, 6_750)] // SAD-age-1960
    [InlineData(1961, 6_000)] // SAD-age-1961
    [InlineData(1955, 6_750)] // SAD-65
    public void SalarieDomicile_majoration_de_1500_pour_un_declarant_ne_en_1960_ou_avant(int naissance, int attendu)
        => Assert.Equal(attendu, SalarieDomicile.Calculer(FoyerAvec(new ReductionsCreditsFoyer(Case7DB: 14_000m, Case0DA: naissance)), P).Credit);

    [Fact]
    public void SalarieDomicile_sans_annee_de_naissance_pas_de_majoration_NON_SOURCE()
    {
        // Le simulateur considère un déclarant sans 0DA comme âgé de plus de 65 ans ; le modèle (null = moins de 65 ans) diffère : documenté.
        var r = SalarieDomicile.Calculer(FoyerAvec(new ReductionsCreditsFoyer(Case7DB: 14_000m)), P);
        Assert.Equal(6_000m, r.Credit);
    }

    [Fact]
    public void SalarieDomicile_SAD_M_2x65_plafond_majore_maximal()
    {
        var foyer = FoyerAvec(
            new ReductionsCreditsFoyer(Case7DB: 16_000m, Case0DA: 1955, Case0DB: 1955), new SituationFoyer(SituationFamiliale.Marie),
            new RevenusPersonne(55_556m), new RevenusPersonne(55_556m));
        var r = SalarieDomicile.Calculer(foyer, P);
        Assert.Equal(15_000m, r.Plafond);
        Assert.Equal(7_500m, r.Credit);
    }

    [Fact]
    public void SalarieDomicile_SAD_1re_annee_plafond_15000()
    {
        var r = SalarieDomicile.Calculer(FoyerAvec(new ReductionsCreditsFoyer(Case7DB: 20_000m, Case7DQ: true, Case0DA: 1985)), P);
        Assert.Equal(15_000m, r.Plafond);
        Assert.Equal(7_500m, r.Credit);
    }

    [Fact]
    public void SalarieDomicile_SAD_maj_enfants_et_ascendant_APA_plafonnes_a_15000()
    {
        var r = SalarieDomicile.Calculer(
            FoyerAvec(new ReductionsCreditsFoyer(Case7DB: 20_000m, Case7DL: 1, Case0DA: 1985), new SituationFoyer(SituationFamiliale.Celibataire, 4)), P);
        Assert.Equal(15_000m, r.Plafond);
        Assert.Equal(7_500m, r.Credit);
    }

    [Fact]
    public void SalarieDomicile_V63_premiere_annee_majoree_a_18000()
    {
        var foyer = FoyerAvec(
            new ReductionsCreditsFoyer(Case7DB: 20_000m, Case7DQ: true, Case0DA: 1980, Case0DB: 1980), new SituationFoyer(SituationFamiliale.Marie, 3),
            new RevenusPersonne(100_000m), new RevenusPersonne(100_000m));
        var r = SalarieDomicile.Calculer(foyer, P);
        Assert.Equal(18_000m, r.Plafond);
        Assert.Equal(9_000m, r.Credit);
    }

    [Fact]
    public void SalarieDomicile_V65_residence_alternee_750_et_declarant_ne_en_1950()
    {
        var r = SalarieDomicile.Calculer(
            FoyerAvec(new ReductionsCreditsFoyer(Case7DB: 15_000m, Case0DA: 1950), new SituationFoyer(SituationFamiliale.Celibataire, 0, 1)), P);
        Assert.Equal(14_250m, r.Plafond);
        Assert.Equal(7_125m, r.Credit);
    }

    [Fact]
    public void SalarieDomicile_SAD_inval_plafond_20000_sans_majoration()
    {
        var r = SalarieDomicile.Calculer(FoyerAvec(new ReductionsCreditsFoyer(Case7DB: 25_000m, Case7DG: true, Case0DA: 1950)), P);
        Assert.Equal(20_000m, r.Plafond);
        Assert.Equal(10_000m, r.Credit);
    }

    [Fact]
    public void SalarieDomicile_sans_depense_credit_nul()
        => Assert.Equal(0m, SalarieDomicile.Calculer(FoyerAvec(new ReductionsCreditsFoyer(Case7DB: 500m, Case7DR: 800m)), P).Credit);

    // ---------- Garde des enfants ----------

    [Fact]
    public void Garde_V63_plafond_de_3500_par_enfant()
        => Assert.Equal(5_250m, FraisGarde.Calculer(new ReductionsCreditsFoyer(Case7GA: 4_000m, Case7GB: 4_000m, Case7GC: 4_000m), P).Credit);

    [Fact]
    public void Garde_G_ra_plafond_de_1750_en_residence_alternee()
        => Assert.Equal(1_375m, FraisGarde.Calculer(new ReductionsCreditsFoyer(Case7GE: 3_000m, Case7GF: 1_000m), P).Credit);

    [Fact]
    public void Garde_arrondi_a_l_euro()
        => Assert.Equal(51m, FraisGarde.Calculer(new ReductionsCreditsFoyer(Case7GA: 101m), P).Credit);

    // ---------- Scolarité ----------

    [Fact]
    public void Scolarite_Sco_473_50_arrondi_a_474()
        => Assert.Equal(474m, FraisScolarite.Calculer(new ReductionsCreditsFoyer(Case7EA: 1, Case7EC: 1, Case7EF: 1, Case7ED: 1), P).Reduction);

    [Fact]
    public void Scolarite_V60c_collège_en_residence_alternee_30_50()
        => Assert.Equal(31m, FraisScolarite.Calculer(new ReductionsCreditsFoyer(Case7EB: 1), P).Reduction);

    [Fact]
    public void Scolarite_superieur_et_lycee_a_charge_exclusive()
        => Assert.Equal(2 * 183m + 153m, FraisScolarite.Calculer(new ReductionsCreditsFoyer(Case7EF: 2, Case7EC: 1), P).Reduction);

    // ---------- Cotisations syndicales ----------

    [Fact]
    public void Syndicats_brochure_p246_limite_a_1_pour_cent_des_salaires()
    {
        var foyer = FoyerAvec(new ReductionsCreditsFoyer(Case7AC: 300m), d1: new RevenusPersonne(27_000m));
        Assert.Equal(178m, CotisationsSyndicales.Calculer(foyer, false, false, P).Credit);
    }

    [Fact]
    public void Syndicats_Synd_couple_limite_sur_salaires_et_pensions_de_chacun()
    {
        var foyer = FoyerAvec(
            new ReductionsCreditsFoyer(Case7AC: 500m, Case7AE: 500m, Case0DA: 1960, Case0DB: 1960), new SituationFoyer(SituationFamiliale.Marie),
            new RevenusPersonne(20_000m), new RevenusPersonne(Pensions: 30_000m));
        var r = CotisationsSyndicales.Calculer(foyer, false, false, P);
        Assert.Equal(330m, r.Credit);
        Assert.Equal(132m, Montant(r.Trace, CodesTrace.SyndicatsDeclarant1));
        Assert.Equal(198m, Montant(r.Trace, CodesTrace.SyndicatsDeclarant2));
    }

    [Fact]
    public void Syndicats_frais_reels_retenus_annulent_le_credit_V66b()
    {
        var foyer = FoyerAvec(new ReductionsCreditsFoyer(Case7AC: 300m), d1: new RevenusPersonne(50_000m, FraisReels: 8_000m));
        Assert.Equal(0m, CotisationsSyndicales.Calculer(foyer, true, false, P).Credit);
        Assert.Equal(198m, CotisationsSyndicales.Calculer(foyer, false, false, P).Credit);
    }

    [Fact]
    public void Syndicats_arrondi_de_la_somme_du_foyer_NON_SOURCE()
    {
        // V72 : 0,66 × 1 + 0,66 × 1 = 1,32 arrondi à 1 ; un arrondi par déclarant donnerait 2.
        var foyer = FoyerAvec(
            new ReductionsCreditsFoyer(Case7AC: 1m, Case7AE: 1m), new SituationFoyer(SituationFamiliale.Marie), new RevenusPersonne(1_000m), new RevenusPersonne(1_000m));
        Assert.Equal(1m, CotisationsSyndicales.Calculer(foyer, false, false, P).Credit);
    }

    // ---------- Plafonnement global ----------

    [Fact]
    public void Plafonnement_V63_excedent_de_4250()
    {
        var r = PlafonnementGlobal.Calculer(9_000m, 5_250m, P);
        Assert.Equal(14_250m, r.TotalAvantages);
        Assert.Equal(4_250m, r.Excedent);
        Assert.Equal(4_250m, Montant(r.Trace, CodesTrace.PlafonnementExcedent));
    }

    [Fact]
    public void Plafonnement_sous_le_plafond_aucun_excedent()
        => Assert.Equal(0m, PlafonnementGlobal.Calculer(10_000m, 0m, P).Excedent);

    // ---------- Bornes (NON_SOURCE : seuils des textes, bornes non passées au simulateur) ----------

    [Theory]
    [InlineData(10_000, 0, 0)]
    [InlineData(10_001, 0, 1)]
    [InlineData(4_000, 6_000, 0)]
    [InlineData(4_001, 6_000, 1)]
    public void Plafonnement_borne_du_plafond_de_10000_NON_SOURCE(int sad, int garde, int excedent)
        => Assert.Equal(excedent, PlafonnementGlobal.Calculer(sad, garde, P).Excedent);

    [Theory]
    [InlineData(9_999, 9_999, 0)]
    [InlineData(10_000, 10_000, 0)]
    [InlineData(10_001, 10_000, 1)]
    public void Dons_borne_de_la_limite_de_20_pour_cent_NON_SOURCE(int don, int retenu, int report)
    {
        var r = Dons.Calculer(new ReductionsCreditsFoyer(Case7UF: don), 50_000m, P);
        Assert.Equal(retenu, r.Base66Retenue);
        Assert.Equal(report, r.ReportGenere);
    }

    [Theory]
    [InlineData(9, 6)]
    [InlineData(10, 7)]
    [InlineData(11, 7)]
    public void Syndicats_borne_de_la_limite_de_1_pour_cent_NON_SOURCE(int cotisations, int credit)
    {
        var foyer = FoyerAvec(new ReductionsCreditsFoyer(Case7AC: cotisations), d1: new RevenusPersonne(1_000m));
        Assert.Equal(credit, CotisationsSyndicales.Calculer(foyer, false, false, P).Credit);
    }

    [Theory]
    [InlineData(11_999, 11_999)]
    [InlineData(12_000, 12_000)]
    [InlineData(12_001, 12_000)]
    public void SalarieDomicile_borne_du_plafond_de_12000_NON_SOURCE(int depenses, int retenu)
    {
        var r = SalarieDomicile.Calculer(FoyerAvec(new ReductionsCreditsFoyer(Case7DB: depenses, Case0DA: 1985)), P);
        Assert.Equal(retenu, r.BaseRetenue);
    }
}

