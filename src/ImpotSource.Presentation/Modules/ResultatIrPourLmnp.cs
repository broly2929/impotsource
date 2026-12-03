using System.Collections.Generic;

namespace ImpotSource.Presentation.Modules;

/// <summary>
/// Résultat de l'impôt sur le revenu transmis au module Location meublée pour son résultat en phrases (J32) : contrat neutre fourni par la coquille ; le module ne connaît ni le module IR ni son ViewModel.
/// </summary>
/// <param name="Resultat">Résultat détaillé de l'IR ; nul si l'IR n'est pas calculé.</param>
/// <param name="Refuse">Vrai si le moteur a refusé la saisie de l'IR.</param>
/// <param name="Messages">Messages du refus du moteur, repris tels quels.</param>
public sealed record ResultatIrPourLmnp(ResultatDetaille? Resultat, bool Refuse, IReadOnlyList<string> Messages);
