using ImpotSource.Presentation.Modules;
using ImpotSource.Presentation.Modules.Ir;
using ImpotSource.Presentation.Parcours;
using ImpotSource.Presentation.Tests.Enregistrement;
using static ImpotSource.Presentation.Tests.Import.Lecture.DocumentDemo;

namespace ImpotSource.Presentation.Tests.Import.Relecture;

/// <summary>La marque « importé, à vérifier » est visible dans le parcours par questions comme dans la vue experte (J36 étape 2b) : la question liée à un champ marqué la porte ; elle est levée à la modification.</summary>
public class MarqueImporteParcoursTests
{
    private const string CheminPdf = "/memoire/releve.pdf";

    [Fact]
    public async Task La_question_liee_a_un_champ_importe_affiche_la_marque_puis_la_leve_a_la_modification_de_la_reponse()
    {
        var vm = new MainViewModel(Outils.Parametres);
        var coquille = new Coquille(vm);
        var stockage = new StockageMemoire();
        var dialogues = new DialoguesScriptes();
        var document = coquille.AttacherDocument(stockage, new CompteSimule("alice"), dialogues);
        var parcours = coquille.Modules.OfType<ModuleIr>().Single().Parcours;
        var salaires = parcours.Questions.First(q => q.EstTexte && q.Codes.SequenceEqual(new[] { "1AJ" }));
        var pensions = parcours.Questions.First(q => q.EstTexte && q.Codes.SequenceEqual(new[] { "1AS" }));
        var notifies = new List<string>();
        ((System.ComponentModel.INotifyPropertyChanged)salaires).PropertyChanged += (_, e) => notifies.Add(e.PropertyName ?? string.Empty);
        Assert.False(salaires.AVerifier);
        Assert.Equal(string.Empty, salaires.LibelleAVerifier);
        stockage.Fichiers[CheminPdf] = Pdf(Elements());
        dialogues.FichiersPdf.Enqueue(CheminPdf);
        dialogues.Relectures.Enqueue(true);

        Assert.True(await document.ImporterDocumentAsync([Descripteur()]));

        Assert.True(salaires.AVerifier);
        Assert.Equal("importé, à vérifier", salaires.LibelleAVerifier);
        Assert.Equal(vm.Formulaire["1AJ"].LibelleAVerifier, salaires.LibelleAVerifier);
        Assert.Contains(nameof(Question.AVerifier), notifies);
        Assert.True(pensions.AVerifier);

        salaires.Reponse = "43000";

        Assert.False(salaires.AVerifier);
        Assert.Equal(string.Empty, salaires.LibelleAVerifier);
        Assert.True(pensions.AVerifier);
    }
}
