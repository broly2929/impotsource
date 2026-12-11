using System;

namespace ImpotSource.Core;

/// <summary>
/// Paramètres du recouvrement du solde (jalon J52, passe 2b) : seuil de 12 € en deçà duquel le montant restant à payer n'est pas mis en recouvrement
/// (CGI art. 1657, 2 ; BOI-IR-LIQ-20-20-40 § 60). Complément au millésime publié, comme <see cref="ParametresRattachement"/>.
/// </summary>
public sealed record ParametresRecouvrement
{
    public ParametresRecouvrement(ParametreFiscal seuilRecouvrementSolde)
    {
        ArgumentNullException.ThrowIfNull(seuilRecouvrementSolde);
        SeuilRecouvrementSolde = ValidationParametres.StrictementPositif(seuilRecouvrementSolde, nameof(seuilRecouvrementSolde));
    }

    /// <summary>Total net à payer (impôt et prélèvements sociaux, après prélèvement à la source, acomptes, crédits et avance) strictement inférieur à ce seuil : non recouvré (12 €).</summary>
    public ParametreFiscal SeuilRecouvrementSolde { get; }
}
