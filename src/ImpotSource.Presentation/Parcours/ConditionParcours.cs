using System;
using System.Collections.Generic;
using System.Linq;

namespace ImpotSource.Presentation.Parcours;

/// <summary>Accès de l'évaluation d'une condition aux réponses des questions précédentes.</summary>
public interface IReponsesParcours
{
    /// <summary>Réponse courante de la question (texte), vide si elle n'est pas répondue.</summary>
    string Reponse(string idQuestion);

    /// <summary>Vrai si la valeur saisie de la question est renseignée et non nulle.</summary>
    bool ValeurNonNulle(string idQuestion);
}

/// <summary>
/// Condition d'affichage déclarative d'une question (D50) : « réponse dans un ensemble de valeurs », « valeur saisie non nulle et non vide », et/ou. Elle ne porte jamais sur un seuil fiscal,
/// un âge ou une année, et ne référence que des questions précédentes (contrôlé par test).
/// </summary>
public abstract class ConditionParcours
{
    /// <summary>Condition toujours vraie.</summary>
    public static ConditionParcours Toujours { get; } = new ConditionToujours();

    /// <summary>Vraie si la réponse de la question est l'une des valeurs.</summary>
    public static ConditionParcours ReponseDans(string idQuestion, params string[] valeurs) => new ConditionReponseDans(idQuestion, valeurs);

    /// <summary>Vraie si la valeur saisie de la question est non vide et non nulle.</summary>
    public static ConditionParcours NonNul(string idQuestion) => new ConditionNonNul(idQuestion);

    /// <summary>Vraie si toutes les conditions sont vraies.</summary>
    public static ConditionParcours Et(params ConditionParcours[] conditions) => new ConditionComposee(conditions, true);

    /// <summary>Vraie si l'une des conditions est vraie.</summary>
    public static ConditionParcours Ou(params ConditionParcours[] conditions) => new ConditionComposee(conditions, false);

    /// <summary>Évalue la condition sur les réponses courantes.</summary>
    public abstract bool Evaluer(IReponsesParcours reponses);

    /// <summary>Identifiants des questions référencées, sans doublon, dans l'ordre de première référence.</summary>
    public abstract IReadOnlyList<string> QuestionsReferencees { get; }

    private sealed class ConditionToujours : ConditionParcours
    {
        public override bool Evaluer(IReponsesParcours reponses) => true;

        public override IReadOnlyList<string> QuestionsReferencees => [];
    }

    private sealed class ConditionReponseDans(string idQuestion, string[] valeurs) : ConditionParcours
    {
        public override bool Evaluer(IReponsesParcours reponses) => valeurs.Contains(reponses.Reponse(idQuestion), StringComparer.Ordinal);

        public override IReadOnlyList<string> QuestionsReferencees => [idQuestion];
    }

    private sealed class ConditionNonNul(string idQuestion) : ConditionParcours
    {
        public override bool Evaluer(IReponsesParcours reponses) => reponses.ValeurNonNulle(idQuestion);

        public override IReadOnlyList<string> QuestionsReferencees => [idQuestion];
    }

    private sealed class ConditionComposee(ConditionParcours[] conditions, bool toutes) : ConditionParcours
    {
        public override bool Evaluer(IReponsesParcours reponses) => toutes ? conditions.All(c => c.Evaluer(reponses)) : conditions.Any(c => c.Evaluer(reponses));

        public override IReadOnlyList<string> QuestionsReferencees => conditions.SelectMany(c => c.QuestionsReferencees).Distinct(StringComparer.Ordinal).ToList();
    }
}
