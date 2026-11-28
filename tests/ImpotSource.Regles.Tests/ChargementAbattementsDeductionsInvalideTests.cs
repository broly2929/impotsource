using System.Text.Json.Nodes;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Regles.Tests;

/// <summary>Chargeur strict de abattements.json et deductions.json : même rigueur que les autres fichiers de paramètres.</summary>
public class ChargementAbattementsDeductionsInvalideTests
{
    private const string Mill = "revenus 2025 / imposition 2026";

    private static readonly Dictionary<string, (string Cle, string Valeur)[]> Fichiers = new()
    {
        ["abattements"] = new[]
        {
            ("tauxDeductionSalaires", "0.10"), ("minimumDeductionSalaires", "509"), ("plafondDeductionSalaires", "14555"),
            ("tauxAbattementPensions", "0.10"), ("minimumAbattementPensions", "454"), ("plafondAbattementPensions", "4439"),
            ("abattementSpecialMontant1", "2822"), ("abattementSpecialSeuil1", "17670"),
            ("abattementSpecialMontant2", "1411"), ("abattementSpecialSeuil2", "28430"), ("arrondiRevenuImposable", "0.5"),
        },
        ["deductions"] = new[] { ("plafondPensionEnfantMajeur", "6855"), ("coefficientPlafondEnfantMarieOuChargeDeFamille", "2") },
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

    private static ParametresRevenuImposable Charge(string fichier, string json, int millesime = 2025)
    {
        var abattements = fichier == "abattements" ? json : Valide("abattements").ToJsonString();
        var deductions = fichier == "deductions" ? json : Valide("deductions").ToJsonString();
        return FabriqueParametres.ChargerRevenuImposable(abattements, deductions, millesime);
    }

    private static void Rejete(string fichier, JsonObject o, string fragment, int millesime = 2025)
    {
        var ex = Assert.Throws<InvalidDataException>(() => Charge(fichier, o.ToJsonString(), millesime));
        Assert.Contains(fragment, ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(Fichiers_))]
    public void Fichier_valide_charge(string fichier) => Assert.Equal(509m, Charge(fichier, Valide(fichier).ToJsonString()).MinimumDeductionSalaires.Valeur);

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
    [InlineData("abattements", "28/11/2026")]
    [InlineData("deductions", "2026-13-01")]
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
    [InlineData("abattements", "tauxDeductionSalaires", 0)]
    [InlineData("abattements", "tauxDeductionSalaires", 1)]
    [InlineData("abattements", "tauxAbattementPensions", 1.5)]
    [InlineData("abattements", "minimumDeductionSalaires", 20000)]
    [InlineData("abattements", "minimumAbattementPensions", 5000)]
    [InlineData("abattements", "abattementSpecialSeuil1", 30000)]
    [InlineData("abattements", "abattementSpecialMontant2", 3000)]
    [InlineData("abattements", "plafondAbattementPensions", -1)]
    [InlineData("abattements", "arrondiRevenuImposable", 1)]
    [InlineData("deductions", "plafondPensionEnfantMajeur", 0)]
    [InlineData("deductions", "coefficientPlafondEnfantMarieOuChargeDeFamille", 1)]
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
