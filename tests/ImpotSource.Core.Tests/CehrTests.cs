using System.Globalization;
using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

/// <summary>
/// CEHR (CGI art. 223 sexies). Aucun exemple officiel chiffré : tous les tests sont calculés depuis les paramètres sourcés
/// et NON SOURCÉS (à confirmer au simulateur officiel, J8).
/// </summary>
public class CehrTests
{
    private static readonly ParametresCehr Params = ParametresJ3Tests.Cehr();

    private static SituationFoyer Seul() => new(SituationFamiliale.Celibataire);

    private static SituationFoyer Couple() => new(SituationFamiliale.Marie);

    private static decimal D(string s) => decimal.Parse(s, CultureInfo.InvariantCulture);

    [Theory]
    [InlineData("0", "0")]
    [InlineData("100000", "0")]
    [InlineData("249999", "0")]
    [InlineData("250000", "0")]
    public void Cehr_NON_SOURCE_nulle_jusqu_au_seuil_de_personne_seule(string rfr, string attendu)
    {
        var r = Cehr.Calculer(D(rfr), Seul(), Params);
        Assert.Equal(D(attendu), r.Contribution);
        Assert.False(r.LissageApplique);
    }

    [Theory]
    [InlineData("260000", "300")]
    [InlineData("500000", "7500")]
    [InlineData("600000", "11500")]
    [InlineData("1000000", "27500")]
    public void Cehr_NON_SOURCE_personne_seule_tranches_3_et_4_pour_cent(string rfr, string attendu)
        => Assert.Equal(D(attendu), Cehr.Calculer(D(rfr), Seul(), Params).Contribution);

    [Theory]
    [InlineData("500000", "0")]
    [InlineData("600000", "3000")]
    [InlineData("1000000", "15000")]
    [InlineData("1100000", "19000")]
    public void Cehr_NON_SOURCE_imposition_commune_tranches_3_et_4_pour_cent(string rfr, string attendu)
        => Assert.Equal(D(attendu), Cehr.Calculer(D(rfr), Couple(), Params).Contribution);

    [Theory]
    [InlineData(SituationFamiliale.Celibataire, "300")]
    [InlineData(SituationFamiliale.Divorce, "300")]
    [InlineData(SituationFamiliale.Veuf, "300")]
    [InlineData(SituationFamiliale.Marie, "0")]
    public void Cehr_NON_SOURCE_bareme_selon_la_situation(SituationFamiliale situation, string attendu)
        => Assert.Equal(D(attendu), Cehr.Calculer(260_000m, new SituationFoyer(situation), Params).Contribution);

    [Fact]
    public void Cehr_NON_SOURCE_arrondi_a_l_euro_le_plus_proche_0_50_compte_pour_1()
    {
        // 7 500 + 4 % × 12,50 = 7 500,50 → 7 501 ; 3 % × 16,50 = 0,495 → 0
        var r = Cehr.Calculer(500_012.5m, Seul(), Params);
        Assert.Equal(7_500.5m, r.ContributionAvantArrondi);
        Assert.Equal(7_501m, r.Contribution);
        Assert.Equal(0m, Cehr.Calculer(250_016.5m, Seul(), Params).Contribution);
        Assert.Equal(1m, Cehr.Calculer(250_016.67m, Seul(), Params).Contribution);
    }

    [Fact]
    public void Cehr_NON_SOURCE_rfr_negatif_ou_arguments_nuls_rejetes()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Cehr.Calculer(-1m, Seul(), Params));
        Assert.Throws<ArgumentNullException>(() => Cehr.Calculer(1m, null!, Params));
        Assert.Throws<ArgumentNullException>(() => Cehr.Calculer(1m, Seul(), null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => Cehr.Calculer(1m, Seul(), Params, new LissageCehr(-1m, 0m, true, true)));
    }

    [Fact]
    public void Cehr_NON_SOURCE_trace_par_tranche_arrondi_et_references()
    {
        var r = Cehr.Calculer(600_000m, Seul(), Params);
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
        Assert.Contains(r.Trace, l => l.Base == 250_000m && l.Taux == 0.03m && l.Montant == 7_500m);
        Assert.Contains(r.Trace, l => l.Base == 100_000m && l.Taux == 0.04m && l.Montant == 4_000m);
        Assert.Contains("Arrondi", r.Trace[^1].Libelle, StringComparison.Ordinal);
        Assert.Equal(11_500m, r.Trace[^1].Montant);
        Assert.Contains(r.Trace, l => l.Libelle.Contains("Lissage non demandé", StringComparison.Ordinal));
    }

    // --- Lissage (art. 223 sexies II-1) ---

    private static LissageCehr L(decimal n1, decimal n2, bool p1 = true, bool p2 = true) => new(n1, n2, p1, p2);

    [Fact]
    public void Cehr_NON_SOURCE_lissage_applique_personne_seule()
    {
        // M = 200 000 ; 1,5 × M = 300 000 ≤ 600 000 ; base = 200 000 + 400 000 / 2 = 400 000 → 3 % × 150 000 = 4 500 ; × 2 = 9 000 (droit commun : 11 500)
        var r = Cehr.Calculer(600_000m, Seul(), Params, L(200_000m, 200_000m));
        Assert.True(r.LissageApplique);
        Assert.Equal(11_500m, r.ContributionDroitCommun);
        Assert.Equal(9_000m, r.Contribution);
        Assert.Contains(r.Trace, l => l.Libelle.Contains("Lissage appliqué", StringComparison.Ordinal));
    }

    [Fact]
    public void Cehr_NON_SOURCE_lissage_applique_donnant_zero()
    {
        // M = 100 000 ; base = 100 000 + 300 000 / 2 = 250 000 → 0
        var r = Cehr.Calculer(400_000m, Seul(), Params, L(100_000m, 100_000m));
        Assert.True(r.LissageApplique);
        Assert.Equal(0m, r.Contribution);
        Assert.Equal(4_500m, r.ContributionDroitCommun);
    }

    [Fact]
    public void Cehr_NON_SOURCE_lissage_applique_imposition_commune()
    {
        // M = 400 000 ; 1,5 × M = 600 000 ≤ 1 000 000 ; base = 400 000 + 300 000 = 700 000 → 3 % × 200 000 = 6 000 ; × 2 = 12 000 (droit commun : 15 000)
        var r = Cehr.Calculer(1_000_000m, Couple(), Params, L(400_000m, 400_000m));
        Assert.True(r.LissageApplique);
        Assert.Equal(15_000m, r.ContributionDroitCommun);
        Assert.Equal(12_000m, r.Contribution);
    }

    [Fact]
    public void Cehr_NON_SOURCE_lissage_condition_1_5_fois_la_moyenne_incluse()
    {
        // M = 240 000 : 1,5 × M = 360 000. À 360 000 le lissage s'applique (≥) : base 300 000 → 1 500 × 2 = 3 000 (droit commun 3 300).
        var egal = Cehr.Calculer(360_000m, Seul(), Params, L(240_000m, 240_000m));
        Assert.True(egal.LissageApplique);
        Assert.Equal(3_000m, egal.Contribution);

        // À 359 999 : refusé, contribution de droit commun 3 % × 109 999 = 3 299,97 → 3 300.
        var sous = Cehr.Calculer(359_999m, Seul(), Params, L(240_000m, 240_000m));
        Assert.False(sous.LissageApplique);
        Assert.Equal(3_300m, sous.Contribution);
        Assert.Contains(sous.Trace, l => l.Libelle.Contains("Lissage non appliqué", StringComparison.Ordinal) && l.Libelle.Contains("1,5", StringComparison.Ordinal));
    }

    [Fact]
    public void Cehr_NON_SOURCE_lissage_refuse_si_rfr_n1_depasse_le_seuil()
    {
        var r = Cehr.Calculer(600_000m, Seul(), Params, L(250_001m, 100_000m));
        Assert.False(r.LissageApplique);
        Assert.Equal(11_500m, r.Contribution);
        Assert.Contains(r.Trace, l => l.Libelle.Contains("Lissage non appliqué", StringComparison.Ordinal) && l.Libelle.Contains("RFR N-1", StringComparison.Ordinal));
    }

    [Fact]
    public void Cehr_NON_SOURCE_lissage_refuse_si_rfr_n2_depasse_le_seuil()
    {
        var r = Cehr.Calculer(600_000m, Seul(), Params, L(100_000m, 250_001m));
        Assert.False(r.LissageApplique);
        Assert.Equal(11_500m, r.Contribution);
        Assert.Contains(r.Trace, l => l.Libelle.Contains("Lissage non appliqué", StringComparison.Ordinal) && l.Libelle.Contains("RFR N-2", StringComparison.Ordinal));
    }

    [Fact]
    public void Cehr_NON_SOURCE_lissage_seuil_n1_inclus()
    {
        // N-1 = 250 000 (≤ seuil), N-2 = 100 000 : M = 175 000 ; 1,5 × M = 262 500 ≤ 300 000 ; base = 175 000 + 62 500 = 237 500 → 0.
        var r = Cehr.Calculer(300_000m, Seul(), Params, L(250_000m, 100_000m));
        Assert.True(r.LissageApplique);
        Assert.Equal(0m, r.Contribution);
        Assert.Equal(1_500m, r.ContributionDroitCommun);
    }

    [Fact]
    public void Cehr_NON_SOURCE_lissage_couple_seuil_de_500000()
    {
        var refuse = Cehr.Calculer(1_000_000m, Couple(), Params, L(500_001m, 400_000m));
        Assert.False(refuse.LissageApplique);
        Assert.Equal(15_000m, refuse.Contribution);
        // Le seuil de la personne seule (250 000) ne s'applique pas à un couple : N-1 = 400 000 ≤ 500 000.
        var accepte = Cehr.Calculer(1_000_000m, Couple(), Params, L(400_000m, 400_000m));
        Assert.True(accepte.LissageApplique);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public void Cehr_NON_SOURCE_lissage_refuse_si_non_passible_de_l_ir_pour_plus_de_la_moitie(bool n1, bool n2)
    {
        var r = Cehr.Calculer(600_000m, Seul(), Params, L(200_000m, 200_000m, n1, n2));
        Assert.False(r.LissageApplique);
        Assert.Equal(11_500m, r.Contribution);
        Assert.Contains(r.Trace, l => l.Libelle.Contains("Lissage non appliqué", StringComparison.Ordinal) && l.Libelle.Contains("passible", StringComparison.Ordinal));
    }

    [Fact]
    public void Cehr_NON_SOURCE_sous_le_seuil_le_lissage_est_sans_objet()
    {
        var r = Cehr.Calculer(200_000m, Seul(), Params, L(50_000m, 50_000m));
        Assert.False(r.LissageApplique);
        Assert.Equal(0m, r.Contribution);
    }

    [Fact]
    public void Cehr_NON_SOURCE_lissage_arrondi_une_seule_fois_sur_le_total()
    {
        // N-1 = 200 001, N-2 = 200 000 : M = 200 000,5 ; RFR N = 600 000 ; base = 200 000,5 + 199 999,75 = 400 000,25
        // → 3 % × 150 000,25 = 4 500,0075 ; × 2 = 9 000,015 → 9 000.
        var r = Cehr.Calculer(600_000m, Seul(), Params, L(200_001m, 200_000m));
        Assert.True(r.LissageApplique);
        Assert.Equal(9_000.015m, r.ContributionAvantArrondi);
        Assert.Equal(9_000m, r.Contribution);
    }
}
