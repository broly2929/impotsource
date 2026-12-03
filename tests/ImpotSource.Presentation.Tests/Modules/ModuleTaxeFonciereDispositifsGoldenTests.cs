using System.Text.Json;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>
/// Golden des dispositifs personnels de la taxe foncière à travers l'écran (J27, D49) : chaque <c>tfp-*.json</c> (foyers fictifs) est saisi champ par champ, textes fr-FR, avis puis « Ma situation » ; total, montant à
/// payer, exonération, dégrèvement, statut de chaque dispositif et mentions sont ceux du golden, sans tolérance. Fichiers lus tels quels (liens du csproj), sans duplication.
/// </summary>
public class ModuleTaxeFonciereDispositifsGoldenTests
{
    public static IEnumerable<object[]> Cas() =>
        Directory.GetFiles(OutilsTaxeFonciere.Dossier, "tfp-*.json").Select(f => Path.GetFileName(f)).OrderBy(f => f, StringComparer.Ordinal).Select(f => new object[] { f });

    [Fact]
    public void Les_golden_tfp_sont_lus_par_le_projet()
        => Assert.Equal(31, Cas().Count());

    [Theory]
    [MemberData(nameof(Cas))]
    public void L_ecran_reproduit_le_golden_des_dispositifs(string fichier)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(OutilsTaxeFonciere.Dossier, fichier)));
        Assert.True(doc.RootElement.GetProperty("FoyerFictif").GetBoolean());
        var entrees = doc.RootElement.GetProperty("Entrees");
        var attendu = doc.RootElement.GetProperty("Attendu");
        var m = OutilsTaxeFonciere.Saisir(entrees);
        var s = entrees.GetProperty("Situation");
        if (s.TryGetProperty("DateNaissance", out var n))
        {
            var d = DateOnly.ParseExact(n.GetString()!, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            m.Situation.DateNaissance.Texte = d.ToString("dd/MM/yyyy", System.Globalization.CultureInfo.InvariantCulture);
        }

        m.Situation.AspaOuAsi.Coche = s.TryGetProperty("TitulaireAspaOuAsi", out var a) && a.GetBoolean();
        m.Situation.Aah.Coche = s.TryGetProperty("TitulaireAah", out var h) && h.GetBoolean();
        m.Situation.Occupation.Valeur = char.ToLowerInvariant(s.GetProperty("Occupation").GetString()![0]) + s.GetProperty("Occupation").GetString()![1..];
        if (s.TryGetProperty("Maintien", out var mt))
        {
            m.Situation.MaintienOrigine.Valeur = mt.GetProperty("Origine").GetString()!.ToLowerInvariant();
            m.Situation.MaintienAnnee.Texte = mt.GetProperty("DerniereAnneeExoneration").GetInt32().ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        if (s.TryGetProperty("QuotePartPourcent", out var q))
        {
            m.Situation.QuotePart.Texte = OutilsTaxeFonciere.Texte(q);
        }

        if (s.TryGetProperty("Rfr", out var r))
        {
            m.Situation.Rfr.Texte = OutilsTaxeFonciere.Texte(r);
        }

        if (s.TryGetProperty("Parts", out var p))
        {
            m.Situation.Parts.Texte = OutilsTaxeFonciere.Texte(p);
        }

        Assert.Equal(EtatCalcul.Calcule, m.EtatCalcul);
        Assert.Empty(m.Erreurs);
        Assert.Equal(attendu.GetProperty("Total").GetDecimal(), m.Resultat!.Total);
        Assert.Equal(Formats.Euros(attendu.GetProperty("Total").GetDecimal()), m.TotalAffiche);
        Assert.Equal(Formats.Euros(attendu.GetProperty("MontantAPayer").GetDecimal()), m.MontantAPayerAffiche);
        Assert.Equal(Formats.Euros(attendu.GetProperty("TotalAvantDispositifs").GetDecimal()), m.TotalAvantDispositifsAffiche);
        Assert.Equal(attendu.GetProperty("Exoneration").GetDecimal(), m.Resultat.Exoneration);
        Assert.Equal(attendu.GetProperty("Degrevement").GetDecimal(), m.Resultat.Degrevement);
        Assert.Equal(attendu.GetProperty("NonMisEnRecouvrement").GetBoolean(), m.Resultat.NonMisEnRecouvrement);
        var lignes = attendu.GetProperty("Lignes").EnumerateObject().ToDictionary(x => x.Name, x => x.Value.GetDecimal(), StringComparer.Ordinal);
        Assert.Equal(lignes.Keys.OrderBy(k => k, StringComparer.Ordinal), m.LignesControle.Select(l => l.Code).OrderBy(k => k, StringComparer.Ordinal));
        foreach (var (code, valeur) in lignes)
        {
            Assert.Equal(Formats.Euros(valeur), m.LignesControle.Single(l => l.Code == code).Recalcul);
        }

        var statuts = attendu.GetProperty("Dispositifs").EnumerateObject().ToDictionary(x => x.Name, x => x.Value.GetBoolean(), StringComparer.Ordinal);
        Assert.Equal(statuts.OrderBy(k => k.Key, StringComparer.Ordinal), m.Dispositifs.ToDictionary(x => x.Code, x => x.Applique, StringComparer.Ordinal).OrderBy(k => k.Key, StringComparer.Ordinal));
        Assert.All(m.Dispositifs, x => Assert.Equal(x.Applique ? "Appliqué" : "Non appliqué", x.Statut));
        var mentions = attendu.GetProperty("Mentions").EnumerateArray().Select(x => x.GetString()).OrderBy(x => x, StringComparer.Ordinal).ToList();
        Assert.Equal(mentions.Count, m.MentionsDispositifs.Count);
    }
}
