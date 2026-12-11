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

    /// <summary>Bouton « Ouvrir l'aide dans une fenêtre » : aide générale, aucun élément mis en évidence (les « ? » des champs déplient leur texte sous le champ et n'ouvrent plus de fenêtre, J49).</summary>
    private void SurOuvrirAideGenerale(object sender, RoutedEventArgs e) => OuvrirAideGenerale(Module, Window.GetWindow(this));

    /// <summary>Ouvre la fenêtre d'aide avec l'aide générale, aussi depuis le bouton « Ouvrir le guide » de la barre du module (J49) : la même instance unique.</summary>
    internal static void OuvrirAideGenerale(ModuleTaxeFonciere? module, Window? proprietaire)
    {
        _moduleAide = module;
        _proprietaireAide = proprietaire;
        module?.SelectionnerAide(null);
        Ouverture.Ouvrir();
    }
}
