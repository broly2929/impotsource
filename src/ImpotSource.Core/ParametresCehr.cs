using System;

namespace ImpotSource.Core;

/// <summary>
/// Paramètres de la contribution exceptionnelle sur les hauts revenus (CGI art. 223 sexies I-1 et II-1) : barème à deux
/// taux selon l'imposition (personne seule ou commune) et coefficient du lissage. Chaque valeur porte sa source.
/// </summary>
public sealed record ParametresCehr
{
    public ParametresCehr(
        ParametreFiscal seuilTranche1PersonneSeule,
        ParametreFiscal seuilTranche2PersonneSeule,
        ParametreFiscal seuilTranche1ImpositionCommune,
        ParametreFiscal seuilTranche2ImpositionCommune,
        ParametreFiscal tauxTranche1,
        ParametreFiscal tauxTranche2,
        ParametreFiscal coefficientLissage,
        ParametreArrondi arrondi)
    {
        ArgumentNullException.ThrowIfNull(seuilTranche1PersonneSeule);
        ArgumentNullException.ThrowIfNull(seuilTranche2PersonneSeule);
        ArgumentNullException.ThrowIfNull(seuilTranche1ImpositionCommune);
        ArgumentNullException.ThrowIfNull(seuilTranche2ImpositionCommune);
        ArgumentNullException.ThrowIfNull(tauxTranche1);
        ArgumentNullException.ThrowIfNull(tauxTranche2);
        ArgumentNullException.ThrowIfNull(coefficientLissage);
        ArgumentNullException.ThrowIfNull(arrondi);
        if (seuilTranche1PersonneSeule.Valeur < 0m || seuilTranche2PersonneSeule.Valeur <= seuilTranche1PersonneSeule.Valeur)
        {
            throw new ArgumentException("Les seuils de la personne seule doivent vérifier 0 ≤ tranche 1 < tranche 2.", nameof(seuilTranche2PersonneSeule));
        }

        if (seuilTranche1ImpositionCommune.Valeur < 0m || seuilTranche2ImpositionCommune.Valeur <= seuilTranche1ImpositionCommune.Valeur)
        {
            throw new ArgumentException("Les seuils de l'imposition commune doivent vérifier 0 ≤ tranche 1 < tranche 2.", nameof(seuilTranche2ImpositionCommune));
        }

        Taux(tauxTranche1, nameof(tauxTranche1));
        Taux(tauxTranche2, nameof(tauxTranche2));
        if (coefficientLissage.Valeur < 1m)
        {
            throw new ArgumentOutOfRangeException(nameof(coefficientLissage), coefficientLissage.Valeur, "Le coefficient de lissage doit être au moins 1.");
        }

        SeuilTranche1PersonneSeule = seuilTranche1PersonneSeule;
        SeuilTranche2PersonneSeule = seuilTranche2PersonneSeule;
        SeuilTranche1ImpositionCommune = seuilTranche1ImpositionCommune;
        SeuilTranche2ImpositionCommune = seuilTranche2ImpositionCommune;
        TauxTranche1 = tauxTranche1;
        TauxTranche2 = tauxTranche2;
        CoefficientLissage = coefficientLissage;
        Arrondi = arrondi;
    }

    private static void Taux(ParametreFiscal p, string nom)
    {
        if (p.Valeur < 0m || p.Valeur > 1m)
        {
            throw new ArgumentOutOfRangeException(nom, p.Valeur, "Le taux doit être compris entre 0 et 1.");
        }
    }

    /// <summary>Début de la 1re tranche (3 %) pour une personne seule : 250 000 € ; seuil des revenus N-1 et N-2 du lissage.</summary>
    public ParametreFiscal SeuilTranche1PersonneSeule { get; }

    /// <summary>Début de la 2e tranche (4 %) pour une personne seule : 500 000 €.</summary>
    public ParametreFiscal SeuilTranche2PersonneSeule { get; }

    /// <summary>Début de la 1re tranche (3 %) en imposition commune : 500 000 € ; seuil des revenus N-1 et N-2 du lissage.</summary>
    public ParametreFiscal SeuilTranche1ImpositionCommune { get; }

    /// <summary>Début de la 2e tranche (4 %) en imposition commune : 1 000 000 €.</summary>
    public ParametreFiscal SeuilTranche2ImpositionCommune { get; }

    /// <summary>Taux de la 1re tranche : 3 %.</summary>
    public ParametreFiscal TauxTranche1 { get; }

    /// <summary>Taux de la 2e tranche : 4 %.</summary>
    public ParametreFiscal TauxTranche2 { get; }

    /// <summary>Coefficient du lissage : le revenu N doit être au moins égal à 1,5 fois la moyenne N-1 / N-2.</summary>
    public ParametreFiscal CoefficientLissage { get; }

    /// <summary>Arrondi de la contribution (inférence art. 1657, 1, non sourcée explicitement).</summary>
    public ParametreArrondi Arrondi { get; }
}
