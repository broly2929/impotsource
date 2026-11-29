using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

/// <summary>Grille de taux par défaut (CGI art. 204 H III, LF 2026 art. 4) : bornes du texte de loi et choix de la grille selon le mois.</summary>
public class TauxNeutrePasTests
{
    private static ParametresPas Pas => PasOutils.Params.Pas!;

    [Theory]
    [InlineData(0, 0.0)]
    [InlineData(1_634, 0.0)]
    [InlineData(1_634.99, 0.0)]
    [InlineData(1_635, 0.5)]
    [InlineData(1_697, 0.5)]
    [InlineData(1_698, 1.3)]
    [InlineData(2_314, 4.1)]
    [InlineData(2_315, 5.3)]
    [InlineData(2_500, 5.3)]
    [InlineData(55_557, 38.0)]
    [InlineData(55_558, 43.0)]
    [InlineData(1_000_000, 43.0)]
    public void Metropole_grille_LF_2026_en_juin_2026(decimal baseMensuelle, decimal taux)
    {
        var r = TauxPas.TauxNeutre(baseMensuelle, ZoneGrille.Metropole, 2026, 6, Pas);
        Assert.Equal(taux, r.Taux);
        Assert.Equal(new DateOnly(2026, 5, 1), r.GrilleApplicableDepuis);
        Assert.Equal(ZoneGrille.Metropole, r.Zone);
        Assert.Equal(baseMensuelle, r.BaseMensuelle);
    }

    [Theory]
    [InlineData(ZoneGrille.GuadeloupeMartiniqueReunion, 1_874, 0.0)]
    [InlineData(ZoneGrille.GuadeloupeMartiniqueReunion, 1_875, 0.5)]
    [InlineData(ZoneGrille.GuadeloupeMartiniqueReunion, 60_892, 38.0)]
    [InlineData(ZoneGrille.GuadeloupeMartiniqueReunion, 60_893, 43.0)]
    [InlineData(ZoneGrille.GuyaneMayotte, 2_007, 0.0)]
    [InlineData(ZoneGrille.GuyaneMayotte, 2_008, 0.5)]
    [InlineData(ZoneGrille.GuyaneMayotte, 64_340, 38.0)]
    [InlineData(ZoneGrille.GuyaneMayotte, 64_341, 43.0)]
    public void Une_ligne_par_zone_LF_2026(ZoneGrille zone, decimal baseMensuelle, decimal taux)
        => Assert.Equal(taux, TauxPas.TauxNeutre(baseMensuelle, zone, 2026, 7, Pas).Taux);

    [Fact]
    public void Base_de_1630_en_mars_2026_grille_2025_et_en_juin_2026_grille_LF_2026()
    {
        var mars = TauxPas.TauxNeutre(1_630m, ZoneGrille.Metropole, 2026, 3, Pas);
        Assert.Equal(0.5m, mars.Taux);
        Assert.Equal(new DateOnly(2026, 1, 1), mars.GrilleApplicableDepuis);
        var juin = TauxPas.TauxNeutre(1_630m, ZoneGrille.Metropole, 2026, 6, Pas);
        Assert.Equal(0.0m, juin.Taux);
        Assert.Equal(new DateOnly(2026, 5, 1), juin.GrilleApplicableDepuis);
    }

    [Theory]
    [InlineData(4, 2026, 1_620, 0.5, 1)]
    [InlineData(4, 2026, 1_619, 0.0, 1)]
    [InlineData(1, 2026, 55_062, 43.0, 1)]
    [InlineData(5, 2026, 55_062, 38.0, 5)]
    public void Bascule_de_grille_au_1er_mai_2026(int mois, int annee, decimal baseMensuelle, decimal taux, int moisGrille)
    {
        var r = TauxPas.TauxNeutre(baseMensuelle, ZoneGrille.Metropole, annee, mois, Pas);
        Assert.Equal(taux, r.Taux);
        Assert.Equal(moisGrille, r.GrilleApplicableDepuis.Month);
    }

    [Fact]
    public void Mois_avant_la_premiere_grille_ou_arguments_invalides_rejetes()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => TauxPas.TauxNeutre(2_000m, ZoneGrille.Metropole, 2025, 12, Pas));
        Assert.Throws<ArgumentOutOfRangeException>(() => TauxPas.TauxNeutre(2_000m, ZoneGrille.Metropole, 2026, 0, Pas));
        Assert.Throws<ArgumentOutOfRangeException>(() => TauxPas.TauxNeutre(2_000m, ZoneGrille.Metropole, 2026, 13, Pas));
        Assert.Throws<ArgumentOutOfRangeException>(() => TauxPas.TauxNeutre(-1m, ZoneGrille.Metropole, 2026, 6, Pas));
        Assert.Throws<ArgumentNullException>(() => TauxPas.TauxNeutre(1_000m, ZoneGrille.Metropole, 2026, 6, null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => TauxPas.TauxNeutre(1_000m, (ZoneGrille)9, 2026, 6, Pas));
    }

    [Fact]
    public void Trace_avec_code_et_reference()
    {
        var r = TauxPas.TauxNeutre(2_500m, ZoneGrille.Metropole, 2026, 6, Pas);
        var ligne = Assert.Single(r.Trace, l => l.Code == CodesTrace.PasTauxNeutre);
        Assert.Equal(5.3m, ligne.Montant);
        Assert.Equal(2_500m, ligne.Base);
        Assert.Contains("204 H III", ligne.Reference, StringComparison.Ordinal);
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
    }

    [Theory]
    [InlineData("th-TH")]
    [InlineData("ar-SA")]
    public void Message_d_erreur_independant_de_la_culture_courante(string culture)
    {
        var avant = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo(culture);
            var ex = Assert.Throws<ArgumentOutOfRangeException>(() => TauxPas.TauxNeutre(2_000m, ZoneGrille.Metropole, 2025, 12, Pas));
            Assert.Contains("2025-12-01", ex.Message, StringComparison.Ordinal);
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = avant;
        }
    }

    [Theory]
    [InlineData("fr-FR", 2026, 6, "2026-05-01")]
    [InlineData("en-US", 2026, 6, "2026-05-01")]
    [InlineData("th-TH", 2026, 6, "2026-05-01")]
    [InlineData("fr-FR", 2026, 2, "2026-01-01")]
    [InlineData("en-US", 2026, 2, "2026-01-01")]
    [InlineData("th-TH", 2026, 2, "2026-01-01")]
    public void Date_de_la_grille_dans_la_trace_independante_de_la_culture(string culture, int annee, int mois, string attendu)
    {
        var avant = System.Globalization.CultureInfo.CurrentCulture;
        var avantUi = System.Globalization.CultureInfo.CurrentUICulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo(culture);
            System.Globalization.CultureInfo.CurrentUICulture = new System.Globalization.CultureInfo(culture);
            var r = TauxPas.TauxNeutre(2_500m, ZoneGrille.Metropole, annee, mois, Pas);
            var ligne = Assert.Single(r.Trace, l => l.Code == CodesTrace.PasTauxNeutre);
            Assert.Contains(attendu, ligne.Libelle, StringComparison.Ordinal);
            Assert.DoesNotContain("2569", ligne.Libelle, StringComparison.Ordinal);
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = avant;
            System.Globalization.CultureInfo.CurrentUICulture = avantUi;
        }
    }
}
