using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;
using System.Reflection.PortableExecutable;
using System.Text;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Encodage (D34) : tous les fichiers texte versionnés sont en UTF-8 strict ; le compilateur est configuré pour lire les sources en UTF-8 (<c>CodePage</c> 65001) ; le message
/// « aucune case reconnue » est correct dans les métadonnées compilées de l'assembly de Presentation (tas des chaînes littérales « #US »).
/// </summary>
public class EncodageTests
{
    private static readonly string[] ExtensionsTexte =
    [
        ".cs", ".xaml", ".json", ".md", ".csproj", ".props", ".targets", ".txt", ".sh", ".ps1", ".yml", ".yaml", ".slnf", ".sln", ".editorconfig", ".gitignore", ".gitattributes",
        ".config", ".globalconfig", ".ruleset", ".resx", ".xml", ".manifest",
    ];

    private static readonly string[] NomsTexteSansExtension = ["LICENSE", "NOTICE", "CODEOWNERS", "pre-commit", "commit-msg", "pre-push"];

    private static readonly string[] DossiersIgnores = ["bin", "obj", ".git", ".vs", "node_modules", "publish"];

    private static IEnumerable<string> FichiersTexte(string dossier)
    {
        foreach (var fichier in Directory.EnumerateFiles(dossier))
        {
            var nom = Path.GetFileName(fichier);
            if (ExtensionsTexte.Contains(Path.GetExtension(fichier), StringComparer.OrdinalIgnoreCase) || NomsTexteSansExtension.Contains(nom, StringComparer.Ordinal))
            {
                yield return fichier;
            }
        }

        foreach (var sous in Directory.EnumerateDirectories(dossier))
        {
            if (!DossiersIgnores.Contains(Path.GetFileName(sous), StringComparer.OrdinalIgnoreCase))
            {
                foreach (var fichier in FichiersTexte(sous))
                {
                    yield return fichier;
                }
            }
        }
    }

    [Fact]
    public void Tous_les_fichiers_texte_du_depot_sont_en_UTF_8_strict()
    {
        var racine = SourcesAppTests.RacineDuDepot();
        var strict = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
        var fichiers = FichiersTexte(racine).ToList();
        Assert.Contains(fichiers, f => f.EndsWith("Directory.Build.props", StringComparison.Ordinal));
        Assert.Contains(fichiers, f => f.EndsWith("DocumentFoyer.Import.cs", StringComparison.Ordinal));
        Assert.Contains(fichiers, f => f.EndsWith("MainWindow.xaml", StringComparison.Ordinal));
        Assert.Contains(fichiers, f => f.EndsWith("decisions.md", StringComparison.Ordinal));
        Assert.Contains(fichiers, f => f.EndsWith("ImpotSource.Linux.slnf", StringComparison.Ordinal));

        var invalides = new List<string>();
        foreach (var fichier in fichiers)
        {
            try
            {
                _ = strict.GetString(File.ReadAllBytes(fichier));
            }
            catch (DecoderFallbackException)
            {
                invalides.Add(Path.GetRelativePath(racine, fichier));
            }
        }

        Assert.True(invalides.Count == 0, "Fichiers qui ne sont pas en UTF-8 strict : " + string.Join(", ", invalides));
    }

    [Fact]
    public void Tout_script_PowerShell_du_depot_commence_par_un_BOM_UTF_8()
    {
        // Windows PowerShell 5.1 lit en page ANSI un script sans BOM : les accents s'affichent mal (« RÃ©sultat »). PowerShell 7 lit les deux.
        var racine = SourcesAppTests.RacineDuDepot();
        var scripts = FichiersTexte(racine).Where(f => f.EndsWith(".ps1", StringComparison.OrdinalIgnoreCase)).ToList();
        Assert.Contains(scripts, f => f.EndsWith("publier-exe.ps1", StringComparison.Ordinal));
        Assert.Contains(scripts, f => f.EndsWith("fumee-exe.ps1", StringComparison.Ordinal));

        var sansBom = scripts.Where(f => !CommenceParBom(File.ReadAllBytes(f))).Select(f => Path.GetRelativePath(racine, f)).ToList();

        Assert.True(sansBom.Count == 0, "Scripts PowerShell sans BOM UTF-8 (EF BB BF) : " + string.Join(", ", sansBom));
    }

    [Fact]
    public void Le_controle_du_BOM_distingue_un_fichier_avec_et_sans_BOM()
    {
        Assert.True(CommenceParBom([0xEF, 0xBB, 0xBF, 0x3C]));
        Assert.False(CommenceParBom([0x3C, 0x23, 0x0A]));
        Assert.False(CommenceParBom([0xEF, 0xBB]));
        Assert.False(CommenceParBom([]));
    }

    private static bool CommenceParBom(byte[] octets) => octets.Length >= 3 && octets[0] == 0xEF && octets[1] == 0xBB && octets[2] == 0xBF;

    [Fact]
    public void Le_controle_d_encodage_detecte_un_fichier_invalide()
    {
        var strict = new UTF8Encoding(false, true);

        Assert.Throws<DecoderFallbackException>(() => strict.GetString([0x72, 0x69, 0x65, 0x6E, 0x20, 0xE0, 0x20, 0x69]));   // « rien à i » en Windows-1252
        Assert.Equal("rien à", strict.GetString([0x72, 0x69, 0x65, 0x6E, 0x20, 0xC3, 0xA0]));
    }

    [Fact]
    public void Le_compilateur_lit_les_sources_en_UTF_8()
    {
        var props = File.ReadAllText(Path.Combine(SourcesAppTests.RacineDuDepot(), "Directory.Build.props"), Encoding.UTF8);

        Assert.Contains("<CodePage>65001</CodePage>", props, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_message_aucune_case_reconnue_est_correct_dans_les_metadonnees_compilees_de_Presentation()
    {
        var attendu = "Aucune case reconnue dans ce PDF : rien " + char.ConvertFromUtf32(0x00E0) + " importer.";
        using var flux = File.OpenRead(Assemblies.Presentation.Location);
        using var pe = new PEReader(flux);
        var reader = pe.GetMetadataReader();

        var chaines = new List<string>();
        var handle = MetadataTokens.UserStringHandle(0);
        while (true)
        {
            handle = reader.GetNextHandle(handle);
            if (handle.IsNil)
            {
                break;
            }

            chaines.Add(reader.GetUserString(handle));
        }

        Assert.Contains(attendu, chaines);
        Assert.DoesNotContain(chaines, c => c.Contains((char)0xFFFD, StringComparison.Ordinal));
        Assert.DoesNotContain(chaines, ResembleAUnTexteUtf8LuEnWindows1252);
    }

    /// <summary>Vrai si la chaîne contient « Ã » ou « Â » suivi d'un caractère U+0080 à U+00BF, ou « â » suivi de « € » : séquences d'un texte UTF-8 relu comme du Windows-1252.</summary>
    private static bool ResembleAUnTexteUtf8LuEnWindows1252(string chaine)
    {
        for (var i = 0; i + 1 < chaine.Length; i++)
        {
            if (chaine[i] is (char)0x00C3 or (char)0x00C2 && chaine[i + 1] is >= (char)0x0080 and <= (char)0x00BF)
            {
                return true;
            }

            if (chaine[i] == (char)0x00E2 && chaine[i + 1] == (char)0x20AC)
            {
                return true;
            }
        }

        return false;
    }
}
