using System;
using System.Collections.Generic;
using System.Globalization;

namespace ImpotSource.Core;

/// <summary>Résultat de la déduction sur les salaires d'une personne.</summary>
/// <param name="Salaires">Salaires bruts saisis.</param>
/// <param name="FraisReels">Vrai si les frais réels, supérieurs au forfait, sont retenus à sa place.</param>
/// <param name="Deduction">Déduction retenue (forfait de 10 % borné, ou frais réels).</param>
/// <param name="SalairesNets">Salaires − déduction ; négatif si les frais réels dépassent les salaires.</param>
public sealed record ResultatDeductionSalaires(
    string Personne, decimal Salaires, bool FraisReels, decimal Deduction, decimal SalairesNets, IReadOnlyList<LigneTrace> Trace);

/// <summary>Déduction des salaires (CGI art. 83 3°) : forfait de 10 % avec minimum et plafond, ou frais réels. Fonction pure.</summary>
public static class DeductionSalaires
{
    private const string ReferenceChoix = "CGI art. 83 3° ; simulateur officiel V55 (consulté le 2026-11-28, non sourcé par un texte)";

    /// <summary>
    /// Forfait : d = arrondi(10 % × S) ; si d &lt; minimum, d = min(minimum ; S) ; si d &gt; plafond, d = plafond.
    /// Frais réels saisis : ils ne remplacent le forfait (après minimum et plafond) que s'ils lui sont supérieurs (V55, D19) ;
    /// retenus, ils ne sont pas plafonnés et peuvent dépasser les salaires (net négatif).
    /// </summary>
    public static ResultatDeductionSalaires Calculer(string personne, RevenusPersonne revenus, ParametresRevenuImposable parametres)
    {
        ArgumentNullException.ThrowIfNull(personne);
        ArgumentNullException.ThrowIfNull(revenus);
        ArgumentNullException.ThrowIfNull(parametres);
        var prefixe = personne + " — ";
        var salaires = revenus.Salaires;
        var taux = parametres.TauxDeductionSalaires;
        var trace = new List<LigneTrace> { new(prefixe + "Salaires bruts", salaires, 0m, salaires, taux.Source.Reference) };
        var brut = salaires * taux.Valeur;
        trace.Add(new LigneTrace(
            string.Create(CultureInfo.InvariantCulture, $"{prefixe}Déduction forfaitaire de {taux.Valeur * 100:0.##} %"),
            salaires, taux.Valeur, brut, taux.Source.Reference));
        var arrondi = RevenuImposable.Arrondir(brut, parametres);
        var deduction = arrondi.Montant;
        trace.Add(arrondi.Ligne with { Libelle = prefixe + arrondi.Ligne.Libelle });
        var minimum = parametres.MinimumDeductionSalaires;
        var plafond = parametres.PlafondDeductionSalaires;
        if (deduction < minimum.Valeur)
        {
            deduction = Math.Min(minimum.Valeur, salaires);
            trace.Add(new LigneTrace(
                prefixe + "Minimum de la déduction, limité au montant des salaires", minimum.Valeur, 0m, deduction, minimum.Source.Reference));
        }
        else if (deduction > plafond.Valeur)
        {
            deduction = plafond.Valeur;
            trace.Add(new LigneTrace(prefixe + "Plafond de la déduction", plafond.Valeur, 0m, deduction, plafond.Source.Reference));
        }

        var fraisReels = false;
        if (revenus.FraisReels is { } frais)
        {
            // V55 (D19) : les frais réels ne remplacent le forfait (après minimum et plafond) que s'ils lui sont supérieurs.
            fraisReels = frais > deduction;
            var libelle = fraisReels
                ? string.Create(CultureInfo.InvariantCulture, $"{prefixe}Frais réels ({frais:0} €) supérieurs à la déduction forfaitaire : frais réels retenus")
                : string.Create(CultureInfo.InvariantCulture, $"{prefixe}Frais réels ({frais:0} €) inférieurs à la déduction forfaitaire : déduction forfaitaire retenue");
            if (fraisReels)
            {
                deduction = frais;
            }

            trace.Add(new LigneTrace(libelle, salaires, 0m, deduction, ReferenceChoix));
        }

        var nets = salaires - deduction;
        trace.Add(new LigneTrace(prefixe + "Salaires nets (salaires − déduction)", salaires, 0m, nets, taux.Source.Reference));
        return new ResultatDeductionSalaires(personne, salaires, fraisReels, deduction, nets, trace);
    }
}
