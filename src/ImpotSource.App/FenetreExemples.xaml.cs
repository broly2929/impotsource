using System.Windows;
using System.Windows.Input;
using ImpotSource.Presentation.Exemples;

namespace ImpotSource.App;

/// <summary>Fenêtre des foyers types fictifs (J33, D50) : présente les exemples du catalogue (Presentation) et rend celui que l'utilisateur choisit ; aucune logique, aucun texte.</summary>
public partial class FenetreExemples : Window
{
    public FenetreExemples()
    {
        InitializeComponent();
        DataContext = CatalogueExemples.Exemples;
    }

    /// <summary>Exemple choisi ; nul si la fenêtre a été fermée sans choix.</summary>
    public ExempleFictif? Choix { get; private set; }

    private void SurOuvrir(object sender, RoutedEventArgs e) => Choisir();

    private void SurDoubleClic(object sender, MouseButtonEventArgs e)
    {
        if (Liste.SelectedItem is not null)
        {
            Choisir();
        }
    }

    private void Choisir()
    {
        Choix = Liste.SelectedItem as ExempleFictif;
        DialogResult = Choix is not null;
    }
}
