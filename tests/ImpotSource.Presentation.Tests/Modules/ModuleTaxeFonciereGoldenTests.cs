using System.Text.Json;

namespace ImpotSource.Presentation.Tests.Modules;

/// <summary>
/// Golden de la taxe foncière à travers l'écran (J26, D48) : les avis fictifs A1 (conforme) et A2 (écart de 1 € sur la commune) du jalon J25 sont saisis champ par champ dans le module, en textes fr-FR ; recalcul, avis,
/// écart de chaque ligne, total, montant à payer, écart global et conformité sont identiques au golden, sans tolérance. Les fichiers sont lus tels quels (liens du csproj), sans duplication des valeurs.
/// </summary>
public class ModuleTaxeFonciereGoldenTests
{
    [Theory]
    [InlineData("tf-A1")]
    [InlineData("tf-A2")]
    public void L_ecran_reproduit_le_golden_sans_tolerance(string cas)
    {
        using var doc = OutilsTaxeFonciere.Golden(cas);
        Assert.True(doc.RootElement.GetProperty("FoyerFictif").GetBoolean());
        var attendu = doc.RootElement.GetProperty("Attendu");
        var m = OutilsTaxeFonciere.Saisir(doc.RootElement.GetProperty("Entrees"));

        Assert.Equal(EtatCalcul.Calcule, m.EtatCalcul);
        Assert.Empty(m.Erreurs);
        var r = m.Resultat!;
        var lignes = attendu.GetProperty("Lignes").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetDecimal(), StringComparer.Ordinal);
        Assert.Equal(lignes.Keys.OrderBy(k => k, StringComparer.Ordinal), m.LignesControle.Select(l => l.Code).OrderBy(k => k, StringComparer.Ordinal));
        foreach (var (code, valeur) in lignes)
        {
            Assert.True(valeur == r.Ligne(code).Recalcul, $"{cas} {code} : attendu {valeur}, obtenu {r.Ligne(code).Recalcul}");
            Assert.Equal(Formats.Euros(valeur), m.LignesControle.Single(l => l.Code == code).Recalcul);
        }

        var ecarts = attendu.GetProperty("Ecarts").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetDecimal(), StringComparer.Ordinal);
        Assert.Equal(ecarts.Keys.OrderBy(k => k, StringComparer.Ordinal), m.LignesControle.Where(l => l.Ecart.Length > 0).Select(l => l.Code).OrderBy(k => k, StringComparer.Ordinal));
        foreach (var (code, valeur) in ecarts)
        {
            Assert.True(valeur == r.Ligne(code).Ecart, $"{cas} écart {code} : attendu {valeur}, obtenu {r.Ligne(code).Ecart}");
            var affichee = m.LignesControle.Single(l => l.Code == code);
            Assert.Equal(Formats.EcartEuros(valeur), affichee.Ecart);
            Assert.Equal(valeur != 0m, affichee.EnEcart);
            Assert.Equal(Formats.Euros(r.Ligne(code).Avis!.Value), affichee.Avis);
        }

        Assert.Equal(attendu.GetProperty("TotalCotisations").GetDecimal(), r.TotalCotisations);
        Assert.Equal(attendu.GetProperty("TotalFrais").GetDecimal(), r.TotalFrais);
        Assert.Equal(attendu.GetProperty("Total").GetDecimal(), r.Total);
        Assert.Equal(attendu.GetProperty("MontantAPayer").GetDecimal(), r.MontantAPayer);
        Assert.Equal(attendu.GetProperty("NonMisEnRecouvrement").GetBoolean(), r.NonMisEnRecouvrement);
        Assert.Equal(attendu.GetProperty("TotalAlternatif").GetDecimal(), r.TotalAlternatif);
        Assert.Equal(attendu.GetProperty("EcartGlobal").GetDecimal(), r.EcartGlobal);
        Assert.Equal(attendu.GetProperty("Conforme").GetBoolean(), r.Conforme);
        Assert.Equal(Formats.Euros(attendu.GetProperty("Total").GetDecimal()), m.TotalAffiche);
        Assert.Equal(Formats.Euros(attendu.GetProperty("MontantAPayer").GetDecimal()), m.MontantAPayerAffiche);
        Assert.Equal(attendu.GetProperty("EcartGlobal").GetDecimal() != 0m, m.AEcart);
    }

    [Fact]
    public void A2_affiche_l_ecart_de_1_euro_sur_la_commune_et_sa_consequence_sur_le_total_et_le_montant_a_payer()
    {
        using var doc = OutilsTaxeFonciere.Golden("tf-A2");
        var m = OutilsTaxeFonciere.Saisir(doc.RootElement.GetProperty("Entrees"));
        Assert.Contains("Écart de 1 € sur la ligne Commune", m.MessagesEcart);
        Assert.Contains("Écart de 1 € sur la ligne Total", m.MessagesEcart);
        Assert.Contains("Écart de 1 € sur la ligne Montant à payer", m.MessagesEcart);
        Assert.Equal(3, m.MessagesEcart.Count);
        var alternatif = doc.RootElement.GetProperty("Attendu").GetProperty("TotalAlternatif").GetDecimal();
        Assert.Contains(Formats.Euros(alternatif), m.MessageArrondi, StringComparison.Ordinal);
        Assert.Contains("V132", m.MessageArrondi, StringComparison.Ordinal);
    }

    [Fact]
    public void A1_est_conforme_sans_aucun_message_d_ecart()
    {
        using var doc = OutilsTaxeFonciere.Golden("tf-A1");
        var m = OutilsTaxeFonciere.Saisir(doc.RootElement.GetProperty("Entrees"));
        Assert.Empty(m.MessagesEcart);
        Assert.Equal(string.Empty, m.MessageArrondi);
        Assert.True(m.Resultat!.Conforme);
    }

    [Fact]
    public void Les_textes_saisis_a_partir_du_golden_sont_en_fr_FR_virgule_decimale()
    {
        using var doc = OutilsTaxeFonciere.Golden("tf-A1");
        var m = OutilsTaxeFonciere.Saisir(doc.RootElement.GetProperty("Entrees"));
        Assert.Equal("28,34", m.Commune.Taux.Texte);
        Assert.Equal("5,6", m.Teom.Taux.Texte);
        Assert.Equal("3500", m.RevenuNet.Texte);
        Assert.True(m.CasParticuliersOuverts);
        Assert.True(m.TeomOuverte);
    }
}
