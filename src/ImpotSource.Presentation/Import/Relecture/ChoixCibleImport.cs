using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace ImpotSource.Presentation.Import.Relecture;

/// <summary>Sous-cible proposée à l'utilisateur (un logement) : libellé affiché et clé opaque que le module reconnaît.</summary>
public sealed record OptionCible(string Libelle, object Cle);

/// <summary>
/// Option « créer la sous-cible » (J40, D59) : le module n'a aucun logement, l'utilisateur en nomme un nouveau ; rien n'est créé avant « Appliquer ». <see cref="Option"/> est l'une des options du choix ; les phrases sont celles du module.
/// <paramref name="VerifierNom"/> renvoie le message de la saisie si le nom serait refusé (null sinon).
/// </summary>
internal sealed record NouvelleCibleImport(OptionCible Option, string LibelleNom, string PhraseNomAttendu, string PhraseAucuneLigne, Func<string, string?> VerifierNom);

/// <summary>
/// Choix de la sous-cible d'un import et confirmation préalable (J37, D56) : la liasse 2033 est établie par entreprise et agrège tous les logements, alors que le module travaille par logement. L'utilisateur choisit
/// le logement visé (présélection fournie par le module) puis coche « Cette liasse ne concerne que ce logement » (non cochée par défaut, retirée à chaque changement de logement). Tant que le choix n'est pas
/// <see cref="Pret"/>, aucune ligne n'est cochable. Rien n'est jamais réparti entre plusieurs cibles. Aucune règle fiscale ici.
/// </summary>
public sealed class ChoixCibleImport : INotifyPropertyChanged
{
    private OptionCible? _selection;
    private bool _confirme;
    private string _nomNouveau = string.Empty;

    internal ChoixCibleImport(string titre, string libelleConfirmation, string messageAucun, string motifChoixAttendu, IReadOnlyList<OptionCible> options, OptionCible? preselection, string? phraseAucuneOption = null, NouvelleCibleImport? nouvelle = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        Titre = titre;
        LibelleConfirmation = libelleConfirmation;
        MessageAucun = messageAucun;
        MotifChoixAttendu = motifChoixAttendu;
        PhraseAucuneOption = phraseAucuneOption ?? messageAucun;
        Options = options;
        Nouvelle = nouvelle;
        _selection = preselection is not null && options.Contains(preselection) ? preselection : null;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Levé après tout changement de la sélection ou de la confirmation (les lignes se réévaluent).</summary>
    internal event Action? Change;

    /// <summary>« Logement concerné par la liasse ».</summary>
    public string Titre { get; }

    /// <summary>Texte de la case de confirmation.</summary>
    public string LibelleConfirmation { get; }

    /// <summary>Message affiché, et motif des lignes, quand la liste est vide.</summary>
    internal string MessageAucun { get; }

    internal string MotifChoixAttendu { get; }

    /// <summary>Phrase du bas de la relecture quand la liste est vide (J37b) : ce que l'utilisateur doit créer ; propre au module.</summary>
    internal string PhraseAucuneOption { get; }

    public IReadOnlyList<OptionCible> Options { get; }

    /// <summary>Option « créer » du module (J40) ; null si le module n'en propose pas.</summary>
    internal NouvelleCibleImport? Nouvelle { get; }

    /// <summary>Vrai si l'option « créer » (Nouveau logement) est la sélection : la zone du nom est alors visible.</summary>
    public bool NouveauChoisi => _selection is not null && Nouvelle is { } n && ReferenceEquals(n.Option, _selection);

    /// <summary>Étiquette de la zone du nom (« Nom du nouveau logement ») ; vide sans option « créer ».</summary>
    public string LibelleNom => Nouvelle?.LibelleNom ?? string.Empty;

    /// <summary>Nom du nouveau logement, saisi par l'utilisateur (jamais tiré du document) ; changer le nom ne retire pas la confirmation.</summary>
    public string NomNouveau
    {
        get => _nomNouveau;
        set
        {
            var v = value ?? string.Empty;
            if (string.Equals(v, _nomNouveau, StringComparison.Ordinal))
            {
                return;
            }

            _nomNouveau = v;
            Notifier(nameof(NomNouveau));
            Notifier(nameof(Pret));
            Change?.Invoke();
        }
    }

    /// <summary>Nom du nouveau logement sans espaces de bord.</summary>
    internal string NomNouveauNettoye => _nomNouveau.Trim();

    /// <summary>Pourquoi le nom du nouveau logement n'est pas acceptable (absent, ou refusé par la saisie) ; null s'il est acceptable ou si l'option « créer » n'est pas choisie.</summary>
    internal string? PhraseNom
    {
        get
        {
            if (!NouveauChoisi || Nouvelle is not { } n)
            {
                return null;
            }

            var nom = NomNouveauNettoye;
            return nom.Length == 0 ? n.PhraseNomAttendu : n.VerifierNom(nom);
        }
    }

    public bool AucuneOption => Options.Count == 0;

    /// <summary>Message sous le choix : celui d'une liste vide, vide sinon.</summary>
    public string Message => AucuneOption ? MessageAucun : string.Empty;

    public OptionCible? Selection
    {
        get => _selection;
        set
        {
            if (value is not null && !Options.Contains(value))
            {
                return;
            }

            if (ReferenceEquals(value, _selection))
            {
                return;
            }

            _selection = value;
            Notifier(nameof(Selection));
            Notifier(nameof(NouveauChoisi));
            // La confirmation porte sur un logement précis : un autre logement demande une nouvelle confirmation.
            if (_confirme)
            {
                _confirme = false;
                Notifier(nameof(Confirme));
            }

            Notifier(nameof(Pret));
            Change?.Invoke();
        }
    }

    /// <summary>Case « Cette liasse ne concerne que ce logement » ; non cochable sans logement choisi.</summary>
    public bool Confirme
    {
        get => _confirme;
        set
        {
            var v = value && _selection is not null;
            if (v == _confirme)
            {
                return;
            }

            _confirme = v;
            Notifier(nameof(Confirme));
            Notifier(nameof(Pret));
            Change?.Invoke();
        }
    }

    /// <summary>Vrai si un logement est choisi, la confirmation cochée et, pour un nouveau logement, son nom acceptable.</summary>
    public bool Pret => _selection is not null && _confirme && PhraseNom is null;

    /// <summary>Motif des lignes tant que le choix n'est pas prêt ; null une fois prêt.</summary>
    internal string? MotifNonPret => Pret ? null : AucuneOption ? MessageAucun : PhraseNom ?? MotifChoixAttendu;

    private void Notifier(string nom) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));
}
