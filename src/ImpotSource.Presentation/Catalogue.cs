using System.Collections.Generic;

namespace ImpotSource.Presentation;

/// <summary>Obligation de saisie d'un champ.</summary>
internal enum Obligation
{
    Non,
    Toujours,

    /// <summary>Obligatoire seulement pour un couple (marié ou pacsé).</summary>
    Couple,
}

/// <summary>Description d'un champ de saisie : donnée pure, la vue ne contient aucune liste de cases. <c>MessageObligatoire</c> : erreur d'un champ obligatoire vide.</summary>
internal sealed record DefinitionChamp(
    string Code, string Libelle, SectionSaisie Section, TypeChamp Type, Obligation Obligation = Obligation.Non, bool ReserveCouple = false, string? MessageObligatoire = null);


/// <summary>
/// Catalogue des cases de la déclaration que le moteur gère (celles de <c>SaisieCases.CasesSaisie</c>, vérifiées par un test) et des champs d'alternatives de
/// l'optimiseur. Libellés neutres et courts ; « déclarant 2 » désigne le conjoint ou partenaire.
/// </summary>
internal static class Catalogue
{
    internal const string CodeSituation = "Situation";
    internal const string CodeAltFraisReels1 = "AltFraisReels1";
    internal const string CodeAltFraisReels2 = "AltFraisReels2";
    internal const string CodeAltMicroFoncier = "AltRecettesMicroFoncier";
    internal const string CodeAlt4Ba = "Alt4BA";
    internal const string CodeAlt4Bb = "Alt4BB";
    internal const string CodeAlt4Bc = "Alt4BC";
    internal const string CodeAlt4Bd = "Alt4BD";

    private static DefinitionChamp M(string code, string libelle, SectionSaisie section, bool couple = false) => new(code, libelle, section, TypeChamp.Montant, ReserveCouple: couple);

    private static DefinitionChamp E(string code, string libelle, SectionSaisie section) => new(code, libelle, section, TypeChamp.Entier);

    private static DefinitionChamp C(string code, string libelle, SectionSaisie section, bool couple = false) => new(code, libelle, section, TypeChamp.Case, ReserveCouple: couple);

    internal static IReadOnlyList<DefinitionChamp> Champs { get; } =
    [
        new(CodeSituation, "Situation de famille", SectionSaisie.Foyer, TypeChamp.Situation, MessageObligatoire: "Situation de famille obligatoire."),
        new("0DA", "Année de naissance — déclarant 1", SectionSaisie.Foyer, TypeChamp.Annee, Obligation.Toujours,
            MessageObligatoire: "Année de naissance obligatoire : sans elle, l'âge de plus de 65 ans ne peut pas être déterminé."),
        new("0DB", "Année de naissance — déclarant 2", SectionSaisie.Foyer, TypeChamp.Annee, Obligation.Couple, true,
            "Année de naissance du déclarant 2 obligatoire pour un couple : sans elle, l'âge de plus de 65 ans ne peut pas être déterminé."),
        E("0CF", "Enfants à charge (hors résidence alternée)", SectionSaisie.Foyer),
        E("0CG", "Dont enfants titulaires d'une carte d'invalidité", SectionSaisie.Foyer),
        E("0CH", "Enfants en résidence alternée", SectionSaisie.Foyer),
        E("0CI", "Dont enfants en résidence alternée titulaires d'une carte d'invalidité", SectionSaisie.Foyer),
        C("0BT", "Case T — parent isolé", SectionSaisie.Foyer),
        C("0AL", "Case L — personne seule ayant élevé un enfant", SectionSaisie.Foyer),
        C("0AP", "Invalidité — déclarant 1", SectionSaisie.Foyer),
        C("0AF", "Invalidité — déclarant 2", SectionSaisie.Foyer, true),

        M("1AJ", "Salaires — déclarant 1", SectionSaisie.Revenus),
        M("1BJ", "Salaires — déclarant 2", SectionSaisie.Revenus, true),
        M("1AK", "Frais réels — déclarant 1 (vide : forfait de 10 %)", SectionSaisie.Revenus),
        M("1BK", "Frais réels — déclarant 2 (vide : forfait de 10 %)", SectionSaisie.Revenus, true),
        M("1AS", "Pensions et retraites — déclarant 1", SectionSaisie.Revenus),
        M("1BS", "Pensions et retraites — déclarant 2", SectionSaisie.Revenus, true),
        M("2DC", "Dividendes", SectionSaisie.Revenus),
        M("2FU", "Autres revenus distribués", SectionSaisie.Revenus),
        M("2TS", "Produits de placement à revenu fixe", SectionSaisie.Revenus),
        M("2TR", "Intérêts et autres produits de placement", SectionSaisie.Revenus),
        M("2CG", "Revenus déjà soumis aux prélèvements sociaux, sans CSG déductible", SectionSaisie.Revenus),
        M("2BH", "Revenus déjà soumis aux prélèvements sociaux, avec CSG déductible", SectionSaisie.Revenus),
        M("2DF", "Revenus déjà soumis aux prélèvements sociaux, avec CSG déductible (2DF)", SectionSaisie.Revenus),
        M("2CK", "Crédit d'impôt : prélèvement forfaitaire non libératoire acquitté", SectionSaisie.Revenus),
        M("2CA", "Frais et charges des revenus de capitaux (option 2OP)", SectionSaisie.Revenus),
        C("2OP", "Option pour le barème progressif (2OP)", SectionSaisie.Revenus),
        M("3VG", "Plus-values nettes imposables", SectionSaisie.Revenus),
        M("3SG", "Abattement pour durée de détention", SectionSaisie.Revenus),
        M("3VH", "Moins-values reportables", SectionSaisie.Revenus),
        M("4BE", "Micro-foncier : recettes", SectionSaisie.Revenus),
        M("4BA", "Revenus fonciers réels : résultat positif", SectionSaisie.Revenus),
        M("4BB", "Revenus fonciers réels : déficit imputable sur les revenus fonciers", SectionSaisie.Revenus),
        M("4BC", "Revenus fonciers réels : déficit imputable sur le revenu global", SectionSaisie.Revenus),
        M("4BD", "Revenus fonciers réels : déficits antérieurs", SectionSaisie.Revenus),

        M("6DE", "CSG déductible", SectionSaisie.Charges),
        M("6EL", "Pension versée à un enfant majeur — 1", SectionSaisie.Charges),
        M("6EM", "Pension versée à un enfant majeur — 2", SectionSaisie.Charges),
        M("6GU", "Autres pensions alimentaires", SectionSaisie.Charges),
        M("6NS", "Versements sur un plan d'épargne retraite — déclarant 1", SectionSaisie.Charges),
        M("6PS", "Plafond d'épargne retraite de l'année — déclarant 1", SectionSaisie.Charges),
        M("6NT", "Versements sur un plan d'épargne retraite — déclarant 2", SectionSaisie.Charges, true),
        M("6PT", "Plafond d'épargne retraite de l'année — déclarant 2", SectionSaisie.Charges, true),
        C("6QR", "Mutualisation des plafonds du couple", SectionSaisie.Charges, true),

        M("7UD", "Dons aux organismes d'aide aux personnes en difficulté — avant le 14 octobre", SectionSaisie.ReductionsCredits),
        M("7UQ", "Dons aux organismes d'aide aux personnes en difficulté — à partir du 14 octobre", SectionSaisie.ReductionsCredits),
        M("7UF", "Dons aux autres organismes d'intérêt général", SectionSaisie.ReductionsCredits),
        M("7XS", "Report de dons — année N-5", SectionSaisie.ReductionsCredits),
        M("7XT", "Report de dons — année N-4", SectionSaisie.ReductionsCredits),
        M("7XU", "Report de dons — année N-3", SectionSaisie.ReductionsCredits),
        M("7XW", "Report de dons — année N-2", SectionSaisie.ReductionsCredits),
        M("7XY", "Report de dons — année N-1", SectionSaisie.ReductionsCredits),
        M("7DB", "Salarié à domicile : dépenses", SectionSaisie.ReductionsCredits),
        M("7DR", "Salarié à domicile : aides et allocations perçues", SectionSaisie.ReductionsCredits),
        C("7DQ", "Salarié à domicile : première année d'emploi direct", SectionSaisie.ReductionsCredits),
        C("7DG", "Salarié à domicile : invalidité du contribuable ou d'un enfant à charge", SectionSaisie.ReductionsCredits),
        E("7DL", "Salarié à domicile : ascendants percevant l'APA", SectionSaisie.ReductionsCredits),
        M("7GA", "Garde d'enfant — 1er enfant à charge exclusive", SectionSaisie.ReductionsCredits),
        M("7GB", "Garde d'enfant — 2e enfant à charge exclusive", SectionSaisie.ReductionsCredits),
        M("7GC", "Garde d'enfant — 3e enfant à charge exclusive", SectionSaisie.ReductionsCredits),
        M("7GE", "Garde d'enfant — 1er enfant en résidence alternée", SectionSaisie.ReductionsCredits),
        M("7GF", "Garde d'enfant — 2e enfant en résidence alternée", SectionSaisie.ReductionsCredits),
        M("7GG", "Garde d'enfant — 3e enfant en résidence alternée", SectionSaisie.ReductionsCredits),
        E("7EA", "Scolarité — collège, enfants à charge exclusive", SectionSaisie.ReductionsCredits),
        E("7EB", "Scolarité — collège, enfants en résidence alternée", SectionSaisie.ReductionsCredits),
        E("7EC", "Scolarité — lycée, enfants à charge exclusive", SectionSaisie.ReductionsCredits),
        E("7ED", "Scolarité — lycée, enfants en résidence alternée", SectionSaisie.ReductionsCredits),
        E("7EF", "Scolarité — enseignement supérieur, enfants à charge exclusive", SectionSaisie.ReductionsCredits),
        E("7EG", "Scolarité — enseignement supérieur, enfants en résidence alternée", SectionSaisie.ReductionsCredits),
        M("7AC", "Cotisations syndicales — déclarant 1", SectionSaisie.ReductionsCredits),
        M("7AE", "Cotisations syndicales — déclarant 2", SectionSaisie.ReductionsCredits, true),
        M("8EA", "Avance de janvier de réductions et crédits d'impôt reçue", SectionSaisie.ReductionsCredits),

        M("8HV", "Retenue à la source — déclarant 1", SectionSaisie.Pas),
        M("8IV", "Retenue à la source — déclarant 2", SectionSaisie.Pas, true),
        M("8HW", "Acomptes d'impôt — déclarant 1", SectionSaisie.Pas),
        M("8IW", "Acomptes d'impôt — déclarant 2", SectionSaisie.Pas, true),
        M("8HX", "Acomptes de prélèvements sociaux — déclarant 1", SectionSaisie.Pas),
        M("8IX", "Acomptes de prélèvements sociaux — déclarant 2", SectionSaisie.Pas, true),
    ];

    /// <summary>Champs d'alternatives de l'optimiseur (<c>AlternativesSaisies</c>) : tous facultatifs.</summary>
    internal static IReadOnlyList<DefinitionChamp> Alternatives { get; } =
    [
        M(CodeAltFraisReels1, "Frais réels alternatifs — déclarant 1 (variante)", SectionSaisie.Variantes),
        M(CodeAltFraisReels2, "Frais réels alternatifs — déclarant 2 (variante)", SectionSaisie.Variantes, true),
        M(CodeAltMicroFoncier, "Micro-foncier alternatif : recettes (variante)", SectionSaisie.Variantes),
        M(CodeAlt4Ba, "Revenus fonciers réels alternatifs : résultat positif (variante)", SectionSaisie.Variantes),
        M(CodeAlt4Bb, "Revenus fonciers réels alternatifs : déficit imputable sur les revenus fonciers (variante)", SectionSaisie.Variantes),
        M(CodeAlt4Bc, "Revenus fonciers réels alternatifs : déficit imputable sur le revenu global (variante)", SectionSaisie.Variantes),
        M(CodeAlt4Bd, "Revenus fonciers réels alternatifs : déficits antérieurs (variante)", SectionSaisie.Variantes),
    ];

    internal static IReadOnlyList<OptionChoix> ChoixSituation { get; } =
    [
        new("C", "Célibataire"),
        new("M", "Marié(e)"),
        new("O", "Pacsé(e)"),
        new("D", "Divorcé(e)"),
        new("V", "Veuf(ve)"),
    ];
}
