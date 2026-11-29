using System;
using System.Collections.Generic;

namespace ImpotSource.Core;

/// <summary>Résultat de l'impôt brut : quotient familial, plafonnement puis décote.</summary>
/// <param name="ImpotAvantDecote">Impôt de fin de quotient familial, arrondi.</param>
/// <param name="ImpotApresDecote">Impôt après décote, arrondi (avant réductions et crédits).</param>
public sealed record ResultatImpotBrut(
    decimal RevenuImposable, ResultatQuotientFamilial QuotientFamilial, ResultatDecote Decote,
    decimal ImpotAvantDecote, decimal ImpotApresDecote, IReadOnlyList<LigneTrace> Trace);

/// <summary>Orchestration barème, quotient familial et plafonnement, décote. La CEHR et la CDHR sont des contributions distinctes (voir <see cref="Cehr"/>, <see cref="Cdhr"/>).</summary>
public static class ImpotBrut
{
    /// <summary>
    /// Barème, quotient familial et plafonnement (impôt arrondi), puis décote. La trace concatène celle du quotient familial
    /// puis celle de la décote. Les réductions et crédits d'impôt, l'abattement DOM et la CEHR ne sont pas inclus.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Revenu négatif.</exception>
    public static ResultatImpotBrut Calculer(decimal revenuImposable, SituationFoyer situation, ParametresImpot parametres)
    {
        ArgumentNullException.ThrowIfNull(situation);
        ArgumentNullException.ThrowIfNull(parametres);
        var qf = QuotientFamilial.Calculer(revenuImposable, situation, parametres.QuotientFamilial);
        var decote = Decote.Calculer(qf.ImpotBrut, situation, parametres.Decote);
        var trace = new List<LigneTrace>(qf.Trace);
        trace.AddRange(decote.Trace);
        return new ResultatImpotBrut(revenuImposable, qf, decote, qf.ImpotBrut, decote.ImpotApresDecote, trace);
    }

    /// <summary>
    /// Même calcul à partir de parts déjà déterminées (moitié des parts du foyer pour le taux individualisé du PAS, CGI art. 204 M) ;
    /// la décote suit la situation donnée (personne seule : forfait de la personne seule).
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Revenu négatif.</exception>
    public static ResultatImpotBrut CalculerPourParts(decimal revenuImposable, ResultatParts parts, SituationFoyer situationDecote, ParametresImpot parametres)
    {
        ArgumentNullException.ThrowIfNull(parts);
        ArgumentNullException.ThrowIfNull(situationDecote);
        ArgumentNullException.ThrowIfNull(parametres);
        var qf = QuotientFamilial.CalculerPourParts(revenuImposable, parts, parametres.QuotientFamilial);
        var decote = Decote.Calculer(qf.ImpotBrut, situationDecote, parametres.Decote);
        var trace = new List<LigneTrace>(qf.Trace);
        trace.AddRange(decote.Trace);
        return new ResultatImpotBrut(revenuImposable, qf, decote, qf.ImpotBrut, decote.ImpotApresDecote, trace);
    }

    /// <summary>
    /// Calcule le revenu imposable du foyer (abattements et déductions), puis l'impôt brut par la surcharge existante. La trace concatène
    /// celle du revenu imposable puis celle de l'impôt brut.
    /// </summary>
    public static ResultatImpotBrutFoyer Calculer(Foyer foyer, ParametresImpot parametres, ParametresRevenuImposable parametresRevenuImposable)
    {
        ArgumentNullException.ThrowIfNull(foyer);
        ArgumentNullException.ThrowIfNull(parametres);
        ArgumentNullException.ThrowIfNull(parametresRevenuImposable);
        var revenu = RevenuImposable.Calculer(foyer, parametresRevenuImposable);
        var impot = Calculer(revenu.RevenuImposable, foyer.Situation, parametres);
        var trace = new List<LigneTrace>(revenu.Trace);
        trace.AddRange(impot.Trace);
        return new ResultatImpotBrutFoyer(revenu, impot, trace);
    }
}

/// <summary>Résultat de l'impôt brut calculé depuis le foyer : revenu imposable puis impôt brut.</summary>
public sealed record ResultatImpotBrutFoyer(ResultatRevenuImposable RevenuImposable, ResultatImpotBrut Impot, IReadOnlyList<LigneTrace> Trace);
