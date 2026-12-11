using System;
using System.Text;

namespace ImpotSource.Regles.Documents;

/// <summary>
/// Normalisation des libellés (J36, cadrage J35 § 3.1 point 4) : pure, sans culture, partagée par la validation des descripteurs et par la lecture des documents (les deux côtés doivent
/// comparer des textes normalisés de la même façon). Casse, accents (précomposés ou décomposés, marques U+0300 à U+036F), espaces multiples et spéciales (U+00A0, U+202F…), apostrophes et tirets typographiques, astérisques de renvoi, ponctuation finale.
/// </summary>
public static class Normalisation
{
    private const string PonctuationFinale = ".:;,!?";

    /// <summary>
    /// Normalise un libellé complet : <see cref="Mot"/> appliqué à chaque mot, espaces uniques, renvois « (*) » retirés, ponctuation finale (« . : ; , ! ? » et espaces) retirée.
    /// </summary>
    public static string Libelle(string texte)
    {
        ArgumentNullException.ThrowIfNull(texte);
        var normalise = Convertir(texte);
        string precedent;
        do
        {
            precedent = normalise;
            normalise = normalise.Replace("()", string.Empty, StringComparison.Ordinal).Replace("( )", string.Empty, StringComparison.Ordinal);
            normalise = Compacter(normalise);
        }
        while (!string.Equals(precedent, normalise, StringComparison.Ordinal));

        return SansPonctuationFinale(normalise);
    }

    /// <summary>
    /// Normalise un mot lu (ou un fragment sans espace) : minuscules, sans accents, apostrophes et tirets typographiques ramenés à « ' » et « - », astérisques retirés, espaces spéciales traitées comme
    /// des espaces. La ponctuation finale est conservée (voir <see cref="SansPonctuationFinale"/>).
    /// </summary>
    public static string Mot(string texte)
    {
        ArgumentNullException.ThrowIfNull(texte);
        return Compacter(Convertir(texte));
    }

    /// <summary>Retire les espaces et la ponctuation finale (« . : ; , ! ? ») d'un texte déjà normalisé.</summary>
    public static string SansPonctuationFinale(string normalise)
    {
        ArgumentNullException.ThrowIfNull(normalise);
        var fin = normalise.Length;
        while (fin > 0 && (normalise[fin - 1] == ' ' || PonctuationFinale.Contains(normalise[fin - 1], StringComparison.Ordinal)))
        {
            fin--;
        }

        return normalise[..fin];
    }

    private static string Compacter(string texte)
    {
        var sb = new StringBuilder(texte.Length);
        var espace = false;
        foreach (var c in texte)
        {
            if (c == ' ')
            {
                espace = sb.Length > 0;
                continue;
            }

            if (espace)
            {
                sb.Append(' ');
                espace = false;
            }

            sb.Append(c);
        }

        return sb.ToString();
    }

    private static string Convertir(string texte)
    {
        var sb = new StringBuilder(texte.Length);
        foreach (var brut in texte)
        {
            var c = char.ToLowerInvariant(brut);
            switch (c)
            {
                case '*':
                    break;
                case >= '\u0300' and <= '\u036F':
                    // Marque combinante (accent décomposé : « e » + U+0301) : retirée comme l'accent précomposé.
                    break;
                case 'œ':
                    sb.Append("oe");
                    break;
                case 'æ':
                    sb.Append("ae");
                    break;
                case '’' or '‘' or 'ʼ' or '′':
                    sb.Append('\'');
                    break;
                case '‐' or '‑' or '‒' or '–' or '—' or '―' or '−':
                    sb.Append('-');
                    break;
                default:
                    sb.Append(char.IsWhiteSpace(c) || c == ' ' || c == ' ' ? ' ' : SansAccent(c));
                    break;
            }
        }

        return sb.ToString();
    }

    private static char SansAccent(char c) => c switch
    {
        'à' or 'á' or 'â' or 'ã' or 'ä' or 'å' => 'a',
        'ç' => 'c',
        'è' or 'é' or 'ê' or 'ë' => 'e',
        'ì' or 'í' or 'î' or 'ï' => 'i',
        'ñ' => 'n',
        'ò' or 'ó' or 'ô' or 'õ' or 'ö' => 'o',
        'ù' or 'ú' or 'û' or 'ü' => 'u',
        'ý' or 'ÿ' => 'y',
        _ => c,
    };
}
