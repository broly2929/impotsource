using System;
using System.Collections.Generic;
using System.Linq;

namespace ImpotSource.Presentation.Import.Empreinte;

/// <summary>
/// Segment d'une ligne (rupture d'espacement) : position horizontale arrondie au point PDF, texte, nom de la police PDF de sa première lettre (D36 ; <c>null</c> si inconnue) et position exacte
/// (abscisse de début, ordonnée de la ligne de base) de son dernier glyphe visible (D37 ; <c>null</c> si inconnue).
/// </summary>
internal sealed record SegmentPositionne(int X, string Texte, string? Police = null, double? XGlyphe = null, double? YGlyphe = null, string? Alias = null);

/// <summary>Ligne extraite dans l'ordre du contenu : position verticale (ligne de base) arrondie au point PDF et segments.</summary>
internal sealed record LignePositionnee(int Y, IReadOnlyList<SegmentPositionne> Segments);

/// <summary>Une page : numéro (à partir de 1) et lignes.</summary>
internal sealed record PagePositionnee(int Numero, IReadOnlyList<LignePositionnee> Lignes);

/// <summary>Texte d'un PDF avec positions. <paramref name="Tronquee"/> : le plafond de lignes a été atteint, la suite est omise. Texte brut : ne sort pas de la chaîne extraction puis anonymisation.</summary>
internal sealed record ExtractionPositionnee(IReadOnlyList<PagePositionnee> Pages, bool Tronquee, IReadOnlyList<PoliceUtilisee>? Polices = null);

/// <summary>Police utilisée par un document (D55), décrite sans aucune séquence de glyphes.</summary>
internal sealed record PoliceUtilisee(string Alias, string? Famille, string Type, bool ToUnicode, int GlyphesNonResolus, int Noms, bool SansNom, IReadOnlyList<ClasseRejetee>? Rejets = null, int RejetsHorsClasses = 0)
{
    /// <summary>Nombre total de caractères rejetés (rendus « ? » dans l'empreinte), classes bornées et débordement compris (format 6).</summary>
    internal int TotalRejetes => (int)Math.Min(Pdf.RejetsDePolice.PlafondCompte, (Rejets?.Sum(c => (long)c.Nombre) ?? 0) + RejetsHorsClasses);
}

/// <summary>Classe de caractères rejetés (format 6) : catégorie générale Unicode (deux lettres), bloc (nom, bornes publiques de la norme) et nombre d'occurrences ; jamais un point de code exact.</summary>
internal sealed record ClasseRejetee(string Categorie, string Bloc, int Debut, int Fin, int Nombre);
