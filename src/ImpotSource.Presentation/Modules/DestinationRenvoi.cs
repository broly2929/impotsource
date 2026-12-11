using System.Collections.Generic;

namespace ImpotSource.Presentation.Modules;

/// <summary>Vue du module visée par un renvoi (J50) : la vue en cours est conservée, ou le parcours par questions, ou la vue experte.</summary>
public enum VueRenvoi
{
    /// <summary>La vue du module n'est pas changée.</summary>
    Inchangee = 0,

    /// <summary>Parcours par questions.</summary>
    Parcours,

    /// <summary>Vue experte (toutes les cases).</summary>
    Experte,
}

/// <summary>
/// Destination d'un renvoi cliquable (J50) : identifiant du module (« ir », « lmnp », « taxe-fonciere »), vue visée, et onglet de la vue experte (seulement avec <see cref="VueRenvoi.Experte"/> ; nul : onglet inchangé).
/// Une destination inconnue est refusée par <see cref="Coquille.Naviguer"/>.
/// </summary>
public sealed record DestinationRenvoi(string Module, VueRenvoi Vue, string? Onglet = null);
