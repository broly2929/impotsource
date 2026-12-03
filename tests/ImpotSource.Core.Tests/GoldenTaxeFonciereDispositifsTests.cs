using System.Globalization;
using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Golden des dispositifs personnels de la taxe foncière (jalon J27, D49) : <c>tfp-*.json</c>, millésime revenus 2025 / imposition 2026 (taxe foncière 2026). Aucun exemple officiel ni simulateur officiel : cas construits
/// (un par dispositif et par seuil, limite incluse comprise) sur l'avis fictif de base X, avec leur calcul détaillé écrit et leur champ « SecondCalcul ». Foyers fictifs. Montants comparés sans tolérance.
/// Les golden <c>tf-*</c> (J25) sont lus par <see cref="GoldenTaxeFonciereTests"/> et ne sont pas touchés.
/// </summary>
public class GoldenTaxeFonciereDispositifsTests
{
    /// <summary>
    /// Tant que vrai, un second calcul « en attente » est admis (second calcul indépendant du verificateur-fiscal à venir) ; à passer à faux dès qu'il est rempli dans tous les fichiers :
    /// la validation exigera alors « verificateur-fiscal, AAAA-MM-JJ : … » comme pour les golden tf-*.
    /// </summary>
    internal const bool SecondCalculEnAttenteAdmis = false;

    private static string Dossier => Path.Combine(AppContext.BaseDirectory, "Golden", "2025");

    private static IEnumerable<string> Fichiers()
        => Directory.GetFiles(Dossier, "tfp-*.json").Select(Path.GetFileName).OfType<string>().OrderBy(f => f, StringComparer.Ordinal);

    public static IEnumerable<object[]> Cas() => Fichiers().Select(f => new object[] { f });

    private static JsonDocument Lire(string fichier) => JsonDocument.Parse(File.ReadAllText(Path.Combine(Dossier, fichier)));

    internal static void ValiderSecondCalcul(string? second, bool attenteAdmise, string nom)
    {
        Assert.False(string.IsNullOrWhiteSpace(second), nom + " : \"SecondCalcul\" obligatoire");
        if (second!.StartsWith("en attente", StringComparison.Ordinal))
        {
            Assert.True(attenteAdmise, nom + " : second calcul encore en attente");
            return;
        }

        Assert.StartsWith("verificateur-fiscal, ", second, StringComparison.Ordinal);
        Assert.Matches(@"^verificateur-fiscal, \d{4}-\d{2}-\d{2} : ", second);
    }

    internal static void ValiderEnTete(JsonElement r, string nom)
    {
        Assert.True(r.TryGetProperty("FoyerFictif", out var fictif) && fictif.ValueKind == JsonValueKind.True, nom + " : \"FoyerFictif\": true obligatoire");
        Assert.True(r.TryGetProperty("Source", out var source) && source.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(source.GetString()), nom + " : \"Source\" obligatoire");
        Assert.Equal("revenus 2025 / imposition 2026 (taxe foncière 2026)", r.GetProperty("Millesime").GetString());
        Assert.Equal("construit", r.GetProperty("Nature").GetString());
        Assert.StartsWith("cas construit (D47, D49)", source.GetString()!, StringComparison.Ordinal);
        Assert.False(string.IsNullOrWhiteSpace(r.GetProperty("Calcul").GetString()), nom + " : calcul détaillé");
        Assert.NotEmpty(r.GetProperty("References").EnumerateArray());
        Assert.Contains(r.GetProperty("Vxx").EnumerateArray().Select(v => v.GetString()), v => v == "V132");
        ValiderSecondCalcul(r.GetProperty("SecondCalcul").GetString(), SecondCalculEnAttenteAdmis, nom);
    }

    [Fact]
    public void Les_31_golden_existent_et_sont_marques_fictifs_avec_un_golden_par_dispositif_et_par_seuil()
    {
        var fichiers = Fichiers().ToList();
        Assert.Equal(31, fichiers.Count);
        foreach (var f in fichiers)
        {
            using var d = Lire(f);
            ValiderEnTete(d.RootElement, f);
        }

        foreach (var attendu in new[]
        {
            "E1", "E2", "E3", "E3a", "E3b", "S1391-12792", "S1391-12793", "S1391-12794", "B1-12792", "B1-12793", "B1-12794", "B2-23040", "B2-23041", "B2-23042", "B3", "A75",
            "M1", "M2", "M3", "M4", "M3B", "V138", "V140", "V141a", "V141b", "V142", "V143", "V144a", "V144b", "R1", "B65",
        })
        {
            Assert.Contains(fichiers, f => f.StartsWith($"tfp-{attendu}-", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void Un_golden_sans_FoyerFictif_true_sans_Source_ou_sans_second_calcul_est_refuse()
    {
        using var ok = JsonDocument.Parse(Valide());
        ValiderEnTete(ok.RootElement, "ok");
        using var sans = JsonDocument.Parse(Valide().Replace("\"FoyerFictif\": true,", string.Empty, StringComparison.Ordinal));
        Assert.ThrowsAny<Exception>(() => ValiderEnTete(sans.RootElement, "sans"));
        using var faux = JsonDocument.Parse(Valide().Replace("\"FoyerFictif\": true", "\"FoyerFictif\": false", StringComparison.Ordinal));
        Assert.ThrowsAny<Exception>(() => ValiderEnTete(faux.RootElement, "faux"));
        using var vide = JsonDocument.Parse(Valide().Replace("cas construit (D47, D49) : x", "  ", StringComparison.Ordinal));
        Assert.ThrowsAny<Exception>(() => ValiderEnTete(vide.RootElement, "vide"));
        using var sansSecond = JsonDocument.Parse(Valide().Replace("\"SecondCalcul\": \"verificateur-fiscal, 2026-12-03 : x\"", "\"SecondCalcul\": \"\"", StringComparison.Ordinal));
        Assert.ThrowsAny<Exception>(() => ValiderEnTete(sansSecond.RootElement, "sans second"));
    }

    [Fact]
    public void Le_second_calcul_en_attente_n_est_admis_que_tant_que_la_constante_l_autorise()
    {
        ValiderSecondCalcul("en attente (second calcul indépendant du verificateur-fiscal)", true, "attente");
        Assert.ThrowsAny<Exception>(() => ValiderSecondCalcul("en attente (second calcul indépendant du verificateur-fiscal)", false, "attente"));
        ValiderSecondCalcul("verificateur-fiscal, 2026-12-04 : second calcul identique", false, "rempli");
        Assert.ThrowsAny<Exception>(() => ValiderSecondCalcul("fait par moi", false, "libre"));
        Assert.ThrowsAny<Exception>(() => ValiderSecondCalcul(null, true, "nul"));
    }

    private static string Valide() => """
        {
          "FoyerFictif": true,
          "Millesime": "revenus 2025 / imposition 2026 (taxe foncière 2026)",
          "Nature": "construit",
          "Source": "cas construit (D47, D49) : x",
          "Calcul": "c",
          "References": ["r"],
          "Vxx": ["V132"],
          "SecondCalcul": "verificateur-fiscal, 2026-12-03 : x"
        }
        """;

    private static decimal? Nombre(JsonElement e, string nom) => e.TryGetProperty(nom, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDecimal() : null;

    private static AvisTaxeFonciere Avis(JsonElement e)
    {
        var lignes = e.GetProperty("Collectivites").EnumerateArray()
            .Select(c => new LigneCollectiviteTaxeFonciere(Enum.Parse<CollectiviteTaxeFonciere>(c.GetProperty("Collectivite").GetString()!), c.GetProperty("Base").GetDecimal(), c.GetProperty("TauxPourcent").GetDecimal()))
            .ToList();
        TeomTaxeFonciere? teom = e.TryGetProperty("Teom", out var t) ? new TeomTaxeFonciere(t.GetProperty("TauxPourcent").GetDecimal()) : null;
        return new AvisTaxeFonciere(e.GetProperty("RevenuNet1388").GetDecimal(), lignes, teom);
    }

    private static SituationTaxeFonciere Situation(JsonElement s)
    {
        DateOnly? naissance = s.TryGetProperty("DateNaissance", out var n) ? DateOnly.ParseExact(n.GetString()!, "yyyy-MM-dd", CultureInfo.InvariantCulture) : null;
        MaintienTaxeFonciere? maintien = s.TryGetProperty("Maintien", out var m)
            ? new MaintienTaxeFonciere(Enum.Parse<OrigineMaintienTaxeFonciere>(m.GetProperty("Origine").GetString()!), m.GetProperty("DerniereAnneeExoneration").GetInt32())
            : null;
        return new SituationTaxeFonciere(
            naissance, s.TryGetProperty("TitulaireAspaOuAsi", out var a) && a.GetBoolean(), s.TryGetProperty("TitulaireAah", out var h) && h.GetBoolean(),
            Enum.Parse<OccupationTaxeFonciere>(s.GetProperty("Occupation").GetString()!), maintien, Nombre(s, "QuotePartPourcent"), Nombre(s, "Rfr"), Nombre(s, "Parts"));
    }

    [Theory]
    [MemberData(nameof(Cas))]
    public void Le_moteur_reproduit_le_golden(string fichier)
    {
        using var doc = Lire(fichier);
        var racine = doc.RootElement;
        var entrees = racine.GetProperty("Entrees");
        var attendu = racine.GetProperty("Attendu");
        var r = CalculTaxeFonciere.Calculer(Avis(entrees), FabriqueParametres.TaxeFonciere(2025), Situation(entrees.GetProperty("Situation")), FabriqueParametres.DispositifsTaxeFonciere(2025));

        var lignes = attendu.GetProperty("Lignes").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetDecimal(), StringComparer.Ordinal);
        Assert.Equal(lignes.Keys.OrderBy(k => k, StringComparer.Ordinal), r.Lignes.Select(l => l.Code).OrderBy(k => k, StringComparer.Ordinal));
        foreach (var (code, valeur) in lignes)
        {
            Assert.True(valeur == r.Ligne(code).Recalcul, $"{fichier} {code} : attendu {valeur}, obtenu {r.Ligne(code).Recalcul}");
        }

        Assert.Equal(attendu.GetProperty("TotalAvantDispositifs").GetDecimal(), r.TotalAvantDispositifs);
        Assert.Equal(attendu.GetProperty("Exoneration").GetDecimal(), r.Exoneration);
        Assert.Equal(attendu.GetProperty("Degrevement").GetDecimal(), r.Degrevement);
        Assert.Equal(attendu.GetProperty("TotalCotisations").GetDecimal(), r.TotalCotisations);
        Assert.Equal(attendu.GetProperty("TotalFrais").GetDecimal(), r.TotalFrais);
        Assert.Equal(attendu.GetProperty("Total").GetDecimal(), r.Total);
        Assert.Equal(attendu.GetProperty("MontantAPayer").GetDecimal(), r.MontantAPayer);
        Assert.Equal(attendu.GetProperty("NonMisEnRecouvrement").GetBoolean(), r.NonMisEnRecouvrement);

        var statuts = attendu.GetProperty("Dispositifs").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetBoolean(), StringComparer.Ordinal);
        Assert.Equal(statuts.OrderBy(k => k.Key, StringComparer.Ordinal), r.Dispositifs.ToDictionary(d => d.Code, d => d.Applique, StringComparer.Ordinal).OrderBy(k => k.Key, StringComparer.Ordinal));
        Assert.Equal(
            attendu.GetProperty("Mentions").EnumerateArray().Select(x => x.GetString()).OrderBy(x => x, StringComparer.Ordinal),
            r.Mentions.Select(x => x.Code).OrderBy(x => x, StringComparer.Ordinal));
    }
}
