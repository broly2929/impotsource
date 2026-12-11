using System;
using System.Text.Json;
using System.Threading.Tasks;

namespace ImpotSource.Presentation.Modules.TaxeFonciere;

/// <summary>
/// Import de l'avis de taxe foncière dans le module (J38, étape 2, D57) : le module n'expose que la commande « Importer un avis de taxe foncière (PDF)… » (branchée par la coquille sur le document du foyer), le regroupement
/// des modifications (une seule revalidation et un seul signal pour toutes les écritures d'un import) et une copie de travail pour comparer les montants lus au recalcul ; il ne connaît ni le document, ni le fichier, ni
/// l'espace d'import (D40). L'aiguillage des valeurs lues vers les champs est dans <c>CibleImportTaxeFonciere</c>.
/// </summary>
public sealed partial class ModuleTaxeFonciere
{
    private Func<Task<bool>>? _importeurAvis;
    private int _groupes;
    private bool _enAttente;

    /// <summary>Vrai si la coquille a branché l'import d'un document (un foyer est ouvert : le document du foyer est attaché).</summary>
    public bool PeutImporterAvis => _importeurAvis is not null;

    /// <summary>Infobulle du bouton d'import : ce que fait le clic, ou pourquoi il est inactif (aucun foyer ouvert), dite avant tout choix de fichier.</summary>
    public string InfobulleImporterAvis => PeutImporterAvis ? TextesImportTaxeFonciere.InfobulleImporterAvis : TextesImportTaxeFonciere.InfobulleAucunFoyer;

    /// <summary>Branche l'import de l'avis (par le document du foyer) ; null le débranche. Le module ne connaît ni le document ni le fichier.</summary>
    public void DefinirImporteurAvis(Func<Task<bool>>? importeur)
    {
        _importeurAvis = importeur;
        Notifier(nameof(PeutImporterAvis));
        Notifier(nameof(InfobulleImporterAvis));
    }

    /// <summary>Importe un avis de taxe foncière (PDF) : choix du fichier, relecture, écriture des lignes retenues dans les champs. Vrai si au moins une valeur a été écrite ; faux sans foyer ouvert (rien n'est ouvert ni écrit).</summary>
    public Task<bool> ImporterAvisAsync()
    {
        DefinirMessageImport(string.Empty);
        return _importeurAvis is { } importeur ? importeur() : Task.FromResult(false);
    }

    /// <summary>Message après « Appliquer » un avis (J54, étape 3, D73 partie 3) : ce qui reste à saisir (phrase fixe donnée par la coquille) ; vide au nouvel import et au changement de foyer.</summary>
    public string MessageImport { get; private set; } = string.Empty;

    /// <summary>Vrai s'il y a un message d'import à afficher.</summary>
    public bool AMessageImport => MessageImport.Length > 0;

    /// <summary>Pose (ou efface, avec un texte vide) le message d'import ; notifie seulement s'il change. Le module ne sait pas ce que l'import a écrit (D40).</summary>
    public void DefinirMessageImport(string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (string.Equals(message, MessageImport, StringComparison.Ordinal))
        {
            return;
        }

        MessageImport = message;
        Notifier(nameof(MessageImport));
        Notifier(nameof(AMessageImport));
    }

    /// <summary>Regroupe plusieurs modifications : un seul recalcul (et un seul signal de modification) à la fin, même si les groupes sont imbriqués.</summary>
    public IDisposable GrouperModifications()
    {
        _groupes++;
        return new Groupe(this);
    }

    private sealed class Groupe(ModuleTaxeFonciere module) : IDisposable
    {
        private bool _libere;

        public void Dispose()
        {
            if (_libere)
            {
                return;
            }

            _libere = true;
            module._groupes--;
            if (module._groupes == 0 && module._enAttente)
            {
                module._enAttente = false;
                module.SurModification();
            }
        }
    }

    /// <summary>
    /// Copie de travail du module (J38, D57) : un module jetable qui reçoit la saisie courante (la section du fichier, sans marque ni aide), pour recalculer un avis sans toucher au foyer. Aucun lien avec ce module : modifier
    /// la copie ne change rien ici.
    /// </summary>
    internal ModuleTaxeFonciere CopieDeTravail()
    {
        var copie = new ModuleTaxeFonciere(_parametres, _dispositifs);
        if (EcrireSection() is { } section)
        {
            using var document = JsonDocument.Parse(section.ToJsonString());
            copie.Appliquer(document.RootElement);
        }

        return copie;
    }
}
