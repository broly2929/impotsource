using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ImpotSource.Core;

namespace ImpotSource.Optimiseur;

/// <summary>Codes stables des options de la comparaison du rattachement (identifiants, jamais des libellés).</summary>
public static class CodesOptionRattachement
{
    /// <summary>Option A : l'enfant est rattaché au foyer des parents (cases J ou N).</summary>
    public const string Rattachement = "RATTACHEMENT";

    /// <summary>Option B : les parents déduisent la pension saisie, l'enfant est imposé seul avec la pension perçue.</summary>
    public const string Pension = "PENSION";

    /// <summary>Option B' (hypothèse « forfait d'hébergement ») : comme B avec la pension au forfait d'hébergement, distincte de la pension saisie.</summary>
    public const string PensionForfaitHebergement = "PENSION_FORFAIT_HEBERGEMENT";

    /// <summary>Option C : ni rattachement ni pension, l'enfant est imposé seul.</summary>
    public const string AucunDesDeux = "AUCUN";
}

/// <summary>
/// Entrée de la comparaison pour un même enfant majeur. Le foyer des parents est fourni SANS cet enfant : ni son rattachement ni une pension pour lui (les trois options
/// s'excluent) ; les pensions déjà saisies (6EL, 6EM pour d'autres enfants, 6GU) restent et la pension de l'option B s'y ajoute.
/// </summary>
/// <param name="FoyerParents">Foyer des parents, sans l'enfant.</param>
/// <param name="Enfant">Enfant : situation, année de naissance, études, infirmité, revenus, conjoint, petits-enfants.</param>
/// <param name="PensionSaisie">Pension annuelle versée à l'enfant, en euros entiers ; null ou 0 = aucune pension saisie (l'optimiseur n'invente aucun montant).</param>
/// <param name="ParentParticipeSeulEntretien">Le parent participe seul à l'entretien du ménage de l'enfant marié ou pacsé, ou subvient seul aux besoins de l'enfant chargé de famille : plafond doublé (CGI art. 156 II 2°).</param>
/// <param name="HypotheseForfaitHebergement">Hypothèse facultative : l'enfant vit sous le toit des parents toute l'année (forfait d'hébergement, année entière, sans prorata).</param>
public sealed record EntreeComparaisonRattachement
{
    public EntreeComparaisonRattachement(
        Foyer foyerParents, EnfantRattache enfant, decimal? pensionSaisie = null, bool parentParticipeSeulEntretien = false, bool hypotheseForfaitHebergement = false)
    {
        ArgumentNullException.ThrowIfNull(foyerParents);
        ArgumentNullException.ThrowIfNull(enfant);
        if (pensionSaisie < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(pensionSaisie), pensionSaisie, "La pension saisie ne peut pas être négative.");
        }

        if (pensionSaisie is { } p && p != decimal.Truncate(p))
        {
            throw new ArgumentException("La pension saisie est un nombre entier d'euros.", nameof(pensionSaisie));
        }

        FoyerParents = foyerParents;
        Enfant = enfant;
        PensionSaisie = pensionSaisie;
        ParentParticipeSeulEntretien = parentParticipeSeulEntretien;
        HypotheseForfaitHebergement = hypotheseForfaitHebergement;
    }

    public Foyer FoyerParents { get; }

    public EnfantRattache Enfant { get; }

    public decimal? PensionSaisie { get; }

    public bool ParentParticipeSeulEntretien { get; }

    public bool HypotheseForfaitHebergement { get; }
}

/// <summary>
/// Une option de la comparaison. Non calculable (<see cref="Calculable"/> faux) : <see cref="Motif"/> porte le message du moteur (ou « aucune pension saisie »), les montants valent 0.
/// </summary>
/// <param name="Code">Code de <see cref="CodesOptionRattachement"/>.</param>
/// <param name="Libelle">Libellé neutre.</param>
/// <param name="EstHypothese">Vrai pour l'option « hypothèse : forfait d'hébergement ».</param>
/// <param name="Calculable">Vrai si le moteur a calculé les foyers de l'option.</param>
/// <param name="Motif">Motif de l'impossibilité de calcul.</param>
/// <param name="PensionSaisie">Pension comparée (saisie, ou forfait pour l'hypothèse) ; 0 pour les options sans pension.</param>
/// <param name="PensionDeduite">Montant effectivement déduit par les parents, lu dans le résultat du moteur (après plafond).</param>
/// <param name="PensionPercueParEnfant">Pension portée dans le foyer de l'enfant (1AO) : le montant déduit par les parents.</param>
/// <param name="Parents">Résultat du moteur pour le foyer des parents (trace comprise).</param>
/// <param name="Enfant">Résultat du moteur pour le foyer propre de l'enfant ; null pour le rattachement (l'enfant n'a pas de foyer propre).</param>
/// <param name="TotalParents">Total payé des parents (impôt dû + prélèvements sociaux dus).</param>
/// <param name="TotalEnfant">Total payé de l'enfant (0 pour le rattachement).</param>
/// <param name="TotalDesDeuxFoyers">Somme des deux totaux.</param>
/// <param name="EcartAvecAucunDesDeux">Total des deux foyers − total de l'option « aucun des deux » ; null si l'une des deux options n'est pas calculable.</param>
/// <param name="TotalLePlusBas">Vrai si l'option a le total le plus bas parmi les options calculées (à égalité, toutes les options égales).</param>
public sealed record OptionRattachement(
    string Code, string Libelle, bool EstHypothese, bool Calculable, string? Motif, decimal PensionSaisie, decimal PensionDeduite, decimal PensionPercueParEnfant,
    Variante? Parents, Variante? Enfant, decimal TotalParents, decimal TotalEnfant, decimal TotalDesDeuxFoyers, decimal? EcartAvecAucunDesDeux, bool TotalLePlusBas);

/// <summary>Sortie de la comparaison : options dans l'ordre fixe A, B, B' (si hypothèse), C.</summary>
/// <param name="MentionLegale">Mention de SPEC § 1.</param>
/// <param name="Options">Options calculées ou non, dans l'ordre fixe.</param>
/// <param name="OptionsAuTotalLePlusBas">Codes des options au total le plus bas parmi les options calculées (toutes les options à égalité).</param>
/// <param name="Synthese">Phrase neutre de simulation, sans verbe de conseil.</param>
/// <param name="NonPrisEnCompte">Liste fixe de ce que la comparaison ne prend pas en compte.</param>
public sealed record ResultatComparaisonRattachement(
    string MentionLegale, IReadOnlyList<OptionRattachement> Options, IReadOnlyList<string> OptionsAuTotalLePlusBas, string Synthese, IReadOnlyList<string> NonPrisEnCompte);

/// <summary>
/// Comparaison « rattachement / pension / aucun des deux » pour un même enfant majeur (J51, D61). Aucune règle fiscale propre (D24) : chaque foyer est calculé par le moteur
/// (<see cref="ImpotFoyer.Calculer"/>, PAS compris) ; le montant déduit par les parents est lu dans le résultat du moteur (liste des déductions par pension), jamais recalculé, et l'enfant déclare cette pension
/// perçue (l'imposition chez l'enfant est limitée au montant déduit : BOFiP BOI-IR-BASE-20-30-20-20-20200529 § 270). Calcul séquentiel et déterministe.
/// Limites : année entière (forfait sans prorata mensuel) ; le foyer propre de l'enfant ne reprend ni infirmité ni études ; la case T des parents n'est pas modifiée.
/// </summary>
public static class ComparaisonRattachement
{
    /// <summary>Ce que la comparaison ne prend pas en compte (liste fixe, reprise mot pour mot dans chaque résultat).</summary>
    public static IReadOnlyList<string> NonPrisEnCompte { get; } = Array.AsReadOnly(new[]
    {
        "Aides sociales et bourses de l'enfant (bourses sur critères sociaux, aides au logement) : non prises en compte.",
        "Coût réel de la pension versée : seul l'impôt est comparé.",
        "Condition d'état de besoin de l'enfant et réalité des versements : non contrôlées.",
        "Effets hors impôt sur le revenu (taxe foncière, prestations) : non pris en compte.",
        "Non-cumul du rattachement et de la pension pour le même enfant la même année : les options s'excluent l'une l'autre.",
        "Réductions et crédits d'impôt liés aux enfants (frais de scolarité, emploi à domicile) : non recalculés.",
    });

    public static ResultatComparaisonRattachement Comparer(EntreeComparaisonRattachement entree, ParametresFoyer parametres)
    {
        ArgumentNullException.ThrowIfNull(entree);
        ArgumentNullException.ThrowIfNull(parametres);
        if (parametres.Pas is null)
        {
            throw new ArgumentException("Les paramètres du prélèvement à la source (PAS) sont obligatoires : le total payé est une sortie du moteur avec PAS.", nameof(parametres));
        }

        var rattachement = parametres.Rattachement
            ?? throw new ArgumentException("Les paramètres du rattachement sont obligatoires (forfait d'hébergement, âges).", nameof(parametres));

        var options = new List<OptionRattachement>
        {
            OptionA(entree, parametres),
        };
        var pension = entree.PensionSaisie ?? 0m;
        options.Add(
            pension > 0m
                ? OptionPension(entree, parametres, CodesOptionRattachement.Pension, false, pension, Libelle("Pension déduite par les parents (pension saisie : {0}), enfant imposé seul", pension))
                : NonCalculable(CodesOptionRattachement.Pension, "Pension déduite par les parents, enfant imposé seul", false, "aucune pension saisie", 0m));
        if (entree.HypotheseForfaitHebergement)
        {
            var forfait = rattachement.ForfaitHebergement(entree.Enfant.Situation);
            options.Add(OptionPension(
                entree, parametres, CodesOptionRattachement.PensionForfaitHebergement, true, forfait,
                Libelle("Pension au forfait d'hébergement de {0} (hypothèse : forfait d'hébergement, année entière, sans prorata mensuel), enfant imposé seul", forfait)));
        }

        options.Add(OptionC(entree, parametres));
        return Conclure(options);
    }

    private static ResultatComparaisonRattachement Conclure(List<OptionRattachement> options)
    {
        var aucun = options.Single(o => o.Code == CodesOptionRattachement.AucunDesDeux);
        var minimum = options.Where(o => o.Calculable).Select(o => (decimal?)o.TotalDesDeuxFoyers).Min();
        var finales = options
            .Select(o => o with
            {
                EcartAvecAucunDesDeux = o.Calculable && aucun.Calculable ? o.TotalDesDeuxFoyers - aucun.TotalDesDeuxFoyers : null,
                TotalLePlusBas = o.Calculable && o.TotalDesDeuxFoyers == minimum,
            })
            .ToList();
        var bas = finales.Where(o => o.TotalLePlusBas).ToList();
        return new ResultatComparaisonRattachement(
            Optimiseur.MentionLegale, finales, bas.Select(o => o.Code).ToList(), Synthese(bas, minimum), NonPrisEnCompte);
    }

    private static string Synthese(List<OptionRattachement> bas, decimal? minimum)
        => bas.Count switch
        {
            0 => "Simulation : aucune option calculable.",
            1 => Texte($"Simulation : total le plus bas parmi les options calculées : {bas[0].Libelle} ({minimum:0.##} €)."),
            _ => Texte($"Simulation : total le plus bas parmi les options calculées, à égalité ({minimum:0.##} €) : {string.Join(" ; ", bas.Select(o => o.Libelle))}."),
        };

    private static OptionRattachement OptionA(EntreeComparaisonRattachement entree, ParametresFoyer parametres)
    {
        const string libelle = "Rattachement de l'enfant au foyer des parents";
        var parents = Optimiseur.Evaluer(
            CodesOptionRattachement.Rattachement, libelle, () => FoyerParentsAvecRattachement(entree), parametres, null, false);
        return parents.Calculable
            ? Calculee(CodesOptionRattachement.Rattachement, libelle, false, 0m, 0m, 0m, parents, null)
            : NonCalculable(CodesOptionRattachement.Rattachement, libelle, false, parents.MessageRefus, 0m);
    }

    private static OptionRattachement OptionC(EntreeComparaisonRattachement entree, ParametresFoyer parametres)
    {
        const string libelle = "Ni rattachement ni pension, enfant imposé seul";
        var parents = Optimiseur.Evaluer(CodesOptionRattachement.AucunDesDeux, libelle, () => entree.FoyerParents, parametres, null, false);
        if (!parents.Calculable)
        {
            return NonCalculable(CodesOptionRattachement.AucunDesDeux, libelle, false, parents.MessageRefus, 0m);
        }

        var enfant = Optimiseur.Evaluer(CodesOptionRattachement.AucunDesDeux, libelle, () => FoyerEnfant(entree.Enfant, 0m), parametres, null, false);
        return enfant.Calculable
            ? Calculee(CodesOptionRattachement.AucunDesDeux, libelle, false, 0m, 0m, 0m, parents, enfant)
            : NonCalculable(CodesOptionRattachement.AucunDesDeux, libelle, false, MotifEnfant(enfant), 0m);
    }

    private static OptionRattachement OptionPension(
        EntreeComparaisonRattachement entree, ParametresFoyer parametres, string code, bool hypothese, decimal pension, string libelle)
    {
        var plafondDouble = entree.ParentParticipeSeulEntretien && entree.Enfant.EstN;
        var indice = entree.FoyerParents.Charges?.PensionsEnfantsMajeurs?.Count ?? 0;
        var parents = Optimiseur.Evaluer(code, libelle, () => FoyerParentsAvecPension(entree.FoyerParents, pension, plafondDouble), parametres, null, false);
        if (!parents.Calculable)
        {
            return NonCalculable(code, libelle, hypothese, parents.MessageRefus, pension);
        }

        // Montant déduit : résultat du moteur sur le foyer des parents de la variante (calcul pur, même appel que celui de la variante).
        var deduiteMoteur = PensionDeduiteParLeMoteur(ImpotFoyer.Calculer(parents.Foyer!, parametres), indice);
        if (deduiteMoteur is not { } deduite)
        {
            return NonCalculable(code, libelle, hypothese, "Le moteur n'expose pas de montant déduit pour la pension ajoutée.", pension);
        }

        var enfant = Optimiseur.Evaluer(code, libelle, () => FoyerEnfant(entree.Enfant, deduite), parametres, null, false);
        return enfant.Calculable
            ? Calculee(code, libelle, hypothese, pension, deduite, deduite, parents, enfant)
            : NonCalculable(code, libelle, hypothese, MotifEnfant(enfant), pension);
    }

    /// <summary>Montant déduit par les parents : liste des déductions du résultat du moteur, à l'indice de la pension ajoutée (dernière du foyer) ; jamais recalculé ici. Null si le moteur n'en expose pas à ce rang.</summary>
    private static decimal? PensionDeduiteParLeMoteur(ResultatImpotFoyer resultat, int indice)
        => indice < resultat.RevenuImposable.DeductionsPensionsEnfantsMajeurs.Count ? resultat.RevenuImposable.DeductionsPensionsEnfantsMajeurs[indice] : null;

    private static string MotifEnfant(Variante enfant) => "Foyer de l'enfant : " + enfant.MessageRefus;

    private static OptionRattachement Calculee(
        string code, string libelle, bool hypothese, decimal pension, decimal deduite, decimal percue, Variante parents, Variante? enfant)
    {
        var totalEnfant = enfant?.TotalPaye ?? 0m;
        return new OptionRattachement(
            code, libelle, hypothese, true, null, pension, deduite, percue, parents, enfant, parents.TotalPaye, totalEnfant, parents.TotalPaye + totalEnfant, null, false);
    }

    private static OptionRattachement NonCalculable(string code, string libelle, bool hypothese, string? motif, decimal pension)
        => new(code, libelle, hypothese, false, motif, pension, 0m, 0m, null, null, 0m, 0m, 0m, null, false);

    private static Foyer FoyerParentsAvecRattachement(EntreeComparaisonRattachement entree)
    {
        var f = entree.FoyerParents;
        var s = f.Situation;
        var rattaches = f.EnfantsRattaches.Append(entree.Enfant).ToArray();
        var situation = Situation(s, s.EnfantsMajeursRattaches + (entree.Enfant.EstN ? 0 : 1));
        return Reconstruire(f, situation, f.Charges, rattaches);
    }

    private static Foyer FoyerParentsAvecPension(Foyer f, decimal pension, bool plafondDouble)
    {
        var charges = f.Charges ?? new ChargesDeductibles();
        var pensions = (charges.PensionsEnfantsMajeurs ?? Array.Empty<PensionEnfantMajeur>()).Append(new PensionEnfantMajeur(pension, plafondDouble)).ToArray();
        return Reconstruire(f, f.Situation, charges with { PensionsEnfantsMajeurs = pensions }, f.EnfantsRattaches);
    }

    private static SituationFoyer Situation(SituationFoyer s, int rattaches)
        => new(
            s.Situation, s.EnfantsExclusifs, s.EnfantsResidenceAlternee, s.InvalidesExclusifs, s.InvalidesResidenceAlternee, s.CaseT, s.CaseL, s.ConditionDeclarant,
            s.ConditionConjoint, rattaches);

    private static Foyer Reconstruire(Foyer f, SituationFoyer situation, ChargesDeductibles? charges, IReadOnlyList<EnfantRattache> rattaches)
        => new(
            situation, f.Declarant1, f.Declarant2, f.PersonnesACharge, charges, f.Capitaux, f.PlusValues, f.Fonciers, f.ReductionsCredits, f.PrelevementSource,
            f.LocationMeublee, rattaches);

    /// <summary>Foyer propre de l'enfant : seul (célibataire, case 0DA), en couple avec son conjoint (marié ou pacsé) ou chargé de famille (case T, ses enfants à charge exclusive), avec la pension perçue sur le déclarant 1.</summary>
    private static Foyer FoyerEnfant(EnfantRattache e, decimal pensionPercue)
    {
        var revenus = e.Revenus with { PensionsAlimentairesPercues = e.Revenus.PensionsAlimentairesPercues + pensionPercue };
        return e.Situation switch
        {
            SituationRattache.MarieOuPacse => new Foyer(
                new SituationFoyer(SituationFamiliale.Marie), revenus, e.Conjoint!.Revenus,
                reductionsCredits: new ReductionsCreditsFoyer(Case0DA: e.AnneeNaissance, Case0DB: e.Conjoint.AnneeNaissance)),
            SituationRattache.CelibataireChargeDeFamille => new Foyer(
                new SituationFoyer(SituationFamiliale.Celibataire, enfantsExclusifs: e.PetitsEnfantsExclusifs, enfantsResidenceAlternee: e.PetitsEnfantsResidenceAlternee, caseT: true),
                revenus, reductionsCredits: new ReductionsCreditsFoyer(Case0DA: e.AnneeNaissance)),
            _ => new Foyer(new SituationFoyer(SituationFamiliale.Celibataire), revenus, reductionsCredits: new ReductionsCreditsFoyer(Case0DA: e.AnneeNaissance)),
        };
    }

    private static string Libelle(string modele, decimal montant) => string.Format(CultureInfo.InvariantCulture, modele, Leviers.Euros(montant));

    private static string Texte(FormattableString texte) => texte.ToString(CultureInfo.InvariantCulture);
}
