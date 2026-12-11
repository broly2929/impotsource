using System.Collections.Generic;
using System.Linq;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Import.Lecture;

/// <summary>Mot normalisé (<see cref="Normalisation.Mot"/>) et le mot positionné dont il provient (un mot peut donner plusieurs jetons : espace spéciale interne).</summary>
internal sealed record Jeton(string Norm, MotPositionne Mot);

/// <summary>Ligne de texte (D35) : page, ordonnée du mot le plus haut, jetons ordonnés par abscisse.</summary>
internal sealed record LigneLue(int Page, double Y, IReadOnlyList<Jeton> Jetons)
{
    internal static LigneLue? Construire(List<MotPositionne> mots)
    {
        var jetons = new List<Jeton>();
        foreach (var mot in mots.OrderBy(m => m.X))
        {
            foreach (var partie in Normalisation.Mot(mot.Texte).Split(' ', System.StringSplitOptions.RemoveEmptyEntries))
            {
                jetons.Add(new Jeton(partie, mot));
            }
        }

        return jetons.Count == 0 ? null : new LigneLue(mots[0].Page, mots[0].Y, jetons);
    }
}
