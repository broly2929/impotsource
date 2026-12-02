using System.Globalization;
using System.Text.Json;
using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Golden J17 (D43) : <c>lmnp-amort-*.json</c>, exercice 2025. Deux exemples officiels (O1, O2 : BOFiP) et cinq cas construits (C1 à C5 : double calcul du verificateur-fiscal,
/// règles non sourcées V104, V105, V113). Foyers fictifs. Les montants sont comparés sans tolérance.
/// </summary>
public class GoldenAmortissementsLmnpTests
{
    private static string Dossier => Path.Combine(AppContext.BaseDirectory, "Golden", "2025");

    private static IEnumerable<string> Fichiers()
        => Directory.GetFiles(Dossier, "lmnp-amort-*.json").Select(Path.GetFileName).OfType<string>().OrderBy(f => f, StringComparer.Ordinal);

    public static IEnumerable<object[]> Cas() => Fichiers().Select(f => new object[] { f });

    private static JsonDocument Lire(string fichier) => JsonDocument.Parse(File.ReadAllText(Path.Combine(Dossier, fichier)));

    [Fact]
    public void Les_7_golden_existent_et_sont_marques()
    {
        var fichiers = Fichiers().ToList();
        Assert.Equal(7, fichiers.Count);
        foreach (var f in fichiers)
        {
            using var d = Lire(f);
            var r = d.RootElement;
            Assert.True(r.GetProperty("FoyerFictif").GetBoolean(), f);
            Assert.False(string.IsNullOrWhiteSpace(r.GetProperty("Millesime").GetString()), f);
            var nature = r.GetProperty("Nature").GetString();
            Assert.Contains(nature, new[] { "exemple officiel", "construit" });
            var source = r.GetProperty("Source").GetString()!;
            if (nature == "exemple officiel")
            {
                Assert.Contains("BOI-BIC-", source, StringComparison.Ordinal);
                Assert.Contains("§", source, StringComparison.Ordinal);
                Assert.Contains("publiée le", source, StringComparison.Ordinal);
            }
            else
            {
                Assert.Contains("double calcul du verificateur-fiscal le 2026-11-30", source, StringComparison.Ordinal);
                Assert.Contains("V105", source, StringComparison.Ordinal);
                Assert.False(string.IsNullOrWhiteSpace(r.GetProperty("Calcul").GetString()), f);
            }
        }

        Assert.Equal(2, fichiers.Count(f => f.Contains("-O", StringComparison.Ordinal)));
    }

    [Theory]
    [MemberData(nameof(Cas))]
    public void Le_moteur_reproduit_le_golden(string fichier)
    {
        using var doc = Lire(fichier);
        var racine = doc.RootElement;
        var option = Enum.Parse<OptionFraisAcquisition>(racine.GetProperty("OptionFraisAcquisition").GetString()!);
        var biens = racine.GetProperty("Biens").EnumerateArray().Select(Bien).ToList();
        var r = CalculAmortissementsLmnp.Calculer(biens, option, racine.GetProperty("Exercice").GetInt32());
        var attendu = racine.GetProperty("Attendu");

        if (attendu.TryGetProperty("Immobilisations", out var liste))
        {
            var calcules = r.Biens.SelectMany(b => b.Immobilisations).ToList();
            var attendues = liste.EnumerateArray().ToList();
            Assert.Equal(attendues.Count, calcules.Count);
            for (var i = 0; i < attendues.Count; i++)
            {
                var a = attendues[i];
                var c = calcules[i];
                Assert.Equal(Dec(a, "Base"), c.Base);
                Assert.Equal(Dec(a, "Jours"), c.Jours);
                Assert.Equal(Dec(a, "CumulDebut"), c.CumulDebut);
                Assert.Equal(Dec(a, "Dotation"), c.Dotation);
                Assert.Equal(Dec(a, "CumulFin"), c.CumulFin);
                Assert.Equal(Dec(a, "Vnc"), c.Vnc);
                if (a.TryGetProperty("FraisIncorpores", out _))
                {
                    Assert.Equal(Dec(a, "FraisIncorpores"), c.FraisIncorpores);
                }
            }
        }

        if (attendu.TryGetProperty("VncSorties", out var vnc))
        {
            Assert.Equal(vnc.GetDecimal(), r.VncSorties);
        }

        if (attendu.TryGetProperty("FraisPassesEnCharge", out var frais))
        {
            Assert.Equal(frais.GetDecimal(), r.FraisPassesEnCharge);
        }

        if (attendu.TryGetProperty("Totaux", out var totaux))
        {
            Assert.Equal(Ligne(totaux, "Terrains"), r.Totaux.Terrains);
            Assert.Equal(Ligne(totaux, "Constructions"), r.Totaux.Constructions);
            Assert.Equal(Ligne(totaux, "Agencements"), r.Totaux.Agencements);
            Assert.Equal(Ligne(totaux, "AutresImmobilisationsCorporelles"), r.Totaux.AutresImmobilisationsCorporelles);
            Assert.Equal(Ligne(totaux, "Total"), r.Totaux.Total);
        }
    }

    private static decimal Dec(JsonElement e, string nom) => e.GetProperty(nom).GetDecimal();

    private static LigneImmobilisations2033C Ligne(JsonElement totaux, string nom)
    {
        var l = totaux.GetProperty(nom);
        return new LigneImmobilisations2033C(
            Dec(l, "BrutDebut"), Dec(l, "Augmentations"), Dec(l, "Diminutions"), Dec(l, "BrutFin"),
            Dec(l, "AmortDebut"), Dec(l, "Dotations"), Dec(l, "AmortDiminutions"), Dec(l, "AmortFin"));
    }

    private static DateOnly Date(string s) => DateOnly.ParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static BienMeuble Bien(JsonElement b)
        => new(
            b.GetProperty("Identifiant").GetString()!, b.GetProperty("Libelle").GetString()!, Enum.Parse<TitulaireLmnp>(b.GetProperty("Titulaire").GetString()!),
            Dec(b, "FraisAcquisition"), b.GetProperty("Immobilisations").EnumerateArray().Select(Immo).ToList());

    private static Immobilisation Immo(JsonElement i)
    {
        var duree = i.GetProperty("DureeAnnees");
        var sortie = i.GetProperty("Sortie");
        return new Immobilisation(
            i.GetProperty("Libelle").GetString()!, Enum.Parse<NatureImmobilisation>(i.GetProperty("Nature").GetString()!), Dec(i, "ValeurOrigine"),
            duree.ValueKind == JsonValueKind.Null ? null : duree.GetInt32(), Date(i.GetProperty("MiseEnService").GetString()!),
            sortie.ValueKind == JsonValueKind.Null ? null : Date(sortie.GetString()!));
    }
}
