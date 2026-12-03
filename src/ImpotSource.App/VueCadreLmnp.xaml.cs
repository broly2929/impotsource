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
}
