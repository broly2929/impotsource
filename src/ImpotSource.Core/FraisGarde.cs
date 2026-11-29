using System;
using System.Collections.Generic;

namespace ImpotSource.Core;

/// <summary>Résultat du crédit d'impôt pour frais de garde des enfants de moins de 6 ans (CGI art. 200 quater B).</summary>
/// <param name="BaseRetenue">Somme des frais de chaque enfant limités à son plafond.</param>
/// <param name="Credit">Crédit arrondi à l'euro.</param>
public sealed record ResultatFraisGarde(decimal BaseRetenue, decimal Credit, IReadOnlyList<LigneTrace> Trace);

/// <summary>Crédit d'impôt pour frais de garde des enfants de moins de 6 ans (CGI art. 200 quater B). Fonction pure.</summary>
public static class FraisGarde
{
    /// <summary>
    /// Crédit = arrondi(50 % × Σ min(frais de l'enfant ; plafond)), plafond 3 500 € par enfant à charge exclusive (7GA à 7GC) et 1 750 € par enfant en
    /// résidence alternée (7GE à 7GG). Les montants saisis sont nets des aides. L'âge de l'enfant (moins de 6 ans) est déclaratif et n'est pas contrôlé.
    /// </summary>
    public static ResultatFraisGarde Calculer(ReductionsCreditsFoyer cases, ParametresReductionsCredits parametres)
    {
        ArgumentNullException.ThrowIfNull(cases);
        ArgumentNullException.ThrowIfNull(parametres);
        var plafondExclusif = parametres.GardePlafondEnfant;
        var plafondAlterne = parametres.GardePlafondResidenceAlternee;
        var retenu = Math.Min(cases.Case7GA, plafondExclusif.Valeur) + Math.Min(cases.Case7GB, plafondExclusif.Valeur) + Math.Min(cases.Case7GC, plafondExclusif.Valeur)
            + Math.Min(cases.Case7GE, plafondAlterne.Valeur) + Math.Min(cases.Case7GF, plafondAlterne.Valeur) + Math.Min(cases.Case7GG, plafondAlterne.Valeur);
        var trace = new List<LigneTrace>();
        var saisi = cases.Case7GA + cases.Case7GB + cases.Case7GC + cases.Case7GE + cases.Case7GF + cases.Case7GG;
        if (saisi == 0m)
        {
            return new ResultatFraisGarde(0m, 0m, trace);
        }

        trace.Add(new LigneTrace(
            "Garde des enfants — Frais retenus après plafond par enfant (" + Montants.Eur(plafondExclusif.Valeur) + " ; " + Montants.Eur(plafondAlterne.Valeur) + " en résidence alternée)", saisi, 0m, retenu,
            plafondExclusif.Source.Reference, CodesTrace.GardeBaseRetenue));
        var taux = parametres.GardeTaux;
        var brut = taux.Valeur * retenu;
        trace.Add(new LigneTrace("Garde des enfants — Crédit avant arrondi (" + Montants.Pct(taux.Valeur) + " des frais retenus)", retenu, taux.Valeur, brut, taux.Source.Reference, CodesTrace.GardeCreditBrut));
        var arrondi = Montants.ArrondirDispositif(brut, parametres.Arrondi, "Garde des enfants — ", CodesTrace.GardeArrondi);
        trace.Add(arrondi.Ligne);
        trace.Add(new LigneTrace("Garde des enfants — Crédit d'impôt", brut, 0m, arrondi.Montant, taux.Source.Reference, CodesTrace.GardeCredit));
        return new ResultatFraisGarde(retenu, arrondi.Montant, trace);
    }
}
