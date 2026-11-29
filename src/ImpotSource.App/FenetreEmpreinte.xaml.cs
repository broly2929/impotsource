using System.Windows;
using ImpotSource.Presentation.Import.Empreinte;

namespace ImpotSource.App;

/// <summary>
/// Aperçu de l'empreinte anonymisée d'un PDF de déclaration (D34) : affichage en lecture seule de <see cref="ApercuEmpreinte"/> (Presentation) ; Copier et Enregistrer… délèguent à ses
/// méthodes, Fermer (bouton par défaut) et Échap ferment la fenêtre. Aucune autre logique.
/// </summary>
public partial class FenetreEmpreinte : Window
{
    public FenetreEmpreinte()
    {
        InitializeComponent();
    }

    private void SurCopier(object sender, RoutedEventArgs e) => _ = ((ApercuEmpreinte)DataContext).Copier();

    private void SurEnregistrer(object sender, RoutedEventArgs e) => _ = ((ApercuEmpreinte)DataContext).Enregistrer();
}
