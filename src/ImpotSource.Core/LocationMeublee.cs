using System;
using System.Collections.Generic;
using System.Linq;

namespace ImpotSource.Core;

/// <summary>
/// Cases de location meublée non professionnelle d'une colonne de la 2042 C PRO (déclarant 1 : 5N*, déclarant 2 : 5O*, personnes à charge : 5P* ; jalon J15, D42).
/// Montants entiers en euros, positifs ou nuls. Les cases « soumises aux cotisations sociales » sont hors prélèvements sociaux du patrimoine (CSS art. L136-6 I f).
/// </summary>
/// <param name="RecettesTourismeClasse">5NG / 5OG / 5PG : recettes micro des meublés de tourisme classés et chambres d'hôtes (abattement de 50 %).</param>
/// <param name="RecettesTourismeNonClasse">5NH / 5OH / 5PH : recettes micro des meublés de tourisme non classés (abattement de 30 %).</param>
/// <param name="RecettesAutres">5NI / 5OI / 5PI : recettes micro des autres locations meublées, longue durée (abattement de 50 %).</param>
/// <param name="RecettesTourismeClasseCotisations">5NJ / 5OJ / 5PJ : comme 5NG, soumises aux cotisations sociales (50 %).</param>
/// <param name="RecettesTourismeNonClasseCotisations">5NK / 5OK / 5PK : comme 5NH, soumises aux cotisations sociales (30 %).</param>
/// <param name="RecettesAutresCotisations">5NL / 5OL / 5PL : comme 5NI, soumises aux cotisations sociales (50 %).</param>
/// <param name="BeneficeReel">5NA / 5OA / 5PA : bénéfice du régime réel.</param>
/// <param name="BeneficeReelCotisations">5NM / 5OM / 5PM : bénéfice du régime réel soumis aux cotisations sociales.</param>
/// <param name="DeficitReel">5NY / 5OY / 5PY : déficit du régime réel.</param>
/// <param name="DeficitReelCotisations">5WE / 5XE / 5YE : déficit du régime réel soumis aux cotisations sociales.</param>
/// <param name="SourceEtrangere">5EY / 5FY / 5GY : locations meublées ouvrant droit à un crédit d'impôt égal à l'impôt français ; saisie refusée comme par le simulateur officiel (D42 R6, cas L15).</param>
public sealed record LocationMeubleePersonne(
    decimal RecettesTourismeClasse = 0m, decimal RecettesTourismeNonClasse = 0m, decimal RecettesAutres = 0m,
    decimal RecettesTourismeClasseCotisations = 0m, decimal RecettesTourismeNonClasseCotisations = 0m, decimal RecettesAutresCotisations = 0m,
    decimal BeneficeReel = 0m, decimal BeneficeReelCotisations = 0m, decimal DeficitReel = 0m, decimal DeficitReelCotisations = 0m, decimal SourceEtrangere = 0m)
{
    private const string MessageRefus =
        "Locations meublées ouvrant droit à crédit d'impôt égal à l'impôt français : contactez votre service des impôts des particuliers";

    public decimal RecettesTourismeClasse { get; init => field = Montants.Entier(value, nameof(RecettesTourismeClasse)); } = Montants.Entier(RecettesTourismeClasse, nameof(RecettesTourismeClasse));

    public decimal RecettesTourismeNonClasse { get; init => field = Montants.Entier(value, nameof(RecettesTourismeNonClasse)); } = Montants.Entier(RecettesTourismeNonClasse, nameof(RecettesTourismeNonClasse));

    public decimal RecettesAutres { get; init => field = Montants.Entier(value, nameof(RecettesAutres)); } = Montants.Entier(RecettesAutres, nameof(RecettesAutres));

    public decimal RecettesTourismeClasseCotisations { get; init => field = Montants.Entier(value, nameof(RecettesTourismeClasseCotisations)); } = Montants.Entier(RecettesTourismeClasseCotisations, nameof(RecettesTourismeClasseCotisations));

    public decimal RecettesTourismeNonClasseCotisations { get; init => field = Montants.Entier(value, nameof(RecettesTourismeNonClasseCotisations)); } = Montants.Entier(RecettesTourismeNonClasseCotisations, nameof(RecettesTourismeNonClasseCotisations));

    public decimal RecettesAutresCotisations { get; init => field = Montants.Entier(value, nameof(RecettesAutresCotisations)); } = Montants.Entier(RecettesAutresCotisations, nameof(RecettesAutresCotisations));

    public decimal BeneficeReel { get; init => field = Montants.Entier(value, nameof(BeneficeReel)); } = Montants.Entier(BeneficeReel, nameof(BeneficeReel));

    public decimal BeneficeReelCotisations { get; init => field = Montants.Entier(value, nameof(BeneficeReelCotisations)); } = Montants.Entier(BeneficeReelCotisations, nameof(BeneficeReelCotisations));

    public decimal DeficitReel { get; init => field = Montants.Entier(value, nameof(DeficitReel)); } = Montants.Entier(DeficitReel, nameof(DeficitReel));

    public decimal DeficitReelCotisations { get; init => field = Montants.Entier(value, nameof(DeficitReelCotisations)); } = Montants.Entier(DeficitReelCotisations, nameof(DeficitReelCotisations));

    public decimal SourceEtrangere { get; init => field = Refuser(Montants.Entier(value, nameof(SourceEtrangere))); } = Refuser(Montants.Entier(SourceEtrangere, nameof(SourceEtrangere)));

    /// <summary>Recettes du micro-BIC, toutes lignes (5NG à 5NL).</summary>
    public decimal RecettesMicro
        => RecettesTourismeClasse + RecettesTourismeNonClasse + RecettesAutres + RecettesTourismeClasseCotisations + RecettesTourismeNonClasseCotisations + RecettesAutresCotisations;

    /// <summary>Recettes des meublés de tourisme non classés (5NH + 5NK).</summary>
    public decimal RecettesTourismeNonClasseTotal => RecettesTourismeNonClasse + RecettesTourismeNonClasseCotisations;

    /// <summary>Bénéfices du régime réel (5NA + 5NM) : minorant des recettes, non saisies.</summary>
    public decimal BeneficesReel => BeneficeReel + BeneficeReelCotisations;

    /// <summary>Vrai si aucune case n'est renseignée.</summary>
    public bool Vide => RecettesMicro == 0m && BeneficesReel == 0m && DeficitReel == 0m && DeficitReelCotisations == 0m;

    private static decimal Refuser(decimal montant)
    {
        if (montant > 0m)
        {
            throw new ArgumentException(MessageRefus + " (simulateur officiel, cas L15, D42 R6).");
        }

        return montant;
    }
}

/// <summary>
/// Déficits de location meublée non professionnelle des années antérieures, reportables dix ans (CGI art. 156 I 1° ter) : 5GA (2015, année d'origine la plus ancienne)
/// à 5GJ (2024). Montants entiers en euros, positifs ou nuls.
/// </summary>
public sealed record DeficitsAnterieursLmnp(
    decimal Case5GA = 0m, decimal Case5GB = 0m, decimal Case5GC = 0m, decimal Case5GD = 0m, decimal Case5GE = 0m,
    decimal Case5GF = 0m, decimal Case5GG = 0m, decimal Case5GH = 0m, decimal Case5GI = 0m, decimal Case5GJ = 0m)
{
    public decimal Case5GA { get; init => field = Montants.Entier(value, nameof(Case5GA)); } = Montants.Entier(Case5GA, nameof(Case5GA));

    public decimal Case5GB { get; init => field = Montants.Entier(value, nameof(Case5GB)); } = Montants.Entier(Case5GB, nameof(Case5GB));

    public decimal Case5GC { get; init => field = Montants.Entier(value, nameof(Case5GC)); } = Montants.Entier(Case5GC, nameof(Case5GC));

    public decimal Case5GD { get; init => field = Montants.Entier(value, nameof(Case5GD)); } = Montants.Entier(Case5GD, nameof(Case5GD));

    public decimal Case5GE { get; init => field = Montants.Entier(value, nameof(Case5GE)); } = Montants.Entier(Case5GE, nameof(Case5GE));

    public decimal Case5GF { get; init => field = Montants.Entier(value, nameof(Case5GF)); } = Montants.Entier(Case5GF, nameof(Case5GF));

    public decimal Case5GG { get; init => field = Montants.Entier(value, nameof(Case5GG)); } = Montants.Entier(Case5GG, nameof(Case5GG));

    public decimal Case5GH { get; init => field = Montants.Entier(value, nameof(Case5GH)); } = Montants.Entier(Case5GH, nameof(Case5GH));

    public decimal Case5GI { get; init => field = Montants.Entier(value, nameof(Case5GI)); } = Montants.Entier(Case5GI, nameof(Case5GI));

    public decimal Case5GJ { get; init => field = Montants.Entier(value, nameof(Case5GJ)); } = Montants.Entier(Case5GJ, nameof(Case5GJ));

    /// <summary>Les dix montants, du plus ancien (5GA) au plus récent (5GJ).</summary>
    public IReadOnlyList<decimal> ParAnnee => new[] { Case5GA, Case5GB, Case5GC, Case5GD, Case5GE, Case5GF, Case5GG, Case5GH, Case5GI, Case5GJ };
}

/// <summary>Cases de location meublée non professionnelle du foyer (J15, D42) : trois colonnes (déclarant 1, déclarant 2, personnes à charge) et déficits antérieurs 5GA à 5GJ.</summary>
public sealed record LocationMeubleeFoyer(
    LocationMeubleePersonne? Declarant1 = null, LocationMeubleePersonne? Declarant2 = null, LocationMeubleePersonne? PersonnesACharge = null,
    DeficitsAnterieursLmnp? Deficits = null)
{
    public LocationMeubleePersonne Declarant1 { get; init => field = value ?? new LocationMeubleePersonne(); } = Declarant1 ?? new LocationMeubleePersonne();

    public LocationMeubleePersonne Declarant2 { get; init => field = value ?? new LocationMeubleePersonne(); } = Declarant2 ?? new LocationMeubleePersonne();

    public LocationMeubleePersonne PersonnesACharge { get; init => field = value ?? new LocationMeubleePersonne(); } = PersonnesACharge ?? new LocationMeubleePersonne();

    public DeficitsAnterieursLmnp Deficits { get; init => field = value ?? new DeficitsAnterieursLmnp(); } = Deficits ?? new DeficitsAnterieursLmnp();

    /// <summary>Vrai si aucune case n'est renseignée.</summary>
    public bool Vide => Declarant1.Vide && Declarant2.Vide && PersonnesACharge.Vide && Deficits.ParAnnee.All(m => m == 0m);

    /// <summary>Contrôle de cohérence avec la situation du foyer ; appelé par <see cref="Foyer"/> (une copie <c>with</c> ne revalide que la case modifiée).</summary>
    internal LocationMeubleeFoyer Valider(SituationFoyer situation)
    {
        ArgumentNullException.ThrowIfNull(situation);
        if (situation.Situation != SituationFamiliale.Marie && !Declarant2.Vide)
        {
            throw new ArgumentException("Les cases 5O* (déclarant 2) sont réservées aux couples mariés ou pacsés.", nameof(situation));
        }

        return this;
    }
}
