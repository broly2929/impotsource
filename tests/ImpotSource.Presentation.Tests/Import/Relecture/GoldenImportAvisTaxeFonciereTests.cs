using System.Text.Json;
using ImpotSource.Presentation.Import.Relecture;
using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Presentation.Tests.Modules;

namespace ImpotSource.Presentation.Tests.Import.Relecture;

/// <summary>
/// Golden « PDF fictif → valeurs → résultat du module Taxe foncière » (J38, étape 2) : l'avis fictif cohérent est importé (revenu net saisi à la main, lignes retenues) et le module donne les valeurs, le résultat et la
/// trace du même foyer saisi à la main, sans tolérance ; le fichier du foyer est identique octet pour octet. Valeurs attendues dans <c>golden-import-avis-taxe-fonciere-2026.json</c> (<c>"FoyerFictif": true</c>, écrites
/// à la main avec un double calcul indépendant, D47 ; figé : on ne le modifie pas pour faire passer un test).
/// </summary>
public class GoldenImportAvisTaxeFonciereTests
{
    private static JsonDocument Golden() => JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Import", "Relecture", "golden-import-avis-taxe-fonciere-2026.json")));

    private static (ChampTaxeFonciere Base, ChampTaxeFonciere Taux, ChampTaxeFonciere Cotisation)[] Colonnes(ModuleTaxeFonciere m) =>
    [
        (m.Commune.Base, m.Commune.Taux, m.Commune.Cotisation), (m.Syndicat.Base, m.Syndicat.Taux, m.Syndicat.Cotisation), (m.Epci.Base, m.Epci.Taux, m.Epci.Cotisation),
        (m.Tse.Base, m.Tse.Taux, m.Tse.Cotisation), (m.Gemapi.Base, m.Gemapi.Taux, m.Gemapi.Cotisation), (m.Teom.BaseAvis, m.Teom.Taux, m.Teom.CotisationAvis),
    ];

    private static readonly string[] NomsColonnes = ["Commune", "Syndicat", "Epci", "Tse", "Gemapi", "Teom"];

    [Fact]
    public async Task Le_pdf_importe_donne_les_valeurs_le_resultat_la_trace_et_le_fichier_du_foyer_saisi_a_la_main()
    {
        using var golden = Golden();
        var racine = golden.RootElement;
        var import = racine.GetProperty("Import");
        var attendu = racine.GetProperty("Attendu");

        // Saisie à la main : les textes du golden.
        var manuel = OutilsTaxeFonciere.Nouveau();
        manuel.RevenuNet.Texte = racine.GetProperty("RevenuNet").GetString()!;
        var colonnesManuel = Colonnes(manuel);
        for (var i = 0; i < NomsColonnes.Length; i++)
        {
            var c = import.GetProperty(NomsColonnes[i]);
            colonnesManuel[i].Base.Texte = c.GetProperty("Base").GetString()!;
            colonnesManuel[i].Taux.Texte = c.GetProperty("Taux").GetString()!;
            colonnesManuel[i].Cotisation.Texte = c.GetProperty("Cotisation").GetString()!;
        }

        manuel.TotalAvis.Texte = import.GetProperty("TotalAvis").GetString()!;
        manuel.MontantAPayerAvis.Texte = import.GetProperty("MontantAPayerAvis").GetString()!;

        // Import du PDF fictif.
        var banc = new ImportAvisTaxeFonciereBanc();
        banc.Tf.RevenuNet.Texte = racine.GetProperty("RevenuNet").GetString()!;
        Assert.True(await banc.ImporterAsync(ImportAvisTaxeFonciereTests.AvisCoherent().Pdf()));
        var importe = banc.Tf;

        // Valeurs écrites par l'import : les textes du golden.
        var colonnes = Colonnes(importe);
        for (var i = 0; i < NomsColonnes.Length; i++)
        {
            var c = import.GetProperty(NomsColonnes[i]);
            Assert.Equal(c.GetProperty("Base").GetString(), colonnes[i].Base.Texte);
            Assert.Equal(c.GetProperty("Taux").GetString(), colonnes[i].Taux.Texte);
            Assert.Equal(c.GetProperty("Cotisation").GetString(), colonnes[i].Cotisation.Texte);
        }

        Assert.Equal(import.GetProperty("TotalAvis").GetString(), importe.TotalAvis.Texte);
        Assert.Equal(import.GetProperty("MontantAPayerAvis").GetString(), importe.MontantAPayerAvis.Texte);
        Assert.True(importe.FraisTfpbEtGemapi.EstVide && importe.FraisSyndicatsEtTaxeIdf.EstVide && importe.FraisTse.EstVide && importe.FraisTeom.EstVide);

        // Résultat : celui du golden et celui de la saisie à la main, sans tolérance.
        Assert.Equal(EtatCalcul.Calcule, importe.EtatCalcul);
        var r = importe.Resultat!;
        var lignes = attendu.GetProperty("Lignes").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetDecimal(), StringComparer.Ordinal);
        Assert.Equal(lignes.Keys.OrderBy(k => k, StringComparer.Ordinal), importe.LignesControle.Select(l => l.Code).OrderBy(k => k, StringComparer.Ordinal));
        foreach (var (code, valeur) in lignes)
        {
            Assert.True(valeur == r.Ligne(code).Recalcul, $"{code} : attendu {valeur}, obtenu {r.Ligne(code).Recalcul}");
        }

        var ecarts = attendu.GetProperty("Ecarts").EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetDecimal(), StringComparer.Ordinal);
        Assert.Equal(ecarts.Keys.OrderBy(k => k, StringComparer.Ordinal), importe.LignesControle.Where(l => l.Ecart.Length > 0).Select(l => l.Code).OrderBy(k => k, StringComparer.Ordinal));
        foreach (var (code, valeur) in ecarts)
        {
            Assert.True(valeur == r.Ligne(code).Ecart, $"écart {code} : attendu {valeur}, obtenu {r.Ligne(code).Ecart}");
        }

        Assert.Equal(attendu.GetProperty("TotalCotisations").GetDecimal(), r.TotalCotisations);
        Assert.Equal(attendu.GetProperty("TotalFrais").GetDecimal(), r.TotalFrais);
        Assert.Equal(attendu.GetProperty("Total").GetDecimal(), r.Total);
        Assert.Equal(attendu.GetProperty("MontantAPayer").GetDecimal(), r.MontantAPayer);
        Assert.Equal(attendu.GetProperty("TotalAlternatif").GetDecimal(), r.TotalAlternatif);
        Assert.Equal(attendu.GetProperty("EcartGlobal").GetDecimal(), r.EcartGlobal);
        Assert.Equal(attendu.GetProperty("Conforme").GetBoolean(), r.Conforme);
        Assert.False(importe.AEcart);

        // Même résultat, même trace, même fichier que la saisie à la main.
        Assert.Equal(manuel.EtatCalcul, importe.EtatCalcul);
        Assert.Equal(manuel.Resultat!.Total, r.Total);
        Assert.Equal(manuel.Resultat.Lignes.Select(l => (l.Code, l.Recalcul, l.Avis, l.Ecart)).ToArray(), r.Lignes.Select(l => (l.Code, l.Recalcul, l.Avis, l.Ecart)).ToArray());
        Assert.Equal(manuel.Trace, importe.Trace);
        Assert.Equal(manuel.TotalAffiche, importe.TotalAffiche);
        Assert.Equal(manuel.MontantAPayerAffiche, importe.MontantAPayerAffiche);
        Assert.Equal(manuel.EcrireSection()!.ToJsonString(), importe.EcrireSection()!.ToJsonString());

        // Le contrôle de la relecture, calculé avant l'écriture, donnait « réussi » partout, et le total des frais lu (59) valait le recalcul.
        var relecture = Assert.Single(banc.Dialogues.RelecturesRecues);
        Assert.Equal(attendu.GetProperty("FraisLusSurLAvis").GetDecimal(), r.TotalFrais);
        Assert.DoesNotContain(relecture.Controles, c => c.Etat == EtatControle.Ecart);
    }
}
