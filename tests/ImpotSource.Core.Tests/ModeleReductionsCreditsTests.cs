using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

/// <summary>Cases J6 du foyer : validations des montants et des nombres de cases.</summary>
public class ModeleReductionsCreditsTests
{
    private static SituationFoyer Seul(int exclusifs = 0, int alternee = 0) => new(SituationFamiliale.Celibataire, exclusifs, alternee);

    private static SituationFoyer Couple(int exclusifs = 0, int alternee = 0) => new(SituationFamiliale.Marie, exclusifs, alternee);

    private static Foyer FoyerSeul(ReductionsCreditsFoyer? c, int exclusifs = 0, int alternee = 0)
        => new(Seul(exclusifs, alternee), new RevenusPersonne(30_000m), reductionsCredits: c);

    [Fact]
    public void Foyer_sans_cases_J6_porte_un_modele_vide()
    {
        var foyer = new Foyer(Seul(), new RevenusPersonne(30_000m));
        Assert.NotNull(foyer.ReductionsCredits);
        Assert.Equal(0m, foyer.ReductionsCredits.Case7UF);
        Assert.Null(foyer.ReductionsCredits.Case0DA);
        Assert.False(foyer.ReductionsCredits.Case7DQ);
    }

    [Fact]
    public void Cases_J6_conservees()
    {
        var c = new ReductionsCreditsFoyer(Case7UD: 1, Case7UQ: 2, Case7UF: 3, Case7XS: 4, Case7XT: 5, Case7XU: 6, Case7XW: 7, Case7XY: 8, Case7DB: 9, Case7DR: 10, Case7DL: 1, Case8EA: 11, Case7AC: 12, Case0DA: 1980);
        var foyer = FoyerSeul(c);
        Assert.Equal(c, foyer.ReductionsCredits);
        Assert.Equal(1980, foyer.ReductionsCredits.Case0DA);
    }

    [Fact]
    public void Montant_negatif_rejete()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ReductionsCreditsFoyer(Case7UF: -1m));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ReductionsCreditsFoyer(Case7DB: -1m));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ReductionsCreditsFoyer(Case8EA: -1m));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ReductionsCreditsFoyer(Case7GA: -1m));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ReductionsCreditsFoyer(Case7AC: -1m));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ReductionsCreditsFoyer(Case7EA: -1));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ReductionsCreditsFoyer(Case7DL: -1));
    }

    [Fact]
    public void Montant_non_entier_rejete()
    {
        Assert.Throws<ArgumentException>(() => new ReductionsCreditsFoyer(Case7UF: 10.5m));
        Assert.Throws<ArgumentException>(() => new ReductionsCreditsFoyer(Case7XS: 0.01m));
        Assert.Throws<ArgumentException>(() => new ReductionsCreditsFoyer(Case7GF: 3.5m));
    }

    [Fact]
    public void Annee_de_naissance_implausible_rejetee()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ReductionsCreditsFoyer(Case0DA: 1800));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ReductionsCreditsFoyer(Case0DB: 2200));
    }

    [Fact]
    public void Cases_de_garde_limitees_au_nombre_d_enfants()
    {
        Assert.Throws<ArgumentException>(() => FoyerSeul(new ReductionsCreditsFoyer(Case7GA: 100m, Case7GB: 100m), exclusifs: 1));
        Assert.Throws<ArgumentException>(() => FoyerSeul(new ReductionsCreditsFoyer(Case7GE: 100m), exclusifs: 1));
        Assert.Throws<ArgumentException>(() => FoyerSeul(new ReductionsCreditsFoyer(Case7GE: 100m, Case7GF: 100m), alternee: 1));
        Assert.NotNull(FoyerSeul(new ReductionsCreditsFoyer(Case7GA: 100m, Case7GE: 100m), exclusifs: 1, alternee: 1));
        Assert.NotNull(FoyerSeul(new ReductionsCreditsFoyer(Case7GA: 100m, Case7GB: 100m, Case7GC: 100m), exclusifs: 3));
    }

    [Fact]
    public void Nombres_de_scolarite_limites_au_nombre_d_enfants()
    {
        Assert.Throws<ArgumentException>(() => FoyerSeul(new ReductionsCreditsFoyer(Case7EA: 1, Case7EC: 1), exclusifs: 1));
        Assert.Throws<ArgumentException>(() => FoyerSeul(new ReductionsCreditsFoyer(Case7EA: 2), exclusifs: 1));
        Assert.Throws<ArgumentException>(() => FoyerSeul(new ReductionsCreditsFoyer(Case7EB: 1), exclusifs: 1));
        Assert.Throws<ArgumentException>(() => FoyerSeul(new ReductionsCreditsFoyer(Case7ED: 1, Case7EG: 1), alternee: 1));
        Assert.NotNull(FoyerSeul(new ReductionsCreditsFoyer(Case7EA: 1, Case7EG: 1), exclusifs: 1, alternee: 1));
    }

    [Fact]
    public void Cases_du_conjoint_reservees_aux_couples()
    {
        Assert.Throws<ArgumentException>(() => FoyerSeul(new ReductionsCreditsFoyer(Case7AE: 100m)));
        Assert.Throws<ArgumentException>(() => FoyerSeul(new ReductionsCreditsFoyer(Case0DB: 1980)));
        Assert.NotNull(new Foyer(Couple(), new RevenusPersonne(1m), new RevenusPersonne(1m), reductionsCredits: new ReductionsCreditsFoyer(Case7AE: 100m, Case0DB: 1980)));
    }
}
