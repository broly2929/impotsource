using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Jalon J19, passe A : reprise d'un exercice sur le suivant (stocks différés par bien et par année d'origine, déficits antérieurs LMNP du foyer 5GA à 5GJ par année d'origine). Fonction pure : reprise
/// de l'exercice N + 1 produite à partir du résultat de l'exercice N. Les déficits suivent la règle de J15 (CGI art. 156 I 1° ter ; V97 : plus ancien d'abord ; solde de plus de dix ans perdu). Foyers fictifs.
/// </summary>
public class ResultatLmnpRepriseTests
{
    private static readonly ParametresLmnp P2025 = FabriqueParametres.Lmnp(2025);

    private static readonly ParametresLmnp P2026 = new(
        2026, P2025.SeuilMicroRecettes, P2025.SeuilMicroTourismeNonClasse, P2025.TauxAbattement50, P2025.TauxAbattement30, P2025.MinimumAbattement, P2025.SeuilLmp, P2025.DureeReportAnnees, P2025.SeuilCotisationsSociales);

    private static DateOnly D(int a, int m, int j) => new(a, m, j);

    /// <summary>Dotation de <paramref name="dotation"/> par an de 2020 à 2039 (construction de 20 × dotation sur 20 ans).</summary>
    private static BienMeuble Bien(string id, decimal dotation, TitulaireLmnp titulaire = TitulaireLmnp.Declarant1)
        => new(id, "Bien " + id, titulaire, 0m, [new Immobilisation("Construction", NatureImmobilisation.Construction, 20m * dotation, 20, D(2020, 1, 1))]);

    private static ExerciceBienMeuble Ex(string id, decimal loyers, decimal charges = 0m, IReadOnlyList<AmortissementDiffere>? differes = null, DateOnly? cession = null)
        => new(id, loyers, 0m, charges > 0m ? [new ChargeLmnp("charge", NatureChargeLmnp.AutresChargesExternes, charges)] : [], differes ?? [], false, null, null, cession);

    private static ResultatLmnpReel Calcul(int exercice, BienMeuble[] biens, ExerciceBienMeuble[] exercices)
        => CalculResultatLmnp.Calculer(biens, OptionFraisAcquisition.Incorporation, exercice, exercices, false);

    private static AmortissementDiffere Df(int annee, decimal montant) => new(annee, montant);

    [Fact]
    public void La_reprise_porte_le_stock_de_fin_de_chaque_bien_par_annee_d_origine()
    {
        var r = Calcul(2025, [Bien("A", 5000m), Bien("B", 2000m, TitulaireLmnp.Declarant2)],
            [Ex("A", 3000m, 0m, [Df(2024, 1000m)]), Ex("B", 10000m)]);
        var reprise = CalculResultatLmnp.RepriseExerciceSuivant(r, new DeficitsAnterieursLmnp(), P2025);
        Assert.Equal(2026, reprise.Exercice);
        Assert.Equal(2, reprise.Stocks.Count);
        Assert.Equal("A", reprise.Stocks[0].IdentifiantBien);
        Assert.Equal([Df(2024, 1000m), Df(2025, 2000m)], reprise.Stocks[0].Stock);
        Assert.Equal([Df(2024, 1000m), Df(2025, 2000m)], reprise.StockDuBien("A"));
        Assert.Empty(reprise.StockDuBien("B"));
        Assert.Empty(reprise.StockDuBien("inconnu"));
    }

    [Fact]
    public void Un_bien_cede_n_est_pas_repris()
    {
        var r = Calcul(2025, [Bien("A", 5000m), Bien("B", 5000m)], [Ex("A", 3000m, 0m, null, D(2025, 6, 30)), Ex("B", 3000m)]);
        var reprise = CalculResultatLmnp.RepriseExerciceSuivant(r, new DeficitsAnterieursLmnp(), P2025);
        Assert.Equal(["B"], reprise.Stocks.Select(s => s.IdentifiantBien).ToArray());
        // Attendu corrigé en J20 (V123) : la dotation de A, cédé le 2025-06-30, est de 180 jours (jour de cession non compté), soit 100 000 × 180 / 7 300 ≈ 2 465,75 (et non 5 000) ;
        // limite 6 000, dotations 7 465,75, fraction exclue 1 465,75, toute sur B (seul bien dont la dotation excède le loyer net : V120). Auparavant 2 000 (dotation entière de A).
        Assert.Equal([Df(2025, 100000m * 180m / 7300m - 1000m)], reprise.StockDuBien("B"));
        // Attendu littéral au centime : 100 000 × 180 / 7 300 − 1 000 = 1 465,7534…
        Assert.Equal(1465.75m, Math.Round(reprise.StockDuBien("B")[0].Montant, 2, MidpointRounding.AwayFromZero));
    }

    [Fact]
    public void Un_deficit_de_l_annee_est_ajoute_aux_deficits_decales_d_un_an_et_le_solde_de_dix_ans_est_perdu()
    {
        // 2025 : déficit réel de 1 500 (loyers 1 000, charges 2 500). Entrée : 5GA (2015) 100 ; 5GB (2016) 50 ; 5GJ (2024) 200.
        var r = Calcul(2025, [Bien("A", 1000m)], [Ex("A", 1000m, 2500m)]);
        Assert.Equal(-1500m, r.Liasses[0].Arrondies.ResultatFiscal);
        var reprise = CalculResultatLmnp.RepriseExerciceSuivant(r, new DeficitsAnterieursLmnp(Case5GA: 100m, Case5GB: 50m, Case5GJ: 200m), P2025);
        Assert.Equal(-1500m, reprise.ResultatFoyer);
        Assert.Equal(0m, reprise.DeficitsImputes);
        Assert.Equal(100m, reprise.SoldePerdu);
        Assert.Equal(new DeficitsAnterieursLmnp(Case5GA: 50m, Case5GI: 200m, Case5GJ: 1500m), reprise.Deficits);
    }

    [Fact]
    public void Un_benefice_impute_les_deficits_du_plus_ancien_au_plus_recent_et_le_reste_est_decale()
    {
        // Bénéfice réel 120 : 5GA 100 puis 5GB 20 (30 restants) ; 5GJ 200 intact.
        var r = Calcul(2025, [Bien("A", 1000m)], [Ex("A", 1120m)]);
        Assert.Equal(120m, r.Liasses[0].Arrondies.ResultatFiscal);
        var reprise = CalculResultatLmnp.RepriseExerciceSuivant(r, new DeficitsAnterieursLmnp(Case5GA: 100m, Case5GB: 50m, Case5GJ: 200m), P2025);
        Assert.Equal(120m, reprise.DeficitsImputes);
        Assert.Equal(0m, reprise.SoldePerdu);
        Assert.Equal(new DeficitsAnterieursLmnp(Case5GA: 30m, Case5GI: 200m), reprise.Deficits);
    }

    [Fact]
    public void Un_benefice_ne_laisse_pas_perdre_la_plus_ancienne_annee_s_il_l_epuise()
    {
        var r = Calcul(2025, [Bien("A", 1000m)], [Ex("A", 1100m)]);
        var reprise = CalculResultatLmnp.RepriseExerciceSuivant(r, new DeficitsAnterieursLmnp(Case5GA: 100m), P2025);
        Assert.Equal(100m, reprise.DeficitsImputes);
        Assert.Equal(0m, reprise.SoldePerdu);
        Assert.Equal(new DeficitsAnterieursLmnp(), reprise.Deficits);
    }

    [Fact]
    public void Le_resultat_du_foyer_compense_les_titulaires_avant_l_imputation()
    {
        var r = Calcul(2025, [Bien("A", 1000m, TitulaireLmnp.Declarant1), Bien("B", 1000m, TitulaireLmnp.Declarant2)], [Ex("A", 4000m), Ex("B", 1000m, 1500m)]);
        Assert.Equal(3000m, r.Liasses[0].Arrondies.ResultatFiscal);
        Assert.Equal(-500m, r.Liasses[1].Arrondies.ResultatFiscal);
        var reprise = CalculResultatLmnp.RepriseExerciceSuivant(r, new DeficitsAnterieursLmnp(Case5GJ: 5000m), P2025);
        Assert.Equal(2500m, reprise.ResultatFoyer);
        Assert.Equal(2500m, reprise.DeficitsImputes);
        Assert.Equal(new DeficitsAnterieursLmnp(Case5GI: 2500m), reprise.Deficits);
    }

    [Fact]
    public void Les_parametres_d_un_autre_millesime_que_l_exercice_sont_refuses()
    {
        var r = Calcul(2025, [Bien("A", 1000m)], [Ex("A", 1000m)]);
        Assert.Throws<ArgumentException>(() => CalculResultatLmnp.RepriseExerciceSuivant(r, new DeficitsAnterieursLmnp(), P2026));
    }

    [Fact]
    public void La_reprise_est_tracee_avec_son_code_et_sa_reference()
    {
        var r = Calcul(2025, [Bien("A", 5000m)], [Ex("A", 3000m)]);
        var reprise = CalculResultatLmnp.RepriseExerciceSuivant(r, new DeficitsAnterieursLmnp(Case5GA: 10m), P2025);
        Assert.NotEmpty(reprise.Trace);
        Assert.All(reprise.Trace, l =>
        {
            Assert.Equal(CodesTrace.LmnpResReprise, l.Code);
            Assert.False(string.IsNullOrWhiteSpace(l.Reference));
        });
        Assert.Contains(reprise.Trace, l => l.Libelle.Contains("Bien A", StringComparison.Ordinal));
        Assert.Contains(reprise.Trace, l => l.Reference.Contains("156 I 1° ter", StringComparison.Ordinal));
    }

    [Fact]
    public void Aller_retour_2025_vers_2026_les_stocks_et_les_deficits_repris_donnent_le_meme_resultat_que_la_saisie_directe()
    {
        var biens = new[] { Bien("A", 5000m) };
        var r2025 = Calcul(2025, biens, [Ex("A", 3000m)]);
        Assert.Equal([Df(2025, 2000m)], r2025.Biens[0].StockFin);
        var reprise = CalculResultatLmnp.RepriseExerciceSuivant(r2025, new DeficitsAnterieursLmnp(Case5GA: 100m, Case5GJ: 400m), P2025);
        Assert.Equal(100m, reprise.SoldePerdu);
        Assert.Equal(new DeficitsAnterieursLmnp(Case5GI: 400m), reprise.Deficits);

        var r2026 = Calcul(2026, biens, [Ex("A", 10000m, 2000m, reprise.StockDuBien("A"))]);
        var b = r2026.Biens[0];
        Assert.Equal(8000m, b.Plafond);
        Assert.Equal([Df(2025, 2000m)], b.DifferesImputes);
        Assert.Empty(b.StockFin);
        Assert.Equal(1000m, b.ResultatFiscal);
        Assert.Equal(1000m, r2026.Liasses[0].Arrondies.ResultatFiscal);

        var reprise2026 = CalculResultatLmnp.RepriseExerciceSuivant(r2026, reprise.Deficits, P2026);
        Assert.Equal(2027, reprise2026.Exercice);
        Assert.Equal(400m, reprise2026.DeficitsImputes);
        Assert.Equal(new DeficitsAnterieursLmnp(), reprise2026.Deficits);
        Assert.Empty(reprise2026.StockDuBien("A"));
    }
}
