using System;
using System.Collections.Generic;
using System.Globalization;
using ImpotSource.Core;

namespace ImpotSource.Optimiseur;

/// <summary>
/// Simulations d'effet marginal (D24), hors classement : dons 7UF et versements PER 6NS / 6NT supplémentaires, jusqu'au plafond disponible lu dans le moteur
/// (limite des dons et base à 66 % du résultat des dons ; <see cref="VersementsPer.PlafondDisponible"/>). L'optimiseur ne recalcule aucun plafond.
/// </summary>
internal static class EffetsMarginaux
{
    /// <summary>Calcule les effets marginaux du foyer saisi ; un levier dont le plafond disponible est nul n'est pas simulé.</summary>
    internal static IReadOnlyList<EffetMarginal> Calculer(Foyer saisi, Variante saisie, ParametresFoyer parametres, OptionsEffetMarginal options)
    {
        var effets = new List<EffetMarginal>();
        AjouterDons(effets, saisi, saisie, parametres, options);
        AjouterPer(effets, saisi, saisie, parametres, options);
        return effets;
    }

    private static void AjouterDons(List<EffetMarginal> effets, Foyer saisi, Variante saisie, ParametresFoyer parametres, OptionsEffetMarginal options)
    {
        // Plafond disponible lu dans le résultat du moteur sur la situation saisie : Limite (20 % du revenu imposable, renseignée même sans don) − Base66Brute.
        var dons = ImpotFoyer.Calculer(saisi, parametres).ReductionsCredits.Dons;
        // Les cases sont des montants entiers d'euros : le plafond est tronqué à l'euro inférieur (troncature, non un arrondi fiscal).
        var plafond = decimal.Floor(Math.Max(0m, dons.Limite - dons.Base66Brute));
        var reductions = saisi.ReductionsCredits;
        AjouterEffet(
            effets, "DONS", "dons aux organismes d'intérêt général (7UF)", plafond, saisie, parametres, options,
            n => Reconstruire(saisi, saisi.Charges, reductions with { Case7UF = reductions.Case7UF + n }));
    }

    private static void AjouterPer(List<EffetMarginal> effets, Foyer saisi, Variante saisie, ParametresFoyer parametres, OptionsEffetMarginal options)
    {
        var charges = saisi.Charges;
        if (charges is null)
        {
            return;
        }

        if (charges.Mutualisation)
        {
            // Plafonds mutualisés (6QR) : somme des plafonds disponibles moins somme des cotisations ; les versements s'ajoutent à la case 6NS.
            var d1 = charges.PerDeclarant1 ?? new VersementsPer(0m, 0m);
            var d2 = charges.PerDeclarant2 ?? new VersementsPer(0m, 0m);
            var plafond = Math.Max(0m, d1.PlafondDisponible + d2.PlafondDisponible - d1.Cotisations - d2.Cotisations);
            AjouterEffet(
                effets, "PER1", "versements sur un plan d'épargne retraite (6NS), plafonds mutualisés (6QR)", plafond, saisie, parametres, options,
                n => Reconstruire(saisi, charges with { PerDeclarant1 = d1 with { Cotisations = d1.Cotisations + n } }, saisi.ReductionsCredits));
            return;
        }

        if (charges.PerDeclarant1 is { } per1)
        {
            AjouterEffet(
                effets, "PER1", "versements sur un plan d'épargne retraite du déclarant 1 (6NS)", Math.Max(0m, per1.PlafondDisponible - per1.Cotisations), saisie, parametres, options,
                n => Reconstruire(saisi, charges with { PerDeclarant1 = per1 with { Cotisations = per1.Cotisations + n } }, saisi.ReductionsCredits));
        }

        if (charges.PerDeclarant2 is { } per2)
        {
            AjouterEffet(
                effets, "PER2", "versements sur un plan d'épargne retraite du déclarant 2 (6NT)", Math.Max(0m, per2.PlafondDisponible - per2.Cotisations), saisie, parametres, options,
                n => Reconstruire(saisi, charges with { PerDeclarant2 = per2 with { Cotisations = per2.Cotisations + n } }, saisi.ReductionsCredits));
        }
    }

    private static void AjouterEffet(
        List<EffetMarginal> effets, string levier, string description, decimal plafond, Variante saisie, ParametresFoyer parametres, OptionsEffetMarginal options,
        Func<decimal, Foyer> construire)
    {
        if (plafond <= 0m)
        {
            return;
        }

        var points = new List<PointMarginal>();
        foreach (var montant in Montants(plafond, options.Pas))
        {
            var identifiant = $"marginal:{levier}:+{montant.ToString("0", CultureInfo.InvariantCulture)}";
            var libelle = $"simulation d'effet marginal : {description}, supplément de {Leviers.Euros(montant)}";
            var variante = Optimiseur.Evaluer(identifiant, libelle, () => construire(montant), parametres, saisie.TotalPaye, false);
            // Présentation seulement (pas un arrondi fiscal) : écart par euro supplémentaire à 4 décimales.
            var parEuro = variante.Calculable ? Math.Round(variante.Ecart / montant, 4, MidpointRounding.AwayFromZero) : 0m;
            points.Add(new PointMarginal(montant, variante, parEuro));
        }

        effets.Add(new EffetMarginal(levier, "simulation d'effet marginal : " + description, plafond, PasEffectif(plafond, options.Pas), points));
    }

    /// <summary>Pas appliqué : le pas des options, relevé au quotient du plafond par le nombre maximal de points (arrondi à l'euro supérieur) s'il est trop petit.</summary>
    internal static decimal PasEffectif(decimal plafond, decimal pas) => Math.Max(pas, decimal.Ceiling(plafond / OptionsEffetMarginal.NombreMaximalDePoints));

    /// <summary>
    /// Montants supplémentaires simulés : multiples du pas jusqu'au plafond, plafond inclus, au plus <see cref="OptionsEffetMarginal.NombreMaximalDePoints"/> points
    /// (le pas est relevé au quotient du plafond par ce nombre, arrondi à l'euro supérieur, s'il est trop petit).
    /// </summary>
    internal static IReadOnlyList<decimal> Montants(decimal plafond, decimal pas)
    {
        var effectif = PasEffectif(plafond, pas);
        var montants = new List<decimal>();
        for (var m = effectif; m <= plafond; m += effectif)
        {
            montants.Add(m);
        }

        if (montants.Count == 0 || montants[^1] != plafond)
        {
            montants.Add(plafond);
        }

        return montants;
    }

    private static Foyer Reconstruire(Foyer f, ChargesDeductibles? charges, ReductionsCreditsFoyer reductions) => new(
        f.Situation, f.Declarant1, f.Declarant2, f.PersonnesACharge, charges, f.Capitaux, f.PlusValues, f.Fonciers, reductions, f.PrelevementSource, f.LocationMeublee, f.EnfantsRattaches);
}
