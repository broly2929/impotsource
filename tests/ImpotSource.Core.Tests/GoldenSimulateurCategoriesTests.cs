using System.Text.Json;
using ImpotSource.Core;
using ImpotSource.Regles;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Golden J5 issus du simulateur officiel impots.gouv.fr : revenus catégoriels, PFU, RFR, CEHR, CDHR, crédit 2CK, prélèvements sociaux
/// (<c>simulateur-j5-*.json</c>, foyers fictifs saisis en cases de la déclaration ; docs/decisions.md D18, cas V25 à V54).
/// </summary>
public class GoldenSimulateurCategoriesTests
{
    private const string Motif = "simulateur-j5-*.json";

    private static string Dossier => Path.Combine(AppContext.BaseDirectory, "Golden", "2025");

    private static readonly string[] MotifsExistants =
    {
        "bareme-*.json", "qf-*.json", "parts-*.json", "decote-*.json", "per-*.json", "arrondi-*.json", "simulateur-qf-*.json", "simulateur-foyer-*.json",
    };

    private static IEnumerable<string> Fichiers(string motif)
        => Directory.GetFiles(Dossier, motif).Select(Path.GetFileName).OfType<string>().OrderBy(f => f, StringComparer.Ordinal);

    public static IEnumerable<object[]> FichiersCalcul()
        => Fichiers(Motif).Where(f => !Refus(f)).Select(f => new object[] { f });

    public static IEnumerable<object[]> FichiersRefus()
        => Fichiers(Motif).Where(Refus).Select(f => new object[] { f });

    private static bool Refus(string fichier)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(Dossier, fichier)));
        return document.RootElement.TryGetProperty("Refus", out _);
    }

    private static readonly string[] CasAttendus =
    {
        "V25", "V26", "V27", "V27-refus", "V28", "V29", "V30", "V31", "V32a", "V32b", "V33", "V34", "V35", "V36", "V37", "V38", "V39a", "V39b",
        "V40a", "V40b", "V40c", "V41a", "V41b", "V42", "V43", "V44", "V45", "V46", "V47", "V47b", "V48", "V49a", "V49b", "V50", "V51",
        "V52", "V52b", "V53", "V53b", "V54",
    };

    private static readonly string[] RefusAttendus = { "V27-refus", "V37", "V48" };

    private static string Cas(string fichier)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(Dossier, fichier)));
        return document.RootElement.GetProperty("Cas").GetString()!;
    }

    [Fact]
    public void Liste_des_cas_golden_J5_attendue_sans_manquant_ni_en_trop()
    {
        var presents = Fichiers(Motif).Select(Cas).OrderBy(c => c, StringComparer.Ordinal).ToArray();
        Assert.Equal(CasAttendus.OrderBy(c => c, StringComparer.Ordinal), presents);
        Assert.Equal(presents.Length, presents.Distinct().Count());
        Assert.Equal(RefusAttendus.OrderBy(c => c, StringComparer.Ordinal), FichiersRefus().Select(f => Cas((string)f[0])).OrderBy(c => c, StringComparer.Ordinal));
    }

    [Fact]
    public void Les_motifs_des_autres_golden_n_attrapent_pas_les_golden_J5()
    {
        foreach (var motif in MotifsExistants)
        {
            Assert.DoesNotContain(Fichiers(motif), f => f.StartsWith("simulateur-j5-", StringComparison.Ordinal));
        }
    }

    [Fact]
    public void Le_motif_J5_n_attrape_aucun_golden_existant()
    {
        foreach (var f in Fichiers(Motif))
        {
            Assert.StartsWith("simulateur-j5-", f, StringComparison.Ordinal);
        }

        foreach (var motif in MotifsExistants)
        {
            Assert.NotEmpty(Fichiers(motif));
        }
    }

    private static decimal Valeur(JsonElement e, string nom)
        => e.TryGetProperty(nom, out var v) ? v.GetDecimal() : 0m;

    private static bool Option(JsonElement e, string nom)
        => e.TryGetProperty(nom, out var v) && v.GetBoolean();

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
        var d1 = new RevenusPersonne(Salaires: racine.GetProperty("Declarant1").GetProperty("Salaires").GetDecimal());

        var capitaux = racine.TryGetProperty("Capitaux", out var c)
            ? new RevenusCapitaux(
                Valeur(c, "Case2DC"), Valeur(c, "Case2FU"), Valeur(c, "Case2TS"), Valeur(c, "Case2TR"), Valeur(c, "Case2CG"), Valeur(c, "Case2BH"),
                Valeur(c, "Case2DF"), Valeur(c, "Case2CK"), Valeur(c, "Case2CA"), Option(c, "OptionBareme"))
            : null;
        var plusValues = racine.TryGetProperty("PlusValues", out var p)
            ? new PlusValuesMobilieres(Valeur(p, "Case3VG"), Valeur(p, "Case3SG"), Valeur(p, "Case3VH"))
            : null;
        var fonciers = racine.TryGetProperty("Fonciers", out var f)
            ? new RevenusFonciers(Valeur(f, "Case4BE"), Valeur(f, "Case4BA"), Valeur(f, "Case4BB"), Valeur(f, "Case4BC"), Valeur(f, "Case4BD"))
            : null;
        var charges = racine.TryGetProperty("PerDeclarant1", out var per) || racine.TryGetProperty("Charges6DE", out _)
            ? new ChargesDeductibles(
                CsgDeductible: Valeur(racine, "Charges6DE"),
                PerDeclarant1: racine.TryGetProperty("PerDeclarant1", out var per1) ? new VersementsPer(Valeur(per1, "Cotisations"), Valeur(per1, "PlafondAnnee")) : null)
            : null;
        return (racine, new Foyer(situation, d1, charges: charges, capitaux: capitaux, plusValues: plusValues, fonciers: fonciers));
    }

    private static void ControlerEnTete(JsonElement racine)
    {
        Assert.True(racine.GetProperty("FoyerFictif").GetBoolean());
        Assert.Equal("revenus 2025 / imposition 2026", racine.GetProperty("Millesime").GetString());
        var source = racine.GetProperty("Source").GetString();
        Assert.Contains("simulateur-ir-ifi.impots.gouv.fr/calcul_impot/2026/complet/", source, StringComparison.Ordinal);
        Assert.Contains("consulté le 2026-11-28", source, StringComparison.Ordinal);
        Assert.Contains("saisie", source, StringComparison.Ordinal);
        Assert.Contains("D18", source, StringComparison.Ordinal);
        Assert.Contains(racine.GetProperty("Cas").GetString()!, source, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(FichiersCalcul))]
    public void Foyer_egal_au_simulateur(string fichier)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(Dossier, fichier)));
        var (racine, foyer) = Construire(document);
        ControlerEnTete(racine);
        var parametres = FabriqueParametres.Foyer(2025);

        var r = ImpotFoyer.Calculer(foyer, parametres);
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
        Egal("RevenuFiscalReference", r.RfrRetenu);
        Egal("RevenuBrutGlobal", r.RevenuImposable.RevenuBrutGlobal);
        Egal("CsgDeductible", r.RevenuImposable.CsgDeductibleCalculee);
        Egal("Charges", r.RevenuImposable.TotalCharges);
        Egal("DeductionPer", r.RevenuImposable.DeductionPer);
        Egal("RevenuNetImposable", r.RevenuImposable.RevenuImposable);
        Egal("DroitsSimples", Bareme.ArrondirImpot(qf.ImpotAvantArrondi + qf.ReductionComplementaire, parametres.Impot.QuotientFamilial.Bareme.Arrondi).Montant);
        Egal("Decote", r.Impot.ImpotAvantDecote - r.Impot.ImpotApresDecote);
        Egal("Pfu", r.Pfu.Montant);
        Egal("Cehr", r.Cehr.Contribution);
        Egal("Cdhr", r.Cdhr.Contribution);
        Egal("ImpotAvantCredits", r.ImpotAvantCredits);
        Egal("Credit2CK", r.Credit2Ck);
        Egal("ImpotNet", r.ImpotNet);

        if (attendu.TryGetProperty("PrelevementsSociaux", out var ps))
        {
            var p = r.PrelevementsSociaux;
            void EgalPs(string cle, decimal valeur)
            {
                if (ps.TryGetProperty(cle, out var a))
                {
                    Assert.True(a.GetDecimal() == valeur, $"{fichier} : PS {cle} attendu {a.GetDecimal()}, obtenu {valeur}");
                }
            }

            EgalPs("BaseCsgCrds1110", p.BaseCsgCrds1110);
            EgalPs("MontantCsgCrds1110", p.MontantCsgCrds1110);
            EgalPs("BaseCsgCrds970", p.BaseCsgCrds970);
            EgalPs("MontantCsgCrds970", p.MontantCsgCrds970);
            EgalPs("BaseSolidarite", p.BaseSolidarite);
            EgalPs("MontantSolidarite", p.MontantSolidarite);
            EgalPs("Total", p.Total);
        }

        if (attendu.TryGetProperty("CdhrDetail", out var detail))
        {
            var cotisation20 = Math.Round(r.Cdhr.ImpotMinimum, 0, MidpointRounding.AwayFromZero);
            void EgalCdhr(string cle, decimal valeur)
            {
                if (detail.TryGetProperty(cle, out var a))
                {
                    Assert.True(a.GetDecimal() == valeur, $"{fichier} : CDHR {cle} attendu {a.GetDecimal()}, obtenu {valeur}");
                }
            }

            EgalCdhr("RevenuR", r.RevenuCdhr);
            EgalCdhr("Cotisation20", cotisation20);
            EgalCdhr("DecoteCdhr", cotisation20 - r.Cdhr.MontantA);
            EgalCdhr("ApresDecote", r.Cdhr.MontantA);
            EgalCdhr("ImpotRecalcule", r.Cdhr.MontantB);
        }

        Assert.All(r.Trace, l => Assert.False(string.IsNullOrWhiteSpace(l.Reference)));
    }

    /// <summary>Cas où le simulateur refuse la saisie (« Calcul impossible ») : le moteur rejette le foyer ou son calcul.</summary>
    [Theory]
    [MemberData(nameof(FichiersRefus))]
    public void Saisie_refusee_par_le_simulateur_rejetee_par_le_moteur(string fichier)
    {
        using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(Dossier, fichier)));
        ControlerEnTete(document.RootElement);
        Assert.StartsWith("Calcul impossible", document.RootElement.GetProperty("Refus").GetString(), StringComparison.Ordinal);
        Assert.False(document.RootElement.TryGetProperty("Attendu", out _));
        var parametres = FabriqueParametres.Foyer(2025);
        Assert.ThrowsAny<ArgumentException>(() => ImpotFoyer.Calculer(Construire(document).Foyer, parametres));
    }
}
