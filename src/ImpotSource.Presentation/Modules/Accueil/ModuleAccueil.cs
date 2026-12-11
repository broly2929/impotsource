using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using ImpotSource.Presentation.Modules.Ir;
using ImpotSource.Presentation.Modules.Ir.Parcours;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Modules.TaxeFonciere;

namespace ImpotSource.Presentation.Modules.Accueil;

/// <summary>
/// Page d'accueil (J47, D60 arbitrage 2 (a)) : premier élément de la barre latérale et élément actif au démarrage. Six tâches, quatre étapes conseillées (« l'ordre est conseillé, jamais imposé ») et la liste « Où importer ». L'état de chaque
/// étape est LU sur les propriétés existantes de la coquille et des modules : aucun calcul, aucun recalcul, aucune écriture dans le foyer. Les tâches passent par la coquille (<see cref="Coquille.OuvrirTache"/>).
/// </summary>
public sealed class ModuleAccueil : IModule, INotifyPropertyChanged
{
    private readonly Coquille _coquille;
    private bool _importsAffiches;

    internal ModuleAccueil(Coquille coquille)
    {
        _coquille = coquille;
        Taches =
        [
            new(IdTache.ConnaitreImpot, TextesAccueil.LibelleConnaitreImpot, TextesAccueil.ConnaitreImpot, 'I', true),
            new(IdTache.VerifierTaxeFonciere, TextesAccueil.LibelleVerifierTaxeFonciere, TextesAccueil.VerifierTaxeFonciere, 'T', false),
            new(IdTache.DeclarerLocationMeublee, TextesAccueil.LibelleDeclarerLocationMeublee, TextesAccueil.DeclarerLocationMeublee, 'L', false),
            new(IdTache.ImporterDocuments, TextesAccueil.LibelleImporterDocuments, TextesAccueil.ImporterDocuments, 'D', false),
            new(IdTache.ComparerOptions, TextesAccueil.LibelleComparerOptions, TextesAccueil.ComparerOptions, 'C', false),
            new(IdTache.OuvrirExemple, TextesAccueil.LibelleOuvrirExemple, TextesAccueil.OuvrirExemple, 'E', false),
        ];
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Identifiant => "accueil";

    public string Nom => TextesAccueil.Nom;

    public string? Icone => null;

    public object Vue => this;

    public EtatModule Etat => EtatModule.Disponible;

    public bool EstAVenir => false;

    public string EtatAffiche => "Disponible";

    public string Mention => string.Empty;

    /// <summary>Les six tâches, dans l'ordre du cadrage.</summary>
    public IReadOnlyList<TacheAccueil> Taches { get; }

    public string TitreEtapes => TextesAccueil.TitreEtapes;

    public string PhraseOrdre => TextesAccueil.PhraseOrdre;

    public string TitreImports => TextesAccueil.TitreImports;

    /// <summary>Vrai une fois la tâche « Importer mes documents » choisie : la liste « Où importer » est dépliée (aucun sélecteur de fichier ne s'ouvre).</summary>
    public bool ImportsAffiches => _importsAffiches;

    /// <summary>Les trois emplacements d'import (J54, D73) : la déclaration ou l'avis d'impôt sur le revenu, la liasse ou le bilan, et l'avis de taxe foncière (un bouton par module, dans sa barre).</summary>
    public IReadOnlyList<EmplacementImport> Emplacements =>
    [
        new(TextesAccueil.ImportDeclarationOuAvisImpot, TextesAccueil.EmplacementDeclarationOuAvisImpot, _coquille.Modules[0], TextesAccueil.AllerModuleIr),
        new(TextesAccueil.ImportLiasse, TextesAccueil.EmplacementLiasse, _coquille.Modules[1], TextesAccueil.AllerModuleLmnp),
        new(TextesAccueil.ImportAvisTaxeFonciere, TextesAccueil.EmplacementAvisTaxeFonciere, _coquille.Modules[2], TextesAccueil.AllerModuleTaxeFonciere),
    ];

    /// <summary>
    /// Les quatre étapes conseillées, lues à chaque appel sur l'état courant (aucun calcul : seules des propriétés existantes sont lues).
    /// </summary>
    public IReadOnlyList<EtapeAccueil> Etapes
    {
        get
        {
            var ir = (ModuleIr)_coquille.Modules[0];
            var lmnp = (ModuleLmnp)_coquille.Modules[1];
            var tf = (ModuleTaxeFonciere)_coquille.Modules[2];
            var vm = _coquille.Ir;
            var foyerSaisi = vm.Formulaire.Champs.Any(c => !string.Equals(ValidationSaisie.Normaliser(c.Texte), ValidationSaisie.Normaliser(c.TexteInitial), StringComparison.Ordinal)) || _coquille.Document is { } d && (d.CheminCourant is not null || d.EstExemple);

            var etat1 = foyerSaisi ? EtatEtape.Fait : EtatEtape.AFaire;

            var sansLocation = string.Equals(ir.Parcours[nameof(IdQuestionIr.M1)].Reponse, "non", StringComparison.Ordinal);
            var etat2 = sansLocation ? EtatEtape.SansObjet : lmnp.EstCalcule && _coquille.RepriseLmnpAJour ? EtatEtape.Fait : EtatEtape.AFaire;

            var etat3 = vm.EstCalcule ? EtatEtape.Fait : EtatEtape.AFaire;
            var phrase3 = vm.EstCalcule ? TextesAccueil.PhraseEtape3Fait
                : (vm.EstRefuse || (vm.EstIncomplet && foyerSaisi)) && vm.MessageEtat.Length > 0 ? vm.MessageEtat
                : TextesAccueil.PhraseEtape3AFaire;

            var etat4 = tf.EstCalcule ? EtatEtape.Fait : EtatEtape.AFaire;
            var phrase4 = tf.EstCalcule ? TextesAccueil.PhraseEtape4Fait
                : TextesAccueil.PhraseEtape4AFaire + (tf.PeutReprendreDeLIr ? TextesAccueil.PhraseEtape4Reprise : string.Empty);

            return
            [
                new(1, TextesAccueil.TitreEtape1, etat1, Affiche(etat1), foyerSaisi ? TextesAccueil.PhraseEtape1Fait : TextesAccueil.PhraseEtape1AFaire, ir),
                new(2, TextesAccueil.TitreEtape2, etat2, Affiche(etat2), etat2 switch { EtatEtape.SansObjet => TextesAccueil.PhraseEtape2SansObjet, EtatEtape.Fait => TextesAccueil.PhraseEtape2Fait, _ => TextesAccueil.PhraseEtape2AFaire }, lmnp),
                new(3, TextesAccueil.TitreEtape3, etat3, Affiche(etat3), phrase3, ir),
                new(4, TextesAccueil.TitreEtape4, etat4, Affiche(etat4), phrase4, tf),
            ];
        }
    }

    private static string Affiche(EtatEtape etat) => etat switch
    {
        EtatEtape.Fait => TextesAccueil.EtatFait,
        EtatEtape.SansObjet => TextesAccueil.EtatSansObjet,
        _ => TextesAccueil.EtatAFaire,
    };

    /// <summary>Ouvre une tâche par la coquille ; renvoie ce que l'application doit encore faire.</summary>
    public SuiteTache Ouvrir(IdTache tache) => _coquille.OuvrirTache(tache);

    /// <summary>Active un module de la barre latérale (bouton « Aller » d'une étape ou d'un emplacement d'import) ; un module étranger à la coquille est refusé.</summary>
    public void AllerVers(IModule module) => _coquille.ModuleActif = module;

    /// <summary>Déplie la liste « Où importer ».</summary>
    internal void AfficherImports()
    {
        if (_importsAffiches)
        {
            return;
        }

        _importsAffiches = true;
        Notifier(nameof(ImportsAffiches));
    }

    /// <summary>Relit l'état des étapes (activation de l'accueil, changement du document, d'un résultat ou de l'état d'un module) ; aucun calcul.</summary>
    internal void Actualiser() => Notifier(nameof(Etapes));

    private void Notifier(string nom) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));
}
