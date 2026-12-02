using System;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace ImpotSource.Presentation.Modules;

/// <summary>
/// Contrat neutre d'une section de fichier fournie par un module (D40, SPEC § 7, J19) : le module écrit sa SAISIE (jamais un résultat) sous <see cref="CleSection"/> dans le contenu du fichier ; le module
/// ne connaît ni le format du fichier ni <c>Enregistrement</c> ; la coquille branche la section sur le document. Contenu 1 si toutes les sections sont vides, contenu 2 sinon.
/// </summary>
public interface ISectionEnregistrable
{
    /// <summary>Clé de la section dans le contenu JSON (« locationMeublee »).</summary>
    string CleSection { get; }

    /// <summary>Vrai si la saisie du module est à sa valeur initiale : la section n'est alors pas écrite.</summary>
    bool EstVide { get; }

    /// <summary>Levé à chaque modification de la saisie par l'utilisateur (jamais pendant un chargement, jamais pour un résultat).</summary>
    event EventHandler? SaisieModifiee;

    /// <summary>Saisie du module (textes tels que saisis) ; null si <see cref="EstVide"/>.</summary>
    JsonNode? EcrireSection();

    /// <summary>Valide la FORME d'une section lue dans un fichier sans toucher au module ; message en français si elle est refusée, null sinon. Un texte de champ invalide n'est pas refusé : il est rechargé et signalé par le champ.</summary>
    string? VerifierSection(JsonElement section);

    /// <summary>Remplace la saisie par la section (null : module vide), sans lever <see cref="SaisieModifiee"/>.</summary>
    /// <exception cref="ArgumentException">Section invalide (le module reste inchangé) ; la validation préalable par <see cref="VerifierSection"/> l'évite.</exception>
    void ChargerSection(JsonElement? section);
}
