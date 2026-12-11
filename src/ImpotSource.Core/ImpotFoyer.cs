using System;
using System.Collections.Generic;

namespace ImpotSource.Core;

/// <summary>
/// Impôt d'un foyer : barème, réductions d'impôt (J6), PFU, CEHR, CDHR, plafonnement global, crédits (2CK et J6), impôt net, seuil de mise en
/// recouvrement, restitution et solde avec l'avance de janvier (8EA), revenu fiscal de référence, prélèvements sociaux, et, si les paramètres du PAS sont fournis,
/// prélèvement à la source (J7 : <see cref="ResultatPrelevementSource"/>).
/// </summary>
/// <param name="ImpotAvantCredits">Impôt après décote et réductions + PFU + CEHR + CDHR + excédent du plafonnement global.</param>
/// <param name="ImpotNet">Impôt avant crédits − crédits (2CK, garde, cotisations syndicales, salarié à domicile) ; négatif = restitution. Hors prélèvements sociaux.</param>
/// <param name="ReductionsCredits">Détail des réductions et crédits J6 (jamais null ; neutre sans case J6).</param>
/// <param name="Reductions">Réductions d'impôt imputées (limitées à l'impôt après décote).</param>
/// <param name="ImpotApresReductions">Impôt au barème après décote et réductions.</param>
/// <param name="ExcedentPlafonnement">Excédent du plafonnement global des avantages fiscaux (V63).</param>
/// <param name="CreditGarde">Crédit de garde des enfants.</param>
/// <param name="CreditSalarieDomicile">Crédit salarié à domicile.</param>
/// <param name="CreditCotisationsSyndicales">Crédit de cotisations syndicales.</param>
/// <param name="MontantMisEnRecouvrement">Impôt net mis en recouvrement : 0 si l'impôt avant crédits est inférieur à 61 € (art. 1657, 1 bis) ou si l'impôt net n'est pas positif.</param>
/// <param name="Restitution">Montant restitué si l'impôt net est négatif (sans seuil de 8 €, V61c).</param>
/// <param name="Avance8Ea">Avance de janvier reçue (8EA), ajoutée au solde.</param>
/// <param name="SoldeAPayer">Montant mis en recouvrement (ou impôt net négatif = remboursement) + 8EA, hors prélèvements sociaux ; négatif = à rembourser.</param>
public sealed record ResultatImpotFoyer(
    ResultatRevenuImposable RevenuImposable, ResultatImpotBrut Impot, ResultatPfu Pfu, ResultatRfr Rfr, decimal RfrRetenu,
    ResultatCehr Cehr, decimal RevenuCdhr, ResultatCdhr Cdhr, ResultatPrelevementsSociaux PrelevementsSociaux,
    decimal ImpotAvantCredits, decimal Credit2Ck, decimal ImpotNet, IReadOnlyList<LigneTrace> Trace,
    ResultatReductionsCredits ReductionsCredits, decimal Reductions, decimal ImpotApresReductions, decimal ExcedentPlafonnement, decimal CreditGarde,
    decimal CreditSalarieDomicile, decimal CreditCotisationsSyndicales, decimal MontantMisEnRecouvrement, decimal Restitution, decimal Avance8Ea, decimal SoldeAPayer)
{
    /// <summary>Prélèvement à la source (J7) : taux, acomptes, régularisation ; null si les paramètres du PAS ne sont pas fournis.</summary>
    public ResultatPrelevementSource? PrelevementSource { get; init; }
}

/// <summary>Calcul global de l'impôt d'un foyer. Fonction pure.</summary>
public static class ImpotFoyer
{
    private const string ReferenceTotal =
        "CGI art. 197, 200 A, 223 sexies, 224 ; brochure pratique IR 2026, fiche de calcul « Calcul de l'impôt » p. 379-382 "
        + "(https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/21-calcul_impot_369a382.pdf)";

    private const string ReferenceAvance =
        "CGI art. 1665 bis (avance de janvier) ; simulateur officiel impots.gouv.fr, consulté le 2026-11-28 (cas V67) ; D20";

    /// <summary>
    /// Calcule le revenu imposable, l'impôt au barème (quotient familial, plafonnement, décote), les réductions d'impôt J6 (scolarité puis dons, limitées à
    /// l'impôt après décote), le PFU (arrondi à l'euro, sans décote), le revenu fiscal de référence, la CEHR, la CDHR, l'impôt avant crédits (excédent du
    /// plafonnement global inclus), les crédits (2CK, garde, cotisations syndicales, salarié à domicile en dernier : imputables et restituables, l'impôt net
    /// peut être négatif), le seuil de mise en recouvrement de 61 €, la restitution, le solde avec l'avance 8EA et les prélèvements sociaux. Le revenu fiscal de
    /// référence peut être fourni (<paramref name="rfr"/>) : il remplace alors le calcul pour la CEHR et la CDHR.
    /// CDHR : R = RFR − abattement de 40 % (art. 224 II 1°) ; B = (impôt après décote − réductions − crédits J6 + excédent du plafonnement global des avantages
    /// fiscaux ; non plafonné à 0 : V71, D22 ; excédent inclus : D8, D23) + PFU + CEHR (droit commun, arrondie) + majorations, le crédit 2CK restant hors de B (V39, V62a, V62b) ; une personne à charge (enfant à charge exclusive ou en
    /// résidence alternée) = 1 500 €.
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
        var revenu = RevenuImposable.Calculer(foyer, parametres.RevenuImposable, categories, parametres.Rattachement);
        var rcm = revenu.Rcm!;
        var plusValues = revenu.PlusValues!;
        var impot = ImpotBrut.Calculer(revenu.RevenuImposable, foyer.Situation, parametres.Impot);
        var pfu = Pfu.Calculer(rcm, plusValues, categories);
        var rfrCalcule = Rfr.Calculer(revenu.RevenuImposable, rcm, plusValues, revenu.DeductionPer, categories);
        var rfrRetenu = rfr ?? rfrCalcule.Valeur;
        var ps = PrelevementsSociaux.Calculer(rcm.BasePs, plusValues.BasePs, revenu.Foncier!.BasePs, categories.PrelevementsSociaux, revenu.Lmnp?.AssiettePs ?? 0m);

        var cehr = Cehr.Calculer(rfrRetenu, foyer.Situation, parametres.Cehr, lissage);
        var commune = foyer.Situation.Situation == SituationFamiliale.Marie;
        var abattementDividendes = Montants.Euro(categories.Rfr.CoefficientReintegrationAbattements.Valeur * rcm.Abattement);
        // Revenus 2024 : la CDHR n'existe pas (loi n° 2025-127, art. 10 IV A) ; son revenu de référence n'est pas calculé (le simulateur officiel n'affiche aucun champ de CDHR).
        var revenuCdhr = parametres.Cdhr.Applicable ? Math.Max(0m, rfrRetenu - abattementDividendes) : 0m;
        var cehrRetraitee = Bareme.ArrondirImpot(cehr.ContributionDroitCommun, parametres.Cehr.Arrondi).Montant;
        var reductionsCredits = ReductionsCredits.Calculer(foyer, revenu, impot.ImpotApresDecote, parametres.ReductionsCredits);
        // V62a, V62b : B de la CDHR est calculé après les réductions et après les crédits J6 (le 2CK reste hors de B, V39).
        // V71 (simulateur officiel, campagne J8 ; D22) : cette part n'est pas plafonnée à 0, elle peut être négative.
        // D8 (simulateur officiel, campagne J8, cas D8a et B33 ; décision D23) : B comprend l'excédent du plafonnement global des avantages fiscaux (AVFISCOPTER).
        var impotRetenuDansB = reductionsCredits.ImpotApresReductions - reductionsCredits.TotalCredits + reductionsCredits.ExcedentPlafonnement;
        var cdhr = Cdhr.Calculer(
            new EntreeCdhr(
                revenuCdhr, commune, foyer.Situation.EnfantsExclusifs + foyer.Situation.EnfantsResidenceAlternee + foyer.NombrePersonnesRattachees,
                impotRetenuDansB, cehrRetraitee, 0m, pfu.Montant),
            parametres.Cdhr);

        var avantCredits = reductionsCredits.ImpotApresReductions + pfu.Montant + cehr.Contribution + cdhr.Contribution + reductionsCredits.ExcedentPlafonnement;
        var credit = foyer.Capitaux.Case2CK;
        var net = avantCredits - credit - reductionsCredits.TotalCredits;
        var seuil = parametres.ReductionsCredits.SeuilRecouvrement;
        var sousSeuil = net > 0m && avantCredits < seuil.Valeur;
        var recouvrement = net > 0m && !sousSeuil ? net : 0m;
        var restitution = net < 0m ? -net : 0m;
        var avance = foyer.ReductionsCredits.Case8EA;
        var solde = (net < 0m ? net : recouvrement) + avance;

        var trace = new List<LigneTrace>(revenu.Trace);
        trace.AddRange(impot.Trace);
        trace.AddRange(reductionsCredits.Trace);
        trace.AddRange(pfu.Trace);
        trace.AddRange(rfrCalcule.Trace);
        if (rfr is not null)
        {
            trace.Add(new LigneTrace("RFR — Revenu fiscal de référence fourni, retenu pour la CEHR et la CDHR", rfrCalcule.Valeur, 0m, rfrRetenu, categories.Rfr.CoefficientReintegrationAbattements.Source.Reference));
        }

        trace.AddRange(Montants.Prefixer(cehr.Trace, "CEHR — "));
        if (parametres.Cdhr.Applicable && abattementDividendes > 0m)
        {
            trace.Add(new LigneTrace(
                "CDHR — Revenu R = RFR − abattement de 40 % sur les dividendes (art. 224 II 1°)", rfrRetenu, 0m, revenuCdhr, parametres.Cdhr.SeuilPersonneSeule.Source.Reference));
        }

        if (parametres.Cdhr.Applicable && impotRetenuDansB != impot.ImpotApresDecote)
        {
            trace.Add(new LigneTrace(
                "CDHR — Impôt retenu dans B : barème après décote, réductions et crédits J6, plus l'excédent du plafonnement global des avantages fiscaux (non plafonné à 0 : cas V71, D22 ; excédent inclus : cas D8a, B33, D23)", impot.ImpotApresDecote, 0m, impotRetenuDansB,
                parametres.Cdhr.SeuilPersonneSeule.Source.Reference, CodesTrace.FoyerCdhrBCreditsJ6));
        }

        trace.AddRange(Montants.Prefixer(cdhr.Trace, "CDHR — "));
        trace.AddRange(ps.Trace);
        trace.Add(new LigneTrace(
            "Foyer — Impôt avant crédits (barème après décote et réductions + PFU + CEHR + CDHR + excédent du plafonnement global)", reductionsCredits.ImpotApresReductions, 0m,
            avantCredits, ReferenceTotal, CodesTrace.FoyerImpotAvantCredits));
        if (credit > 0m)
        {
            trace.Add(new LigneTrace(
                "Foyer — Crédit d'impôt 2CK (prélèvement forfaitaire non libératoire déjà acquitté, imputable et restituable)", credit, 0m, credit,
                categories.Rcm.TauxPfu.Source.Reference, CodesTrace.FoyerCredit2Ck));
        }

        trace.Add(new LigneTrace("Foyer — Impôt net (négatif = restitution)", avantCredits, 0m, net, ReferenceTotal, CodesTrace.FoyerImpotNet));
        if (sousSeuil)
        {
            trace.Add(new LigneTrace(
                "Foyer — Impôt avant crédits inférieur au seuil de mise en recouvrement : impôt net non mis en recouvrement", avantCredits, 0m, 0m,
                seuil.Source.Reference, CodesTrace.FoyerSeuilRecouvrement));
            trace.Add(new LigneTrace("Foyer — Montant mis en recouvrement", net, 0m, recouvrement, seuil.Source.Reference, CodesTrace.FoyerMontantMisEnRecouvrement));
        }

        if (restitution > 0m)
        {
            trace.Add(new LigneTrace(
                "Foyer — Restitution (impôt net négatif, sans seuil de restitution de 8 € : art. 1965 L non appliqué, V61c)", net, 0m, restitution,
                ReferenceTotal + " ; CGI art. 1965 L (seuil de 8 € non appliqué par le simulateur)", CodesTrace.FoyerRestitution));
        }

        if (avance > 0m)
        {
            trace.Add(new LigneTrace(
                "Foyer — Avance de janvier (8EA) ajoutée au solde", avance, 0m, avance, ReferenceAvance, CodesTrace.FoyerAvance8Ea));
            trace.Add(new LigneTrace(
                "Foyer — Solde (impôt net mis en recouvrement ou restitution + avance 8EA, hors prélèvements sociaux)", net, 0m, solde, ReferenceAvance, CodesTrace.FoyerSolde));
        }

        var resultat = new ResultatImpotFoyer(
            revenu, impot, pfu, rfrCalcule, rfrRetenu, cehr, revenuCdhr, cdhr, ps, avantCredits, credit, net, trace,
            reductionsCredits, reductionsCredits.ReductionsImputees, reductionsCredits.ImpotApresReductions, reductionsCredits.ExcedentPlafonnement,
            reductionsCredits.CreditGarde, reductionsCredits.CreditSalarieDomicile, reductionsCredits.CreditCotisationsSyndicales, recouvrement, restitution, avance, solde);
        if (parametres.Pas is null)
        {
            return resultat;
        }

        // Prélèvement à la source (J7) : calculé à partir du résultat ci-dessus, sans le modifier ; sa trace est dans ResultatPrelevementSource.Trace
        // (la trace de l'impôt reste inchangée et se termine toujours par l'impôt net).
        return resultat with { PrelevementSource = PrelevementSource.Calculer(foyer, resultat, parametres) };
    }
}
