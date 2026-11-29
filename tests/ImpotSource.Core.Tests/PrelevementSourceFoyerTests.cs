using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

/// <summary>Saisie du prélèvement à la source (8HV à 8IX) : montants entiers positifs ou nuls, cases du déclarant 2 réservées aux couples.</summary>
public class PrelevementSourceFoyerTests
{
    [Fact]
    public void Foyer_sans_saisie_porte_un_record_vide()
    {
        var foyer = new Foyer(PasOutils.Seul, new RevenusPersonne(Salaires: 1_000m));
        Assert.NotNull(foyer.PrelevementSource);
        Assert.Equal(0m, foyer.PrelevementSource.Case8HV);
        Assert.False(foyer.PrelevementSource.ImpotNulDeuxDernieresAnnees);
    }

    [Fact]
    public void Montants_negatifs_ou_non_entiers_rejetes()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new PrelevementSourceFoyer(Case8HV: -1m));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PrelevementSourceFoyer(Case8IV: -1m));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PrelevementSourceFoyer(Case8HW: -1m));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PrelevementSourceFoyer(Case8IW: -1m));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PrelevementSourceFoyer(Case8HX: -1m));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PrelevementSourceFoyer(Case8IX: -1m));
        Assert.Throws<ArgumentException>(() => new PrelevementSourceFoyer(Case8HV: 1.5m));
        Assert.Throws<ArgumentException>(() => new PrelevementSourceFoyer(Case8HW: 0.5m));
        Assert.Throws<ArgumentOutOfRangeException>(() => new PrelevementSourceFoyer { Case8HV = -1m });
    }

    [Theory]
    [InlineData("8IV")]
    [InlineData("8IW")]
    [InlineData("8IX")]
    public void Cases_du_declarant_2_refusees_hors_couple(string case_)
    {
        var saisie = case_ switch
        {
            "8IV" => new PrelevementSourceFoyer(Case8IV: 100m),
            "8IW" => new PrelevementSourceFoyer(Case8IW: 100m),
            _ => new PrelevementSourceFoyer(Case8IX: 100m),
        };
        Assert.Throws<ArgumentException>(() => new Foyer(PasOutils.Seul, new RevenusPersonne(Salaires: 1_000m), prelevementSource: saisie));
        var couple = new Foyer(PasOutils.Couple, new RevenusPersonne(Salaires: 1_000m), new RevenusPersonne(Salaires: 1_000m), prelevementSource: saisie);
        Assert.Equal(saisie, couple.PrelevementSource);
    }

    [Fact]
    public void Cases_du_declarant_1_acceptees_hors_couple()
    {
        var saisie = new PrelevementSourceFoyer(Case8HV: 100m, Case8HW: 50m, Case8HX: 20m, ImpotNulDeuxDernieresAnnees: true);
        var foyer = new Foyer(PasOutils.Seul, new RevenusPersonne(Salaires: 1_000m), prelevementSource: saisie);
        Assert.Equal(100m, foyer.PrelevementSource.Case8HV);
        Assert.True(foyer.PrelevementSource.ImpotNulDeuxDernieresAnnees);
    }
}
