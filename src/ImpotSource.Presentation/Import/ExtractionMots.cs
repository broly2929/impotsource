using System.Collections.Generic;

namespace ImpotSource.Presentation.Import;

/// <summary>
/// Mots d'un PDF (D35) et numéros des pages où des glyphes sont restés sans correspondance Unicode après le repli de lecture (D55 ; U+FFFD dans le texte des mots). Point d'entrée par page du refus d'un import
/// (<see cref="MotifImport.GlyphesIllisibles"/>) : l'appelant limite le refus aux pages utiles quand un descripteur les connaît.
/// </summary>
internal sealed record ExtractionMots(IReadOnlyList<MotPositionne> Mots, IReadOnlyList<int> PagesGlyphesNonResolus, IReadOnlyList<int>? PagesCaracteresRejetes = null);
