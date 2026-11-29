using System;
using System.ComponentModel;

namespace ImpotSource.Presentation.Import.Empreinte;

/// <summary>
/// Aperçu de l'empreinte anonymisée d'un PDF de déclaration (D34) : texte en <b>lecture seule</b>, avertissement à relire, et deux actions, <see cref="Copier"/> et
/// <see cref="Enregistrer"/>, qui ne font rien d'autre que ce que leur nom indique (rien n'est écrit ni copié sans elles). Les méthodes sont appelables depuis le code-behind d'App
/// (pas d'<c>ICommand</c> : <c>System.Windows.Input</c> est interdit dans Presentation). Le résultat de la dernière action réussie est dans <see cref="Statut"/>.
/// </summary>
public sealed class ApercuEmpreinte : INotifyPropertyChanged
{
    /// <summary>Avertissement affiché en tête de l'aperçu.</summary>
    public const string TexteAvertissement =
        "Relisez et retouchez cette empreinte avant de la transmettre : aucune donnée personnelle ne doit rester (nom, adresse, numéro fiscal, montant…). "
        + "Restent visibles par construction : la situation de famille et les réponses oui/non (invalidité, parent isolé, résidence alternée), les lettres isolées conservées (possibles initiales), "
        + "le nombre de chiffres de chaque montant, la largeur d'un texte masqué (déductible des positions [x]) et tout nom identique à un mot admis (par exemple le nom « Parent »). "
        + "Copier peut laisser l'empreinte dans l'historique ou la synchronisation du presse-papiers Windows : préférez Enregistrer.";

    /// <summary>Statut après une copie réussie.</summary>
    public const string StatutCopie = "Empreinte copiée dans le presse-papiers.";

    /// <summary>Statut après un enregistrement réussi.</summary>
    public const string StatutEnregistrement = "Empreinte enregistrée.";

    private readonly Func<string, bool> _copier;
    private readonly Func<string, bool> _enregistrer;
    private string? _statut;

    internal ApercuEmpreinte(string texte, Func<string, bool> copier, Func<string, bool> enregistrer)
    {
        ArgumentNullException.ThrowIfNull(texte);
        ArgumentNullException.ThrowIfNull(copier);
        ArgumentNullException.ThrowIfNull(enregistrer);
        Texte = texte;
        _copier = copier;
        _enregistrer = enregistrer;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Empreinte anonymisée complète (format 1), en lecture seule.</summary>
    public string Texte { get; }

    /// <summary>Invitation à relire l'empreinte avant de la transmettre.</summary>
    public string Avertissement => TexteAvertissement;

    /// <summary>Résultat de la dernière action (copiée, enregistrée) ; null tant qu'aucune action n'a réussi.</summary>
    public string? Statut => _statut;

    /// <summary>Copie l'empreinte dans le presse-papiers. Vrai si elle a été copiée ; un échec est signalé par un message d'erreur.</summary>
    public bool Copier() => Terminer(_copier(Texte), StatutCopie);

    /// <summary>Choisit un fichier <c>.txt</c> puis y écrit l'empreinte. Vrai si elle a été enregistrée ; annulation ou échec : rien n'est écrit.</summary>
    public bool Enregistrer() => Terminer(_enregistrer(Texte), StatutEnregistrement);

    private bool Terminer(bool reussi, string statut)
    {
        if (reussi)
        {
            _statut = statut;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Statut)));
        }

        return reussi;
    }
}
