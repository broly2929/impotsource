using System;
using System.Collections.Generic;
using System.Globalization;

namespace ImpotSource.Core;

/// <summary>Barème progressif de l'impôt sur le revenu (CGI art. 197 I-1). Fonction pure.</summary>
public static class Bareme
{
    /// <summary>
    /// Arrondit une cotisation d'impôt à l'euro le plus proche, 0,50 compté pour 1 (CGI art. 1657, 1), avec sa ligne de trace.
    /// Réutilisable en J2 : à appeler sur l'impôt brut APRÈS multiplication par le nombre de parts.
    /// </summary>
    public static ResultatArrondi ArrondirImpot(decimal impot, ParametreArrondi arrondi)
    {
        ArgumentNullException.ThrowIfNull(arrondi);
        var montant = Math.Round(impot, 0, MidpointRounding.AwayFromZero);
        var ligne = new LigneTrace(
            "Arrondi à l'euro le plus proche (0,50 compté pour 1)", impot, 0m, montant, arrondi.Source.Reference);
        return new ResultatArrondi(montant, ligne);
    }

    /// <summary>
    /// Calcule l'impôt pour un revenu imposable PAR PART. Pour un foyer de N parts, utiliser <see cref="CalculerPourParts"/> (calcul exact, sans division).
    /// </summary>
    /// <remarks>
    /// L'impôt par part n'est pas arrondi. Seule la cotisation (impôt brut) l'est, selon CGI art. 1657, 1.
    /// Pour plusieurs parts, l'arrondi s'applique à l'impôt du foyer (voir <see cref="QuotientFamilial"/>) ; <see cref="ResultatBareme.ImpotArrondiFoyerUnePart"/>
    /// n'est valable que pour un foyer d'une seule part.
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">Revenu négatif.</exception>
    public static ResultatBareme Calculer(decimal revenuParPart, ParametresBareme parametres)
    {
        ArgumentNullException.ThrowIfNull(parametres);
        if (revenuParPart < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(revenuParPart), "Le revenu par part ne peut pas être négatif.");
        }

        var trace = new List<LigneTrace>();
        var total = 0m;
        var tranches = parametres.Tranches;
        for (var i = 0; i < tranches.Count; i++)
        {
            var t = tranches[i];
            if (revenuParPart <= t.SeuilBas)
            {
                break;
            }

            var haut = i + 1 < tranches.Count ? Math.Min(revenuParPart, tranches[i + 1].SeuilBas) : revenuParPart;
            var baseTranche = haut - t.SeuilBas;
            var montant = baseTranche * t.Taux;
            total += montant;
            trace.Add(new LigneTrace(
                string.Create(CultureInfo.InvariantCulture, $"Tranche à partir de {t.SeuilBas:0.##} € au taux de {t.Taux * 100:0.##} %"),
                baseTranche, t.Taux, montant, t.Source.Reference));
        }

        var arrondi = ArrondirImpot(total, parametres.Arrondi);
        trace.Add(arrondi.Ligne);
        return new ResultatBareme(total, arrondi.Montant, trace);
    }

    /// <summary>
    /// Impôt d'un foyer de <paramref name="nombreParts"/> parts, exact et non arrondi : somme des taux × bases, où les seuils
    /// du barème sont multipliés par le nombre de parts (équivaut à N × barème(R / N) sans division, donc sans erreur de
    /// représentation). Le nombre de parts a au plus deux décimales : le calcul est exact en decimal.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">Revenu négatif ou nombre de parts non strictement positif.</exception>
    public static ResultatBaremeFoyer CalculerPourParts(decimal revenuImposable, decimal nombreParts, ParametresBareme parametres)
    {
        ArgumentNullException.ThrowIfNull(parametres);
        if (revenuImposable < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(revenuImposable), "Le revenu imposable ne peut pas être négatif.");
        }

        if (nombreParts <= 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(nombreParts), "Le nombre de parts doit être strictement positif.");
        }

        var trace = new List<LigneTrace>();
        var total = 0m;
        var tranches = parametres.Tranches;
        for (var i = 0; i < tranches.Count; i++)
        {
            var t = tranches[i];
            var bas = t.SeuilBas * nombreParts;
            if (revenuImposable <= bas)
            {
                break;
            }

            var haut = i + 1 < tranches.Count ? Math.Min(revenuImposable, tranches[i + 1].SeuilBas * nombreParts) : revenuImposable;
            var baseTranche = haut - bas;
            var montant = baseTranche * t.Taux;
            total += montant;
            trace.Add(new LigneTrace(
                string.Create(CultureInfo.InvariantCulture, $"Tranche à partir de {bas:0.##} € ({t.SeuilBas:0.##} € × {nombreParts:0.##} parts) au taux de {t.Taux * 100:0.##} %"),
                baseTranche, t.Taux, montant, t.Source.Reference));
        }

        return new ResultatBaremeFoyer(total, trace);
    }
}
