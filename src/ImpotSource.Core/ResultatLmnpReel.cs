using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ImpotSource.Core;

/// <summary>Nature d'une charge, qui détermine la ligne de la 2033-B (2033-NOT-SD 2026 p. 8).</summary>
public enum NatureChargeLmnp
{
    /// <summary>Autres charges externes : entretien, assurance, honoraires, copropriété (ligne 242).</summary>
    AutresChargesExternes,

    /// <summary>Impôts et taxes : taxe foncière, CFE (ligne 244).</summary>
    ImpotsTaxes,

    /// <summary>Charges financières : intérêts d'emprunt (ligne 294).</summary>
    ChargesFinancieres,
}

/// <summary>Charge saisie d'un bien (total annuel).</summary>
public sealed record ChargeLmnp
{
    /// <summary>Construit une charge validée.</summary>
    /// <exception cref="ArgumentException">Libellé vide.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Montant négatif.</exception>
    public ChargeLmnp(string libelle, NatureChargeLmnp nature, decimal montant)
    {
        if (string.IsNullOrWhiteSpace(libelle))
        {
            throw new ArgumentException("Le libellé de la charge est obligatoire.", nameof(libelle));
        }

        if (montant < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(montant), montant, "Le montant d'une charge ne peut pas être négatif.");
        }

        Libelle = libelle;
        Nature = nature;
        Montant = montant;
    }

    /// <summary>Libellé.</summary>
    public string Libelle { get; }

    /// <summary>Nature (ligne de la 2033-B).</summary>
    public NatureChargeLmnp Nature { get; }

    /// <summary>Montant de l'année.</summary>
    public decimal Montant { get; }
}

/// <summary>Amortissement différé (CGI art. 39 C II, 3) : fraction non déduite, rattachée à son année d'origine.</summary>
public sealed record AmortissementDiffere
{
    /// <summary>Construit un différé validé.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Montant nul ou négatif.</exception>
    public AmortissementDiffere(int anneeOrigine, decimal montant)
    {
        if (montant <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(montant), montant, "Le montant d'un amortissement différé doit être strictement positif.");
        }

        AnneeOrigine = anneeOrigine;
        Montant = montant;
    }

    /// <summary>Année de l'exercice d'origine.</summary>
    public int AnneeOrigine { get; }

    /// <summary>Montant restant à déduire.</summary>
    public decimal Montant { get; }
}

/// <summary>
/// Données de l'exercice d'un titulaire : charges de l'activité non afférentes aux biens (comptabilité, honoraires juridiques, domiciliation, CFE : BOI-BIC-AMT-20-40-10-20-20170301 § 70),
/// déductibles mais hors de la limite de l'art. 39 C II. La nature de chaque charge donne la ligne de la 2033-B (242 pour la comptabilité, les honoraires et la domiciliation : lecture tracée).
/// </summary>
public sealed record ExerciceTitulaireLmnp
{
    /// <summary>Construit des données de titulaire validées.</summary>
    /// <param name="titulaire">Titulaire concerné.</param>
    /// <param name="chargesNonAfferentes">Charges non afférentes aux biens, hors limite.</param>
    /// <param name="recettesSoumisesCotisationsSociales">Choix saisi : les recettes du titulaire sont soumises aux cotisations sociales (5NM / 5WE) et non aux prélèvements sociaux du patrimoine (5NA / 5NY).</param>
    public ExerciceTitulaireLmnp(TitulaireLmnp titulaire, IReadOnlyList<ChargeLmnp> chargesNonAfferentes, bool recettesSoumisesCotisationsSociales = false)
    {
        ArgumentNullException.ThrowIfNull(chargesNonAfferentes);
        Titulaire = titulaire;
        ChargesNonAfferentes = chargesNonAfferentes.ToArray();
        RecettesSoumisesCotisationsSociales = recettesSoumisesCotisationsSociales;
    }

    /// <summary>Titulaire.</summary>
    public TitulaireLmnp Titulaire { get; }

    /// <summary>Charges non afférentes aux biens.</summary>
    public IReadOnlyList<ChargeLmnp> ChargesNonAfferentes { get; }

    /// <summary>Choix saisi : recettes soumises aux cotisations sociales.</summary>
    public bool RecettesSoumisesCotisationsSociales { get; }
}

/// <summary>Données de l'exercice d'un bien (totaux annuels saisis), rattachées au bien par son identifiant.</summary>
public sealed record ExerciceBienMeuble
{
    /// <summary>Construit des données d'exercice validées.</summary>
    /// <param name="identifiantBien">Identifiant du bien.</param>
    /// <param name="loyers">Total annuel des recettes (loyers acquis), ≥ 0.</param>
    /// <param name="valeurLocativeOccupationPrivee">Valeur locative de la période d'occupation privée (V117), ≥ 0, ajoutée aux recettes.</param>
    /// <param name="charges">Charges de l'exercice.</param>
    /// <param name="differesAnterieurs">Stock d'amortissements différés au début de l'exercice (années d'origine distinctes).</param>
    /// <param name="nonLoue">Aucun jour de location sur l'exercice entier : le bien est en cessation de la location (BOI-BIC-AMT-20-40-10-30-20120912 § 130 à 150 ; V111).</param>
    /// <param name="debutLocation">Premier jour de location dans l'exercice (absent : loué depuis le début de l'exercice). Une seule période de location par bien (V122).</param>
    /// <param name="finLocation">Dernier jour de location dans l'exercice, inclus (absent : loué jusqu'à la fin de l'exercice).</param>
    /// <param name="cession">Date de cession du bien, dans l'exercice (V111, V123) : dotation de l'exercice amortie jusqu'à la veille de la cession (BOI-BIC-AMT-20-10-20120912 § 250, al. 1), période de location arrêtée à la veille, stock différé du bien éteint.</param>
    /// <param name="libelleBien">Libellé du bien, cité dans le message de refus d'une période inversée (absent : l'identifiant).</param>
    /// <exception cref="ArgumentException">Identifiant vide, années d'origine en double, bien non loué avec des loyers ou une période de location, période inversée, début de location à partir de la date de cession (J21).</exception>
    /// <exception cref="ArgumentOutOfRangeException">Montant négatif.</exception>
    public ExerciceBienMeuble(
        string identifiantBien, decimal loyers, decimal valeurLocativeOccupationPrivee, IReadOnlyList<ChargeLmnp> charges, IReadOnlyList<AmortissementDiffere> differesAnterieurs,
        bool nonLoue = false, DateOnly? debutLocation = null, DateOnly? finLocation = null, DateOnly? cession = null, string? libelleBien = null)
    {
        if (string.IsNullOrWhiteSpace(identifiantBien))
        {
            throw new ArgumentException("L'identifiant du bien est obligatoire.", nameof(identifiantBien));
        }

        if (loyers < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(loyers), loyers, "Les loyers ne peuvent pas être négatifs.");
        }

        if (valeurLocativeOccupationPrivee < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(valeurLocativeOccupationPrivee), valeurLocativeOccupationPrivee, "La valeur locative ne peut pas être négative.");
        }

        ArgumentNullException.ThrowIfNull(charges);
        ArgumentNullException.ThrowIfNull(differesAnterieurs);
        if (differesAnterieurs.Select(d => d.AnneeOrigine).Distinct().Count() != differesAnterieurs.Count)
        {
            throw new ArgumentException("Deux amortissements différés ne peuvent pas avoir la même année d'origine.", nameof(differesAnterieurs));
        }

        if (nonLoue && (loyers > 0m || debutLocation is not null || finLocation is not null))
        {
            throw new ArgumentException("Un bien sans aucun jour de location sur l'exercice (cessation de la location) n'a ni loyers ni période de location.", nameof(nonLoue));
        }

        if (debutLocation is { } debut && finLocation is { } fin && fin < debut)
        {
            throw new ArgumentException(
                string.Create(CultureInfo.InvariantCulture, $"La fin de la période de location du bien « {(string.IsNullOrWhiteSpace(libelleBien) ? identifiantBien : libelleBien)} » ({fin:yyyy-MM-dd}) est antérieure à son début ({debut:yyyy-MM-dd})."),
                nameof(finLocation));
        }

        if (debutLocation is { } debutLoc && cession is { } dateCession && debutLoc >= dateCession)
        {
            throw new ArgumentException(
                string.Create(CultureInfo.InvariantCulture, $"Le début de la période de location du bien « {(string.IsNullOrWhiteSpace(libelleBien) ? identifiantBien : libelleBien)} » ({debutLoc:yyyy-MM-dd}) n'est pas antérieur à sa date de cession ({dateCession:yyyy-MM-dd})."),
                nameof(debutLocation));
        }

        IdentifiantBien = identifiantBien;
        NonLoue = nonLoue;
        DebutLocation = debutLocation;
        FinLocation = finLocation;
        Cession = cession;
        Loyers = loyers;
        ValeurLocativeOccupationPrivee = valeurLocativeOccupationPrivee;
        Charges = charges.ToArray();
        DifferesAnterieurs = differesAnterieurs.ToArray();
    }

    /// <summary>Identifiant du bien.</summary>
    public string IdentifiantBien { get; }

    /// <summary>Aucun jour de location sur l'exercice entier : cessation de la location (V111).</summary>
    public bool NonLoue { get; }

    /// <summary>Premier jour de location dans l'exercice, ou absent.</summary>
    public DateOnly? DebutLocation { get; }

    /// <summary>Dernier jour de location dans l'exercice, ou absent.</summary>
    public DateOnly? FinLocation { get; }

    /// <summary>Date de cession du bien, ou absente.</summary>
    public DateOnly? Cession { get; }

    /// <summary>Loyers acquis de l'exercice.</summary>
    public decimal Loyers { get; }

    /// <summary>Valeur locative de l'occupation privée (V117).</summary>
    public decimal ValeurLocativeOccupationPrivee { get; }

    /// <summary>Charges de l'exercice.</summary>
    public IReadOnlyList<ChargeLmnp> Charges { get; }

    /// <summary>Stock différé au début de l'exercice.</summary>
    public IReadOnlyList<AmortissementDiffere> DifferesAnterieurs { get; }
}

/// <summary>Suivi des amortissements différés d'un bien, par année d'origine (BOI-BIC-AMT-20-40-10-40-20130826 § 1) : stock de début, différé de l'année, imputé, éteint (cession), stock de fin.</summary>
public sealed record SuiviDifferesBien(
    IReadOnlyList<AmortissementDiffere> StockDebut, decimal DiffereExercice, IReadOnlyList<AmortissementDiffere> Imputes, IReadOnlyList<AmortissementDiffere> Eteint,
    IReadOnlyList<AmortissementDiffere> StockFin)
{
    /// <summary>Total du stock de début.</summary>
    public decimal TotalStockDebut => StockDebut.Sum(d => d.Montant);

    /// <summary>Total imputé dans l'exercice.</summary>
    public decimal TotalImputes => Imputes.Sum(d => d.Montant);

    /// <summary>Total éteint (cession du bien).</summary>
    public decimal TotalEteint => Eteint.Sum(d => d.Montant);

    /// <summary>Total du stock de fin.</summary>
    public decimal TotalStockFin => StockFin.Sum(d => d.Montant);
}

/// <summary>Résultat d'un bien pour l'exercice (montants exacts, sans arrondi sauf les deux cumuls arrondis d'affichage).</summary>
public sealed record ResultatBienLmnp(
    string Identifiant, string Libelle, TitulaireLmnp Titulaire,
    decimal Recettes, decimal ChargesExternes, decimal ImpotsTaxes, decimal ChargesFinancieres, decimal FraisAcquisitionEnCharge, decimal VncSorties,
    decimal Dotation, decimal Plafond, decimal DotationDeduite, decimal DiffereExercice,
    IReadOnlyList<AmortissementDiffere> DifferesImputes, IReadOnlyList<AmortissementDiffere> StockFin,
    decimal ResultatComptable, decimal ResultatFiscal, decimal Reintegration, decimal Deduction,
    decimal CumulPratique, decimal CumulAdmis, decimal CumulPratiqueArrondi, decimal CumulAdmisArrondi, SuiviDifferesBien Suivi,
    decimal DotationHorsLimite, int JoursLoues, bool EnCessationLocation, bool Cede)
{
    /// <summary>Autres charges au sens de l'art. 39 C II, 2 : charges saisies, frais d'acquisition passés en charge de l'exercice, VNC des sorties (V110).</summary>
    public decimal AutresCharges => ChargesExternes + ImpotsTaxes + ChargesFinancieres + FraisAcquisitionEnCharge + VncSorties;

    /// <summary>Différés imputés dans l'exercice.</summary>
    public decimal TotalDifferesImputes => DifferesImputes.Sum(d => d.Montant);

    /// <summary>Différés imputés au titre de la cessation de la location (sur le bénéfice restant du titulaire) : tous les imputés si le bien est en cessation, sinon aucun.</summary>
    public decimal TotalDifferesImputesCessation => EnCessationLocation ? TotalDifferesImputes : 0m;
}

/// <summary>Lignes de la liasse 2033-B d'un titulaire.</summary>
public sealed record Lignes2033BLmnp(
    decimal L218Recettes, decimal L242AutresChargesExternes, decimal L244ImpotsTaxes, decimal L294ChargesFinancieres, decimal FraisAcquisitionEnCharge, decimal VncSorties,
    decimal L254Dotations, decimal L310ResultatComptable, decimal L318Reintegration, decimal L350Deduction, decimal ResultatFiscal)
{
    /// <summary>Ligne 352 : bénéfice fiscal.</summary>
    public decimal L352Benefice => Math.Max(0m, ResultatFiscal);

    /// <summary>Ligne 354 : déficit fiscal (montant positif).</summary>
    public decimal L354Deficit => Math.Max(0m, -ResultatFiscal);
}

/// <summary>Affectation du résultat d'un titulaire aux cases de la 2042 C PRO (V124) : bénéfice en 5NA / 5NM, 5OA / 5OM, 5PA / 5PM ; déficit en 5NY / 5WE, 5OY / 5XE, 5PY / 5YE.</summary>
/// <param name="Case">Case de la déclaration (selon le titulaire, le signe du résultat et le choix saisi).</param>
/// <param name="Montant">Montant arrondi à l'euro de la ligne 352 (bénéfice) ou 354 (déficit) ; nul si le résultat est nul.</param>
/// <param name="Benefice">Vrai pour un bénéfice ou un résultat nul, faux pour un déficit.</param>
/// <param name="SoumisCotisationsSociales">Choix saisi : recettes soumises aux cotisations sociales (cases 5xM et 5xE).</param>
/// <param name="RecettesAuDessusSeuil">Information seulement : recettes du titulaire au-delà de 23 000 € (CSS art. L. 611-1, 6° ; V125). Faux si les paramètres ne sont pas fournis.</param>
public sealed record AffectationResultatLmnp(string Case, decimal Montant, bool Benefice, bool SoumisCotisationsSociales, bool RecettesAuDessusSeuil);

/// <summary>Liasse 2033-B d'un titulaire : lignes exactes et lignes arrondies (V119).</summary>
/// <param name="Exactes">Somme des biens du titulaire, sans arrondi.</param>
/// <param name="Arrondies">Chaque ligne arrondie à l'euro ; comptable et fiscal recalculés à partir des lignes arrondies.</param>
/// <param name="ResultatFiscalArrondiSurExact">Lecture alternative de V119 : arrondi du résultat fiscal exact.</param>
public sealed record LiasseLmnp(TitulaireLmnp Titulaire, Lignes2033BLmnp Exactes, Lignes2033BLmnp Arrondies, decimal ResultatFiscalArrondiSurExact, AffectationResultatLmnp Affectation);

/// <summary>Limite de l'art. 39 C II, 2 d'un titulaire, appréciée globalement sur ses biens loués (BOI-BIC-AMT-20-40-10-20-20170301 § 100).</summary>
/// <param name="LoyersAcquis">Somme des loyers acquis (hors valeur locative de l'occupation privée : § 50).</param>
/// <param name="ChargesAfferentes">Somme des autres charges afférentes aux biens (§ 60).</param>
/// <param name="ChargesNonAfferentes">Charges de l'activité non afférentes aux biens, hors limite (§ 70).</param>
/// <param name="Plafond">max(0 ; loyers acquis − charges afférentes).</param>
/// <param name="DotationLimitee">Somme des dotations soumises à la limite.</param>
/// <param name="FractionExclue">max(0 ; dotation limitée − plafond), répartie entre les biens (V120) : différé de l'exercice.</param>
/// <param name="ResteApresDotation">max(0 ; plafond − dotation limitée), disponible pour les différés antérieurs.</param>
/// <param name="DifferesImputes">Différés antérieurs des biens loués imputés dans le reste (art. 39 C II, 3).</param>
/// <param name="DotationHorsLimite">Dotations hors limite : fraction hors période de location et dotation des biens en cessation (-20 § 1, al. 2).</param>
/// <param name="BeneficeAvantCessation">Résultat du titulaire avant l'imputation des stocks des biens en cessation (V111).</param>
/// <param name="DifferesImputesCessation">Stocks des biens en cessation de la location imputés sur le bénéfice restant, sans créer de déficit (-30 § 130 à 150).</param>
public sealed record LimiteTitulaireLmnp(
    TitulaireLmnp Titulaire, decimal LoyersAcquis, decimal ChargesAfferentes, decimal ChargesNonAfferentes, decimal Plafond, decimal DotationLimitee, decimal FractionExclue,
    decimal ResteApresDotation, decimal DifferesImputes, decimal DotationHorsLimite, decimal BeneficeAvantCessation, decimal DifferesImputesCessation);

/// <summary>Compte de résultat LMNP au réel et art. 39 C II pour un exercice (jalon J18, D43).</summary>
public sealed record ResultatLmnpReel(
    int Exercice, OptionFraisAcquisition Option, bool ComptabiliteSuperSimplifiee, ResultatAmortissementsLmnp Amortissements,
    IReadOnlyList<ResultatBienLmnp> Biens, IReadOnlyList<LiasseLmnp> Liasses, IReadOnlyList<LimiteTitulaireLmnp> Limites, IReadOnlyList<LigneTrace> Trace);

/// <summary>Stock d'amortissements différés d'un bien repris à l'exercice suivant, par année d'origine.</summary>
public sealed record StockDiffereBien(string IdentifiantBien, IReadOnlyList<AmortissementDiffere> Stock);

/// <summary>
/// Reprise de l'exercice N + 1 produite à partir du résultat de l'exercice N : stocks différés par bien et par année d'origine (biens cédés exclus), déficits antérieurs LMNP du foyer
/// 5GA à 5GJ décalés d'un an (déficit de l'année ajouté, déficits imputés sur le bénéfice réel du foyer, solde de dix ans perdu : règle de J15, V97).
/// </summary>
/// <param name="Exercice">Exercice N + 1.</param>
/// <param name="Stocks">Stock de fin de chaque bien non cédé.</param>
/// <param name="Deficits">Déficits antérieurs de l'exercice N + 1 (5GA = année N − 9, 5GJ = année N).</param>
/// <param name="ResultatFoyer">Résultat réel du foyer de l'exercice N : somme des liasses arrondies (bénéfices et déficits compensés).</param>
/// <param name="DeficitsImputes">Déficits antérieurs imputés sur le bénéfice réel du foyer.</param>
/// <param name="SoldePerdu">Solde de la plus ancienne année, perdu après dix ans.</param>
public sealed record RepriseLmnp(
    int Exercice, IReadOnlyList<StockDiffereBien> Stocks, DeficitsAnterieursLmnp Deficits, decimal ResultatFoyer, decimal DeficitsImputes, decimal SoldePerdu, IReadOnlyList<LigneTrace> Trace)
{
    /// <summary>Stock repris d'un bien (vide si le bien est inconnu, cédé ou sans stock).</summary>
    public IReadOnlyList<AmortissementDiffere> StockDuBien(string identifiantBien)
        => Stocks.FirstOrDefault(s => string.Equals(s.IdentifiantBien, identifiantBien, StringComparison.Ordinal))?.Stock ?? [];
}
