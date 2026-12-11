using ImpotSource.Presentation.Import;
using ImpotSource.Presentation.Import.Avis;
using ImpotSource.Presentation.Import.Pdf;
using ImpotSource.Presentation.Tests.Import.Lecture;

namespace ImpotSource.Presentation.Tests.Import.Avis;

/// <summary>
/// Retouches non bloquantes de la revue de l'étape 1 de J38 (D57) : un bloc de valeurs avant la première « Adresse » n'est pas un bien ; aucun contrôle base × taux « non évaluable » pour une colonne dont aucune des trois
/// valeurs n'est servie. PDF fictifs générés en mémoire (montants inventés).
/// </summary>
public class RetouchesAvisTaxeFonciereTests
{
    private static ResultatAvisTaxeFonciere Lire(AvisTaxeFonciereFictif avis) => LectureAvisTaxeFonciere.Lire(ExtracteurPdf.ExtraireMotsDiagnostiques(avis.Pdf()));

    [Fact]
    public void Une_ligne_de_valeurs_avant_la_premiere_adresse_n_est_pas_comptee_comme_un_bien()
    {
        // Contrôle positif de la garde : deux blocs d'adresse portant des valeurs restent refusés.
        var deux = new AvisTaxeFonciereFictif();
        deux.Biens.Add(new AvisTaxeFonciereFictif.Bien());
        Assert.Equal(MotifImport.PlusieursBiens, Lire(deux).Motif);

        var avis = new AvisTaxeFonciereFictif();
        // Entre la ligne « Taux 2026 » (y = 680) et la première « Adresse » (y = 668) : une ligne « Base » portant un nombre, qui n'appartient à aucun bloc d'adresse.
        avis.Parasites.Add((40, 674, "Base"));
        avis.Parasites.Add((AvisTaxeFonciereFictif.Centres[0] - 10, 674, "999"));

        var r = Lire(avis);

        Assert.NotEqual(MotifImport.PlusieursBiens, r.Motif);
    }

    [Fact]
    public void Un_tableau_illisible_n_emet_aucun_controle_base_taux_non_evaluable_alors_qu_une_colonne_servie_incomplete_en_garde_un()
    {
        // Contrôle positif : une colonne servie dont la base manque garde son contrôle « non évaluable ».
        var incomplet = new AvisTaxeFonciereFictif();
        incomplet.Biens[0].Base = ["", "", "1 250", "", "", "1 250", ""];
        var lu = Lire(incomplet);
        Assert.Contains(lu.Controles, c => c.Id == "base-taux-commune" && !c.Evaluable);

        // En-tête de la colonne « Commune » introuvable : tout le tableau est « non trouvé », aucune des trois valeurs d'aucune colonne n'est servie.
        var illisible = new AvisTaxeFonciereFictif();
        illisible.EnTetes[0] = ("", "");
        var r = Lire(illisible);

        Assert.True(r.EstReconnu, r.Message);
        Assert.All(r.Valeurs.Where(v => !v.ControleSeul && v.PosteId.StartsWith("commune", StringComparison.Ordinal)), v => Assert.Null(v.Valeur));
        Assert.DoesNotContain(r.Controles, c => c.Id.StartsWith("base-taux-", StringComparison.Ordinal));
    }
}
