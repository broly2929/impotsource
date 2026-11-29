using System.Windows;
using ImpotSource.Presentation.Enregistrement;
using Microsoft.Win32;

namespace ImpotSource.App;

/// <summary>
/// Dialogues de l'enregistrement (D28) : choix de fichier par les dialogues système, fenêtres de protection et de mot de passe, confirmation et erreurs par
/// <see cref="MessageBox"/>. Aucune logique : toute décision est prise par <see cref="DocumentFoyer"/>. Aucun mot de passe n'est conservé, lié ni journalisé.
/// </summary>
internal sealed class DialoguesWindows(Window proprietaire) : IDialogues
{
    private const string Filtre = "Dossier ImpotSource (*.impotsource)|*.impotsource";
    private const string Extension = ".impotsource";
    private const string Titre = "ImpotSource";

    public string? ChoisirFichierAOuvrir()
    {
        var dialogue = new OpenFileDialog { Filter = Filtre, DefaultExt = Extension, CheckFileExists = true, Title = "Ouvrir un dossier" };
        return dialogue.ShowDialog(proprietaire) == true ? dialogue.FileName : null;
    }

    public string? ChoisirFichierAEnregistrer(string dossierInitial, string nomSuggere)
    {
        var dialogue = new SaveFileDialog
        {
            Filter = Filtre,
            DefaultExt = Extension,
            AddExtension = true,
            OverwritePrompt = true,
            InitialDirectory = dossierInitial,
            FileName = nomSuggere,
            Title = "Enregistrer le dossier",
        };
        return dialogue.ShowDialog(proprietaire) == true ? dialogue.FileName : null;
    }

    public ChoixProtection? ChoisirProtection(ModeProtection modePropose, string? messageErreur)
    {
        var fenetre = new FenetreProtection(modePropose, messageErreur) { Owner = proprietaire };
        try
        {
            return fenetre.ShowDialog() == true ? fenetre.Choix : null;
        }
        finally
        {
            fenetre.Vider();
        }
    }

    public string? DemanderMotDePasseOuverture(string? messageErreur)
    {
        var fenetre = new FenetreMotDePasse(messageErreur) { Owner = proprietaire };
        try
        {
            return fenetre.ShowDialog() == true ? fenetre.MotDePasse : null;
        }
        finally
        {
            fenetre.Vider();
        }
    }

    public bool ConfirmerAbandonModifications() =>
        MessageBox.Show(proprietaire, "Le foyer contient des modifications non enregistrées. Les abandonner ?", Titre, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes;

    public void AfficherErreur(string message) =>
        MessageBox.Show(proprietaire, message, Titre, MessageBoxButton.OK, MessageBoxImage.Error);
}
