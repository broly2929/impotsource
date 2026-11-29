using System.Text.RegularExpressions;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Contrôle des sources de <c>ImpotSource.App</c> (D27) : l'application WPF n'est pas construite sous Linux, donc ses fichiers (.cs, .xaml, .csproj) sont lus
/// depuis la racine du dépôt. Aucun réseau, aucune E/S de fichier, aucune référence de paquet : la vue ne contient que du XAML et du code-behind réduit.
/// </summary>
public class SourcesAppTests
{
    private static readonly string[] Extensions = [".cs", ".xaml", ".csproj"];

    /// <summary>Jetons interdits : sous-chaînes pour les noms de types et d'espaces de noms, mots entiers pour les noms courts (« File. », « Directory. », « Registry »).</summary>
    private static readonly (string Nom, Regex Motif)[] Interdits =
    [
        ("System.Net", new Regex(Regex.Escape("System.Net"), RegexOptions.CultureInvariant)),
        ("HttpClient", new Regex("HttpClient", RegexOptions.CultureInvariant)),
        ("WebClient", new Regex("WebClient", RegexOptions.CultureInvariant)),
        ("Socket", new Regex("Socket", RegexOptions.CultureInvariant)),
        ("System.IO", new Regex(Regex.Escape("System.IO"), RegexOptions.CultureInvariant)),
        ("File.", new Regex(@"\bFile\.", RegexOptions.CultureInvariant)),
        ("Directory.", new Regex(@"\bDirectory\.", RegexOptions.CultureInvariant)),
        ("Process.Start", new Regex(Regex.Escape("Process.Start"), RegexOptions.CultureInvariant)),
        ("PackageReference", new Regex("PackageReference", RegexOptions.CultureInvariant)),
        ("Registry", new Regex(@"\bRegistry\b", RegexOptions.CultureInvariant)),
    ];

    internal static string RacineDuDepot()
    {
        var dossier = new DirectoryInfo(AppContext.BaseDirectory);
        while (dossier is not null && !File.Exists(Path.Combine(dossier.FullName, "ImpotSource.sln")))
        {
            dossier = dossier.Parent;
        }

        return dossier?.FullName ?? throw new InvalidOperationException("Racine du dépôt introuvable (ImpotSource.sln).");
    }

    private static IEnumerable<string> FichiersApp()
    {
        var app = Path.Combine(RacineDuDepot(), "src", "ImpotSource.App");
        var separateurs = new[] { Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar };
        return Directory.EnumerateFiles(app, "*", SearchOption.AllDirectories)
            .Where(f => Extensions.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase))
            .Where(f => !separateurs.Any(s => f.Contains(s, StringComparison.Ordinal)));
    }

    internal static IReadOnlyList<string> Violations(IEnumerable<(string Fichier, string Contenu)> fichiers) =>
        fichiers.SelectMany(f => Interdits.Where(i => i.Motif.IsMatch(f.Contenu)).Select(i => $"{f.Fichier} : {i.Nom}")).ToList();

    [Fact]
    public void Les_sources_d_App_sont_trouvees()
    {
        // Garde-fou : un contrôle sur zéro fichier passerait sans rien prouver.
        var fichiers = FichiersApp().Select(Path.GetFileName).ToList();
        Assert.Contains("ImpotSource.App.csproj", fichiers);
        Assert.Contains("MainWindow.xaml", fichiers);
        Assert.Contains("MainWindow.xaml.cs", fichiers);
    }

    [Fact]
    public void Le_controle_detecte_chaque_jeton_interdit()
    {
        foreach (var (nom, _) in Interdits)
        {
            Assert.NotEmpty(Violations([("x.cs", $"var a = {nom} ;")]));
        }

        Assert.Empty(Violations([("x.cs", "var profil = Profile.Nom; // ProjectReference")]));
    }

    [Fact]
    public void Les_sources_d_App_n_utilisent_ni_reseau_ni_fichier_ni_paquet()
    {
        var violations = Violations(FichiersApp().Select(f => (Path.GetRelativePath(RacineDuDepot(), f), File.ReadAllText(f))));
        Assert.True(violations.Count == 0, "Jetons interdits dans App (D27) : " + string.Join(" ; ", violations));
    }
}
