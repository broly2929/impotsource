using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Regles.Tests;

/// <summary>Valeurs et sources des paramètres 2025 de la location meublée non professionnelle (jalon J15, D42).</summary>
public class LmnpParametresTests
{
    private static readonly Regex FormatDate = new(@"^\d{4}-\d{2}-\d{2}$", RegexOptions.CultureInvariant);
    private const string Mill = "revenus 2025 / imposition 2026";

    private static void SourceComplete(string nom, ParametreFiscal v, params string[] fragments)
    {
        Assert.Equal(Mill, v.Source.Millesime);
        Assert.False(string.IsNullOrWhiteSpace(v.Source.Reference), nom);
        Assert.Matches(FormatDate, v.Source.DateVerification);
        Assert.Equal("2026-11-29", v.Source.DateVerification);
        foreach (var f in fragments)
        {
            Assert.Contains(f, v.Source.Reference, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Valeurs_et_sources_2025()
    {
        var p = FabriqueParametres.Lmnp(2025);
        Assert.Equal(2025, p.AnneeRevenus);
        Assert.Equal(77_700m, p.SeuilMicroRecettes.Valeur);
        Assert.Equal(15_000m, p.SeuilMicroTourismeNonClasse.Valeur);
        Assert.Equal(0.50m, p.TauxAbattement50.Valeur);
        Assert.Equal(0.30m, p.TauxAbattement30.Valeur);
        Assert.Equal(305m, p.MinimumAbattement.Valeur);
        Assert.Equal(23_000m, p.SeuilLmp.Valeur);
        Assert.Equal(10m, p.DureeReportAnnees.Valeur);
        SourceComplete("seuil", p.SeuilMicroRecettes, "CGI art. 50-0, 1, 2°", "LEGIARTI000051219252");
        SourceComplete("seuil15", p.SeuilMicroTourismeNonClasse, "CGI art. 50-0, 1, 1° bis");
        SourceComplete("t50", p.TauxAbattement50, "CGI art. 50-0, 1, 6e alinéa", "loi n° 2024-1039", "art. 7");
        SourceComplete("t30", p.TauxAbattement30, "CGI art. 50-0, 1, 6e alinéa", "loi n° 2024-1039");
        SourceComplete("min", p.MinimumAbattement, "CGI art. 50-0, 1");
        SourceComplete("lmp", p.SeuilLmp, "CGI art. 155 IV 2", "LEGIARTI000041468265");
        SourceComplete("report", p.DureeReportAnnees, "CGI art. 156 I 1° ter", "LEGIARTI000051765216");
    }

    [Fact]
    public void Le_seuil_des_cotisations_sociales_des_loueurs_en_meuble_est_distinct_du_seuil_LMP_et_source()
    {
        var p = FabriqueParametres.Lmnp(2025);
        var v = p.SeuilCotisationsSociales;
        Assert.Equal(23_000m, v.Valeur);
        Assert.Equal(Mill, v.Source.Millesime);
        Assert.Equal("2026-11-30", v.Source.DateVerification);
        Assert.Contains("CSS art. L. 611-1, 6°", v.Source.Reference, StringComparison.Ordinal);
        Assert.Contains("LEGIARTI000042683852", v.Source.Reference, StringComparison.Ordinal);
        Assert.Contains("2025-12-31", v.Source.Reference, StringComparison.Ordinal);
        Assert.NotSame(p.SeuilLmp, v);
        Assert.StartsWith("CSS art. L. 611-1, 6°", v.Source.Reference, StringComparison.Ordinal);
    }

    [Fact]
    public void Les_parametres_de_categories_et_du_foyer_portent_les_parametres_LMNP()
    {
        Assert.NotNull(FabriqueParametres.Categories(2025).Lmnp);
        Assert.NotNull(FabriqueParametres.Foyer(2025).Categories.Lmnp);
    }

    [Fact]
    public void Taux_de_prelevements_sociaux_reutilises_18_6_pour_cent()
    {
        var ps = FabriqueParametres.PrelevementsSociaux(2025);
        Assert.Equal(0.186m, ps.TauxCsgPatrimoine.Valeur + ps.TauxCrds.Valeur + ps.TauxSolidarite.Valeur);
    }

    [Fact]
    public void Millesime_sans_parametres_LMNP_leve_ArgumentOutOfRange() => Assert.Throws<ArgumentOutOfRangeException>(() => FabriqueParametres.Lmnp(1999));

    private static JsonObject Valide()
    {
        var o = new JsonObject();
        foreach (var (cle, valeur) in new[]
        {
            ("seuilMicroBic", "77700"), ("seuilMicroTourismeNonClasse", "15000"), ("tauxAbattementMicroBic50", "0.50"),
            ("tauxAbattementMicroBic30", "0.30"), ("minimumAbattementMicroBic", "305"), ("seuilLmp", "23000"), ("dureeReportDeficits", "10"), ("seuilCotisationsSocialesLoueursMeubles", "23000"),
        })
        {
            o[cle] = JsonNode.Parse($$"""{ "valeur": {{valeur}}, "millesime": "{{Mill}}", "reference": "CGI", "dateVerification": "2026-11-29" }""");
        }

        return o;
    }

    [Fact]
    public void Le_seuil_des_cotisations_sociales_absent_ou_nul_est_rejete()
    {
        var sans = Valide();
        sans.Remove("seuilCotisationsSocialesLoueursMeubles");
        Assert.Contains("seuilCotisationsSocialesLoueursMeubles", Assert.Throws<InvalidDataException>(() => FabriqueParametres.ChargerLmnp(sans.ToJsonString(), 2025)).Message, StringComparison.Ordinal);
        var nul = Valide();
        nul["seuilCotisationsSocialesLoueursMeubles"]!["valeur"] = 0;
        Assert.Throws<InvalidDataException>(() => FabriqueParametres.ChargerLmnp(nul.ToJsonString(), 2025));
    }

    [Fact]
    public void Fichier_valide_charge() => Assert.NotNull(FabriqueParametres.ChargerLmnp(Valide().ToJsonString(), 2025));

    [Fact]
    public void Cle_absente_ou_inconnue_est_rejetee()
    {
        var sans = Valide();
        sans.Remove("seuilLmp");
        Assert.Contains("seuilLmp", Assert.Throws<InvalidDataException>(() => FabriqueParametres.ChargerLmnp(sans.ToJsonString(), 2025)).Message, StringComparison.Ordinal);
        var inconnue = Valide();
        inconnue["autre"] = JsonNode.Parse("""{ "valeur": 1, "millesime": "revenus 2025 / imposition 2026", "reference": "CGI", "dateVerification": "2026-11-29" }""");
        Assert.Contains("autre", Assert.Throws<InvalidDataException>(() => FabriqueParametres.ChargerLmnp(inconnue.ToJsonString(), 2025)).Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Taux_hors_intervalle_ou_seuil_negatif_est_incoherent()
    {
        var taux = Valide();
        taux["tauxAbattementMicroBic50"]!["valeur"] = 1.5;
        Assert.Throws<InvalidDataException>(() => FabriqueParametres.ChargerLmnp(taux.ToJsonString(), 2025));
        var seuil = Valide();
        seuil["seuilLmp"]!["valeur"] = 0;
        Assert.Throws<InvalidDataException>(() => FabriqueParametres.ChargerLmnp(seuil.ToJsonString(), 2025));
    }
}
