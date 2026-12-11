using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;

namespace ImpotSource.Presentation.Modules.TaxeFonciere;

/// <summary>Nature de la valeur d'un champ texte du module « Taxe foncière ».</summary>
public enum TypeChampTaxeFonciere
{
    /// <summary>Montant en euros entiers, positif ou nul (base, cotisation, frais, total, part incitative).</summary>
    Euros,

    /// <summary>Taux en pourcentage tel que sur l'avis (virgule décimale, au plus quatre décimales, de 0 à 100).</summary>
    Taux,

    /// <summary>Montant en euros, au plus deux décimales, positif ou nul (valeur locative cadastrale saisie pour la base proposée).</summary>
    Montant,

    /// <summary>Date de naissance au format jj/mm/aaaa (J27, D49) ; la valeur typée est <see cref="ChampTaxeFonciere.Date"/>.</summary>
    Date,

    /// <summary>Année à quatre chiffres (dernière année d'exonération du maintien, J27).</summary>
    Annee,

    /// <summary>Nombre de parts : virgule décimale, au plus deux décimales, multiple de 0,25, au moins 1 (J27).</summary>
    Parts,

    /// <summary>Quote-part en pourcentage : comme un taux, mais strictement supérieure à 0 et au plus égale à 100 (J27).</summary>
    QuotePart,
}

/// <summary>Élément de saisie qui porte une aide (champ texte ou case) : clé, libellé et texte d'aide, repris par le bouton « ? » et par la fenêtre d'aide du module (J26, D48).</summary>
public interface IChampAvecAide
{
    /// <summary>Clé stable de l'élément dans le module (« commune.base »).</summary>
    string Cle { get; }

    string Libelle { get; }

    /// <summary>Texte d'aide (de <see cref="AideChampsTaxeFonciere"/>), jamais vide.</summary>
    string Aide { get; }

    /// <summary>Nom accessible du bouton « ? » (« Aide : libellé »).</summary>
    string NomAide { get; }
}

/// <summary>
/// Champ texte du module « Taxe foncière » (J26, D48), sur le modèle de <c>ChampLmnp</c> : le texte saisi est la source de vérité (enregistré tel quel), validé à chaque modification ; la valeur typée n'existe que si le
/// texte est valide. Un texte vide est une valeur absente, refusée seulement si le champ est obligatoire <i>et</i> que l'obligation est signalée (le module n'est pas vide : un écran vide n'affiche aucune erreur).
/// Culture fr-FR construite explicitement (virgule décimale, espaces de milliers admis), jamais la culture courante.
/// </summary>
public sealed class ChampTaxeFonciere : INotifyPropertyChanged, IChampAvecAide
{
    /// <summary>Montant maximal admis en saisie (garde-fou d'ergonomie, sans portée fiscale).</summary>
    public const decimal MontantMaximal = 999_999_999m;

    private static readonly NumberFormatInfo Francais = new() { NumberDecimalSeparator = ",", NumberGroupSeparator = " ", NegativeSign = "-" };

    private bool _obligatoire;
    private bool _obligatoireSignale;
    private string _texte = string.Empty;
    private string? _erreur;
    private decimal? _valeur;
    private DateOnly? _date;
    private string? _libelleAVerifier;

    internal ChampTaxeFonciere(string cle, string libelle, TypeChampTaxeFonciere type, string aide, bool obligatoire = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(aide);
        Cle = cle;
        Libelle = libelle;
        Type = type;
        Aide = aide;
        _obligatoire = obligatoire;
        Valider();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Levé après chaque changement de texte par l'utilisateur (le module recalcule, puis signale la modification).</summary>
    internal event Action? Modifie;

    public string Cle { get; }

    public string Libelle { get; }

    public TypeChampTaxeFonciere Type { get; }

    public string Aide { get; }

    public string NomAide => "Aide : " + Libelle;

    /// <summary>Libellé affiché : le libellé, suivi de « (facultatif) » si le champ peut rester vide.</summary>
    public string LibelleAffiche => _obligatoire ? Libelle : Libelle + " (facultatif)";

    /// <summary>Vrai si le champ ne peut pas rester vide (ajustable : base et taux d'une ligne utilisée).</summary>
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
                Valider();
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
            Modifie?.Invoke();
        }
    }

    /// <summary>Message d'erreur en français ; null si le texte est accepté.</summary>
    public string? Erreur => _erreur;

    public bool HasErreur => _erreur is not null;

    public bool EstVide => ValidationSaisie.Normaliser(_texte).Length == 0;

    /// <summary>Valeur du champ valide et non vide (montant, euros ou taux en pourcentage) ; null sinon.</summary>
    public decimal? Valeur => _valeur;

    /// <summary>Date saisie, valide et non vide (champ de type <see cref="TypeChampTaxeFonciere.Date"/>) ; null sinon.</summary>
    public DateOnly? Date => _date;

    /// <summary>Vrai si la valeur vient d'un import de document et n'a pas encore été modifiée (J38, D57) ; jamais enregistré dans le fichier.</summary>
    public bool AVerifier => _libelleAVerifier is not null;

    /// <summary>« importé, à vérifier » tant que <see cref="AVerifier"/> est vrai ; vide sinon.</summary>
    public string LibelleAVerifier => _libelleAVerifier ?? string.Empty;

    /// <summary>Pose (libellé non nul) ou lève (null) la marque d'un import ; notifiée, sans revalidation ni effet sur le texte ni signal de modification, jamais enregistrée. Levée d'elle-même à la première modification du texte et au chargement.</summary>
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
        var essai = new ChampTaxeFonciere(Cle, Libelle, Type, Aide, _obligatoire);
        essai.Definir(texte);
        return essai.Erreur;
    }

    /// <summary>Remplace le texte sans signaler de modification (chargement d'un fichier).</summary>
    internal void Definir(string texte)
    {
        _texte = texte ?? string.Empty;
        DefinirAVerifier(null);
        Valider();
        Notifier(nameof(Texte));
    }

    /// <summary>Signale (ou non) l'obligation d'un champ obligatoire vide : un module vide n'affiche aucune erreur « Champ obligatoire. ».</summary>
    internal void SignalerObligation(bool signale)
    {
        if (_obligatoireSignale != signale)
        {
            _obligatoireSignale = signale;
            Valider();
        }
    }

    private void Valider()
    {
        var avant = _erreur;
        _erreur = null;
        _valeur = null;
        _date = null;
        var t = ValidationSaisie.Normaliser(_texte);
        if (t.Length == 0)
        {
            _erreur = _obligatoire && _obligatoireSignale ? "Champ obligatoire." : null;
        }
        else
        {
            _erreur = Type switch
            {
                TypeChampTaxeFonciere.Euros => ValiderEuros(t),
                TypeChampTaxeFonciere.Taux => ValiderTaux(t),
                TypeChampTaxeFonciere.Date => ValiderDate(t),
                TypeChampTaxeFonciere.Annee => ValiderAnnee(t),
                TypeChampTaxeFonciere.Parts => ValiderParts(t),
                TypeChampTaxeFonciere.QuotePart => ValiderQuotePart(t),
                _ => ValiderMontant(t),
            };
        }

        if (!string.Equals(avant, _erreur, StringComparison.Ordinal))
        {
            Notifier(nameof(Erreur));
            Notifier(nameof(HasErreur));
        }
    }

    private static string? Signe(string t) =>
        t[0] is '-' or '+' or '−' or '–' or '—' ? "Le signe n'est pas admis : saisir un montant positif ou nul." : null;

    private string? ValiderEuros(string t)
    {
        if (Signe(t) is { } signe)
        {
            return signe;
        }

        if (t.Any(c => !char.IsAsciiDigit(c)))
        {
            return t.All(c => char.IsAsciiDigit(c) || c is ',' or '.')
                ? "Les décimales ne sont pas admises : saisir des euros entiers."
                : "Caractères non admis : saisir des chiffres de 0 à 9 uniquement.";
        }

        if (!decimal.TryParse(t, NumberStyles.None, CultureInfo.InvariantCulture, out var valeur) || valeur > MontantMaximal)
        {
            return "La valeur dépasse le maximum admis (" + Formats.Euros(MontantMaximal) + ").";
        }

        _valeur = valeur;
        return null;
    }

    private string? ValiderTaux(string t)
    {
        if (Signe(t) is { } signe)
        {
            return signe.Replace("un montant", "un taux", StringComparison.Ordinal);
        }

        if (t.Contains('.', StringComparison.Ordinal))
        {
            return "Séparateur décimal : la virgule (exemple : 28,34).";
        }

        if (t.Any(c => !char.IsAsciiDigit(c) && c != ','))
        {
            return "Caractères non admis : saisir des chiffres, avec une virgule décimale éventuelle.";
        }

        var virgule = t.IndexOf(',', StringComparison.Ordinal);
        if (virgule >= 0 && (virgule == 0 || t.IndexOf(',', virgule + 1) >= 0 || t.Length - virgule - 1 is 0 or > 4))
        {
            return "Taux en pourcentage avec au plus quatre décimales (exemple : 28,34).";
        }

        if (!decimal.TryParse(t, NumberStyles.AllowDecimalPoint, Francais, out var valeur) || valeur > 100m)
        {
            return "Le taux doit être compris entre 0 et 100 %.";
        }

        _valeur = valeur;
        return null;
    }

    private string? ValiderDate(string t)
    {
        var morceaux = t.Split('/');
        if (morceaux.Length != 3 || morceaux[0].Length is 0 or > 2 || morceaux[1].Length is 0 or > 2 || morceaux[2].Length != 4 || morceaux.Any(m => m.Any(c => !char.IsAsciiDigit(c))))
        {
            return "Date au format jj/mm/aaaa (exemple : 10/05/1949).";
        }

        var jour = int.Parse(morceaux[0], NumberStyles.None, CultureInfo.InvariantCulture);
        var mois = int.Parse(morceaux[1], NumberStyles.None, CultureInfo.InvariantCulture);
        var annee = int.Parse(morceaux[2], NumberStyles.None, CultureInfo.InvariantCulture);
        if (annee < 1900)
        {
            return "Année antérieure à 1900 : vérifier la saisie.";
        }

        if (mois is < 1 or > 12 || jour < 1 || jour > DateTime.DaysInMonth(annee, mois))
        {
            return "Cette date n'existe pas.";
        }

        _date = new DateOnly(annee, mois, jour);
        return null;
    }

    private string? ValiderAnnee(string t)
    {
        if (t.Length != 4 || t.Any(c => !char.IsAsciiDigit(c)))
        {
            return "Année à quatre chiffres (exemple : 2023).";
        }

        _valeur = int.Parse(t, NumberStyles.None, CultureInfo.InvariantCulture);
        return null;
    }

    private string? ValiderParts(string t)
    {
        const string format = "Nombre de parts : multiple de 0,25, au moins 1 (exemple : 2,5).";
        if (Signe(t) is { } signe)
        {
            return signe.Replace("un montant positif ou nul", "un nombre de parts", StringComparison.Ordinal);
        }

        if (t.Contains('.', StringComparison.Ordinal))
        {
            return "Séparateur décimal : la virgule (exemple : 2,5).";
        }

        var virgule = t.IndexOf(',', StringComparison.Ordinal);
        if (t.Any(c => !char.IsAsciiDigit(c) && c != ',') || (virgule >= 0 && (virgule == 0 || t.IndexOf(',', virgule + 1) >= 0 || t.Length - virgule - 1 is 0 or > 2)))
        {
            return format;
        }

        if (!decimal.TryParse(t, NumberStyles.AllowDecimalPoint, Francais, out var valeur) || valeur < 1m || valeur > 99m || valeur * 4m != decimal.Truncate(valeur * 4m))
        {
            return format;
        }

        _valeur = valeur;
        return null;
    }

    private string? ValiderQuotePart(string t)
    {
        var erreur = ValiderTaux(t);
        if (erreur is null && _valeur <= 0m)
        {
            _valeur = null;
            return "La quote-part doit être supérieure à 0 et au plus égale à 100 %.";
        }

        return erreur;
    }

    private string? ValiderMontant(string t)
    {
        if (Signe(t) is { } signe)
        {
            return signe;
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

        _valeur = valeur;
        return null;
    }

    private void Notifier(string nom) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));
}

/// <summary>Case à cocher du module « Taxe foncière » (« cinq premières années de la part incitative ») : valeur, aide et signal de modification.</summary>
public sealed class CaseTaxeFonciere : INotifyPropertyChanged, IChampAvecAide
{
    private bool _coche;

    internal CaseTaxeFonciere(string cle, string libelle, string aide, bool facultatif = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(aide);
        Cle = cle;
        Libelle = libelle;
        Aide = aide;
        LibelleAffiche = facultatif ? libelle + " (facultatif)" : libelle;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    internal event Action? Modifie;

    public string Cle { get; }

    public string Libelle { get; }

    public string Aide { get; }

    public string NomAide => "Aide : " + Libelle;

    /// <summary>Libellé affiché : le libellé, suivi de « (facultatif) » pour une case facultative (J27).</summary>
    public string LibelleAffiche { get; }

    /// <summary>Case cochée (liée en TwoWay) ; la changer signale une modification.</summary>
    public bool Coche
    {
        get => _coche;
        set
        {
            if (_coche != value)
            {
                _coche = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Coche)));
                Modifie?.Invoke();
            }
        }
    }

    /// <summary>Remplace l'état sans signaler de modification (chargement d'un fichier).</summary>
    internal void Definir(bool coche)
    {
        if (_coche != coche)
        {
            _coche = coche;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Coche)));
        }
    }
}

/// <summary>Choix d'une liste du module « Taxe foncière » : clé enregistrée dans le fichier (vide : aucun choix) et libellé affiché.</summary>
public sealed record OptionTaxeFonciere(string Cle, string Libelle);

/// <summary>
/// Liste à choix unique de « Ma situation » (J27, D49) : occupation du logement, dispositif d'origine du maintien. La valeur est la clé du choix (texte vide : aucun choix) ; une clé inconnue est refusée. Facultative,
/// avec aide, nom accessible et signal de modification, comme <see cref="ChampTaxeFonciere"/>.
/// </summary>
public sealed class ListeTaxeFonciere : INotifyPropertyChanged, IChampAvecAide
{
    private string _valeur = string.Empty;
    private string? _erreur;

    internal ListeTaxeFonciere(string cle, string libelle, string aide, IReadOnlyList<OptionTaxeFonciere> options)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(aide);
        Cle = cle;
        Libelle = libelle;
        Aide = aide;
        Options = options;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    internal event Action? Modifie;

    public string Cle { get; }

    public string Libelle { get; }

    public string Aide { get; }

    public string NomAide => "Aide : " + Libelle;

    public string LibelleAffiche => Libelle + " (facultatif)";

    /// <summary>Choix proposés ; le premier, de clé vide, est « aucun choix ».</summary>
    public IReadOnlyList<OptionTaxeFonciere> Options { get; }

    /// <summary>Clé du choix (liée en TwoWay) ; vide si aucun choix. Une clé inconnue est refusée.</summary>
    public string Valeur
    {
        get => _valeur;
        set
        {
            value ??= string.Empty;
            if (!Options.Any(o => string.Equals(o.Cle, value, StringComparison.Ordinal)))
            {
                throw new ArgumentException("Choix inconnu : " + value, nameof(value));
            }

            if (!string.Equals(_valeur, value, StringComparison.Ordinal))
            {
                _valeur = value;
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Valeur)));
                Modifie?.Invoke();
            }
        }
    }

    public bool EstVide => _valeur.Length == 0;

    /// <summary>Message d'erreur en français (signalé par le module) ; null sinon.</summary>
    public string? Erreur => _erreur;

    public bool HasErreur => _erreur is not null;

    internal void DefinirErreur(string? erreur)
    {
        if (!string.Equals(_erreur, erreur, StringComparison.Ordinal))
        {
            _erreur = erreur;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Erreur)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(HasErreur)));
        }
    }

    /// <summary>Remplace le choix sans signaler de modification (chargement d'un fichier) ; faux si la clé est inconnue.</summary>
    internal bool Definir(string valeur)
    {
        if (!Options.Any(o => string.Equals(o.Cle, valeur, StringComparison.Ordinal)))
        {
            return false;
        }

        if (!string.Equals(_valeur, valeur, StringComparison.Ordinal))
        {
            _valeur = valeur;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Valeur)));
        }

        return true;
    }
}

/// <summary>Rubrique d'aide de la fenêtre d'aide qui n'est pas un champ de saisie (« Personne décrite », « Bases et dispositifs », « Fichier et version ») ; mêmes membres qu'un champ pour la liste d'aide.</summary>
public sealed class RubriqueAideTaxeFonciere : IChampAvecAide
{
    internal RubriqueAideTaxeFonciere(string cle, string libelle, string aide)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(aide);
        Cle = cle;
        Libelle = libelle;
        Aide = aide;
    }

    public string Cle { get; }

    public string Libelle { get; }

    public string Aide { get; }

    public string NomAide => "Aide : " + Libelle;
}
