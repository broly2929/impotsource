using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Jalon J20, V120 : la fraction exclue de la limite globale du titulaire est répartie entre les biens concernés au prorata de leur loyer net (BOI-BIC-AMT-20-40-10-20-20170301 § 100, al. 2,
/// vérifié le 2026-12-01). Cas limites (lecture non sourcée) : biens concernés = dotation limitée strictement supérieure au loyer net ; poids = max(0 ; loyer net) ; part plafonnée à la dotation
/// limitée avec remplissage itératif ; reliquat réparti au prorata de la dotation limitée restante (biens concernés, puis autres biens loués) ; reliquat d'arrondi au dernier bien ayant une part.
/// </summary>
public class ResultatLmnpRepartitionTests
{
    private static DateOnly D(int a, int m, int j) => new(a, m, j);

    /// <summary>Dotation 2025 égale à <paramref name="dotation"/> : construction de 20 × dotation sur 20 ans mise en service le 2020-01-01.</summary>
    private static BienMeuble Bien(string id, decimal dotation)
        => new(id, "Bien " + id, TitulaireLmnp.Declarant1, 0m, [new Immobilisation("Construction", NatureImmobilisation.Construction, 20m * dotation, 20, D(2020, 1, 1))]);

    private static ExerciceBienMeuble Ex(string id, decimal loyers, decimal charges, DateOnly? debut = null, DateOnly? fin = null)
        => new(id, loyers, 0m, [new ChargeLmnp("charge", NatureChargeLmnp.AutresChargesExternes, charges)], [], false, debut, fin);

    private static ResultatLmnpReel Calcul(BienMeuble[] biens, ExerciceBienMeuble[] exercices)
        => CalculResultatLmnp.Calculer(biens, OptionFraisAcquisition.Incorporation, 2025, exercices, false);

    [Fact]
    public void E1_un_bien_dont_le_loyer_net_est_negatif_recoit_toute_la_fraction_exclue_quand_les_poids_sont_nuls()
    {
        // A : loyer net 5 000, D 3 000 (non concerné) ; B : loyer net −1 000, D 4 000 (concerné, poids 0). Plafond 4 000, dotations 7 000, exclue 3 000.
        var r = Calcul([Bien("A", 3000m), Bien("B", 4000m)], [Ex("A", 7000m, 2000m), Ex("B", 1000m, 2000m)]);
        Assert.Equal(3000m, r.Limites[0].FractionExclue);
        Assert.Equal(0m, r.Biens[0].DiffereExercice);
        Assert.Equal(3000m, r.Biens[1].DiffereExercice);
        Assert.Equal(2000m, r.Biens[0].ResultatFiscal);
        Assert.Equal(-2000m, r.Biens[1].ResultatFiscal);
        Assert.Equal(0m, r.Liasses[0].Exactes.ResultatFiscal);
    }

    [Fact]
    public void E2_le_reliquat_au_dela_de_la_dotation_du_bien_concerne_va_aux_autres_biens_loues()
    {
        // A : loyer net 5 000, D 5 000 (non concerné : égalité) ; B : loyer net −3 000, D 1 000 (concerné). Plafond 2 000, dotations 6 000, exclue 4 000 : B 1 000 (sa dotation), A 3 000.
        var r = Calcul([Bien("A", 5000m), Bien("B", 1000m)], [Ex("A", 7000m, 2000m), Ex("B", 1000m, 4000m)]);
        Assert.Equal(4000m, r.Limites[0].FractionExclue);
        Assert.Equal(3000m, r.Biens[0].DiffereExercice);
        Assert.Equal(1000m, r.Biens[1].DiffereExercice);
        Assert.Equal(3000m, r.Biens[0].ResultatFiscal);
        Assert.Equal(-3000m, r.Biens[1].ResultatFiscal);
        Assert.Equal(0m, r.Liasses[0].Exactes.ResultatFiscal);
    }

    [Fact]
    public void E3_un_bien_dont_la_dotation_limitee_ne_depasse_pas_le_loyer_net_n_est_pas_concerne()
    {
        // C16 avec B loué du 2025-07-01 au 2025-12-31 : dotation limitée de B 5 000 × 184 / 365 ≈ 2 520,55 < loyer net 3 000 : toute la fraction exclue (38 000 / 73) revient à A.
        var r = Calcul([Bien("A", 8000m), Bien("B", 5000m)], [Ex("A", 10000m, 3000m), Ex("B", 4000m, 1000m, D(2025, 7, 1), D(2025, 12, 31))]);
        var exclue = 38000m / 73m;
        Assert.Equal(exclue, r.Limites[0].FractionExclue, 20);
        Assert.Equal(exclue, r.Biens[0].DiffereExercice, 20);
        Assert.Equal(0m, r.Biens[1].DiffereExercice);
        Assert.Equal(546000m / 73m, r.Biens[0].DotationDeduite, 20);
        Assert.Equal(-35000m / 73m, r.Biens[0].ResultatFiscal, 20);
        Assert.Equal(5000m, r.Biens[1].DotationDeduite);
        Assert.Equal(-2000m, r.Biens[1].ResultatFiscal);
        Assert.Equal(-181000m / 73m, r.Liasses[0].Exactes.ResultatFiscal, 20);
        Assert.Equal(521m, r.Liasses[0].Arrondies.L318Reintegration);
        Assert.Equal(-3000m, r.Liasses[0].Arrondies.L310ResultatComptable);
        Assert.Equal(-2479m, r.Liasses[0].Arrondies.ResultatFiscal);
    }

    [Fact]
    public void Une_part_ne_depasse_jamais_la_dotation_limitee_du_bien_l_exces_est_redistribue()
    {
        // A : D 9 000, loyer net 8 000 ; B : D 20 000, loyer net 2 000 ; exclue 19 000. Prorata brut : A 15 200 (plafonné à 9 000), B 3 800 ; l'excès est redistribué : B 10 000.
        var r = Calcul([Bien("A", 9000m), Bien("B", 20000m)], [Ex("A", 10000m, 2000m), Ex("B", 3000m, 1000m)]);
        Assert.Equal(19000m, r.Limites[0].FractionExclue);
        Assert.Equal(9000m, r.Biens[0].DiffereExercice);
        Assert.Equal(10000m, r.Biens[1].DiffereExercice);
        Assert.Equal(0m, r.Biens[0].DotationDeduite);
        Assert.Equal(10000m, r.Biens[1].DotationDeduite);
    }

    [Fact]
    public void Le_reliquat_d_arrondi_est_porte_par_le_dernier_bien_sans_depasser_la_dotation_et_la_somme_est_exacte()
    {
        // Trois biens de loyer net 1, dotations 10, 10 et 11 : plafond 3, dotations 31, exclue 28 ; chaque part vaut 28 / 3 = 9,333… (≤ dotation) ; la somme vaut exactement la fraction exclue.
        var r = Calcul([Bien("A", 10m), Bien("B", 10m), Bien("C", 11m)], [Ex("A", 1001m, 1000m), Ex("B", 1001m, 1000m), Ex("C", 1001m, 1000m)]);
        Assert.Equal(28m, r.Limites[0].FractionExclue);
        Assert.Equal(28m, r.Biens.Sum(b => b.DiffereExercice));
        Assert.All(r.Biens, b => Assert.True(b.DiffereExercice <= b.Dotation));
        Assert.All(r.Biens, b => Assert.Equal(28m / 3m, b.DiffereExercice, 20));
    }

    [Fact]
    public void La_trace_de_la_repartition_cite_le_prorata_des_loyers_nets()
    {
        var r = Calcul([Bien("A", 8000m), Bien("B", 5000m)], [Ex("A", 10000m, 3000m), Ex("B", 4000m, 1000m)]);
        var ligne = Assert.Single(r.Trace, l => l.Code == CodesTrace.LmnpResRepartitionExclue);
        Assert.Contains("au prorata des loyers nets", ligne.Libelle, StringComparison.Ordinal);
        Assert.Contains("§ 100, al. 2", ligne.Reference, StringComparison.Ordinal);
        Assert.Contains("V120", ligne.Reference, StringComparison.Ordinal);
        Assert.Equal(2100m, r.Biens[0].DiffereExercice);
        Assert.Equal(900m, r.Biens[1].DiffereExercice);
    }

    [Fact]
    public void La_trace_detaille_bien_par_bien_le_loyer_net_la_part_proportionnelle_et_la_part_retenue_sur_C16()
    {
        var r = Calcul([Bien("A", 8000m), Bien("B", 5000m)], [Ex("A", 10000m, 3000m), Ex("B", 4000m, 1000m)]);
        var ligne = Assert.Single(r.Trace, l => l.Code == CodesTrace.LmnpResRepartitionExclue);
        Assert.Contains("Bien A : dotation limitée 8000.00 > loyer net 7000.00", ligne.Libelle, StringComparison.Ordinal);
        Assert.Contains("poids 7000.00, part proportionnelle 2100.00, part retenue 2100.00", ligne.Libelle, StringComparison.Ordinal);
        Assert.Contains("Bien B : dotation limitée 5000.00 > loyer net 3000.00", ligne.Libelle, StringComparison.Ordinal);
        Assert.Contains("poids 3000.00, part proportionnelle 900.00, part retenue 900.00", ligne.Libelle, StringComparison.Ordinal);
        Assert.DoesNotContain("plafonnée", ligne.Libelle, StringComparison.Ordinal);
        Assert.Contains("BOI-BIC-AMT-20-40-10-20-20170301 § 100, al. 2", ligne.Reference, StringComparison.Ordinal);
    }

    [Fact]
    public void La_trace_indique_le_plafonnement_a_la_dotation_limitee_et_l_exces_redistribue_sur_C18()
    {
        var r = Calcul([Bien("A", 9000m), Bien("B", 20000m)], [Ex("A", 10000m, 2000m), Ex("B", 3000m, 1000m)]);
        var ligne = Assert.Single(r.Trace, l => l.Code == CodesTrace.LmnpResRepartitionExclue);
        Assert.Contains("Bien A : dotation limitée 9000.00 > loyer net 8000.00, poids 8000.00, part proportionnelle 15200.00, plafonnée à la dotation limitée 9000.00 (excédent 6200.00 redistribué), part retenue 9000.00", ligne.Libelle, StringComparison.Ordinal);
        Assert.Contains("Bien B : dotation limitée 20000.00 > loyer net 2000.00, poids 2000.00, part proportionnelle 3800.00, excédent redistribué reçu 6200.00, part retenue 10000.00", ligne.Libelle, StringComparison.Ordinal);
    }

    [Fact]
    public void La_trace_nomme_un_bien_non_concerne_et_la_part_de_reliquat_qui_lui_revient()
    {
        // Même foyer que E2 : B concerné (loyer net −3 000, poids nul) plafonné à sa dotation 1 000 ; A non concerné (dotation = loyer net) reçoit le reliquat 3 000.
        var r = Calcul([Bien("A", 5000m), Bien("B", 1000m)], [Ex("A", 7000m, 2000m), Ex("B", 1000m, 4000m)]);
        var ligne = Assert.Single(r.Trace, l => l.Code == CodesTrace.LmnpResRepartitionExclue);
        Assert.Contains("Bien A : non concerné (dotation limitée 5000.00 ≤ loyer net 5000.00), dont reliquat 3000.00, part retenue 3000.00", ligne.Libelle, StringComparison.Ordinal);
        Assert.Contains("Bien B : dotation limitée 1000.00 > loyer net -3000.00, poids 0.00, part proportionnelle 0.00, dont reliquat 1000.00, plafonnée à la dotation limitée 1000.00, part retenue 1000.00", ligne.Libelle, StringComparison.Ordinal);
    }

    [Fact]
    public void Quand_le_dernier_bien_ayant_une_part_est_plein_le_reliquat_d_arrondi_remonte_au_bien_precedent()
    {
        // Loyers nets A, B, E = 1 et C = 3 (plafond 6) ; dotations A 15, B 15, E 16, C 20 (somme 66) : exclue 60. Passe 1 : parts 10, 10, 10 et 30 → C plafonné à 20 ; reste 10.
        // Passe 2 entre A, B, E (poids 1) : 10 / 3 = 3,333… chacun, arrondi par défaut en decimal : la somme des parts est inférieure à 60 de quelques 10^-27.
        // Le dernier bien ayant une part, C, est plein (20 = sa dotation limitée) : l'écart ne peut pas lui revenir et remonte à E.
        var r = Calcul(
            [Bien("A", 15m), Bien("B", 15m), Bien("E", 16m), Bien("C", 20m)],
            [Ex("A", 1001m, 1000m), Ex("B", 1001m, 1000m), Ex("E", 1001m, 1000m), Ex("C", 1003m, 1000m)]);
        Assert.Equal(60m, r.Limites[0].FractionExclue);
        Assert.Equal(60m, r.Biens.Sum(b => b.DiffereExercice));
        Assert.All(r.Biens, b => Assert.True(b.DiffereExercice <= b.Dotation));
        Assert.Equal(20m, r.Biens[3].DiffereExercice);
        Assert.Equal(r.Biens[0].DiffereExercice, r.Biens[1].DiffereExercice);
        Assert.True(r.Biens[2].DiffereExercice > r.Biens[1].DiffereExercice);
        Assert.Equal(40m / 3m, r.Biens[0].DiffereExercice, 20);
    }

    [Fact]
    public void Quand_tous_les_biens_concernes_sont_plafonnes_le_reliquat_va_aux_autres_biens_loues()
    {
        // A : loyer net 1 000, dotation 1 500 (concerné, poids 1 000) ; C : loyer net −3 000, dotation 1 000 (concerné, poids nul) ; B : loyer net 5 000, dotation 5 000 (non concerné).
        // Plafond 1 000 + 5 000 − 3 000 = 3 000 ; dotations 7 500 ; exclue 4 500. A : 4 500 plafonné à 1 500 ; reste 3 000, plus aucun poids. Reliquat 3 000 aux concernés : C 1 000 (sa dotation) ;
        // reste 2 000 aux autres biens loués : B 2 000 (≤ 5 000). Parts 1 500 + 2 000 + 1 000 = 4 500.
        var r = Calcul(
            [Bien("A", 1500m), Bien("B", 5000m), Bien("C", 1000m)],
            [Ex("A", 3000m, 2000m), Ex("B", 7000m, 2000m), Ex("C", 1000m, 4000m)]);
        Assert.Equal(4500m, r.Limites[0].FractionExclue);
        Assert.Equal(1500m, r.Biens[0].DiffereExercice);
        Assert.Equal(2000m, r.Biens[1].DiffereExercice);
        Assert.Equal(1000m, r.Biens[2].DiffereExercice);
        Assert.Equal(4500m, r.Biens.Sum(b => b.DiffereExercice));
        Assert.Equal(1000m, r.Biens[0].ResultatFiscal);
        Assert.Equal(2000m, r.Biens[1].ResultatFiscal);
        Assert.Equal(-3000m, r.Biens[2].ResultatFiscal);
        Assert.Equal(0m, r.Liasses[0].Exactes.ResultatFiscal);
    }

    [Fact]
    public void La_trace_arrondit_les_montants_affiches_a_deux_decimales_sans_changer_le_calcul()
    {
        // Même foyer que E3 : exclue 38 000 / 73 = 520,5479… ; dotation limitée de B 5 000 × 184 / 365 = 2 520,5479… (non concerné).
        var r = Calcul([Bien("A", 8000m), Bien("B", 5000m)], [Ex("A", 10000m, 3000m), Ex("B", 4000m, 1000m, D(2025, 7, 1), D(2025, 12, 31))]);
        var ligne = Assert.Single(r.Trace, l => l.Code == CodesTrace.LmnpResRepartitionExclue);
        Assert.Contains("part proportionnelle 520.55, part retenue 520.55", ligne.Libelle, StringComparison.Ordinal);
        Assert.Contains("Bien B : non concerné (dotation limitée 2520.55 ≤ loyer net 3000.00), part retenue 0.00", ligne.Libelle, StringComparison.Ordinal);
        Assert.Equal(38000m / 73m, r.Biens[0].DiffereExercice, 20);
    }

    [Fact]
    public void La_trace_n_affiche_plafonnee_que_si_la_part_a_ete_limitee_pas_quand_elle_egale_exactement_la_dotation_limitee()
    {
        // J23b (remarque a du reviewer J21) : A et B ont un loyer net de 1 000 ; dotations 1 500 (A) et 3 500 (B) ; plafond 2 000, exclue 3 000, parts proportionnelles 1 500 et 1 500.
        // La part de A égale exactement sa dotation limitée : rien n'est écrêté, donc pas de « plafonnée ».
        var r = Calcul([Bien("A", 1500m), Bien("B", 3500m)], [Ex("A", 1500m, 500m), Ex("B", 1500m, 500m)]);
        Assert.Equal(1500m, r.Biens[0].DiffereExercice);
        Assert.Equal(1500m, r.Biens[1].DiffereExercice);
        var ligne = Assert.Single(r.Trace, l => l.Code == CodesTrace.LmnpResRepartitionExclue);
        Assert.Contains("Bien A : dotation limitée 1500.00 > loyer net 1000.00, poids 1000.00, part proportionnelle 1500.00, part retenue 1500.00", ligne.Libelle, StringComparison.Ordinal);
        Assert.DoesNotContain("plafonnée", ligne.Libelle, StringComparison.Ordinal);
    }

    [Fact]
    public void Les_montants_de_la_trace_de_la_repartition_ont_toujours_deux_decimales()
    {
        // J23b (remarque b du reviewer J21) : « 7000.00 » et non « 7000 » ; « 2100.00 », « 520.55 ».
        var r = Calcul([Bien("A", 8000m), Bien("B", 5000m)], [Ex("A", 10000m, 3000m), Ex("B", 4000m, 1000m)]);
        var ligne = Assert.Single(r.Trace, l => l.Code == CodesTrace.LmnpResRepartitionExclue);
        Assert.Contains("loyer net 7000.00", ligne.Libelle, StringComparison.Ordinal);
        Assert.Contains("part retenue 2100.00", ligne.Libelle, StringComparison.Ordinal);
        Assert.DoesNotMatch(@"(loyer net|poids|part proportionnelle|part retenue|dotation limitée) -?\d+(?![\d.])", ligne.Libelle);
    }
}
