using System;
using System.Collections.Generic;

namespace ImpotSource.Core;

/// <summary>
/// Prélèvement à la source d'un foyer (jalon J7) : taux de foyer, taux individualisés (couples), acomptes sur revenus fonciers et régularisation.
/// </summary>
/// <param name="TauxFoyer">Taux de prélèvement du foyer (CGI art. 204 H).</param>
/// <param name="Individualises">Taux individualisés des conjoints (art. 204 M) ; null hors couple.</param>
/// <param name="Acomptes">Acomptes sur revenus fonciers, au taux du foyer.</param>
/// <param name="Regularisation">Solde de l'impôt sur le revenu après PAS et acomptes saisis.</param>
public sealed record ResultatPrelevementSource(
    ResultatTauxPas TauxFoyer, ResultatTauxIndividualise? Individualises, ResultatAcomptes Acomptes, ResultatRegularisation Regularisation, IReadOnlyList<LigneTrace> Trace);

/// <summary>Assemblage du prélèvement à la source d'un foyer. Fonction pure.</summary>
public static class PrelevementSource
{
    /// <summary>
    /// Taux de foyer, taux individualisés (couple), acomptes (assiette = revenus fonciers nets positifs, taux du foyer) et régularisation.
    /// </summary>
    /// <exception cref="ArgumentException">Paramètres du PAS absents.</exception>
    public static ResultatPrelevementSource Calculer(Foyer foyer, ResultatImpotFoyer resultatImpot, ParametresFoyer parametres)
    {
        ArgumentNullException.ThrowIfNull(foyer);
        ArgumentNullException.ThrowIfNull(resultatImpot);
        ArgumentNullException.ThrowIfNull(parametres);
        var pas = parametres.Pas ?? throw new ArgumentException("Les paramètres du prélèvement à la source (J7) sont absents des paramètres du foyer.", nameof(parametres));
        var taux = TauxPas.CalculerFoyer(resultatImpot, foyer, parametres);
        var individualises = foyer.Situation.Situation == SituationFamiliale.Marie ? TauxPas.CalculerIndividualise(resultatImpot, foyer, parametres) : null;
        var assiette = resultatImpot.RevenuImposable.Foncier?.BasePs ?? 0m;
        var acomptes = Acomptes.Calculer(assiette, taux.Taux, pas, parametres.Categories.PrelevementsSociaux, resultatImpot.RevenuImposable.PensionsAlimentairesPercuesNettes);
        var regularisation = RegularisationPas.Calculer(resultatImpot, foyer.PrelevementSource, parametres.ReductionsCredits.SeuilRecouvrement, parametres.Recouvrement?.SeuilRecouvrementSolde);

        var trace = new List<LigneTrace>(taux.Trace);
        if (individualises is not null)
        {
            trace.AddRange(individualises.Trace);
        }

        trace.AddRange(acomptes.Trace);
        trace.AddRange(regularisation.Trace);
        return new ResultatPrelevementSource(taux, individualises, acomptes, regularisation, trace);
    }
}
