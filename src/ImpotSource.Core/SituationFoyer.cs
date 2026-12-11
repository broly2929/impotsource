using System;

namespace ImpotSource.Core;

/// <summary>
/// Condition personnelle ouvrant droit à une demi-part (CGI art. 195) pour un membre du foyer.
/// Invalidité : 195-1 c, d, d bis, 195-3, 195-4, 195-5 ; ancien combattant : 195-1 f, 195-6.
/// </summary>
public enum ConditionPersonnelle
{
    Aucune,
    Invalidite,
    AncienCombattant,
}

public enum SituationFamiliale
{
    Celibataire,
    Divorce,
    /// <summary>Marié ou pacsé.</summary>
    Marie,
    Veuf,
}

/// <summary>Situation de famille du foyer pour le calcul du nombre de parts.</summary>
public sealed record SituationFoyer
{
    public SituationFoyer(
        SituationFamiliale situation,
        int enfantsExclusifs = 0,
        int enfantsResidenceAlternee = 0,
        int invalidesExclusifs = 0,
        int invalidesResidenceAlternee = 0,
        bool caseT = false,
        bool caseL = false,
        ConditionPersonnelle conditionDeclarant = ConditionPersonnelle.Aucune,
        ConditionPersonnelle conditionConjoint = ConditionPersonnelle.Aucune,
        int enfantsMajeursRattaches = 0)
    {
        if (!Enum.IsDefined(situation))
        {
            throw new ArgumentOutOfRangeException(nameof(situation), situation, "Situation familiale inconnue.");
        }

        Negatif(enfantsExclusifs, nameof(enfantsExclusifs));
        Negatif(enfantsResidenceAlternee, nameof(enfantsResidenceAlternee));
        Negatif(invalidesExclusifs, nameof(invalidesExclusifs));
        Negatif(invalidesResidenceAlternee, nameof(invalidesResidenceAlternee));
        Negatif(enfantsMajeursRattaches, nameof(enfantsMajeursRattaches));
        if (invalidesExclusifs > enfantsExclusifs)
        {
            throw new ArgumentException("Plus d'enfants invalides à charge exclusive que d'enfants à charge exclusive.", nameof(invalidesExclusifs));
        }

        if (invalidesResidenceAlternee > enfantsResidenceAlternee)
        {
            throw new ArgumentException("Plus d'enfants invalides en résidence alternée que d'enfants en résidence alternée.", nameof(invalidesResidenceAlternee));
        }

        // Un enfant majeur rattaché célibataire sans enfant (case J) compte comme un enfant à charge pour les cases T et L (J51, D61 : brochure IR 2026, SF p. 77, 79).
        var enfants = enfantsExclusifs + enfantsResidenceAlternee + enfantsMajeursRattaches;
        if (caseT && (situation is SituationFamiliale.Marie or SituationFamiliale.Veuf))
        {
            throw new ArgumentException("La case T est réservée aux célibataires et divorcés vivant seuls.", nameof(caseT));
        }

        if (caseT && enfants == 0)
        {
            throw new ArgumentException("La case T suppose au moins un enfant à charge.", nameof(caseT));
        }

        if (caseL && situation == SituationFamiliale.Marie)
        {
            throw new ArgumentException("La case L ne concerne pas les couples mariés ou pacsés.", nameof(caseL));
        }

        if (caseL && enfants > 0)
        {
            throw new ArgumentException("La case L suppose l'absence d'enfant à charge (CGI art. 195-1).", nameof(caseL));
        }

        if (!Enum.IsDefined(conditionDeclarant) || !Enum.IsDefined(conditionConjoint))
        {
            throw new ArgumentOutOfRangeException(
                Enum.IsDefined(conditionDeclarant) ? nameof(conditionConjoint) : nameof(conditionDeclarant), "Condition personnelle inconnue.");
        }

        if (conditionConjoint != ConditionPersonnelle.Aucune && situation != SituationFamiliale.Marie)
        {
            throw new ArgumentException("L'invalidité du conjoint suppose un couple marié ou pacsé.", nameof(conditionConjoint));
        }

        Situation = situation;
        EnfantsExclusifs = enfantsExclusifs;
        EnfantsResidenceAlternee = enfantsResidenceAlternee;
        InvalidesExclusifs = invalidesExclusifs;
        InvalidesResidenceAlternee = invalidesResidenceAlternee;
        CaseT = caseT;
        CaseL = caseL;
        ConditionDeclarant = conditionDeclarant;
        ConditionConjoint = conditionConjoint;
        EnfantsMajeursRattaches = enfantsMajeursRattaches;
    }

    private static void Negatif(int valeur, string nom)
    {
        if (valeur < 0)
        {
            throw new ArgumentOutOfRangeException(nom, valeur, "Le nombre ne peut pas être négatif.");
        }
    }

    public SituationFamiliale Situation { get; }
    public int EnfantsExclusifs { get; }
    public int EnfantsResidenceAlternee { get; }
    public int InvalidesExclusifs { get; }
    public int InvalidesResidenceAlternee { get; }
    public bool CaseT { get; }
    public bool CaseL { get; }
    public ConditionPersonnelle ConditionDeclarant { get; }
    public ConditionPersonnelle ConditionConjoint { get; }

    /// <summary>Enfants majeurs rattachés célibataires sans enfant (case J, 0DJ) : rang commun avec les enfants à charge exclusive, avant la résidence alternée (J51, D61). Le détail (âges, revenus) est dans <see cref="Foyer.EnfantsRattaches"/>.</summary>
    public int EnfantsMajeursRattaches { get; }
}
