using System;
using System.Collections.Generic;

namespace ImpotSource.Core;

/// <summary>Déduction des versements sur un plan d'épargne retraite.</summary>
/// <param name="Total">Déduction totale du foyer.</param>
/// <param name="DeductionDeclarant1">Déduction du déclarant 1 ; null avec mutualisation (plafonds et cotisations additionnés).</param>
/// <param name="DeductionDeclarant2">Déduction du déclarant 2 ; null avec mutualisation.</param>
public sealed record ResultatEpargneRetraite(decimal Total, decimal? DeductionDeclarant1, decimal? DeductionDeclarant2, IReadOnlyList<LigneTrace> Trace);

/// <summary>Déduction des versements sur un plan d'épargne retraite (CGI art. 163 quatervicies). Fonction pure.</summary>
public static class EpargneRetraite
{
    private const string Reference =
        "CGI art. 163 quatervicies (LEGIARTI000053542827) ; brochure pratique IR 2026, BR-CHG p. 231-234 et BR-CALC p. 380";

    /// <summary>
    /// Sans mutualisation : par déclarant, min(cotisations ; plafond disponible), le plafond disponible étant le plafond de l'année et les
    /// reliquats des trois années précédentes. Avec mutualisation (6QR) : min(Σ cotisations ; Σ plafonds disponibles). L'excédent n'est ni
    /// déductible ni reportable. Ordre d'imputation de la trace : plafond de l'année, puis reliquats du plus ancien au plus récent.
    /// </summary>
    public static ResultatEpargneRetraite Calculer(VersementsPer declarant1, VersementsPer declarant2, bool mutualisation)
    {
        ArgumentNullException.ThrowIfNull(declarant1);
        ArgumentNullException.ThrowIfNull(declarant2);
        var trace = new List<LigneTrace>();
        if (!mutualisation)
        {
            var d1 = Imputer("PER déclarant 1", declarant1, trace);
            var d2 = Imputer("PER déclarant 2", declarant2, trace);
            return new ResultatEpargneRetraite(d1 + d2, d1, d2, trace);
        }

        var cotisations = declarant1.Cotisations + declarant2.Cotisations;
        var plafonds = Disponible(declarant1) + Disponible(declarant2);
        var deduction = Math.Min(cotisations, plafonds);
        trace.Add(new LigneTrace("PER mutualisé (6QR) — Cotisations des deux déclarants", cotisations, 0m, cotisations, Reference));
        trace.Add(new LigneTrace("PER mutualisé (6QR) — Plafonds disponibles des deux déclarants", plafonds, 0m, plafonds, Reference));
        trace.Add(new LigneTrace("PER mutualisé (6QR) — Déduction = min(cotisations ; plafonds)", cotisations, 0m, deduction, Reference));
        return new ResultatEpargneRetraite(deduction, null, null, trace);
    }

    private static decimal Disponible(VersementsPer v) => v.PlafondAnnee + v.NonUtilisesN3 + v.NonUtilisesN2 + v.NonUtilisesN1;

    private static decimal Imputer(string personne, VersementsPer v, List<LigneTrace> trace)
    {
        var prefixe = personne + " — ";
        trace.Add(new LigneTrace(prefixe + "Cotisations versées", v.Cotisations, 0m, v.Cotisations, Reference));
        var restant = v.Cotisations;
        var tranches = new (string Nom, decimal Montant)[]
        {
            ("plafond de l'année", v.PlafondAnnee), ("reliquat N-3", v.NonUtilisesN3), ("reliquat N-2", v.NonUtilisesN2), ("reliquat N-1", v.NonUtilisesN1),
        };
        foreach (var (nom, montant) in tranches)
        {
            var impute = Math.Min(restant, montant);
            restant -= impute;
            trace.Add(new LigneTrace($"{prefixe}Imputation sur le {nom}", montant, 0m, impute, Reference));
        }

        var deduction = v.Cotisations - restant;
        trace.Add(new LigneTrace(prefixe + "Déduction = min(cotisations ; plafond disponible)", Disponible(v), 0m, deduction, Reference));
        if (restant > 0m)
        {
            trace.Add(new LigneTrace(prefixe + "Cotisations non déductibles et non reportables", v.Cotisations, 0m, restant, Reference));
        }

        return deduction;
    }
}
