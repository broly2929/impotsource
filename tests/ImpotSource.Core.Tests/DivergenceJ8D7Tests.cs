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
public class DivergenceJ8D7Tests
{
    private static CasJ8.Cas Rejouer(string cas) => CasJ8.Rejouer(cas);

    /// <summary>
    /// D7 — NAPTIR n'est pas le montant mis en recouvrement : c'est l'impôt net positif avant le seuil de 61 € (égal à IINETIR dans les 43 golden où il
    /// figure). V73b : NAPTIR 46, mais IINET 100 = 0 + 8EA 100 (impôt de 46 non recouvré) ; D7a : NAPTIR 46, IREST 50 (PAS remboursé en totalité). Le test
    /// vérifie le moteur seul contre les champs du simulateur : impôt net avant seuil (IINETIR = NAPTIR), impôt avant crédits (IAVIM, sous le seuil),
    /// montant mis en recouvrement nul, puis la régularisation (IINET, IREST, NAPTIRNET, PAS prélevé RASSALIR, avance 8EA AVRICIIR).
    /// </summary>
    [Theory]
    [InlineData("V73b")]
    [InlineData("D7a")]
    public void D7_NAPTIR_est_l_impot_net_avant_seuil_et_le_montant_mis_en_recouvrement_est_nul(string cas)
    {
        var c = Rejouer(cas);
        var seuil = CasJ8.Parametres.ReductionsCredits.SeuilRecouvrement.Valeur;

        // Impôt net avant seuil : NAPTIR = IINETIR, positif et sous le seuil de 61 €.
        Assert.Equal(c.Champ("IINETIR"), c.Champ("NAPTIR"));
        Assert.Equal(c.Champ("NAPTIR"), c.R.ImpotNet);
        Assert.InRange(c.R.ImpotNet, 0.01m, seuil - 0.01m);
        Assert.Equal(c.Champ("IAVIM"), c.R.ImpotAvantCredits);

        // Le moteur ne met rien en recouvrement.
        Assert.Equal(0m, c.R.MontantMisEnRecouvrement);

        // Régularisation du prélèvement à la source.
        var reg = c.Pas.Regularisation;
        Assert.Equal(c.Champ("AVRICIIR"), c.R.Avance8Ea);
        Assert.Equal(-c.Champ("RASSALIR"), reg.PasPreleve);
        Assert.Equal(c.Champ("NAPTIRNET"), reg.MontantAPayer);
        Assert.Equal((c.Champ("IINET"), c.Champ("IREST")), (reg.MontantRestantAPayerTotal, reg.MontantRembourse));
    }
}
