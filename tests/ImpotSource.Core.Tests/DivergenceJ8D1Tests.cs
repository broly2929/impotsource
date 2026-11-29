using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Tests de capture des divergences D1 à D7 de la campagne J8 contre le simulateur officiel « Calcul de l'impôt 2026 sur les revenus 2025, modèle complet »
/// (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28). Chaque test rejoue des golden
/// <c>simulateur-j8-*.json</c> (foyers fictifs saisis en cases ; foyers discriminants D2a à D7a : <c>tools/simulateur/foyers/divergences.json</c>) et compare
/// la grandeur du moteur au champ affiché par le simulateur. Rouges tant que le correctif n'est pas fait.
/// </summary>
public class DivergenceJ8D1Tests
{
    private static CasJ8.Cas Rejouer(string cas) => CasJ8.Rejouer(cas);

    /// <summary>
    /// D1 — Montant restant à payer / remboursé : le simulateur fait la somme signée du solde de l'impôt sur le revenu (impôt dû − 8HV − 8IV − 8HW − 8IW,
    /// + 8EA) et des prélèvements sociaux restants (PS − 8HX − 8IX), puis IINET = max(0 ; somme), IREST = max(0 ; −somme). Le moteur ne compense pas.
    /// T04 : IR −1 269 − 1 200 = −2 469, PS 558 : remboursé 1 911 ; T27 : excédent d'acomptes de PS (1 548 − 1 700 = −152) remboursé avec l'IR.
    /// </summary>
    [Theory]
    [InlineData("T04")]
    [InlineData("T06")]
    [InlineData("T07")]
    [InlineData("T10")]
    [InlineData("T13")]
    [InlineData("T25")]
    [InlineData("T27")]
    [InlineData("A02")]
    [InlineData("A09")]
    [InlineData("A17")]
    [InlineData("A18")]
    public void D1_le_solde_compense_impot_sur_le_revenu_et_prelevements_sociaux(string cas)
    {
        var c = Rejouer(cas);
        Assert.Equal((c.Champ("IINET"), c.Champ("IREST")), (c.Pas.Regularisation.MontantRestantAPayerTotal, c.Pas.Regularisation.MontantRembourse));
    }
}
