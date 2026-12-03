using System.Windows;
using System.Windows.Controls;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.TaxeFonciere;

namespace ImpotSource.App;

/// <summary>
/// Vue du module Taxe foncière (J26, D48) : le code-behind se borne à relayer les clics vers les méthodes publiques du ViewModel (<see cref="ModuleTaxeFonciere"/>) et à ouvrir la fenêtre d'aide ; aucun calcul ni aucune règle.
/// Un bouton placé dans un gabarit a pour <c>DataContext</c> l'élément qu'il concerne.
/// </summary>
public partial class VueModuleTaxeFonciere : UserControl
{
    public VueModuleTaxeFonciere() => InitializeComponent();

    private ModuleTaxeFonciere? Module => DataContext as ModuleTaxeFonciere;

    /// <summary>« Utiliser cette base » : seul moyen de remplir le champ « Revenu net cadastral » avec la base proposée à partir de la valeur locative.</summary>
    private void SurUtiliserBase(object sender, RoutedEventArgs e) => Module?.UtiliserBase();

    /// <summary>« Reprendre de l'impôt sur le revenu » : au clic seulement, le module remplace le RFR et les parts par ceux calculés par le module IR (J27, D49).</summary>
    private void SurReprendreDeLIr(object sender, RoutedEventArgs e) => Module?.ReprendreDeLIr();

    // Fenêtre d'aide (non modale) : une seule à la fois, même si la vue est recréée (état statique) ; la logique d'instance unique est celle de Presentation (OuvertureAide).
    // Propriétaire = fenêtre principale : l'aide reste devant sans bloquer la saisie et se ferme avec elle.
    private static ModuleTaxeFonciere? _moduleAide;
    private static Window? _proprietaireAide;
    private static readonly OuvertureAide Ouverture = new(() => new FenetreAideTaxeFonciere { DataContext = _moduleAide, Owner = _proprietaireAide });

    private void Ouvrir(IChampAvecAide? champ)
    {
        _moduleAide = Module;
        _proprietaireAide = Window.GetWindow(this);
        Module?.SelectionnerAide(champ);
        Ouverture.Ouvrir();
    }

    /// <summary>Bouton « ? » d'un champ ou d'une case : ouvre la fenêtre d'aide avec cet élément mis en évidence.</summary>
    private void SurAide(object sender, RoutedEventArgs e) => Ouvrir((sender as FrameworkElement)?.DataContext as IChampAvecAide);

    /// <summary>Bouton « Ouvrir l'aide dans une fenêtre » : aide générale, aucun élément mis en évidence.</summary>
    private void SurOuvrirAideGenerale(object sender, RoutedEventArgs e) => Ouvrir(null);
}
