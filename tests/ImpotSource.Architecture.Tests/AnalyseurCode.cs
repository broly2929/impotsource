using System.Text;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Petit analyseur lexical de sources C# (J52 passe 2c) : renvoie le CODE d'un fichier, c'est-à-dire le texte sans commentaires (<c>//</c>, <c>///</c>, <c>/* */</c>) et sans
/// littéraux de chaîne ni de caractère (chaînes ordinaires, verbatim <c>@"…"</c>, interpolées <c>$"…"</c>, brutes <c>"""…"""</c>). Les numéros de ligne sont conservés
/// (chaque retour à la ligne est reproduit). Dans une chaîne interpolée, le contenu des trous <c>{ … }</c> est du code et est conservé ; un littéral imbriqué dans un trou
/// est ignoré comme tout littéral. Ce n'est pas un compilateur : directives <c>#if</c> et littéraux exotiques non traités, ce qui suffit aux sources du dépôt.
/// </summary>
internal static class AnalyseurCode
{
    internal static string Code(string source)
    {
        var sortie = new StringBuilder(source.Length);
        var i = 0;
        while (i < source.Length)
        {
            var c = source[i];
            if (c == '/' && Suivant(source, i) == '/')
            {
                while (i < source.Length && source[i] != '\n')
                {
                    i++;
                }
            }
            else if (c == '/' && Suivant(source, i) == '*')
            {
                i += 2;
                while (i < source.Length && !(source[i] == '*' && Suivant(source, i) == '/'))
                {
                    Conserver(source[i], sortie);
                    i++;
                }

                i += 2;
            }
            else if (c == '"' || ((c == '$' || c == '@') && EstDebutDeChaine(source, i)))
            {
                i = Chaine(source, i, sortie);
            }
            else if (c == '\'')
            {
                i = Caractere(source, i);
            }
            else
            {
                sortie.Append(c);
                i++;
            }
        }

        return sortie.ToString();
    }

    private static char Suivant(string s, int i) => i + 1 < s.Length ? s[i + 1] : '\0';

    private static void Conserver(char c, StringBuilder sortie)
    {
        if (c == '\n')
        {
            sortie.Append('\n');
        }
    }

    /// <summary>Vrai pour <c>$"</c>, <c>@"</c>, <c>$@"</c>, <c>@$"</c>, <c>$$"""</c> (préfixes suivis d'un guillemet).</summary>
    private static bool EstDebutDeChaine(string s, int i)
    {
        var j = i;
        while (j < s.Length && (s[j] == '$' || s[j] == '@'))
        {
            j++;
        }

        return j < s.Length && s[j] == '"' && j - i <= 3;
    }

    private static int Caractere(string s, int i)
    {
        var j = i + 1;
        while (j < s.Length && s[j] != '\'' && s[j] != '\n')
        {
            j += s[j] == '\\' ? 2 : 1;
        }

        return j + 1;
    }

    private static int Chaine(string s, int debut, StringBuilder sortie)
    {
        var i = debut;
        var interpolee = false;
        var verbatim = false;
        var dollars = 0;
        while (s[i] != '"')
        {
            if (s[i] == '$')
            {
                interpolee = true;
                dollars++;
            }
            else
            {
                verbatim = true;
            }

            i++;
        }

        var guillemets = 0;
        while (i + guillemets < s.Length && s[i + guillemets] == '"')
        {
            guillemets++;
        }

        if (guillemets >= 3)
        {
            return ChaineBrute(s, i, guillemets, interpolee ? dollars : 0, sortie);
        }

        i++;
        while (i < s.Length)
        {
            var c = s[i];
            if (c == '"')
            {
                if (verbatim && Suivant(s, i) == '"')
                {
                    i += 2;
                    continue;
                }

                return i + 1;
            }

            if (c == '\\' && !verbatim)
            {
                i += 2;
                continue;
            }

            if (interpolee && c == '{')
            {
                if (Suivant(s, i) == '{')
                {
                    i += 2;
                    continue;
                }

                i = Trou(s, i + 1, sortie);
                continue;
            }

            Conserver(c, sortie);
            i++;
        }

        return i;
    }

    private static int ChaineBrute(string s, int i, int guillemets, int dollars, StringBuilder sortie)
    {
        i += guillemets;
        while (i < s.Length)
        {
            if (s[i] == '"')
            {
                var n = 0;
                while (i + n < s.Length && s[i + n] == '"')
                {
                    n++;
                }

                if (n >= guillemets)
                {
                    return i + n;
                }

                i += n;
                continue;
            }

            if (dollars > 0 && s[i] == '{')
            {
                var n = 0;
                while (i + n < s.Length && s[i + n] == '{')
                {
                    n++;
                }

                if (n >= dollars)
                {
                    i = Trou(s, i + dollars, sortie);
                    continue;
                }

                i += n;
                continue;
            }

            Conserver(s[i], sortie);
            i++;
        }

        return i;
    }

    /// <summary>Trou d'interpolation : le code jusqu'à l'accolade fermante correspondante est conservé (les littéraux qu'il contient sont ignorés).</summary>
    private static int Trou(string s, int i, StringBuilder sortie)
    {
        var profondeur = 1;
        var code = new StringBuilder();
        while (i < s.Length && profondeur > 0)
        {
            var c = s[i];
            if (c == '"')
            {
                i = Chaine(s, i, code);
                continue;
            }

            if (c == '{')
            {
                profondeur++;
            }
            else if (c == '}')
            {
                profondeur--;
                if (profondeur == 0)
                {
                    i++;
                    break;
                }
            }

            code.Append(c);
            i++;
        }

        sortie.Append(' ').Append(code).Append(' ');
        return i;
    }
}
