using ImpotSource.Core;
using ImpotSource.Optimiseur;
using ImpotSource.Regles;

namespace ImpotSource.Optimiseur.Tests;

/// <summary>Foyers fictifs et paramètres communs aux tests de l'optimiseur (revenus 2025, avec PAS).</summary>
internal static class Outils
{
    internal static readonly ParametresFoyer Params = FabriqueParametres.Foyer(2025);

    /// <summary>Mêmes paramètres sans PAS (<c>Pas</c> est en lecture seule : reconstruction par le constructeur).</summary>
    internal static readonly ParametresFoyer ParamsSansPas = new(
        Params.Impot, Params.RevenuImposable, Params.Cehr, Params.Cdhr, Params.Categories, Params.ReductionsCredits, null);

    internal static SituationFoyer Seul => new(SituationFamiliale.Celibataire);

    internal static SituationFoyer Couple => new(SituationFamiliale.Marie);

    internal static Foyer Celibataire(
        decimal salaires, decimal? fraisReels = null, RevenusCapitaux? capitaux = null, PlusValuesMobilieres? plusValues = null, RevenusFonciers? fonciers = null,
        ChargesDeductibles? charges = null, ReductionsCreditsFoyer? reductions = null)
        => new(
            Seul, new RevenusPersonne(Salaires: salaires, FraisReels: fraisReels), charges: charges, capitaux: capitaux, plusValues: plusValues, fonciers: fonciers,
            reductionsCredits: reductions);

    internal static Foyer EnCouple(
        decimal salaires1, decimal salaires2, decimal? fraisReels1 = null, decimal? fraisReels2 = null, RevenusCapitaux? capitaux = null,
        RevenusFonciers? fonciers = null, ChargesDeductibles? charges = null)
        => new(
            Couple, new RevenusPersonne(Salaires: salaires1, FraisReels: fraisReels1), new RevenusPersonne(Salaires: salaires2, FraisReels: fraisReels2),
            charges: charges, capitaux: capitaux, fonciers: fonciers);

    internal static ResultatOptimisation Optimiser(Foyer foyer, AlternativesSaisies? alternatives = null, OptionsEffetMarginal? options = null)
        => Optimiseur.Optimiser(new EntreeOptimisation(foyer, alternatives ?? new AlternativesSaisies(), options), Params);

    internal static Variante Variante(ResultatOptimisation resultat, string identifiant) => resultat.Variantes.Single(v => v.Identifiant == identifiant);

    /// <summary>Trace attendue d'une variante : trace de l'impôt puis trace du PAS, telles que le moteur les produit.</summary>
    internal static IReadOnlyList<LigneTrace> TraceMoteur(ResultatImpotFoyer r) => r.Trace.Concat(r.PrelevementSource!.Trace).ToList();
}
