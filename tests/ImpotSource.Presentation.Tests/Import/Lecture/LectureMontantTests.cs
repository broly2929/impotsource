using ImpotSource.Presentation.Import.Lecture;

namespace ImpotSource.Presentation.Tests.Import.Lecture;

/// <summary>Lecture d'un nombre (J36, cadrage J35 § 3.1 point 6) : chiffres groupés par espaces ou points, virgule décimale, moins, parenthèses comptables, « € » final ; tout le reste est illisible.</summary>
public class LectureMontantTests
{
    [Theory]
    [InlineData("0", "0")]
    [InlineData("42", "42")]
    [InlineData("1234", "1234")]
    [InlineData("1 234", "1234")]
    [InlineData("12 345", "12345")]
    [InlineData("1 234 567", "1234567")]
    [InlineData("1.234", "1234")]
    [InlineData("1.234.567", "1234567")]
    [InlineData("1 234,56", "1234.56")]
    [InlineData("1.234,5", "1234.5")]
    [InlineData("0,05", "0.05")]
    [InlineData("12,50", "12.50")]
    [InlineData("-1 234", "-1234")]
    [InlineData("-12,5", "-12.5")]
    [InlineData("(1 234)", "-1234")]
    [InlineData("(1 234,50)", "-1234.50")]
    [InlineData("(12)", "-12")]
    [InlineData("1 234 €", "1234")]
    [InlineData("1 234,00€", "1234.00")]
    [InlineData("42 000,00 €", "42000.00")]
    [InlineData("(1 234) €", "-1234")]
    [InlineData("1 234", "1234")]
    [InlineData("1 234,50 €", "1234.50")]
    [InlineData("  1 234  ", "1234")]
    [InlineData("-0", "0")]
    public void Un_nombre_valide_est_lu_en_decimal(string texte, string attendu)
    {
        Assert.True(LectureMontant.TryLire(texte, out var valeur), "illisible : " + texte);
        Assert.Equal(decimal.Parse(attendu, System.Globalization.CultureInfo.InvariantCulture), valeur);
    }

    [Fact]
    public void Les_decimales_lues_sont_conservees_exactement()
    {
        Assert.True(LectureMontant.TryLire("1 234,50", out var valeur));
        Assert.Equal("1234.50", valeur.ToString(System.Globalization.CultureInfo.InvariantCulture));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("12a3")]
    [InlineData("1 23")]
    [InlineData("1 2345")]
    [InlineData("12.5")]
    [InlineData("1.23")]
    [InlineData("1 234.567,5")]
    [InlineData("1 234.567")]
    [InlineData("1,2,3")]
    [InlineData("1,")]
    [InlineData(",5")]
    [InlineData("--1")]
    [InlineData("-(1)")]
    [InlineData("(-1)")]
    [InlineData("(1 234")]
    [InlineData("1 234)")]
    [InlineData("+5")]
    [InlineData("€")]
    [InlineData("€ 1 234")]
    [InlineData("1 234 EUR")]
    [InlineData("31/12/2025")]
    [InlineData("1e5")]
    [InlineData("١٢٣")]
    [InlineData("1 234 567 890 123 456 789")]
    public void Un_texte_qui_n_est_pas_un_nombre_est_illisible(string texte)
    {
        Assert.False(LectureMontant.TryLire(texte, out _), "lu à tort : " + texte);
    }

    [Fact]
    public void Un_texte_nul_est_refuse()
    {
        Assert.Throws<ArgumentNullException>(() => LectureMontant.TryLire(null!, out _));
    }

    [Fact]
    public void La_lecture_ne_depend_pas_de_la_culture_courante()
    {
        var courante = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
            Assert.True(LectureMontant.TryLire("1 234,56", out var valeur));
            Assert.Equal(1234.56m, valeur);
            Assert.False(LectureMontant.TryLire("1,234.56", out _));
        }
        finally
        {
            System.Globalization.CultureInfo.CurrentCulture = courante;
        }
    }
}
