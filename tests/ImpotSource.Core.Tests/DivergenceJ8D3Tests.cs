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
public class DivergenceJ8D3Tests
{
    private static CasJ8.Cas Rejouer(string cas) => CasJ8.Rejouer(cas);

    /// <summary>
    /// D3 — A du taux de foyer (CGI art. 204 H I) : A est ramené à 0 si l'impôt du barème après décote (A lui-même) est inférieur à 61 €, quels que soient
    /// les réductions, le PFU et les crédits. B35 et V69 : réductions ramenant l'impôt à 0, A conservé (2 104, 619) ; D3b : A 62, impôt avant crédits 29 :
    /// taux 0,3 ; D3a : A 46 mais impôt avant crédits 148 (PFU) : A = 0 ; D3c : couple, taux individualisés calculés (12,5 / 5,2).
    /// </summary>
    [Theory]
    [InlineData("B35")]
    [InlineData("V69")]
    [InlineData("D3a")]
    [InlineData("D3b")]
    [InlineData("D3c")]
    public void D3_A_du_taux_de_foyer_nul_seulement_si_l_impot_apres_decote_est_sous_61(string cas)
    {
        var c = Rejouer(cas);
        Assert.Equal((c.Champ("IRTOTAL"), c.Champ("PASNUMF"), c.Champ("RASTXFOYER")), (c.Pas.TauxFoyer.ImpotA, c.Pas.TauxFoyer.NumerateurE, c.Pas.TauxFoyer.Taux));
        if (c.Pas.Individualises is { } i)
        {
            Assert.Equal((c.Champ("RASTXDEC1"), c.Champ("RASTXDEC2")), (i.TauxDeclarant1, i.TauxDeclarant2));
        }
    }
}
