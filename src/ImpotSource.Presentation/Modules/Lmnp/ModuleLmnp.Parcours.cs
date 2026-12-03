using System;
using ImpotSource.Presentation.Modules.Lmnp.Parcours;
using ImpotSource.Presentation.Modules.Lmnp.Phrases;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Presentation.Modules.Lmnp;

public sealed partial class ModuleLmnp
{
    /// <summary>Parcours par questions (D50, J32) ; nul tant que la coquille n'a pas fourni la saisie de l'IR.</summary>
    public ParcoursLmnp Parcours { get; private set; } = null!;

    /// <summary>Bloc du résultat en phrases ; nul tant que la coquille n'a pas fourni la saisie de l'IR.</summary>
    public BlocPhrasesLmnp Phrases { get; private set; } = null!;

    /// <summary>Libellé du bouton qui mène à la vue experte (affiché en parcours).</summary>
    public const string LibelleVueExperte = "Vue experte";

    /// <summary>Libellé du bouton qui mène au parcours par questions (affiché en vue experte).</summary>
    public const string LibelleParcours = "Parcours par questions";

    private bool _vueParcoursActive = true;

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

    private Func<ResultatIrPourLmnp?>? _fournisseurIr;
    private ResultatIrPourLmnp? _resultatIr;

    /// <summary>Résultat de l'IR transmis par la coquille (contrat neutre, J32) ; nul sans fournisseur.</summary>
    public ResultatIrPourLmnp? ResultatIr => _resultatIr;

    /// <summary>Fournit au module la saisie de l'IR (cases du régime simplifié et du réel déjà calculé, couple) par l'interface neutre de la coquille, et crée le parcours et son bloc de phrases.</summary>
    public void DefinirSaisieIr(ISaisieParcours ir)
    {
        Parcours = new ParcoursLmnp(this, ir);
        Phrases = new BlocPhrasesLmnp(this);
    }

    /// <summary>Branche le fournisseur du résultat de l'IR (contrat neutre) ; le module ne sait rien du module IR.</summary>
    public void DefinirFournisseurResultatIr(Func<ResultatIrPourLmnp?>? fournisseur)
    {
        _fournisseurIr = fournisseur;
        ActualiserResultatIr();
    }

    /// <summary>Relit le résultat de l'IR (appelée par la coquille à chaque changement du résultat de l'IR) et le signale.</summary>
    public void ActualiserResultatIr()
    {
        _resultatIr = _fournisseurIr?.Invoke();
        Notifier(nameof(ResultatIr));
    }
}
