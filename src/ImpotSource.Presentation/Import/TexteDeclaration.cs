using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace ImpotSource.Presentation.Import;

/// <summary>Normalisation du texte extrait (docs/import-declaration-pdf.md) : espaces insécables et tabulations, « Ø » du formulaire, accents et casse des mots-clés, points de conduite.</summary>
internal static class TexteDeclaration
{
    /// <summary>Marque posée à la place de chaque suite de points de conduite : borne une valeur.</summary>
    internal const char Conduite = '\u0001';

    private static readonly Regex Espaces = new(" {2,}", RegexOptions.CultureInvariant);

    private static readonly Regex PointsDeConduite = new(@"(?:\.\s?){2,}|…+", RegexOptions.CultureInvariant);

    /// <summary>
    /// U+00A0, U+202F (et autres espaces fines), tabulations → espace ; « Ø » et « ø » → « 0 » ; suites d'espaces réduites à une ; extrémités rognées. Le texte n'est pas
    /// autrement modifié (casse et accents conservés : la lecture des valeurs et des codes en dépend).
    /// </summary>
    internal static string Normaliser(string ligne)
    {
        var sb = new StringBuilder(ligne.Length);
        foreach (var c in ligne)
        {
            sb.Append(c switch
            {
                ' ' or ' ' or ' ' or ' ' or ' ' or ' ' or ' ' or ' ' or '\t' or '\r' or '\f' or '\v' => ' ',
                'Ø' or 'ø' => '0',
                _ => c,
            });
        }

        return Espaces.Replace(sb.ToString(), " ").Trim();
    }

    /// <summary>Remplace chaque suite de points de conduite (« ..... », « . . . . », « …… ») par <see cref="Conduite"/> entourée d'espaces.</summary>
    internal static string MarquerConduite(string ligne) => Espaces.Replace(PointsDeConduite.Replace(ligne, " " + Conduite + " "), " ").Trim();

    /// <summary>Supprime les accents (sans toucher à la casse) et ramène les apostrophes typographiques à « ' ».</summary>
    internal static string SansAccents(string texte)
    {
        var sb = new StringBuilder(texte.Length);
        foreach (var c in texte)
        {
            switch (c)
            {
                case '’' or '‘' or 'ʼ':
                    sb.Append('\'');
                    break;
                case 'œ':
                    sb.Append("oe");
                    break;
                case 'Œ':
                    sb.Append("OE");
                    break;
                case 'æ':
                    sb.Append("ae");
                    break;
                case 'Æ':
                    sb.Append("AE");
                    break;
                default:
                    sb.Append(c switch
                    {
                        'à' or 'â' or 'ä' => 'a',
                        'À' or 'Â' or 'Ä' => 'A',
                        'ç' => 'c',
                        'Ç' => 'C',
                        'é' or 'è' or 'ê' or 'ë' => 'e',
                        'É' or 'È' or 'Ê' or 'Ë' => 'E',
                        'î' or 'ï' => 'i',
                        'Î' or 'Ï' => 'I',
                        'ô' or 'ö' => 'o',
                        'Ô' or 'Ö' => 'O',
                        'ù' or 'û' or 'ü' => 'u',
                        'Ù' or 'Û' or 'Ü' => 'U',
                        'ÿ' => 'y',
                        'Ÿ' => 'Y',
                        _ => c,
                    });
                    break;
            }
        }

        return sb.ToString();
    }

    /// <summary>Clé de comparaison des mots-clés : sans accents et en minuscules (invariant).</summary>
    internal static string Cle(string texte) => SansAccents(texte).ToLowerInvariant();

    /// <summary>Vrai si <paramref name="c"/> est un caractère imprimable (ni espace ni contrôle).</summary>
    internal static bool EstImprimable(char c) => !char.IsWhiteSpace(c) && !char.IsControl(c);

    internal static string Tronquer(string texte, int max = 40) => texte.Length <= max ? texte : texte[..max];

    internal static string Invariant(decimal valeur) => valeur.ToString(CultureInfo.InvariantCulture);
}
