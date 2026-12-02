using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using ImpotSource.Presentation.Enregistrement;
using ImpotSource.Presentation.Import.Empreinte;
using ImpotSource.Presentation.Modules.Ir;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Modules.TaxeFonciere;

namespace ImpotSource.Presentation.Modules;

/// <summary>
/// Coquille de l'application (D40) : liste ordonnée des modules (IR, LMNP, taxe foncière) ; seule elle relie le module LMNP au fichier du foyer (section « locationMeublee », contenu 2) et au module IR (reprise des cases calculées), module actif (IR au démarrage, non mémorisé), en-tête commun (nom, version, millésime,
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
        _lmnp = new ModuleLmnp(ir.ParametresLmnp);
        ir.EnregistrerSection(_lmnp);
        _lmnp.DefinirRecepteurIr(AppliquerRepriseDansIr);
        Modules = [_ir, _lmnp, new ModuleTaxeFonciere()];
        _moduleActif = _ir;
        ir.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is nameof(MainViewModel.TitreFenetre) or nameof(MainViewModel.Document))
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(e.PropertyName));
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

    /// <summary>« ImpotSource 0.24.0 ».</summary>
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

    private void Notifier(string nom) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));
}
