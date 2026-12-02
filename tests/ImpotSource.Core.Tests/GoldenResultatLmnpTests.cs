using System.Globalization;
using System.Text.Json;
using ImpotSource.Core;

namespace ImpotSource.Core.Tests;

/// <summary>
/// Golden de la location meublée au réel (D43), exercice 2025 : <c>lmnp-res-*.json</c>. J18 : huit cas construits (C1 à C8). J19 : quatre exemples officiels transposés (E1 à E4, BOFiP de l'art. 39 C)
/// et des cas construits qui remplacent ou complètent ceux de J18. Foyers fictifs. Les golden figés de J18 faux selon les sous-fiches de l'art. 39 C ne sont JAMAIS modifiés : ils sont inscrits dans
/// <see cref="Remplaces"/> avec leur successeur et exclus de la théorie. Les montants sont comparés sans tolérance.
/// </summary>
public class GoldenResultatLmnpTests
{
    /// <summary>Golden figés de J18 dont la lecture est contredite par les sous-fiches de l'art. 39 C (lecture de J19) : fichier, successeur et motif. Les fichiers restent intacts.</summary>
    internal static readonly IReadOnlyDictionary<string, (string Successeur, string Motif)> Remplaces = new Dictionary<string, (string, string)>(StringComparer.Ordinal)
    {
        ["lmnp-res-C5.json"] = ("lmnp-res-C9.json", "limite de l'art. 39 C II appréciée globalement par titulaire et non par bien (BOI-BIC-AMT-20-40-10-20-20170301 § 100) : titulaire 2 000 et non 4 000 (V109)"),
        ["lmnp-res-C6.json"] = ("lmnp-res-C10.json", "valeur locative de l'occupation privée exclue du loyer acquis de la limite (BOI-BIC-AMT-20-40-10-20-20170301 § 50) : fiscal 1 000 et non 0 (V117)"),
        ["lmnp-res-C14.json"] = ("lmnp-res-C16.json", "fraction exclue répartie au prorata des loyers nets des biens concernés (BOI-BIC-AMT-20-40-10-20-20170301 § 100, al. 2) et non des excédents de dotation : A 2 100 et B 900 (V120)"),
        ["lmnp-res-C15.json"] = ("lmnp-res-C17.json", "dotation de l'exercice de cession calculée prorata temporis jusqu'à la date de cession (BOI-BIC-AMT-20-10-20120912 § 250, al. 1) et non entière : 600 et non 3 000 (V123)"),
    };

    private static string Dossier => Path.Combine(AppContext.BaseDirectory, "Golden", "2025");

    private static IEnumerable<string> Fichiers()
        => Directory.GetFiles(Dossier, "lmnp-res-*.json").Select(Path.GetFileName).OfType<string>().OrderBy(f => f, StringComparer.Ordinal);

    public static IEnumerable<object[]> Cas() => Fichiers().Where(f => !Remplaces.ContainsKey(f)).Select(f => new object[] { f });

    private static JsonDocument Lire(string fichier) => JsonDocument.Parse(File.ReadAllText(Path.Combine(Dossier, fichier)));

    [Fact]
    public void Les_golden_existent_et_sont_marques_fictifs_avec_leur_nature_et_leur_source()
    {
        var fichiers = Fichiers().ToList();
        foreach (var attendu in new[] { "C1", "C2", "C3", "C4", "C5", "C6", "C7", "C8", "C9", "C10", "C11", "C12", "C13", "C14", "C15", "C16", "C17", "C18", "E1", "E2", "E3", "E4" })
        {
            Assert.Contains($"lmnp-res-{attendu}.json", fichiers);
        }

        foreach (var f in fichiers)
        {
            using var d = Lire(f);
            var r = d.RootElement;
            Assert.True(r.GetProperty("FoyerFictif").GetBoolean(), f);
            Assert.False(string.IsNullOrWhiteSpace(r.GetProperty("Millesime").GetString()), f);
            var nature = r.GetProperty("Nature").GetString();
            var source = r.GetProperty("Source").GetString()!;
            Assert.False(string.IsNullOrWhiteSpace(r.GetProperty("Calcul").GetString()), f);
            if (nature == "exemple officiel transposé")
            {
                Assert.Contains("BOI-BIC-AMT-20-40-10", source, StringComparison.Ordinal);
                Assert.Contains("§", source, StringComparison.Ordinal);
                Assert.Contains("2026-11-30", source, StringComparison.Ordinal);
            }
            else
            {
                Assert.Equal("construit", nature);
                Assert.Contains("CGI art. 39 C", source, StringComparison.Ordinal);
                Assert.Contains("V108", source, StringComparison.Ordinal);
            }
        }

        foreach (var officiel in new[] { "E1", "E2", "E3", "E4" })
        {
            using var d = Lire($"lmnp-res-{officiel}.json");
            Assert.Equal("exemple officiel transposé", d.RootElement.GetProperty("Nature").GetString());
        }
    }

    [Fact]
    public void Chaque_golden_remplace_a_un_successeur_existant_non_remplace_et_reste_present()
    {
        var fichiers = Fichiers().ToHashSet(StringComparer.Ordinal);
        Assert.NotEmpty(Remplaces);
        foreach (var (remplace, (successeur, motif)) in Remplaces)
        {
            Assert.Contains(remplace, fichiers);
            Assert.Contains(successeur, fichiers);
            Assert.False(Remplaces.ContainsKey(successeur), successeur);
            Assert.False(string.IsNullOrWhiteSpace(motif), remplace);
        }
    }

    [Fact]
    public void Les_golden_remplaces_sont_exclus_de_la_theorie()
    {
        var theorie = Cas().Select(c => (string)c[0]).ToList();
        foreach (var remplace in Remplaces.Keys)
        {
            Assert.DoesNotContain(remplace, theorie);
        }

        Assert.Contains("lmnp-res-C9.json", theorie);
        Assert.Contains("lmnp-res-C16.json", theorie);
        Assert.Contains("lmnp-res-C17.json", theorie);
        Assert.Contains("lmnp-res-C18.json", theorie);
        Assert.Contains("lmnp-res-E4.json", theorie);
    }

    [Theory]
    [MemberData(nameof(Cas))]
    public void Le_moteur_reproduit_le_golden(string fichier) => Verifier(Path.Combine(Dossier, fichier));

    /// <summary>Lecteur et comparaison communs aux golden de <c>Golden/2025</c> et aux jeux « construits, guide » de <c>Golden/Guide</c> (J22).</summary>
    internal static ResultatLmnpReel Verifier(string chemin)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(chemin));
        var racine = doc.RootElement;
        var option = Enum.Parse<OptionFraisAcquisition>(racine.GetProperty("OptionFraisAcquisition").GetString()!);
        var biens = racine.GetProperty("Biens").EnumerateArray().Select(Bien).ToList();
        var exercices = racine.GetProperty("Exercices").EnumerateArray().Select(Exercice).ToList();
        var titulaires = racine.TryGetProperty("Titulaires", out var t) ? t.EnumerateArray().Select(Titulaire).ToList() : [];
        var r = CalculResultatLmnp.Calculer(biens, option, racine.GetProperty("Exercice").GetInt32(), exercices, racine.GetProperty("ComptabiliteSuperSimplifiee").GetBoolean(), titulaires);
        var attendu = racine.GetProperty("Attendu");

        var attendusBiens = attendu.GetProperty("Biens").EnumerateArray().ToList();
        Assert.Equal(attendusBiens.Count, r.Biens.Count);
        for (var i = 0; i < attendusBiens.Count; i++)
        {
            var a = attendusBiens[i];
            var b = r.Biens[i];
            Assert.Equal(a.GetProperty("Identifiant").GetString(), b.Identifiant);
            Assert.Equal(Dec(a, "Recettes"), b.Recettes);
            Assert.Equal(Dec(a, "AutresCharges"), b.AutresCharges);
            Assert.Equal(Dec(a, "Dotation"), b.Dotation);
            Assert.Equal(Dec(a, "Plafond"), b.Plafond);
            Assert.Equal(Dec(a, "DotationDeduite"), b.DotationDeduite);
            Assert.Equal(Dec(a, "DiffereExercice"), b.DiffereExercice);
            Assert.Equal(Differes(a, "DifferesImputes"), b.DifferesImputes);
            Assert.Equal(Differes(a, "StockFin"), b.StockFin);
            Assert.Equal(Dec(a, "ResultatComptable"), b.ResultatComptable);
            Assert.Equal(Dec(a, "ResultatFiscal"), b.ResultatFiscal);
            Assert.Equal(Dec(a, "Reintegration"), b.Reintegration);
            Assert.Equal(Dec(a, "Deduction"), b.Deduction);
            Assert.Equal(Dec(a, "CumulPratique"), b.CumulPratique);
            Assert.Equal(Dec(a, "CumulAdmis"), b.CumulAdmis);
            if (a.TryGetProperty("StockEteint", out _))
            {
                Assert.Equal(Differes(a, "StockEteint"), b.Suivi.Eteint);
            }
            else
            {
                Assert.Empty(b.Suivi.Eteint);
            }
        }

        var attendusLiasses = attendu.GetProperty("Liasses").EnumerateArray().ToList();
        Assert.Equal(attendusLiasses.Count, r.Liasses.Count);
        for (var i = 0; i < attendusLiasses.Count; i++)
        {
            var a = attendusLiasses[i];
            var l = r.Liasses[i];
            Assert.Equal(a.GetProperty("Titulaire").GetString(), l.Titulaire.ToString());
            Lignes(a.GetProperty("Exactes"), l.Exactes);
            Lignes(a.GetProperty("Arrondies"), l.Arrondies);
            Assert.Equal(Dec(a, "ResultatFiscalArrondiSurExact"), l.ResultatFiscalArrondiSurExact);
        }

        return r;
    }

    private static void Lignes(JsonElement a, Lignes2033BLmnp l)
    {
        Assert.Equal(Dec(a, "L218"), l.L218Recettes);
        Assert.Equal(Dec(a, "L242"), l.L242AutresChargesExternes);
        Assert.Equal(Dec(a, "L244"), l.L244ImpotsTaxes);
        Assert.Equal(Dec(a, "L294"), l.L294ChargesFinancieres);
        Assert.Equal(Dec(a, "FraisAcquisitionEnCharge"), l.FraisAcquisitionEnCharge);
        Assert.Equal(Dec(a, "VncSorties"), l.VncSorties);
        Assert.Equal(Dec(a, "L254"), l.L254Dotations);
        Assert.Equal(Dec(a, "L310"), l.L310ResultatComptable);
        Assert.Equal(Dec(a, "L318"), l.L318Reintegration);
        Assert.Equal(Dec(a, "L350"), l.L350Deduction);
        Assert.Equal(Dec(a, "L352"), l.L352Benefice);
        Assert.Equal(Dec(a, "L354"), l.L354Deficit);
        Assert.Equal(Dec(a, "ResultatFiscal"), l.ResultatFiscal);
    }

    private static decimal Dec(JsonElement e, string nom) => e.GetProperty(nom).GetDecimal();

    private static List<AmortissementDiffere> Differes(JsonElement e, string nom)
        => e.GetProperty(nom).EnumerateArray().Select(d => new AmortissementDiffere(d.GetProperty("Annee").GetInt32(), Dec(d, "Montant"))).ToList();

    private static DateOnly Date(string s) => DateOnly.ParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static BienMeuble Bien(JsonElement b)
    {
        var acquisition = b.GetProperty("DateAcquisition");
        return new BienMeuble(
            b.GetProperty("Identifiant").GetString()!, b.GetProperty("Libelle").GetString()!, Enum.Parse<TitulaireLmnp>(b.GetProperty("Titulaire").GetString()!),
            Dec(b, "FraisAcquisition"), b.GetProperty("Immobilisations").EnumerateArray().Select(Immo).ToList(),
            acquisition.ValueKind == JsonValueKind.Null ? null : Date(acquisition.GetString()!));
    }

    private static Immobilisation Immo(JsonElement i)
    {
        var duree = i.GetProperty("DureeAnnees");
        var sortie = i.GetProperty("Sortie");
        return new Immobilisation(
            i.GetProperty("Libelle").GetString()!, Enum.Parse<NatureImmobilisation>(i.GetProperty("Nature").GetString()!), Dec(i, "ValeurOrigine"),
            duree.ValueKind == JsonValueKind.Null ? null : duree.GetInt32(), Date(i.GetProperty("MiseEnService").GetString()!),
            sortie.ValueKind == JsonValueKind.Null ? null : Date(sortie.GetString()!));
    }

    private static DateOnly? DateFacultative(JsonElement e, string nom)
        => e.TryGetProperty(nom, out var d) && d.ValueKind != JsonValueKind.Null ? Date(d.GetString()!) : null;

    private static ChargeLmnp Charge(JsonElement c)
        => new(c.GetProperty("Libelle").GetString()!, Enum.Parse<NatureChargeLmnp>(c.GetProperty("Nature").GetString()!), Dec(c, "Montant"));

    private static ExerciceBienMeuble Exercice(JsonElement e)
        => new(
            e.GetProperty("Bien").GetString()!, Dec(e, "Loyers"), Dec(e, "ValeurLocativeOccupationPrivee"), e.GetProperty("Charges").EnumerateArray().Select(Charge).ToList(),
            Differes(e, "DifferesAnterieurs"), e.TryGetProperty("NonLoue", out var nonLoue) && nonLoue.GetBoolean(),
            DateFacultative(e, "DebutLocation"), DateFacultative(e, "FinLocation"), DateFacultative(e, "Cession"));

    private static ExerciceTitulaireLmnp Titulaire(JsonElement t)
        => new(Enum.Parse<TitulaireLmnp>(t.GetProperty("Titulaire").GetString()!), t.GetProperty("ChargesNonAfferentes").EnumerateArray().Select(Charge).ToList(),
            t.TryGetProperty("RecettesCotisationsSociales", out var c) && c.GetBoolean());
}
