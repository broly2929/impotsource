using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

public class ImpotBrutTests
{
    private static readonly ParametresImpot Params = new(ParametresQuotientFamilialTests.Parametres(), ParametresJ3Tests.Decote());

    [Theory]
    [InlineData(20_000, 924, 445)]
    [InlineData(17_500, 649, 46)]
    [InlineData(30_000, 2_104, 2_104)]
    [InlineData(17_000, 594, 0)]
    [InlineData(0, 0, 0)]
    public void Celibataire_une_part_barme_puis_decote(int revenu, int avant, int apres)
    {
        var r = ImpotBrut.Calculer(revenu, new SituationFoyer(SituationFamiliale.Celibataire), Params);
        Assert.Equal(avant, r.ImpotAvantDecote);
        Assert.Equal(apres, r.ImpotApresDecote);
    }

    [Fact]
    public void Couple_deux_enfants_54000_exemple_de_la_brochure()
    {
        var r = ImpotBrut.Calculer(54_000m, new SituationFoyer(SituationFamiliale.Marie, enfantsExclusifs: 2), Params);
        Assert.Equal(2_112m, r.ImpotAvantDecote);
        Assert.Equal(527m, r.Decote.Decote); // 527,32 arrondie (V08)
        Assert.Equal(1_585m, r.ImpotApresDecote);
        Assert.Equal(3m, r.QuotientFamilial.NombreParts);
    }

    [Fact]
    public void La_decote_s_applique_a_l_impot_arrondi_de_fin_de_quotient_familial()
    {
        // 32 486 (couple, 2 parts) : impôt 1 021,46 → 1 021 (arrondi avant décote) ; décote 1 020,9975 ; décote arrondie 1 021 ; 1 021 − 1 021 = 0.
        var r = ImpotBrut.Calculer(32_486m, new SituationFoyer(SituationFamiliale.Marie), Params);
        Assert.Equal(1_021m, r.QuotientFamilial.ImpotBrut);
        Assert.Equal(1_021m, r.Decote.ImpotAvantDecote);
        Assert.Equal(1_021m, r.Decote.Decote); // 1 020,9975 arrondie (V08)
        Assert.Equal(0m, r.ImpotApresDecote);
    }

    [Fact]
    public void Trace_concatene_quotient_familial_puis_decote()
    {
        var r = ImpotBrut.Calculer(20_000m, new SituationFoyer(SituationFamiliale.Celibataire), Params);
        var qf = r.QuotientFamilial.Trace;
        var decote = r.Decote.Trace;
        Assert.Equal(qf.Count + decote.Count, r.Trace.Count);
        Assert.Equal(qf, r.Trace.Take(qf.Count).ToList());
        Assert.Equal(decote, r.Trace.Skip(qf.Count).ToList());
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
    }

    [Fact]
    public void Revenu_negatif_et_arguments_nuls_rejetes()
    {
        var s = new SituationFoyer(SituationFamiliale.Celibataire);
        Assert.Throws<ArgumentOutOfRangeException>(() => ImpotBrut.Calculer(-1m, s, Params));
        Assert.Throws<ArgumentNullException>(() => ImpotBrut.Calculer(1m, null!, Params));
        Assert.Throws<ArgumentNullException>(() => ImpotBrut.Calculer(1m, s, null!));
    }
}
