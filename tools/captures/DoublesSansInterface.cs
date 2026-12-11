using System;
using System.Collections.Generic;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Empreinte;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Modules;

namespace ImpotSource.OutilCaptures;

/// <summary>
/// Dialogues de l'outil : aucune fenêtre, aucune boîte, aucun sélecteur. Le choix du PDF rend le PDF fictif demandé par la capture en cours ; la revue de l'import et l'aperçu de l'empreinte sont
/// seulement retenus (l'outil les affiche lui-même, hors de l'écran visible) ; toute confirmation est refusée.
/// </summary>
internal sealed class DialoguesCapture : IDialogues
{
    /// <summary>PDF fictif que « Choisir un PDF » rend ; nul : annulation.</summary>
    public string? CheminPdf { get; set; }

    public RevueImport? Revue { get; private set; }

    public ApercuEmpreinte? Apercu { get; private set; }

    /// <summary>Dernier message d'erreur qui aurait été affiché.</summary>
    public string? DerniereErreur { get; private set; }

    public string? ChoisirPdfAImporter(string dossierInitial) => CheminPdf;

    public bool AfficherRevueImport(RevueImport revue)
    {
        Revue = revue;
        return false;
    }

    public void AfficherApercuEmpreinte(ApercuEmpreinte apercu) => Apercu = apercu;

    public void AfficherErreur(string message) => DerniereErreur = message;

    public string? ChoisirFichierAOuvrir(string dossierInitial) => null;

    public string? ChoisirFichierAEnregistrer(string dossierInitial, string nomSuggere) => null;

    public ChoixProtection? ChoisirProtection(ModeProtection modePropose, string? messageErreur) => null;

    public string? DemanderMotDePasseOuverture(string? messageErreur) => null;

    public bool AfficherRelectureImport(RelectureImport relecture) => false;

    public bool ConfirmerRemplacement(string libelleChamp, string ancienne, string nouvelle) => false;

    public string? ChoisirFichierEmpreinteAEnregistrer(string dossierInitial, string nomSuggere) => null;

    public bool ConfirmerAbandonModifications() => true;

    public bool ConfirmerRepriseDansIr(IReadOnlyList<ChangementCaseIr> changements) => false;

    public bool ConfirmerEffacementParcours(IReadOnlyList<ChangementCaseIr> changements) => false;

    public bool ConfirmerSuppressionLogement(string message) => false;
}

/// <summary>Stockage de l'outil : lecture seule des PDF fictifs du dépôt, dans le seul dossier passé en argument ; aucune écriture.</summary>
internal sealed class StockagePdfFictifs(string dossierPdf) : IStockageFoyer
{
    public string DossierParDefaut => dossierPdf;

    public string DossierDe(string chemin) => dossierPdf;

    public string NomFichier(string chemin) => System.IO.Path.GetFileName(chemin);

    public void VerifierEcriture(string chemin) => throw new NotSupportedException("Écriture interdite dans l'outil de captures.");

    public void Ecrire(string chemin, byte[] donnees) => throw new NotSupportedException("Écriture interdite dans l'outil de captures.");

    public void VerifierEcritureEmpreinte(string chemin) => throw new NotSupportedException("Écriture interdite dans l'outil de captures.");

    public void EcrireEmpreinte(string chemin, byte[] donnees) => throw new NotSupportedException("Écriture interdite dans l'outil de captures.");

    public byte[] Lire(string chemin)
    {
        var complet = System.IO.Path.GetFullPath(chemin);
        var racine = System.IO.Path.GetFullPath(dossierPdf).TrimEnd(System.IO.Path.DirectorySeparatorChar) + System.IO.Path.DirectorySeparatorChar;
        if (!complet.StartsWith(racine, StringComparison.OrdinalIgnoreCase))
        {
            throw new NotSupportedException("Lecture hors du dossier des PDF fictifs refusée.");
        }

        return System.IO.File.ReadAllBytes(complet);
    }
}

/// <summary>Protection du compte de l'outil : aucune (jamais appelée, aucun fichier de foyer n'est ouvert ni écrit).</summary>
internal sealed class ProtectionAucune : IProtectionCompte
{
    public byte[] Proteger(byte[] donnees) => throw new NotSupportedException();

    public byte[] Deproteger(byte[] donnees) => throw new NotSupportedException();
}
