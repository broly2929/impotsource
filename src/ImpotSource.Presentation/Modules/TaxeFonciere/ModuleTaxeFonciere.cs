namespace ImpotSource.Presentation.Modules.TaxeFonciere;

/// <summary>Module « Taxe foncière » (D40) : à venir et hors du périmètre fonctionnel actuel (SPEC § 2 et § 10) ; mention seulement, aucune saisie ni aucun calcul.</summary>
public sealed class ModuleTaxeFonciere : IModule
{
    public const string IdentifiantTaxeFonciere = "taxe-fonciere";

    public string Identifiant => IdentifiantTaxeFonciere;

    public string Nom => "Taxe foncière";

    public string? Icone => null;

    /// <summary>Le module est sa propre vue : la vue « à venir » n'affiche que le nom et la mention.</summary>
    public object Vue => this;

    public EtatModule Etat => EtatModule.AVenir;

    public bool EstAVenir => true;

    public string EtatAffiche => "À venir";

    public string Mention =>
        "Module à venir, hors du périmètre fonctionnel actuel (impôt sur le revenu seul) : aucune saisie ni aucun calcul. Son entrée dans le périmètre exigera un amendement de la spécification (SPEC § 2, § 10, D40).";
}
