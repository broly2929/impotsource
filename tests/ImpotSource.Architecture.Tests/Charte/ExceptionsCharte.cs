namespace ImpotSource.Architecture.Tests.Charte;

/// <summary>Une exception connue à la charte d'interface : règle, clé stable (Fichier|Élément|repère), jalon qui la lève (J43 à J49) et date d'inscription.</summary>
internal sealed record ExceptionCharte(string Regle, string Cle, string Jalon, string Date);

/// <summary>
/// Liste NOMMÉE, DATÉE et UNIQUE des écarts connus à la charte (état du 2026-12-09, mis à jour à l'étape 2 de J49 : levée des 3 dernières exceptions (C12d), la liste est VIDE en 0.49.0 (étape 1 : 30 levées de C10a, C10c, C12a, C12b et C12c) ; en version 0.48.0 : J48 a levé les 34 exceptions de vocabulaire (C8), de la revue (C10b), des noms accessibles (C11a) et des niveaux de titre (C11b) ; en 0.47.0 J46 a levé C2d LMNP et les six C6, J47 les deux C2d Taxe foncière, les neuf C3 et les C10c des actions principales ; « Appliquer » des deux fenêtres d'import n'a aucune touche d'accès, ce n'est plus une exception, D69 du 2026-12-10). Elle ne peut que décroître : chaque jalon Jnn retire les exceptions qu'il lève, et le test d'échéance
/// (<see cref="GardeExceptionsCharteTests"/>) échoue dès que la version atteint 0.nn.0 avec une exception du jalon Jnn encore inscrite. Vide dès 0.49.0 (J49), plafonds à 0 ; elle ne peut plus rien recevoir.
/// </summary>
internal static class ExceptionsCharte
{
    private const string Date = "2026-12-09";

    internal static readonly IReadOnlyList<ExceptionCharte> Toutes = new List<ExceptionCharte>
    {
    };
}
