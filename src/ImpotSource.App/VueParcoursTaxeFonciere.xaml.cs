using System.Windows;
using System.Windows.Controls;
using ImpotSource.Presentation.Modules.TaxeFonciere;

namespace ImpotSource.App;

/// <summary>
/// Vue du parcours par questions de la taxe foncière (J31, D50) : les gestionnaires <c>Click</c> appellent les méthodes publiques de la question, du parcours ou du module (même commande de reprise que la vue experte) ; aucune logique.
/// </summary>
public partial class VueParcoursTaxeFonciere : UserControl
{
    public VueParcoursTaxeFonciere() => InitializeComponent();

    private ModuleTaxeFonciere? Module => DataContext as ModuleTaxeFonciere;

    /// <summary>J50 : renvoi « la vue experte » du parcours, relayé à la commande unique de navigation (les zones ne sont pas modifiées).</summary>
    private void SurRenvoiVueExperte(object sender, RoutedEventArgs e)
    {
        if (Module is { } module)
        {
            module.Parcours.Naviguer(module.Parcours.DestinationVueExperte);
        }
    }

    /// <summary>« Reprendre de l'impôt sur le revenu » : la commande du module, au clic seulement.</summary>
    private void SurReprendreDeLIr(object sender, RoutedEventArgs e) => Module?.ReprendreDeLIr();
}
