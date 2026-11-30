using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Location meublée non professionnelle (jalon J15, D42) : règles R1 à R7 prises isolément (les golden L01 à L24 les valident ensemble, GoldenCampagneJ15Tests).
/// Foyers fictifs ; cas non sourcés au simulateur : V97 (ordre d'imputation des reports) et V98 (comparaison LMP), docs/fiscal/a-verifier-simulateur.md.
/// </summary>
public class LocationMeubleeTests
{
    private static readonly ParametresLmnp P = FabriqueParametres.Lmnp(2025);

    private static ResultatLmnp Calcul(LocationMeubleePersonne? d1 = null, LocationMeubleePersonne? d2 = null, DeficitsAnterieursLmnp? deficits = null, decimal revenusActivite = 0m, LocationMeubleePersonne? pac = null)
        => CalculLmnp.Calculer(new LocationMeubleeFoyer(d1, d2, pac, deficits), P, revenusActivite);

    // R1 : bornes de l'abattement minimal de 305 € (CGI art. 50-0, 1).
    [Theory]
    [InlineData(305, 0)]
    [InlineData(306, 1)]
    [InlineData(610, 305)]
    [InlineData(611, 305)]
    [InlineData(612, 306)]
    public void Micro_abattement_minimal_de_305_aux_bornes(int recettes, int netAttendu)
    {
        var r = Calcul(new LocationMeubleePersonne(RecettesAutres: recettes));
        Assert.Equal(netAttendu, r.Personnes[0].MicroNet);
        Assert.Equal(netAttendu, r.ResultatAvantReports);
    }

    [Fact]
    public void Micro_arrondi_de_l_abattement_a_l_euro_le_plus_proche_0_5_vers_le_haut()
    {
        // 50 % × 10 001 = 5 000,5 → 5 001 ; net 5 000.
        Assert.Equal(5_000m, Calcul(new LocationMeubleePersonne(RecettesAutres: 10_001)).Personnes[0].MicroNet);
        // 30 % × 10 003 = 3 000,9 → 3 001 ; net 7 002.
        Assert.Equal(7_002m, Calcul(new LocationMeubleePersonne(RecettesTourismeNonClasse: 10_003)).Personnes[0].MicroNet);
    }

    [Fact]
    public void Micro_le_minimum_est_apprecie_par_groupe_de_taux_et_non_par_ligne()
    {
        // Même groupe de 50 % : 5NG 200 + 5NI 200 → R = 400, abattement max(200 ; 305) = 305, net 95 (apprécié par ligne : 0).
        var meme = Calcul(new LocationMeubleePersonne(RecettesTourismeClasse: 200, RecettesAutres: 200));
        Assert.Equal(95m, meme.Personnes[0].MicroNet);
        // Groupes distincts (50 % et 30 %) : 305 chacun, nets 95 + 95 (L03).
        var distincts = Calcul(new LocationMeubleePersonne(RecettesAutres: 400, RecettesTourismeNonClasse: 400));
        Assert.Equal(190m, distincts.Personnes[0].MicroNet);
    }

    [Fact]
    public void Micro_le_minimum_est_apprecie_par_personne()
    {
        var r = Calcul(new LocationMeubleePersonne(RecettesAutres: 400), new LocationMeubleePersonne(RecettesAutres: 400));
        Assert.Equal(95m, r.Personnes[0].MicroNet);
        Assert.Equal(95m, r.Personnes[1].MicroNet);
        Assert.Equal(190m, r.ResultatAvantReports);
    }

    [Fact]
    public void Micro_part_soumise_aux_PS_au_prorata_arrondie_0_5_vers_le_haut()
    {
        // L22 : 5NI 1 001 (PS) et 5NJ 1 001 (cotisations) : net 1 001, part PS 500,5 → 501.
        var r = Calcul(new LocationMeubleePersonne(RecettesAutres: 1_001, RecettesAutresCotisations: 1_001));
        Assert.Equal(1_001m, r.Personnes[0].MicroNet);
        Assert.Equal(501m, r.Personnes[0].MicroPartPs);
        Assert.Equal(501m, r.AssiettePs);
    }

    [Fact]
    public void Micro_cotisations_sociales_seules_sont_hors_PS()
    {
        var r = Calcul(new LocationMeubleePersonne(RecettesAutresCotisations: 10_000));
        Assert.Equal(5_000m, r.Resultat);
        Assert.Equal(0m, r.AssiettePs);
    }

    // R3 : résultat du foyer.
    [Fact]
    public void Resultat_nul_ou_negatif_deficit_de_l_annee_reportable_et_reports_non_utilises()
    {
        var r = Calcul(new LocationMeubleePersonne(BeneficeReel: 10_000, DeficitReel: 15_000), deficits: new DeficitsAnterieursLmnp(Case5GI: 2_000));
        Assert.Equal(-5_000m, r.ResultatAvantReports);
        Assert.Equal(0m, r.Resultat);
        Assert.Equal(5_000m, r.DeficitAnnee);
        Assert.Equal(0m, r.DeficitsImputes);
        Assert.Equal(0m, r.AssiettePs);
        var restants = r.ReportsRestants.ToDictionary(x => x.AnneeOrigine, x => x.Restant);
        Assert.Equal(2_000m, restants[2023]);
        Assert.Equal(5_000m, restants[2025]);
    }

    [Fact]
    public void Compensation_au_niveau_du_foyer_entre_declarants()
    {
        var r = Calcul(new LocationMeubleePersonne(BeneficeReel: 10_000), new LocationMeubleePersonne(DeficitReel: 4_000));
        Assert.Equal(6_000m, r.ResultatAvantReports);
        Assert.Equal(6_000m, r.Resultat);
        // PAS (L07) : la base de chaque personne est plancher 0, sans compensation entre personnes.
        Assert.Equal(10_000m, r.ResultatPas);
    }

    [Fact]
    public void Assiette_PS_prorata_du_resultat_apres_reports_arrondie()
    {
        // L10 : S = 7 000, C = 3 001, reports 3 335 → résultat 6 666 ; assiette 7 000 × 6 666 / 10 001 = 4 665,73 → 4 666.
        var r = Calcul(new LocationMeubleePersonne(BeneficeReel: 7_000, BeneficeReelCotisations: 3_001), deficits: new DeficitsAnterieursLmnp(Case5GA: 3_335));
        Assert.Equal(6_666m, r.Resultat);
        Assert.Equal(4_666m, r.AssiettePs);
    }

    [Fact]
    public void Assiette_PS_nulle_si_la_part_soumise_aux_PS_est_negative()
    {
        // L12 : S = 2 000 − 5 000 < 0.
        var r = Calcul(new LocationMeubleePersonne(BeneficeReel: 2_000, DeficitReel: 5_000, BeneficeReelCotisations: 10_000), deficits: new DeficitsAnterieursLmnp(Case5GA: 3_000));
        Assert.Equal(4_000m, r.Resultat);
        Assert.Equal(0m, r.AssiettePs);
    }

    // R5 / V97 : reports restants, plus ancien d'abord ; solde de 5GA perdu.
    [Fact]
    public void Reports_imputes_du_plus_ancien_au_plus_recent_V97()
    {
        var r = Calcul(
            new LocationMeubleePersonne(BeneficeReel: 6_000),
            deficits: new DeficitsAnterieursLmnp(Case5GA: 2_000, Case5GB: 1_000, Case5GC: 3_000, Case5GD: 4_000));
        Assert.Equal(6_000m, r.DeficitsImputes);
        Assert.Equal(0m, r.Resultat);
        var restants = r.ReportsRestants.ToDictionary(x => x.AnneeOrigine, x => x.Restant);
        Assert.Equal(0m, restants[2016]);
        Assert.Equal(0m, restants[2017]);
        Assert.Equal(4_000m, restants[2018]);
        Assert.Equal(0m, r.SoldePerdu);
    }

    [Fact]
    public void Le_solde_de_5GA_non_impute_est_perdu_apres_dix_ans_V97()
    {
        var r = Calcul(new LocationMeubleePersonne(BeneficeReel: 1_000), deficits: new DeficitsAnterieursLmnp(Case5GA: 3_000, Case5GB: 500));
        Assert.Equal(1_000m, r.DeficitsImputes);
        Assert.Equal(2_000m, r.SoldePerdu);
        Assert.DoesNotContain(r.ReportsRestants, x => x.AnneeOrigine == 2015);
        Assert.Equal(500m, r.ReportsRestants.Single(x => x.AnneeOrigine == 2016).Restant);
    }

    [Fact]
    public void Le_deficit_de_l_annee_s_ajoute_aux_reports_restants()
    {
        var r = Calcul(new LocationMeubleePersonne(DeficitReel: 700), deficits: new DeficitsAnterieursLmnp(Case5GJ: 100));
        Assert.Equal(700m, r.DeficitAnnee);
        Assert.Equal(new[] { 100m, 700m }, r.ReportsRestants.Where(x => x.Restant > 0m).Select(x => x.Restant).ToArray());
        Assert.Equal(2025, r.ReportsRestants[^1].AnneeOrigine);
    }

    // R6 : refus de 5EY, 5FY, 5GY.
    [Fact]
    public void Source_etrangere_5EY_5FY_5GY_refusee_avec_le_message_du_simulateur()
    {
        var ex = Assert.Throws<ArgumentException>(() => new LocationMeubleePersonne(SourceEtrangere: 10_000));
        Assert.Contains("Locations meublées ouvrant droit à crédit d'impôt égal à l'impôt français : contactez votre service des impôts des particuliers", ex.Message, StringComparison.Ordinal);
        Assert.Throws<ArgumentException>(() => new LocationMeubleePersonne() with { SourceEtrangere = 1m });
    }

    // R7 : alertes, sans effet de calcul.
    [Theory]
    [InlineData(77_700, false)]
    [InlineData(77_701, true)]
    public void Alerte_du_seuil_micro_par_personne_sans_effet_de_calcul(int recettes, bool alerte)
    {
        var r = Calcul(new LocationMeubleePersonne(RecettesAutres: recettes));
        Assert.Equal(alerte, r.Alertes.PersonnesAuDessusSeuilMicro.Contains("Déclarant 1"));
        Assert.Equal(recettes - (decimal)Math.Round(recettes * 0.5m, 0, MidpointRounding.AwayFromZero), r.Resultat);
    }

    [Fact]
    public void Alerte_du_seuil_micro_apprecie_par_personne_et_non_par_foyer()
    {
        var r = Calcul(new LocationMeubleePersonne(RecettesAutres: 50_000), new LocationMeubleePersonne(RecettesAutres: 50_000));
        Assert.Empty(r.Alertes.PersonnesAuDessusSeuilMicro);
    }

    [Theory]
    [InlineData(15_000, false)]
    [InlineData(15_001, true)]
    public void Alerte_du_seuil_de_15000_des_meubles_de_tourisme_non_classes(int recettes, bool alerte)
    {
        var r = Calcul(new LocationMeubleePersonne(RecettesTourismeNonClasse: recettes / 2, RecettesTourismeNonClasseCotisations: recettes - recettes / 2));
        Assert.Equal(alerte, r.Alertes.PersonnesAuDessusSeuilTourismeNonClasse.Contains("Déclarant 1"));
    }

    [Theory]
    [InlineData(23_000, 0, false)]
    [InlineData(23_001, 22_000, true)]
    [InlineData(23_001, 23_001, false)]
    [InlineData(30_000, 9_000, true)]
    public void Alerte_LMP_recettes_du_foyer_au_dela_de_23000_et_des_revenus_d_activite_V98(int recettes, int activite, bool alerte)
    {
        var r = Calcul(new LocationMeubleePersonne(RecettesAutres: recettes / 2, RecettesTourismeClasse: recettes - recettes / 2), revenusActivite: activite);
        Assert.Equal(recettes, r.Alertes.RecettesFoyer);
        Assert.Equal(activite, r.Alertes.RevenusActivite);
        Assert.Equal(alerte, r.Alertes.Lmp);
    }

    [Fact]
    public void Alerte_LMP_le_reel_compte_pour_son_benefice_et_signale_l_absence_de_recettes()
    {
        var r = Calcul(new LocationMeubleePersonne(BeneficeReel: 30_000), revenusActivite: 9_000);
        Assert.True(r.Alertes.Lmp);
        Assert.True(r.Alertes.ControleSurBeneficeFauteDeRecettes);
        Assert.Equal(30_000m, r.Resultat);
        Assert.False(Calcul(new LocationMeubleePersonne(RecettesAutres: 100)).Alertes.ControleSurBeneficeFauteDeRecettes);
    }

    [Fact]
    public void Alerte_LMP_recettes_de_toutes_les_personnes_du_foyer()
    {
        var r = Calcul(new LocationMeubleePersonne(RecettesAutres: 12_000), new LocationMeubleePersonne(RecettesTourismeClasse: 12_000));
        Assert.Equal(24_000m, r.Alertes.RecettesFoyer);
        Assert.True(r.Alertes.Lmp);
    }

    // Trace : chaque étape a un libellé, un montant et une référence.
    [Fact]
    public void Trace_chaque_etape_porte_libelle_et_reference()
    {
        var r = Calcul(
            new LocationMeubleePersonne(RecettesAutres: 400, BeneficeReel: 7_000), deficits: new DeficitsAnterieursLmnp(Case5GA: 3_335), revenusActivite: 0m);
        Assert.NotEmpty(r.Trace);
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Libelle)));
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
        Assert.Contains(r.Trace, l => l.Libelle.Contains("Abattement", StringComparison.Ordinal) && l.Montant == 305m);
        Assert.Contains(r.Trace, l => l.Libelle.Contains("Assiette des prélèvements sociaux", StringComparison.Ordinal));
        Assert.Contains(r.Trace, l => l.Libelle.Contains("Déficits antérieurs imputés", StringComparison.Ordinal));
    }

    [Fact]
    public void Foyer_sans_LMNP_donne_un_resultat_neutre_et_une_trace_vide()
    {
        var r = Calcul();
        Assert.Equal(0m, r.Resultat);
        Assert.Equal(0m, r.AssiettePs);
        Assert.Empty(r.Trace);
        Assert.False(r.Alertes.Lmp);
    }

    // Saisie : cohérence avec le foyer.
    [Fact]
    public void Cases_du_declarant_2_refusees_hors_couple()
    {
        var situation = new SituationFoyer(SituationFamiliale.Celibataire);
        Assert.Throws<ArgumentException>(() => new Foyer(situation, new RevenusPersonne(30_000m), locationMeublee: new LocationMeubleeFoyer(Declarant2: new LocationMeubleePersonne(RecettesAutres: 100))));
    }

    [Fact]
    public void Le_foyer_expose_ses_cases_LMNP_jamais_null()
    {
        var foyer = new Foyer(new SituationFoyer(SituationFamiliale.Celibataire), new RevenusPersonne(30_000m));
        Assert.NotNull(foyer.LocationMeublee);
    }

    [Fact]
    public void Calcul_du_foyer_sans_parametres_LMNP_est_refuse()
    {
        var foyer = new Foyer(
            new SituationFoyer(SituationFamiliale.Celibataire), new RevenusPersonne(30_000m),
            locationMeublee: new LocationMeubleeFoyer(new LocationMeubleePersonne(RecettesAutres: 1_000)));
        var f = FabriqueParametres.Foyer(2025);
        var sans = new ParametresFoyer(
            f.Impot, f.RevenuImposable, f.Cehr, f.Cdhr,
            new ParametresCategories(f.Categories.Rcm, f.Categories.PlusValues, f.Categories.Foncier, f.Categories.PrelevementsSociaux, f.Categories.Rfr),
            f.ReductionsCredits, f.Pas);
        Assert.Throws<ArgumentException>(() => ImpotFoyer.Calculer(foyer, sans));
    }

    [Fact]
    public void Montants_saisis_entiers_et_positifs()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new LocationMeubleePersonne(RecettesAutres: -1));
        Assert.Throws<ArgumentException>(() => new LocationMeubleePersonne(BeneficeReel: 1.5m));
        Assert.Throws<ArgumentOutOfRangeException>(() => new DeficitsAnterieursLmnp(Case5GA: -1));
    }

    [Fact]
    public void Le_resultat_LMNP_entre_dans_le_revenu_imposable_les_PS_et_le_RFR()
    {
        // L01 : 1AJ 30 000, 5NI 10 000 → revenu imposable 27 000 + 5 000 ; PS sur 5 000 (11,10 % + 7,5 %) ; RFR = revenu imposable.
        var foyer = new Foyer(
            new SituationFoyer(SituationFamiliale.Celibataire), new RevenusPersonne(30_000m),
            locationMeublee: new LocationMeubleeFoyer(new LocationMeubleePersonne(RecettesAutres: 10_000)));
        var r = ImpotFoyer.Calculer(foyer, FabriqueParametres.Foyer(2025));
        Assert.Equal(32_000m, r.RevenuImposable.RevenuImposable);
        Assert.Equal(32_000m, r.RevenuImposable.RevenuBrutGlobal);
        Assert.Equal(32_000m, r.RfrRetenu);
        Assert.Equal(5_000m, r.PrelevementsSociaux.BaseCsgCrds1110);
        Assert.Equal(930m, r.PrelevementsSociaux.Total);
        Assert.Contains(r.Trace, l => l.Libelle.Contains("Location meublée", StringComparison.Ordinal));
    }
}
