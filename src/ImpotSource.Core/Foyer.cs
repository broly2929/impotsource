using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ImpotSource.Core;

/// <summary>Revenus d'une personne du foyer (montants entiers en euros, positifs ou nuls) : salaires 1xJ, frais réels 1xK, pensions 1xS.</summary>
/// <param name="Salaires">Salaires, traitements (1AJ, 1BJ, 1CJ, 1DJ).</param>
/// <param name="FraisReels">Frais réels (1AK à 1DK) ; null = déduction forfaitaire de 10 %. Des frais renseignés ne remplacent la déduction forfaitaire que s'ils lui sont supérieurs (V55, D19) ; une case 1AK à 0 conserve donc le forfait.</param>
/// <param name="Pensions">Pensions, retraites, rentes (1AS à 1DS).</param>
/// <param name="PlusDe65Ans">Âgé de plus de 65 ans au 31 décembre de l'année des revenus (condition de l'art. 157 bis).</param>
/// <param name="PensionsAlimentairesPercues">Pensions alimentaires perçues (1AO, 1BO…, J51, D61) : pour l'impôt, même catégorie et même abattement de 10 % que les pensions (BOI-IR-BASE-20-30-20-20-20200529 § 270) ; dans le PAS, revenu soumis à acompte pour son montant net imposable, hors retenue (CGI art. 204 C, 204 G).</param>
public sealed record RevenusPersonne(decimal Salaires = 0m, decimal? FraisReels = null, decimal Pensions = 0m, bool PlusDe65Ans = false, decimal PensionsAlimentairesPercues = 0m)
{
    public decimal Salaires { get; init => field = Montants.Entier(value, nameof(Salaires)); } = Montants.Entier(Salaires, nameof(Salaires));

    public decimal? FraisReels { get; init => field = value is { } f ? Montants.Entier(f, nameof(FraisReels)) : null; } = FraisReels is { } f ? Montants.Entier(f, nameof(FraisReels)) : null;

    public decimal Pensions { get; init => field = Montants.Entier(value, nameof(Pensions)); } = Montants.Entier(Pensions, nameof(Pensions));

    public decimal PensionsAlimentairesPercues { get; init => field = Montants.Entier(value, nameof(PensionsAlimentairesPercues)); } = Montants.Entier(PensionsAlimentairesPercues, nameof(PensionsAlimentairesPercues));

    /// <summary>Pensions soumises à l'abattement de 10 % de l'art. 158 5 a : pensions, retraites et rentes, et pensions alimentaires perçues.</summary>
    public decimal PensionsAAbattre => Pensions + PensionsAlimentairesPercues;
}

/// <summary>Versements sur un plan d'épargne retraite d'un déclarant (CGI art. 163 quatervicies), tels que saisis d'après l'avis d'impôt.</summary>
/// <param name="Cotisations">Cotisations versées dans l'année (6NS + 6RS ou 6NT + 6RT).</param>
/// <param name="PlafondAnnee">Plafond de déduction de l'année (6PS, 6PT) ; null = case non saisie, distincte d'une case saisie à 0 (D51, J31 : un versement sans plafond saisi est refusé, <see cref="EpargneRetraite.Controler"/>).</param>
/// <param name="NonUtilisesN1">Plafond non utilisé de l'année précédente.</param>
/// <param name="NonUtilisesN2">Plafond non utilisé d'il y a deux ans.</param>
/// <param name="NonUtilisesN3">Plafond non utilisé d'il y a trois ans.</param>
public sealed record VersementsPer(decimal Cotisations, decimal? PlafondAnnee, decimal NonUtilisesN1 = 0m, decimal NonUtilisesN2 = 0m, decimal NonUtilisesN3 = 0m)
{
    public decimal Cotisations { get; init => field = Montants.Entier(value, nameof(Cotisations)); } = Montants.Entier(Cotisations, nameof(Cotisations));

    public decimal? PlafondAnnee { get; init => field = value is { } p ? Montants.Entier(p, nameof(PlafondAnnee)) : null; } = PlafondAnnee is { } p ? Montants.Entier(p, nameof(PlafondAnnee)) : null;

    public decimal NonUtilisesN1 { get; init => field = Montants.Entier(value, nameof(NonUtilisesN1)); } = Montants.Entier(NonUtilisesN1, nameof(NonUtilisesN1));

    public decimal NonUtilisesN2 { get; init => field = Montants.Entier(value, nameof(NonUtilisesN2)); } = Montants.Entier(NonUtilisesN2, nameof(NonUtilisesN2));

    public decimal NonUtilisesN3 { get; init => field = Montants.Entier(value, nameof(NonUtilisesN3)); } = Montants.Entier(NonUtilisesN3, nameof(NonUtilisesN3));

    /// <summary>Plafond disponible (un plafond de l'année non saisi compte pour 0) : plafond de l'année et reliquats des trois années précédentes (CGI art. 163 quatervicies) ; borne la déduction (<see cref="EpargneRetraite"/>).</summary>
    public decimal PlafondDisponible => (PlafondAnnee ?? 0m) + NonUtilisesN3 + NonUtilisesN2 + NonUtilisesN1;
}

/// <summary>Pension versée à un enfant majeur (6EL, 6EM) ; <paramref name="PlafondDouble"/> si l'enfant est marié ou chargé de famille (CGI art. 156 II 2°).</summary>
public sealed record PensionEnfantMajeur(decimal Montant, bool PlafondDouble = false)
{
    public decimal Montant { get; init => field = Montants.Entier(value, nameof(Montant)); } = Montants.Entier(Montant, nameof(Montant));
}

/// <summary>Charges déductibles du revenu global modélisées au jalon J4.</summary>
/// <param name="CsgDeductible">CSG déductible (6DE), saisie.</param>
/// <param name="PensionsEnfantsMajeurs">Pensions versées aux enfants majeurs (6EL, 6EM).</param>
/// <param name="AutresPensionsAlimentaires">Autres pensions alimentaires (6GU), sans plafond.</param>
/// <param name="PerDeclarant1">Versements PER du déclarant 1.</param>
/// <param name="PerDeclarant2">Versements PER du déclarant 2 (couple seulement).</param>
/// <param name="Mutualisation">Case 6QR : mutualisation des plafonds du couple.</param>
public sealed record ChargesDeductibles(
    decimal CsgDeductible = 0m, IReadOnlyList<PensionEnfantMajeur>? PensionsEnfantsMajeurs = null, decimal AutresPensionsAlimentaires = 0m,
    VersementsPer? PerDeclarant1 = null, VersementsPer? PerDeclarant2 = null, bool Mutualisation = false)
{
    public decimal CsgDeductible { get; init => field = Montants.Entier(value, nameof(CsgDeductible)); } = Montants.Entier(CsgDeductible, nameof(CsgDeductible));

    public IReadOnlyList<PensionEnfantMajeur>? PensionsEnfantsMajeurs { get; init => field = Copie(value); } = Copie(PensionsEnfantsMajeurs);

    public decimal AutresPensionsAlimentaires { get; init => field = Montants.Entier(value, nameof(AutresPensionsAlimentaires)); } = Montants.Entier(AutresPensionsAlimentaires, nameof(AutresPensionsAlimentaires));

    private static IReadOnlyList<PensionEnfantMajeur> Copie(IReadOnlyList<PensionEnfantMajeur>? pensions)
    {
        var copie = (pensions ?? Array.Empty<PensionEnfantMajeur>()).ToArray();
        if (copie.Any(p => p is null))
        {
            throw new ArgumentNullException(nameof(pensions), "Une pension d'enfant majeur est null.");
        }

        return Array.AsReadOnly(copie);
    }
}

/// <summary>Foyer des jalons J4 à J7 et J15 (location meublée) : situation, revenus des déclarants et des personnes à charge, charges déductibles, revenus de capitaux mobiliers, plus-values, revenus fonciers, réductions et crédits d'impôt, prélèvement à la source déjà payé.</summary>
public sealed record Foyer
{
    public Foyer(
        SituationFoyer situation, RevenusPersonne declarant1, RevenusPersonne? declarant2 = null,
        IReadOnlyList<RevenusPersonne>? personnesACharge = null, ChargesDeductibles? charges = null,
        RevenusCapitaux? capitaux = null, PlusValuesMobilieres? plusValues = null, RevenusFonciers? fonciers = null,
        ReductionsCreditsFoyer? reductionsCredits = null, PrelevementSourceFoyer? prelevementSource = null, LocationMeubleeFoyer? locationMeublee = null,
        IReadOnlyList<EnfantRattache>? enfantsRattaches = null)
    {
        ArgumentNullException.ThrowIfNull(situation);
        ArgumentNullException.ThrowIfNull(declarant1);
        var couple = situation.Situation == SituationFamiliale.Marie;
        if (couple && declarant2 is null)
        {
            throw new ArgumentException("Le déclarant 2 est obligatoire pour un couple marié ou pacsé.", nameof(declarant2));
        }

        if (!couple && declarant2 is not null)
        {
            throw new ArgumentException("Le déclarant 2 n'existe que pour un couple marié ou pacsé.", nameof(declarant2));
        }

        var copie = (personnesACharge ?? Array.Empty<RevenusPersonne>()).ToArray();
        if (copie.Any(p => p is null))
        {
            throw new ArgumentNullException(nameof(personnesACharge), "Une personne à charge est null.");
        }

        if (copie.Length > situation.EnfantsExclusifs + situation.EnfantsResidenceAlternee)
        {
            throw new ArgumentException("Plus de personnes à charge avec revenus que d'enfants à charge dans la situation du foyer.", nameof(personnesACharge));
        }

        var rattaches = (enfantsRattaches ?? Array.Empty<EnfantRattache>()).ToArray();
        if (rattaches.Any(r => r is null))
        {
            throw new ArgumentNullException(nameof(enfantsRattaches), "Un enfant rattaché est null.");
        }

        if (rattaches.Count(r => !r.EstN) != situation.EnfantsMajeursRattaches)
        {
            throw new ArgumentException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Le nombre d'enfants majeurs rattachés célibataires sans enfant (case J) de la situation ({situation.EnfantsMajeursRattaches}) doit être celui des enfants rattachés fournis ({rattaches.Count(r => !r.EstN)}) : leurs âges et leurs revenus sont nécessaires au calcul."),
                nameof(enfantsRattaches));
        }

        if (situation.CaseL && rattaches.Length > 0)
        {
            throw new ArgumentException("La case L suppose l'absence d'enfant à charge ou rattaché (CGI art. 195-1 ; brochure IR 2026, « Situation du foyer » p. 77).", nameof(situation));
        }

        if (!couple && charges is not null && (charges.PerDeclarant2 is not null || charges.Mutualisation))
        {
            throw new ArgumentException("Le PER du déclarant 2 et la mutualisation (6QR) sont réservés aux couples.", nameof(charges));
        }

        var capitauxFoyer = (capitaux ?? new RevenusCapitaux()).Valider();
        var plusValuesFoyer = (plusValues ?? new PlusValuesMobilieres()).Valider();
        var fonciersFoyer = (fonciers ?? new RevenusFonciers()).Valider();
        if (plusValuesFoyer.Case3SG > 0m && !capitauxFoyer.OptionBareme)
        {
            throw new ArgumentException("La case 3SG ne peut être renseignée qu'avec l'option pour le barème (2OP) : saisie refusée par le simulateur officiel (cas V27-refus).", nameof(plusValues));
        }

        var reductionsFoyer = (reductionsCredits ?? new ReductionsCreditsFoyer()).Valider(situation);
        var prelevementFoyer = (prelevementSource ?? new PrelevementSourceFoyer()).Valider(situation);
        var locationFoyer = (locationMeublee ?? new LocationMeubleeFoyer()).Valider(situation);

        Situation = situation;
        Declarant1 = declarant1;
        Declarant2 = declarant2;
        PersonnesACharge = Array.AsReadOnly(copie);
        Charges = charges;
        Capitaux = capitauxFoyer;
        PlusValues = plusValuesFoyer;
        Fonciers = fonciersFoyer;
        ReductionsCredits = reductionsFoyer;
        PrelevementSource = prelevementFoyer;
        LocationMeublee = locationFoyer;
        EnfantsRattaches = Array.AsReadOnly(rattaches);
    }

    public SituationFoyer Situation { get; }

    public RevenusPersonne Declarant1 { get; }

    public RevenusPersonne? Declarant2 { get; }

    public IReadOnlyList<RevenusPersonne> PersonnesACharge { get; }

    public ChargesDeductibles? Charges { get; }

    /// <summary>Revenus de capitaux mobiliers (jamais null ; vide par défaut).</summary>
    public RevenusCapitaux Capitaux { get; }

    /// <summary>Plus-values de cession de valeurs mobilières (jamais null ; vide par défaut).</summary>
    public PlusValuesMobilieres PlusValues { get; }

    /// <summary>Revenus fonciers (jamais null ; vide par défaut).</summary>
    public RevenusFonciers Fonciers { get; }

    /// <summary>Cases des réductions et crédits d'impôt (J6) et années de naissance des déclarants (jamais null ; vide par défaut).</summary>
    public ReductionsCreditsFoyer ReductionsCredits { get; }

    /// <summary>Prélèvement à la source déjà payé (8HV à 8IX) et indicateur du taux nul (J7) (jamais null ; vide par défaut).</summary>
    public PrelevementSourceFoyer PrelevementSource { get; }

    /// <summary>Cases de location meublée non professionnelle (J15, D42) : colonnes 5N*, 5O*, 5P* et déficits antérieurs 5GA à 5GJ (jamais null ; vide par défaut).</summary>
    public LocationMeubleeFoyer LocationMeublee { get; }

    /// <summary>Enfants majeurs rattachés (J51, D61) : célibataires sans enfant (case J, une part) ou mariés, pacsés, chargés de famille (case N, abattement de 196 B) ; jamais null, vide par défaut. Distincts des personnes à charge de la situation (<see cref="PersonnesACharge"/>).</summary>
    public IReadOnlyList<EnfantRattache> EnfantsRattaches { get; }

    /// <summary>Nombre de personnes rattachées (J : l'enfant ; N : l'enfant, son conjoint, leurs enfants à charge exclusive), compté comme personnes à charge pour la CDHR (simulateur, cas R01, R03, R03b).</summary>
    public int NombrePersonnesRattachees => EnfantsRattaches.Sum(e => e.NombrePersonnes);

    /// <summary>Revenus des personnes rattachées, nommés pour la trace : l'enfant, puis son conjoint (colonne « personnes à charge » : 1CJ, 1DJ…).</summary>
    public IReadOnlyList<(string Nom, RevenusPersonne Revenus)> RevenusRattaches
        => EnfantsRattaches
            .SelectMany((e, i) => e.Conjoint is { } c
                ? new[] { ($"Enfant rattaché {i + 1}", e.Revenus), ($"Conjoint de l'enfant rattaché {i + 1}", c.Revenus) }
                : new[] { ($"Enfant rattaché {i + 1}", e.Revenus) })
            .ToList();
}
