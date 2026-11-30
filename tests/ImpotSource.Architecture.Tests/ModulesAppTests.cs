using System.Text.RegularExpressions;

namespace ImpotSource.Architecture.Tests;

/// <summary>Contrôle des sources d'App pour la navigation en modules (D40) : App n'est pas exécutable sous Linux, ses fichiers sont lus depuis la racine du dépôt.</summary>
public class ModulesAppTests
{
    private static string Source(string nom) =>
        File.ReadAllText(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App", nom));

    [Fact]
    public void La_fenetre_a_pour_contexte_la_coquille_et_une_barre_laterale_liee_aux_modules()
    {
        Assert.Contains("DataContext = coquille;", Source("MainWindow.xaml.cs"), StringComparison.Ordinal);
        Assert.Contains("new Coquille()", Source("MainWindow.xaml.cs"), StringComparison.Ordinal);
        Assert.Contains("((Coquille)DataContext).APropos", Source("MainWindow.xaml.cs"), StringComparison.Ordinal);
        var xaml = Source("MainWindow.xaml");
        Assert.Matches(@"<ListBox\b(?=[^>]*DockPanel\.Dock=""Left"")(?=[^>]*ItemsSource=""\{Binding Modules\}"")(?=[^>]*SelectedItem=""\{Binding ModuleActif\}"")[^>]*>", xaml);
        Assert.Matches(@"<ContentControl\b[^>]*Content=""\{Binding ModuleActif\}""", xaml);
    }

    [Fact]
    public void L_en_tete_commun_porte_nom_version_millesime_et_la_mention_legale_hors_du_module()
    {
        var xaml = Source("MainWindow.xaml");
        Assert.Contains("{Binding NomEtVersion}", xaml, StringComparison.Ordinal);
        Assert.Contains("{Binding Millesime}", xaml, StringComparison.Ordinal);
        Assert.Contains("{Binding MentionLegale}", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("MentionLegale", Source("VueModuleIr.xaml"), StringComparison.Ordinal);
        Assert.DoesNotContain("MentionLegale", Source("VueAVenir.xaml"), StringComparison.Ordinal);
    }

    [Fact]
    public void Une_vue_est_choisie_par_type_de_module_et_la_vue_IR_a_pour_contexte_le_ViewModel_de_l_IR()
    {
        var xaml = Source("MainWindow.xaml");
        Assert.Matches(@"<DataTemplate DataType=""\{x:Type mi:ModuleIr\}"">\s*<v:VueModuleIr DataContext=""\{Binding Vue\}"" />", xaml);
        Assert.Matches(@"<DataTemplate DataType=""\{x:Type ml:ModuleLmnp\}"">\s*<v:VueAVenir />", xaml);
        Assert.Matches(@"<DataTemplate DataType=""\{x:Type mt:ModuleTaxeFonciere\}"">\s*<v:VueAVenir />", xaml);
        Assert.Contains("x:Class=\"ImpotSource.App.VueModuleIr\"", Source("VueModuleIr.xaml"), StringComparison.Ordinal);
        Assert.Contains("{Binding SectionFoyer}", Source("VueModuleIr.xaml"), StringComparison.Ordinal);
        Assert.DoesNotContain("SectionFoyer", xaml, StringComparison.Ordinal);
        foreach (var vue in new[] { "VueModuleIr.xaml.cs", "VueAVenir.xaml.cs" })
        {
            Assert.Matches(@"public \w+\(\) => InitializeComponent\(\);", Source(vue));
        }
    }
}
