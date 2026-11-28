using System.Text.Json.Nodes;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Regles.Tests;

/// <summary>Chargeur strict des fichiers decote.json, cehr.json et cdhr.json : même rigueur que le quotient familial.</summary>
public class ChargementDecoteCehrCdhrInvalideTests
{
    private const string Mill = "revenus 2025 / imposition 2026";

    private static readonly Dictionary<string, (string Cle, string Valeur)[]> Fichiers = new()
    {
        ["decote"] = new[] { ("forfaitPersonneSeule", "897"), ("forfaitImpositionCommune", "1483"), ("coefficient", "0.4525") },
        ["cehr"] = new[]
        {
            ("seuilTranche1PersonneSeule", "250000"), ("seuilTranche2PersonneSeule", "500000"), ("seuilTranche1ImpositionCommune", "500000"),
            ("seuilTranche2ImpositionCommune", "1000000"), ("tauxTranche1", "0.03"), ("tauxTranche2", "0.04"), ("coefficientLissage", "1.5"),
        },
        ["cdhr"] = new[]
        {
            ("seuilPersonneSeule", "250000"), ("seuilImpositionCommune", "500000"), ("tauxMinimal", "0.20"), ("majorationPersonneACharge", "1500"),
            ("majorationImpositionCommune", "12500"), ("plafondDecotePersonneSeule", "330000"), ("plafondDecoteImpositionCommune", "660000"),
            ("coefficientDecote", "0.825"),
        },
    };

    public static IEnumerable<object[]> Fichiers_() => Fichiers.Keys.Select(k => new object[] { k });

    public static IEnumerable<object[]> Cles() => Fichiers.SelectMany(f => f.Value.Select(c => new object[] { f.Key, c.Cle }));

    private static ParametreArrondi Arrondi() => FabriqueParametres.Bareme(2025).Arrondi;

    private static JsonObject Valide(string fichier)
    {
        var o = new JsonObject();
        foreach (var (cle, valeur) in Fichiers[fichier])
        {
            o[cle] = JsonNode.Parse($$"""{ "valeur": {{valeur}}, "millesime": "{{Mill}}", "reference": "CGI", "dateVerification": "2026-11-28" }""");
        }

        return o;
    }

    private static void Charge(string fichier, string json, int millesime = 2025)
    {
        switch (fichier)
        {
            case "decote": FabriqueParametres.ChargerDecote(json, millesime, Arrondi()); break;
            case "cehr": FabriqueParametres.ChargerCehr(json, millesime, Arrondi()); break;
            default: FabriqueParametres.ChargerCdhr(json, millesime, Arrondi()); break;
        }
    }

    private static void Rejete(string fichier, JsonObject o, string fragment, int millesime = 2025)
    {
        var ex = Assert.Throws<InvalidDataException>(() => Charge(fichier, o.ToJsonString(), millesime));
        Assert.Contains(fragment, ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Fichiers_))]
    public void Fichier_valide_charge(string fichier) => Charge(fichier, Valide(fichier).ToJsonString());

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
    [InlineData("decote", "28/11/2026")]
    [InlineData("cehr", "2026-13-01")]
    [InlineData("cdhr", "2026-1-1")]
    public void Date_hors_format_rejetee(string fichier, string date)
    {
        var cle = Fichiers[fichier][0].Cle;
        var o = Valide(fichier);
        o[cle]!["dateVerification"] = date;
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
    [InlineData("decote", "forfaitPersonneSeule", -1)]
    [InlineData("decote", "coefficient", 1.5)]
    [InlineData("cehr", "tauxTranche1", 1.5)]
    [InlineData("cehr", "seuilTranche2PersonneSeule", 100000)]
    [InlineData("cehr", "seuilTranche2ImpositionCommune", 100000)]
    [InlineData("cehr", "coefficientLissage", 0.5)]
    [InlineData("cdhr", "tauxMinimal", 0)]
    [InlineData("cdhr", "plafondDecotePersonneSeule", 200000)]
    [InlineData("cdhr", "majorationPersonneACharge", -1)]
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
