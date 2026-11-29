using System.Text.RegularExpressions;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Contrôle des sources d'App pour l'enregistrement du foyer (D28) : App n'est pas exécutable sous Linux, donc ses fichiers sont lus depuis la racine du dépôt.
/// Un mot de passe n'est jamais lié (ni <c>Binding</c> ni attribut <c>Password</c> dans le XAML), jamais journalisé ; le menu Fichier porte les trois commandes ;
/// les fenêtres de dialogue existent ; l'implémentation DPAPI utilise l'entropie de D28.
/// </summary>
public class EnregistrementAppTests
{
    private static string Source(string nom) =>
        File.ReadAllText(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App", nom));

    private static readonly Regex PasswordBox = new(@"<PasswordBox\b[^>]*>", RegexOptions.CultureInvariant);

    internal static IReadOnlyList<string> ViolationsPasswordBox(string fichier, string xaml) =>
        PasswordBox.Matches(xaml)
            .Where(m => m.Value.Contains("{Binding", StringComparison.Ordinal) || m.Value.Contains("Password=", StringComparison.Ordinal))
            .Select(m => fichier + " : PasswordBox liée ou préremplie : " + m.Value)
            .ToList();

    [Theory]
    [InlineData("FenetreProtection.xaml", 2)]
    [InlineData("FenetreMotDePasse.xaml", 1)]
    public void Les_PasswordBox_des_fenetres_existent_sans_liaison_ni_valeur(string fichier, int attendu)
    {
        var xaml = Source(fichier);
        Assert.Equal(attendu, PasswordBox.Matches(xaml).Count);
        Assert.Empty(ViolationsPasswordBox(fichier, xaml));
    }

    [Fact]
    public void Le_controle_detecte_une_PasswordBox_liee_ou_prerenseignee()
    {
        Assert.Single(ViolationsPasswordBox("a.xaml", "<PasswordBox Password=\"{Binding Mot}\" />"));
        Assert.Single(ViolationsPasswordBox("a.xaml", "<PasswordBox Password=\"abc\" />"));
        Assert.Single(ViolationsPasswordBox("a.xaml", "<PasswordBox Tag=\"{Binding X}\" />"));
        Assert.Empty(ViolationsPasswordBox("a.xaml", "<PasswordBox x:Name=\"Mot\" AutomationProperties.Name=\"Mot de passe\" />"));
    }

    [Fact]
    public void Aucune_source_d_App_ne_journalise()
    {
        var app = Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App");
        var journal = new Regex(@"\b(Console|Debug|Trace|Debugger)\.|ILogger|Log(ger)?\.", RegexOptions.CultureInvariant);
        foreach (var f in Directory.EnumerateFiles(app, "*.cs", SearchOption.AllDirectories).Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                     && !f.Contains(Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar, StringComparison.Ordinal)))
        {
            Assert.False(journal.IsMatch(File.ReadAllText(f)), f + " : journalisation interdite (mots de passe, D28).");
        }
    }

    [Fact]
    public void La_fenetre_principale_porte_le_menu_Fichier_et_les_trois_commandes()
    {
        var xaml = Source("MainWindow.xaml");
        Assert.Matches(@"<MenuItem\b[^>]*Header=""_Fichier""", xaml);
        foreach (var commande in new[] { "Open", "Save", "SaveAs" })
        {
            Assert.Matches(@"<CommandBinding\b[^>]*Command=""ApplicationCommands\." + commande + @"""[^>]*Executed=""\w+""", xaml);
            Assert.Matches(@"<MenuItem\b[^>]*Command=""ApplicationCommands\." + commande + @"""", xaml);
        }

        // Ctrl+O et Ctrl+S sont les gestes par défaut d'Open et de Save ; Ctrl+Maj+S est déclaré.
        Assert.Matches(@"<KeyBinding\b(?=[^>]*Key=""S"")(?=[^>]*Modifiers=""Ctrl\+Shift"")(?=[^>]*Command=""ApplicationCommands\.SaveAs"")", xaml);
        Assert.Matches(@"Closing=""\w+""", xaml);
    }

    [Fact]
    public void La_fermeture_est_annulee_si_le_document_ne_peut_pas_se_fermer()
    {
        var gestionnaire = Regex.Match(Source("MainWindow.xaml"), @"Closing=""(?<nom>\w+)""").Groups["nom"].Value;
        Assert.NotEmpty(gestionnaire);
        Assert.Matches(@"void\s+" + gestionnaire + @"\(object\s+\w+,\s*CancelEventArgs\s+(?<e>\w+)\)\s*=>\s*\k<e>\.Cancel\s*=\s*!\s*_document\.PeutFermer\(\)\s*;", Source("MainWindow.xaml.cs"));
    }

    [Fact]
    public void Les_fenetres_donnent_le_focus_initial_et_vident_leurs_PasswordBox()
    {
        var motDePasse = Source("FenetreMotDePasse.xaml.cs");
        Assert.Matches(@"FocusManager\.SetFocusedElement\(this,\s*Mot\)", motDePasse);
        Assert.Contains("Mot.Clear()", motDePasse, StringComparison.Ordinal);

        var protection = Source("FenetreProtection.xaml.cs");
        Assert.Matches(@"FocusManager\.SetFocusedElement\(this,\s*modePropose == ModeProtection\.MotDePasse \? Mot : ChoixCompte\)", protection);
        Assert.Contains("Mot.Clear()", protection, StringComparison.Ordinal);
        Assert.Contains("Confirmation.Clear()", protection, StringComparison.Ordinal);

        // Lecture puis effacement, y compris en cas d'annulation : l'appelant vide les deux fenêtres.
        Assert.Equal(2, Regex.Matches(Source("DialoguesWindows.cs"), @"finally\s*\{\s*fenetre\.Vider\(\);").Count);
    }

    [Fact]
    public void La_fenetre_principale_delegue_au_document_et_construit_le_stockage_avec_le_dossier_Documents_par_defaut()
    {
        var cs = Source("MainWindow.xaml.cs");
        Assert.Contains("Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)", cs, StringComparison.Ordinal);
        Assert.Contains("Environment.SpecialFolder.UserProfile", cs, StringComparison.Ordinal);
        Assert.Contains("new StockageLocal(", cs, StringComparison.Ordinal);
        Assert.Contains("AttacherDocument(", cs, StringComparison.Ordinal);
        Assert.Contains("PeutFermer()", cs, StringComparison.Ordinal);
        Assert.Contains(".OuvrirAsync()", cs, StringComparison.Ordinal);
        Assert.Contains(".EnregistrerAsync()", cs, StringComparison.Ordinal);
        Assert.Contains(".EnregistrerSousAsync()", cs, StringComparison.Ordinal);
        // Les anciennes méthodes synchrones n'existent plus (D29) : aucun appel bloquant sur le thread de l'interface.
        Assert.DoesNotMatch(@"\.(Ouvrir|Enregistrer|EnregistrerSous)\(\)", cs);
        Assert.DoesNotContain(".Result", cs, StringComparison.Ordinal);
        Assert.DoesNotContain(".Wait(", cs, StringComparison.Ordinal);
        Assert.DoesNotContain("GetAwaiter().GetResult", cs, StringComparison.Ordinal);
        Assert.DoesNotContain("ConfigureAwait(false)", cs, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Open", "OuvrirAsync")]
    [InlineData("Save", "EnregistrerAsync")]
    [InlineData("SaveAs", "EnregistrerSousAsync")]
    public void Chaque_commande_a_un_gestionnaire_async_void_d_une_instruction_et_un_CanExecute_lie_a_CalculEnCours(string commande, string methode)
    {
        var xaml = Source("MainWindow.xaml");
        var cs = Source("MainWindow.xaml.cs");
        var liaison = Regex.Match(xaml, @"<CommandBinding\b(?=[^>]*Command=""ApplicationCommands\." + commande + @""")(?=[^>]*Executed=""(?<executed>\w+)"")(?=[^>]*CanExecute=""(?<can>\w+)"")[^>]*>");
        Assert.True(liaison.Success, "CommandBinding " + commande + " sans Executed et CanExecute.");
        Assert.Matches(@"async\s+void\s+" + liaison.Groups["executed"].Value + @"\(object\s+\w+,\s*ExecutedRoutedEventArgs\s+\w+\)\s*=>\s*await\s+_document\." + methode + @"\(\)\s*;", cs);
        Assert.Matches(@"void\s+" + liaison.Groups["can"].Value + @"\(object\s+\w+,\s*CanExecuteRoutedEventArgs\s+(?<e>\w+)\)\s*=>\s*\k<e>\.CanExecute\s*=\s*!\s*_document\.CalculEnCours\s*;", cs);
    }

    [Fact]
    public void Le_contenu_de_la_fenetre_est_desactive_avec_curseur_d_attente_pendant_le_calcul()
    {
        var xaml = Source("MainWindow.xaml");
        var declencheur = Regex.Match(xaml, @"<DataTrigger\s+Binding=""\{Binding Document\.CalculEnCours\}""\s+Value=""True""\s*>(?<corps>.*?)</DataTrigger>", RegexOptions.Singleline | RegexOptions.CultureInvariant);
        Assert.True(declencheur.Success, "DataTrigger sur Document.CalculEnCours absent.");
        Assert.Matches(@"<Setter\s+Property=""IsEnabled""\s+Value=""False""\s*/>", declencheur.Groups["corps"].Value);
        Assert.Matches(@"<Setter\s+Property=""Cursor""\s+Value=""Wait""\s*/>", declencheur.Groups["corps"].Value);
        Assert.Matches(@"<Setter\s+Property=""ForceCursor""\s+Value=""True""\s*/>", declencheur.Groups["corps"].Value);
    }

    [Fact]
    public void Le_filet_global_d_exceptions_est_abonne_et_n_expose_pas_l_exception()
    {
        var cs = Source("App.xaml.cs");
        Assert.Matches(@"DispatcherUnhandledException\s*\+=", cs);
        Assert.Matches(@"AppDomain\.CurrentDomain\.UnhandledException\s*\+=", cs);
        Assert.Matches(@"TaskScheduler\.UnobservedTaskException\s*\+=", cs);
        Assert.Contains("e.Handled = true", cs, StringComparison.Ordinal);
        Assert.Contains(".SetObserved()", cs, StringComparison.Ordinal);
        Assert.Contains("MessageErreurInattendue.Construire(", cs, StringComparison.Ordinal);
        Assert.Contains("MessageBox.Show(", cs, StringComparison.Ordinal);
        Assert.Contains("e.IsTerminating", cs, StringComparison.Ordinal);
        // DefaultDesktopOnly supprime le propriétaire et la modalité sans garantir le premier plan : interdit.
        Assert.DoesNotContain("DefaultDesktopOnly", cs, StringComparison.Ordinal);
        // Les boîtes du thread de l'interface ont pour propriétaire la fenêtre principale chargée ; une seule méthode appelle MessageBox.
        Assert.Matches(@"Current\??\.MainWindow", cs);
        Assert.Contains("IsLoaded", cs, StringComparison.Ordinal);
        Assert.Matches(@"MessageBox\.Show\(\s*proprietaire\s*,", cs);
        Assert.Equal(2, Regex.Matches(cs, @"MessageBox\.Show\(").Count);
        Assert.Contains("Dispatcher", cs, StringComparison.Ordinal);
        Assert.Empty(ViolationsFiletExceptions(cs));
    }

    /// <summary>Le message affiché ne doit jamais reprendre Message, StackTrace, Data, InnerException ni ToString() d'une exception (D29).</summary>
    internal static IReadOnlyList<string> ViolationsFiletExceptions(string cs)
    {
        var interdits = new Regex(@"\.(Message|StackTrace|Data|InnerException|InnerExceptions|Source|TargetSite|HResult)\b|\b(?:e|ex|exception|erreur|args)\.(?:ExceptionObject\.)?ToString\(|\$""|string\.Format|\b(?:File|Directory|Path)\.|\b(?:Debug|Trace|Console)\.", RegexOptions.CultureInvariant);
        return interdits.Matches(cs).Select(m => "App.xaml.cs : usage interdit « " + m.Value + " »").ToList();
    }

    [Fact]
    public void Le_controle_du_filet_detecte_les_usages_interdits()
    {
        Assert.NotEmpty(ViolationsFiletExceptions("MessageBox.Show(e.Exception.Message);"));
        Assert.NotEmpty(ViolationsFiletExceptions("var t = e.Exception.StackTrace;"));
        Assert.NotEmpty(ViolationsFiletExceptions("var t = e.ExceptionObject.ToString();"));
        Assert.NotEmpty(ViolationsFiletExceptions("var t = e.Exception.InnerException;"));
        Assert.NotEmpty(ViolationsFiletExceptions("Debug.WriteLine(1);"));
        Assert.Empty(ViolationsFiletExceptions("MessageBox.Show(MessageErreurInattendue.Construire(e.Exception, false), MessageErreurInattendue.Titre);"));
    }

    [Fact]
    public void La_protection_DPAPI_utilise_le_compte_courant_et_l_entropie_de_D28()
    {
        var cs = Source("ProtectionDpapi.cs");
        Assert.Contains("ProtectedData.Protect(", cs, StringComparison.Ordinal);
        Assert.Contains("ProtectedData.Unprotect(", cs, StringComparison.Ordinal);
        Assert.Equal(2, Regex.Matches(cs, @"ProtectedData\.(?:Protect|Unprotect)\([^;]*DataProtectionScope\.CurrentUser\)").Count);
        Assert.DoesNotContain("LocalMachine", cs, StringComparison.Ordinal);
        Assert.Matches(@"Entropie\s*=\s*Encoding\.UTF8\.GetBytes\(""ImpotSource\.Enregistrement\.v1""\)", cs);
        // L'entropie est l'argument des deux appels (jamais null) : un appel sans elle laisserait le test vert sur la seule présence du littéral.
        Assert.Matches(@"ProtectedData\.Protect\(\s*donnees\s*,\s*Entropie\s*,\s*DataProtectionScope\.CurrentUser\s*\)", cs);
        Assert.Matches(@"ProtectedData\.Unprotect\(\s*donnees\s*,\s*Entropie\s*,\s*DataProtectionScope\.CurrentUser\s*\)", cs);
    }

    [Fact]
    public void Les_dialogues_Windows_utilisent_les_dialogues_systeme_et_le_filtre_de_D28()
    {
        var cs = Source("DialoguesWindows.cs");
        Assert.Contains("OpenFileDialog", cs, StringComparison.Ordinal);
        Assert.Contains("SaveFileDialog", cs, StringComparison.Ordinal);
        Assert.Contains("Dossier ImpotSource (*.impotsource)|*.impotsource", cs, StringComparison.Ordinal);
        Assert.Contains("MessageBoxButton.YesNo", cs, StringComparison.Ordinal);
        Assert.Matches(@"class DialoguesWindows\([^)]*\) : IDialogues", cs);
    }
}
