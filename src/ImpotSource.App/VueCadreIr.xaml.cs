using System.Windows;
using System.Windows.Controls;
using ImpotSource.Presentation.Modules.Ir;

namespace ImpotSource.App;

/// <summary>Vue cadre du module IR (J29, D50) : le bouton de bascule appelle les méthodes publiques du module ; aucune logique.</summary>
public partial class VueCadreIr : UserControl
{
    public VueCadreIr() => InitializeComponent();

    private void SurBasculer(object sender, RoutedEventArgs e)
    {
        if (DataContext is not ModuleIr module)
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
