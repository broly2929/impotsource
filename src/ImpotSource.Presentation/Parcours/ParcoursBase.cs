using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using ImpotSource.Presentation.Modules;

namespace ImpotSource.Presentation.Parcours;

/// <summary>
/// Socle neutre d'un parcours par questions (D50) : sections de questions à conditions déclaratives, lecture et écriture du texte des champs d'une saisie neutre (<see cref="ISaisieParcours"/> : formulaire de l'IR ou module, une seule saisie),
/// saisies faites dans la vue experte affichées en lecture seule, renvois nommés, glossaire. Aucun calcul, aucune donnée propre, aucune commande (les actions sont des méthodes publiques
/// appelées par des gestionnaires <c>Click</c>, D28).
/// </summary>
public abstract class ParcoursBase : INotifyPropertyChanged, IReponsesParcours
{
    /// <summary>Valeur affichée d'une case cochée en lecture seule.</summary>
    protected const string Cochee = "cochée";

    private readonly Dictionary<string, Question> _parId = new(StringComparer.Ordinal);
    private readonly HashSet<string> _codesCouverts = new(StringComparer.Ordinal);
    private IReadOnlyList<ElementLectureSeule> _lectureSeule = [];

    protected ParcoursBase(ISaisieParcours saisie, IReadOnlyList<DefinitionSection> sections, IReadOnlyList<RenvoiVueExperte> renvois, Glossaire glossaire)
    {
        ArgumentNullException.ThrowIfNull(saisie);
        ArgumentNullException.ThrowIfNull(sections);
        Saisie = saisie;
        Renvois = renvois ?? throw new ArgumentNullException(nameof(renvois));
        Glossaire = glossaire ?? throw new ArgumentNullException(nameof(glossaire));
        RechercheGlossaire = new RechercheGlossaire(Glossaire);
        Sections = sections.Select(s => new SectionParcours(s.Id, s.Titre, s.Questions.Select(Creer).ToList())).ToList();
        Questions = Sections.SelectMany(s => s.Questions).ToList();
        _lectureSeule = CalculerLectureSeule();
        saisie.SaisieModifiee += (_, _) => Actualiser();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Saisie partagée : celle de la vue experte (une seule).</summary>
    public ISaisieParcours Saisie { get; }

    /// <summary>Sections dans l'ordre d'affichage (fixe).</summary>
    public IReadOnlyList<SectionParcours> Sections { get; }

    /// <summary>Section par identifiant.</summary>
    protected SectionParcours Section(string id) => Sections.Single(s => string.Equals(s.Id, id, StringComparison.Ordinal));

    /// <summary>Toutes les questions, dans l'ordre d'affichage.</summary>
    public IReadOnlyList<Question> Questions { get; }

    /// <summary>Cases que le parcours ne demande pas, par thème, avec l'onglet de la vue experte où les saisir.</summary>
    public IReadOnlyList<RenvoiVueExperte> Renvois { get; }

    public Glossaire Glossaire { get; }

    /// <summary>Recherche dans le glossaire de ce parcours (J33) : un seul objet par parcours.</summary>
    public RechercheGlossaire RechercheGlossaire { get; }

    /// <summary>
    /// Délégué de confirmation fourni par la coquille à partir des dialogues (D50) : appelé avant de vider les cases d'une porte répondue « non » ; vrai = accepté. Nul (aucun dialogue) :
    /// la réponse « non » est refusée et rien ne change.
    /// </summary>
    public Func<IReadOnlyList<ChangementCaseIr>, bool>? Confirmation { get; set; }

    /// <summary>Navigation fournie par la coquille (J50) : commande unique <see cref="Coquille.Naviguer"/> ; nulle, un renvoi n'a aucun effet.</summary>
    public Action<DestinationRenvoi>? Navigation { get; set; }

    /// <summary>Suit un renvoi cliquable : relaye la destination à la coquille ; aucun calcul, aucune écriture dans la saisie.</summary>
    public void Naviguer(DestinationRenvoi destination)
    {
        ArgumentNullException.ThrowIfNull(destination);
        Navigation?.Invoke(destination);
    }

    /// <summary>Saisies faites dans la vue experte sur des cases que le parcours ne couvre pas : lecture seule, mises à jour à chaque modification.</summary>
    public IReadOnlyList<ElementLectureSeule> ElementsLectureSeule => _lectureSeule;

    /// <summary>Question par identifiant.</summary>
    public Question this[string id] => _parId.TryGetValue(id, out var q) ? q : throw new ArgumentException("Question inconnue : " + id, nameof(id));

    /// <summary>Réponses courantes, dans l'ordre des questions (identifiant, réponse).</summary>
    public IReadOnlyList<KeyValuePair<string, string>> Reponses() => Questions.Select(q => new KeyValuePair<string, string>(q.Id, q.Reponse)).ToList();

    string IReponsesParcours.Reponse(string idQuestion) => this[idQuestion].Reponse;

    bool IReponsesParcours.ValeurNonNulle(string idQuestion) => this[idQuestion].ValeurSaisie is { } v && v != 0m;

    /// <summary>Recalcule l'état de toutes les questions et la lecture seule ; aucun calcul fiscal (le recalcul du résultat est celui du ViewModel).</summary>
    internal void Actualiser()
    {
        foreach (var q in Questions)
        {
            q.Actualiser();
        }

        var lecture = CalculerLectureSeule();
        if (!lecture.SequenceEqual(_lectureSeule))
        {
            _lectureSeule = lecture;
            Notifier(nameof(ElementsLectureSeule));
        }

        ApresActualisation();
    }

    /// <summary>Désignation d'une case dans la confirmation d'effacement (libellé de la vue experte par défaut) ; un parcours dont les libellés d'origine ne conviennent pas (sigles, codes) la remplace.</summary>
    protected virtual string Designation(IChampParcours champ) => champ.Libelle;

    internal string Designer(IChampParcours champ) => Designation(champ);

    /// <summary>Valeurs proposées par une question à choix (J32) : par défaut celles de la définition ; un parcours peut en retirer selon l'état de la saisie (régimes exclusifs d'une colonne à l'autre).</summary>
    protected virtual IReadOnlyList<OptionChoix> OptionsProposees(Question question, IReadOnlyList<OptionChoix> options) => options;

    internal IReadOnlyList<OptionChoix> Proposer(Question question, IReadOnlyList<OptionChoix> options) => OptionsProposees(question, options);

    /// <summary>Crée une question liée à des champs donnés, hors de la liste des questions fixes (ligne d'un groupe répétable, J32).</summary>
    internal Question NouvelleQuestion(DefinitionQuestion definition, IReadOnlyList<IChampParcours> champs) => new(definition, champs, [], [], this);

    /// <summary>Point d'extension : notifications propres à un parcours après l'actualisation des questions.</summary>
    protected virtual void ApresActualisation()
    {
    }

    protected void Notifier(string nom) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));

    private Question Creer(DefinitionQuestion definition)
    {
        var champs = definition.Codes.Select(c => Saisie[c]).ToList();
        var champsEtat = (definition.CodesEtat ?? []).Select(c => Saisie[c]).ToList();
        var champsAssocies = (definition.CodesAssocies ?? []).Select(c => Saisie[c]).ToList();
        var question = new Question(definition, champs, champsEtat, champsAssocies, this);
        _parId.Add(definition.Id, question);
        foreach (var code in definition.Codes)
        {
            _codesCouverts.Add(code);
        }

        return question;
    }

    private IReadOnlyList<ElementLectureSeule> CalculerLectureSeule() =>
        ConstruireLectureSeule(Saisie.ChampsParcours.Where(c => !_codesCouverts.Contains(c.Code) && !c.EstVide).ToList());

    /// <summary>
    /// Éléments affichés en lecture seule pour les champs remplis que le parcours ne demande pas (un par champ, « Renseigné dans la vue experte : libellé (case code) : valeur ») ; un parcours peut regrouper
    /// ou reformuler (module sans code de case de la déclaration).
    /// </summary>
    protected virtual IReadOnlyList<ElementLectureSeule> ConstruireLectureSeule(IReadOnlyList<IChampParcours> remplis) =>
        remplis.Select(c =>
        {
            var valeur = c.Coche ? Cochee : ValidationSaisie.Normaliser(c.Texte);
            return new ElementLectureSeule(c.Code, c.Libelle, valeur, "Renseigné dans la vue experte : " + c.Libelle + " (case " + c.Code + ") : " + valeur);
        }).ToList();
}
