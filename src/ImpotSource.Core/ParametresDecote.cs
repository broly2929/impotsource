using System;

namespace ImpotSource.Core;

/// <summary>
/// Paramètres de la décote (CGI art. 197 I-4 a) : forfaits et coefficient. Aucun seuil : les seuils d'application
/// de la brochure (1 982 € / 3 277 €) se déduisent de forfait / coefficient. Chaque valeur porte sa source.
/// </summary>
public sealed record ParametresDecote
{
    public ParametresDecote(
        ParametreFiscal forfaitPersonneSeule,
        ParametreFiscal forfaitImpositionCommune,
        ParametreFiscal coefficient,
        ParametreArrondi arrondi)
    {
        ArgumentNullException.ThrowIfNull(forfaitPersonneSeule);
        ArgumentNullException.ThrowIfNull(forfaitImpositionCommune);
        ArgumentNullException.ThrowIfNull(coefficient);
        ArgumentNullException.ThrowIfNull(arrondi);
        if (forfaitPersonneSeule.Valeur <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(forfaitPersonneSeule), forfaitPersonneSeule.Valeur, "Le forfait doit être strictement positif.");
        }

        if (forfaitImpositionCommune.Valeur <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(forfaitImpositionCommune), forfaitImpositionCommune.Valeur, "Le forfait doit être strictement positif.");
        }

        if (coefficient.Valeur <= 0m || coefficient.Valeur > 1m)
        {
            throw new ArgumentOutOfRangeException(nameof(coefficient), coefficient.Valeur, "Le coefficient doit être dans ]0 ; 1].");
        }

        ForfaitPersonneSeule = forfaitPersonneSeule;
        ForfaitImpositionCommune = forfaitImpositionCommune;
        Coefficient = coefficient;
        Arrondi = arrondi;
    }

    /// <summary>Forfait pour un célibataire, divorcé ou veuf (897 € pour les revenus 2025).</summary>
    public ParametreFiscal ForfaitPersonneSeule { get; }

    /// <summary>Forfait pour les contribuables soumis à imposition commune : mariés ou pacsés (1 483 € pour les revenus 2025).</summary>
    public ParametreFiscal ForfaitImpositionCommune { get; }

    /// <summary>Coefficient appliqué à l'impôt (45,25 %).</summary>
    public ParametreFiscal Coefficient { get; }

    /// <summary>Arrondi de l'impôt après décote (CGI art. 1657, 1).</summary>
    public ParametreArrondi Arrondi { get; }
}
