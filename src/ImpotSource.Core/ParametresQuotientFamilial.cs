using System;

namespace ImpotSource.Core;

/// <summary>
/// Paramètres du quotient familial et de son plafonnement (CGI art. 194, 195 et 197 I-2) pour un millésime,
/// avec le barème (CGI art. 197 I-1) qu'ils utilisent. Chaque valeur porte sa source.
/// </summary>
public sealed record ParametresQuotientFamilial
{
    public ParametresQuotientFamilial(
        ParametresBareme bareme,
        ParametreFiscal partsCelibataireDivorceVeuf,
        ParametreFiscal partsMarieOuPacse,
        ParametreFiscal majorationEnfantRang1Et2,
        ParametreFiscal majorationEnfantRang3EtPlus,
        ParametreFiscal coefficientResidenceAlternee,
        ParametreFiscal demiPartEnfantInvalide,
        ParametreFiscal partSupplementaireVeuf,
        ParametreFiscal majorationCaseT,
        ParametreFiscal majorationCaseTResidenceAlterneeSeule,
        ParametreFiscal demiPartArticle195,
        ParametreFiscal plafondDemiPart,
        ParametreFiscal plafondParentIsolePremierePart,
        ParametreFiscal plafondCaseL,
        ParametreFiscal reductionDemiPartInvaliditeAncienCombattant,
        ParametreFiscal reductionVeufAvecEnfants)
    {
        ArgumentNullException.ThrowIfNull(bareme);
        ArgumentNullException.ThrowIfNull(partsCelibataireDivorceVeuf);
        ArgumentNullException.ThrowIfNull(partsMarieOuPacse);
        ArgumentNullException.ThrowIfNull(majorationEnfantRang1Et2);
        ArgumentNullException.ThrowIfNull(majorationEnfantRang3EtPlus);
        ArgumentNullException.ThrowIfNull(coefficientResidenceAlternee);
        ArgumentNullException.ThrowIfNull(demiPartEnfantInvalide);
        ArgumentNullException.ThrowIfNull(partSupplementaireVeuf);
        ArgumentNullException.ThrowIfNull(majorationCaseT);
        ArgumentNullException.ThrowIfNull(majorationCaseTResidenceAlterneeSeule);
        ArgumentNullException.ThrowIfNull(demiPartArticle195);
        ArgumentNullException.ThrowIfNull(plafondDemiPart);
        ArgumentNullException.ThrowIfNull(plafondParentIsolePremierePart);
        ArgumentNullException.ThrowIfNull(plafondCaseL);
        ArgumentNullException.ThrowIfNull(reductionDemiPartInvaliditeAncienCombattant);
        ArgumentNullException.ThrowIfNull(reductionVeufAvecEnfants);

        Positif(partsCelibataireDivorceVeuf, nameof(partsCelibataireDivorceVeuf));
        Positif(partsMarieOuPacse, nameof(partsMarieOuPacse));
        if (coefficientResidenceAlternee.Valeur <= 0m || coefficientResidenceAlternee.Valeur > 1m)
        {
            throw new ArgumentOutOfRangeException(nameof(coefficientResidenceAlternee), coefficientResidenceAlternee.Valeur, "Le coefficient doit être dans ]0 ; 1].");
        }

        PositifOuNul(majorationEnfantRang1Et2, nameof(majorationEnfantRang1Et2));
        PositifOuNul(majorationEnfantRang3EtPlus, nameof(majorationEnfantRang3EtPlus));
        PositifOuNul(demiPartEnfantInvalide, nameof(demiPartEnfantInvalide));
        PositifOuNul(partSupplementaireVeuf, nameof(partSupplementaireVeuf));
        PositifOuNul(majorationCaseT, nameof(majorationCaseT));
        PositifOuNul(majorationCaseTResidenceAlterneeSeule, nameof(majorationCaseTResidenceAlterneeSeule));
        PositifOuNul(demiPartArticle195, nameof(demiPartArticle195));
        PositifOuNul(plafondDemiPart, nameof(plafondDemiPart));
        PositifOuNul(plafondParentIsolePremierePart, nameof(plafondParentIsolePremierePart));
        PositifOuNul(plafondCaseL, nameof(plafondCaseL));
        PositifOuNul(reductionDemiPartInvaliditeAncienCombattant, nameof(reductionDemiPartInvaliditeAncienCombattant));
        PositifOuNul(reductionVeufAvecEnfants, nameof(reductionVeufAvecEnfants));

        Bareme = bareme;
        PartsCelibataireDivorceVeuf = partsCelibataireDivorceVeuf;
        PartsMarieOuPacse = partsMarieOuPacse;
        MajorationEnfantRang1Et2 = majorationEnfantRang1Et2;
        MajorationEnfantRang3EtPlus = majorationEnfantRang3EtPlus;
        CoefficientResidenceAlternee = coefficientResidenceAlternee;
        DemiPartEnfantInvalide = demiPartEnfantInvalide;
        PartSupplementaireVeuf = partSupplementaireVeuf;
        MajorationCaseT = majorationCaseT;
        MajorationCaseTResidenceAlterneeSeule = majorationCaseTResidenceAlterneeSeule;
        DemiPartArticle195 = demiPartArticle195;
        PlafondDemiPart = plafondDemiPart;
        PlafondParentIsolePremierePart = plafondParentIsolePremierePart;
        PlafondCaseL = plafondCaseL;
        ReductionDemiPartInvaliditeAncienCombattant = reductionDemiPartInvaliditeAncienCombattant;
        ReductionVeufAvecEnfants = reductionVeufAvecEnfants;
    }

    private static void Positif(ParametreFiscal p, string nom)
    {
        if (p.Valeur <= 0m)
        {
            throw new ArgumentOutOfRangeException(nom, p.Valeur, "La valeur doit être strictement positive.");
        }
    }

    private static void PositifOuNul(ParametreFiscal p, string nom)
    {
        if (p.Valeur < 0m)
        {
            throw new ArgumentOutOfRangeException(nom, p.Valeur, "La valeur ne peut pas être négative.");
        }
    }

    public ParametresBareme Bareme { get; }

    /// <summary>Parts de base d'un célibataire, divorcé ou veuf (CGI art. 194 I).</summary>
    public ParametreFiscal PartsCelibataireDivorceVeuf { get; }

    /// <summary>Parts de base d'un couple marié ou pacsé (CGI art. 194 I).</summary>
    public ParametreFiscal PartsMarieOuPacse { get; }

    /// <summary>Majoration par enfant à charge exclusive des rangs 1 et 2.</summary>
    public ParametreFiscal MajorationEnfantRang1Et2 { get; }

    /// <summary>Majoration par enfant à charge exclusive à partir du rang 3.</summary>
    public ParametreFiscal MajorationEnfantRang3EtPlus { get; }

    /// <summary>Coefficient appliqué à la majoration d'un enfant en résidence alternée (la moitié).</summary>
    public ParametreFiscal CoefficientResidenceAlternee { get; }

    /// <summary>Demi-part d'un enfant invalide à charge exclusive (CGI art. 195-2) ; moitié en résidence alternée.</summary>
    public ParametreFiscal DemiPartEnfantInvalide { get; }

    /// <summary>Part supplémentaire du veuf ayant un enfant à charge (CGI art. 194 I).</summary>
    public ParametreFiscal PartSupplementaireVeuf { get; }

    /// <summary>Majoration du parent isolé, case T, avec au moins un enfant à charge exclusive (CGI art. 194 II).</summary>
    public ParametreFiscal MajorationCaseT { get; }

    /// <summary>Majoration case T avec un seul enfant, en résidence alternée, sans enfant à charge exclusive.</summary>
    public ParametreFiscal MajorationCaseTResidenceAlterneeSeule { get; }

    /// <summary>Demi-part des cas de l'article 195 (1, 3, 4, 5, 6) : case L, invalidité, ancien combattant.</summary>
    public ParametreFiscal DemiPartArticle195 { get; }

    /// <summary>Plafond de l'avantage par demi-part supplémentaire (CGI art. 197 I-2, 1er alinéa) ; moitié par quart.</summary>
    public ParametreFiscal PlafondDemiPart { get; }

    /// <summary>Plafond du parent isolé pour la première part supplémentaire (CGI art. 197 I-2, 2e alinéa).</summary>
    public ParametreFiscal PlafondParentIsolePremierePart { get; }

    /// <summary>Plafond de la demi-part de la case L (CGI art. 197 I-2, 3e alinéa).</summary>
    public ParametreFiscal PlafondCaseL { get; }

    /// <summary>Réduction complémentaire par demi-part d'invalidité ou d'ancien combattant (CGI art. 197 I-2, 4e alinéa) ; moitié par quart.</summary>
    public ParametreFiscal ReductionDemiPartInvaliditeAncienCombattant { get; }

    /// <summary>Réduction complémentaire du veuf avec enfants (CGI art. 197 I-2, 5e alinéa).</summary>
    public ParametreFiscal ReductionVeufAvecEnfants { get; }
}
