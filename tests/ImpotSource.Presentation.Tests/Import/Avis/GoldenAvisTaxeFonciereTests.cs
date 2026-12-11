using System.Globalization;
using System.Text.Json;
using ImpotSource.Presentation.Import.Avis;
using ImpotSource.Presentation.Import.Pdf;
using ImpotSource.Presentation.Tests.Import.Lecture;

namespace ImpotSource.Presentation.Tests.Import.Avis;

/// <summary>
/// Golden « PDF → valeurs attendues » de l'avis de taxe foncière fictif (J38, étape 1) : PDF généré en mémoire (<see cref="AvisTaxeFonciereFictif.Pdf"/>), valeurs, niveaux et contrôles attendus dans
/// <c>golden-avis-taxe-fonciere-2026.json</c> (<c>"FoyerFictif": true</c>, écrit à la main à partir des montants inventés, jamais d'une sortie du moteur ; figé comme les golden : on ne le modifie pas pour faire passer un test).
/// </summary>
public class GoldenAvisTaxeFonciereTests
{
    private static JsonDocument Golden() => JsonDocument.Parse(File.ReadAllText(DocumentDemo.Chemin("golden-avis-taxe-fonciere-2026.json")));

    [Fact]
    public void Le_pdf_fictif_donne_les_valeurs_les_niveaux_et_les_controles_du_golden()
    {
        using var golden = Golden();
        var racine = golden.RootElement;

        var r = LectureAvisTaxeFonciere.Lire(ExtracteurPdf.ExtraireMotsDiagnostiques(new AvisTaxeFonciereFictif().Pdf()));

        Assert.True(r.EstReconnu, r.Message);
        Assert.True(racine.GetProperty("FoyerFictif").GetBoolean());
        Assert.Equal("avis-taxe-fonciere-2026", racine.GetProperty("Descripteur").GetString());
        Assert.Equal(AvisTaxeFonciereFictif.Descripteur().Postes.Count, racine.GetProperty("Valeurs").GetArrayLength());
        Assert.Equal(racine.GetProperty("Millesime").GetInt32(), r.Millesime);
        var attendues = racine.GetProperty("Valeurs").EnumerateArray().ToList();
        Assert.Equal(attendues.Select(a => a.GetProperty("Poste").GetString()).ToArray(), r.Valeurs.Select(v => v.PosteId).ToArray());
        foreach (var a in attendues)
        {
            var poste = a.GetProperty("Poste").GetString();
            var lue = Assert.Single(r.Valeurs, v => v.PosteId == poste);
            Assert.Equal(a.GetProperty("Cle").GetString(), lue.Cle);
            var valeur = a.GetProperty("Valeur");
            Assert.Equal(valeur.ValueKind == JsonValueKind.Null ? null : decimal.Parse(valeur.GetRawText(), CultureInfo.InvariantCulture), lue.Valeur);
            Assert.Equal(a.GetProperty("Niveau").GetString(), lue.Niveau.ToString());
            Assert.Equal(a.GetProperty("Vide").GetBoolean(), lue.Vide);
            Assert.Equal(a.GetProperty("Page").GetInt32(), lue.Page);
            Assert.Equal(a.GetProperty("ControleSeul").GetBoolean(), lue.ControleSeul);
        }

        var controles = racine.GetProperty("Controles").EnumerateArray().ToList();
        Assert.Equal(controles.Select(c => c.GetProperty("Id").GetString()).ToArray(), r.Controles.Select(c => c.Id).ToArray());
        foreach (var c in controles)
        {
            var lu = Assert.Single(r.Controles, x => x.Id == c.GetProperty("Id").GetString());
            Assert.Equal(c.GetProperty("Evaluable").GetBoolean(), lu.Evaluable);
            Assert.Equal(c.GetProperty("Reussi").GetBoolean(), lu.Reussi);
        }
    }
}
