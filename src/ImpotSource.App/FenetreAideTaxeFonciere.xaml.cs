using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.TaxeFonciere;

namespace ImpotSource.App;

/// <summary>
/// Fenêtre d'aide non modale du module Taxe foncière (J26, D48) : adapte la fenêtre WPF au contrat <see cref="IFenetreAide"/> de Presentation (affichage non modal, activation, signal de fermeture). Aucune logique :
/// l'instance unique est gérée par <see cref="OuvertureAide"/> ; le champ mis en évidence est l'état <c>EntreeAideSelectionnee</c> du ViewModel, que la fenêtre amène seulement à l'écran.
/// </summary>
public partial class FenetreAideTaxeFonciere : Window, IFenetreAide
{
    public FenetreAideTaxeFonciere()
    {
        InitializeComponent();
        Loaded += (_, _) => AmenerALEcran();
        // Chaque demande d'aide (même pour l'élément déjà sélectionné) ramène l'élément à l'écran.
        DataContextChanged += (_, e) =>
        {
            if (e.OldValue is ModuleTaxeFonciere ancien)
            {
                ancien.AideDemandee -= SurAideDemandee;
            }

            if (e.NewValue is ModuleTaxeFonciere nouveau)
            {
                nouveau.AideDemandee += SurAideDemandee;
            }
        };
        Closed += (_, _) =>
        {
            if (DataContext is ModuleTaxeFonciere module)
            {
                module.AideDemandee -= SurAideDemandee;
            }
        };
    }

    private void SurAideDemandee(object? sender, EventArgs e) => AmenerALEcran();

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

    private void SurSelection(object sender, SelectionChangedEventArgs e) => AmenerALEcran();

    private void AmenerALEcran()
    {
        if (Liste.SelectedItem is { } element)
        {
            Liste.ScrollIntoView(element);
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        base.OnClosed(e);
        Fermee?.Invoke();
    }
}
