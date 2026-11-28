using System;
using System.Collections.Generic;

namespace ImpotSource.Core;

/// <summary>Contrôles et arrondi communs aux montants saisis et calculés du revenu imposable.</summary>
internal static class Montants
{
    /// <summary>Un montant saisi (case de la déclaration) est un nombre entier d'euros, positif ou nul.</summary>
    internal static decimal Entier(decimal valeur, string nom)
    {
        if (valeur < 0m)
        {
            throw new ArgumentOutOfRangeException(nom, valeur, "Le montant ne peut pas être négatif.");
        }

        if (valeur != decimal.Truncate(valeur))
        {
            throw new ArgumentException("Le montant saisi doit être un nombre entier d'euros.", nom);
        }

        return valeur;
    }

    /// <summary>Euro le plus proche, la fraction égale à 0,50 comptée pour 1 (CGI art. 193).</summary>
    internal static decimal Euro(decimal valeur) => Math.Round(valeur, 0, MidpointRounding.AwayFromZero);

    /// <summary>Référence d'une ligne d'arrondi à l'euro (art. 1657 1, inférence) confirmée par un ou plusieurs cas du simulateur officiel.</summary>
    internal static string ReferenceArrondi(string cas)
        => "arrondi à l'euro le plus proche (CGI art. 1657 1, inférence) ; confirmé au simulateur officiel, D18 (" + cas + ")";

    internal static IEnumerable<LigneTrace> Prefixer(IEnumerable<LigneTrace> lignes, string prefixe)
    {
        foreach (var ligne in lignes)
        {
            yield return ligne.Libelle.StartsWith(prefixe, StringComparison.Ordinal) ? ligne : ligne with { Libelle = prefixe + ligne.Libelle };
        }
    }
}
