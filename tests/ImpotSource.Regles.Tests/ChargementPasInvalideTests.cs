using System.Text.Json.Nodes;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Regles.Tests;

/// <summary>Chargeur strict de pas.json (J7) : mêmes rejets que les autres fichiers, plus les grilles.</summary>
public class ChargementPasInvalideTests
{
    private const string Mill = "revenus 2025 / imposition 2026";

    private static readonly (string Cle, string Valeur)[] Cles_ =
    {
        ("arrondiTauxDecimales", "1"),
        ("arrondiNumerateurDecimales", "0"),
        ("seuilTauxNulParPart", "29310"),
        ("seuilModulationBaisse", "0.05"),
        ("ponderationNumerateurJanvierAout", "2"),
        ("ponderationDenominateur", "3"),
        ("acomptesParAnMensuel", "12"),
        ("acomptesParAnTrimestriel", "4"),
        ("arrondiAcomptesDecimales", "0"),
        ("seuilVersementAcompte", "5"),
    };

    public static IEnumerable<object[]> Cles() => Cles_.Select(c => new object[] { c.Cle });

    private static JsonObject Grille(string zone, string date, params (decimal Borne, decimal Taux)[] lignes)
    {
        var tableau = new JsonArray();
        foreach (var (borne, taux) in lignes)
        {
            tableau.Add(new JsonObject { ["borne"] = borne, ["taux"] = taux });
        }

        return new JsonObject
        {
            ["zone"] = zone, ["applicableDepuis"] = date, ["millesime"] = Mill, ["reference"] = "CGI art. 204 H III", ["dateVerification"] = "2026-11-28",
            ["lignes"] = tableau,
        };
    }

    private static JsonArray GrillesValides()
    {
        var a = new JsonArray();
        foreach (var zone in new[] { "Metropole", "GuadeloupeMartiniqueReunion", "GuyaneMayotte" })
        {
            a.Add(Grille(zone, "2026-01-01", (0m, 0m), (1000m, 0.01m), (2000m, 0.02m)));
            a.Add(Grille(zone, "2026-05-01", (0m, 0m), (1100m, 0.01m), (2100m, 0.02m)));
        }

        return a;
    }

    private static JsonObject Valide()
    {
        var o = new JsonObject();
        foreach (var (cle, valeur) in Cles_)
        {
            o[cle] = JsonNode.Parse($$"""{ "valeur": {{valeur}}, "millesime": "{{Mill}}", "reference": "CGI", "dateVerification": "2026-11-28" }""");
        }

        o["grilles"] = GrillesValides();
        return o;
    }

    private static void Rejete(JsonObject o, string fragment, int millesime = 2025)
        => Rejete(o.ToJsonString(), fragment, millesime);

    private static void Rejete(string json, string fragment, int millesime = 2025)
    {
        var ex = Assert.Throws<InvalidDataException>(() => FabriqueParametres.ChargerPas(json, millesime));
        Assert.Contains(fragment, ex.Message, StringComparison.Ordinal);
    }

    private static JsonObject Premiere(JsonObject o) => (JsonObject)((JsonArray)o["grilles"]!)[0]!;

    [Fact]
    public void Fichier_valide_charge()
        => Assert.Equal(6, FabriqueParametres.ChargerPas(Valide().ToJsonString(), 2025).Grilles.Count);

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
    public void Valeur_absente_rejetee(string cle)
    {
        var o = Valide();
        ((JsonObject)o[cle]!).Remove("valeur");
        Rejete(o, cle + ".valeur");
    }

    [Theory]
    [MemberData(nameof(Cles))]
    public void Reference_absente_rejetee(string cle)
    {
        var o = Valide();
        ((JsonObject)o[cle]!).Remove("reference");
        Rejete(o, cle + ".reference");
    }

    [Theory]
    [MemberData(nameof(Cles))]
    public void Date_hors_format_rejetee(string cle)
    {
        var o = Valide();
        o[cle]!["dateVerification"] = "28/11/2026";
        Rejete(o, "AAAA-MM-JJ");
    }

    [Theory]
    [MemberData(nameof(Cles))]
    public void Millesime_incoherent_rejete(string cle)
    {
        var o = Valide();
        o[cle]!["millesime"] = "revenus 2024 / imposition 2025";
        Rejete(o, "différent du millésime demandé");
    }

    [Fact]
    public void Parametre_inconnu_rejete()
    {
        var o = Valide();
        o["parametreInconnu"] = JsonNode.Parse($$"""{ "valeur": 1, "millesime": "{{Mill}}", "reference": "CGI", "dateVerification": "2026-11-28" }""");
        Rejete(o, "parametreInconnu");
    }

    [Fact]
    public void Json_illisible_ou_vide_rejete()
    {
        Rejete("{ pas du json", "pas.json illisible");
        Rejete("null", "pas.json vide");
    }

    [Fact]
    public void Millesime_demande_different_rejete()
        => Rejete(Valide(), "différent du millésime demandé", 2024);

    [Fact]
    public void Valeur_incoherente_rejetee()
    {
        var o = Valide();
        o["seuilModulationBaisse"]!["valeur"] = 1.5m;
        Rejete(o, "Paramètres du prélèvement à la source incohérents");
    }

    [Fact]
    public void Grilles_absentes_ou_vides_rejetees()
    {
        var o = Valide();
        o.Remove("grilles");
        Rejete(o, "grilles");
        o["grilles"] = new JsonArray();
        Rejete(o, "grilles");
    }

    [Fact]
    public void Grille_null_rejetee()
    {
        var o = Valide();
        ((JsonArray)o["grilles"]!)[0] = null;
        Rejete(o, "grilles[0]");
    }

    [Theory]
    [InlineData("zone")]
    [InlineData("applicableDepuis")]
    [InlineData("millesime")]
    [InlineData("reference")]
    [InlineData("dateVerification")]
    [InlineData("lignes")]
    public void Champ_de_grille_absent_rejete(string champ)
    {
        var o = Valide();
        Premiere(o).Remove(champ);
        Rejete(o, "grilles[0]");
    }

    [Fact]
    public void Cle_inconnue_de_grille_ou_de_ligne_rejetee()
    {
        var o = Valide();
        Premiere(o)["cleInconnue"] = 1;
        Rejete(o, "grilles[0]");

        o = Valide();
        ((JsonObject)((JsonArray)Premiere(o)["lignes"]!)[1]!)["cleInconnue"] = 1;
        Rejete(o, "grilles[0]");
    }

    [Fact]
    public void Zone_inconnue_rejetee()
    {
        var o = Valide();
        Premiere(o)["zone"] = "Corse";
        Rejete(o, "grilles[0].zone");
    }

    [Fact]
    public void Date_d_application_hors_format_rejetee()
    {
        var o = Valide();
        Premiere(o)["applicableDepuis"] = "1er mai 2026";
        Rejete(o, "grilles[0].applicableDepuis");
    }

    [Fact]
    public void Date_de_verification_de_grille_hors_format_rejetee()
    {
        var o = Valide();
        Premiere(o)["dateVerification"] = "2026/11/28";
        Rejete(o, "AAAA-MM-JJ");
    }

    [Fact]
    public void Ligne_null_ou_champ_de_ligne_absent_rejete()
    {
        var o = Valide();
        ((JsonArray)Premiere(o)["lignes"]!)[1] = null;
        Rejete(o, "lignes[1]");

        o = Valide();
        ((JsonObject)((JsonArray)Premiere(o)["lignes"]!)[1]!).Remove("borne");
        Rejete(o, "lignes[1].borne");

        o = Valide();
        ((JsonObject)((JsonArray)Premiere(o)["lignes"]!)[1]!).Remove("taux");
        Rejete(o, "lignes[1].taux");
    }

    [Fact]
    public void Grille_incoherente_rejetee()
    {
        var o = Valide();
        ((JsonArray)o["grilles"]!)[0] = Grille("Metropole", "2026-01-01", (0m, 0m), (2000m, 0.01m), (1000m, 0.02m));
        Rejete(o, "Grille incohérente");

        o = Valide();
        ((JsonArray)o["grilles"]!)[0] = Grille("Metropole", "2026-01-01", (0m, 0m), (1000m, 0.02m), (2000m, 0.01m));
        Rejete(o, "Grille incohérente");

        o = Valide();
        ((JsonArray)o["grilles"]!)[0] = Grille("Metropole", "2026-01-01", (0m, 0m), (1000m, 1m));
        Rejete(o, "Grille incohérente");
    }

    [Fact]
    public void Zone_sans_grille_ou_doublon_rejete()
    {
        var o = Valide();
        ((JsonArray)o["grilles"]!).RemoveAt(4);
        ((JsonArray)o["grilles"]!).RemoveAt(4);
        Rejete(o, "GuyaneMayotte");

        o = Valide();
        ((JsonArray)o["grilles"]!)[1] = Grille("Metropole", "2026-01-01", (0m, 0m), (1100m, 0.01m));
        Rejete(o, "lusieurs grilles");
    }
}
