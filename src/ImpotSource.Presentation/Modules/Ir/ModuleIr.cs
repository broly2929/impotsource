namespace ImpotSource.Presentation.Modules.Ir;

/// <summary>Module « Impôt sur le revenu » (D40) : enveloppe le <see cref="MainViewModel"/> existant, inchangé dans ses calculs et sa saisie ; il en est la vue.</summary>
public sealed class ModuleIr(MainViewModel viewModel) : IModule
{
    public const string IdentifiantIr = "ir";

    /// <summary>ViewModel de l'IR (saisie, résultat, trace, variantes, document).</summary>
    public MainViewModel ViewModel { get; } = viewModel ?? throw new System.ArgumentNullException(nameof(viewModel));

    public string Identifiant => IdentifiantIr;

    public string Nom => "Impôt sur le revenu";

    public string? Icone => null;

    public object Vue => ViewModel;

    public EtatModule Etat => EtatModule.Disponible;

    public bool EstAVenir => false;

    public string EtatAffiche => "Disponible";

    public string Mention => string.Empty;
}
