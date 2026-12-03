using ImpotSource.Presentation.Modules.TaxeFonciere.Parcours;
using ImpotSource.Presentation.Modules.TaxeFonciere.Phrases;

namespace ImpotSource.Presentation.Modules.TaxeFonciere;

/// <summary>
/// Parcours par questions, résultat en phrases et bascule entre le parcours et la vue experte (D50, J31) : même principe que le module IR (J29). Le parcours est la vue active à l'ouverture du module ; la vue experte
/// (l'écran existant) reste toujours accessible. Une seule saisie : le parcours lit et écrit les champs du module. La vue active n'est jamais mémorisée d'une session à l'autre, et ni l'ouverture, ni l'enregistrement
/// ne la changent.
/// </summary>
public sealed partial class ModuleTaxeFonciere
{
    /// <summary>Libellé du bouton qui mène à la vue experte (affiché en parcours).</summary>
    public const string LibelleVueExperte = "Vue experte";

    /// <summary>Libellé du bouton qui mène au parcours par questions (affiché en vue experte).</summary>
    public const string LibelleParcours = "Parcours par questions";

    private bool _vueParcoursActive = true;

    /// <summary>Parcours par questions (D50) : une autre façon de remplir la même saisie.</summary>
    public ParcoursTaxeFonciere Parcours { get; private set; } = null!;

    /// <summary>Bloc du résultat en phrases, affiché dans le parcours ; la vue experte ne l'affiche pas.</summary>
    public BlocPhrasesTaxeFonciere Phrases { get; private set; } = null!;

    /// <summary>Vrai si la vue active est le parcours par questions (vrai à l'ouverture, jamais mémorisé).</summary>
    public bool VueParcoursActive => _vueParcoursActive;

    /// <summary>Vrai si la vue active est la vue experte.</summary>
    public bool VueExperteActive => !_vueParcoursActive;

    /// <summary>Libellé du bouton de bascule, toujours visible : « Vue experte » en parcours, « Parcours par questions » en vue experte.</summary>
    public string LibelleBascule => _vueParcoursActive ? LibelleVueExperte : LibelleParcours;

    /// <summary>Passe à la vue experte ; la saisie, le résultat et le document ne changent pas.</summary>
    public void BasculerVersVueExperte() => DefinirVue(false);

    /// <summary>Passe au parcours par questions ; la saisie, le résultat et le document ne changent pas.</summary>
    public void BasculerVersParcours() => DefinirVue(true);

    private void CreerParcours()
    {
        Parcours = new ParcoursTaxeFonciere(this);
        Phrases = new BlocPhrasesTaxeFonciere(this);
    }

    private void DefinirVue(bool parcours)
    {
        if (_vueParcoursActive == parcours)
        {
            return;
        }

        _vueParcoursActive = parcours;
        Notifier(nameof(VueParcoursActive));
        Notifier(nameof(VueExperteActive));
        Notifier(nameof(LibelleBascule));
    }
}
