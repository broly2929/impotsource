using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation;

/// <summary>Contexte dont dépend la validation d'un champ : couple ou non, année des revenus.</summary>
internal readonly record struct ContexteValidation(bool Couple, int AnneeRevenus);

/// <summary>
/// Champ de saisie générique décrit par des données : la vue XAML est un <c>ItemsControl</c> à gabarits par <see cref="Type"/>. <see cref="Texte"/> est lié en
/// TwoWay ; la validation (format, obligation, cases du déclarant 2 hors couple) est portée par <see cref="Erreur"/> et <see cref="INotifyDataErrorInfo"/>.
/// </summary>
public sealed class ChampSaisie : INotifyPropertyChanged, INotifyDataErrorInfo, IChampParcours
{
    private readonly DefinitionChamp _definition;
    private string _texte;
    private decimal? _valeur;
    private string? _erreur;
    private bool _obligatoire;
    private bool _visible = true;
    private string? _libelleAVerifier;

    internal ChampSaisie(DefinitionChamp definition, string texteInitial, string? aide = null)
    {
        _definition = definition;
        Aide = aide ?? string.Empty;
        TexteInitial = texteInitial;
        _texte = texteInitial;
        _obligatoire = definition.Obligation == Obligation.Toujours;
        _visible = !definition.ReserveCouple;
        Choix = definition.Type == TypeChamp.Situation ? Catalogue.ChoixSituation : [];
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

    /// <summary>Appelé à chaque modification de <see cref="Texte"/> : le formulaire revalide tous les champs.</summary>
    internal event Action? TexteModifie;

    /// <summary>Texte du champ à la création (vide, ou « C » pour la situation) : un champ dont le texte en diffère est enregistré (D28).</summary>
    internal string TexteInitial { get; }

    /// <summary>Code de la case (« 1AJ »).</summary>
    public string Code => _definition.Code;

    /// <summary>Libellé français, neutre et court.</summary>
    public string Libelle => _definition.Libelle;

    /// <summary>Texte d'aide du « ? » : celui de la question du parcours qui écrit cette seule case (J49) ; vide si la case n'en a pas.</summary>
    public string Aide { get; }

    /// <summary>Vrai si la case a un texte d'aide : sinon la vue masque le « ? ».</summary>
    public bool AAide => Aide.Length > 0;

    /// <summary>Nom accessible (lecteur d'écran) du « ? » : « Aide : » suivi du libellé.</summary>
    public string NomAide => "Aide : " + Libelle;

    public SectionSaisie Section => _definition.Section;

    public TypeChamp Type => _definition.Type;

    /// <summary>Vrai pour une case du déclarant 2 (couple seulement).</summary>
    public bool ReserveCouple => _definition.ReserveCouple;

    /// <summary>Valeurs proposées (situation de famille) ; vide pour les autres types.</summary>
    public IReadOnlyList<OptionChoix> Choix { get; }

    /// <summary>Vrai si la saisie est obligatoire dans la situation courante (0DA ; 0DB pour un couple).</summary>
    public bool Obligatoire => _obligatoire;

    /// <summary>Faux pour une case du déclarant 2 vide tant que la situation n'est pas un couple (la vue peut la masquer) ; une case réservée au couple et remplie reste visible, en erreur, jusqu'à ce qu'elle soit vidée.</summary>
    public bool Visible => _visible;

    /// <summary>Vrai si la valeur vient d'un import de déclaration et n'a pas encore été modifiée par l'utilisateur (D32) ; jamais enregistré dans le fichier.</summary>
    public bool AVerifier => _libelleAVerifier is not null;

    /// <summary>« à vérifier » ou « année précédente, à vérifier » tant que <see cref="AVerifier"/> est vrai ; vide sinon.</summary>
    public string LibelleAVerifier => _libelleAVerifier ?? string.Empty;

    /// <summary>Texte saisi. Vide = case absente.</summary>
    public string Texte
    {
        get => _texte;
        set
        {
            var v = value ?? string.Empty;
            if (string.Equals(_texte, v, StringComparison.Ordinal))
            {
                return;
            }

            _texte = v;
            DefinirAVerifier(null);
            Notifier(nameof(Texte));
            Notifier(nameof(EstVide));
            Notifier(nameof(Coche));
            TexteModifie?.Invoke();
        }
    }

    /// <summary>Case à cocher : cochée si le texte est « oui ». Fixer la valeur écrit « oui » ou vide.</summary>
    public bool Coche
    {
        get => Type == TypeChamp.Case && string.Equals(ValidationSaisie.Normaliser(_texte), "oui", StringComparison.OrdinalIgnoreCase);
        set => Texte = value ? "oui" : string.Empty;
    }

    /// <summary>Vrai si le texte est vide (case absente).</summary>
    public bool EstVide => ValidationSaisie.Normaliser(_texte).Length == 0;

    /// <summary>Valeur numérique lue (montant, entier, année ; 1 ou 0 pour une case) ; null si vide ou refusé.</summary>
    public decimal? Valeur => _valeur;

    /// <summary>Message d'erreur courant ; null si aucune erreur.</summary>
    public string? Erreur => _erreur;

    public bool HasErrors => _erreur is not null;

    /// <summary>Vrai si une valeur utile est renseignée : valeur lue (zéro compris) ou case cochée ; une case « non » n'est pas renseignée.</summary>
    internal bool EstRenseigne => Type switch
    {
        TypeChamp.Case => _valeur == 1m,
        TypeChamp.Situation => !EstVide,
        _ => _valeur is not null,
    };

    /// <summary>Situation de famille normalisée (« C », « M », « O », « D », « V »), ou null si le texte n'en est pas une.</summary>
    internal string? SituationNormalisee
    {
        get
        {
            return NormaliserSituation(_texte);
        }
    }

    /// <summary>Situation de famille normalisée (« C », « M », « O », « D », « V ») d'un texte, ou null si ce n'en est pas une (J54 : l'import d'un avis valide la lettre qu'il propose comme la saisie).</summary>
    internal static string? NormaliserSituation(string texte)
    {
        var s = ValidationSaisie.Normaliser(texte).ToUpperInvariant();
        return Array.Exists(["C", "M", "O", "D", "V"], x => x == s) ? s : null;
    }

    /// <inheritdoc />
    string IChampParcours.ValeurChoix => SituationNormalisee ?? Texte;

    /// <inheritdoc />
    bool IChampParcours.AfficheCode => Type != TypeChamp.Situation;

    public IEnumerable GetErrors(string? propertyName)
    {
        if (_erreur is not null && (string.IsNullOrEmpty(propertyName) || propertyName == nameof(Texte)))
        {
            return new[] { _erreur };
        }

        return Array.Empty<string>();
    }

    /// <summary>Pose (libellé non nul) ou lève (null) la marque « à vérifier » d'un import (D32) ; notifiée, sans revalidation ni effet sur le texte, jamais enregistrée.</summary>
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

    /// <summary>Revalide le champ dans le contexte du formulaire et notifie les changements.</summary>
    internal void Valider(ContexteValidation contexte)
    {
        var obligatoire = _definition.Obligation == Obligation.Toujours || (_definition.Obligation == Obligation.Couple && contexte.Couple);
        var visible = !_definition.ReserveCouple || contexte.Couple || !EstVide;
        decimal? valeur;
        string? erreur;
        if (Type == TypeChamp.Situation)
        {
            valeur = null;
            erreur = SituationNormalisee is null
                ? (EstVide ? MessageObligatoire : "Situation inconnue : choisir célibataire, marié(e), pacsé(e), divorcé(e) ou veuf(ve).")
                : null;
        }
        else
        {
            (valeur, erreur) = ValidationSaisie.Valider(Type, _texte, contexte.AnneeRevenus);
            if (erreur is null && valeur is null && obligatoire)
            {
                erreur = MessageObligatoire;
            }
            else if (erreur is null && _definition.ReserveCouple && !contexte.Couple && EstRenseigneAvec(valeur))
            {
                erreur = "Case réservée aux couples (déclarant 2) : la vider, ou choisir la situation marié(e) ou pacsé(e).";
            }
        }

        var valeurChangee = valeur != _valeur;
        _valeur = valeur;
        if (valeurChangee)
        {
            Notifier(nameof(Valeur));
        }

        if (obligatoire != _obligatoire)
        {
            _obligatoire = obligatoire;
            Notifier(nameof(Obligatoire));
        }

        if (visible != _visible)
        {
            _visible = visible;
            Notifier(nameof(Visible));
        }

        if (!string.Equals(erreur, _erreur, StringComparison.Ordinal))
        {
            _erreur = erreur;
            Notifier(nameof(Erreur));
            Notifier(nameof(HasErrors));
            ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(nameof(Texte)));
        }
    }

    private string MessageObligatoire => _definition.MessageObligatoire ?? "Champ obligatoire.";

    private bool EstRenseigneAvec(decimal? valeur) => Type == TypeChamp.Case ? valeur == 1m : valeur is not null;

    private void Notifier(string nom) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));
}
