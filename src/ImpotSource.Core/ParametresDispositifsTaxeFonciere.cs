using System;

namespace ImpotSource.Core;

/// <summary>
/// Paramètres des dispositifs personnels de la taxe foncière sur les propriétés bâties 2026 (jalon J27, D49) : date d'appréciation des conditions, âges des art. 1391 et 1391 B, dégrèvement de
/// 100 €, seuils de l'art. 1417 (I : conditions des art. 1391 et 1391 B ; II : mention de l'art. 1391 B ter) et fractions du maintien (art. 1390, II, 2° ; 1391, II, 2°). Seuils de la métropole.
/// La date d'appréciation est saisie au format AAAAMMJJ (20260101). Les fractions du maintien sont exprimées en numérateur et dénominateur (2/3, 1/3) : aucun tiers arrondi dans un fichier.
/// </summary>
public sealed record ParametresDispositifsTaxeFonciere
{
    public ParametresDispositifsTaxeFonciere(
        ParametreFiscal dateAppreciation, ParametreFiscal ageExoneration1391, ParametreFiscal ageDegrevement1391B, ParametreFiscal degrevement1391B,
        ParametreFiscal seuil1417PremierePart, ParametreFiscal seuil1417DemiPart, ParametreFiscal seuil1417QuartDePart,
        ParametreFiscal seuil1417IIBase, ParametreFiscal seuil1417IIPremiereDemiPart, ParametreFiscal seuil1417IIDemiPartSuivante,
        ParametreFiscal seuil1417IIPremierQuart, ParametreFiscal seuil1417IIQuartSuivant,
        ParametreFiscal maintienDenominateur, ParametreFiscal maintienAbattementAnnee3, ParametreFiscal maintienAbattementAnnee4)
    {
        ArgumentNullException.ThrowIfNull(dateAppreciation);
        DateAppreciation = DateDepuisEntier(dateAppreciation.Valeur);
        DateAppreciationParametre = dateAppreciation;
        AgeExoneration1391 = ValidationParametres.StrictementPositif(ageExoneration1391, nameof(ageExoneration1391));
        AgeDegrevement1391B = ValidationParametres.StrictementPositif(ageDegrevement1391B, nameof(ageDegrevement1391B));
        if (AgeDegrevement1391B.Valeur >= AgeExoneration1391.Valeur)
        {
            throw new ArgumentException("L'âge du dégrèvement doit être inférieur à l'âge de l'exonération.", nameof(ageDegrevement1391B));
        }

        Degrevement1391B = ValidationParametres.StrictementPositif(degrevement1391B, nameof(degrevement1391B));
        Seuil1417PremierePart = ValidationParametres.StrictementPositif(seuil1417PremierePart, nameof(seuil1417PremierePart));
        Seuil1417DemiPart = ValidationParametres.StrictementPositif(seuil1417DemiPart, nameof(seuil1417DemiPart));
        Seuil1417QuartDePart = ValidationParametres.StrictementPositif(seuil1417QuartDePart, nameof(seuil1417QuartDePart));
        if (Seuil1417QuartDePart.Valeur * 2m != Seuil1417DemiPart.Valeur)
        {
            throw new ArgumentException("La majoration d'un quart de part doit être la moitié de celle d'une demi-part (CGI art. 1417, III).", nameof(seuil1417QuartDePart));
        }

        Seuil1417IIBase = ValidationParametres.StrictementPositif(seuil1417IIBase, nameof(seuil1417IIBase));
        Seuil1417IIPremiereDemiPart = ValidationParametres.StrictementPositif(seuil1417IIPremiereDemiPart, nameof(seuil1417IIPremiereDemiPart));
        Seuil1417IIDemiPartSuivante = ValidationParametres.StrictementPositif(seuil1417IIDemiPartSuivante, nameof(seuil1417IIDemiPartSuivante));
        Seuil1417IIPremierQuart = ValidationParametres.StrictementPositif(seuil1417IIPremierQuart, nameof(seuil1417IIPremierQuart));
        Seuil1417IIQuartSuivant = ValidationParametres.StrictementPositif(seuil1417IIQuartSuivant, nameof(seuil1417IIQuartSuivant));
        MaintienDenominateur = ValidationParametres.StrictementPositif(maintienDenominateur, nameof(maintienDenominateur));
        MaintienAbattementAnnee3 = FractionPropre(maintienAbattementAnnee3, maintienDenominateur, nameof(maintienAbattementAnnee3));
        MaintienAbattementAnnee4 = FractionPropre(maintienAbattementAnnee4, maintienDenominateur, nameof(maintienAbattementAnnee4));
        if (MaintienAbattementAnnee3.Valeur <= MaintienAbattementAnnee4.Valeur)
        {
            throw new ArgumentException("L'abattement de la troisième année doit dépasser celui de la quatrième.", nameof(maintienAbattementAnnee3));
        }
    }

    private static ParametreFiscal FractionPropre(ParametreFiscal numerateur, ParametreFiscal denominateur, string nom)
    {
        ArgumentNullException.ThrowIfNull(numerateur, nom);
        if (numerateur.Valeur <= 0m || numerateur.Valeur >= denominateur.Valeur)
        {
            throw new ArgumentOutOfRangeException(nom, numerateur.Valeur, "La fraction doit être strictement comprise entre 0 et 1.");
        }

        return numerateur;
    }

    private static DateOnly DateDepuisEntier(decimal valeur)
    {
        if (valeur != decimal.Truncate(valeur) || valeur < 10101m || valeur > 99991231m)
        {
            throw new ArgumentException("La date d'appréciation doit être au format AAAAMMJJ.", nameof(valeur));
        }

        var n = (int)valeur;
        var annee = n / 10000;
        var mois = n / 100 % 100;
        var jour = n % 100;
        if (mois is < 1 or > 12 || jour < 1 || jour > DateTime.DaysInMonth(annee, mois))
        {
            throw new ArgumentException("La date d'appréciation n'est pas une date valide (AAAAMMJJ).", nameof(valeur));
        }

        return new DateOnly(annee, mois, jour);
    }

    /// <summary>Date d'appréciation des conditions d'âge et de situation : 1er janvier de l'année d'imposition (BOI-IF-TFB-10-30-20160706 § 10).</summary>
    public DateOnly DateAppreciation { get; }

    /// <summary>Paramètre source de la date d'appréciation (valeur AAAAMMJJ).</summary>
    public ParametreFiscal DateAppreciationParametre { get; }

    /// <summary>Âge dépassé pour l'exonération de l'art. 1391, I : plus de 75 ans.</summary>
    public ParametreFiscal AgeExoneration1391 { get; }

    /// <summary>Âge dépassé pour le dégrèvement de l'art. 1391 B : plus de 65 ans (et 75 ans au plus).</summary>
    public ParametreFiscal AgeDegrevement1391B { get; }

    /// <summary>Dégrèvement de l'art. 1391 B : 100 €.</summary>
    public ParametreFiscal Degrevement1391B { get; }

    /// <summary>Art. 1417, I : revenu pour la première part.</summary>
    public ParametreFiscal Seuil1417PremierePart { get; }

    /// <summary>Art. 1417, I : majoration par demi-part supplémentaire.</summary>
    public ParametreFiscal Seuil1417DemiPart { get; }

    /// <summary>Art. 1417, I et III : majoration par quart de part (moitié de la demi-part).</summary>
    public ParametreFiscal Seuil1417QuartDePart { get; }

    /// <summary>Art. 1417, II : revenu pour la première part (mention de l'art. 1391 B ter).</summary>
    public ParametreFiscal Seuil1417IIBase { get; }

    public ParametreFiscal Seuil1417IIPremiereDemiPart { get; }

    public ParametreFiscal Seuil1417IIDemiPartSuivante { get; }

    public ParametreFiscal Seuil1417IIPremierQuart { get; }

    public ParametreFiscal Seuil1417IIQuartSuivant { get; }

    /// <summary>Dénominateur commun des fractions du maintien (3).</summary>
    public ParametreFiscal MaintienDenominateur { get; }

    /// <summary>Numérateur de l'abattement de la troisième année (2 : deux tiers).</summary>
    public ParametreFiscal MaintienAbattementAnnee3 { get; }

    /// <summary>Numérateur de l'abattement de la quatrième année (1 : un tiers).</summary>
    public ParametreFiscal MaintienAbattementAnnee4 { get; }
}
