using System.Windows;
using System.Windows.Controls;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.App;

/// <summary>Vue du parcours par questions de l'IR (J29, D50) : le gestionnaire <c>Click</c> du bouton « ? » appelle la méthode publique de la question ; aucune logique.</summary>
public partial class VueParcoursIr : UserControl
{
    public VueParcoursIr() => InitializeComponent();

    // Foyers types fictifs (J33, D50) : le clic est relayé à la fenêtre principale, qui détient le document et la coquille.
    private void SurOuvrirExemple(object sender, RoutedEventArgs e) => (Window.GetWindow(this) as MainWindow)?.ProposerExemples();

    private void SurAide(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: Question question })
        {
            question.BasculerAide();
        }
    }
}
