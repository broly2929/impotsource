using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Presentation.Modules.TaxeFonciere;

/// <summary>
/// Module « Taxe foncière » (D40, D47, D48, jalon J26) : disponible. ViewModel (INotifyPropertyChanged, sans WPF ni E/S) et sa propre vue : revenu net cadastral, lignes par collectivité (commune et intercommunalité visibles ;
/// syndicat, TSE, GEMAPI et taxe additionnelle d'Île-de-France en « Cas particuliers »), TEOM, valeurs lues sur l'avis, et zone « J'ai la valeur locative cadastrale ». Mode vérification de l'avis : recalcul à chaque modification
/// par le moteur de Core (<see cref="CalculTaxeFonciere"/>), tableau ligne par ligne, écarts à tolérance 0 €. Un refus du moteur est un message, jamais une exception. Le module ne connaît ni le module IR ni le fichier :
/// il parle à la coquille par le contrat neutre <see cref="ISectionEnregistrable"/> (section « taxeFonciere », contenu 3). Aucune règle fiscale ici.
/// </summary>
public sealed partial class ModuleTaxeFonciere : IModule, INotifyPropertyChanged
{
    public const string IdentifiantTaxeFonciere = "taxe-fonciere";

    private readonly ParametresTaxeFonciere _parametres;
    private readonly ParametresDispositifsTaxeFonciere _dispositifs;
    private bool _chargement;
    private bool _casParticuliersOuverts;
    private bool _teomOuverte;
    private bool _situationOuverte;

    /// <summary>Module du millésime des revenus 2025 (taxe foncière 2026).</summary>
    public ModuleTaxeFonciere()
        : this(FabriqueParametres.TaxeFonciere(2025))
    {
    }

    /// <param name="parametres">Paramètres de la taxe foncière du millésime (frais de l'art. 1641, seuil de l'art. 1657, 2, abattement de l'art. 1388) ; les paramètres des dispositifs personnels sont ceux du même millésime.</param>
    public ModuleTaxeFonciere(ParametresTaxeFonciere parametres)
        : this(parametres, FabriqueParametres.DispositifsTaxeFonciere(parametres?.AnneeRevenus ?? 0))
    {
    }

    /// <param name="parametres">Paramètres de la taxe foncière du millésime.</param>
    /// <param name="dispositifs">Paramètres des dispositifs personnels du millésime (date d'appréciation, âges, dégrèvement, seuils de l'art. 1417, fractions du maintien ; J27, D49).</param>
    public ModuleTaxeFonciere(ParametresTaxeFonciere parametres, ParametresDispositifsTaxeFonciere dispositifs)
    {
        ArgumentNullException.ThrowIfNull(parametres);
        ArgumentNullException.ThrowIfNull(dispositifs);
        _parametres = parametres;
        _dispositifs = dispositifs;
        Situation = new SituationSaisie(dispositifs);
        RevenuNet = new ChampTaxeFonciere("revenu-net", "Revenu net cadastral", TypeChampTaxeFonciere.Euros, AideChampsTaxeFonciere.RevenuNet, obligatoire: true);
        Commune = new LigneCollectiviteSaisie("commune", "Commune", CollectiviteTaxeFonciere.Commune, AideChampsTaxeFonciere.CommuneBase, AideChampsTaxeFonciere.CommuneTaux, AideChampsTaxeFonciere.CommuneCotisation);
        Epci = new LigneCollectiviteSaisie(
            "epci", "Intercommunalité (EPCI)", CollectiviteTaxeFonciere.EpciFiscalitePropre, AideChampsTaxeFonciere.EpciBase, AideChampsTaxeFonciere.EpciTaux, AideChampsTaxeFonciere.EpciCotisation);
        Syndicat = new LigneCollectiviteSaisie(
            "syndicat", "Syndicat", CollectiviteTaxeFonciere.Syndicat, AideChampsTaxeFonciere.SyndicatBase, AideChampsTaxeFonciere.SyndicatTaux, AideChampsTaxeFonciere.SyndicatCotisation);
        Tse = new LigneCollectiviteSaisie("tse", "TSE", CollectiviteTaxeFonciere.Tse, AideChampsTaxeFonciere.TseBase, AideChampsTaxeFonciere.TseTaux, AideChampsTaxeFonciere.TseCotisation);
        Gemapi = new LigneCollectiviteSaisie("gemapi", "GEMAPI", CollectiviteTaxeFonciere.Gemapi, AideChampsTaxeFonciere.GemapiBase, AideChampsTaxeFonciere.GemapiTaux, AideChampsTaxeFonciere.GemapiCotisation);
        TaxeIdf = new LigneCollectiviteSaisie(
            "taxe-idf", "Taxe additionnelle d'Île-de-France", CollectiviteTaxeFonciere.TaxeAdditionnelleIleDeFrance, AideChampsTaxeFonciere.TaxeIdfBase, AideChampsTaxeFonciere.TaxeIdfTaux,
            AideChampsTaxeFonciere.TaxeIdfCotisation);
        Teom = new TeomSaisie(parametres);
        FraisTfpbEtGemapi = new ChampTaxeFonciere("frais.tfpb-gemapi", "Frais lus : commune, EPCI et GEMAPI", TypeChampTaxeFonciere.Euros, AideChampsTaxeFonciere.FraisTfpbGemapi(parametres));
        FraisSyndicatsEtTaxeIdf = new ChampTaxeFonciere("frais.syndicats-taxe-idf", "Frais lus : syndicats et taxe d'Île-de-France", TypeChampTaxeFonciere.Euros, AideChampsTaxeFonciere.FraisSyndicatsTaxeIdf(parametres));
        FraisTse = new ChampTaxeFonciere("frais.tse", "Frais lus : TSE", TypeChampTaxeFonciere.Euros, AideChampsTaxeFonciere.FraisTse(parametres));
        FraisTeom = new ChampTaxeFonciere("frais.teom", "Frais lus : TEOM", TypeChampTaxeFonciere.Euros, AideChampsTaxeFonciere.FraisTeom(parametres));
        TotalAvis = new ChampTaxeFonciere("total", "Total lu sur l'avis", TypeChampTaxeFonciere.Euros, AideChampsTaxeFonciere.TotalAvis);
        MontantAPayerAvis = new ChampTaxeFonciere("a-payer", "Montant à payer lu sur l'avis", TypeChampTaxeFonciere.Euros, AideChampsTaxeFonciere.MontantAPayerAvis(parametres));
        CasParticuliers = [Syndicat, Tse, Gemapi, TaxeIdf];
        Lignes = [Commune, Epci, Syndicat, Tse, Gemapi, TaxeIdf];
        Champs = [RevenuNet, .. Lignes.SelectMany(l => l.Champs), .. Teom.Champs, FraisTfpbEtGemapi, FraisSyndicatsEtTaxeIdf, FraisTse, FraisTeom, TotalAvis, MontantAPayerAvis, .. Situation.Champs];
        foreach (var champ in Champs)
        {
            champ.Modifie += SurModification;
        }

        Teom.CinqPremieresAnnees.Modifie += SurModification;
        foreach (var c in Situation.Cases)
        {
            c.Modifie += SurModification;
        }

        foreach (var l in Situation.Listes)
        {
            l.Modifie += SurModification;
        }

        Situation.Rfr.Modifie += SurModificationRfrOuParts;
        Situation.Parts.Modifie += SurModificationRfrOuParts;
        InitialiserValeurLocative();
        InitialiserAide();
        Recalculer();
        CreerParcours();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    /// <summary>Levé à chaque modification de la saisie par l'utilisateur (jamais pendant un chargement, jamais pour un résultat ni pour la valeur locative).</summary>
    public event EventHandler? SaisieModifiee;

    public string Identifiant => IdentifiantTaxeFonciere;

    public string Nom => "Taxe foncière";

    public string? Icone => null;

    /// <summary>Le module est sa propre vue : le <c>DataContext</c> de l'écran du module est ce ViewModel.</summary>
    public object Vue => this;

    public EtatModule Etat => EtatModule.Disponible;

    public bool EstAVenir => false;

    public string EtatAffiche => "Disponible";

    /// <summary>Vide : un module disponible n'a pas de mention « à venir ».</summary>
    public string Mention => string.Empty;

    /// <summary>En-tête du module : « Taxe foncière 2026 » (taxe foncière de l'année qui suit l'exercice des revenus, D47).</summary>
    public string EnTete => string.Create(CultureInfo.InvariantCulture, $"Taxe foncière {AnneeImposition}");

    /// <summary>Année des revenus du millésime (paramètre du millésime) : fournie au parcours par questions, jamais écrite en dur (J31).</summary>
    public int AnneeRevenus => _parametres.AnneeRevenus;

    /// <summary>Année de la taxe : celle qui suit l'année des revenus (D47) ; fournie au parcours et à ses phrases (J31).</summary>
    public int AnneeImposition => _parametres.AnneeRevenus + 1;

    /// <summary>Date d'appréciation des dispositifs personnels du millésime (paramètre du millésime, J27) : fournie au parcours pour ses textes, jamais écrite en dur (J31).</summary>
    public DateOnly DateAppreciation => _dispositifs.DateAppreciation;

    /// <summary>Revenu net cadastral (base nette de l'art. 1388, euros entiers) : aussi la base de la TEOM dans le moteur.</summary>
    public ChampTaxeFonciere RevenuNet { get; }

    public LigneCollectiviteSaisie Commune { get; }

    public LigneCollectiviteSaisie Epci { get; }

    public LigneCollectiviteSaisie Syndicat { get; }

    public LigneCollectiviteSaisie Tse { get; }

    public LigneCollectiviteSaisie Gemapi { get; }

    public LigneCollectiviteSaisie TaxeIdf { get; }

    /// <summary>Les six lignes de collectivité, dans l'ordre du moteur.</summary>
    public IReadOnlyList<LigneCollectiviteSaisie> Lignes { get; }

    /// <summary>Lignes de la zone « Cas particuliers » : syndicat, TSE, GEMAPI, taxe additionnelle d'Île-de-France.</summary>
    public IReadOnlyList<LigneCollectiviteSaisie> CasParticuliers { get; }

    public TeomSaisie Teom { get; }

    public ChampTaxeFonciere FraisTfpbEtGemapi { get; }

    public ChampTaxeFonciere FraisSyndicatsEtTaxeIdf { get; }

    public ChampTaxeFonciere FraisTse { get; }

    public ChampTaxeFonciere FraisTeom { get; }

    public ChampTaxeFonciere TotalAvis { get; }

    public ChampTaxeFonciere MontantAPayerAvis { get; }

    /// <summary>Tous les champs texte enregistrés dans le fichier (hors valeur locative, qui n'est jamais enregistrée).</summary>
    public IReadOnlyList<ChampTaxeFonciere> Champs { get; }

    /// <summary>Vrai si toute la saisie est à sa valeur initiale (aucun champ rempli, case décochée).</summary>
    public bool EstVide => Champs.All(c => c.EstVide) && !Teom.CinqPremieresAnnees.Coche && Situation.Cases.All(c => !c.Coche) && Situation.Listes.All(l => l.EstVide);

    /// <summary>Zone « Ma situation » (J27, D49) : date de naissance, ASPA ou ASI, AAH, occupation, maintien, quote-part, RFR et parts ; facultative.</summary>
    public SituationSaisie Situation { get; }

    /// <summary>
    /// Zone « Cas particuliers » (D45) : repliée par défaut, dépliée d'elle-même dès qu'une valeur y est saisie ou chargée d'un fichier, repliable par l'utilisateur. Réglage d'affichage : jamais enregistré, ne signale aucune modification.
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

    /// <summary>« Cas particuliers », suivi du nombre de lignes renseignées (« 1 renseigné »).</summary>
    public string EnTeteCasParticuliers => EnTeteZone(CasParticuliers.Count(l => l.Utilisee), "Cas particuliers");

    /// <summary>Zone « TEOM » : repliée par défaut, dépliée d'elle-même dès qu'une valeur y est saisie ou chargée ; réglage d'affichage, jamais enregistré.</summary>
    public bool TeomOuverte
    {
        get => _teomOuverte;
        set
        {
            if (_teomOuverte != value)
            {
                _teomOuverte = value;
                Notifier(nameof(TeomOuverte));
            }
        }
    }

    /// <summary>Zone « Ma situation » : repliée par défaut, dépliée d'elle-même dès qu'une valeur y est saisie, reprise ou chargée ; réglage d'affichage, jamais enregistré.</summary>
    public bool SituationOuverte
    {
        get => _situationOuverte;
        set
        {
            if (_situationOuverte != value)
            {
                _situationOuverte = value;
                Notifier(nameof(SituationOuverte));
            }
        }
    }

    /// <summary>« Ma situation », suivi du nombre de valeurs renseignées (« 2 renseignés »).</summary>
    public string EnTeteSituation => EnTeteZone(Situation.Renseignes, "Ma situation");

    /// <summary>« TEOM », suivi du nombre de valeurs renseignées (« 2 renseignés »).</summary>
    public string EnTeteTeom => EnTeteZone(Teom.Renseignes, "TEOM");

    private static string EnTeteZone(int nombre, string titre) =>
        nombre == 0 ? titre : titre + " (" + nombre.ToString(CultureInfo.InvariantCulture) + (nombre == 1 ? " renseigné)" : " renseignés)");

    private void ActualiserZones()
    {
        Notifier(nameof(EnTeteCasParticuliers));
        Notifier(nameof(EnTeteTeom));
        Notifier(nameof(EnTeteSituation));
        if (!Situation.EstVide)
        {
            SituationOuverte = true;
        }
        else if (_chargement)
        {
            SituationOuverte = false;
        }

        if (CasParticuliers.Any(l => l.Utilisee))
        {
            CasParticuliersOuverts = true;
        }
        else if (_chargement)
        {
            CasParticuliersOuverts = false;
        }

        if (Teom.Utilisee)
        {
            TeomOuverte = true;
        }
        else if (_chargement)
        {
            TeomOuverte = false;
        }
    }

    private void SurModification()
    {
        if (_chargement)
        {
            return;
        }

        // Le message « le revenu net cadastral reste à saisir » (après un import) disparaît dès que le champ est renseigné.
        if (AMessageImport && !RevenuNet.EstVide)
        {
            DefinirMessageImport(string.Empty);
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

    /// <summary>Mention propre au module : ImpotSource simule, il ne conseille pas.</summary>
    public string MentionNeConseillePas =>
        "ImpotSource simule, il ne conseille pas : le module recalcule l'avis saisi avec les règles sourcées et en montre les écarts ; il n'en tire aucune démarche.";

    /// <summary>Mention de périmètre (D47, arbitrage 5) : propriétés non bâties et taxe d'habitation des résidences secondaires hors du module.</summary>
    public string MentionHorsPerimetre => "Propriétés non bâties et taxe d'habitation sur les résidences secondaires : non prises en compte.";
}
