using System;
using System.Collections.Generic;
using System.Linq;

namespace ImpotSource.Presentation.Parcours;

/// <summary>
/// Texte d'un renvoi découpé en segments (J50) : les segments de rang pair sont du texte, ceux de rang impair sont les liens ; remis bout à bout (<see cref="Texte"/>) ils redonnent le texte d'origine, sans rien ajouter ni retirer.
/// </summary>
/// <param name="Segments">Segments dans l'ordre : texte, lien, texte, (lien, texte)…</param>
public sealed record TexteAvecLiens(IReadOnlyList<string> Segments)
{
    /// <summary>Texte d'origine : les segments mis bout à bout.</summary>
    public string Texte => string.Concat(Segments);

    /// <summary>Découpe <paramref name="texte"/> autour de chaque lien, dans l'ordre ; un lien absent du texte est une erreur de programmation.</summary>
    public static TexteAvecLiens Decouper(string texte, params string[] liens)
    {
        ArgumentNullException.ThrowIfNull(texte);
        var segments = new List<string>();
        var debut = 0;
        foreach (var lien in liens)
        {
            var index = texte.IndexOf(lien, debut, StringComparison.Ordinal);
            if (index < 0)
            {
                throw new ArgumentException("Lien absent du texte : " + lien, nameof(liens));
            }

            segments.Add(texte[debut..index]);
            segments.Add(lien);
            debut = index + lien.Length;
        }

        segments.Add(texte[debut..]);
        return new TexteAvecLiens(segments);
    }

    /// <summary>Comme <see cref="Decouper"/> pour un seul lien, mais sans lien (segments « texte », « », « ») si le texte ne le contient pas.</summary>
    public static TexteAvecLiens DecouperSiPresent(string texte, string lien)
        => texte.Contains(lien, StringComparison.Ordinal) ? Decouper(texte, lien) : new TexteAvecLiens([texte, string.Empty, string.Empty]);
}
