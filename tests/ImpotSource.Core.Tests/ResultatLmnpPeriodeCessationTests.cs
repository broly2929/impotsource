using System.Globalization;
using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Jalon J19, passe A : location sur une partie de l'année (BOI-BIC-AMT-20-40-10-20-20170301 § 1, al. 2 ; V122), cessation de la location (BOI-BIC-AMT-20-40-10-30-20120912 § 130 à 150, § 200 ; V111)
/// et cession du bien (V111, V123). Foyers fictifs. Lectures non sourcées : V122 (une seule période, prorata en jours), V111 (ordre d'imputation de la cessation, cession), V123.
/// </summary>
public class ResultatLmnpPeriodeCessationTests
{
    private static DateOnly D(int a, int m, int j) => new(a, m, j);

    private static decimal R2(decimal x) => Math.Round(x, 2, MidpointRounding.AwayFromZero);

    /// <summary>Dotation 2025 égale à <paramref name="dotation"/> : construction de 20 × dotation sur 20 ans mise en service le 2020-01-01 ; cumul au 31/12/2024 = 5 × dotation.</summary>
    private static BienMeuble Bien(string id, decimal dotation, TitulaireLmnp titulaire = TitulaireLmnp.Declarant1)
        => new(id, "Bien " + id, titulaire, 0m, [new Immobilisation("Construction", NatureImmobilisation.Construction, 20m * dotation, 20, D(2020, 1, 1))]);

    private static BienMeuble BienSansDotation(string id)
        => new(id, "Bien " + id, TitulaireLmnp.Declarant1, 0m, [new Immobilisation("Mobilier", NatureImmobilisation.Mobilier, 100000m, 7, D(2018, 1, 1))]);

    private static ExerciceBienMeuble Ex(string id, decimal loyers, decimal charges = 0m, AmortissementDiffere[]? differes = null, bool nonLoue = false, DateOnly? debut = null, DateOnly? fin = null, DateOnly? cession = null)
        => new(id, loyers, 0m, charges > 0m ? [new ChargeLmnp("charge", NatureChargeLmnp.AutresChargesExternes, charges)] : [], differes ?? [], nonLoue, debut, fin, cession);

    private static ResultatLmnpReel Calcul(BienMeuble[] biens, ExerciceBienMeuble[] exercices, ExerciceTitulaireLmnp[]? titulaires = null)
        => CalculResultatLmnp.Calculer(biens, OptionFraisAcquisition.Incorporation, 2025, exercices, false, titulaires);

    private static AmortissementDiffere Df(int annee, decimal montant) => new(annee, montant);

    // ---- période de location ----

    [Fact]
    public void Seule_la_fraction_de_la_dotation_des_jours_loues_est_limitee_et_le_reste_est_deduit_sans_limite()
    {
        // Exemple de la fiche : 100 000 sur 20 ans mis en service le 2025-01-01 (5 000), loué à partir du 2025-07-01 (184 jours), loyers 3 000, charges 2 000.
        var bien = new BienMeuble("A", "Bien A", TitulaireLmnp.Declarant1, 0m, [new Immobilisation("Construction", NatureImmobilisation.Construction, 100000m, 20, D(2025, 1, 1))]);
        var r = Calcul([bien], [Ex("A", 3000m, 2000m, debut: D(2025, 7, 1))]);
        var b = r.Biens[0];
        Assert.Equal(184, b.JoursLoues);
        Assert.Equal(5000m, b.Dotation);
        Assert.Equal(2520.55m, R2(r.Limites[0].DotationLimitee));
        Assert.Equal(2479.45m, R2(b.DotationHorsLimite));
        Assert.Equal(1000m, b.Plafond);
        Assert.Equal(1520.55m, R2(b.DiffereExercice));
        Assert.Equal(-2479.45m, R2(b.ResultatFiscal));
        Assert.Equal(2479.45m, R2(r.Limites[0].DotationHorsLimite));
        Assert.Contains(r.Trace, l => l.Code == CodesTrace.LmnpResPeriodeLocation && l.Reference.Contains("§ 1", StringComparison.Ordinal));
    }

    [Fact]
    public void L_annee_de_mise_en_service_la_fraction_limitee_se_calcule_sur_les_jours_amortis_et_non_sur_l_annee()
    {
        // V122 bis : 100 000 sur 20 ans mis en service le 2025-07-01 (dotation 5 000 x 184/365 = 2 520,55), loué dès le 2025-07-01 : toute la dotation correspond à une période de location.
        var bien = new BienMeuble("A", "Bien A", TitulaireLmnp.Declarant1, 0m, [new Immobilisation("Construction", NatureImmobilisation.Construction, 100000m, 20, D(2025, 7, 1))]);
        var r = Calcul([bien], [Ex("A", 3000m, debut: D(2025, 7, 1))]);
        var b = r.Biens[0];
        Assert.Equal(2520.55m, R2(b.Dotation));
        Assert.Equal(b.Dotation, r.Limites[0].DotationLimitee);
        Assert.Equal(0m, b.DotationHorsLimite);
    }

    [Fact]
    public void L_annee_de_mise_en_service_une_location_a_partir_du_1er_octobre_limite_la_moitie_des_jours_amortis()
    {
        // Mise en service le 2025-07-01 (184 jours amortis), location dès le 2025-10-01 (92 jours loués sur les 184) : fraction limitée = 2 520,5479... x 92/184 = 1 260,27 (arrondi d'affichage).
        var bien = new BienMeuble("A", "Bien A", TitulaireLmnp.Declarant1, 0m, [new Immobilisation("Construction", NatureImmobilisation.Construction, 100000m, 20, D(2025, 7, 1))]);
        var r = Calcul([bien], [Ex("A", 3000m, debut: D(2025, 10, 1))]);
        var b = r.Biens[0];
        Assert.Equal(1260.27m, R2(r.Limites[0].DotationLimitee));
        Assert.Equal(1260.27m, R2(b.DotationHorsLimite));
    }

    [Fact]
    public void Un_bien_loue_73_jours_sur_365_voit_exactement_un_cinquieme_de_sa_dotation_limite()
    {
        var r = Calcul([Bien("A", 5000m)], [Ex("A", 500m, debut: D(2025, 10, 20), fin: D(2025, 12, 31))]);
        var b = r.Biens[0];
        Assert.Equal(73, b.JoursLoues);
        Assert.Equal(1000m, r.Limites[0].DotationLimitee);
        Assert.Equal(4000m, b.DotationHorsLimite);
        Assert.Equal(500m, b.DiffereExercice);
        Assert.Equal(4500m, b.DotationDeduite);
        Assert.Equal(-4000m, b.ResultatFiscal);
    }

    [Fact]
    public void La_fin_seule_ou_le_debut_seul_completent_la_periode_par_les_bornes_de_l_exercice()
    {
        var finSeule = Calcul([Bien("A", 3650m)], [Ex("A", 100000m, fin: D(2025, 3, 31))]);
        Assert.Equal(90, finSeule.Biens[0].JoursLoues);
        Assert.Equal(900m, finSeule.Limites[0].DotationLimitee);
        var unJour = Calcul([Bien("A", 3650m)], [Ex("A", 100000m, debut: D(2025, 12, 31), fin: D(2025, 12, 31))]);
        Assert.Equal(1, unJour.Biens[0].JoursLoues);
        var tout = Calcul([Bien("A", 3650m)], [Ex("A", 100000m, debut: D(2025, 1, 1), fin: D(2025, 12, 31))]);
        Assert.Equal(365, tout.Biens[0].JoursLoues);
        Assert.Equal(3650m, tout.Limites[0].DotationLimitee);
        Assert.Equal(0m, tout.Biens[0].DotationHorsLimite);
    }

    [Fact]
    public void Sans_periode_le_bien_est_repute_loue_tout_l_exercice()
    {
        var r = Calcul([Bien("A", 3650m)], [Ex("A", 100000m)]);
        Assert.Equal(365, r.Biens[0].JoursLoues);
        Assert.False(r.Biens[0].EnCessationLocation);
        Assert.DoesNotContain(r.Trace, l => l.Code == CodesTrace.LmnpResPeriodeLocation);
    }

    [Fact]
    public void Une_periode_hors_de_l_exercice_est_refusee()
    {
        Assert.Throws<ArgumentException>(() => Calcul([Bien("A", 1000m)], [Ex("A", 5000m, debut: D(2024, 12, 1))]));
        Assert.Throws<ArgumentException>(() => Calcul([Bien("A", 1000m)], [Ex("A", 5000m, fin: D(2026, 1, 31))]));
    }

    [Fact]
    public void Une_periode_inversee_ou_un_bien_non_loue_avec_des_loyers_ou_une_periode_sont_refuses()
    {
        Assert.Throws<ArgumentException>(() => Ex("A", 5000m, debut: D(2025, 6, 1), fin: D(2025, 5, 31)));
        Assert.Throws<ArgumentException>(() => Ex("A", 5000m, nonLoue: true));
        Assert.Throws<ArgumentException>(() => Ex("A", 0m, nonLoue: true, debut: D(2025, 6, 1)));
    }

    // ---- cessation de la location (V111) ----

    [Fact]
    public void Le_stock_d_un_bien_en_cessation_s_impute_sur_le_benefice_restant_apres_la_limite_39_C_et_sa_dotation_est_hors_limite()
    {
        // Exemple fictif de la fiche : A non loué, stock {2023 : 2 000 ; 2024 : 1 000}, taxe foncière 500, dotation 1 000 ; B loyers 9 000, charges 2 000, dotation 4 000 : bénéfice 1 500.
        var r = Calcul([Bien("A", 1000m), Bien("B", 4000m)],
            [Ex("A", 0m, 500m, [Df(2023, 2000m), Df(2024, 1000m)], nonLoue: true), Ex("B", 9000m, 2000m)]);
        var a = r.Biens[0];
        Assert.True(a.EnCessationLocation);
        Assert.Equal(0, a.JoursLoues);
        Assert.Equal(1000m, a.DotationDeduite);
        Assert.Equal(0m, a.DiffereExercice);
        Assert.Equal(1000m, a.DotationHorsLimite);
        Assert.Equal([Df(2023, 1500m)], a.DifferesImputes);
        Assert.Equal(1500m, a.TotalDifferesImputesCessation);
        Assert.Equal([Df(2023, 500m), Df(2024, 1000m)], a.StockFin);
        Assert.Equal(3000m, r.Biens[1].ResultatFiscal);
        var limite = r.Limites[0];
        Assert.Equal(7000m, limite.Plafond);
        Assert.Equal(0m, limite.FractionExclue);
        Assert.Equal(0m, limite.DifferesImputes);
        Assert.Equal(1500m, limite.BeneficeAvantCessation);
        Assert.Equal(1500m, limite.DifferesImputesCessation);
        Assert.Equal(0m, r.Liasses[0].Exactes.ResultatFiscal);
        Assert.Equal(1500m, r.Liasses[0].Exactes.L350Deduction);
        Assert.Contains(r.Trace, l => l.Code == CodesTrace.LmnpResCessationLocation && l.Reference.Contains("§ 130", StringComparison.Ordinal));
    }

    [Fact]
    public void L_imputation_de_la_cessation_ne_cree_jamais_de_deficit()
    {
        var r = Calcul([Bien("A", 1000m), Bien("B", 1000m)], [Ex("A", 0m, 500m, [Df(2023, 2000m)], nonLoue: true), Ex("B", 3000m, 2000m)]);
        Assert.Equal(-1500m, r.Limites[0].BeneficeAvantCessation);
        Assert.Equal(0m, r.Limites[0].DifferesImputesCessation);
        Assert.Empty(r.Biens[0].DifferesImputes);
        Assert.Equal([Df(2023, 2000m)], r.Biens[0].StockFin);
        Assert.Equal(-1500m, r.Liasses[0].Exactes.ResultatFiscal);
        Assert.Equal(1500m, r.Liasses[0].Arrondies.L354Deficit);
    }

    [Fact]
    public void Les_stocks_des_biens_en_cessation_s_imputent_du_plus_ancien_au_plus_recent_tous_biens_confondus()
    {
        // Bénéfice 1 200 ; A {2022 : 1 000} ; B {2021 : 500 ; 2023 : 900} : B 2021 (500) puis A 2022 (700), rien sur 2023.
        var r = Calcul([BienSansDotation("A"), BienSansDotation("B"), BienSansDotation("C")],
            [Ex("A", 0m, 0m, [Df(2022, 1000m)], nonLoue: true), Ex("B", 0m, 0m, [Df(2021, 500m), Df(2023, 900m)], nonLoue: true), Ex("C", 1200m)]);
        Assert.Equal([Df(2022, 700m)], r.Biens[0].DifferesImputes);
        Assert.Equal([Df(2022, 300m)], r.Biens[0].StockFin);
        Assert.Equal([Df(2021, 500m)], r.Biens[1].DifferesImputes);
        Assert.Equal([Df(2023, 900m)], r.Biens[1].StockFin);
        Assert.Equal(0m, r.Liasses[0].Exactes.ResultatFiscal);
    }

    [Fact]
    public void La_limite_39_C_passe_avant_les_stocks_des_biens_en_cessation_meme_plus_anciens()
    {
        // A loué : limite 4 000, dotation 1 000, stock {2024 : 1 000} imputé (reste 3 000) ; Z en cessation, stock {2020 : 5 000} : bénéfice restant 2 000.
        var r = Calcul([Bien("A", 1000m), BienSansDotation("Z")], [Ex("A", 5000m, 1000m, [Df(2024, 1000m)]), Ex("Z", 0m, 0m, [Df(2020, 5000m)], nonLoue: true)]);
        Assert.Equal([Df(2024, 1000m)], r.Biens[0].DifferesImputes);
        Assert.Equal(2000m, r.Limites[0].BeneficeAvantCessation);
        Assert.Equal([Df(2020, 2000m)], r.Biens[1].DifferesImputes);
        Assert.Equal([Df(2020, 3000m)], r.Biens[1].StockFin);
        Assert.Equal(0m, r.Liasses[0].Exactes.ResultatFiscal);
    }

    [Fact]
    public void Un_bien_en_cessation_n_est_pas_dans_la_limite_et_ses_charges_ne_reduisent_pas_le_plafond_des_autres()
    {
        var r = Calcul([Bien("A", 8000m), Bien("Z", 1000m)], [Ex("A", 10000m, 2000m), Ex("Z", 0m, 4000m, nonLoue: true)]);
        Assert.Equal(8000m, r.Limites[0].Plafond);
        Assert.Equal(0m, r.Limites[0].FractionExclue);
        Assert.Equal(0m, r.Biens[1].Plafond);
        Assert.Equal(-5000m, r.Biens[1].ResultatFiscal);
    }

    // ---- cession ----

    [Fact]
    public void Le_stock_differe_d_un_bien_cede_est_eteint_affiche_et_non_deductible_la_plus_value_etant_hors_perimetre()
    {
        var r = Calcul([Bien("A", 3000m), Bien("B", 1000m)], [Ex("A", 10000m, 2000m, [Df(2023, 1000m)], cession: D(2025, 9, 30)), Ex("B", 20000m)]);
        var a = r.Biens[0];
        Assert.True(a.Cede);
        Assert.Empty(a.DifferesImputes);
        Assert.Empty(a.StockFin);
        Assert.Equal([Df(2023, 1000m)], a.Suivi.Eteint);
        Assert.Equal(1000m, a.Suivi.TotalEteint);
        // Attendu corrigé en J20 (V123) : dotation de la période d'utilisation jusqu'au 2025-09-29 (272 jours) = 60 000 × 272 / 7 300 ≈ 2 235,62 et non 3 000 ;
        // fiscal 10 000 − 2 000 − dotation, cumul pratiqué 15 000 + dotation, admis − 1 000 (stock éteint). Auparavant 5 000, 18 000 et 17 000.
        var dotation = 60000m * 272m / 7300m;
        Assert.Equal(8000m - dotation, a.ResultatFiscal);
        // Attendus littéraux au centime (calculés à la main : 60 000 × 272 / 7 300 = 2 235,6164…).
        Assert.Equal(2235.62m, Math.Round(a.Dotation, 2, MidpointRounding.AwayFromZero));
        Assert.Equal(5764.38m, Math.Round(a.ResultatFiscal, 2, MidpointRounding.AwayFromZero));
        Assert.Equal(15000m + dotation, a.CumulPratique);
        Assert.Equal(14000m + dotation, a.CumulAdmis);
        Assert.Equal(a.Suivi.TotalStockDebut + a.Suivi.DiffereExercice, a.Suivi.TotalImputes + a.Suivi.TotalEteint + a.Suivi.TotalStockFin);
        Assert.Contains(r.Trace, l => l.Code == CodesTrace.LmnpResCession && l.Libelle.Contains("plus-value", StringComparison.Ordinal) && l.Libelle.Contains("hors périmètre", StringComparison.Ordinal));
    }

    [Fact]
    public void Le_differe_de_l_annee_du_bien_cede_est_eteint_aussi()
    {
        var r = Calcul([Bien("A", 8000m), Bien("B", 1000m, TitulaireLmnp.Declarant2)], [Ex("A", 4000m, 1000m, cession: D(2025, 12, 31)), Ex("B", 20000m)]);
        var a = r.Biens[0];
        // Attendu corrigé en J20 (V123) : cession le 2025-12-31, dotation de 364 jours = 160 000 × 364 / 7 300 ≈ 7 978,08 (et non 8 000) ; différé = dotation − loyer net 3 000. Auparavant 5 000.
        var differe = (160000m * 364m / 7300m) - 3000m;
        Assert.Equal(differe, a.DiffereExercice);
        // Attendu littéral au centime : 160 000 × 364 / 7 300 − 3 000 = 4 978,0821…
        Assert.Equal(4978.08m, Math.Round(a.DiffereExercice, 2, MidpointRounding.AwayFromZero));
        Assert.Empty(a.StockFin);
        Assert.Equal([Df(2025, differe)], a.Suivi.Eteint);
        Assert.Equal(0m, a.ResultatFiscal);
        Assert.Equal(19000m, r.Biens[1].ResultatFiscal);
    }

    [Fact]
    public void Le_stock_d_un_bien_cede_en_cessation_de_la_location_n_est_pas_impute_sur_le_benefice_restant()
    {
        var r = Calcul([BienSansDotation("A"), BienSansDotation("B")], [Ex("A", 0m, 0m, [Df(2022, 1000m)], nonLoue: true, cession: D(2025, 2, 1)), Ex("B", 5000m)]);
        Assert.Empty(r.Biens[0].DifferesImputes);
        Assert.Equal([Df(2022, 1000m)], r.Biens[0].Suivi.Eteint);
        Assert.Equal(5000m, r.Liasses[0].Exactes.ResultatFiscal);
        Assert.Equal(0m, r.Limites[0].DifferesImputesCessation);
    }

    [Fact]
    public void Une_date_de_cession_hors_de_l_exercice_est_refusee()
    {
        Assert.Throws<ArgumentException>(() => Calcul([Bien("A", 1000m)], [Ex("A", 5000m, cession: D(2024, 12, 31))]));
        Assert.Throws<ArgumentException>(() => Calcul([Bien("A", 1000m)], [Ex("A", 5000m, cession: D(2026, 1, 1))]));
    }

    [Fact]
    public void Les_lignes_de_la_liasse_incluent_les_imputations_de_cessation_en_ligne_350()
    {
        var r = Calcul([BienSansDotation("A"), BienSansDotation("B")], [Ex("A", 0m, 0m, [Df(2022, 1000m)], nonLoue: true), Ex("B", 5000m)]);
        var l = r.Liasses[0];
        Assert.Equal(5000m, l.Exactes.L310ResultatComptable);
        Assert.Equal(1000m, l.Exactes.L350Deduction);
        Assert.Equal(4000m, l.Exactes.ResultatFiscal);
        Assert.Equal(l.Exactes.L310ResultatComptable + l.Exactes.L318Reintegration - l.Exactes.L350Deduction, l.Exactes.ResultatFiscal);
        Assert.Equal(4000m, l.Arrondies.L352Benefice);
    }
}
