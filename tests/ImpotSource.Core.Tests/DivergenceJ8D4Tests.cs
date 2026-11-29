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
public class DivergenceJ8D4Tests
{
    private static CasJ8.Cas Rejouer(string cas) => CasJ8.Rejouer(cas);

    /// <summary>
    /// D4 — Dons (CGI art. 200) : un arrondi à l'euro par taux, arrondi(75 % × base 75) + arrondi(66 % × base 66 retenue) ; V68 (7UD 1, 7UF 1) :
    /// 1 + 1 = 2 (RREPA 1, RDONS 1, ITRED 2), et non arrondi(1,41) = 1.
    /// </summary>
    [Fact]
    public void D4_reduction_pour_dons_arrondie_par_taux()
    {
        var c = Rejouer("V68");
        Assert.Equal(2m, c.Champ("ITRED"));
        Assert.Equal(c.Champ("ITRED"), c.R.ReductionsCredits.Dons.Reduction);
        Assert.Equal(c.Champ("IINETIR"), c.R.ImpotNet);
    }
}
