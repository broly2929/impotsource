using System;
using System.Collections.Generic;

namespace ImpotSource.Core;

/// <summary>Impôt d'un foyer avant réductions d'impôt (J6) : barème, PFU, CEHR, CDHR, crédit 2CK, revenu fiscal de référence, prélèvements sociaux.</summary>
public sealed record ResultatImpotFoyer(
    ResultatRevenuImposable RevenuImposable, ResultatImpotBrut Impot, ResultatPfu Pfu, ResultatRfr Rfr, decimal RfrRetenu,
    ResultatCehr Cehr, decimal RevenuCdhr, ResultatCdhr Cdhr, ResultatPrelevementsSociaux PrelevementsSociaux,
    decimal ImpotAvantCredits, decimal Credit2Ck, decimal ImpotNet, IReadOnlyList<LigneTrace> Trace);

/// <summary>Calcul global de l'impôt d'un foyer. Fonction pure.</summary>
public static class ImpotFoyer
{
    private const string ReferenceTotal =
        "CGI art. 197, 200 A, 223 sexies, 224 ; brochure pratique IR 2026, fiche de calcul « Calcul de l'impôt » p. 379-382 "
        + "(https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/21-calcul_impot_369a382.pdf)";

    /// <summary>
    /// Calcule le revenu imposable, l'impôt au barème (quotient familial, plafonnement, décote), le PFU (arrondi à l'euro, sans décote), le revenu
    /// fiscal de référence, la CEHR, la CDHR, l'impôt avant crédits, le crédit 2CK (imputable et restituable : l'impôt net peut être négatif) et les
    /// prélèvements sociaux. Le revenu fiscal de référence peut être fourni (<paramref name="rfr"/>) : il remplace alors le calcul pour la CEHR et la CDHR.
    /// CDHR : R = RFR − abattement de 40 % (art. 224 II 1°) ; B = impôt après décote + PFU + CEHR (droit commun, arrondie) + majorations, avant 2CK ;
    /// une personne à charge (enfant à charge exclusive ou en résidence alternée) = 1 500 €.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Revenu fiscal de référence fourni négatif.</exception>
    public static ResultatImpotFoyer Calculer(Foyer foyer, ParametresFoyer parametres, decimal? rfr = null, LissageCehr? lissage = null)
    {
        ArgumentNullException.ThrowIfNull(foyer);
        ArgumentNullException.ThrowIfNull(parametres);
        if (rfr < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(rfr), rfr, "Le revenu fiscal de référence ne peut pas être négatif.");
        }

        var categories = parametres.Categories;
        var revenu = RevenuImposable.Calculer(foyer, parametres.RevenuImposable, categories);
        var rcm = revenu.Rcm!;
        var plusValues = revenu.PlusValues!;
        var impot = ImpotBrut.Calculer(revenu.RevenuImposable, foyer.Situation, parametres.Impot);
        var pfu = Pfu.Calculer(rcm, plusValues, categories);
        var rfrCalcule = Rfr.Calculer(revenu.RevenuImposable, rcm, plusValues, revenu.DeductionPer, categories);
        var rfrRetenu = rfr ?? rfrCalcule.Valeur;
        var ps = PrelevementsSociaux.Calculer(rcm.BasePs, plusValues.BasePs, revenu.Foncier!.BasePs, categories.PrelevementsSociaux);

        var cehr = Cehr.Calculer(rfrRetenu, foyer.Situation, parametres.Cehr, lissage);
        var commune = foyer.Situation.Situation == SituationFamiliale.Marie;
        var abattementDividendes = Montants.Euro(categories.Rfr.CoefficientReintegrationAbattements.Valeur * rcm.Abattement);
        var revenuCdhr = Math.Max(0m, rfrRetenu - abattementDividendes);
        var cehrRetraitee = Bareme.ArrondirImpot(cehr.ContributionDroitCommun, parametres.Cehr.Arrondi).Montant;
        var cdhr = Cdhr.Calculer(
            new EntreeCdhr(
                revenuCdhr, commune, foyer.Situation.EnfantsExclusifs + foyer.Situation.EnfantsResidenceAlternee,
                impot.ImpotApresDecote, cehrRetraitee, 0m, pfu.Montant),
            parametres.Cdhr);

        var avantCredits = impot.ImpotApresDecote + pfu.Montant + cehr.Contribution + cdhr.Contribution;
        var credit = foyer.Capitaux.Case2CK;
        var net = avantCredits - credit;

        var trace = new List<LigneTrace>(revenu.Trace);
        trace.AddRange(impot.Trace);
        trace.AddRange(pfu.Trace);
        trace.AddRange(rfrCalcule.Trace);
        if (rfr is not null)
        {
            trace.Add(new LigneTrace("RFR — Revenu fiscal de référence fourni, retenu pour la CEHR et la CDHR", rfrCalcule.Valeur, 0m, rfrRetenu, categories.Rfr.CoefficientReintegrationAbattements.Source.Reference));
        }

        trace.AddRange(Montants.Prefixer(cehr.Trace, "CEHR — "));
        if (abattementDividendes > 0m)
        {
            trace.Add(new LigneTrace(
                "CDHR — Revenu R = RFR − abattement de 40 % sur les dividendes (art. 224 II 1°)", rfrRetenu, 0m, revenuCdhr, parametres.Cdhr.SeuilPersonneSeule.Source.Reference));
        }

        trace.AddRange(Montants.Prefixer(cdhr.Trace, "CDHR — "));
        trace.AddRange(ps.Trace);
        trace.Add(new LigneTrace(
            "Foyer — Impôt avant crédits (barème après décote + PFU + CEHR + CDHR)", impot.ImpotApresDecote, 0m, avantCredits, ReferenceTotal));
        if (credit > 0m)
        {
            trace.Add(new LigneTrace(
                "Foyer — Crédit d'impôt 2CK (prélèvement forfaitaire non libératoire déjà acquitté, imputable et restituable)", credit, 0m, credit,
                categories.Rcm.TauxPfu.Source.Reference));
        }

        trace.Add(new LigneTrace("Foyer — Impôt net (négatif = restitution)", avantCredits, 0m, net, ReferenceTotal));
        return new ResultatImpotFoyer(revenu, impot, pfu, rfrCalcule, rfrRetenu, cehr, revenuCdhr, cdhr, ps, avantCredits, credit, net, trace);
    }
}
