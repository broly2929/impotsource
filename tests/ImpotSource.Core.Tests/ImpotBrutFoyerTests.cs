using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>Surcharge de <see cref="ImpotBrut"/> depuis le foyer : revenu imposable puis impôt brut, trace concaténée.</summary>
public class ImpotBrutFoyerTests
{
    private static readonly ParametresImpot Impot = FabriqueParametres.Impot(2025);
    private static readonly ParametresRevenuImposable Revenu = FabriqueParametres.RevenuImposable(2025);

    [Fact]
    public void Foyer_equivaut_au_revenu_imposable_calcule_puis_surcharge_existante()
    {
        var situation = new SituationFoyer(SituationFamiliale.Marie, enfantsExclusifs: 1);
        var foyer = new Foyer(situation, new RevenusPersonne(60_000m), new RevenusPersonne(Pensions: 10_000m), new[] { new RevenusPersonne(3_000m) });

        var attenduRevenu = RevenuImposable.Calculer(foyer, Revenu);
        var attenduImpot = ImpotBrut.Calculer(attenduRevenu.RevenuImposable, situation, Impot);
        var r = ImpotBrut.Calculer(foyer, Impot, Revenu);

        Assert.Equal(attenduRevenu.RevenuImposable, r.RevenuImposable.RevenuImposable);
        Assert.Equal(attenduRevenu.RevenuImposable, r.Impot.RevenuImposable);
        Assert.Equal(attenduImpot.ImpotAvantDecote, r.Impot.ImpotAvantDecote);
        Assert.Equal(attenduImpot.ImpotApresDecote, r.Impot.ImpotApresDecote);
        Assert.True(r.Impot.ImpotApresDecote > 0m);
    }

    [Fact]
    public void Trace_concatenee_revenu_imposable_puis_impot()
    {
        var foyer = new Foyer(new SituationFoyer(SituationFamiliale.Celibataire), new RevenusPersonne(30_000m));
        var r = ImpotBrut.Calculer(foyer, Impot, Revenu);
        Assert.Equal(r.RevenuImposable.Trace.Count + r.Impot.Trace.Count, r.Trace.Count);
        Assert.Equal(r.RevenuImposable.Trace[0], r.Trace[0]);
        Assert.Equal(r.Impot.Trace[0], r.Trace[r.RevenuImposable.Trace.Count]);
        Assert.Equal(r.Impot.Trace[^1], r.Trace[^1]);
    }

    [Fact]
    public void Signature_existante_inchangee()
    {
        var r = ImpotBrut.Calculer(30_000m, new SituationFoyer(SituationFamiliale.Celibataire), Impot);
        Assert.Equal(30_000m, r.RevenuImposable);
    }

    [Fact]
    public void Arguments_nuls_rejetes()
    {
        var foyer = new Foyer(new SituationFoyer(SituationFamiliale.Celibataire), new RevenusPersonne());
        Assert.Throws<ArgumentNullException>(() => ImpotBrut.Calculer(null!, Impot, Revenu));
        Assert.Throws<ArgumentNullException>(() => ImpotBrut.Calculer(foyer, null!, Revenu));
        Assert.Throws<ArgumentNullException>(() => ImpotBrut.Calculer(foyer, Impot, null!));
    }
}
