using System.Security.Cryptography;
using System.Text.RegularExpressions;
using ImpotSource.Presentation;

namespace ImpotSource.Architecture.Tests;

/// <summary>Licences des composants tiers embarqués (D33) : copie versionnée de la licence de PdfPig, version épinglée, « À propos », avis tiers de la publication.</summary>
public class LicencesTiersTests
{
    internal const string EmpreinteAttendue = "4c510e162f896ea43b4b1cf1b743641d7c756f1004d0e5eaf0615b28b7ded409";

    /// <summary>SHA-256 du texte UTF-8 dont les fins de ligne sont normalisées en LF : indépendant des fins de ligne du checkout (J23a, 0.22.1).</summary>
    internal static string EmpreinteNormalisee(byte[] octets)
    {
        var texte = System.Text.Encoding.UTF8.GetString(octets).ReplaceLineEndings("\n");
        return Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(texte))).ToLowerInvariant();
    }

    private static string Racine => SourcesAppTests.RacineDuDepot();

    private static string Dossier => Path.Combine(Racine, "tools", "licences-tiers");

    private static IEnumerable<(string Projet, string Nom, string Version)> PaquetsEmbarques()
    {
        var motif = new Regex(@"<PackageReference\b(?<attrs>[^>]*?)(/>|>(?<corps>.*?)</PackageReference>)", RegexOptions.Singleline | RegexOptions.CultureInvariant);
        foreach (var csproj in Directory.EnumerateFiles(Path.Combine(Racine, "src"), "*.csproj", SearchOption.AllDirectories))
        {
            foreach (Match m in motif.Matches(File.ReadAllText(csproj)))
            {
                var texte = m.Value;
                if (Regex.IsMatch(texte, @"PrivateAssets\s*(=\s*""|>)\s*all", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
                {
                    continue;
                }

                var nom = Regex.Match(m.Groups["attrs"].Value, @"Include=""([^""]+)""").Groups[1].Value;
                var version = Regex.Match(m.Groups["attrs"].Value, @"Version=""([^""]+)""").Groups[1].Value;
                yield return (Path.GetFileName(csproj), nom, version);
            }
        }
    }

    [Fact]
    public void La_copie_de_la_licence_de_PdfPig_a_l_empreinte_attendue()
    {
        var octets = File.ReadAllBytes(Path.Combine(Dossier, "PdfPig-0.1.16-LICENSE.txt"));

        Assert.Equal(EmpreinteAttendue, EmpreinteNormalisee(octets));
    }

    [Fact]
    public void La_version_epinglee_de_PdfPig_est_celle_du_nom_du_fichier_de_licence()
    {
        var csproj = File.ReadAllText(Path.Combine(Racine, "src", "ImpotSource.Presentation", "ImpotSource.Presentation.csproj"));
        var version = Regex.Match(csproj, @"<PackageReference Include=""PdfPig"" Version=""([^""]+)""").Groups[1].Value;

        Assert.NotEmpty(version);
        Assert.True(File.Exists(Path.Combine(Dossier, $"PdfPig-{version}-LICENSE.txt")), "Licence de PdfPig " + version + " absente de tools/licences-tiers/ : copier la LICENSE amont (D33).");
    }

    [Fact]
    public void Tout_paquet_embarque_est_cite_dans_A_propos_et_a_sa_copie_de_licence()
    {
        var paquets = PaquetsEmbarques().ToList();
        Assert.Contains(paquets, p => p.Nom == "PdfPig");
        foreach (var (projet, nom, version) in paquets)
        {
            Assert.Contains($"{nom} {version}", InformationsApplication.ComposantsTiers, StringComparison.Ordinal);
            Assert.True(File.Exists(Path.Combine(Dossier, $"{nom}-{version}-LICENSE.txt")), $"{projet} : licence de {nom} {version} absente de tools/licences-tiers/.");
        }
    }

    [Fact]
    public void A_propos_cite_PdfPig_Apache_avec_section_BSD_et_renvoie_aux_avis()
    {
        var t = InformationsApplication.ComposantsTiers;

        Assert.Contains("PdfPig 0.1.16", t, StringComparison.Ordinal);
        Assert.Contains("Apache-2.0", t, StringComparison.Ordinal);
        Assert.Contains("BSD", t, StringComparison.Ordinal);
        Assert.Contains("THIRD-PARTY-NOTICES.txt", t, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("publier-exe.sh", "THIRD-PARTY-NOTICES\"")]
    [InlineData("publier-exe.ps1", "THIRD-PARTY-NOTICES\"")]
    public void Les_scripts_de_publication_ajoutent_la_section_PdfPig_apres_l_avis_du_runtime(string script, string finEnTeteRuntime)
    {
        var texte = File.ReadAllText(Path.Combine(Racine, "tools", script));
        const string EnTetePdfPig = "\"PdfPig 0.1.16 (Apache-2.0 ; inclut une section BSD) : LICENSE amont (D33)\"";
        var enTeteRuntime = texte.IndexOf(" : " + finEnTeteRuntime, StringComparison.Ordinal);
        var enTetePdfPig = texte.IndexOf(EnTetePdfPig, StringComparison.Ordinal);

        Assert.True(enTeteRuntime > 0, "en-tête de l'avis du runtime introuvable");
        Assert.True(enTetePdfPig > enTeteRuntime, "la section PdfPig doit suivre l'avis du runtime");
        // La section PdfPig est la dernière : aucun en-tête de paquet runtime après elle, et celui de l'avis du runtime est le dernier avant elle.
        Assert.DoesNotContain("App.Runtime.win-x64", texte[enTetePdfPig..].Split('\n')[0], StringComparison.Ordinal);
        Assert.DoesNotContain(" : LICENSE\"", texte[(enTetePdfPig + EnTetePdfPig.Length)..], StringComparison.Ordinal);
        Assert.DoesNotContain(" : THIRD-PARTY-NOTICES\"", texte[(enTetePdfPig + EnTetePdfPig.Length)..], StringComparison.Ordinal);
        Assert.Equal(enTeteRuntime, texte.LastIndexOf(" : " + finEnTeteRuntime, enTetePdfPig, StringComparison.Ordinal));
        Assert.Contains("licences-tiers/PdfPig-0.1.16-LICENSE.txt", texte[enTeteRuntime..], StringComparison.Ordinal);
    }
}
