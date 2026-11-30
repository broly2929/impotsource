namespace ImpotSource.Presentation;

/// <summary>Type d'un champ de saisie : la vue choisit un gabarit par type (montant, entier, année, case à cocher, situation).</summary>
public enum TypeChamp
{
    /// <summary>Montant en euros entiers, positif ou nul.</summary>
    Montant,

    /// <summary>Nombre entier (enfants, personnes, ascendants).</summary>
    Entier,

    /// <summary>Année de naissance.</summary>
    Annee,

    /// <summary>Case à cocher.</summary>
    Case,

    /// <summary>Situation de famille : M ou O (couple), C, D, V.</summary>
    Situation,
}

/// <summary>Section de l'interface (SPEC § 5) dans laquelle un champ est présenté.</summary>
public enum SectionSaisie
{
    Foyer,
    Revenus,

    /// <summary>Cases de location meublée non professionnelle de la 2042 C PRO (J15, D42) : colonnes déclarant 1, déclarant 2, personnes à charge, déficits 5GA à 5GJ.</summary>
    LocationMeublee,
    Charges,
    ReductionsCredits,
    Pas,

    /// <summary>Données d'alternatives de l'optimiseur (frais réels alternatifs, micro-foncier, résultat 2044).</summary>
    Variantes,
}

/// <summary>Une valeur proposée pour un champ à choix (situation de famille).</summary>
/// <param name="Valeur">Valeur à saisir dans <see cref="ChampSaisie.Texte"/> (« C », « M »…).</param>
/// <param name="Libelle">Libellé affiché.</param>
public sealed record OptionChoix(string Valeur, string Libelle);

/// <summary>Une erreur de saisie de la liste globale.</summary>
/// <param name="Code">Code du champ (« 1AJ »).</param>
/// <param name="Libelle">Libellé du champ.</param>
/// <param name="Message">Message d'erreur en français.</param>
public sealed record ErreurSaisie(string Code, string Libelle, string Message);
