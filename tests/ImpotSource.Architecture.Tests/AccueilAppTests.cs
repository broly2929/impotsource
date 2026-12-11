using System.Text.RegularExpressions;
using ImpotSource.Architecture.Tests.Charte;

namespace ImpotSource.Architecture.Tests;

/// <summary>Contrôle des sources d'App pour la page d'accueil (J47) : App n'est pas exécutable sous Linux, ses fichiers sont lus depuis la racine du dépôt (XAML chargé comme XML par la charte).</summary>
public class AccueilAppTests
{
    private static string Source(string nom) => File.ReadAllText(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App", nom));

    [Fact]
    public void La_barre_laterale_est_liee_a_ElementsBarre_et_le_gabarit_Accueil_mene_a_VueAccueil()
    {
        var xaml = Source("MainWindow.xaml");
        Assert.Matches(@"<ListBox\b(?=[^>]*DockPanel\.Dock=""Left"")(?=[^>]*ItemsSource=""\{Binding ElementsBarre\}"")(?=[^>]*SelectedItem=""\{Binding ModuleActif\}"")[^>]*>", xaml);
        Assert.Matches(@"<DataTemplate DataType=""\{x:Type ma:ModuleAccueil\}"">\s*<v:VueAccueil />", xaml);
        Assert.Contains("xmlns:ma=\"clr-namespace:ImpotSource.Presentation.Modules.Accueil;assembly=ImpotSource.Presentation\"", xaml, StringComparison.Ordinal);
        Assert.DoesNotContain("MentionLegale", Source("VueAccueil.xaml"), StringComparison.Ordinal);
    }

    [Fact]
    public void La_vue_d_accueil_n_a_aucun_texte_en_dur_et_chaque_clic_a_son_gestionnaire()
    {
        var doc = CharteXaml.Documents["VueAccueil.xaml"];
        string[] affiches = ["Text", "Content", "Header", "Title", "ToolTip", "AutomationProperties.Name", "AutomationProperties.HelpText"];
        var enDur = doc.Descendants().SelectMany(e => e.Attributes().Where(a => affiches.Contains(a.Name.LocalName, StringComparer.Ordinal) && !a.Value.StartsWith('{')).Select(a => e.Nom() + "." + a.Name.LocalName + "=" + a.Value)).ToList();
        Assert.True(enDur.Count == 0, "Textes en dur : " + string.Join(" ; ", enDur));

        var cs = Source("VueAccueil.xaml.cs");
        var clics = doc.Descendants().Select(e => e.Attr("Click")).Where(c => c is not null).Select(c => c!).ToList();
        Assert.True(clics.Count >= 8, "Clics : " + clics.Count.ToString(System.Globalization.CultureInfo.InvariantCulture));
        foreach (var clic in clics.Distinct(StringComparer.Ordinal))
        {
            Assert.Matches(@"void\s+" + clic + @"\(object\s+\w+,\s*RoutedEventArgs\s+\w+\)", cs);
        }
    }

    [Fact]
    public void Importer_mes_documents_ramene_la_liste_dans_la_vue_et_donne_le_focus_au_premier_bouton_Aller()
    {
        var cs = Source("VueAccueil.xaml.cs");
        Assert.Matches(@"void\s+SurTacheImports\(object\s+\w+,\s*RoutedEventArgs\s+\w+\)\s*\{[^}]*Dispatcher\.BeginInvoke", cs);
        Assert.Contains(".BringIntoView()", cs, StringComparison.Ordinal);
        Assert.Contains(".Focus()", cs, StringComparison.Ordinal);
        var xaml = Source("VueAccueil.xaml");
        Assert.Contains("x:Name=\"ListeImports\"", xaml, StringComparison.Ordinal);
    }

    [Fact]
    public void La_vue_d_accueil_a_un_seul_defilement_vertical_et_six_taches_en_deux_zones_de_trois_boutons()
    {
        var doc = CharteXaml.Documents["VueAccueil.xaml"];
        var defilants = doc.Descendants().Where(e => e.Nom() == "ScrollViewer").ToList();
        Assert.Single(defilants);
        Assert.Equal("Disabled", defilants[0].Attr("HorizontalScrollBarVisibility"));
        Assert.Equal("Auto", defilants[0].Attr("VerticalScrollBarVisibility"));

        var taches = doc.Descendants().Where(e => e.Nom() == "Button" && e.Attr("Click")?.StartsWith("SurTache", StringComparison.Ordinal) == true).ToList();
        Assert.Equal(6, taches.Count);
        var zones = taches.GroupBy(b => b.Parent!).ToList();
        Assert.Equal([3, 3], zones.Select(z => z.Count()).ToArray());
        Assert.Single(taches, b => b.Attr("Style") == "{StaticResource ActionPrincipale}");
        Assert.All(taches, b => Assert.Matches(@"^\{x:Static ma:TextesAccueil\.\w+\}$", b.Attr("Content")!));
        Assert.All(taches, b => Assert.Matches(@"^\{x:Static ma:TextesAccueil\.Libelle\w+\}$", b.Attr("AutomationProperties.Name")!));
    }

    [Fact]
    public void La_liste_des_imports_est_annoncee_au_lecteur_d_ecran_et_masquee_tant_qu_elle_n_est_pas_demandee()
    {
        var doc = CharteXaml.Documents["VueAccueil.xaml"];
        var liste = doc.Descendants().Single(e => e.Attr("Visibility") is { } v && v.Contains("ImportsAffiches", StringComparison.Ordinal));
        Assert.Contains("BooleenVersVisibilite", liste.Attr("Visibility")!, StringComparison.Ordinal);
        Assert.Equal("Polite", liste.Attr("AutomationProperties.LiveSetting"));
        Assert.NotNull(liste.Attr("AutomationProperties.Name"));
    }

    [Fact]
    public void Les_etapes_et_la_phrase_d_ordre_sont_lues_sur_l_accueil_et_chaque_etape_a_un_bouton_Aller_jamais_grise()
    {
        var doc = CharteXaml.Documents["VueAccueil.xaml"];
        Assert.Contains(doc.Descendants(), e => e.Attr("Text") == "{Binding PhraseOrdre}");
        Assert.Contains(doc.Descendants(), e => e.Attr("ItemsSource") == "{Binding Etapes}");
        var aller = doc.Descendants().Where(e => e.Nom() == "Button" && e.Attr("Click") == "SurAllerEtape").ToList();
        Assert.Single(aller);
        Assert.Null(aller[0].Attr("IsEnabled"));
        Assert.Matches(@"^\{x:Static ma:TextesAccueil\.\w+\}$", aller[0].Attr("Content")!);
        Assert.Equal("{Binding NomBouton}", aller[0].Attr("AutomationProperties.Name"));
    }

    [Fact]
    public void Le_code_behind_de_l_accueil_ne_fait_qu_appeler_le_ViewModel_et_la_fenetre_des_exemples()
    {
        var cs = Source("VueAccueil.xaml.cs");
        Assert.DoesNotContain("new Coquille", cs, StringComparison.Ordinal);
        Assert.DoesNotContain("DateTime", cs, StringComparison.Ordinal);
        Assert.Contains("ProposerExemples()", cs, StringComparison.Ordinal);
        Assert.Contains("ModuleAccueil", cs, StringComparison.Ordinal);
    }

    [Fact]
    public void L_onglet_actif_de_la_vue_experte_de_l_IR_est_lie_au_ViewModel_par_l_en_tete()
    {
        var onglets = CharteXaml.Documents["VueModuleIr.xaml"].Descendants().First(e => e.Nom() == "TabControl");
        Assert.Equal("{Binding OngletActif}", onglets.Attr("SelectedValue"));
        Assert.Equal("Header", onglets.Attr("SelectedValuePath"));
        Assert.Contains(onglets.Elements(), e => e.Nom() == "TabItem" && e.Attr("Header") == ImpotSource.Presentation.MainViewModel.OngletVariantes);
        Assert.Contains(onglets.Elements(), e => e.Nom() == "TabItem" && e.Attr("Header") == ImpotSource.Presentation.MainViewModel.OngletFoyer);
    }
}
