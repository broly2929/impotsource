using System.Windows;
using System.Windows.Controls;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.App;

/// <summary>
/// Vue du parcours par questions de la location meublée (J32, D50) : les gestionnaires appellent les méthodes publiques de la question, du parcours, du groupe répétable, de la zone « Je n'ai pas la durée » ou du module
/// (même commande de reprise que la vue experte) ; aucune logique. La confirmation de suppression d'un logement passe par les dialogues, branchés par la coquille.
/// </summary>
public partial class VueParcoursLmnp : UserControl
{
    public VueParcoursLmnp() => InitializeComponent();

    private ModuleLmnp? Module => DataContext as ModuleLmnp;

    /// <summary>J50 : renvoi « la vue experte » du parcours, relayé à la commande unique de navigation.</summary>
    private void SurRenvoiVueExperte(object sender, RoutedEventArgs e)
    {
        if (Module is { } module)
        {
            module.Parcours.Naviguer(module.Parcours.DestinationVueExperte);
        }
    }

    /// <summary>J50 : lien « module Impôt sur le revenu » du message de reprise, relayé à la commande du module.</summary>
    private void SurLienReprise(object sender, RoutedEventArgs e) => Module?.AllerAuModuleIr();

    /// <summary>« Reprendre dans l'impôt sur le revenu » : la commande du module, au clic seulement.</summary>
    private void SurReprendreDansIr(object sender, RoutedEventArgs e) => Module?.ReprendreDansIr();

    /// <summary>Choix d'un logement dans la liste du sélecteur.</summary>
    private void SurLogementChoisi(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ComboBox liste)
        {
            Module?.Parcours.AfficherLogement(liste.SelectedIndex);
        }
    }

    /// <summary>« Ajouter un logement ».</summary>
    private void SurAjouterLogement(object sender, RoutedEventArgs e) => Module?.Parcours.AjouterLogement();

    /// <summary>« Supprimer ce logement » : la confirmation est demandée par le parcours, par les dialogues.</summary>
    private void SurSupprimerLogement(object sender, RoutedEventArgs e) => Module?.Parcours.SupprimerLogementAffiche();

    /// <summary>Bouton d'ajout d'une ligne d'un groupe répétable.</summary>
    private void SurAjouterLigne(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: GroupeRepetable groupe })
        {
            groupe.Ajouter();
        }
    }

    /// <summary>Bouton de retrait d'une ligne d'un groupe répétable.</summary>
    private void SurRetirerLigne(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: LigneGroupe ligne })
        {
            ligne.Retirer();
        }
    }

    /// <summary>« Utiliser cette durée » de la zone « Je n'ai pas la durée » : la durée n'est remplie que par ce bouton.</summary>
    private void SurUtiliserDuree(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: DeductionDuree duree })
        {
            duree.Utiliser();
        }
    }
}
