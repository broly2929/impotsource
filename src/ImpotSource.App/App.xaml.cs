using System.Windows;
using System.Windows.Markup;

namespace ImpotSource.App;

/// <summary>Application : affichage en français (fr-FR) ; aucune logique (D27).</summary>
public partial class App : Application
{
    static App()
    {
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement), new FrameworkPropertyMetadata(XmlLanguage.GetLanguage("fr-FR")));
    }
}
