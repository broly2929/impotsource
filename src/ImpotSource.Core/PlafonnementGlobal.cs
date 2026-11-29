using System;
using System.Collections.Generic;

namespace ImpotSource.Core;

/// <summary>Résultat du plafonnement global des avantages fiscaux (CGI art. 200-0 A).</summary>
/// <param name="TotalAvantages">Crédit salarié à domicile + crédit de garde.</param>
/// <param name="Excedent">max(0 ; total − plafond), ajouté à l'impôt avant crédits.</param>
public sealed record ResultatPlafonnementGlobal(decimal TotalAvantages, decimal Excedent, IReadOnlyList<LigneTrace> Trace);

/// <summary>Plafonnement global des avantages fiscaux (CGI art. 200-0 A) pour les dispositifs J6 plafonnés. Fonction pure.</summary>
public static class PlafonnementGlobal
{
    /// <summary>
    /// Parmi les dispositifs J6, seuls le salarié à domicile et la garde des enfants sont plafonnés (dons, scolarité et cotisations syndicales exclus).
    /// L'excédent au-delà de 10 000 € est ajouté à l'impôt avant crédits (V63 : 4 250 €). Les crédits restent imputés en totalité.
    /// </summary>
    public static ResultatPlafonnementGlobal Calculer(decimal creditSalarieDomicile, decimal creditGarde, ParametresReductionsCredits parametres)
    {
        ArgumentNullException.ThrowIfNull(parametres);
        var total = creditSalarieDomicile + creditGarde;
        var plafond = parametres.PlafondAvantagesFiscaux;
        var excedent = Math.Max(0m, total - plafond.Valeur);
        var trace = new List<LigneTrace>();
        if (total > 0m)
        {
            trace.Add(new LigneTrace("Plafonnement global — Avantages plafonnés (salarié à domicile + garde)", total, 0m, total, plafond.Source.Reference, CodesTrace.PlafonnementAvantages));
            trace.Add(new LigneTrace("Plafonnement global — Plafond des avantages fiscaux", total, 0m, plafond.Valeur, plafond.Source.Reference, CodesTrace.PlafonnementPlafond));
            trace.Add(new LigneTrace(
                "Plafonnement global — Excédent ajouté à l'impôt", total, 0m, excedent, plafond.Source.Reference, CodesTrace.PlafonnementExcedent));
        }

        return new ResultatPlafonnementGlobal(total, excedent, trace);
    }
}
