using System;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using ImpotSource.Presentation.Import.Lecture;

namespace ImpotSource.Presentation.Import.Relecture;

/// <summary>
/// Ligne de l'écran de relecture : un poste du document, la valeur trouvée (<b>modifiable</b>, texte), sa source, sa confiance et la case « retenir » (J36, D53). La valeur saisie est lue par
/// <see cref="LectureMontant"/> (mêmes formats que le document) puis validée par le champ visé, comme dans la saisie : aucun arrondi, aucune correction (« 12,5 » ou « -5 » sont refusés par un champ en euros
/// entiers positifs). Un poste non trouvé ou ambigu n'a jamais de valeur pré-remplie : ses candidats sont montrés et la ligne n'est cochable qu'une fois une valeur valide saisie. J53 : une valeur dont
/// <see cref="ValeurLue.MotifNonProposee"/> est non nul (contrôle de cohérence en échec ou non évaluable) est montrée avec sa raison mais <b>n'est jamais cochée par défaut</b> ; l'utilisateur peut la cocher après vérification.
/// </summary>
public sealed class LigneRelecture : INotifyPropertyChanged
{
    internal const string MessageValeurIllisible = "Valeur illisible : saisir un nombre, par exemple 12 345 ou 12345.";
    internal const string MessageChampInconnu = "Champ cible inconnu de ce module.";
    internal const string MessageControleSeul = "Poste de contrôle seul : non applicable.";

    private readonly ValeurLue _lue;
    private readonly Func<IChampImport?> _resolveur;
    private readonly Action _surChangement;
    private IChampImport? _champ;
    private string _valeur;
    private string? _texteAEcrire;
    private string? _erreur;
    private bool _retenir;

    internal LigneRelecture(ValeurLue lue, string libellePoste, IChampImport? champ, Action surChangement)
        : this(lue, libellePoste, () => champ, surChangement)
    {
    }

    /// <param name="resolveur">Résolution du champ visé, rejouée par <see cref="Actualiser"/> quand le choix de la cible change (J37, D56 : le logement).</param>
    internal LigneRelecture(ValeurLue lue, string libellePoste, Func<IChampImport?> resolveur, Action surChangement)
    {
        _lue = lue;
        _resolveur = resolveur;
        _champ = resolveur();
        _surChangement = surChangement;
        Poste = libellePoste;
        _valeur = lue.TexteProposee ?? (lue.Valeur is { } v ? TexteNombre(v) : string.Empty);
        Evaluer();
        _retenir = CocheeParDefaut();
        AncienneValeur = Ancienne();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string PosteId => _lue.PosteId;

    /// <summary>Le poste en mots simples (libellé du descripteur).</summary>
    public string Poste { get; }

    /// <summary>Code du champ visé.</summary>
    public string Code => _lue.ChampCible ?? string.Empty;

    /// <summary>Libellé du champ dans la vue experte ; le code si le module n'a pas ce champ.</summary>
    public string Champ => _champ?.Libelle ?? _lue.ChampCible ?? MessageControleSeul;

    /// <summary>Valeur trouvée, modifiable ; vide pour un poste non trouvé ou ambigu.</summary>
    public string Valeur
    {
        get => _valeur;
        set
        {
            var v = value ?? string.Empty;
            if (string.Equals(_valeur, v, StringComparison.Ordinal))
            {
                return;
            }

            _valeur = v;
            var pouvait = PeutRetenir;
            Evaluer();
            Notifier(nameof(Valeur));
            Notifier(nameof(Erreur));
            if (pouvait != PeutRetenir)
            {
                Notifier(nameof(PeutRetenir));
            }

            if (_retenir && !PeutRetenir)
            {
                _retenir = false;
                Notifier(nameof(Retenir));
            }

            _surChangement();
        }
    }

    /// <summary>Repère du document tel que lu (40 caractères au plus) ; vide si le poste n'a pas été repéré.</summary>
    public string LibelleSource => _lue.LibelleSource;

    /// <summary>Page du repère ; « — » si le poste n'a pas été repéré.</summary>
    public string PageAffichee => _lue.Page > 0 ? _lue.Page.ToString(CultureInfo.InvariantCulture) : "—";

    /// <summary>Niveau du moteur de lecture ; un module peut seulement le rétrograder de « lu » à « à vérifier » (J37, D56).</summary>
    public NiveauConfiance Confiance => _lue.Confiance == NiveauConfiance.Lu && _champ?.MotifAVerifier is not null ? NiveauConfiance.AVerifier : _lue.Confiance;

    /// <summary>« lu », « à vérifier », « ambigu » (candidats montrés) ou « non trouvé ».</summary>
    public string ConfianceAffichee => Confiance switch
    {
        NiveauConfiance.Lu => "lu",
        NiveauConfiance.AVerifier => "à vérifier",
        _ => _lue.Candidats.Count > 0 ? "ambigu" : "non trouvé",
    };

    /// <summary>Raison du niveau de confiance ou de l'absence de valeur ; vide pour un « lu » ; complétée par la réserve du module visé.</summary>
    public string Motif
    {
        get
        {
            var lecture = _lue.Motif ?? string.Empty;
            return _champ?.MotifAVerifier is not { } reserve ? lecture : lecture.Length == 0 ? reserve : lecture + " " + reserve;
        }
    }

    /// <summary>Vrai pour un poste de contrôle seul (aucun champ cible dans le descripteur).</summary>
    public bool EstControleSeul => _lue.ChampCible is null;

    /// <summary>« Candidats : 42000 ; 43000 » pour un poste ambigu (aucun n'est retenu) ; vide sinon.</summary>
    public string CandidatsAffiches => _lue.Candidats.Count == 0 ? string.Empty : "Candidats : " + string.Join(" ; ", _lue.Candidats.Select(TexteNombre));

    /// <summary>Valeur actuelle du champ visé si elle n'est pas vide ; vide sinon.</summary>
    public string AncienneValeur { get; private set; }

    /// <summary>Case « retenir » : seules les lignes retenues sont écrites. Ne peut être cochée que si <see cref="PeutRetenir"/>.</summary>
    public bool Retenir
    {
        get => _retenir;
        set
        {
            var v = value && PeutRetenir;
            if (v == _retenir)
            {
                return;
            }

            _retenir = v;
            Notifier(nameof(Retenir));
            _surChangement();
        }
    }

    /// <summary>Vrai si la valeur saisie est lisible et acceptée par le champ visé.</summary>
    public bool PeutRetenir => _texteAEcrire is not null;

    /// <summary>Message d'erreur de la valeur saisie ; null si vide ou acceptée.</summary>
    public string? Erreur => _erreur;

    /// <summary>Texte à écrire dans le champ (euros entiers, sans séparateur) ; null si la ligne n'est pas retenable.</summary>
    internal string? TexteAEcrire => _texteAEcrire;

    internal IChampImport? ChampImport => _champ;

    /// <summary>Motif d'indisponibilité du champ visé (aucune cible, plusieurs cibles, choix non prêt) ; null si le champ est applicable ou si la ligne est un contrôle seul.</summary>
    internal string? MotifIndisponible => _champ?.Indisponible;

    /// <summary>
    /// Réévalue la ligne après un changement du choix de la cible (J37, D56) : champ résolu de nouveau, valeur revalidée, niveau et remarque ; une ligne devenue cochable est cochée comme à l'ouverture
    /// (lu ou à vérifier), une ligne qui reste cochable garde l'état choisi par l'utilisateur, une ligne devenue non cochable est décochée.
    /// </summary>
    internal void Actualiser()
    {
        var pouvait = PeutRetenir;
        var retenait = _retenir;
        _champ = _resolveur();
        Evaluer();
        AncienneValeur = Ancienne();
        _retenir = PeutRetenir && (pouvait ? retenait : CocheeParDefaut());
        foreach (var nom in new[] { nameof(Champ), nameof(Erreur), nameof(PeutRetenir), nameof(Retenir), nameof(Confiance), nameof(ConfianceAffichee), nameof(Motif), nameof(AncienneValeur) })
        {
            Notifier(nom);
        }

        _surChangement();
    }

    /// <summary>État de la case à l'ouverture d'une ligne cochable : cochée si lu ou à vérifier, sauf valeur non proposée par le moteur de lecture (J53) ou champ qui n'est jamais coché d'office (<see cref="IChampImport.NonCocheeParDefaut"/>).</summary>
    private bool CocheeParDefaut() => PeutRetenir && Confiance is NiveauConfiance.Lu or NiveauConfiance.AVerifier && _lue.MotifNonProposee is null && _champ?.NonCocheeParDefaut != true;

    private string Ancienne() => _champ is { EstVide: false } champ ? ValidationSaisie.Normaliser(champ.Texte) : string.Empty;

    /// <summary>Texte d'un nombre sans arrondi : entier sans décimales, sinon virgule décimale (« 42000,50 »).</summary>
    internal static string TexteNombre(decimal valeur) =>
        valeur == decimal.Truncate(valeur)
            ? decimal.Truncate(valeur).ToString("0", CultureInfo.InvariantCulture)
            : valeur.ToString(CultureInfo.InvariantCulture).Replace('.', ',');

    private void Evaluer()
    {
        _texteAEcrire = null;
        _erreur = null;
        if (_champ is null)
        {
            _erreur = _lue.ChampCible is null ? MessageControleSeul : MessageChampInconnu;
            return;
        }

        if (_champ.Indisponible is { } motif)
        {
            _erreur = motif;
            return;
        }

        if (_valeur.Trim().Length == 0)
        {
            return;
        }

        if (_lue.TexteProposee is not null)
        {
            // J54 : valeur textuelle (la lettre de la situation de famille) : jamais lue comme un nombre, validée par le champ visé.
            var proposee = _valeur.Trim().ToUpperInvariant();
            _erreur = _champ.Verifier(proposee);
            _texteAEcrire = _erreur is null ? proposee : null;
            return;
        }

        if (!LectureMontant.TryLire(_valeur, out var lue))
        {
            _erreur = MessageValeurIllisible;
            return;
        }

        var texte = TexteNombre(lue);
        _erreur = _champ.Verifier(texte);
        _texteAEcrire = _erreur is null ? texte : null;
    }

    private void Notifier(string nom) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));
}
