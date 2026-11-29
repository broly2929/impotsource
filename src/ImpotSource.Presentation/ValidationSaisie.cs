using System;
using System.Globalization;
using System.Linq;

namespace ImpotSource.Presentation;

/// <summary>Résultat de la validation d'un texte : valeur numérique (null si vide ou refusé) et message d'erreur (null si accepté).</summary>
/// <param name="Valeur">Valeur lue ; pour une case à cocher 1 (oui) ou 0 (non) ; null si le texte est vide (case absente) ou refusé.</param>
/// <param name="Erreur">Motif du refus, en français ; null si le texte est accepté ou vide.</param>
public readonly record struct ResultatValidation(decimal? Valeur, string? Erreur);

/// <summary>
/// Validation d'un texte saisi (D27). Un texte vide est une case ABSENTE (null), distincte d'un zéro saisi : le moteur traite différemment, par exemple, 1AK vide
/// (forfait de 10 %) et 1AK = 0 (frais réels nuls). Tout espace (normal, U+00A0, U+202F) est un séparateur de milliers admis. Montants en euros entiers positifs ou nuls.
/// </summary>
public static class ValidationSaisie
{
    /// <summary>Montant maximal admis en saisie (garde-fou d'ergonomie, sans portée fiscale).</summary>
    public const decimal MontantMaximal = 999_999_999m;

    /// <summary>Valeur maximale d'un nombre entier saisi (enfants, personnes), garde-fou sans portée fiscale.</summary>
    public const int EntierMaximal = 99;

    /// <summary>Première année de naissance admise (D27).</summary>
    public const int AnneeMinimale = 1900;

    private static readonly char[] Signes = ['-', '+', '\u2212', '–', '—'];

    /// <summary>Supprime tous les espaces (normaux, insécables, fines insécables) : séparateurs de milliers ou marges.</summary>
    public static string Normaliser(string? texte) => texte is null ? string.Empty : string.Concat(texte.Where(c => !char.IsWhiteSpace(c)));

    /// <summary>Valide <paramref name="texte"/> selon <paramref name="type"/> ; <paramref name="anneeRevenus"/> borne les années de naissance.</summary>
    public static ResultatValidation Valider(TypeChamp type, string? texte, int anneeRevenus)
    {
        var t = Normaliser(texte);
        if (t.Length == 0)
        {
            return new ResultatValidation(null, null);
        }

        return type switch
        {
            TypeChamp.Case => ValiderCase(t),
            TypeChamp.Situation => new ResultatValidation(null, null),
            _ => ValiderNombre(type, t, anneeRevenus),
        };
    }

    private static ResultatValidation Refus(string message) => new(null, message);

    private static ResultatValidation ValiderCase(string t) => t.ToUpperInvariant() switch
    {
        "OUI" => new ResultatValidation(1m, null),
        "NON" => new ResultatValidation(0m, null),
        _ => Refus("Case à cocher : saisir « oui » ou « non », ou laisser vide."),
    };

    private static ResultatValidation ValiderNombre(TypeChamp type, string t, int anneeRevenus)
    {
        if (Array.IndexOf(Signes, t[0]) >= 0)
        {
            return Refus("Le signe n'est pas admis : saisir un nombre positif ou nul.");
        }

        var autres = t.Where(c => !char.IsAsciiDigit(c)).ToList();
        if (autres.Count > 0)
        {
            if (autres.All(c => c is ',' or '.'))
            {
                return Refus(type == TypeChamp.Montant
                    ? "Les décimales ne sont pas admises : saisir des euros entiers."
                    : "Les décimales ne sont pas admises : saisir un nombre entier.");
            }

            return Refus("Caractères non admis : saisir des chiffres de 0 à 9 uniquement.");
        }

        var lu = decimal.TryParse(t, NumberStyles.None, CultureInfo.InvariantCulture, out var valeur);
        switch (type)
        {
            case TypeChamp.Montant:
                return !lu || valeur > MontantMaximal
                    ? Refus("La valeur dépasse le maximum admis (" + Formats.Euros(MontantMaximal) + ").")
                    : new ResultatValidation(valeur, null);
            case TypeChamp.Entier:
                return !lu || valeur > EntierMaximal
                    ? Refus("La valeur dépasse le maximum admis (" + EntierMaximal.ToString(CultureInfo.InvariantCulture) + ").")
                    : new ResultatValidation(valeur, null);
            default:
                return !lu || valeur < AnneeMinimale || valeur > anneeRevenus
                    ? Refus("L'année doit être comprise entre " + AnneeMinimale.ToString(CultureInfo.InvariantCulture) + " et " + anneeRevenus.ToString(CultureInfo.InvariantCulture) + ".")
                    : new ResultatValidation(valeur, null);
        }
    }
}
