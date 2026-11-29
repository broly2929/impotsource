using System.Reflection;
using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Golden J6 issus du simulateur officiel impots.gouv.fr : réductions et crédits d'impôt, plafonnement global, seuil de 61 €, avance 8EA
/// (<c>simulateur-j6-*.json</c>, foyers fictifs saisis en cases de la déclaration ; docs/decisions.md D20, cas V58 à V67).
/// </summary>
public class GoldenSimulateurJ6Tests
{
    private const string Motif = "simulateur-j6-*.json";

    private static string Dossier => Path.Combine(AppContext.BaseDirectory, "Golden", "2025");

    private static readonly string[] MotifsExistants =
    {
        "bareme-*.json", "qf-*.json", "parts-*.json", "decote-*.json", "per-*.json", "arrondi-*.json", "simulateur-qf-*.json", "simulateur-foyer-*.json",
        "simulateur-verdicts-*.json", "simulateur-j5-*.json", "simulateur-j9-*.json",
    };

    private static IEnumerable<string> Fichiers(string motif)
        => Directory.GetFiles(Dossier, motif).Select(Path.GetFileName).OfType<string>().OrderBy(f => f, StringComparer.Ordinal);

    public static IEnumerable<object[]> FichiersJ6() => Fichiers(Motif).Select(f => new object[] { f });

    private static readonly string[] CasAttendus =
    {
        "brochure-p246", "V58", "V59", "V60a", "V60b", "V60c", "V61a", "V61b", "V61c", "S61b", "S61c", "S61d", "S61f", "S61e", "S61-pfu-a", "S61-pfu-b", "S61-borne-469", "S61-borne-477", "S61-borne-485",
        "V62a", "V62b", "V63", "V64", "V65", "V66", "V66b", "V67", "SAD-14000", "SAD-aides", "SAD-aides2", "SAD-age-1960", "SAD-age-1961", "SAD-65",
        "SAD-M-2x65", "SAD-1re", "SAD-maj", "SAD-inval", "G-ra", "Sco", "Synd", "D20b", "D20c", "D20d", "D-report",
    };

    private static string Cas(string fichier)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(Dossier, fichier)));
        return document.RootElement.GetProperty("Cas").GetString()!;
    }

    [Fact]
    public void Liste_des_cas_golden_J6_attendue_sans_manquant_ni_en_trop()
    {
        var presents = Fichiers(Motif).Select(Cas).OrderBy(c => c, StringComparer.Ordinal).ToArray();
        Assert.Equal(CasAttendus.OrderBy(c => c, StringComparer.Ordinal), presents);
        Assert.Equal(presents.Length, presents.Distinct().Count());
    }

    [Fact]
    public void Les_motifs_des_autres_golden_n_attrapent_pas_les_golden_J6()
    {
        foreach (var motif in MotifsExistants)
        {
            Assert.DoesNotContain(Fichiers(motif), f => f.StartsWith("simulateur-j6-", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void Le_motif_J6_n_attrape_aucun_golden_existant()
    {
        foreach (var f in Fichiers(Motif))
        {
            Assert.StartsWith("simulateur-j6-", f, StringComparison.Ordinal);
        }

        foreach (var motif in MotifsExistants)
        {
            Assert.NotEmpty(Fichiers(motif));
        }
    }

    private static decimal Valeur(JsonElement e, string nom) => e.TryGetProperty(nom, out var v) ? v.GetDecimal() : 0m;

    private static object? Convertir(JsonElement valeur, Type type)
    {
        var cible = Nullable.GetUnderlyingType(type) ?? type;
        if (cible == typeof(decimal))
        {
            return valeur.GetDecimal();
        }

        if (cible == typeof(int))
        {
            return valeur.GetInt32();
        }

        if (cible == typeof(bool))
        {
            return valeur.GetBoolean();
        }

        throw new InvalidOperationException("Type de case non géré : " + type);
    }

    /// <summary>Construit le record des cases J6 par réflexion sur son constructeur : chaque clé JSON porte le nom d'un paramètre.</summary>
    private static ReductionsCreditsFoyer Cases(JsonElement e)
    {
        var constructeur = typeof(ReductionsCreditsFoyer).GetConstructors().Single(c => c.GetParameters().All(p => p.Name!.StartsWith("Case", StringComparison.Ordinal)));
        foreach (var propriete in e.EnumerateObject())
        {
            Assert.Contains(constructeur.GetParameters(), p => p.Name == propriete.Name);
        }

        var arguments = constructeur.GetParameters()
            .Select(p => e.TryGetProperty(p.Name!, out var v) ? Convertir(v, p.ParameterType) : p.DefaultValue)
            .ToArray();
        return (ReductionsCreditsFoyer)constructeur.Invoke(arguments);
    }

    private static RevenusPersonne Personne(JsonElement e)
        => new(
            Salaires: Valeur(e, "Salaires"), FraisReels: e.TryGetProperty("FraisReels", out var f) ? f.GetDecimal() : null, Pensions: Valeur(e, "Pensions"));

    private static (JsonElement Racine, Foyer Foyer) Construire(JsonDocument document)
    {
        var racine = document.RootElement;
        var s = racine.GetProperty("Situation");
        var situation = new SituationFoyer(
            Enum.Parse<SituationFamiliale>(s.GetProperty("Situation").GetString()!),
            s.GetProperty("EnfantsExclusifs").GetInt32(),
            s.GetProperty("EnfantsResidenceAlternee").GetInt32(),
            s.GetProperty("InvalidesExclusifs").GetInt32(),
            s.GetProperty("InvalidesResidenceAlternee").GetInt32(),
            s.GetProperty("CaseT").GetBoolean(),
            s.GetProperty("CaseL").GetBoolean(),
            Enum.Parse<ConditionPersonnelle>(s.GetProperty("ConditionDeclarant").GetString()!),
            Enum.Parse<ConditionPersonnelle>(s.GetProperty("ConditionConjoint").GetString()!));
        var capitaux = racine.TryGetProperty("Capitaux", out var c) ? new RevenusCapitaux(Case2DC: Valeur(c, "Case2DC"), Case2BH: Valeur(c, "Case2BH")) : null;
        var plusValues = racine.TryGetProperty("PlusValues", out var p) ? new PlusValuesMobilieres(Case3VG: Valeur(p, "Case3VG")) : null;
        var d2 = racine.TryGetProperty("Declarant2", out var d) ? Personne(d) : null;
        var cases = racine.TryGetProperty("ReductionsCredits", out var rc) ? Cases(rc) : null;
        return (racine, new Foyer(situation, Personne(racine.GetProperty("Declarant1")), d2, capitaux: capitaux, plusValues: plusValues, reductionsCredits: cases));
    }

    [Theory]
    [MemberData(nameof(FichiersJ6))]
    public void Foyer_egal_au_simulateur(string fichier)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(Dossier, fichier)));
        var (racine, foyer) = Construire(document);

        Assert.True(racine.GetProperty("FoyerFictif").GetBoolean());
        Assert.Equal("revenus 2025 / imposition 2026", racine.GetProperty("Millesime").GetString());
        var source = racine.GetProperty("Source").GetString();
        Assert.Contains("simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/", source, StringComparison.Ordinal);
        Assert.Contains("consulté le 2026-11-28", source, StringComparison.Ordinal);
        Assert.Contains("saisie", source, StringComparison.Ordinal);
        Assert.Contains("D20", source, StringComparison.Ordinal);
        Assert.Contains(racine.GetProperty("Cas").GetString()!, source, StringComparison.Ordinal);
        if (racine.GetProperty("Cas").GetString() == "brochure-p246")
        {
            Assert.Contains("brochure pratique IR 2026", source, StringComparison.Ordinal);
            Assert.Contains("p. 246", source, StringComparison.Ordinal);
        }

        var parametres = FabriqueParametres.Foyer(2025);
        var r = ImpotFoyer.Calculer(foyer, parametres);
        var qf = r.Impot.QuotientFamilial;
        var attendu = racine.GetProperty("Attendu");
        var detail = r.ReductionsCredits;

        void Egal(string cle, decimal valeur)
        {
            if (attendu.TryGetProperty(cle, out var a))
            {
                Assert.True(a.GetDecimal() == valeur, $"{fichier} : {cle} attendu {a.GetDecimal()}, obtenu {valeur}");
            }
        }

        Egal("NombreParts", qf.NombreParts);
        Egal("RevenuNetImposable", r.RevenuImposable.RevenuImposable);
        Egal("DroitsSimples", Bareme.ArrondirImpot(qf.ImpotAvantArrondi + qf.ReductionComplementaire, parametres.Impot.QuotientFamilial.Bareme.Arrondi).Montant);
        Egal("Decote", r.Impot.ImpotAvantDecote - r.Impot.ImpotApresDecote);
        Egal("Reductions", r.Reductions);
        Egal("CreditSyndicats", r.CreditCotisationsSyndicales);
        Egal("CreditSalarieDomicile", r.CreditSalarieDomicile);
        Egal("CreditGarde", r.CreditGarde);
        Egal("ExcedentPlafonnement", r.ExcedentPlafonnement);
        Egal("Pfu", r.Pfu.Montant);
        Egal("Cehr", r.Cehr.Contribution);
        Egal("Cdhr", r.Cdhr.Contribution);
        Egal("ImpotAvantCredits", r.ImpotAvantCredits);
        Egal("ImpotNet", r.ImpotNet);
        Egal("MontantMisEnRecouvrement", r.MontantMisEnRecouvrement);
        Egal("Restitution", r.Restitution);
        Egal("SoldeAPayer", r.SoldeAPayer);
        Egal("PrelevementsSociaux", r.PrelevementsSociaux.Total);
        Assert.NotNull(detail);
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
    }
}
