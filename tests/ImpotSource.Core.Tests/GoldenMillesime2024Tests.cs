using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Regles;
using Contexte = ImpotSource.Core.Tests.GoldenCampagneJ8Tests.Contexte;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Campagne différentielle J52 (passe 2b) du millésime revenus 2024 / imposition 2025 contre le simulateur officiel des revenus 2024
/// (<c>Golden/2024/simulateur-j52-*.json</c>, consultés le 2026-12-09, jeu de foyers <c>tools/simulateur/foyers/millesime-2024.json</c>, docs/fiscal/campagne-j52.md).
/// Même méthode que <see cref="GoldenCampagneJ8Tests"/> : chaque champ de la page est comparé au moteur (<see cref="FabriqueParametres.Foyer(int)"/> 2024) sans tolérance,
/// attendu nul, ou écarté avec une justification écrite ; un champ inconnu fait échouer le test. Aucune divergence n'est ajustée ni masquée : un écart fait échouer le
/// test jusqu'à son explication (docs/decisions.md). Les cartes de champs sont celles de J8, de J51 et J52 (rattachement, case W) et de J15 (location meublée), appliquées
/// selon que la saisie comporte ou non des cases de location meublée (5**).
/// </summary>
public class GoldenMillesime2024Tests
{
    private const string Motif = "simulateur-j52-*.json";
    private const string Prefixe = "simulateur-j52-";
    private const int Millesime = 2024;

    private static string Dossier => Path.Combine(AppContext.BaseDirectory, "Golden", "2024");

    private static decimal SalairesNetsRattaches(Contexte c)
        => c.Foyer.RevenusRattaches.Sum(r => DeductionSalaires.Calculer(r.Nom, r.Revenus, c.P.RevenuImposable).SalairesNets);

    private static decimal BrutRattaches(Contexte c) => c.Foyer.RevenusRattaches.Sum(r => r.Revenus.Salaires + r.Revenus.Pensions);

    private static decimal Lmnp(Contexte c) => c.R.RevenuImposable.Lmnp?.ResultatPas ?? 0m;

    /// <summary>Champs comparés hors location meublée : ceux de J8, avec les personnes rattachées (J51, J52) comptées là où le simulateur les compte.</summary>
    private static readonly Dictionary<string, Func<Contexte, decimal?>> ComparesBase = new(GoldenCampagneJ8Tests.Compares, StringComparer.Ordinal)
    {
        // RECOMP « Réduction d'impôt complémentaire » : le simulateur l'affiche comme la différence des deux montants arrondis qu'il affiche, les droits simples (IDRS2 = max(I ; A − B)
        // arrondi) moins l'impôt avant décote (max(I ; A − B) − H arrondi) ; ce n'est ni la troncature ni l'arrondi de H (cas AW3b : H = 1 253,955 affiché 1 254 ; AW4b et AW11b : 1 518,345
        // affiché 1 519 ; vérifié aussi sur les 4 golden de la case W de 2025, où la troncature coïncidait). Comparé sans tolérance sous cette forme.
        ["RECOMP"] = c => GoldenCampagneJ8Tests.Compares["IDRS2"](c) - c.R.Impot.ImpotAvantDecote,
        // NBPOTE : enfants à charge de la situation + personnes rattachées (J : l'enfant ; N : l'enfant, son conjoint, leurs enfants).
        ["NBPOTE"] = c => c.Foyer.Situation.EnfantsExclusifs + c.Foyer.Situation.EnfantsResidenceAlternee + c.Foyer.NombrePersonnesRattachees,
        ["TSTAUXRAS"] = c => c.Foyer.Declarant1.Salaires + c.Foyer.Declarant1.Pensions + (c.Foyer.Declarant2?.Salaires ?? 0m) + (c.Foyer.Declarant2?.Pensions ?? 0m) + BrutRattaches(c),
        ["TSTAUXRASP"] = c => BrutRattaches(c),
        // ABSRE « Abattements spéciaux » : le simulateur y totalise l'abattement de 157 bis et l'abattement de 196 B par personne rattachée.
        ["ABSRE"] = c => c.R.RevenuImposable.AbattementSpecial + c.R.RevenuImposable.AbattementRattachement,
        // RASTOT1 : total mensuel des acomptes du déclarant 1 ; le simulateur n'affiche la ligne qu'avec une pension alimentaire perçue (1AO), sinon le total est porté par RASTOTFM.
        ["RASTOT1"] = c => c.Pas.Acomptes.MontantMensuelDu,
        ["RASTSPEFM1"] = c => c.Pas.Acomptes.IrPensionsAlimentairesMensuel,
        ["RASRFM"] = c => c.Pas.Acomptes.MontantMensuelDu - c.Pas.Acomptes.IrPensionsAlimentairesMensuel,
        ["RASTOTF"] = c => c.Pas.Acomptes.MontantMensuelDu - c.Pas.Acomptes.IrPensionsAlimentairesMensuel,
        ["PASPRNAOM"] = c => c.R.RevenuImposable.PensionsAlimentairesPercuesNettes,
        ["TSPETAUXF"] = c => c.R.RevenuImposable.PensionsAlimentairesPercuesNettes,
        ["REVACOMP"] = c => c.Pas.Acomptes.Assiette + c.Pas.Acomptes.AssiettePensionsAlimentaires,
        ["TSRASF"] = c => c.Pas.TauxFoyer.RevenusPasB - c.Pas.Acomptes.Assiette - c.Pas.Acomptes.AssiettePensionsAlimentaires,
        ["NUMBAPAC"] = c => SalairesNetsRattaches(c),
        ["PASTSNTP"] = c => SalairesNetsRattaches(c),
        // CSG et CRDS : le moteur répartit les bases par taux (« 1110 » : CSG du patrimoine ; « 970 » : revenus fonciers), deux lignes à 11,1 % et 9,7 % en 2025 (BCSG, BCSGTD).
        // En 2024 le taux de la CSG du patrimoine est unique (9,2 %, CSS L136-8 I 2°) : le simulateur n'affiche qu'une ligne « Base CSG - CRDS » (BCSG, CSGC) qui totalise les deux
        // bases du moteur, et aucune ligne BCSGTD / CSGCTD, attendues nulles. Les sommes sont comparées sans tolérance.
        ["BCSG"] = c => c.R.PrelevementsSociaux.BaseCsgCrds1110 + c.R.PrelevementsSociaux.BaseCsgCrds970,
        ["CSGC"] = c => c.R.PrelevementsSociaux.MontantCsgCrds1110 + c.R.PrelevementsSociaux.MontantCsgCrds970,
        ["BCSGTD"] = _ => 0m,
        ["CSGCTD"] = _ => 0m,
    };

    /// <summary>Champs comparés avec location meublée (J15) : le résultat BIC entre dans la base du prélèvement à la source, les acomptes sur BIC sont hors périmètre.</summary>
    private static readonly Dictionary<string, Func<Contexte, decimal?>> ComparesLmnp = FabriquerComparesLmnp();

    private static Dictionary<string, Func<Contexte, decimal?>> FabriquerComparesLmnp()
    {
        var d = new Dictionary<string, Func<Contexte, decimal?>>(ComparesBase, StringComparer.Ordinal);
        d.Remove("RASTOTFM");
        d.Remove("RASTOTF");
        d.Remove("RASTOT1");
        d["LOCNPROTAUX"] = c => Lmnp(c);
        d["BICTAUXF"] = c => Lmnp(c);
        d["INDBICTAUX"] = c => Lmnp(c) > 0m ? 1m : 0m;
        d["NUMBA"] = c => c.Pas.TauxFoyer.RevenusPasB - c.Pas.Acomptes.Assiette - Lmnp(c);
        d["TSRASF"] = c => c.Pas.TauxFoyer.RevenusPasB - c.Pas.Acomptes.Assiette - c.Pas.Acomptes.AssiettePensionsAlimentaires - Lmnp(c);
        d["REVACOMP"] = c => c.Pas.Acomptes.Assiette + c.Pas.Acomptes.AssiettePensionsAlimentaires + Lmnp(c);
        return d;
    }

    private static readonly Dictionary<string, string> NonComparesBase = GoldenCampagneJ8Tests.NonCompares;

    private static readonly Dictionary<string, string> NonComparesLmnp = new Dictionary<string, string>(NonComparesBase, StringComparer.Ordinal)
    {
        ["RASBICM1"] = "acompte mensuel sur BIC du déclarant 1 : les acomptes sur bénéfices (BIC, BNC) sont hors périmètre (D21, SPEC § 10) ; D42 R8",
        ["RASBICM2"] = "acompte mensuel sur BIC du déclarant 2 : hors périmètre (D21, SPEC § 10) ; D42 R8",
        ["RASTOT1"] = "total des acomptes mensuels du déclarant 1 (foncier + BIC) : la part BIC est hors périmètre (D21, SPEC § 10) ; D42 R8",
        ["RASTOT2"] = "total des acomptes mensuels du déclarant 2 (foncier + BIC) : la part BIC est hors périmètre (D21, SPEC § 10) ; D42 R8",
        ["RASPACM"] = "acompte mensuel sur BIC des personnes à charge : hors périmètre (D21, SPEC § 10) ; D42 R8",
        ["RASTOTF"] = "acomptes mensuels du foyer (foncier + BIC) : la part BIC est hors périmètre (D21, SPEC § 10) ; D42 R8",
        ["RASTOTFM"] = "total mensuel des acomptes du foyer (foncier + BIC) : la part BIC est hors périmètre (D21, SPEC § 10) ; D42 R8",
    };

    /// <summary>Champs attendus nuls : ceux de J8, sauf les revenus des personnes à charge, désormais modélisés (rattachés).</summary>
    private static readonly HashSet<string> NulsBase = new(
        GoldenCampagneJ8Tests.Nuls.Except(["NUMBAPAC", "PASTSNTP", "TSTAUXRASP", "PASPRNAOM", "TSPETAUXF"]), StringComparer.Ordinal);

    private static readonly HashSet<string> NulsLmnp = new(NulsBase.Except(["LOCNPROTAUX", "BICTAUXF", "INDBICTAUX"]), StringComparer.Ordinal);

    private static bool AvecLmnp(JsonElement saisie) => saisie.EnumerateObject().Any(p => p.Name[0] == '5');

    /// <summary>Équivalents d'un champ comparé absent de la page : ceux de J8, et RASTOT1 (ligne affichée seulement avec une pension alimentaire perçue : le total est alors RASTOTFM).</summary>
    private static readonly Dictionary<string, (string Justification, Func<Contexte, JsonElement, decimal> Equivalent)> AbsentsEquivalents =
        new(GoldenCampagneJ8Tests.AbsentsEquivalents, StringComparer.Ordinal)
        {
            ["RASTOT1"] = (
                "total mensuel des acomptes du déclarant 1 : ligne non affichée hors pension alimentaire perçue (1AO) ; le montant est porté par RASTOTFM (golden AS3, AF5, AT06…)",
                (c, r) => GoldenCampagneJ8Tests.Page(r, "RASTOTFM")),
            // NAPTIRNET : comme en J8 (ligne absente quand identique à IINETIR), mais le seuil de 61 € s'apprécie sur l'impôt avant crédits (IAVIM), comme le moteur : un net de 6 € après un crédit
            // d'impôt (cas AS12a : IAVIM 1 588, IINETIR 6) est recouvrable, donc égal à IINETIR + PAS + acomptes, et non ramené à 0.
            ["NAPTIRNET"] = (
                "net à payer d'impôt après PAS et acomptes : ligne absente quand identique à IINETIR ; nul seulement si l'impôt avant crédits (IAVIM) est inférieur au seuil de 61 € (V73b, D7) et le net aussi",
                (c, r) =>
                {
                    var net = Math.Max(0m, GoldenCampagneJ8Tests.Page(r, "IINETIR") + GoldenCampagneJ8Tests.Page(r, "RASSALIR") + GoldenCampagneJ8Tests.Page(r, "RASACOIR"));
                    var seuil = c.P.ReductionsCredits.SeuilRecouvrement.Valeur;
                    return net >= seuil || GoldenCampagneJ8Tests.Page(r, "IAVIM") >= seuil ? net : 0m;
                }),
        };

    private static readonly string[] MotifsAutres =
    {
        "bareme-*.json", "qf-*.json", "parts-*.json", "decote-*.json", "per-*.json", "arrondi-*.json", "simulateur-qf-*.json", "simulateur-foyer-*.json",
        "simulateur-verdicts-*.json", "simulateur-j5-*.json", "simulateur-j6-*.json", "simulateur-j7-*.json", "simulateur-j8-*.json", "simulateur-j9-*.json",
        "simulateur-j15-*.json", "simulateur-j51-*.json", "simulateur-j52w-*.json",
    };

    private static IEnumerable<string> Fichiers(string motif, string? dossier = null)
        => Directory.GetFiles(dossier ?? Dossier, motif).Select(Path.GetFileName).OfType<string>().OrderBy(f => f, StringComparer.Ordinal);

    public static IEnumerable<object[]> Golden2024() => Fichiers(Motif).Select(f => new object[] { f });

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
    public void Cent_soixante_quatorze_golden_repartis_par_famille()
    {
        var categories = Fichiers(Motif).Select(f =>
        {
            using var d = Lire(f);
            Assert.Equal("J52", d.RootElement.GetProperty("Campagne").GetString());
            return d.RootElement.GetProperty("Categorie").GetString()!;
        }).GroupBy(c => c).ToDictionary(g => g.Key, g => g.Count());
        Assert.Equal(
            new SortedDictionary<string, int>
            {
                ["borne"] = 39, ["casew"] = 10, ["difference"] = 21, ["lmnp"] = 24, ["rattachement"] = 19, ["sonde"] = 13, ["type"] = 30, ["verification"] = 18,
            },
            new SortedDictionary<string, int>(categories));
        Assert.Equal(174, categories.Values.Sum());
    }

    [Fact]
    public void Chaque_golden_reprend_exactement_un_foyer_du_jeu_ecrit_avant_l_interrogation()
    {
        var jeu = new Dictionary<string, string>(StringComparer.Ordinal);
        using (var d = JsonDocument.Parse(File.ReadAllText(Path.Combine(Racine(), "tools", "simulateur", "foyers", "millesime-2024.json"))))
        {
            Assert.Equal("revenus 2024 / imposition 2025", d.RootElement.GetProperty("Millesime").GetString());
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
    public void Seuls_les_cas_de_refus_attendus_sont_des_refus_du_simulateur()
    {
        var refus = Fichiers(Motif).Where(f =>
        {
            using var d = Lire(f);
            return d.RootElement.TryGetProperty("Refus", out _);
        }).ToList();
        Assert.Equal(new[] { "AL15", "AV75a", "AV75b" }.Select(c => Prefixe + c + ".json"), refus);
    }

    [Fact]
    public void Les_motifs_des_autres_golden_n_attrapent_pas_les_golden_du_millesime_2024_et_reciproquement()
    {
        var dossier2025 = Path.Combine(AppContext.BaseDirectory, "Golden", "2025");
        foreach (var motif in MotifsAutres)
        {
            Assert.DoesNotContain(Fichiers(motif), f => f.StartsWith(Prefixe, StringComparison.Ordinal));
            Assert.DoesNotContain(Fichiers(motif, dossier2025), f => f.StartsWith(Prefixe, StringComparison.Ordinal));
        }

        Assert.All(Fichiers(Motif), f => Assert.StartsWith(Prefixe, f, StringComparison.Ordinal));
        Assert.Empty(Fichiers(Motif, dossier2025));
    }

    [Fact]
    public void Les_listes_de_champs_sont_disjointes()
    {
        foreach (var (compares, non, nuls) in new[] { (ComparesBase, NonComparesBase, NulsBase), (ComparesLmnp, NonComparesLmnp, NulsLmnp) })
        {
            Assert.Empty(compares.Keys.Intersect(non.Keys));
            Assert.Empty(compares.Keys.Intersect(nuls));
            Assert.Empty(non.Keys.Intersect(nuls));
        }
    }

    [Theory]
    [MemberData(nameof(Golden2024))]
    public void Foyer_egal_au_simulateur_sur_tous_les_champs(string fichier)
    {
        using var document = Lire(fichier);
        var racine = document.RootElement;
        Assert.True(racine.GetProperty("FoyerFictif").GetBoolean());
        Assert.Equal("revenus 2024 / imposition 2025", racine.GetProperty("Millesime").GetString());
        var cas = racine.GetProperty("Cas").GetString()!;
        var source = racine.GetProperty("Source").GetString()!;
        Assert.Contains("simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2025/complet/", source, StringComparison.Ordinal);
        Assert.Contains("Calcul de l'impôt 2025 sur les revenus 2024", source, StringComparison.Ordinal);
        Assert.Contains("consulté le 2026-12-09", source, StringComparison.Ordinal);
        Assert.Contains("saisie : ", source, StringComparison.Ordinal);
        Assert.Contains($"(cas {cas}, campagne J52", source, StringComparison.Ordinal);

        var saisie = racine.GetProperty("Saisie");
        var parametres = FabriqueParametres.Foyer(Millesime);
        if (racine.TryGetProperty("Refus", out _))
        {
            // Le simulateur refuse la saisie (« Calcul impossible ») : le moteur doit la refuser aussi.
            Assert.ThrowsAny<ArgumentException>(() => ImpotFoyer.Calculer(SaisieCases.Construire(saisie, Millesime), parametres));
            return;
        }

        var lmnp = AvecLmnp(saisie);
        var compares = lmnp ? ComparesLmnp : ComparesBase;
        var nonCompares = lmnp ? NonComparesLmnp : NonComparesBase;
        var nuls = lmnp ? NulsLmnp : NulsBase;
        var foyer = SaisieCases.Construire(saisie, Millesime);
        var r = ImpotFoyer.Calculer(foyer, parametres);
        var contexte = new Contexte(saisie, foyer, r, r.PrelevementSource!, parametres);
        var libelles = racine.GetProperty("Libelles");
        var ecarts = new List<string>();
        foreach (var champ in racine.GetProperty("Resultat").EnumerateObject())
        {
            var attendu = champ.Value.GetDecimal();
            decimal obtenu;
            if (compares.TryGetValue(champ.Name, out var calcul))
            {
                if (calcul(contexte) is not { } valeur)
                {
                    continue;
                }

                obtenu = valeur;
            }
            else if (nuls.Contains(champ.Name))
            {
                obtenu = 0m;
            }
            else if (nonCompares.ContainsKey(champ.Name))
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
        foreach (var (absent, calcul) in compares)
        {
            if (resultat.TryGetProperty(absent, out _))
            {
                continue;
            }

            var attenduAbsent = AbsentsEquivalents.TryGetValue(absent, out var equivalent) ? equivalent.Equivalent(contexte, resultat) : 0m;
            if (calcul(contexte) is { } v && v != attenduAbsent)
            {
                ecarts.Add($"{absent} : absent de la page du simulateur, attendu {attenduAbsent}, moteur {v}");
            }
        }

        // PER mutualisé (6QR) : le moteur ne répartit pas la déduction entre déclarants ; la somme affichée est comparée.
        if (foyer.Charges?.Mutualisation == true)
        {
            var somme = (resultat.TryGetProperty("APERPV", out var pv) ? pv.GetDecimal() : 0m) + (resultat.TryGetProperty("APERPC", out var pc) ? pc.GetDecimal() : 0m);
            if (somme != r.RevenuImposable.DeductionPer)
            {
                ecarts.Add($"APERPV + APERPC : simulateur {somme}, moteur {r.RevenuImposable.DeductionPer}");
            }
        }

        Assert.True(ecarts.Count == 0, $"{fichier} : {ecarts.Count} écart(s) avec le simulateur :\n" + string.Join("\n", ecarts));
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
    }
}
