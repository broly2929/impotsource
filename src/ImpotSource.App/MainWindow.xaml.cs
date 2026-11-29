using System.Windows;
using ImpotSource.Presentation;

namespace ImpotSource.App;

/// <summary>
/// Fenêtre principale : code-behind réduit à <c>InitializeComponent</c> et au <c>DataContext</c> (D27). Le <c>DataContext</c> est posé après <c>InitializeComponent</c> :
/// les liaisons (dont celle du titre) sont réévaluées par WPF à l'affectation du <c>DataContext</c>, héritée par la fenêtre elle-même.
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel();
    }
}
