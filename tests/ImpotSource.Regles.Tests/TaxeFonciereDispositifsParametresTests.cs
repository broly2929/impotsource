using System.Text.Json.Nodes;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Regles.Tests;

/// <summary>Paramètres des dispositifs personnels de la taxe foncière 2026 (millésime revenus 2025 / imposition 2026), jalon J27 (D49) : date d'appréciation, âges, dégrèvement de 100 €, seuils de l'art. 1417 et fractions du maintien.</summary>
public class TaxeFonciereDispositifsParametresTests
{
    private const string Mill = "revenus 2025 / imposition 2026 (taxe foncière 2026)";

    private static void Source(string nom, ParametreFiscal v, params string[] fragments)
    {
        Assert.Equal(Mill, v.Source.Millesime);
        Assert.Equal("2026-12-03", v.Source.DateVerification);
        Assert.False(string.IsNullOrWhiteSpace(v.Source.Reference), nom);
        foreach (var f in fragments)
        {
            Assert.Contains(f, v.Source.Reference, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Valeurs_et_sources_2025()
    {
        var p = FabriqueParametres.DispositifsTaxeFonciere(2025);
        Assert.Equal(new DateOnly(2026, 1, 1), p.DateAppreciation);
        Source("date", p.DateAppreciationParametre, "BOI-IF-TFB-10-30-20160706 § 10");
        Assert.Equal(75m, p.AgeExoneration1391.Valeur);
        Source("75", p.AgeExoneration1391, "CGI art. 1391, I", "BOI-IF-TFB-10-55-40-20230627 § 30");
        Assert.Equal(65m, p.AgeDegrevement1391B.Valeur);
        Source("65", p.AgeDegrevement1391B, "CGI art. 1391 B", "BOI-IF-TFB-10-55-40-20230627 § 30");
        Assert.Equal(100m, p.Degrevement1391B.Valeur);
        Source("100", p.Degrevement1391B, "CGI art. 1391 B", "BOI-IF-TFB-10-55-40-20230627 § 80");

        Assert.Equal(12793m, p.Seuil1417PremierePart.Valeur);
        Assert.Equal(3416m, p.Seuil1417DemiPart.Valeur);
        Assert.Equal(1708m, p.Seuil1417QuartDePart.Valeur);
        foreach (var s in new[] { p.Seuil1417PremierePart, p.Seuil1417DemiPart, p.Seuil1417QuartDePart })
        {
            Source("1417 I", s, "CGI art. 1417, I et III", "2026-07-01", "BOI-BAREME-000006-20260630 § 30");
        }

        Assert.Equal(30083m, p.Seuil1417IIBase.Valeur);
        Assert.Equal(7029m, p.Seuil1417IIPremiereDemiPart.Valeur);
        Assert.Equal(5533m, p.Seuil1417IIDemiPartSuivante.Valeur);
        Assert.Equal(3515m, p.Seuil1417IIPremierQuart.Valeur);
        Assert.Equal(2767m, p.Seuil1417IIQuartSuivant.Valeur);
        foreach (var s in new[] { p.Seuil1417IIBase, p.Seuil1417IIPremiereDemiPart, p.Seuil1417IIDemiPartSuivante, p.Seuil1417IIPremierQuart, p.Seuil1417IIQuartSuivant })
        {
            Source("1417 II", s, "CGI art. 1417, II et III", "BOI-BAREME-000006-20260630 § 50");
        }

        Assert.Equal(3m, p.MaintienDenominateur.Valeur);
        Assert.Equal(2m, p.MaintienAbattementAnnee3.Valeur);
        Assert.Equal(1m, p.MaintienAbattementAnnee4.Valeur);
        foreach (var s in new[] { p.MaintienDenominateur, p.MaintienAbattementAnnee3, p.MaintienAbattementAnnee4 })
        {
            Source("maintien", s, "CGI art. 1390, II, 2°", "CGI art. 1391, II, 2°", "BOI-IF-TFB-10-55-30-20230627 § 20");
        }
    }

    [Fact]
    public void Le_fichier_des_parametres_existants_n_est_pas_modifie_et_reste_lisible()
        => Assert.Equal(12m, FabriqueParametres.TaxeFonciere(2025).SeuilMiseEnRecouvrement.Valeur);

    [Fact]
    public void Millesime_sans_parametres_leve_ArgumentOutOfRange() => Assert.Throws<ArgumentOutOfRangeException>(() => FabriqueParametres.DispositifsTaxeFonciere(1999));

    private static readonly (string Cle, string Valeur)[] Cles =
    {
        ("dateAppreciation", "20260101"), ("ageExoneration1391", "75"), ("ageDegrevement1391B", "65"), ("degrevement1391B", "100"),
        ("seuil1417IPremierePart", "12793"), ("seuil1417IDemiPart", "3416"), ("seuil1417IQuartDePart", "1708"),
        ("seuil1417IIBase", "30083"), ("seuil1417IIPremiereDemiPart", "7029"), ("seuil1417IIDemiPartSuivante", "5533"),
        ("seuil1417IIPremierQuart", "3515"), ("seuil1417IIQuartSuivant", "2767"),
        ("maintienDenominateur", "3"), ("maintienAbattementAnnee3", "2"), ("maintienAbattementAnnee4", "1"),
    };

    private static JsonObject Valide()
    {
        var o = new JsonObject();
        foreach (var (cle, valeur) in Cles)
        {
            o[cle] = JsonNode.Parse($$"""{ "valeur": {{valeur}}, "millesime": "{{Mill}}", "reference": "CGI", "dateVerification": "2026-12-03" }""");
        }

        return o;
    }

    [Fact]
    public void Fichier_valide_charge() => Assert.NotNull(FabriqueParametres.ChargerDispositifsTaxeFonciere(Valide().ToJsonString(), 2025));

    [Fact]
    public void Cle_absente_ou_inconnue_est_rejetee()
    {
        foreach (var (cle, _) in Cles)
        {
            var sans = Valide();
            sans.Remove(cle);
            Assert.Contains(cle, Assert.Throws<InvalidDataException>(() => FabriqueParametres.ChargerDispositifsTaxeFonciere(sans.ToJsonString(), 2025)).Message, StringComparison.Ordinal);
        }

        var inconnue = Valide();
        inconnue["autre"] = JsonNode.Parse("""{ "valeur": 1, "millesime": "x", "reference": "CGI", "dateVerification": "2026-12-03" }""");
        Assert.Contains("autre", Assert.Throws<InvalidDataException>(() => FabriqueParametres.ChargerDispositifsTaxeFonciere(inconnue.ToJsonString(), 2025)).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Source_incomplete_est_rejetee()
    {
        var sansRef = Valide();
        sansRef["degrevement1391B"]!["reference"] = "";
        Assert.Throws<InvalidDataException>(() => FabriqueParametres.ChargerDispositifsTaxeFonciere(sansRef.ToJsonString(), 2025));
        var mauvaiseDate = Valide();
        mauvaiseDate["ageExoneration1391"]!["dateVerification"] = "03/12/2026";
        Assert.Throws<InvalidDataException>(() => FabriqueParametres.ChargerDispositifsTaxeFonciere(mauvaiseDate.ToJsonString(), 2025));
        var mauvaisMillesime = Valide();
        mauvaisMillesime["seuil1417IDemiPart"]!["millesime"] = "revenus 2024 / imposition 2025";
        Assert.Throws<InvalidDataException>(() => FabriqueParametres.ChargerDispositifsTaxeFonciere(mauvaisMillesime.ToJsonString(), 2025));
    }

    [Theory]
    [InlineData("dateAppreciation", 20261301)]
    [InlineData("dateAppreciation", 0)]
    [InlineData("ageExoneration1391", 60)]
    [InlineData("degrevement1391B", 0)]
    [InlineData("seuil1417IQuartDePart", 1709)]
    [InlineData("maintienDenominateur", 0)]
    [InlineData("maintienAbattementAnnee3", 4)]
    [InlineData("maintienAbattementAnnee4", 2)]
    public void Valeur_incoherente_est_rejetee(string cle, int valeur)
    {
        var o = Valide();
        o[cle]!["valeur"] = valeur;
        Assert.Throws<InvalidDataException>(() => FabriqueParametres.ChargerDispositifsTaxeFonciere(o.ToJsonString(), 2025));
    }
}
