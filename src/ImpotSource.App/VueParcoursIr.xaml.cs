using System.Windows;
using System.Windows.Controls;
using ImpotSource.Presentation.Modules.Ir.Parcours;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.App;

/// <summary>Vue du parcours par questions de l'IR (J29, D50) : le « ? » est un ToggleButton lié à l'état de la question (J49) ; aucune logique.</summary>
public partial class VueParcoursIr : UserControl
{
    public VueParcoursIr() => InitializeComponent();

    // J50 : les renvois cliquables relaient leur destination à la commande unique de navigation du parcours (la coquille) ; aucune logique ici.
    private void SurRenvoiIr(object sender, RoutedEventArgs e)
    {
        if (DataContext is ParcoursIr parcours && sender is FrameworkContentElement { DataContext: RenvoiVueExperte renvoi })
        {
            parcours.Naviguer(renvoi.Destination);
        }
    }

    private void SurRenvoiModuleLocationMeublee(object sender, RoutedEventArgs e)
    {
        if (DataContext is ParcoursIr parcours)
        {
            parcours.Naviguer(parcours.DestinationModuleLocationMeublee);
        }
    }

    private void SurRenvoiOngletLocationMeublee(object sender, RoutedEventArgs e)
    {
        if (DataContext is ParcoursIr parcours)
        {
            parcours.Naviguer(parcours.DestinationOngletLocationMeublee);
        }
    }

    // Foyers types fictifs (J33, D50) : le clic est relayé à la fenêtre principale, qui détient le document et la coquille.
    private void SurOuvrirExemple(object sender, RoutedEventArgs e) => (Window.GetWindow(this) as MainWindow)?.ProposerExemples();
}
