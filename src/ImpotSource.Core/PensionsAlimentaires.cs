using System;
using System.Collections.Generic;
using System.Globalization;

namespace ImpotSource.Core;

public sealed record ResultatPensionsAlimentaires(decimal Total, IReadOnlyList<LigneTrace> Trace)
{
    /// <summary>Montant déduit pour chaque pension d'enfant majeur (6EL, 6EM) : min(versé ; plafond), dans l'ordre des pensions saisies ; hors autres pensions (6GU).</summary>
    public IReadOnlyList<decimal> DeductionsPensionsEnfantsMajeurs { get; init; } = Array.Empty<decimal>();
}

/// <summary>Pensions alimentaires déductibles (CGI art. 156 II 2°). Fonction pure.</summary>
public static class PensionsAlimentaires
{
    private const string ReferenceAutres =
        "CGI art. 156 II 2° (LEGIARTI000054373682) ; brochure pratique IR 2026, BR-CHG p. 227-228 (case 6GU : montant réel, sans plafond)";

    /// <summary>
    /// Enfant majeur : min(versé ; plafond), plafond × coefficient si l'enfant est marié ou chargé de famille. Autres pensions (6GU) : montant
    /// réel sans plafond. La majoration de 25 % (6GI, 6GJ, 6GP) est hors périmètre.
    /// </summary>
    public static ResultatPensionsAlimentaires Calculer(
        IReadOnlyList<PensionEnfantMajeur> pensionsEnfantsMajeurs, decimal autresPensionsAlimentaires, ParametresRevenuImposable parametres)
    {
        ArgumentNullException.ThrowIfNull(pensionsEnfantsMajeurs);
        ArgumentNullException.ThrowIfNull(parametres);
        var trace = new List<LigneTrace>();
        var total = 0m;
        var deductions = new List<decimal>();
        var plafondSimple = parametres.PlafondPensionEnfantMajeur;
        for (var i = 0; i < pensionsEnfantsMajeurs.Count; i++)
        {
            var pension = pensionsEnfantsMajeurs[i];
            var plafond = pension.PlafondDouble ? plafondSimple.Valeur * parametres.CoefficientPlafondEnfantMarieOuChargeDeFamille.Valeur : plafondSimple.Valeur;
            var deduction = Math.Min(pension.Montant, plafond);
            total += deduction;
            deductions.Add(deduction);
            trace.Add(new LigneTrace(
                string.Create(CultureInfo.InvariantCulture, $"Foyer — Pension à l'enfant majeur {i + 1}, plafonnée à {plafond:0.##} €{(pension.PlafondDouble ? " (plafond doublé)" : string.Empty)}"),
                pension.Montant, 0m, deduction,
                pension.PlafondDouble
                    ? plafondSimple.Source.Reference + " ; " + parametres.CoefficientPlafondEnfantMarieOuChargeDeFamille.Source.Reference
                    : plafondSimple.Source.Reference));
        }

        if (autresPensionsAlimentaires > 0m)
        {
            total += autresPensionsAlimentaires;
            trace.Add(new LigneTrace("Foyer — Autres pensions alimentaires (6GU)", autresPensionsAlimentaires, 0m, autresPensionsAlimentaires, ReferenceAutres));
        }

        return new ResultatPensionsAlimentaires(total, trace) { DeductionsPensionsEnfantsMajeurs = deductions.AsReadOnly() };
    }
}
