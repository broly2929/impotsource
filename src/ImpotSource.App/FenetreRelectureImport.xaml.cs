using System;
using System.Windows;

namespace ImpotSource.App;

/// <summary>
/// Fenêtre de relecture d'un document importé (J36, D53) : affichage et saisie des valeurs (<c>RelectureImport</c>, Presentation). Seul « Appliquer » ferme la fenêtre avec le résultat vrai ;
/// « Annuler » et Échap (<c>IsCancel</c>, fenêtre modale) la ferment sans rien écrire. J53 : la fenêtre ne dépasse jamais la zone de travail de l'écran (charte C1, utilisable dès 1000 × 600).
/// </summary>
public partial class FenetreRelectureImport : Window
{
    public FenetreRelectureImport()
    {
        InitializeComponent();
        var zone = SystemParameters.WorkArea;
        Width = Math.Min(Width, zone.Width);
        Height = Math.Min(Height, zone.Height);
        MinWidth = Math.Min(MinWidth, Width);
        MinHeight = Math.Min(MinHeight, Height);
    }

    private void SurAppliquer(object sender, RoutedEventArgs e) => DialogResult = true;
}
