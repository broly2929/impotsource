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
    /// Le refus de D51 (<see cref="Controler"/>) n'est que partiellement garanti ici : un déclarant absent n'est pas représentable (arguments non nuls). Dans <c>RevenuImposable</c>, la règle complète (déclarant absent,
    /// mise en commun, motif par déclarant) est garantie par l'appel de <see cref="Controler"/> avec les versements tels que saisis (absent = <c>null</c>), fait avant cette méthode ; l'absent est ensuite remplacé par un plafond à 0.
    /// </summary>
    public static ResultatEpargneRetraite Calculer(VersementsPer declarant1, VersementsPer declarant2, bool mutualisation)
    {
        ArgumentNullException.ThrowIfNull(declarant1);
        ArgumentNullException.ThrowIfNull(declarant2);
        Controler(declarant1, declarant2, mutualisation);
        var trace = new List<LigneTrace>();
        if (!mutualisation)
        {
            var d1 = Imputer("PER déclarant 1", declarant1, trace);
            var d2 = Imputer("PER déclarant 2", declarant2, trace);
            return new ResultatEpargneRetraite(d1 + d2, d1, d2, trace);
        }

        var cotisations = declarant1.Cotisations + declarant2.Cotisations;
        var plafonds = declarant1.PlafondDisponible + declarant2.PlafondDisponible;
        var deduction = Math.Min(cotisations, plafonds);
        trace.Add(new LigneTrace("PER mutualisé (6QR) — Cotisations des deux déclarants", cotisations, 0m, cotisations, Reference));
        trace.Add(new LigneTrace("PER mutualisé (6QR) — Plafonds disponibles des deux déclarants", plafonds, 0m, plafonds, Reference));
        trace.Add(new LigneTrace("PER mutualisé (6QR) — Déduction = min(cotisations ; plafonds)", cotisations, 0m, deduction, Reference));
        return new ResultatEpargneRetraite(deduction, null, null, trace);
    }

    /// <summary>
    /// Refus du calcul comme le simulateur officiel 2026 (D51, J31 ; cas V147A à V147Q, consulté le 2026-12-03). Une seule source de la règle. Avec mutualisation (6QR) : refus si l'un des
    /// deux plafonds (6PS, 6PT) n'est pas saisi, même sans versement, y compris sans versements du tout (motif unique, qui prime). Sinon : refus si des cotisations sont saisies (6NS, 6NT)
    /// sans plafond saisi de leur déclarant, un motif par déclarant (déclarant 1 puis déclarant 2). Un plafond saisi à 0 est une saisie ; un versement à 0 sans plafond est accepté.
    /// Déclarant absent (null) : ni cotisations ni plafond saisis.
    /// </summary>
    /// <exception cref="RefusEpargneRetraiteException">Au moins un motif de refus.</exception>
    public static void Controler(VersementsPer? declarant1, VersementsPer? declarant2, bool mutualisation)
    {
        var plafond1Manquant = declarant1?.PlafondAnnee is null;
        var plafond2Manquant = declarant2?.PlafondAnnee is null;
        if (mutualisation)
        {
            if (plafond1Manquant || plafond2Manquant)
            {
                throw new RefusEpargneRetraiteException([MotifRefusEpargneRetraite.MiseEnCommunSansLesDeuxPlafonds]);
            }

            return;
        }

        var motifs = new List<MotifRefusEpargneRetraite>();
        if (declarant1 is { Cotisations: > 0m } && plafond1Manquant)
        {
            motifs.Add(MotifRefusEpargneRetraite.PlafondDeclarant1Manquant);
        }

        if (declarant2 is { Cotisations: > 0m } && plafond2Manquant)
        {
            motifs.Add(MotifRefusEpargneRetraite.PlafondDeclarant2Manquant);
        }

        if (motifs.Count > 0)
        {
            throw new RefusEpargneRetraiteException(motifs);
        }
    }

    private static decimal Imputer(string personne, VersementsPer v, List<LigneTrace> trace)
    {
        var prefixe = personne + " — ";
        trace.Add(new LigneTrace(prefixe + "Cotisations versées", v.Cotisations, 0m, v.Cotisations, Reference));
        var restant = v.Cotisations;
        var tranches = new (string Nom, decimal Montant)[]
        {
            ("plafond de l'année", v.PlafondAnnee ?? 0m), ("reliquat N-3", v.NonUtilisesN3), ("reliquat N-2", v.NonUtilisesN2), ("reliquat N-1", v.NonUtilisesN1),
        };
        foreach (var (nom, montant) in tranches)
        {
            var impute = Math.Min(restant, montant);
            restant -= impute;
            trace.Add(new LigneTrace($"{prefixe}Imputation sur le {nom}", montant, 0m, impute, Reference));
        }

        var deduction = v.Cotisations - restant;
        trace.Add(new LigneTrace(prefixe + "Déduction = min(cotisations ; plafond disponible)", v.PlafondDisponible, 0m, deduction, Reference));
        if (restant > 0m)
        {
            trace.Add(new LigneTrace(prefixe + "Cotisations non déductibles et non reportables", v.Cotisations, 0m, restant, Reference));
        }

        return deduction;
    }
}
