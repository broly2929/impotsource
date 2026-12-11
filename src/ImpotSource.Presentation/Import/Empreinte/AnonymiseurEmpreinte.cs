using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ImpotSource.Presentation.Import.Empreinte;

/// <summary>
/// Anonymisation d'une ligne de texte par <b>liste blanche</b> (D34, format 4 : D54), fonction pure, sans E/S. Toute suite de chiffres Unicode (Nd, Nl, No), séparateurs de groupe internes
/// compris (espace de catégorie Zs, dont U+00A0 et U+202F, ou point, entre deux suites de chiffres), devient le jeton « {N} » (un seul, quelle que soit la longueur) ; une virgule entre deux
/// chiffres reste visible (« {N},{N} »). Mot (suite de lettres, de marques et de chiffres) conservé tel qu'écrit seulement s'il appartient au <see cref="VocabulaireEmpreinte"/> (codes de case
/// alphanumériques compris), sinon « X » (un seul, y compris pour un jeton mixte lettres et chiffres). Ponctuation et symboles de <see cref="PonctuationAdmise"/> recopiés ; espaces spéciales
/// rendues visibles (« {U+00A0} ») ; tout autre point de code (une paire de substitution compte pour un) → « ? ». Aucune valeur de chiffre ne survit.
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

            var fin = FinDeJeton(runes, i);
            if (EstNombre(runes, i, fin))
            {
                fin = FinDuGroupeDeChiffres(runes, fin);
                sb.Append(JetonNombre);
            }
            else
            {
                AjouterMot(sb, runes, i, fin);
            }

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

    /// <summary>Jeton qui remplace toute suite de chiffres (format 4, D54).</summary>
    internal const string JetonNombre = "{N}";

    private static int FinDeJeton(List<Rune> runes, int debut)
    {
        var fin = debut;
        while (fin < runes.Count && EstJeton(runes[fin]))
        {
            fin++;
        }

        return fin;
    }

    private static bool EstNombre(List<Rune> runes, int debut, int fin)
    {
        for (var i = debut; i < fin; i++)
        {
            if (!EstChiffre(runes[i]))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Prolonge un nombre à travers ses séparateurs de groupe : un seul séparateur (espace Zs ou point) entre deux suites de chiffres ; la virgule n'en fait pas partie.</summary>
    private static int FinDuGroupeDeChiffres(List<Rune> runes, int fin)
    {
        while (fin + 1 < runes.Count && EstSeparateurDeGroupe(runes[fin]) && EstJeton(runes[fin + 1]))
        {
            var suivante = FinDeJeton(runes, fin + 1);
            if (!EstNombre(runes, fin + 1, suivante))
            {
                break;
            }

            fin = suivante;
        }

        return fin;
    }

    private static bool EstSeparateurDeGroupe(Rune rune) => rune.Value == '.' || Rune.GetUnicodeCategory(rune) == UnicodeCategory.SpaceSeparator;

    private static void AjouterMot(StringBuilder sb, List<Rune> runes, int debut, int fin)
    {
        var jeton = Texte(runes, debut, fin);
        var cle = VocabulaireEmpreinte.Cle(jeton);
        if (VocabulaireEmpreinte.Admis(jeton, cle))
        {
            // Mot admis : recopié tel qu'écrit, sauf s'il porte des marques combinantes (émis sous la forme canonique du vocabulaire, Amendement 2 de D34).
            sb.Append(runes.GetRange(debut, fin - debut).Exists(EstMarque) ? VocabulaireEmpreinte.Canonique(cle) : jeton);
            return;
        }

        // Mot non admis, y compris un jeton mixte (lettres et chiffres) : un seul « X » ; aucune lettre ni aucun chiffre n'est conservé.
        sb.Append('X');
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

    private static bool EstPonctuationAdmise(Rune rune) => rune.IsBmp && PonctuationAdmise.Contains((char)rune.Value, StringComparison.Ordinal);

    private static bool EstEspaceRendueVisible(Rune rune) =>
        rune.Value == '\t' || Rune.GetUnicodeCategory(rune) is UnicodeCategory.SpaceSeparator or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator;

    /// <summary>
    /// Caractère « non admis » (format 6, J53) : ni lettre, marque ou chiffre (qui forment des jetons), ni ponctuation admise, ni espace rendue visible ; l'anonymiseur le rend « ? ». Sert au décompte par police du bloc « Polices »
    /// (le glyphe non résolu U+FFFD, déjà compté à part, en est exclu par l'appelant).
    /// </summary>
    internal static bool EstRejete(Rune rune) => !EstJeton(rune) && !EstPonctuationAdmise(rune) && !EstEspaceRendueVisible(rune);

    private static void AjouterAutre(StringBuilder sb, Rune rune)
    {
        if (EstPonctuationAdmise(rune))
        {
            sb.Append((char)rune.Value);
        }
        else if (EstEspaceRendueVisible(rune))
        {
            sb.Append("{U+").Append(rune.Value.ToString("X4", CultureInfo.InvariantCulture)).Append('}');
        }
        else
        {
            sb.Append('?');
        }
    }
}
