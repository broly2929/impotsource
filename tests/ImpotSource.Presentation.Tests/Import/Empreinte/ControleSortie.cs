using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using ImpotSource.Presentation.Import.Empreinte;

namespace ImpotSource.Presentation.Tests.Import.Empreinte;

/// <summary>
/// Contrôle indépendant d'une sortie anonymisée (D34), partagé par les tests : chaque mot est « X » ou un élément du vocabulaire admis, chaque chiffre est « 9 » ou fait partie d'un
/// code de case admis, aucun caractère hors de l'ensemble admis (hors « ? » et « {U+XXXX} »).
/// </summary>
internal static class ControleSortie
{
    private static readonly Regex EspaceVisible = new(@"\{U\+[0-9A-F]{4,6}\}", RegexOptions.CultureInvariant);

    /// <summary>Violations trouvées dans <paramref name="sortie"/> (texte anonymisé, sans « [y=…] » ni titres de page) ; liste vide si la sortie est conforme.</summary>
    internal static IReadOnlyList<string> Violations(string sortie)
    {
        var violations = new List<string>();
        var texte = EspaceVisible.Replace(sortie, " ");
        var runes = texte.EnumerateRunes().ToList();
        var i = 0;
        while (i < runes.Count)
        {
            var rune = runes[i];
            if (Rune.GetUnicodeCategory(rune) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark)
            {
                violations.Add("marque combinante dans la sortie : U+" + rune.Value.ToString("X4", CultureInfo.InvariantCulture));
                i++;
                continue;
            }

            if (!EstJeton(rune))
            {
                if (rune.Value != '\n' && rune.Value != '?' && !(rune.IsBmp && AnonymiseurEmpreinte.PonctuationAdmise.Contains((char)rune.Value, StringComparison.Ordinal)))
                {
                    violations.Add("caractère hors ensemble admis : U+" + rune.Value.ToString("X4", CultureInfo.InvariantCulture));
                }

                i++;
                continue;
            }

            var fin = i;
            while (fin < runes.Count && EstJeton(runes[fin]))
            {
                fin++;
            }

            ControlerJeton(runes.GetRange(i, fin - i), violations);
            i = fin;
        }

        return violations;
    }

    private static bool EstJeton(Rune rune) => Rune.IsLetter(rune) || Rune.IsNumber(rune) || Rune.GetUnicodeCategory(rune) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark;

    private static string Texte(IEnumerable<Rune> runes) => string.Concat(runes.Select(r => r.ToString()));

    private static void ControlerJeton(List<Rune> jeton, List<string> violations)
    {
        // Amendement 3 de D34 : « marie » et « maries » sans accent final sont des prénoms, jamais conservés.
        if (Texte(jeton).ToLowerInvariant() is "marie" or "maries")
        {
            violations.Add("« marie » sans accent conservé : " + Texte(jeton));
            return;
        }

        if (VocabulaireEmpreinte.Complet.Contains(VocabulaireEmpreinte.Cle(Texte(jeton))))
        {
            return;
        }

        var i = 0;
        while (i < jeton.Count)
        {
            if (jeton.Count > 1 && jeton.Any(r => Rune.IsNumber(r)) && jeton.Any(r => Rune.IsLetter(r)) && jeton.Any(r => Rune.IsLetter(r) && r.Value != 'X'))
            {
                violations.Add("lettre conservée dans un mot mixte non admis : " + Texte(jeton));
                return;
            }

            if (Rune.IsNumber(jeton[i]))
            {
                if (jeton[i].Value != '9')
                {
                    violations.Add("chiffre autre que 9 : U+" + jeton[i].Value.ToString("X4", CultureInfo.InvariantCulture));
                }

                i++;
                continue;
            }

            var fin = i;
            while (fin < jeton.Count && !Rune.IsNumber(jeton[fin]))
            {
                fin++;
            }

            var mot = Texte(jeton.GetRange(i, fin - i));
            if (mot != "X" && !VocabulaireEmpreinte.Complet.Contains(VocabulaireEmpreinte.Cle(mot)))
            {
                violations.Add("mot conservé hors vocabulaire : " + mot);
            }

            i = fin;
        }
    }
}
