namespace ImpotSource.Presentation.Import;

/// <summary>
/// Lettre extraite après le repli de lecture des glyphes sans correspondance Unicode (D55) : <paramref name="Valeur"/> est le texte de PdfPig, ou le caractère résolu par le nom du glyphe, ou U+FFFD
/// (glyphe non résolu). <paramref name="Police"/> : nom de la police PDF (D36) ; <paramref name="Alias"/> : alias de l'empreinte (« police N », ou famille d'une des 14 polices standard).
/// </summary>
internal readonly record struct LettreLue(string Valeur, double X, double XFin, double Y, double Taille, string? Police, string Alias);
