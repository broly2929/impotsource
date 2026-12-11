using System.Xml.Linq;

namespace ImpotSource.Architecture.Tests.Charte;

/// <summary>J44 — la raison d'un bouton de reprise gris est visible sous le bouton (vue experte et parcours) ; l'annonce au lecteur d'écran des phrases à LiveSetting est branchée.</summary>
public class CharteJ44Tests
{
    [Theory]
    [InlineData("VueModuleLmnp.xaml")]
    [InlineData("VueParcoursLmnp.xaml")]
    public void La_raison_de_la_reprise_est_un_TextBlock_visible_sous_le_bouton_et_masque_quand_elle_est_vide(string fichier)
    {
        var racine = CharteXaml.Documents[fichier].Root!;
        var bouton = racine.Descendants().Single(e => e.Nom() == "Button" && e.Attr("IsEnabled") == "{Binding PeutReprendreDansIr}");
        var panneau = bouton.Parent!.Parent!;
        var phrase = panneau.Descendants().SingleOrDefault(e => e.Nom() == "TextBlock" && e.Attr("Text") == "{Binding MessageBlocageReprise}");
        Assert.NotNull(phrase);
        Assert.True(bouton.IsBefore(phrase), "La phrase doit suivre le bouton.");
        // J50 : le message de la dernière reprise est découpé en segments (le lien vers le module Impôt sur le revenu en fait partie).
        var resultat = panneau.Descendants().Single(e => e.Nom() == "TextBlock" && e.Descendants().Any(r => r.Nom() == "Run" && r.Attr("Text") == "{Binding SegmentsMessageReprise.Segments[0], Mode=OneWay}"));
        Assert.True(phrase.IsBefore(resultat), "La phrase précède le message de la dernière reprise.");
        Assert.Contains(phrase.Descendants(), d => d.Nom() == "DataTrigger" && d.Attr("Binding") == "{Binding MessageBlocageReprise}" && d.Attr("Value") == string.Empty
            && d.Elements().Any(s => s.Attr("Property") == "Visibility" && s.Attr("Value") == "Collapsed"));
        Assert.Equal("Polite", phrase.Attr("AutomationProperties.LiveSetting"));
    }

    private static string Source(string nom) => File.ReadAllText(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App", nom));

    [Fact]
    public void La_classe_d_annonce_est_branchee_au_demarrage_et_lance_LiveRegionChanged_selon_LiveSetting()
    {
        var annonce = Source("AnnonceChangementTexte.cs");
        Assert.Contains("AutomationEvents.LiveRegionChanged", annonce, StringComparison.Ordinal);
        Assert.Contains("AutomationLiveSetting.Off", annonce, StringComparison.Ordinal);
        Assert.Contains("TextBlock.TextProperty", annonce, StringComparison.Ordinal);
        Assert.Contains("FrameworkElement.LoadedEvent", annonce, StringComparison.Ordinal);
        Assert.Contains("FrameworkElement.UnloadedEvent", annonce, StringComparison.Ordinal);
        Assert.Contains("RemoveValueChanged", annonce, StringComparison.Ordinal);
        Assert.Contains("AnnonceChangementTexte.Brancher()", Source("App.xaml.cs"), StringComparison.Ordinal);
    }
}
