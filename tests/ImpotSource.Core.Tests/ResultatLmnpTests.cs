using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Compte de résultat LMNP au réel et art. 39 C II (jalon J18, D43). Foyers fictifs. Règles non sourcées : V107 (comptabilité super-simplifiée), V108 (ordre d'imputation), V109 (limite globale par titulaire, corrigé en J19),
/// V110 (autres charges), V112 (lignes 318 et 350), V117 (valeur locative), V119 (arrondi des lignes), docs/fiscal/a-verifier-simulateur.md.
/// </summary>
public class ResultatLmnpTests
{
    private static DateOnly D(int a, int m, int j) => new(a, m, j);

    /// <summary>Bien dont la dotation 2025 vaut exactement <paramref name="dotation"/> : construction de 20 × dotation sur 20 ans, mise en service le 2020-01-01 (365 jours sur 365 en 2025).</summary>
    private static BienMeuble Bien(string id, decimal dotation, TitulaireLmnp titulaire = TitulaireLmnp.Declarant1, decimal frais = 0m, DateOnly? acquisition = null, params Immobilisation[] autres)
        => new(id, "Bien " + id, titulaire, frais,
            new[] { new Immobilisation("Construction", NatureImmobilisation.Construction, 20m * dotation, 20, D(2020, 1, 1)) }.Concat(autres).ToList(), acquisition);

    private static ChargeLmnp Ch(NatureChargeLmnp nature, decimal montant) => new("charge", nature, montant);

    private static ExerciceBienMeuble Ex(string id, decimal loyers, decimal vl = 0m, ChargeLmnp[]? charges = null, AmortissementDiffere[]? differes = null)
        => new(id, loyers, vl, charges ?? [], differes ?? []);

    private static ResultatLmnpReel Calcul(BienMeuble[] biens, ExerciceBienMeuble[] exercices, int exercice = 2025, OptionFraisAcquisition option = OptionFraisAcquisition.Incorporation, bool superSimplifiee = false)
        => CalculResultatLmnp.Calculer(biens, option, exercice, exercices, superSimplifiee);

    // ---- validations ----

    [Fact]
    public void Des_montants_negatifs_sont_refuses()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Ex("A", -1m));
        Assert.Throws<ArgumentOutOfRangeException>(() => Ex("A", 1m, -1m));
        Assert.Throws<ArgumentOutOfRangeException>(() => Ch(NatureChargeLmnp.ImpotsTaxes, -1m));
        Assert.Throws<ArgumentOutOfRangeException>(() => new AmortissementDiffere(2024, 0m));
        Assert.Throws<ArgumentOutOfRangeException>(() => new AmortissementDiffere(2024, -5m));
    }

    [Fact]
    public void Un_identifiant_de_bien_inconnu_ou_deux_exercices_pour_un_bien_sont_refuses()
    {
        var inconnu = Assert.Throws<ArgumentException>(() => Calcul([Bien("A", 1000m)], [Ex("Z", 1m)]));
        Assert.Contains("Z", inconnu.Message, StringComparison.Ordinal);
        var double_ = Assert.Throws<ArgumentException>(() => Calcul([Bien("A", 1000m)], [Ex("A", 1m), Ex("A", 2m)]));
        Assert.Contains("A", double_.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_differe_d_une_annee_d_origine_non_anterieure_a_l_exercice_est_refuse()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Calcul([Bien("A", 1000m)], [Ex("A", 1m, differes: [new AmortissementDiffere(2025, 10m)])]));
        Assert.Throws<ArgumentOutOfRangeException>(() => Calcul([Bien("A", 1000m)], [Ex("A", 1m, differes: [new AmortissementDiffere(2026, 10m)])]));
    }

    [Fact]
    public void Des_differes_d_une_meme_annee_sont_refuses()
        => Assert.Throws<ArgumentException>(() => Ex("A", 1m, differes: [new AmortissementDiffere(2023, 10m), new AmortissementDiffere(2023, 5m)]));

    [Fact]
    public void Des_frais_d_acquisition_en_charge_sans_date_d_acquisition_sont_refuses()
    {
        var e = Assert.Throws<ArgumentException>(() => Calcul([Bien("A", 1000m, frais: 500m)], [Ex("A", 1m)], option: OptionFraisAcquisition.Charge));
        Assert.Contains("date d'acquisition", e.Message, StringComparison.Ordinal);
    }

    // ---- calcul par bien ----

    [Fact]
    public void Sans_limite_la_dotation_est_deduite_en_entier()
    {
        var r = Calcul([Bien("A", 5000m)], [Ex("A", 12000m, charges: [Ch(NatureChargeLmnp.AutresChargesExternes, 1800m), Ch(NatureChargeLmnp.ImpotsTaxes, 1200m)])]);
        var b = r.Biens[0];
        Assert.Equal(12000m, b.Recettes);
        Assert.Equal(3000m, b.AutresCharges);
        Assert.Equal(5000m, b.Dotation);
        Assert.Equal(9000m, b.Plafond);
        Assert.Equal(5000m, b.DotationDeduite);
        Assert.Equal(0m, b.DiffereExercice);
        Assert.Equal(4000m, b.ResultatFiscal);
        Assert.Equal(4000m, b.ResultatComptable);
        Assert.Empty(b.StockFin);
    }

    [Fact]
    public void La_limite_39_C_cree_un_differe_et_un_resultat_nul()
    {
        var r = Calcul([Bien("A", 7000m)], [Ex("A", 8000m, charges: [Ch(NatureChargeLmnp.AutresChargesExternes, 1000m), Ch(NatureChargeLmnp.ImpotsTaxes, 800m), Ch(NatureChargeLmnp.ChargesFinancieres, 1200m)])]);
        var b = r.Biens[0];
        Assert.Equal(5000m, b.Plafond);
        Assert.Equal(5000m, b.DotationDeduite);
        Assert.Equal(2000m, b.DiffereExercice);
        Assert.Equal(0m, b.ResultatFiscal);
        Assert.Equal(-2000m, b.ResultatComptable);
        Assert.Equal(2000m, b.Reintegration);
        Assert.Equal(0m, b.Deduction);
        Assert.Equal([new AmortissementDiffere(2025, 2000m)], b.StockFin);
    }

    [Fact]
    public void Un_deficit_des_charges_ne_deduit_aucun_amortissement()
    {
        var r = Calcul([Bien("A", 4000m)], [Ex("A", 2000m, charges: [Ch(NatureChargeLmnp.AutresChargesExternes, 3500m)])]);
        var b = r.Biens[0];
        Assert.Equal(0m, b.Plafond);
        Assert.Equal(0m, b.DotationDeduite);
        Assert.Equal(4000m, b.DiffereExercice);
        Assert.Equal(-1500m, b.ResultatFiscal);
        Assert.Equal(-5500m, b.ResultatComptable);
        Assert.Equal([new AmortissementDiffere(2025, 4000m)], b.StockFin);
    }

    [Fact]
    public void Les_differes_anterieurs_sont_imputes_du_plus_ancien_au_plus_recent_apres_la_dotation()
    {
        var r = Calcul([Bien("A", 5000m)], [Ex("A", 10000m, charges: [Ch(NatureChargeLmnp.AutresChargesExternes, 2000m)], differes: [new AmortissementDiffere(2024, 3000m), new AmortissementDiffere(2023, 1000m)])]);
        var b = r.Biens[0];
        Assert.Equal([new AmortissementDiffere(2023, 1000m), new AmortissementDiffere(2024, 2000m)], b.DifferesImputes);
        Assert.Equal([new AmortissementDiffere(2024, 1000m)], b.StockFin);
        Assert.Equal(0m, b.ResultatFiscal);
        Assert.Equal(3000m, b.Deduction);
    }

    [Fact]
    public void Un_differe_anterieur_n_est_pas_impute_si_la_dotation_de_l_exercice_epuise_le_plafond()
    {
        var r = Calcul([Bien("A", 7000m)], [Ex("A", 7000m, differes: [new AmortissementDiffere(2023, 500m)])]);
        var b = r.Biens[0];
        Assert.Empty(b.DifferesImputes);
        Assert.Equal(0m, b.ResultatFiscal);
        Assert.Equal([new AmortissementDiffere(2023, 500m)], b.StockFin);
    }

    [Fact]
    public void L_invariant_fiscal_egal_comptable_plus_reintegration_moins_deduction_tient()
    {
        var biens = new[] { Bien("A", 5000m), Bien("B", 7000m), Bien("C", 4000m) };
        var ex = new[]
        {
            Ex("A", 10000m, charges: [Ch(NatureChargeLmnp.AutresChargesExternes, 2000m)], differes: [new AmortissementDiffere(2023, 1000m), new AmortissementDiffere(2024, 3000m)]),
            Ex("B", 8000m, charges: [Ch(NatureChargeLmnp.ChargesFinancieres, 3000m)]),
            Ex("C", 2000m, charges: [Ch(NatureChargeLmnp.ImpotsTaxes, 3500m)]),
        };
        var r = Calcul(biens, ex);
        foreach (var b in r.Biens)
        {
            Assert.Equal(b.ResultatComptable + b.Reintegration - b.Deduction, b.ResultatFiscal);
        }
    }

    [Fact]
    public void Un_bien_sans_exercice_saisi_a_des_recettes_et_charges_nulles()
    {
        var r = Calcul([Bien("A", 5000m)], []);
        var b = r.Biens[0];
        Assert.Equal(0m, b.Recettes);
        Assert.Equal(0m, b.AutresCharges);
        Assert.Equal(0m, b.DotationDeduite);
        Assert.Equal(5000m, b.DiffereExercice);
        Assert.Equal(0m, b.ResultatFiscal);
    }

    [Fact]
    public void La_valeur_locative_est_ajoutee_aux_recettes_mais_pas_au_loyer_acquis_du_plafond()
    {
        // J19 : V117 corrigé (BOI-BIC-AMT-20-40-10-20-20170301 § 50) ; golden lmnp-res-C10 (remplace C6).
        var r = Calcul([Bien("A", 6000m)], [Ex("A", 6000m, 1000m, [Ch(NatureChargeLmnp.AutresChargesExternes, 2000m)])]);
        var b = r.Biens[0];
        Assert.Equal(7000m, b.Recettes);
        Assert.Equal(4000m, b.Plafond);
        Assert.Equal(2000m, b.DiffereExercice);
        Assert.Equal(1000m, b.ResultatFiscal);
    }

    [Fact]
    public void La_vnc_des_sorties_est_une_charge_de_l_exercice()
    {
        var sorti = new Immobilisation("Toiture", NatureImmobilisation.AgencementsTravaux, 20000m, 20, D(2020, 1, 1), D(2025, 1, 1));
        var r = Calcul([Bien("A", 5000m, autres: sorti)], [Ex("A", 30000m)]);
        var b = r.Biens[0];
        Assert.Equal(15000m, b.VncSorties);
        Assert.Equal(15000m, b.AutresCharges);
        Assert.Equal(5000m, b.DotationDeduite);
        Assert.Equal(10000m, b.ResultatFiscal);
    }

    [Fact]
    public void Les_frais_d_acquisition_en_charge_sont_deduits_l_annee_d_acquisition_seulement()
    {
        var bien = new BienMeuble("A", "Bien A", TitulaireLmnp.Declarant1, 4000m, [new Immobilisation("Construction", NatureImmobilisation.Construction, 100000m, 20, D(2025, 1, 1))], D(2025, 1, 1));
        var r2025 = Calcul([bien], [Ex("A", 9000m, charges: [Ch(NatureChargeLmnp.AutresChargesExternes, 1000m)])], 2025, OptionFraisAcquisition.Charge);
        var b = r2025.Biens[0];
        Assert.Equal(4000m, b.FraisAcquisitionEnCharge);
        Assert.Equal(5000m, b.AutresCharges);
        Assert.Equal(4000m, b.Plafond);
        Assert.Equal(4000m, b.DotationDeduite);
        Assert.Equal(1000m, b.DiffereExercice);
        Assert.Equal(0m, b.ResultatFiscal);

        var r2026 = Calcul([bien], [Ex("A", 9000m, charges: [Ch(NatureChargeLmnp.AutresChargesExternes, 1000m)], differes: [new AmortissementDiffere(2025, 1000m)])], 2026, OptionFraisAcquisition.Charge);
        var c = r2026.Biens[0];
        Assert.Equal(0m, c.FraisAcquisitionEnCharge);
        Assert.Equal(1000m, c.AutresCharges);
        Assert.Equal(8000m, c.Plafond);
        Assert.Equal(5000m, c.DotationDeduite);
        Assert.Equal([new AmortissementDiffere(2025, 1000m)], c.DifferesImputes);
        Assert.Empty(c.StockFin);
        Assert.Equal(2000m, c.ResultatFiscal);
    }

    [Fact]
    public void Les_frais_en_charge_nuls_n_exigent_pas_de_date_d_acquisition()
    {
        var r = Calcul([Bien("A", 1000m)], [Ex("A", 5000m)], option: OptionFraisAcquisition.Charge);
        Assert.Equal(0m, r.Biens[0].FraisAcquisitionEnCharge);
    }

    [Fact]
    public void Les_frais_incorpores_ne_sont_pas_des_charges()
    {
        var bien = new BienMeuble("A", "Bien A", TitulaireLmnp.Declarant1, 4000m,
            [new Immobilisation("Terrain", NatureImmobilisation.Terrain, 20000m, null, D(2025, 1, 1)), new Immobilisation("Construction", NatureImmobilisation.Construction, 80000m, 20, D(2025, 1, 1))], D(2025, 1, 1));
        var r = Calcul([bien], [Ex("A", 9000m)], option: OptionFraisAcquisition.Incorporation);
        Assert.Equal(0m, r.Biens[0].FraisAcquisitionEnCharge);
    }

    [Fact]
    public void La_comptabilite_super_simplifiee_est_recopiee_sans_effet_de_calcul()
    {
        var ex = new[] { Ex("A", 12000m) };
        var sans = Calcul([Bien("A", 5000m)], ex, superSimplifiee: false);
        var avec = Calcul([Bien("A", 5000m)], ex, superSimplifiee: true);
        Assert.True(avec.ComptabiliteSuperSimplifiee);
        Assert.False(sans.ComptabiliteSuperSimplifiee);
        Assert.Equal(sans.Biens[0].ResultatFiscal, avec.Biens[0].ResultatFiscal);
        Assert.Contains(avec.Trace, l => l.Code == CodesTrace.LmnpResSuperSimplifiee);
    }

    // ---- cumuls ----

    [Fact]
    public void Le_cumul_admis_en_deduction_est_le_cumul_pratique_moins_le_stock_differe()
    {
        var r = Calcul([Bien("A", 7000m)], [Ex("A", 8000m, charges: [Ch(NatureChargeLmnp.AutresChargesExternes, 3000m)])]);
        var b = r.Biens[0];
        Assert.Equal(42000m, b.CumulPratique);
        Assert.Equal(40000m, b.CumulAdmis);
        Assert.Equal(42000m, b.CumulPratiqueArrondi);
    }

    [Fact]
    public void Le_stock_differe_reste_exact_et_le_cumul_est_arrondi_pour_l_affichage()
    {
        var bien = new BienMeuble("A", "Bien A", TitulaireLmnp.Declarant1, 0m, [new Immobilisation("Mobilier", NatureImmobilisation.Mobilier, 1000.50m, 1, D(2025, 1, 1))]);
        var r = Calcul([bien], [Ex("A", 400.25m)]);
        var b = r.Biens[0];
        Assert.Equal(1000.50m, b.Dotation);
        Assert.Equal(400.25m, b.DotationDeduite);
        Assert.Equal([new AmortissementDiffere(2025, 600.25m)], b.StockFin);
        Assert.Equal(1000.50m, b.CumulPratique);
        Assert.Equal(400.25m, b.CumulAdmis);
        Assert.Equal(1001m, b.CumulPratiqueArrondi);
        Assert.Equal(400m, b.CumulAdmisArrondi);
        Assert.Equal(600m, r.Liasses[0].Arrondies.L318Reintegration);
    }

    // ---- liasse par titulaire ----

    [Fact]
    public void Les_biens_d_un_titulaire_se_compensent_et_la_limite_est_globale()
    {
        // J19 : limite globale par titulaire (BOI-BIC-AMT-20-40-10-20-20170301 § 100) ; golden lmnp-res-C9 (remplace C5, limite par bien).
        var biens = new[] { Bien("A", 3000m), Bien("B", 5000m) };
        var ex = new[]
        {
            Ex("A", 9000m, charges: [Ch(NatureChargeLmnp.AutresChargesExternes, 1500m), Ch(NatureChargeLmnp.ImpotsTaxes, 500m)]),
            Ex("B", 4000m, charges: [Ch(NatureChargeLmnp.AutresChargesExternes, 600m), Ch(NatureChargeLmnp.ImpotsTaxes, 400m)]),
        };
        var r = Calcul(biens, ex);
        Assert.Equal(4000m, r.Biens[0].ResultatFiscal);
        Assert.Equal(-2000m, r.Biens[1].ResultatFiscal);
        Assert.Equal(0m, r.Biens[1].DiffereExercice);
        var l = Assert.Single(r.Liasses);
        Assert.Equal(TitulaireLmnp.Declarant1, l.Titulaire);
        Assert.Equal(13000m, l.Exactes.L218Recettes);
        Assert.Equal(2100m, l.Exactes.L242AutresChargesExternes);
        Assert.Equal(900m, l.Exactes.L244ImpotsTaxes);
        Assert.Equal(8000m, l.Exactes.L254Dotations);
        Assert.Equal(2000m, l.Exactes.L310ResultatComptable);
        Assert.Equal(0m, l.Exactes.L318Reintegration);
        Assert.Equal(2000m, l.Exactes.ResultatFiscal);
        Assert.Equal(2000m, l.Exactes.L352Benefice);
        Assert.Equal(0m, l.Exactes.L354Deficit);
    }

    [Fact]
    public void Une_liasse_par_titulaire_et_un_deficit_se_declare_en_354()
    {
        var biens = new[] { Bien("A", 5000m, TitulaireLmnp.Declarant2), Bien("B", 4000m, TitulaireLmnp.Declarant1) };
        var ex = new[] { Ex("A", 12000m), Ex("B", 2000m, charges: [Ch(NatureChargeLmnp.AutresChargesExternes, 3500m)]) };
        var r = Calcul(biens, ex);
        Assert.Equal(2, r.Liasses.Count);
        Assert.Equal(TitulaireLmnp.Declarant1, r.Liasses[0].Titulaire);
        Assert.Equal(TitulaireLmnp.Declarant2, r.Liasses[1].Titulaire);
        Assert.Equal(-1500m, r.Liasses[0].Arrondies.ResultatFiscal);
        Assert.Equal(1500m, r.Liasses[0].Arrondies.L354Deficit);
        Assert.Equal(0m, r.Liasses[0].Arrondies.L352Benefice);
        Assert.Equal(7000m, r.Liasses[1].Arrondies.L352Benefice);
    }

    // ---- arrondi (V119) ----

    [Theory]
    [InlineData("0.49", "0")]
    [InlineData("0.50", "1")]
    [InlineData("2.50", "3")]
    [InlineData("92.50", "93")]
    [InlineData("1000.40", "1000")]
    public void L_arrondi_a_l_euro_compte_0_50_pour_1(string valeur, string attendu)
        => Assert.Equal(decimal.Parse(attendu, System.Globalization.CultureInfo.InvariantCulture),
            CalculResultatLmnp.ArrondirALEuro(decimal.Parse(valeur, System.Globalization.CultureInfo.InvariantCulture)));

    [Fact]
    public void L_arrondi_refuse_un_montant_negatif()
        => Assert.Throws<ArgumentOutOfRangeException>(() => CalculResultatLmnp.ArrondirALEuro(-0.5m));

    [Fact]
    public void Le_resultat_declare_est_recalcule_a_partir_des_lignes_arrondies()
    {
        var bien = new BienMeuble("A", "Bien A", TitulaireLmnp.Declarant1, 0m, [new Immobilisation("Construction", NatureImmobilisation.Construction, 3650m, 20, D(2025, 6, 30))]);
        var r = Calcul([bien], [Ex("A", 1000.40m, charges: [Ch(NatureChargeLmnp.AutresChargesExternes, 200.60m), Ch(NatureChargeLmnp.ImpotsTaxes, 100.60m), Ch(NatureChargeLmnp.ChargesFinancieres, 50.60m)])]);
        var l = r.Liasses[0];
        Assert.Equal(92.50m, r.Biens[0].Dotation);
        Assert.Equal(556.10m, l.Exactes.ResultatFiscal);
        Assert.Equal(1000m, l.Arrondies.L218Recettes);
        Assert.Equal(201m, l.Arrondies.L242AutresChargesExternes);
        Assert.Equal(101m, l.Arrondies.L244ImpotsTaxes);
        Assert.Equal(51m, l.Arrondies.L294ChargesFinancieres);
        Assert.Equal(93m, l.Arrondies.L254Dotations);
        Assert.Equal(554m, l.Arrondies.L310ResultatComptable);
        Assert.Equal(554m, l.Arrondies.ResultatFiscal);
        Assert.Equal(556m, l.ResultatFiscalArrondiSurExact);
    }

    // ---- trace ----

    [Fact]
    public void Chaque_etape_est_tracee_avec_libelle_reference_et_code()
    {
        var r = Calcul([Bien("A", 7000m)], [Ex("A", 8000m, charges: [Ch(NatureChargeLmnp.AutresChargesExternes, 3000m)])]);
        Assert.All(r.Trace, l =>
        {
            Assert.False(string.IsNullOrWhiteSpace(l.Libelle));
            Assert.False(string.IsNullOrWhiteSpace(l.Reference));
            Assert.False(string.IsNullOrWhiteSpace(l.Code));
        });
        foreach (var code in new[] { CodesTrace.LmnpResRecettes, CodesTrace.LmnpResCharges, CodesTrace.LmnpResDotation, CodesTrace.LmnpResPlafond, CodesTrace.LmnpResDotationDeduite,
                     CodesTrace.LmnpResDifferes, CodesTrace.LmnpResResultat, CodesTrace.LmnpResCumul, CodesTrace.LmnpResLiasse, CodesTrace.LmnpResArrondi })
        {
            Assert.Contains(r.Trace, l => l.Code == code);
        }

        Assert.Contains(r.Trace, l => l.Code == CodesTrace.LmnpAmortDotation);
    }
}
