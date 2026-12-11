using System.Windows;
using System.Windows.Controls;
using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Lmnp;

namespace ImpotSource.App;

/// <summary>
/// Vue du module Location meublée (J19, D27) : le code-behind se borne à relayer les clics vers les méthodes publiques du ViewModel (<see cref="ModuleLmnp"/>) ;
/// aucun calcul ni aucune règle. Un bouton placé dans un gabarit a pour <c>DataContext</c> l'élément qu'il concerne.
/// </summary>
public partial class VueModuleLmnp : UserControl
{
    public VueModuleLmnp() => InitializeComponent();

    private ModuleLmnp? Module => DataContext as ModuleLmnp;

    private static T? Element<T>(object sender)
        where T : class => (sender as FrameworkElement)?.DataContext as T;

    /// <summary>J50 : lien « module Impôt sur le revenu » du message de reprise, relayé à la commande du module.</summary>
    private void SurLienReprise(object sender, RoutedEventArgs e) => Module?.AllerAuModuleIr();

    private void SurAjouterBien(object sender, RoutedEventArgs e) => Module?.AjouterBien();

    private void SurSupprimerBien(object sender, RoutedEventArgs e)
    {
        if (Module is { } module && Element<BienSaisie>(sender) is { } bien)
        {
            module.SupprimerBien(bien);
        }
    }

    private void SurAjouterImmobilisation(object sender, RoutedEventArgs e) => Element<BienSaisie>(sender)?.AjouterImmobilisation();

    /// <summary>« Utiliser cette durée » (J23d, D46) : seul moyen de remplir le champ Durée avec la durée proposée.</summary>
    private void SurUtiliserDuree(object sender, RoutedEventArgs e) => Element<DeductionDuree>(sender)?.Utiliser();

    private void SurSupprimerImmobilisation(object sender, RoutedEventArgs e)
    {
        if (Module is { } module && Element<ImmobilisationSaisie>(sender) is { } immobilisation)
        {
            foreach (var bien in module.Biens)
            {
                if (bien.SupprimerImmobilisation(immobilisation))
                {
                    break;
                }
            }
        }
    }

    private void SurAjouterChargeBien(object sender, RoutedEventArgs e) => Element<BienSaisie>(sender)?.AjouterCharge();

    private void SurSupprimerChargeBien(object sender, RoutedEventArgs e)
    {
        if (Module is { } module && Element<ChargeSaisie>(sender) is { } charge)
        {
            foreach (var bien in module.Biens)
            {
                if (bien.SupprimerCharge(charge))
                {
                    break;
                }
            }
        }
    }

    private void SurAjouterDiffere(object sender, RoutedEventArgs e) => Element<BienSaisie>(sender)?.AjouterDiffere();

    private void SurSupprimerDiffere(object sender, RoutedEventArgs e)
    {
        if (Module is { } module && Element<DiffereSaisie>(sender) is { } differe)
        {
            foreach (var bien in module.Biens)
            {
                if (bien.SupprimerDiffere(differe))
                {
                    break;
                }
            }
        }
    }

    private void SurAjouterChargeTitulaire(object sender, RoutedEventArgs e) => Element<TitulaireSaisie>(sender)?.AjouterCharge();

    private void SurSupprimerChargeTitulaire(object sender, RoutedEventArgs e)
    {
        if (Module is { } module && Element<ChargeSaisie>(sender) is { } charge)
        {
            foreach (var titulaire in module.Titulaires)
            {
                if (titulaire.SupprimerCharge(charge))
                {
                    break;
                }
            }
        }
    }

    private void SurReprendreDansIr(object sender, RoutedEventArgs e) => Module?.ReprendreDansIr();

    // Fenêtre d'aide (J23c, D45) : une seule à la fois, même si la vue est recréée (état statique) ; la logique d'instance unique est celle de Presentation (OuvertureAide).
    // Propriétaire = fenêtre principale : l'aide reste devant sans bloquer la saisie et se ferme avec elle.
    private static ModuleLmnp? _moduleAide;
    private static Window? _proprietaireAide;
    private static readonly OuvertureAide Ouverture = new(() => new FenetreAide { DataContext = _moduleAide, Owner = _proprietaireAide });

    private void SurOuvrirAide(object sender, RoutedEventArgs e) => OuvrirAide(Module, Window.GetWindow(this));

    /// <summary>Ouvre la fenêtre d'aide (J23c, D45), aussi depuis le bouton « Ouvrir le guide » de la barre du module (J49) : la même instance unique.</summary>
    internal static void OuvrirAide(ModuleLmnp? module, Window? proprietaire)
    {
        _moduleAide = module;
        _proprietaireAide = proprietaire;
        Ouverture.Ouvrir();
    }
}
