using System;
using System.Globalization;

namespace ImpotSource.Presentation;

/// <summary>
/// Mise en forme fr-FR des montants, écarts, pourcentages et parts (D27). Le <see cref="NumberFormatInfo"/> est construit explicitement : jamais
/// <c>CultureInfo("fr-FR")</c> (indisponible en mode <c>InvariantGlobalization</c>, différente entre NLS et ICU) ni la culture courante. Les chaînes sont donc
/// identiques sur toute machine. Seule la présentation arrondit, explicitement (<c>Math.Round</c> avec <c>MidpointRounding.AwayFromZero</c>, demi supérieur d'affichage) : 2 décimales pour les euros,
/// pourcentages et parts, 4 pour l'écart par euro ; « entier ou non » et le signe sont décidés après l'arrondi. Aucun montant fiscal n'est arrondi ici : les valeurs
/// du moteur restent intactes dans les lignes.
/// </summary>
public static class Formats
{
    /// <summary>Espace fine insécable : séparateur de milliers.</summary>
    public const char SeparateurMilliers = '\u202F';

    /// <summary>Espace insécable : avant « € » et « % ».</summary>
    public const char EspaceInsecable = '\u00A0';

    /// <summary>Signe moins typographique.</summary>
    public const char SigneMoins = '\u2212';

    private static readonly NumberFormatInfo Format = new()
    {
        NumberDecimalSeparator = ",",
        NumberGroupSeparator = SeparateurMilliers.ToString(),
        NumberGroupSizes = [3],
        NegativeSign = SigneMoins.ToString(),
        PositiveSign = "+",
        NumberNegativePattern = 1,
    };

    /// <summary>Arrondi d'affichage explicite, demi supérieur (loin de zéro) ; un résultat nul est normalisé en 0 (jamais de « -0 »).</summary>
    private static decimal Arrondi(decimal valeur, int decimales)
    {
        var arrondi = Math.Round(valeur, decimales, MidpointRounding.AwayFromZero);
        return arrondi == 0m ? 0m : arrondi;
    }

    private static string Nombre(decimal valeur, int decimales, string format) => Arrondi(valeur, decimales).ToString(format, Format);

    /// <summary>Montant arrondi à <paramref name="decimales"/> ; « entier ou non » est décidé après l'arrondi (12,004 devient « 12 € »).</summary>
    private static string Euros(decimal valeur, int decimales, string formatDecimales)
    {
        var arrondi = Arrondi(valeur, decimales);
        return Nombre(arrondi, decimales, arrondi == decimal.Truncate(arrondi) ? "#,##0" : formatDecimales) + EspaceInsecable + "€";
    }

    /// <summary>« 1 234 € » ; décimales (deux) seulement si le montant n'est pas entier : « 1 234,56 € » ; négatif avec le signe moins U+2212.</summary>
    public static string Euros(decimal valeur) => Euros(valeur, 2, "#,##0.00");

    /// <summary>Écart signé : « +120 € », « -120 € », « 0 € ».</summary>
    public static string EcartEuros(decimal valeur) => Arrondi(valeur, 2) > 0m ? "+" + Euros(valeur) : Euros(valeur);

    /// <summary>Écart par euro supplémentaire, signé, jusqu'à quatre décimales (précision de l'optimiseur) : « -0,2245 € ».</summary>
    public static string EcartParEuro(decimal valeur) => Arrondi(valeur, 4) > 0m ? "+" + Euros(valeur, 4, "#,##0.####") : Euros(valeur, 4, "#,##0.####");

    /// <summary>Pourcentage (valeur déjà en pourcentage) : « 7,2 % » avec espace insécable.</summary>
    public static string Pourcentage(decimal valeur) => Nombre(valeur, 2, "#,##0.##") + EspaceInsecable + "%";

    /// <summary>Nombre de parts : « 2,5 ».</summary>
    public static string Parts(decimal valeur) => Nombre(valeur, 2, "0.##");
}
