using System.Windows;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Empreinte;
using Microsoft.Win32;

namespace ImpotSource.App;

/// <summary>
/// Dialogues de l'enregistrement (D28), de l'import du PDF de la déclaration (D32) et de l'empreinte anonymisée (D34) : choix de fichier par les dialogues système, fenêtre de revue, fenêtres de protection et de mot de passe, confirmation et erreurs par
/// <see cref="MessageBox"/>. Aucune logique : toute décision est prise par <see cref="DocumentFoyer"/>. Aucun mot de passe n'est conservé, lié ni journalisé.
/// </summary>
internal sealed class DialoguesWindows(Window proprietaire) : IDialogues
{
    private const string Filtre = "Dossier ImpotSource (*.impotsource)|*.impotsource";
    private const string Extension = ".impotsource";
    private const string FiltrePdf = "Déclaration PDF (*.pdf)|*.pdf";
    private const string FiltreEmpreinte = "Empreinte anonymisée (*.txt)|*.txt";
    private const string Titre = "ImpotSource";

    public string? ChoisirFichierAOuvrir(string dossierInitial)
    {
        var dialogue = new OpenFileDialog { Filter = Filtre, DefaultExt = Extension, CheckFileExists = true, InitialDirectory = dossierInitial, Title = "Ouvrir un dossier" };
        return dialogue.ShowDialog(proprietaire) == true ? dialogue.FileName : null;
    }

    public string? ChoisirPdfAImporter(string dossierInitial)
    {
        var dialogue = new OpenFileDialog { Filter = FiltrePdf, DefaultExt = ".pdf", CheckFileExists = true, InitialDirectory = dossierInitial, Title = "Importer une déclaration PDF" };
        return dialogue.ShowDialog(proprietaire) == true ? dialogue.FileName : null;
    }

    public bool AfficherRevueImport(RevueImport revue) => new FenetreRevueImport { Owner = proprietaire, DataContext = revue }.ShowDialog() == true;

    public string? ChoisirFichierEmpreinteAEnregistrer(string dossierInitial, string nomSuggere)
    {
        var dialogue = new SaveFileDialog
        {
            Filter = FiltreEmpreinte,
            DefaultExt = ".txt",
            AddExtension = true,
            OverwritePrompt = true,
            InitialDirectory = dossierInitial,
            FileName = nomSuggere,
            Title = "Enregistrer l'empreinte anonymisée",
        };
        return dialogue.ShowDialog(proprietaire) == true ? dialogue.FileName : null;
    }

    public void AfficherApercuEmpreinte(ApercuEmpreinte apercu) => new FenetreEmpreinte { Owner = proprietaire, DataContext = apercu }.ShowDialog();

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
