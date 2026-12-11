using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Regles.Documents;
using ImpotSource.Presentation.Modules.Ir.Parcours;
using ImpotSource.Presentation.Modules.Ir.Phrases;

namespace ImpotSource.Presentation.Modules.Ir;

/// <summary>
/// Module « Impôt sur le revenu » (D40) : enveloppe le <see cref="MainViewModel"/> existant, inchangé dans ses calculs et sa saisie ; il en est la vue. Depuis J29 (D50), il porte aussi le parcours par
/// questions (<see cref="Parcours"/>), vue active au démarrage ; la vue experte (écran historique) reste toujours accessible. La vue active n'est jamais mémorisée d'une session à l'autre, et ni l'ouverture,
/// ni l'enregistrement, ni l'import ne la changent.
/// </summary>
public sealed class ModuleIr : IModule, ICibleImport, INotifyPropertyChanged
{
    public const string IdentifiantIr = "ir";

    /// <summary>Libellé du bouton qui mène à la vue experte (affiché en parcours) : il décrit l'action, avec la touche d'accès T (J49).</summary>
    public const string LibelleVueExperte = "Afficher _toutes les cases";

    /// <summary>Libellé du bouton qui mène au parcours par questions (affiché en vue experte) : il décrit l'action, avec la touche d'accès Q (J49).</summary>
    public const string LibelleParcours = "Revenir aux _questions";

    /// <summary>Nom de la vue experte, repris par l'infobulle et le texte d'aide du bouton de bascule (les textes existants disent « vue experte »).</summary>
    public const string NomVueExperte = "Vue experte";

    /// <summary>Nom du parcours par questions, repris par l'infobulle et le texte d'aide du bouton de bascule.</summary>
    public const string NomParcours = "Parcours par questions";

    private bool _vueParcoursActive = true;
    private IReadOnlyList<BlocAide>? _aide;
    private Func<Task<bool>>? _importeurAvis;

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

    /// <summary>Titre de la fenêtre du glossaire (J49), bouton « Ouvrir le glossaire » de la barre.</summary>
    public string TitreFenetreAide => "Glossaire de l'impôt sur le revenu";

    /// <summary>Nom accessible de la fenêtre du glossaire (J49) : son titre.</summary>
    public string NomFenetreAide => TitreFenetreAide;

    /// <summary>Glossaire du parcours en blocs d'aide (J49), affiché dans la fenêtre d'aide réutilisée : mêmes termes, mêmes sources que dans le parcours.</summary>
    public IReadOnlyList<BlocAide> Aide => _aide ??= BlocsGlossaire.Construire(Parcours.Glossaire);

    /// <summary>Vrai si la vue active est le parcours par questions (vrai au démarrage, jamais mémorisé).</summary>
    public bool VueParcoursActive => _vueParcoursActive;

    /// <summary>Vrai si la vue active est la vue experte.</summary>
    public bool VueExperteActive => !_vueParcoursActive;

    /// <summary>Libellé du bouton de bascule, toujours visible : « Afficher _toutes les cases » en parcours, « Revenir aux _questions » en vue experte (le « _ » marque la touche d'accès).</summary>
    public string LibelleBascule => _vueParcoursActive ? LibelleVueExperte : LibelleParcours;

    /// <summary>Nom accessible (lecteur d'écran) du bouton de bascule : le libellé sans le « _ » de la touche d'accès.</summary>
    public string NomBascule => LibelleBascule.Replace("_", string.Empty, System.StringComparison.Ordinal);

    /// <summary>Infobulle et texte d'aide du bouton de bascule : le nom de la vue qu'il affiche, « Vue experte » ou « Parcours par questions ».</summary>
    public string InfobulleBascule => _vueParcoursActive ? NomVueExperte : NomParcours;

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

    ModuleCible ICibleImport.Module => ModuleCible.Ir;

    IChampImport? ICibleImport.Resoudre(string code) =>
        ViewModel.Formulaire.Champs.FirstOrDefault(c => string.Equals(c.Code, code, StringComparison.Ordinal)) is { } champ ? new ChampImportIr(champ, ViewModel.AnneeRevenus) : null;

    IDisposable ICibleImport.GrouperModifications() => ViewModel.GrouperModifications();

    /// <summary>Vrai si la coquille a branché l'import d'un document (un foyer est ouvert : le document du foyer est attaché).</summary>
    public bool PeutImporterAvis => _importeurAvis is not null;

    /// <summary>Infobulle du bouton d'import : ce que fait le clic, ou pourquoi il est inactif (aucun foyer ouvert), dite avant tout choix de fichier.</summary>
    public string InfobulleImporterAvis => PeutImporterAvis ? TextesImportAvisImpotRevenu.InfobulleImporterAvis : TextesImportAvisImpotRevenu.InfobulleAucunFoyer;

    /// <summary>Branche l'import de l'avis (par le document du foyer) ; null le débranche. Le module ne connaît ni le document ni le fichier (D40).</summary>
    public void DefinirImporteurAvis(Func<Task<bool>>? importeur)
    {
        _importeurAvis = importeur;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(PeutImporterAvis)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(InfobulleImporterAvis)));
    }

    /// <summary>Importe un avis d'impôt sur le revenu (PDF) : choix du fichier, relecture, écriture des lignes retenues. Vrai si au moins une valeur a été écrite ; faux sans foyer ouvert (rien n'est ouvert ni écrit).</summary>
    public Task<bool> ImporterAvisAsync()
    {
        DefinirMessageImport(string.Empty);
        return _importeurAvis is { } importeur ? importeur() : Task.FromResult(false);
    }

    /// <summary>Message après « Appliquer » un avis (J46) : ce qui a été écrit ailleurs que dans ce module (texte neutre donné par la coquille) ; vide au nouvel import et au changement de foyer.</summary>
    public string MessageImport { get; private set; } = string.Empty;

    /// <summary>Vrai s'il y a un message d'import à afficher.</summary>
    public bool AMessageImport => MessageImport.Length > 0;

    /// <summary>Pose (ou efface, avec un texte vide) le message d'import ; notifie seulement s'il change. Le module ne sait pas où l'avis a écrit (D40).</summary>
    public void DefinirMessageImport(string message)
    {
        ArgumentNullException.ThrowIfNull(message);
        if (string.Equals(message, MessageImport, StringComparison.Ordinal))
        {
            return;
        }

        MessageImport = message;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(MessageImport)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(AMessageImport)));
    }

    private void Definir(bool parcours)
    {
        if (_vueParcoursActive == parcours)
        {
            return;
        }

        _vueParcoursActive = parcours;
        foreach (var nom in new[] { nameof(VueParcoursActive), nameof(VueExperteActive), nameof(LibelleBascule), nameof(NomBascule), nameof(InfobulleBascule) })
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));
        }
    }
}
