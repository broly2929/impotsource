using System;
using System.Windows;
using System.Windows.Input;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Lmnp;

namespace ImpotSource.App;

/// <summary>
/// Fenêtre d'aide non modale du module Location meublée (J23c, D45) : adapte la fenêtre WPF au contrat <see cref="IFenetreAide"/> de Presentation (affichage non modal, activation, signal de fermeture).
/// Aucune logique : l'instance unique est gérée par <see cref="OuvertureAide"/>.
/// </summary>
public partial class FenetreAide : Window, IFenetreAide
{
    public FenetreAide() => InitializeComponent();

    /// <summary>Levé après la fermeture de la fenêtre (par l'utilisateur ou avec la fenêtre principale).</summary>
    public event Action? Fermee;

    void IFenetreAide.Afficher() => Show();

    void IFenetreAide.Activer()
    {
        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        Activate();
    }

    /// <summary>Bouton « Fermer » : ferme la fenêtre (un <c>IsCancel</c> seul ne ferme rien dans une fenêtre non modale).</summary>
    private void SurFermer(object sender, RoutedEventArgs e) => Close();

    /// <summary>Échap ferme la fenêtre (J34) : <c>IsCancel</c> ne ferme que les fenêtres modales.</summary>
    private void SurTouche(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            e.Handled = true;
            Close();
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        Fermee?.Invoke();
    }
}
