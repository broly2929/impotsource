using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Threading.Tasks;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Exemples;
using ImpotSource.Presentation.Import.Empreinte;
using ImpotSource.Presentation.Modules.Accueil;
using ImpotSource.Presentation.Modules.Ir;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Regles;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Presentation.Modules;

/// <summary>
/// Coquille de l'application (D40) : liste ordonnée des modules (IR, LMNP, taxe foncière) ; seule elle relie les modules LMNP et Taxe foncière au fichier du foyer (sections « locationMeublee », contenu 2, et « taxeFonciere », contenu 3, J26) et le module LMNP au module IR (reprise des cases calculées), module actif (l'accueil au démarrage depuis J47, non mémorisé), en-tête commun (nom, version, millésime,
/// mention légale), et document du foyer et titre de fenêtre délégués au <see cref="MainViewModel"/> de l'IR (relayés). Chaque module garde son ViewModel pendant toute la
/// session : changer de module ne touche ni la saisie, ni le résultat, ni le document, et ne recalcule rien. Aucun calcul ici.
/// </summary>
public sealed class Coquille : INotifyPropertyChanged
{
    private readonly ModuleIr _ir;
    private readonly ModuleLmnp _lmnp;
    private readonly ModuleTaxeFonciere _taxeFonciere;
    private IModule _moduleActif;
    private IDialogues? _dialogues;

    /// <summary>Coquille du millésime des revenus 2025 (imposition 2026).</summary>
    public Coquille()
        : this(new MainViewModel())
    {
    }

    /// <param name="ir">ViewModel de l'IR (injectable en test, par exemple avec un optimiseur compté).</param>
    public Coquille(MainViewModel ir)
    {
        ArgumentNullException.ThrowIfNull(ir);
        _ir = new ModuleIr(ir);
        // J29 (D50) : le parcours par questions confirme, par les dialogues attachés, l'effacement des cases d'une porte répondue « non » ; sans dialogue, rien ne change.
        _ir.Parcours.Confirmation = changements => _dialogues?.ConfirmerEffacementParcours(changements) ?? false;
        // J50 : les renvois cliquables des parcours passent tous par la commande unique Naviguer.
        _ir.Parcours.Navigation = Naviguer;
        _lmnp = new ModuleLmnp(ir.ParametresLmnp);
        ir.EnregistrerSection(_lmnp);
        _lmnp.DefinirRecepteurIr(AppliquerRepriseDansIr);
        _lmnp.DefinirSaisieIr(ir.Formulaire);
        _lmnp.Parcours.Navigation = Naviguer;
        // J32 (D50) : le parcours de la location meublée écrit les cases de l'IR par l'interface neutre de sa saisie, confirme l'effacement par les dialogues attachés (les clés internes du module ne sont jamais présentées) et reçoit le résultat de l'IR par un contrat neutre.
        _lmnp.Parcours.Confirmation = changements => _dialogues?.ConfirmerEffacementParcours(changements.Select(c => c.Code.Contains('.', StringComparison.Ordinal) ? c with { Code = string.Empty } : c).ToList()) ?? false;
        _lmnp.Parcours.ConfirmationSuppression = message => _dialogues?.ConfirmerSuppressionLogement(message) ?? false;
        _lmnp.DefinirFournisseurResultatIr(() => ResultatIr(ir));
        var taxeFonciere = new ModuleTaxeFonciere(FabriqueParametres.TaxeFonciere(ir.AnneeRevenus));
        ir.EnregistrerSection(taxeFonciere);
        // J31 (D50) : même confirmation pour le parcours de la taxe foncière ; ses cases n'ont pas de code de la déclaration, les codes internes ne sont jamais présentés (code vide).
        taxeFonciere.Parcours.Navigation = Naviguer;
        taxeFonciere.Parcours.Confirmation = changements => _dialogues?.ConfirmerEffacementParcours(changements.Select(c => c with { Code = string.Empty }).ToList()) ?? false;
        // J27 (D49) : le module Taxe foncière reprend, au clic seulement, le RFR et les parts calculés par l'IR par un contrat neutre ; la coquille relaie le changement de résultat pour l'état du bouton, sans rien copier.
        taxeFonciere.DefinirFournisseurValeursIr(() => ValeursIr(ir));
        _taxeFonciere = taxeFonciere;
        Modules = [_ir, _lmnp, taxeFonciere];
        // J47 : la page d'accueil est le premier élément de la barre et l'élément actif au démarrage ; Modules reste la liste des trois modules.
        Accueil = new ModuleAccueil(this);
        ElementsBarre = [Accueil, _ir, _lmnp, taxeFonciere];
        _moduleActif = Accueil;
        _lmnp.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(ModuleLmnp.EstCalcule) or nameof(ModuleLmnp.CasesPourIr))
            {
                Accueil.Actualiser();
            }
        };
        taxeFonciere.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(ModuleTaxeFonciere.EstCalcule) or nameof(ModuleTaxeFonciere.PeutReprendreDeLIr))
            {
                Accueil.Actualiser();
            }
        };
        ir.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(MainViewModel.TitreFenetre) or nameof(MainViewModel.Document))
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(e.PropertyName));
                Accueil.Actualiser();
            }
            else if (e.PropertyName is nameof(MainViewModel.Etat) or nameof(MainViewModel.MessagesRefusMoteur))
            {
                _lmnp.ActualiserResultatIr();
                Accueil.Actualiser();
            }
            else if (e.PropertyName is nameof(MainViewModel.Resultat))
            {
                taxeFonciere.ActualiserReprise();
                _lmnp.ActualiserResultatIr();
                Accueil.Actualiser();
            }
        };
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Modules dans l'ordre d'affichage (fixe) : IR, LMNP, taxe foncière (l'accueil n'en fait pas partie, voir <see cref="ElementsBarre"/>).</summary>
    public IReadOnlyList<IModule> Modules { get; }

    /// <summary>Page d'accueil par tâches (J47).</summary>
    public ModuleAccueil Accueil { get; }

    /// <summary>Éléments de la barre latérale dans l'ordre (fixe) : accueil, IR, LMNP, taxe foncière.</summary>
    public IReadOnlyList<IModule> ElementsBarre { get; }

    /// <summary>
    /// Élément actif de la barre (l'accueil au démarrage, J47). Un élément étranger à la barre est refusé ; null est ignoré (une liaison de sélection peut le poser transitoirement) et la valeur
    /// courante est renotifiée pour que la vue la reprenne.
    /// </summary>
    public IModule ModuleActif
    {
        get => _moduleActif;
        set
        {
            if (value is null)
            {
                Notifier(nameof(ModuleActif));
                return;
            }

            if (!ElementsBarre.Contains(value))
            {
                throw new ArgumentException("Ce module n'appartient pas à la coquille.", nameof(value));
            }

            if (ReferenceEquals(value, _moduleActif))
            {
                return;
            }

            _moduleActif = value;
            if (ReferenceEquals(value, Accueil))
            {
                Accueil.Actualiser();
            }

            Notifier(nameof(ModuleActif));
        }
    }

    /// <summary>ViewModel du module IR (saisie, résultat, trace, variantes).</summary>
    public MainViewModel Ir => _ir.ViewModel;

    public string NomApplication => InformationsApplication.Nom;

    public string Version => InformationsApplication.Version;

    /// <summary>« ImpotSource 0.39.0 ».</summary>
    public string NomEtVersion => InformationsApplication.Nom + " " + InformationsApplication.Version;

    /// <summary>« Revenus 2025 — imposition 2026 ».</summary>
    public string Millesime => Ir.Millesime;

    /// <summary>Mention légale de SPEC § 1 : bandeau non masquable, quel que soit le module actif.</summary>
    public string MentionLegale => Ir.MentionLegale;

    /// <summary>Contenu de la fenêtre « À propos » (D30).</summary>
    public APropos APropos => Ir.APropos;

    /// <summary>Titre de la fenêtre (D28, D30) : délégué à l'IR.</summary>
    public string TitreFenetre => Ir.TitreFenetre;

    /// <summary>Document du foyer (D28) : un seul fichier par foyer, quel que soit le module actif ; null tant que <see cref="AttacherDocument"/> n'a pas été appelé.</summary>
    public DocumentFoyer? Document => Ir.Document;

    /// <summary>Attache l'enregistrement du foyer (voir <see cref="MainViewModel.AttacherDocument"/>). Une seule fois.</summary>
    public DocumentFoyer AttacherDocument(IStockageFoyer stockage, IProtectionCompte compte, IDialogues dialogues, IPressePapiers? pressePapiers = null)
    {
        var document = Ir.AttacherDocument(stockage, compte, dialogues, pressePapiers);
        _dialogues = dialogues;
        // J47 : le chemin, la marque d'exemple et l'état modifié du document nourrissent l'étape 1 de l'accueil (lecture seule).
        document.PropertyChanged += (_, _) => Accueil.Actualiser();
        var cibleAvis = new CibleImportAvisImpotRevenu(_ir, _taxeFonciere, () => ValeursIr(Ir), () => !_lmnp.AucunLogement);
        document.DefinirCiblesImport([cibleAvis, new CibleImportLmnp(_lmnp), new CibleImportTaxeFonciere(_taxeFonciere)]);
        // J37 (D56) : le module Location meublée importe la liasse 2033 par le document du foyer ; seuls les descripteurs de ce module lui sont proposés.
        var descripteursLmnp = RegistreDescripteurs.Tous().Where(d => d.Module == ModuleCible.LocationMeublee).ToList();
        // J40 (D59) : plus de message avant le sélecteur de PDF ; sans logement, la relecture propose « Nouveau logement » (créé seulement au clic sur « Appliquer »).
        _lmnp.DefinirImporteurLiasse(() => document.ImporterDocumentAsync(descripteursLmnp));
        // J38 (D57) : le module Taxe foncière importe l'avis de taxe foncière par le document du foyer ; seuls les descripteurs de ce module lui sont proposés. Le foyer ouvert est complété, jamais remplacé.
        var descripteursTf = RegistreDescripteurs.Tous().Where(d => d.Module == ModuleCible.TaxeFonciere).ToList();
        // J54, étape 3 (D73 partie 3) : si le revenu net cadastral est resté vide après « Appliquer », le module le dit (phrase fixe) ; le message est effacé au nouvel import et au changement de foyer.
        _taxeFonciere.DefinirImporteurAvis(() => ImporterAvisTaxeFonciereAsync(document, descripteursTf));
        // J39 (D58), J54 (D73) : le module Impôt sur le revenu importe la déclaration de revenus ou l'avis d'impôt par le document du foyer, par un seul bouton qui reconnaît le document après le choix du PDF ; seuls les descripteurs d'avis de ce
        // module lui sont proposés (la cible de l'avis écrit aussi, hors IR, le RFR proposé à la taxe foncière). Le menu Fichier suit le même chemin (DefinirImporteurIr).
        var descripteursIr = RegistreDescripteurs.Tous().Where(d => d.Module == ModuleCible.Ir).ToList();
        // J46 : après « Appliquer », le module IR dit ce que l'avis a écrit dans la taxe foncière (comparaison avant/après des deux champs de « Ma situation » ; le module IR ne connaît pas la taxe foncière) ; le message est effacé au changement de foyer.
        // J54 : une déclaration n'écrit rien dans la taxe foncière : aucun message (la phrase de destination de la cible de l'avis peut dater d'un import précédent).
        Task<bool> ImporterDeclarationOuAvis() => ImporterDeclarationOuAvisAsync(document, cibleAvis, descripteursIr);
        _ir.DefinirImporteurAvis(ImporterDeclarationOuAvis);
        document.DefinirImporteurIr(ImporterDeclarationOuAvis);
        // Abonnement unique : retiré avant d'être posé (le gestionnaire est une méthode, donc retirable).
        _taxeFonciere.SectionChargee -= EffacerMessageImport;
        _taxeFonciere.SectionChargee += EffacerMessageImport;
        return document;
    }

    private async Task<bool> ImporterAvisTaxeFonciereAsync(DocumentFoyer document, IReadOnlyList<DescripteurDocument> descripteursTf)
    {
        _taxeFonciere.DefinirMessageImport(string.Empty);
        var ecrit = await document.ImporterDocumentAsync(descripteursTf);
        // Pas de message pour « Annuler » ni pour un refus : seulement si l'avis a été appliqué (écrit, ou valeurs déjà identiques).
        if ((ecrit || document.DernierImportSansChangement) && _taxeFonciere.RevenuNet.EstVide)
        {
            _taxeFonciere.DefinirMessageImport(TextesImportTaxeFonciere.MessageRevenuNetASaisir);
        }

        return ecrit;
    }

    private async Task<bool> ImporterDeclarationOuAvisAsync(DocumentFoyer document, CibleImportAvisImpotRevenu cibleAvis, IReadOnlyList<DescripteurDocument> descripteursIr)
    {
        _ir.DefinirMessageImport(string.Empty);
        var rfrAvant = _taxeFonciere.Situation.Rfr.Texte;
        var partsAvant = _taxeFonciere.Situation.Parts.Texte;
        var irAvant = InstantaneIr();
        var ecrit = await document.ImporterDeclarationOuAvisAsync(descripteursIr);
        // Pas de message pour « Annuler », pour une déclaration, ni pour l'avis des revenus 2024 (sans phrase de destination).
        if (!document.DernierImportEstDeclaration && (ecrit || document.DernierImportSansChangement) && cibleAvis.PhraseDestination is not null)
        {
            _ir.DefinirMessageImport(TextesCibleImportAvisImpotRevenu.MessageApresImport(
                !string.Equals(rfrAvant, _taxeFonciere.Situation.Rfr.Texte, StringComparison.Ordinal),
                !string.Equals(partsAvant, _taxeFonciere.Situation.Parts.Texte, StringComparison.Ordinal),
                !string.Equals(irAvant, InstantaneIr(), StringComparison.Ordinal),
                cibleAvis.ControleDeBouclage()));
        }

        return ecrit;
    }

    /// <summary>Texte de toutes les cases du module Impôt sur le revenu (J54) : sert à dire si un avis a écrit dans l'impôt sur le revenu.</summary>
    private string InstantaneIr() => string.Join('\u001f', _ir.ViewModel.Formulaire.Champs.Select(c => c.Texte));

    private void EffacerMessageImport()
    {
        _ir.DefinirMessageImport(string.Empty);
        _taxeFonciere.DefinirMessageImport(string.Empty);
    }

    /// <summary>
    /// Ouvre un exemple fictif (J33, D50) par le document du foyer (confirmation d'abandon, chargement, état du document), puis active le module d'ouverture de l'exemple sur son parcours par questions. Refus ou échec : rien ne change,
    /// module actif compris. Vrai si l'exemple a été ouvert.
    /// </summary>
    public bool OuvrirExemple(ExempleFictif exemple)
    {
        ArgumentNullException.ThrowIfNull(exemple);
        var document = Document ?? throw new InvalidOperationException("Le document du foyer n'est pas attaché.");
        if (!document.OuvrirExemple(exemple))
        {
            return false;
        }

        var module = Modules.Single(m => string.Equals(m.Identifiant, exemple.IdentifiantModule, StringComparison.Ordinal));
        switch (module)
        {
            case ModuleIr ir:
                ir.BasculerVersParcours();
                break;
            case ModuleLmnp lmnp:
                lmnp.BasculerVersParcours();
                break;
            case ModuleTaxeFonciere taxeFonciere:
                taxeFonciere.BasculerVersParcours();
                break;
        }

        ModuleActif = module;
        return true;
    }

    /// <summary>
    /// Tâche de la page d'accueil (J47) : active le module de la tâche sur son parcours par questions (ou, pour « Comparer des options », sur la vue experte de l'IR, onglet Variantes), déplie la liste « Où importer »
    /// sans ouvrir de sélecteur de fichier, ou demande la fenêtre des exemples (<see cref="SuiteTache.ProposerExemples"/> : c'est l'application qui l'ouvre, et annuler laisse l'accueil actif). Aucun calcul.
    /// </summary>
    public SuiteTache OuvrirTache(IdTache tache)
    {
        switch (tache)
        {
            case IdTache.ConnaitreImpot:
                _ir.BasculerVersParcours();
                ModuleActif = _ir;
                break;
            case IdTache.VerifierTaxeFonciere:
                _taxeFonciere.BasculerVersParcours();
                ModuleActif = _taxeFonciere;
                break;
            case IdTache.DeclarerLocationMeublee:
                _lmnp.BasculerVersParcours();
                ModuleActif = _lmnp;
                break;
            case IdTache.ComparerOptions:
                Naviguer(new DestinationRenvoi(ModuleIr.IdentifiantIr, VueRenvoi.Experte, MainViewModel.OngletVariantes));
                break;
            case IdTache.ImporterDocuments:
                Accueil.AfficherImports();
                break;
            case IdTache.OuvrirExemple:
                return SuiteTache.ProposerExemples;
            default:
                throw new ArgumentOutOfRangeException(nameof(tache));
        }

        return SuiteTache.Aucune;
    }

    /// <summary>
    /// Commande unique de navigation des renvois cliquables (J50) : active le module de la destination, sa vue (parcours, vue experte ou vue en cours) et, en vue experte, son onglet. Toute la destination est validée avant le premier effet :
    /// module inconnu, onglet inexistant ou onglet donné sans la vue experte lèvent <see cref="ArgumentException"/> et rien ne change. Aucun calcul, ni la saisie, ni le résultat, ni le document ne sont touchés.
    /// </summary>
    public void Naviguer(DestinationRenvoi destination)
    {
        ArgumentNullException.ThrowIfNull(destination);
        var module = Modules.FirstOrDefault(m => string.Equals(m.Identifiant, destination.Module, StringComparison.Ordinal))
            ?? throw new ArgumentException("Module inconnu : " + destination.Module, nameof(destination));
        if (!Enum.IsDefined(destination.Vue))
        {
            throw new ArgumentException("Vue inconnue.", nameof(destination));
        }

        if (destination.Onglet is { } onglet)
        {
            IReadOnlyList<string> onglets = module switch
            {
                ModuleIr => MainViewModel.OngletsExperts,
                ModuleLmnp => OngletsLmnp.Groupes.SelectMany(g => g.Onglets).ToList(),
                _ => [],
            };
            if (destination.Vue != VueRenvoi.Experte || !onglets.Contains(onglet, StringComparer.Ordinal))
            {
                throw new ArgumentException("Onglet inconnu : " + onglet, nameof(destination));
            }
        }

        switch (module)
        {
            case ModuleIr ir:
                BasculerVers(destination.Vue, ir.BasculerVersParcours, ir.BasculerVersVueExperte);
                if (destination.Onglet is { } ongletIr)
                {
                    Ir.OngletActif = ongletIr;
                }

                break;
            case ModuleLmnp lmnp:
                BasculerVers(destination.Vue, lmnp.BasculerVersParcours, lmnp.BasculerVersVueExperte);
                if (destination.Onglet is { } ongletLmnp)
                {
                    lmnp.OngletActif = ongletLmnp;
                }

                break;
            case ModuleTaxeFonciere taxeFonciere:
                BasculerVers(destination.Vue, taxeFonciere.BasculerVersParcours, taxeFonciere.BasculerVersVueExperte);
                break;
        }

        ModuleActif = module;
    }

    private static void BasculerVers(VueRenvoi vue, Action parcours, Action experte)
    {
        switch (vue)
        {
            case VueRenvoi.Parcours:
                parcours();
                break;
            case VueRenvoi.Experte:
                experte();
                break;
        }
    }

    /// <summary>Vrai si les cases calculées par le module LMNP sont déjà celles du module IR (aucune case différente) : lecture seule pour l'étape 2 de l'accueil.</summary>
    internal bool RepriseLmnpAJour => _lmnp.CasesPourIr is { } reprise && ChangementsReprise(reprise).Count == 0;

    private List<ChangementCaseIr> ChangementsReprise(ReprisePourIr reprise)
    {
        var formulaire = Ir.Formulaire;
        var changements = new List<ChangementCaseIr>();
        foreach (var c in reprise.Cases)
        {
            var champ = formulaire[c.Code];
            var ancienne = ValidationSaisie.Normaliser(champ.Texte);
            if (!string.Equals(ancienne, c.Valeur, StringComparison.Ordinal))
            {
                changements.Add(new ChangementCaseIr(c.Code, champ.Libelle, ancienne, c.Valeur));
            }
        }

        return changements;
    }

    /// <summary>
    /// Applique au module IR les cases calculées par le module LMNP (J19) : les cases du contrat remplacent la saisie de l'IR (une valeur vide vide la case) ; si une saisie existante différente serait
    /// écrasée, confirmation par <see cref="IDialogues.ConfirmerRepriseDansIr"/> (refus ou dialogues non attachés : aucune case ne change). Un seul recalcul de l'IR, après toutes les cases.
    /// </summary>
    private ResultatRepriseIr AppliquerRepriseDansIr(ReprisePourIr reprise)
    {
        var formulaire = Ir.Formulaire;
        var changements = ChangementsReprise(reprise);
        if (changements.Count == 0)
        {
            return new ResultatRepriseIr(true, "Aucune case à modifier : les cases du module Impôt sur le revenu sont déjà à jour.");
        }

        if (changements.Any(c => c.Ancienne.Length > 0))
        {
            if (_dialogues is null)
            {
                return new ResultatRepriseIr(false, "Reprise refusée : une saisie existante serait écrasée et aucune confirmation n'est possible (fichier du foyer non attaché).");
            }

            if (!_dialogues.ConfirmerRepriseDansIr(changements))
            {
                return new ResultatRepriseIr(false, "Reprise annulée : aucune case du module Impôt sur le revenu n'a été modifiée.");
            }
        }

        using (Ir.GrouperModifications())
        {
            foreach (var c in changements)
            {
                formulaire[c.Code].Texte = c.Nouvelle;
            }
        }

        return new ResultatRepriseIr(true, string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Reprise effectuée : {changements.Count} case(s) modifiée(s) dans le module Impôt sur le revenu."));
    }

    /// <summary>Résultat de l'IR pour le module Location meublée (J32) : résultat détaillé, refus du moteur et ses messages, repris tels quels.</summary>
    private static ResultatIrPourLmnp ResultatIr(MainViewModel ir)
        => new(ir.Resultat, ir.EstRefuse, ir.MessagesRefusMoteur.Count > 0 ? ir.MessagesRefusMoteur : ir.MessageRefus is { } m ? [m] : []);

    /// <summary>Valeurs calculées par l'IR pour la taxe foncière (revenu fiscal de référence et nombre de parts), ou nul si l'IR n'a pas de résultat.</summary>
    private static ValeursIrPourTaxeFonciere? ValeursIr(MainViewModel ir)
        => ir.Resultat is { } r ? new ValeursIrPourTaxeFonciere(r.Ligne(ClesResultat.Rfr).Valeur, r.Ligne(ClesResultat.NombreParts).Valeur) : null;

    private void Notifier(string nom) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));
}
