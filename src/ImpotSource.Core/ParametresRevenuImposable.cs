using System;

namespace ImpotSource.Core;

/// <summary>
/// Paramètres des abattements et déductions du revenu imposable : déduction des salaires (CGI art. 83 3°), abattement des
/// pensions (art. 158 5 a), abattement spécial (art. 157 bis), plafond des pensions versées à un enfant majeur (art. 156 II 2°,
/// 196 B) et arrondi du revenu imposable (art. 193). Chaque valeur porte sa source.
/// </summary>
public sealed record ParametresRevenuImposable
{
    public ParametresRevenuImposable(
        ParametreFiscal tauxDeductionSalaires, ParametreFiscal minimumDeductionSalaires, ParametreFiscal plafondDeductionSalaires,
        ParametreFiscal tauxAbattementPensions, ParametreFiscal minimumAbattementPensions, ParametreFiscal plafondAbattementPensions,
        ParametreFiscal abattementSpecialMontant1, ParametreFiscal abattementSpecialSeuil1,
        ParametreFiscal abattementSpecialMontant2, ParametreFiscal abattementSpecialSeuil2,
        ParametreFiscal plafondPensionEnfantMajeur, ParametreFiscal coefficientPlafondEnfantMarieOuChargeDeFamille,
        ParametreArrondi arrondi)
    {
        ArgumentNullException.ThrowIfNull(tauxDeductionSalaires);
        ArgumentNullException.ThrowIfNull(minimumDeductionSalaires);
        ArgumentNullException.ThrowIfNull(plafondDeductionSalaires);
        ArgumentNullException.ThrowIfNull(tauxAbattementPensions);
        ArgumentNullException.ThrowIfNull(minimumAbattementPensions);
        ArgumentNullException.ThrowIfNull(plafondAbattementPensions);
        ArgumentNullException.ThrowIfNull(abattementSpecialMontant1);
        ArgumentNullException.ThrowIfNull(abattementSpecialSeuil1);
        ArgumentNullException.ThrowIfNull(abattementSpecialMontant2);
        ArgumentNullException.ThrowIfNull(abattementSpecialSeuil2);
        ArgumentNullException.ThrowIfNull(plafondPensionEnfantMajeur);
        ArgumentNullException.ThrowIfNull(coefficientPlafondEnfantMarieOuChargeDeFamille);
        ArgumentNullException.ThrowIfNull(arrondi);

        Taux(tauxDeductionSalaires, nameof(tauxDeductionSalaires));
        Taux(tauxAbattementPensions, nameof(tauxAbattementPensions));
        MinimumInferieurAuPlafond(minimumDeductionSalaires, plafondDeductionSalaires, nameof(minimumDeductionSalaires));
        MinimumInferieurAuPlafond(minimumAbattementPensions, plafondAbattementPensions, nameof(minimumAbattementPensions));
        Positif(abattementSpecialMontant1, nameof(abattementSpecialMontant1));
        Positif(abattementSpecialMontant2, nameof(abattementSpecialMontant2));
        Positif(abattementSpecialSeuil1, nameof(abattementSpecialSeuil1));
        Positif(plafondPensionEnfantMajeur, nameof(plafondPensionEnfantMajeur));
        if (abattementSpecialSeuil1.Valeur >= abattementSpecialSeuil2.Valeur)
        {
            throw new ArgumentException("Le seuil 1 de l'abattement spécial doit être inférieur au seuil 2.", nameof(abattementSpecialSeuil1));
        }

        if (abattementSpecialMontant2.Valeur >= abattementSpecialMontant1.Valeur)
        {
            throw new ArgumentException("Le montant 2 de l'abattement spécial doit être inférieur au montant 1.", nameof(abattementSpecialMontant2));
        }

        if (coefficientPlafondEnfantMarieOuChargeDeFamille.Valeur <= 1m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(coefficientPlafondEnfantMarieOuChargeDeFamille), coefficientPlafondEnfantMarieOuChargeDeFamille.Valeur,
                "Le coefficient de doublement doit être supérieur à 1.");
        }

        TauxDeductionSalaires = tauxDeductionSalaires;
        MinimumDeductionSalaires = minimumDeductionSalaires;
        PlafondDeductionSalaires = plafondDeductionSalaires;
        TauxAbattementPensions = tauxAbattementPensions;
        MinimumAbattementPensions = minimumAbattementPensions;
        PlafondAbattementPensions = plafondAbattementPensions;
        AbattementSpecialMontant1 = abattementSpecialMontant1;
        AbattementSpecialSeuil1 = abattementSpecialSeuil1;
        AbattementSpecialMontant2 = abattementSpecialMontant2;
        AbattementSpecialSeuil2 = abattementSpecialSeuil2;
        PlafondPensionEnfantMajeur = plafondPensionEnfantMajeur;
        CoefficientPlafondEnfantMarieOuChargeDeFamille = coefficientPlafondEnfantMarieOuChargeDeFamille;
        Arrondi = arrondi;
    }

    private static void Taux(ParametreFiscal taux, string nom)
    {
        if (taux.Valeur <= 0m || taux.Valeur >= 1m)
        {
            throw new ArgumentOutOfRangeException(nom, taux.Valeur, "Le taux doit être dans ]0 ; 1[.");
        }
    }

    private static void Positif(ParametreFiscal p, string nom)
    {
        if (p.Valeur <= 0m)
        {
            throw new ArgumentOutOfRangeException(nom, p.Valeur, "Le montant doit être strictement positif.");
        }
    }

    private static void MinimumInferieurAuPlafond(ParametreFiscal minimum, ParametreFiscal plafond, string nom)
    {
        Positif(minimum, nom);
        if (minimum.Valeur >= plafond.Valeur)
        {
            throw new ArgumentException("Le minimum doit être strictement inférieur au plafond.", nom);
        }
    }

    /// <summary>Taux de la déduction forfaitaire de 10 % sur les salaires (CGI art. 83 3°).</summary>
    public ParametreFiscal TauxDeductionSalaires { get; }

    /// <summary>Minimum de la déduction, par personne, limité au montant brut des salaires (509 € pour les revenus 2025).</summary>
    public ParametreFiscal MinimumDeductionSalaires { get; }

    /// <summary>Plafond de la déduction, par membre du foyer (14 555 € pour les revenus 2025).</summary>
    public ParametreFiscal PlafondDeductionSalaires { get; }

    /// <summary>Taux de l'abattement de 10 % sur les pensions (CGI art. 158 5 a).</summary>
    public ParametreFiscal TauxAbattementPensions { get; }

    /// <summary>Minimum de l'abattement par pensionné, limité au montant de la pension (454 € pour les revenus 2025).</summary>
    public ParametreFiscal MinimumAbattementPensions { get; }

    /// <summary>Plafond de l'abattement pour l'ensemble du foyer (4 439 € pour les revenus 2025).</summary>
    public ParametreFiscal PlafondAbattementPensions { get; }

    /// <summary>Abattement spécial (CGI art. 157 bis) si le revenu net global n'excède pas le seuil 1 (2 822 €).</summary>
    public ParametreFiscal AbattementSpecialMontant1 { get; }

    /// <summary>Seuil 1, inclus (17 670 €).</summary>
    public ParametreFiscal AbattementSpecialSeuil1 { get; }

    /// <summary>Abattement spécial si le revenu net global est supérieur au seuil 1 sans excéder le seuil 2 (1 411 €).</summary>
    public ParametreFiscal AbattementSpecialMontant2 { get; }

    /// <summary>Seuil 2, inclus (28 430 €).</summary>
    public ParametreFiscal AbattementSpecialSeuil2 { get; }

    /// <summary>Plafond de la pension déductible par enfant majeur (CGI art. 156 II 2°, 196 B).</summary>
    public ParametreFiscal PlafondPensionEnfantMajeur { get; }

    /// <summary>Coefficient du plafond pour un enfant marié ou chargé de famille (« cette limite est doublée »).</summary>
    public ParametreFiscal CoefficientPlafondEnfantMarieOuChargeDeFamille { get; }

    /// <summary>Arrondi du revenu imposable et de ses éléments : euro le plus proche, 0,50 compté pour 1 (CGI art. 193).</summary>
    public ParametreArrondi Arrondi { get; }
}
