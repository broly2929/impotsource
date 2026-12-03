using System.Text;
using System.Text.RegularExpressions;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Constantes du parcours (D50, J29) : aucun littéral numérique hors 0 et 1 dans les sources du parcours ; dans les littéraux de chaîne, aucun « % » ni « € » et aucun chiffre hors code de case,
/// « 1er », références de source du glossaire et date de vérification. L'année et le taux sont injectés, jamais écrits en dur.
/// <para>Limites connues : un taux écrit en toutes lettres (« dix pour cent ») n'est pas vu ; les chaînes interpolées (<c>$"…"</c>) et brutes (<c>"""…"""</c>, verbatim <c>@"…"</c>) ne sont pas analysées comme telles (le découpage ne connaît que les chaînes ordinaires) ; les littéraux numériques sont cherchés dans le code hors commentaires et chaînes.</para>
/// Exception documentée : « 31 décembre » (aide de F1, texte définitif relu par le verificateur-fiscal le 2026-12-03, date de la règle de la situation de famille).
/// Exceptions documentées de J31 (parcours de la taxe foncière, textes définitifs du rapport du verificateur-fiscal du 2026-12-03, mot pour mot ; voir <see cref="PhrasesAdmises"/>) : l'unité « en % » des questions de taux
/// et de quote-part, l'exemple « 2,5 » de l'aide du nombre de parts, et les bornes « 0 » et « 100 » du pourcentage de la quote-part (valeur par défaut « 100 % » comprise) : ce sont des définitions mathématiques d'un pourcentage,
/// pas des constantes fiscales du millésime (aucun taux, seuil, âge ni année n'est écrit en dur). L'année, la date d'appréciation et l'année de la taxe sont injectées.
/// </summary>
public class ParcoursSourcesTests
{
    private static readonly string[] Dossiers =
    [
        Path.Combine("src", "ImpotSource.Presentation", "Modules", "Ir", "Parcours"),
        Path.Combine("src", "ImpotSource.Presentation", "Modules", "TaxeFonciere", "Parcours"),
        Path.Combine("src", "ImpotSource.Presentation", "Modules", "Lmnp", "Parcours"),
        Path.Combine("src", "ImpotSource.Presentation", "Parcours"),
    ];

    private static readonly Regex Nombre = new(@"(?<![\w.])(\d[\d_]*(?:\.\d+)?)(?:[mMdDfFuUlL]+)?(?![\w])", RegexOptions.CultureInvariant);
    private static readonly Regex Hexadecimal = new(@"(?<![\w.])0[xXbB][0-9A-Fa-f_]+", RegexOptions.CultureInvariant);
    private static readonly Regex SectionParIndice = new(@"\bSections\s*\[", RegexOptions.CultureInvariant);
    /// <summary>Phrases admises telles quelles (J31) : retirées du littéral avant la recherche d'un « % », d'un « € » ou d'un chiffre ; chacune est citée par le rapport du verificateur-fiscal, mot pour mot.</summary>
    internal static readonly string[] PhrasesAdmises =
    [
        "(taux d'imposition, en %)", "(taux, en %)", "(quote-part, en %)", "(par exemple 2,5)", "plus grand que 0 et au plus égal à 100", "la part est de 100 %",
        // J32 (parcours de la location meublée, textes définitifs du rapport du verificateur-fiscal du 2026-12-03, mot pour mot) : le rang d'un déclarant (« déclarant 1 », « déclarant 2 ») et les noms de titulaires du module (membres d'énumération),
        // identifiants et non constantes fiscales ; « déclarant 3 » ou tout autre chiffre reste refusé.
        "déclarant 1", "déclarant 2", "Declarant1", "Declarant2",
    ];

    private static readonly Regex ChiffreAdmis = new(@"[0-9][A-Z]{2}|\b1er\b|31 décembre", RegexOptions.CultureInvariant);

    internal sealed record Litteral(string Texte, string Contexte);

    /// <summary>Sépare le code (commentaires retirés, littéraux remplacés par <c>""</c>) et les littéraux de chaîne ou de caractère avec leur contexte (30 caractères de code qui précèdent).</summary>
    internal static (string Code, List<Litteral> Litteraux) Decouper(string source)
    {
        var code = new StringBuilder();
        var litteraux = new List<Litteral>();
        var i = 0;
        while (i < source.Length)
        {
            var c = source[i];
            if (c == '/' && i + 1 < source.Length && source[i + 1] == '/')
            {
                while (i < source.Length && source[i] != '\n')
                {
                    i++;
                }
            }
            else if (c == '/' && i + 1 < source.Length && source[i + 1] == '*')
            {
                var fin = source.IndexOf("*/", i + 2, StringComparison.Ordinal);
                i = fin < 0 ? source.Length : fin + 2;
            }
            else if (c is '"' or '\'')
            {
                var debut = ++i;
                while (i < source.Length && source[i] != c)
                {
                    i += source[i] == '\\' ? 2 : 1;
                }

                var contexte = code.ToString();
                contexte = Regex.Replace(contexte[Math.Max(0, contexte.Length - 40)..], @"\s+", " ");
                litteraux.Add(new Litteral(source[debut..Math.Min(i, source.Length)], contexte));
                code.Append(c).Append(c);
                i++;
            }
            else
            {
                code.Append(c);
                i++;
            }
        }

        return (code.ToString(), litteraux);
    }

    internal static IReadOnlyList<string> Violations(string fichier, string source)
    {
        var (code, litteraux) = Decouper(source);
        var violations = new List<string>();
        foreach (Match m in Nombre.Matches(code))
        {
            if (m.Groups[1].Value is not ("0" or "1"))
            {
                violations.Add($"{fichier} : littéral numérique {m.Value}");
            }
        }

        foreach (Match m in Hexadecimal.Matches(code))
        {
            violations.Add($"{fichier} : littéral hexadécimal ou binaire {m.Value}");
        }

        if (SectionParIndice.IsMatch(code))
        {
            violations.Add($"{fichier} : section lue par indice (utiliser l'identifiant de section)");
        }

        foreach (var l in litteraux)
        {
            var texte = PhrasesAdmises.Aggregate(l.Texte, (t, admise) => t.Replace(admise, string.Empty, StringComparison.Ordinal));
            if (texte.Contains('%', StringComparison.Ordinal) || texte.Contains('€', StringComparison.Ordinal))
            {
                violations.Add($"{fichier} : « % » ou « € » dans « {l.Texte} »");
            }

            var exempt = l.Contexte.TrimEnd().EndsWith("Source:", StringComparison.Ordinal) || Regex.IsMatch(l.Contexte, @"DateVerification\s*=\s*$", RegexOptions.CultureInvariant);
            if (!exempt && ChiffreAdmis.Replace(texte, string.Empty).Any(char.IsAsciiDigit))
            {
                violations.Add($"{fichier} : chiffre dans « {l.Texte} »");
            }
        }

        return violations;
    }

    private static IEnumerable<(string Fichier, string Source)> Fichiers()
    {
        var racine = SourcesAppTests.RacineDuDepot();
        foreach (var dossier in Dossiers)
        {
            foreach (var f in Directory.EnumerateFiles(Path.Combine(racine, dossier), "*.cs", SearchOption.TopDirectoryOnly))
            {
                yield return (Path.GetRelativePath(racine, f), File.ReadAllText(f));
            }
        }
    }

    [Fact]
    public void Les_sources_du_parcours_sont_trouvees()
    {
        var fichiers = Fichiers().Select(f => Path.GetFileName(f.Fichier)).ToList();
        foreach (var attendu in new[]
        {
            "ParcoursIr.cs", "DefinitionsParcoursIr.cs", "GlossaireIr.cs", "Question.cs", "ParcoursBase.cs", "ConditionParcours.cs", "Glossaire.cs",
            "ParcoursTaxeFonciere.cs", "DefinitionsParcoursTaxeFonciere.cs", "GlossaireTaxeFonciere.cs", "SaisieTaxeFonciere.cs", "GlossaireCommun.cs", "IChampParcours.cs",
            "ParcoursLmnp.cs", "DefinitionsParcoursLmnp.cs", "GlossaireLmnp.cs", "SaisieLmnp.cs", "IdQuestionLmnp.cs", "GroupeRepetable.cs",
        })
        {
            Assert.Contains(attendu, fichiers);
        }
    }

    [Fact]
    public void Le_controle_detecte_les_litteraux_interdits()
    {
        Assert.NotEmpty(Violations("x.cs", "var a = 10m;"));
        Assert.NotEmpty(Violations("x.cs", "var a = 2025;"));
        Assert.NotEmpty(Violations("x.cs", "var a = 0.5m;"));
        Assert.NotEmpty(Violations("x.cs", "var a = 0x10;"));
        Assert.NotEmpty(Violations("x.cs", "var a = 0b101;"));
        Assert.NotEmpty(Violations("x.cs", "var s = Sections[Debut + 1];"));
        Assert.Empty(Violations("x.cs", "var s = Section(IdSectionIr.Pas);"));
        Assert.NotEmpty(Violations("x.cs", "var a = \"Déduction de 10 %\";"));
        Assert.NotEmpty(Violations("x.cs", "var a = \"Plafond 1 500 €\";"));
        Assert.NotEmpty(Violations("x.cs", "var a = \"En 2025\";"));
        Assert.NotEmpty(Violations("x.cs", "var a = \"Au 1 janvier\";"));
        Assert.Empty(Violations("x.cs", "var a = 0; var b = 1; // 2025 en commentaire\n/// <summary>10 %</summary>\nvar c = \"(case 1AJ) au 1er janvier\"; var P2 = 1;"));
        Assert.Empty(Violations("x.cs", "new(Source: \"CGI art. 196, 2e al.\")"));
        Assert.Empty(Violations("x.cs", "const string DateVerification = \"2026-12-03\";"));
        Assert.Empty(Violations("x.cs", "var a = \"le 31 décembre\";"));
        Assert.NotEmpty(Violations("x.cs", "var a = \"CGI 2e al.\";"));
        // J31 : seules les phrases citées par le rapport sont admises ; un taux, une borne ou un exemple écrits autrement restent refusés.
        Assert.Empty(Violations("x.cs", "var a = \"Quel taux (taux d'imposition, en %) ?\";"));
        Assert.Empty(Violations("x.cs", "var a = \"Avec sa virgule (par exemple 2,5). Vide, la part est de 100 %.\";"));
        Assert.NotEmpty(Violations("x.cs", "var a = \"Vide, la part est de 50 %.\";"));
        Assert.NotEmpty(Violations("x.cs", "var a = \"Un taux de 10 %\";"));
        Assert.NotEmpty(Violations("x.cs", "var a = \"par exemple 3,5\";"));
        // J32 : le rang d'un déclarant et les noms de titulaires sont admis ; un autre rang ou un nombre accolé reste refusé.
        Assert.Empty(Violations("x.cs", "var a = \"Vous (déclarant 1) ou votre conjoint (déclarant 2)\"; var b = \"Declarant1\";"));
        Assert.NotEmpty(Violations("x.cs", "var a = \"le déclarant 3\";"));
        Assert.NotEmpty(Violations("x.cs", "var a = \"Declarant3\";"));
    }

    [Fact]
    public void Aucun_litteral_numerique_ni_pourcentage_ni_euro_ni_chiffre_en_dur_dans_les_sources_du_parcours()
    {
        var violations = Fichiers().SelectMany(f => Violations(f.Fichier, f.Source)).ToList();
        Assert.True(violations.Count == 0, string.Join("\n", violations));
    }
}
