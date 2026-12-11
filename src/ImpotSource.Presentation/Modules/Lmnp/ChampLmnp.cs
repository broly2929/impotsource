using System;
using System.ComponentModel;
using System.Globalization;
using System.Linq;

namespace ImpotSource.Presentation.Modules.Lmnp;

/// <summary>Nature de la valeur d'un champ texte du module « Location meublée ».</summary>
public enum TypeChampLmnp
{
    /// <summary>Texte libre (libellé).</summary>
    Texte,

    /// <summary>Montant en euros, virgule décimale (fr-FR explicite), au plus deux décimales, positif ou nul.</summary>
    Montant,

    /// <summary>Entier positif (durée, année).</summary>
    Entier,

    /// <summary>Date JJ/MM/AAAA.</summary>
    Date,
}

/// <summary>
/// Champ texte du module « Location meublée » (J19) : le texte saisi est la source de vérité (enregistré tel quel dans le fichier), validé à chaque modification ; la valeur typée
/// (<see cref="Montant"/>, <see cref="Entier"/>, <see cref="Date"/>) n'existe que si le texte est valide. Un texte vide est une valeur absente, refusée seulement si le champ est obligatoire.
/// Montants : culture fr-FR construite explicitement (virgule décimale, espaces de milliers admis), jamais la culture courante.
/// </summary>
public sealed class ChampLmnp : INotifyPropertyChanged
{
    /// <summary>Montant maximal admis en saisie (garde-fou d'ergonomie, sans portée fiscale).</summary>
    public const decimal MontantMaximal = 999_999_999m;

    /// <summary>Longueur maximale d'un texte libre.</summary>
    public const int LongueurMaximale = 200;

    private static readonly NumberFormatInfo Francais = new() { NumberDecimalSeparator = ",", NumberGroupSeparator = " ", NegativeSign = "-" };

    private static readonly string[] FormatsDate = ["dd/MM/yyyy", "d/M/yyyy"];

    private readonly int _minimum;
    private readonly int _maximum;
    private string _texte = string.Empty;
    private string? _erreur;
    private decimal? _montant;
    private int? _entier;
    private DateOnly? _date;

    private bool _obligatoire;
    private readonly bool _sansMention;
    private string? _libelleAVerifier;
    private readonly string _messageObligatoire;

    /// <param name="messageObligatoire">Message d'un champ obligatoire laissé vide (J55, D74 partie 2) : « Champ obligatoire. » par défaut ; propre au champ quand la saisie ne se devine pas (date de mise en service).</param>
    internal ChampLmnp(string libelle, TypeChampLmnp type, string aide, bool obligatoire = false, int minimum = 0, int maximum = 9999, bool sansMention = false, string? messageObligatoire = null)
    {
        _messageObligatoire = messageObligatoire ?? "Champ obligatoire.";
        _sansMention = sansMention;
        ArgumentException.ThrowIfNullOrWhiteSpace(aide);
        Libelle = libelle;
        Aide = aide;
        Type = type;
        _obligatoire = obligatoire;
        _minimum = minimum;
        _maximum = maximum;
        Valider();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Levé après chaque changement de texte (le module recalcule, puis signale la modification).</summary>
    internal event Action? Modifie;

    /// <summary>
    /// Levé après la validation du texte, avant <see cref="Modifie"/>, y compris au chargement d'un fichier (<see cref="Definir(string)"/>) : permet de revalider les champs qui dépendent de celui-ci
    /// avant le recalcul du module (J23b, V130 : la date de cession du bien et la mise en service de ses immobilisations).
    /// </summary>
    internal event Action? Valide;

    /// <summary>
    /// Contrôle supplémentaire d'un champ date, appliqué à une date syntaxiquement valide : message d'erreur en français, ou null si la date est acceptée (J23b, V130).
    /// Réévalué à chaque validation ; <see cref="Revalider"/> le rejoue quand la donnée dont il dépend change.
    /// </summary>
    internal Func<DateOnly, string?>? Controle { get; set; }

    public string Libelle { get; }

    public TypeChampLmnp Type { get; }

    /// <summary>Aide du champ (J23c, D45) : à quoi il sert, obligatoire ou facultatif, effet s'il est vide, où trouver le chiffre. Texte de <see cref="AideChampsLmnp"/>, jamais vide.</summary>
    public string Aide { get; }

    /// <summary>Nom accessible du bouton d'aide du champ (« Aide : libellé »).</summary>
    public string NomAide => "Aide : " + Libelle;

    /// <summary>Libellé affiché (J23c, D45) : le libellé, suivi de « (facultatif) » si le champ peut rester vide. Le libellé et les contextes d'erreur ne changent pas.
    /// Exception (J34, <c>sansMention</c>) : un libellé qui se suffit à lui-même (« Loyers de l'année ») est affiché tel quel ; « vide = 0 » est dit par l'aide du champ.</summary>
    public string LibelleAffiche => _obligatoire || _sansMention ? Libelle : Libelle + " (facultatif)";

    /// <summary>Vrai si le champ ne peut pas rester vide (ajustable : durée d'un terrain, par exemple) ; le changer notifie aussi <see cref="LibelleAffiche"/>.</summary>
    public bool Obligatoire
    {
        get => _obligatoire;
        internal set
        {
            if (_obligatoire != value)
            {
                _obligatoire = value;
                Notifier(nameof(Obligatoire));
                Notifier(nameof(LibelleAffiche));
            }
        }
    }

    /// <summary>Texte saisi (lié en TwoWay) ; le changer revalide le champ.</summary>
    public string Texte
    {
        get => _texte;
        set
        {
            value ??= string.Empty;
            if (string.Equals(value, _texte, StringComparison.Ordinal))
            {
                return;
            }

            _texte = value;
            DefinirAVerifier(null);
            Valider();
            Notifier(nameof(Texte));
            Valide?.Invoke();
            Modifie?.Invoke();
        }
    }

    /// <summary>Message d'erreur en français ; null si le texte est accepté.</summary>
    public string? Erreur => _erreur;

    public bool HasErreur => _erreur is not null;

    public bool EstVide => ValidationSaisie.Normaliser(_texte).Length == 0;

    /// <summary>Valeur d'un champ <see cref="TypeChampLmnp.Montant"/> valide et non vide.</summary>
    public decimal? Montant => _montant;

    public int? Entier => _entier;

    public DateOnly? Date => _date;

    /// <summary>Remplace le texte sans signaler de modification (chargement d'un fichier).</summary>
    internal void Definir(string texte)
    {
        _texte = texte ?? string.Empty;
        DefinirAVerifier(null);
        Valider();
        Notifier(nameof(Texte));
        Valide?.Invoke();
    }

    /// <summary>Vrai si la valeur vient d'un import de document et n'a pas encore été modifiée (J37, D56) ; jamais enregistré dans le fichier.</summary>
    public bool AVerifier => _libelleAVerifier is not null;

    /// <summary>« importé, à vérifier » tant que <see cref="AVerifier"/> est vrai ; vide sinon.</summary>
    public string LibelleAVerifier => _libelleAVerifier ?? string.Empty;

    /// <summary>Pose (libellé non nul) ou lève (null) la marque d'un import ; notifiée, sans revalidation ni effet sur le texte ni signal de modification, jamais enregistrée. Levée d'elle-même à la première modification du texte.</summary>
    internal void DefinirAVerifier(string? libelle)
    {
        if (string.Equals(_libelleAVerifier, libelle, StringComparison.Ordinal))
        {
            return;
        }

        var etait = AVerifier;
        _libelleAVerifier = libelle;
        if (etait != AVerifier)
        {
            Notifier(nameof(AVerifier));
        }

        Notifier(nameof(LibelleAVerifier));
    }

    /// <summary>Message d'erreur que la saisie de ce texte donnerait (mêmes règles, champ essayé sur une copie) ; null si le texte serait accepté. N'écrit rien dans ce champ.</summary>
    internal string? Verifier(string texte)
    {
        var essai = new ChampLmnp(Libelle, Type, Aide, _obligatoire, _minimum, _maximum, messageObligatoire: _messageObligatoire);
        essai.Definir(texte);
        return essai.Erreur;
    }

    /// <summary>Revalide après un changement d'obligation.</summary>
    internal void Revalider()
    {
        Valider();
        Notifier(nameof(Erreur));
    }

    private void Valider()
    {
        var avant = _erreur;
        _erreur = null;
        _montant = null;
        _entier = null;
        _date = null;
        var t = ValidationSaisie.Normaliser(_texte);
        if (Type == TypeChampLmnp.Texte)
        {
            t = _texte.Trim();
        }

        if (t.Length == 0)
        {
            _erreur = Obligatoire ? _messageObligatoire : null;
        }
        else
        {
            _erreur = Type switch
            {
                TypeChampLmnp.Texte => ValiderTexte(t),
                TypeChampLmnp.Montant => ValiderMontant(t),
                TypeChampLmnp.Entier => ValiderEntier(t),
                _ => ValiderDate(t),
            };
        }

        if (!string.Equals(avant, _erreur, StringComparison.Ordinal))
        {
            Notifier(nameof(Erreur));
            Notifier(nameof(HasErreur));
        }
    }

    private string? ValiderTexte(string t)
    {
        for (var i = 0; i < t.Length; i++)
        {
            if (char.IsHighSurrogate(t[i]) && i + 1 < t.Length && char.IsLowSurrogate(t[i + 1]))
            {
                i++;
            }
            else if (char.IsSurrogate(t[i]))
            {
                return "Caractère non enregistrable (substitut Unicode isolé).";
            }
            else if (char.IsControl(t[i]))
            {
                return "Caractère de contrôle non admis.";
            }
        }

        return t.Length > LongueurMaximale ? "Texte trop long (" + LongueurMaximale.ToString(CultureInfo.InvariantCulture) + " caractères au plus)." : null;
    }

    private string? ValiderMontant(string t)
    {
        if (t[0] is '-' or '+' or '−')
        {
            return "Le signe n'est pas admis : saisir un montant positif ou nul.";
        }

        if (t.Contains('.', StringComparison.Ordinal))
        {
            return "Séparateur décimal : la virgule (exemple : 1 234,56).";
        }

        if (t.Any(c => !char.IsAsciiDigit(c) && c != ','))
        {
            return "Caractères non admis : saisir des chiffres, avec une virgule décimale éventuelle.";
        }

        var virgule = t.IndexOf(',', StringComparison.Ordinal);
        if (virgule >= 0 && (virgule == 0 || t.IndexOf(',', virgule + 1) >= 0 || t.Length - virgule - 1 is 0 or > 2))
        {
            return "Montant en euros avec au plus deux décimales (exemple : 1 234,56).";
        }

        if (!decimal.TryParse(t, NumberStyles.AllowDecimalPoint, Francais, out var valeur) || valeur > MontantMaximal)
        {
            return "La valeur dépasse le maximum admis (" + Formats.Euros(MontantMaximal) + ").";
        }

        _montant = valeur;
        return null;
    }

    private string? ValiderEntier(string t)
    {
        if (t.Any(c => !char.IsAsciiDigit(c)))
        {
            return "Saisir un nombre entier positif (chiffres de 0 à 9 uniquement).";
        }

        if (!int.TryParse(t, NumberStyles.None, CultureInfo.InvariantCulture, out var valeur) || valeur < _minimum || valeur > _maximum)
        {
            return string.Create(CultureInfo.InvariantCulture, $"La valeur doit être comprise entre {_minimum} et {_maximum}.");
        }

        _entier = valeur;
        return null;
    }

    private string? ValiderDate(string t)
    {
        if (!DateOnly.TryParseExact(t, FormatsDate, CultureInfo.InvariantCulture, DateTimeStyles.None, out var valeur) || valeur.Year < 1900)
        {
            return "Date au format JJ/MM/AAAA (exemple : 31/12/2025), à partir de 1900.";
        }

        if (Controle?.Invoke(valeur) is { } refus)
        {
            return refus;
        }

        _date = valeur;
        return null;
    }

    private void Notifier(string nom) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));
}
