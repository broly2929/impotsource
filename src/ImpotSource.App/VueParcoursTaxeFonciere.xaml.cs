using System.Windows;
using System.Windows.Controls;
using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.App;

/// <summary>
/// Vue du parcours par questions de la taxe foncière (J31, D50) : les gestionnaires <c>Click</c> appellent les méthodes publiques de la question, du parcours ou du module (même commande de reprise que la vue experte) ; aucune logique.
/// </summary>
public partial class VueParcoursTaxeFonciere : UserControl
{
    public VueParcoursTaxeFonciere() => InitializeComponent();

    private ModuleTaxeFonciere? Module => DataContext as ModuleTaxeFonciere;

    /// <summary>Bouton « ? » d'une question.</summary>
    private void SurAide(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: Question question })
        {
            question.BasculerAide();
        }
    }

    /// <summary>Bouton « ? » de l'introduction de « Votre situation ».</summary>
    private void SurAideIntroduction(object sender, RoutedEventArgs e) => Module?.Parcours.BasculerAideIntroduction();

    /// <summary>« Reprendre de l'impôt sur le revenu » : la commande du module, au clic seulement.</summary>
    private void SurReprendreDeLIr(object sender, RoutedEventArgs e) => Module?.ReprendreDeLIr();
}
