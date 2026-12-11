using System;
using System.Threading.Tasks;

namespace ImpotSource.Presentation.Modules.Lmnp;

/// <summary>
/// Import de la liasse 2033 dans le module Location meublée (J37, étape 2b, D56) : le module n'expose que la commande « Importer une liasse ou un bilan (PDF)… » (J40, D59) (branchée par la coquille sur le document du foyer) ;
/// le module ne connaît ni le document, ni le fichier, ni l'espace d'import (D40). L'aiguillage des valeurs lues vers les champs est dans <see cref="CibleImportLmnp"/>.
/// </summary>
public sealed partial class ModuleLmnp
{
    private Func<Task<bool>>? _importeurLiasse;

    /// <summary>Vrai si la coquille a branché l'import d'un document (document du foyer attaché).</summary>
    public bool PeutImporterLiasse => _importeurLiasse is not null;

    /// <summary>Infobulle du bouton d'import, jamais vide : l'action quand il est actif, la raison quand il est gris.</summary>
    public string InfobulleImporterLiasse => PeutImporterLiasse ? TextesBlocageLmnp.ImporterLiasseAction : TextesBlocageLmnp.ImporterLiasseAucunFoyer;

    /// <summary>Raison du bouton d'import gris ; vide quand il est actif.</summary>
    public string MessageBlocageImporterLiasse => PeutImporterLiasse ? string.Empty : TextesBlocageLmnp.ImporterLiasseAucunFoyer;

    /// <summary>Branche l'import de la liasse (par le document du foyer) ; le module ne connaît ni le document ni le fichier.</summary>
    public void DefinirImporteurLiasse(Func<Task<bool>>? importeur)
    {
        _importeurLiasse = importeur;
        Notifier(nameof(PeutImporterLiasse));
        Notifier(nameof(InfobulleImporterLiasse));
        Notifier(nameof(MessageBlocageImporterLiasse));
    }

    /// <summary>Importe une liasse 2033 (PDF) : choix du fichier, relecture, application aux champs du logement choisi. Vrai si au moins une valeur a été écrite ; faux sans import branché.</summary>
    public Task<bool> ImporterLiasseAsync() => _importeurLiasse is { } importeur ? importeur() : Task.FromResult(false);
}
