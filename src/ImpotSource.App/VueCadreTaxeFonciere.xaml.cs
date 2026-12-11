using System.Windows;
using System.Windows.Controls;
using ImpotSource.Presentation.Modules.TaxeFonciere;

namespace ImpotSource.App;

/// <summary>Vue cadre du module Taxe foncière (J31, D50) : le bouton de bascule appelle les méthodes publiques du module ; aucune logique.</summary>
public partial class VueCadreTaxeFonciere : UserControl
{
    public VueCadreTaxeFonciere() => InitializeComponent();

    private void SurBasculer(object sender, RoutedEventArgs e)
    {
        if (DataContext is not ModuleTaxeFonciere module)
        {
            return;
        }

        if (module.VueParcoursActive)
        {
            module.BasculerVersVueExperte();
        }
        else
        {
            module.BasculerVersParcours();
        }
    }

    /// <summary>« Ouvrir le guide » (J49, C12d) : ouvre la fenêtre d'aide du module (aide générale puis guide), la même instance unique que depuis la vue experte.</summary>
    private void SurOuvrirGuide(object sender, RoutedEventArgs e) => VueModuleTaxeFonciere.OuvrirAideGenerale(DataContext as ModuleTaxeFonciere, Window.GetWindow(this));

    /// <summary>« Importer un avis de taxe foncière (PDF)… » (J38, D57 ; barre du module depuis J46) : le module appelle l'import de document du foyer ; la relecture est ouverte par les dialogues.</summary>
    private async void SurImporterAvis(object sender, RoutedEventArgs e)
    {
        if (DataContext is ModuleTaxeFonciere module)
        {
            await module.ImporterAvisAsync();
        }
    }
}
