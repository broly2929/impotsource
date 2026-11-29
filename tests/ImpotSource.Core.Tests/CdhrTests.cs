using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

/// <summary>
/// CDHR (CGI art. 224, version applicable aux revenus 2025). Aucun exemple officiel chiffré : tous les tests sont calculés depuis
/// les paramètres sourcés et NON SOURCÉS (à confirmer au simulateur officiel, J8). Les montants retraités sont fournis par l'appelant.
/// </summary>
public class CdhrTests
{
    private static readonly ParametresCdhr Params = ParametresJ3Tests.Cdhr();

    private static EntreeCdhr E(decimal revenu, bool commune = false, int charges = 0, decimal ir = 0m, decimal cehr = 0m, decimal pl = 0m)
        => new(revenu, commune, charges, ir, cehr, pl);

    [Theory]
    [InlineData(0, false)]
    [InlineData(250_000, false)]
    [InlineData(250_001, true)]
    public void Cdhr_NON_SOURCE_seuil_strict_personne_seule(int revenu, bool applicable)
    {
        var r = Cdhr.Calculer(E(revenu), Params);
        Assert.Equal(applicable, r.Applicable);
        if (!applicable)
        {
            Assert.Equal(0m, r.Contribution);
            Assert.Contains(r.Trace, l => l.Libelle.Contains("ne dépasse pas", StringComparison.Ordinal));
        }
    }

    [Theory]
    [InlineData(500_000, false)]
    [InlineData(500_001, true)]
    public void Cdhr_NON_SOURCE_seuil_strict_imposition_commune(int revenu, bool applicable)
        => Assert.Equal(applicable, Cdhr.Calculer(E(revenu, commune: true), Params).Applicable);

    [Fact]
    public void Cdhr_NON_SOURCE_seuil_de_personne_seule_n_est_pas_celui_du_couple()
        => Assert.False(Cdhr.Calculer(E(400_000, commune: true), Params).Applicable);

    [Fact]
    public void Cdhr_NON_SOURCE_avec_decote_cdhr_personne_seule()
    {
        // R = 300 000 : 0,20 × R = 60 000 ; décote : 0,825 × 50 000 = 41 250 ; A = min = 41 250.
        // B = 20 000 + 0 + 0 + 2 × 1 500 = 23 000 ; CDHR = 18 250.
        var r = Cdhr.Calculer(E(300_000, charges: 2, ir: 20_000m), Params);
        Assert.True(r.Applicable);
        Assert.True(r.DecoteCdhrApplicable);
        Assert.Equal(60_000m, r.ImpotMinimum);
        Assert.Equal(41_250m, r.MontantA);
        Assert.Equal(23_000m, r.MontantB);
        Assert.Equal(18_250m, r.Contribution);
    }

    [Fact]
    public void Cdhr_NON_SOURCE_sans_decote_cdhr_au_dessus_du_plafond()
    {
        // R = 400 000 : A = 0,20 × R = 80 000 ; B = 50 000 + 4 500 + 2 000 + 1 500 = 58 000 ; CDHR = 22 000.
        var r = Cdhr.Calculer(E(400_000, charges: 1, ir: 50_000m, cehr: 4_500m, pl: 2_000m), Params);
        Assert.False(r.DecoteCdhrApplicable);
        Assert.Equal(80_000m, r.MontantA);
        Assert.Equal(58_000m, r.MontantB);
        Assert.Equal(22_000m, r.Contribution);
    }

    [Fact]
    public void Cdhr_NON_SOURCE_plafond_de_decote_inclus_et_continuite()
    {
        // À 330 000 : la décote vaut exactement 0,20 × R (66 000) ; la décote s'applique (« inférieur ou égal »).
        var egal = Cdhr.Calculer(E(330_000), Params);
        Assert.True(egal.DecoteCdhrApplicable);
        Assert.Equal(66_000m, egal.MontantA);
        Assert.Equal(66_000m, egal.Contribution);

        // À 330 001 : pas de décote, A = 0,20 × R = 66 000,20 ; A est arrondi AVANT la différence (J5, simulateur V41b) : 66 000.
        var au_dessus = Cdhr.Calculer(E(330_001), Params);
        Assert.False(au_dessus.DecoteCdhrApplicable);
        Assert.Equal(66_000.2m, au_dessus.ImpotMinimum);
        Assert.Equal(66_000m, au_dessus.MontantA);
        Assert.Equal(66_000m, au_dessus.Contribution);
    }

    [Fact]
    public void Cdhr_NON_SOURCE_imposition_commune_avec_decote_et_majorations()
    {
        // R = 600 000 : 0,20 × R = 120 000 ; décote : 0,825 × 100 000 = 82 500 ; A = 82 500.
        // B = 40 000 + 4 500 (3 personnes) + 12 500 (imposition commune) = 57 000 ; CDHR = 25 500.
        var r = Cdhr.Calculer(E(600_000, commune: true, charges: 3, ir: 40_000m), Params);
        Assert.True(r.DecoteCdhrApplicable);
        Assert.Equal(82_500m, r.MontantA);
        Assert.Equal(57_000m, r.MontantB);
        Assert.Equal(25_500m, r.Contribution);
    }

    [Theory]
    [InlineData(660_000, true)]
    [InlineData(660_001, false)]
    public void Cdhr_NON_SOURCE_plafond_de_decote_imposition_commune(int revenu, bool decote)
        => Assert.Equal(decote, Cdhr.Calculer(E(revenu, commune: true), Params).DecoteCdhrApplicable);

    [Fact]
    public void Cdhr_NON_SOURCE_b_superieur_ou_egal_a_a_donne_zero()
    {
        // R = 300 000 : A = 41 250 ; B = 45 000 ≥ A.
        var r = Cdhr.Calculer(E(300_000, ir: 45_000m), Params);
        Assert.Equal(0m, r.Contribution);
        Assert.Equal(0m, r.ContributionAvantArrondi);
        // B = A exactement.
        Assert.Equal(0m, Cdhr.Calculer(E(300_000, ir: 41_250m), Params).Contribution);
    }

    [Fact]
    public void Cdhr_NON_SOURCE_a_arrondi_a_l_euro_0_50_compte_pour_1_avant_la_difference()
    {
        // R = 250 001 : décote CDHR 0,825 × 1 = 0,825 → A = 1 (arrondi avant A − B, J5) ; B entier.
        var r = Cdhr.Calculer(E(250_001), Params);
        Assert.Equal(1m, r.MontantA);
        Assert.Equal(1m, r.ContributionAvantArrondi);
        Assert.Equal(1m, r.Contribution);
        Assert.Equal(0m, Cdhr.Calculer(E(250_001, pl: 1m), Params).Contribution);
    }

    [Fact]
    public void Cdhr_NON_SOURCE_majorations_seules_par_personne_a_charge()
    {
        var sans = Cdhr.Calculer(E(300_000, ir: 10_000m), Params);
        var avec = Cdhr.Calculer(E(300_000, charges: 4, ir: 10_000m), Params);
        Assert.Equal(6_000m, avec.MontantB - sans.MontantB);
        Assert.Equal(sans.Contribution - 6_000m, avec.Contribution);
    }

    [Fact]
    public void Cdhr_NON_SOURCE_entrees_negatives_ou_nulles_rejetees()
    {
        Assert.Throws<ArgumentNullException>(() => Cdhr.Calculer(null!, Params));
        Assert.Throws<ArgumentNullException>(() => Cdhr.Calculer(E(1), null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => Cdhr.Calculer(E(-1), Params));
        Assert.Throws<ArgumentOutOfRangeException>(() => Cdhr.Calculer(E(300_000, charges: -1), Params));
        // D22 : l'impôt retraité peut être négatif (réductions et crédits supérieurs à l'impôt, V71) : accepté, non rejeté.
        Assert.Equal(-1m, Cdhr.Calculer(E(300_000, ir: -1m), Params).MontantB - Cdhr.Calculer(E(300_000, ir: 0m), Params).MontantB);
        Assert.Throws<ArgumentOutOfRangeException>(() => Cdhr.Calculer(E(300_000, cehr: -1m), Params));
        Assert.Throws<ArgumentOutOfRangeException>(() => Cdhr.Calculer(E(300_000, pl: -1m), Params));
    }

    [Fact]
    public void Cdhr_NON_SOURCE_trace_complete_avec_references()
    {
        var r = Cdhr.Calculer(E(300_000, commune: false, charges: 2, ir: 20_000m, cehr: 0m, pl: 0m), Params);
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
        Assert.Contains(r.Trace, l => l.Libelle.Contains("Impôt minimum", StringComparison.Ordinal) && l.Montant == 60_000m);
        Assert.Contains(r.Trace, l => l.Libelle.Contains("Décote CDHR", StringComparison.Ordinal) && l.Montant == 41_250m && l.Reference.Contains(" V ", StringComparison.Ordinal));
        Assert.Contains(r.Trace, l => l.Libelle.Contains("personnes à charge", StringComparison.Ordinal) && l.Montant == 3_000m);
        Assert.Contains(r.Trace, l => l.Libelle.Contains("A − B", StringComparison.Ordinal) && l.Montant == 18_250m);
        Assert.Contains("Arrondi", r.Trace[^1].Libelle, StringComparison.Ordinal);
        Assert.Equal(18_250m, r.Trace[^1].Montant);
    }
}
