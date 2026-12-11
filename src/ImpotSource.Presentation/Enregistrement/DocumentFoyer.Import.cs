using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Pdf;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Enregistrement;

/// <summary>Import du PDF de la déclaration (D32) : orchestration, dans le même ordre que l'ouverture (D29, D31).</summary>
public sealed partial class DocumentFoyer
{
    private ImportException? _derniereErreurImport;

    private Func<Task<bool>>? _importeurIr;

    /// <summary>Analyse de la déclaration à partir de l'extraction (mots du PDF, année des revenus) ; remplaçable en test pour injecter une exception imprévue.</summary>
    internal Func<ExtractionMots, int, ResultatAnalyse> Analyseur { get; set; } = AnalyserPdf;

    /// <summary>
    /// Branche l'import du module Impôt sur le revenu (J54, D73) : l'entrée « Importer une déclaration ou un avis d'impôt (PDF)… » du menu Fichier suit alors <b>exactement</b> le chemin du bouton du module (message après import compris).
    /// Sans branchement (document seul, sans coquille), le menu importe par les descripteurs d'avis du registre.
    /// </summary>
    internal void DefinirImporteurIr(Func<Task<bool>>? importeur) => _importeurIr = importeur;

    /// <summary>Dernier échec d'import ; null si le dernier import a réussi, a été annulé, ou si aucun n'a eu lieu.</summary>
    public ImportException? DerniereErreurImport => _derniereErreurImport;

    /// <summary>
    /// Entrée « Importer une déclaration ou un avis d'impôt (PDF)… » du menu Fichier (D32, J13 ; J54, D73) : même chemin que le bouton du module Impôt sur le revenu (<see cref="ImporterDeclarationOuAvisAsync"/>) ; le document est reconnu
    /// après le choix du PDF. <b>Depuis J54, la déclaration complète le foyer</b> au lieu de le remplacer : plus de confirmation d'abandon, plus de remise à zéro, chemin, protection et sections des autres modules conservés.
    /// Vrai si au moins une valeur a été écrite. Échec, annulation ou refus : rien n'est modifié. Le PDF n'est ni copié ni écrit ; ses octets sont effacés après l'extraction.
    /// </summary>
    public Task<bool> ImporterDeclarationAsync() => _importeurIr is { } importeur ? importeur() : ImporterDeclarationOuAvisAsync(DescripteursIr());

    private static IReadOnlyList<DescripteurDocument> DescripteursIr() => [.. RegistreDescripteurs.Tous().Where(d => d.Module == ModuleCible.Ir)];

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

    /// <summary>Analyse de la déclaration à partir de l'extraction faite une seule fois (thread de travail) ; le texte extrait ne sort pas de cette méthode.</summary>
    private static ResultatAnalyse AnalyserPdf(ExtractionMots mots, int annee) => AnalyseDeclaration.Analyser(mots.Mots, annee);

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
