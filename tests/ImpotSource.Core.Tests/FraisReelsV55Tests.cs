using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Correctif V55 (D19) : des frais réels (1AK) ne remplacent la déduction forfaitaire que s'ils lui sont supérieurs.
/// Les cas V02, V03, V05, V06 et V07 sont rejoués avec leur saisie d'origine en 1AK. Comparaison avec le forfait après
/// minimum et plafond, par personne : NON_SOURCE (le simulateur officiel fait foi, aucune base textuelle trouvée).
/// </summary>
public class FraisReelsV55Tests
{
    private static readonly ParametresFoyer P = FabriqueParametres.Foyer(2025);

    private static decimal Rni(SituationFoyer s, decimal salaires, decimal fraisReels)
        => ImpotFoyer.Calculer(new Foyer(s, new RevenusPersonne(salaires, fraisReels), s.Situation == SituationFamiliale.Marie ? new RevenusPersonne() : null), P).RevenuImposable.RevenuImposable;

    [Fact]
    public void V02_1AK_inferieur_au_forfait_NON_SOURCE()
        => Assert.Equal(99_000m, Rni(new SituationFoyer(SituationFamiliale.Celibataire, enfantsResidenceAlternee: 1), 110_000m, 10_000m));

    [Fact]
    public void V03_1AK_inferieur_au_forfait_NON_SOURCE()
        => Assert.Equal(99_000m, Rni(new SituationFoyer(SituationFamiliale.Marie, enfantsResidenceAlternee: 1, invalidesResidenceAlternee: 1), 110_000m, 10_000m));

    [Fact]
    public void V05_1AK_inferieur_au_forfait_NON_SOURCE()
        => Assert.Equal(59_400m, Rni(new SituationFoyer(SituationFamiliale.Celibataire, caseL: true, conditionDeclarant: ConditionPersonnelle.Invalidite), 66_000m, 6_000m));

    [Fact]
    public void V06_1AK_inferieur_au_forfait_NON_SOURCE()
        => Assert.Equal(59_400m, Rni(new SituationFoyer(SituationFamiliale.Veuf, enfantsResidenceAlternee: 1), 66_000m, 6_000m));

    [Fact]
    public void V07_1AK_inferieur_au_forfait_NON_SOURCE()
        => Assert.Equal(39_600m, Rni(new SituationFoyer(SituationFamiliale.Veuf, caseL: true), 44_000m, 4_000m));

    [Fact]
    public void V57c_comparaison_par_personne_en_couple_NON_SOURCE()
    {
        // Déclarant 1 : forfait 5 000 conservé (1AK 4 000) ; déclarant 2 : frais réels 6 000 retenus (forfait 3 000).
        var s = new SituationFoyer(SituationFamiliale.Marie);
        var foyer = new Foyer(s, new RevenusPersonne(50_000m, 4_000m), new RevenusPersonne(30_000m, 6_000m));
        Assert.Equal(69_000m, ImpotFoyer.Calculer(foyer, P).RevenuImposable.RevenuImposable);
    }
}
