using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

/// <summary>Acomptes sur revenus fonciers (CGI art. 204 C, 204 G, 1663 C) : arrondi par ligne, trimestriel, seuil de versement.</summary>
public class AcomptesPasTests
{
    private static ParametresPas Pas => PasOutils.Params.Pas!;

    private static ParametresPrelevementsSociaux Ps => PasOutils.Params.Categories.PrelevementsSociaux;

    [Theory]
    [InlineData(7_000, 12.8, 75, 100, 175)]
    [InlineData(7_000, 2.4, 14, 100, 114)]
    [InlineData(7_035, 12.8, 75, 101, 176)]
    [InlineData(12_345, 14.5, 149, 177, 326)]
    [InlineData(7_010, 12.8, 75, 100, 175)]
    [InlineData(7_015, 12.8, 75, 101, 176)]
    [InlineData(7_000, 11.4, 67, 100, 167)]
    public void Acompte_mensuel_IR_et_PS_arrondis_chacun_a_l_euro(decimal assiette, decimal taux, decimal ir, decimal ps, decimal total)
    {
        var a = Acomptes.Calculer(assiette, taux, Pas, Ps);
        Assert.Equal(ir, a.IrMensuel);
        Assert.Equal(ps, a.PsMensuel);
        Assert.Equal(total, a.TotalMensuel);
        Assert.True(a.MensuelDu);
        Assert.Equal(total, a.MontantMensuelDu);
    }

    [Fact]
    public void Acompte_trimestriel_NON_SOURCE()
    {
        var a = Acomptes.Calculer(7_000m, 12.8m, Pas, Ps);
        Assert.Equal(224m, a.IrTrimestriel);
        Assert.Equal(301m, a.PsTrimestriel);
        Assert.Equal(525m, a.TotalTrimestriel);
        Assert.True(a.TrimestrielDu);
        Assert.Equal(525m, a.MontantTrimestrielDu);
    }

    [Fact]
    public void Arrondi_0_50_compte_pour_1_a_l_echeance_NON_SOURCE_trimestriel()
    {
        // 6 000 × 10,5 % / 4 = 157,5 -> 158 ; 6 000 × 17,2 % / 4 = 258 -> 258
        var a = Acomptes.Calculer(6_000m, 10.5m, Pas, Ps);
        Assert.Equal(158m, a.IrTrimestriel);
        Assert.Equal(258m, a.PsTrimestriel);
    }

    [Theory]
    [InlineData(210, 0, 3)]
    [InlineData(280, 0, 4)]
    [InlineData(336, 0, 5)]
    public void Seuil_de_5_euros_non_applique_comme_le_simulateur_V87(decimal assiette, decimal taux, decimal total)
    {
        var a = Acomptes.Calculer(assiette, taux, Pas, Ps);
        Assert.Equal(total, a.TotalMensuel);
        Assert.True(a.MensuelDu);
        Assert.Equal(total, a.MontantMensuelDu);
    }

    [Fact]
    public void Total_IR_et_PS_sans_seuil_V87()
    {
        var a = Acomptes.Calculer(240m, 15m, Pas, Ps);
        Assert.Equal(3m, a.IrMensuel);
        Assert.Equal(3m, a.PsMensuel);
        Assert.Equal(6m, a.MontantMensuelDu);
    }

    [Fact]
    public void Trimestriel_sans_seuil_NON_SOURCE()
    {
        var a = Acomptes.Calculer(300m, 0m, Pas, Ps);
        Assert.Equal(4m, a.MontantMensuelDu);
        Assert.Equal(13m, a.MontantTrimestrielDu);
    }

    [Fact]
    public void Assiette_nulle_aucun_acompte()
    {
        var a = Acomptes.Calculer(0m, 12.8m, Pas, Ps);
        Assert.Equal(0m, a.TotalMensuel);
        Assert.False(a.MensuelDu);
        Assert.Equal(0m, a.MontantMensuelDu);
    }

    [Fact]
    public void Entrees_invalides_rejetees()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Acomptes.Calculer(-1m, 10m, Pas, Ps));
        Assert.Throws<ArgumentOutOfRangeException>(() => Acomptes.Calculer(1_000m, -0.1m, Pas, Ps));
        Assert.Throws<ArgumentOutOfRangeException>(() => Acomptes.Calculer(1_000m, 100m, Pas, Ps));
        Assert.Throws<ArgumentNullException>(() => Acomptes.Calculer(1_000m, 10m, null!, Ps));
        Assert.Throws<ArgumentNullException>(() => Acomptes.Calculer(1_000m, 10m, Pas, null!));
    }

    [Fact]
    public void Trace_avec_codes_et_references()
    {
        var a = Acomptes.Calculer(7_000m, 12.8m, Pas, Ps);
        foreach (var code in new[]
                 {
                     CodesTrace.AcomptesAssiette, CodesTrace.AcomptesIrMensuel, CodesTrace.AcomptesPsMensuel, CodesTrace.AcomptesTotalMensuel,
                     CodesTrace.AcomptesIrTrimestriel, CodesTrace.AcomptesPsTrimestriel, CodesTrace.AcomptesTotalTrimestriel,
                 })
        {
            Assert.Single(a.Trace, l => l.Code == code);
        }

        Assert.Equal(175m, a.Trace.Single(l => l.Code == CodesTrace.AcomptesTotalMensuel).Montant);
        Assert.All(a.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
    }
}
