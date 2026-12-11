using System.Text.Json.Nodes;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Regles.Tests.Documents;

/// <summary>
/// Descripteur « avis-impot-revenu-2026 », version 3 (J39b, partie 2 ; D58) : les versions 1 et 2 sont figées ; la version 3 reprend la version 2 et ne change qu'un point, la section « plafond » s'arrête à la <b>première</b>
/// ligne « PRELEVEMENT A LA » sous son début (sur l'avis des revenus 2024 relevé par Broly, la phrase d'explication d'un taux reprend « prélèvement à la » : le repère de fin était présent sur plusieurs lignes, le bloc du plafond illisible).
/// </summary>
public class DescripteurAvisImpotRevenuVersion3Tests
{
    private const string Id = "avis-impot-revenu-2026";

    [Fact]
    public void La_version_3_ne_differe_de_la_version_2_que_par_son_numero_et_la_fin_premiere_de_la_section_plafond()
    {
        var v2 = JsonNode.Parse(Texte(2))!.AsObject();
        var v3 = JsonNode.Parse(Texte(3))!.AsObject();

        Assert.Equal(3, (int)v3["version"]!);
        Assert.Equal(v2.Select(x => x.Key).Order().ToArray(), v3.Select(x => x.Key).Order().ToArray());
        foreach (var cle in v2.Select(x => x.Key).Where(k => k is not "version" and not "sections"))
        {
            Assert.True(JsonNode.DeepEquals(v2[cle], v3[cle]), cle);
        }

        var s2 = v2["sections"]!.AsArray();
        var s3 = v3["sections"]!.AsArray();
        Assert.Equal(s2.Count, s3.Count);
        for (var i = 0; i < s2.Count; i++)
        {
            if ((string)s2[i]!["id"]! == "plafond")
            {
                continue;
            }

            Assert.True(JsonNode.DeepEquals(s2[i], s3[i]), "section " + i);
        }

        var p2 = s2.Single(s => (string)s!["id"]! == "plafond")!.AsObject();
        var p3 = s3.Single(s => (string)s!["id"]! == "plafond")!.AsObject();
        Assert.Null(p2["finPremiere"]);
        Assert.True((bool)p3["finPremiere"]!);
        foreach (var cle in p2.Select(x => x.Key))
        {
            Assert.True(JsonNode.DeepEquals(p2[cle], p3[cle]), cle);
        }
    }

    [Fact]
    public void Seule_la_section_plafond_de_la_version_3_a_une_fin_premiere_et_la_version_2_n_en_a_aucune()
    {
        var v3 = RegistreDescripteurs.ToutesLesVersions().Single(d => d.Id == Id && d.Version == 3);
        var v2 = RegistreDescripteurs.ToutesLesVersions().Single(d => d.Id == Id && d.Version == 2);

        Assert.Equal(["plafond"], v3.Sections.Where(s => s.FinPremiere).Select(s => s.Id).ToArray());
        Assert.DoesNotContain(v2.Sections, s => s.FinPremiere);
    }

    private static string Texte(int version)
    {
        var assembly = typeof(RegistreDescripteurs).Assembly;
        foreach (var nom in assembly.GetManifestResourceNames().Where(n => n.EndsWith(".json", StringComparison.Ordinal) && n.Contains(Id, StringComparison.Ordinal)))
        {
            using var lecteur = new StreamReader(assembly.GetManifestResourceStream(nom)!);
            var json = lecteur.ReadToEnd();
            if (LecteurDescripteur.Lire(json).Version == version)
            {
                return json;
            }
        }

        throw new InvalidOperationException("Version absente.");
    }
}
