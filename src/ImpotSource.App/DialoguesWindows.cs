using System.Collections.Generic;
using System.Linq;
using System.Windows;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Empreinte;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Modules;
using Microsoft.Win32;

namespace ImpotSource.App;

/// <summary>
/// Dialogues de l'enregistrement (D28), de l'import du PDF de la déclaration (D32), de la relecture d'un document importé (J36) et de l'empreinte anonymisée (D34) : choix de fichier par les dialogues système, fenêtre de revue, fenêtres de protection et de mot de passe, confirmation et erreurs par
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
        var dialogue = new OpenFileDialog { Filter = FiltrePdf, DefaultExt = ".pdf", CheckFileExists = true, InitialDirectory = dossierInitial, Title = "Choisir le PDF à importer" };
        return dialogue.ShowDialog(proprietaire) == true ? dialogue.FileName : null;
    }

    public bool AfficherRevueImport(RevueImport revue) => new FenetreRevueImport { Owner = proprietaire, DataContext = revue }.ShowDialog() == true;

    public bool AfficherRelectureImport(RelectureImport relecture) => new FenetreRelectureImport { Owner = proprietaire, DataContext = relecture }.ShowDialog() == true;

    public bool ConfirmerRemplacement(string libelleChamp, string ancienne, string nouvelle) =>
        MessageBox.Show(proprietaire, $"Remplacer {ancienne} par {nouvelle} pour {libelleChamp} ?", Titre, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes;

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

    public bool ConfirmerRepriseDansIr(IReadOnlyList<ChangementCaseIr> changements)
    {
        var lignes = changements.Select(c => $"{c.Code} ({c.Libelle}) : {(c.Ancienne.Length == 0 ? "(vide)" : c.Ancienne)} \u2192 {(c.Nouvelle.Length == 0 ? "(vide)" : c.Nouvelle)}");
        var message = "La reprise remplace ces cases du module Impôt sur le revenu (ancienne valeur \u2192 nouvelle valeur) :\n\n" + string.Join("\n", lignes) + "\n\nContinuer ?";
        return MessageBox.Show(proprietaire, message, Titre, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes;
    }

    public bool ConfirmerEffacementParcours(IReadOnlyList<ChangementCaseIr> changements)
    {
        // Un code vide (parcours de la taxe foncière : ses clés internes ne sont jamais affichées) : le libellé seul.
        var lignes = changements.Select(c => c.Code.Length == 0
            ? $"{c.Libelle} : {(c.Ancienne.Length == 0 ? "(vide)" : c.Ancienne)} \u2192 {(c.Nouvelle.Length == 0 ? "(vide)" : c.Nouvelle)}"
            : $"{c.Libelle} (case {c.Code}) : {(c.Ancienne.Length == 0 ? "(vide)" : c.Ancienne)} \u2192 {(c.Nouvelle.Length == 0 ? "(vide)" : c.Nouvelle)}");
        var message = "Répondre « non » efface ce que vous avez saisi dans ces cases (ancienne valeur \u2192 nouvelle valeur) :\n\n" + string.Join("\n", lignes) + "\n\nEffacer ces saisies ?";
        return MessageBox.Show(proprietaire, message, Titre, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes;
    }

    public bool ConfirmerSuppressionLogement(string message) =>
        MessageBox.Show(proprietaire, message, Titre, MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes;

    public void AfficherErreur(string message) =>
        MessageBox.Show(proprietaire, message, Titre, MessageBoxButton.OK, MessageBoxImage.Error);
}
