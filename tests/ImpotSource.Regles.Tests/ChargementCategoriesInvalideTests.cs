using System.Text.Json.Nodes;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Regles.Tests;

/// <summary>Chargeur strict de rcm.json, plus-values.json, foncier.json, prelevements-sociaux.json et rfr.json.</summary>
public class ChargementCategoriesInvalideTests
{
    private const string Mill = "revenus 2025 / imposition 2026";

    private static readonly Dictionary<string, (string Cle, string Valeur)[]> Fichiers = new()
    {
        ["rcm"] = new[] { ("tauxPfuImpotRevenu", "0.128"), ("tauxAbattementDividendes", "0.40") },
        ["plus-values"] = new[] { ("tauxAbattementPlusValuesAuPfu", "0") },
        ["foncier"] = new[] { ("seuilMicroFoncier", "15000"), ("tauxAbattementMicroFoncier", "0.30"), ("plafondDeficitFoncierRevenuGlobal", "21400") },
        ["prelevements-sociaux"] = new[]
        {
            ("tauxCsgPatrimoine", "0.106"), ("tauxCsgRevenusFonciers", "0.092"), ("tauxCrds", "0.005"),
            ("tauxPrelevementSolidarite", "0.075"), ("tauxCsgDeductible", "0.068"),
        },
        ["rfr"] = new[] { ("coefficientReintegrationAbattements", "1") },
    };

    public static IEnumerable<object[]> Fichiers_() => Fichiers.Keys.Select(k => new object[] { k });

    public static IEnumerable<object[]> Cles() => Fichiers.SelectMany(f => f.Value.Select(c => new object[] { f.Key, c.Cle }));

    private static JsonObject Valide(string fichier)
    {
        var o = new JsonObject();
        foreach (var (cle, valeur) in Fichiers[fichier])
        {
            o[cle] = JsonNode.Parse($$"""{ "valeur": {{valeur}}, "millesime": "{{Mill}}", "reference": "CGI", "dateVerification": "2026-11-28" }""");
        }

        return o;
    }

    private static object Charge(string fichier, string json, int millesime = 2025) => fichier switch
    {
        "rcm" => FabriqueParametres.ChargerRcm(json, millesime),
        "plus-values" => FabriqueParametres.ChargerPlusValues(json, millesime),
        "foncier" => FabriqueParametres.ChargerFoncier(json, millesime),
        "prelevements-sociaux" => FabriqueParametres.ChargerPrelevementsSociaux(json, millesime),
        "rfr" => FabriqueParametres.ChargerRfr(json, millesime),
        _ => throw new ArgumentOutOfRangeException(nameof(fichier)),
    };

    private static void Rejete(string fichier, JsonObject o, string fragment, int millesime = 2025)
    {
        var ex = Assert.Throws<InvalidDataException>(() => Charge(fichier, o.ToJsonString(), millesime));
        Assert.Contains(fragment, ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Fichiers_))]
    public void Fichier_valide_charge(string fichier) => Assert.NotNull(Charge(fichier, Valide(fichier).ToJsonString()));

    [Theory]
    [MemberData(nameof(Cles))]
    public void Parametre_absent_rejete(string fichier, string cle)
    {
        var o = Valide(fichier);
        o.Remove(cle);
        Rejete(fichier, o, cle);
    }

    [Theory]
    [MemberData(nameof(Cles))]
    public void Parametre_null_rejete(string fichier, string cle)
    {
        var o = Valide(fichier);
        o[cle] = null;
        Rejete(fichier, o, cle);
    }

    [Theory]
    [MemberData(nameof(Cles))]
    public void Champ_valeur_absent_rejete(string fichier, string cle)
    {
        var o = Valide(fichier);
        ((JsonObject)o[cle]!).Remove("valeur");
        Rejete(fichier, o, $"{cle}.valeur");
    }

    [Theory]
    [MemberData(nameof(Fichiers_))]
    public void Champs_de_source_absents_ou_vides_rejetes(string fichier)
    {
        var cle = Fichiers[fichier][0].Cle;
        foreach (var champ in new[] { "millesime", "reference", "dateVerification" })
        {
            var o = Valide(fichier);
            ((JsonObject)o[cle]!).Remove(champ);
            Rejete(fichier, o, $"{cle}.{champ}");
            o = Valide(fichier);
            o[cle]![champ] = "  ";
            Rejete(fichier, o, $"{cle}.{champ}");
        }
    }

    [Theory]
    [MemberData(nameof(Fichiers_))]
    public void Date_hors_format_rejetee(string fichier)
    {
        var cle = Fichiers[fichier][0].Cle;
        var o = Valide(fichier);
        o[cle]!["dateVerification"] = "28/11/2026";
        Rejete(fichier, o, $"{cle}.dateVerification");
    }

    [Theory]
    [MemberData(nameof(Fichiers_))]
    public void Millesime_incoherent_rejete(string fichier)
    {
        var cle = Fichiers[fichier][0].Cle;
        var o = Valide(fichier);
        o[cle]!["millesime"] = "revenus 2024 / imposition 2025";
        Rejete(fichier, o, $"{cle}.millesime");
        Rejete(fichier, Valide(fichier), "millesime", millesime: 2026);
    }

    [Theory]
    [MemberData(nameof(Fichiers_))]
    public void Parametre_inconnu_rejete(string fichier)
    {
        var o = Valide(fichier);
        o["parametreInconnu"] = JsonNode.Parse($$"""{ "valeur": 1, "millesime": "{{Mill}}", "reference": "CGI", "dateVerification": "2026-11-28" }""");
        Rejete(fichier, o, "parametreInconnu");
    }

    [Theory]
    [InlineData("rcm", "tauxPfuImpotRevenu", 0)]
    [InlineData("rcm", "tauxPfuImpotRevenu", 1)]
    [InlineData("rcm", "tauxAbattementDividendes", 1.2)]
    [InlineData("rcm", "tauxAbattementDividendes", 0)]
    [InlineData("plus-values", "tauxAbattementPlusValuesAuPfu", 0.5)]
    [InlineData("plus-values", "tauxAbattementPlusValuesAuPfu", -0.1)]
    [InlineData("foncier", "seuilMicroFoncier", 0)]
    [InlineData("foncier", "tauxAbattementMicroFoncier", 1)]
    [InlineData("foncier", "plafondDeficitFoncierRevenuGlobal", -1)]
    [InlineData("prelevements-sociaux", "tauxCsgPatrimoine", 1)]
    [InlineData("prelevements-sociaux", "tauxCrds", 0)]
    [InlineData("prelevements-sociaux", "tauxPrelevementSolidarite", 1.5)]
    [InlineData("prelevements-sociaux", "tauxCsgDeductible", 0.2)]
    [InlineData("rfr", "coefficientReintegrationAbattements", 0)]
    [InlineData("rfr", "coefficientReintegrationAbattements", 1.5)]
    public void Valeur_incoherente_rejetee(string fichier, string cle, double valeur)
    {
        var o = Valide(fichier);
        o[cle]!["valeur"] = valeur;
        Rejete(fichier, o, "incohérents");
    }

    [Theory]
    [MemberData(nameof(Fichiers_))]
    public void Json_vide_ou_illisible_rejete(string fichier)
    {
        Assert.Throws<InvalidDataException>(() => Charge(fichier, "null"));
        Assert.Throws<InvalidDataException>(() => Charge(fichier, "{ pas du json"));
    }
}
