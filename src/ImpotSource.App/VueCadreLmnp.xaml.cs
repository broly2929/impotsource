using System.Windows;
using System.Windows.Controls;
using ImpotSource.Presentation.Modules.Lmnp;

namespace ImpotSource.App;

/// <summary>Vue cadre du module Location meublée (J32, D50) : le bouton de bascule appelle les méthodes publiques du module ; aucune logique.</summary>
public partial class VueCadreLmnp : UserControl
{
    public VueCadreLmnp() => InitializeComponent();

    private void SurBasculer(object sender, RoutedEventArgs e)
    {
        if (DataContext is not ModuleLmnp module)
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

    /// <summary>« Ouvrir le guide » (J49, C12d) : ouvre la fenêtre d'aide du module, la même instance unique que depuis la vue experte.</summary>
    private void SurOuvrirGuide(object sender, RoutedEventArgs e) => VueModuleLmnp.OuvrirAide(DataContext as ModuleLmnp, Window.GetWindow(this));

    /// <summary>« Importer une liasse ou un bilan (PDF)… » (J37, D56 ; barre du module depuis J46) : le module appelle l'import de document du foyer ; la relecture est ouverte par les dialogues.</summary>
    private async void SurImporterLiasse(object sender, RoutedEventArgs e)
    {
        if (DataContext is ModuleLmnp module)
        {
            await module.ImporterLiasseAsync();
        }
    }
}
