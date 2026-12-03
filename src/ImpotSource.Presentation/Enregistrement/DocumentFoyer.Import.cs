using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Pdf;

namespace ImpotSource.Presentation.Enregistrement;

/// <summary>Import du PDF de la déclaration (D32) : orchestration, dans le même ordre que l'ouverture (D29, D31).</summary>
public sealed partial class DocumentFoyer
{
    private ImportException? _derniereErreurImport;

    /// <summary>Extraction puis analyse (octets, année des revenus) ; remplaçable en test pour injecter une exception imprévue.</summary>
    internal Func<byte[], int, ResultatAnalyse> Analyseur { get; set; } = AnalyserPdf;

    /// <summary>Dernier échec d'import ; null si le dernier import a réussi, a été annulé, ou si aucun n'a eu lieu.</summary>
    public ImportException? DerniereErreurImport => _derniereErreurImport;

    /// <summary>
    /// Importe la déclaration PDF (D32) : confirmation d'abandon si modifié, <b>puis</b> choix du PDF (dossier initial de D31, sans le modifier), lecture par le stockage (16 Mio),
    /// extraction et analyse hors du thread de l'interface, écran de revue, application sur « Appliquer » seulement. Vrai si le formulaire a été renseigné. Échec, annulation ou refus :
    /// ViewModel, chemin, protection et indicateur « modifié » inchangés. Le PDF n'est ni copié ni écrit ; ses octets sont effacés après l'extraction et seuls les couples
    /// (case, valeur) de la revue restent en mémoire jusqu'à « Appliquer » ou « Annuler ».
    /// </summary>
    public async Task<bool> ImporterDeclarationAsync()
    {
        if (_calculEnCours)
        {
            return false;
        }

        Echec(null);
        EchecImport(null);
        if (_modifie && !_dialogues.ConfirmerAbandonModifications())
        {
            return false;
        }

        var chemin = _dialogues.ChoisirPdfAImporter(DossierInitial);
        if (chemin is null)
        {
            return false;
        }

        ResultatAnalyse analyse;
        try
        {
            var octets = Lire(chemin);
            var annee = _vm.Formulaire.AnneeRevenus;
            var analyseur = Analyseur;
            analyse = await CalculerAsync(() => analyseur(octets, annee));
        }
        catch (ImportException e)
        {
            EchecImport(e);
            return false;
        }
        catch (Exception e) when (e is not OutOfMemoryException)
        {
            // Exception imprévue de l'extraction ou de l'analyse : message fixe, jamais celui de l'exception (il peut contenir des montants, D29). OutOfMemoryException remonte au filet global.
            EchecImport(new ImportException(MotifImport.AnalyseImpossible, "Ce PDF n'a pas pu être analysé : il ne peut pas être importé."));
            return false;
        }

        if (analyse.Erreur is { } erreur)
        {
            EchecImport(new ImportException(erreur.Motif, erreur.Message));
            return false;
        }

        var import = analyse.Import!;
        if (!_dialogues.AfficherRevueImport(new RevueImport(import)))
        {
            return false;
        }

        Appliquer(import);
        return true;
    }

    private byte[] Lire(string chemin)
    {
        try
        {
            return _stockage.Lire(chemin);
        }
        catch (EnregistrementException e)
        {
            throw new ImportException(MotifImport.FichierIllisible, e.Message);
        }
    }

    /// <summary>Extraction puis analyse (thread de travail) : les octets sont effacés par l'extracteur, le texte extrait ne sort pas de cette méthode.</summary>
    private static ResultatAnalyse AnalyserPdf(byte[] octets, int annee) => AnalyseDeclaration.Analyser(ExtracteurPdf.ExtraireMots(octets), annee);

    /// <summary>Remet tous les champs à leur valeur initiale puis renseigne les cases reprises et à vérifier ; le document devient un nouveau foyer non enregistré, modifié.</summary>
    private void Appliquer(ImportDeclaration import)
    {
        var champs = import.LignesAppliquees.ToDictionary(l => l.Code, l => l.Valeur, StringComparer.Ordinal);
        var aVerifier = import.Lignes.Where(l => l.Statut == StatutImport.AVerifier).Select(l => l.Code).ToHashSet(StringComparer.Ordinal);
        // Situation de famille non lue (D36) : le champ est vidé (jamais laissé à une saisie antérieure ni remis à « C ») et marqué « À saisir » ; la validation existante tient le calcul « Incomplet ».
        var aSaisir = champs.ContainsKey(Catalogue.CodeSituation) ? null : new HashSet<string>(StringComparer.Ordinal) { Catalogue.CodeSituation };
        Charger(champs, aVerifier, import.AnneePrecedente ? RevueImport.LibelleAnneePrecedente : RevueImport.LibelleAVerifier, aSaisir);

        var avaitChemin = _chemin is not null;
        var avaitMode = _protection is not null;
        var ancienne = _protection;
        _chemin = null;
        _protection = null;
        ancienne?.Effacer();
        // Le foyer contient désormais des données importées : ce n'est plus un exemple fictif (J33, retouche du reviewer de l'étape 1) ; le bandeau « aucune donnée réelle » serait inexact.
        DefinirExemple(null);
        DefinirModifie(true);
        if (avaitChemin)
        {
            Notifier(nameof(CheminCourant));
            Notifier(nameof(Nom));
        }

        if (avaitMode)
        {
            Notifier(nameof(Mode));
        }

        MettreAJourTitre();
    }

    private void EchecImport(ImportException? erreur)
    {
        var change = _derniereErreurImport is not null || erreur is not null;
        _derniereErreurImport = erreur;
        if (change)
        {
            Notifier(nameof(DerniereErreurImport));
        }

        if (erreur is not null)
        {
            _dialogues.AfficherErreur(erreur.Message);
        }
    }
}
