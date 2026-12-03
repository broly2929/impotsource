using System.Xml.Linq;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Précédence des valeurs WPF : une valeur locale (attribut posé sur l'élément) l'emporte sur un Setter ou un déclencheur de son style. Un élément qui pose
/// en local une propriété que son style (en ligne, <c>Élément.Style</c>) règle par un Setter ou un déclencheur rend le style inopérant pour cette propriété
/// (défaut vu sur <c>ContentTemplate</c> : la zone de texte l'emportait sur la liste de choix). Le test lit les XAML d'<c>ImpotSource.App</c> et l'interdit pour toute propriété.
/// <para>Limite : seuls les styles en ligne sont lus (pas les styles par clé de ressource).</para>
/// </summary>
public class GabaritsParcoursTests
{
    private static readonly XNamespace Wpf = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";

    internal static IEnumerable<string> ValeursLocalesMasqueesParUnStyle(string fichier, XDocument document)
    {
        foreach (var element in document.Descendants())
        {
            var style = element.Elements()
                .Where(e => e.Name.LocalName == element.Name.LocalName + ".Style")
                .SelectMany(e => e.Elements(Wpf + "Style"))
                .FirstOrDefault();
            if (style is null)
            {
                continue;
            }

            var reglees = style.Descendants(Wpf + "Setter")
                .Select(s => (string?)s.Attribute("Property"))
                .Where(p => p is not null)
                .ToHashSet(StringComparer.Ordinal);
            foreach (var attribut in element.Attributes().Where(a => a.Name.Namespace == XNamespace.None && reglees.Contains(a.Name.LocalName)))
            {
                yield return $"{fichier} : <{element.Name.LocalName} {attribut.Name.LocalName}=\"…\"> pose en valeur locale une propriété réglée par son style (ligne {((System.Xml.IXmlLineInfo)attribut).LineNumber})";
            }
        }
    }

    private static IEnumerable<string> Defauts() =>
        Directory.EnumerateFiles(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App"), "*.xaml", SearchOption.AllDirectories)
            .Where(f => !f.Contains(Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            .OrderBy(f => f, StringComparer.Ordinal)
            .SelectMany(f => ValeursLocalesMasqueesParUnStyle(Path.GetFileName(f), XDocument.Load(f, LoadOptions.SetLineInfo)));

    [Fact]
    public void Aucune_valeur_locale_ne_masque_le_style_de_son_element()
    {
        var defauts = Defauts().ToList();
        Assert.True(defauts.Count == 0, string.Join(Environment.NewLine, defauts));
    }

    [Fact]
    public void Le_controle_voit_une_valeur_locale_qui_masque_un_setter()
    {
        const string xaml = """
            <Grid xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation">
              <ContentControl ContentTemplate="a"><ContentControl.Style><Style TargetType="ContentControl"><Setter Property="ContentTemplate" Value="b"/></Style></ContentControl.Style></ContentControl>
              <ContentControl Focusable="False"><ContentControl.Style><Style TargetType="ContentControl"><Setter Property="ContentTemplate" Value="b"/></Style></ContentControl.Style></ContentControl>
            </Grid>
            """;
        var defauts = ValeursLocalesMasqueesParUnStyle("x.xaml", XDocument.Parse(xaml, LoadOptions.SetLineInfo)).ToList();
        Assert.Single(defauts);
    }

    [Fact]
    public void La_vue_du_parcours_de_la_taxe_fonciere_est_sans_defaut()
    {
        var fichier = Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App", "VueParcoursTaxeFonciere.xaml");
        Assert.Empty(ValeursLocalesMasqueesParUnStyle("VueParcoursTaxeFonciere.xaml", XDocument.Load(fichier, LoadOptions.SetLineInfo)));
    }
}
