using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Résultats du millésime des revenus 2024 exposés par le moteur (J52, passe 2b) : une grandeur propre à la CDHR n'est pas calculée pour une année où la contribution
/// n'existe pas (loi n° 2025-127, art. 10 IV A) ; le simulateur officiel des revenus 2024 n'affiche aucun champ de CDHR (golden AT01 : RFRCDHR absent).
/// </summary>
public class Millesime2024ResultatsTests
{
    private static Foyer Dividendes() => new(
        new SituationFoyer(SituationFamiliale.Celibataire), new RevenusPersonne(30_000m), capitaux: new RevenusCapitaux(Case2DC: 80_000m));

    [Fact]
    public void Revenu_de_reference_de_la_CDHR_nul_en_2024_ou_la_CDHR_est_sans_objet()
    {
        var parametres = FabriqueParametres.Foyer(2024);
        var r = ImpotFoyer.Calculer(Dividendes(), parametres);
        Assert.False(parametres.Cdhr.Applicable);
        Assert.Equal(0m, r.RevenuCdhr);
        Assert.True(r.RfrRetenu > 0m);
    }

    [Fact]
    public void Revenu_de_reference_de_la_CDHR_egal_au_RFR_en_2025_sans_abattement_des_dividendes_au_PFU()
    {
        var parametres = FabriqueParametres.Foyer(2025);
        var r = ImpotFoyer.Calculer(Dividendes(), parametres);
        Assert.True(parametres.Cdhr.Applicable);
        Assert.True(r.RevenuCdhr > 0m);
        Assert.Equal(r.RfrRetenu, r.RevenuCdhr);
    }
}
