using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using ImpotSource.Presentation.Modules;

namespace ImpotSource.Presentation.Parcours;

/// <summary>
/// Question du parcours (D50) : texte, aide, type, cases écrites, visibilité et réponse. La réponse est le texte du champ de la vue experte (une seule saisie) ; pour une question « porte »
/// elle est déduite des cases. Les erreurs sont celles du champ (<see cref="INotifyDataErrorInfo"/>). Aucune donnée propre n'entre dans un calcul.
/// </summary>
public sealed class Question : INotifyPropertyChanged, INotifyDataErrorInfo
{
    private const string Oui = "oui";
    private const string Non = "non";

    private readonly ParcoursBase _parcours;
    private readonly IReadOnlyList<IChampParcours> _champs;
    private readonly IReadOnlyList<IChampParcours> _champsEtat;
    private readonly IReadOnlyList<IChampParcours> _champsPorte;
    private readonly string _texte;
    private readonly string? _texteCouple;
    private readonly TransformationReponse _transformation;
    private readonly IReadOnlyList<OptionChoix> _optionsChoix;
    private static readonly IReadOnlyList<OptionChoix> OptionsOuiNon = [new(Oui, "Oui"), new(Non, "Non")];

    private string _session = string.Empty;
    private bool _aideDepliee;
    private string _derniereReponse;
    private string _dernierTexte;
    private bool _dernierVisible;
    private string? _derniereErreur;
    private string _dernieresOptions;
    private bool _dernierLectureSeule;
    private string _derniereMarque;
    private readonly string? _source;
    private readonly string? _titrePartie;
    private Func<object?>? _complement;
    private object? _dernierComplement;

    internal Question(DefinitionQuestion definition, IReadOnlyList<IChampParcours> champs, IReadOnlyList<IChampParcours> champsEtat, IReadOnlyList<IChampParcours> champsAssocies, ParcoursBase parcours)
    {
        _parcours = parcours;
        _champs = champs;
        _champsEtat = champsEtat;
        _champsPorte = champs.Concat(champsAssocies).ToList();
        _texte = definition.Texte;
        _texteCouple = definition.TexteCouple;
        _transformation = definition.Transformation;
        Id = definition.Id;
        Aide = definition.Aide;
        Indication = definition.Indication ?? string.Empty;
        _source = definition.Source;
        _titrePartie = definition.TitrePartie;
        Type = definition.Type;
        Condition = definition.Condition;
        Codes = definition.Codes;
        Choix = definition.Choix ?? [];
        _optionsChoix = definition.LibelleChoixVide is { } vide ? [new OptionChoix(string.Empty, vide), .. Choix] : Choix;
        _derniereReponse = Reponse;
        _dernierTexte = Texte;
        _dernierVisible = Visible;
        _derniereErreur = Erreur;
        _dernieresOptions = Valeurs(Options);
        _dernierLectureSeule = EstLectureSeule;
        _derniereMarque = LibelleAVerifier;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;

    /// <summary>Identifiant stable (« F1 », « R1a »).</summary>
    public string Id { get; }

    /// <summary>Texte de la question ; pour un couple, la variante « vous ou votre conjoint ou partenaire » quand elle existe.</summary>
    public string Texte => _texteCouple is not null && _parcours.Saisie.EstCouple ? _texteCouple : _texte;

    /// <summary>Aide, affichée en infobulle et sous la question quand on déplie le « ? ».</summary>
    public string Aide { get; }

    /// <summary>Indication toujours visible sous la question, sans déplier le « ? » (J54, étape 3 : où lire le chiffre sur l'avis) ; vide pour presque toutes les questions.</summary>
    public string Indication { get; }

    /// <summary>Vrai si la question porte une indication visible.</summary>
    public bool AIndication => Indication.Length > 0;

    /// <summary>Source de l'aide (métadonnée, jamais affichée dans la question) ; null sans source.</summary>
    public string? Source => _source;

    /// <summary>Contenu complémentaire affiché sous la question (J32 : zone « Je n'ai pas la durée ») ; nul sans complément.</summary>
    public object? Complement => _complement?.Invoke();

    /// <summary>Vrai si la réponse peut être modifiée (aucun champ en lecture seule).</summary>
    public bool EstModifiable => !EstLectureSeule;

    /// <summary>Titre de la partie (personne) à laquelle la question appartient ; nul hors partie.</summary>
    public string? TitrePartie => _titrePartie;

    /// <summary>Fournit le complément de la question (J32) ; appelée par le parcours à sa construction.</summary>
    internal void DefinirComplement(Func<object?> complement)
    {
        _complement = complement;
        _dernierComplement = complement();
    }

    /// <summary>Vrai si un champ de la question est en lecture seule (J32).</summary>
    public bool EstLectureSeule => _champs.Any(c => c.EnLectureSeule);

    /// <summary>Vrai si un champ de la question porte la marque d'un import (« importé, à vérifier », « à vérifier » : D32, J36), levée à la première modification du champ.</summary>
    public bool AVerifier => _champs.Any(c => c.AVerifier);

    /// <summary>Libellé de la marque, le même que dans la vue experte ; vide sans marque.</summary>
    public string LibelleAVerifier => _champs.FirstOrDefault(c => c.AVerifier)?.LibelleAVerifier ?? string.Empty;

    /// <summary>Infobulle : l'aide.</summary>
    public string Infobulle => Aide;

    public TypeQuestion Type { get; }

    public ConditionParcours Condition { get; }

    /// <summary>Codes des cases écrites par la question (le code de la situation pour la situation de famille).</summary>
    public IReadOnlyList<string> Codes { get; }

    /// <summary>Valeurs proposées (situation de famille) ; vide pour les autres questions.</summary>
    public IReadOnlyList<OptionChoix> Choix { get; }

    /// <summary>Vrai pour une question à choix (liste déroulante de <see cref="Options"/>).</summary>
    public bool EstChoix => Type == TypeQuestion.Choix;

    /// <summary>Vrai pour une question « oui » ou « non » (liste déroulante de <see cref="Options"/>).</summary>
    public bool EstOuiNon => Type == TypeQuestion.OuiNon;

    /// <summary>Vrai pour une question dont la réponse se tape (montant, année, entier, date, taux, nombre de parts, pourcentage).</summary>
    public bool EstTexte => Type is TypeQuestion.Montant or TypeQuestion.Annee or TypeQuestion.Entier or TypeQuestion.Date or TypeQuestion.Taux or TypeQuestion.Parts or TypeQuestion.Pourcentage or TypeQuestion.Texte;

    /// <summary>Vrai pour une date complète « jj/mm/aaaa » (gabarit de saisie propre).</summary>
    public bool EstDate => Type == TypeQuestion.Date;

    /// <summary>Vrai pour un taux en pourcentage (gabarit de saisie propre).</summary>
    public bool EstTaux => Type == TypeQuestion.Taux;

    /// <summary>Vrai pour un nombre de parts (gabarit de saisie propre).</summary>
    public bool EstParts => Type == TypeQuestion.Parts;

    /// <summary>Vrai pour un pourcentage d'une part (gabarit de saisie propre).</summary>
    public bool EstPourcentage => Type == TypeQuestion.Pourcentage;

    /// <summary>Valeurs proposées au contrôle de réponse : choix de la question (précédés d'un choix vide si la définition en porte un), « oui » et « non » pour une question oui ou non, sinon vide ; la valeur est celle de <see cref="Reponse"/>.</summary>
    public IReadOnlyList<OptionChoix> Options => EstOuiNon ? OptionsOuiNon : _parcours.Proposer(this, _optionsChoix);

    /// <summary>Vrai si l'aide est dépliée sous la question (état de session de l'écran, jamais enregistré) ; modifiable : le bouton « ? » (ToggleButton) y est lié en TwoWay, la notification n'a lieu qu'au changement (J49).</summary>
    public bool AideDepliee
    {
        get => _aideDepliee;
        set
        {
            if (_aideDepliee == value)
            {
                return;
            }

            _aideDepliee = value;
            Notifier(nameof(AideDepliee));
        }
    }

    /// <summary>Déplie ou replie l'aide sous la question.</summary>
    public void BasculerAide() => AideDepliee = !_aideDepliee;

    /// <summary>Vrai pour une question « porte » dont l'état est déduit de ses cases (confirmation avant d'effacer).</summary>
    public bool EstPorte => _transformation == TransformationReponse.Porte;

    /// <summary>Code de case affiché en petit : « (case 1AJ) » ou « (cases 0CF, 0CH) » ; vide sans case de la déclaration (situation de famille).</summary>
    public string CodesAffiches
    {
        get
        {
            var codes = _champs.Where(c => c.AfficheCode).Select(c => c.Code).ToList();
            return codes.Count == 0 ? string.Empty : "(" + (codes.Count > 1 ? "cases " : "case ") + string.Join(", ", codes) + ")";
        }
    }

    /// <summary>Nom accessible (lecteur d'écran) du contrôle de réponse : le texte de la question.</summary>
    public string NomAccessible => _titrePartie is null ? Texte : _titrePartie + " — " + Texte;

    /// <summary>Nom accessible du bouton « ? » : « Aide : » suivi du texte de la question.</summary>
    public string NomAccessibleAide => "Aide : " + NomAccessible;

    /// <summary>
    /// Affichée si la condition est vraie, ou si l'une de ses cases est remplie (aucune saisie cachée). Une question masquée est repliée, jamais déplacée.
    /// </summary>
    public bool Visible => Condition.Evaluer(_parcours) || _champs.Any(c => !c.EstVide);

    /// <summary>Valeur numérique saisie dans la première case ; null si vide ou refusée.</summary>
    internal decimal? ValeurSaisie => _champs.Count == 0 ? null : _champs[0].Valeur;

    /// <summary>Message d'erreur du champ (mêmes erreurs que la vue experte) ; null si aucune.</summary>
    public string? Erreur => _champs.Select(c => c.Erreur).FirstOrDefault(e => e is not null);

    public bool HasErrors => Erreur is not null;

    /// <summary>Réponse : texte du champ ; « oui », « non » ou vide pour une porte ou une case cochée.</summary>
    public string Reponse
    {
        get => _transformation switch
        {
            TransformationReponse.Porte => _champsPorte.Any(c => !c.EstVide) ? Oui : _session,
            TransformationReponse.CaseCochee => _champs[0].Coche ? Oui : (!_champs[0].EstVide ? Non : _session),
            TransformationReponse.EtatDeduit => _champsEtat.Any(c => !c.EstVide) ? Oui : _session,
            TransformationReponse.ChoixParmiCodes => _champs[0].ValeurChoix,
            _ => _champs[0].Texte,
        };
        set
        {
            var reponse = value ?? string.Empty;
            switch (_transformation)
            {
                case TransformationReponse.Porte:
                    DefinirPorte(reponse);
                    break;
                case TransformationReponse.CaseCochee:
                    DefinirCaseCochee(reponse);
                    break;
                case TransformationReponse.EtatDeduit:
                    DefinirEtatDeduit(reponse);
                    break;
                default:
                    _champs[0].Texte = reponse;
                    if (!string.Equals(_champs[0].Texte, reponse, StringComparison.Ordinal))
                    {
                        // Écriture refusée ou transformée par le champ (J32 : lecture seule, suppression refusée) : la vue reprend la valeur courante.
                        Notifier(nameof(Reponse));
                    }

                    break;
            }
        }
    }

    public IEnumerable GetErrors(string? propertyName)
    {
        var erreur = Erreur;
        return erreur is not null && (string.IsNullOrEmpty(propertyName) || propertyName == nameof(Reponse)) ? new[] { erreur } : Array.Empty<string>();
    }

    /// <summary>Recalcule les propriétés dérivées et notifie celles qui ont changé (appelé à chaque modification de la saisie ou d'une réponse).</summary>
    internal void Actualiser()
    {
        var reponse = Reponse;
        if (!string.Equals(reponse, _derniereReponse, StringComparison.Ordinal))
        {
            _derniereReponse = reponse;
            Notifier(nameof(Reponse));
        }

        var texte = Texte;
        if (!string.Equals(texte, _dernierTexte, StringComparison.Ordinal))
        {
            _dernierTexte = texte;
            Notifier(nameof(Texte));
            Notifier(nameof(NomAccessible));
            Notifier(nameof(NomAccessibleAide));
        }

        var options = Valeurs(Options);
        if (!string.Equals(options, _dernieresOptions, StringComparison.Ordinal))
        {
            _dernieresOptions = options;
            Notifier(nameof(Options));
        }

        var lectureSeule = EstLectureSeule;
        if (lectureSeule != _dernierLectureSeule)
        {
            _dernierLectureSeule = lectureSeule;
            Notifier(nameof(EstLectureSeule));
            Notifier(nameof(EstModifiable));
        }

        var marque = LibelleAVerifier;
        if (!string.Equals(marque, _derniereMarque, StringComparison.Ordinal))
        {
            _derniereMarque = marque;
            Notifier(nameof(AVerifier));
            Notifier(nameof(LibelleAVerifier));
        }

        var complement = Complement;
        if (!ReferenceEquals(complement, _dernierComplement))
        {
            _dernierComplement = complement;
            Notifier(nameof(Complement));
        }

        var visible = Visible;
        if (visible != _dernierVisible)
        {
            _dernierVisible = visible;
            Notifier(nameof(Visible));
        }

        var erreur = Erreur;
        if (!string.Equals(erreur, _derniereErreur, StringComparison.Ordinal))
        {
            _derniereErreur = erreur;
            Notifier(nameof(Erreur));
            Notifier(nameof(HasErrors));
            ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(nameof(Reponse)));
        }
    }

    /// <summary>Oublie l'état de session d'une porte (J32) : l'état « oui sans case » d'une porte de logement ne suit pas le logement affiché.</summary>
    internal void OublierSession() => _session = string.Empty;

    private static string Valeurs(IReadOnlyList<OptionChoix> options) => string.Join("|", options.Select(o => o.Valeur));

    private void DefinirPorte(string reponse)
    {
        if (reponse is not (Oui or Non or ""))
        {
            throw new ArgumentException("Réponse inconnue : une question « porte » se répond par « oui » ou « non ».", nameof(reponse));
        }

        var remplies = _champsPorte.Where(c => !c.EstVide).ToList();
        if (reponse == Non && remplies.Count > 0)
        {
            var changements = remplies.Select(c => new ChangementCaseIr(c.Code, _parcours.Designer(c), ValidationSaisie.Normaliser(c.Texte), string.Empty)).ToList();
            if (_parcours.Confirmation is not { } confirmer || !confirmer(changements))
            {
                // Refus ou absence de dialogue : rien ne change, la porte reste à « oui » ; la vue reprend la valeur courante.
                Notifier(nameof(Reponse));
                return;
            }

            _session = Non;
            using (_parcours.Saisie.GrouperModifications())
            {
                foreach (var champ in remplies)
                {
                    champ.Texte = string.Empty;
                }
            }

            _parcours.Actualiser();
            return;
        }

        if (remplies.Count == 0)
        {
            _session = reponse;
        }

        _parcours.Actualiser();
    }

    private void DefinirCaseCochee(string reponse)
    {
        if (reponse is not (Oui or Non or ""))
        {
            throw new ArgumentException("Réponse inconnue : une case cochée se répond par « oui » ou « non ».", nameof(reponse));
        }

        _session = reponse == Oui ? string.Empty : reponse;
        _champs[0].Texte = reponse == Oui ? Oui : string.Empty;
        _parcours.Actualiser();
    }

    private void DefinirEtatDeduit(string reponse)
    {
        if (reponse is not (Oui or Non or ""))
        {
            throw new ArgumentException("Réponse inconnue : une question sans case se répond par « oui » ou « non ».", nameof(reponse));
        }

        // Jamais d'écriture ni d'effacement : si une case lue est remplie, la réponse reste « oui » (déduite) ; sinon l'état est celui de la session.
        _session = reponse;
        _parcours.Actualiser();
        if (reponse == Non && _champsEtat.Any(c => !c.EstVide))
        {
            // La réponse reste « oui » (valeur inchangée pour Actualiser) : la vue reprend la valeur courante, comme pour une porte dont le refus est confirmé.
            Notifier(nameof(Reponse));
        }
    }

    private void Notifier(string nom) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));
}
