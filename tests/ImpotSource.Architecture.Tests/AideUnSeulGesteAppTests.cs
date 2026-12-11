using System.Reflection;
using System.Text.RegularExpressions;
using ImpotSource.Presentation;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// J49, étape 1 : un seul geste « ? » dans l'application. Le style du bouton (ToggleButton, BoutonAideChamp) et celui du texte d'aide (TexteAide) sont définis une seule fois, dans App.xaml ; le gabarit de champ de la vue
/// experte de l'IR porte le « ? » (masqué sans texte d'aide) ; les liaisons du gabarit sont strictes (propriétés de ChampSaisie) ; les fenêtres d'aide se ferment par Échap. Sources d'App lues depuis la racine du dépôt.
/// </summary>
public class AideUnSeulGesteAppTests
{
    private static string Source(string nom) => File.ReadAllText(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App", nom));

    private static string Element(string xaml, string debutBalise, string fin)
    {
        var debut = xaml.IndexOf(debutBalise, StringComparison.Ordinal);
        Assert.True(debut >= 0, "Introuvable : " + debutBalise);
        return xaml[debut..xaml.IndexOf(fin, debut, StringComparison.Ordinal)];
    }

    [Fact]
    public void Les_styles_du_point_d_interrogation_et_du_texte_d_aide_sont_definis_une_seule_fois_dans_App()
    {
        var app = Source("App.xaml");
        var bouton = Element(app, "<Style x:Key=\"BoutonAideChamp\" TargetType=\"ToggleButton\">", "</Style>");
        foreach (var reglage in new[] { "Property=\"Content\" Value=\"?\"", "Property=\"Width\" Value=\"22\"", "Property=\"Height\" Value=\"22\"", "Property=\"Margin\" Value=\"6,0,0,0\"", "Property=\"FontSize\" Value=\"13\"", "Property=\"FontWeight\" Value=\"Bold\"", "Property=\"VerticalAlignment\" Value=\"Center\"" })
        {
            Assert.Contains(reglage, bouton, StringComparison.Ordinal);
        }

        Assert.Contains("<Style x:Key=\"TexteAide\" TargetType=\"TextBlock\">", app, StringComparison.Ordinal);
        foreach (var fichier in new[] { "VueModuleLmnp.xaml", "VueModuleTaxeFonciere.xaml", "VueParcoursIr.xaml", "VueParcoursLmnp.xaml", "VueParcoursTaxeFonciere.xaml" })
        {
            var xaml = Source(fichier);
            Assert.DoesNotContain("x:Key=\"BoutonAide\"", xaml, StringComparison.Ordinal);
            Assert.DoesNotContain("x:Key=\"TexteAide\"", xaml, StringComparison.Ordinal);
            Assert.DoesNotContain("StaticResource BoutonAide}", xaml, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Le_gabarit_de_champ_de_la_vue_experte_de_l_IR_porte_un_point_d_interrogation_masque_sans_aide_qui_deplie_le_texte_sous_le_champ()
    {
        var gabarit = Element(Source("App.xaml"), "<DataTemplate x:Key=\"ChampSaisieGabarit\">", "</DataTemplate>\n\n        <!-- Une section");
        var bouton = Regex.Match(gabarit, @"<ToggleButton\b[^>]*>", RegexOptions.CultureInvariant).Value;
        Assert.NotEqual(string.Empty, bouton);
        Assert.Contains("Style=\"{StaticResource BoutonAideChamp}\"", bouton, StringComparison.Ordinal);
        Assert.Contains("Visibility=\"{Binding AAide, Converter={StaticResource BooleenVersVisibilite}}\"", bouton, StringComparison.Ordinal);
        Assert.Contains("AutomationProperties.Name=\"{Binding NomAide}\"", bouton, StringComparison.Ordinal);
        Assert.Contains("ToolTip=\"{Binding Aide}\"", bouton, StringComparison.Ordinal);
        Assert.DoesNotContain("Click=", bouton, StringComparison.Ordinal);
        var nom = Regex.Match(bouton, @"x:Name=""(?<nom>\w+)""", RegexOptions.CultureInvariant).Groups["nom"].Value;
        Assert.NotEqual(string.Empty, nom);
        // Le texte d'aide occupe la ligne 1 (sur les deux colonnes) ; le message d'erreur descend en ligne 2.
        Assert.Matches(@"<TextBlock Grid\.Row=""1"" Grid\.Column=""0"" Grid\.ColumnSpan=""2""[^>]*Text=""\{Binding Aide\}""[^>]*Style=""\{StaticResource TexteAide\}""[^>]*Visibility=""\{Binding IsChecked, ElementName=" + nom + @", Converter=\{StaticResource BooleenVersVisibilite\}\}""", gabarit);
        Assert.Matches(@"<TextBlock Grid\.Row=""2"" Grid\.Column=""0"" Grid\.ColumnSpan=""2""[^>]*Text=""\{Binding Erreur\}""", gabarit);
        Assert.Equal(3, Regex.Matches(gabarit, "<RowDefinition Height=\"Auto\" />").Count);
    }

    [Fact]
    public void Les_liaisons_du_gabarit_de_champ_existent_sur_ChampSaisie()
    {
        var gabarit = Element(Source("App.xaml"), "<DataTemplate x:Key=\"ChampSaisieGabarit\">", "</DataTemplate>\n\n        <!-- Une section");
        var proprietes = typeof(ChampSaisie).GetProperties(BindingFlags.Public | BindingFlags.Instance).Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
        foreach (var nouvelle in new[] { "Aide", "AAide", "NomAide" })
        {
            Assert.Contains(nouvelle, proprietes);
            Assert.Contains("{Binding " + nouvelle, gabarit, StringComparison.Ordinal);
        }

        var liaisons = Regex.Matches(gabarit, @"\{Binding\s+(?<nom>\w+)", RegexOptions.CultureInvariant).Select(m => m.Groups["nom"].Value)
            .Where(n => n != "IsChecked").Distinct(StringComparer.Ordinal).ToList();
        Assert.True(liaisons.Count >= 8, "Trop peu de liaisons dans le gabarit : le contrôle ne prouve rien.");
        Assert.All(liaisons, n => Assert.Contains(n, proprietes));
    }

    [Theory]
    [InlineData("FenetreAide.xaml")]
    [InlineData("FenetreAideTaxeFonciere.xaml")]
    public void Le_bouton_Fermer_d_une_fenetre_d_aide_est_le_bouton_d_annulation_et_garde_son_Click(string fichier)
    {
        var xaml = Source(fichier);
        var fermer = Assert.Single(Regex.Matches(xaml, @"<Button\b[^>]*>", RegexOptions.CultureInvariant), m => m.Value.Contains("SurFermer", StringComparison.Ordinal)).Value;
        Assert.Contains("IsCancel=\"True\"", fermer, StringComparison.Ordinal);
        Assert.Contains("Click=\"SurFermer\"", fermer, StringComparison.Ordinal);
    }
}
