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
public class DivergenceJ8D2Tests
{
    private static CasJ8.Cas Rejouer(string cas) => CasJ8.Rejouer(cas);

    /// <summary>
    /// D2 — Taux individualisé du conjoint aux revenus les plus élevés (CGI art. 204 M) : la déduction utilise les taux ARRONDIS (à la décimale) du conjoint
    /// faible et du foyer ; si les revenus propres des deux conjoints sont égaux, les deux taux individualisés sont égaux au taux du foyer (I5, T29, D2a, D2c,
    /// D2f). T02 : (5 274 − 4,2 % × 36 000) / 48 000 = 7,84 → 7,8 ; D2d, D2e départagent le taux du foyer arrondi (6,8 et 7,3) ; D2b (40 001 / 40 000) : 9,7.
    /// </summary>
    [Theory]
    [InlineData("T02")]
    [InlineData("T10")]
    [InlineData("A08")]
    [InlineData("V57c")]
    [InlineData("D2b")]
    [InlineData("D2d")]
    [InlineData("D2e")]
    [InlineData("D2f")]
    public void D2_taux_du_conjoint_fort_avec_les_taux_arrondis_et_egalite_des_revenus(string cas)
    {
        var c = Rejouer(cas);
        var i = c.Pas.Individualises!;
        Assert.Equal((c.Champ("RASTXDEC1"), c.Champ("RASTXDEC2")), (i.TauxDeclarant1, i.TauxDeclarant2));
    }
}
