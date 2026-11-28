using System;

namespace ImpotSource.Core;

/// <summary>
/// Revenus de capitaux mobiliers du foyer (cases 2xx de la déclaration ; montants entiers en euros, positifs ou nuls).
/// Les rôles des cases sont ceux établis par le simulateur officiel (D18, cas V25 à V54).
/// </summary>
/// <param name="Case2DC">2DC : dividendes (revenus distribués ouvrant droit à l'abattement de 40 % avec l'option 2OP).</param>
/// <param name="Case2FU">2FU : autres revenus distribués, abattement de 40 % comme 2DC avec l'option 2OP (simulateur, cas V46).</param>
/// <param name="Case2TS">2TS : produits de placement à revenu fixe.</param>
/// <param name="Case2TR">2TR : intérêts et produits de placement à revenu fixe.</param>
/// <param name="Case2CG">2CG : part du total déjà soumise aux prélèvements sociaux, sans CSG déductible.</param>
/// <param name="Case2BH">2BH : part du total déjà soumise aux prélèvements sociaux, avec CSG déductible (6,8 % déductible avec l'option 2OP).</param>
/// <param name="Case2DF">2DF : part du total déjà soumise aux prélèvements sociaux, avec CSG déductible (6,8 % déductible avec l'option 2OP seulement, cas V47 et V47b).</param>
/// <param name="Case2CK">2CK : crédit d'impôt égal au prélèvement forfaitaire non libératoire déjà acquitté, imputable et restituable.</param>
/// <param name="Case2CA">2CA : frais et charges déductibles, retenus avec l'option 2OP seulement (après l'abattement de 40 %).</param>
/// <param name="OptionBareme">2OP : option globale pour l'imposition au barème progressif de tous les revenus et gains du PFU.</param>
public sealed record RevenusCapitaux(
    decimal Case2DC = 0m, decimal Case2FU = 0m, decimal Case2TS = 0m, decimal Case2TR = 0m, decimal Case2CG = 0m, decimal Case2BH = 0m,
    decimal Case2DF = 0m, decimal Case2CK = 0m, decimal Case2CA = 0m, bool OptionBareme = false)
{
    public decimal Case2DC { get; init => field = Montants.Entier(value, nameof(Case2DC)); } = Montants.Entier(Case2DC, nameof(Case2DC));

    public decimal Case2FU { get; init => field = Montants.Entier(value, nameof(Case2FU)); } = Montants.Entier(Case2FU, nameof(Case2FU));

    public decimal Case2TS { get; init => field = Montants.Entier(value, nameof(Case2TS)); } = Montants.Entier(Case2TS, nameof(Case2TS));

    public decimal Case2TR { get; init => field = Montants.Entier(value, nameof(Case2TR)); } = Montants.Entier(Case2TR, nameof(Case2TR));

    public decimal Case2CG { get; init => field = Montants.Entier(value, nameof(Case2CG)); } = Montants.Entier(Case2CG, nameof(Case2CG));

    public decimal Case2BH { get; init => field = Montants.Entier(value, nameof(Case2BH)); } = Montants.Entier(Case2BH, nameof(Case2BH));

    public decimal Case2DF { get; init => field = Montants.Entier(value, nameof(Case2DF)); } = Montants.Entier(Case2DF, nameof(Case2DF));

    public decimal Case2CK { get; init => field = Montants.Entier(value, nameof(Case2CK)); } = Montants.Entier(Case2CK, nameof(Case2CK));

    // Dernière propriété initialisée : contrôle de cohérence entre cases à la construction (les cases précédentes sont déjà validées).
    public decimal Case2CA { get; init => field = Montants.Entier(value, nameof(Case2CA)); } =
        VerifierCoherence(Montants.Entier(Case2CA, nameof(Case2CA)), Case2DC, Case2FU, Case2TS, Case2TR, Case2CG, Case2BH, Case2DF);

    /// <summary>2DC + 2FU + 2TS + 2TR : assiette du PFU, ou du barème avant abattement et frais.</summary>
    public decimal TotalBrut => Case2DC + Case2FU + Case2TS + Case2TR;

    /// <summary>
    /// Cohérence entre cases : 2BH + 2CG + 2DF ne dépasse pas le total des revenus (2DC + 2FU + 2TS + 2TR). Appelée à la construction et
    /// par <see cref="Foyer"/> (une copie <c>with</c> ne revalide que la case modifiée).
    /// </summary>
    internal RevenusCapitaux Valider()
    {
        VerifierCoherence(0m, Case2DC, Case2FU, Case2TS, Case2TR, Case2CG, Case2BH, Case2DF);
        return this;
    }

    private static decimal VerifierCoherence(decimal retour, decimal dc, decimal fu, decimal ts, decimal tr, decimal cg, decimal bh, decimal df)
    {
        if (bh + cg + df > dc + fu + ts + tr)
        {
            throw new ArgumentException("2BH + 2CG + 2DF ne peut pas dépasser le total des revenus de capitaux mobiliers (2DC + 2FU + 2TS + 2TR).");
        }

        return retour;
    }
}

/// <summary>Plus-values de cession de valeurs mobilières (cases 3xx ; montants entiers en euros, positifs ou nuls).</summary>
/// <param name="Case3VG">3VG : plus-value nette imposable (déjà nette des moins-values).</param>
/// <param name="Case3SG">3SG : abattement pour durée de détention (150-0 D 1 ter et 1 quater) ; saisie refusée sans l'option 2OP et au-delà de 3VG (cas V27-refus, V48).</param>
/// <param name="Case3VH">3VH : moins-value reportable, sans effet sur l'impôt de l'année.</param>
public sealed record PlusValuesMobilieres(decimal Case3VG = 0m, decimal Case3SG = 0m, decimal Case3VH = 0m)
{
    public decimal Case3VG { get; init => field = Montants.Entier(value, nameof(Case3VG)); } = Montants.Entier(Case3VG, nameof(Case3VG));

    public decimal Case3SG { get; init => field = Montants.Entier(value, nameof(Case3SG)); } = Montants.Entier(Case3SG, nameof(Case3SG));

    // Dernière propriété initialisée : 3SG ne peut excéder 3VG (simulateur officiel, cas V48).
    public decimal Case3VH { get; init => field = Montants.Entier(value, nameof(Case3VH)); } =
        VerifierPlafond3SG(Montants.Entier(Case3VH, nameof(Case3VH)), Case3VG, Case3SG);

    /// <summary>Revalide 3SG ≤ 3VG (appelée par <see cref="Foyer"/> : une copie <c>with</c> ne revalide que la case modifiée).</summary>
    internal PlusValuesMobilieres Valider()
    {
        VerifierPlafond3SG(0m, Case3VG, Case3SG);
        return this;
    }

    private static decimal VerifierPlafond3SG(decimal retour, decimal vg, decimal sg)
    {
        if (sg > vg)
        {
            throw new ArgumentException("Le montant de 3SG ne peut excéder le montant de 3VG : saisie refusée par le simulateur officiel (cas V48).");
        }

        return retour;
    }
}

/// <summary>Revenus fonciers (cases 4xx ; montants entiers en euros, positifs ou nuls).</summary>
/// <param name="Case4BE">4BE : recettes du micro-foncier (au plus 15 000 €, contrôlé au calcul avec le paramètre du millésime).</param>
/// <param name="Case4BA">4BA : bénéfice foncier du régime réel.</param>
/// <param name="Case4BB">4BB : déficit imputable sur les seuls revenus fonciers, sans effet sur l'impôt de l'année.</param>
/// <param name="Case4BC">4BC : déficit imputable sur le revenu global (au plus 21 400 €, contrôlé au calcul).</param>
/// <param name="Case4BD">4BD : déficits antérieurs, imputés sur le bénéfice 4BA ; sans effet l'année d'un 4BC et en micro-foncier.</param>
public sealed record RevenusFonciers(decimal Case4BE = 0m, decimal Case4BA = 0m, decimal Case4BB = 0m, decimal Case4BC = 0m, decimal Case4BD = 0m)
{
    public decimal Case4BE { get; init => field = Montants.Entier(value, nameof(Case4BE)); } = Montants.Entier(Case4BE, nameof(Case4BE));

    public decimal Case4BA { get; init => field = Montants.Entier(value, nameof(Case4BA)); } = Montants.Entier(Case4BA, nameof(Case4BA));

    public decimal Case4BB { get; init => field = Montants.Entier(value, nameof(Case4BB)); } = Montants.Entier(Case4BB, nameof(Case4BB));

    public decimal Case4BC { get; init => field = Montants.Entier(value, nameof(Case4BC)); } = Montants.Entier(Case4BC, nameof(Case4BC));

    // Dernière propriété initialisée : contrôle de l'exclusion micro / réel à la construction.
    public decimal Case4BD { get; init => field = Montants.Entier(value, nameof(Case4BD)); } =
        VerifierExclusion(Montants.Entier(Case4BD, nameof(Case4BD)), Case4BE, Case4BA, Case4BB, Case4BC);

    /// <summary>
    /// Le micro-foncier (4BE) est exclu si le contribuable relève du régime réel (4BA, 4BB, 4BC) : brochure pratique IR 2026, p. 158.
    /// Appelée à la construction et par <see cref="Foyer"/>.
    /// </summary>
    internal RevenusFonciers Valider()
    {
        VerifierExclusion(0m, Case4BE, Case4BA, Case4BB, Case4BC);
        return this;
    }

    private static decimal VerifierExclusion(decimal retour, decimal micro, decimal ba, decimal bb, decimal bc)
    {
        if (micro > 0m && (ba > 0m || bb > 0m || bc > 0m))
        {
            throw new ArgumentException("Le micro-foncier (4BE) est exclu si le régime réel est utilisé (4BA, 4BB, 4BC) : brochure pratique IR 2026, p. 158.");
        }

        return retour;
    }
}
