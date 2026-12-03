using System.Collections.Generic;
using System.Linq;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation.Modules.Ir.Parcours;

/// <summary>
/// Liste nommée, par thème, des cases que le parcours IR (J29 et J30) ne demande pas encore, avec l'onglet de la vue experte où les saisir. Un test vérifie que chaque case du catalogue et chaque champ
/// d'alternatives de l'optimiseur est soit couvert par une question, soit dans cette liste (jamais les deux, jamais aucun). Les intitulés évitent les termes techniques sans entrée de glossaire.
/// </summary>
internal static class RenvoisParcoursIr
{
    internal const string OngletFoyer = "Foyer";
    internal const string OngletRevenus = "Revenus";
    internal const string OngletLocationMeublee = "Location meublée (LMNP)";
    internal const string OngletCharges = "Charges";
    internal const string OngletReductions = "Réductions et crédits";
    internal const string OngletVariantes = "Variantes";

    internal static IReadOnlyList<RenvoiVueExperte> Liste { get; } =
    [
        new("Enfants titulaires d'une carte d'invalidité", OngletFoyer, ["0CG", "0CI"]),
        new("Personne seule ayant élevé un enfant", OngletFoyer, ["0AL"]),
        new("Invalidité du déclarant ou de son conjoint ou partenaire", OngletFoyer, ["0AP", "0AF"]),

        new("Dividendes imposables de titres non cotés détenus dans un plan d'épargne en actions (PEA), autres revenus distribués et assimilés", OngletRevenus, ["2FU", "2TS"]),
        new("Autres revenus de placement déjà soumis aux prélèvements sociaux (notamment contrats d'assurance-vie, revenus d'associés), frais et charges déductibles", OngletRevenus, ["2CG", "2DF", "2CA"]),
        new("Plus-values de cession de valeurs mobilières", OngletRevenus, ["3VG", "3SG", "3VH"]),

        new("Recettes de location meublée", OngletLocationMeublee, ["5NG", "5OG", "5PG", "5NH", "5OH", "5PH", "5NI", "5OI", "5PI"]),
        new("Recettes de location meublée soumises aux cotisations sociales", OngletLocationMeublee, ["5NJ", "5OJ", "5PJ", "5NK", "5OK", "5PK", "5NL", "5OL", "5PL"]),
        new("Résultat de location meublée au régime réel", OngletLocationMeublee, ["5NA", "5OA", "5PA", "5NY", "5OY", "5PY"]),
        new("Résultat de location meublée au régime réel soumis aux cotisations sociales", OngletLocationMeublee, ["5NM", "5OM", "5PM", "5WE", "5XE", "5YE"]),
        new("Locations meublées dont les revenus ouvrent droit à un crédit d'impôt égal à l'impôt français (non pris en charge par ImpotSource)", OngletLocationMeublee, ["5EY", "5FY", "5GY"]),
        new("Pertes de location meublée des années précédentes, non encore déduites", OngletLocationMeublee, ["5GA", "5GB", "5GC", "5GD", "5GE", "5GF", "5GG", "5GH", "5GI", "5GJ"]),

        new("Contribution sociale généralisée déductible sur les revenus du patrimoine et de placement", OngletCharges, ["6DE"]),
        new("Pensions alimentaires versées", OngletCharges, ["6EL", "6EM", "6GU"]),
        new("Épargne retraite : mise en commun des plafonds de déduction du couple", OngletCharges, ["6QR"]),

        new("Dons des années précédentes dépassant la limite annuelle, reportés", OngletReductions, ["7XS", "7XT", "7XU", "7XW", "7XY"]),
        new("Services à la personne : première embauche directe d'un salarié à domicile, carte d'invalidité, ascendants percevant l'allocation personnalisée d'autonomie", OngletReductions, ["7DQ", "7DG", "7DL"]),
        new("Cotisations syndicales", OngletReductions, ["7AC", "7AE"]),
        new("Versement reçu en janvier au titre des réductions et crédits d'impôt", OngletReductions, ["8EA"]),

        new("Données saisies pour comparer des variantes", OngletVariantes, Catalogue.Alternatives.Select(d => d.Code).ToList()),
    ];
}
