using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Presentation.Modules.Lmnp;

/// <summary>
/// Module « Location meublée » (D40, D43, jalon J19) : disponible. C'est un ViewModel (INotifyPropertyChanged, sans WPF ni E/S) et sa propre vue : liste de biens, immobilisations, option des frais,
/// recettes, charges, choix « recettes soumises aux cotisations sociales » par titulaire, reprise des différés et des déficits ; résultats recalculés à chaque modification (moteur : <see cref="CalculResultatLmnp"/>).
/// Saisie texte validée champ par champ ; un refus du moteur est un message, jamais une exception. Le module ne connaît ni le module IR ni le fichier : il parle à la coquille par les contrats neutres
/// <see cref="ISectionEnregistrable"/> (section « locationMeublee » du fichier) et <see cref="ReprisePourIr"/> (bouton « Reprendre dans le module IR »). Aucune règle fiscale ici.
/// </summary>
public sealed partial class ModuleLmnp : IModule, ISectionEnregistrable, INotifyPropertyChanged
{
    public const string IdentifiantLmnp = "lmnp";

    private readonly ParametresLmnp _parametres;
    private readonly int _exercice;
    private OptionFraisAcquisition _optionFrais = OptionFraisAcquisition.Incorporation;
    private bool _comptabiliteSuperSimplifiee;
    private bool _casParticuliersOuverts;
    private bool _chargement;
    private int _groupes;
    private bool _enAttente;

    /// <summary>Module du millésime des revenus 2025 (imposition 2026).</summary>
    public ModuleLmnp()
        : this(FabriqueParametres.Lmnp(2025))
    {
    }

    /// <param name="parametres">Paramètres de la location meublée du millésime (exercice, durée du report, seuil d'alerte des cotisations sociales).</param>
    public ModuleLmnp(ParametresLmnp parametres)
    {
        ArgumentNullException.ThrowIfNull(parametres);
        _parametres = parametres;
        _exercice = parametres.AnneeRevenus;
        Biens = [];
        Biens.CollectionChanged += (_, e) =>
        {
            foreach (var x in e.OldItems?.OfType<BienSaisie>() ?? [])
            {
                x.Modifie -= SurModification;
            }

            foreach (var x in e.NewItems?.OfType<BienSaisie>() ?? [])
            {
                x.Modifie += SurModification;
            }

            SurModification();
            Notifier(nameof(AucunLogement));
        };
        Titulaires = [new TitulaireSaisie(TitulaireLmnp.Declarant1), new TitulaireSaisie(TitulaireLmnp.Declarant2), new TitulaireSaisie(TitulaireLmnp.PersonnesACharge)];
        var annee5Ga = _exercice - (int)parametres.DureeReportAnnees.Valeur;
        Deficits = Enumerable.Range(0, 10).Select(i => new DeficitSaisie("5G" + (char)('A' + i), annee5Ga + i)).ToList();
        foreach (var element in Titulaires.Cast<ElementSaisie>().Concat(Deficits))
        {
            element.Modifie += SurModification;
        }

        Recalculer();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Identifiant => IdentifiantLmnp;

    public string Nom => "Location meublée";

    public string? Icone => null;

    /// <summary>Le module est sa propre vue : le <c>DataContext</c> de l'écran du module est ce ViewModel.</summary>
    public object Vue => this;

    public EtatModule Etat => EtatModule.Disponible;

    public bool EstAVenir => false;

    public string EtatAffiche => "Disponible";

    /// <summary>Vide : un module disponible n'a pas de mention « à venir ».</summary>
    public string Mention => string.Empty;

    /// <summary>Exercice (année des revenus) du module.</summary>
    public int Exercice => _exercice;

    /// <summary>Biens loués meublés (ajout, suppression ; l'ordre est celui de la saisie).</summary>
    public ObservableCollection<BienSaisie> Biens { get; }

    /// <summary>Vrai tant qu'aucun logement n'est saisi (J46, C6) : la vue montre alors <see cref="TexteAucunLogement"/> au-dessus du bouton d'ajout.</summary>
    public bool AucunLogement => Biens.Count == 0;

    /// <summary>Texte de l'état vide de la liste des logements.</summary>
    public string TexteAucunLogement => TextesEtatsVidesLmnp.AucunLogement;

    /// <summary>Les trois titulaires (déclarant 1, déclarant 2, personnes à charge), toujours présents.</summary>
    public IReadOnlyList<TitulaireSaisie> Titulaires { get; }

    /// <summary>Déficits antérieurs 5GA à 5GJ du foyer (années d'origine fixées par le millésime).</summary>
    public IReadOnlyList<DeficitSaisie> Deficits { get; }

    /// <summary>Option de traitement des frais d'acquisition, commune à tous les biens (irrévocable : CGI ann. III art. 38 quinquies).</summary>
    public OptionFraisAcquisition OptionFrais
    {
        get => _optionFrais;
        set
        {
            if (_optionFrais != value)
            {
                _optionFrais = value;
                Notifier(nameof(OptionFrais));
                SurModification();
            }
        }
    }

    /// <summary>Option des frais sous forme de nom (« Incorporation », « Charge ») : accès sans type de calcul pour le parcours par questions (J32) ; un nom inconnu est ignoré.</summary>
    public string OptionFraisCode
    {
        get => _optionFrais.ToString();
        set
        {
            if (Enum.TryParse<OptionFraisAcquisition>(value, out var option) && Enum.IsDefined(option))
            {
                OptionFrais = option;
            }
        }
    }

    /// <summary>Case « comptabilité super-simplifiée » (totaux annuels saisis ; sans effet de calcul, V107).</summary>
    public bool ComptabiliteSuperSimplifiee
    {
        get => _comptabiliteSuperSimplifiee;
        set
        {
            if (_comptabiliteSuperSimplifiee != value)
            {
                _comptabiliteSuperSimplifiee = value;
                Notifier(nameof(ComptabiliteSuperSimplifiee));
                ActualiserCasParticuliers();
                SurModification();
            }
        }
    }

    /// <summary>
    /// Zone repliable « Cas particuliers » du module (J23c, D45), en haut de l'onglet Logements (case « comptabilité super simplifiée ») : repliée par défaut, dépliée d'elle-même dès que la case est cochée
    /// ou chargée d'un fichier, repliable par l'utilisateur. Réglage d'affichage : jamais enregistré, ne signale aucune modification.
    /// </summary>
    public bool CasParticuliersOuverts
    {
        get => _casParticuliersOuverts;
        set
        {
            if (_casParticuliersOuverts != value)
            {
                _casParticuliersOuverts = value;
                Notifier(nameof(CasParticuliersOuverts));
            }
        }
    }

    /// <summary>En-tête de la zone : « Cas particuliers », suivi du nombre de valeurs présentes (« 1 renseigné »).</summary>
    public string EnTeteCasParticuliers => BienSaisie.EnTete(_comptabiliteSuperSimplifiee ? 1 : 0);

    private void ActualiserCasParticuliers()
    {
        Notifier(nameof(EnTeteCasParticuliers));
        if (_comptabiliteSuperSimplifiee)
        {
            CasParticuliersOuverts = true;
        }
        else if (_chargement)
        {
            CasParticuliersOuverts = false;
        }
    }

    public BienSaisie AjouterBien()
    {
        var bien = CreerBien();
        Biens.Add(bien);
        return bien;
    }

    /// <summary>Fabrique unique d'un bien vierge (titulaire et champs par défaut) : le bouton « Ajouter un bien » et l'import d'un document (J40, D59) l'utilisent tous deux. Le bien n'est pas ajouté au module.</summary>
    internal BienSaisie CreerBien() => new(_exercice);

    /// <summary>Fabrique d'une immobilisation (la même que celle du bouton « Ajouter une immobilisation ») : l'import d'une liasse la fabrique à l'ouverture de la relecture et ne l'ajoute au logement qu'à « Appliquer ».</summary>
    internal ImmobilisationSaisie CreerImmobilisation() => new();

    /// <summary>Ajoute un bien fabriqué par <see cref="CreerBien"/> (import d'un document : le logement n'est créé qu'au clic sur « Appliquer »).</summary>
    internal void AjouterBienCree(BienSaisie bien) => Biens.Add(bien);

    /// <summary>Supprime le bien ; faux s'il n'appartient pas au module.</summary>
    public bool SupprimerBien(BienSaisie bien) => Biens.Remove(bien);

    /// <summary>Regroupe plusieurs modifications : un seul recalcul (et une seule notification de modification) à la fin.</summary>
    public IDisposable GrouperModifications()
    {
        _groupes++;
        return new Groupe(this);
    }

    private sealed class Groupe(ModuleLmnp module) : IDisposable
    {
        private bool _libere;

        public void Dispose()
        {
            if (_libere)
            {
                return;
            }

            _libere = true;
            module._groupes--;
            if (module._groupes == 0 && module._enAttente)
            {
                module._enAttente = false;
                module.SurModification();
            }
        }
    }

    private void SurModification()
    {
        if (_chargement)
        {
            return;
        }

        if (_groupes > 0)
        {
            _enAttente = true;
            return;
        }

        Recalculer();
        SaisieModifiee?.Invoke(this, EventArgs.Empty);
    }

    private void Notifier(string nom) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nom));

    /// <summary>
    /// Mention de périmètre (J18, D43, ajout du 2026-11-30) : dispositifs légaux non pris en charge. Libellé neutre, aucun conseil ; affichée par l'écran du module (J19).
    /// </summary>
    public string MentionHorsPerimetre =>
        "Hors périmètre : la réduction d'impôt de l'article 199 sexvicies du CGI et le régime de l'article 39 G du CGI ne sont pas pris en charge par ImpotSource ; " +
        "aucun calcul ni aucune saisie ne les concerne (D43).";

    /// <summary>
    /// Mention d'information sur les biens de faible valeur (J18, D43, V103, V118) : seuil affiché sans effet, vérifié le 2026-11-30. Aucun classement automatique ; le caractère hors taxes ou toutes taxes
    /// comprises pour un loueur non redevable de la TVA n'est pas traité par la fiche (V118).
    /// </summary>
    public string MentionFaibleValeur =>
        "À titre d'information : le BOFiP prévoit une tolérance facultative pour les achats dont la valeur unitaire n'excède pas 500 € hors taxes (BOI-BIC-CHG-20-30-10-20170301 § 20, 30, 40 ; vérifié le 2026-11-30). " +
        "ImpotSource n'applique aucun classement automatique : chaque achat est saisi comme immobilisation ou comme charge par l'utilisateur ; " +
        "le caractère hors taxes ou toutes taxes comprises pour un loueur non redevable de la TVA n'est pas traité par cette fiche (V118).";

    /// <summary>
    /// Message de cession hors périmètre (J21, V128, arbitrage de Broly du 2026-12-01) : non vide dès qu'au moins un bien a une date de cession saisie ; vide sinon. Libellé neutre, aucun conseil.
    /// </summary>
    public string MentionCessionHorsPerimetre => ACessionSaisie ? TexteCessionHorsPerimetre : string.Empty;

    /// <summary>Au moins un bien a une date de cession saisie (affichage de <see cref="MentionCessionHorsPerimetre"/>).</summary>
    public bool ACessionSaisie => Biens.Any(b => b.DateCession.Date is not null);

    internal const string TexteCessionHorsPerimetre =
        "Logement cédé : le résultat de cession des meubles et autres éléments de l'actif (BIC, BOI-BIC-CHAMP-40-20-20260819 § 280) et la plus-value immobilière ne sont pas calculés par le module ; " +
        "la dotation de l'exercice est arrêtée à la date de cession.";

    /// <summary>Guide d'utilisation en lecture seule (D44, J22) : blocs du fichier <c>docs/guide/guide-lmnp.md</c> embarqué, construits une seule fois pour tous les modules.</summary>
    public IReadOnlyList<BlocAide> Aide => GuideLmnp.Blocs;

    /// <summary>Titre de la fenêtre d'aide (J49) : le titre existant, désormais lié.</summary>
    public string TitreFenetreAide => "Aide — Location meublée";

    /// <summary>Nom accessible du défilement de la fenêtre d'aide (J49) : le nom existant, désormais lié.</summary>
    public string NomFenetreAide => "Guide d'utilisation du module Location meublée";

    /// <summary>Mention légale de SPEC § 1, identique à celle de l'en-tête commun.</summary>
    public string MentionLegale => ImpotSource.Optimiseur.Optimiseur.MentionLegale;

    /// <summary>Mention propre au module : ImpotSource simule, il ne conseille pas.</summary>
    public string MentionNeConseillePas =>
        "ImpotSource simule, il ne conseille pas : les résultats de ce module reprennent la saisie et les règles sourcées du calcul ; le choix du régime, des durées et de l'option des frais d'acquisition reste celui de l'utilisateur.";
}
