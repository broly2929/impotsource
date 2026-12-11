using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Regles;
using Contexte = ImpotSource.Core.Tests.GoldenCampagneJ8Tests.Contexte;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Campagne J52, divergences du simulateur officiel des revenus 2025 constatées en passe 2b (seuil de 12 € du solde à payer, taux individualisé du conjoint dont l'impôt est sous 61 €,
/// plafonnement du quotient familial à plafond fractionnaire) : <c>simulateur-j52d-*.json</c> (consultés le 2026-12-09, jeu <c>tools/simulateur/foyers/reprise-j52-divergences-2025.json</c>).
/// Même méthode que <see cref="GoldenCampagneJ8Tests"/> : chaque champ est comparé sans tolérance, attendu nul, ou écarté avec une justification ; champ inconnu = échec.
/// </summary>
public class GoldenCampagneJ52DivergencesTests
{
    private const string Motif = "simulateur-j52d-*.json";
    private const string Prefixe = "simulateur-j52d-";

    private static string Dossier => Path.Combine(AppContext.BaseDirectory, "Golden", "2025");

    /// <summary>Champs comparés de J8 ; RECOMP (si présent) est la différence IDRS2 − impôt avant décote, comme le simulateur (voir <c>GoldenMillesime2024Tests</c>).</summary>
    private static readonly Dictionary<string, Func<Contexte, decimal?>> Compares = new(GoldenCampagneJ8Tests.Compares, StringComparer.Ordinal)
    {
        ["RECOMP"] = c => GoldenCampagneJ8Tests.Compares["IDRS2"](c) - c.R.Impot.ImpotAvantDecote,
    };

    private static IEnumerable<string> Fichiers(string motif)
        => Directory.GetFiles(Dossier, motif).Select(Path.GetFileName).OfType<string>().OrderBy(f => f, StringComparer.Ordinal);

    public static IEnumerable<object[]> FichiersJ52d() => Fichiers(Motif).Select(f => new object[] { f });

    private static JsonDocument Lire(string fichier) => JsonDocument.Parse(File.ReadAllText(Path.Combine(Dossier, fichier)));

    private static string Racine()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d is not null && !File.Exists(Path.Combine(d.FullName, "ImpotSource.sln")))
        {
            d = d.Parent;
        }

        return d?.FullName ?? throw new InvalidOperationException("Racine du dépôt introuvable depuis " + AppContext.BaseDirectory);
    }

    private static string Normaliser(string json) => JsonSerializer.Serialize(JsonDocument.Parse(json).RootElement);

    [Fact]
    public void Cinq_golden_repris_exactement_du_jeu_ecrit_avant_l_interrogation()
    {
        var jeu = new Dictionary<string, string>(StringComparer.Ordinal);
        using (var d = JsonDocument.Parse(File.ReadAllText(Path.Combine(Racine(), "tools", "simulateur", "foyers", "reprise-j52-divergences-2025.json"))))
        {
            foreach (var f in d.RootElement.GetProperty("Foyers").EnumerateArray())
            {
                Assert.True(f.GetProperty("FoyerFictif").GetBoolean());
                jeu.Add(f.GetProperty("Cas").GetString()!, f.GetProperty("Saisie").GetRawText());
            }
        }

        var golden = Fichiers(Motif).ToList();
        Assert.Equal(5, golden.Count);
        Assert.Equal(jeu.Count, golden.Count);
        foreach (var f in golden)
        {
            using var d = Lire(f);
            var cas = d.RootElement.GetProperty("Cas").GetString()!;
            Assert.Equal(Prefixe + cas + ".json", f);
            Assert.True(jeu.ContainsKey(cas), "golden sans foyer dans le jeu : " + cas);
            Assert.Equal(Normaliser(jeu[cas]), Normaliser(d.RootElement.GetProperty("Saisie").GetRawText()));
            Assert.Equal("J52", d.RootElement.GetProperty("Campagne").GetString());
        }
    }

    [Theory]
    [MemberData(nameof(FichiersJ52d))]
    public void Foyer_egal_au_simulateur_sur_tous_les_champs(string fichier)
    {
        using var document = Lire(fichier);
        var racine = document.RootElement;
        Assert.True(racine.GetProperty("FoyerFictif").GetBoolean());
        Assert.Equal("revenus 2025 / imposition 2026", racine.GetProperty("Millesime").GetString());
        var cas = racine.GetProperty("Cas").GetString()!;
        var source = racine.GetProperty("Source").GetString()!;
        Assert.Contains("simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/", source, StringComparison.Ordinal);
        Assert.Contains("consulté le 2026-12-09", source, StringComparison.Ordinal);
        Assert.Contains($"(cas {cas}, campagne J52", source, StringComparison.Ordinal);

        var saisie = racine.GetProperty("Saisie");
        var parametres = FabriqueParametres.Foyer(2025);
        var foyer = SaisieCases.Construire(saisie);
        var r = ImpotFoyer.Calculer(foyer, parametres);
        var contexte = new Contexte(saisie, foyer, r, r.PrelevementSource!, parametres);
        var libelles = racine.GetProperty("Libelles");
        var resultat = racine.GetProperty("Resultat");
        var ecarts = new List<string>();
        foreach (var champ in resultat.EnumerateObject())
        {
            var attendu = champ.Value.GetDecimal();
            decimal obtenu;
            if (Compares.TryGetValue(champ.Name, out var calcul))
            {
                if (calcul(contexte) is not { } valeur)
                {
                    continue;
                }

                obtenu = valeur;
            }
            else if (GoldenCampagneJ8Tests.Nuls.Contains(champ.Name))
            {
                obtenu = 0m;
            }
            else if (GoldenCampagneJ8Tests.NonCompares.ContainsKey(champ.Name))
            {
                continue;
            }
            else
            {
                ecarts.Add($"{champ.Name} : champ inconnu du test (valeur {attendu})");
                continue;
            }

            if (attendu != obtenu)
            {
                var libelle = libelles.TryGetProperty(champ.Name, out var l) ? l.GetString() : "";
                ecarts.Add($"{champ.Name} : simulateur {attendu}, moteur {obtenu} ({libelle})");
            }
        }

        foreach (var (absent, calcul) in Compares)
        {
            if (resultat.TryGetProperty(absent, out _))
            {
                continue;
            }

            var attenduAbsent = GoldenCampagneJ8Tests.AbsentsEquivalents.TryGetValue(absent, out var equivalent) ? equivalent.Equivalent(contexte, resultat) : 0m;
            if (calcul(contexte) is { } v && v != attenduAbsent)
            {
                ecarts.Add($"{absent} : absent de la page du simulateur, attendu {attenduAbsent}, moteur {v}");
            }
        }

        Assert.True(ecarts.Count == 0, $"{fichier} : {ecarts.Count} écart(s) avec le simulateur :\n" + string.Join("\n", ecarts));
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
    }
}
