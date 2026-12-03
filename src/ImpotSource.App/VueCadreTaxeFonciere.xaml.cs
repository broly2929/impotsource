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
}
