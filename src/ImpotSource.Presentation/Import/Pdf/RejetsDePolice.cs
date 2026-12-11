using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using ImpotSource.Presentation.Import.Empreinte;

namespace ImpotSource.Presentation.Import.Pdf;

/// <summary>
/// Caractères <b>rejetés</b> d'une police (empreinte format 6, J53 étape 3) : les caractères que l'anonymiseur rend « ? » (<see cref="AnonymiseurEmpreinte.EstRejete"/>), hors glyphe non résolu U+FFFD (compté à part). Ils sont
/// cumulés <b>par classe</b> : catégorie générale Unicode et bloc (bornes publiques de la norme, <see cref="BlocsUnicode"/>), jamais par point de code, jamais dans l'ordre d'apparition. Plafonds (comme en D55) : au plus
/// <see cref="MaxClasses"/> classes distinctes (les caractères d'une classe de plus sont seulement comptés en <see cref="HorsClasses"/>) et chaque compte est borné à <see cref="PlafondCompte"/>.
/// </summary>
internal sealed class RejetsDePolice
{
    /// <summary>Nombre maximal de classes (catégorie, bloc) distinctes mémorisées par police.</summary>
    internal const int MaxClasses = 32;

    /// <summary>Plafond de chaque compte (classe, hors classes, total).</summary>
    internal const int PlafondCompte = 1_000_000_000;

    private readonly Dictionary<(UnicodeCategory Categorie, int Bloc), int> _classes = [];
    private int _horsClasses;

    /// <summary>Compte <paramref name="occurrences"/> fois le caractère s'il est rejeté ; rend vrai si c'est le cas.</summary>
    internal bool Ajouter(Rune rune, int occurrences = 1)
    {
        if (rune.Value == 0xFFFD || !AnonymiseurEmpreinte.EstRejete(rune))
        {
            return false;
        }

        Ajouter((Rune.GetUnicodeCategory(rune), BlocsUnicode.Indice(rune.Value)), occurrences);
        return true;
    }

    private void Ajouter((UnicodeCategory Categorie, int Bloc) cle, int occurrences)
    {
        if (_classes.TryGetValue(cle, out var n))
        {
            _classes[cle] = Borner(n, occurrences);
        }
        else if (_classes.Count < MaxClasses)
        {
            _classes[cle] = Borner(0, occurrences);
        }
        else
        {
            _horsClasses = Borner(_horsClasses, occurrences);
        }
    }

    private static int Borner(int actuel, int ajout) => (int)Math.Min(PlafondCompte, (long)actuel + ajout);

    /// <summary>Ajoute les comptes d'une autre police (polices standard de même famille réunies sous un seul alias), mêmes plafonds.</summary>
    internal void Absorber(RejetsDePolice autre)
    {
        foreach (var (cle, n) in autre._classes)
        {
            Ajouter(cle, n);
        }

        _horsClasses = Borner(_horsClasses, autre._horsClasses);
    }

    /// <summary>Nombre de caractères rejetés comptés (classes et hors classes), borné à <see cref="PlafondCompte"/>.</summary>
    internal int Total => (int)Math.Min(PlafondCompte, _classes.Values.Sum(v => (long)v) + _horsClasses);

    /// <summary>Caractères rejetés d'une classe au-delà de <see cref="MaxClasses"/> : comptés, jamais classés.</summary>
    internal int HorsClasses => _horsClasses;

    /// <summary>Classes triées par bloc (début, fin) puis catégorie : ordre fixe, indépendant de l'ordre d'apparition des caractères.</summary>
    internal IReadOnlyList<ClasseRejetee> Classes() =>
        [.. _classes
            .Select(kv =>
            {
                var (nom, debut, fin) = BlocsUnicode.De(kv.Key.Bloc);
                return new ClasseRejetee(Code(kv.Key.Categorie), nom, debut, fin, kv.Value);
            })
            .OrderBy(c => c.Debut).ThenBy(c => c.Fin).ThenBy(c => c.Categorie, StringComparer.Ordinal)];

    private static string Code(UnicodeCategory c) => c switch
    {
        UnicodeCategory.UppercaseLetter => "Lu",
        UnicodeCategory.LowercaseLetter => "Ll",
        UnicodeCategory.TitlecaseLetter => "Lt",
        UnicodeCategory.ModifierLetter => "Lm",
        UnicodeCategory.OtherLetter => "Lo",
        UnicodeCategory.NonSpacingMark => "Mn",
        UnicodeCategory.SpacingCombiningMark => "Mc",
        UnicodeCategory.EnclosingMark => "Me",
        UnicodeCategory.DecimalDigitNumber => "Nd",
        UnicodeCategory.LetterNumber => "Nl",
        UnicodeCategory.OtherNumber => "No",
        UnicodeCategory.SpaceSeparator => "Zs",
        UnicodeCategory.LineSeparator => "Zl",
        UnicodeCategory.ParagraphSeparator => "Zp",
        UnicodeCategory.Control => "Cc",
        UnicodeCategory.Format => "Cf",
        UnicodeCategory.Surrogate => "Cs",
        UnicodeCategory.PrivateUse => "Co",
        UnicodeCategory.ConnectorPunctuation => "Pc",
        UnicodeCategory.DashPunctuation => "Pd",
        UnicodeCategory.OpenPunctuation => "Ps",
        UnicodeCategory.ClosePunctuation => "Pe",
        UnicodeCategory.InitialQuotePunctuation => "Pi",
        UnicodeCategory.FinalQuotePunctuation => "Pf",
        UnicodeCategory.OtherPunctuation => "Po",
        UnicodeCategory.MathSymbol => "Sm",
        UnicodeCategory.CurrencySymbol => "Sc",
        UnicodeCategory.ModifierSymbol => "Sk",
        UnicodeCategory.OtherSymbol => "So",
        _ => "Cn",
    };
}

/// <summary>
/// Blocs Unicode listés (nom français, bornes publiques de la norme) : sert à situer un caractère rejeté sans jamais écrire son point de code. Un caractère hors de ces blocs tombe dans « autre bloc du plan N » (bornes du plan).
/// </summary>
internal static class BlocsUnicode
{
    private static readonly (string Nom, int Debut, int Fin)[] Blocs =
    [
        ("latin de base", 0x0000, 0x007F),
        ("complément latin-1", 0x0080, 0x00FF),
        ("latin étendu A", 0x0100, 0x017F),
        ("latin étendu B", 0x0180, 0x024F),
        ("extensions de l'alphabet phonétique", 0x0250, 0x02AF),
        ("lettres modificatives d'espacement", 0x02B0, 0x02FF),
        ("signes diacritiques combinants", 0x0300, 0x036F),
        ("grec et copte", 0x0370, 0x03FF),
        ("cyrillique", 0x0400, 0x04FF),
        ("hébreu", 0x0590, 0x05FF),
        ("arabe", 0x0600, 0x06FF),
        ("latin étendu additionnel", 0x1E00, 0x1EFF),
        ("grec étendu", 0x1F00, 0x1FFF),
        ("ponctuation générale", 0x2000, 0x206F),
        ("exposants et indices", 0x2070, 0x209F),
        ("symboles monétaires", 0x20A0, 0x20CF),
        ("signes combinants pour symboles", 0x20D0, 0x20FF),
        ("symboles de type lettre", 0x2100, 0x214F),
        ("formes numérales", 0x2150, 0x218F),
        ("flèches", 0x2190, 0x21FF),
        ("opérateurs mathématiques", 0x2200, 0x22FF),
        ("signes techniques divers", 0x2300, 0x23FF),
        ("images de commandes", 0x2400, 0x243F),
        ("alphanumériques cerclés", 0x2460, 0x24FF),
        ("filets", 0x2500, 0x257F),
        ("éléments de bloc", 0x2580, 0x259F),
        ("formes géométriques", 0x25A0, 0x25FF),
        ("symboles divers", 0x2600, 0x26FF),
        ("dingbats", 0x2700, 0x27BF),
        ("zone d'usage privé", 0xE000, 0xF8FF),
        ("formes de présentation alphabétiques", 0xFB00, 0xFB4F),
        ("formes de présentation arabes A", 0xFB50, 0xFDFF),
        ("sélecteurs de variante", 0xFE00, 0xFE0F),
        ("formes de compatibilité CJC", 0xFE30, 0xFE4F),
        ("petites variantes", 0xFE50, 0xFE6F),
        ("formes de présentation arabes B", 0xFE70, 0xFEFF),
        ("formes demi-chasse et pleine chasse", 0xFF00, 0xFFEF),
        ("spéciaux", 0xFFF0, 0xFFFF),
        ("alphanumériques mathématiques", 0x1D400, 0x1D7FF),
        ("zone d'usage privé supplémentaire A", 0xF0000, 0xFFFFF),
        ("zone d'usage privé supplémentaire B", 0x100000, 0x10FFFF),
    ];

    /// <summary>Indice du bloc listé qui contient le point de code ; sinon −(1 + plan) (plan 0 à 16).</summary>
    internal static int Indice(int point)
    {
        for (var i = 0; i < Blocs.Length; i++)
        {
            if (point >= Blocs[i].Debut && point <= Blocs[i].Fin)
            {
                return i;
            }
        }

        return -(1 + (point >> 16));
    }

    internal static (string Nom, int Debut, int Fin) De(int indice)
    {
        if (indice >= 0)
        {
            return Blocs[indice];
        }

        var plan = -indice - 1;
        return ("autre bloc du plan " + plan.ToString(CultureInfo.InvariantCulture), plan << 16, (plan << 16) | 0xFFFF);
    }
}
