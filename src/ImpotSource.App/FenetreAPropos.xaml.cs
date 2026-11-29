using System.Windows;

namespace ImpotSource.App;

/// <summary>Fenêtre « À propos » (D30) : aucun code hormis l'initialisation ; le contenu vient de <c>APropos</c> (Presentation), le bouton Fermer est <c>IsCancel</c> (Échap).</summary>
public partial class FenetreAPropos : Window
{
    public FenetreAPropos()
    {
        InitializeComponent();
    }
}
