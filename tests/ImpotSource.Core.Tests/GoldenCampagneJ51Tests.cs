using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Campagne différentielle J51 (rattachement d'un enfant majeur, cases J et N, pension alimentaire perçue 1AO) contre le simulateur officiel impots.gouv.fr
/// (<c>simulateur-j51-*.json</c>, consultés le 2026-12-09, jeu de foyers <c>tools/simulateur/foyers/rattachement.json</c>). Même méthode que
/// <see cref="GoldenCampagneJ8Tests"/> : chaque champ de la page est comparé au moteur sans tolérance, attendu nul, ou écarté avec une justification écrite ;
/// un champ inconnu fait échouer le test. Aucune divergence n'est ajustée ni masquée : un écart fait échouer le test jusqu'à son explication (docs/decisions.md).
/// </summary>
public class GoldenCampagneJ51Tests
{
    private const string Motif = "simulateur-j51-*.json";
    private const string Prefixe = "simulateur-j51-";

    private static string Dossier => Path.Combine(AppContext.BaseDirectory, "Golden", "2025");

    private static readonly string[] MotifsAutres =
    {
        "bareme-*.json", "qf-*.json", "parts-*.json", "decote-*.json", "per-*.json", "arrondi-*.json", "simulateur-qf-*.json", "simulateur-foyer-*.json",
        "simulateur-verdicts-*.json", "simulateur-j5-*.json", "simulateur-j6-*.json", "simulateur-j7-*.json", "simulateur-j8-*.json", "simulateur-j9-*.json",
    };

    /// <summary>Champs non comparés : ceux de la campagne J8, aucun ajouté pour J51 (dont PERPPLAFTP, plafond d'épargne retraite des personnes à charge : sortie non modélisée).</summary>
    private static readonly Dictionary<string, string> NonComparesJ51 = GoldenCampagneJ8Tests.NonCompares;

    /// <summary>Champs attendus nuls en J51 : ceux de J8, sauf les revenus des personnes à charge, désormais modélisés (rattachés).</summary>
    private static readonly HashSet<string> NulsJ51 = new(
        GoldenCampagneJ8Tests.Nuls.Except(["NUMBAPAC", "PASTSNTP", "TSTAUXRASP", "PASPRNAOM", "TSPETAUXF"]), StringComparer.Ordinal);

    private static decimal SalairesNetsRattaches(GoldenCampagneJ8Tests.Contexte c)
        => c.Foyer.RevenusRattaches.Sum(r => DeductionSalaires.Calculer(r.Nom, r.Revenus, c.P.RevenuImposable).SalairesNets);

    private static decimal BrutRattaches(GoldenCampagneJ8Tests.Contexte c) => c.Foyer.RevenusRattaches.Sum(r => r.Revenus.Salaires + r.Revenus.Pensions);

    /// <summary>Champs comparés : ceux de J8, avec les personnes rattachées comptées là où le simulateur les compte.</summary>
    private static readonly Dictionary<string, Func<GoldenCampagneJ8Tests.Contexte, decimal?>> ComparesJ51 = new(GoldenCampagneJ8Tests.Compares, StringComparer.Ordinal)
    {
        // NBPOTE : enfants à charge de la situation + personnes rattachées (J : l'enfant ; N : l'enfant, son conjoint, leurs enfants).
        ["NBPOTE"] = c => c.Foyer.Situation.EnfantsExclusifs + c.Foyer.Situation.EnfantsResidenceAlternee + c.Foyer.NombrePersonnesRattachees,
        ["TSTAUXRAS"] = c => c.Foyer.Declarant1.Salaires + c.Foyer.Declarant1.Pensions + (c.Foyer.Declarant2?.Salaires ?? 0m) + (c.Foyer.Declarant2?.Pensions ?? 0m) + BrutRattaches(c),
        ["TSTAUXRASP"] = c => BrutRattaches(c),
        // ABSRE « Abattements spéciaux » : le simulateur y totalise l'abattement de 157 bis et l'abattement de 196 B par personne rattachée (cas R03 : 13 710).
        ["ABSRE"] = c => c.R.RevenuImposable.AbattementSpecial + c.R.RevenuImposable.AbattementRattachement,
        // Acomptes du déclarant 1 et part « pensions alimentaires et revenus de source étrangère » : même total mensuel que RASTOTFM (cas R13).
        ["RASTOT1"] = c => c.Pas.Acomptes.MontantMensuelDu,
        ["RASTSPEFM1"] = c => c.Pas.Acomptes.IrPensionsAlimentairesMensuel,
        // Pension alimentaire perçue (1AO) : revenu soumis à acomptes pour son net imposable, hors retenue (TSRASF) et hors TSTAUXRAS (V210).
        // RASRFM et RASTOTF : total mensuel des acomptes hors pensions alimentaires (fonciers : IR et prélèvements sociaux) ; absents des 19 golden J51, donc vérifiés à 0 par la règle des champs absents ;
        // RASTOTFM et RASTOT1 : total, pensions alimentaires comprises ; RASTSPEFM1 : part pensions alimentaires (cas R13 : 29).
        ["RASRFM"] = c => c.Pas.Acomptes.MontantMensuelDu - c.Pas.Acomptes.IrPensionsAlimentairesMensuel,
        ["RASTOTF"] = c => c.Pas.Acomptes.MontantMensuelDu - c.Pas.Acomptes.IrPensionsAlimentairesMensuel,
        ["PASPRNAOM"] = c => c.R.RevenuImposable.PensionsAlimentairesPercuesNettes,
        ["TSPETAUXF"] = c => c.R.RevenuImposable.PensionsAlimentairesPercuesNettes,
        ["REVACOMP"] = c => c.Pas.Acomptes.Assiette + c.Pas.Acomptes.AssiettePensionsAlimentaires,
        ["TSRASF"] = c => c.Pas.TauxFoyer.RevenusPasB - c.Pas.Acomptes.Assiette - c.Pas.Acomptes.AssiettePensionsAlimentaires,
        // Salaires nets des personnes rattachées (composante de B) : somme des déductions du moteur, pensions des rattachés nulles dans les golden.
        ["NUMBAPAC"] = c => SalairesNetsRattaches(c),
        ["PASTSNTP"] = c => SalairesNetsRattaches(c),
    };

    private static IEnumerable<string> Fichiers(string motif)
        => Directory.GetFiles(Dossier, motif).Select(Path.GetFileName).OfType<string>().OrderBy(f => f, StringComparer.Ordinal);

    public static IEnumerable<object[]> FichiersJ51() => Fichiers(Motif).Select(f => new object[] { f });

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
    public void Dix_neuf_golden_J51_repartis_sur_le_jeu_de_foyers_rattachement()
    {
        var cas = Fichiers(Motif).ToList();
        Assert.Equal(19, cas.Count);
        foreach (var f in cas)
        {
            using var d = Lire(f);
            Assert.Equal("rattachement", d.RootElement.GetProperty("Categorie").GetString());
            Assert.Equal("J51", d.RootElement.GetProperty("Campagne").GetString());
        }
    }

    [Fact]
    public void Chaque_golden_J51_reprend_exactement_un_foyer_du_jeu_ecrit_avant_l_interrogation()
    {
        var jeu = new Dictionary<string, string>(StringComparer.Ordinal);
        using (var d = JsonDocument.Parse(File.ReadAllText(Path.Combine(Racine(), "tools", "simulateur", "foyers", "rattachement.json"))))
        {
            foreach (var f in d.RootElement.GetProperty("Foyers").EnumerateArray())
            {
                Assert.True(f.GetProperty("FoyerFictif").GetBoolean());
                jeu.Add(f.GetProperty("Cas").GetString()!, f.GetProperty("Saisie").GetRawText());
            }
        }

        var golden = Fichiers(Motif).ToList();
        Assert.Equal(jeu.Count, golden.Count);
        foreach (var f in golden)
        {
            using var d = Lire(f);
            var cas = d.RootElement.GetProperty("Cas").GetString()!;
            Assert.Equal(Prefixe + cas + ".json", f);
            Assert.True(jeu.ContainsKey(cas), "golden sans foyer dans le jeu : " + cas);
            Assert.Equal(Normaliser(jeu[cas]), Normaliser(d.RootElement.GetProperty("Saisie").GetRawText()));
        }
    }

    [Fact]
    public void Les_motifs_des_autres_golden_n_attrapent_pas_les_golden_J51_et_reciproquement()
    {
        foreach (var motif in MotifsAutres)
        {
            Assert.NotEmpty(Fichiers(motif));
            Assert.DoesNotContain(Fichiers(motif), f => f.StartsWith(Prefixe, StringComparison.Ordinal));
        }

        Assert.All(Fichiers(Motif), f => Assert.StartsWith(Prefixe, f, StringComparison.Ordinal));
    }

    [Fact]
    public void Les_listes_de_champs_sont_disjointes()
    {
        Assert.Empty(ComparesJ51.Keys.Intersect(NonComparesJ51.Keys));
        Assert.Empty(ComparesJ51.Keys.Intersect(NulsJ51));
        Assert.Empty(NonComparesJ51.Keys.Intersect(NulsJ51));
    }

    [Theory]
    [MemberData(nameof(FichiersJ51))]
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
        Assert.Contains("saisie : ", source, StringComparison.Ordinal);
        Assert.Contains($"(cas {cas}, campagne J51", source, StringComparison.Ordinal);

        var saisie = racine.GetProperty("Saisie");
        var parametres = FabriqueParametres.Foyer(2025);
        var foyer = SaisieCases.Construire(saisie);
        var r = ImpotFoyer.Calculer(foyer, parametres);
        var contexte = new GoldenCampagneJ8Tests.Contexte(saisie, foyer, r, r.PrelevementSource!, parametres);
        var libelles = racine.GetProperty("Libelles");
        var ecarts = new List<string>();
        foreach (var champ in racine.GetProperty("Resultat").EnumerateObject())
        {
            var attendu = champ.Value.GetDecimal();
            decimal obtenu;
            if (ComparesJ51.TryGetValue(champ.Name, out var calcul))
            {
                if (calcul(contexte) is not { } valeur)
                {
                    continue;
                }

                obtenu = valeur;
            }
            else if (NulsJ51.Contains(champ.Name))
            {
                obtenu = 0m;
            }
            else if (NonComparesJ51.ContainsKey(champ.Name))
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

        // Champs absents de la page = nuls pour le simulateur : tout champ comparé absent est attendu nul pour le moteur, sauf exception justifiée.
        var resultat = racine.GetProperty("Resultat");
        foreach (var (absent, calcul) in ComparesJ51)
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
