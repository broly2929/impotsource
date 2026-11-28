using System.Text.Json.Nodes;
using ImpotSource.Regles;

namespace ImpotSource.Regles.Tests;

public class ChargementInvalideTests
{
    private const string Mill = "revenus 2025 / imposition 2026";

    private static JsonObject Valide() => (JsonObject)JsonNode.Parse($$"""
    {
      "tranches": [
        { "seuilBas": 0, "taux": 0.0, "millesime": "{{Mill}}", "reference": "CGI", "dateVerification": "2026-11-28" },
        { "seuilBas": 100, "taux": 0.1, "millesime": "{{Mill}}", "reference": "CGI", "dateVerification": "2026-11-28" }
      ],
      "arrondi": { "millesime": "{{Mill}}", "reference": "CGI art. 1657, 1", "dateVerification": "2026-11-28" }
    }
    """)!;

    private static void Rejete(JsonObject o, string fragment)
    {
        var ex = Assert.Throws<InvalidDataException>(() => FabriqueParametres.Charger(o.ToJsonString(), 2025));
        Assert.Contains(fragment, ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Fichier_valide_charge()
        => Assert.Equal(2, FabriqueParametres.Charger(Valide().ToJsonString(), 2025).Tranches.Count);

    [Theory]
    [InlineData("millesime")]
    [InlineData("reference")]
    [InlineData("dateVerification")]
    public void Champ_manquant_ou_vide_sur_tranche_rejete(string champ)
    {
        var o = Valide();
        o["tranches"]![1]![champ] = "   ";
        Rejete(o, $"{champ}");
        o = Valide();
        ((JsonObject)o["tranches"]![1]!).Remove(champ);
        Rejete(o, "tranches[1]");
    }

    [Theory]
    [InlineData("millesime")]
    [InlineData("reference")]
    [InlineData("dateVerification")]
    public void Champ_manquant_sur_arrondi_rejete(string champ)
    {
        var o = Valide();
        ((JsonObject)o["arrondi"]!).Remove(champ);
        Rejete(o, "arrondi");
    }

    [Theory]
    [InlineData("28/11/2026")]
    [InlineData("2026-13-01")]
    [InlineData("2026-1-1")]
    public void Date_hors_format_rejetee(string date)
    {
        var o = Valide();
        o["tranches"]![0]!["dateVerification"] = date;
        Rejete(o, "dateVerification");
    }

    [Fact]
    public void Tranches_absentes_ou_vides_rejetees()
    {
        var o = Valide();
        o.Remove("tranches");
        Rejete(o, "tranches");
        o = Valide();
        o["tranches"] = new JsonArray();
        Rejete(o, "tranches");
    }

    [Fact]
    public void Arrondi_absent_rejete()
    {
        var o = Valide();
        o.Remove("arrondi");
        Rejete(o, "arrondi");
    }

    [Fact]
    public void Millesime_different_de_largument_rejete()
    {
        var o = Valide();
        o["tranches"]![1]!["millesime"] = "revenus 2024 / imposition 2025";
        Rejete(o, "millesime");
        o = Valide();
        o["arrondi"]!["millesime"] = "revenus 2024 / imposition 2025";
        Rejete(o, "millesime");
        Assert.Throws<InvalidDataException>(() => FabriqueParametres.Charger(Valide().ToJsonString(), 2026));
    }

    [Fact]
    public void Json_vide_ou_illisible_rejete()
    {
        Assert.Throws<InvalidDataException>(() => FabriqueParametres.Charger("null", 2025));
        Assert.Throws<InvalidDataException>(() => FabriqueParametres.Charger("{ pas du json", 2025));
    }

    [Theory]
    [InlineData("taux")]
    [InlineData("seuilBas")]
    public void Taux_ou_seuil_absent_sur_tranche_rejete(string champ)
    {
        var o = Valide();
        ((JsonObject)o["tranches"]![1]!).Remove(champ);
        Rejete(o, $"tranches[1].{champ}");
    }

    [Fact]
    public void Tranche_null_rejetee()
    {
        var o = Valide();
        o["tranches"] = new JsonArray((JsonNode?)null);
        Rejete(o, "tranches[0]");
        o = Valide();
        var a = (JsonArray)o["tranches"]!;
        a.Insert(1, null);
        Rejete(o, "tranches[1]");
    }

    [Fact]
    public void Seuils_non_strictement_croissants_rejetes()
    {
        var o = Valide();
        o["tranches"]![1]!["seuilBas"] = 0;
        Rejete(o, "croissants");
    }

    [Fact]
    public void Premiere_tranche_a_seuil_non_nul_rejetee()
    {
        var o = Valide();
        o["tranches"]![0]!["seuilBas"] = 10;
        Rejete(o, "seuil de 0");
    }

    [Fact]
    public void Taux_superieur_a_un_rejete()
    {
        var o = Valide();
        o["tranches"]![1]!["taux"] = 1.5;
        Rejete(o, "tranches[1]");
    }
}
