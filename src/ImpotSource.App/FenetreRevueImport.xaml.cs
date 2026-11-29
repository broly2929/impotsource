using System.Windows;

namespace ImpotSource.App;

/// <summary>
/// Fenêtre de revue de l'import du PDF de la déclaration (D32) : affichage seul (<c>RevueImport</c>, Presentation). Seul « Appliquer » ferme la fenêtre avec le résultat vrai ;
/// « Annuler » (bouton par défaut) et Échap la ferment sans rien appliquer.
/// </summary>
public partial class FenetreRevueImport : Window
{
    public FenetreRevueImport()
    {
        InitializeComponent();
    }

    private void SurAppliquer(object sender, RoutedEventArgs e) => DialogResult = true;
}
