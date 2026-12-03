using System;
using System.Collections.Generic;
using System.Linq;

namespace ImpotSource.Presentation.Parcours;

/// <summary>Entrée du glossaire (D50) : terme officiel, mot simple, explication de une à trois phrases et source admise (CGI, BOFiP, brochure pratique IR, simulateur officiel) ; la source n'est jamais vide.</summary>
public sealed record EntreeGlossaire(string Terme, string MotSimple, string Explication, string Source)
{
    /// <summary>Source précédée de son intitulé, pour l'affichage : « Source : CGI art. … ».</summary>
    public string SourceAffichee => "Source : " + Source;
}

/// <summary>Glossaire consultable depuis le parcours : source unique des définitions, chacune sourcée et datée.</summary>
public sealed class Glossaire
{
    /// <param name="entrees">Entrées, dans l'ordre d'affichage.</param>
    /// <param name="dateVerification">Date de vérification de toutes les entrées (AAAA-MM-JJ), par le verificateur-fiscal.</param>
    public Glossaire(IEnumerable<EntreeGlossaire> entrees, string dateVerification)
    {
        ArgumentNullException.ThrowIfNull(entrees);
        Entrees = entrees.ToList();
        DateVerification = dateVerification ?? throw new ArgumentNullException(nameof(dateVerification));
    }

    public IReadOnlyList<EntreeGlossaire> Entrees { get; }

    /// <summary>Date de vérification de toutes les entrées (AAAA-MM-JJ).</summary>
    public string DateVerification { get; }

    /// <summary>Entrée dont le terme ou le mot simple contient le texte (sans tenir compte de la casse), ou null.</summary>
    public EntreeGlossaire? Trouver(string texte) =>
        Entrees.FirstOrDefault(e => e.Terme.Contains(texte, StringComparison.OrdinalIgnoreCase) || e.MotSimple.Contains(texte, StringComparison.OrdinalIgnoreCase));
}
