using System;
using System.Collections.Generic;
using System.Linq;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation.Modules.Ir.Parcours;

/// <summary>
/// Aide du « ? » d'une case de la vue experte de l'IR (J49) : le texte de l'aide de la question du parcours qui écrit cette seule case, repris tel quel (marqueur d'année remplacé par la même fonction que le parcours). Aucun texte
/// nouveau, aucune règle fiscale. Une case n'a pas de « ? » si aucune question n'est une saisie directe de cette case, si plusieurs le sont, ou si l'aide n'a de sens que dans le parcours (elle cite la vue experte, une question
/// ou le parcours). Le glossaire n'est pas une source par case : il n'est pas indexé par case.
/// </summary>
internal static class AidesChampsIr
{
    private static readonly string[] MotsDuParcours = ["vue experte", "question", "parcours"];

    /// <summary>Questions qui sont une saisie directe d'une seule case (recopie, case cochée, choix parmi des codes ; hors portes), avec le texte d'aide du millésime.</summary>
    private static IEnumerable<(string Code, string Aide)> Candidates(int anneeRevenus)
    {
        var annee = anneeRevenus.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var questions = DefinitionsParcoursIr.Injecter(DefinitionsParcoursIr.Sections(), annee, string.Empty).SelectMany(s => s.Questions);
        return questions
            .Where(q => q.Transformation is TransformationReponse.Recopie or TransformationReponse.CaseCochee or TransformationReponse.ChoixParmiCodes && q.Codes.Count == 1)
            .GroupBy(q => q.Codes[0], StringComparer.Ordinal)
            .Where(g => g.Count() == 1)
            .Select(g => (g.Key, g.Single().Aide));
    }

    private static bool AideDuParcoursSeulement(string aide) => MotsDuParcours.Any(m => aide.Contains(m, StringComparison.OrdinalIgnoreCase));

    /// <summary>Aide de chaque case qui en a une, par code.</summary>
    internal static IReadOnlyDictionary<string, string> Construire(int anneeRevenus) =>
        Candidates(anneeRevenus).Where(c => c.Aide.Length > 0 && !AideDuParcoursSeulement(c.Aide)).ToDictionary(c => c.Code, c => c.Aide, StringComparer.Ordinal);

    /// <summary>Cases exclues : saisie directe d'une seule question dont l'aide n'a de sens que dans le parcours.</summary>
    internal static IReadOnlyList<string> CasesExclues(int anneeRevenus) =>
        Candidates(anneeRevenus).Where(c => c.Aide.Length > 0 && AideDuParcoursSeulement(c.Aide)).Select(c => c.Code).ToList();
}
