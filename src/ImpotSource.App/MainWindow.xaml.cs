using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using ImpotSource.Presentation;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Enregistrement.Disque;

namespace ImpotSource.App;

/// <summary>
/// Fenêtre principale : code-behind réduit à <c>InitializeComponent</c>, au <c>DataContext</c>, à la construction du document (D28) et à des gestionnaires d'une
/// instruction déléguant à <see cref="DocumentFoyer"/>. Le <c>DataContext</c> est posé après <c>InitializeComponent</c> : les liaisons (dont celle du titre) sont
/// réévaluées par WPF à l'affectation du <c>DataContext</c>, héritée par la fenêtre elle-même.
/// </summary>
public partial class MainWindow : Window
{
    private readonly DocumentFoyer _document;

    public MainWindow()
    {
        InitializeComponent();
        var vm = new MainViewModel();
        _document = vm.AttacherDocument(new StockageLocal(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)), new ProtectionDpapi(), new DialoguesWindows(this));
        DataContext = vm;
    }

    // Dérivation du mot de passe hors du thread de l'interface (D29) : gestionnaires async void d'une instruction, la reprise se fait sur le thread de l'interface.
    private async void SurOuvrir(object sender, ExecutedRoutedEventArgs e) => await _document.OuvrirAsync();

    private async void SurEnregistrer(object sender, ExecutedRoutedEventArgs e) => await _document.EnregistrerAsync();

    private async void SurEnregistrerSous(object sender, ExecutedRoutedEventArgs e) => await _document.EnregistrerSousAsync();

    private void SurPeutLancer(object sender, CanExecuteRoutedEventArgs e) => e.CanExecute = !_document.CalculEnCours;

    private void SurAPropos(object sender, RoutedEventArgs e) =>
        new FenetreAPropos { Owner = this, DataContext = ((MainViewModel)DataContext).APropos }.ShowDialog();

    private void SurFermeture(object sender, CancelEventArgs e) => e.Cancel = !_document.PeutFermer();
}
