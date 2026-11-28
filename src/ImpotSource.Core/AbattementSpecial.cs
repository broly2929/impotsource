using System;
using System.Collections.Generic;
using System.Globalization;

namespace ImpotSource.Core;

public sealed record ResultatAbattementSpecial(decimal Abattement, IReadOnlyList<LigneTrace> Trace);

/// <summary>Abattement spécial des personnes âgées de plus de 65 ans ou invalides (CGI art. 157 bis). Fonction pure.</summary>
public static class AbattementSpecial
{
    /// <summary>
    /// Montant selon le revenu net global (seuils inclus), multiplié par le nombre de déclarants éligibles (doublement si les deux membres
    /// d'un couple remplissent la condition), limité au revenu net global.
    /// </summary>
    /// <param name="revenuNetGlobal">Revenu brut global − charges déductibles (seuil lu APRÈS les charges).</param>
    /// <param name="declarantsEligibles">Nombre de déclarants de plus de 65 ans ou invalides : 0, 1 ou 2.</param>
    public static ResultatAbattementSpecial Calculer(decimal revenuNetGlobal, int declarantsEligibles, ParametresRevenuImposable parametres)
    {
        ArgumentNullException.ThrowIfNull(parametres);
        if (revenuNetGlobal < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(revenuNetGlobal), revenuNetGlobal, "Le revenu net global ne peut pas être négatif.");
        }

        if (declarantsEligibles is < 0 or > 2)
        {
            throw new ArgumentOutOfRangeException(nameof(declarantsEligibles), declarantsEligibles, "Le nombre de déclarants éligibles est compris entre 0 et 2.");
        }

        var reference = parametres.AbattementSpecialMontant1.Source.Reference;
        var trace = new List<LigneTrace>
        {
            new("Foyer — Revenu net global (assiette de l'abattement spécial)", revenuNetGlobal, 0m, revenuNetGlobal, reference),
        };
        if (declarantsEligibles == 0)
        {
            trace.Add(new LigneTrace("Foyer — Abattement spécial : aucun déclarant de plus de 65 ans ou invalide", 0m, 0m, 0m, reference));
            return new ResultatAbattementSpecial(0m, trace);
        }

        ParametreFiscal? montant = null;
        if (revenuNetGlobal <= parametres.AbattementSpecialSeuil1.Valeur)
        {
            montant = parametres.AbattementSpecialMontant1;
        }
        else if (revenuNetGlobal <= parametres.AbattementSpecialSeuil2.Valeur)
        {
            montant = parametres.AbattementSpecialMontant2;
        }

        if (montant is null)
        {
            trace.Add(new LigneTrace(
                "Foyer — Abattement spécial : revenu net global au-dessus du seuil 2", parametres.AbattementSpecialSeuil2.Valeur, 0m, 0m,
                parametres.AbattementSpecialSeuil2.Source.Reference));
            return new ResultatAbattementSpecial(0m, trace);
        }

        trace.Add(new LigneTrace("Foyer — Abattement spécial par déclarant éligible", revenuNetGlobal, 0m, montant.Valeur, montant.Source.Reference));
        var total = montant.Valeur * declarantsEligibles;
        trace.Add(new LigneTrace(
            declarantsEligibles == 2
                ? string.Create(CultureInfo.InvariantCulture, $"Foyer — Abattement spécial doublé ({declarantsEligibles} déclarants éligibles)")
                : string.Create(CultureInfo.InvariantCulture, $"Foyer — Abattement spécial ({declarantsEligibles} déclarant éligible)"),
            montant.Valeur, 0m, total, montant.Source.Reference));
        var abattement = Math.Min(total, revenuNetGlobal);
        if (abattement < total)
        {
            trace.Add(new LigneTrace("Foyer — Abattement spécial ramené au revenu net global", revenuNetGlobal, 0m, abattement, reference));
        }

        return new ResultatAbattementSpecial(abattement, trace);
    }
}
