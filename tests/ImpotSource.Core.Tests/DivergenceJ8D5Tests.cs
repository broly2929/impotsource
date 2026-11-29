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
public class DivergenceJ8D5Tests
{
    private static CasJ8.Cas Rejouer(string cas) => CasJ8.Rejouer(cas);

    /// <summary>
    /// D5 — CDHR (CGI art. 224 IV) : la part « impôt après décote − réductions − crédits » de B n'est pas plafonnée à 0. V71 : B = 126 − 6 000 + 128 000
    /// + 28 220 = 150 346 ; CDHR = 203 600 − 150 346 = 53 254 (lecture alternative de V71).
    /// </summary>
    [Fact]
    public void D5_B_de_la_CDHR_retient_la_part_impot_negative()
    {
        var c = Rejouer("V71");
        Assert.Equal((c.Champ("IMPCDHR"), c.Champ("CDHRNET")), (c.R.Cdhr.MontantB, c.R.Cdhr.Contribution));
    }
}
