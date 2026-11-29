using System.Collections.Generic;

namespace ImpotSource.Presentation.Import.Empreinte;

/// <summary>
/// Segment d'une ligne (rupture d'espacement) : position horizontale arrondie au point PDF, texte, nom de la police PDF de sa première lettre (D36 ; <c>null</c> si inconnue) et position exacte
/// (abscisse de début, ordonnée de la ligne de base) de son dernier glyphe visible (D37 ; <c>null</c> si inconnue).
/// </summary>
internal sealed record SegmentPositionne(int X, string Texte, string? Police = null, double? XGlyphe = null, double? YGlyphe = null);

/// <summary>Ligne extraite dans l'ordre du contenu : position verticale (ligne de base) arrondie au point PDF et segments.</summary>
internal sealed record LignePositionnee(int Y, IReadOnlyList<SegmentPositionne> Segments);

/// <summary>Une page : numéro (à partir de 1) et lignes.</summary>
internal sealed record PagePositionnee(int Numero, IReadOnlyList<LignePositionnee> Lignes);

/// <summary>Texte d'un PDF avec positions. <paramref name="Tronquee"/> : le plafond de lignes a été atteint, la suite est omise. Texte brut : ne sort pas de la chaîne extraction puis anonymisation.</summary>
internal sealed record ExtractionPositionnee(IReadOnlyList<PagePositionnee> Pages, bool Tronquee);
