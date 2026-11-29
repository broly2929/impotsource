using System.Text.RegularExpressions;

namespace ImpotSource.Architecture.Tests;

/// <summary>Source unique de la version (D30) : seul <c>Directory.Build.props</c> déclare la version ; aucun projet de src/ ou tests/ ne la redéfinit.</summary>
public class VersionUniqueTests
{
    private static readonly Regex Balises = new(@"<(Version|VersionPrefix|VersionSuffix|AssemblyVersion|FileVersion|InformationalVersion)\b[^>]*>", RegexOptions.CultureInvariant);

    internal static IReadOnlyList<string> Violations(IEnumerable<(string Fichier, string Contenu)> fichiers) =>
        fichiers.SelectMany(f => Balises.Matches(f.Contenu).Select(m => $"{f.Fichier} : {m.Value}")).ToList();

    private static IEnumerable<(string Fichier, string Contenu)> Projets()
    {
        var racine = SourcesAppTests.RacineDuDepot();
        var separateurs = new[] { Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar };
        return new[] { "src", "tests" }
            .SelectMany(d => Directory.EnumerateFiles(Path.Combine(racine, d), "*", SearchOption.AllDirectories))
            .Where(f => f.EndsWith(".props", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".targets", StringComparison.OrdinalIgnoreCase))
            .Where(f => !separateurs.Any(s => f.Contains(s, StringComparison.Ordinal)))
            .Select(f => (Path.GetRelativePath(racine, f), File.ReadAllText(f)))
            .ToList();
    }

    [Fact]
    public void Directory_Build_props_declare_une_seule_balise_Version()
    {
        var props = File.ReadAllText(Path.Combine(SourcesAppTests.RacineDuDepot(), "Directory.Build.props"));
        Assert.Single(Regex.Matches(props, @"<Version>[^<]+</Version>", RegexOptions.CultureInvariant));
        Assert.DoesNotContain("<VersionPrefix", props, StringComparison.Ordinal);
        Assert.DoesNotContain("<AssemblyVersion", props, StringComparison.Ordinal);
        Assert.DoesNotContain("<FileVersion", props, StringComparison.Ordinal);
        Assert.DoesNotContain("<InformationalVersion", props, StringComparison.Ordinal);
    }

    [Fact]
    public void Aucun_projet_ne_redefinit_la_version()
    {
        var projets = Projets().ToList();
        Assert.True(projets.Count >= 8, "Moins de 8 projets trouvés : le contrôle ne prouve rien.");
        var violations = Violations(projets);
        Assert.True(violations.Count == 0, "Version redéfinie hors de Directory.Build.props : " + string.Join(" ; ", violations));
    }

    [Fact]
    public void Le_controle_detecte_une_redefinition()
    {
        Assert.Single(Violations([("a.csproj", "<PropertyGroup><Version>9.9.9</Version></PropertyGroup>")]));
        Assert.Single(Violations([("a.csproj", "<AssemblyVersion>1.0.0.0</AssemblyVersion>")]));
        Assert.Single(Violations([("a.csproj", "<InformationalVersion>1</InformationalVersion>")]));
        Assert.Empty(Violations([("a.csproj", "<PackageReference Include=\"x\" Version=\"1.0\" />")]));
    }
}
