using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Jalon J19, passe A : limite de l'art. 39 C II appréciée globalement par titulaire (BOI-BIC-AMT-20-40-10-20-20170301 § 100), valeur locative hors loyer acquis (§ 50, V117), charges non afférentes
/// aux biens hors limite (§ 70), suivi des différés par bien et par origine (BOI-BIC-AMT-20-40-10-40-20130826 § 1), refus du cumul admis négatif (D43), bornes demandées par le reviewer J18.
/// Foyers fictifs. Lectures non sourcées : V120 (répartition de la fraction exclue au prorata des excédents), V121 (ordre d'imputation entre origines et entre biens).
/// </summary>
public class ResultatLmnpLimiteGlobaleTests
{
    private static DateOnly D(int a, int m, int j) => new(a, m, j);

    /// <summary>Dotation 2025 égale à <paramref name="dotation"/> : construction de 20 × dotation sur 20 ans mise en service le 2020-01-01 ; cumul au 31/12/2024 = 5 × dotation.</summary>
    private static BienMeuble Bien(string id, decimal dotation, TitulaireLmnp titulaire = TitulaireLmnp.Declarant1, decimal frais = 0m, DateOnly? acquisition = null)
        => new(id, "Bien " + id, titulaire, frais, [new Immobilisation("Construction", NatureImmobilisation.Construction, 20m * dotation, 20, D(2020, 1, 1))], acquisition);

    /// <summary>Bien sans dotation en 2025 : plan de 100 000 sur 7 ans terminé au 31/12/2024 (cumul 100 000).</summary>
    private static BienMeuble BienSansDotation(string id, TitulaireLmnp titulaire = TitulaireLmnp.Declarant1)
        => new(id, "Bien " + id, titulaire, 0m, [new Immobilisation("Mobilier", NatureImmobilisation.Mobilier, 100000m, 7, D(2018, 1, 1))]);

    private static ChargeLmnp Ch(NatureChargeLmnp nature, decimal montant) => new("charge", nature, montant);

    private static ExerciceBienMeuble Ex(string id, decimal loyers, decimal charges = 0m, decimal vl = 0m, params AmortissementDiffere[] differes)
        => new(id, loyers, vl, charges > 0m ? [Ch(NatureChargeLmnp.AutresChargesExternes, charges)] : [], differes);

    private static ResultatLmnpReel Calcul(BienMeuble[] biens, ExerciceBienMeuble[] exercices, ExerciceTitulaireLmnp[]? titulaires = null, int exercice = 2025, OptionFraisAcquisition option = OptionFraisAcquisition.Incorporation)
        => CalculResultatLmnp.Calculer(biens, option, exercice, exercices, false, titulaires);

    private static AmortissementDiffere Df(int annee, decimal montant) => new(annee, montant);

    // ---- limite globale par titulaire ----

    [Fact]
    public void La_fraction_exclue_est_repartie_au_prorata_des_loyers_nets()
    {
        // A : loyer net 7 000, dotation 8 000 ; B : loyer net 3 000, dotation 5 000 ; limite 10 000, dotations 13 000, fraction exclue 3 000 : A 2 100, B 900 (V120, -20 § 100, al. 2 ; attendu corrigé en J20 : 1 000 / 2 000 au prorata des excédents en J19).
        var r = Calcul([Bien("A", 8000m), Bien("B", 5000m)], [Ex("A", 10000m, 3000m), Ex("B", 4000m, 1000m)]);
        var limite = Assert.Single(r.Limites);
        Assert.Equal(TitulaireLmnp.Declarant1, limite.Titulaire);
        Assert.Equal(14000m, limite.LoyersAcquis);
        Assert.Equal(4000m, limite.ChargesAfferentes);
        Assert.Equal(10000m, limite.Plafond);
        Assert.Equal(13000m, limite.DotationLimitee);
        Assert.Equal(3000m, limite.FractionExclue);
        Assert.Equal(7000m, r.Biens[0].Plafond);
        Assert.Equal(3000m, r.Biens[1].Plafond);
        Assert.Equal(2100m, r.Biens[0].DiffereExercice);
        Assert.Equal(5900m, r.Biens[0].DotationDeduite);
        Assert.Equal(900m, r.Biens[1].DiffereExercice);
        Assert.Equal(4100m, r.Biens[1].DotationDeduite);
        Assert.Equal(0m, r.Liasses[0].Exactes.ResultatFiscal);
    }

    [Fact]
    public void Un_bien_dont_les_charges_depassent_le_loyer_absorbe_la_limite_des_autres_et_la_fraction_exclue_est_integralement_repartie()
    {
        // A : loyers 1 000, charges 2 000 (net −1 000), dotation 500 ; B : net 3 000, dotation 5 000. Limite 2 000, dotations 5 500, fraction exclue 3 500. Poids de A nul (loyer net négatif) :
        // toute la fraction exclue revient à B (V120, -20 § 100, al. 2 ; attendu corrigé en J20 : A 500 et B 3 000 en J19) ; fiscal A −1 500, B 1 500.
        var r = Calcul([Bien("A", 500m), Bien("B", 5000m)], [Ex("A", 1000m, 2000m), Ex("B", 4000m, 1000m)]);
        Assert.Equal(2000m, r.Limites[0].Plafond);
        Assert.Equal(3500m, r.Limites[0].FractionExclue);
        Assert.Equal(0m, r.Biens[0].DiffereExercice);
        Assert.Equal(3500m, r.Biens[1].DiffereExercice);
        Assert.Equal(3500m, r.Biens.Sum(b => b.DiffereExercice));
        Assert.Equal(0m, r.Biens[0].Plafond);
        Assert.Equal(0m, r.Liasses[0].Exactes.ResultatFiscal);
    }

    [Fact]
    public void Sans_excedent_la_limite_globale_deduit_tout_et_les_biens_deficitaires_se_compensent()
    {
        // Cas C9 : limite 10 000 ≥ dotations 8 000 ; B est déficitaire (−2 000), A bénéficiaire (4 000) : titulaire 2 000.
        var r = Calcul([Bien("A", 3000m), Bien("B", 5000m)], [Ex("A", 9000m, 2000m), Ex("B", 4000m, 1000m)]);
        Assert.Equal(0m, r.Limites[0].FractionExclue);
        Assert.Equal(-2000m, r.Biens[1].ResultatFiscal);
        Assert.Equal(2000m, r.Liasses[0].Exactes.ResultatFiscal);
        Assert.Empty(r.Biens[1].StockFin);
    }

    [Fact]
    public void Les_limites_de_deux_titulaires_sont_independantes()
    {
        var r = Calcul([Bien("A", 8000m, TitulaireLmnp.Declarant1), Bien("B", 5000m, TitulaireLmnp.Declarant2)], [Ex("A", 4000m, 1000m), Ex("B", 20000m)]);
        Assert.Equal(2, r.Limites.Count);
        Assert.Equal(3000m, r.Limites[0].Plafond);
        Assert.Equal(5000m, r.Limites[0].FractionExclue);
        Assert.Equal(20000m, r.Limites[1].Plafond);
        Assert.Equal(0m, r.Limites[1].FractionExclue);
    }

    [Fact]
    public void Les_differes_anterieurs_sont_imputes_dans_le_reste_de_la_limite_globale_du_plus_ancien_au_plus_recent_tous_biens_confondus()
    {
        // Limite 10 000, dotations 4 000, reste 6 000 : origine 2023 (bien B) 4 000 d'abord, puis origine 2024 (bien A) 2 000.
        var r = Calcul([Bien("A", 3000m), Bien("B", 1000m)], [Ex("A", 10000m, 2000m, 0m, Df(2024, 3000m)), Ex("B", 3000m, 1000m, 0m, Df(2023, 4000m))]);
        Assert.Equal([Df(2024, 2000m)], r.Biens[0].DifferesImputes);
        Assert.Equal([Df(2024, 1000m)], r.Biens[0].StockFin);
        Assert.Equal([Df(2023, 4000m)], r.Biens[1].DifferesImputes);
        Assert.Empty(r.Biens[1].StockFin);
        Assert.Equal(3000m, r.Biens[0].ResultatFiscal);
        Assert.Equal(-3000m, r.Biens[1].ResultatFiscal);
        Assert.Equal(0m, r.Liasses[0].Exactes.ResultatFiscal);
    }

    [Fact]
    public void A_origine_egale_l_ordre_de_saisie_des_biens_decide()
    {
        // Limite 5 000, dotations 2 000, reste 3 000 : origine 2023 du bien A (2 000) puis du bien B (1 000).
        var r = Calcul([Bien("A", 1000m), Bien("B", 1000m)], [Ex("A", 3000m, 0m, 0m, Df(2023, 2000m)), Ex("B", 2000m, 0m, 0m, Df(2023, 2000m))]);
        Assert.Equal([Df(2023, 2000m)], r.Biens[0].DifferesImputes);
        Assert.Empty(r.Biens[0].StockFin);
        Assert.Equal([Df(2023, 1000m)], r.Biens[1].DifferesImputes);
        Assert.Equal([Df(2023, 1000m)], r.Biens[1].StockFin);
    }

    [Fact]
    public void Aucun_differe_anterieur_n_est_impute_quand_la_dotation_de_l_exercice_epuise_la_limite_globale()
    {
        // Cas E1 en miniature : limite 4 000, dotation 8 500.
        var r = Calcul([Bien("A", 8500m)], [Ex("A", 10000m, 6000m, 0m, Df(2024, 4500m))]);
        Assert.Empty(r.Biens[0].DifferesImputes);
        Assert.Equal([Df(2024, 4500m), Df(2025, 4500m)], r.Biens[0].StockFin);
    }

    // ---- V117 : valeur locative ----

    [Fact]
    public void La_valeur_locative_de_l_occupation_privee_est_dans_les_recettes_mais_exclue_du_loyer_acquis_de_la_limite()
    {
        var r = Calcul([Bien("A", 6000m)], [Ex("A", 6000m, 2000m, 1000m)]);
        var b = r.Biens[0];
        Assert.Equal(7000m, b.Recettes);
        Assert.Equal(4000m, b.Plafond);
        Assert.Equal(4000m, b.DotationDeduite);
        Assert.Equal(2000m, b.DiffereExercice);
        Assert.Equal(1000m, b.ResultatFiscal);
        Assert.Equal(-1000m, b.ResultatComptable);
        Assert.Equal(6000m, r.Limites[0].LoyersAcquis);
        Assert.Equal(7000m, r.Liasses[0].Exactes.L218Recettes);
        Assert.Contains(r.Trace, l => l.Code == CodesTrace.LmnpResRecettes && l.Libelle.Contains("valeur locative 1000", StringComparison.Ordinal));
    }

    // ---- charges non afférentes ----

    [Fact]
    public void Les_charges_non_afferentes_aux_biens_sont_deduites_hors_limite()
    {
        // BOI-BIC-AMT-20-40-10-20-20170301 § 70 : loyers 12 000, charges 3 000 dont 600 de comptabilité, dotation 10 000 : limite 9 600, différé 400, résultat −600.
        var titulaires = new[] { new ExerciceTitulaireLmnp(TitulaireLmnp.Declarant1, [new ChargeLmnp("Comptabilité", NatureChargeLmnp.AutresChargesExternes, 600m)]) };
        var r = Calcul([Bien("A", 10000m)], [Ex("A", 12000m, 2400m)], titulaires);
        var b = r.Biens[0];
        Assert.Equal(2400m, b.AutresCharges);
        Assert.Equal(9600m, b.Plafond);
        Assert.Equal(9600m, b.DotationDeduite);
        Assert.Equal(400m, b.DiffereExercice);
        Assert.Equal(0m, b.ResultatFiscal);
        var limite = r.Limites[0];
        Assert.Equal(600m, limite.ChargesNonAfferentes);
        Assert.Equal(9600m, limite.Plafond);
        var l = r.Liasses[0];
        Assert.Equal(3000m, l.Exactes.L242AutresChargesExternes);
        Assert.Equal(-1000m, l.Exactes.L310ResultatComptable);
        Assert.Equal(400m, l.Exactes.L318Reintegration);
        Assert.Equal(-600m, l.Exactes.ResultatFiscal);
        Assert.Equal(600m, l.Arrondies.L354Deficit);
        Assert.Contains(r.Trace, t => t.Code == CodesTrace.LmnpResChargesNonAfferentes && t.Reference.Contains("§ 70", StringComparison.Ordinal));
    }

    [Fact]
    public void Les_charges_non_afferentes_suivent_la_ligne_de_leur_nature_et_ne_touchent_pas_les_biens_d_un_autre_titulaire()
    {
        var titulaires = new[] { new ExerciceTitulaireLmnp(TitulaireLmnp.Declarant2, [Ch(NatureChargeLmnp.ImpotsTaxes, 300m), Ch(NatureChargeLmnp.AutresChargesExternes, 200m)]) };
        var r = Calcul([Bien("A", 1000m, TitulaireLmnp.Declarant1), Bien("B", 1000m, TitulaireLmnp.Declarant2)], [Ex("A", 5000m), Ex("B", 5000m)], titulaires);
        Assert.Equal(0m, r.Liasses[0].Exactes.L244ImpotsTaxes);
        Assert.Equal(300m, r.Liasses[1].Exactes.L244ImpotsTaxes);
        Assert.Equal(200m, r.Liasses[1].Exactes.L242AutresChargesExternes);
        Assert.Equal(4000m, r.Liasses[0].Exactes.ResultatFiscal);
        Assert.Equal(3500m, r.Liasses[1].Exactes.ResultatFiscal);
    }

    [Fact]
    public void Des_charges_non_afferentes_sans_bien_du_titulaire_ou_en_double_sont_refusees()
    {
        var sansBien = Assert.Throws<ArgumentException>(() => Calcul([Bien("A", 1000m)], [Ex("A", 5000m)], [new ExerciceTitulaireLmnp(TitulaireLmnp.Declarant2, [Ch(NatureChargeLmnp.AutresChargesExternes, 10m)])]));
        Assert.Contains("Declarant2", sansBien.Message, StringComparison.Ordinal);
        var double_ = Assert.Throws<ArgumentException>(() => Calcul([Bien("A", 1000m)], [Ex("A", 5000m)],
            [new ExerciceTitulaireLmnp(TitulaireLmnp.Declarant1, []), new ExerciceTitulaireLmnp(TitulaireLmnp.Declarant1, [])]));
        Assert.Contains("Declarant1", double_.Message, StringComparison.Ordinal);
    }

    // ---- suivi des différés par bien et par origine ----

    [Fact]
    public void Le_suivi_par_bien_donne_le_stock_de_debut_le_differe_de_l_annee_l_impute_et_le_stock_de_fin_par_origine()
    {
        var r = Calcul([Bien("A", 3000m), Bien("B", 1000m)], [Ex("A", 10000m, 2000m, 0m, Df(2024, 3000m)), Ex("B", 3000m, 1000m, 0m, Df(2023, 4000m))]);
        var a = r.Biens[0].Suivi;
        Assert.Equal([Df(2024, 3000m)], a.StockDebut);
        Assert.Equal(0m, a.DiffereExercice);
        Assert.Equal([Df(2024, 2000m)], a.Imputes);
        Assert.Empty(a.Eteint);
        Assert.Equal([Df(2024, 1000m)], a.StockFin);
        Assert.Equal(3000m, a.TotalStockDebut);
        Assert.Equal(2000m, a.TotalImputes);
        Assert.Equal(1000m, a.TotalStockFin);
        foreach (var b in r.Biens)
        {
            Assert.Equal(b.Suivi.TotalStockDebut + b.Suivi.DiffereExercice, b.Suivi.TotalImputes + b.Suivi.TotalEteint + b.Suivi.TotalStockFin);
        }

        Assert.Contains(r.Trace, t => t.Code == CodesTrace.LmnpResSuivi);
    }

    // ---- référence corrigée ----

    [Fact]
    public void La_reference_du_plafond_est_la_limite_globale_de_la_sous_fiche_20_paragraphe_100()
    {
        var r = Calcul([Bien("A", 7000m)], [Ex("A", 8000m, 3000m)]);
        var plafonds = r.Trace.Where(l => l.Code == CodesTrace.LmnpResPlafond).ToList();
        Assert.NotEmpty(plafonds);
        Assert.All(plafonds, l =>
        {
            Assert.Contains("BOI-BIC-AMT-20-40-10-20-20170301 § 100", l.Reference, StringComparison.Ordinal);
            Assert.DoesNotContain("CHAMP-40-20-20260819 § 57", l.Reference, StringComparison.Ordinal);
        });
        Assert.Contains(r.Trace, l => l.Code == CodesTrace.LmnpResLimiteTitulaire);
    }

    // ---- cumul admis négatif (D43, ajout J18) ----

    [Fact]
    public void Un_stock_differe_repris_superieur_au_cumul_des_amortissements_pratiques_est_refuse_avec_un_message_explicite()
    {
        // Dotation 1 000 : cumul au 31/12/2024 = 5 000.
        var e = Assert.Throws<ArgumentException>(() => Calcul([Bien("A", 1000m)], [Ex("A", 5000m, 0m, 0m, Df(2023, 5000.01m))]));
        Assert.Contains("stock différé", e.Message, StringComparison.Ordinal);
        Assert.Contains("cumul des amortissements", e.Message, StringComparison.Ordinal);
        Assert.Contains("Bien A", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Un_stock_differe_egal_au_cumul_des_amortissements_pratiques_est_admis()
    {
        var r = Calcul([Bien("A", 1000m)], [Ex("A", 5000m, 0m, 0m, Df(2023, 5000m))]);
        Assert.True(r.Biens[0].CumulAdmis >= 0m);
    }

    [Fact]
    public void Un_stock_differe_sans_aucune_immobilisation_est_refuse()
    {
        var bien = new BienMeuble("A", "Bien A", TitulaireLmnp.Declarant1, 0m, []);
        Assert.Throws<ArgumentException>(() => Calcul([bien], [Ex("A", 5000m, 0m, 0m, Df(2023, 1m))]));
    }

    // ---- bornes demandées par le reviewer J18 ----

    [Theory]
    [InlineData("8000.01", "0", "5000")]
    [InlineData("8000", "0", "5000")]
    [InlineData("7999.99", "0.01", "4999.99")]
    public void Dotation_egale_au_plafond_et_plafond_a_un_centime_pres(string loyers, string differe, string deduite)
    {
        var r = Calcul([Bien("A", 5000m)], [Ex("A", decimal.Parse(loyers, System.Globalization.CultureInfo.InvariantCulture), 3000m)]);
        Assert.Equal(decimal.Parse(differe, System.Globalization.CultureInfo.InvariantCulture), r.Biens[0].DiffereExercice);
        Assert.Equal(decimal.Parse(deduite, System.Globalization.CultureInfo.InvariantCulture), r.Biens[0].DotationDeduite);
    }

    [Fact]
    public void Une_dotation_a_un_centime_au_dessus_du_plafond_cree_un_differe_d_un_centime()
    {
        var r = Calcul([Bien("A", 5000.01m)], [Ex("A", 8000m, 3000m)]);
        Assert.Equal(0.01m, r.Biens[0].DiffereExercice);
        Assert.Equal([Df(2025, 0.01m)], r.Biens[0].StockFin);
    }

    [Theory]
    [InlineData(2024, 0)]
    [InlineData(2025, 4000)]
    [InlineData(2026, 0)]
    public void Les_frais_d_acquisition_en_charge_ne_sont_deduits_que_l_exercice_d_acquisition(int anneeAcquisition, int attendu)
    {
        var r = Calcul([Bien("A", 1000m, frais: 4000m, acquisition: D(anneeAcquisition, 6, 1))], [Ex("A", 20000m)], option: OptionFraisAcquisition.Charge);
        Assert.Equal((decimal)attendu, r.Biens[0].FraisAcquisitionEnCharge);
    }

    [Theory]
    [InlineData(2024, false)]
    [InlineData(2025, true)]
    public void La_trace_des_frais_d_acquisition_passes_en_charge_n_est_emise_que_l_exercice_d_acquisition(int anneeAcquisition, bool emise)
    {
        var r = Calcul([Bien("A", 1000m, frais: 4000m, acquisition: D(anneeAcquisition, 6, 1))], [Ex("A", 20000m)], option: OptionFraisAcquisition.Charge);
        Assert.Equal(emise, r.Amortissements.Trace.Any(l => l.Code == CodesTrace.LmnpAmortFraisCharge));
    }

    [Fact]
    public void Un_differe_d_origine_exercice_moins_un_est_admis()
    {
        var r = Calcul([Bien("A", 1000m)], [Ex("A", 5000m, 0m, 0m, Df(2024, 100m))]);
        Assert.Equal([Df(2024, 100m)], r.Biens[0].DifferesImputes);
    }

    [Fact]
    public void Un_bien_sans_dotation_voit_ses_differes_anterieurs_imputes_du_plus_ancien_au_plus_recent()
    {
        var r = Calcul([BienSansDotation("A")], [Ex("A", 5000m, 1000m, 0m, Df(2023, 2000m), Df(2022, 3000m))]);
        var b = r.Biens[0];
        Assert.Equal(0m, b.Dotation);
        Assert.Equal([Df(2022, 3000m), Df(2023, 1000m)], b.DifferesImputes);
        Assert.Equal([Df(2023, 1000m)], b.StockFin);
        Assert.Equal(0m, b.ResultatFiscal);
        Assert.Equal(4000m, b.Deduction);
    }

    // ---- composant sorti : note d'affichage du cumul (D43, ajout J18, point 3) ----

    [Fact]
    public void Un_composant_sorti_dans_l_exercice_ou_avant_donne_une_note_sur_la_baisse_du_cumul_affiche()
    {
        var sorti = new Immobilisation("Toiture", NatureImmobilisation.AgencementsTravaux, 20000m, 20, D(2020, 1, 1), D(2025, 7, 1));
        var ancien = new Immobilisation("Chaudière", NatureImmobilisation.AgencementsTravaux, 6000m, 10, D(2015, 1, 1), D(2023, 7, 1));
        var bien = new BienMeuble("A", "Bien A", TitulaireLmnp.Declarant1, 0m, [new Immobilisation("Construction", NatureImmobilisation.Construction, 100000m, 20, D(2020, 1, 1)), sorti, ancien]);
        var r = Calcul([bien], [Ex("A", 20000m)]);
        var notes = r.Trace.Where(l => l.Code == CodesTrace.LmnpResCumul && l.Libelle.Contains("sorti", StringComparison.Ordinal)).ToList();
        Assert.Equal(2, notes.Count);
        Assert.Contains(notes, l => l.Libelle.Contains("Toiture", StringComparison.Ordinal) && l.Libelle.Contains("exercice suivant", StringComparison.Ordinal));
        Assert.Contains(notes, l => l.Libelle.Contains("Chaudière", StringComparison.Ordinal) && l.Libelle.Contains("n'est plus compris", StringComparison.Ordinal));
        Assert.All(notes, l => Assert.Contains("simple affichage", l.Libelle, StringComparison.Ordinal));
    }

    [Fact]
    public void Sans_composant_sorti_aucune_note_de_cumul_n_est_emise()
    {
        var r = Calcul([Bien("A", 1000m)], [Ex("A", 5000m)]);
        Assert.DoesNotContain(r.Trace, l => l.Code == CodesTrace.LmnpResCumul && l.Libelle.Contains("sorti", StringComparison.Ordinal));
    }
}
