using System;
using System.Collections.Generic;
using System.Linq;

namespace ImpotSource.Core;

/// <summary>Titulaire d'un bien meublé (même découpage que <see cref="LocationMeubleeFoyer"/> : déclarant 1, déclarant 2, personnes à charge).</summary>
public enum TitulaireLmnp
{
    /// <summary>Déclarant 1.</summary>
    Declarant1,

    /// <summary>Déclarant 2.</summary>
    Declarant2,

    /// <summary>Personnes à charge.</summary>
    PersonnesACharge,
}

/// <summary>
/// Nature d'une immobilisation et ligne de la 2033-C correspondante (2033-NOT-SD) : terrain (jamais amorti, BOI-BIC-CHAMP-40-20-20260819 § 58), construction (structure ou composant),
/// agencements et travaux, mobilier (« autres immobilisations corporelles »).
/// </summary>
public enum NatureImmobilisation
{
    /// <summary>Terrain : non amortissable, aucune durée.</summary>
    Terrain,

    /// <summary>Construction : structure ou composant (CGI ann. II art. 15 bis).</summary>
    Construction,

    /// <summary>Agencements, aménagements et travaux.</summary>
    AgencementsTravaux,

    /// <summary>Mobilier et équipements (autres immobilisations corporelles).</summary>
    Mobilier,
}

/// <summary>Option des frais d'acquisition, unique pour tous les biens et irrévocable (CGI ann. III art. 38 quinquies, 1, a).</summary>
public enum OptionFraisAcquisition
{
    /// <summary>Frais déduits des charges de l'exercice : aucune incorporation aux immobilisations.</summary>
    Charge,

    /// <summary>Frais incorporés au coût d'acquisition, ventilés entre terrain et construction (V113).</summary>
    Incorporation,
}

/// <summary>
/// Immobilisation d'un bien meublé. Aucune valeur par défaut (D43, arbitrage 2) : durée et dates sont saisies. Le terrain n'a aucune durée.
/// </summary>
public sealed record Immobilisation
{
    /// <summary>Construit une immobilisation validée.</summary>
    /// <param name="libelle">Libellé non vide.</param>
    /// <param name="nature">Nature (ligne de la 2033-C).</param>
    /// <param name="valeurOrigine">Valeur d'origine, positive ou nulle (pas de valeur résiduelle : BOI-BIC-AMT-10-30-20-20130923 § 20).</param>
    /// <param name="dureeAnnees">Durée d'amortissement en années entières ≥ 1 ; obligatoire sauf terrain, où elle doit être absente.</param>
    /// <param name="miseEnService">Date de mise en service, point de départ de l'amortissement (V104).</param>
    /// <param name="sortie">Date de sortie facultative (remplacement de composant, CGI ann. II art. 15 bis).</param>
    /// <exception cref="ArgumentException">Libellé vide, durée absente ou &lt; 1, durée sur un terrain, sortie avant la mise en service, fin du plan au-delà de l'an 9999 (limite technique).</exception>
    /// <exception cref="ArgumentOutOfRangeException">Valeur d'origine négative.</exception>
    public Immobilisation(string libelle, NatureImmobilisation nature, decimal valeurOrigine, int? dureeAnnees, DateOnly miseEnService, DateOnly? sortie = null)
    {
        if (string.IsNullOrWhiteSpace(libelle))
        {
            throw new ArgumentException("Le libellé de l'immobilisation est obligatoire.", nameof(libelle));
        }

        if (valeurOrigine < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(valeurOrigine), valeurOrigine, "La valeur d'origine ne peut pas être négative.");
        }

        if (nature == NatureImmobilisation.Terrain)
        {
            if (dureeAnnees is not null)
            {
                throw new ArgumentException("Un terrain n'est jamais amorti : aucune durée ne doit être saisie (BOI-BIC-CHAMP-40-20-20260819 § 58).", nameof(dureeAnnees));
            }
        }
        else if (dureeAnnees is null or < 1)
        {
            throw new ArgumentException("La durée d'amortissement est obligatoire et doit être d'au moins 1 an (durée en années entières).", nameof(dureeAnnees));
        }

        if (dureeAnnees is { } annees && (long)miseEnService.Year + annees > DateOnly.MaxValue.Year)
        {
            throw new ArgumentException(
                "La durée d'amortissement est trop longue : la fin du plan ne peut pas dépasser l'an 9999 (limite technique du calendrier, sans rapport avec une durée fiscale).", nameof(dureeAnnees));
        }

        if (sortie is not null && sortie.Value < miseEnService)
        {
            throw new ArgumentException("La date de sortie ne peut pas précéder la date de mise en service.", nameof(sortie));
        }

        Libelle = libelle;
        Nature = nature;
        ValeurOrigine = valeurOrigine;
        DureeAnnees = dureeAnnees;
        MiseEnService = miseEnService;
        Sortie = sortie;
    }

    /// <summary>Libellé.</summary>
    public string Libelle { get; }

    /// <summary>Nature.</summary>
    public NatureImmobilisation Nature { get; }

    /// <summary>Valeur d'origine.</summary>
    public decimal ValeurOrigine { get; }

    /// <summary>Durée d'amortissement en années entières (absente pour un terrain).</summary>
    public int? DureeAnnees { get; }

    /// <summary>Date de mise en service.</summary>
    public DateOnly MiseEnService { get; }

    /// <summary>Date de sortie, si l'immobilisation est sortie de l'actif.</summary>
    public DateOnly? Sortie { get; }
}

/// <summary>
/// Bien meublé : le logement ET ses meubles (BOI-BIC-CHAMP-40-20-20260819 § 57). Tout mobilier est rattaché à un bien ; la liste est ordonnée (l'ordre de saisie sert à la ventilation des frais, V113).
/// </summary>
public sealed record BienMeuble
{
    /// <summary>Construit un bien validé.</summary>
    /// <param name="dateAcquisition">Date d'acquisition facultative (placée en dernier pour ne casser aucun appel).</param>
    /// <exception cref="ArgumentException">Identifiant ou libellé vide, liste absente.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Frais d'acquisition négatifs.</exception>
    public BienMeuble(string identifiant, string libelle, TitulaireLmnp titulaire, decimal fraisAcquisition, IReadOnlyList<Immobilisation> immobilisations, DateOnly? dateAcquisition = null)
    {
        if (string.IsNullOrWhiteSpace(identifiant))
        {
            throw new ArgumentException("L'identifiant du bien est obligatoire.", nameof(identifiant));
        }

        if (string.IsNullOrWhiteSpace(libelle))
        {
            throw new ArgumentException("Le libellé du bien est obligatoire.", nameof(libelle));
        }

        if (fraisAcquisition < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(fraisAcquisition), fraisAcquisition, "Les frais d'acquisition ne peuvent pas être négatifs.");
        }

        ArgumentNullException.ThrowIfNull(immobilisations);
        Identifiant = identifiant;
        Libelle = libelle;
        Titulaire = titulaire;
        FraisAcquisition = fraisAcquisition;
        Immobilisations = immobilisations.ToArray();
        DateAcquisition = dateAcquisition;
    }

    /// <summary>Identifiant, unique.</summary>
    public string Identifiant { get; }

    /// <summary>Libellé.</summary>
    public string Libelle { get; }

    /// <summary>Personne titulaire.</summary>
    public TitulaireLmnp Titulaire { get; }

    /// <summary>Frais d'acquisition du bien (droits, honoraires, frais d'acte).</summary>
    public decimal FraisAcquisition { get; }

    /// <summary>Immobilisations, dans l'ordre de saisie.</summary>
    public IReadOnlyList<Immobilisation> Immobilisations { get; }

    /// <summary>Date d'acquisition du bien, facultative (exercice de déduction des frais d'acquisition passés en charge, J18).</summary>
    public DateOnly? DateAcquisition { get; }
}

/// <summary>Amortissement d'une immobilisation pour l'exercice. Aucun arrondi (l'arrondi à l'euro de la 2033-NOT-SD p. 6 relève de J18).</summary>
/// <param name="Libelle">Libellé de l'immobilisation.</param>
/// <param name="Nature">Nature.</param>
/// <param name="Base">Valeur d'origine + frais incorporés (aucune valeur résiduelle).</param>
/// <param name="FraisIncorpores">Part des frais d'acquisition ventilée sur l'immobilisation (V113).</param>
/// <param name="Jours">Jours de l'exercice amortis (jour de mise en service compté, jour de sortie non compté).</param>
/// <param name="CumulDebut">Amortissements cumulés au début de l'exercice.</param>
/// <param name="Dotation">Dotation de l'exercice.</param>
/// <param name="CumulFin">Amortissements cumulés à la fin de l'exercice (à la sortie si l'immobilisation sort dans l'exercice).</param>
/// <param name="Vnc">Valeur nette comptable à la fin de l'exercice, ou VNC de sortie si <paramref name="SortieDansExercice"/>.</param>
/// <param name="SortieDansExercice">Vrai si l'immobilisation sort de l'actif dans l'exercice.</param>
/// <param name="MiseEnServiceDansExercice">Vrai si l'immobilisation est mise en service dans l'exercice.</param>
/// <param name="SortieParCession">Vrai si la sortie est la cession du bien (V123) : amortie jusqu'à la date de cession, VNC hors résultat (plus-value hors périmètre, V128), contrairement à la sortie d'un composant.</param>
/// <param name="DateSortie">Date de sortie retenue pour le calcul (sortie du composant, ou date de cession du bien si elle est antérieure à la sortie saisie), ou absente.</param>
/// <param name="DureeAnnees">Durée d'amortissement saisie (absente pour un terrain) ; exposée pour l'affichage de contrôle (annuité pleine = base / durée), sans effet sur le calcul (J23b).</param>
public sealed record AmortissementImmobilisation(
    string Libelle, NatureImmobilisation Nature, decimal Base, decimal FraisIncorpores, int Jours, decimal CumulDebut, decimal Dotation, decimal CumulFin, decimal Vnc,
    bool SortieDansExercice, bool MiseEnServiceDansExercice, bool SortieParCession = false, DateOnly? DateSortie = null, int? DureeAnnees = null);

/// <summary>Une ligne du tableau des immobilisations et amortissements de la 2033-C.</summary>
public sealed record LigneImmobilisations2033C(
    decimal BrutDebut, decimal Augmentations, decimal Diminutions, decimal BrutFin, decimal AmortDebut, decimal Dotations, decimal AmortDiminutions, decimal AmortFin)
{
    /// <summary>Somme de deux lignes.</summary>
    public LigneImmobilisations2033C Plus(LigneImmobilisations2033C autre)
    {
        ArgumentNullException.ThrowIfNull(autre);
        return new(
            BrutDebut + autre.BrutDebut, Augmentations + autre.Augmentations, Diminutions + autre.Diminutions, BrutFin + autre.BrutFin,
            AmortDebut + autre.AmortDebut, Dotations + autre.Dotations, AmortDiminutions + autre.AmortDiminutions, AmortFin + autre.AmortFin);
    }
}

/// <summary>Totaux de la 2033-C par nature : terrains, constructions, agencements, autres immobilisations corporelles (mobilier).</summary>
public sealed record Totaux2033C(
    LigneImmobilisations2033C Terrains, LigneImmobilisations2033C Constructions, LigneImmobilisations2033C Agencements, LigneImmobilisations2033C AutresImmobilisationsCorporelles)
{
    /// <summary>Total des quatre lignes.</summary>
    public LigneImmobilisations2033C Total => Terrains.Plus(Constructions).Plus(Agencements).Plus(AutresImmobilisationsCorporelles);

    /// <summary>Somme de deux jeux de totaux.</summary>
    public Totaux2033C Plus(Totaux2033C autre)
    {
        ArgumentNullException.ThrowIfNull(autre);
        return new(Terrains.Plus(autre.Terrains), Constructions.Plus(autre.Constructions), Agencements.Plus(autre.Agencements), AutresImmobilisationsCorporelles.Plus(autre.AutresImmobilisationsCorporelles));
    }
}

/// <summary>Amortissements d'un bien.</summary>
/// <param name="Immobilisations">Immobilisations de l'exercice (celles dont la mise en service est postérieure à l'exercice ou la sortie antérieure en sont exclues).</param>
/// <param name="FraisPassesEnCharge">Frais d'acquisition passés en charge (option Charge), exposés pour J18.</param>
public sealed record ResultatAmortissementsBien(
    string Identifiant, string Libelle, TitulaireLmnp Titulaire, IReadOnlyList<AmortissementImmobilisation> Immobilisations, Totaux2033C Totaux, decimal FraisPassesEnCharge, decimal VncSorties);

/// <summary>Amortissements de l'ensemble des biens pour un exercice (jalon J17, D43).</summary>
/// <param name="Exercice">Année civile.</param>
/// <param name="FraisPassesEnCharge">Frais d'acquisition passés en charge, exposés pour J18.</param>
/// <param name="VncSorties">VNC des immobilisations sorties dans l'exercice, exposée pour J18.</param>
public sealed record ResultatAmortissementsLmnp(
    int Exercice, OptionFraisAcquisition Option, IReadOnlyList<ResultatAmortissementsBien> Biens, Totaux2033C Totaux, decimal FraisPassesEnCharge, decimal VncSorties, IReadOnlyList<LigneTrace> Trace);
