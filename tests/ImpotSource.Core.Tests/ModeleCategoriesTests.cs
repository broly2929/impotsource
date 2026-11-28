using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

/// <summary>Modèle des revenus catégoriels du foyer (J5) : montants entiers positifs ou nuls, cohérences de saisie du simulateur officiel.</summary>
public class ModeleCategoriesTests
{
    private static Foyer Foyer(RevenusCapitaux? c = null, PlusValuesMobilieres? pv = null, RevenusFonciers? f = null)
        => new(new SituationFoyer(SituationFamiliale.Celibataire), new RevenusPersonne(30_000m), capitaux: c, plusValues: pv, fonciers: f);

    [Fact]
    public void Foyer_sans_categories_a_des_categories_vides()
    {
        var foyer = new Foyer(new SituationFoyer(SituationFamiliale.Celibataire), new RevenusPersonne(30_000m));
        Assert.Equal(0m, foyer.Capitaux.TotalBrut);
        Assert.False(foyer.Capitaux.OptionBareme);
        Assert.Equal(0m, foyer.PlusValues.Case3VG);
        Assert.Equal(0m, foyer.Fonciers.Case4BE);
    }

    [Fact]
    public void Total_brut_des_rcm_somme_2DC_2FU_2TS_2TR()
        => Assert.Equal(10_000m, new RevenusCapitaux(Case2DC: 1_000m, Case2FU: 2_000m, Case2TS: 3_000m, Case2TR: 4_000m).TotalBrut);

    public static IEnumerable<object[]> CasesCapitaux() => new[]
    {
        "Case2DC", "Case2FU", "Case2TS", "Case2TR", "Case2CG", "Case2BH", "Case2DF", "Case2CK", "Case2CA",
    }.Select(c => new object[] { c });

    private static RevenusCapitaux CapitauxAvec(string nom, decimal valeur) => nom switch
    {
        "Case2DC" => new RevenusCapitaux(Case2DC: valeur),
        "Case2FU" => new RevenusCapitaux(Case2FU: valeur),
        "Case2TS" => new RevenusCapitaux(Case2TS: valeur),
        "Case2TR" => new RevenusCapitaux(Case2TR: valeur),
        "Case2CG" => new RevenusCapitaux(Case2DC: 100_000m, Case2CG: valeur),
        "Case2BH" => new RevenusCapitaux(Case2DC: 100_000m, Case2BH: valeur),
        "Case2DF" => new RevenusCapitaux(Case2DC: 100_000m, Case2DF: valeur),
        "Case2CK" => new RevenusCapitaux(Case2CK: valeur),
        "Case2CA" => new RevenusCapitaux(Case2CA: valeur),
        _ => throw new ArgumentOutOfRangeException(nameof(nom)),
    };

    [Theory]
    [MemberData(nameof(CasesCapitaux))]
    public void Capitaux_negatif_ou_non_entier_rejete(string nom)
    {
        Assert.ThrowsAny<ArgumentException>(() => CapitauxAvec(nom, -1m));
        Assert.ThrowsAny<ArgumentException>(() => CapitauxAvec(nom, 10.5m));
        Assert.Equal(0m, CapitauxAvec(nom, 0m).Case2CK);
    }

    [Fact]
    public void Capitaux_validation_conservee_par_with()
    {
        var c = new RevenusCapitaux(Case2DC: 100m);
        Assert.ThrowsAny<ArgumentException>(() => c with { Case2DC = -5m });
    }

    [Fact]
    public void Deja_soumis_aux_ps_ne_depasse_pas_le_total_des_rcm()
    {
        Assert.Equal(10_000m, new RevenusCapitaux(Case2DC: 10_000m, Case2BH: 10_000m).Case2BH);
        Assert.ThrowsAny<ArgumentException>(() => new RevenusCapitaux(Case2DC: 10_000m, Case2BH: 10_001m));
        Assert.ThrowsAny<ArgumentException>(() => new RevenusCapitaux(Case2DC: 10_000m, Case2BH: 5_000m, Case2CG: 3_000m, Case2DF: 2_001m));
        Assert.ThrowsAny<ArgumentException>(() => new RevenusCapitaux(Case2BH: 1m));
        var c = new RevenusCapitaux(Case2DC: 10_000m, Case2BH: 5_000m, Case2CG: 3_000m, Case2DF: 2_000m);
        Assert.Equal(10_000m, c.Case2BH + c.Case2CG + c.Case2DF);
        Assert.ThrowsAny<ArgumentException>(() => Foyer(c with { Case2DC = 9_000m }));
    }

    [Fact]
    public void Plus_values_negatif_ou_non_entier_rejete()
    {
        Assert.ThrowsAny<ArgumentException>(() => new PlusValuesMobilieres(Case3VG: -1m));
        Assert.ThrowsAny<ArgumentException>(() => new PlusValuesMobilieres(Case3SG: 1.5m));
        Assert.ThrowsAny<ArgumentException>(() => new PlusValuesMobilieres(Case3VH: -1m));
        Assert.ThrowsAny<ArgumentException>(() => new PlusValuesMobilieres(Case3VG: 100m) with { Case3VG = -1m });
    }

    [Fact]
    public void Abattement_3SG_sans_option_2OP_refuse_comme_le_simulateur()
    {
        var pv = new PlusValuesMobilieres(Case3VG: 20_000m, Case3SG: 10_000m);
        var ex = Assert.Throws<ArgumentException>(() => Foyer(pv: pv));
        Assert.Contains("2OP", ex.Message, StringComparison.Ordinal);
        Assert.Throws<ArgumentException>(() => Foyer(new RevenusCapitaux(Case2DC: 100m), pv));
        Assert.Equal(10_000m, Foyer(new RevenusCapitaux(OptionBareme: true), pv).PlusValues.Case3SG);
        Assert.Equal(0m, Foyer(pv: new PlusValuesMobilieres(Case3VG: 20_000m)).PlusValues.Case3SG);
    }

    [Fact]
    public void Simulateur_V48_3SG_superieur_a_3VG_refuse_meme_par_with()
    {
        Assert.Throws<ArgumentException>(() => new PlusValuesMobilieres(Case3VG: 2_000m, Case3SG: 3_000m));
        Assert.Equal(2_000m, new PlusValuesMobilieres(Case3VG: 2_000m, Case3SG: 2_000m).Case3SG);
        var opt = new RevenusCapitaux(OptionBareme: true);
        Assert.Throws<ArgumentException>(() => Foyer(opt, new PlusValuesMobilieres(Case3VG: 5_000m, Case3SG: 3_000m) with { Case3VG = 2_000m }));
    }

    [Fact]
    public void Fonciers_negatif_ou_non_entier_rejete()
    {
        Assert.ThrowsAny<ArgumentException>(() => new RevenusFonciers(Case4BE: -1m));
        Assert.ThrowsAny<ArgumentException>(() => new RevenusFonciers(Case4BA: 1.5m));
        Assert.ThrowsAny<ArgumentException>(() => new RevenusFonciers(Case4BB: -1m));
        Assert.ThrowsAny<ArgumentException>(() => new RevenusFonciers(Case4BC: -1m));
        Assert.ThrowsAny<ArgumentException>(() => new RevenusFonciers(Case4BD: -1m));
    }

    [Fact]
    public void Micro_foncier_exclu_si_regime_reel_brochure_p158()
    {
        Assert.ThrowsAny<ArgumentException>(() => new RevenusFonciers(Case4BE: 10_000m, Case4BA: 1m));
        Assert.ThrowsAny<ArgumentException>(() => new RevenusFonciers(Case4BE: 10_000m, Case4BB: 1m));
        Assert.ThrowsAny<ArgumentException>(() => new RevenusFonciers(Case4BE: 10_000m, Case4BC: 1m));
        Assert.ThrowsAny<ArgumentException>(() => Foyer(f: new RevenusFonciers(Case4BE: 10_000m) with { Case4BA = 5m }));
        Assert.Equal(10_000m, new RevenusFonciers(Case4BE: 10_000m, Case4BD: 3_000m).Case4BE);
        Assert.Equal(8_000m, new RevenusFonciers(Case4BA: 8_000m, Case4BD: 3_000m).Case4BA);
    }
}
