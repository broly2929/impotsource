using System.Globalization;
using System.Text.Json;
using ImpotSource.Presentation.Import.Lecture;

namespace ImpotSource.Presentation.Tests.Import.Lecture;

/// <summary>
/// Golden « PDF → valeurs attendues » du relevé de démonstration (J36) : PDF fictif généré en mémoire (<see cref="DocumentDemo.Pdf"/>), valeurs et confiance attendues dans
/// <c>golden-releve-demo.json</c> (<c>"FoyerFictif": true</c>, figé comme les golden : on ne le modifie pas pour faire passer un test).
/// </summary>
public class GoldenLectureTests
{
    private static JsonDocument Golden() => JsonDocument.Parse(File.ReadAllText(DocumentDemo.Chemin("golden-releve-demo.json")));

    [Fact]
    public void Le_golden_est_marque_foyer_fictif()
    {
        using var golden = Golden();

        Assert.True(golden.RootElement.GetProperty("FoyerFictif").GetBoolean());
    }

    [Fact]
    public void Le_pdf_fictif_donne_les_valeurs_et_la_confiance_du_golden()
    {
        using var golden = Golden();
        var racine = golden.RootElement;

        var resultat = DocumentDemo.Lire(DocumentDemo.Elements());

        Assert.True(resultat.EstReconnu, resultat.Message);
        var document = resultat.Document!;
        Assert.Equal(racine.GetProperty("Descripteur").GetString(), document.Descripteur.Id);
        Assert.Equal(racine.GetProperty("Version").GetInt32(), document.Descripteur.Version);
        Assert.Equal(racine.GetProperty("Millesime").GetInt32(), document.Millesime);
        var attendues = racine.GetProperty("Valeurs").EnumerateArray().ToList();
        Assert.Equal(attendues.Count, document.Valeurs.Count);
        foreach (var a in attendues)
        {
            var poste = a.GetProperty("Poste").GetString();
            var lue = Assert.Single(document.Valeurs, v => v.PosteId == poste);
            Assert.Equal(a.GetProperty("Champ").GetString(), lue.ChampCible);
            Assert.Equal(a.GetProperty("Confiance").GetString(), lue.Confiance.ToString());
            Assert.Equal(a.GetProperty("Page").GetInt32(), lue.Page);
            Assert.Equal(a.GetProperty("LibelleSource").GetString(), lue.LibelleSource);
            var valeur = a.GetProperty("Valeur");
            Assert.Equal(valeur.ValueKind == JsonValueKind.Null ? null : decimal.Parse(valeur.GetRawText(), CultureInfo.InvariantCulture), lue.Valeur);
        }

        var controles = racine.GetProperty("Controles").EnumerateArray().ToList();
        Assert.Equal(controles.Count, document.Controles.Count);
        foreach (var c in controles)
        {
            var lu = Assert.Single(document.Controles, x => x.Id == c.GetProperty("Id").GetString());
            Assert.Equal(c.GetProperty("Evaluable").GetBoolean(), lu.Evaluable);
            Assert.Equal(c.GetProperty("Reussi").GetBoolean(), lu.Reussi);
            Assert.Equal(decimal.Parse(c.GetProperty("SommeTermes").GetRawText(), CultureInfo.InvariantCulture), lu.SommeTermes);
        }
    }

    [Fact]
    public void Chaque_champ_cible_du_descripteur_de_demonstration_existe_dans_le_catalogue_IR()
    {
        var codes = Catalogue.Champs.Select(c => c.Code).ToHashSet(StringComparer.Ordinal);

        foreach (var poste in DocumentDemo.Descripteur().Postes)
        {
            Assert.True(codes.Contains(poste.ChampCible!), "Champ cible absent du catalogue IR : " + poste.ChampCible + " (poste " + poste.Id + ")");
        }
    }

    [Fact]
    public void Le_descripteur_de_demonstration_couvre_les_trois_regles_et_les_trois_origines()
    {
        var d = DocumentDemo.Descripteur();

        Assert.Equal(
            [ImpotSource.Regles.Documents.TypeRegle.MemeLigne, ImpotSource.Regles.Documents.TypeRegle.Colonne, ImpotSource.Regles.Documents.TypeRegle.CodeDeLigne],
            d.Postes.Select(p => p.Regle.Type).Distinct().Order().ToArray());
        Assert.Equal(3, d.Postes.SelectMany(p => p.Synonymes).Select(s => s.Origine).Distinct().Count());
        Assert.InRange(d.Postes.Count, 3, 5);
    }
}
