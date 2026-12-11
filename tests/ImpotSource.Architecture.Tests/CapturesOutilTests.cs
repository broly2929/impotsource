using System.Text.RegularExpressions;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Outil de captures d'écran (J42, étape 3) : tests de structure, sous Linux, de ce que l'outil ne peut pas montrer ici (il ne s'exécute que sous Windows). Contrôlent l'appel par tools/publier-exe.ps1
/// (après la fabrication de l'exécutable, sans jamais en empêcher la fabrication), l'absence d'accès aux fichiers de l'utilisateur, l'ignorance du dossier de sortie par git et l'étape préparée de la CI.
/// </summary>
public class CapturesOutilTests
{
    private const string MarqueBloc = "# --- Captures d'écran";

    private static string Racine => SourcesAppTests.RacineDuDepot();

    private static string Lire(params string[] chemin) => File.ReadAllText(Path.Combine([Racine, .. chemin]));

    /// <summary>Bloc des captures de publier-exe.ps1 (de sa marque à la fin du script), sans les lignes de commentaire.</summary>
    private static string BlocCaptures(out string script)
    {
        script = Lire("tools", "publier-exe.ps1");
        var debut = script.IndexOf(MarqueBloc, StringComparison.Ordinal);
        Assert.True(debut >= 0, "publier-exe.ps1 : marque « " + MarqueBloc + " » absente");
        var lignes = script[debut..].Split('\n').Where(l => !l.TrimStart().StartsWith('#'));
        return string.Join('\n', lignes);
    }

    private static IEnumerable<string> SourcesOutil()
    {
        var dossier = Path.Combine(Racine, "tools", "captures");
        Assert.True(Directory.Exists(dossier), "tools/captures absent");
        var sep = new[] { Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar };
        return Directory.EnumerateFiles(dossier, "*", SearchOption.AllDirectories)
            .Where(f => new[] { ".cs", ".csproj", ".xaml" }.Contains(Path.GetExtension(f), StringComparer.OrdinalIgnoreCase))
            .Where(f => !sep.Any(s => f.Contains(s, StringComparison.Ordinal)))
            .ToList();
    }

    [Fact]
    public void Publier_exe_appelle_l_outil_apres_la_copie_de_l_executable_et_hors_du_try_finally_de_la_publication()
    {
        var bloc = BlocCaptures(out var script);
        var debut = script.IndexOf(MarqueBloc, StringComparison.Ordinal);
        var copie = script.IndexOf("Copy-Item -Path (Join-Path $staging 'ImpotSource.App.exe')", StringComparison.Ordinal);
        var finally_ = script.IndexOf("finally {", StringComparison.Ordinal);
        Assert.True(copie >= 0 && finally_ >= 0);
        Assert.True(debut > copie, "les captures doivent suivre la copie de l'exécutable");
        Assert.True(debut > script.IndexOf('}', finally_), "les captures doivent suivre le bloc finally de la publication");
        Assert.Single(Regex.Matches(script, "finally \\{", RegexOptions.CultureInvariant));
        Assert.Contains("ImpotSource.OutilCaptures.csproj", bloc, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_bloc_des_captures_a_son_try_catch_un_delai_maximal_et_tue_le_processus_et_ses_enfants_au_dela()
    {
        var bloc = BlocCaptures(out _);
        Assert.Matches(new Regex("(?m)^try \\{", RegexOptions.CultureInvariant), bloc);
        Assert.Matches(new Regex("(?m)^catch \\{", RegexOptions.CultureInvariant), bloc);
        Assert.Contains("WaitForExit(", bloc, StringComparison.Ordinal);
        Assert.Contains("taskkill", bloc, StringComparison.Ordinal);
        Assert.Matches(new Regex("\\$delaiCaptures\\s*=\\s*\\d+", RegexOptions.CultureInvariant), bloc);
    }

    [Fact]
    public void Le_bloc_des_captures_ecrit_une_ligne_Captures_dans_chaque_branche()
    {
        var bloc = BlocCaptures(out _);
        var ok = Regex.Matches(bloc, "\\$ligneCaptures = \"Captures : \\$[^\"]*images dans [^\"]*\"", RegexOptions.CultureInvariant);
        Assert.Single(ok);
        var echec = Regex.Matches(bloc, "Write-Host \"Captures : échec \\([^\"]*\\) ; l'exécutable est fabriqué normalement[^\"]*\"", RegexOptions.CultureInvariant);
        Assert.Single(echec);
        Assert.True(bloc.IndexOf("catch {", StringComparison.Ordinal) < echec[0].Index, "la ligne d'échec doit être dans le catch");
        Assert.True(bloc.IndexOf("catch {", StringComparison.Ordinal) > ok[0].Index, "la ligne de succès doit être dans le try");
    }

    [Fact]
    public void Le_bloc_des_captures_ne_leve_jamais_et_ne_change_pas_le_code_de_sortie()
    {
        var bloc = BlocCaptures(out _);
        Assert.DoesNotMatch(new Regex("\\bthrow\\b", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase), bloc);
        Assert.DoesNotMatch(new Regex("\\bexit\\b", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase), bloc);
    }

    [Fact]
    public void Le_bloc_des_captures_ecrit_dans_artifacts_captures_vide_le_dossier_et_remet_les_assets_de_la_publication()
    {
        var bloc = BlocCaptures(out _);
        Assert.Contains("artifacts/captures", bloc, StringComparison.Ordinal);
        Assert.Contains("Remove-Item", bloc, StringComparison.Ordinal);
        // La restauration de l'outil réécrit les assets d'App sans RID : ceux de la publication sont gardés puis remis (contrôle des licences runtime ensuite).
        Assert.Contains("Copy-Item", bloc, StringComparison.Ordinal);
        Assert.Contains("project.assets.json", bloc, StringComparison.Ordinal);
    }

    [Fact]
    public void Les_sources_de_l_outil_n_accedent_ni_aux_dossiers_ni_aux_dialogues_de_l_utilisateur()
    {
        var interdits = new Regex(
            "Environment\\.SpecialFolder|GetFolderPath|OpenFileDialog|SaveFileDialog|MessageBox|ShowDialog|Clipboard|DialoguesWindows|StockageLocal|ProtectionDpapi|UserProfile|AppData|MyDocuments|[Cc]:\\\\\\\\Users|/home/|/Users/",
            RegexOptions.CultureInvariant);
        var fichiers = SourcesOutil().ToList();
        Assert.Contains(fichiers, f => f.EndsWith(".csproj", StringComparison.Ordinal));
        Assert.Contains(fichiers, f => f.EndsWith(".cs", StringComparison.Ordinal));
        var violations = fichiers.SelectMany(f => interdits.Matches(File.ReadAllText(f)).Select(m => Path.GetFileName(f) + " : " + m.Value)).ToList();
        Assert.True(violations.Count == 0, string.Join(" ; ", violations));
    }

    [Fact]
    public void Le_projet_de_l_outil_est_WPF_net10_windows_reference_App_et_Presentation_hors_slnf_linux_et_dans_la_solution_complete()
    {
        var csproj = Lire("tools", "captures", "ImpotSource.OutilCaptures.csproj");
        Assert.Contains("<TargetFramework>net10.0-windows</TargetFramework>", csproj, StringComparison.Ordinal);
        Assert.Contains("<UseWPF>true</UseWPF>", csproj, StringComparison.Ordinal);
        Assert.Contains("ImpotSource.App.csproj", csproj, StringComparison.Ordinal);
        Assert.Contains("ImpotSource.Presentation.csproj", csproj, StringComparison.Ordinal);
        Assert.DoesNotContain("PackageReference", csproj, StringComparison.Ordinal);
        Assert.DoesNotContain("ImpotSource.OutilCaptures", Lire("ImpotSource.Linux.slnf"), StringComparison.Ordinal);
        Assert.Contains("ImpotSource.OutilCaptures", Lire("ImpotSource.sln"), StringComparison.Ordinal);
    }

    [Fact]
    public void Le_bloc_des_captures_compile_l_outil_puis_l_execute_sans_recompiler_chacun_avec_son_delai()
    {
        var bloc = BlocCaptures(out _);
        Assert.Matches(new Regex("\\$delaiCompilation\\s*=\\s*\\d+", RegexOptions.CultureInvariant), bloc);
        Assert.Matches(new Regex("\\$delaiCaptures\\s*=\\s*\\d+", RegexOptions.CultureInvariant), bloc);
        Assert.Contains("build tools/captures/ImpotSource.OutilCaptures.csproj -c Release", bloc, StringComparison.Ordinal);
        Assert.Contains("run --no-build --project tools/captures/ImpotSource.OutilCaptures.csproj", bloc, StringComparison.Ordinal);
        Assert.Equal(2, Regex.Matches(bloc, "WaitForExit\\(", RegexOptions.CultureInvariant).Count);
        Assert.Single(Regex.Matches(bloc, "(?m)^try \\{", RegexOptions.CultureInvariant));
    }

    [Fact]
    public void Le_bloc_des_captures_conserve_le_journal_et_signale_les_echecs_de_l_index()
    {
        var bloc = BlocCaptures(out _);
        Assert.Contains("artifacts/captures", bloc, StringComparison.Ordinal);
        Assert.Contains("journal.txt", bloc, StringComparison.Ordinal);
        Assert.Contains("échecs, voir index.txt", bloc, StringComparison.Ordinal);
        Assert.Contains("ECHEC", bloc, StringComparison.Ordinal);
        var dernierNettoyage = bloc.Split('\n').Last(l => l.Contains("Remove-Item", StringComparison.Ordinal));
        Assert.DoesNotContain("journal.txt", dernierNettoyage, StringComparison.Ordinal);
    }

    [Fact]
    public void L_outil_ecrit_l_index_au_fil_de_l_eau_a_ses_propres_filets_d_exceptions_et_un_chien_de_garde()
    {
        var programme = Lire("tools", "captures", "Program.cs");
        Assert.Contains("AppendAllText", programme, StringComparison.Ordinal);
        Assert.Contains("Dispatcher.CurrentDispatcher.UnhandledException", programme, StringComparison.Ordinal);
        Assert.Contains("Environment.Exit", programme, StringComparison.Ordinal);
        Assert.Contains("ChienDeGarde", programme, StringComparison.Ordinal);
        // Le filet de l'outil est posé avant l'App : il passe le premier et termine le processus avant celui de l'App.
        var filet = programme.IndexOf("AppDomain.CurrentDomain.UnhandledException +=", StringComparison.Ordinal);
        var app = programme.IndexOf("new ImpotSource.App.App", StringComparison.Ordinal);
        Assert.True(filet >= 0 && app > filet, "AppDomain.UnhandledException doit être abonné avant la création de l'App");
    }

    [Fact]
    public void Le_capteur_borne_chaque_attente_du_dispatcher_par_un_delai()
    {
        var capteur = Lire("tools", "captures", "Capteur.cs");
        Assert.DoesNotMatch(new Regex("Invoke\\(DispatcherPriority\\.ApplicationIdle, new Action", RegexOptions.CultureInvariant), capteur);
        Assert.Contains("TimeSpan", capteur, StringComparison.Ordinal);
        Assert.Contains("TimeoutException", capteur, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_projet_de_l_outil_n_est_pas_en_globalisation_invariante_comme_l_App()
    {
        var csproj = Lire("tools", "captures", "ImpotSource.OutilCaptures.csproj");
        Assert.Contains("<InvariantGlobalization>false</InvariantGlobalization>", csproj, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_gitignore_ignore_le_dossier_artifacts()
    {
        var lignes = Lire(".gitignore").Split('\n').Select(l => l.Trim()).ToList();
        Assert.Contains(lignes, l => l is "artifacts/" or "/artifacts/" or "artifacts");
    }

    private static string EtapeCaptures(out string yaml)
    {
        yaml = Lire(".github", "workflows", "ci.yml");
        var debut = yaml.IndexOf("- name: Captures d'écran", StringComparison.Ordinal);
        Assert.True(debut >= 0, "ci.yml : étape « Captures d'écran » absente");
        var suite = yaml.IndexOf("\n      - name:", debut + 1, StringComparison.Ordinal);
        return suite < 0 ? yaml[debut..] : yaml[debut..suite];
    }

    [Fact]
    public void La_CI_televerse_les_captures_apres_la_publication_sans_jamais_echouer_et_ne_pousse_rien()
    {
        var etape = EtapeCaptures(out var yaml);
        Assert.Contains("uses: actions/upload-artifact@v4", etape, StringComparison.Ordinal);
        Assert.Contains("path: artifacts/captures", etape, StringComparison.Ordinal);
        Assert.Contains("if-no-files-found: warn", etape, StringComparison.Ordinal);
        Assert.Contains("continue-on-error: true", etape, StringComparison.Ordinal);
        var publication = yaml.IndexOf("- name: Publication de l'exécutable autonome", StringComparison.Ordinal);
        var licences = yaml.IndexOf("- name: Vérification des licences NuGet (paquets runtime compris)", StringComparison.Ordinal);
        var position = yaml.IndexOf(etape, StringComparison.Ordinal);
        Assert.True(publication >= 0 && licences > position && position > publication, "l'étape doit suivre la publication et précéder le contrôle des licences runtime");
        var commandes = yaml.Split('\n').Where(l => !l.TrimStart().StartsWith('#')).ToList();
        Assert.DoesNotContain(commandes, l => Regex.IsMatch(l, "git push|git remote|origin|--force", RegexOptions.CultureInvariant));
    }
}
