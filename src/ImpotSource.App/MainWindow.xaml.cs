using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using ImpotSource.Presentation;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Enregistrement.Disque;
using ImpotSource.Presentation.Modules;

namespace ImpotSource.App;

/// <summary>
/// Fenêtre principale (coquille à modules, D40) : code-behind réduit à <c>InitializeComponent</c>, au <c>DataContext</c>, à la construction du document (D28) et à des gestionnaires d'une
/// instruction déléguant à <see cref="DocumentFoyer"/> (document de la coquille). Le <c>DataContext</c> (la <see cref="Coquille"/>) est posé après <c>InitializeComponent</c> : les liaisons (dont celle du titre) sont
/// réévaluées par WPF à l'affectation du <c>DataContext</c>, héritée par la fenêtre elle-même.
/// </summary>
public partial class MainWindow : Window
{
    private readonly DocumentFoyer _document;
    private readonly Coquille _coquille;

    public MainWindow()
    {
        InitializeComponent();
        // Taille d'ouverture (J43) : 90 % de la zone de travail de l'écran principal, calculée par Presentation ; l'outil de captures impose ensuite sa propre taille.
        var taille = TailleOuverture.Calculer(SystemParameters.WorkArea.Width, SystemParameters.WorkArea.Height);
        MinWidth = taille.LargeurMinimale;
        MinHeight = taille.HauteurMinimale;
        Width = taille.Largeur;
        Height = taille.Hauteur;
        var coquille = new Coquille();
        _coquille = coquille;
        _document = coquille.AttacherDocument(new StockageLocal(DossierDocuments()), new ProtectionDpapi(), new DialoguesWindows(this), new PressePapiersWindows());
        DataContext = coquille;
    }

    // Documents de l'utilisateur ; repli sur le profil si Windows ne renvoie rien (D31).
    private static string DossierDocuments() => Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) is { Length: > 0 } documents ? documents : Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

    // Dérivation du mot de passe hors du thread de l'interface (D29) : gestionnaires async void d'une instruction, la reprise se fait sur le thread de l'interface.
    private async void SurOuvrir(object sender, ExecutedRoutedEventArgs e) => await _document.OuvrirAsync();

    private async void SurEnregistrer(object sender, ExecutedRoutedEventArgs e) => await _document.EnregistrerAsync();

    private async void SurEnregistrerSous(object sender, ExecutedRoutedEventArgs e) => await _document.EnregistrerSousAsync();

    private async void SurImporter(object sender, ExecutedRoutedEventArgs e) => await _document.ImporterDeclarationAsync();

    private async void SurEmpreinte(object sender, ExecutedRoutedEventArgs e) => await _document.ProduireEmpreinteAsync();

    // Foyers types fictifs (J33, D50) : la fenêtre rend l'exemple choisi, la coquille l'ouvre (confirmation d'abandon, chargement, module actif).
    private void SurOuvrirExemple(object sender, RoutedEventArgs e) => ProposerExemples();

    internal void ProposerExemples()
    {
        if (_document.CalculEnCours)
        {
            return;
        }

        var fenetre = new FenetreExemples { Owner = this };
        if (fenetre.ShowDialog() == true && fenetre.Choix is { } exemple)
        {
            _coquille.OuvrirExemple(exemple);
        }
    }

    private void SurPeutLancer(object sender, CanExecuteRoutedEventArgs e) => e.CanExecute = !_document.CalculEnCours;

    private void SurAPropos(object sender, RoutedEventArgs e) =>
        new FenetreAPropos { Owner = this, DataContext = ((Coquille)DataContext).APropos }.ShowDialog();

    private void SurFermeture(object sender, CancelEventArgs e) => e.Cancel = !_document.PeutFermer();
}
