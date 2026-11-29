using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>Constructions communes aux tests du prélèvement à la source (J7).</summary>
internal static class PasOutils
{
    internal static readonly ParametresFoyer Params = FabriqueParametres.Foyer(2025);

    internal static SituationFoyer Seul => new(SituationFamiliale.Celibataire);

    internal static SituationFoyer Couple => new(SituationFamiliale.Marie);

    internal static Foyer Celibataire(
        decimal salaires, RevenusCapitaux? capitaux = null, RevenusFonciers? fonciers = null, PrelevementSourceFoyer? pas = null,
        ReductionsCreditsFoyer? reductions = null, decimal? fraisReels = null)
        => new(Seul, new RevenusPersonne(Salaires: salaires, FraisReels: fraisReels), capitaux: capitaux, fonciers: fonciers, prelevementSource: pas, reductionsCredits: reductions);

    internal static Foyer EnCouple(decimal salaires1, decimal salaires2, RevenusFonciers? fonciers = null, PrelevementSourceFoyer? pas = null, int enfants = 0)
        => new(
            new SituationFoyer(SituationFamiliale.Marie, enfantsExclusifs: enfants), new RevenusPersonne(Salaires: salaires1), new RevenusPersonne(Salaires: salaires2),
            fonciers: fonciers, prelevementSource: pas);

    internal static ResultatImpotFoyer Impot(Foyer foyer) => ImpotFoyer.Calculer(foyer, Params);

    internal static ResultatTauxPas Taux(Foyer foyer) => TauxPas.CalculerFoyer(Impot(foyer), foyer, Params);

    internal static ResultatTauxIndividualise Individualise(Foyer foyer) => TauxPas.CalculerIndividualise(Impot(foyer), foyer, Params);
}
