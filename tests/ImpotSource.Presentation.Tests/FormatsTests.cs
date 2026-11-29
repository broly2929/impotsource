using System.Globalization;
using ImpotSource.Presentation;

namespace ImpotSource.Presentation.Tests;

/// <summary>Formats fr-FR de D27, indépendants de la culture de la machine : mêmes chaînes sous fr-FR, en-US et th-TH.</summary>
public class FormatsTests
{
    private const string FineInsecable = "\u202F";
    private const string Insecable = "\u00A0";
    private const string Moins = "\u2212";

    public static TheoryData<string> Cultures => new() { "fr-FR", "en-US", "th-TH" };

    private static void SousCulture(string nom, Action action)
    {
        var courante = CultureInfo.CurrentCulture;
        var interface_ = CultureInfo.CurrentUICulture;
        try
        {
            var culture = new CultureInfo(nom);
            CultureInfo.CurrentCulture = culture;
            CultureInfo.CurrentUICulture = culture;
            action();
        }
        finally
        {
            CultureInfo.CurrentCulture = courante;
            CultureInfo.CurrentUICulture = interface_;
        }
    }

    [Theory]
    [MemberData(nameof(Cultures))]
    public void Euros_entiers_avec_fine_insecable_et_insecable_avant_le_symbole(string culture) => SousCulture(culture, () =>
    {
        Assert.Equal("0" + Insecable + "€", Formats.Euros(0m));
        Assert.Equal("12" + Insecable + "€", Formats.Euros(12m));
        Assert.Equal("1" + FineInsecable + "234" + Insecable + "€", Formats.Euros(1234m));
        Assert.Equal("1" + FineInsecable + "234" + FineInsecable + "567" + Insecable + "€", Formats.Euros(1234567m));
        Assert.Equal("1" + FineInsecable + "234" + Insecable + "€", Formats.Euros(1234.00m));
    });

    [Theory]
    [MemberData(nameof(Cultures))]
    public void Euros_avec_decimales_seulement_si_non_entier(string culture) => SousCulture(culture, () =>
    {
        Assert.Equal("1" + FineInsecable + "234,56" + Insecable + "€", Formats.Euros(1234.56m));
        Assert.Equal("0,50" + Insecable + "€", Formats.Euros(0.5m));
        Assert.Equal("12,05" + Insecable + "€", Formats.Euros(12.05m));
    });

    [Theory]
    [MemberData(nameof(Cultures))]
    public void Euros_negatifs_avec_le_signe_moins_unicode(string culture) => SousCulture(culture, () =>
    {
        Assert.Equal(Moins + "1" + FineInsecable + "234" + Insecable + "€", Formats.Euros(-1234m));
        Assert.Equal(Moins + "0,50" + Insecable + "€", Formats.Euros(-0.5m));
        Assert.DoesNotContain("-", Formats.Euros(-5m), StringComparison.Ordinal);
    });

    [Theory]
    [MemberData(nameof(Cultures))]
    public void Ecart_signe(string culture) => SousCulture(culture, () =>
    {
        Assert.Equal("+120" + Insecable + "€", Formats.EcartEuros(120m));
        Assert.Equal(Moins + "120" + Insecable + "€", Formats.EcartEuros(-120m));
        Assert.Equal("0" + Insecable + "€", Formats.EcartEuros(0m));
        Assert.Equal("+1" + FineInsecable + "200,50" + Insecable + "€", Formats.EcartEuros(1200.5m));
    });

    [Theory]
    [MemberData(nameof(Cultures))]
    public void Ecart_par_euro_jusqu_a_quatre_decimales(string culture) => SousCulture(culture, () =>
    {
        Assert.Equal(Moins + "0,2245" + Insecable + "€", Formats.EcartParEuro(-0.2245m));
        Assert.Equal("+0,3" + Insecable + "€", Formats.EcartParEuro(0.3m));
        Assert.Equal("0" + Insecable + "€", Formats.EcartParEuro(0m));
    });

    [Theory]
    [MemberData(nameof(Cultures))]
    public void Pourcentage_avec_insecable(string culture) => SousCulture(culture, () =>
    {
        Assert.Equal("7,2" + Insecable + "%", Formats.Pourcentage(7.2m));
        Assert.Equal("0" + Insecable + "%", Formats.Pourcentage(0m));
        Assert.Equal("11" + Insecable + "%", Formats.Pourcentage(11m));
        Assert.Equal("12,8" + Insecable + "%", Formats.Pourcentage(12.8m));
    });

    [Theory]
    [MemberData(nameof(Cultures))]
    public void Parts_avec_virgule(string culture) => SousCulture(culture, () =>
    {
        Assert.Equal("2,5", Formats.Parts(2.5m));
        Assert.Equal("1", Formats.Parts(1m));
        Assert.Equal("3,25", Formats.Parts(3.25m));
    });

    [Theory]
    [MemberData(nameof(Cultures))]
    public void Euros_arrondis_explicitement_au_centime_puis_entier_ou_non_apres_arrondi(string culture) => SousCulture(culture, () =>
    {
        Assert.Equal("1" + FineInsecable + "234,57" + Insecable + "\u20AC", Formats.Euros(1234.565m));
        Assert.Equal(Moins + "1" + FineInsecable + "234,57" + Insecable + "\u20AC", Formats.Euros(-1234.565m));
        Assert.Equal("12" + Insecable + "\u20AC", Formats.Euros(12.004m));
        Assert.Equal("12" + Insecable + "\u20AC", Formats.Euros(12.001m));
        Assert.Equal("0" + Insecable + "\u20AC", Formats.Euros(-0.004m));
        Assert.Equal("0" + Insecable + "\u20AC", Formats.EcartEuros(-0.004m));
        Assert.Equal("0" + Insecable + "\u20AC", Formats.EcartEuros(0.004m));
    });

    [Theory]
    [MemberData(nameof(Cultures))]
    public void Ecart_par_euro_arrondi_au_demi_superieur_a_quatre_decimales(string culture) => SousCulture(culture, () =>
    {
        Assert.Equal("+0,1235" + Insecable + "\u20AC", Formats.EcartParEuro(0.12345m));
        Assert.Equal(Moins + "0,1235" + Insecable + "\u20AC", Formats.EcartParEuro(-0.12345m));
        Assert.Equal("0" + Insecable + "\u20AC", Formats.EcartParEuro(-0.00004m));
    });

    [Theory]
    [MemberData(nameof(Cultures))]
    public void Pourcentage_et_parts_arrondis_au_demi_superieur(string culture) => SousCulture(culture, () =>
    {
        Assert.Equal("7,13" + Insecable + "%", Formats.Pourcentage(7.125m));
        Assert.Equal("8" + Insecable + "%", Formats.Pourcentage(7.999m));
        Assert.Equal("0" + Insecable + "%", Formats.Pourcentage(-0.004m));
        Assert.Equal("2,13", Formats.Parts(2.125m));
    });

    [Fact]
    public void Aucun_format_n_utilise_la_culture_de_la_machine()
    {
        // Thaï : chiffres et calendrier différents ; arabe : chiffres indo-arabes : le résultat reste en chiffres 0-9.
        SousCulture("th-TH", () => Assert.Equal("1" + FineInsecable + "234" + Insecable + "€", Formats.Euros(1234m)));
    }
}
