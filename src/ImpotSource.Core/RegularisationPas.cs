using System;
using System.Collections.Generic;

namespace ImpotSource.Core;

/// <summary>Régularisation de l'impôt sur le revenu et des prélèvements sociaux après le prélèvement à la source.</summary>
/// <param name="ImpotDu">Impôt sur le revenu dû : impôt net mis en recouvrement (0 si non mis en recouvrement) ; négatif en cas de restitution de crédits ; hors avance 8EA.</param>
/// <param name="PasPreleve">Retenue à la source déjà payée (8HV + 8IV).</param>
/// <param name="AcomptesVerses">Acomptes d'impôt déjà payés (8HW + 8IW).</param>
/// <param name="Solde">Impôt dû (+ avance 8EA du solde J6) − PAS − acomptes ; positif = à payer, négatif = remboursé ; aucun seuil de 8 €.</param>
/// <param name="MontantAPayer">Solde de l'impôt s'il est positif, sinon 0 (partie impôt, hors compensation avec les prélèvements sociaux).</param>
/// <param name="MontantRembourse">Opposé du montant global (solde de l'impôt + prélèvements sociaux restants) s'il est négatif, sinon 0 (D22).</param>
/// <param name="PrelevementsSociaux">Prélèvements sociaux calculés et affichés (hors du solde de l'impôt), même s'ils sont inférieurs au seuil de mise en recouvrement (D22).</param>
/// <param name="AcomptesPsVerses">Acomptes de prélèvements sociaux déjà payés (8HX + 8IX).</param>
/// <param name="PrelevementsSociauxRestants">Prélèvements sociaux dus (0 sous le seuil de mise en recouvrement, D22) − acomptes ; négatif = excédent d'acomptes.</param>
/// <param name="MontantRestantAPayerTotal">Montant global (solde de l'impôt + prélèvements sociaux restants, signés) s'il est positif, sinon 0 (D22).</param>
public sealed record ResultatRegularisation(
    decimal ImpotDu, decimal PasPreleve, decimal AcomptesVerses, decimal Solde, decimal MontantAPayer, decimal MontantRembourse,
    decimal PrelevementsSociaux, decimal AcomptesPsVerses, decimal PrelevementsSociauxRestants, decimal MontantRestantAPayerTotal, IReadOnlyList<LigneTrace> Trace)
{
    /// <summary>Prélèvements sociaux dus : <see cref="PrelevementsSociaux"/> après le seuil de mise en recouvrement de 61 € (0 s'ils lui sont inférieurs, D22), avant déduction des acomptes.</summary>
    public decimal PrelevementsSociauxDus { get; init; }
}

/// <summary>Solde de l'impôt sur le revenu : impôt dû − prélèvement à la source − acomptes (CGI art. 204 A 3, 1663 B, 1657 1 bis, 1965 L). Fonction pure.</summary>
public static class RegularisationPas
{
    private const string Reference =
        "CGI art. 204 A 3, 1663 B, 1657 1 bis, 1965 L ; simulateur officiel impots.gouv.fr « Calcul du solde de votre impôt », consulté le 2026-11-28 (cas R1 à R7, V84) ; D21";

    /// <summary>
    /// Solde = impôt sur le revenu dû − (8HV + 8IV) − (8HW + 8IW). L'impôt dû est l'impôt net (0 s'il n'est pas mis en recouvrement, négatif si des crédits sont
    /// restitués) ; l'avance de janvier 8EA reste dans le solde comme en J6 (NON SOURCÉ avec le PAS). Aucun seuil de 8 € (R4) ; sous 61 € tout le PAS est remboursé (R3).
    /// Les prélèvements sociaux, déduits de 8HX + 8IX, sont compensés avec le solde de l'impôt : montant global signé = solde + prélèvements sociaux restants
    /// (simulateur officiel, campagne J8, cas T04, T27 ; D22).
    /// </summary>
    public static ResultatRegularisation Calculer(ResultatImpotFoyer resultatImpot, PrelevementSourceFoyer saisie, ParametreFiscal seuilMiseEnRecouvrement, ParametreFiscal? seuilRecouvrementSolde = null)
    {
        ArgumentNullException.ThrowIfNull(resultatImpot);
        ArgumentNullException.ThrowIfNull(saisie);
        ArgumentNullException.ThrowIfNull(seuilMiseEnRecouvrement);
        var impotDu = resultatImpot.SoldeAPayer - resultatImpot.Avance8Ea;
        var pas = saisie.Case8HV + saisie.Case8IV;
        var acomptes = saisie.Case8HW + saisie.Case8IW;
        var solde = resultatImpot.SoldeAPayer - pas - acomptes;
        var aPayer = Math.Max(0m, solde);
        // D22 : prélèvements sociaux strictement inférieurs au seuil de mise en recouvrement : affichés mais non dus (seuil et « strictement inférieur » : CSS art. L136-6 III, 4e al., D25 ;
        // agrégation E1, acomptes sous le seuil E3 et périmètre E6 : simulateur officiel seul ; CGI art. 1657 1 bis ne vise que l'impôt sur le revenu). Les acomptes 8HX et 8IX restent imputés.
        var psAffiches = resultatImpot.PrelevementsSociaux.Total;
        var psSousSeuil = psAffiches < seuilMiseEnRecouvrement.Valeur;
        var psDus = psSousSeuil ? 0m : psAffiches;
        var psVerses = saisie.Case8HX + saisie.Case8IX;
        var psRestants = psDus - psVerses;
        // D22 (simulateur officiel, campagne J8, cas T04, T27, A02, A09, A17, A18) : somme signée du solde de l'impôt et des prélèvements sociaux restants,
        // IINET = max(0 ; somme), IREST = max(0 ; -somme).
        var global = solde + psRestants;
        // J52 (CGI art. 1657, 2 ; BOI-IR-LIQ-20-20-40 § 60 ; simulateur officiel revenus 2024 et 2025, cas AS7a, AS12a à AS12e, BS7) : un total net à payer strictement compris entre 0 et 12 €
        // n'est pas mis en recouvrement ; le solde de l'impôt (NAPTIRNET) reste affiché. Aucun seuil pour une restitution.
        var sousSeuilSolde = seuilRecouvrementSolde is not null && global > 0m && global < seuilRecouvrementSolde.Valeur;
        var total = sousSeuilSolde ? 0m : Math.Max(0m, global);
        var rembourse = Math.Max(0m, -global);

        var trace = new List<LigneTrace>();
        if (psSousSeuil)
        {
            trace.Add(new LigneTrace(
                "Régularisation — Prélèvements sociaux inférieurs au seuil de mise en recouvrement : non dus (CSS art. L136-6 III ; agrégation et périmètre : simulateur officiel seul)", psAffiches, 0m, 0m,
                seuilMiseEnRecouvrement.Source.Reference + " ; CSS art. L136-6 III, 4e al. ; ord. 96-50 art. 15 II ; E1, E3, E6 : simulateur officiel seul ; campagne J8, cas A03, D6a à D6e ; D22, D25",
                CodesTrace.RegularisationPsSousSeuil));
        }

        if (sousSeuilSolde)
        {
            trace.Add(new LigneTrace(
                "Régularisation — Montant restant à payer inférieur au seuil de recouvrement du solde : non recouvré", global, 0m, 0m,
                seuilRecouvrementSolde!.Source.Reference));
        }

        trace.AddRange(new List<LigneTrace>
        {
            new("Régularisation — Impôt sur le revenu dû (impôt net, 0 si non mis en recouvrement, négatif si restitution de crédits)", resultatImpot.ImpotNet, 0m, impotDu, Reference, CodesTrace.RegularisationImpotDu),
            new("Régularisation — Prélèvement à la source déjà payé (8HV + 8IV)", pas, 0m, pas, Reference, CodesTrace.RegularisationPas),
            new("Régularisation — Acomptes d'impôt déjà payés (8HW + 8IW)", acomptes, 0m, acomptes, Reference, CodesTrace.RegularisationAcomptes),
            new(
                solde >= 0m ? "Régularisation — Solde de l'impôt à payer (sans seuil de 8 €)" : "Régularisation — Solde de l'impôt à rembourser (sans seuil de 8 €)",
                impotDu, 0m, solde, Reference, CodesTrace.RegularisationSolde),
            new("Régularisation — Prélèvements sociaux restant à payer (après 8HX + 8IX)", psDus, 0m, psRestants, Reference, CodesTrace.RegularisationPrelevementsSociaux),
            new(
                "Régularisation — Montant restant à payer total (solde de l'impôt + prélèvements sociaux restants, compensés ; 0 si négatif)", global, 0m, total,
                Reference + " ; simulateur officiel, campagne J8, cas T04, T27, A02 ; D22", CodesTrace.RegularisationRestantAPayer),
            new(
                "Régularisation — Montant remboursé (opposé du montant global s'il est négatif)", global, 0m, rembourse,
                Reference + " ; simulateur officiel, campagne J8, cas T04, T27, A02 ; D22", CodesTrace.RegularisationRembourse),
        });

        return new ResultatRegularisation(impotDu, pas, acomptes, solde, aPayer, rembourse, psAffiches, psVerses, psRestants, total, trace) { PrelevementsSociauxDus = psDus };
    }
}
