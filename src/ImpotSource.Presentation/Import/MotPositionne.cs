namespace ImpotSource.Presentation.Import;

/// <summary>Mot extrait d'un PDF avec sa position (D35) : numéro de page (à partir de 1), texte, abscisses de début et de fin et ordonnée de la ligne de base (points PDF, origine en bas à gauche) et nom de la police PDF de la première lettre (D36 ; préfixe de sous-ensemble éventuel conservé tel que lu, <c>null</c> si inconnue).</summary>
internal sealed record MotPositionne(int Page, string Texte, double X, double XFin, double Y, string? Police = null);
