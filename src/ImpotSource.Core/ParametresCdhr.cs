using System;

namespace ImpotSource.Core;

/// <summary>
/// Paramètres de la contribution différentielle sur les hauts revenus (CGI art. 224, version applicable aux revenus 2025).
/// Chaque valeur porte sa source.
/// </summary>
public sealed record ParametresCdhr
{
    public ParametresCdhr(
        ParametreFiscal seuilPersonneSeule,
        ParametreFiscal seuilImpositionCommune,
        ParametreFiscal tauxMinimal,
        ParametreFiscal majorationPersonneACharge,
        ParametreFiscal majorationImpositionCommune,
        ParametreFiscal plafondDecotePersonneSeule,
        ParametreFiscal plafondDecoteImpositionCommune,
        ParametreFiscal coefficientDecote,
        ParametreArrondi arrondi)
    {
        ArgumentNullException.ThrowIfNull(seuilPersonneSeule);
        ArgumentNullException.ThrowIfNull(seuilImpositionCommune);
        ArgumentNullException.ThrowIfNull(tauxMinimal);
        ArgumentNullException.ThrowIfNull(majorationPersonneACharge);
        ArgumentNullException.ThrowIfNull(majorationImpositionCommune);
        ArgumentNullException.ThrowIfNull(plafondDecotePersonneSeule);
        ArgumentNullException.ThrowIfNull(plafondDecoteImpositionCommune);
        ArgumentNullException.ThrowIfNull(coefficientDecote);
        ArgumentNullException.ThrowIfNull(arrondi);
        if (seuilPersonneSeule.Valeur < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(seuilPersonneSeule), seuilPersonneSeule.Valeur, "Le seuil ne peut pas être négatif.");
        }

        if (seuilImpositionCommune.Valeur < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(seuilImpositionCommune), seuilImpositionCommune.Valeur, "Le seuil ne peut pas être négatif.");
        }

        if (tauxMinimal.Valeur <= 0m || tauxMinimal.Valeur > 1m)
        {
            throw new ArgumentOutOfRangeException(nameof(tauxMinimal), tauxMinimal.Valeur, "Le taux doit être dans ]0 ; 1].");
        }

        if (majorationPersonneACharge.Valeur < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(majorationPersonneACharge), majorationPersonneACharge.Valeur, "La majoration ne peut pas être négative.");
        }

        if (majorationImpositionCommune.Valeur < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(majorationImpositionCommune), majorationImpositionCommune.Valeur, "La majoration ne peut pas être négative.");
        }

        if (plafondDecotePersonneSeule.Valeur <= seuilPersonneSeule.Valeur)
        {
            throw new ArgumentException("Le plafond de la décote doit dépasser le seuil (personne seule).", nameof(plafondDecotePersonneSeule));
        }

        if (plafondDecoteImpositionCommune.Valeur <= seuilImpositionCommune.Valeur)
        {
            throw new ArgumentException("Le plafond de la décote doit dépasser le seuil (imposition commune).", nameof(plafondDecoteImpositionCommune));
        }

        if (coefficientDecote.Valeur <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(coefficientDecote), coefficientDecote.Valeur, "Le coefficient doit être strictement positif.");
        }

        SeuilPersonneSeule = seuilPersonneSeule;
        SeuilImpositionCommune = seuilImpositionCommune;
        TauxMinimal = tauxMinimal;
        MajorationPersonneACharge = majorationPersonneACharge;
        MajorationImpositionCommune = majorationImpositionCommune;
        PlafondDecotePersonneSeule = plafondDecotePersonneSeule;
        PlafondDecoteImpositionCommune = plafondDecoteImpositionCommune;
        CoefficientDecote = coefficientDecote;
        Arrondi = arrondi;
    }

    private ParametresCdhr(SourceFiscale sourceSansObjet, ParametreArrondi arrondi)
    {
        SourceSansObjet = sourceSansObjet;
        var sansValeur = new ParametreFiscal(0m, sourceSansObjet);
        SeuilPersonneSeule = sansValeur;
        SeuilImpositionCommune = sansValeur;
        TauxMinimal = sansValeur;
        MajorationPersonneACharge = sansValeur;
        MajorationImpositionCommune = sansValeur;
        PlafondDecotePersonneSeule = sansValeur;
        PlafondDecoteImpositionCommune = sansValeur;
        CoefficientDecote = sansValeur;
        Arrondi = arrondi;
    }

    /// <summary>
    /// Millésime sans CDHR (revenus 2024 : la contribution s'applique à l'imposition des revenus de l'année 2025, loi n° 2025-127 art. 10 IV A) : aucune contribution n'est calculée.
    /// Toutes les valeurs sont à 0 et portent <paramref name="source"/> comme source.
    /// </summary>
    public static ParametresCdhr SansObjet(SourceFiscale source, ParametreArrondi arrondi)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(arrondi);
        return new ParametresCdhr(source, arrondi);
    }

    /// <summary>Faux si la CDHR est sans objet pour le millésime (<see cref="SansObjet"/>).</summary>
    public bool Applicable => SourceSansObjet is null;

    /// <summary>Source de la déclaration « sans objet » (loi qui fixe la première année d'application) ; null si la CDHR s'applique.</summary>
    public SourceFiscale? SourceSansObjet { get; }

    /// <summary>Revenu au-delà duquel la CDHR s'applique (« dépasse »), personne seule : 250 000 € (224 I).</summary>
    public ParametreFiscal SeuilPersonneSeule { get; }

    /// <summary>Idem en imposition commune : 500 000 € (224 I).</summary>
    public ParametreFiscal SeuilImpositionCommune { get; }

    /// <summary>Taux minimal d'imposition : 20 % (224 III 1°).</summary>
    public ParametreFiscal TauxMinimal { get; }

    /// <summary>Majoration du montant déduit par personne à charge : 1 500 € (224 III 2°).</summary>
    public ParametreFiscal MajorationPersonneACharge { get; }

    /// <summary>Majoration du montant déduit en imposition commune : 12 500 € (224 III 2°).</summary>
    public ParametreFiscal MajorationImpositionCommune { get; }

    /// <summary>Revenu jusqu'à (inclus) duquel la décote CDHR s'applique, personne seule : 330 000 € (224 V).</summary>
    public ParametreFiscal PlafondDecotePersonneSeule { get; }

    /// <summary>Idem en imposition commune : 660 000 € (224 V).</summary>
    public ParametreFiscal PlafondDecoteImpositionCommune { get; }

    /// <summary>Coefficient de la décote CDHR : 0,825 (224 V).</summary>
    public ParametreFiscal CoefficientDecote { get; }

    /// <summary>Arrondi de la contribution (inférence art. 1657, 1, non sourcée explicitement).</summary>
    public ParametreArrondi Arrondi { get; }
}
