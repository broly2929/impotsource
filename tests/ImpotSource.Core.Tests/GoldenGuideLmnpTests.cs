using System.Text.Json;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Jeux de test « construits, guide » G1, G2 et G3 (D44, J22), puis G4 (D46, J23d) : les exemples chiffrés de <c>docs/guide/guide-lmnp.md</c>, sur foyers fictifs, avec un second calcul indépendant du
/// verificateur-fiscal (2026-12-01). Ce ne sont pas des golden officiels. Dossier <c>Golden/Guide</c>, hors des contrôles d'effectif de <c>Golden/2025</c> (lmnp-res-*).
/// G2 est l'exercice 2026 : le moteur pur ne dépend pas du millésime pour ce calcul ; l'application ne calcule que 2025 (D1), l'exemple est une transposition de test.
/// </summary>
public class GoldenGuideLmnpTests
{
    private static string Dossier => Path.Combine(AppContext.BaseDirectory, "Golden", "Guide");

    public static IEnumerable<object[]> Cas() => new[] { "G1", "G2", "G3", "G4" }.Select(c => new object[] { $"lmnp-guide-{c}.json" });

    [Theory]
    [MemberData(nameof(Cas))]
    public void Le_jeu_guide_existe_est_fictif_et_sourcee(string fichier)
    {
        var chemin = Path.Combine(Dossier, fichier);
        Assert.True(File.Exists(chemin), chemin);
        using var d = JsonDocument.Parse(File.ReadAllText(chemin));
        var r = d.RootElement;
        Assert.True(r.GetProperty("FoyerFictif").GetBoolean());
        Assert.Equal("construit, guide", r.GetProperty("Nature").GetString());
        var source = r.GetProperty("Source").GetString()!;
        // G1 à G3 (D44, second calcul du 2026-12-01) : liste inchangée. G4 (D46, J23d, second calcul du 2026-12-02) : aucun frais incorporé, donc ni V113 ; V110 et V131 en plus.
        var attendus = fichier.Contains("G4", StringComparison.Ordinal)
            ? new[] { "docs/guide/guide-lmnp.md", "D44", "D46", "CGI art. 39 C II", "BOI-BIC-AMT-20-40-10", "V105", "V110", "V119", "V131", "2026-12-02" }
            : new[] { "docs/guide/guide-lmnp.md", "D44", "CGI art. 39 C II", "BOI-BIC-AMT-20-40-10", "V105", "V113", "V119", "2026-12-01" };
        foreach (var attendu in attendus)
        {
            Assert.Contains(attendu, source, StringComparison.Ordinal);
        }

        Assert.False(string.IsNullOrWhiteSpace(r.GetProperty("Calcul").GetString()));
    }

    [Theory]
    [MemberData(nameof(Cas))]
    public void Le_moteur_reproduit_le_jeu_guide(string fichier)
    {
        var chemin = Path.Combine(Dossier, fichier);
        var resultat = GoldenResultatLmnpTests.Verifier(chemin);

        // Second calcul indépendant du verificateur-fiscal (2026-12-01) : valeurs données avec leur précision (6 ou 2 décimales), comparées au résultat du moteur arrondi à cette précision.
        using var doc = JsonDocument.Parse(File.ReadAllText(chemin));
        var second = doc.RootElement.GetProperty("SecondCalcul");
        var bien = resultat.Biens[0];
        var moteur = new Dictionary<string, decimal>
        {
            ["ResultatFiscalArrondi"] = resultat.Liasses[0].Arrondies.ResultatFiscal,
            ["Plafond"] = bien.Plafond,
            ["DifferesImputes"] = bien.TotalDifferesImputes,
            ["StockFin"] = bien.Suivi.TotalStockFin,
            ["Dotation"] = bien.Dotation,
            ["DiffereExercice"] = bien.DiffereExercice,
            ["CumulPratique"] = bien.CumulPratique,
            ["CumulAdmis"] = bien.CumulAdmis,
        };
        foreach (var obligatoire in new[] { "Dotation", "Plafond", "DifferesImputes", "StockFin", "ResultatFiscalArrondi", "CumulPratique", "CumulAdmis" })
        {
            Assert.True(second.TryGetProperty(obligatoire, out _), $"{fichier} : champ du second calcul manquant : {obligatoire}");
        }

        foreach (var champ in second.EnumerateObject())
        {
            var attendu = champ.Value.GetDecimal();
            Assert.Equal(attendu, Math.Round(moteur[champ.Name], (int)((decimal.GetBits(attendu)[3] >> 16) & 0xFF), MidpointRounding.AwayFromZero));
        }
    }
}
