using System.ComponentModel;
using ImpotSource.Presentation.Modules.Ir.Parcours;
using ImpotSource.Presentation.Modules.Ir.Phrases;

namespace ImpotSource.Presentation.Modules.Ir;

/// <summary>
/// Module « Impôt sur le revenu » (D40) : enveloppe le <see cref="MainViewModel"/> existant, inchangé dans ses calculs et sa saisie ; il en est la vue. Depuis J29 (D50), il porte aussi le parcours par
/// questions (<see cref="Parcours"/>), vue active au démarrage ; la vue experte (écran historique) reste toujours accessible. La vue active n'est jamais mémorisée d'une session à l'autre, et ni l'ouverture,
/// ni l'enregistrement, ni l'import ne la changent.
/// </summary>
public sealed class ModuleIr : IModule, INotifyPropertyChanged
{
    public const string IdentifiantIr = "ir";

    /// <summary>Libellé du bouton qui mène à la vue experte (affiché en parcours).</summary>
    public const string LibelleVueExperte = "Vue experte";

    /// <summary>Libellé du bouton qui mène au parcours par questions (affiché en vue experte).</summary>
    public const string LibelleParcours = "Parcours par questions";

    private bool _vueParcoursActive = true;

    public ModuleIr(MainViewModel viewModel)
    {
        ViewModel = viewModel ?? throw new System.ArgumentNullException(nameof(viewModel));
        Parcours = new ParcoursIr(viewModel.Formulaire, viewModel.AnneeRevenus, viewModel.TauxDeductionForfaitairePourcent);
        Phrases = new BlocPhrasesIr(viewModel, viewModel.AnneeRevenus);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>ViewModel de l'IR (saisie, résultat, trace, variantes, document).</summary>
    public MainViewModel ViewModel { get; }

    /// <summary>Bloc du résultat en phrases (D50, J30), affiché au-dessus du panneau de résultat dans le parcours ; la vue experte ne l'affiche pas.</summary>
    public BlocPhrasesIr Phrases { get; }

    /// <summary>Parcours par questions (D50) : une autre façon de remplir la même saisie.</summary>
    public ParcoursIr Parcours { get; }

    /// <summary>Vrai si la vue active est le parcours par questions (vrai au démarrage, jamais mémorisé).</summary>
    public bool VueParcoursActive => _vueParcoursActive;

    /// <summary>Vrai si la vue active est la vue experte.</summary>
    public bool VueExperteActive => !_vueParcoursActive;

    /// <summary>Libellé du bouton de bascule, toujours visible : « Vue experte » en parcours, « Parcours par questions » en vue experte.</summary>
    public string LibelleBascule => _vueParcoursActive ? LibelleVueExperte : LibelleParcours;

    /// <summary>Passe à la vue experte ; la saisie, le résultat et le document ne changent pas.</summary>
    public void BasculerVersVueExperte() => Definir(false);

    /// <summary>Passe au parcours par questions ; la saisie, le résultat et le document ne changent pas.</summary>
    public void BasculerVersParcours() => Definir(true);

    public string Identifiant => IdentifiantIr;

    public string Nom => "Impôt sur le revenu";

    public string? Icone => null;

    public object Vue => ViewModel;

    public EtatModule Etat => EtatModule.Disponible;

    public bool EstAVenir => false;

    public string EtatAffiche => "Disponible";

    public string Mention => string.Empty;

    private void Definir(bool parcours)
    {
        if (_vueParcoursActive == parcours)
        {
            return;
        }

        _vueParcoursActive = parcours;
        foreach (var nom in new[] { nameof(VueParcoursActive), nameof(VueExperteActive), nameof(LibelleBascule) })
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));
        }
    }
}
