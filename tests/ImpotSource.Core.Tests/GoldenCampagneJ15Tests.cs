using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Regles;
using Contexte = ImpotSource.Core.Tests.GoldenCampagneJ8Tests.Contexte;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Campagne J15 (cases de location meublée non professionnelle, D42) contre le simulateur officiel impots.gouv.fr : 24 golden <c>simulateur-j15-L01..L24.json</c>
/// (jeu <c>tools/simulateur/foyers/lmnp.json</c>, foyers fictifs saisis en cases de la déclaration, consultés le 2026-11-29). Comme la campagne J8, chaque champ de
/// la page de résultat est comparé au moteur sans tolérance, attendu nul, ou écarté avec une justification écrite ; un champ inconnu fait échouer le test.
/// Les cartes de champs de la campagne J8 sont reprises, avec les écarts propres au LMNP ci-dessous.
/// </summary>
public class GoldenCampagneJ15Tests
{
    private const string Motif = "simulateur-j15-*.json";
    private const string Prefixe = "simulateur-j15-";

    private static string Dossier => Path.Combine(AppContext.BaseDirectory, "Golden", "2025");

    /// <summary>Champs écartés : ceux de J8 et les acomptes sur bénéfices industriels et commerciaux (hors périmètre).</summary>
    private static readonly Dictionary<string, string> NonCompares = new Dictionary<string, string>(GoldenCampagneJ8Tests.NonCompares, StringComparer.Ordinal)
    {
        ["RASBICM1"] = "acompte mensuel sur BIC du déclarant 1 : les acomptes sur bénéfices (BIC, BNC) sont hors périmètre (D21, SPEC § 10) ; D42 R8",
        ["RASBICM2"] = "acompte mensuel sur BIC du déclarant 2 : hors périmètre (D21, SPEC § 10) ; D42 R8",
        ["RASTOT1"] = "total des acomptes mensuels du déclarant 1 (foncier + BIC) : la part BIC est hors périmètre (D21, SPEC § 10) ; D42 R8",
        ["RASTOT2"] = "total des acomptes mensuels du déclarant 2 (foncier + BIC) : la part BIC est hors périmètre (D21, SPEC § 10) ; D42 R8",
        ["RASPACM"] = "acompte mensuel sur BIC des personnes à charge (L13) : hors périmètre (D21, SPEC § 10) ; D42 R8",
        ["RASTOTF"] = "acomptes mensuels du foyer : foncier (L16 : 161, comparé par RASRFM) + acompte BIC des personnes à charge (L13 : 70, RASPACM) ; la part BIC est hors périmètre (D21, SPEC § 10) ; D42 R8",
        ["RASTOTFM"] = "total mensuel des acomptes du foyer (foncier + BIC) : la part BIC est hors périmètre (D21, SPEC § 10) ; la part foncière est comparée par RASRFM et RFTAUXF ; D42 R8",
    };

    /// <summary>Champs attendus nuls : ceux de J8, sauf les champs BIC non professionnels, désormais calculés.</summary>
    private static readonly HashSet<string> Nuls = GoldenCampagneJ8Tests.Nuls
        .Except(new[] { "LOCNPROTAUX", "BICTAUXF", "INDBICTAUX" }, StringComparer.Ordinal).ToHashSet(StringComparer.Ordinal);

    private static decimal Lmnp(Contexte c) => c.R.RevenuImposable.Lmnp?.ResultatPas ?? 0m;

    private static readonly Dictionary<string, Func<Contexte, decimal?>> Compares = Fabriquer();

    private static Dictionary<string, Func<Contexte, decimal?>> Fabriquer()
    {
        var d = new Dictionary<string, Func<Contexte, decimal?>>(GoldenCampagneJ8Tests.Compares, StringComparer.Ordinal);
        d.Remove("RASTOTFM");
        d.Remove("RASTOTF");

        // BIC de location meublée non professionnelle : résultat entrant dans la base du prélèvement à la source (D42 R8, V99).
        d["LOCNPROTAUX"] = c => Lmnp(c);
        d["BICTAUXF"] = c => Lmnp(c);
        d["INDBICTAUX"] = c => Lmnp(c) > 0m ? 1m : 0m;
        // B et revenus assujettis aux acomptes : le résultat LMNP est compté à part du salaire, comme le foncier.
        d["NUMBA"] = c => c.Pas.TauxFoyer.RevenusPasB - c.Pas.Acomptes.Assiette - Lmnp(c);
        d["TSRASF"] = c => c.Pas.TauxFoyer.RevenusPasB - c.Pas.Acomptes.Assiette - Lmnp(c);
        d["REVACOMP"] = c => c.Pas.Acomptes.Assiette + Lmnp(c);
        return d;
    }

    private static IEnumerable<string> Fichiers()
        => Directory.GetFiles(Dossier, Motif).Select(Path.GetFileName).OfType<string>().OrderBy(f => f, StringComparer.Ordinal);

    public static IEnumerable<object[]> FichiersJ15() => Fichiers().Select(f => new object[] { f });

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
    public void Les_24_golden_L01_a_L24_existent_et_sont_des_foyers_fictifs()
    {
        var fichiers = Fichiers().ToList();
        Assert.Equal(24, fichiers.Count);
        Assert.Equal(Enumerable.Range(1, 24).Select(i => $"{Prefixe}L{i:00}.json"), fichiers);
        foreach (var f in fichiers)
        {
            using var d = Lire(f);
            Assert.True(d.RootElement.GetProperty("FoyerFictif").GetBoolean(), f);
        }
    }

    [Fact]
    public void Chaque_golden_reprend_exactement_un_foyer_de_lmnp_json_ecrit_avant_l_interrogation()
    {
        var jeu = new Dictionary<string, string>(StringComparer.Ordinal);
        using (var d = JsonDocument.Parse(File.ReadAllText(Path.Combine(Racine(), "tools", "simulateur", "foyers", "lmnp.json"))))
        {
            foreach (var f in d.RootElement.GetProperty("Foyers").EnumerateArray())
            {
                Assert.True(f.GetProperty("FoyerFictif").GetBoolean());
                jeu.Add(f.GetProperty("Cas").GetString()!, f.GetProperty("Saisie").GetRawText());
            }
        }

        var golden = Fichiers().ToList();
        Assert.Equal(jeu.Count, golden.Count);
        foreach (var f in golden)
        {
            using var d = Lire(f);
            var cas = d.RootElement.GetProperty("Cas").GetString()!;
            Assert.Equal(Prefixe + cas + ".json", f);
            Assert.True(jeu.ContainsKey(cas), "golden sans foyer dans le jeu : " + cas);
            Assert.Equal(Normaliser(jeu[cas]), Normaliser(d.RootElement.GetProperty("Saisie").GetRawText()));
            Assert.Equal("J15", d.RootElement.GetProperty("Campagne").GetString());
        }
    }

    [Fact]
    public void Seul_L15_est_un_refus_du_simulateur()
    {
        foreach (var f in Fichiers())
        {
            using var d = Lire(f);
            Assert.Equal(f == Prefixe + "L15.json", d.RootElement.TryGetProperty("Refus", out _));
        }
    }

    [Fact]
    public void Les_motifs_des_autres_golden_n_attrapent_pas_les_golden_J15()
    {
        foreach (var motif in new[] { "bareme-*.json", "qf-*.json", "parts-*.json", "decote-*.json", "per-*.json", "arrondi-*.json", "simulateur-qf-*.json", "simulateur-foyer-*.json",
            "simulateur-verdicts-*.json", "simulateur-j5-*.json", "simulateur-j6-*.json", "simulateur-j7-*.json", "simulateur-j8-*.json", "simulateur-j9-*.json" })
        {
            Assert.DoesNotContain(Directory.GetFiles(Dossier, motif).Select(Path.GetFileName), f => f!.StartsWith(Prefixe, StringComparison.Ordinal));
        }
    }

    [Fact]
    public void Les_listes_de_champs_sont_disjointes()
    {
        Assert.Empty(Compares.Keys.Intersect(NonCompares.Keys));
        Assert.Empty(Compares.Keys.Intersect(Nuls));
        Assert.Empty(NonCompares.Keys.Intersect(Nuls));
    }

    [Theory]
    [MemberData(nameof(FichiersJ15))]
    public void Foyer_egal_au_simulateur_sur_tous_les_champs(string fichier)
    {
        using var document = Lire(fichier);
        var racine = document.RootElement;
        Assert.True(racine.GetProperty("FoyerFictif").GetBoolean());
        Assert.Equal("revenus 2025 / imposition 2026", racine.GetProperty("Millesime").GetString());
        var cas = racine.GetProperty("Cas").GetString()!;
        var source = racine.GetProperty("Source").GetString()!;
        Assert.Contains("simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/", source, StringComparison.Ordinal);
        Assert.Contains("consulté le 2026-11-29", source, StringComparison.Ordinal);
        Assert.Contains("saisie : ", source, StringComparison.Ordinal);
        Assert.Contains($"(cas {cas}, campagne J15", source, StringComparison.Ordinal);

        var saisie = racine.GetProperty("Saisie");
        var parametres = FabriqueParametres.Foyer(2025);
        if (racine.TryGetProperty("Refus", out var refus))
        {
            // Le simulateur refuse la saisie (« Calcul impossible ») : le moteur la refuse aussi, avec le même sens de message (D42 R6).
            Assert.Contains("crédit d'impôt égal à l'impôt français", refus[0].GetString(), StringComparison.Ordinal);
            var ex = Assert.ThrowsAny<ArgumentException>(() => ImpotFoyer.Calculer(GoldenCampagneJ8Tests.Construire(saisie), parametres));
            Assert.Contains("crédit d'impôt égal à l'impôt français", ex.Message, StringComparison.Ordinal);
            return;
        }

        var foyer = GoldenCampagneJ8Tests.Construire(saisie);
        var r = ImpotFoyer.Calculer(foyer, parametres);
        var contexte = new Contexte(saisie, foyer, r, r.PrelevementSource!, parametres);
        var libelles = racine.GetProperty("Libelles");
        var ecarts = new List<string>();
        foreach (var champ in racine.GetProperty("Resultat").EnumerateObject())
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
            else if (Nuls.Contains(champ.Name))
            {
                obtenu = 0m;
            }
            else if (NonCompares.ContainsKey(champ.Name))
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

        // Champs absents de la page = nuls pour le simulateur, sauf exception justifiée (équivalents lus sur la même page, comme J8).
        var resultat = racine.GetProperty("Resultat");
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
        if (!foyer.LocationMeublee.Vide)
        {
            Assert.Contains(r.Trace, l => l.Libelle.StartsWith("Location meublée", StringComparison.Ordinal));
        }
    }
}
