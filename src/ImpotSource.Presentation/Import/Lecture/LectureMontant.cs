using System;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace ImpotSource.Presentation.Import.Lecture;

/// <summary>
/// Lecture d'un nombre imprimé dans un document (J36, cadrage J35 § 3.1 point 6) : chiffres groupés par trois (espaces, y compris U+00A0 et U+202F, ou points), virgule décimale,
/// signe moins, parenthèses comptables « (1 234) » = −1 234, « € » final. Le point est un séparateur de milliers (format admis du cadrage J35) : « 1.234 » = 1 234 (jamais 1,234) et « 1.234,5 » = 1 234,5 ; un point suivi d'un nombre de chiffres autre que trois
/// (« 1.23 ») est illisible. Tout autre texte est illisible (jamais de nombre recollé ni deviné). Montants en <see cref="decimal"/>, format
/// numérique construit explicitement (D27) : jamais <c>CultureInfo("fr-FR")</c> ni la culture courante.
/// </summary>
internal static class LectureMontant
{
    /// <summary>Au plus 18 chiffres : très au-delà de tout montant réel, très en deçà de la capacité de <see cref="decimal"/> (28 chiffres).</summary>
    private const int MaxChiffres = 18;

    private static readonly Regex Corps = new(
        @"^(?:(?<g>[0-9]{1,3}(?: [0-9]{3})+)|(?<p>[0-9]{1,3}(?:\.[0-9]{3})+)|(?<n>[0-9]+))(?:,(?<d>[0-9]+))?\z",
        RegexOptions.CultureInvariant);

    private static readonly NumberFormatInfo Format = new() { NumberDecimalSeparator = ",", NumberGroupSeparator = " ", NegativeSign = "-" };

    /// <summary>Lit <paramref name="texte"/> ; faux (et <paramref name="valeur"/> = 0) si le texte n'est pas un nombre au format admis.</summary>
    internal static bool TryLire(string texte, out decimal valeur)
    {
        ArgumentNullException.ThrowIfNull(texte);
        valeur = 0m;
        var t = texte.Replace(' ', ' ').Replace(' ', ' ').Trim();
        if (t.EndsWith('€'))
        {
            t = t[..^1].TrimEnd();
        }

        var negatif = false;
        if (t.Length >= 2 && t[0] == '(' && t[^1] == ')')
        {
            negatif = true;
            t = t[1..^1].Trim();
        }
        else if (t.Length >= 1 && (t[0] == '-' || t[0] == '−'))
        {
            negatif = true;
            t = t[1..];
        }

        var m = Corps.Match(t);
        if (!m.Success || t.Count(char.IsAsciiDigit) > MaxChiffres)
        {
            return false;
        }

        var entier = m.Groups["n"].Success ? m.Groups["n"].Value : (m.Groups["g"].Success ? m.Groups["g"].Value : m.Groups["p"].Value).Replace(" ", string.Empty, StringComparison.Ordinal).Replace(".", string.Empty, StringComparison.Ordinal);
        var texteDecimal = m.Groups["d"].Success ? entier + "," + m.Groups["d"].Value : entier;
        var lu = decimal.Parse(texteDecimal, NumberStyles.AllowDecimalPoint, Format);
        valeur = negatif ? decimal.Negate(lu) : lu;
        return true;
    }
}
