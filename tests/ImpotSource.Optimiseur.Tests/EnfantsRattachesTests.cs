using ImpotSource.Core;
using ImpotSource.Optimiseur;

namespace ImpotSource.Optimiseur.Tests;

/// <summary>Les variantes et les points d'effet marginal reconstruisent le foyer : les enfants rattachés (J51, D61) doivent y rester (parts, abattement, revenus).</summary>
public class EnfantsRattachesTests
{
    private static Foyer FoyerAvecRattaches() => new(
        new SituationFoyer(SituationFamiliale.Marie, enfantsMajeursRattaches: 1),
        new RevenusPersonne(Salaires: 40_000m), new RevenusPersonne(Salaires: 30_000m),
        enfantsRattaches:
        [
            new EnfantRattache(SituationRattache.CelibataireSansEnfant, 2004, revenus: new RevenusPersonne(Salaires: 8_000m)),
            new EnfantRattache(SituationRattache.MarieOuPacse, 2004, conjoint: new PersonneRattachee(2004), petitsEnfantsExclusifs: 1),
        ]);

    [Fact]
    public void Les_variantes_de_frais_reels_gardent_les_enfants_rattaches()
    {
        var saisi = FoyerAvecRattaches();
        var r = Outils.Optimiser(saisi, new AlternativesSaisies(FraisReelsDeclarant1: 6_000m));
        Assert.Equal(2, r.Variantes.Count);
        foreach (var v in r.Variantes)
        {
            Assert.True(v.Calculable, v.MessageRefus);
            Assert.Equal(saisi.EnfantsRattaches, v.Foyer!.EnfantsRattaches);
            Assert.Equal(1, v.Foyer.Situation.EnfantsMajeursRattaches);
        }
    }

    [Fact]
    public void La_variante_reconstruite_garde_les_parts_et_l_abattement_196_B_dans_sa_trace()
    {
        var r = Outils.Optimiser(FoyerAvecRattaches(), new AlternativesSaisies(FraisReelsDeclarant1: 6_000m));
        var reels = Outils.Variante(r, "FR1:reels");
        Assert.True(reels.Calculable, reels.MessageRefus);
        Assert.Contains(reels.Trace, l => l.Libelle.Contains("Abattement de rattachement", StringComparison.Ordinal));
        Assert.Contains(reels.Trace, l => l.Libelle == "Enfant majeur rattaché, rang 1");
    }

    [Fact]
    public void Les_points_d_effet_marginal_gardent_les_enfants_rattaches()
    {
        var saisi = FoyerAvecRattaches();
        var effet = Outils.Optimiser(saisi).EffetsMarginaux.Single(e => e.Levier == "DONS");
        Assert.NotEmpty(effet.Points);
        foreach (var p in effet.Points)
        {
            Assert.True(p.Variante.Calculable, p.Variante.MessageRefus);
            Assert.Equal(saisi.EnfantsRattaches, p.Variante.Foyer!.EnfantsRattaches);
        }
    }

    private static Foyer FoyerAvecPensionPercue() => new(
        new SituationFoyer(SituationFamiliale.Celibataire), new RevenusPersonne(Salaires: 30_000m, PensionsAlimentairesPercues: 6_855m));

    [Fact]
    public void Les_variantes_de_frais_reels_gardent_la_pension_alimentaire_percue()
    {
        var r = Outils.Optimiser(FoyerAvecPensionPercue(), new AlternativesSaisies(FraisReelsDeclarant1: 6_000m));
        Assert.Equal(2, r.Variantes.Count);
        Assert.All(r.Variantes, v =>
        {
            Assert.True(v.Calculable, v.MessageRefus);
            Assert.Equal(6_855m, v.Foyer!.Declarant1.PensionsAlimentairesPercues);
        });
    }

    [Fact]
    public void Les_points_d_effet_marginal_gardent_la_pension_alimentaire_percue()
    {
        var effet = Outils.Optimiser(FoyerAvecPensionPercue()).EffetsMarginaux.Single(e => e.Levier == "DONS");
        Assert.NotEmpty(effet.Points);
        Assert.All(effet.Points, p => Assert.Equal(6_855m, p.Variante.Foyer!.Declarant1.PensionsAlimentairesPercues));
    }
}
