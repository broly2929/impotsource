using System;
using ImpotSource.Core;

namespace ImpotSource.Presentation.Import.Avis;

/// <summary>
/// Paramètres du millésime dont l'adaptateur de l'avis d'impôt sur le revenu a besoin pour décider ce que le détail des revenus permet de proposer (J54, étape 2a ; D73 partie 2) : le forfait de 10 % (<see cref="DeductionSalaires"/>),
/// l'abattement du micro-BIC (taux et minimum), les montants du forfait de scolarité et le quotient familial (<see cref="Parts"/>). Aucune valeur n'est écrite ici : tout vient des fichiers du millésime (D58 : aucune règle fiscale dans la
/// présentation). Sans ces paramètres (<c>null</c>), l'adaptateur ne propose rien du détail des revenus.
/// </summary>
internal sealed record ParametresLectureAvis(
    ParametresRevenuImposable RevenuImposable, ParametresLmnp Lmnp, ParametresReductionsCredits ReductionsCredits, ParametresQuotientFamilial QuotientFamilial)
{
    /// <summary>Paramètres du foyer du millésime ; <paramref name="lmnp"/> : ceux de la location meublée (le module les tient séparément).</summary>
    internal static ParametresLectureAvis De(ParametresFoyer foyer, ParametresLmnp lmnp)
    {
        ArgumentNullException.ThrowIfNull(foyer);
        ArgumentNullException.ThrowIfNull(lmnp);
        return new ParametresLectureAvis(foyer.RevenuImposable, lmnp, foyer.ReductionsCredits, foyer.Impot.QuotientFamilial);
    }
}
