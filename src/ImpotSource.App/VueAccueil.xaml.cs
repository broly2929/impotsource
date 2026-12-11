using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using ImpotSource.Presentation.Modules.Accueil;

namespace ImpotSource.App;

/// <summary>Vue d'accueil (J47) : chaque bouton appelle le <see cref="ModuleAccueil"/> ; seule la fenêtre des exemples, qui appartient à la fenêtre principale, est ouverte ici. Aucune logique.</summary>
public partial class VueAccueil : UserControl
{
    public VueAccueil() => InitializeComponent();

    private void SurTacheImpot(object sender, RoutedEventArgs e) => Ouvrir(IdTache.ConnaitreImpot);

    private void SurTacheTaxeFonciere(object sender, RoutedEventArgs e) => Ouvrir(IdTache.VerifierTaxeFonciere);

    private void SurTacheLocation(object sender, RoutedEventArgs e) => Ouvrir(IdTache.DeclarerLocationMeublee);

    private void SurTacheImports(object sender, RoutedEventArgs e)
    {
        Ouvrir(IdTache.ImporterDocuments);
        // La liste se déplie sous les tâches : après l'affichage, on la ramène dans la vue et on donne le focus au premier « Aller au module … ».
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(MontrerListeImports));
    }

    private void MontrerListeImports()
    {
        if (!ListeImports.IsVisible)
        {
            return;
        }

        ListeImports.BringIntoView();
        PremierBoutonVisible(ListeImports)?.Focus();
    }

    private static Button? PremierBoutonVisible(DependencyObject parent)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var enfant = VisualTreeHelper.GetChild(parent, i);
            if (enfant is Button { IsVisible: true } bouton)
            {
                return bouton;
            }

            if (PremierBoutonVisible(enfant) is { } trouve)
            {
                return trouve;
            }
        }

        return null;
    }

    private void SurTacheComparer(object sender, RoutedEventArgs e) => Ouvrir(IdTache.ComparerOptions);

    private void SurTacheExemple(object sender, RoutedEventArgs e) => Ouvrir(IdTache.OuvrirExemple);

    // « Aller » d'une étape : le bouton a pour contexte l'étape, qui porte son module.
    private void SurAllerEtape(object sender, RoutedEventArgs e)
    {
        if (DataContext is ModuleAccueil accueil && ((FrameworkElement)sender).DataContext is EtapeAccueil etape)
        {
            accueil.AllerVers(etape.Module);
        }
    }

    // « Aller au module … » d'un emplacement d'import : le bouton a pour contexte l'emplacement (le bouton n'existe que s'il a un module).
    private void SurAllerImport(object sender, RoutedEventArgs e)
    {
        if (DataContext is ModuleAccueil accueil && ((FrameworkElement)sender).DataContext is EmplacementImport { Module: { } module })
        {
            accueil.AllerVers(module);
        }
    }

    private void Ouvrir(IdTache tache)
    {
        if (DataContext is ModuleAccueil accueil && accueil.Ouvrir(tache) == SuiteTache.ProposerExemples)
        {
            // Annuler dans la fenêtre des exemples laisse l'accueil actif.
            (Window.GetWindow(this) as MainWindow)?.ProposerExemples();
        }
    }
}
