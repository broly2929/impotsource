using System.Text.Json.Nodes;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Regles.Tests;

/// <summary>Chargeur strict de reductions-credits.json (J6).</summary>
public class ChargementReductionsCreditsInvalideTests
{
    private const string Mill = "revenus 2025 / imposition 2026";

    private static readonly (string Cle, string Valeur)[] Cles_ =
    {
            ("donsTauxDroitCommun", "0.66"),
            ("donsLimiteRevenuImposable", "0.20"),
            ("donsTauxAidePersonnesDifficulte", "0.75"),
            ("donsPlafondAidePersonnes7UD", "1000"),
            ("donsPlafondAidePersonnes7UQ", "2000"),
            ("donsDureeReportAnnees", "5"),
            ("salarieDomicileTaux", "0.50"),
            ("salarieDomicilePlafondBase", "12000"),
            ("salarieDomicileMajorationParPersonne", "1500"),
            ("salarieDomicileMajorationResidenceAlternee", "750"),
            ("salarieDomicilePlafondMajoreMaximal", "15000"),
            ("salarieDomicilePlafondPremiereAnnee", "15000"),
            ("salarieDomicilePlafondMajoreMaximalPremiereAnnee", "18000"),
            ("salarieDomicilePlafondInvalidite", "20000"),
            ("salarieDomicileAgeMajoration", "65"),
            ("gardeTaux", "0.50"),
            ("gardePlafondEnfant", "3500"),
            ("gardePlafondEnfantResidenceAlternee", "1750"),
            ("scolariteCollege", "61"),
            ("scolariteLycee", "153"),
            ("scolariteSuperieur", "183"),
            ("scolariteCoefficientResidenceAlternee", "0.5"),
            ("syndicatsTaux", "0.66"),
            ("syndicatsLimiteSalairesPensions", "0.01"),
            ("plafonnementGlobal", "10000"),
            ("seuilMiseEnRecouvrement", "61"),
    };

    public static IEnumerable<object[]> Cles() => Cles_.Select(c => new object[] { c.Cle });

    private static JsonObject Valide()
    {
        var o = new JsonObject();
        foreach (var (cle, valeur) in Cles_)
        {
            o[cle] = JsonNode.Parse($$"""{ "valeur": {{valeur}}, "millesime": "{{Mill}}", "reference": "CGI", "dateVerification": "2026-11-28" }""");
        }

        return o;
    }

    private static void Rejete(JsonObject o, string fragment, int millesime = 2025)
    {
        var ex = Assert.Throws<InvalidDataException>(() => FabriqueParametres.ChargerReductionsCredits(o.ToJsonString(), millesime, FabriqueParametres.Bareme(2025).Arrondi));
        Assert.Contains(fragment, ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Fichier_valide_charge()
        => Assert.NotNull(FabriqueParametres.ChargerReductionsCredits(Valide().ToJsonString(), 2025, FabriqueParametres.Bareme(2025).Arrondi));

    [Theory]
    [MemberData(nameof(Cles))]
    public void Parametre_absent_rejete(string cle)
    {
        var o = Valide();
        o.Remove(cle);
        Rejete(o, cle);
    }

    [Theory]
    [MemberData(nameof(Cles))]
    public void Parametre_null_rejete(string cle)
    {
        var o = Valide();
        o[cle] = null;
        Rejete(o, cle);
    }

    [Theory]
    [MemberData(nameof(Cles))]
    public void Champ_valeur_absent_rejete(string cle)
    {
        var o = Valide();
        ((JsonObject)o[cle]!).Remove("valeur");
        Rejete(o, $"{cle}.valeur");
    }

    [Fact]
    public void Champs_de_source_absents_ou_vides_rejetes()
    {
        var cle = Cles_[0].Cle;
        foreach (var champ in new[] { "millesime", "reference", "dateVerification" })
        {
            var o = Valide();
            ((JsonObject)o[cle]!).Remove(champ);
            Rejete(o, $"{cle}.{champ}");
            o = Valide();
            o[cle]![champ] = "  ";
            Rejete(o, $"{cle}.{champ}");
        }
    }

    [Fact]
    public void Date_hors_format_rejetee()
    {
        var o = Valide();
        o[Cles_[0].Cle]!["dateVerification"] = "28/11/2026";
        Rejete(o, $"{Cles_[0].Cle}.dateVerification");
    }

    [Fact]
    public void Millesime_incoherent_rejete()
    {
        var o = Valide();
        o[Cles_[0].Cle]!["millesime"] = "revenus 2024 / imposition 2025";
        Rejete(o, $"{Cles_[0].Cle}.millesime");
        Rejete(Valide(), "millesime", millesime: 2026);
    }

    [Fact]
    public void Parametre_inconnu_rejete()
    {
        var o = Valide();
        o["parametreInconnu"] = JsonNode.Parse($$"""{ "valeur": 1, "millesime": "{{Mill}}", "reference": "CGI", "dateVerification": "2026-11-28" }""");
        Rejete(o, "parametreInconnu");
    }

    [Theory]
    [InlineData("donsTauxDroitCommun", 0)]
    [InlineData("donsTauxDroitCommun", 1)]
    [InlineData("donsLimiteRevenuImposable", 1.2)]
    [InlineData("donsTauxAidePersonnesDifficulte", 0.5)]
    [InlineData("donsPlafondAidePersonnes7UD", 0)]
    [InlineData("donsPlafondAidePersonnes7UQ", 999)]
    [InlineData("donsDureeReportAnnees", 0)]
    [InlineData("donsDureeReportAnnees", 2.5)]
    [InlineData("salarieDomicileTaux", 1)]
    [InlineData("salarieDomicilePlafondBase", 0)]
    [InlineData("salarieDomicileMajorationParPersonne", -1)]
    [InlineData("salarieDomicileMajorationResidenceAlternee", 1500)]
    [InlineData("salarieDomicilePlafondMajoreMaximal", 11999)]
    [InlineData("salarieDomicilePlafondPremiereAnnee", 11999)]
    [InlineData("salarieDomicilePlafondMajoreMaximalPremiereAnnee", 14999)]
    [InlineData("salarieDomicilePlafondInvalidite", 0)]
    [InlineData("salarieDomicileAgeMajoration", 0)]
    [InlineData("gardeTaux", 0)]
    [InlineData("gardePlafondEnfant", 0)]
    [InlineData("gardePlafondEnfantResidenceAlternee", 3501)]
    [InlineData("scolariteCollege", 0)]
    [InlineData("scolariteLycee", 60)]
    [InlineData("scolariteSuperieur", 152)]
    [InlineData("scolariteCoefficientResidenceAlternee", 1)]
    [InlineData("syndicatsTaux", 1)]
    [InlineData("syndicatsLimiteSalairesPensions", 0)]
    [InlineData("plafonnementGlobal", 0)]
    [InlineData("seuilMiseEnRecouvrement", -61)]
    public void Valeur_incoherente_rejetee(string cle, double valeur)
    {
        var o = Valide();
        o[cle]!["valeur"] = valeur;
        Rejete(o, "incohérents");
    }

    [Fact]
    public void Json_vide_ou_illisible_rejete()
    {
        var arrondi = FabriqueParametres.Bareme(2025).Arrondi;
        Assert.Throws<InvalidDataException>(() => FabriqueParametres.ChargerReductionsCredits("null", 2025, arrondi));
        Assert.Throws<InvalidDataException>(() => FabriqueParametres.ChargerReductionsCredits("{ pas du json", 2025, arrondi));
    }
}
