namespace ImpotSource.Presentation.Tests;

/// <summary>Taille d'ouverture de la fenêtre principale (J43) : 90 % de la zone de travail, au moins 1000 x 600, jamais plus que la zone ; minimums ramenés à la zone si elle est plus petite.</summary>
public class TailleOuvertureTests
{
    [Theory]
    [InlineData(1920, 1040, 1728, 936, 1000, 600)]
    [InlineData(1280, 680, 1152, 612, 1000, 600)]
    [InlineData(1100, 640, 1000, 600, 1000, 600)]
    [InlineData(1000, 600, 1000, 600, 1000, 600)]
    [InlineData(900, 560, 900, 560, 900, 560)]
    public void Les_cinq_cas_de_l_ergonome(double largeurZone, double hauteurZone, double largeur, double hauteur, double largeurMin, double hauteurMin)
    {
        var t = TailleOuverture.Calculer(largeurZone, hauteurZone);
        Assert.Equal(largeur, t.Largeur);
        Assert.Equal(hauteur, t.Hauteur);
        Assert.Equal(largeurMin, t.LargeurMinimale);
        Assert.Equal(hauteurMin, t.HauteurMinimale);
    }

    [Theory]
    [InlineData(3840, 2120)]
    [InlineData(1366, 728)]
    [InlineData(800, 500)]
    public void La_fenetre_ne_depasse_jamais_la_zone_et_respecte_ses_minimums(double largeurZone, double hauteurZone)
    {
        var t = TailleOuverture.Calculer(largeurZone, hauteurZone);
        Assert.True(t.Largeur <= largeurZone && t.Hauteur <= hauteurZone);
        Assert.True(t.Largeur >= t.LargeurMinimale && t.Hauteur >= t.HauteurMinimale);
        Assert.True(t.LargeurMinimale <= largeurZone && t.HauteurMinimale <= hauteurZone);
    }
}
