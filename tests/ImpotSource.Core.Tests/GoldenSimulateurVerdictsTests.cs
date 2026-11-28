using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Golden issus des verdicts du simulateur officiel impots.gouv.fr pour les cas V01 à V24 (jalons J1 à J4), V08 et V55
/// (<c>simulateur-verdicts-*.json</c>, foyers fictifs saisis en cases de la déclaration ;
/// docs/fiscal/a-verifier-simulateur.md).
/// </summary>
public class GoldenSimulateurVerdictsTests
{
    private const string Motif = "simulateur-verdicts-*.json";

    private static string Dossier => Path.Combine(AppContext.BaseDirectory, "Golden", "2025");

    public static IEnumerable<object[]> Fichiers()
        => Directory.GetFiles(Dossier, Motif).Select(Path.GetFileName).OfType<string>().OrderBy(f => f, StringComparer.Ordinal)
            .Select(f => new object[] { f });

    private static decimal Valeur(JsonElement e, string nom) => e.TryGetProperty(nom, out var v) ? v.GetDecimal() : 0m;

    private static RevenusPersonne Personne(JsonElement e)
        => new(
            Valeur(e, "Salaires"),
            e.TryGetProperty("FraisReels", out var f) ? f.GetDecimal() : null,
            Valeur(e, "Pensions"),
            e.TryGetProperty("PlusDe65Ans", out var a) && a.GetBoolean());

    private static Foyer Construire(JsonElement racine)
    {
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
        var d2 = racine.TryGetProperty("Declarant2", out var e2) ? Personne(e2) : null;
        ChargesDeductibles? charges = null;
        if (racine.TryGetProperty("Charges", out var c))
        {
            charges = new ChargesDeductibles(
                CsgDeductible: Valeur(c, "Case6DE"),
                AutresPensionsAlimentaires: Valeur(c, "Case6GU"),
                PerDeclarant1: c.TryGetProperty("Per1", out var p)
                    ? new VersementsPer(Valeur(p, "Cotisations"), Valeur(p, "PlafondAnnee"), Valeur(p, "NonUtilisesN1"))
                    : null);
        }

        return new Foyer(situation, Personne(racine.GetProperty("Declarant1")), d2, charges: charges);
    }

    [Fact]
    public void Golden_verdicts_presents() => Assert.NotEmpty(Fichiers());

    [Theory]
    [MemberData(nameof(Fichiers))]
    public void Foyer_egal_au_simulateur(string fichier)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(Dossier, fichier)));
        var racine = document.RootElement;
        Assert.True(racine.GetProperty("FoyerFictif").GetBoolean());
        Assert.Equal("revenus 2025 / imposition 2026", racine.GetProperty("Millesime").GetString());
        var source = racine.GetProperty("Source").GetString();
        Assert.Contains("simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/", source, StringComparison.Ordinal);
        Assert.Contains("consulté le 2026-11-28", source, StringComparison.Ordinal);
        Assert.Contains("saisie", source, StringComparison.Ordinal);
        Assert.Contains(racine.GetProperty("Cas").GetString()!, source, StringComparison.Ordinal);

        var parametres = FabriqueParametres.Foyer(2025);
        var r = ImpotFoyer.Calculer(Construire(racine), parametres);
        var qf = r.Impot.QuotientFamilial;
        var attendu = racine.GetProperty("Attendu");

        void Egal(string cle, decimal valeur)
        {
            if (attendu.TryGetProperty(cle, out var a))
            {
                Assert.True(a.GetDecimal() == valeur, $"{fichier} : {cle} attendu {a.GetDecimal()}, obtenu {valeur}");
            }
        }

        Egal("NombreParts", qf.NombreParts);
        Egal("RevenuBrutGlobal", r.RevenuImposable.RevenuBrutGlobal);
        Egal("RevenuNetImposable", r.RevenuImposable.RevenuImposable);
        Egal("RevenuFiscalReference", r.RfrRetenu);
        Egal("DroitsSimples", Bareme.ArrondirImpot(qf.ImpotAvantArrondi + qf.ReductionComplementaire, parametres.Impot.QuotientFamilial.Bareme.Arrondi).Montant);
        Egal("Cehr", r.Cehr.Contribution);
        Egal("ImpotAvantCredits", r.ImpotAvantCredits);
        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
    }
}
