using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Golden de la taxe foncière (jalon J25, D47) : <c>tf-*.json</c>, millésime revenus 2025 / imposition 2026 (taxe foncière 2026). Aucun exemple officiel ni simulateur officiel : onze cas construits (C1 à C11) et deux
/// avis fictifs reconstitués (A1 conforme, A2 avec un écart de 1 €), chacun avec son calcul détaillé écrit et son champ « SecondCalcul » (second calcul indépendant du verificateur-fiscal). Foyers fictifs.
/// Un golden sans <c>"FoyerFictif": true</c> ou sans « Source » est refusé. Les montants sont comparés sans tolérance.
/// </summary>
public class GoldenTaxeFonciereTests
{
    private static string Dossier => Path.Combine(AppContext.BaseDirectory, "Golden", "2025");

    private static IEnumerable<string> Fichiers()
        => Directory.GetFiles(Dossier, "tf-*.json").Select(Path.GetFileName).OfType<string>().OrderBy(f => f, StringComparer.Ordinal);

    public static IEnumerable<object[]> Cas() => Fichiers().Select(f => new object[] { f });

    private static JsonDocument Lire(string fichier) => JsonDocument.Parse(File.ReadAllText(Path.Combine(Dossier, fichier)));

    /// <summary>Contrôle d'en-tête d'un golden de taxe foncière : foyer fictif, millésime, nature, source explicite, calcul détaillé, références, Vxx et second calcul.</summary>
    internal static void ValiderEnTete(JsonElement r, string nom)
    {
        Assert.True(r.TryGetProperty("FoyerFictif", out var fictif) && fictif.ValueKind == JsonValueKind.True, nom + " : \"FoyerFictif\": true obligatoire");
        Assert.True(r.TryGetProperty("Source", out var source) && source.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(source.GetString()), nom + " : \"Source\" obligatoire");
        Assert.Equal("revenus 2025 / imposition 2026 (taxe foncière 2026)", r.GetProperty("Millesime").GetString());
        var nature = r.GetProperty("Nature").GetString();
        Assert.Contains(nature, new[] { "construit", "avis fictif reconstitué" });
        Assert.StartsWith(nature == "construit" ? "cas construit (D47)" : "avis fictif reconstitué (D47)", source.GetString()!, StringComparison.Ordinal);
        Assert.False(string.IsNullOrWhiteSpace(r.GetProperty("Calcul").GetString()), nom + " : calcul détaillé");
        Assert.NotEmpty(r.GetProperty("References").EnumerateArray());
        Assert.Contains(r.GetProperty("Vxx").EnumerateArray().Select(v => v.GetString()), v => v == "V132");
        var second = r.GetProperty("SecondCalcul").GetString();
        Assert.False(string.IsNullOrWhiteSpace(second), nom + " : \"SecondCalcul\" obligatoire");
        Assert.StartsWith("verificateur-fiscal, ", second, StringComparison.Ordinal);
        Assert.Matches(@"\d{4}-\d{2}-\d{2}", second);
        Assert.DoesNotContain("en attente", second, StringComparison.Ordinal);
    }

    [Fact]
    public void Les_13_golden_existent_onze_construits_et_deux_avis_fictifs_marques_fictifs()
    {
        var fichiers = Fichiers().ToList();
        Assert.Equal(13, fichiers.Count);
        foreach (var f in fichiers)
        {
            using var d = Lire(f);
            ValiderEnTete(d.RootElement, f);
        }

        Assert.Equal(11, fichiers.Count(f => Lire(f).RootElement.GetProperty("Nature").GetString() == "construit"));
        Assert.Equal(2, fichiers.Count(f => Lire(f).RootElement.GetProperty("Nature").GetString() == "avis fictif reconstitué"));
        foreach (var attendu in new[] { "C1", "C2", "C3", "C4", "C5", "C6", "C7", "C8", "C9", "C10", "C11", "A1", "A2" })
        {
            Assert.Contains(fichiers, f => f.StartsWith($"tf-{attendu}-", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void Un_golden_sans_FoyerFictif_true_est_refuse()
    {
        using var sans = JsonDocument.Parse(Valide().Replace("\"FoyerFictif\": true,", string.Empty, StringComparison.Ordinal));
        Assert.ThrowsAny<Exception>(() => ValiderEnTete(sans.RootElement, "sans"));
        using var faux = JsonDocument.Parse(Valide().Replace("\"FoyerFictif\": true", "\"FoyerFictif\": false", StringComparison.Ordinal));
        Assert.ThrowsAny<Exception>(() => ValiderEnTete(faux.RootElement, "faux"));
        using var ok = JsonDocument.Parse(Valide());
        ValiderEnTete(ok.RootElement, "ok");
    }

    [Fact]
    public void Un_golden_sans_Source_ou_avec_Source_vide_est_refuse()
    {
        using var sans = JsonDocument.Parse(Valide().Replace("\"Source\": \"cas construit (D47) : x\",", string.Empty, StringComparison.Ordinal));
        Assert.ThrowsAny<Exception>(() => ValiderEnTete(sans.RootElement, "sans"));
        using var vide = JsonDocument.Parse(Valide().Replace("cas construit (D47) : x", "  ", StringComparison.Ordinal));
        Assert.ThrowsAny<Exception>(() => ValiderEnTete(vide.RootElement, "vide"));
    }

    private static string Valide() => """
        {
          "FoyerFictif": true,
          "Millesime": "revenus 2025 / imposition 2026 (taxe foncière 2026)",
          "Nature": "construit",
          "Source": "cas construit (D47) : x",
          "Calcul": "c",
          "References": ["r"],
          "Vxx": ["V132"],
          "SecondCalcul": "verificateur-fiscal, 2026-12-02 : x"
        }
        """;

    private static decimal? Montant(JsonElement e, string nom) => e.TryGetProperty(nom, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDecimal() : null;

    private static AvisTaxeFonciere Avis(JsonElement e)
    {
        var lignes = e.GetProperty("Collectivites").EnumerateArray()
            .Select(c => new LigneCollectiviteTaxeFonciere(Enum.Parse<CollectiviteTaxeFonciere>(c.GetProperty("Collectivite").GetString()!), c.GetProperty("Base").GetDecimal(), c.GetProperty("TauxPourcent").GetDecimal(), Montant(c, "CotisationAvis")))
            .ToList();
        TeomTaxeFonciere? teom = e.TryGetProperty("Teom", out var t)
            ? new TeomTaxeFonciere(t.GetProperty("TauxPourcent").GetDecimal(), Montant(t, "PartIncitative"), t.TryGetProperty("CinqPremieresAnnees", out var c5) && c5.GetBoolean(), Montant(t, "BaseAvis"), Montant(t, "CotisationAvis"))
            : null;
        FraisAvisTaxeFonciere? frais = e.TryGetProperty("FraisAvis", out var f)
            ? new FraisAvisTaxeFonciere(Montant(f, "TfpbEtGemapi"), Montant(f, "SyndicatsEtTaxeIdf"), Montant(f, "Tse"), Montant(f, "Teom"))
            : null;
        return new AvisTaxeFonciere(e.GetProperty("RevenuNet1388").GetDecimal(), lignes, teom, frais, Montant(e, "TotalAvis"), Montant(e, "MontantAPayerAvis"));
    }

    [Theory]
    [MemberData(nameof(Cas))]
    public void Le_moteur_reproduit_le_golden(string fichier)
    {
        using var doc = Lire(fichier);
        var racine = doc.RootElement;
        var attendu = racine.GetProperty("Attendu");
        var r = CalculTaxeFonciere.Calculer(Avis(racine.GetProperty("Entrees")), FabriqueParametres.TaxeFonciere(2025));

        var lignes = attendu.GetProperty("Lignes").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetDecimal(), StringComparer.Ordinal);
        Assert.Equal(lignes.Keys.OrderBy(k => k, StringComparer.Ordinal), r.Lignes.Select(l => l.Code).OrderBy(k => k, StringComparer.Ordinal));
        foreach (var (code, valeur) in lignes)
        {
            Assert.True(valeur == r.Ligne(code).Recalcul, $"{fichier} {code} : attendu {valeur}, obtenu {r.Ligne(code).Recalcul}");
        }

        var ecarts = attendu.GetProperty("Ecarts").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetDecimal(), StringComparer.Ordinal);
        Assert.Equal(ecarts.Keys.OrderBy(k => k, StringComparer.Ordinal), r.Lignes.Where(l => l.Ecart.HasValue).Select(l => l.Code).OrderBy(k => k, StringComparer.Ordinal));
        foreach (var (code, valeur) in ecarts)
        {
            Assert.True(valeur == r.Ligne(code).Ecart, $"{fichier} écart {code} : attendu {valeur}, obtenu {r.Ligne(code).Ecart}");
            Assert.Equal(valeur == 0m, r.Ligne(code).Conforme);
        }

        Assert.Equal(attendu.GetProperty("TotalCotisations").GetDecimal(), r.TotalCotisations);
        Assert.Equal(attendu.GetProperty("TotalFrais").GetDecimal(), r.TotalFrais);
        Assert.Equal(attendu.GetProperty("Total").GetDecimal(), r.Total);
        Assert.Equal(attendu.GetProperty("MontantAPayer").GetDecimal(), r.MontantAPayer);
        Assert.Equal(attendu.GetProperty("NonMisEnRecouvrement").GetBoolean(), r.NonMisEnRecouvrement);
        Assert.Equal(attendu.GetProperty("TotalFraisAlternatif").GetDecimal(), r.TotalFraisAlternatif);
        Assert.Equal(attendu.GetProperty("TotalAlternatif").GetDecimal(), r.TotalAlternatif);
        Assert.Equal(attendu.GetProperty("EcartGlobal").GetDecimal(), r.EcartGlobal);
        var conforme = attendu.GetProperty("Conforme");
        Assert.Equal(conforme.ValueKind == JsonValueKind.Null ? null : conforme.GetBoolean(), r.Conforme);
    }
}
