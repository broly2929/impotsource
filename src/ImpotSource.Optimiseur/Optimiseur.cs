using System;
using System.Collections.Generic;
using System.Linq;
using ImpotSource.Core;

namespace ImpotSource.Optimiseur;

/// <summary>
/// Optimiseur (D24) : construit des variantes d'un même foyer saisi, appelle le moteur (<see cref="ImpotFoyer.Calculer"/>, PAS compris) sur chacune et les compare.
/// Aucune règle fiscale propre : toute grandeur fiscale vient d'un résultat du moteur. Calcul séquentiel et déterministe.
/// </summary>
public static class Optimiseur
{
    /// <summary>Mention légale de SPEC § 1.</summary>
    public const string MentionLegale = "Simulation indicative, sans valeur de conseil ; seul l'avis d'imposition fait foi.";

    /// <summary>Identifiant de la situation saisie quand aucun levier ne s'applique.</summary>
    internal const string IdentifiantSaisie = "SAISIE";

    public static ResultatOptimisation Optimiser(EntreeOptimisation entree, ParametresFoyer parametres)
    {
        ArgumentNullException.ThrowIfNull(entree);
        ArgumentNullException.ThrowIfNull(parametres);
        if (parametres.Pas is null)
        {
            throw new ArgumentException("Les paramètres du prélèvement à la source (PAS) sont obligatoires : le taux de foyer est une sortie de chaque variante.", nameof(parametres));
        }

        var saisi = entree.Saisi;
        var combinaisons = Leviers.Combiner(Leviers.Determiner(entree));
        var parties = Composants.De(saisi);

        // La situation saisie est calculée la première : elle sert de référence aux écarts.
        var (idSaisie, descriptionSaisie, _, _) = combinaisons.Single(x => x.EstSaisie);
        var saisie = Evaluer(idSaisie, descriptionSaisie, () => saisi, parametres, null, true);
        if (!saisie.Calculable)
        {
            throw new InvalidOperationException("La situation saisie est refusée par le moteur : " + saisie.MessageRefus);
        }

        var variantes = new List<Variante>();
        foreach (var (identifiant, description, appliquer, estSaisie) in combinaisons)
        {
            variantes.Add(estSaisie ? saisie : Evaluer(identifiant, description, () => appliquer(parties).VersFoyer(saisi), parametres, saisie.TotalPaye, false));
        }

        var classees = variantes
            .OrderBy(v => v.Calculable ? 0 : 1)
            .ThenBy(v => v.Calculable ? v.TotalPaye : 0m)
            .ThenBy(v => v.Identifiant, StringComparer.Ordinal)
            .ToList();
        var effets = EffetsMarginaux.Calculer(saisi, saisie, parametres, entree.Options ?? new OptionsEffetMarginal());
        return new ResultatOptimisation(MentionLegale, saisie, classees, effets);
    }

    /// <summary>
    /// Construit le foyer de la variante, le calcule avec le moteur et en tire la sortie. Seule <see cref="ArgumentException"/> (et ses dérivées, dont
    /// <see cref="ArgumentOutOfRangeException"/>) est un refus du moteur : c'est le seul type d'exception qu'il lève pour une saisie invalide, à la construction du foyer
    /// ou au calcul ; toute autre exception est un défaut et se propage.
    /// </summary>
    internal static Variante Evaluer(string identifiant, string description, Func<Foyer> construire, ParametresFoyer parametres, decimal? totalReference, bool estSaisie)
    {
        Foyer? foyer = null;
        try
        {
            foyer = construire();
            var r = ImpotFoyer.Calculer(foyer, parametres);
            var pas = r.PrelevementSource!;
            var total = pas.Regularisation.ImpotDu + pas.Regularisation.PrelevementsSociauxDus;
            var trace = new List<LigneTrace>(r.Trace);
            trace.AddRange(pas.Trace);
            return new Variante(
                identifiant, description, foyer, true, null, r.ImpotNet, pas.Regularisation.PrelevementsSociauxDus, total, r.RfrRetenu, pas.TauxFoyer.Taux,
                total - (totalReference ?? total), trace, estSaisie);
        }
        catch (ArgumentException e)
        {
            return new Variante(identifiant, description, foyer, false, e.Message, 0m, 0m, 0m, 0m, 0m, 0m, Array.Empty<LigneTrace>(), estSaisie);
        }
    }
}
