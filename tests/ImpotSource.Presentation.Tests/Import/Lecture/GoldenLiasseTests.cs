using System.Globalization;
using System.Text.Json;
using ImpotSource.Presentation.Import.Lecture;

namespace ImpotSource.Presentation.Tests.Import.Lecture;

/// <summary>
/// Golden « PDF → valeurs attendues » de la liasse 2033 fictive (J37, étape 2a) : PDF généré en mémoire (<see cref="LiasseFictive.Pdf"/>), valeurs, niveaux de confiance et contrôles attendus dans
/// <c>golden-liasse-2033-2026.json</c> (<c>"FoyerFictif": true</c>, écrit à partir des montants inventés du foyer fictif G4, jamais d'une sortie du moteur ; figé comme les golden : on ne le modifie pas pour faire passer un test).
/// </summary>
public class GoldenLiasseTests
{
    private static JsonDocument Golden() => JsonDocument.Parse(File.ReadAllText(DocumentDemo.Chemin("golden-liasse-2033-2026.json")));

    [Fact]
    public void Le_golden_est_marque_foyer_fictif()
    {
        using var golden = Golden();

        Assert.True(golden.RootElement.GetProperty("FoyerFictif").GetBoolean());
    }

    [Fact]
    public void Le_pdf_fictif_donne_les_valeurs_la_confiance_et_les_controles_du_golden()
    {
        using var golden = Golden();
        var racine = golden.RootElement;

        var resultat = LiasseFictive.Lire(new LiasseFictive());

        Assert.True(resultat.EstReconnu, resultat.Message);
        var document = resultat.Document!;
        Assert.Equal(racine.GetProperty("Descripteur").GetString(), document.Descripteur.Id);
        Assert.Equal(racine.GetProperty("Version").GetInt32(), document.Descripteur.Version);
        Assert.Equal(racine.GetProperty("Millesime").GetInt32(), document.Millesime);
        var attendues = racine.GetProperty("Valeurs").EnumerateArray().ToList();
        Assert.Equal(attendues.Select(a => a.GetProperty("Poste").GetString()).ToArray(), document.Valeurs.Select(v => v.PosteId).ToArray());
        foreach (var a in attendues)
        {
            var poste = a.GetProperty("Poste").GetString();
            var lue = Assert.Single(document.Valeurs, v => v.PosteId == poste);
            var champ = a.GetProperty("Champ");
            Assert.Equal(champ.ValueKind == JsonValueKind.Null ? null : champ.GetString(), lue.ChampCible);
            Assert.Equal(a.GetProperty("Confiance").GetString(), lue.Confiance.ToString());
            Assert.Equal(a.GetProperty("Page").GetInt32(), lue.Page);
            Assert.Equal(decimal.Parse(a.GetProperty("Valeur").GetRawText(), CultureInfo.InvariantCulture), lue.Valeur);
        }

        var controles = racine.GetProperty("Controles").EnumerateArray().ToList();
        Assert.Equal(controles.Select(c => c.GetProperty("Id").GetString()).ToArray(), document.Controles.Select(c => c.Id).ToArray());
        foreach (var c in controles)
        {
            var lu = Assert.Single(document.Controles, x => x.Id == c.GetProperty("Id").GetString());
            Assert.Equal(c.GetProperty("Evaluable").GetBoolean(), lu.Evaluable);
            Assert.Equal(c.GetProperty("Reussi").GetBoolean(), lu.Reussi);
            Assert.Equal(decimal.Parse(c.GetProperty("SommeTermes").GetRawText(), CultureInfo.InvariantCulture), lu.SommeTermes);
            Assert.Equal(decimal.Parse(c.GetProperty("Tolerance").GetRawText(), CultureInfo.InvariantCulture), lu.Tolerance);
            Assert.Equal(c.GetProperty("Informatif").GetBoolean(), lu.Informatif);
        }
    }

    [Fact]
    public void Le_golden_couvre_les_postes_du_descripteur_et_les_foyers_fictifs_du_depot_sont_tous_marques()
    {
        using var golden = Golden();

        Assert.Equal(LiasseFictive.Descripteur().Postes.Count, golden.RootElement.GetProperty("Valeurs").GetArrayLength());
        Assert.Equal(LiasseFictive.Descripteur().Controles.Count, golden.RootElement.GetProperty("Controles").GetArrayLength());
    }
}
