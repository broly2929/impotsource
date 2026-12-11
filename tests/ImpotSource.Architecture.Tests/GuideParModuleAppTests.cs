using System.Xml.Linq;
using System.Text.RegularExpressions;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// J49 (étape 2) : bouton « guide » dans la barre de chaque module, fenêtre d'aide réutilisée pour le glossaire de l'IR, guide de la taxe foncière embarqué et affiché sous l'aide générale. App n'est pas exécutable sous
/// Linux : les sources sont lues depuis la racine du dépôt.
/// </summary>
public class GuideParModuleAppTests
{
    private static readonly XNamespace Wpf = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";

    private static string Source(string nom) => File.ReadAllText(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App", nom));

    private static XElement Doc(string nom) => XDocument.Parse(Source(nom)).Root!;

    private static XElement LibelleGuide(string vue) =>
        Assert.Single(Doc(vue).Descendants(Wpf + "Button"), b => (string?)b.Attribute("Click") == "SurOuvrirGuide");

    [Theory]
    [InlineData("VueCadreIr.xaml", "LibelleGlossaire", "NomGlossaire", "Ouvrir le _glossaire", "Ouvrir le glossaire")]
    [InlineData("VueCadreLmnp.xaml", "LibelleGuide", "NomGuide", "Ouvrir le _guide", "Ouvrir le guide")]
    [InlineData("VueCadreTaxeFonciere.xaml", "LibelleGuide", "NomGuide", "Ouvrir le _guide", "Ouvrir le guide")]
    public void Chaque_barre_de_module_a_son_bouton_d_ouverture_du_guide_avec_touche_d_acces_et_nom_accessible_sans_soulignement(string vue, string constanteLibelle, string constanteNom, string libelle, string nom)
    {
        var bouton = LibelleGuide(vue);
        Assert.Equal("{x:Static mo:TextesGuide." + constanteLibelle + "}", (string?)bouton.Attribute("Content"));
        Assert.Equal("{x:Static mo:TextesGuide." + constanteNom + "}", (string?)bouton.Attribute("AutomationProperties.Name"));
        Assert.Equal(libelle, (string?)typeof(ImpotSource.Presentation.Modules.TextesGuide).GetField(constanteLibelle)!.GetRawConstantValue());
        Assert.Equal(nom, (string?)typeof(ImpotSource.Presentation.Modules.TextesGuide).GetField(constanteNom)!.GetRawConstantValue());
        Assert.Contains("xmlns:mo=\"clr-namespace:ImpotSource.Presentation.Modules;assembly=ImpotSource.Presentation\"", Source(vue), StringComparison.Ordinal);
        // Dans la barre, après le bouton d'import.
        var boutons = bouton.Parent!.Elements(Wpf + "Button").ToList();
        Assert.Equal(bouton, boutons[^1]);
        Assert.True(boutons.Count >= 3, "bascule, import, guide");
    }

    [Theory]
    [InlineData("VueCadreIr.xaml")]
    [InlineData("VueCadreLmnp.xaml")]
    [InlineData("VueCadreTaxeFonciere.xaml")]
    public void Les_trois_boutons_de_la_barre_sont_dans_un_WrapPanel_horizontal_qui_passe_a_la_ligne(string vue)
    {
        var barre = LibelleGuide(vue).Parent!;
        Assert.Equal(Wpf + "WrapPanel", barre.Name);
        Assert.Equal("Horizontal", (string?)barre.Attribute("Orientation"));
        Assert.Equal(3, barre.Elements(Wpf + "Button").Count());
    }

    [Theory]
    [InlineData("VueCadreIr.xaml.cs", "new FenetreAide", "ModuleIr")]
    [InlineData("VueCadreLmnp.xaml.cs", "VueModuleLmnp.OuvrirAide(", "ModuleLmnp")]
    [InlineData("VueCadreTaxeFonciere.xaml.cs", "VueModuleTaxeFonciere.OuvrirAideGenerale(", "ModuleTaxeFonciere")]
    public void Le_code_behind_du_cadre_ouvre_la_fenetre_d_aide_du_module_a_instance_unique(string fichier, string appel, string module)
    {
        var code = Source(fichier);
        Assert.Matches(@"void SurOuvrirGuide\(object sender, RoutedEventArgs e\)", code);
        Assert.Contains(appel, code, StringComparison.Ordinal);
        Assert.Contains(module, code, StringComparison.Ordinal);
        Assert.DoesNotContain("ShowDialog", code, StringComparison.Ordinal);
    }

    [Fact]
    public void Le_glossaire_de_l_IR_est_ouvert_une_seule_fois_dans_la_fenetre_d_aide_reutilisee()
    {
        var code = Source("VueCadreIr.xaml.cs");
        Assert.Contains("static readonly OuvertureAide", code, StringComparison.Ordinal);
        Assert.Contains("new FenetreAide { DataContext = _moduleAide, Owner = _proprietaireAide }", code, StringComparison.Ordinal);
    }

    [Fact]
    public void La_fenetre_d_aide_lie_son_titre_et_son_nom_accessible_au_module()
    {
        var fenetre = Doc("FenetreAide.xaml");
        Assert.Equal("{Binding TitreFenetreAide}", (string?)fenetre.Attribute("Title"));
        var defilement = Assert.Single(fenetre.Descendants(Wpf + "ScrollViewer"));
        Assert.Equal("{Binding NomFenetreAide}", (string?)defilement.Attribute("AutomationProperties.Name"));
    }

    [Fact]
    public void La_fenetre_d_aide_de_la_taxe_fonciere_affiche_le_guide_sous_l_aide_generale_dans_le_meme_defilement()
    {
        var defilement = Doc("FenetreAideTaxeFonciere.xaml").Descendants(Wpf + "ScrollViewer").First(s => s.Descendants(Wpf + "TextBlock").Any(t => (string?)t.Attribute("Text") == "{Binding AideGenerale}"));
        var contenu = defilement.Descendants().Where(e => e.Name.LocalName is "TextBlock" or "ItemsControl").ToList();
        var texte = contenu.FindIndex(e => (string?)e.Attribute("Text") == "{Binding AideGenerale}");
        var guide = contenu.FindIndex(e => e.Name.LocalName == "ItemsControl" && (string?)e.Attribute("ItemsSource") == "{Binding Guide}");
        Assert.True(texte >= 0 && guide > texte, "le guide suit l'aide générale dans le même ScrollViewer");
        Assert.NotNull(defilement.Attribute("VerticalScrollBarVisibility"));
    }

    [Fact]
    public void Le_guide_de_la_taxe_fonciere_est_embarque_par_reference_avec_sa_cible_de_fraicheur()
    {
        var racine = SourcesAppTests.RacineDuDepot();
        var resx = File.ReadAllText(Path.Combine(racine, "src", "ImpotSource.Presentation", "Modules", "TaxeFonciere", "GuideTaxeFonciere.resx"));
        Assert.Contains("../../../../docs/guide/guide-taxe-fonciere.md;", resx, StringComparison.Ordinal);
        var csproj = File.ReadAllText(Path.Combine(racine, "src", "ImpotSource.Presentation", "ImpotSource.Presentation.csproj"));
        Assert.Contains("InvaliderRessourceGuideTaxeFonciere", csproj, StringComparison.Ordinal);
        Assert.Contains("guide-taxe-fonciere.md", csproj, StringComparison.Ordinal);
    }

    [Fact]
    public void Les_gabarits_des_blocs_du_guide_sont_partages_dans_l_espace_commun_des_modules()
    {
        var gabarits = Source("GabaritsAide.xaml");
        Assert.Contains("clr-namespace:ImpotSource.Presentation.Modules;assembly=ImpotSource.Presentation", gabarits, StringComparison.Ordinal);
        Assert.DoesNotContain("Modules.Lmnp", gabarits, StringComparison.Ordinal);
    }
}
