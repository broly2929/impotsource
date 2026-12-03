using ImpotSource.Presentation.Exemples;

namespace ImpotSource.Presentation.Enregistrement;

/// <summary>
/// Foyers types fictifs (J33, D50, choix 6 (a)) : ouverture d'un exemple du catalogue par le même chemin de lecture qu'un fichier (<see cref="ContenuFoyer.LireContenu"/> puis <c>Charger</c>), sans fichier ni protection.
/// Le format du fichier du foyer n'est pas modifié : « Enregistrer » d'un exemple passe par « Enregistrer sous » (aucun chemin courant), ce qui n'écrit jamais sur le fichier ouvert avant l'exemple.
/// </summary>
public sealed partial class DocumentFoyer
{
    /// <summary>Vrai tant que le foyer courant est un exemple fictif ; reste vrai jusqu'à l'ouverture d'un fichier, un « Enregistrer sous » réussi ou un import PDF réussi (le foyer contient alors des données importées) ; une simple modification de la saisie ne le change pas.</summary>
    public bool EstExemple => _exemple is not null;

    /// <summary>
    /// Ouvre un exemple fictif : confirmation d'abandon d'abord si la saisie est modifiée (refus : rien ne change) ; puis chargement, chemin courant à nul, protection courante effacée et oubliée, « modifié » à faux. Vrai si l'exemple a été chargé.
    /// </summary>
    public bool OuvrirExemple(ExempleFictif exemple)
    {
        System.ArgumentNullException.ThrowIfNull(exemple);
        if (_calculEnCours)
        {
            return false;
        }

        Echec(null);
        if (_modifie && !_dialogues.ConfirmerAbandonModifications())
        {
            return false;
        }

        try
        {
            // Validation complète avant toute modification : un contenu refusé laisse le ViewModel inchangé.
            var lu = ContenuFoyer.LireContenu(exemple.Contenu(), _vm.Formulaire, _vm.SectionsFichier);
            Charger(lu.Champs, sections: lu.Sections);
        }
        catch (EnregistrementException e)
        {
            Echec(e);
            return false;
        }

        var avaitProtection = _protection is not null;
        var avaitChemin = _chemin is not null;
        _protection?.Effacer();
        _protection = null;
        _chemin = null;
        DefinirExemple(exemple);
        DefinirModifie(false);
        if (avaitChemin)
        {
            Notifier(nameof(CheminCourant));
        }

        Notifier(nameof(Nom));
        if (avaitProtection)
        {
            Notifier(nameof(Mode));
        }

        MettreAJourTitre();
        return true;
    }

    /// <summary>Pose l'exemple courant (nul : le foyer n'est plus un exemple) et notifie l'indicateur et le nom s'il change.</summary>
    private void DefinirExemple(ExempleFictif? exemple)
    {
        if (!ReferenceEquals(_exemple, exemple))
        {
            _exemple = exemple;
            Notifier(nameof(EstExemple));
            Notifier(nameof(Nom));
        }
    }
}
