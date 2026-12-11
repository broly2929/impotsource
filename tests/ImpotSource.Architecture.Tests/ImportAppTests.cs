using System.Text.RegularExpressions;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Contrôle des sources d'App pour l'import du PDF de la déclaration (D32, J13) : App n'est pas exécutable sous Linux, donc ses fichiers sont lus depuis la racine du dépôt.
/// Menu et commande désactivée pendant <c>CalculEnCours</c>, dialogue de choix du PDF, fenêtre de revue en lecture seule (Annuler par défaut), marque « à vérifier » dans la saisie.
/// </summary>
public class ImportAppTests
{
    private static string Source(string nom) =>
        File.ReadAllText(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App", nom));

    [Fact]
    public void Le_menu_Fichier_porte_l_import_apres_Enregistrer_sous_precede_d_un_separateur()
    {
        var xaml = Source("MainWindow.xaml");

        Assert.Matches(
            @"<MenuItem\b[^>]*Command=""ApplicationCommands\.SaveAs""[^>]*/>\s*<Separator\s*/>\s*<MenuItem\b(?=[^>]*Header=""[^""]*Importer une _?d_?éclaration ou un avis d'impôt \(PDF\)…"")(?=[^>]*Command=""\{StaticResource ImporterDeclaration\}"")[^>]*/>",
            xaml);
    }

    [Fact]
    public void La_commande_d_import_est_declaree_et_liee_a_un_gestionnaire_async_void_d_une_instruction_desactive_pendant_CalculEnCours()
    {
        var xaml = Source("MainWindow.xaml");
        var cs = Source("MainWindow.xaml.cs");

        Assert.Matches(@"<RoutedUICommand\b[^>]*x:Key=""ImporterDeclaration""", xaml);
        var liaison = Regex.Match(xaml, @"<CommandBinding\b(?=[^>]*Command=""\{StaticResource ImporterDeclaration\}"")(?=[^>]*Executed=""(?<executed>\w+)"")(?=[^>]*CanExecute=""(?<can>\w+)"")[^>]*>");
        Assert.True(liaison.Success, "CommandBinding de l'import sans Executed et CanExecute.");
        Assert.Matches(@"async\s+void\s+" + liaison.Groups["executed"].Value + @"\(object\s+\w+,\s*ExecutedRoutedEventArgs\s+\w+\)\s*=>\s*await\s+_document\.ImporterDeclarationAsync\(\)\s*;", cs);
        Assert.Matches(@"void\s+" + liaison.Groups["can"].Value + @"\(object\s+\w+,\s*CanExecuteRoutedEventArgs\s+(?<e>\w+)\)\s*=>\s*\k<e>\.CanExecute\s*=\s*!\s*_document\.CalculEnCours\s*;", cs);
        Assert.DoesNotContain(".Result", cs, StringComparison.Ordinal);
        Assert.DoesNotContain(".Wait(", cs, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_dialogue_de_choix_du_PDF_filtre_les_pdf_et_s_ouvre_dans_le_dossier_initial()
    {
        var cs = Source("DialoguesWindows.cs");
        var methode = Regex.Match(cs, @"public string\? ChoisirPdfAImporter\(string dossierInitial\)(?<corps>.*?)\n    \}", RegexOptions.Singleline | RegexOptions.CultureInvariant);

        Assert.True(methode.Success, "ChoisirPdfAImporter absente.");
        Assert.Contains("new OpenFileDialog", methode.Groups["corps"].Value, StringComparison.Ordinal);
        Assert.Contains("Déclaration PDF (*.pdf)|*.pdf", cs, StringComparison.Ordinal);
        Assert.Matches(@"InitialDirectory\s*=\s*dossierInitial", methode.Groups["corps"].Value);
        Assert.Matches(@"CheckFileExists\s*=\s*true", methode.Groups["corps"].Value);
    }

    [Fact]
    public void La_revue_s_affiche_dans_la_fenetre_dediee_et_renvoie_vrai_seulement_sur_Appliquer()
    {
        var cs = Source("DialoguesWindows.cs");

        Assert.Matches(@"public bool AfficherRevueImport\(RevueImport revue\)\s*=>[^;]*new FenetreRevueImport\s*\{[^}]*Owner\s*=\s*proprietaire[^}]*DataContext\s*=\s*revue[^}]*\}\s*\.ShowDialog\(\)\s*==\s*true\s*;", cs);
    }

    [Fact]
    public void La_fenetre_de_revue_est_en_lecture_seule_avec_les_cinq_colonnes_et_les_deux_boutons()
    {
        // J39b : la grille de données est remplacée par une liste sélectionnable dans la zone défilante unique (voir FenetreRevueImportStructureTests) ; les cinq colonnes, les liaisons en lecture seule et les boutons sont inchangés.
        var xaml = Source("FenetreRevueImport.xaml");

        Assert.Matches(@"<ListBox\b[^>]*ItemsSource=""\{Binding Lignes\}""", xaml);
        Assert.DoesNotMatch(@"<DataGrid|<TextBox|<CheckBox|<ComboBox|<RadioButton", xaml);
        foreach (var (en_tete, propriete) in new[] { ("Case", "Code"), ("Libellé", "Libelle"), ("Valeur", "Valeur"), ("Statut", "Statut"), ("Motif", "Motif") })
        {
            Assert.Matches(@"<TextBlock\b(?=[^>]*Text=""" + en_tete + @""")[^>]*/>", xaml);
            Assert.Matches(@"<TextBlock\b(?=[^>]*Text=""\{Binding " + propriete + @", Mode=OneWay\}"")[^>]*/>", xaml);
        }

        Assert.Equal(5, Regex.Matches(xaml, @"Text=""\{Binding (Code|Libelle|Valeur|Statut|Motif), Mode=OneWay\}""").Count);
        Assert.Contains("{Binding Titre}", xaml, StringComparison.Ordinal);
        Assert.Contains("{Binding Compteurs}", xaml, StringComparison.Ordinal);
        Assert.Contains("{Binding Avertissement}", xaml, StringComparison.Ordinal);
        Assert.Matches(@"<Button\b(?=[^>]*Content=""Appliquer"")(?![^>]*IsDefault=""True"")(?![^>]*IsCancel=""True"")(?=[^>]*Click=""SurAppliquer"")[^>]*/>", xaml);
        Assert.Matches(@"<Button\b(?=[^>]*Content=""Annuler"")(?![^>]*IsDefault=""True"")(?=[^>]*IsCancel=""True"")[^>]*/>", xaml);
    }

    [Fact]
    public void Le_code_behind_de_la_revue_ferme_sur_Appliquer_et_ne_touche_au_presse_papiers_que_pour_Copier()
    {
        var cs = Source("FenetreRevueImport.xaml.cs");

        Assert.Matches(@"InitializeComponent\(\)\s*;", cs);
        Assert.Matches(@"void\s+SurAppliquer\(object\s+\w+,\s*RoutedEventArgs\s+\w+\)\s*=>\s*DialogResult\s*=\s*true\s*;", cs);
        Assert.DoesNotContain("DialogResult = false", cs, StringComparison.Ordinal);
        // J40 : borne sur le code-behind (comme « un seul => » avant J39b) : toute déclaration de méthode (modificateurs, type de retour quelconque, nom, parenthèse), constructeur exclu ;
        // exactement les quatre méthodes attendues, dans n'importe quel ordre. Limite : une méthode sans aucun modificateur (privée implicite) n'est pas vue.
        var methodes = Regex.Matches(cs, @"^[ \t]*(?:(?:private|public|internal|protected|static|async|override|virtual|sealed|new|partial|extern|unsafe)\s+)+[\w<>\[\]?,. ]+?\s+(?<nom>\w+)\s*\(", RegexOptions.Multiline | RegexOptions.CultureInvariant)
            .Select(m => m.Groups["nom"].Value).ToList();
        Assert.Equal(["PeutCopier", "SurAppliquer", "SurCopier", "SurMolette"], methodes.Order());
    }

    [Fact]
    public void La_marque_a_verifier_est_visible_dans_la_saisie_par_texte_et_par_fond()
    {
        var app = Source("App.xaml");

        Assert.Matches(@"<SolidColorBrush\s+x:Key=""FondAVerifier""", app);
        // Texte : « à vérifier » ou « année précédente, à vérifier » (jamais la couleur seule), visible tant que la propriété du champ est vraie.
        Assert.Matches(@"<TextBlock\b(?=[^>]*Text=""\{Binding LibelleAVerifier\}"")(?=[^>]*Visibility=""\{Binding AVerifier, Converter=\{StaticResource BooleenVersVisibilite\}\}"")[^>]*/>", app);
        // Fond : déclencheur lié à la propriété du champ.
        Assert.Matches(@"<DataTrigger\s+Binding=""\{Binding AVerifier\}""\s+Value=""True""\s*>\s*<Setter\s+Property=""Background""\s+Value=""\{StaticResource FondAVerifier\}""", app);
    }
}
