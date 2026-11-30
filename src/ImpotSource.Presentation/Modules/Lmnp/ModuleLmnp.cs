namespace ImpotSource.Presentation.Modules.Lmnp;

/// <summary>Module « Location meublée (LMNP) » (D40) : à venir (étape 2 de D41) ; écran vide portant une mention, aucune saisie ni aucun calcul, aucune donnée écrite dans le fichier du foyer.</summary>
public sealed class ModuleLmnp : IModule
{
    public const string IdentifiantLmnp = "lmnp";

    public string Identifiant => IdentifiantLmnp;

    public string Nom => "Location meublée (LMNP)";

    public string? Icone => null;

    /// <summary>Le module est sa propre vue : la vue « à venir » n'affiche que le nom et la mention.</summary>
    public object Vue => this;

    public EtatModule Etat => EtatModule.AVenir;

    public bool EstAVenir => true;

    public string EtatAffiche => "À venir";

    /// <summary>
    /// Mention de l'étape 1 (J15, D41, D42) : les cases LMNP de la 2042 C PRO se saisissent dans le module IR ; le calcul du résultat (recettes, charges, amortissements) viendra dans ce module
    /// (étape 2). Texte seul : aucune dépendance vers le module IR (D40).
    /// </summary>
    public string Mention =>
        "Module à venir : aucune saisie ni aucun calcul dans ce module. Les cases de location meublée non professionnelle de la déclaration 2042 C PRO se saisissent dans le module Impôt sur le revenu, " +
        "section « Location meublée (LMNP) » ; le calcul du résultat (recettes, charges, amortissements) viendra dans ce module (D41, D42).";
}
