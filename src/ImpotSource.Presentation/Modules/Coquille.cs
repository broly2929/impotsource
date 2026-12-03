using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Exemples;
using ImpotSource.Presentation.Import.Empreinte;
using ImpotSource.Presentation.Modules.Ir;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Regles;

namespace ImpotSource.Presentation.Modules;

/// <summary>
/// Coquille de l'application (D40) : liste ordonnée des modules (IR, LMNP, taxe foncière) ; seule elle relie les modules LMNP et Taxe foncière au fichier du foyer (sections « locationMeublee », contenu 2, et « taxeFonciere », contenu 3, J26) et le module LMNP au module IR (reprise des cases calculées), module actif (IR au démarrage, non mémorisé), en-tête commun (nom, version, millésime,
/// mention légale), et document du foyer et titre de fenêtre délégués au <see cref="MainViewModel"/> de l'IR (relayés). Chaque module garde son ViewModel pendant toute la
/// session : changer de module ne touche ni la saisie, ni le résultat, ni le document, et ne recalcule rien. Aucun calcul ici.
/// </summary>
public sealed class Coquille : INotifyPropertyChanged
{
    private readonly ModuleIr _ir;
    private readonly ModuleLmnp _lmnp;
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
        _lmnp = new ModuleLmnp(ir.ParametresLmnp);
        ir.EnregistrerSection(_lmnp);
        _lmnp.DefinirRecepteurIr(AppliquerRepriseDansIr);
        _lmnp.DefinirSaisieIr(ir.Formulaire);
        // J32 (D50) : le parcours de la location meublée écrit les cases de l'IR par l'interface neutre de sa saisie, confirme l'effacement par les dialogues attachés (les clés internes du module ne sont jamais présentées) et reçoit le résultat de l'IR par un contrat neutre.
        _lmnp.Parcours.Confirmation = changements => _dialogues?.ConfirmerEffacementParcours(changements.Select(c => c.Code.Contains('.', StringComparison.Ordinal) ? c with { Code = string.Empty } : c).ToList()) ?? false;
        _lmnp.Parcours.ConfirmationSuppression = message => _dialogues?.ConfirmerSuppressionLogement(message) ?? false;
        _lmnp.DefinirFournisseurResultatIr(() => ResultatIr(ir));
        var taxeFonciere = new ModuleTaxeFonciere(FabriqueParametres.TaxeFonciere(ir.AnneeRevenus));
        ir.EnregistrerSection(taxeFonciere);
        // J31 (D50) : même confirmation pour le parcours de la taxe foncière ; ses cases n'ont pas de code de la déclaration, les codes internes ne sont jamais présentés (code vide).
        taxeFonciere.Parcours.Confirmation = changements => _dialogues?.ConfirmerEffacementParcours(changements.Select(c => c with { Code = string.Empty }).ToList()) ?? false;
        // J27 (D49) : le module Taxe foncière reprend, au clic seulement, le RFR et les parts calculés par l'IR par un contrat neutre ; la coquille relaie le changement de résultat pour l'état du bouton, sans rien copier.
        taxeFonciere.DefinirFournisseurValeursIr(() => ValeursIr(ir));
        Modules = [_ir, _lmnp, taxeFonciere];
        _moduleActif = _ir;
        ir.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(MainViewModel.TitreFenetre) or nameof(MainViewModel.Document))
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(e.PropertyName));
            }
            else if (e.PropertyName is nameof(MainViewModel.Etat) or nameof(MainViewModel.MessagesRefusMoteur))
            {
                _lmnp.ActualiserResultatIr();
            }
            else if (e.PropertyName is nameof(MainViewModel.Resultat))
            {
                taxeFonciere.ActualiserReprise();
                _lmnp.ActualiserResultatIr();
            }
        };
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Modules dans l'ordre d'affichage (fixe) : IR, LMNP, taxe foncière.</summary>
    public IReadOnlyList<IModule> Modules { get; }

    /// <summary>
    /// Module actif (IR au démarrage). Un module étranger à la liste est refusé ; null est ignoré (une liaison de sélection peut le poser transitoirement) et la valeur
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

            if (!Modules.Contains(value))
            {
                throw new ArgumentException("Ce module n'appartient pas à la coquille.", nameof(value));
            }

            if (ReferenceEquals(value, _moduleActif))
            {
                return;
            }

            _moduleActif = value;
            Notifier(nameof(ModuleActif));
        }
    }

    /// <summary>ViewModel du module IR (saisie, résultat, trace, variantes).</summary>
    public MainViewModel Ir => _ir.ViewModel;

    public string NomApplication => InformationsApplication.Nom;

    public string Version => InformationsApplication.Version;

    /// <summary>« ImpotSource 0.33.0 ».</summary>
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
        return document;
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
    /// Applique au module IR les cases calculées par le module LMNP (J19) : les cases du contrat remplacent la saisie de l'IR (une valeur vide vide la case) ; si une saisie existante différente serait
    /// écrasée, confirmation par <see cref="IDialogues.ConfirmerRepriseDansIr"/> (refus ou dialogues non attachés : aucune case ne change). Un seul recalcul de l'IR, après toutes les cases.
    /// </summary>
    private ResultatRepriseIr AppliquerRepriseDansIr(ReprisePourIr reprise)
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
