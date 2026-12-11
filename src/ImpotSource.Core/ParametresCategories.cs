using System;

namespace ImpotSource.Core;

/// <summary>Contrôles communs aux paramètres de taux et de seuils des revenus catégoriels.</summary>
internal static class ValidationParametres
{
    /// <summary>Taux strictement compris entre 0 et 1.</summary>
    internal static ParametreFiscal TauxOuvert(ParametreFiscal p, string nom)
    {
        ArgumentNullException.ThrowIfNull(p, nom);
        if (p.Valeur <= 0m || p.Valeur >= 1m)
        {
            throw new ArgumentOutOfRangeException(nom, p.Valeur, "Le taux doit être dans ]0 ; 1[.");
        }

        return p;
    }

    internal static ParametreFiscal StrictementPositif(ParametreFiscal p, string nom)
    {
        ArgumentNullException.ThrowIfNull(p, nom);
        if (p.Valeur <= 0m)
        {
            throw new ArgumentOutOfRangeException(nom, p.Valeur, "La valeur doit être strictement positive.");
        }

        return p;
    }
}

/// <summary>Paramètres des revenus de capitaux mobiliers : taux du prélèvement forfaitaire unique (CGI art. 200 A) et abattement de 40 % (art. 158 3 2°).</summary>
public sealed record ParametresRcm
{
    public ParametresRcm(ParametreFiscal tauxPfu, ParametreFiscal tauxAbattementDividendes)
    {
        TauxPfu = ValidationParametres.TauxOuvert(tauxPfu, nameof(tauxPfu));
        TauxAbattementDividendes = ValidationParametres.TauxOuvert(tauxAbattementDividendes, nameof(tauxAbattementDividendes));
    }

    /// <summary>Taux de l'impôt sur le revenu du prélèvement forfaitaire unique : 12,8 % (RCM et plus-values).</summary>
    public ParametreFiscal TauxPfu { get; }

    /// <summary>Abattement des dividendes en cas d'option pour le barème : 40 %.</summary>
    public ParametreFiscal TauxAbattementDividendes { get; }
}

/// <summary>Paramètres des plus-values de cession de valeurs mobilières : le PFU n'admet aucun abattement pour durée de détention (CGI art. 200 A 1 A 2°).</summary>
public sealed record ParametresPlusValues
{
    public ParametresPlusValues(ParametreFiscal tauxAbattementAuPfu)
    {
        ArgumentNullException.ThrowIfNull(tauxAbattementAuPfu);
        if (tauxAbattementAuPfu.Valeur != 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(tauxAbattementAuPfu), tauxAbattementAuPfu.Valeur, "Le PFU n'admet aucun abattement (valeur 0).");
        }

        TauxAbattementAuPfu = tauxAbattementAuPfu;
    }

    /// <summary>Taux d'abattement applicable aux plus-values taxées au PFU : 0 (les abattements 150-0 D 1 ter et 1 quater ne valent qu'avec l'option 2OP).</summary>
    public ParametreFiscal TauxAbattementAuPfu { get; }
}

/// <summary>Paramètres des revenus fonciers : micro-foncier (CGI art. 32 1) et plafond du déficit imputable sur le revenu global (art. 156 I 3°).</summary>
public sealed record ParametresFoncier
{
    public ParametresFoncier(ParametreFiscal seuilMicro, ParametreFiscal tauxAbattementMicro, ParametreFiscal plafondDeficitRevenuGlobal)
    {
        SeuilMicro = ValidationParametres.StrictementPositif(seuilMicro, nameof(seuilMicro));
        TauxAbattementMicro = ValidationParametres.TauxOuvert(tauxAbattementMicro, nameof(tauxAbattementMicro));
        PlafondDeficitRevenuGlobal = ValidationParametres.StrictementPositif(plafondDeficitRevenuGlobal, nameof(plafondDeficitRevenuGlobal));
    }

    /// <summary>Recettes maximales (incluses) du micro-foncier : 15 000 €.</summary>
    public ParametreFiscal SeuilMicro { get; }

    /// <summary>Abattement forfaitaire du micro-foncier : 30 %.</summary>
    public ParametreFiscal TauxAbattementMicro { get; }

    /// <summary>Plafond maximal admis en 4BC (déficit imputable sur le revenu global) : 21 400 €.</summary>
    public ParametreFiscal PlafondDeficitRevenuGlobal { get; }
}

/// <summary>Paramètres des prélèvements sociaux sur les revenus du patrimoine et la CSG déductible.</summary>
public sealed record ParametresPrelevementsSociaux
{
    public ParametresPrelevementsSociaux(
        ParametreFiscal tauxCsgPatrimoine, ParametreFiscal tauxCsgRevenusFonciers, ParametreFiscal tauxCrds,
        ParametreFiscal tauxSolidarite, ParametreFiscal tauxCsgDeductible)
    {
        TauxCsgPatrimoine = ValidationParametres.TauxOuvert(tauxCsgPatrimoine, nameof(tauxCsgPatrimoine));
        TauxCsgRevenusFonciers = ValidationParametres.TauxOuvert(tauxCsgRevenusFonciers, nameof(tauxCsgRevenusFonciers));
        TauxCrds = ValidationParametres.TauxOuvert(tauxCrds, nameof(tauxCrds));
        TauxSolidarite = ValidationParametres.TauxOuvert(tauxSolidarite, nameof(tauxSolidarite));
        TauxCsgDeductible = ValidationParametres.TauxOuvert(tauxCsgDeductible, nameof(tauxCsgDeductible));
        if (tauxCsgDeductible.Valeur > tauxCsgPatrimoine.Valeur || tauxCsgDeductible.Valeur > tauxCsgRevenusFonciers.Valeur)
        {
            throw new ArgumentException("Le taux de CSG déductible ne peut pas dépasser les taux de CSG.", nameof(tauxCsgDeductible));
        }
    }

    /// <summary>CSG sur les revenus du patrimoine (RCM, plus-values) : 10,6 %.</summary>
    public ParametreFiscal TauxCsgPatrimoine { get; }

    /// <summary>CSG sur les revenus fonciers : 9,2 %.</summary>
    public ParametreFiscal TauxCsgRevenusFonciers { get; }

    /// <summary>CRDS : 0,5 %.</summary>
    public ParametreFiscal TauxCrds { get; }

    /// <summary>Prélèvement de solidarité : 7,5 %.</summary>
    public ParametreFiscal TauxSolidarite { get; }

    /// <summary>Part de CSG déductible du revenu global : 6,8 points.</summary>
    public ParametreFiscal TauxCsgDeductible { get; }
}

/// <summary>Paramètre du revenu fiscal de référence (CGI art. 1417 IV 1°) : réintégration des abattements.</summary>
public sealed record ParametresRfr
{
    public ParametresRfr(ParametreFiscal coefficientReintegrationAbattements)
    {
        ArgumentNullException.ThrowIfNull(coefficientReintegrationAbattements);
        if (coefficientReintegrationAbattements.Valeur <= 0m || coefficientReintegrationAbattements.Valeur > 1m)
        {
            throw new ArgumentOutOfRangeException(nameof(coefficientReintegrationAbattements), coefficientReintegrationAbattements.Valeur, "Le coefficient doit être dans ]0 ; 1].");
        }

        CoefficientReintegrationAbattements = coefficientReintegrationAbattements;
    }

    /// <summary>Part réintégrée des abattements (158 3 2°, 150-0 D 1 ter et 1 quater) : 1 (réintégration totale).</summary>
    public ParametreFiscal CoefficientReintegrationAbattements { get; }
}

/// <summary>Paramètres des revenus catégoriels du jalon J5 et, optionnellement, de la location meublée non professionnelle (J15).</summary>
public sealed record ParametresCategories(
    ParametresRcm Rcm, ParametresPlusValues PlusValues, ParametresFoncier Foncier,
    ParametresPrelevementsSociaux PrelevementsSociaux, ParametresRfr Rfr, ParametresLmnp? Lmnp = null)
{
    /// <summary>Paramètres de la location meublée non professionnelle (J15) ; null = cases LMNP non calculables.</summary>
    public ParametresLmnp? Lmnp { get; } = Lmnp;

    public ParametresRcm Rcm { get; } = Rcm ?? throw new ArgumentNullException(nameof(Rcm));

    public ParametresPlusValues PlusValues { get; } = PlusValues ?? throw new ArgumentNullException(nameof(PlusValues));

    public ParametresFoncier Foncier { get; } = Foncier ?? throw new ArgumentNullException(nameof(Foncier));

    public ParametresPrelevementsSociaux PrelevementsSociaux { get; } = PrelevementsSociaux ?? throw new ArgumentNullException(nameof(PrelevementsSociaux));

    public ParametresRfr Rfr { get; } = Rfr ?? throw new ArgumentNullException(nameof(Rfr));
}

/// <summary>Tous les paramètres nécessaires au calcul de l'impôt d'un foyer (impôt, revenu imposable, CEHR, CDHR, revenus catégoriels, réductions et crédits J6, et optionnellement le prélèvement à la source J7).</summary>
public sealed record ParametresFoyer(
    ParametresImpot Impot, ParametresRevenuImposable RevenuImposable, ParametresCehr Cehr, ParametresCdhr Cdhr, ParametresCategories Categories,
    ParametresReductionsCredits ReductionsCredits, ParametresPas? Pas = null, ParametresRattachement? Rattachement = null,
    ParametresRecouvrement? Recouvrement = null)
{
    public ParametresImpot Impot { get; } = Impot ?? throw new ArgumentNullException(nameof(Impot));

    public ParametresRevenuImposable RevenuImposable { get; } = RevenuImposable ?? throw new ArgumentNullException(nameof(RevenuImposable));

    public ParametresCehr Cehr { get; } = Cehr ?? throw new ArgumentNullException(nameof(Cehr));

    public ParametresCdhr Cdhr { get; } = Cdhr ?? throw new ArgumentNullException(nameof(Cdhr));

    public ParametresCategories Categories { get; } = Categories ?? throw new ArgumentNullException(nameof(Categories));

    public ParametresReductionsCredits ReductionsCredits { get; } = ReductionsCredits ?? throw new ArgumentNullException(nameof(ReductionsCredits));

    /// <summary>Paramètres du prélèvement à la source (J7) ; null = PAS non calculé.</summary>
    public ParametresPas? Pas { get; } = Pas;

    /// <summary>Paramètres du rattachement d'un enfant majeur (J51) ; null = un foyer comportant des enfants rattachés n'est pas calculable.</summary>
    public ParametresRattachement? Rattachement { get; } = Rattachement;

    /// <summary>Seuil de recouvrement du solde à payer (J52) ; null = aucun seuil appliqué au montant restant à payer.</summary>
    public ParametresRecouvrement? Recouvrement { get; } = Recouvrement;
}
