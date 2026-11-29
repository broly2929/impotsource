using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Test de capture de la divergence D8 de la campagne J8 contre le simulateur officiel « Calcul de l'impôt 2026 sur les revenus 2025, modèle complet »
/// (https://simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/index.htm, consulté le 2026-11-28). Le montant B de la CDHR (IMPCDHR) INCLUT l'excédent
/// du plafonnement global des avantages fiscaux (AVFISCOPTER). Preuves : D8a (dans le champ de la CDHR, excédent 250) et B33 (hors champ, excédent 1 :
/// IMPCDHR = B hors excédent + 1). Rouge tant que le moteur n'inclut pas l'excédent dans B.
/// </summary>
public class DivergenceJ8D8Tests
{
    /// <summary>D8a : R au-dessus du seuil, excédent du plafonnement de 250 compris dans B ; la CDHR, l'impôt avant crédits et le net en dépendent.</summary>
    [Fact]
    public void D8_excedent_du_plafonnement_global_inclus_dans_B_dans_le_champ_de_la_CDHR()
    {
        var c = CasJ8.Rejouer("D8a");
        Assert.Equal(250m, c.Champ("AVFISCOPTER"));
        Assert.Equal(c.Champ("AVFISCOPTER"), c.R.ExcedentPlafonnement);
        Assert.Equal(
            (c.Champ("IMPCDHR"), c.Champ("CDHRNET"), c.Champ("CDHRACI"), c.Champ("IAVIM"), c.Champ("IINETIR"), c.Champ("IINET")),
            (c.R.Cdhr.MontantB, c.R.Cdhr.Contribution, c.R.Cdhr.Contribution, c.R.ImpotAvantCredits, c.R.ImpotNet, c.Pas.Regularisation.MontantRestantAPayerTotal));
    }

    /// <summary>B33 : hors champ (R ≤ seuil), le moteur expose B ; IMPCDHR comprend l'excédent de 1.</summary>
    [Fact]
    public void D8_excedent_du_plafonnement_global_inclus_dans_B_hors_champ_de_la_CDHR()
    {
        var c = CasJ8.Rejouer("B33");
        Assert.False(c.R.Cdhr.Applicable);
        Assert.Equal(1m, c.R.ExcedentPlafonnement);
        Assert.Equal(c.Champ("IMPCDHR"), c.R.Cdhr.MontantB);
    }
}
