using System;
using System.Collections.Generic;
using System.Globalization;

namespace ImpotSource.Core;

/// <summary>Résultat de la réduction d'impôt pour frais de scolarité (CGI art. 199 quater F).</summary>
/// <param name="Reduction">Réduction arrondie à l'euro.</param>
public sealed record ResultatFraisScolarite(decimal Reduction, IReadOnlyList<LigneTrace> Trace);

/// <summary>Réduction d'impôt pour frais de scolarité des enfants à charge (CGI art. 199 quater F). Fonction pure.</summary>
public static class FraisScolarite
{
    /// <summary>
    /// Réduction = arrondi(61 × 7EA + 153 × 7EC + 183 × 7EF + 0,5 × (61 × 7EB + 153 × 7ED + 183 × 7EG)) : collège, lycée, supérieur ; les enfants en résidence
    /// alternée comptent pour moitié (Sco : 473,50 arrondi à 474).
    /// </summary>
    public static ResultatFraisScolarite Calculer(ReductionsCreditsFoyer cases, ParametresReductionsCredits parametres)
    {
        ArgumentNullException.ThrowIfNull(cases);
        ArgumentNullException.ThrowIfNull(parametres);
        var trace = new List<LigneTrace>();
        if (cases.NombreScolarisesExclusifs + cases.NombreScolarisesAlternes == 0)
        {
            return new ResultatFraisScolarite(0m, trace);
        }

        var college = parametres.ScolariteCollege;
        var lycee = parametres.ScolariteLycee;
        var superieur = parametres.ScolariteSuperieur;
        var coefficient = parametres.ScolariteCoefficientResidenceAlternee;
        var exclusifs = college.Valeur * cases.Case7EA + lycee.Valeur * cases.Case7EC + superieur.Valeur * cases.Case7EF;
        var alternes = college.Valeur * cases.Case7EB + lycee.Valeur * cases.Case7ED + superieur.Valeur * cases.Case7EG;
        var brut = exclusifs + coefficient.Valeur * alternes;
        trace.Add(new LigneTrace(
            "Frais de scolarité — Réduction avant arrondi (" + Montants.Eur(college.Valeur) + " collège, " + Montants.Eur(lycee.Valeur) + " lycée, " + Montants.Eur(superieur.Valeur) + " supérieur ; coefficient " + coefficient.Valeur.ToString("0.##", CultureInfo.InvariantCulture) + " en résidence alternée)",
            exclusifs + alternes, coefficient.Valeur, brut, college.Source.Reference, CodesTrace.ScolariteBrut));
        var arrondi = Montants.ArrondirDispositif(brut, parametres.Arrondi, "Frais de scolarité — ", CodesTrace.ScolariteArrondi);
        trace.Add(arrondi.Ligne);
        trace.Add(new LigneTrace("Frais de scolarité — Réduction d'impôt", brut, 0m, arrondi.Montant, college.Source.Reference, CodesTrace.ScolariteReduction));
        return new ResultatFraisScolarite(arrondi.Montant, trace);
    }
}
