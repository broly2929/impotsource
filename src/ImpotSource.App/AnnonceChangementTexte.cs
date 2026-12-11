using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;

namespace ImpotSource.App;

/// <summary>
/// Annonce au lecteur d'écran des phrases de blocage ou d'erreur (J44, charte C7). WPF ne lève pas seul l'événement de région vivante quand le texte d'un TextBlock change : pour tout TextBlock dont
/// AutomationProperties.LiveSetting n'est pas Off, cette classe s'abonne au changement de TextBlock.TextProperty au chargement, lève AutomationEvents.LiveRegionChanged à chaque changement vers un texte non vide,
/// et se désabonne au déchargement. Aucune bibliothèque ; branchée une fois au démarrage par <see cref="Brancher"/>. Un texte composé de plusieurs morceaux (sans propriété Text) n'est pas couvert.
/// </summary>
internal static class AnnonceChangementTexte
{
    private static bool _branche;

    private static readonly DependencyPropertyDescriptor Texte = DependencyPropertyDescriptor.FromProperty(TextBlock.TextProperty, typeof(TextBlock));

    /// <summary>Branche l'annonce sur tous les TextBlock de l'application (idempotent).</summary>
    internal static void Brancher()
    {
        if (_branche)
        {
            return;
        }

        _branche = true;
        EventManager.RegisterClassHandler(typeof(TextBlock), FrameworkElement.LoadedEvent, new RoutedEventHandler(SurChargement));
        EventManager.RegisterClassHandler(typeof(TextBlock), FrameworkElement.UnloadedEvent, new RoutedEventHandler(SurDechargement));
    }

    private static void SurChargement(object sender, RoutedEventArgs e)
    {
        if (sender is TextBlock t && AutomationProperties.GetLiveSetting(t) != AutomationLiveSetting.Off)
        {
            Texte.RemoveValueChanged(t, SurChangementDeTexte);
            Texte.AddValueChanged(t, SurChangementDeTexte);
        }
    }

    private static void SurDechargement(object sender, RoutedEventArgs e)
    {
        if (sender is TextBlock t)
        {
            Texte.RemoveValueChanged(t, SurChangementDeTexte);
        }
    }

    private static void SurChangementDeTexte(object? sender, EventArgs e)
    {
        if (sender is TextBlock t && AutomationProperties.GetLiveSetting(t) != AutomationLiveSetting.Off && t.Text.Length > 0)
        {
            (UIElementAutomationPeer.FromElement(t) ?? UIElementAutomationPeer.CreatePeerForElement(t))?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
        }
    }
}
