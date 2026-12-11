using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Taux individualisés (CGI art. 204 M, 2 et 3 ; BOFiP BOI-IR-PAS-20-20-20-20250507 § 30, § 60, exemple 3 § 140) : les revenus des personnes à charge ou rattachées
/// (art. 196, 196 A bis, 196 B) sont des revenus communs retenus pour moitié. Cas V217 (défaut antérieur à J51 pour un mineur à charge) ; golden simulateur R02 (8,6 / 4,9).
/// </summary>
public class TauxIndividualiseRevenusCommunsTests
{
    private static readonly ParametresFoyer P = FabriqueParametres.Foyer(2025);

    [Fact]
    public void Mineur_a_charge_avec_salaire_1CJ_chez_un_couple_revenu_commun_pour_moitie()
    {
        var f = new Foyer(
            new SituationFoyer(SituationFamiliale.Marie, enfantsExclusifs: 1), new RevenusPersonne(40_000m), new RevenusPersonne(30_000m),
            personnesACharge: [new RevenusPersonne(8_000m)]);
        var i = ImpotFoyer.Calculer(f, P).PrelevementSource!.Individualises!;
        Assert.Equal(8.6m, i.TauxDeclarant1);
        Assert.Equal(4.9m, i.TauxDeclarant2);
    }

    [Fact]
    public void Enfant_rattache_J_meme_resultat_que_le_mineur_golden_R02()
    {
        var f = new Foyer(
            new SituationFoyer(SituationFamiliale.Marie, enfantsMajeursRattaches: 1), new RevenusPersonne(40_000m), new RevenusPersonne(30_000m),
            enfantsRattaches: [new EnfantRattache(SituationRattache.CelibataireSansEnfant, 2004, revenus: new RevenusPersonne(8_000m))]);
        var i = ImpotFoyer.Calculer(f, P).PrelevementSource!.Individualises!;
        Assert.Equal(8.6m, i.TauxDeclarant1);
        Assert.Equal(4.9m, i.TauxDeclarant2);
    }

    [Fact]
    public void La_designation_du_conjoint_faible_ignore_les_revenus_des_personnes_a_charge()
    {
        // Déclarant 1 : 36 000 net ; déclarant 2 : 27 000 net : le faible reste le déclarant 2 quel que soit le revenu de l'enfant (BOI-IR-PAS-20-20-20-20250507 § 30).
        var f = new Foyer(
            new SituationFoyer(SituationFamiliale.Marie, enfantsExclusifs: 1), new RevenusPersonne(40_000m), new RevenusPersonne(30_000m),
            personnesACharge: [new RevenusPersonne(60_000m)]);
        Assert.Equal(2, ImpotFoyer.Calculer(f, P).PrelevementSource!.Individualises!.ConjointRevenusFaibles);
    }
}
