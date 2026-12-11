using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using ImpotSource.Presentation.Import;

namespace ImpotSource.App;

/// <summary>
/// Fenêtre de revue de l'import du PDF de la déclaration (D32) : affichage seul (<c>RevueImport</c>, Presentation). Seul « Appliquer » ferme la fenêtre avec le résultat vrai ;
/// « Annuler » (bouton par défaut) et Échap la ferment sans rien appliquer. Les lignes sont sélectionnables et copiables (J39b) : le texte copié est composé par
/// <c>RevueImport.TexteCopie</c> (pure) ; ce code-behind ne fait qu'appeler le presse-papiers et transmettre la molette à la zone défilante unique.
/// </summary>
public partial class FenetreRevueImport : Window
{
    public FenetreRevueImport()
    {
        InitializeComponent();
    }

    private void SurAppliquer(object sender, RoutedEventArgs e) => DialogResult = true;

    private void PeutCopier(object sender, CanExecuteRoutedEventArgs e) => e.CanExecute = ListeLignes.SelectedItems.Count > 0;

    private void SurCopier(object sender, ExecutedRoutedEventArgs e)
    {
        var texte = RevueImport.TexteCopie(ListeLignes.SelectedItems.OfType<LigneRevue>());
        try
        {
            Clipboard.SetText(texte);
        }
        catch (COMException)
        {
            // Presse-papiers occupé par une autre application : on le dit, sans exception non gérée.
            MessageBox.Show(this, RevueImport.MessageCopieImpossible, Title, MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        e.Handled = true;
    }

    /// <summary>Le défilement interne de la liste est désactivé : la molette fait défiler la zone extérieure.</summary>
    private void SurMolette(object sender, MouseWheelEventArgs e)
    {
        ZoneDefilante.ScrollToVerticalOffset(ZoneDefilante.VerticalOffset - e.Delta);
        e.Handled = true;
    }
}
