using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace ImpotSource.Architecture.Tests;

/// <summary>Fenêtre principale (J43) : taille d'ouverture calculée par Presentation depuis la zone de travail, bandeau unique (en-tête et mention légale).</summary>
public class FenetrePrincipaleJ43Tests
{
    private static string Source(string nom) => File.ReadAllText(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App", nom));

    [Fact]
    public void Le_code_behind_calcule_la_taille_d_ouverture_dans_le_constructeur_sans_nombre_en_dur()
    {
        var code = Source("MainWindow.xaml.cs");
        var ctor = Regex.Match(code, @"public MainWindow\(\)\s*\{(?<corps>.*?)\n    \}", RegexOptions.Singleline | RegexOptions.CultureInvariant);
        Assert.True(ctor.Success);
        var corps = ctor.Groups["corps"].Value;
        Assert.True(corps.IndexOf("InitializeComponent();", StringComparison.Ordinal) < corps.IndexOf("TailleOuverture.Calculer(SystemParameters.WorkArea.Width, SystemParameters.WorkArea.Height)", StringComparison.Ordinal));
        Assert.Contains("MinWidth = ", corps, StringComparison.Ordinal);
        Assert.Contains("MinHeight = ", corps, StringComparison.Ordinal);
        Assert.DoesNotMatch(@"\b\d{3,}\b", corps);
    }

    [Fact]
    public void Un_seul_bandeau_porte_l_en_tete_et_la_mention_legale_sans_masquage_ni_troncature()
    {
        var doc = XDocument.Parse(Source("MainWindow.xaml"));
        XNamespace w = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
        var dock = doc.Descendants(w + "DockPanel").First(d => d.Elements(w + "Menu").Any());
        var enfants = dock.Elements().ToList();
        var menu = enfants.FindIndex(e => e.Name == w + "Menu");
        var barre = enfants.FindIndex(e => e.Name == w + "ListBox");
        var bordures = enfants.Skip(menu + 1).Take(barre - menu - 1).ToList();
        Assert.All(bordures, b => Assert.Equal(w + "Border", b.Name));
        Assert.Equal(2, bordures.Count);

        var bandeau = bordures[0];
        Assert.Equal("En-tête et mention légale", (string?)bandeau.Attributes().First(a => a.Name.LocalName == "AutomationProperties.Name").Value);
        Assert.Null(bandeau.Attribute("Visibility"));
        var texte = bandeau.ToString();
        foreach (var liaison in new[] { "{Binding NomEtVersion}", "{Binding Millesime}", "{Binding MentionLegale}" })
        {
            Assert.Contains(liaison, texte, StringComparison.Ordinal);
        }

        Assert.DoesNotContain("TextTrimming", texte, StringComparison.Ordinal);
        Assert.DoesNotContain("Visibility", texte, StringComparison.Ordinal);
        Assert.DoesNotContain("CouleurSecondaire", texte, StringComparison.Ordinal);
        var mention = bandeau.Descendants(w + "TextBlock").Single(t => ((string?)t.Attribute("Text") ?? "").Contains("MentionLegale", StringComparison.Ordinal));
        Assert.Equal("Wrap", (string?)mention.Attribute("TextWrapping"));

        // Le bandeau d'exemple fictif (D50) reste à part, dessous.
        Assert.Contains("Document.EstExemple", bordures[1].ToString(), StringComparison.Ordinal);
    }
}
