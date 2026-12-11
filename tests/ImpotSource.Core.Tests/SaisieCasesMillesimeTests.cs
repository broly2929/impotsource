using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Saisie en cases selon le millésime (J52, passe 2b) : <see cref="SaisieCases.Construire(JsonElement, int)"/> transpose les cases de location meublée de la 2042 C PRO
/// des revenus 2024 (5ND, 5NW… : cas général à 50 %) et dérive des années de naissance (157 bis, majoration du salarié à domicile, rattachement) de l'année des revenus.
/// <see cref="SaisieCases.Construire(JsonElement)"/> reste celle des revenus 2025, strictement inchangée.
/// </summary>
public class SaisieCasesMillesimeTests
{
    private static JsonElement Saisie(string json) => JsonDocument.Parse(json).RootElement.Clone();

    [Fact]
    public void Millesime_2025_par_defaut_identique_a_la_construction_sans_millesime()
    {
        var s = Saisie("""{"Situation":"M","0DA":1960,"0DB":1961,"1AJ":30000,"1BJ":20000,"5NI":10000,"5NH":2000,"7DB":3000,"0DJ":1}""");
        var a = SaisieCases.Construire(s);
        var b = SaisieCases.Construire(s, 2025);
        Assert.Equal(a.Declarant1, b.Declarant1);
        Assert.Equal(a.Declarant2, b.Declarant2);
        Assert.Equal(a.LocationMeublee, b.LocationMeublee);
        Assert.Equal(a.ReductionsCredits, b.ReductionsCredits);
        Assert.Equal(a.EnfantsRattaches.Single().AnneeNaissance, b.EnfantsRattaches.Single().AnneeNaissance);
        Assert.Equal(2004, b.EnfantsRattaches.Single().AnneeNaissance);
        Assert.True(b.Declarant1.PlusDe65Ans);
        Assert.False(b.Declarant2!.PlusDe65Ans);
    }

    [Fact]
    public void Millesime_2024_ne_de_1959_ou_avant_a_plus_de_65_ans_ne_en_1960_non()
    {
        var f = SaisieCases.Construire(Saisie("""{"Situation":"M","0DA":1959,"0DB":1960,"1AJ":30000,"1BJ":20000}"""), 2024);
        Assert.True(f.Declarant1.PlusDe65Ans);
        Assert.False(f.Declarant2!.PlusDe65Ans);
    }

    [Fact]
    public void Millesime_2024_enfant_rattache_ne_en_2003_la_plus_ancienne_des_celibataires_sans_etudes()
    {
        var f = SaisieCases.Construire(Saisie("""{"Situation":"M","0DA":1975,"0DB":1977,"1AJ":40000,"1BJ":30000,"0DJ":1}"""), 2024);
        Assert.Equal(2003, f.EnfantsRattaches.Single().AnneeNaissance);
    }

    [Fact]
    public void Millesime_2024_5ND_est_le_cas_general_a_50_pour_cent_et_5NW_son_equivalent_soumis_aux_cotisations()
    {
        var f = SaisieCases.Construire(Saisie("""{"Situation":"M","0DA":1980,"0DB":1982,"1AJ":30000,"1BJ":20000,"5ND":10000,"5NW":2000,"5NG":3000,"5NJ":400,"5PD":500,"5OW":600}"""), 2024);
        var n = f.LocationMeublee!.Declarant1;
        Assert.Equal(10_000m, n.RecettesAutres);
        Assert.Equal(2_000m, n.RecettesAutresCotisations);
        Assert.Equal(3_000m, n.RecettesTourismeClasse);
        Assert.Equal(400m, n.RecettesTourismeClasseCotisations);
        Assert.Equal(0m, n.RecettesTourismeNonClasse);
        Assert.Equal(500m, f.LocationMeublee.PersonnesACharge.RecettesAutres);
        Assert.Equal(600m, f.LocationMeublee.Declarant2.RecettesAutresCotisations);
    }

    [Theory]
    [InlineData("5NH")]
    [InlineData("5NI")]
    [InlineData("5NK")]
    [InlineData("5NL")]
    [InlineData("5OH")]
    [InlineData("5PI")]
    public void Millesime_2024_les_cases_de_la_2042_C_PRO_des_revenus_2025_sont_refusees(string cle)
        => Assert.Throws<InvalidOperationException>(() => SaisieCases.Construire(Saisie($$"""{"Situation":"C","0DA":1980,"1AJ":30000,"{{cle}}":1000}"""), 2024));

    [Theory]
    [InlineData("5ND")]
    [InlineData("5NW")]
    [InlineData("5OD")]
    [InlineData("5PW")]
    public void Millesime_2025_les_cases_des_revenus_2024_restent_refusees(string cle)
        => Assert.Throws<InvalidOperationException>(() => SaisieCases.Construire(Saisie($$"""{"Situation":"C","0DA":1980,"1AJ":30000,"{{cle}}":1000}"""), 2025));

    [Fact]
    public void Millesime_2024_la_case_7UQ_est_refusee_par_le_moteur_en_2024()
    {
        var f = SaisieCases.Construire(Saisie("""{"Situation":"C","0DA":1980,"1AJ":30000,"7UQ":200}"""), 2024);
        Assert.Throws<ArgumentException>(() => ImpotFoyer.Calculer(f, FabriqueParametres.Foyer(2024)));
    }

    [Fact]
    public void Millesime_inconnu_est_refuse()
        => Assert.Throws<ArgumentOutOfRangeException>(() => SaisieCases.Construire(Saisie("""{"Situation":"C","0DA":1980}"""), 2023));
}
