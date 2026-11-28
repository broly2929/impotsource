using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace ImpotSource.Core;

/// <summary>Abattement individuel sur les pensions d'une personne (avant plafond du foyer).</summary>
public sealed record ResultatAbattementPension(string Personne, decimal Pensions, decimal Abattement, IReadOnlyList<LigneTrace> Trace);

/// <summary>Abattement des pensions pour le foyer, après plafond.</summary>
/// <param name="SommeAbattementsIndividuels">Somme des abattements individuels, avant plafond.</param>
/// <param name="Abattement">min(somme ; plafond du foyer).</param>
/// <param name="PensionsNettes">Pensions brutes − abattement du foyer (aucune répartition du plafond entre pensionnés).</param>
public sealed record ResultatAbattementPensionsFoyer(
    decimal PensionsBrutes, decimal SommeAbattementsIndividuels, decimal Abattement, decimal PensionsNettes, IReadOnlyList<LigneTrace> Trace);

/// <summary>Abattement de 10 % sur les pensions et retraites (CGI art. 158 5 a). Fonctions pures.</summary>
public static class AbattementPensions
{
    /// <summary>a = min(max(arrondi(10 % × P) ; minimum) ; P) : le minimum est limité au montant de la pension.</summary>
    public static ResultatAbattementPension Individuel(string personne, decimal pensions, ParametresRevenuImposable parametres)
    {
        ArgumentNullException.ThrowIfNull(personne);
        ArgumentNullException.ThrowIfNull(parametres);
        var prefixe = personne + " — ";
        var taux = parametres.TauxAbattementPensions;
        var brut = pensions * taux.Valeur;
        var trace = new List<LigneTrace>
        {
            new(string.Create(CultureInfo.InvariantCulture, $"{prefixe}Abattement de {taux.Valeur * 100:0.##} % sur les pensions"),
                pensions, taux.Valeur, brut, taux.Source.Reference),
        };
        var arrondi = RevenuImposable.Arrondir(brut, parametres);
        trace.Add(arrondi.Ligne with { Libelle = prefixe + arrondi.Ligne.Libelle });
        var abattement = arrondi.Montant;
        var minimum = parametres.MinimumAbattementPensions;
        if (abattement < minimum.Valeur)
        {
            abattement = Math.Min(minimum.Valeur, pensions);
            trace.Add(new LigneTrace(
                prefixe + "Minimum de l'abattement, limité au montant de la pension", minimum.Valeur, 0m, abattement, minimum.Source.Reference));
        }

        return new ResultatAbattementPension(personne, pensions, abattement, trace);
    }

    /// <summary>Plafond de l'abattement pour l'ensemble du foyer : min(Σ abattements individuels ; plafond).</summary>
    public static ResultatAbattementPensionsFoyer Foyer(IReadOnlyList<ResultatAbattementPension> individuels, ParametresRevenuImposable parametres)
    {
        ArgumentNullException.ThrowIfNull(individuels);
        ArgumentNullException.ThrowIfNull(parametres);
        var brutes = individuels.Sum(i => i.Pensions);
        var somme = individuels.Sum(i => i.Abattement);
        var plafond = parametres.PlafondAbattementPensions;
        var abattement = Math.Min(somme, plafond.Valeur);
        var nettes = brutes - abattement;
        var reference = parametres.TauxAbattementPensions.Source.Reference;
        var trace = new List<LigneTrace>
        {
            new("Foyer — Pensions brutes de tous les membres", brutes, 0m, brutes, reference),
            new("Foyer — Somme des abattements individuels", brutes, 0m, somme, reference),
            new("Foyer — Plafond de l'abattement pour le foyer", plafond.Valeur, 0m, abattement, plafond.Source.Reference),
            new("Foyer — Pensions nettes (pensions − abattement du foyer)", brutes, 0m, nettes, reference),
        };
        return new ResultatAbattementPensionsFoyer(brutes, somme, abattement, nettes, trace);
    }
}
