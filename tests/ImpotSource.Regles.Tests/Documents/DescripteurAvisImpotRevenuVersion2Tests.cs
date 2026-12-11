using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using ImpotSource.Regles.Documents;

namespace ImpotSource.Regles.Tests.Documents;

/// <summary>
/// Descripteur « avis-impot-revenu-2026 », version 2 (J39b, parties 1 à 3 ; D58) : la version 1 publiée est figée ; la version 2 en reprend tout le contenu et ajoute trois sections pour le nombre de parts, l'impôt net et
/// l'impôt dû (cadre de la situation, détail des revenus, récapitulatif de la page 3). Les libellés n'ont aucune source officielle : relevés par Broly sur son avis (réserve), jamais « Officiel ».
/// </summary>
public class DescripteurAvisImpotRevenuVersion2Tests
{
    private const string Id = "avis-impot-revenu-2026";

    private static DescripteurDocument V(int version) => RegistreDescripteurs.ToutesLesVersions().Single(d => d.Id == Id && d.Version == version);

    [Fact]
    public void Les_versions_sont_embarquees_et_la_lecture_ne_voit_que_la_plus_recente_la_version_3_depuis_J39b()
    {
        Assert.Equal([1, 2, 3], RegistreDescripteurs.ToutesLesVersions().Where(d => d.Id == Id).Select(d => d.Version).ToArray());
        Assert.Equal(3, Assert.Single(RegistreDescripteurs.Tous(), d => d.Id == Id).Version);
    }

    [Fact]
    public void La_version_2_reprend_mot_pour_mot_l_identite_le_millesime_les_pages_les_tableaux_les_postes_et_les_sections_de_la_version_1()
    {
        var v1 = JsonNode.Parse(Texte(1))!.AsObject();
        var v2 = JsonNode.Parse(Texte(2))!.AsObject();

        Assert.Equal(1, (int)v1["version"]!);
        Assert.Equal(2, (int)v2["version"]!);
        var sections1 = v1["sections"]!.AsArray();
        var sections2 = v2["sections"]!.AsArray();
        Assert.True(sections2.Count > sections1.Count);
        for (var i = 0; i < sections1.Count; i++)
        {
            Assert.True(JsonNode.DeepEquals(sections1[i], sections2[i]), "section " + i);
        }

        foreach (var cle in v1.Select(x => x.Key).Where(k => k is not "version" and not "sections"))
        {
            Assert.True(JsonNode.DeepEquals(v1[cle], v2[cle]), cle);
        }

        Assert.Equal(v1.Select(x => x.Key).Order().ToArray(), v2.Select(x => x.Key).Order().ToArray());
    }

    [Fact]
    public void La_version_2_ajoute_les_sections_de_la_situation_du_detail_et_du_recapitulatif()
    {
        var ajoutees = V(2).Sections.Skip(V(1).Sections.Count).ToList();

        Assert.Equal(
            [
                new SectionDePage("situation", "detail", "Impôt sur les revenus de", "Détail des revenus"),
                new SectionDePage("detail", "detail", "Détail des revenus"),
                new SectionDePage("recapitulatif", "synthese", "de votre avis"),
            ],
            ajoutees);
    }

    [Fact]
    public void Les_libelles_ajoutes_sont_des_reperes_de_section_sans_montant_et_la_version_2_ne_porte_aucun_montant()
    {
        var json = Texte(2);

        Assert.DoesNotMatch(new Regex(@"\d{5,}", RegexOptions.CultureInvariant), json);
        Assert.DoesNotMatch(new Regex(@"\d,\d", RegexOptions.CultureInvariant), json);
        Assert.DoesNotContain("€", json, StringComparison.Ordinal);
        Assert.All(Regex.Matches(json, @"\d+").Select(m => m.Value), n => Assert.True(n.Length <= 4, n));
    }

    [Fact]
    public void Aucun_repere_d_identite_de_la_version_2_n_est_partage_avec_un_autre_descripteur_publie()
    {
        var d = V(2);
        var mesReperes = d.ReperesIdentite.Concat(d.Pages.SelectMany(p => p.ReperesIdentite)).Select(Normalisation.Libelle).ToHashSet(StringComparer.Ordinal);

        var reperesDesAutres = RegistreDescripteurs.Tous().Where(x => x.Id != Id).SelectMany(x => x.ReperesIdentite.Concat(x.Pages.Where(p => !p.Facultative).SelectMany(p => p.ReperesIdentite))).Select(Normalisation.Libelle);

        Assert.All(reperesDesAutres, r => Assert.DoesNotContain(r, mesReperes));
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
