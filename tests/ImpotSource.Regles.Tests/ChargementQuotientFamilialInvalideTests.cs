using System.Text.Json.Nodes;
using ImpotSource.Regles;

namespace ImpotSource.Regles.Tests;

public class ChargementQuotientFamilialInvalideTests
{
    private const string Mill = "revenus 2025 / imposition 2026";

    private static readonly (string Cle, string Valeur)[] Champs =
    {
        ("partsCelibataireDivorceVeuf", "1"), ("partsMarieOuPacse", "2"), ("majorationEnfantRang1Et2", "0.5"),
        ("majorationEnfantRang3EtPlus", "1"), ("coefficientResidenceAlternee", "0.5"), ("demiPartEnfantInvalide", "0.5"),
        ("partSupplementaireVeuf", "1"), ("majorationCaseT", "0.5"), ("majorationCaseTResidenceAlterneeSeule", "0.25"),
        ("demiPartArticle195", "0.5"), ("plafondDemiPart", "1807"), ("plafondParentIsolePremierePart", "4262"),
        ("plafondCaseL", "1079"), ("reductionDemiPartInvaliditeAncienCombattant", "1801"), ("reductionVeufAvecEnfants", "2011"),
    };

    public static IEnumerable<object[]> Cles() => Champs.Select(c => new object[] { c.Cle });

    private static JsonObject Valide()
    {
        var o = new JsonObject();
        foreach (var (cle, valeur) in Champs)
        {
            o[cle] = JsonNode.Parse($$"""{ "valeur": {{valeur}}, "millesime": "{{Mill}}", "reference": "CGI", "dateVerification": "2026-11-28" }""");
        }

        return o;
    }

    private static void Rejete(JsonObject o, string fragment, int millesime = 2025)
    {
        var ex = Assert.Throws<InvalidDataException>(
            () => FabriqueParametres.ChargerQuotientFamilial(o.ToJsonString(), millesime, FabriqueParametres.Bareme(2025)));
        Assert.Contains(fragment, ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Fichier_valide_charge()
        => Assert.Equal(1_807m, FabriqueParametres.ChargerQuotientFamilial(Valide().ToJsonString(), 2025, FabriqueParametres.Bareme(2025)).PlafondDemiPart.Valeur);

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
    [InlineData("valeur")]
    [InlineData("millesime")]
    [InlineData("reference")]
    [InlineData("dateVerification")]
    public void Champ_absent_rejete(string champ)
    {
        var o = Valide();
        ((JsonObject)o["plafondCaseL"]!).Remove(champ);
        Rejete(o, $"plafondCaseL.{champ}");
    }

    [Theory]
    [InlineData("millesime")]
    [InlineData("reference")]
    [InlineData("dateVerification")]
    public void Champ_vide_rejete(string champ)
    {
        var o = Valide();
        o["plafondCaseL"]![champ] = "  ";
        Rejete(o, $"plafondCaseL.{champ}");
    }

    [Theory]
    [InlineData("28/11/2026")]
    [InlineData("2026-13-01")]
    [InlineData("2026-1-1")]
    public void Date_hors_format_rejetee(string date)
    {
        var o = Valide();
        o["majorationCaseT"]!["dateVerification"] = date;
        Rejete(o, "majorationCaseT.dateVerification");
    }

    [Fact]
    public void Millesime_incoherent_rejete()
    {
        var o = Valide();
        o["partsMarieOuPacse"]!["millesime"] = "revenus 2024 / imposition 2025";
        Rejete(o, "partsMarieOuPacse.millesime");
        Rejete(Valide(), "millesime", millesime: 2026);
    }

    [Fact]
    public void Parametre_inconnu_rejete()
    {
        var o = Valide();
        o["plafondInconnu"] = JsonNode.Parse($$"""{ "valeur": 1, "millesime": "{{Mill}}", "reference": "CGI", "dateVerification": "2026-11-28" }""");
        Rejete(o, "plafondInconnu");
    }

    [Fact]
    public void Valeur_incoherente_rejetee()
    {
        var o = Valide();
        o["plafondDemiPart"]!["valeur"] = -1;
        Rejete(o, "plafondDemiPart");
        o = Valide();
        o["coefficientResidenceAlternee"]!["valeur"] = 1.5;
        Rejete(o, "coefficientResidenceAlternee");
    }

    [Fact]
    public void Json_vide_ou_illisible_rejete()
    {
        var bareme = FabriqueParametres.Bareme(2025);
        Assert.Throws<InvalidDataException>(() => FabriqueParametres.ChargerQuotientFamilial("null", 2025, bareme));
        Assert.Throws<InvalidDataException>(() => FabriqueParametres.ChargerQuotientFamilial("{ pas du json", 2025, bareme));
    }
}
