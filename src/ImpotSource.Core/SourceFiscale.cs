namespace ImpotSource.Core;

/// <summary>
/// Source d'un paramètre fiscal : millésime (revenus N / imposition N+1), référence (article CGI, loi de finances),
/// date de vérification au format AAAA-MM-JJ.
/// </summary>
public sealed record SourceFiscale(string Millesime, string Reference, string DateVerification);
