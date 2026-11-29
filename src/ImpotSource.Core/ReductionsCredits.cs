using System;
using System.Collections.Generic;

namespace ImpotSource.Core;

/// <summary>Résultat de l'assemblage des réductions et crédits d'impôt du jalon J6.</summary>
/// <param name="ReductionScolariteImputee">Réduction de scolarité imputée (imputée en premier, limitée à l'impôt après décote).</param>
/// <param name="ReductionDonsImputee">Réduction pour dons imputée (limitée à l'impôt restant).</param>
/// <param name="ReductionsImputees">Total des réductions imputées.</param>
/// <param name="ReductionsPerdues">Réductions non imputées faute d'impôt : perdues, non restituables.</param>
/// <param name="ImpotApresReductions">Impôt au barème après décote et réductions (jamais négatif).</param>
/// <param name="CreditSalarieDomicile">Crédit salarié à domicile (imputé en dernier, restituable).</param>
/// <param name="CreditGarde">Crédit de garde des enfants (restituable).</param>
/// <param name="CreditCotisationsSyndicales">Crédit de cotisations syndicales (restituable).</param>
/// <param name="TotalCredits">Somme des trois crédits.</param>
/// <param name="ExcedentPlafonnement">Excédent du plafonnement global, ajouté à l'impôt avant crédits.</param>
public sealed record ResultatReductionsCredits(
    ResultatDons Dons, ResultatFraisScolarite Scolarite, ResultatSalarieDomicile SalarieDomicile, ResultatFraisGarde Garde,
    ResultatCotisationsSyndicales Syndicats, ResultatPlafonnementGlobal Plafonnement,
    decimal ReductionScolariteImputee, decimal ReductionDonsImputee, decimal ReductionsImputees, decimal ReductionsPerdues, decimal ImpotApresReductions,
    decimal CreditSalarieDomicile, decimal CreditGarde, decimal CreditCotisationsSyndicales, decimal TotalCredits, decimal ExcedentPlafonnement,
    IReadOnlyList<LigneTrace> Trace);

/// <summary>Réductions et crédits d'impôt du jalon J6 : calcul par dispositif, limitation des réductions à l'impôt, plafonnement global. Fonction pure.</summary>
public static class ReductionsCredits
{
    private const string ReferenceImputation =
        "CGI art. 197 I-5 ; brochure pratique IR 2026, « Calcul de l'impôt » p. 381-382 "
        + "(https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/21-calcul_impot_369a382.pdf) ; D20";

    /// <summary>
    /// Calcule chaque dispositif (un arrondi par dispositif), impute les réductions (scolarité, puis dons) dans la limite de l'impôt après décote — l'excédent est
    /// perdu (V64) —, calcule les crédits (non limités par l'impôt, restituables) et l'excédent du plafonnement global (salarié à domicile + garde).
    /// La CDHR, le PFU et le crédit 2CK sont assemblés par <see cref="ImpotFoyer"/>.
    /// </summary>
    /// <param name="foyer">Foyer portant les cases J6.</param>
    /// <param name="revenu">Revenu imposable du foyer : assiette de la limite de 20 % des dons et frais réels retenus (cotisations syndicales).</param>
    /// <param name="impotApresDecote">Impôt au barème après décote, déjà arrondi.</param>
    public static ResultatReductionsCredits Calculer(Foyer foyer, ResultatRevenuImposable revenu, decimal impotApresDecote, ParametresReductionsCredits parametres)
    {
        ArgumentNullException.ThrowIfNull(foyer);
        ArgumentNullException.ThrowIfNull(revenu);
        ArgumentNullException.ThrowIfNull(parametres);
        if (impotApresDecote < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(impotApresDecote), impotApresDecote, "L'impôt après décote ne peut pas être négatif.");
        }

        var cases = foyer.ReductionsCredits;
        var scolarite = FraisScolarite.Calculer(cases, parametres);
        var dons = Dons.Calculer(cases, revenu.RevenuImposable, parametres);
        var salarie = SalarieDomicile.Calculer(foyer, parametres);
        var garde = FraisGarde.Calculer(cases, parametres);
        var syndicats = CotisationsSyndicales.Calculer(foyer, revenu.FraisReelsRetenusDeclarant1, revenu.FraisReelsRetenusDeclarant2, parametres);
        var plafonnement = PlafonnementGlobal.Calculer(salarie.Credit, garde.Credit, parametres);

        var scolariteImputee = Math.Min(scolarite.Reduction, impotApresDecote);
        var donsImputes = Math.Min(dons.Reduction, impotApresDecote - scolariteImputee);
        var imputees = scolariteImputee + donsImputes;
        var perdues = scolarite.Reduction + dons.Reduction - imputees;
        var credits = salarie.Credit + garde.Credit + syndicats.Credit;

        var trace = new List<LigneTrace>();
        trace.AddRange(scolarite.Trace);
        trace.AddRange(dons.Trace);
        trace.AddRange(salarie.Trace);
        trace.AddRange(garde.Trace);
        trace.AddRange(syndicats.Trace);
        trace.AddRange(plafonnement.Trace);
        if (imputees > 0m || perdues > 0m)
        {
            trace.Add(new LigneTrace(
                "Réductions d'impôt imputées (scolarité puis dons, limitées à l'impôt après décote)", impotApresDecote, 0m, imputees, ReferenceImputation, CodesTrace.ReductionsTotal));
        }

        if (perdues > 0m)
        {
            trace.Add(new LigneTrace("Réductions — Non imputées faute d'impôt, perdues", scolarite.Reduction + dons.Reduction, 0m, perdues,
                ReferenceImputation, CodesTrace.ReductionsPerdues));
        }

        if (credits > 0m)
        {
            trace.Add(new LigneTrace(
                "Crédits d'impôt J6 (salarié à domicile, garde, cotisations syndicales), restituables", credits, 0m, credits, ReferenceImputation, CodesTrace.CreditsTotal));
        }

        return new ResultatReductionsCredits(
            dons, scolarite, salarie, garde, syndicats, plafonnement, scolariteImputee, donsImputes, imputees, perdues, impotApresDecote - imputees,
            salarie.Credit, garde.Credit, syndicats.Credit, credits, plafonnement.Excedent, trace);
    }
}
