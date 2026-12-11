using System;
using System.ComponentModel;

namespace ImpotSource.Presentation.Import.Relecture;

/// <summary>
/// Case « Créer le terrain » / « Créer la construction » de la relecture (J53, étape 2a ; D60 point 5) : le logement visé n'a pas cette immobilisation ; l'utilisateur choisit de la créer
/// (jamais cochée par défaut, retirée à chaque changement de logement) pour que la valeur lue s'applique en un seul import. Rien n'est créé avant « Appliquer » : la création est faite par le module
/// (<see cref="ICibleImport.AvantEcriture"/>), avec la fabrique de l'onglet Logements. Aucune règle fiscale ici : le module dit si la case est proposée et pourquoi.
/// </summary>
public sealed class CreationImport : INotifyPropertyChanged
{
    public const string CodeTerrain = "terrain";

    public const string CodeConstruction = "construction";

    private readonly string _phraseACompleter;
    private readonly Func<bool> _ligneRetenue;
    private bool _visible;
    private bool _proposee;
    private bool _cochee;
    private string _motif = string.Empty;

    /// <param name="ligneRetenue">Vrai si la ligne de valeur de l'immobilisation (420 ou 430) est retenue à l'écran : la case cochée sans ligne retenue ne crée rien.</param>
    internal CreationImport(string code, string libelle, string phraseACompleter, Func<bool> ligneRetenue)
    {
        Code = code;
        Libelle = libelle;
        _phraseACompleter = phraseACompleter;
        _ligneRetenue = ligneRetenue;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Levé quand l'utilisateur coche ou décoche la case (les lignes se réévaluent).</summary>
    internal event Action? Change;

    /// <summary>« terrain » ou « construction ».</summary>
    public string Code { get; }

    /// <summary>Texte de la case (« Créer le terrain ») ; aussi son nom accessible.</summary>
    public string Libelle { get; }

    /// <summary>Vrai si la case est montrée : logement prêt (choisi et confirmé) qui n'a pas cette immobilisation.</summary>
    public bool Visible => _visible;

    /// <summary>Vrai si la case est cochable ; faux : elle est remplacée par <see cref="Motif"/>.</summary>
    public bool Proposee => _proposee;

    /// <summary>Raison pour laquelle la création n'est pas proposée ; vide si elle l'est.</summary>
    public string Motif => _motif;

    public bool AMotif => _visible && _motif.Length > 0;

    /// <summary>Case cochée par l'utilisateur ; ne peut pas l'être si la création n'est pas proposée.</summary>
    public bool Cochee
    {
        get => _cochee;
        set
        {
            var v = value && _proposee;
            if (v == _cochee)
            {
                return;
            }

            _cochee = v;
            Notifier(nameof(Cochee));
            Notifier(nameof(PhraseACompleter));
            Notifier(nameof(APhrase));
            Change?.Invoke();
        }
    }

    /// <summary>Vrai si l'immobilisation sera créée à « Appliquer » : case cochée ET ligne de valeur retenue.</summary>
    public bool SeraCreee => _cochee && _ligneRetenue();

    /// <summary>Ce que la liasse ne donne pas et que l'utilisateur saisira dans l'onglet Logements ; vide tant que l'immobilisation ne sera pas créée.</summary>
    public string PhraseACompleter => SeraCreee ? _phraseACompleter : string.Empty;

    public bool APhrase => SeraCreee;

    /// <summary>Signale un changement d'état de la ligne de valeur (retenue ou non) : la phrase à compléter se réévalue.</summary>
    internal void Reevaluer()
    {
        Notifier(nameof(PhraseACompleter));
        Notifier(nameof(APhrase));
    }

    /// <summary>
    /// Met la case à jour après un changement du choix du logement ; elle est décochée dès qu'elle n'est plus proposée (autre logement ou confirmation retirée : la confirmation tombe à chaque changement de logement) ;
    /// ne lève pas <see cref="Change"/>.
    /// </summary>
    internal void Definir(bool visible, bool proposee, string motif)
    {
        _visible = visible;
        _proposee = visible && proposee;
        _motif = visible && !proposee ? motif : string.Empty;
        if (!_proposee)
        {
            _cochee = false;
        }

        foreach (var nom in new[] { nameof(Visible), nameof(Proposee), nameof(Motif), nameof(AMotif), nameof(Cochee), nameof(PhraseACompleter), nameof(APhrase) })
        {
            Notifier(nom);
        }
    }

    private void Notifier(string nom) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));
}
