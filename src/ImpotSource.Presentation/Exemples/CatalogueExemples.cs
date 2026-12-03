using System.Collections.Generic;

namespace ImpotSource.Presentation.Exemples;

/// <summary>
/// Catalogue des six foyers types fictifs (J33, D50, choix 6 (a) ; rapport du verificateur-fiscal du 2026-12-03). Titres et phrases sont ceux du rapport, mot pour mot. Chaque exemple est un contenu de fichier du foyer produit à partir
/// d'un golden fictif (voir <see cref="ExempleFictif.GoldenOrigine"/>) ; ce catalogue ne porte aucune valeur fiscale ni aucun résultat : le résultat est calculé par le moteur comme pour tout foyer ouvert.
/// </summary>
public static class CatalogueExemples
{
    /// <summary>Les six exemples, dans l'ordre d'affichage.</summary>
    public static IReadOnlyList<ExempleFictif> Exemples { get; } =
    [
        new("couple-salarie-deux-enfants", "Couple salarié, deux enfants",
            "Couple marié, deux salaires, deux enfants, des frais de garde hors du domicile et un enfant au collège ; prélèvement à la source sur les deux salaires.",
            "ir", "simulateur-j8-T02"),
        new("proprietaire-plus-de-75-ans", "Propriétaire de plus de 75 ans",
            "Propriétaire né(e) le 10 mai 1949, une part, revenu fiscal de référence de 12 792 €, qui habite le logement (habitation principale).",
            "taxe-fonciere", "tfp-S1391-12792-1391-1-part-rfr-12792-seuil-12-793"),
        new("studio-meuble-premiere-annee", "Studio meublé, première année",
            "Studio meublé acheté en février, loué à partir de mars, avec un emprunt, au régime réel : résultat négatif (déficit) de 300 €.",
            "lmnp", "lmnp-guide-G1"),
        new("salarie-location-meublee-micro", "Salarié, location meublée au micro",
            "Célibataire né(e) en 1980, salarié(e), qui loue un logement meublé (location de longue durée) au régime simplifié (micro-BIC) : 10 000 € de loyers.",
            "lmnp", "simulateur-j15-L01"),
        new("couple-emploi-domicile-dons", "Couple, emploi à domicile et dons",
            "Couple marié, nés en 1952 et 1954, avec des pensions, des revenus d'actions (dividendes), des dons et un emploi à domicile.",
            "ir", "simulateur-j8-T04"),
        new("bilan-comptable-seul", "Bilan du comptable seul",
            "Studio loué toute l'année, au régime réel, dont le document du comptable ne montre que le terrain et les constructions : résultat de 3 240 €.",
            "lmnp", "lmnp-guide-G4"),
    ];
}
