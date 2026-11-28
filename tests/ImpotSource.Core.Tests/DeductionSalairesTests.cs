using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

public class DeductionSalairesTests
{
    private static readonly ParametresRevenuImposable Params = ParametresJ4Tests.Parametres();

    private static ResultatDeductionSalaires Calc(decimal salaires, decimal? fraisReels = null)
        => DeductionSalaires.Calculer("Déclarant 1", new RevenusPersonne(salaires, fraisReels), Params);

    // Valeurs CALCULÉES depuis les paramètres sourcés de la fiche J4 (CGI art. 83 3°) : aucun exemple officiel chiffré.
    [Theory]
    [InlineData(3_000, 509, 2_491)]      // 10 % = 300 < 509 : minimum 509
    [InlineData(400, 400, 0)]            // minimum limité au montant brut des salaires
    [InlineData(5_090, 509, 4_581)]      // 10 % = 509 exactement
    [InlineData(20_000, 2_000, 18_000)]  // 10 % simple
    [InlineData(145_550, 14_555, 130_995)] // 10 % = plafond exactement
    [InlineData(200_000, 14_555, 185_445)] // plafond 14 555
    [InlineData(111_111, 11_111, 100_000)] // 11 111,10 arrondi à 11 111 (D16)
    [InlineData(5_105, 511, 4_594)]      // 510,50 compté pour 511 (art. 193)
    [InlineData(5_104, 510, 4_594)]      // 510,40 arrondi à 510
    [InlineData(0, 0, 0)]
    public void Deduction_forfaitaire_NON_SOURCE(int salaires, int deduction, int nets)
    {
        var r = Calc(salaires);
        Assert.False(r.FraisReels);
        Assert.Equal(deduction, r.Deduction);
        Assert.Equal(nets, r.SalairesNets);
        Assert.Equal(salaires, r.Salaires);
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
        Assert.StartsWith("Déclarant 1 — ", r.Trace[0].Libelle, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(20_000, 3_000, 17_000)]   // frais réels remplacent le forfait (2 000)
    [InlineData(20_000, 30_000, -10_000)] // frais réels supérieurs au salaire : net négatif
    [InlineData(200_000, 50_000, 150_000)] // pas de plafond de 14 555 sur les frais réels
    [InlineData(20_000, 2_001, 17_999)]   // juste au-dessus du forfait (2 000) : frais réels
    [InlineData(3_000, 510, 2_490)]       // juste au-dessus du minimum (509) : frais réels
    [InlineData(200_000, 14_556, 185_444)] // juste au-dessus du plafond (14 555) : frais réels
    [InlineData(200_000, 15_000, 185_000)] // V57 (b)
    public void Frais_reels_superieurs_au_forfait_remplacent_le_forfait_NON_SOURCE(int salaires, int frais, int nets)
    {
        var r = Calc(salaires, frais);
        Assert.True(r.FraisReels);
        Assert.Equal(frais, r.Deduction);
        Assert.Equal(nets, r.SalairesNets);
    }

    [Theory]
    [InlineData(50_000, 4_000, 5_000, 45_000)]  // V55 : forfait 5 000 conservé
    [InlineData(20_000, 0, 2_000, 18_000)]      // 1AK à 0 : forfait conservé (D19, corrige D17 A3)
    [InlineData(20_000, 2_000, 2_000, 18_000)]  // égalité : même montant
    [InlineData(3_000, 509, 509, 2_491)]        // égalité avec le minimum
    [InlineData(3_000, 400, 509, 2_491)]        // comparaison avec le forfait après minimum (NON SOURCÉ)
    [InlineData(200_000, 14_000, 14_555, 185_445)] // comparaison avec le forfait après plafond (NON SOURCÉ)
    public void Frais_reels_inferieurs_ou_egaux_au_forfait_conservent_le_forfait_NON_SOURCE(int salaires, int frais, int deduction, int nets)
    {
        var r = Calc(salaires, frais);
        Assert.False(r.FraisReels);
        Assert.Equal(deduction, r.Deduction);
        Assert.Equal(nets, r.SalairesNets);
        Assert.Contains(r.Trace, l => l.Libelle.Contains("inférieurs à la déduction forfaitaire : déduction forfaitaire retenue", StringComparison.Ordinal)
            && l.Montant == deduction && l.Reference.Contains("simulateur officiel V55", StringComparison.Ordinal)
            && l.Reference.Contains("83 3°", StringComparison.Ordinal));
    }

    [Fact]
    public void Trace_frais_reels_superieurs_explique_le_choix_NON_SOURCE()
    {
        var r = Calc(50_000, 8_000);
        Assert.True(r.FraisReels);
        Assert.Contains(r.Trace, l => l.Libelle.Contains("supérieurs à la déduction forfaitaire : frais réels retenus", StringComparison.Ordinal)
            && l.Montant == 8_000m && l.Reference.Contains("simulateur officiel V55", StringComparison.Ordinal));
    }

    [Fact]
    public void Trace_forfait_cite_minimum_et_plafond_NON_SOURCE()
    {
        var minimum = Calc(3_000).Trace;
        Assert.Contains(minimum, l => l.Reference.Contains("test minimum", StringComparison.Ordinal) && l.Montant == 509m);
        var plafond = Calc(200_000).Trace;
        Assert.Contains(plafond, l => l.Reference.Contains("test plafond", StringComparison.Ordinal) && l.Montant == 14_555m);
    }

    [Fact]
    public void Arguments_nuls_rejetes()
    {
        Assert.Throws<ArgumentNullException>(() => DeductionSalaires.Calculer("x", null!, Params));
        Assert.Throws<ArgumentNullException>(() => DeductionSalaires.Calculer("x", new RevenusPersonne(), null!));
    }

    [Fact]
    public void Plafond_14555_atteint_a_145560_NON_SOURCE()
    {
        var r = Calc(145_560m); // 10 % = 14 556 plafonné à 14 555
        Assert.Equal(14_555m, r.Deduction);
        Assert.Equal(131_005m, r.SalairesNets);
    }
}
