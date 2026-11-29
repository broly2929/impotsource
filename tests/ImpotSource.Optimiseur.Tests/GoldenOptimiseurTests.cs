using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Core.Tests;
using ImpotSource.Optimiseur;

namespace ImpotSource.Optimiseur.Tests;

/// <summary>
/// Confrontation, sans tolérance, des sorties de l'optimiseur aux résultats du simulateur officiel (golden <c>simulateur-j9-*.json</c>, campagne J9) :
/// pour chaque golden, l'optimiseur est lancé sur la situation saisie de son cas « Base » et la variante ou le point d'effet marginal « Variante » est comparé
/// aux champs de la page : impôt net (IINETIR), prélèvements sociaux (NAPCRP / PSNET, dus à partir du seuil de mise en recouvrement), RFR (REVKIRE),
/// taux de foyer (RASTXFOYER), total payé (IINET − IREST) et écart avec la situation saisie.
/// Valable seulement pour des golden sans 8HV, 8HW ni 8HX (aucun PAS ni acompte saisi) : IINET − IREST y vaut exactement l'impôt dû plus les prélèvements sociaux dus.
/// </summary>
public class GoldenOptimiseurTests
{
    private static readonly string Dossier = Path.Combine(AppContext.BaseDirectory, "Golden");

    public static IEnumerable<object[]> Fichiers() =>
        Directory.GetFiles(Dossier, "simulateur-j9-*.json").Select(Path.GetFileName).OfType<string>().OrderBy(f => f, StringComparer.Ordinal).Select(f => new object[] { f });

    private static JsonElement Lire(string fichier) => JsonDocument.Parse(File.ReadAllText(Path.Combine(Dossier, fichier))).RootElement;

    private static decimal Champ(JsonElement resultat, string nom) => resultat.TryGetProperty(nom, out var v) ? v.GetDecimal() : 0m;

    private static decimal Ps(JsonElement resultat) =>
        Math.Max(Champ(resultat, "NAPCRP"), Champ(resultat, "PSNET")) is var total && total >= Outils.Params.ReductionsCredits.SeuilRecouvrement.Valeur ? total : 0m;

    private static decimal Total(JsonElement resultat) => Champ(resultat, "IINET") - Champ(resultat, "IREST");

    [Fact]
    public void Les_21_golden_J9_sont_presents()
    {
        Assert.Equal(21, Fichiers().Count());
    }

    [Theory]
    [MemberData(nameof(Fichiers))]
    public void La_variante_de_l_optimiseur_egale_le_simulateur(string fichier)
    {
        var golden = Lire(fichier);
        var baseCas = golden.GetProperty("Base").GetString()!;
        var base_ = Lire($"simulateur-j9-{baseCas}.json");
        var r = Outils.Optimiser(SaisieCases.Construire(base_.GetProperty("Saisie")), JeuFoyersSimulateurTests.Alternatives(golden));
        var variante = JeuFoyersSimulateurTests.Trouver(r, golden.GetProperty("Variante").GetString()!);

        if (golden.TryGetProperty("Refus", out _))
        {
            Assert.False(variante.Calculable, fichier);
            Assert.NotNull(variante.MessageRefus);
            return;
        }

        var sim = golden.GetProperty("Resultat");
        Assert.True(variante.Calculable, fichier);
        Assert.Equal(Champ(sim, "IINETIR"), Math.Max(0m, variante.ImpotNet));
        Assert.Equal(Ps(sim), variante.PrelevementsSociauxDus);
        Assert.Equal(Champ(sim, "REVKIRE"), variante.Rfr);
        Assert.Equal(Champ(sim, "RASTXFOYER"), variante.TauxPasFoyer);
        Assert.Equal(Total(sim), variante.TotalPaye);
        Assert.Equal(Total(sim) - Total(base_.GetProperty("Resultat")), variante.Ecart);
    }
}
