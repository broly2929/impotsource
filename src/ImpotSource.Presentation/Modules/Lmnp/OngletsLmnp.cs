using System;
using System.Collections.Generic;
using System.Linq;

namespace ImpotSource.Presentation.Modules.Lmnp;

/// <summary>Groupe d'onglets du module : nom, onglets dans l'ordre, et présence d'un repère de groupe (onglet non sélectionnable portant le nom du groupe).</summary>
public sealed record GroupeOngletsLmnp(string Nom, IReadOnlyList<string> Onglets, bool AvecRepere);

/// <summary>
/// Ordre et groupes des onglets du module « Location meublée » (J23c, D45) : Saisie, Résultats, puis Aide. Les noms d'onglets sont ceux que cite le guide. La vue les écrit dans l'ordre ;
/// un test d'architecture compare les en-têtes du XAML à cette description. Légende obligatoire / facultatif des onglets de saisie.
/// </summary>
public static class OngletsLmnp
{
    public static IReadOnlyList<GroupeOngletsLmnp> Groupes { get; } =
    [
        new("Saisie", ["Logements", "Titulaires", "Reprise de l'année précédente"], true),
        new("Résultats", ["Résultat", "Cumul des amortissements et 2033-C", "Suivi des différés", "Reprise pour l'année suivante", "Trace", "Mentions"], true),
        new("Aide", ["Aide"], false),
    ];

    /// <summary>Légende affichée en haut des trois onglets de saisie.</summary>
    public const string LegendeObligatoire = "* obligatoire. Un champ marqué « (facultatif) » peut rester vide.";

    /// <summary>En-têtes de tous les onglets dans l'ordre de l'écran, repères de groupe compris.</summary>
    public static IReadOnlyList<string> EnTetesDansLOrdre() =>
        Groupes.SelectMany(g => g.AvecRepere ? new[] { g.Nom }.Concat(g.Onglets) : g.Onglets).ToList();
}
