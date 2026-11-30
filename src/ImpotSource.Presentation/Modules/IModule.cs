namespace ImpotSource.Presentation.Modules;

/// <summary>
/// Contrat d'un module de la coquille (D40). App choisit la vue du module par un <c>DataTemplate</c> sur le type du module, et donne <see cref="Vue"/> pour <c>DataContext</c>
/// à cette vue. Un module « à venir » ne lit ni ne modifie le foyer, la saisie ou le résultat.
/// </summary>
public interface IModule
{
    /// <summary>Identifiant stable (« ir », « lmnp », « taxe-fonciere ») ; clé de la section du module dans un futur contenu de fichier (D40).</summary>
    string Identifiant { get; }

    /// <summary>Nom affiché dans la barre latérale.</summary>
    string Nom { get; }

    /// <summary>Identifiant d'icône ; null en J14 (icônes au backlog).</summary>
    string? Icone { get; }

    /// <summary>Objet servant de <c>DataContext</c> à la vue du module.</summary>
    object Vue { get; }

    /// <summary>État du module.</summary>
    EtatModule Etat { get; }

    /// <summary>Vrai pour un module « à venir » (liaison de la barre latérale).</summary>
    bool EstAVenir { get; }

    /// <summary>État en clair (« Disponible », « À venir »).</summary>
    string EtatAffiche { get; }

    /// <summary>Texte affiché pour un module « à venir » ; vide pour un module disponible.</summary>
    string Mention { get; }
}
