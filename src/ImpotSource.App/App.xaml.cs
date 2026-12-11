using System.Threading.Tasks;
using System.Windows;
using System.Windows.Markup;
using ImpotSource.Presentation;

namespace ImpotSource.App;

/// <summary>
/// Application : affichage en français (fr-FR) et filet global d'exceptions (D29). Le message affiché est construit par Presentation (texte fixe et nom du type) :
/// ni le message, ni la pile, ni les données de l'exception ne sont affichés, et rien n'est journalisé ni écrit.
/// </summary>
public partial class App : Application
{
    static App()
    {
        FrameworkElement.LanguageProperty.OverrideMetadata(typeof(FrameworkElement), new FrameworkPropertyMetadata(XmlLanguage.GetLanguage("fr-FR")));
    }

    public App()
    {
        // C7 (J44) : annonce au lecteur d'écran des phrases à LiveSetting quand leur texte change.
        AnnonceChangementTexte.Brancher();

        // Exception du thread de l'interface : traitée, l'application continue et la saisie peut être enregistrée.
        DispatcherUnhandledException += (sender, e) =>
        {
            e.Handled = true;
            Afficher(MessageErreurInattendue.Construire(e.Exception, false), surThreadInterface: true);
        };

        // Exception hors du thread de l'interface (thread quelconque : aucun accès à la fenêtre) ; « fatale » si le runtime met fin au processus.
        AppDomain.CurrentDomain.UnhandledException += (sender, e) =>
            Afficher(MessageErreurInattendue.Construire(e.ExceptionObject as Exception, e.IsTerminating), surThreadInterface: false);

        // Exception de tâche non observée (appelée par le ramasse-miettes, hors du thread de l'interface) : observée, message affiché par le thread de l'interface.
        TaskScheduler.UnobservedTaskException += (sender, e) =>
        {
            e.SetObserved();
            var message = MessageErreurInattendue.Construire(e.Exception, false);
            Dispatcher.BeginInvoke(() => Afficher(message, surThreadInterface: true));
        };
    }

    /// <summary>Seule méthode qui affiche une boîte : modale, avec la fenêtre principale pour propriétaire si elle est chargée (thread de l'interface seulement), sinon sans propriétaire.</summary>
    private static void Afficher(string texte, bool surThreadInterface)
    {
        var proprietaire = surThreadInterface ? Current?.MainWindow : null;
        if (proprietaire is { IsLoaded: true })
        {
            MessageBox.Show(proprietaire, texte, MessageErreurInattendue.Titre, MessageBoxButton.OK, MessageBoxImage.Error);
        }
        else
        {
            MessageBox.Show(texte, MessageErreurInattendue.Titre, MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
