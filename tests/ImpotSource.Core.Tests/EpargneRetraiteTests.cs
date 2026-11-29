using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

public class EpargneRetraiteTests
{
    private static readonly VersementsPer Aucun = new(0m, 0m);

    [Fact]
    public void Plafond_disponible_expose_le_plafond_de_l_annee_et_les_reliquats_N1_a_N3()
    {
        Assert.Equal(1_900m, new VersementsPer(2_500m, 1_000m, 400m, 300m, 200m).PlafondDisponible);
        Assert.Equal(0m, Aucun.PlafondDisponible);
    }

    [Fact]
    public void Plafond_disponible_est_celui_qui_borne_la_deduction()
    {
        var versements = new VersementsPer(5_000m, 1_000m, 400m, 300m, 200m);
        Assert.Equal(versements.PlafondDisponible, EpargneRetraite.Calculer(versements, Aucun, false).Total);
    }

    // Valeurs CALCULÉES (hors exemple E1 couvert par les golden per-*) depuis la règle de l'art. 163 quatervicies.
    [Fact]
    public void Plafond_disponible_cumule_les_reliquats_NON_SOURCE()
    {
        var r = EpargneRetraite.Calculer(new VersementsPer(1_600m, 1_000m, 400m, 300m, 200m), Aucun, false);
        Assert.Equal(1_600m, r.DeductionDeclarant1);
        Assert.Equal(0m, r.DeductionDeclarant2);
        Assert.Equal(1_600m, r.Total);
    }

    [Fact]
    public void Deduction_limitee_au_plafond_disponible_NON_SOURCE()
    {
        var r = EpargneRetraite.Calculer(new VersementsPer(2_500m, 1_000m, 400m, 300m, 200m), Aucun, false);
        Assert.Equal(1_900m, r.Total);
    }

    [Fact]
    public void Ordre_d_imputation_annee_puis_reliquat_le_plus_ancien_NON_SOURCE()
    {
        var r = EpargneRetraite.Calculer(new VersementsPer(1_600m, 1_000m, 400m, 300m, 200m), Aucun, false);
        int Index(string morceau) => r.Trace.ToList().FindIndex(l => l.Libelle.Contains(morceau, StringComparison.Ordinal));
        var annee = Index("plafond de l'année");
        var n3 = Index("reliquat N-3");
        var n2 = Index("reliquat N-2");
        var n1 = Index("reliquat N-1");
        Assert.True(annee >= 0 && annee < n3 && n3 < n2 && n2 < n1, $"{annee} {n3} {n2} {n1}");
        // 1 600 imputés : 1 000 (année), 200 (N-3), 300 (N-2), 100 (N-1).
        Assert.Equal(1_000m, r.Trace[annee].Montant);
        Assert.Equal(200m, r.Trace[n3].Montant);
        Assert.Equal(300m, r.Trace[n2].Montant);
        Assert.Equal(100m, r.Trace[n1].Montant);
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
    }

    [Fact]
    public void Sans_mutualisation_le_plafond_d_un_conjoint_ne_profite_pas_a_l_autre_NON_SOURCE()
    {
        var d1 = new VersementsPer(3_000m, 1_000m);
        var d2 = new VersementsPer(0m, 4_000m);
        var sans = EpargneRetraite.Calculer(d1, d2, false);
        Assert.Equal(1_000m, sans.DeductionDeclarant1);
        Assert.Equal(0m, sans.DeductionDeclarant2);
        Assert.Equal(1_000m, sans.Total);
        var avec = EpargneRetraite.Calculer(d1, d2, true);
        Assert.Equal(3_000m, avec.Total);
        Assert.Null(avec.DeductionDeclarant1);
        Assert.Null(avec.DeductionDeclarant2);
    }

    [Fact]
    public void Mutualisation_limitee_a_la_somme_des_plafonds_NON_SOURCE()
    {
        var r = EpargneRetraite.Calculer(new VersementsPer(5_000m, 1_000m), new VersementsPer(5_000m, 2_000m, 500m), true);
        Assert.Equal(3_500m, r.Total);
    }

    [Fact]
    public void Aucun_versement_NON_SOURCE()
        => Assert.Equal(0m, EpargneRetraite.Calculer(Aucun, Aucun, false).Total);

    [Fact]
    public void Arguments_nuls_rejetes()
    {
        Assert.Throws<ArgumentNullException>(() => EpargneRetraite.Calculer(null!, Aucun, false));
        Assert.Throws<ArgumentNullException>(() => EpargneRetraite.Calculer(Aucun, null!, false));
    }
}
