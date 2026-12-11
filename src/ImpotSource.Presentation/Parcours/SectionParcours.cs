using System.Collections.Generic;

namespace ImpotSource.Presentation.Parcours;

/// <summary>Section titrée du parcours, désignée par son identifiant : questions dans l'ordre fixe (aucune question ne se déplace, les questions masquées sont seulement repliées).</summary>
public sealed record SectionParcours(string Id, string Titre, IReadOnlyList<Question> Questions);

/// <summary>
/// Définition déclarative d'une question : texte (et variante pour un couple), aide, type, condition d'affichage, cases écrites, cases lues pour déduire l'état (<see cref="TransformationReponse.EtatDeduit"/>), cases associées à une porte (<c>CodesAssocies</c> : comptées dans l'état de la porte et effacées avec elle après confirmation, mais non demandées par le parcours, donc affichées en lecture seule tant qu'elles sont remplies) et transformation admise ; <c>LibelleChoixVide</c> : libellé d'un choix vide proposé en tête d'une question à choix (« Sans réponse »), qui vide la case. Les textes viennent de
/// Presentation ; l'année et le taux sont injectés par le parcours.
/// </summary>
public sealed record DefinitionQuestion(
    string Id,
    TypeQuestion Type,
    string Texte,
    string Aide,
    ConditionParcours Condition,
    IReadOnlyList<string> Codes,
    TransformationReponse Transformation,
    string? TexteCouple = null,
    IReadOnlyList<OptionChoix>? Choix = null,
    IReadOnlyList<string>? CodesEtat = null,
    IReadOnlyList<string>? CodesAssocies = null,
    string? LibelleChoixVide = null,
    string? Source = null,
    string? TitrePartie = null,
    string? Indication = null);

/// <summary>Définition d'une section : titre et questions.</summary>
public sealed record DefinitionSection(string Id, string Titre, IReadOnlyList<DefinitionQuestion> Questions);

/// <summary>Case d'une saisie faite dans la vue experte et que le parcours ne couvre pas, affichée en lecture seule (jamais effacée, jamais réinterprétée).</summary>
/// <param name="Code">Code de la case (« 2OP »).</param>
/// <param name="Libelle">Libellé de la vue experte.</param>
/// <param name="Valeur">Texte tel que saisi, ou « cochée » pour une case cochée.</param>
/// <param name="Texte">Phrase affichée.</param>
public sealed record ElementLectureSeule(string Code, string Libelle, string Valeur, string Texte);

/// <summary>Renvoi vers la vue experte : thème, onglet où saisir, et codes des cases non demandées par le parcours.</summary>
public sealed record RenvoiVueExperte(string Theme, string Onglet, IReadOnlyList<string> Codes)
{
    /// <summary>Phrase affichée : « Thème (cases …) : à saisir dans la vue experte, onglet … ».</summary>
    public string Texte => Theme + " (" + (Codes.Count > 1 ? "cases " : "case ") + string.Join(", ", Codes) + ") : à saisir dans la vue experte, onglet " + Onglet + ".";

    /// <summary>Destination du lien (J50) : la vue experte de l'IR, sur l'onglet de l'entrée.</summary>
    public Modules.DestinationRenvoi Destination => new(Modules.Ir.ModuleIr.IdentifiantIr, Modules.VueRenvoi.Experte, Onglet);

    /// <summary>Phrase en trois segments (J50) : texte, lien « la vue experte, onglet … », point ; remis bout à bout ils redonnent <see cref="Texte"/>.</summary>
    public TexteAvecLiens Segments => TexteAvecLiens.Decouper(Texte, "la vue experte, onglet " + Onglet);
}
