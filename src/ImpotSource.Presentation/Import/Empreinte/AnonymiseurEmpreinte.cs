using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ImpotSource.Presentation.Import.Empreinte;

/// <summary>
/// Anonymisation d'une ligne de texte par <b>liste blanche</b> (D34), fonction pure, sans E/S. Chiffres Unicode (Nd, Nl, No) → « 9 » ; mot (suite de lettres et de marques,
/// chiffres compris pour un code de case) conservé tel qu'écrit seulement s'il appartient au <see cref="VocabulaireEmpreinte"/>, sinon « X » ; dans un mot mixte non admis,
/// chiffres → « 9 » et chaque suite de lettres non admise → « X » ; ponctuation et symboles de <see cref="PonctuationAdmise"/> recopiés ; espaces spéciales rendues
/// visibles (« {U+00A0} ») ; tout autre point de code (une paire de substitution compte pour un) → « ? ».
/// </summary>
internal static class AnonymiseurEmpreinte
{
    /// <summary>Ponctuation et symboles recopiés (D34), espace comprise ; ensemble fixe. Les crochets et accolades en sont exclus : ils servent à la mise en page de l'empreinte.</summary>
    internal const string PonctuationAdmise = " .,;:!/\\|-()'\"%€$£+*=_&#°@<>~^’‘“”«»–—…·•";

    internal static string Anonymiser(string ligne)
    {
        ArgumentNullException.ThrowIfNull(ligne);
        var sb = new StringBuilder(ligne.Length);
        var runes = new List<Rune>(ligne.Length);
        foreach (var rune in ligne.EnumerateRunes())
        {
            runes.Add(rune);
        }

        var i = 0;
        while (i < runes.Count)
        {
            if (!EstJeton(runes[i]))
            {
                AjouterAutre(sb, runes[i]);
                i++;
                continue;
            }

            var fin = i;
            while (fin < runes.Count && EstJeton(runes[fin]))
            {
                fin++;
            }

            AjouterJeton(sb, runes, i, fin);
            i = fin;
        }

        return sb.ToString();
    }

    /// <summary>Suites maximales de lettres, marques et chiffres d'un texte (sert à extraire les mots des libellés).</summary>
    internal static IEnumerable<string> Jetons(string texte)
    {
        var courant = new StringBuilder();
        foreach (var rune in texte.EnumerateRunes())
        {
            if (EstJeton(rune))
            {
                courant.Append(rune.ToString());
            }
            else if (courant.Length > 0)
            {
                yield return courant.ToString();
                courant.Clear();
            }
        }

        if (courant.Length > 0)
        {
            yield return courant.ToString();
        }
    }

    internal static bool EstMarque(Rune rune) =>
        Rune.GetUnicodeCategory(rune) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark or UnicodeCategory.EnclosingMark;

    internal static bool EstLettreOuMarque(Rune rune) => Rune.IsLetter(rune) || EstMarque(rune);

    private static bool EstChiffre(Rune rune) => Rune.IsNumber(rune);

    private static bool EstJeton(Rune rune) => EstLettreOuMarque(rune) || EstChiffre(rune);

    private static void AjouterJeton(StringBuilder sb, List<Rune> runes, int debut, int fin)
    {
        var jeton = Texte(runes, debut, fin);
        var cle = VocabulaireEmpreinte.Cle(jeton);
        if (VocabulaireEmpreinte.Admis(jeton, cle))
        {
            // Mot admis : recopié tel qu'écrit, sauf s'il porte des marques combinantes (émis sous la forme canonique du vocabulaire, Amendement 2 de D34).
            sb.Append(runes.GetRange(debut, fin - debut).Exists(EstMarque) ? VocabulaireEmpreinte.Canonique(cle) : jeton);
            return;
        }

        // Jeton non admis : chiffres → 9, chaque suite de lettres → X ; aucune lettre n'est conservée, même admise isolément (Amendement 2 de D34).
        var i = debut;
        while (i < fin)
        {
            if (EstChiffre(runes[i]))
            {
                sb.Append('9');
                i++;
                continue;
            }

            while (i < fin && !EstChiffre(runes[i]))
            {
                i++;
            }

            sb.Append('X');
        }
    }

    private static string Texte(List<Rune> runes, int debut, int fin)
    {
        var sb = new StringBuilder();
        for (var i = debut; i < fin; i++)
        {
            sb.Append(runes[i].ToString());
        }

        return sb.ToString();
    }

    private static void AjouterAutre(StringBuilder sb, Rune rune)
    {
        if (rune.IsBmp && PonctuationAdmise.Contains((char)rune.Value, StringComparison.Ordinal))
        {
            sb.Append((char)rune.Value);
        }
        else if (rune.Value == '\t' || Rune.GetUnicodeCategory(rune) is UnicodeCategory.SpaceSeparator or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator)
        {
            sb.Append("{U+").Append(rune.Value.ToString("X4", CultureInfo.InvariantCulture)).Append('}');
        }
        else
        {
            sb.Append('?');
        }
    }
}
