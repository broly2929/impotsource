using System.Windows;
using System.Windows.Controls;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Ir;

namespace ImpotSource.App;

/// <summary>Vue cadre du module IR (J29, D50) : le bouton de bascule appelle les méthodes publiques du module ; aucune logique.</summary>
public partial class VueCadreIr : UserControl
{
    public VueCadreIr() => InitializeComponent();

    private void SurBasculer(object sender, RoutedEventArgs e)
    {
        if (DataContext is not ModuleIr module)
        {
            return;
        }

        if (module.VueParcoursActive)
        {
            module.BasculerVersVueExperte();
        }
        else
        {
            module.BasculerVersParcours();
        }
    }

    // Glossaire de l'impôt sur le revenu (J49) : la fenêtre d'aide du module Location meublée réutilisée, liée au module IR ; une seule à la fois, même si la vue est recréée (état statique).
    private static ModuleIr? _moduleAide;
    private static Window? _proprietaireAide;
    private static readonly OuvertureAide Ouverture = new(() => new FenetreAide { DataContext = _moduleAide, Owner = _proprietaireAide });

    /// <summary>« Ouvrir le glossaire » (J49, C12d) : ouvre le glossaire dans la fenêtre d'aide, sans bloquer la saisie.</summary>
    private void SurOuvrirGuide(object sender, RoutedEventArgs e)
    {
        _moduleAide = DataContext as ModuleIr;
        _proprietaireAide = Window.GetWindow(this);
        Ouverture.Ouvrir();
    }

    /// <summary>« Importer une déclaration ou un avis d'impôt (PDF)… » (J39, D58 ; J54, D73) : le module appelle l'import du foyer, qui reconnaît le document ; la relecture est ouverte par les dialogues.</summary>
    private async void SurImporterAvis(object sender, RoutedEventArgs e)
    {
        if (DataContext is ModuleIr module)
        {
            await module.ImporterAvisAsync();
        }
    }
}
