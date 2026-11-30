using ImpotSource.Core;
using ImpotSource.Optimiseur;

namespace ImpotSource.Optimiseur.Tests;

/// <summary>
/// Foyer avec cases de location meublée (J15, D42) dans l'optimiseur : aucun levier LMNP n'est ajouté (D41), mais les variantes et les effets marginaux existants doivent
/// conserver les cases LMNP du foyer saisi (le résultat LMNP fait partie du revenu et du PAS de toutes les variantes). Foyer fictif.
/// </summary>
public class LocationMeubleeOptimiseurTests
{
    private static Foyer FoyerLmnp() => new(
        Outils.Seul, new RevenusPersonne(Salaires: 60_000m),
        reductionsCredits: new ReductionsCreditsFoyer(Case7UF: 500m),
        locationMeublee: new LocationMeubleeFoyer(
            new LocationMeubleePersonne(RecettesAutres: 12_000m, BeneficeReel: 3_000m), null, null, new DeficitsAnterieursLmnp(Case5GH: 1_000m)));

    [Fact]
    public void Un_foyer_LMNP_passe_dans_l_optimiseur_sans_erreur_et_sans_levier_LMNP()
    {
        var foyer = FoyerLmnp();
        var r = Outils.Optimiser(foyer, options: new OptionsEffetMarginal(2_000m));

        Assert.True(r.SituationSaisie.Calculable);
        Assert.All(r.Variantes, v => Assert.True(v.Calculable, v.Identifiant));
        Assert.DoesNotContain(r.Variantes, v => v.Identifiant.Contains("lmnp", StringComparison.OrdinalIgnoreCase) || v.Description.Contains("meubl", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(ImpotFoyer.Calculer(foyer, Outils.Params).ImpotNet, r.SituationSaisie.ImpotNet);
    }

    [Fact]
    public void Les_effets_marginaux_conservent_les_cases_LMNP_du_foyer_saisi()
    {
        var foyer = FoyerLmnp();
        var r = Outils.Optimiser(foyer, options: new OptionsEffetMarginal(2_000m));

        var points = r.EffetsMarginaux.SelectMany(e => e.Points).ToList();
        Assert.NotEmpty(points);
        Assert.All(points, p => Assert.Equal(foyer.LocationMeublee, p.Variante.Foyer!.LocationMeublee));
    }
}
