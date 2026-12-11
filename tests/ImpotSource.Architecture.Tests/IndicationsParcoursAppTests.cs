using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Ir;
using ImpotSource.Presentation.Modules.Lmnp;
using ImpotSource.Presentation.Modules.TaxeFonciere;
using ImpotSource.Presentation.Parcours;

namespace ImpotSource.Architecture.Tests;

/// <summary>
/// Indication toujours visible d'une question de parcours (J54, étape 3 ; D73 partie 4) : le texte n'est affiché que si le gabarit de question de la vue lie <c>Indication</c>. Une question qui porte une indication
/// dans un parcours dont la vue ne la lie pas la rendrait invisible sans que rien ne le dise : ce test échoue alors. App n'est pas exécutable sous Linux : les fichiers XAML sont lus depuis la racine du dépôt.
/// </summary>
public class IndicationsParcoursAppTests
{
    private static string Source(string nom) => File.ReadAllText(Path.Combine(SourcesAppTests.RacineDuDepot(), "src", "ImpotSource.App", nom));

    private static bool GabaritLieIndication(string xaml) =>
        xaml.Contains("Text=\"{Binding Indication}\"", StringComparison.Ordinal) && xaml.Contains("{Binding AIndication", StringComparison.Ordinal);

    [Fact]
    public void Toute_question_qui_porte_une_indication_a_une_vue_dont_le_gabarit_lie_l_indication()
    {
        var coquille = new Coquille();
        var parcours = new (string Vue, ParcoursBase Parcours)[]
        {
            ("VueParcoursIr.xaml", coquille.Modules.OfType<ModuleIr>().Single().Parcours),
            ("VueParcoursLmnp.xaml", coquille.Modules.OfType<ModuleLmnp>().Single().Parcours),
            ("VueParcoursTaxeFonciere.xaml", coquille.Modules.OfType<ModuleTaxeFonciere>().Single().Parcours),
        };

        var ecarts = new List<string>();
        foreach (var (vue, p) in parcours)
        {
            Assert.NotEmpty(p.Questions);
            var avecIndication = p.Questions.Where(q => q.AIndication).Select(q => q.Id).ToList();
            if (avecIndication.Count > 0 && !GabaritLieIndication(Source(vue)))
            {
                ecarts.Add(vue + " : le gabarit de question ne lie pas Indication (questions : " + string.Join(", ", avecIndication) + ")");
            }
        }

        Assert.True(ecarts.Count == 0, string.Join("\n", ecarts));
    }

    [Fact]
    public void La_question_de_la_base_de_la_taxe_fonciere_porte_son_indication_et_sa_vue_la_lie()
    {
        var tf = new Coquille().Modules.OfType<ModuleTaxeFonciere>().Single().Parcours;

        Assert.Single(tf.Questions, q => q.AIndication);
        Assert.True(GabaritLieIndication(Source("VueParcoursTaxeFonciere.xaml")));
    }
}
