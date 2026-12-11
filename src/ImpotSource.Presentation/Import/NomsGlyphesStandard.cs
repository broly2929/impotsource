using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace ImpotSource.Presentation.Import;

/// <summary>
/// Noms de glyphe standard (liste des noms de glyphe d'Adobe) qui servent à lire un nombre (D55) : chiffres « zero » à « nine », « comma », « period », « space », « hyphen », « minus » et « Euro » (monnaie des montants),
/// et, depuis J40, « uni202F » (espace fine insécable U+202F, séparateur de milliers des montants d'un bilan : nom de la forme « uniXXXX » de l'Adobe Glyph List, écrit exactement). Rien d'autre :
/// aucun nom n'est deviné (« uni0031 », « uni202f », « uni2009 », « onesuperior », noms propres à une police : non résolus). Comparaison exacte, casse comprise.
/// </summary>
internal static class NomsGlyphesStandard
{
    private static readonly Dictionary<string, string> Valeurs = new(System.StringComparer.Ordinal)
    {
        ["zero"] = "0",
        ["one"] = "1",
        ["two"] = "2",
        ["three"] = "3",
        ["four"] = "4",
        ["five"] = "5",
        ["six"] = "6",
        ["seven"] = "7",
        ["eight"] = "8",
        ["nine"] = "9",
        ["comma"] = ",",
        ["period"] = ".",
        ["space"] = " ",
        ["hyphen"] = "-",
        ["minus"] = "−",
        ["Euro"] = "€",
        ["uni202F"] = "\u202F",
    };

    internal static bool TryValeur(string? nom, [NotNullWhen(true)] out string? valeur)
    {
        valeur = null;
        return nom is not null && Valeurs.TryGetValue(nom, out valeur);
    }
}
