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
/// Coquille de l'application (D40) : liste ordonnée des modules (IR, LMNP, taxe foncière), module actif (IR au démarrage, non mémorisé), en-tête commun (nom, version, millésime,
/// mention légale), et document du foyer et titre de fenêtre délégués au <see cref="MainViewModel"/> de l'IR (relayés). Chaque module garde son ViewModel pendant toute la
/// session : changer de module ne touche ni la saisie, ni le résultat, ni le document, et ne recalcule rien. Aucun calcul ici.
/// </summary>
public sealed class Coquille : INotifyPropertyChanged
{
    private readonly ModuleIr _ir;
    private IModule _moduleActif;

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
        Modules = [_ir, new ModuleLmnp(), new ModuleTaxeFonciere()];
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

    /// <summary>« ImpotSource 0.15.0 ».</summary>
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
    public DocumentFoyer AttacherDocument(IStockageFoyer stockage, IProtectionCompte compte, IDialogues dialogues, IPressePapiers? pressePapiers = null) =>
        Ir.AttacherDocument(stockage, compte, dialogues, pressePapiers);

    private void Notifier(string nom) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));
}
