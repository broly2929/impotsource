using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Regles.Tests;

/// <summary>Valeurs et sources des paramètres de la taxe foncière 2026 (millésime revenus 2025 / imposition 2026), jalon J25 (D47) : frais de l'art. 1641, seuil de l'art. 1657, 2, abattement de l'art. 1388.</summary>
public class TaxeFonciereParametresTests
{
    private static readonly Regex FormatDate = new(@"^\d{4}-\d{2}-\d{2}$", RegexOptions.CultureInvariant);
    private const string Mill = "revenus 2025 / imposition 2026 (taxe foncière 2026)";

    private static void SourceComplete(string nom, ParametreFiscal v, params string[] fragments)
    {
        Assert.Equal(Mill, v.Source.Millesime);
        Assert.False(string.IsNullOrWhiteSpace(v.Source.Reference), nom);
        Assert.Matches(FormatDate, v.Source.DateVerification);
        Assert.Equal("2026-12-02", v.Source.DateVerification);
        foreach (var f in fragments)
        {
            Assert.Contains(f, v.Source.Reference, StringComparison.Ordinal);
        }
    }

    private static void Taux(string nom, TauxFraisTaxeFonciere t, decimal degrevement, decimal assiette, decimal total, params string[] fragments)
    {
        Assert.Equal(degrevement, t.Degrevement.Valeur);
        Assert.Equal(assiette, t.Assiette.Valeur);
        Assert.Equal(total, t.Total.Valeur);
        SourceComplete(nom + " dégrèvement", t.Degrevement, fragments);
        SourceComplete(nom + " assiette", t.Assiette, fragments);
        SourceComplete(nom + " total", t.Total, fragments);
    }

    [Fact]
    public void Valeurs_et_sources_2025()
    {
        var p = FabriqueParametres.TaxeFonciere(2025);
        Assert.Equal(2025, p.AnneeRevenus);
        Taux("tfpb", p.Tfpb, 0.02m, 0.01m, 0.03m, "CGI art. 1641, I-A, al. 1 et a", "II, 1re phrase", "BOI-IF-AUT-40-20211220 § 10, 190, 210");
        Taux("gemapi", p.Gemapi, 0.02m, 0.01m, 0.03m, "CGI art. 1641, I-A, g", "II, 1re phrase");
        Taux("tse", p.Tse, 0.036m, 0.054m, 0.09m, "CGI art. 1641, I-B, 1, al. 1 et I-B, 2", "5,4 %", "CGI art. 1607 bis", "BOI-IF-AUT-70-20240619 § 530");
        Taux("idf", p.TaxeIdf, 0.036m, 0.044m, 0.08m, "CGI art. 1641, I-B, 2", "II, 2e phrase", "CGI art. 1599 quater D", "BOI-IF-AUT-40-20211220 § 20, 190");
        Taux("syndicats", p.Syndicats, 0.036m, 0.044m, 0.08m, "CGI art. 1641, I-B, 2", "II, 2e phrase", "BOI-IF-AUT-40-20211220 § 20, 190");
        Taux("teom", p.Teom, 0.036m, 0.044m, 0.08m, "CGI art. 1641, I-B, 1, d", "II, 2e phrase", "BOI-IF-AUT-90-10-20240703 § 410");
        Taux("teom incitative", p.TeomPartIncitative, 0.02m, 0.01m, 0.03m, "CGI art. 1641, I-A, h", "II, 1re phrase", "part fixe", "BOI-IF-AUT-90-10-20240703 § 410");
        Assert.Equal(12m, p.SeuilMiseEnRecouvrement.Valeur);
        SourceComplete("seuil", p.SeuilMiseEnRecouvrement, "CGI art. 1657, 2", "inférieur à 12 €", "par article de rôle", "BOI-IF-AUT-90-10-20240703 § 410");
        Assert.Equal(0.50m, p.TauxAbattementArt1388.Valeur);
        SourceComplete("abattement", p.TauxAbattementArt1388, "CGI art. 1388", "50 %", "BOI-IF-TFB-30-20121210 § 10");
    }

    [Fact]
    public void La_regle_d_arrondi_codee_est_citee_dans_les_references_des_taux_totaux()
    {
        var p = FabriqueParametres.TaxeFonciere(2025);
        foreach (var t in new[] { p.Tfpb, p.Gemapi, p.Tse, p.TaxeIdf, p.Syndicats, p.Teom, p.TeomPartIncitative })
        {
            Assert.Contains("arrondi : CGI art. 1657, 1", t.Total.Source.Reference, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Millesime_sans_parametres_leve_ArgumentOutOfRange() => Assert.Throws<ArgumentOutOfRangeException>(() => FabriqueParametres.TaxeFonciere(1999));

    private static readonly (string Cle, string Valeur)[] Cles =
    {
        ("fraisTfpbDegrevement", "0.02"), ("fraisTfpbAssiette", "0.01"), ("fraisTfpbTotal", "0.03"),
        ("fraisGemapiDegrevement", "0.02"), ("fraisGemapiAssiette", "0.01"), ("fraisGemapiTotal", "0.03"),
        ("fraisTseDegrevement", "0.036"), ("fraisTseAssiette", "0.054"), ("fraisTseTotal", "0.09"),
        ("fraisTaxeIdfDegrevement", "0.036"), ("fraisTaxeIdfAssiette", "0.044"), ("fraisTaxeIdfTotal", "0.08"),
        ("fraisSyndicatsDegrevement", "0.036"), ("fraisSyndicatsAssiette", "0.044"), ("fraisSyndicatsTotal", "0.08"),
        ("fraisTeomDegrevement", "0.036"), ("fraisTeomAssiette", "0.044"), ("fraisTeomTotal", "0.08"),
        ("fraisTeomPartIncitativeDegrevement", "0.02"), ("fraisTeomPartIncitativeAssiette", "0.01"), ("fraisTeomPartIncitativeTotal", "0.03"),
        ("seuilMiseEnRecouvrement", "12"), ("tauxAbattementArt1388", "0.50"),
    };

    private static JsonObject Valide()
    {
        var o = new JsonObject();
        foreach (var (cle, valeur) in Cles)
        {
            o[cle] = JsonNode.Parse($$"""{ "valeur": {{valeur}}, "millesime": "{{Mill}}", "reference": "CGI", "dateVerification": "2026-12-02" }""");
        }

        return o;
    }

    [Fact]
    public void Fichier_valide_charge() => Assert.NotNull(FabriqueParametres.ChargerTaxeFonciere(Valide().ToJsonString(), 2025));

    [Fact]
    public void Cle_absente_ou_inconnue_est_rejetee()
    {
        foreach (var (cle, _) in Cles)
        {
            var sans = Valide();
            sans.Remove(cle);
            Assert.Contains(cle, Assert.Throws<InvalidDataException>(() => FabriqueParametres.ChargerTaxeFonciere(sans.ToJsonString(), 2025)).Message, StringComparison.Ordinal);
        }

        var inconnue = Valide();
        inconnue["autre"] = JsonNode.Parse("""{ "valeur": 1, "millesime": "x", "reference": "CGI", "dateVerification": "2026-12-02" }""");
        Assert.Contains("autre", Assert.Throws<InvalidDataException>(() => FabriqueParametres.ChargerTaxeFonciere(inconnue.ToJsonString(), 2025)).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Source_incomplete_est_rejetee()
    {
        var sansRef = Valide();
        sansRef["seuilMiseEnRecouvrement"]!["reference"] = "";
        Assert.Throws<InvalidDataException>(() => FabriqueParametres.ChargerTaxeFonciere(sansRef.ToJsonString(), 2025));
        var mauvaiseDate = Valide();
        mauvaiseDate["fraisTfpbTotal"]!["dateVerification"] = "02/12/2026";
        Assert.Throws<InvalidDataException>(() => FabriqueParametres.ChargerTaxeFonciere(mauvaiseDate.ToJsonString(), 2025));
        var mauvaisMillesime = Valide();
        mauvaisMillesime["fraisTfpbTotal"]!["millesime"] = "revenus 2024 / imposition 2025";
        Assert.Throws<InvalidDataException>(() => FabriqueParametres.ChargerTaxeFonciere(mauvaisMillesime.ToJsonString(), 2025));
    }

    [Fact]
    public void Total_different_de_la_somme_des_composantes_est_incoherent()
    {
        var o = Valide();
        o["fraisTseTotal"]!["valeur"] = 0.10;
        Assert.Throws<InvalidDataException>(() => FabriqueParametres.ChargerTaxeFonciere(o.ToJsonString(), 2025));
    }

    [Fact]
    public void Taux_hors_intervalle_ou_seuil_non_positif_est_incoherent()
    {
        var taux = Valide();
        taux["tauxAbattementArt1388"]!["valeur"] = 1.5;
        Assert.Throws<InvalidDataException>(() => FabriqueParametres.ChargerTaxeFonciere(taux.ToJsonString(), 2025));
        var seuil = Valide();
        seuil["seuilMiseEnRecouvrement"]!["valeur"] = 0;
        Assert.Throws<InvalidDataException>(() => FabriqueParametres.ChargerTaxeFonciere(seuil.ToJsonString(), 2025));
    }

    [Fact]
    public void Les_categories_de_frais_a_regrouper_doivent_avoir_le_meme_taux_total()
    {
        var o = Valide();
        o["fraisGemapiDegrevement"]!["valeur"] = 0.036;
        o["fraisGemapiAssiette"]!["valeur"] = 0.044;
        o["fraisGemapiTotal"]!["valeur"] = 0.08;
        Assert.Throws<InvalidDataException>(() => FabriqueParametres.ChargerTaxeFonciere(o.ToJsonString(), 2025));
    }
}
