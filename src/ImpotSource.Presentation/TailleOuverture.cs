using System;

namespace ImpotSource.Presentation;

/// <summary>Taille d'ouverture de la fenêtre principale et minimums effectifs, en unités indépendantes de l'appareil.</summary>
public readonly record struct TailleOuverture(double Largeur, double Hauteur, double LargeurMinimale, double HauteurMinimale)
{
    /// <summary>Part de la zone de travail occupée à l'ouverture (J43) : la fenêtre ne s'ouvre pas agrandie.</summary>
    private const double Part = 0.9;

    /// <summary>Minimums de la fenêtre principale (identiques à ceux du XAML).</summary>
    private const double LargeurPlancher = 1000;
    private const double HauteurPlancher = 600;

    /// <summary>
    /// Taille d'ouverture pour une zone de travail donnée (J43, charte C1b) : 90 % de la zone, arrondi à l'entier (moitié vers le haut), au moins 1000 x 600, jamais plus que la zone ;
    /// si la zone est plus petite que les minimums, les minimums sont ramenés à la zone. Fonction pure, sans lecture de l'écran.
    /// </summary>
    public static TailleOuverture Calculer(double largeurZone, double hauteurZone)
    {
        var largeurMin = Math.Min(LargeurPlancher, largeurZone);
        var hauteurMin = Math.Min(HauteurPlancher, hauteurZone);
        return new TailleOuverture(Borner(largeurZone, largeurMin), Borner(hauteurZone, hauteurMin), largeurMin, hauteurMin);
    }

    private static double Borner(double zone, double minimum) =>
        Math.Min(zone, Math.Max(minimum, Math.Round(zone * Part, 0, MidpointRounding.AwayFromZero)));
}
