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
public class DivergenceJ8D6Tests
{
    private static CasJ8.Cas Rejouer(string cas) => CasJ8.Rejouer(cas);

    /// <summary>
    /// D6 — Prélèvements sociaux inférieurs à 61 € : affichés (NAPCRP) mais non mis en recouvrement ; seuil apprécié sur les seuls prélèvements sociaux,
    /// strictement inférieur à 61 € (D6a 60 : non ajoutés ; D6b 61 : ajoutés), indépendamment de l'impôt sur le revenu (A03 : IR 30 502, PS 15 ;
    /// D6c : PFU 26 et PS 37, chacun sous le seuil : rien à payer). Les acomptes 8HX restent imputés (D6d : 1 602 − 50 = 1 552) ; D6e : remboursement 1 398.
    /// </summary>
    [Theory]
    [InlineData("A03")]
    [InlineData("D6a")]
    [InlineData("D6c")]
    [InlineData("D6d")]
    [InlineData("D6e")]
    public void D6_prelevements_sociaux_sous_61_euros_non_mis_en_recouvrement(string cas)
    {
        var c = Rejouer(cas);
        Assert.Equal(c.Champ("NAPCRP"), c.R.PrelevementsSociaux.Total);
        Assert.Equal((c.Champ("IINET"), c.Champ("IREST")), (c.Pas.Regularisation.MontantRestantAPayerTotal, c.Pas.Regularisation.MontantRembourse));
    }
}
