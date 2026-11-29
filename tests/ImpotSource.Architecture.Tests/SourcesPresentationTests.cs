using System.Text.RegularExpressions;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Contrôle des sources de <c>ImpotSource.Presentation</c> (D28) : l'analyseur d'API bannies (RS0030) interdit <c>System.IO</c> dans Presentation ; sa suppression
/// n'est admise que dans le fichier du stockage disque, seul à toucher le système de fichiers.
/// </summary>
public class SourcesPresentationTests
{
    internal const string FichierStockageDisque = "src/ImpotSource.Presentation/Enregistrement/Disque/StockageLocal.cs";

    private static readonly Regex SuppressionRs0030 = new(
        @"#\s*pragma\s+warning\s+disable[^\r\n]*\bRS0030\b|#\s*pragma\s+warning\s+disable[ \t]*(?://[^\r\n]*)?(?:\r|\n|$)|SuppressMessage\s*\([^)]*RS0030|<NoWarn>[^<]*RS0030|dotnet_diagnostic\.RS0030|\bId\s*=\s*""RS0030""",
        RegexOptions.CultureInvariant | RegexOptions.Multiline);

    private static readonly string[] Extensions = [".cs", ".csproj", ".editorconfig", ".props", ".targets", ".globalconfig", ".ruleset"];

    private static IEnumerable<string> Fichiers()
    {
        var racine = SourcesAppTests.RacineDuDepot();
        var dossier = Path.Combine(racine, "src", "ImpotSource.Presentation");
        var exclus = new[] { Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar };
        var projet = Directory.EnumerateFiles(dossier, "*", SearchOption.AllDirectories)
            .Where(f => Extensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase))
            .Where(f => !exclus.Any(s => f.Contains(s, StringComparison.Ordinal)));

        // Configuration héritée : de la racine du dépôt jusqu'au dossier du projet (.editorconfig, Directory.Build.*, *.globalconfig, *.ruleset).
        var heritee = new[] { racine, Path.Combine(racine, "src"), dossier }.SelectMany(d => Directory.EnumerateFiles(d)
            .Where(f => Path.GetFileName(f) is ".editorconfig" or ".globalconfig" || Path.GetFileName(f).StartsWith("Directory.Build.", StringComparison.Ordinal)
                || Path.GetExtension(f) is ".globalconfig" or ".ruleset"));
        return projet.Concat(heritee).Distinct(StringComparer.Ordinal);
    }

    internal static IReadOnlyList<string> Violations(IEnumerable<(string Fichier, string Contenu)> fichiers) =>
        fichiers.Where(f => f.Fichier != FichierStockageDisque && SuppressionRs0030.IsMatch(f.Contenu)).Select(f => f.Fichier).ToList();

    [Fact]
    public void Le_controle_detecte_les_formes_de_suppression()
    {
        Assert.NotEmpty(Violations([("x.cs", "#pragma warning disable RS0030")]));
        Assert.NotEmpty(Violations([("x.cs", "#pragma warning disable CS1591, RS0030 // motif")]));
        Assert.NotEmpty(Violations([("x.cs", "[SuppressMessage(\"Usage\", \"RS0030:Do not use banned APIs\")]")]));
        Assert.NotEmpty(Violations([("x.csproj", "<NoWarn>$(NoWarn);RS0030</NoWarn>")]));
        Assert.NotEmpty(Violations([("x.cs", "#pragma warning disable")]));
        Assert.NotEmpty(Violations([("x.cs", "#pragma warning disable // tout")]));
        Assert.NotEmpty(Violations([("x.cs", "#pragma warning disable\r\nvar a = 1;")]));
        Assert.NotEmpty(Violations([("x.globalconfig", "dotnet_diagnostic.RS0030.severity = none")]));
        Assert.NotEmpty(Violations([("x.ruleset", "<Rule Id=\"RS0030\" Action=\"None\" />")]));
        Assert.NotEmpty(Violations([(".editorconfig", "dotnet_diagnostic.RS0030.severity = none")]));
        Assert.Empty(Violations([("x.cs", "#pragma warning disable CS1591")]));
        Assert.Empty(Violations([(FichierStockageDisque, "#pragma warning disable RS0030")]));
    }

    [Fact]
    public void Le_fichier_du_stockage_disque_existe_et_cite_D28()
    {
        var chemin = Path.Combine(SourcesAppTests.RacineDuDepot(), FichierStockageDisque.Replace('/', Path.DirectorySeparatorChar));
        Assert.True(File.Exists(chemin), chemin);
        var contenu = File.ReadAllText(chemin);
        Assert.Matches(SuppressionRs0030, contenu);
        Assert.Contains("D28", contenu, StringComparison.Ordinal);
    }

    [Fact]
    public void RS0030_n_est_supprime_que_dans_le_fichier_du_stockage_disque()
    {
        var fichiers = Fichiers().Select(f => (Path.GetRelativePath(SourcesAppTests.RacineDuDepot(), f).Replace(Path.DirectorySeparatorChar, '/'), File.ReadAllText(f))).ToList();
        Assert.Contains(fichiers, f => f.Item1.EndsWith("MainViewModel.cs", StringComparison.Ordinal));
        Assert.Contains(fichiers, f => f.Item1 == "Directory.Build.props");
        Assert.Contains(fichiers, f => f.Item1 == ".editorconfig");
        var violations = Violations(fichiers);
        Assert.True(violations.Count == 0, "RS0030 supprimé hors du stockage disque (D28) : " + string.Join(" ; ", violations));
    }
}
