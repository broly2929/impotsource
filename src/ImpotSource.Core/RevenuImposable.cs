using System;
using System.Collections.Generic;
using System.Linq;

namespace ImpotSource.Core;

/// <summary>Revenu imposable du foyer et ses étapes.</summary>
/// <param name="SalairesNets">Σ (salaires − déduction), peut être négatif si des frais réels dépassent les salaires.</param>
/// <param name="PensionsNettes">Σ pensions − abattement du foyer.</param>
/// <param name="RevenuBrutGlobal">Salaires nets + pensions nettes, plancher à 0.</param>
/// <param name="TotalCharges">Charges déductibles après limitation au revenu brut global.</param>
/// <param name="RevenuNetGlobal">Revenu brut global − charges.</param>
/// <param name="AbattementSpecial">Abattement de l'art. 157 bis.</param>
/// <param name="RevenuImposable">Revenu net global − abattement spécial, arrondi à l'euro (art. 193), jamais négatif.</param>
/// <param name="Trace">D'abord par personne (déclarant 1, déclarant 2, personnes à charge), puis le foyer.</param>
public sealed record ResultatRevenuImposable(
    decimal SalairesNets, decimal PensionsNettes, decimal RevenuBrutGlobal, decimal TotalCharges, decimal RevenuNetGlobal,
    decimal AbattementSpecial, decimal RevenuImposable, IReadOnlyList<LigneTrace> Trace)
{
    /// <summary>Revenus de capitaux mobiliers (J5) ; null si les paramètres des revenus catégoriels n'ont pas été fournis.</summary>
    public ResultatRcm? Rcm { get; init; }

    /// <summary>Plus-values de cession de valeurs mobilières (J5) ; null sans paramètres des revenus catégoriels.</summary>
    public ResultatPlusValues? PlusValues { get; init; }

    /// <summary>Revenus fonciers (J5) ; null sans paramètres des revenus catégoriels.</summary>
    public ResultatFoncier? Foncier { get; init; }

    /// <summary>Location meublée non professionnelle (J15, D42) ; null sans paramètres des revenus catégoriels.</summary>
    public ResultatLmnp? Lmnp { get; init; }

    /// <summary>CSG déductible calculée sur les revenus de capitaux mobiliers (hors case 6DE saisie).</summary>
    public decimal CsgDeductibleCalculee { get; init; }

    /// <summary>Déduction PER du foyer, réintégrée au revenu fiscal de référence.</summary>
    public decimal DeductionPer { get; init; }

    /// <summary>Vrai si les frais réels du déclarant 1 sont retenus à la place de la déduction forfaitaire (V55 ; sert aux cotisations syndicales, J6).</summary>
    public bool FraisReelsRetenusDeclarant1 { get; init; }

    /// <summary>Vrai si les frais réels du déclarant 2 sont retenus à la place de la déduction forfaitaire.</summary>
    public bool FraisReelsRetenusDeclarant2 { get; init; }

    /// <summary>Abattement de 196 B (alinéa 2) pour les personnes prises en charge d'un enfant marié, pacsé ou chargé de famille rattaché (J51), après limitation au revenu net global restant ; 0 sans enfant en case N.</summary>
    public decimal AbattementRattachement { get; init; }

    /// <summary>Pensions alimentaires perçues (1AO) nettes de leur part de l'abattement de 10 % (J51, V210) : comprises dans <see cref="PensionsNettes"/>, soumises à acompte dans le PAS.</summary>
    public decimal PensionsAlimentairesPercuesNettes { get; init; }

    /// <summary>Montant déduit pour chaque pension d'enfant majeur (6EL, 6EM), dans l'ordre des pensions saisies : min(versé ; plafond), avant limitation éventuelle des charges au revenu brut global.</summary>
    public IReadOnlyList<decimal> DeductionsPensionsEnfantsMajeurs { get; init; } = Array.Empty<decimal>();
}

/// <summary>Calcul du revenu imposable à partir du foyer (revenus catégoriels J4 : salaires et pensions). Fonction pure.</summary>
public static class RevenuImposable
{
    private const string ReferenceCsg =
        "CSG déductible (case 6DE, montant saisi) ; brochure pratique IR 2026, BR-CHG p. 225 et BR-CALC p. 379-380";

    private const string ReferenceFoyer =
        "CGI art. 156 ; brochure pratique IR 2026, fiche 2041 FDC BR-CALC p. 379-380 ; charges BR-CHG p. 225 et 235 "
        + "(https://www.impots.gouv.fr/www2/fichiers/documentation/brochure/ir_2026/pdf_som/21-calcul_impot_369a382.pdf)";

    /// <summary>Arrondit à l'euro le plus proche, la fraction égale à 0,50 comptée pour 1 (CGI art. 193), avec sa ligne de trace.</summary>
    public static ResultatArrondi Arrondir(decimal revenu, ParametresRevenuImposable parametres)
    {
        ArgumentNullException.ThrowIfNull(parametres);
        var montant = Montants.Euro(revenu);
        var ligne = new LigneTrace(
            "Arrondi à l'euro le plus proche (0,50 compté pour 1)", revenu, 0m, montant, parametres.Arrondi.Source.Reference);
        return new ResultatArrondi(montant, ligne);
    }

    /// <summary>
    /// Revenu brut global (salaires nets + pensions nettes + revenus de capitaux mobiliers et plus-values au barème + revenu foncier net, plancher 0) − charges (limitées au revenu brut global) − abattement spécial,
    /// arrondi à l'euro. Les frais réels supérieurs aux salaires s'imputent sur les autres revenus du foyer (NON SOURCÉ).
    /// Les charges comprennent la CSG déductible calculée sur les revenus de capitaux mobiliers (J5), en plus de la case 6DE saisie.
    /// Les revenus catégoriels (J5) exigent <paramref name="categories"/> ; un foyer qui en comporte sans ces paramètres est rejeté.
    /// </summary>
    /// <exception cref="ArgumentException">Revenus catégoriels présents sans paramètres, saisie refusée par le simulateur (4BE, 4BC), ou rattachement d'enfant majeur refusé (J51 : paramètres absents ou conditions non remplies).</exception>
    public static ResultatRevenuImposable Calculer(
        Foyer foyer, ParametresRevenuImposable parametres, ParametresCategories? categories = null, ParametresRattachement? rattachement = null)
    {
        ArgumentNullException.ThrowIfNull(foyer);
        ArgumentNullException.ThrowIfNull(parametres);
        if (foyer.EnfantsRattaches.Count > 0)
        {
            ControleRattachement.Controler(foyer, rattachement ?? throw new ArgumentException(
                "Les paramètres du rattachement d'un enfant majeur (J51) sont requis : le foyer comporte des enfants rattachés (cases J ou N).", nameof(rattachement)));
        }

        if (categories is null && ACategories(foyer))
        {
            throw new ArgumentException("Les paramètres des revenus catégoriels sont requis : le foyer comporte des revenus de capitaux mobiliers, des plus-values ou des revenus fonciers.", nameof(categories));
        }

        var trace = new List<LigneTrace>();
        var personnes = new List<(string Nom, RevenusPersonne Revenus)> { ("Déclarant 1", foyer.Declarant1) };
        if (foyer.Declarant2 is not null)
        {
            personnes.Add(("Déclarant 2", foyer.Declarant2));
        }

        for (var i = 0; i < foyer.PersonnesACharge.Count; i++)
        {
            personnes.Add(($"Personne à charge {i + 1}", foyer.PersonnesACharge[i]));
        }

        // Enfants majeurs rattachés (J51) : revenus de l'année entière en colonne « personnes à charge », avec leur propre déduction de 10 % et l'abattement des pensions.
        foreach (var (nom, revenus) in foyer.RevenusRattaches)
        {
            personnes.Add((nom, revenus));
        }

        var salairesNets = 0m;
        var fraisReelsRetenus = new List<bool>();
        var abattementsIndividuels = new List<ResultatAbattementPension>();
        foreach (var (nom, revenus) in personnes)
        {
            var salaires = DeductionSalaires.Calculer(nom, revenus, parametres);
            trace.AddRange(salaires.Trace);
            salairesNets += salaires.SalairesNets;
            fraisReelsRetenus.Add(salaires.FraisReels);
            var pensions = AbattementPensions.Individuel(nom, revenus.PensionsAAbattre, parametres);
            trace.AddRange(pensions.Trace);
            abattementsIndividuels.Add(pensions);
        }

        var abattementPensions = AbattementPensions.Foyer(abattementsIndividuels, parametres);
        var pensionsAlimentairesNettes = 0m;
        if (personnes.Any(p => p.Revenus.PensionsAlimentairesPercues > 0m))
        {
            if (abattementPensions.SommeAbattementsIndividuels > abattementPensions.Abattement)
            {
                throw new ArgumentException(
                    "Pension alimentaire perçue (1AO) : cas non pris en charge, le plafond de l'abattement de 10 % du foyer est atteint et sa ventilation entre la pension alimentaire et les autres pensions n'est pas établie (cas V219).");
            }

            for (var i = 0; i < personnes.Count; i++)
            {
                var r = personnes[i].Revenus;
                pensionsAlimentairesNettes += NetPensionAlimentaire(r, abattementsIndividuels[i].Abattement);
            }
        }

        trace.AddRange(abattementPensions.Trace);
        trace.Add(new LigneTrace("Foyer — Salaires nets de tous les membres", salairesNets, 0m, salairesNets, ReferenceFoyer));
        ResultatRcm? rcm = null;
        ResultatPlusValues? plusValues = null;
        ResultatFoncier? foncier = null;
        ResultatLmnp? lmnp = null;
        var categoriel = 0m;
        if (categories is not null)
        {
            rcm = CalculRcm.Calculer(foyer.Capitaux, categories);
            plusValues = CalculPlusValues.Calculer(foyer.PlusValues, foyer.Capitaux.OptionBareme, categories);
            foncier = CalculFoncier.Calculer(foyer.Fonciers, categories);
            trace.AddRange(rcm.Trace);
            trace.AddRange(plusValues.Trace);
            trace.AddRange(foncier.Trace);
            if (!foyer.LocationMeublee.Vide)
            {
                var parametresLmnp = categories.Lmnp
                    ?? throw new ArgumentException("Les paramètres de la location meublée (J15) sont requis : le foyer comporte des cases 5N*, 5O*, 5P* ou 5GA à 5GJ.", nameof(categories));
                // V98 : revenus d'activité = traitements, salaires et pensions nets catégoriels (art. 79), autres revenus d'activité hors périmètre.
                lmnp = CalculLmnp.Calculer(foyer.LocationMeublee, parametresLmnp, Math.Max(0m, salairesNets) + abattementPensions.PensionsNettes);
                trace.AddRange(lmnp.Trace);
            }

            categoriel = rcm.AuBareme + plusValues.AuBareme + foncier.RevenuNet + (lmnp?.Resultat ?? 0m);
        }

        var somme = salairesNets + abattementPensions.PensionsNettes + categoriel;
        var revenuBrutGlobal = Math.Max(0m, somme);
        if (somme < 0m)
        {
            trace.Add(new LigneTrace("Foyer — Revenu brut global ramené à 0 (plancher : pas de déficit global en J4)", somme, 0m, revenuBrutGlobal, ReferenceFoyer));
        }

        trace.Add(new LigneTrace(
            categoriel == 0m ? "Foyer — Revenu brut global (salaires nets + pensions nettes)" : "Foyer — Revenu brut global (salaires nets + pensions nettes + revenus catégoriels au barème)",
            somme, 0m, revenuBrutGlobal, ReferenceFoyer));

        var charges = foyer.Charges ?? new ChargesDeductibles();
        var chargesBrutes = 0m;
        if (charges.CsgDeductible > 0m)
        {
            chargesBrutes += charges.CsgDeductible;
            trace.Add(new LigneTrace("Foyer — CSG déductible (6DE)", charges.CsgDeductible, 0m, charges.CsgDeductible, ReferenceCsg));
        }

        var csgCalculee = rcm?.CsgDeductible ?? 0m;
        if (csgCalculee > 0m)
        {
            chargesBrutes += csgCalculee;
            trace.Add(new LigneTrace(
                "Foyer — CSG déductible calculée sur les revenus de capitaux mobiliers", csgCalculee, 0m, csgCalculee,
                categories!.PrelevementsSociaux.TauxCsgDeductible.Source.Reference));
        }

        var pensionsAlimentaires = PensionsAlimentaires.Calculer(charges.PensionsEnfantsMajeurs ?? Array.Empty<PensionEnfantMajeur>(), charges.AutresPensionsAlimentaires, parametres);
        chargesBrutes += pensionsAlimentaires.Total;
        trace.AddRange(pensionsAlimentaires.Trace);

        // Ordre d'imputation (simulateur officiel, cas V53 et V53b) : CSG déductible (6DE + calculée), pensions alimentaires (NON SOURCÉ), puis PER
        // sur le reste du revenu brut global ; seule la déduction PER effective est réintégrée au revenu fiscal de référence.
        var deductionPer = 0m;
        EpargneRetraite.Controler(charges.PerDeclarant1, charges.PerDeclarant2, charges.Mutualisation);
        if (charges.PerDeclarant1 is not null || charges.PerDeclarant2 is not null)
        {
            var per = EpargneRetraite.Calculer(
                charges.PerDeclarant1 ?? new VersementsPer(0m, 0m), charges.PerDeclarant2 ?? new VersementsPer(0m, 0m), charges.Mutualisation);
            trace.AddRange(Montants.Prefixer(per.Trace, "Foyer — "));
            deductionPer = Math.Min(per.Total, Math.Max(0m, revenuBrutGlobal - chargesBrutes));
            chargesBrutes += deductionPer;
            if (deductionPer < per.Total)
            {
                trace.Add(new LigneTrace(
                    "Foyer — Déduction PER effective après limitation au revenu brut global (CSG déductible et pensions imputées en premier)",
                    per.Total, 0m, deductionPer, "CGI art. 163 quatervicies et 156 ; simulateur officiel, cas V52, V53, V53b ; brochure pratique IR 2026, BR-CHG p. 231-234"));
            }
        }

        var totalCharges = Math.Min(chargesBrutes, revenuBrutGlobal);
        if (totalCharges < chargesBrutes)
        {
            trace.Add(new LigneTrace(
                "Foyer — Limitation des charges au revenu brut global (aucun déficit créé ; excédent non reportable)",
                chargesBrutes, 0m, totalCharges, ReferenceFoyer));
        }

        var revenuNetGlobal = revenuBrutGlobal - totalCharges;
        trace.Add(new LigneTrace("Foyer — Revenu net global (revenu brut global − charges)", revenuBrutGlobal, 0m, revenuNetGlobal, ReferenceFoyer));

        var eligibles =
            (foyer.Declarant1.PlusDe65Ans || foyer.Situation.ConditionDeclarant == ConditionPersonnelle.Invalidite ? 1 : 0)
            + (foyer.Declarant2 is not null && (foyer.Declarant2.PlusDe65Ans || foyer.Situation.ConditionConjoint == ConditionPersonnelle.Invalidite) ? 1 : 0);
        var special = AbattementSpecial.Calculer(revenuNetGlobal, eligibles, parametres);
        trace.AddRange(special.Trace);

        // Abattement de 196 B (alinéa 2) par personne prise en charge d'un enfant en case N : après le revenu net global, après l'abattement spécial dont les
        // seuils sont appréciés sur le revenu net global (brochure IR 2026, CI p. 370 note 2), sans jamais créer de revenu négatif.
        var abattementRattachement = 0m;
        var apresSpecial = revenuNetGlobal - special.Abattement;
        if (rattachement is not null && foyer.EnfantsRattaches.Any(e => e.EstN))
        {
            var parPersonne = rattachement.AbattementParPersonne;
            var total = 0m;
            for (var i = 0; i < foyer.EnfantsRattaches.Count; i++)
            {
                var enfant = foyer.EnfantsRattaches[i];
                if (!enfant.EstN)
                {
                    continue;
                }

                var quoi = new List<string> { $"enfant rattaché {i + 1}" };
                if (enfant.Conjoint is not null)
                {
                    quoi.Add($"conjoint de l'enfant rattaché {i + 1}");
                }

                for (var k = 1; k <= enfant.PetitsEnfantsExclusifs; k++)
                {
                    quoi.Add($"petit-enfant {k} de l'enfant rattaché {i + 1}");
                }

                foreach (var q in quoi)
                {
                    total += parPersonne.Valeur;
                    trace.Add(new LigneTrace($"Foyer — Abattement de rattachement ({q})", parPersonne.Valeur, 0m, parPersonne.Valeur, parPersonne.Source.Reference));
                }
            }

            abattementRattachement = Math.Max(0m, Math.Min(total, apresSpecial));
            if (abattementRattachement < total)
            {
                trace.Add(new LigneTrace(
                    "Foyer — Abattement de rattachement ramené au revenu net global restant (aucun revenu imposable négatif ; cas non établi au simulateur, V212)", total, 0m,
                    abattementRattachement, parPersonne.Source.Reference));
            }

            apresSpecial -= abattementRattachement;
        }

        var arrondi = Arrondir(apresSpecial, parametres);
        trace.Add(arrondi.Ligne with { Libelle = "Foyer — " + arrondi.Ligne.Libelle });
        trace.Add(new LigneTrace("Foyer — Revenu imposable", apresSpecial, 0m, arrondi.Montant, parametres.Arrondi.Source.Reference));

        return new ResultatRevenuImposable(
            salairesNets, abattementPensions.PensionsNettes, revenuBrutGlobal, totalCharges, revenuNetGlobal, special.Abattement, arrondi.Montant, trace)
        {
            Rcm = rcm,
            PlusValues = plusValues,
            Foncier = foncier,
            Lmnp = lmnp,
            CsgDeductibleCalculee = csgCalculee,
            DeductionPer = deductionPer,
            FraisReelsRetenusDeclarant1 = fraisReelsRetenus[0],
            FraisReelsRetenusDeclarant2 = foyer.Declarant2 is not null && fraisReelsRetenus[1],
            AbattementRattachement = abattementRattachement,
            PensionsAlimentairesPercuesNettes = pensionsAlimentairesNettes,
            DeductionsPensionsEnfantsMajeurs = pensionsAlimentaires.DeductionsPensionsEnfantsMajeurs,
        };
    }

    /// <summary>
    /// Pension alimentaire perçue nette de sa part de l'abattement individuel de 10 % (celui de l'ensemble pensions et 1AO de la personne, réparti au prorata des montants :
    /// NON SOURCÉ lorsqu'une personne a les deux). Plafond du foyer non atteint, contrôlé par l'appelant.
    /// </summary>
    internal static decimal NetPensionAlimentaire(RevenusPersonne revenus, decimal abattementIndividuel)
        => revenus.PensionsAlimentairesPercues == 0m
            ? 0m
            : revenus.PensionsAlimentairesPercues - abattementIndividuel * revenus.PensionsAlimentairesPercues / revenus.PensionsAAbattre;

    /// <summary>Vrai si le foyer porte un montant de revenu de capitaux mobiliers, de plus-value (hors moins-value reportable 3VH), de revenu foncier ou de location meublée.</summary>
    private static bool ACategories(Foyer foyer)
    {
        var c = foyer.Capitaux;
        var f = foyer.Fonciers;
        return c.TotalBrut > 0m || c.Case2CK > 0m || c.Case2CA > 0m || foyer.PlusValues.Case3VG > 0m
            || f.Case4BE > 0m || f.Case4BA > 0m || f.Case4BB > 0m || f.Case4BC > 0m || f.Case4BD > 0m || !foyer.LocationMeublee.Vide;
    }
}
