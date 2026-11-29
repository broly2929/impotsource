using System;

namespace ImpotSource.Core;

/// <summary>
/// Prélèvement à la source déjà payé et indicateur du taux nul (cases de la déclaration ; montants entiers en euros, positifs ou nuls).
/// Libellés lus dans le formulaire du simulateur officiel (fiche J7, § 6).
/// </summary>
/// <param name="Case8HV">8HV : retenue à la source sur les salaires et pensions du déclarant 1.</param>
/// <param name="Case8IV">8IV : retenue à la source du déclarant 2 (couple seulement).</param>
/// <param name="Case8HW">8HW : acomptes d'impôt sur le revenu du déclarant 1.</param>
/// <param name="Case8IW">8IW : acomptes d'impôt sur le revenu du déclarant 2 (couple seulement).</param>
/// <param name="Case8HX">8HX : acomptes de prélèvements sociaux du déclarant 1.</param>
/// <param name="Case8IX">8IX : acomptes de prélèvements sociaux du déclarant 2 (couple seulement).</param>
/// <param name="ImpotNulDeuxDernieresAnnees">Indicateur saisi : impôt sur le revenu nul les deux dernières années (condition de CGI art. 204 H II, non simulable : V85).</param>
public sealed record PrelevementSourceFoyer(
    decimal Case8HV = 0m, decimal Case8IV = 0m, decimal Case8HW = 0m, decimal Case8IW = 0m, decimal Case8HX = 0m, decimal Case8IX = 0m,
    bool ImpotNulDeuxDernieresAnnees = false)
{
    public decimal Case8HV { get; init => field = Montants.Entier(value, nameof(Case8HV)); } = Montants.Entier(Case8HV, nameof(Case8HV));

    public decimal Case8IV { get; init => field = Montants.Entier(value, nameof(Case8IV)); } = Montants.Entier(Case8IV, nameof(Case8IV));

    public decimal Case8HW { get; init => field = Montants.Entier(value, nameof(Case8HW)); } = Montants.Entier(Case8HW, nameof(Case8HW));

    public decimal Case8IW { get; init => field = Montants.Entier(value, nameof(Case8IW)); } = Montants.Entier(Case8IW, nameof(Case8IW));

    public decimal Case8HX { get; init => field = Montants.Entier(value, nameof(Case8HX)); } = Montants.Entier(Case8HX, nameof(Case8HX));

    public decimal Case8IX { get; init => field = Montants.Entier(value, nameof(Case8IX)); } = Montants.Entier(Case8IX, nameof(Case8IX));

    /// <summary>Contrôle de cohérence avec la situation du foyer ; appelé par <see cref="Foyer"/> (une copie <c>with</c> ne revalide que la case modifiée).</summary>
    internal PrelevementSourceFoyer Valider(SituationFoyer situation)
    {
        ArgumentNullException.ThrowIfNull(situation);
        if (situation.Situation != SituationFamiliale.Marie && (Case8IV > 0m || Case8IW > 0m || Case8IX > 0m))
        {
            throw new ArgumentException("Les cases 8IV, 8IW et 8IX (déclarant 2) sont réservées aux couples mariés ou pacsés.", nameof(situation));
        }

        return this;
    }
}
