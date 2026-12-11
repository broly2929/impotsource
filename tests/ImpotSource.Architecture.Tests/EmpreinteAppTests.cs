using System.Text.RegularExpressions;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Contrôle des sources d'App pour l'empreinte anonymisée d'un PDF (D34, étendue à tout document par D54) : menu Aide, commande désactivée pendant un calcul, dialogue d'enregistrement <c>.txt</c>,
/// presse-papiers, fenêtre d'aperçu en lecture seule avec avertissement. App n'est pas exécutable sous Linux : ses fichiers sont lus depuis la racine du dépôt.
/// </summary>
public class EmpreinteAppTests
{
    private static string Source(string nom) =>
        File.ReadAllText(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App", nom));

    [Fact]
    public void Le_menu_Aide_porte_l_empreinte_avant_un_separateur_puis_A_propos()
    {
        var xaml = Source("MainWindow.xaml");

        Assert.Matches(
            @"<MenuItem\s+Header=""_Aide""\s*>\s*<MenuItem\b(?=[^>]*Header=""[^""]*Empreinte anonymisée d'un PDF \(déclaration, avis, liasse, bilan\)…"")(?=[^>]*Command=""\{StaticResource EmpreintePdf\}"")[^>]*/>\s*<Separator\s*/>\s*<MenuItem\b[^>]*Header=""À _propos d'ImpotSource…""[^>]*/>",
            xaml);
    }

    [Fact]
    public void La_commande_et_la_fenetre_parlent_de_document_et_non_plus_de_declaration()
    {
        var xaml = Source("MainWindow.xaml");
        var fenetre = Source("FenetreEmpreinte.xaml");

        Assert.Contains("Text=\"Empreinte anonymisée d'un PDF (déclaration, avis, liasse, bilan)…\"", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("Empreinte d'un PDF de déclaration", xaml, StringComparison.Ordinal);
        Assert.Contains("Title=\"Empreinte anonymisée d'un document PDF\"", fenetre, StringComparison.Ordinal);
        Assert.DoesNotContain("PDF de déclaration", fenetre, StringComparison.Ordinal);
    }

    [Fact]
    public void La_commande_est_declaree_liee_a_un_gestionnaire_async_void_d_une_instruction_et_desactivee_pendant_CalculEnCours()
    {
        var xaml = Source("MainWindow.xaml");
        var cs = Source("MainWindow.xaml.cs");

        Assert.Matches(@"<RoutedUICommand\b[^>]*x:Key=""EmpreintePdf""", xaml);
        var liaison = Regex.Match(xaml, @"<CommandBinding\b(?=[^>]*Command=""\{StaticResource EmpreintePdf\}"")(?=[^>]*Executed=""(?<executed>\w+)"")(?=[^>]*CanExecute=""(?<can>\w+)"")[^>]*>");
        Assert.True(liaison.Success, "CommandBinding de l'empreinte sans Executed et CanExecute.");
        Assert.Matches(@"async\s+void\s+" + liaison.Groups["executed"].Value + @"\(object\s+\w+,\s*ExecutedRoutedEventArgs\s+\w+\)\s*=>\s*await\s+_document\.ProduireEmpreinteAsync\(\)\s*;", cs);
        Assert.Matches(@"void\s+" + liaison.Groups["can"].Value + @"\(object\s+\w+,\s*CanExecuteRoutedEventArgs\s+(?<e>\w+)\)\s*=>\s*\k<e>\.CanExecute\s*=\s*!\s*_document\.CalculEnCours\s*;", cs);
        Assert.DoesNotContain(".Result", cs, StringComparison.Ordinal);
        Assert.DoesNotContain(".Wait(", cs, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_presse_papiers_est_fourni_au_document_et_n_est_utilise_que_par_son_implementation()
    {
        var principale = Source("MainWindow.xaml.cs");
        var presse = Source("PressePapiersWindows.cs");

        Assert.Matches(@"AttacherDocument\([^;]*new PressePapiersWindows\(\)\s*\)", principale);
        Assert.Matches(@"class PressePapiersWindows\s*:\s*IPressePapiers", presse);
        Assert.Matches(@"public void Copier\(string texte\)\s*=>\s*Clipboard\.SetText\(texte\)\s*;", presse);
        foreach (var autre in new[] { "MainWindow.xaml.cs", "DialoguesWindows.cs", "FenetreEmpreinte.xaml.cs", "App.xaml.cs" })
        {
            Assert.DoesNotContain("Clipboard", Source(autre), StringComparison.Ordinal);
        }

        // J39b : seule exception, la copie des lignes sélectionnées de la revue de l'import (texte composé par Presentation, appel direct au presse-papiers dans le code-behind, échec traité).
        Assert.Contains("Clipboard.SetText(", Source("FenetreRevueImport.xaml.cs"), StringComparison.Ordinal);
    }

    [Fact]
    public void Le_dialogue_d_enregistrement_de_l_empreinte_filtre_les_txt_et_s_ouvre_dans_le_dossier_initial_avec_le_nom_suggere()
    {
        var cs = Source("DialoguesWindows.cs");
        var methode = Regex.Match(cs, @"public string\? ChoisirFichierEmpreinteAEnregistrer\(string dossierInitial, string nomSuggere\)(?<corps>.*?)\n    \}", RegexOptions.Singleline | RegexOptions.CultureInvariant);

        Assert.True(methode.Success, "ChoisirFichierEmpreinteAEnregistrer absente.");
        var corps = methode.Groups["corps"].Value;
        Assert.Contains("new SaveFileDialog", corps, StringComparison.Ordinal);
        Assert.Matches(@"InitialDirectory\s*=\s*dossierInitial", corps);
        Assert.Matches(@"FileName\s*=\s*nomSuggere", corps);
        Assert.Matches(@"OverwritePrompt\s*=\s*true", corps);
        Assert.Matches(@"AddExtension\s*=\s*true", corps);
        Assert.Contains("DefaultExt = \".txt\"", corps, StringComparison.Ordinal);
        Assert.Contains("Empreinte anonymisée (*.txt)|*.txt", cs, StringComparison.Ordinal);
    }

    [Fact]
    public void L_apercu_s_affiche_dans_la_fenetre_dediee()
    {
        var cs = Source("DialoguesWindows.cs");

        Assert.Matches(@"public void AfficherApercuEmpreinte\(ApercuEmpreinte apercu\)\s*=>\s*new FenetreEmpreinte\s*\{[^}]*Owner\s*=\s*proprietaire[^}]*DataContext\s*=\s*apercu[^}]*\}\s*\.ShowDialog\(\)\s*;", cs);
    }

    [Fact]
    public void La_fenetre_d_apercu_est_en_lecture_seule_a_chasse_fixe_avec_retour_a_la_ligne_sans_defilement_horizontal()
    {
        var xaml = Source("FenetreEmpreinte.xaml");
        var zone = Regex.Match(xaml, @"<TextBox\b[^>]*>", RegexOptions.CultureInvariant);

        Assert.True(zone.Success, "TextBox absente.");
        Assert.Matches(@"Text=""\{Binding Texte, Mode=OneWay\}""", zone.Value);
        Assert.Matches(@"IsReadOnly=""True""", zone.Value);
        Assert.Matches(@"FontFamily=""Consolas[^""]*""", zone.Value);
        Assert.Matches(@"TextWrapping=""Wrap""", zone.Value);
        Assert.Matches(@"HorizontalScrollBarVisibility=""Disabled""", zone.Value);
        Assert.Matches(@"VerticalScrollBarVisibility=""Auto""", zone.Value);
        Assert.Single(Regex.Matches(xaml, @"<TextBox\b"));
        Assert.DoesNotContain("AcceptsReturn=\"True\"", xaml, StringComparison.Ordinal);
    }

    [Fact]
    public void La_fenetre_d_apercu_affiche_l_avertissement_en_tete_et_le_statut()
    {
        var xaml = Source("FenetreEmpreinte.xaml");

        Assert.Matches(@"<StackPanel\s+DockPanel\.Dock=""Top""[^>]*>\s*<TextBlock\b[^>]*Text=""\{Binding Avertissement\}""", xaml);
        Assert.Contains("{Binding Statut}", xaml, StringComparison.Ordinal);
    }

    [Fact]
    public void La_fenetre_d_apercu_a_les_boutons_Copier_Enregistrer_et_Fermer_par_defaut_et_Echap()
    {
        var xaml = Source("FenetreEmpreinte.xaml");

        Assert.Matches(@"<Button\b(?=[^>]*Content=""Copier"")(?=[^>]*Click=""SurCopier"")(?![^>]*IsDefault=""True"")(?![^>]*IsCancel=""True"")[^>]*/>", xaml);
        Assert.Matches(@"<Button\b(?=[^>]*Content=""Enregistrer…"")(?=[^>]*Click=""SurEnregistrer"")(?![^>]*IsDefault=""True"")(?![^>]*IsCancel=""True"")[^>]*/>", xaml);
        Assert.Matches(@"<Button\b(?=[^>]*Content=""Fermer"")(?=[^>]*IsDefault=""True"")(?=[^>]*IsCancel=""True"")[^>]*/>", xaml);
        Assert.Equal(3, Regex.Matches(xaml, @"<Button\b").Count);
    }

    [Fact]
    public void Le_code_behind_de_l_apercu_ne_fait_que_deleguer_a_ApercuEmpreinte()
    {
        var cs = Source("FenetreEmpreinte.xaml.cs");

        Assert.Matches(@"InitializeComponent\(\)\s*;", cs);
        Assert.Matches(@"void\s+SurCopier\(object\s+\w+,\s*RoutedEventArgs\s+\w+\)\s*=>\s*_\s*=\s*\(\(ApercuEmpreinte\)DataContext\)\.Copier\(\)\s*;", cs);
        Assert.Matches(@"void\s+SurEnregistrer\(object\s+\w+,\s*RoutedEventArgs\s+\w+\)\s*=>\s*_\s*=\s*\(\(ApercuEmpreinte\)DataContext\)\.Enregistrer\(\)\s*;", cs);
        Assert.Equal(2, Regex.Matches(cs, @"=>").Count);
    }
}
