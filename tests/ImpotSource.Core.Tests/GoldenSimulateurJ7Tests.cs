using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Golden J7 issus du simulateur officiel impots.gouv.fr : taux de prélèvement à la source (foyer et individualisés), acomptes sur revenus fonciers et
/// régularisation (<c>simulateur-j7-*.json</c>, foyers fictifs saisis en cases de la déclaration ; docs/decisions.md D21, cas V77 à V85).
/// </summary>
public class GoldenSimulateurJ7Tests
{
    private const string Motif = "simulateur-j7-*.json";

    private static string Dossier => Path.Combine(AppContext.BaseDirectory, "Golden", "2025");

    private static readonly string[] MotifsExistants =
    {
        "bareme-*.json", "qf-*.json", "parts-*.json", "decote-*.json", "per-*.json", "arrondi-*.json", "simulateur-qf-*.json", "simulateur-foyer-*.json",
        "simulateur-verdicts-*.json", "simulateur-j5-*.json", "simulateur-j6-*.json", "simulateur-j9-*.json",
    };

    private static readonly string[] ClesAttendu =
    {
        "NombreParts", "TauxFoyer", "TauxDeclarant1", "TauxDeclarant2", "Numerateur", "Denominateur", "ImpotA", "RevenusTotauxC", "ImpotNet", "ImpotDu",
        "ImpotAvantCredits", "MontantMisEnRecouvrement", "Pfu", "Decote", "RevenuNetImposable", "AcompteMensuel", "PrelevementsSociaux", "Solde",
        "MontantRestantAPayer",
    };

    private static readonly string[] CasAttendus =
    {
        "V77", "V78", "V78b", "PFU", "FR", "PEN", "DEC", "S82", "S97", "V79", "B60", "B62", "RED", "HR", "V80", "V80b", "ENF", "I3", "I4", "I5", "MIX",
        "V82", "AC1", "AC2", "AC3", "AR10014", "AR10021", "AR10112", "R1", "R2", "R3", "R4", "R5", "R6", "R7", "V87", "V87b", "V87c",
    };

    private static IEnumerable<string> Fichiers(string motif)
        => Directory.GetFiles(Dossier, motif).Select(Path.GetFileName).OfType<string>().OrderBy(f => f, StringComparer.Ordinal);

    public static IEnumerable<object[]> FichiersJ7() => Fichiers(Motif).Select(f => new object[] { f });

    private static string Cas(string fichier)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(Dossier, fichier)));
        return document.RootElement.GetProperty("Cas").GetString()!;
    }

    [Fact]
    public void Liste_des_cas_golden_J7_attendue_sans_manquant_ni_en_trop()
    {
        var presents = Fichiers(Motif).Select(Cas).OrderBy(c => c, StringComparer.Ordinal).ToArray();
        Assert.Equal(CasAttendus.OrderBy(c => c, StringComparer.Ordinal), presents);
        Assert.Equal(presents.Length, presents.Distinct().Count());
    }

    [Fact]
    public void Les_motifs_des_autres_golden_n_attrapent_pas_les_golden_J7()
    {
        foreach (var motif in MotifsExistants)
        {
            Assert.DoesNotContain(Fichiers(motif), f => f.StartsWith("simulateur-j7-", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void Le_motif_J7_n_attrape_aucun_golden_existant()
    {
        foreach (var f in Fichiers(Motif))
        {
            Assert.StartsWith("simulateur-j7-", f, StringComparison.Ordinal);
        }

        foreach (var motif in MotifsExistants)
        {
            Assert.NotEmpty(Fichiers(motif));
        }
    }

    private static decimal Valeur(JsonElement e, string nom) => e.TryGetProperty(nom, out var v) ? v.GetDecimal() : 0m;

    private static bool Booleen(JsonElement e, string nom) => e.TryGetProperty(nom, out var v) && v.GetBoolean();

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

    /// <summary>Construit un record de cases par réflexion sur son constructeur : chaque clé JSON porte le nom d'un paramètre.</summary>
    private static T Cases<T>(JsonElement e)
    {
        var constructeur = typeof(T).GetConstructors().Single(c => c.GetParameters().All(p => p.Name!.StartsWith("Case", StringComparison.Ordinal) || p.ParameterType == typeof(bool)));
        foreach (var propriete in e.EnumerateObject())
        {
            Assert.Contains(constructeur.GetParameters(), p => p.Name == propriete.Name);
        }

        var arguments = constructeur.GetParameters()
            .Select(p => e.TryGetProperty(p.Name!, out var v) ? Convertir(v, p.ParameterType) : p.DefaultValue)
            .ToArray();
        return (T)constructeur.Invoke(arguments);
    }

    private static RevenusPersonne Personne(JsonElement e)
        => new(
            Salaires: Valeur(e, "Salaires"), FraisReels: e.TryGetProperty("FraisReels", out var f) ? f.GetDecimal() : null, Pensions: Valeur(e, "Pensions"),
            PlusDe65Ans: Booleen(e, "PlusDe65Ans"));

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
        var capitaux = racine.TryGetProperty("Capitaux", out var c) ? Cases<RevenusCapitaux>(c) : null;
        var fonciers = racine.TryGetProperty("Fonciers", out var f) ? Cases<RevenusFonciers>(f) : null;
        var d2 = racine.TryGetProperty("Declarant2", out var d) ? Personne(d) : null;
        var reductions = racine.TryGetProperty("ReductionsCredits", out var rc) ? Cases<ReductionsCreditsFoyer>(rc) : null;
        var pas = racine.TryGetProperty("PrelevementSource", out var ps) ? Cases<PrelevementSourceFoyer>(ps) : null;
        return (racine, new Foyer(situation, Personne(racine.GetProperty("Declarant1")), d2, capitaux: capitaux, fonciers: fonciers, reductionsCredits: reductions, prelevementSource: pas));
    }

    [Theory]
    [MemberData(nameof(FichiersJ7))]
    public void Foyer_egal_au_simulateur(string fichier)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(Dossier, fichier)));
        var (racine, foyer) = Construire(document);

        Assert.True(racine.GetProperty("FoyerFictif").GetBoolean());
        Assert.Equal("revenus 2025 / imposition 2026", racine.GetProperty("Millesime").GetString());
        var source = racine.GetProperty("Source").GetString();
        Assert.Contains("simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/", source, StringComparison.Ordinal);
        Assert.Contains("simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/taux/taux_pas.php", source, StringComparison.Ordinal);
        Assert.Contains("consulté le 2026-11-28", source, StringComparison.Ordinal);
        Assert.Contains("saisie", source, StringComparison.Ordinal);
        Assert.Contains("D21", source, StringComparison.Ordinal);
        Assert.Contains($"cas {racine.GetProperty("Cas").GetString()}", source, StringComparison.Ordinal);

        var r = ImpotFoyer.Calculer(foyer, FabriqueParametres.Foyer(2025));
        var pas = r.PrelevementSource;
        Assert.NotNull(pas);
        var attendu = racine.GetProperty("Attendu");
        foreach (var propriete in attendu.EnumerateObject())
        {
            Assert.Contains(propriete.Name, ClesAttendu);
        }

        void Egal(string cle, decimal valeur)
        {
            if (attendu.TryGetProperty(cle, out var a))
            {
                Assert.True(a.GetDecimal() == valeur, $"{fichier} : {cle} attendu {a.GetDecimal()}, obtenu {valeur}");
            }
        }

        var couple = foyer.Situation.Situation == SituationFamiliale.Marie;
        Assert.Equal(couple, pas!.Individualises is not null);
        Egal("NombreParts", r.Impot.QuotientFamilial.NombreParts);
        Egal("TauxFoyer", pas.TauxFoyer.Taux);
        Egal("TauxDeclarant1", pas.Individualises?.TauxDeclarant1 ?? -1m);
        Egal("TauxDeclarant2", pas.Individualises?.TauxDeclarant2 ?? -1m);
        Egal("Numerateur", pas.TauxFoyer.NumerateurE);
        Egal("Denominateur", pas.TauxFoyer.DenominateurF);
        Egal("ImpotA", pas.TauxFoyer.ImpotA);
        Egal("RevenusTotauxC", pas.TauxFoyer.RevenusTotauxC);
        Egal("ImpotNet", r.ImpotNet);
        Egal("ImpotDu", pas.Regularisation.ImpotDu);
        Egal("ImpotAvantCredits", r.ImpotAvantCredits);
        Egal("MontantMisEnRecouvrement", r.MontantMisEnRecouvrement);
        Egal("Pfu", r.Pfu.Montant);
        Egal("Decote", r.Impot.ImpotAvantDecote - r.Impot.ImpotApresDecote);
        Egal("RevenuNetImposable", r.RevenuImposable.RevenuImposable);
        Egal("AcompteMensuel", pas.Acomptes.MontantMensuelDu);
        Egal("PrelevementsSociaux", pas.Regularisation.PrelevementsSociaux);
        Egal("Solde", pas.Regularisation.Solde);
        Egal("MontantRestantAPayer", pas.Regularisation.MontantRestantAPayerTotal);
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
        Assert.All(pas.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Code)));
    }
}
